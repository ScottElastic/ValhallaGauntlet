using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Bots;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    public enum RunPhase
    {
        Idle,
        Intermission,
        Spawning,
        Fighting,
    }

    /// <summary>
    /// Runs the gauntlet on the host. The players standing in the arena when it starts are the
    /// fighters, one gear station each. Every round: an intermission in the armory (gate open,
    /// stations and table restocked), then the gate locks and a wave comes out of the pens. Beat
    /// it and the gate opens again; the run ends when no fighter is left alive in the arena.
    /// Bots (<c>arena bots</c>) join as extra fighters, to try bigger runs alone.
    /// </summary>
    internal class GauntletRun : MonoBehaviour
    {
        public static GauntletRun Instance { get; private set; }

        private const float MaintenanceInterval = 1f;
        private const float SweepInterval = 10f;
        private const float WarningSeconds = 10f;
        private const float StuckSeconds = 20f;
        private const float OutsideSeconds = 5f;
        private const float RecentDeathSeconds = 30f;

        /// <summary>How far outside the walls a creature may stray (flyers, jumpers) before it's sent back.</summary>
        private const float LeashMargin = 6f;

        /// <summary>How far outside the walls players still join a starting run.</summary>
        private const float JoinMargin = 15f;

        public RunPhase Phase { get; private set; } = RunPhase.Idle;
        public int Wave { get; private set; }
        public WavePlan CurrentPlan { get; private set; }
        public float PhaseTimer { get; private set; }
        public int Kills { get; private set; }
        public bool Paused { get; private set; }
        public bool IsActive => Phase != RunPhase.Idle;
        public int AliveCount => mobs.Count;
        public int QueuedCount => queue.Count;

        /// <summary>Bots that join the next run, on top of the players in the arena. Not saved.</summary>
        public int BotCount { get; private set; }

        private sealed class Fighter
        {
            public long PeerId;
            public string Name;
            public int Station;
            public bool InFight;
            public bool WasAlive;
            public Vector3 Position;

            public bool IsBot;

            /// <summary>The bot's body; none while it's dead.</summary>
            public ZDOID Body = ZDOID.None;

            /// <summary>What the bot has taken from the armory so far.</summary>
            public readonly List<string> Gear = new List<string>();
        }

        private sealed class Mob
        {
            public ZDOID Id;
            public SpawnOrder Order;
            public float OwnerlessSeconds;
            public float OutsideSeconds;
        }

        private readonly List<Fighter> fighters = new List<Fighter>();
        private readonly List<Mob> mobs = new List<Mob>();
        private readonly Queue<SpawnOrder> queue = new Queue<SpawnOrder>();
        private readonly List<GauntletPlayer> players = new List<GauntletPlayer>();
        private readonly List<int> openPens = new List<int>();
        private readonly System.Random rng = new System.Random();

        private ArenaSite site;
        private int runId;
        private float spawnTimer;
        private float maintenanceTimer;
        private float sweepTimer;
        private float emptySeconds;
        private float lastDeathTime = float.NegativeInfinity;
        private bool warned;
        private bool leaderAnnounced;
        private bool bowGiven;

        private void Awake()
        {
            Instance = this;
        }

        // ---- Commands

        public string StartRun(int startWave)
        {
            if (!ZNet.instance || !ZNetScene.instance) return "Load a world first.";
            if (!ZNet.instance.IsServer()) return "Only the host can start a run.";
            if (ZNet.instance.IsDedicated()) return "Runs on dedicated servers aren't supported yet. Host the world from your game.";

            Player player = Player.m_localPlayer;
            if (!player) return "You need to be in a world to start a run.";
            if (player.IsDead()) return "You can't start a run while dead.";
            if (IsActive) return $"A run is already on (wave {Wave}). Type 'arena stop' first.";

            ArenaSite found = ArenaSite.Find(player.transform.position);
            if (found == null) return $"No arena within {ArenaBuilder.SearchRadius:0} m. Build one with: arena build";

            GauntletPlayers.Collect(players);
            List<GauntletPlayer> joining = players
                .Where(p => p.Alive && found.Contains(p.Position, JoinMargin))
                .ToList();
            if (joining.Count == 0) return "Nobody is in the arena. Everyone standing in it (or the armory) when the run starts takes part.";

            site = found;
            runId = rng.Next(1, int.MaxValue);
            Wave = Mathf.Max(1, startWave);
            Kills = 0;
            Paused = false;
            emptySeconds = 0f;
            lastDeathTime = float.NegativeInfinity;
            maintenanceTimer = 0f;
            bowGiven = false;

            fighters.Clear();
            foreach (GauntletPlayer p in joining)
            {
                if (fighters.Count >= site.Layout.Stations)
                {
                    GauntletPlayers.Message(p, MessageHud.MessageType.Center,
                        $"The armory only has {site.Layout.Stations} stations. You're watching this one.");
                    continue;
                }

                fighters.Add(new Fighter { PeerId = p.PeerId, Name = p.Name, Station = fighters.Count, WasAlive = true, InFight = true, Position = p.Position });
            }

            int bots = Mathf.Min(BotCount, site.Layout.Stations - fighters.Count);
            for (int b = 0; b < bots; b++)
            {
                fighters.Add(new Fighter
                {
                    IsBot = true,
                    Name = GauntletBot.Names[b % GauntletBot.Names.Length] + " (bot)",
                    Station = fighters.Count,
                    WasAlive = true,
                    InFight = true,
                });
            }

            List<string> missing = ArmoryStock.MissingItems();
            if (missing.Count > 0)
            {
                ArenaCommand.Print($"These armory items aren't in the game and will be skipped: {string.Join(", ", missing)}");
            }

            List<string> unrepairable = ArmoryStock.UnrepairableItems();
            if (unrepairable.Count > 0)
            {
                Jotunn.Logger.LogWarning($"No armory station can repair: {string.Join(", ", unrepairable)}");
            }

            GauntletBot.DespawnOthers(0);
            ArmoryStock.ClearStations(site);
            ArmoryStock.ClearChest(site);
            ArenaGate.Set(site.FindGate(), open: true, locked: false);
            Restock(cumulative: Wave > 1, spoils: false);
            SendToArmory();
            ReadyBots();
            BeginIntermission(GauntletConfig.FirstIntermission.Value);

            Announce($"The gauntlet begins! Gear up in the armory. Wave {Wave} in {Mathf.CeilToInt(PhaseTimer)}s.");
            string unplaced = BotCount > bots ? $" Only {bots} of {BotCount} bots fit: the armory has {site.Layout.Stations} stations." : "";
            return $"Run started at wave {Wave} with {fighters.Count} fighter(s): {FighterNames()}.{unplaced}";
        }

        /// <summary>How many bots join the next run.</summary>
        public string SetBots(string arg)
        {
            if (arg == null) return $"{BotCount} bot(s) join the next run. Change it with: arena bots <0-{ArenaLayout.MaxStations - 1}>";
            if (!int.TryParse(arg, out int count) || count < 0) return "Give a number of bots, like: arena bots 3";

            BotCount = Mathf.Min(count, ArenaLayout.MaxStations - 1);
            string when = IsActive ? " from the next run on" : " when you type 'arena start'";
            return BotCount == 0
                ? "No bots in the next run."
                : $"{BotCount} bot(s) will join{when}, one gear station each, so the arena needs a station for you and one per bot.";
        }

        public string StopRun()
        {
            if (!IsActive) return "No run is on.";
            End($"The gauntlet is over. You reached wave {Wave} with {Kills} kills.");
            return "Run stopped.";
        }

        /// <summary>Skip the intermission, or abandon the wave and go to the next one.</summary>
        public string Skip()
        {
            switch (Phase)
            {
                case RunPhase.Idle:
                    return "No run is on.";
                case RunPhase.Intermission:
                    PhaseTimer = 0f;
                    return $"Starting wave {Wave} now.";
                default:
                    DespawnAll();
                    queue.Clear();
                    int skipped = Wave;
                    NextRound($"Wave {skipped} skipped.");
                    return $"Skipped wave {skipped}.";
            }
        }

        public string Status()
        {
            if (!IsActive) return "No run is on. Stand in the arena with everyone who's playing and type: arena start";
            string plan = CurrentPlan != null && Phase != RunPhase.Intermission
                ? $" [{CurrentPlan.Kind}, {CreatureCatalog.TierNames[CurrentPlan.Tier]}]"
                : "";
            string timer = Phase == RunPhase.Intermission ? $" {Mathf.CeilToInt(PhaseTimer)}s" : "";
            string paused = Paused ? " | PAUSED: the host is too far away to spawn" : "";
            string fighting = string.Join(", ", fighters.Select(f => f.Name + (f.InFight ? "" : " (out)")).ToArray());
            return $"Wave {Wave}{plan} | {Phase}{timer}{paused} | alive {mobs.Count} | queued {queue.Count} | kills {Kills} | fighters: {fighting}";
        }

        /// <summary>What a wave would bring, for <c>arena plan</c>.</summary>
        public static string Preview(int wave, int playerCount)
        {
            WaveSettings settings = GauntletConfig.ToWaveSettings();
            WavePlan plan = WavePlanner.Plan(wave, Mathf.Max(1, playerCount), CreatureCatalog.Default.ToList(),
                CreatureCatalog.Bosses.ToList(), settings, new System.Random(wave));
            List<string> gear = ArmoryCatalog.GearFor(wave, settings.WavesPerTier);
            return WavePlanner.Describe(plan) + "\nArmory before it: " + (gear.Count > 0 ? string.Join(", ", gear) : "no new gear");
        }

        // ---- Loop

        private void Update()
        {
            if (!ZNet.instance || !ZNetScene.instance || ZDOMan.instance == null || !ZNet.instance.IsServer())
            {
                // Logged out or unloading. Leftover creatures are swept up next time.
                if (IsActive) ResetState();
                return;
            }

            float dt = Time.deltaTime;

            sweepTimer -= dt;
            if (sweepTimer <= 0f)
            {
                sweepTimer = SweepInterval;
                SweepOrphans();
            }

            if (!IsActive) return;

            maintenanceTimer -= dt;
            if (maintenanceTimer <= 0f)
            {
                maintenanceTimer = MaintenanceInterval;
                RefreshFighters();
                if (!IsActive) return;
                Maintain();
            }

            switch (Phase)
            {
                case RunPhase.Intermission:
                    PhaseTimer -= dt;
                    if (!warned && PhaseTimer <= WarningSeconds)
                    {
                        warned = true;
                        Announce($"Wave {Wave} in {Mathf.CeilToInt(WarningSeconds)} seconds! The gate shuts when it starts.");
                    }
                    if (PhaseTimer <= 0f) BeginWave();
                    break;

                case RunPhase.Spawning:
                    if (Paused) break;
                    spawnTimer -= dt;
                    if (spawnTimer <= 0f)
                    {
                        spawnTimer = Mathf.Max(0.1f, GauntletConfig.SpawnInterval.Value);
                        SpawnGroup();
                    }
                    if (queue.Count == 0) Phase = RunPhase.Fighting;
                    break;

                case RunPhase.Fighting:
                    if (queue.Count > 0) Phase = RunPhase.Spawning; // runaways sent back to the queue
                    else if (mobs.Count == 0) NextRound($"Wave {Wave} beaten!");
                    break;
            }
        }

        private void BeginIntermission(float seconds)
        {
            Phase = RunPhase.Intermission;
            PhaseTimer = Mathf.Max(0f, seconds);
            warned = PhaseTimer <= WarningSeconds + 2f;
        }

        private void BeginWave()
        {
            ArenaGate.Set(site.FindGate(), open: false, locked: true);
            SendOutOfArmory();
            foreach (Fighter bot in fighters.Where(f => f.IsBot)) GauntletBot.SetFighting(bot.Body, true);

            int count = Mathf.Max(1, fighters.Count(f => f.InFight));
            CurrentPlan = WavePlanner.Plan(Wave, count, CreatureCatalog.Default.ToList(), CreatureCatalog.Bosses.ToList(),
                GauntletConfig.ToWaveSettings(), rng);
            queue.Clear();
            foreach (SpawnOrder order in CurrentPlan.Orders) queue.Enqueue(order);

            spawnTimer = 0f;
            leaderAnnounced = false;
            Phase = RunPhase.Spawning;

            Jotunn.Logger.LogInfo($"{WavePlanner.Describe(CurrentPlan)} ({count} fighter(s): {FighterNames()})");

            string biome = CreatureCatalog.TierNames[CurrentPlan.Tier];
            if (CurrentPlan.Kind == WaveKind.Boss)
            {
                SpawnOrder boss = CurrentPlan.Orders.FirstOrDefault(o => o.Boss);
                Announce($"Wave {Wave}: {DisplayName(boss)} leads the {biome} horde!");
            }
            else
            {
                Announce($"Wave {Wave}: {biome}");
            }
        }

        private void SpawnGroup()
        {
            int room = Mathf.Max(1, GauntletConfig.MaxAlive.Value) - mobs.Count;
            int count = Mathf.Min(room, Mathf.Max(1, GauntletConfig.BatchSize.Value), queue.Count);
            if (count <= 0 || openPens.Count == 0) return;

            int pen = openPens[rng.Next(openPens.Count)];
            for (int i = 0; i < count; i++)
            {
                SpawnOrder order = queue.Dequeue();
                Vector3 position = order.Boss ? GauntletSpawner.BossPoint(site, pen) : GauntletSpawner.PenPoint(site, pen);
                Character character = GauntletSpawner.Spawn(order, position, runId);
                if (!character) continue;

                mobs.Add(new Mob { Id = character.m_nview.GetZDO().m_uid, Order = order });
                if (order.Boss && !leaderAnnounced)
                {
                    leaderAnnounced = true;
                    Announce($"{character.m_name} enters the arena with {Mathf.RoundToInt(character.GetHealthPercentage() * 100f)}% health!");
                }
            }
        }

        /// <summary>The next round: open the gate, restock, and count down.</summary>
        private void NextRound(string headline)
        {
            Wave++;
            ArenaGate.Set(site.FindGate(), open: true, locked: false);
            Restock(cumulative: false, spoils: true);
            ReadyBots();
            BeginIntermission(GauntletConfig.Intermission.Value);
            Announce($"{headline} The armory is open and restocked, with spoils in the chest. Wave {Wave} in {Mathf.CeilToInt(PhaseTimer)}s.");
        }

        /// <summary>
        /// Gear on the players' stations, food for everyone, spoils after a beaten wave. Bots take
        /// their gear straight off the rack, so their stations stay empty.
        /// </summary>
        private void Restock(bool cumulative, bool spoils)
        {
            List<int> stations = fighters.Where(f => !f.IsBot).Select(f => f.Station).ToList();
            string report = ArmoryStock.Restock(site, Wave, stations, fighters.Count, cumulative, spoils, ref bowGiven, rng,
                out List<string> gear);
            foreach (Fighter bot in fighters.Where(f => f.IsBot)) GauntletBot.AddGear(bot.Gear, gear);
            Jotunn.Logger.LogInfo(report);
        }

        /// <summary>
        /// Between waves every bot goes back to its station, healed, with its new gear. A bot that
        /// fell comes back, like a player running back from their bed.
        /// </summary>
        private void ReadyBots()
        {
            float health = GauntletBot.HealthFor(WavePlanner.TierFor(Wave, GauntletConfig.ToWaveSettings()));
            Quaternion facing = site.Rotation(Vector3.forward);
            foreach (Fighter bot in fighters.Where(f => f.IsBot))
            {
                Vector3 home = site.ToWorld(site.Layout.StationFronts[bot.Station] + Vector3.up * 0.2f);
                if (GauntletBot.IsAlive(bot.Body, out _))
                {
                    GauntletBot.Order(bot.Body, false, home, health, bot.Gear);
                    GauntletBot.Move(bot.Body, home, facing, heal: true);
                }
                else
                {
                    bot.Body = GauntletBot.Spawn(home, facing, runId, bot.Name, health, bot.Gear, rng);
                    if (bot.Body.IsNone()) Jotunn.Logger.LogWarning($"Couldn't make {bot.Name}: the bot prefab isn't registered.");
                }

                bot.Position = home;
                bot.WasAlive = !bot.Body.IsNone();
                bot.InFight = bot.WasAlive;
            }
        }

        /// <summary>
        /// Who's still in the fight (alive and inside the walls), deaths, whether the host is near
        /// enough to spawn, and the end of the run when nobody is left.
        /// </summary>
        private void RefreshFighters()
        {
            GauntletPlayers.Collect(players);
            foreach (Fighter f in fighters)
            {
                if (f.IsBot)
                {
                    bool alive = GauntletBot.IsAlive(f.Body, out Vector3 position);
                    if (alive) f.Position = position;
                    f.InFight = alive && site.Contains(f.Position, 3f);
                    if (f.WasAlive && !alive)
                    {
                        lastDeathTime = Time.time;
                        Announce($"{f.Name} has fallen! Back next round.");
                    }

                    f.WasAlive = alive;
                    continue;
                }

                bool found = false;
                foreach (GauntletPlayer p in players)
                {
                    if (p.PeerId != f.PeerId) continue;
                    found = true;
                    f.Position = p.Position;
                    f.InFight = p.Alive && site.Contains(p.Position, 3f);
                    if (f.WasAlive && !p.Alive)
                    {
                        lastDeathTime = Time.time;
                        Announce($"{f.Name} has fallen!");
                    }
                    f.WasAlive = p.Alive;
                }

                if (!found)
                {
                    if (f.InFight) Announce($"{f.Name} has left.");
                    f.InFight = false;
                    f.WasAlive = false;
                }
            }

            if (fighters.Any(f => f.InFight))
            {
                emptySeconds = 0f;
            }
            else
            {
                emptySeconds += MaintenanceInterval;
                if (emptySeconds >= GauntletConfig.WipeGraceSeconds.Value)
                {
                    bool wiped = Time.time - lastDeathTime < RecentDeathSeconds;
                    End(wiped
                        ? $"The arena claims you on wave {Wave}. {Kills} kills."
                        : $"Everyone has left the arena. The run ends on wave {Wave} with {Kills} kills.");
                    return;
                }
            }

            // New creatures can only be set up in the area the host's game simulates.
            Vector3 host = ZNet.instance.GetReferencePosition();
            openPens.Clear();
            for (int pen = 0; pen < site.Layout.SpawnPoints.Count; pen++)
            {
                if (ZNetScene.InActiveArea(site.ToWorld(site.Layout.SpawnPoints[pen]), host)) openPens.Add(pen);
            }

            bool paused = openPens.Count == 0;
            if (paused != Paused)
            {
                Paused = paused;
                Announce(paused ? "The gauntlet waits for the host to come back." : "The host is back. The gauntlet goes on!");
            }
        }

        /// <summary>Counts kills, sends runaways and frozen creatures back to the pens, and keeps the rest hunting.</summary>
        private void Maintain()
        {
            for (int i = mobs.Count - 1; i >= 0; i--)
            {
                Mob mob = mobs[i];
                ZDO zdo = ZDOMan.instance.GetZDO(mob.Id);
                if (zdo == null)
                {
                    mobs.RemoveAt(i);
                    Kills++;
                    continue;
                }

                mob.OutsideSeconds = site.Contains(zdo.GetPosition(), LeashMargin) ? 0f : mob.OutsideSeconds + MaintenanceInterval;
                mob.OwnerlessSeconds = zdo.HasOwner() ? 0f : mob.OwnerlessSeconds + MaintenanceInterval;
                if (mob.OutsideSeconds >= OutsideSeconds || mob.OwnerlessSeconds >= StuckSeconds)
                {
                    mobs.RemoveAt(i);
                    GauntletSpawner.Destroy(zdo);
                    queue.Enqueue(mob.Order);
                    continue;
                }

                ZNetView view = ZNetScene.instance.FindInstance(zdo);
                if (view && view.IsValid() && view.IsOwner()) GauntletSpawner.MakeHostile(view.GetComponent<Character>());
            }
        }

        /// <summary>Everyone into the armory, lined up between the gate and the table.</summary>
        private void SendToArmory()
        {
            Quaternion facing = site.Rotation(Vector3.forward);
            foreach (Fighter f in fighters)
            {
                if (f.IsBot) continue; // bots appear at their stations
                Vector3 local = site.Layout.ArmoryEntry + new Vector3(-3f + 2f * (f.Station % 4), 0.2f, 0f);
                Teleport(f, site.ToWorld(local), facing);
            }
        }

        /// <summary>Anyone still in the armory when the gate shuts is put out in front of it.</summary>
        private void SendOutOfArmory()
        {
            Quaternion facing = site.Rotation(Vector3.back);
            int n = 0;
            foreach (Fighter f in fighters)
            {
                if (!f.WasAlive || !site.InArmory(f.Position)) continue;
                Vector3 local = site.Layout.GateFront + new Vector3(-3f + 2f * (n++ % 4), 0.2f, 0f);
                Teleport(f, site.ToWorld(local), facing);
            }
        }

        private void Teleport(Fighter f, Vector3 position, Quaternion rotation)
        {
            if (f.IsBot) GauntletBot.Move(f.Body, position, rotation, heal: false);
            else GauntletPlayers.Teleport(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, position, rotation);
        }

        private void End(string message)
        {
            DespawnAll();
            foreach (Fighter bot in fighters.Where(f => f.IsBot)) GauntletBot.Despawn(bot.Body);
            if (site != null)
            {
                ArenaGate.Set(site.FindGate(), open: true, locked: false);
                ArmoryStock.ClearStations(site);
                ArmoryStock.ClearChest(site);
                ArmoryStock.RemoveLeftovers(site);
            }

            Announce(message);
            Jotunn.Logger.LogInfo($"Run ended at wave {Wave} with {Kills} kills.");
            ResetState();
        }

        private void ResetState()
        {
            Phase = RunPhase.Idle;
            CurrentPlan = null;
            Paused = false;
            queue.Clear();
            mobs.Clear();
            fighters.Clear();
            openPens.Clear();
            site = null;
            runId = 0;
        }

        private void DespawnAll()
        {
            if (ZDOMan.instance != null)
            {
                foreach (Mob mob in mobs) GauntletSpawner.Destroy(ZDOMan.instance.GetZDO(mob.Id));
            }
            mobs.Clear();
        }

        /// <summary>
        /// Cleans up after a run that didn't end properly (the host quit mid-wave): its creatures,
        /// and a gate left locked.
        /// </summary>
        private void SweepOrphans()
        {
            foreach (Character c in Character.GetAllCharacters().ToList())
            {
                if (!c || c.IsPlayer()) continue;
                int id = GauntletSpawner.GetRunId(c);
                if (id == 0 || (IsActive && id == runId)) continue;
                GauntletSpawner.Despawn(c.gameObject);
            }

            GauntletBot.DespawnOthers(IsActive ? runId : 0);

            if (IsActive) return;
            foreach (ZNetView nview in ZNetScene.instance.m_instances.Values)
            {
                if (!nview || !nview.IsValid() || !nview.GetZDO().GetBool(ArenaGate.LockedKey)) continue;
                Door gate = nview.GetComponent<Door>();
                if (gate) ArenaGate.Set(gate, open: true, locked: false);
            }
        }

        /// <summary>To the host and every player who's fighting or near the arena.</summary>
        private void Announce(string message)
        {
            GauntletPlayers.ShowLocal(MessageHud.MessageType.Center, message);

            float reach = site != null ? site.Radius + 30f : 0f;
            foreach (ZNetPeer peer in ZNet.instance.GetPeers())
            {
                if (!peer.IsReady()) continue;
                bool fighter = fighters.Any(f => f.PeerId == peer.m_uid);
                bool near = site != null && Vector3.Distance(peer.m_refPos, site.Center) <= reach;
                if (fighter || near) GauntletPlayers.MessagePeer(peer.m_uid, MessageHud.MessageType.Center, message);
            }

            Jotunn.Logger.LogInfo(GauntletPlayers.Localize(message));
        }

        private string FighterNames() =>
            fighters.Count == 0 ? "nobody" : string.Join(", ", fighters.Select(f => f.Name).ToArray());

        /// <summary>A creature's in-game name token (translated where it's shown), or its prefab name.</summary>
        private static string DisplayName(SpawnOrder order)
        {
            if (order == null) return "a boss";
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(order.Creature.Prefab) : null;
            Character character = prefab ? prefab.GetComponent<Character>() : null;
            return character ? character.m_name : order.Creature.Prefab;
        }
    }
}
