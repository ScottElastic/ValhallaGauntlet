using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Harpooned waves: the fighters are chained in pairs (three in a line if there's an odd number). The host decides who is
    /// chained to whom and tells every game. Each game pulls the characters it simulates (its own
    /// player, and any bots it runs) towards their partners, and draws every chain.
    ///
    /// A chain hangs slack up to its length. Pull further and both ends feel it: you slow down and
    /// your partner is dragged after you. A few metres past its length it stops you outright, and
    /// it breaks only when one end dies. Spread tight and swept into a monster by both ends, a
    /// chain knocks it down (<see cref="Clothesline"/>).
    /// </summary>
    internal partial class GauntletChains : MonoBehaviour
    {
        public const string ChainsRpc = "ValhallaGauntlet_Chains";

        /// <summary>Metres past its length where a chain stops you dead.</summary>
        private const float Slack = 3f;

        /// <summary>Speed (m/s) a stretched chain pulls with, per metre past its length.</summary>
        private const float Stiffness = 2.5f;

        private const float MaxPull = 7f;

        /// <summary>Share of your speed away from your partner that a chain just pulled tight takes off.</summary>
        private const float BaseResist = 0.35f;

        /// <summary>Beyond this a chain is left alone: a partner far away, still loading in after a teleport.</summary>
        private const float IgnoreDistance = 40f;

        private const int LinePoints = 16;
        private const float LineWidth = 0.12f;

        private sealed class Link
        {
            public ZDOID A;
            public ZDOID B;
            public LineRenderer Line;

            // Each end's last place and smoothed speed, for the clothesline.
            public bool Tracked;
            public Vector3 LastA;
            public Vector3 LastB;
            public Vector3 VelA;
            public Vector3 VelB;
        }

        private static readonly List<Link> links = new List<Link>();
        private static readonly Vector3[] points = new Vector3[LinePoints];
        private static float length = 8f;
        private static GauntletChains instance;
        private static Material material;
        private static bool materialSearched;

        private void Awake()
        {
            instance = this;
        }

        // ---- Host

        /// <summary>Chains each pair together on every game; an empty list takes all chains off.</summary>
        public static void Send(IList<(ZDOID A, ZDOID B)> pairs, float chainLength)
        {
            if (ZRoutedRpc.instance == null) return;
            var pkg = new ZPackage();
            pkg.Write(chainLength);
            pkg.Write(pairs.Count);
            foreach ((ZDOID a, ZDOID b) in pairs)
            {
                pkg.Write(a);
                pkg.Write(b);
            }

            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, ChainsRpc, pkg);
        }

        public static void Clear() => Send(new List<(ZDOID, ZDOID)>(), length);

        /// <summary>Whether a chain still holds: both ends alive.</summary>
        public static bool Holds(ZDOID a, ZDOID b) => Alive(a) && Alive(b);

        // ---- Every game

        public static void RegisterRpc()
        {
            RemoveAll();
            ZRoutedRpc.instance.Register<ZPackage>(ChainsRpc, (sender, pkg) =>
            {
                if (RunSnapshot.FromHost(sender)) Receive(pkg);
            });
            RegisterClotheslineRpc();
        }

        private static void Receive(ZPackage pkg)
        {
            float chainLength = pkg.ReadSingle();
            int count = pkg.ReadInt();
            var incoming = new List<(ZDOID, ZDOID)>();
            for (int i = 0; i < count; i++) incoming.Add((pkg.ReadZDOID(), pkg.ReadZDOID()));

            // Keep the drawn lines of chains that stay.
            for (int i = links.Count - 1; i >= 0; i--)
            {
                if (incoming.Contains((links[i].A, links[i].B))) continue;
                if (links[i].Line) Destroy(links[i].Line.gameObject);
                links.RemoveAt(i);
            }

            foreach ((ZDOID a, ZDOID b) in incoming)
            {
                if (!links.Exists(l => l.A == a && l.B == b)) links.Add(new Link { A = a, B = b });
            }

            length = chainLength;
        }

        private static void RemoveAll()
        {
            foreach (Link link in links)
            {
                if (link.Line) Destroy(link.Line.gameObject);
            }

            links.Clear();
        }

        private void LateUpdate()
        {
            foreach (Link link in links)
            {
                Character a = Find(link.A);
                Character b = Find(link.B);
                bool show = a && b && !a.IsDead() && !b.IsDead() &&
                            Vector3.Distance(a.transform.position, b.transform.position) < IgnoreDistance;
                if (!show)
                {
                    if (link.Line) link.Line.enabled = false;
                    link.Tracked = false;
                    continue;
                }

                Clothesline(link, a, b);
                if (!link.Line) link.Line = MakeLine();
                if (!link.Line) continue;
                link.Line.enabled = true;
                Draw(link.Line, a.GetCenterPoint(), b.GetCenterPoint());
            }
        }

        /// <summary>A chain hanging between two points: a sagging curve while slack, straight when taut.</summary>
        private static void Draw(LineRenderer line, Vector3 from, Vector3 to)
        {
            float sag = Sag(Vector3.Distance(from, to));
            for (int i = 0; i < LinePoints; i++)
            {
                float t = i / (LinePoints - 1f);
                Vector3 p = Vector3.Lerp(from, to, t);
                p.y -= sag * 4f * t * (1f - t);
                points[i] = p;
            }

            line.SetPositions(points);
        }

        /// <summary>How far the middle of a chain hangs below its ends, with them this far apart.</summary>
        private static float Sag(float d) => d < length ? Mathf.Min(Mathf.Sqrt(3f * d * (length - d) / 8f), 1.1f) : 0f;

        private static LineRenderer MakeLine()
        {
            Material mat = LineMaterial();
            if (!mat || !instance) return null;

            var go = new GameObject("GauntletChain");
            go.transform.SetParent(instance.transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = mat;
            line.useWorldSpace = true;
            line.positionCount = LinePoints;
            line.widthMultiplier = LineWidth;
            line.numCapVertices = 2;
            line.textureMode = LineTextureMode.Tile;
            line.startColor = line.endColor = new Color(0.62f, 0.6f, 0.56f);
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        /// <summary>The look of a vanilla line (the harpoon's rope, if it's there), so the chain fits the game.</summary>
        private static Material LineMaterial()
        {
            if (material || materialSearched) return material;
            if (!ZNetScene.instance) return null;
            materialSearched = true;

            string from = null;
            foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
            {
                if (!prefab) continue;
                LineRenderer line = prefab.GetComponentInChildren<LineRenderer>(true);
                if (!line || !line.sharedMaterial) continue;
                bool harpoon = prefab.name.IndexOf("harpoon", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (material && !harpoon) continue;
                material = line.sharedMaterial;
                from = prefab.name;
                if (harpoon) break;
            }

            if (!material)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader) material = new Material(shader);
                from = shader ? "Sprites/Default" : null;
            }

            Jotunn.Logger.LogInfo(material ? $"Chains are drawn with the line of {from} ({material.name})." : "No line material found: chains won't be drawn.");
            return material;
        }

        /// <summary>Whether this game knows of any chain right now.</summary>
        public static bool Any => links.Count > 0;

        /// <summary>The names of whoever <paramref name="who"/> is chained to, for the HUD.</summary>
        public static List<string> PartnerNames(ZDOID who)
        {
            var names = new List<string>();
            if (who.IsNone()) return names;
            foreach (Link link in links)
            {
                ZDOID other = link.A == who ? link.B : link.B == who ? link.A : ZDOID.None;
                if (other.IsNone()) continue;
                Character partner = Find(other);
                names.Add(partner ? GauntletPlayers.Localize(partner.GetHoverName()) : "a fighter");
            }

            return names;
        }

        private static Character Find(ZDOID id)
        {
            if (id.IsNone() || !ZNetScene.instance) return null;
            GameObject go = ZNetScene.instance.FindInstance(id);
            return go ? go.GetComponent<Character>() : null;
        }

        private static bool Alive(ZDOID id)
        {
            Character character = Find(id);
            if (character) return !character.IsDead();
            ZDO zdo = id.IsNone() || ZDOMan.instance == null ? null : ZDOMan.instance.GetZDO(id);
            return zdo != null && !zdo.GetBool(ZDOVars.s_dead) && zdo.GetFloat(ZDOVars.s_health, 1f) > 0f;
        }

        /// <summary>Where a partner is, if they're alive.</summary>
        private static bool PartnerPosition(ZDOID id, out Vector3 position)
        {
            position = Vector3.zero;
            Character character = Find(id);
            if (character)
            {
                position = character.transform.position;
                return !character.IsDead();
            }

            ZDO zdo = id.IsNone() || ZDOMan.instance == null ? null : ZDOMan.instance.GetZDO(id);
            if (zdo == null || zdo.GetBool(ZDOVars.s_dead)) return false;
            position = zdo.GetPosition();
            return true;
        }

        /// <summary>
        /// Pulls a character towards a partner past the chain's length. On the ground the game sets
        /// the velocity from the character's own move every step, so the pull is added on top of
        /// that move: away from the partner it slows you, more the tighter the chain, and the
        /// partner's own game drags them towards you.
        /// </summary>
        private static void Pull(Character character, Vector3 partner)
        {
            Vector3 to = partner - character.transform.position;
            to.y = 0f;
            float distance = to.magnitude;
            float stretch = distance - length;
            if (stretch <= 0f || distance > IgnoreDistance) return;

            Rigidbody body = character.m_body;
            if (!body) return;

            Vector3 dir = to / distance;
            float resist = Mathf.Lerp(BaseResist, 1f, Mathf.Clamp01(stretch / Slack));
            float pull = Mathf.Min(MaxPull, stretch * Stiffness);

            float add;
            if (character.IsOnGround())
            {
                float radial = Vector3.Dot(character.m_currentVel, dir);
                float wanted = radial < 0f ? radial * (1f - resist) + pull : Mathf.Max(radial, pull);
                add = wanted - radial;
            }
            else
            {
                add = Mathf.Max(0f, pull - Vector3.Dot(body.linearVelocity, dir));
            }

            if (add > 0.01f) body.AddForce(dir * add, ForceMode.VelocityChange);
        }

        [HarmonyPatch(typeof(Character), nameof(Character.UpdateMotion))]
        private static class ChainPull
        {
            private static void Postfix(Character __instance)
            {
                if (links.Count == 0) return;
                ZNetView view = __instance.m_nview;
                if (!view || !view.IsValid() || !view.IsOwner()) return;
                if (__instance.IsDead() || __instance.IsAttached() || __instance.IsDebugFlying()) return;

                ZDOID me = __instance.GetZDOID();
                foreach (Link link in links)
                {
                    ZDOID other;
                    if (link.A == me) other = link.B;
                    else if (link.B == me) other = link.A;
                    else continue;

                    if (PartnerPosition(other, out Vector3 partner)) Pull(__instance, partner);
                }
            }
        }
    }
}
