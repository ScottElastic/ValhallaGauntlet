using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Ui;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Whose game runs the gauntlet. In a world hosted from someone's game it's the host's, as it
    /// always was. A dedicated server can't run it: it has no player, so it never loads the arena (a
    /// game loads only what's around its own player), and monsters think on players' games anyway.
    /// There, the player who starts a run leads it: their game runs it as a host's would, for as long
    /// as it lasts, and the server only passes messages on. The server keeps who leads, tells every
    /// game, and sends the leader the list of who's connected, which a player's game can't see for
    /// itself (it knows only its own connection, to the server). When the run is over, or the leader
    /// leaves, nobody leads until the next run. A leader who leaves takes the run with them, and
    /// everyone gets their own things back.
    /// </summary>
    internal static class RunHost
    {
        /// <summary>Server to every game: who leads (0: nobody).</summary>
        private const string LeaderRpc = "ValhallaGauntlet_Leader";

        /// <summary>A player's game to the server: let me start a run (from the console).</summary>
        private const string AskRpc = "ValhallaGauntlet_AskToLead";

        /// <summary>Server to a player's game: you lead now, so do what you asked.</summary>
        private const string LeadRpc = "ValhallaGauntlet_Lead";

        /// <summary>The leader to the server: the run is over.</summary>
        private const string DoneRpc = "ValhallaGauntlet_LeadDone";

        /// <summary>Server to the leader: who's connected, and where.</summary>
        private const string RosterRpc = "ValhallaGauntlet_Roster";

        private const float TickSeconds = 1f;

        /// <summary>How often the server says who leads anyway, for any game that missed it.</summary>
        private const float AnnounceSeconds = 10f;

        /// <summary>How long a new leader has to get its run going before it lets go.</summary>
        private const float GraceSeconds = 5f;

        /// <summary>A connected player: who, and where their character is.</summary>
        internal struct Peer
        {
            public long Uid;
            public string Name;

            /// <summary>Their character, while it's alive (none while they're dead or loading in).</summary>
            public ZDOID Character;

            public Vector3 Position;
            public bool Alive;
        }

        private enum Ask
        {
            Stone,
            Console,
        }

        // On a dedicated server.
        private static long leader;
        private static float announceAt;
        private static readonly HashSet<long> told = new HashSet<long>();
        private static readonly List<Peer> scratch = new List<Peer>();

        // On a player's game.
        private static bool dedicated;
        private static long named;
        private static float ledSince;
        private static readonly List<Peer> roster = new List<Peer>();

        private static float tickAt;

        /// <summary>Whether this world is on a dedicated server: this game is one, or has heard from one.</summary>
        public static bool OnDedicated => ZNet.instance && (ZNet.instance.IsDedicated() || dedicated);

        private static bool IsDedicatedServer => ZNet.instance && ZNet.instance.IsDedicated();

        private static long Me => ZRoutedRpc.instance != null ? ZRoutedRpc.instance.m_id : 0L;

        public static long ServerUid
        {
            get
            {
                ZNet net = ZNet.instance;
                if (!net) return 0L;
                return net.IsServer() ? Me : net.GetServerPeer()?.m_uid ?? 0L;
            }
        }

        /// <summary>The game that runs the run: the host's, or on a dedicated server its leader's (0: nobody leads).</summary>
        public static long Uid
        {
            get
            {
                ZNet net = ZNet.instance;
                if (!net || ZRoutedRpc.instance == null) return 0L;
                if (net.IsDedicated()) return leader;
                return dedicated ? named : ServerUid;
            }
        }

        /// <summary>
        /// A player's game on a dedicated server where nobody leads: no run is on, so anything a run
        /// left behind can go.
        /// </summary>
        public static bool Leaderless => dedicated && named == 0L && ZNet.instance && !ZNet.instance.IsServer();

        /// <summary>Whether this game runs the run.</summary>
        public static bool IsMe => Me != 0L && Uid == Me;

        /// <summary>
        /// Where a request for the run goes: the game that runs it, or, when nobody leads on a
        /// dedicated server, the server, which answers it or hands it on.
        /// </summary>
        public static long Address => Uid != 0L ? Uid : ServerUid;

        /// <summary>
        /// Whether a run message comes from the game that runs the run. A dedicated server takes no
        /// run orders: it has no player to give them to.
        /// </summary>
        public static bool FromHost(long sender) => !IsDedicatedServer && sender != 0L && sender == Uid;

        /// <summary>
        /// Why this game can't use one of a run's console commands, such as giving perks (null: it
        /// can): only the game that runs the run can, and on a dedicated server only if it's an admin's.
        /// </summary>
        public static string CommandRefusal(string what)
        {
            if (!IsMe) return OnDedicated ? $"Only the run's leader can {what}." : $"Only the host can {what}.";
            if (OnDedicated && !SynchronizationManager.Instance.PlayerIsAdmin) return $"On a dedicated server, only an admin can {what}.";
            return null;
        }

        /// <summary>A new world session: nobody leads, and the messages are listened for.</summary>
        public static void RegisterRpc()
        {
            leader = 0L;
            named = 0L;
            dedicated = false;
            announceAt = 0f;
            tickAt = 0f;
            ledSince = 0f;
            told.Clear();
            roster.Clear();
            ZRoutedRpc.instance.Register<long>(LeaderRpc, OnLeader);
            ZRoutedRpc.instance.Register<ZPackage>(AskRpc, (sender, pkg) =>
            {
                if (IsDedicatedServer) ServerAsk(sender, pkg);
            });
            ZRoutedRpc.instance.Register<ZPackage>(LeadRpc, OnLead);
            ZRoutedRpc.instance.Register(DoneRpc, sender =>
            {
                if (IsDedicatedServer && sender == leader) Lead(0L, "the run is over");
            });
            ZRoutedRpc.instance.Register<ZPackage>(RosterRpc, OnRoster);
        }

        /// <summary>Every frame, on every game (from <see cref="GauntletRun"/>).</summary>
        public static void Update()
        {
            ZNet net = ZNet.instance;
            if (!net || ZRoutedRpc.instance == null || ZDOMan.instance == null) return;
            if (Time.unscaledTime < tickAt) return;
            tickAt = Time.unscaledTime + TickSeconds;
            if (net.IsDedicated()) ServerTick();
            else if (!net.IsServer()) PlayerTick();
        }

        /// <summary>Every other player who's connected, as the game running the run sees them.</summary>
        public static void Peers(List<Peer> into)
        {
            into.Clear();
            ZNet net = ZNet.instance;
            if (!net || ZDOMan.instance == null) return;
            if (net.IsServer())
            {
                FromConnections(into);
                return;
            }

            long me = Me;
            foreach (Peer listed in roster)
            {
                if (listed.Uid == me) continue;
                Peer peer = listed;

                // Fresher from this game's own copy of their character, where it has one.
                ZDO character = peer.Character.IsNone() ? null : ZDOMan.instance.GetZDO(peer.Character);
                if (character != null)
                {
                    peer.Position = character.GetPosition();
                    peer.Alive = !character.GetBool(ZDOVars.s_dead);
                }

                into.Add(peer);
            }
        }

        /// <summary>Whether <paramref name="uid"/> is a connected player's game.</summary>
        public static bool Knows(long uid)
        {
            ZNet net = ZNet.instance;
            if (!net || uid == 0L) return false;
            if (net.IsServer()) return net.GetPeer(uid) != null;
            foreach (Peer peer in roster)
            {
                if (peer.Uid == uid) return true;
            }

            return false;
        }

        /// <summary>
        /// <c>arena start</c> on a dedicated server, which only an admin may use: asks to lead a run.
        /// It starts once the server agrees (unless someone already leads one).
        /// </summary>
        public static string AskToStart(int wave, Difficulty? difficulty)
        {
            if (!SynchronizationManager.Instance.PlayerIsAdmin)
                return "On a dedicated server, only an admin can start a run from the console. Start it at the rune stone.";
            long server = ServerUid;
            if (server == 0L || ZRoutedRpc.instance == null) return "Not connected to a server.";
            var pkg = new ZPackage();
            pkg.Write((int)Ask.Console);
            pkg.Write(wave);
            pkg.Write(difficulty.HasValue ? (int)difficulty.Value : -1);
            ZRoutedRpc.instance.InvokeRoutedRPC(server, AskRpc, pkg);
            return "Asking the server to let you lead a run...";
        }

        // ---- On a dedicated server

        /// <summary>
        /// A rune stone request that reached the server: nobody leads, the asker hasn't heard who
        /// does yet, or it's the difficulty, which is the server's to change. Starting a run makes
        /// the asker its leader.
        /// </summary>
        public static void ServerStone(long sender, ArenaProps.StoneAction action, Vector3 at)
        {
            if (!IsDedicatedServer || ZNet.instance.GetPeer(sender) == null) return;
            if (action == ArenaProps.StoneAction.NextDifficulty)
            {
                string text = leader != 0L ? $"{PeerName(leader)}'s run is on. Change the difficulty between runs." :
                    GauntletRun.CycleDifficulty();
                if (leader == 0L) SyncConfig();
                GauntletPlayers.MessagePeer(sender, MessageHud.MessageType.Center, text);
                return;
            }

            if (action != ArenaProps.StoneAction.Start)
            {
                Tell(sender);
                return;
            }

            if (!MayLead(sender)) return;
            var pkg = new ZPackage();
            pkg.Write((int)Ask.Stone);
            pkg.Write(at);
            pkg.Write((int)GauntletConfig.DefaultDifficulty.Value);
            Hand(sender, pkg);
        }

        private static void ServerAsk(long sender, ZPackage asked)
        {
            ZNetPeer asker = ZNet.instance.GetPeer(sender);
            if (asker == null || (Ask)asked.ReadInt() != Ask.Console) return;
            if (!ZNet.instance.IsAdmin(asker.m_socket.GetHostName()))
            {
                GauntletPlayers.MessagePeer(sender, MessageHud.MessageType.Center,
                    "Only an admin can start a run from the console. Start it at the rune stone.");
                return;
            }

            if (!MayLead(sender)) return;
            int wave = asked.ReadInt();
            int difficulty = asked.ReadInt();
            var pkg = new ZPackage();
            pkg.Write((int)Ask.Console);
            pkg.Write(wave);
            pkg.Write(difficulty >= 0 ? difficulty : (int)GauntletConfig.DefaultDifficulty.Value);
            Hand(sender, pkg);
        }

        /// <summary>Whether <paramref name="sender"/> may lead: nobody else does.</summary>
        private static bool MayLead(long sender)
        {
            if (leader == 0L || leader == sender) return true;
            GauntletPlayers.MessagePeer(sender, MessageHud.MessageType.Center, $"{PeerName(leader)} is running the gauntlet.");
            Tell(sender);
            return false;
        }

        /// <summary>Makes <paramref name="uid"/> the leader, tells them who's connected, then to do what they asked.</summary>
        private static void Hand(long uid, ZPackage ask)
        {
            Lead(uid, "they started a run");
            SendRoster();
            ZRoutedRpc.instance.InvokeRoutedRPC(uid, LeadRpc, ask);
        }

        /// <summary>On the server: <paramref name="uid"/> leads now (0: nobody), and every game hears it.</summary>
        private static void Lead(long uid, string why)
        {
            if (leader == uid) return;
            leader = uid;
            Jotunn.Logger.LogInfo(uid == 0L ? $"Nobody leads the gauntlet now: {why}." : $"{PeerName(uid)} leads the gauntlet: {why}.");
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, LeaderRpc, leader);
            announceAt = Time.unscaledTime + AnnounceSeconds;
        }

        /// <summary>Jotunn's own way to send the server's changed settings to every game (it isn't public).</summary>
        private static readonly MethodInfo syncConfig = AccessTools.Method(typeof(SynchronizationManager), "SynchronizeChangedConfig");

        private static void SyncConfig()
        {
            try { syncConfig?.Invoke(SynchronizationManager.Instance, null); }
            catch (Exception e) { Jotunn.Logger.LogWarning($"Couldn't send the new difficulty to the players' games: {e.GetBaseException().Message}"); }
        }

        private static void Tell(long peer) => ZRoutedRpc.instance.InvokeRoutedRPC(peer, LeaderRpc, leader);

        private static string PeerName(long uid)
        {
            string name = ZNet.instance ? ZNet.instance.GetPeer(uid)?.m_playerName : null;
            return string.IsNullOrEmpty(name) ? "Someone" : name;
        }

        private static void ServerTick()
        {
            ZNet net = ZNet.instance;
            if (leader != 0L && net.GetPeer(leader) == null) Lead(0L, "its leader left");

            // A game that's newly in hears who leads at once, and every game again now and then.
            var connected = new HashSet<long>();
            foreach (ZNetPeer peer in net.GetPeers())
            {
                if (!peer.IsReady()) continue;
                connected.Add(peer.m_uid);
                if (told.Add(peer.m_uid)) Tell(peer.m_uid);
            }

            told.IntersectWith(connected);
            if (Time.unscaledTime >= announceAt)
            {
                announceAt = Time.unscaledTime + AnnounceSeconds;
                ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, LeaderRpc, leader);
            }

            SendRoster();
        }

        private static void SendRoster()
        {
            if (leader == 0L) return;
            FromConnections(scratch);
            var pkg = new ZPackage();
            pkg.Write(scratch.Count);
            foreach (Peer peer in scratch)
            {
                pkg.Write(peer.Uid);
                pkg.Write(peer.Name ?? "");
                pkg.Write(peer.Character);
                pkg.Write(peer.Position);
                pkg.Write(peer.Alive);
            }

            ZRoutedRpc.instance.InvokeRoutedRPC(leader, RosterRpc, pkg);
        }

        /// <summary>On a server: every connected player, from its own connections and its copy of every character.</summary>
        private static void FromConnections(List<Peer> into)
        {
            into.Clear();
            foreach (ZNetPeer peer in ZNet.instance.GetPeers())
            {
                if (!peer.IsReady()) continue;

                // m_characterID is cleared while a player is dead or still loading in.
                ZDO character = peer.m_characterID.IsNone() ? null : ZDOMan.instance.GetZDO(peer.m_characterID);
                into.Add(new Peer
                {
                    Uid = peer.m_uid,
                    Name = peer.m_playerName,
                    Character = character != null ? peer.m_characterID : ZDOID.None,
                    Position = character != null ? character.GetPosition() : peer.m_refPos,
                    Alive = character != null && !character.GetBool(ZDOVars.s_dead),
                });
            }
        }

        // ---- On a player's game

        private static void OnLeader(long sender, long uid)
        {
            ZNet net = ZNet.instance;
            if (!net || net.IsServer() || sender != ServerUid) return;
            dedicated = true;
            long was = named;
            named = uid;
            if (uid != Me) roster.Clear();

            // The leader went without ending the run (or this game stopped leading it): it's over.
            if (was != 0L && uid != was && RunSnapshot.ActiveRun != 0) LeaderGone();
        }

        private static void LeaderGone()
        {
            RunSnapshot.Leave(RunSnapshot.ActiveRun);
            GauntletHud.Show(new HudState { Active = false });
            GauntletPlayers.ShowLocal(MessageHud.MessageType.Center,
                "The run's leader left, so the gauntlet is over. You get your own things back.");
        }

        private static void OnLead(long sender, ZPackage pkg)
        {
            ZNet net = ZNet.instance;
            if (!net || net.IsServer() || sender != ServerUid || !GauntletRun.Instance) return;
            dedicated = true;
            named = Me;
            ledSince = Time.unscaledTime;
            var ask = (Ask)pkg.ReadInt();
            if (ask == Ask.Stone)
            {
                Vector3 at = pkg.ReadVector3();
                var difficulty = (Difficulty)pkg.ReadInt();
                GauntletRun.Instance.OnRuneStone(Me, ArenaProps.StoneAction.Start, at, difficulty);
                return;
            }

            int wave = pkg.ReadInt();
            ArenaCommand.Print(GauntletRun.Instance.StartRun(wave, (Difficulty)pkg.ReadInt()));
        }

        private static void OnRoster(long sender, ZPackage pkg)
        {
            ZNet net = ZNet.instance;
            if (!net || net.IsServer() || sender != ServerUid) return;
            roster.Clear();
            int count = pkg.ReadInt();
            for (int i = 0; i < count; i++)
            {
                roster.Add(new Peer
                {
                    Uid = pkg.ReadLong(),
                    Name = pkg.ReadString(),
                    Character = pkg.ReadZDOID(),
                    Position = pkg.ReadVector3(),
                    Alive = pkg.ReadBool(),
                });
            }
        }

        /// <summary>A leader whose run is over, or never got going, lets go.</summary>
        private static void PlayerTick()
        {
            if (!dedicated || !IsMe || !GauntletRun.Instance || GauntletRun.Instance.IsActive) return;
            if (Time.unscaledTime - ledSince < GraceSeconds) return;
            named = 0L;
            roster.Clear();
            long server = ServerUid;
            if (server != 0L) ZRoutedRpc.instance.InvokeRoutedRPC(server, DoneRpc);
        }
    }
}
