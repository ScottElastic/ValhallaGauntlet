using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The arena's placement preview, on the host's or admin's own game: the edge of its walls,
    /// armory and pens drawn on the ground, green where the arena can go and red, with the reason,
    /// where it can't. It follows the player (the armory towards where they look), or stays on a
    /// spot that "Find a spot near me" found, with a beacon over its middle. Building happens from
    /// the gauntlet panel. Nothing here is networked: only the builder sees it.
    /// </summary>
    internal sealed class ArenaPlacement : MonoBehaviour
    {
        private enum Mode { Off, Follow, Fixed, Searching }

        private static readonly Color Good = new Color(0.35f, 1f, 0.45f);
        private static readonly Color Bad = new Color(1f, 0.32f, 0.25f);
        private static readonly Color Busy = new Color(1f, 0.85f, 0.35f);

        /// <summary>How often the site is checked again while the preview stands still, and while it moves.</summary>
        private const float RecheckIdle = 2f, RecheckMoving = 0.4f;

        /// <summary>The drawn edge sits this far above the ground, and has a point at least every this many metres.</summary>
        private const float Lift = 0.35f, Spacing = 2f;

        /// <summary>A search spends at most this long on checks each frame.</summary>
        private const double SearchBudgetMs = 4.0;

        private static ArenaPlacement instance;

        private Mode mode;
        private ArenaLayout layout;
        private Vector3 center;
        private float yaw;
        private string problem;
        private bool ok;
        private float nextCheck;
        private Vector3 checkedCenter;
        private float checkedYaw;
        private Vector3 drawnCenter;
        private float drawnYaw = float.NaN;
        private string searchNote = "";
        private Coroutine search;

        private readonly List<LineRenderer> lines = new List<LineRenderer>();
        private LineRenderer beacon;
        private GameObject hudRoot;
        private Text hudTitle, hudStatus, hudHint;

        /// <summary>Whether the preview (or a search) is on.</summary>
        public static bool Active => instance && instance.mode != Mode.Off;

        /// <summary>Whether the preview stands on a spot the arena can be built on, as of its last check.</summary>
        public static bool Ready => instance && (instance.mode == Mode.Follow || instance.mode == Mode.Fixed) && instance.ok;

        /// <summary>Whether a search for a spot is running.</summary>
        public static bool Searching => instance && instance.mode == Mode.Searching;

        /// <summary>The preview's state in a sentence, for the panel; empty when it's off.</summary>
        public static string Status => instance ? instance.Describe() : "";

        private void Awake() => instance = this;

        private void OnDestroy()
        {
            Clear();
            if (instance == this) instance = null;
        }

        /// <summary>Starts the preview round the player, the armory towards where they look.</summary>
        public static string StartFollowing()
        {
            if (!instance) return "The preview isn't available.";
            string refusal = ArenaBuilder.Refusal("build the arena");
            if (refusal != null) return refusal;
            instance.StopSearch();
            instance.mode = Mode.Follow;
            instance.layout = ArenaBuilder.NewLayout();
            instance.searchNote = "";
            instance.nextCheck = 0f;
            return "Walk to where the arena's middle should be and look towards where its armory should go.";
        }

        /// <summary>Looks for a spot near the player that the arena can go on, then shows it.</summary>
        public static string StartSearch()
        {
            if (!instance) return "The preview isn't available.";
            string refusal = ArenaBuilder.Refusal("build the arena");
            if (refusal != null) return refusal;
            Player player = Player.m_localPlayer;
            instance.StopSearch();
            instance.layout = ArenaBuilder.NewLayout();
            instance.mode = Mode.Searching;
            instance.ok = false;
            instance.problem = null;
            instance.searchNote = "Looking for open ground nearby...";
            foreach (LineRenderer line in instance.lines)
            {
                if (line) line.gameObject.SetActive(false);
            }

            if (instance.beacon) instance.beacon.gameObject.SetActive(false);
            instance.drawnYaw = float.NaN;
            instance.search = instance.StartCoroutine(instance.Search(player.transform.position, LookYaw(player)));
            return instance.searchNote;
        }

        /// <summary>Turns the preview off.</summary>
        public static void Stop()
        {
            if (!instance) return;
            instance.StopSearch();
            instance.mode = Mode.Off;
            instance.Clear();
        }

        // Bind confirmation to the exact preview the player reviewed, even if knocked aside.
        internal readonly struct Proposal
        {
            public readonly Vector3 Center;
            public readonly float Yaw, Radius;
            private readonly ArenaLayout layout;
            public Proposal(ArenaPlacement preview)
            {
                Center = preview.center;
                Yaw = preview.yaw;
                layout = preview.layout;
                Radius = layout.Footprint + 2f;
            }
            public bool Matches(ArenaPlacement preview) => layout != null &&
                SetupRules.SameSite(Utils.DistanceXZ(Center, preview.center), Mathf.DeltaAngle(Yaw, preview.yaw),
                    layout == preview.layout && layout.Segments == SetupRules.WallSegments(GauntletConfig.WallSegments.Value) &&
                    layout.Rows == GauntletConfig.WallRows.Value && layout.Stations == GauntletConfig.Stations.Value);
        }

        public static Proposal Review() => Ready ? new Proposal(instance) : default;

        public static List<string> Build(Proposal approved)
        {
            if (!instance || (instance.mode != Mode.Follow && instance.mode != Mode.Fixed))
                return new List<string> { "Start the preview first, so you can see where the arena goes." };

            instance.Check(force: true);
            if (!instance.ok) return new List<string> { instance.problem ?? "The arena can't go here." };

            if (!approved.Matches(instance)) return new List<string> { "The preview changed. Restart the preview and review the new spot." };
            List<string> result = ArenaBuilder.BuildAt(approved.Center, approved.Yaw, fromPanel: true);
            ArenaDirectory.Forget();
            if (result.Count > 0 && result[0].StartsWith("Built the arena")) Stop();
            return result;
        }

        private void Update()
        {
            if (mode == Mode.Off) return;
            Player player = Player.m_localPlayer;
            if (!player || player.IsDead() || !ArenaBuilder.CanManage || ArenaBuilder.RunActive)
            {
                Stop();
                return;
            }

            if (mode == Mode.Follow)
            {
                center = player.transform.position;
                yaw = LookYaw(player);
                bool moved = Utils.DistanceXZ(center, checkedCenter) > 0.5f || Mathf.Abs(Mathf.DeltaAngle(yaw, checkedYaw)) > 3f;
                if (Time.time >= nextCheck && (moved || Time.time >= nextCheck + RecheckIdle - RecheckMoving)) Check(force: false);
            }
            else if (mode == Mode.Fixed && Time.time >= nextCheck + RecheckIdle)
            {
                Check(force: false);
            }

            if (mode != Mode.Searching) Draw();
            UpdateHud();
        }

        /// <summary>The way the player looks, flat on the ground, in degrees round from +z.</summary>
        private static float LookYaw(Player player)
        {
            Vector3 look = player.GetLookDir();
            look.y = 0f;
            if (look.sqrMagnitude < 0.01f) return player.transform.rotation.eulerAngles.y;
            return Quaternion.LookRotation(look).eulerAngles.y;
        }

        private void Check(bool force)
        {
            if (layout == null) layout = ArenaBuilder.NewLayout();
            problem = ArenaBuilder.CheckSpot(layout, center, yaw, out _, out _);
            ok = problem == null;
            checkedCenter = center;
            checkedYaw = yaw;
            nextCheck = Time.time + RecheckMoving;
            if (force) drawnYaw = float.NaN; // redraw in the new colour
        }

        private IEnumerator Search(Vector3 origin, float preferredYaw)
        {
            var clock = Stopwatch.StartNew();
            bool found = false;
            float bestCost = float.MaxValue;
            Vector3 bestCenter = origin;
            float bestYaw = preferredYaw;
            string here = null;
            int places = 0, passed = 0;
            (float X, float Z) lastPlace = (float.NaN, float.NaN);
            bool placeDone = false;

            foreach (SiteCandidate candidate in SiteSearch.Candidates(preferredYaw))
            {
                if (candidate.X != lastPlace.X || candidate.Z != lastPlace.Z)
                {
                    lastPlace = (candidate.X, candidate.Z);
                    placeDone = false;
                    places++;
                    searchNote = $"Looking for open ground nearby... ({places} places checked)";
                }

                if (placeDone) continue;
                if (clock.Elapsed.TotalMilliseconds > SearchBudgetMs)
                {
                    yield return null;
                    clock.Reset();
                    clock.Start();
                    if (mode != Mode.Searching || !Player.m_localPlayer) yield break;
                }

                Vector3 spot = origin + new Vector3(candidate.X, 0f, candidate.Z);
                if (!Heightmap.GetHeight(spot, out float ground)) continue;
                spot.y = ground;
                string why = ArenaBuilder.CheckSpot(layout, spot, candidate.Yaw, out _, out float unevenness);
                if (why != null)
                {
                    if (here == null && candidate.Distance < 0.01f) here = why;
                    continue;
                }

                // This place works facing this way: the first heading that works is the nearest to the host's.
                placeDone = true;
                passed++;
                float cost = SiteSearch.Cost(unevenness, candidate.Distance);
                if (cost < bestCost)
                {
                    found = true;
                    bestCost = cost;
                    bestCenter = spot;
                    bestYaw = candidate.Yaw;
                }

                if (unevenness <= SiteSearch.GoodEnough) break;
            }

            search = null;
            if (mode != Mode.Searching) yield break;
            if (!found)
            {
                mode = Mode.Follow;
                nextCheck = 0f;
                searchNote = $"No spot within {SiteSearch.MaxDistance:0} m of you works" +
                             (here != null ? $". Where you stand: {here}" : ".") +
                             " Walk somewhere flatter and more open, then search again.";
                yield break;
            }

            mode = Mode.Fixed;
            center = bestCenter;
            yaw = bestYaw;
            Check(force: true);
            Vector3 offset = bestCenter - origin;
            float distance = Utils.DistanceXZ(bestCenter, origin);
            searchNote = distance < 1f
                ? "Found it: right where you stand."
                : $"Found open ground {distance:0} m {SiteSearch.Compass(offset.x, offset.z)} of where you searched (follow the beacon).";
            Jotunn.Logger.LogInfo($"Arena search: {places} places, {passed} that work; picked {bestCenter} facing {bestYaw:0}.");
        }

        private void StopSearch()
        {
            if (search != null) StopCoroutine(search);
            search = null;
        }

        private string Describe()
        {
            switch (mode)
            {
                case Mode.Searching:
                    return searchNote;
                case Mode.Follow:
                case Mode.Fixed:
                    string note = string.IsNullOrEmpty(searchNote) ? "" : searchNote + " ";
                    if (ok) return note + (mode == Mode.Fixed
                        ? "The arena fits there. Build it from here, or walk over first."
                        : "The arena fits here. The armory goes where you're looking.");
                    return note + (problem ?? "Checking the ground...");
                default:
                    return "";
            }
        }

        // ---- Drawing

        private void Draw()
        {
            bool moved = float.IsNaN(drawnYaw) || Utils.DistanceXZ(center, drawnCenter) > 0.1f || Mathf.Abs(Mathf.DeltaAngle(yaw, drawnYaw)) > 0.5f;
            Color color = ok ? Good : Bad;
            if (!moved && lines.Count > 0 && lines[0] && lines[0].startColor == color) return;
            drawnCenter = center;
            drawnYaw = yaw;

            Material material = PerkFx.LineMaterial();
            if (!material || layout == null) return;
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            List<(Vector3[] Points, bool Closed)> outline = layout.Outline();
            while (lines.Count < outline.Count) lines.Add(MakeLine(material, "GauntletArenaPreview", 0.3f));
            for (int i = 0; i < outline.Count; i++)
            {
                var points = new List<Vector3>();
                Vector3[] corners = outline[i].Points;
                int edges = outline[i].Closed ? corners.Length : corners.Length - 1;
                for (int e = 0; e < edges; e++)
                {
                    Vector3 a = center + facing * corners[e];
                    Vector3 b = center + facing * corners[(e + 1) % corners.Length];
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Utils.DistanceXZ(a, b) / Spacing));
                    for (int s = 0; s < steps; s++) points.Add(OnGround(Vector3.Lerp(a, b, s / (float)steps)));
                }

                if (!outline[i].Closed) points.Add(OnGround(center + facing * corners[corners.Length - 1]));
                LineRenderer line = lines[i];
                line.loop = outline[i].Closed;
                line.positionCount = points.Count;
                line.SetPositions(points.ToArray());
                line.startColor = line.endColor = color;
                line.gameObject.SetActive(true);
            }

            // A beacon over the middle of a spot the search found, to walk to.
            if (mode == Mode.Fixed)
            {
                if (!beacon) beacon = MakeLine(material, "GauntletArenaBeacon", 0.6f);
                Vector3 foot = OnGround(center);
                beacon.positionCount = 2;
                beacon.SetPositions(new[] { foot, foot + Vector3.up * 40f });
                beacon.startColor = color;
                beacon.endColor = new Color(color.r, color.g, color.b, 0f);
                beacon.gameObject.SetActive(true);
            }
            else if (beacon)
            {
                beacon.gameObject.SetActive(false);
            }
        }

        private Vector3 OnGround(Vector3 p)
        {
            p.y = Heightmap.GetHeight(p, out float h) ? h : center.y;
            p.y += Lift;
            return p;
        }

        private static LineRenderer MakeLine(Material material, string name, float width)
        {
            var go = new GameObject(name);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        // ---- The words at the top of the screen

        private void UpdateHud()
        {
            if (!hudRoot && !BuildHud()) return;
            bool covered = Menu.IsVisible() || InventoryGui.IsVisible() || Minimap.IsOpen() || Ui.GauntletPanel.IsOpen;
            if (hudRoot.activeSelf == covered) hudRoot.SetActive(!covered);
            string key = Ui.GauntletPanel.KeyName;
            hudTitle.text = mode == Mode.Searching ? "Finding a spot for the arena" : "Arena preview";
            hudStatus.text = Describe();
            hudStatus.color = mode == Mode.Searching ? Busy : ok ? Good : Bad;
            hudHint.text = mode == Mode.Searching
                ? $"Press [{key}] for the gauntlet panel."
                : mode == Mode.Fixed
                    ? $"Press [{key}] to build it there, or to stop the preview."
                    : $"Walk and look around to move it. Press [{key}] to build it here or stop.";
        }

        private bool BuildHud()
        {
            Transform parent = GUIManager.CustomGUIFront ? GUIManager.CustomGUIFront.transform : null;
            Font font = GUIManager.Instance.AveriaSerifBold;
            if (!parent || !font) return false;
            hudRoot = new GameObject("ValhallaGauntletPlacement", typeof(RectTransform));
            var rect = (RectTransform)hudRoot.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -110f);
            rect.sizeDelta = new Vector2(900f, 120f);
            hudTitle = Line(rect, GUIManager.Instance.NorseBold ? GUIManager.Instance.NorseBold : font, 30, GUIManager.Instance.ValheimOrange, 0f, 36f);
            hudStatus = Line(rect, font, 20, Good, -38f, 52f);
            hudHint = Line(rect, font, 16, GUIManager.Instance.ValheimBeige, -92f, 24f);
            return true;
        }

        private static Text Line(RectTransform parent, Font font, int size, Color color, float y, float height)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(0f, height);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);
            return text;
        }

        private void Clear()
        {
            foreach (LineRenderer line in lines)
            {
                if (line) Destroy(line.gameObject);
            }

            lines.Clear();
            if (beacon) Destroy(beacon.gameObject);
            beacon = null;
            if (hudRoot) Destroy(hudRoot);
            hudRoot = null;
            drawnYaw = float.NaN;
            ok = false;
            problem = null;
        }
    }
}
