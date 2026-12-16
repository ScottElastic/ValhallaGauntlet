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
        Trial,
    }

    /// <summary>
    /// Runs the gauntlet on the host. The players standing in the arena when it starts are the
    /// fighters, one locker each; their own gear and skills are put aside for the run
    /// (<see cref="RunSnapshot"/>). Every round: an intermission in the armory (gate open,
    /// stations and table restocked), then the gate locks and a wave comes out of the pens, now
    /// and then with the fighters chained in pairs (harpooned, <see cref="GauntletChains"/>)
    /// or with a curse or two (<see cref="GauntletCurses"/>), or both. Beat it and
    /// the gate opens again. A fighter who falls respawns in the armory and waits there for the
    /// next intermission; the run ends when no fighter is left alive in the arena.
    /// Bots (<c>arena bots</c>) join as extra fighters, to try bigger runs alone.
    /// </summary>
    internal partial class GauntletRun : MonoBehaviour
    {
        public static GauntletRun Instance { get; private set; }

        private const float MaintenanceInterval = 1f;
        private const float TeleportRetrySeconds = 2.5f;
        private const float TeleportGiveUpSeconds = 20f;
        private const float TeleportArrivedDistance = 4f;
        private const float SweepInterval = 10f;
        private const float WarningSeconds = 10f;
        private const float StuckSeconds = 20f;
        private const float OutsideSeconds = 5f;
        private const float RecentDeathSeconds = 30f;
        private const float ChainResendSeconds = 5f;
        private const float CurseResendSeconds = 2f;

        /// <summary>Musical Chairs: the HUD counts down, and the announcement comes this long before a swap.</summary>
        private const float SwapWarningSeconds = 5f;

        /// <summary>Least time between two groups, so a group that dies at once doesn't bring the next straight away.</summary>
        private const float MinGroupGap = 4f;

        /// <summary>Most creatures that come out of one pen together; a bigger group uses more pens.</summary>
        private const int PerPen = 4;

        /// <summary>How far outside the walls a creature may stray (flyers, jumpers) before it's sent back.</summary>
        private const float LeashMargin = 6f;

        /// <summary>How far outside the walls players still join a starting run.</summary>
        private const float JoinMargin = 15f;

        /// <summary>
        /// A fighter found outside the walls, but no further than this, has gone over them (moon
        /// gravity, a yeet, a gale) and is put back in after this many maintenance ticks.
        /// </summary>
        private const float OverTheWallBand = 30f;
        private const int OverTheWallTicks = 2;

        public RunPhase Phase { get; private set; } = RunPhase.Idle;
        public int Wave { get; private set; }
        public WavePlan CurrentPlan { get; private set; }
        public float PhaseTimer { get; private set; }
        public int Kills { get; private set; }
        public bool Paused { get; private set; }
        public bool IsActive => Phase != RunPhase.Idle;
        /// <summary>The wave's own creatures still alive; creatures that joined on their own aren't counted.</summary>
        public int AliveCount => mobs.Count(m => !m.Joined);
        public int QueuedCount => queue.Count;

        /// <summary>Bots that join the next run, on top of the players in the arena. Not saved.</summary>
        public int BotCount { get; private set; }

        /// <summary>This run's difficulty, chosen when it starts.</summary>
        public Difficulty Difficulty { get; private set; }

        /// <summary>The coming wave's curses (<see cref="GauntletCurses"/>), rolled at the start of the intermission.</summary>
        public IReadOnlyList<Curse> NextCurses => nextCurses;

        /// <summary>This wave's curses, while it's on.</summary>
        public IReadOnlyList<Curse> ActiveCurses => activeCurses;

        /// <summary>This wave's fighters are chained.</summary>
        public bool Chained => chains.Count > 0;

        /// <summary>The coming wave is harpooned: its fighters will be chained. Rolled at the start of the intermission.</summary>
        public bool HarpoonNext => harpoonNext;

        private sealed class Fighter
        {
            public long PeerId;
            public string Name;
            public int Station;
            public bool InFight;
            public bool WasAlive;
            public int GalleryWave;
            public float MountRenewed, NextAim;
            public Vector3 Position;

            /// <summary>A player's character while it's alive.</summary>
            public ZDOID Character = ZDOID.None;

            public bool IsBot;

            /// <summary>The bot's body; none while it's dead.</summary>
            public ZDOID Body = ZDOID.None;

            public ZDOID Self => IsBot ? Body : Character;

            /// <summary>
            /// Where a player is being sent. The game turns a teleport down while another is under
            /// way or just after a respawn, so it's sent again until the player gets there.
            /// </summary>
            public Vector3? Destination;
            public Quaternion DestinationFacing;
            public float DestinationGiveUp;
            public float DestinationRetry;
            public float DestinationSent;

            /// <summary>Into the armory (true) or out of it (false): being there counts as arriving. Null: only the spot does.</summary>
            public bool? DestinationArmory;

            /// <summary>Maintenance ticks running they've been found just outside the walls: over them.</summary>
            public int OverTheWall;

            /// <summary>The path they chose for the run (<see cref="FighterPaths"/>): what the armory hands them, and which perks come more often. Bots are warriors.</summary>
            public int Path = FighterPaths.None;

            /// <summary>The last tier whose gear they've been given; -1 for none yet.</summary>
            public int GearTier = -1;

            /// <summary>What the bot has taken from the armory so far.</summary>
            public readonly List<string> Gear = new List<string>();

            /// <summary>A player's perks, picks and offer (<see cref="GauntletPerks"/>). Bots don't take perks.</summary>
            public readonly PerkSheet Perks = new PerkSheet();

            /// <summary>A player's ultimate (<see cref="GauntletUltimates"/>), or the ones on offer. Bots don't get one.</summary>
            public readonly UltimateSheet Ultimates = new UltimateSheet();
            public readonly UltimateSheet Second = new UltimateSheet();
            public UltimateSheet Choosing => Ultimates.Has ? Second : Ultimates;

            /// <summary>Where and when they last fell, for Hel's Bargain: they come back there, the first to fall first.</summary>
            public Vector3 FellAt;
            public float FellTime;

            /// <summary>Hel's Bargain let them go: when they respawn, they go back into the fight.</summary>
            public bool Reviving;

            // For the score at the end.
            public int Kills;
            public float Damage;
            public int Deaths;
        }

        private sealed class Mob
        {
            public ZDOID Id;

            /// <summary>What was spawned, to send it out again if it runs off. None for a creature that joined on its own.</summary>
            public SpawnOrder Order;

            /// <summary>
            /// Joined the wave on its own (see <see cref="AdoptStrays"/>): it fights for the wave and
            /// goes with it, but the wave doesn't wait for it and its death isn't a kill.
            /// </summary>
            public bool Joined => Order == null;
            public bool Moder => Order != null && Order.Boss && Order.Creature.Prefab == "Dragon";

            public float OwnerlessSeconds;
            public float OutsideSeconds;
            public float NextSpit, WarnedSpit;
        }

        private readonly List<Fighter> fighters = new List<Fighter>();
        private readonly List<Mob> mobs = new List<Mob>();
        private readonly Queue<SpawnOrder> queue = new Queue<SpawnOrder>();
        private readonly List<GauntletPlayer> players = new List<GauntletPlayer>();
        private readonly List<int> openPens = new List<int>();
        private readonly List<(ZDOID A, ZDOID B)> chains = new List<(ZDOID A, ZDOID B)>();
        private readonly List<Curse> nextCurses = new List<Curse>();
        private readonly List<Curse> activeCurses = new List<Curse>();

        /// <summary>Curses <c>arena curse</c> asked for, for the next wave that's rolled.</summary>
        private readonly List<Curse> forcedCurses = new List<Curse>();

        /// <summary><c>arena curse none</c> asked for the next wave that's rolled to get no curse from the dice.</summary>
        private bool cursesOff;

        private bool harpoonNext;

        /// <summary><c>arena chain</c> asked for the next wave that's rolled to be harpooned.</summary>
        private bool harpoonForced;

        /// <summary><c>arena chain none</c> asked for the next wave that's rolled not to be harpooned.</summary>
        private bool harpoonOff;

        /// <summary>The coming wave's traps through the break, then the wave's own (see <see cref="TrapPlan"/>).</summary>
        private readonly List<PlacedTrap> traps = new List<PlacedTrap>();

        /// <summary>Traps <c>arena trap</c> asked for, for the next wave that's rolled.</summary>
        private readonly List<TrapKind> forcedTraps = new List<TrapKind>();

        /// <summary><c>arena trap none</c> asked for the next wave that's rolled to get no traps from the dice.</summary>
        private bool trapsOff;

        /// <summary>Whether the traps hurt: from the wave's start, on <see cref="GauntletTraps.Now"/>.</summary>
        private bool trapsArmed;
        private double trapsArmedAt;
        private int trapTier;

        /// <summary>Changes whenever the traps do, so every game knows to build them again. 0 before the first.</summary>
        private int trapPlan;

        /// <summary>The last traps announced, so a break with the same traps as the wave before doesn't say it again.</summary>
        private string trapsAnnounced = "";

        private readonly System.Random rng = new System.Random();

        private ArenaSite site;
        private int runId;

        // A wave comes out in groups: the next when the arena has thinned out, or when the interval is up.
        private float groupTimer;
        private float sinceGroup;
        private int groupSize;
        private int nextGroupWhenLeft;
        private float maintenanceTimer;
        private float sweepTimer;
        private float emptySeconds;
        private float lastDeathTime = float.NegativeInfinity;
        private bool warned;
        private readonly HashSet<int> announcedBosses = new HashSet<int>();
        private int bossEntryPen = -1;
        private float chainResendTimer;
        private float curseResendTimer;

        /// <summary>Delicious: the fighter every creature wants.</summary>
        private ZDOID bait = ZDOID.None;

        private string baitName = "";

        /// <summary>Musical Chairs: seconds to the next swap.</summary>
        private float swapTimer;

        private bool swapWarned;
        private float runStarted;
        private int wavesBeaten;
        private int lastBeaten;

        /// <summary>For the results screen: bosses killed on beaten waves, curses on beaten waves (Harpooned counts) and secret rooms won.</summary>
        private int bossesBeaten, cursesSurvived, secretsWon;

        /// <summary>Only a run that started at wave 1 and skipped none can set the arena's record.</summary>
        private int startWave;
        private bool skipped;

        /// <summary>Fighters who have rung the ready bell this intermission.</summary>
        private readonly HashSet<Fighter> ready = new HashSet<Fighter>();

        /// <summary>Fighters have been told the run will end if nobody gets back into the arena.</summary>
        private bool emptyWarned;

        /// <summary>The coming wave is Blackout and the table has its torches.</summary>
        private bool torchesOut;

        private readonly CurseBallot curseBallot = new CurseBallot();
        private Curse? offeredCurse;
        private Curse? acceptedCurse;
        private int curseReward;
        private int ballotSequence;

        /// <summary>This wave was fought with its curse challenge on.</summary>
        private bool challengeTaken;

        /// <summary>This wave's fighters were chained when it started (the chains may have broken since).</summary>
        private bool waveHarpooned;

        /// <summary>The last perk offer's id; each new offer, any fighter's, gets the next.</summary>
        private int perkSequence;

        // The Golden Fuling: when in the wave it turns up (below 0, it doesn't), the creature, how
        // long it has left, where it was last seen, and who landed the killing blow.
        private float waveClock;
        private float fulingAt = -1f;
        private ZDOID fuling = ZDOID.None;
        private float fulingLeft;
        private bool fulingWarned;
        private Vector3 fulingSeen;
        private string fulingCatcher;

        private void Awake()
        {
            Instance = this;
        }

        // ---- Commands

        /// <param name="near">Where the run was asked for: the rune stone. Without it, the host's own player, from the console.</param>
        public string StartRun(int startWave, Difficulty? difficulty = null, Vector3? near = null)
        {
            if (!ZNet.instance || !ZNetScene.instance) return "Load a world first.";
            if (!RunHost.IsMe) return RunHost.OnDedicated ? "Start a run at the rune stone." : "Only the host can start a run.";

            Player player = Player.m_localPlayer;
            if (near == null)
            {
                if (!player) return "You need to be in a world to start a run.";
                if (player.IsDead()) return "You can't start a run while dead.";
            }

            if (IsActive) return $"A run is already on (wave {Wave}). Type 'arena stop' first.";

            ArenaSite found = ArenaSite.Find(near ?? player.transform.position);
            if (found == null) return $"No arena within {ArenaBuilder.SearchRadius:0} m. Build one with: arena build";
            if (!found.Playable) return ArenaBuilder.OutdatedLayout;

            GauntletPlayers.Collect(players);
            List<GauntletPlayer> joining = players
                .Where(p => p.Alive && found.Contains(p.Position, JoinMargin))
                .ToList();
            if (joining.Count == 0) return "Nobody is in the arena. Everyone standing in it (or the armory) when the run starts takes part.";

            site = found;
            runId = rng.Next(1, int.MaxValue);
            Difficulty = difficulty ?? GauntletConfig.DefaultDifficulty.Value;
            Wave = Mathf.Max(1, startWave);
            this.startWave = Wave;
            skipped = false;
            Kills = 0;
            runStarted = Time.time;
            wavesBeaten = 0;
            lastBeaten = 0;
            bossesBeaten = cursesSurvived = secretsWon = 0;
            Paused = false;
            emptySeconds = 0f;
            emptyWarned = false;
            lastDeathTime = float.NegativeInfinity;
            maintenanceTimer = 0f;

            foreach (Fighter seated in fighters) ReleaseMount(seated);
            fighters.Clear();
            foreach (GauntletPlayer p in joining)
            {
                if (fighters.Count >= site.Layout.Stations)
                {
                    GauntletPlayers.Message(p, MessageHud.MessageType.Center,
                        $"The armory only has {site.Layout.Stations} lockers. You're watching this one.");
                    continue;
                }

                fighters.Add(new Fighter
                {
                    PeerId = p.PeerId, Name = p.Name, Station = fighters.Count, WasAlive = true, InFight = true,
                    Position = p.Position, Character = p.Character,
                });
            }

            int bots = Mathf.Min(BotCount, site.Layout.Stations - fighters.Count);
            for (int b = 0; b < bots; b++)
            {
                fighters.Add(new Fighter
                {
                    IsBot = true,
                    Name = GauntletBot.Names[b % GauntletBot.Names.Length] + " (bot)",
                    Path = (int)FighterPaths.Default,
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
            ClearTrollDebris(); // Also recover an arena used before this cleanup existed.
            ArmoryStock.ClearStations(site);
            ArmoryStock.ClearChests(site);
            ArmoryStock.SetOwners(site, fighters.ToDictionary(f => f.Station, f => f.Name));
            int stale = ArmoryStock.RemoveLeftovers(site, runItems: true);
            if (stale > 0) Jotunn.Logger.LogInfo($"Cleared {stale} item(s) and tombstone(s) an earlier run left behind.");
            site.SetOutsideDoors(locked: true);
            site.SetInnerGate(open: true, locked: false);
            TakeIntoRun();
            ArmoryCatalog.BossMead bossMead = Restock(spoils: false);
            SendToArmory();
            ReadyBots();
            BeginIntermission(GauntletConfig.FirstIntermission.Value);
            RollNextWave();

            // A late start catches up on the picks the waves before it would have earned.
            int catchUp = PerksOn ? (Wave - 1) * Mathf.Max(0, GauntletConfig.PicksPerWave.Value) : 0;
            GrantPerks(catchUp, 0);
            bool ultimates = OfferUltimates();

            string mode = Difficulty == Difficulty.Normal ? "" : $" on {Difficulty.ToString().ToUpperInvariant()}";
            string perks = catchUp > 0 ? $" You start with {Picks(catchUp)} each." : "";
            Announce($"The gauntlet begins{mode}! Choose your path (warrior, archer or mage) with [{Ui.PerkPanel.KeyName}], gear up from your " +
                     $"wardrobe in the armory, and ring the bell by the gate when you're ready.{perks} " +
                     $"Wave {Wave} in {Mathf.CeilToInt(PhaseTimer)}s.");
            if (ultimates) AnnounceUltimates();
            AnnounceNextWave();
            AnnounceBossMead(bossMead);
            SendHud();
            string unplaced = BotCount > bots ? $" Only {bots} of {BotCount} bots fit: the armory has {site.Layout.Stations} lockers." : "";
            return $"Run started on {Difficulty} at wave {Wave} with {fighters.Count} fighter(s): {FighterNames()}.{unplaced}";
        }

        // ---- The rune stone and the ready bell (see ArenaProps)

        /// <summary>
        /// Someone used the rune stone: begin a run there, on the difficulty it shows; change that
        /// difficulty (the config's, shown on every game's stone); or end the run.
        /// </summary>
        /// <param name="difficulty">The difficulty a run starts on: on a dedicated server, the server's (null: this game's setting).</param>
        public void OnRuneStone(long sender, ArenaProps.StoneAction action, Vector3 at, Difficulty? difficulty = null)
        {
            if (!TryPropAsker(sender, at, ArenaLayout.RoleRuneStone, out GauntletPlayer who)) return;
            switch (action)
            {
                case ArenaProps.StoneAction.Start:
                    if (IsActive)
                    {
                        GauntletPlayers.Message(who, MessageHud.MessageType.Center, $"The gauntlet is already on: wave {Wave}.");
                        return;
                    }

                    string result = StartRun(1, difficulty, at);
                    Jotunn.Logger.LogInfo($"{who.Name} began a run at the rune stone: {result}");
                    if (!IsActive) GauntletPlayers.Message(who, MessageHud.MessageType.Center, result);
                    return;

                case ArenaProps.StoneAction.NextDifficulty:
                    if (IsActive) return;
                    GauntletPlayers.Message(who, MessageHud.MessageType.Center, CycleDifficulty());
                    return;

                case ArenaProps.StoneAction.End:
                    if (IsActive) End($"{who.Name} ended the gauntlet at the rune stone. You reached wave {Wave} with {Kills} kills.");
                    return;
            }
        }

        /// <summary>The rune stone's difficulty, one step on (and back round to Easy); says what it is now.</summary>
        internal static string CycleDifficulty()
        {
            Difficulty next = (Difficulty)(((int)GauntletConfig.DefaultDifficulty.Value + 1) % 3);
            GauntletConfig.DefaultDifficulty.Value = next;
            return $"The gauntlet will be {next.ToString().ToUpperInvariant()}. {ArenaCommand.DescribeDifficulty(next)}".TrimEnd();
        }

        /// <summary>
        /// Someone rang the ready bell. Everyone near hears it. Between waves, a fighter who rings it
        /// is ready; once every fighter who's alive is, the wave starts in <c>ReadySeconds</c>.
        /// </summary>
        public void OnBell(long sender, Vector3 at)
        {
            if (!TryPropAsker(sender, at, ArenaLayout.RoleBell, out GauntletPlayer who)) return;
            GauntletSounds.Broadcast(GauntletSound.Bell, at);
            if (!IsActive)
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center, "No run is on. Begin one at the rune stone on the other side of the gate.");
                return;
            }

            Fighter fighter = fighters.FirstOrDefault(f => !f.IsBot && f.PeerId == who.PeerId);
            if (fighter == null)
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center, "Only this run's fighters can call the next wave.");
                return;
            }

            if (Phase != RunPhase.Intermission) return;
            List<Fighter> needed = ReadyNeeded();
            if (!needed.Contains(fighter)) return;
            if (!FighterPaths.Valid(fighter.Path))
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center,
                    $"Choose your path first: warrior, archer or mage. Press [{Ui.PerkPanel.KeyName}], or type: arena path <name>");
                return;
            }

            if (!ready.Add(fighter))
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center,
                    $"You're ready. Waiting for the others: {ready.Count(needed.Contains)} of {needed.Count}.");
                return;
            }

            int count = ready.Count(needed.Contains);
            if (!TryStartReadyWave() && count < needed.Count)
            {
                Announce($"{fighter.Name} is ready ({count} of {needed.Count}). Ring the bell by the gate when you are.");
            }

            SendHud();
        }

        /// <summary>The fighters the bell waits for: the players who are alive. Bots are always ready.</summary>
        private List<Fighter> ReadyNeeded() => fighters.Where(f => !f.IsBot && f.WasAlive).ToList();

        /// <summary>Recheck the bell's quorum after a vote, death, disconnect or respawn.</summary>
        private bool TryStartReadyWave()
        {
            if (Phase != RunPhase.Intermission) return false;
            List<Fighter> needed = ReadyNeeded();
            if (needed.Count == 0 || !needed.All(ready.Contains)) return false;
            float seconds = Mathf.Max(0f, GauntletConfig.ReadySeconds.Value);
            if (PhaseTimer <= seconds) return true;
            PhaseTimer = seconds;
            warned = true;
            Announce($"Everyone's ready! Wave {Wave} in {Mathf.CeilToInt(PhaseTimer)}s.");
            return true;
        }

        /// <summary>Only a living player near the actual arena prop may operate it.</summary>
        private bool TryPropAsker(long sender, Vector3 at, string role, out GauntletPlayer who)
        {
            who = default;
            if (!ZNetScene.instance || ZRoutedRpc.instance == null) return false;
            bool local = sender == ZRoutedRpc.instance.m_id;
            GauntletPlayers.Collect(players);
            bool found = false;
            foreach (GauntletPlayer p in players)
            {
                if (!(local ? p.IsLocal : p.PeerId == sender)) continue;
                who = p;
                found = true;
                break;
            }

            // Include collider size and a little network movement in the reach allowance.
            if (!found || !who.Alive || !(Vector3.Distance(who.Position, at) <= 10f)) return false;
            foreach (ZNetView prop in ArenaBuilder.Within(at, 0.5f))
            {
                if (!ArenaPieces.IsArena(prop) || Vector3.Distance(prop.transform.position, at) > 0.5f) continue;
                ZDO zdo = prop.GetZDO();
                if (zdo.GetString(ArenaPieces.RoleKey) != role) continue;
                if (IsActive && (!site.FindRoles().TryGetValue(role, out ZNetView activeProp) || activeProp != prop)) continue;
                return true;
            }
            return false;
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
                : $"{BotCount} bot(s) will join{when}, one locker each, so the armory needs a locker for you and one per bot.";
        }

        /// <summary>
        /// <c>arena curse [name|random|none]</c>: curses
        /// the next wave, whatever the dice say, keeps the curses off it, or lists the curses.
        /// During an intermission the coming wave gets it straight away; otherwise the next wave
        /// that's rolled does.
        /// </summary>
        public string CurseNextWave(string arg)
        {
            if (string.IsNullOrEmpty(arg)) return CurseStatus();
            if (GauntletCurses.MeansHarpoon(arg)) return HarpoonNextWave(null);
            if (RunHost.CommandRefusal("curse a wave") is string no) return no;

            string typed = arg.ToLowerInvariant();
            bool intermission = Phase == RunPhase.Intermission;
            if (typed == "none" || typed == "clear" || typed == "off")
            {
                forcedCurses.Clear();
                if (!intermission)
                {
                    cursesOff = true;
                    return IsActive ? "The next wave won't be cursed." : "The first wave of the next run won't be cursed.";
                }

                CancelCurseVote();
                if (nextCurses.Count == 0)
                {
                    SendHud();
                    return $"Wave {Wave} isn't cursed; its optional vote is cancelled.";
                }
                nextCurses.Clear();
                Announce($"The curse on wave {Wave} is lifted.");
                SendHud();
                return $"Wave {Wave} is no longer cursed.";
            }

            Curse curse;
            if (typed == "random")
            {
                List<Curse> pool = GauntletCurses.All
                    .Where(c => !forcedCurses.Contains(c) && (!intermission || CanCurse(c, out _)))
                    .ToList();
                if (pool.Count == 0) return "Every curse that can go on the next wave is already on it.";
                curse = pool[rng.Next(pool.Count)];
            }
            else if (!GauntletCurses.TryParse(arg, out curse))
            {
                return $"There's no curse called '{arg}'. The curses: {GauntletCurses.Names()}.";
            }

            string name = GauntletCurses.Name(curse);
            if (!intermission)
            {
                forcedCurses.RemoveAll(c => SnowTracks.Conflicts(curse, c));
                if (!forcedCurses.Contains(curse)) forcedCurses.Add(curse);
                string two = GauntletCurses.NeedsTwo(curse) ? " It takes two fighters; bots count." : "";
                return IsActive
                    ? $"The next wave will be cursed with {name}.{two}"
                    : $"The first wave of the next run will be cursed with {name}.{two}";
            }

            if (nextCurses.Contains(curse)) return $"Wave {Wave} is already cursed with {name}.";
            if (!CanCurse(curse, out string why, forced: true)) return why;
            CancelCurseVote();
            nextCurses.RemoveAll(c => (GauntletCurses.IsWeather(curse) && GauntletCurses.IsWeather(c)) ||
                SnowTracks.Conflicts(curse, c));
            nextCurses.Add(curse);
            AnnounceCurses();
            HandOutTorches();
            SendHud();
            return $"Wave {Wave} is cursed: {GauntletCurses.List(nextCurses)}.";
        }

        /// <summary><c>arena curse</c> with nothing after it: the curses, the odds, and what's coming.</summary>
        private string CurseStatus()
        {
            var lines = new List<string>
            {
                $"Curses: {GauntletCurses.Names()}.",
                $"From wave {GauntletConfig.FirstCursedWave.Value}, a wave is cursed {GauntletConfig.CurseChance.Value:0%} of the time, " +
                $"with {GauntletConfig.DoubleCurseChance.Value:0%} base chance of a second curse, higher for environmental curses and after wave 20 ('8 - Curses' in the config).",
                $"Apart from the curses, from wave {GauntletConfig.FirstHarpoonedWave.Value} a wave is harpooned (fighters chained together in pairs) " +
                $"{GauntletConfig.HarpoonedChance.Value:0%} of the time ('7 - Harpooned'). 'arena chain' harpoons the next wave.",
            };
            List<Curse> off = GauntletCurses.All.Where(c => !GauntletConfig.CurseEnabled(c)).ToList();
            if (off.Count > 0) lines.Add($"Turned off in the config: {GauntletCurses.List(off)}.");
            if (activeCurses.Count > 0) lines.Add($"This wave: {GauntletCurses.List(activeCurses)}.");
            if (Phase == RunPhase.Intermission) lines.Add(nextCurses.Count > 0 ? $"Wave {Wave}: {GauntletCurses.List(nextCurses)}." : $"Wave {Wave} isn't cursed.");
            if (Phase == RunPhase.Intermission && harpoonNext) lines.Add($"Wave {Wave} is harpooned.");
            else if (harpoonForced) lines.Add("Asked for, for the next wave: harpooned.");
            else if (harpoonOff) lines.Add("Asked for, for the next wave: no harpoons.");
            if (forcedCurses.Count > 0) lines.Add($"Asked for, for the next wave: {GauntletCurses.List(forcedCurses)}{(cursesOff ? " and no other curse" : "")}.");
            else if (cursesOff) lines.Add("Asked for, for the next wave: no curse.");
            lines.Add("Curse the next wave with: arena curse <name|random|none>");
            return string.Join("\n", lines.ToArray());
        }

        /// <summary>
        /// <c>arena trap [name|random|none]</c>: puts a trap in the next wave, keeps the dice's
        /// traps off it, or lists the traps. During a break the coming wave gets it straight away;
        /// otherwise the next wave that's rolled does.
        /// </summary>
        public string TrapNextWave(string arg)
        {
            if (string.IsNullOrEmpty(arg)) return TrapStatus();
            if (RunHost.CommandRefusal("set the traps") is string no) return no;

            string typed = arg.Trim().ToLowerInvariant();
            bool intermission = Phase == RunPhase.Intermission;
            if (typed == "none" || typed == "clear" || typed == "off")
            {
                forcedTraps.Clear();
                if (!intermission)
                {
                    trapsOff = true;
                    return IsActive ? "The next wave won't have traps." : "The first wave of the next run won't have traps.";
                }

                if (traps.Count == 0) return $"Wave {Wave} has no traps.";
                ClearTraps();
                trapsAnnounced = "";
                Announce($"The traps are taken out of wave {Wave}.");
                return $"Wave {Wave} has no traps now.";
            }

            TrapKind kind;
            if (typed == "random") kind = TrapPlan.All[rng.Next(TrapPlan.All.Length)];
            else if (!TrapPlan.TryParse(arg, out kind)) return $"There's no trap called '{arg}'. The traps: {TrapPlan.Names}.";

            string name = TrapPlan.Name(kind);
            if (!intermission)
            {
                forcedTraps.Add(kind);
                return IsActive ? $"The next wave will have a {name}." : $"The first wave of the next run will have a {name}.";
            }

            if (!TrapPlan.TryAdd(traps, kind, rng)) return $"There's no room for another {name} in wave {Wave}.";
            NewTraps();
            trapsAnnounced = TrapPlan.Describe(traps);
            Announce($"A {name} is added to wave {Wave}: {TrapPlan.Blurb(kind)}.");
            return $"Wave {Wave}'s traps: {TrapPlan.Describe(traps)}.";
        }

        /// <summary><c>arena trap</c> with nothing after it: the traps, how many come, and what's coming.</summary>
        private string TrapStatus()
        {
            TrapSettings s = GauntletConfig.ToTrapSettings();
            var lines = new List<string>
            {
                "Traps: spike strips, fire vents, sweeping logs and lava pools. They hurt monsters and fighters alike.",
            };
            if (!s.Enabled)
            {
                lines.Add("They're off in the config ('13 - Traps'), but 'arena trap <name>' still puts one in.");
            }
            else
            {
                string spikes = s.SpikeStrips > 0 ? TrapPlan.Count(TrapKind.Spikes, s.SpikeStrips) : "no spike strips";
                string more = s.MaxTraps > 0
                    ? $", and {(s.NoLava ? "fire vents and sweeping logs" : "fire vents, sweeping logs and lava pools")}: one at first, " +
                      $"one more every {Mathf.Max(1, s.MoreEvery)} wave(s), up to {s.MaxTraps}"
                    : "";
                lines.Add($"From wave {s.FirstWave}: {spikes} on every wave{more} ('13 - Traps' in the config).");
            }

            if (traps.Count > 0) lines.Add(trapsArmed ? $"This wave: {TrapPlan.Describe(traps)}." : $"Wave {Wave}: {TrapPlan.Describe(traps)}.");
            else if (Phase == RunPhase.Intermission) lines.Add($"Wave {Wave} has no traps.");
            List<PlacedTrap> asked = forcedTraps.Select(k => new PlacedTrap(k, 0)).ToList();
            if (asked.Count > 0) lines.Add($"Asked for, for the next wave: {TrapPlan.Describe(asked)}{(trapsOff ? " and no other trap" : "")}.");
            else if (trapsOff) lines.Add("Asked for, for the next wave: no traps.");
            lines.Add("Add a trap to the next wave with: arena trap <spikes|vent|log|lava|random|none>");
            return string.Join("\n", lines.ToArray());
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
                case RunPhase.Trial:
                    FinishTrial(TrialResult.Cancelled);
                    return "Secret fight cancelled. No payout or penalty.";
                case RunPhase.Intermission:
                    PhaseTimer = 0f;
                    return $"Starting wave {Wave} now.";
                default:
                    DespawnAll();
                    queue.Clear();
                    skipped = true;
                    int wave = Wave;
                    NextRound($"Wave {wave} skipped.");
                    return $"Skipped wave {wave}. This run no longer counts for the arena's record.";
            }
        }

        public string Status()
        {
            if (!IsActive) return "No run is on. Stand in the arena with everyone who's playing and type: arena start";
            if (Phase == RunPhase.Trial) return $"{SecretTrial.Name(secretWave)} · {TrialStatus()} · Wave {Wave} on hold";
            string plan = CurrentPlan != null && Phase != RunPhase.Intermission
                ? $" [{WavePlanner.KindName(CurrentPlan.Kind)}, {WavePlanner.Biomes(CurrentPlan)}]"
                : "";
            string timer = Phase == RunPhase.Intermission ? $" {Mathf.CeilToInt(PhaseTimer)}s" : "";
            if (Chained) timer += " | HARPOONED";
            else if (harpoonNext && Phase == RunPhase.Intermission) timer += " | next wave harpooned";
            if (activeCurses.Count > 0) timer += $" | CURSED: {GauntletCurses.List(activeCurses)}";
            else if (nextCurses.Count > 0 && Phase == RunPhase.Intermission) timer += $" | next wave cursed: {GauntletCurses.List(nextCurses)}";
            if (!bait.IsNone()) timer += $" | delicious: {baitName}";
            if (traps.Count > 0) timer += trapsArmed ? $" | traps: {TrapPlan.Describe(traps)}" : $" | next wave's traps: {TrapPlan.Describe(traps)}";
            string paused = Paused ? " | PAUSED: the host is too far away to spawn" : "";
            if (queue.Count > 0 && Phase == RunPhase.Spawning) timer += $" | next group of {groupSize} within {Mathf.CeilToInt(Mathf.Max(0f, groupTimer))}s";
            string fighting = string.Join(", ", fighters.Select(f => f.Name + (f.InFight ? "" : " (out)")).ToArray());
            int joinedAlive = mobs.Count - AliveCount;
            string alive = joinedAlive > 0 ? $"{AliveCount} (+{joinedAlive} joined)" : $"{AliveCount}";
            string perks = PerksOn ? $" | perks: {PerkSummary()}" : "";
            string ultimates = UltimateSummary();
            if (ultimates.Length > 0) perks += $" | ultimates: {ultimates}";
            return $"Wave {Wave} ({Difficulty}){plan} | {Phase}{timer}{paused} | alive {alive} | queued {queue.Count} | kills {Kills} | fighters: {fighting}{perks}";
        }

        /// <summary>
        /// What a wave would bring, for <c>arena plan</c>, with <paramref name="playerCount"/>
        /// fighters of whom <paramref name="bots"/> are bots (the game doesn't count bots when it
        /// toughens monsters for a crowd, so bosses get the same extra health as in the run).
        /// </summary>
        public static string Preview(int wave, int playerCount, int bots, Difficulty difficulty)
        {
            WaveSettings settings = GauntletConfig.ToWaveSettings(difficulty);
            if (Instance && Instance.IsActive && Instance.Wave == wave && Instance.Phase == RunPhase.Intermission)
            {
                settings.ForcedTraits = GauntletCurses.Traits(Instance.NextCurses);
                settings.ExtraStars = GauntletCurses.ExtraStars(Instance.NextCurses);
            }
            int botsIn = Mathf.Clamp(bots, 0, Mathf.Max(1, playerCount) - 1);
            settings.UncountedFighters = botsIn + Mathf.Max(0, Mathf.Max(1, playerCount) - botsIn - CrowdLimit);
            WavePlan plan = WavePlanner.Plan(wave, Mathf.Max(1, playerCount), CreatureCatalog.Default.ToList(),
                CreatureCatalog.Bosses.ToList(), settings, new System.Random(wave));
            int group = GroupSizeFor(plan.Orders.Count);
            int groups = Mathf.CeilToInt(plan.Orders.Count / (float)group);
            int tier = WavePlanner.TierFor(wave, settings);
            bool newBiome = wave <= 1 || WavePlanner.TierFor(wave - 1, settings) != tier;
            string gear = newBiome ? "\n" + ArmoryCatalog.KitsText(tier) : " no new gear (each biome's comes before its first wave)";
            ArmoryCatalog.BossMead mead = ArmoryCatalog.BossMeadAhead(wave, settings, out int bossWave);
            string meadText = mead == null ? ""
                : bossWave == wave ? $"\nOn the table: a {mead.Name} ({mead.Prefab}) for each fighter, against {mead.Boss}."
                : $"\nOn the table, {GauntletConfig.BossMeadChance.Value:0%} of the time: a {mead.Name} ({mead.Prefab}) for each fighter, " +
                  $"against {mead.Boss} in wave {bossWave}.";
            return $"{difficulty}, {Mathf.Max(1, playerCount)} fighter(s): " + WavePlanner.Describe(plan) +
                   $"\nIn {groups} group(s) of up to {group}, at most {MaxAliveFor(Mathf.Max(1, playerCount))} in the arena at once." +
                   "\nArmory before it:" + gear + meadText;
        }

        /// <summary>A wave of <paramref name="creatures"/> split into <c>GroupsPerWave</c> groups, rounded up.</summary>
        private static int GroupSizeFor(int creatures) =>
            Mathf.Max(1, Mathf.CeilToInt(creatures / (float)Mathf.Max(1, GauntletConfig.GroupsPerWave.Value)));

        /// <summary>
        /// Most of a wave's own creatures out in the arena at once, with <paramref name="fighters"/>
        /// fighting it: <c>MaxAlive</c>, and <c>MaxAlivePerExtraFighter</c> more for each after the first.
        /// </summary>
        public static int MaxAliveFor(int fighters) =>
            Mathf.Max(1, GauntletConfig.MaxAlive.Value) +
            Mathf.Max(0, GauntletConfig.MaxAlivePerExtraFighter.Value) * Mathf.Max(0, fighters - 1);

        /// <summary>Most players the game counts when it makes monsters tougher for a crowd (5 unless something changed it).</summary>
        private static int CrowdLimit => Game.instance ? Mathf.Max(1, Game.instance.m_difficultyScaleMaxPlayers) : 5;

        /// <summary>
        /// Fighters in the fight that the game leaves out when it makes monsters tougher for a
        /// crowd: it counts players only, not bots, and no more than <see cref="CrowdLimit"/>.
        /// Bosses get more health for each (<c>BossHealthPerExtraFighter</c>).
        /// </summary>
        private int UncountedFighters()
        {
            int players = fighters.Count(f => f.InFight && !f.IsBot);
            int bots = fighters.Count(f => f.InFight && f.IsBot);
            return bots + Mathf.Max(0, players - CrowdLimit);
        }

        // ---- Loop

        private void Update()
        {
            RunHost.Update();
            if (!ZNet.instance || !ZNetScene.instance || ZDOMan.instance == null || !RunHost.IsMe)
            {
                // Logged out or unloading, or this game doesn't run the run. Leftover creatures are
                // swept up by the next run, or on a dedicated server where nobody leads, by the
                // players' games that have them.
                if (IsActive) ResetState();
                if (RunHost.Leaderless && ZNetScene.instance && ZDOMan.instance != null && (sweepTimer -= Time.deltaTime) <= 0f)
                {
                    sweepTimer = SweepInterval;
                    SweepOrphans();
                }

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
                site.SetOutsideDoors(locked: true);
                RefreshFighters();
                if (!IsActive) return;
                if (Phase == RunPhase.Trial) MaintainTrial();
                else Maintain();
                if (!IsActive) return;
                MaintainPerks();
                if (Chained) MaintainChains();
                if (activeCurses.Count > 0 && !Unbound) MaintainCurses();
                if (traps.Count > 0) SendTraps();
                SendHud();
            }

            if (Phase == RunPhase.Trial)
            {
                UpdateTrialClock(dt);
                return;
            }
            if (Phase == RunPhase.Spawning || Phase == RunPhase.Fighting) UpdateUltimates();

            switch (Phase)
            {
                case RunPhase.Intermission:
                    PhaseTimer -= dt;
                    if (PhaseTimer <= WarningSeconds) AssignMissingPaths();
                    if (!warned && PhaseTimer <= WarningSeconds)
                    {
                        warned = true;
                        Announce($"Wave {Wave} in {Mathf.CeilToInt(WarningSeconds)} seconds! The gate shuts when it starts.");
                    }
                    if (PhaseTimer <= 0f) BeginWave();
                    break;

                case RunPhase.Spawning:
                    if (Paused) break;
                    UpdateFuling(dt);
                    groupTimer -= dt;
                    sinceGroup += dt;
                    bool thinnedOut = sinceGroup >= MinGroupGap && AliveCount <= nextGroupWhenLeft;
                    if (groupTimer <= 0f || thinnedOut) SpawnGroup();
                    if (queue.Count == 0) Phase = RunPhase.Fighting;
                    break;

                case RunPhase.Fighting:
                    if (!Paused) UpdateFuling(dt);
                    if (queue.Count > 0)
                    {
                        Phase = RunPhase.Spawning; // runaways sent back to the queue
                    }
                    else if (AliveCount == 0)
                    {
                        DespawnAll(); // whatever joined the wave goes with it
                        wavesBeaten++;
                        lastBeaten = Wave;
                        bossesBeaten += CurrentPlan != null ? CurrentPlan.Orders.Count(o => o.Boss) : 0;
                        cursesSurvived += activeCurses.Count + (waveHarpooned ? 1 : 0);
                        GauntletSounds.Broadcast(GauntletSound.Victory, site.Center);
                        NextRound($"Wave {Wave} beaten!", beaten: true);
                    }

                    break;
            }
        }

        private void BeginIntermission(float seconds)
        {
            Phase = RunPhase.Intermission;
            PhaseTimer = Mathf.Max(0f, seconds);
            warned = PhaseTimer <= WarningSeconds + 2f;
            ready.Clear();
            torchesOut = false;
        }

        private void BeginWave()
        {
            ClosePortal();
            ResolveCurseVote();
            site.SetInnerGate(open: false, locked: true);
            GauntletSounds.Broadcast(GauntletSound.WarHorn, site.Center);
            SendOutOfArmory();
            RollFuling();
            foreach (Fighter bot in fighters.Where(f => f.IsBot)) GauntletBot.SetFighting(bot.Body, true);

            int count = Mathf.Max(1, fighters.Count(f => f.InFight));
            WaveSettings waveSettings = GauntletConfig.ToWaveSettings(Difficulty);
            waveSettings.ForcedTraits = GauntletCurses.Traits(nextCurses); // Includes the just-resolved curse vote.
            waveSettings.ExtraStars = GauntletCurses.ExtraStars(nextCurses);
            waveSettings.UncountedFighters = UncountedFighters();
            CurrentPlan = WavePlanner.Plan(Wave, count, CreatureCatalog.Default.ToList(), CreatureCatalog.Bosses.ToList(),
                waveSettings, rng);
            explosiveSources.Clear();
            queue.Clear();
            foreach (SpawnOrder order in CurrentPlan.Orders) queue.Enqueue(order);

            // The first group comes out at once; the next when the arena thins out, or the interval is up.
            groupSize = GroupSizeFor(CurrentPlan.Orders.Count);
            nextGroupWhenLeft = Mathf.FloorToInt(GauntletConfig.NextGroupWhenLeft.Value * groupSize);
            groupTimer = 0f;
            sinceGroup = MinGroupGap;
            announcedBosses.Clear();
            bossEntryPen = -1;
            Phase = RunPhase.Spawning;

            Jotunn.Logger.LogInfo($"{WavePlanner.Describe(CurrentPlan)} ({Difficulty}, sized for {count} fighter(s) in the fight, " +
                                  $"groups of {groupSize}, the next when {nextGroupWhenLeft} or fewer are left, at most {MaxAliveFor(count)} " +
                                  $"out at once, {waveSettings.UncountedFighters} fighter(s) the game doesn't count; run: {FighterNames()})");

            ArmTraps();
            SpawnWolves();
            string cursed = StartHarpoon() + StartCurses();
            string traits = MonsterTraits.Summary(CurrentPlan.Orders);
            if (traits.Length > 0) Announce($"Monster traits: {traits}. Look for the tags on their names.");
            challengeTaken = acceptedCurse.HasValue && activeCurses.Contains(acceptedCurse.Value);
            if (!challengeTaken) curseReward = 0;
            string biome = CreatureCatalog.TierNames[CurrentPlan.Tier];
            if (CurrentPlan.Kind == WaveKind.Boss)
            {
                SpawnOrder boss = CurrentPlan.Orders.FirstOrDefault(o => o.Boss);
                Announce(boss != null && boss.BossCount == 2
                    ? $"Wave {Wave}: TWIN BOSSES! Two {DisplayName(boss)} lead the {biome} horde, each at {boss.BossHealthFraction * 100f:0.#}% health!{cursed}"
                    : $"Wave {Wave}: {DisplayName(boss)} leads the {biome} horde!{cursed}");
            }
            else if (CurrentPlan.Kind == WaveKind.Ragnarok)
            {
                Announce($"Wave {Wave}: RAGNARÖK! {WavePlanner.Biomes(CurrentPlan)} fight together.{cursed}");
            }
            else
            {
                Announce($"Wave {Wave}: {biome}.{cursed}");
            }

            if (!bait.IsNone()) Announce($"{baitName} smells DELICIOUS! Every monster wants a bite.");

            SendHud();
        }

        // ---- What the next wave brings: the chains, curses

        /// <summary>The coming wave, rolled at the start of the intermission: harpooned or not, and its curses, each on its own dice.</summary>
        private void RollNextWave()
        {
            RollHarpoon();
            RollTraps();
            RollCurses();
            OfferCurseVote();
            HandOutTorches();
        }

        /// <summary>Blackout: a torch on the table for every fighter, once the coming wave is known to be dark.</summary>
        private void HandOutTorches()
        {
            if (torchesOut || Phase != RunPhase.Intermission ||
                (!nextCurses.Contains(Curse.Blackout) && offeredCurse != Curse.Blackout)) return;
            torchesOut = true;
            int placed = ArmoryStock.PutOnTableEnd(site, ArmoryCatalog.Torch, fighters.Count(f => !f.IsBot));
            Jotunn.Logger.LogInfo($"Blackout ahead: {placed} torch(es) on the table.");
        }

        // ---- The curse challenge: an extra curse the fighters can vote to take on, for coins and perk picks

        /// <summary>
        /// Who can vote on the challenge: the run's players who are alive at the arena (in it, the
        /// armory or near the walls). Bots don't vote.
        /// </summary>
        private IEnumerable<long> CurseVoters()
        {
            GauntletPlayers.Collect(players);
            return players.Where(p => p.Alive && site.Contains(p.Position, JoinMargin) &&
                fighters.Any(f => !f.IsBot && f.PeerId == p.PeerId)).Select(p => p.PeerId).ToArray();
        }

        /// <summary>A curse that could still go on the coming wave on top of what it has.</summary>
        private bool OfferStillValid(Curse curse) => !nextCurses.Contains(curse) && CanCurse(curse, out _) &&
            (!GauntletCurses.NeedsTwo(curse) || fighters.Count(f => f.WasAlive && !f.Self.IsNone()) >= 2);

        /// <summary>
        /// Between waves, from <c>CurseVoteFirstWave</c> on: one more curse the coming wave can
        /// take on, if more than half the voters agree at the rune stone. Abstaining is a no.
        /// It's announced with the rest of the coming wave (<see cref="AnnounceNextWave"/>).
        /// </summary>
        private void OfferCurseVote()
        {
            curseBallot.Clear();
            offeredCurse = acceptedCurse = null;
            curseReward = 0;
            if (!GauntletConfig.CurseVote.Value || Wave < GauntletConfig.CurseVoteFirstWave.Value) return;
            if (ChallengeCoins() <= 0 && ChallengePicks() <= 0) return;
            List<Curse> pool = GauntletCurses.All.Where(OfferStillValid).ToList();
            if (pool.Count == 0) return;
            offeredCurse = PickCurse(pool);
            curseBallot.Begin(++ballotSequence, CurseVoters());
        }

        /// <summary>Coins each player gets for beating the challenge: <c>ChallengeCoins</c>.</summary>
        private static int ChallengeCoins() => Mathf.Max(0, GauntletConfig.ChallengeCoins.Value);

        /// <summary>"10 coins and an extra perk pick each", for the challenge's announcements.</summary>
        private static string ChallengeRewardText(int coins)
        {
            int picks = ChallengePicks();
            string perks = picks <= 0 ? "" : picks == 1 ? "an extra perk pick" : $"{picks} extra perk picks";
            string both = coins > 0 && perks.Length > 0 ? $"{RunCoins.Text(coins)} and {perks}" : coins > 0 ? RunCoins.Text(coins) : perks;
            return both + " each";
        }

        private void AnnounceCurseVote()
        {
            if (!curseBallot.Open || !offeredCurse.HasValue) return;
            Curse curse = offeredCurse.Value;
            Announce($"CURSE CHALLENGE: take on {GauntletCurses.Name(curse).ToUpperInvariant()} as well ({GauntletCurses.Blurb(curse)}), " +
                     $"and beating the wave pays {ChallengeRewardText(ChallengeCoins())}. " +
                     "Vote at the rune stone: more than half of you must agree before the wave starts.");
        }

        /// <summary>Who can vote has changed (someone left, died or came back): their votes go with them.</summary>
        private void RefreshCurseVote()
        {
            if (!curseBallot.Open) return;
            curseBallot.Refresh(CurseVoters());
            if (!offeredCurse.HasValue || !OfferStillValid(offeredCurse.Value))
            {
                curseBallot.Clear();
                string name = offeredCurse.HasValue ? GauntletCurses.Name(offeredCurse.Value) : "The challenge";
                offeredCurse = null;
                Announce($"The curse challenge is off: {name} can't go on this wave any more.");
            }
        }

        /// <summary>The host cursed the coming wave by hand: no challenge on top.</summary>
        private void CancelCurseVote()
        {
            if (!curseBallot.Open) return;
            curseBallot.Clear();
            offeredCurse = null;
            Announce("The host changed the coming wave's curses, so the curse challenge is off.");
        }

        /// <summary>A fighter at the rune stone voted for the challenge, or took their vote back.</summary>
        public void OnCurseVote(long sender, int ballot, bool accept, Vector3 at)
        {
            if (Phase != RunPhase.Intermission || PhaseTimer <= 0f ||
                !TryPropAsker(sender, at, ArenaLayout.RoleRuneStone, out GauntletPlayer who)) return;
            RefreshCurseVote();
            if (!curseBallot.Vote(ballot, who.PeerId, accept)) return;

            int need = curseBallot.EligibleCount / 2 + 1;
            GauntletPlayers.Message(who, MessageHud.MessageType.Center,
                (accept ? "You're in for the curse challenge." : "You took your vote back.") +
                $" {curseBallot.YesCount} of {curseBallot.EligibleCount} for; it takes {need}.");
            if (accept && curseBallot.HasMajority && offeredCurse.HasValue)
            {
                Announce($"The curse challenge has its votes: wave {Wave} gets {GauntletCurses.Name(offeredCurse.Value)} too, " +
                         "unless someone takes their vote back before it starts.");
            }

            SendHud();
        }

        /// <summary>The wave starts: the vote closes, and a passed challenge's curse goes on with the others.</summary>
        private void ResolveCurseVote()
        {
            RefreshCurseVote();
            int votes = curseBallot.YesCount;
            bool passed = curseBallot.Close();
            if (!offeredCurse.HasValue) return;
            Curse curse = offeredCurse.Value;
            offeredCurse = null;
            if (passed)
            {
                acceptedCurse = curse;
                nextCurses.Add(curse);
                curseReward = ChallengeCoins();
                Announce($"Challenge accepted: {GauntletCurses.Name(curse)}! Beat this wave for {ChallengeRewardText(curseReward)}.");
            }
            else if (votes > 0)
            {
                Announce($"Not enough votes for the curse challenge: no {GauntletCurses.Name(curse)} this wave.");
            }
        }

        /// <summary>
        /// A beaten wave whose challenge was taken: its coins go to every player (the perk picks
        /// come with the wave's). Returns the end of the wave's announcement.
        /// </summary>
        private string PayCurseReward(int beatenWave)
        {
            int coins = curseReward;
            curseReward = 0; // Spent before anything else happens, so it's never paid twice.
            if (coins <= 0) return "";
            PayCoins(coins, " for the curse challenge");
            Jotunn.Logger.LogInfo($"Curse challenge beaten on wave {beatenWave}: {RunCoins.Text(coins)} each.");
            return $" Curse challenge beaten: {RunCoins.Text(coins)} each!";
        }

        /// <summary>Every player in the run gets <paramref name="coins"/> coins, the dead when they're back. Bots don't.</summary>
        private void PayCoins(int coins, string why)
        {
            if (coins <= 0) return;
            foreach (Fighter f in fighters.Where(f => !f.IsBot)) RunCoins.Give(Who(f), coins, why);
        }

        // ---- Perks: picked between waves, earned by beating waves (more for curses)

        private static bool PerksOn => GauntletConfig.Perks.Value;

        /// <summary>Extra perk picks each the curse challenge is worth.</summary>
        private static int ChallengePicks() => PerksOn ? Mathf.Max(0, GauntletConfig.ChallengePerkPicks.Value) : 0;

        private static string Picks(int count) => GauntletPerks.Picks(count);

        /// <summary>The tier a perk offer is made for: the coming wave's.</summary>
        private int PerkTier() => WavePlanner.TierFor(Wave, GauntletConfig.ToWaveSettings());

        private int NextPerkOffer() => ++perkSequence;

        /// <summary>What <paramref name="f"/>'s offers are rolled with now: the coming wave's tier, the tier odds for it, and their path.</summary>
        private PerkDice Dice(Fighter f) => new PerkDice
        {
            Tier = PerkTier(),
            Odds = GauntletPerks.OddsFor(Wave, GauntletConfig.TierOdds(late: false), GauntletConfig.TierOdds(late: true)),
            Rng = rng,
            NextId = NextPerkOffer,
            Path = f.Path,
            PathWeight = GauntletConfig.PathPerkWeight.Value,
        };

        /// <summary>
        /// Every player in the run gets <paramref name="picks"/> more, and <paramref name="boosted"/>
        /// picks whose offers come a tier better; bots don't take perks.
        /// </summary>
        private void GrantPerks(int picks, int boosted)
        {
            if (picks <= 0 && boosted <= 0) return;
            foreach (Fighter f in fighters.Where(f => !f.IsBot)) f.Perks.Grant(picks, boosted, Dice(f));
        }

        /// <summary>
        /// A beaten wave's perk picks: <c>PicksPerWave</c>, the curse challenge's if it was on, and
        /// for each of the wave's curses (Harpooned too) a <c>CursePerkChance</c> of one more.
        /// Counted before the curses lift. Returns the picks, and the part of the announcement that
        /// says what they were for. The challenge's picks are <paramref name="boosted"/>, with offers
        /// a tier better, and aren't among the picks returned.
        /// </summary>
        private int BeatenWavePicks(out string text, out int boosted)
        {
            text = "";
            boosted = 0;
            if (!PerksOn) return 0;
            int perWave = Mathf.Max(0, GauntletConfig.PicksPerWave.Value);
            int challenge = challengeTaken ? ChallengePicks() : 0;
            int curses = activeCurses.Count + (waveHarpooned ? 1 : 0);
            int lucky = 0;
            float chance = GauntletConfig.CursePerkChance.Value;
            for (int i = 0; i < curses; i++)
            {
                if (rng.NextDouble() < chance) lucky++;
            }

            int total = perWave + challenge + lucky;
            if (total <= 0) return 0;

            var why = new List<string>();
            if (challenge > 0) why.Add($"+{challenge} a tier better, for the curse challenge");
            if (lucky > 0) why.Add($"+{lucky} because the {(curses == 1 ? "curse" : "curses")} paid off");
            text = $" {Picks(total)} each" + (why.Count > 0 ? $" ({string.Join(", ", why.ToArray())})!" : ".");
            if (lucky > 0) Jotunn.Logger.LogInfo($"Wave {Wave}'s {curses} curse(s) paid off with {lucky} extra perk pick(s).");
            boosted = challenge;
            return total - challenge;
        }

        /// <summary>
        /// A player picked a perk from the panel (<see cref="Ui.PerkPanel"/>), between waves. A
        /// pick from an offer that has changed since, or with none left, is turned down; the HUD
        /// then brings the current offer.
        /// </summary>
        public void OnPerkPick(long sender, int offerId, int slot)
        {
            if (!IsActive || ZRoutedRpc.instance == null) return;
            long peer = sender == ZRoutedRpc.instance.m_id ? 0L : sender;
            Fighter f = fighters.FirstOrDefault(x => !x.IsBot && x.PeerId == peer);
            if (f == null) return;

            var who = new GauntletPlayer { PeerId = f.PeerId, Name = f.Name };
            if (Phase != RunPhase.Intermission)
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center, "Perks are picked between waves.");
                return;
            }

            if (f.Perks.Take(offerId, slot, Dice(f), out Perk perk))
            {
                int steps = f.Perks.Steps(perk);
                string more = f.Perks.Picks > 0 ? $" {Picks(f.Perks.Picks)} left." : "";
                GauntletPlayers.Message(who, MessageHud.MessageType.Center,
                    $"{GauntletPerks.Title(perk, steps)}: {GauntletPerks.Effect(perk, steps)}.{more}");
                Jotunn.Logger.LogInfo($"{f.Name} took {GauntletPerks.Title(perk, steps)}; perks: {GauntletPerks.List(f.Perks.AllSteps)}.");
            }

            SendHud();
        }

        /// <summary>This player's own perks, for their copy of the HUD; nothing for anyone who isn't fighting.</summary>
        private void FillPerks(HudState hud, long peer)
        {
            Fighter f = fighters.FirstOrDefault(x => !x.IsBot && x.PeerId == peer);
            hud.OptedIn = f != null && volunteers.Contains(f);
            FillUltimate(hud, f, Wave);
            hud.Path = f?.Path ?? FighterPaths.None;
            hud.SkillLevel = f != null ? SkillFor(Wave) : 0;
            if (f == null)
            {
                hud.PerkPicks = hud.PerkOfferId = 0;
                hud.PerkOffer = new int[0];
                hud.PerkSteps = new int[0];
                hud.PerkBoosted = false;
                return;
            }

            hud.PerkPicks = f.Perks.Picks;
            hud.PerkOfferId = f.Perks.OfferId;
            hud.PerkOffer = f.Perks.Offer.Select(p => (int)p).ToArray();
            hud.PerkSteps = f.Perks.AllSteps;
            hud.PerkBoosted = f.Perks.OfferBoosted;
        }

        /// <summary>Each player's perks, for <c>arena status</c> and the log.</summary>
        private string PerkSummary() =>
            string.Join("; ", fighters.Where(f => !f.IsBot)
                .Select(f => $"{f.Name}: {GauntletPerks.List(f.Perks.AllSteps)}" + (f.Perks.Picks > 0 ? $" ({Picks(f.Perks.Picks)} to spend)" : ""))
                .ToArray());

        /// <summary>
        /// <c>arena perk give &lt;name&gt;</c>: the host gives themselves a step of a perk outright,
        /// to try it without waiting for it to be offered. Doesn't cost a pick.
        /// </summary>
        public string GivePerk(string name)
        {
            if (RunHost.CommandRefusal("give perks") is string no) return no;
            if (!IsActive) return "Start a run first (arena start).";
            if (string.IsNullOrWhiteSpace(name) || !GauntletPerks.TryParse(name, out Perk perk))
                return $"Give which perk? One of: {string.Join(", ", GauntletPerks.All.Select(GauntletPerks.Name).ToArray())}.";
            Fighter f = fighters.FirstOrDefault(x => !x.IsBot && x.PeerId == 0L);
            if (f == null) return "You're not fighting in this run.";
            if (!f.Perks.Give(perk)) return $"You have all the {GauntletPerks.Name(perk)} you can take ({GauntletPerks.Roman(GauntletPerks.Cap(perk))}).";

            int steps = f.Perks.Steps(perk);
            Jotunn.Logger.LogInfo($"{f.Name} gave themselves {GauntletPerks.Title(perk, steps)}; perks: {GauntletPerks.List(f.Perks.AllSteps)}.");
            SendHud();
            return $"{GauntletPerks.Title(perk, steps)} ({GauntletPerks.TierName(GauntletPerks.Tier(perk))}): {GauntletPerks.Effect(perk, steps)}. " +
                   (perk == Perk.WolfPack ? "Wolves come with the next wave." : "");
        }

        // ---- The Golden Fuling

        /// <summary>Whether a Golden Fuling turns up in this wave, and when.</summary>
        private void RollFuling()
        {
            waveClock = 0f;
            fuling = ZDOID.None;
            fulingCatcher = null;
            bool turnsUp = Wave >= GauntletConfig.FirstGoldenFulingWave.Value && rng.NextDouble() < GauntletConfig.GoldenFulingChance.Value;
            fulingAt = turnsUp ? 8f + (float)rng.NextDouble() * 14f : -1f;
        }

        /// <summary>The wave's clock, for the Golden Fuling's entrance.</summary>
        private void UpdateFuling(float dt)
        {
            waveClock += dt;
            if (fulingAt < 0f || waveClock < fulingAt || openPens.Count == 0) return;
            fulingAt = -1f;

            int pen = openPens[rng.Next(openPens.Count)];
            Character c = GoldenFuling.Spawn(site, GauntletSpawner.BossPoint(site, pen), runId,
                WavePlanner.TierFor(Wave, GauntletConfig.ToWaveSettings()));
            if (!c) return;

            fuling = c.GetZDOID();
            fulingSeen = c.transform.position;
            fulingLeft = Mathf.Max(10f, GauntletConfig.GoldenFulingSeconds.Value);
            fulingWarned = false;
            GauntletSounds.Broadcast(GauntletSound.Coins, fulingSeen);
            Announce($"A GOLDEN FULING scurries into the arena! Catch it within {Mathf.RoundToInt(fulingLeft)} seconds and its hoard is yours!");
        }

        /// <summary>Once a second: the Golden Fuling caught, getting away, or gone.</summary>
        private void MaintainFuling()
        {
            if (fuling.IsNone() || ZDOMan.instance == null) return;
            ZDO zdo = ZDOMan.instance.GetZDO(fuling);
            if (zdo == null)
            {
                fuling = ZDOID.None;
                return;
            }

            if (zdo.GetFloat(ZDOVars.s_health, 1f) <= 0f)
            {
                RecordTreasureDeath(fuling, runId);
                return;
            }

            fulingSeen = zdo.GetPosition();
            fulingLeft -= MaintenanceInterval;
            if (!fulingWarned && fulingLeft <= 10f)
            {
                fulingWarned = true;
                Announce("The Golden Fuling is getting away!");
            }

            if (fulingLeft <= 0f) FulingEscapes("The Golden Fuling got away with its hoard!");
        }

        private void FulingCaught()
        {
            int coins = Mathf.Max(0, GauntletConfig.FulingCoins.Value);
            PayCoins(coins, " from the Golden Fuling's hoard");
            GauntletSounds.Broadcast(GauntletSound.Coins, fulingSeen);
            string who = string.IsNullOrEmpty(fulingCatcher) ? "You" : fulingCatcher;
            string hoard = coins > 0 ? $" Its hoard: {RunCoins.Text(coins)} each." : "";
            Announce($"{who} caught the Golden Fuling!{hoard}");
            Jotunn.Logger.LogInfo($"Golden Fuling caught by {who}: {RunCoins.Text(coins)} each.");
        }

        /// <summary>A confirmed runner death pays once, before wave cleanup can remove its body.</summary>
        public void RecordTreasureDeath(ZDOID victim, int run)
        {
            if (!IsActive || run != runId || fuling.IsNone() || victim != fuling) return;
            ZDO zdo = ZDOMan.instance?.GetZDO(fuling);
            if (zdo != null) fulingSeen = zdo.GetPosition();
            fuling = ZDOID.None;
            FulingCaught();
        }

        /// <summary>The Golden Fuling vanishes, if it's still about. <paramref name="message"/> is announced if it was.</summary>
        private void FulingEscapes(string message)
        {
            fulingAt = -1f;
            if (fuling.IsNone()) return;
            ZDO zdo = ZDOMan.instance?.GetZDO(fuling);
            if (zdo != null && zdo.GetFloat(ZDOVars.s_health, 1f) <= 0f)
            {
                RecordTreasureDeath(fuling, runId);
                return;
            }
            fuling = ZDOID.None;
            if (zdo == null) return;
            GauntletSounds.Broadcast(GauntletSound.Vanish, zdo.GetPosition() + Vector3.up);
            GauntletSpawner.Destroy(zdo);
            if (message != null) Announce(message);
        }

        /// <summary>The coming wave's chains and curses, as announced.</summary>
        private void AnnounceNextWave()
        {
            if (WavePlanner.KindFor(Wave, GauntletConfig.ToWaveSettings(Difficulty)) == WaveKind.Ragnarok)
                Announce($"Wave {Wave} is scheduled for RAGNARÖK: a horde from up to {GauntletConfig.RagnarokBiomes.Value} unlocked biomes!");
            if (harpoonNext) Announce(HarpoonAnnouncement());
            AnnounceTraps();
            AnnounceCurses();
            AnnounceCurseVote();
        }

        /// <summary>
        /// Whether the coming wave is harpooned: from <c>FirstHarpoonedWave</c> on the dice may say so,
        /// unless <c>arena chain none</c> kept them off, and <c>arena chain</c> may have asked. The
        /// chains take two fighters (bots count).
        /// </summary>
        private void RollHarpoon()
        {
            bool asked = harpoonForced;
            bool off = harpoonOff;
            harpoonForced = false;
            harpoonOff = false;
            harpoonNext = false;
            if (fighters.Count < 2)
            {
                if (asked) Announce("No harpoons this time: the chains take two fighters. Add a bot with 'arena bots 1' before the next run.");
                return;
            }

            harpoonNext = asked || (!off && Wave >= GauntletConfig.FirstHarpoonedWave.Value && rng.NextDouble() < GauntletConfig.HarpoonedChance.Value);
        }

        private string HarpoonAnnouncement() =>
            $"Wave {Wave} is HARPOONED: you'll be chained together in pairs!" +
            (GauntletConfig.Clothesline.Value ? " Run with the chain spread out and sweep it into monsters to knock them flat." : "");

        /// <summary>
        /// <c>arena chain [none]</c>: harpoons the next wave whatever the dice say, or keeps the
        /// harpoons off it. During an intermission the coming wave gets it straight away; otherwise
        /// the next wave that's rolled does.
        /// </summary>
        public string HarpoonNextWave(string arg)
        {
            if (RunHost.CommandRefusal("harpoon a wave") is string no) return no;
            bool intermission = Phase == RunPhase.Intermission;
            string typed = (arg ?? "").Trim().ToLowerInvariant();
            if (typed == "none" || typed == "off" || typed == "clear")
            {
                harpoonForced = false;
                if (!intermission)
                {
                    harpoonOff = true;
                    return IsActive ? "The next wave won't be harpooned." : "The first wave of the next run won't be harpooned.";
                }

                if (!harpoonNext) return $"Wave {Wave} isn't harpooned.";
                harpoonNext = false;
                Announce($"Wave {Wave} won't be harpooned after all.");
                SendHud();
                return $"Wave {Wave} is no longer harpooned.";
            }

            if (typed.Length > 0 && typed != "on") return "Use: arena chain (harpoon the next wave), or arena chain none.";
            if (!intermission)
            {
                harpoonForced = true;
                harpoonOff = false;
                return (IsActive ? "The next wave will be harpooned." : "The first wave of the next run will be harpooned.") + " It takes two fighters; bots count.";
            }

            if (harpoonNext) return $"Wave {Wave} is already harpooned.";
            if (fighters.Count < 2) return "The chains take two fighters. Add a bot with 'arena bots 1' before the next run.";
            harpoonNext = true;
            Announce(HarpoonAnnouncement());
            SendHud();
            return $"Wave {Wave} is harpooned.";
        }

        /// <summary>The wave starts: if it's harpooned, the chains go on. Returns the end of the wave's announcement.</summary>
        private string StartHarpoon()
        {
            bool on = harpoonNext && StartChains();
            if (harpoonNext && !on) Jotunn.Logger.LogInfo("Not enough fighters for the chains.");
            harpoonNext = false;
            waveHarpooned = on;
            return on ? " HARPOONED!" : "";
        }

        // ---- Curses

        /// <summary>
        /// The coming wave's curses: from <c>FirstCursedWave</c> on, the dice may curse it, and a
        /// cursed wave may get a second curse, unless <c>arena curse none</c> kept the dice off it.
        /// Whatever <c>arena curse</c> asked for is added.
        /// </summary>
        private void RollCurses()
        {
            nextCurses.Clear();
            bool dice = !cursesOff;
            cursesOff = false;
            if (dice && Wave >= GauntletConfig.FirstCursedWave.Value && rng.NextDouble() < GauntletConfig.CurseChance.Value)
            {
                AddRandomCurse();
                if (nextCurses.Count > 0 && rng.NextDouble() < WavePlanner.DoubleChance(Wave,
                    GauntletConfig.DoubleCurseChance.Value, GauntletCurses.Kind(nextCurses[0]) == 0)) AddRandomCurse();
            }

            foreach (Curse curse in forcedCurses)
            {
                if (nextCurses.Contains(curse)) continue;
                if (!CanCurse(curse, out string why, forced: true))
                {
                    Announce($"No {GauntletCurses.Name(curse)} this time: {why}");
                    continue;
                }

                nextCurses.RemoveAll(c => (GauntletCurses.IsWeather(curse) && GauntletCurses.IsWeather(c)) ||
                    SnowTracks.Conflicts(curse, c));
                nextCurses.Add(curse);
            }

            forcedCurses.Clear();
        }

        private Curse PickCurse(List<Curse> pool)
        {
            float weight = WavePlanner.HordeWeight(Wave);
            if (weight == 1f) return pool[rng.Next(pool.Count)];
            double roll = rng.NextDouble() * (pool.Count + (weight - 1f) * pool.Count(GauntletCurses.OnHorde));
            foreach (Curse curse in pool)
            {
                roll -= GauntletCurses.OnHorde(curse) ? weight : 1f;
                if (roll < 0) return curse;
            }
            return pool[pool.Count - 1];
        }

        private void AddRandomCurse()
        {
            List<Curse> pool = GauntletCurses.All.Where(c => !nextCurses.Contains(c) && CanCurse(c, out _)).ToList();
            if (pool.Count > 0) nextCurses.Add(PickCurse(pool));
        }

        /// <summary>
        /// Whether a curse can go on the coming wave: turned on in the config (unless asked for),
        /// two fighters for the curses that need them, one weather at most (one asked for
        /// replaces the other), and one curse on the horde at most, from <c>FirstHordeCurseWave</c>
        /// (asked for, any).
        /// </summary>
        private bool CanCurse(Curse curse, out string why, bool forced = false)
        {
            string name = GauntletCurses.Name(curse);
            why = null;
            if (!forced && !GauntletConfig.CurseEnabled(curse)) why = $"{name} is turned off in the config.";
            else if (GauntletCurses.NeedsTwo(curse) && fighters.Count < 2)
                why = $"{name} takes two fighters. Add a bot with 'arena bots 1' before the next run.";
            else if (!forced && nextCurses.Any(c => SnowTracks.Conflicts(curse, c)))
                why = "Snow cannot cover ice or lava.";
            else if (!forced && GauntletCurses.IsWeather(curse) && nextCurses.Any(GauntletCurses.IsWeather))
                why = "A wave has one weather at most.";
            else if (!forced && GauntletCurses.OnHorde(curse) && Wave < GauntletConfig.FirstHordeCurseWave.Value)
                why = $"Curses on the horde start at wave {GauntletConfig.FirstHordeCurseWave.Value}.";
            else if (!forced && GauntletCurses.OnHorde(curse) && nextCurses.Any(GauntletCurses.OnHorde))
                why = "A wave has one curse on the horde at most.";
            return why == null;
        }

        /// <summary>The coming wave's curses, if it has any, with what they do.</summary>
        private void AnnounceCurses()
        {
            if (nextCurses.Count > 0) Announce(GauntletCurses.Announcement(Wave, nextCurses));
        }

        /// <summary>The wave starts: its curses go on. Returns the end of the wave's announcement.</summary>
        private string StartCurses()
        {
            activeCurses.Clear();
            bait = ZDOID.None;
            baitName = "";
            var dropped = new List<string>();
            foreach (Curse curse in nextCurses)
            {
                if (StartCurse(curse)) activeCurses.Add(curse);
                else dropped.Add(GauntletCurses.Name(curse));
            }

            nextCurses.Clear();
            if (dropped.Count > 0) Jotunn.Logger.LogInfo($"Not enough fighters for: {string.Join(", ", dropped.ToArray())}.");
            if (activeCurses.Count == 0) return "";

            SendCurses();
            Jotunn.Logger.LogInfo($"Wave {Wave} is cursed: {GauntletCurses.List(activeCurses)}.");
            return $" CURSED: {GauntletCurses.List(activeCurses)}!";
        }

        private bool StartCurse(Curse curse)
        {
            switch (curse)
            {
                case Curse.Delicious:
                    return PickBait();
                case Curse.MusicalChairs:
                    swapTimer = MusicalChairsInterval;
                    swapWarned = false;
                    return fighters.Count(f => f.WasAlive && !f.Self.IsNone()) >= 2;
                default:
                    return true;
            }
        }

        private static float MusicalChairsInterval => Mathf.Max(10f, GauntletConfig.MusicalChairsSeconds.Value);

        /// <summary>The curses that need the host: a new bait when the old one falls, the swaps.</summary>
        private void MaintainCurses()
        {
            bool changed = false;
            if (activeCurses.Contains(Curse.Delicious))
            {
                Fighter current = fighters.FirstOrDefault(f => !bait.IsNone() && f.Self == bait);
                if (current == null || !current.WasAlive)
                {
                    string before = baitName;
                    changed = PickBait();
                    if (changed) Announce($"{(before.Length > 0 ? before + " is off the menu. " : "")}{baitName} smells DELICIOUS now!");
                    else if (!bait.IsNone())
                    {
                        bait = ZDOID.None;
                        baitName = "";
                        changed = true;
                    }
                }
            }

            if (activeCurses.Contains(Curse.MusicalChairs))
            {
                swapTimer -= MaintenanceInterval;
                bool company = fighters.Count(f => f.WasAlive && f.InFight) >= 2;
                if (!swapWarned && swapTimer <= SwapWarningSeconds && company)
                {
                    swapWarned = true;
                    Announce($"Musical chairs in {Mathf.CeilToInt(Mathf.Max(1f, swapTimer))}...");
                }

                if (swapTimer <= 0f)
                {
                    swapTimer = MusicalChairsInterval;
                    swapWarned = false;
                    SwapPlaces();
                }
            }

            curseResendTimer -= MaintenanceInterval;
            if (changed || curseResendTimer <= 0f) SendCurses();
        }

        /// <summary>Delicious: a fighter who's alive, picked at random, becomes every creature's favourite. False if there's none.</summary>
        private bool PickBait()
        {
            List<Fighter> alive = fighters.Where(f => f.WasAlive && !f.Self.IsNone() && f.Self != bait).ToList();
            if (alive.Count == 0) return false;
            Fighter pick = alive[rng.Next(alive.Count)];
            bait = pick.Self;
            baitName = pick.Name;
            return true;
        }

        /// <summary>
        /// Musical Chairs: every fighter in the arena takes the place of another, and nobody keeps
        /// their own. Those still on their way somewhere, and those waiting in the armory, sit it out.
        /// </summary>
        private void SwapPlaces()
        {
            List<Fighter> seated = fighters
                .Where(f => f.WasAlive && f.InFight && !f.Self.IsNone() && f.Destination == null)
                .OrderBy(_ => rng.Next())
                .ToList();
            if (seated.Count < 2) return;

            var spots = seated.Select(f => f.Position).ToList();
            for (int i = 0; i < seated.Count; i++)
            {
                Vector3 to = spots[(i + 1) % spots.Count] + Vector3.up * 0.3f;
                Vector3 look = site.Center - to;
                look.y = 0f;
                Quaternion facing = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : site.Facing;
                Teleport(seated[i], to, facing);
                seated[i].Position = to;
            }

            Announce("MUSICAL CHAIRS! Everyone swaps places!");
        }

        private void SendCurses()
        {
            curseResendTimer = CurseResendSeconds;
            if (site == null) return;
            List<Curse> on = CursesOn(); // none under the Rune of Unbinding
            GauntletCurses.Send(on, bait, site.Center);
        }

        /// <summary>The wave is over (or the run): its curses lift, chains and all.</summary>
        private void LiftCurses()
        {
            ReleaseChains();
            bool had = activeCurses.Count > 0;
            activeCurses.Clear();
            bait = ZDOID.None;
            baitName = "";
            if (had && site != null) GauntletCurses.Send(activeCurses, bait, site.Center);
        }

        // ---- Traps (see TrapPlan; every game draws them and makes them hurt, see TrapEffects)

        /// <summary>
        /// The coming wave's traps, rolled at the start of the break: they show, harmless, until
        /// the wave starts. <c>arena trap none</c> keeps the dice's off it; what <c>arena trap</c>
        /// asked for comes on top.
        /// </summary>
        private void RollTraps()
        {
            bool off = trapsOff;
            trapsOff = false;
            List<PlacedTrap> rolled = TrapPlan.Roll(Wave, GauntletConfig.ToTrapSettings(), forcedTraps, off, rng);
            forcedTraps.Clear();
            bool had = traps.Count > 0;
            traps.Clear();
            traps.AddRange(rolled);
            trapsArmed = false;
            trapTier = WavePlanner.TierFor(Wave, GauntletConfig.ToWaveSettings(Difficulty));
            if (traps.Count > 0 || had) NewTraps();
        }

        /// <summary>The traps are new: every game builds them again.</summary>
        private void NewTraps()
        {
            trapPlan = rng.Next(1, int.MaxValue);
            SendTraps();
        }

        private void SendTraps()
        {
            if (site != null) GauntletTraps.Send(site, traps, trapPlan, TrapsBite, trapsArmedAt, trapTier, GauntletConfig.TrapDamage.Value);
        }

        /// <summary>The wave starts: its traps work, after a few seconds' grace.</summary>
        private void ArmTraps()
        {
            if (traps.Count == 0) return;
            trapsArmed = true;
            trapsArmedAt = GauntletTraps.Now;
            if (CurrentPlan != null) trapTier = CurrentPlan.Tier;
            SendTraps();
            Jotunn.Logger.LogInfo($"Traps armed: {TrapPlan.Describe(traps)}, at tier {trapTier} x{GauntletConfig.TrapDamage.Value:0.##}.");
        }

        /// <summary>The run is over, or <c>arena trap none</c>: the traps go.</summary>
        private void ClearTraps()
        {
            bool had = traps.Count > 0;
            traps.Clear();
            trapsArmed = false;
            if (had) NewTraps();
        }

        /// <summary>The coming wave's traps, as announced: not again if they're what the last wave had.</summary>
        private void AnnounceTraps()
        {
            if (traps.Count == 0)
            {
                trapsAnnounced = "";
                return;
            }

            string described = TrapPlan.Describe(traps);
            if (described == trapsAnnounced) return;
            trapsAnnounced = described;
            Announce(TrapPlan.Announcement(Wave, traps));
        }

        // ---- Chains (harpooned waves)

        /// <summary>
        /// Chains the fighters who are alive in pairs, drawn afresh each harpooned wave; with an odd
        /// number, the last three in a line. False if there aren't two of them. (One long line of ten
        /// tore whoever was in the middle both ways.)
        /// </summary>
        private bool StartChains()
        {
            chains.Clear();
            List<ZDOID> bodies = fighters
                .Where(f => f.WasAlive && !f.Self.IsNone())
                .OrderBy(_ => rng.Next())
                .Select(f => f.Self)
                .ToList();
            for (int i = 0; i + 1 < bodies.Count; i += 2) chains.Add((bodies[i], bodies[i + 1]));
            if (bodies.Count >= 3 && bodies.Count % 2 == 1) chains.Add((bodies[bodies.Count - 2], bodies[bodies.Count - 1]));
            if (chains.Count == 0) return false;

            GauntletChains.Send(chains, GauntletConfig.ChainLength.Value);
            chainResendTimer = ChainResendSeconds;
            Jotunn.Logger.LogInfo($"Wave {Wave} is chained: {chains.Count} chain(s) of {GauntletConfig.ChainLength.Value:0.#} m.");
            return true;
        }

        /// <summary>A chain breaks when one end dies. Every game is reminded now and then, in case one missed it.</summary>
        private void MaintainChains()
        {
            int broken = chains.RemoveAll(c => !GauntletChains.Holds(c.A, c.B));
            chainResendTimer -= MaintenanceInterval;
            if (broken == 0 && chainResendTimer > 0f) return;

            chainResendTimer = ChainResendSeconds;
            if (chains.Count > 0) GauntletChains.Send(chains, GauntletConfig.ChainLength.Value);
            else GauntletChains.Clear();
        }

        private void ReleaseChains()
        {
            bool had = chains.Count > 0;
            chains.Clear();
            if (had) GauntletChains.Clear();
        }

        /// <summary>
        /// The next group of the wave out of the pens, up to four from each pen. With the arena at
        /// its limit (<see cref="MaxAliveFor"/> the fighters the wave was made for, counting only the
        /// wave's own creatures) it waits for room; the next group's countdown starts now.
        /// </summary>
        private void SpawnGroup()
        {
            int room = MaxAliveFor(CurrentPlan != null ? CurrentPlan.Players : 1) - AliveCount;
            int count = Mathf.Min(room, groupSize, queue.Count);
            if (count <= 0 || openPens.Count == 0) return;

            groupTimer = Mathf.Max(MinGroupGap, GauntletConfig.GroupInterval.Value);
            sinceGroup = 0f;
            int first = rng.Next(openPens.Count);
            for (int i = 0; i < count; i++)
            {
                int pen = openPens[(first + i / PerPen) % openPens.Count];
                SpawnOrder order = queue.Dequeue();
                if (order.Boss)
                {
                    if (bossEntryPen < 0) bossEntryPen = pen;
                    int entry = openPens.IndexOf(bossEntryPen);
                    if (entry < 0) entry = first; // The host may have moved since the first boss arrived.
                    pen = openPens[(entry + order.BossIndex * Mathf.Max(1, openPens.Count / 2)) % openPens.Count];
                }
                Vector3 position = order.Boss ? GauntletSpawner.BossPoint(site, pen) : GauntletSpawner.PenPoint(site, pen);
                if (order.Boss && order.BossCount == 2 && openPens.Count == 1)
                {
                    Vector3 tangent = Vector3.Cross(Vector3.up, (position - site.Center).normalized);
                    position += tangent * (order.BossIndex == 0 ? -3f : 3f);
                }
                Character character = GauntletSpawner.Spawn(order, position, runId);
                if (!character) continue;

                var mob = new Mob { Id = character.m_nview.GetZDO().m_uid, Order = order };
                if (mob.Moder) GauntletSpawner.BindModer(character.m_nview.GetZDO(), site);
                mobs.Add(mob);
                if ((order.Traits & MonsterTrait.Explosive) != 0)
                    explosiveSources[character.GetZDOID()] = order;
                if (order.Boss && announcedBosses.Add(order.BossIndex))
                {
                    string twin = order.BossCount == 2 ? $" (twin {order.BossIndex + 1} of 2)" : "";
                    Announce($"{character.m_name}{twin} enters the arena with {character.GetHealthPercentage() * 100f:0.#}% health!");
                }
            }
        }

        /// <summary>The next round: open the gate, restock, and count down.</summary>
        private void NextRound(string headline, bool beaten = false)
        {
            FulingEscapes("The Golden Fuling slipped away with the end of the wave.");
            // Before the curses lift: they count towards the picks.
            string perks = "";
            int boosted = 0;
            int picks = beaten ? BeatenWavePicks(out perks, out boosted) : 0;
            challengeTaken = waveHarpooned = false;
            Wave++;
            LiftCurses();
            site.SetInnerGate(open: true, locked: false);
            ArmoryCatalog.BossMead bossMead = Restock(spoils: true);
            string challenge = beaten ? PayCurseReward(Wave - 1) : "";
            curseReward = 0;
            ClearAllies();
            ClearUltimates();
            GrantPerks(picks, boosted); // offers for the coming wave's tier
            bool ultimates = OfferUltimates();
            ReadyBots();
            BeginIntermission(GauntletConfig.Intermission.Value);
            RollNextWave();
            string spoils = GauntletConfig.SpoilsPerPlayer.Value > 0 ? ", with spoils in your wardrobes" : "";
            Announce($"{headline}{challenge}{perks} The armory is open and restocked{spoils}. Wave {Wave} in {Mathf.CeilToInt(PhaseTimer)}s.");
            if (ultimates) AnnounceUltimates();
            AnnounceNextWave();
            AnnounceBossMead(bossMead);
            if (SecretTrial.Opens(Wave - 1, beaten)) OpenPortal(Wave - 1);
            SendHud();
        }

        /// <summary>
        /// Gear in the players' wardrobes, food for everyone, and after a beaten wave an even share
        /// of spoils in every player's wardrobe. A biome's gear comes all at once, before its first
        /// wave, for each fighter's path; a player who hasn't chosen theirs gets it when they do.
        /// Bots take their gear straight off the rack, so their wardrobes stay empty. Returns the
        /// mead against the boss ahead, if the table has one.
        /// </summary>
        private ArmoryCatalog.BossMead Restock(bool spoils)
        {
            int tier = PerkTier();
            var orders = new List<ArmoryStock.StationOrder>();
            foreach (Fighter f in fighters)
            {
                ArmoryStock.StationOrder order = Outfit(f, tier);
                if (order != null) orders.Add(order);
            }

            List<int> spoilsFor = spoils ? fighters.Where(f => !f.IsBot).Select(f => f.Station).ToList() : null;
            string report = ArmoryStock.Restock(site, Wave, orders, fighters.Count, spoilsFor, rng, out ArmoryCatalog.BossMead bossMead);
            Jotunn.Logger.LogInfo(report);
            return bossMead;
        }

        /// <summary>
        /// What a fighter's wardrobe gets now: the tier's gear for their path, if they haven't had
        /// it yet, and every intermission an archer's arrows and a mage's eitr food. A bot's gear
        /// goes straight to the bot. Null for a bot, or a player with no path yet.
        /// </summary>
        private ArmoryStock.StationOrder Outfit(Fighter f, int tier)
        {
            if (!FighterPaths.Valid(f.Path)) return null;
            var path = (FighterPath)f.Path;
            List<string> gear = new List<string>();
            if (f.GearTier < tier && tier <= ArmoryCatalog.MaxTier)
            {
                gear = ArmoryCatalog.Kit(path, tier, rng, out StaffElement? element);
                f.GearTier = tier;
                if (element.HasValue && !f.IsBot)
                {
                    GauntletPlayers.Message(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, MessageHud.MessageType.Center,
                        tier == 0 ? $"Your wardrobe holds a Rock Slinger and a {element.Value.ToString().ToLowerInvariant()} staff." :
                        $"The armory has a {element.Value.ToString().ToLowerInvariant()} staff for you this biome.");
                }
            }

            if (f.IsBot)
            {
                GauntletBot.AddGear(f.Gear, gear.Select(e => ArmoryCatalog.Prefab(e)));
                return null;
            }

            return new ArmoryStock.StationOrder
            {
                Station = f.Station,
                Gear = gear,
                Arrows = ArmoryCatalog.ArrowCount(path, GauntletConfig.Arrows.Value),
                EitrFood = path == FighterPath.Mage,
            };
        }

        /// <summary>Points out a mead against the boss ahead, so nobody misses it among the food.</summary>
        private void AnnounceBossMead(ArmoryCatalog.BossMead mead)
        {
            if (mead == null) return;
            ArmoryCatalog.BossMeadAhead(Wave, GauntletConfig.ToWaveSettings(), out int bossWave);
            string when = bossWave == Wave ? "this wave" : $"wave {bossWave}";
            Announce($"There's a {mead.Name} for each of you on the table: {mead.Boss} leads {when}.");
        }

        /// <summary>
        /// Between waves every bot goes back to its locker, healed, with its new gear. A bot that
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
        /// Who's still in the fight (alive and inside the walls, and out of the armory while a wave
        /// is on), deaths and respawns, whether the host is near enough to spawn, and the end of
        /// the run when nobody is left.
        /// </summary>
        private void RefreshFighters()
        {
            GauntletPlayers.Collect(players);
            bool waveOn = Phase == RunPhase.Spawning || Phase == RunPhase.Fighting;
            foreach (Fighter f in fighters)
            {
                if (f.IsBot)
                {
                    bool alive = GauntletBot.IsAlive(f.Body, out Vector3 position);
                    if (alive) f.Position = position;
                    KeepInside(f, alive);
                    f.InFight = alive && site.Contains(f.Position, 3f);
                    if (f.WasAlive && !alive)
                    {
                        lastDeathTime = Time.time;
                        f.Deaths++;
                        Announce($"{f.Name} has fallen! Back next round.");
                    }

                    f.WasAlive = alive;
                    continue;
                }

                bool rejoined = !players.Any(p => p.PeerId == f.PeerId) && TryRejoin(f);
                bool found = false;
                foreach (GauntletPlayer p in players)
                {
                    if (p.PeerId != f.PeerId) continue;
                    found = true;
                    Vector3 before = f.Position;
                    f.Position = p.Position;
                    f.Character = p.Character;
                    if (f.WasAlive && !p.Alive)
                    {
                        // Where their body is, if it's still there to see; otherwise where they last stood.
                        f.FellAt = p.Character.IsNone() ? before : p.Position;
                        f.FellTime = Time.time;
                        f.GalleryWave = waveOn ? Wave : 0;
                        ready.Remove(f);
                        lastDeathTime = Time.time;
                        f.Deaths++;
                        Announce($"{f.Name} has fallen!");
                    }
                    else if (!f.WasAlive && p.Alive)
                    {
                        Respawned(f, waveOn, rejoined);
                    }

                    KeepInside(f, p.Alive);

                    // Waiting in the armory for the gate to open isn't fighting.
                    f.InFight = p.Alive && site.Contains(f.Position, 3f) && !(waveOn && site.InArmory(f.Position));
                    f.WasAlive = p.Alive;
                    KeepSending(f, p.Alive);
                }

                if (!found)
                {
                    ready.Remove(f);
                    ReleaseMount(f);
                    if (f.InFight) Announce($"{f.Name} has left.");
                    f.InFight = false;
                    f.WasAlive = false;
                }
            }

            if (Phase == RunPhase.Trial) return;
            if (secretWave != 0) volunteers.RemoveWhere(f => !AtPortal(f));
            TryStartReadyWave();

            if (fighters.Any(f => f.InFight))
            {
                emptySeconds = 0f;
                emptyWarned = false;
            }
            else
            {
                emptySeconds += MaintenanceInterval;
                WarnEmptyArena();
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

        /// <summary>
        /// A fighter found outside the walls but near them, <see cref="OverTheWallTicks"/> ticks
        /// running, went over them (moon gravity, a yeet, a gale): they're put back in, 4 m inside
        /// the wall they went over, facing the middle. Nobody leaves that way on purpose: the way
        /// out is the portal upstairs in the armory. A player already on their way somewhere is left be.
        /// </summary>
        private void KeepInside(Fighter f, bool alive)
        {
            bool over = alive && f.Destination == null && !site.Contains(f.Position, 1f) &&
                        site.Contains(f.Position, OverTheWallBand);
            f.OverTheWall = over ? f.OverTheWall + 1 : 0;
            if (f.OverTheWall < OverTheWallTicks) return;
            f.OverTheWall = 0;

            Vector3 middle = site.Center + Vector3.up * 0.3f;
            Vector3 spot = site.WallPoint(middle, f.Position - site.Center, 4f);
            Vector3 look = site.Center - spot;
            look.y = 0f;
            Quaternion facing = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : site.Rotation(Vector3.back);
            Teleport(f, spot, facing);
            if (!f.IsBot)
            {
                GauntletPlayers.Message(Who(f), MessageHud.MessageType.Center, "Over the wall? The gauntlet isn't done with you yet.");
            }

            Jotunn.Logger.LogInfo($"{f.Name} went over the arena's wall; put back in at {spot}.");
        }

        /// <summary>
        /// Nobody's in the arena and the run is counting down to its end. Fighters who are alive
        /// and outside the walls could still get back in, so they're told, once at the start and
        /// once near the end. A wipe, or fighters waiting behind the locked gate, gets no warning:
        /// nobody can do anything about it.
        /// </summary>
        private void WarnEmptyArena()
        {
            float grace = GauntletConfig.WipeGraceSeconds.Value;
            float left = grace - emptySeconds;
            if (left <= 0f) return;
            List<Fighter> outside = fighters.Where(f => !f.IsBot && f.WasAlive && !site.Contains(f.Position, 3f)).ToList();
            if (outside.Count == 0) return;

            bool first = !emptyWarned;
            bool last = left <= 5f && left + MaintenanceInterval > 5f && grace >= 8f;
            if (!first && !last) return;
            emptyWarned = true;

            string names = string.Join(" and ", outside.Select(f => f.Name).ToArray());
            Announce($"Nobody's in the arena! {names}, get back in: the gauntlet ends in {Mathf.CeilToInt(left)} seconds.");
        }

        // Last resort after two consecutive out-of-bounds reports. Move the same boss,
        // preserving both her health and her identity in a twin wave.
        private void RecoverModer(Mob mob, ZDO zdo)
        {
            Vector3 start = zdo.GetPosition();
            Vector3 offset = start - site.Center;
            offset.y = 0f;
            Vector3 direction = offset.sqrMagnitude > 0.01f ? offset.normalized :
                (mob.Order.BossIndex == 0 ? Vector3.right : Vector3.left);
            Vector3 safe = site.Center + direction * (FlightBoundary.Radius(site.Layout.Apothem, true) * 0.8f);
            safe.y += Mathf.Clamp(start.y - site.Center.y, 0.5f, site.Layout.WallHeight);
            ZNetView view = ZNetScene.instance.FindInstance(zdo);
            if (view && view.IsValid())
            {
                if (!view.IsOwner()) view.ClaimOwnership();
                view.transform.position = safe;
                Rigidbody body = view.GetComponent<Rigidbody>();
                if (body) { body.position = safe; body.linearVelocity = Vector3.zero; }
            }
            else zdo.SetOwner(ZDOMan.GetSessionID());
            zdo.SetPosition(safe);
            Jotunn.Logger.LogInfo($"Wave {Wave}: returned Moder {mob.Order.BossIndex + 1} of {mob.Order.BossCount} from {start} to {safe}.");
        }

        /// <summary>
        /// Counts kills, sends runaways and frozen creatures back to the pens, and keeps the rest
        /// hunting. Only the wave's own creatures count as kills: the Elder's roots die on their own.
        /// </summary>
        private void Maintain()
        {
            MaintainFuling();
            ClearTrollDebris();
            for (int i = mobs.Count - 1; i >= 0; i--)
            {
                Mob mob = mobs[i];
                ZDO zdo = ZDOMan.instance.GetZDO(mob.Id);
                if (zdo == null)
                {
                    mobs.RemoveAt(i);
                    if (!mob.Joined) Kills++;
                    continue;
                }

                bool outside = mob.Moder
                    ? FlightBoundary.Escaped(site.Layout.Apothem, site.Layout.WallHeight, zdo.GetPosition() - site.Center)
                    : !site.Contains(zdo.GetPosition(), LeashMargin);
                mob.OutsideSeconds = outside ? mob.OutsideSeconds + MaintenanceInterval : 0f;
                if (mob.Moder && mob.OutsideSeconds >= 2f && !zdo.GetBool(ZDOVars.s_dead) &&
                    zdo.GetFloat(ZDOVars.s_health, 1f) > 0f)
                {
                    RecoverModer(mob, zdo);
                    mob.OutsideSeconds = mob.OwnerlessSeconds = 0f;
                    continue;
                }
                mob.OwnerlessSeconds = zdo.HasOwner() ? 0f : mob.OwnerlessSeconds + MaintenanceInterval;
                if (mob.OutsideSeconds >= OutsideSeconds || mob.OwnerlessSeconds >= StuckSeconds)
                {
                    mobs.RemoveAt(i);
                    explosiveSources.Remove(mob.Id);
                    GauntletSpawner.Destroy(zdo);
                    if (!mob.Joined) queue.Enqueue(mob.Order);
                    continue;
                }

                ZNetView view = ZNetScene.instance.FindInstance(zdo);
                if (!view || !view.IsValid()) continue;
                Character creature = view.GetComponent<Character>();
                if (view.IsOwner()) GauntletSpawner.MakeHostile(creature);
                if (!mob.Joined && (mob.Order.Traits & MonsterTrait.Vomiting) != 0) TrySpit(mob, creature);
            }

            if (Phase == RunPhase.Spawning || Phase == RunPhase.Fighting) AdoptStrays();
        }

        /// <summary>
        /// Hostile creatures inside the walls that the run didn't spawn, like the roots the Elder
        /// raises or the ticks a Gjall spits out, join the wave: they follow the arena rules, fight
        /// alongside it and are cleared with it. They aren't counted, though: the wave is beaten
        /// when its own creatures are, and they aren't kills. Players' summons and tamed animals are
        /// left alone, and so is anything outside the walls, which the fighters couldn't reach.
        /// </summary>
        private void AdoptStrays()
        {
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!c || !c.m_nview || !c.m_nview.IsValid()) continue;
                if (c.IsPlayer() || c.IsDead() || c.IsTamed() || GauntletBot.IsBot(c)) continue;
                if (c.m_faction == Character.Faction.Players || !(c.GetBaseAI() is MonsterAI)) continue;
                if (GauntletSpawner.GetRunId(c) != 0 || !site.Contains(c.transform.position)) continue;

                GauntletSpawner.Adopt(c, runId);
                mobs.Add(new Mob { Id = c.m_nview.GetZDO().m_uid });
                Jotunn.Logger.LogInfo($"{Utils.GetPrefabName(c.gameObject)} joined wave {Wave}.");
            }
        }

        /// <summary>Each player's game puts their own gear and skills aside for the run, and raises their skills.</summary>
        private void TakeIntoRun()
        {
            foreach (Fighter f in fighters.Where(f => !f.IsBot))
            {
                GauntletPlayers.JoinRun(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, runId,
                    SkillFor(Wave), GauntletConfig.PutGearAside.Value);
            }
        }

        /// <summary>The run is over: every player gets back what was put aside (once they're alive, if they're dead).</summary>
        private void ReleaseFromRun()
        {
            SendGallery(ending: true);
            foreach (Fighter f in fighters.Where(f => !f.IsBot))
            {
                GauntletPlayers.LeaveRun(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, runId);
            }
        }

        /// <summary>Everyone into the armory, lined up between the gate and the table.</summary>
        private void SendToArmory()
        {
            foreach (Fighter f in fighters)
            {
                if (!f.IsBot) SendToArmory(f); // bots appear by their lockers
            }
        }

        private void SendToArmory(Fighter f)
        {
            Vector3 local = site.Layout.ArmoryEntry + new Vector3(-4f + 2f * (f.Station % 5), 0.2f, 1.5f * (f.Station / 5));
            f.Position = site.ToWorld(local);
            Teleport(f, f.Position, site.Rotation(Vector3.forward), toArmory: true);
        }

        /// <summary>
        /// A fighter who fell is back from their bed (or the world spawn): into the armory with them.
        /// During a wave they wait there behind the locked gate; their tombstone, with the run's gear
        /// they died with, is wherever they fell. One who dropped out and came back
        /// (<paramref name="rejoined"/>) goes there too.
        /// </summary>
        private void Respawned(Fighter f, bool waveOn, bool rejoined = false)
        {
            if (f.Reviving && !rejoined && Revive(f, waveOn)) return;
            f.Reviving = false;
            SendToArmory(f);
            string where = rejoined ? "Welcome back to the gauntlet! You're in the armory" : "Back in the armory";
            string after = rejoined ? "Your wardrobe restocks every round." : "Your tombstone is where you fell.";
            GauntletPlayers.Message(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, MessageHud.MessageType.Center,
                waveOn
                    ? $"{where}. The gate opens when the wave is beaten. {after}"
                    : $"{where}. Gear up! {after}");
            Jotunn.Logger.LogInfo($"{f.Name} {(rejoined ? "rejoined the run" : "respawned")} and was sent to the armory.");
        }

        /// <summary>
        /// A player who dropped out of the run (a lost connection, a crash) and is back in the
        /// world gets their place back: same station, their own gear put aside again (it came back
        /// to them when they logged in). Players are known by name across a reconnect, so it takes
        /// exactly one player of that name who isn't already fighting.
        /// </summary>
        private bool TryRejoin(Fighter f)
        {
            List<GauntletPlayer> back = players
                .Where(p => p.Alive && p.Name == f.Name && !fighters.Any(o => !o.IsBot && o.PeerId == p.PeerId))
                .ToList();
            if (back.Count != 1) return false;

            f.PeerId = back[0].PeerId;
            f.WasAlive = false;
            GauntletPlayers.JoinRun(back[0], runId, SkillFor(Wave), GauntletConfig.PutGearAside.Value);
            Announce($"{f.Name} is back in the gauntlet!");
            return true;
        }

        /// <summary>Anyone still in the armory when the gate shuts is put out in front of it.</summary>
        private void SendOutOfArmory()
        {
            Quaternion facing = site.Rotation(Vector3.back);
            int n = 0;
            foreach (Fighter f in fighters)
            {
                if (!f.WasAlive || !site.InArmory(f.Position)) continue;
                // Two rows of five, 2 m apart, the second further in: ten fighters don't land on each other.
                int spot = n++;
                Vector3 local = site.Layout.GateFront + new Vector3(-4f + 2f * (spot % 5), 0.2f, -2f * (spot / 5 % 2));
                Teleport(f, site.ToWorld(local), facing, toArmory: false);
            }
        }

        /// <param name="toArmory">Into the armory (true) or out of it (false): being there counts as arriving.</param>
        private void Teleport(Fighter f, Vector3 position, Quaternion rotation, bool? toArmory = null)
        {
            if (f.IsBot)
            {
                GauntletBot.Move(f.Body, position, rotation, heal: false);
                return;
            }

            f.Destination = position;
            f.DestinationFacing = rotation;
            f.DestinationArmory = toArmory;
            f.DestinationSent = Time.time;
            f.DestinationGiveUp = Time.time + TeleportGiveUpSeconds;
            f.DestinationRetry = Time.time + TeleportRetrySeconds;
            GauntletPlayers.Teleport(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, position, rotation);
        }

        /// <summary>
        /// Watches a player on their way somewhere, every maintenance tick: once they're seen there
        /// (or in, or out of, the armory, if that's what they were sent for), they're left to go
        /// where they like. Until then they're sent again now and then, until it's no use. Checking
        /// only now and then let a player who got there and ran on be sent back again and again.
        /// </summary>
        private void KeepSending(Fighter f, bool alive)
        {
            // Not in the tick that sent them: f.Position may be where they were sent, not where they are.
            if (f.Destination == null || Time.time - f.DestinationSent < MaintenanceInterval / 2f) return;
            Vector3 to = f.Destination.Value;
            if (!alive || Arrived(f, to))
            {
                f.Destination = null;
                return;
            }

            if (Time.time < f.DestinationRetry) return;
            if (Time.time >= f.DestinationGiveUp)
            {
                Jotunn.Logger.LogWarning($"Couldn't move {f.Name} to {to}: still at {f.Position}.");
                f.Destination = null;
                return;
            }

            f.DestinationRetry = Time.time + TeleportRetrySeconds;
            GauntletPlayers.Teleport(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, to, f.DestinationFacing);
        }

        private bool Arrived(Fighter f, Vector3 to) =>
            (Phase == RunPhase.Trial ? Vector3.Distance(f.Position, to) : Utils.DistanceXZ(f.Position, to)) < TeleportArrivedDistance ||
            (f.DestinationArmory.HasValue && site != null && site.InArmory(f.Position) == f.DestinationArmory.Value);

        private void End(string message)
        {
            if (Phase == RunPhase.Trial) ReturnFromTrial();
            DespawnAll();
            ClearAllies();
            FulingEscapes(null);
            LiftCurses();
            ClearTraps();
            foreach (Fighter bot in fighters.Where(f => f.IsBot)) GauntletBot.Despawn(bot.Body);
            if (site != null)
            {
                site.SetOutsideDoors(locked: false);
                site.SetInnerGate(open: true, locked: false);
                ArmoryStock.ClearStations(site);
                ArmoryStock.ClearChests(site);
                int left = ArmoryStock.RemoveLeftovers(site, runItems: true);
                Jotunn.Logger.LogInfo($"Cleared {left} item(s) and tombstone(s) the run left behind.");
            }

            ReleaseFromRun();
            Announce(message);
            Jotunn.Logger.LogInfo($"Run ended at wave {Wave} with {Kills} kills.");
            if (PerksOn && fighters.Any(f => !f.IsBot)) Jotunn.Logger.LogInfo($"Perks: {PerkSummary()}");

            // The HUD goes and the score comes up, for everyone who was in the run or watching.
            RunScore score = Score(message);
            var hidden = new HudState { Active = false };
            Ui.GauntletHud.Show(hidden);
            Ui.GauntletHud.ShowScore(score);
            foreach (long peer in ZRoutedRpc.instance != null ? Audience() : new List<long>())
            {
                ZRoutedRpc.instance.InvokeRoutedRPC(peer, Ui.GauntletHud.HudRpc, hidden.Write());
                ZRoutedRpc.instance.InvokeRoutedRPC(peer, Ui.GauntletHud.ScoreRpc, score.Write());
            }

            ResetState();
        }

        /// <summary>
        /// The run's score, and the arena's record: the highest wave beaten in it, kept on its
        /// table, which this run may have just beaten. A run that started past wave 1 or skipped
        /// a wave didn't fight its way there, so it can't set the record.
        /// </summary>
        private RunScore Score(string headline)
        {
            var score = new RunScore
            {
                Headline = headline,
                Difficulty = Difficulty,
                Wave = Wave,
                WavesBeaten = wavesBeaten,
                Seconds = Time.time - runStarted,
                Kills = Kills,
                LastBeaten = lastBeaten,
                Bosses = bossesBeaten,
                CursesSurvived = cursesSurvived,
                SecretsWon = secretsWon,
            };
            foreach (Fighter f in fighters)
            {
                score.Fighters.Add(new FighterScore { Name = f.Name, Bot = f.IsBot, Kills = f.Kills, Damage = f.Damage, Deaths = f.Deaths });
            }

            ZNetView table = site?.FindTable();
            if (table && table.IsValid())
            {
                ZDO zdo = table.GetZDO();
                GauntletScore.RecordKeys(Difficulty, out int waveKey, out int byKey);
                score.BestWave = zdo.GetInt(waveKey);
                score.BestBy = zdo.GetString(byKey);
                bool counts = startWave <= 1 && !skipped;
                if (!counts && lastBeaten > 0)
                {
                    score.Note = startWave > 1
                        ? $"Started at wave {startWave}, so this run doesn't count for the arena's record."
                        : "A wave was skipped, so this run doesn't count for the arena's record.";
                }

                if (counts && lastBeaten > score.BestWave)
                {
                    if (!table.IsOwner()) table.ClaimOwnership();
                    score.BestWave = lastBeaten;
                    score.BestBy = RecordHolders();
                    score.NewBest = true;
                    zdo.Set(waveKey, score.BestWave);
                    zdo.Set(byKey, score.BestBy);
                }
            }

            foreach (string line in score.Lines()) Jotunn.Logger.LogInfo(line);
            return score;
        }

        /// <summary>
        /// A hit on one of the run's creatures, measured by the game that owns it: credited to the
        /// fighter (player or bot) who landed it. Summons and anything else go uncredited.
        /// </summary>
        public void RecordHit(ZDOID attacker, ZDOID victim, int run, float damage, bool kill, Vector3 at, float maxHealth,
            bool canProc, float remainingHealth, bool canProcOnKill)
        {
            if (!IsActive || run != runId || attacker.IsNone() || replacedMonsters.Contains(victim)) return;
            Fighter fighter = fighters.FirstOrDefault(f => f.Self == attacker || f.Character == attacker);
            if (fighter == null) return;
            fighter.Damage += Mathf.Max(0f, damage);
            if (kill) fighter.Kills++;
            if (canProcOnKill && kill) OnPerkKill(fighter, victim, at, maxHealth);
            if (polymorphed.TryGetValue(victim, out PolymorphState form))
                form.HealthCeiling = Mathf.Min(form.HealthCeiling, remainingHealth);
            if (canProc && !kill && damage > 0f) OnControlHit(fighter, victim, remainingHealth, maxHealth);
            if (kill && !fuling.IsNone() && victim == fuling)
            {
                fulingCatcher = fighter.Name;
                RecordTreasureDeath(victim, run);
            }
        }

        /// <summary>The run as the HUD shows it, on the host's game and everyone else's in the run or watching it.</summary>
        private void SendHud()
        {
            if (!IsActive || site == null || ZRoutedRpc.instance == null) return;
            SendGallery();
            WaveSettings settings = GauntletConfig.ToWaveSettings();
            int tier = Mathf.Clamp(WavePlanner.TierFor(Wave, settings), 0, CreatureCatalog.TierNames.Length - 1);
            bool waveOn = Phase == RunPhase.Spawning || Phase == RunPhase.Fighting;
            var hud = new HudState
            {
                Active = true,
                Wave = Wave,
                Biome = ((waveOn && CurrentPlan != null ? CurrentPlan.Kind : WavePlanner.KindFor(Wave, settings)) == WaveKind.Ragnarok
                    ? "Ragnarök · " : "") + CreatureCatalog.TierNames[tier],
                Phase = Phase,
                SecondsLeft = PhaseTimer,
                MonstersLeft = AliveCount + queue.Count,
                MonstersTotal = waveOn && CurrentPlan != null ? CurrentPlan.Orders.Count : 0,
                Kills = Kills,
                Boss = WavePlanner.KindFor(Wave, settings) == WaveKind.Boss,
                Chained = Chained,
                HarpoonNext = !waveOn && harpoonNext,
                Curses = GauntletCurses.List(waveOn ? activeCurses : nextCurses) +
                         (waveOn && Unbound && activeCurses.Count > 0 ? $" (lifted {Mathf.CeilToInt(unboundUntil - Time.time)}s)" : ""),
                Bait = baitName,
                SwapSeconds = waveOn && activeCurses.Contains(Curse.MusicalChairs) ? Mathf.Max(0f, swapTimer) : -1f,
                Paused = Paused,
                InFight = fighters.Count(f => f.InFight),
                Fighters = fighters.Count,
                Difficulty = Difficulty,
                NextGroupSeconds = Phase == RunPhase.Spawning && queue.Count > 0 ? Mathf.Max(0f, groupTimer) : -1f,
                Tier = tier,
                Center = site.Center,
                SecretWave = secretWave,
                SecretStatus = TrialStatus(),
                Supplies = trial?.Display ?? 0,
            };

            if (Phase == RunPhase.Intermission)
            {
                RefreshCurseVote();
                hud.VoteId = curseBallot.Open ? curseBallot.Id : 0;
                hud.VoteCurse = offeredCurse.HasValue ? GauntletCurses.Name(offeredCurse.Value) : "";
                hud.VoteYes = curseBallot.YesCount;
                hud.VoteEligible = curseBallot.EligibleCount;
                List<Fighter> needed = ReadyNeeded();
                hud.ReadyNeeded = needed.Count;
                hud.Ready = ready.Count(needed.Contains);
            }

            // During a vote, what the challenge would pay; during its wave, what it will.
            hud.ChallengeReward = curseBallot.Open ? ChallengeCoins() : curseReward;
            hud.ChallengePicks = curseBallot.Open || (waveOn && challengeTaken) ? ChallengePicks() : 0;
            foreach (long peer in Audience())
            {
                hud.CanVote = curseBallot.CanVote(peer);
                hud.MyVote = curseBallot.IsYes(peer);
                FillPerks(hud, peer);
                ZRoutedRpc.instance.InvokeRoutedRPC(peer, Ui.GauntletHud.HudRpc, hud.Write());
            }
            hud.CanVote = curseBallot.CanVote(0L);
            hud.MyVote = curseBallot.IsYes(0L);
            FillPerks(hud, 0L);
            Ui.GauntletHud.Show(hud);
        }

        private void ResetState()
        {
            ClosePortal();
            explosiveSources.Clear();
            curseBallot.Clear();
            offeredCurse = acceptedCurse = null;
            curseReward = 0;
            challengeTaken = waveHarpooned = false; // perkSequence carries on, so a late pick from this run can't match the next's offers
            Phase = RunPhase.Idle;
            CurrentPlan = null;
            Paused = false;
            chains.Clear();
            harpoonNext = false;
            nextCurses.Clear();
            activeCurses.Clear();
            bait = ZDOID.None;
            baitName = "";
            traps.Clear();
            trapsArmed = false;
            trapsAnnounced = "";
            queue.Clear();
            mobs.Clear();
            allies.Clear();
            charmed.Clear();
            ClearUltimates();
            foreach (Fighter seated in fighters) ReleaseMount(seated);
            fighters.Clear();
            openPens.Clear();
            ready.Clear();
            emptyWarned = false;
            torchesOut = false;
            waveClock = 0f;
            fulingAt = -1f;
            fuling = ZDOID.None;
            fulingLeft = 0f;
            fulingWarned = false;
            fulingCatcher = null;
            site = null;
            runId = 0;
        }

        private static readonly HashSet<int> trollProps = new(TrollDebris.Prefabs.Select(p => p.GetStableHashCode()));
        private readonly List<ZNetView> debris = new();

        private void ClearTrollDebris()
        {
            if (site == null || !ZNetScene.instance || !RunHost.IsMe) return;
            debris.Clear();
            foreach (var pair in ZNetScene.instance.m_instances)
            {
                if (!trollProps.Contains(pair.Key.GetPrefab())) continue;
                ZNetView view = pair.Value;
                if (!view || !view.IsValid()) continue;
                Vector3 at = view.transform.position;
                if (TrollDebris.Remove(Utils.GetPrefabName(view.gameObject), site.Contains(at),
                    site.InArmory(at), at.y - site.Center.y)) debris.Add(view);
            }
            foreach (ZNetView view in debris)
                if (view && view.IsValid()) GauntletSpawner.Despawn(view.gameObject);
            if (debris.Count > 0) Jotunn.Logger.LogInfo($"Cleared {debris.Count} Gammeltroll remains or logs from the arena.");
            debris.Clear();
        }

        private void DespawnAll()
        {
            ClearTrollDebris();
            explosiveSources.Clear();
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
                int ally = AllyOf(c);
                if (ally != 0 && (!IsActive || ally != runId))
                {
                    GauntletSpawner.Despawn(c.gameObject); // an arena ally whose run is gone
                    continue;
                }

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
                if (gate) ArenaGate.Set(gate, open: !ArenaGate.IsOutside(gate), locked: false);
            }
        }

        /// <summary>To the host and every player who's fighting or near the arena.</summary>
        private void Announce(string message)
        {
            if (Phase == RunPhase.Intermission && message.Length >= 90)
            {
                GauntletPlayers.ShowBreakNotice(message);
                foreach (long peer in Audience())
                    ZRoutedRpc.instance?.InvokeRoutedRPC(peer, GauntletPlayers.BreakNoticeRpc, message);
            }
            else
            {
                GauntletPlayers.ShowLocal(MessageHud.MessageType.Center, message);
                foreach (long peer in Audience()) GauntletPlayers.MessagePeer(peer, MessageHud.MessageType.Center, message);
            }
            Jotunn.Logger.LogInfo(GauntletPlayers.Localize(message));
        }

        /// <summary>The other players who hear about the run: its fighters, and anyone near the arena.</summary>
        private List<long> Audience()
        {
            var peers = new List<long>();
            if (!ZNet.instance) return peers;
            float reach = site != null ? site.Radius + 30f : 0f;
            var others = new List<RunHost.Peer>();
            RunHost.Peers(others);
            foreach (RunHost.Peer peer in others)
            {
                bool fighter = fighters.Any(f => f.PeerId == peer.Uid);
                bool near = site != null && Vector3.Distance(peer.Position, site.Center) <= reach;
                if (fighter || near) peers.Add(peer.Uid);
            }

            return peers;
        }

        /// <summary>Who set a record, short enough for one line: "Testies and 3 bots".</summary>
        private string RecordHolders()
        {
            List<string> names = fighters.Where(f => !f.IsBot).Select(f => f.Name).ToList();
            int bots = fighters.Count(f => f.IsBot);
            if (bots > 0) names.Add(bots == 1 ? "1 bot" : $"{bots} bots");
            if (names.Count == 0) return "nobody";
            return names.Count == 1 ? names[0] : string.Join(", ", names.Take(names.Count - 1).ToArray()) + " and " + names.Last();
        }

        private string FighterNames() =>
            fighters.Count == 0 ? "nobody"
                : string.Join(", ", fighters.Select(f => FighterPaths.Valid(f.Path) ? $"{f.Name} ({FighterPaths.Name(f.Path).ToLowerInvariant()})" : f.Name).ToArray());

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
