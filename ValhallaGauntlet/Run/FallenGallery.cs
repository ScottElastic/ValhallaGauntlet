using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// A camera-only gallery: the fighter stays dead, so cannot attack, collect loot, draw
    /// monster aggro or count towards a wipe. Vanilla death, tombstones and skill loss run
    /// normally. Only the delayed respawn is held, under a renewable host permission.
    /// No debug-camera flag, character position, spawn point or arena geometry is changed.
    /// </summary>
    internal sealed class FallenGallery : MonoBehaviour
    {
        public const string Rpc = "ValhallaGauntlet_GalleryV1";
        private enum View { Seat, Free, Follow }
        private readonly struct Target
        {
            public readonly ZDOID Id;
            public readonly string Name;
            public Target(ZDOID id, string name) { Id = id; Name = name; }
        }

        private static readonly GalleryLease lease = new GalleryLease();
        private static readonly List<Target> targets = new List<Target>();
        private static FallenGallery instance;
        private static Vector3 center, seat;
        private static float radius;
        private bool showing, respawnHeld;
        private ZDOID releasedBody = ZDOID.None;
        private View view;
        private ZDOID following = ZDOID.None;
        private Vector3 position;
        private float yaw, pitch;
        private Text caption;

        // Evaluated by every patch as well as Update: unloading or a stale host always releases it.
        private static bool CanWatch => instance && ZNet.instance && ZNetScene.instance && Game.instance &&
            !Game.instance.IsShuttingDown() && Player.m_localPlayer && Player.m_localPlayer.IsDead() &&
            Player.m_localPlayer.GetZDOID() != instance.releasedBody &&
            !Game.instance.WaitingForRespawn() && lease.Allows(RunSnapshot.ActiveRun, Time.time);

        private void Awake() => instance = this;

        internal static void RegisterRpc()
        {
            Clear();
            if (instance) instance.releasedBody = ZDOID.None;
            ZRoutedRpc.instance.Register<ZPackage>(Rpc, (sender, pkg) =>
            {
                if (RunSnapshot.FromHost(sender)) Receive(pkg);
            });
        }

        internal static void Receive(ZPackage pkg)
        {
            int run = pkg.ReadInt();
            long sequence = pkg.ReadLong();
            bool watch = pkg.ReadBool();
            Vector3 nextCenter = pkg.ReadVector3(), nextSeat = pkg.ReadVector3();
            float nextRadius = pkg.ReadSingle();
            int count = pkg.ReadInt();
            if (count < 0 || count > 64 || !Finite(nextCenter) || !Finite(nextSeat) ||
                float.IsNaN(nextRadius) || float.IsInfinity(nextRadius) || nextRadius <= 0f) return;
            var nextTargets = new List<Target>();
            for (int i = 0; i < count; i++) nextTargets.Add(new Target(pkg.ReadZDOID(), pkg.ReadString()));
            if (!lease.Accept(RunSnapshot.ActiveRun, run, sequence, watch, Time.time)) return;
            center = nextCenter;
            seat = nextSeat;
            radius = Mathf.Clamp(nextRadius, 10f, 150f);
            targets.Clear();
            targets.AddRange(nextTargets);
            if (instance) instance.Sync();
        }

        private static bool Finite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) && !float.IsNaN(v.y) &&
            !float.IsInfinity(v.y) && !float.IsNaN(v.z) && !float.IsInfinity(v.z);

        internal static void Clear()
        {
            lease.Clear();
            targets.Clear();
            if (instance) instance.StopWatching();
        }

        private void Update() => Sync();

        private void Sync()
        {
            if (!CanWatch) { StopWatching(); return; }
            if (!showing)
            {
                showing = true;
                Sit();
            }
            UpdateCaption();
        }

        private void Sit()
        {
            view = View.Seat;
            following = ZDOID.None;
            position = seat;
            Vector3 angles = Quaternion.LookRotation(center + Vector3.up * 1.5f - seat).eulerAngles;
            yaw = angles.y;
            pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        }

        private void StopWatching()
        {
            // Once released (including a heartbeat timeout), this death may never be held again.
            // A late heartbeat must not race the freshly reissued respawn Invoke.
            if (showing && Player.m_localPlayer && Player.m_localPlayer.IsDead())
                releasedBody = Player.m_localPlayer.GetZDOID();
            showing = false;
            following = ZDOID.None;
            if (caption) Destroy(caption.gameObject);
            caption = null;
            // _RequestRespawn is an Invoke, so suppressing it consumes the original request.
            // Reissue only if we actually suppressed it, never for a logout or a living player.
            if (respawnHeld && Game.instance && !Game.instance.IsShuttingDown() &&
                Player.m_localPlayer && Player.m_localPlayer.IsDead() && !Game.instance.WaitingForRespawn())
                Game.instance.RequestRespawn(0f, afterDeath: true);
            respawnHeld = false;
        }

        private void OnDestroy()
        {
            Clear();
            if (instance == this) instance = null;
        }

        private static bool InputBlocked() => Console.IsVisible() || Menu.IsVisible() ||
            (Chat.instance && Chat.instance.HasFocus()) || TextInput.IsVisible() ||
            InventoryGui.IsVisible() || Minimap.IsOpen() || StoreGui.IsVisible() || UnifiedPopup.IsVisible();

        private Character Body(ZDOID id)
        {
            if (id.IsNone() || !ZNetScene.instance) return null;
            GameObject obj = ZNetScene.instance.FindInstance(id);
            Character body = obj ? obj.GetComponent<Character>() : null;
            return body && !body.IsDead() ? body : null;
        }

        private void NextTarget()
        {
            int current = targets.FindIndex(t => t.Id == following);
            for (int n = 1; n <= targets.Count; n++)
            {
                Target target = targets[(current + n) % targets.Count];
                if (!Body(target.Id)) continue;
                following = target.Id;
                view = View.Follow;
                return;
            }
            Sit();
        }

        private void Render(GameCamera camera, float dt)
        {
            Sync();
            bool input = !InputBlocked();
            if (input)
            {
                if (ZInput.GetKeyDown(KeyCode.Alpha1, false)) Sit();
                if (ZInput.GetKeyDown(KeyCode.Alpha2, false)) view = View.Free;
                if (ZInput.GetKeyDown(KeyCode.Alpha3, false) || ZInput.GetKeyDown(KeyCode.Tab, false)) NextTarget();
                if (view != View.Seat)
                {
                    Vector2 mouse = ZInput.GetMouseDelta();
                    yaw += mouse.x;
                    pitch = Mathf.Clamp(pitch - mouse.y, -80f, 80f);
                }
            }
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            if (view == View.Seat) position = seat;
            else if (view == View.Free && input)
            {
                float Axis(KeyCode positive, KeyCode negative) =>
                    (ZInput.GetKey(positive, false) ? 1f : 0f) - (ZInput.GetKey(negative, false) ? 1f : 0f);
                Vector3 move = rotation * new Vector3(Axis(KeyCode.D, KeyCode.A), 0f, Axis(KeyCode.W, KeyCode.S)) +
                    Vector3.up * Axis(KeyCode.E, KeyCode.Q);
                float speed = ZInput.GetKey(KeyCode.LeftShift, false) ? 22f : 10f;
                Vector3 wanted = position + Vector3.ClampMagnitude(move, 1f) * speed * Mathf.Min(dt, 0.1f);
                position = AvoidWalls(camera, position, Bound(wanted));
            }
            else if (view == View.Follow)
            {
                Character body = targets.Exists(t => t.Id == following) ? Body(following) : null;
                if (!body) { NextTarget(); body = Body(following); }
                if (body)
                {
                    Vector3 focus = body.GetCenterPoint() + Vector3.up;
                    Vector3 wanted = Bound(focus - rotation * Vector3.forward * 6f);
                    position = AvoidWalls(camera, focus, wanted);
                }
                else rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            camera.transform.SetPositionAndRotation(position, rotation);
            UpdateCaption();
        }

        private static Vector3 Bound(Vector3 wanted)
        {
            Vector3 offset = wanted - center;
            Vector2 horizontal = Vector2.ClampMagnitude(new Vector2(offset.x, offset.z), radius);
            return center + new Vector3(horizontal.x, Mathf.Clamp(offset.y, 1f, Mathf.Max(25f, seat.y - center.y + 10f)), horizontal.y);
        }

        private static Vector3 AvoidWalls(GameCamera camera, Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            if (delta.sqrMagnitude > 0.001f && Physics.SphereCast(from, 0.25f, delta.normalized,
                out RaycastHit hit, delta.magnitude, camera.m_blockCameraMask, QueryTriggerInteraction.Ignore))
                return from + delta.normalized * Mathf.Max(0f, hit.distance - 0.1f);
            return to;
        }

        private void UpdateCaption()
        {
            if (!caption && GUIManager.CustomGUIFront && GUIManager.Instance != null)
            {
                var go = new GameObject("FallenGallery", typeof(RectTransform));
                var rect = (RectTransform)go.transform;
                rect.SetParent(GUIManager.CustomGUIFront.transform, false);
                rect.anchorMin = new Vector2(0.05f, 0f);
                rect.anchorMax = new Vector2(0.95f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 40f);
                rect.sizeDelta = new Vector2(0f, 90f);
                caption = go.AddComponent<Text>();
                caption.font = GUIManager.Instance.AveriaSerifBold;
                caption.fontSize = 20;
                caption.color = GUIManager.Instance.ValheimBeige;
                caption.alignment = TextAnchor.MiddleCenter;
                caption.raycastTarget = false;
                caption.supportRichText = false;
                go.AddComponent<Outline>().effectColor = Color.black;
            }
            if (!caption) return;
            string mode = view == View.Free ? "Free camera" : "Gallery seat";
            if (view == View.Follow) mode = "Following " + targets.Find(t => t.Id == following).Name;
            caption.text = "Fallen fighter — " + mode + " — back at the next break\n" +
                "1: Seat   2: Free camera   3 / Tab: Follow next teammate\n" +
                "Mouse: Look   WASD: Fly   Q / E: Down / Up   Shift: Faster";
        }

        [HarmonyPatch(typeof(Game), "_RequestRespawn")]
        private static class DeferRespawn
        {
            private static bool Prefix()
            {
                if (!CanWatch) return true;
                instance.respawnHeld = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
        private static class SpectatorCamera
        {
            private static bool Prefix(GameCamera __instance, float dt)
            {
                if (!CanWatch) return true;
                instance.Render(__instance, dt);
                return false;
            }
        }

        [HarmonyPatch(typeof(GameCamera), "UpdateListner")]
        private static class SpectatorAudio
        {
            private static void Postfix(GameCamera __instance, AudioListener ___m_listner)
            {
                if (CanWatch && ___m_listner) ___m_listner.transform.position = __instance.transform.position;
            }
        }

        [HarmonyPatch(typeof(Hud), "UpdateBlackScreen")]
        private static class HideDeathFade
        {
            private static bool Prefix(Hud __instance)
            {
                if (!CanWatch) return true;
                __instance.m_loadingScreen.alpha = 0f;
                __instance.m_loadingScreen.gameObject.SetActive(false);
                return false;
            }
        }
    }
}
