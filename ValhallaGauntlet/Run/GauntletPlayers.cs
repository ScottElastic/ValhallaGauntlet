using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>A player as the host sees them: its own player, or a connected peer's character.</summary>
    internal struct GauntletPlayer
    {
        /// <summary>The peer's id, or 0 for the host's own player.</summary>
        public long PeerId;
        public string Name;
        public Vector3 Position;
        public bool Alive;

        /// <summary>The player's character, while it's alive.</summary>
        public ZDOID Character;

        public bool IsLocal => PeerId == 0;
    }

    /// <summary>
    /// Every player in the world from the host's point of view, and the RPCs that reach
    /// them. The host keeps every player's network object, so position and death are known even
    /// for players whose character isn't loaded on the host.
    /// </summary>
    internal static class GauntletPlayers
    {
        private const string VanillaShowMessageRpc = "ShowMessage";
        private const string MoveRpc = "ValhallaGauntlet_Move";
        internal const string BreakNoticeRpc = "ValhallaGauntlet_BreakNotice";

        /// <summary>A move this near, onto ground that's loaded, happens at once.</summary>
        private const float NearMove = 100f;

        /// <summary>How long a teleport into an arena may sit on its black screen before it's let go (a portal's, longer).</summary>
        private const float StuckTeleportSeconds = 10f;
        private const float StuckDistantSeconds = 20f;

        private static readonly List<RunHost.Peer> others = new List<RunHost.Peer>();

        public static void Collect(List<GauntletPlayer> into)
        {
            into.Clear();

            ZNet net = ZNet.instance;
            if (!net || ZDOMan.instance == null) return;

            Player local = Player.m_localPlayer;
            if (local)
            {
                into.Add(new GauntletPlayer
                {
                    PeerId = 0,
                    Name = local.GetPlayerName(),
                    Position = local.transform.position,
                    Alive = !local.IsDead(),
                    Character = local.GetZDOID(),
                });
            }
            else if (!net.IsDedicated() && Game.instance != null && Game.instance.GetPlayerProfile() != null)
            {
                // The host's player object is gone between death and respawn. Keep the host
                // listed (as dead) so a wipe is still noticed.
                into.Add(new GauntletPlayer
                {
                    PeerId = 0,
                    Name = Game.instance.GetPlayerProfile().GetName(),
                    Position = net.GetReferencePosition(),
                    Alive = false,
                });
            }

            // Everyone else: a host's own connections, or the list a dedicated server sends its run's leader.
            RunHost.Peers(others);
            foreach (RunHost.Peer peer in others)
            {
                into.Add(new GauntletPlayer
                {
                    PeerId = peer.Uid,
                    Name = string.IsNullOrEmpty(peer.Name) ? "A viking" : peer.Name,
                    Position = peer.Position,
                    Alive = peer.Alive,
                    Character = peer.Character,
                });
            }
        }

        /// <summary>Tells a player's game it's in a run (or out of it): puts their things aside or gives them back.</summary>
        public static void JoinRun(GauntletPlayer player, int runId, int skillLevel, bool putAside)
        {
            if (player.IsLocal) RunSnapshot.Join(runId, skillLevel, putAside);
            else ZRoutedRpc.instance?.InvokeRoutedRPC(player.PeerId, RunSnapshot.JoinRpc, runId, skillLevel, putAside);
        }

        public static void LeaveRun(GauntletPlayer player, int runId)
        {
            if (player.IsLocal) RunSnapshot.Leave(runId);
            else ZRoutedRpc.instance?.InvokeRoutedRPC(player.PeerId, RunSnapshot.LeaveRpc, runId);
        }

        /// <summary>Moves a player: the host's own here, anyone else's on their own game (see <see cref="MoveLocal"/>).</summary>
        public static void Teleport(GauntletPlayer player, Vector3 position, Quaternion rotation)
        {
            if (player.IsLocal) MoveLocal(position, rotation);
            else ZRoutedRpc.instance?.InvokeRoutedRPC(player.PeerId, MoveRpc, position, rotation);
        }

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<string>(BreakNoticeRpc, (sender, text) =>
            {
                if (RunSnapshot.FromHost(sender)) ShowBreakNotice(text);
            });
            ZRoutedRpc.instance.Register<Vector3, Quaternion>(MoveRpc, (sender, position, rotation) =>
            {
                if (RunSnapshot.FromHost(sender)) MoveLocal(position, rotation);
            });
        }

        /// <summary>
        /// Moves this game's player. Within reach of the arena (near, with the ground there loaded)
        /// it's at once: no black screen and nothing to wait for. The game's own teleport fades to
        /// black and waits until everything around where it's going has loaded, which can take
        /// for ever; or it finds no floor there and puts the player back where they were. A move
        /// further away (back from a bed across the world) is the game's teleport, which loads the
        /// ground there first, and is let go if it hangs (<see cref="StuckTeleport"/>).
        /// </summary>
        public static void MoveLocal(Vector3 position, Quaternion rotation)
        {
            Player player = Player.m_localPlayer;
            if (!player || player.IsDead() || player.IsTeleporting()) return;

            if (Utils.DistanceXZ(player.transform.position, position) <= NearMove && Heightmap.GetHeight(position, out float ground))
            {
                if (player.IsAttached()) player.AttachStop();
                Vector3 to = position;
                if (to.y < ground) to.y = ground;
                player.transform.SetPositionAndRotation(to, rotation);
                Rigidbody body = player.m_body;
                if (body)
                {
                    body.position = to;
                    body.linearVelocity = Vector3.zero;
                }

                player.m_maxAirAltitude = to.y;
                player.SetLookDir(rotation * Vector3.forward, 0f);
                return;
            }

            player.TeleportTo(position, rotation, distantTeleport: false);
        }

        /// <summary>
        /// A teleport into an arena (the gauntlet sending a player back from far away, or the
        /// arena's portal) still on its black screen long after the player got there: the game
        /// waits until everything around the spot has loaded, and something there can keep it
        /// waiting for good. It's let go once there's floor to stand on.
        /// </summary>
        [HarmonyPatch(typeof(Player), nameof(Player.UpdateTeleport))]
        private static class StuckTeleport
        {
            private static void Postfix(Player __instance)
            {
                if (!__instance.m_teleporting || __instance != Player.m_localPlayer) return;
                float limit = __instance.m_distantTeleport ? StuckDistantSeconds : StuckTeleportSeconds;
                if (__instance.m_teleportTimer < limit) return;

                Vector3 target = __instance.m_teleportTargetPos;
                if (!Arena.KnownArenas.Near(target, 10f)) return;
                if (!ZoneSystem.instance || !ZoneSystem.instance.IsZoneLoaded(target) || !ZoneSystem.instance.FindFloor(target, out _)) return;

                __instance.m_teleporting = false;
                __instance.m_teleportTimer = 0f;
                __instance.ResetCloth();
                Jotunn.Logger.LogWarning($"A teleport into the arena was still waiting for the area to load after {limit:0} s; let it go.");
            }
        }

        public static void Message(GauntletPlayer player, MessageHud.MessageType type, string text)
        {
            if (player.IsLocal) ShowLocal(type, text);
            else MessagePeer(player.PeerId, type, text);
        }

        // Vanilla queues a fade-in and a four-second fade-out. Extend only the
        // fade-out just queued for this announcement. New messages still replace it.
        internal static void ShowBreakNotice(string text)
        {
            MessageHud hud = MessageHud.instance;
            if (!hud) return;
            var fades = hud._crossFadeTextBuffer;
            int before = fades.Count;
            hud.ShowMessage(MessageHud.MessageType.Center, text);
            if (fades.Count != before + 2) return;
            var fade = fades[before + 1];
            if (fade.alpha != 0f || fade.time <= 0f) return;
            fade.time = Mathf.Max(7f, fade.time);
            fades[before + 1] = fade;
        }

        public static void ShowLocal(MessageHud.MessageType type, string text)
        {
            if (MessageHud.instance) MessageHud.instance.ShowMessage(type, text);
        }

        public static void MessagePeer(long peerId, MessageHud.MessageType type, string text)
        {
            ZRoutedRpc.instance?.InvokeRoutedRPC(peerId, VanillaShowMessageRpc, (int)type, text);
        }

        public static string Localize(string text) =>
            Localization.instance != null ? Localization.instance.Localize(text) : text;
    }
}
