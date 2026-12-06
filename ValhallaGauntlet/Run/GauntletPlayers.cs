using System.Collections.Generic;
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
    /// Every player in the world from the host's point of view, and the vanilla RPCs that reach
    /// them. The host keeps every player's network object, so position and death are known even
    /// for players whose character isn't loaded on the host.
    /// </summary>
    internal static class GauntletPlayers
    {
        private const string VanillaShowMessageRpc = "ShowMessage";
        private const string VanillaTeleportRpc = "RPC_TeleportPlayer";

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

            foreach (ZNetPeer peer in net.GetPeers())
            {
                if (!peer.IsReady()) continue;

                // m_characterID is cleared while a player is dead or still loading in.
                ZDO character = peer.m_characterID.IsNone() ? null : ZDOMan.instance.GetZDO(peer.m_characterID);
                into.Add(new GauntletPlayer
                {
                    PeerId = peer.m_uid,
                    Name = string.IsNullOrEmpty(peer.m_playerName) ? "A viking" : peer.m_playerName,
                    Position = character != null ? character.GetPosition() : peer.m_refPos,
                    Alive = character != null && !character.GetBool(ZDOVars.s_dead),
                    Character = character != null ? peer.m_characterID : ZDOID.None,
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

        /// <summary>Moves a player, through the game's own teleport RPC for remote players.</summary>
        public static void Teleport(GauntletPlayer player, Vector3 position, Quaternion rotation)
        {
            if (player.IsLocal)
            {
                if (Player.m_localPlayer) Player.m_localPlayer.TeleportTo(position, rotation, distantTeleport: false);
                return;
            }

            ZRoutedRpc.instance?.InvokeRoutedRPC(player.PeerId, VanillaTeleportRpc, position, rotation, false);
        }

        public static void Message(GauntletPlayer player, MessageHud.MessageType type, string text)
        {
            if (player.IsLocal) ShowLocal(type, text);
            else MessagePeer(player.PeerId, type, text);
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
