using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Bots;

namespace ValhallaGauntlet.Run
{
    /// <summary>What the HUD shows: the host's view of the run, sent to everyone in it once a second.</summary>
    internal sealed class HudState
    {
        public bool Active;
        public int Wave;
        public string Biome = "";
        public RunPhase Phase;

        /// <summary>Seconds until the wave starts, in an intermission.</summary>
        public float SecondsLeft;

        /// <summary>Creatures alive or still to come out of the pens.</summary>
        public int MonstersLeft;

        public int MonstersTotal;
        public int Kills;
        public bool Boss;

        /// <summary>This wave's fighters are chained: it's harpooned.</summary>
        public bool Chained;

        /// <summary>In an intermission: the coming wave is harpooned.</summary>
        public bool HarpoonNext;

        /// <summary>The wave's curses during a wave, or the coming wave's in an intermission: "Hiccups + Yeet".</summary>
        public string Curses = "";

        /// <summary>Delicious: who every creature wants.</summary>
        public string Bait = "";

        /// <summary>Musical Chairs: seconds to the next swap; below 0, none.</summary>
        public float SwapSeconds = -1f;

        public bool Paused;

        /// <summary>Fighters alive in the arena, of all the run's fighters.</summary>
        public int InFight;

        public int Fighters;

        public Difficulty Difficulty = Difficulty.Normal;

        /// <summary>Seconds at most until the wave's next group comes out; below 0, no more to come.</summary>
        public float NextGroupSeconds = -1f;

        /// <summary>The wave's biome, as a tier (0 = the Meadows): picks the music.</summary>
        public int Tier;

        /// <summary>The arena's centre, so a game knows when its player is near it.</summary>
        public Vector3 Center;

        /// <summary>In an intermission: fighters who have rung the ready bell, and how many it takes.</summary>
        public int Ready;

        public int ReadyNeeded;

        public int VoteId;
        public string VoteCurse = "";
        public int VoteYes;
        public int VoteEligible;
        public bool CanVote;
        public bool MyVote;
        /// <summary>Coins each player gets for the curse challenge: on offer during the vote, then what its wave will pay.</summary>
        public int ChallengeReward;

        /// <summary>Extra perk picks each the curse challenge is worth, on offer or on, like <see cref="ChallengeReward"/>.</summary>
        public int ChallengePicks;

        // This player's perks (each game gets its own): picks not spent yet, the perks on offer
        // and the offer's id (0 for none), and every perk's steps by its number.
        public int PerkPicks;
        public int PerkOfferId;
        public int[] PerkOffer = new int[0];
        public int[] PerkSteps = new int[0];

        /// <summary>The offer was rolled for a curse challenge's pick: a tier better.</summary>
        public bool PerkBoosted;

        // This player's ultimate: the one chosen (or GauntletUltimates.None), the ones on offer
        // and the offer's id (0 for none), and whether it's been used this wave.
        public int Ultimate = GauntletUltimates.None;
        public int UltimateOfferId;
        public int[] UltimateOffer = new int[0];
        public bool UltimateUsed;
        public int SecondUltimate = GauntletUltimates.None;
        public bool SecondUsed;
        public int SecretWave, Supplies;
        public string SecretStatus = "";
        public bool OptedIn;

        /// <summary>This player's path for the run (<see cref="FighterPaths.None"/> until chosen).</summary>
        public int Path = FighterPaths.None;

        /// <summary>The level every fighter's skills are at for this wave; 0 leaves skills alone.</summary>
        public int SkillLevel;

        /// <summary>Steps this player has of a perk.</summary>
        public int Steps(Perk perk) => (int)perk < PerkSteps.Length ? PerkSteps[(int)perk] : 0;

        public ZPackage Write()
        {
            var pkg = new ZPackage();
            pkg.Write(Active);
            pkg.Write(Wave);
            pkg.Write(Biome ?? "");
            pkg.Write((int)Phase);
            pkg.Write(SecondsLeft);
            pkg.Write(MonstersLeft);
            pkg.Write(MonstersTotal);
            pkg.Write(Kills);
            pkg.Write(Boss);
            pkg.Write(Chained);
            pkg.Write(HarpoonNext);
            pkg.Write(Curses ?? "");
            pkg.Write(Bait ?? "");
            pkg.Write(SwapSeconds);
            pkg.Write(Paused);
            pkg.Write(InFight);
            pkg.Write(Fighters);
            pkg.Write((int)Difficulty);
            pkg.Write(NextGroupSeconds);
            pkg.Write(Tier);
            pkg.Write(Center);
            pkg.Write(Ready);
            pkg.Write(ReadyNeeded);
            pkg.Write(VoteId);
            pkg.Write(VoteCurse ?? "");
            pkg.Write(VoteYes);
            pkg.Write(VoteEligible);
            pkg.Write(CanVote);
            pkg.Write(MyVote);
            pkg.Write(ChallengeReward);
            pkg.Write(ChallengePicks);
            pkg.Write(PerkPicks);
            pkg.Write(PerkOfferId);
            WriteInts(pkg, PerkOffer);
            WriteInts(pkg, PerkSteps);
            pkg.Write(PerkBoosted);
            pkg.Write(Ultimate);
            pkg.Write(UltimateOfferId);
            WriteInts(pkg, UltimateOffer);
            pkg.Write(UltimateUsed);
            pkg.Write(SecondUltimate);
            pkg.Write(SecondUsed);
            pkg.Write(SecretWave);
            pkg.Write(Supplies);
            pkg.Write(SecretStatus);
            pkg.Write(OptedIn);
            pkg.Write(Path);
            pkg.Write(SkillLevel);
            return pkg;
        }

        public static HudState Read(ZPackage pkg)
        {
            HudState hud = ReadFixed(pkg);
            hud.ChallengePicks = pkg.ReadInt();
            hud.PerkPicks = pkg.ReadInt();
            hud.PerkOfferId = pkg.ReadInt();
            hud.PerkOffer = ReadInts(pkg);
            hud.PerkSteps = ReadInts(pkg);
            hud.PerkBoosted = pkg.ReadBool();
            hud.Ultimate = pkg.ReadInt();
            hud.UltimateOfferId = pkg.ReadInt();
            hud.UltimateOffer = ReadInts(pkg);
            hud.UltimateUsed = pkg.ReadBool();
            hud.SecondUltimate = pkg.ReadInt();
            hud.SecondUsed = pkg.ReadBool();
            hud.SecretWave = pkg.ReadInt();
            hud.Supplies = pkg.ReadInt();
            hud.SecretStatus = pkg.ReadString();
            hud.OptedIn = pkg.ReadBool();
            hud.Path = pkg.ReadInt();
            hud.SkillLevel = pkg.ReadInt();
            return hud;
        }

        private static void WriteInts(ZPackage pkg, int[] values)
        {
            values ??= new int[0];
            pkg.Write(values.Length);
            foreach (int v in values) pkg.Write(v);
        }

        private static int[] ReadInts(ZPackage pkg)
        {
            int count = Mathf.Clamp(pkg.ReadInt(), 0, 64);
            var values = new int[count];
            for (int i = 0; i < count; i++) values[i] = pkg.ReadInt();
            return values;
        }

        private static HudState ReadFixed(ZPackage pkg) => new HudState
        {
            Active = pkg.ReadBool(),
            Wave = pkg.ReadInt(),
            Biome = pkg.ReadString(),
            Phase = (RunPhase)pkg.ReadInt(),
            SecondsLeft = pkg.ReadSingle(),
            MonstersLeft = pkg.ReadInt(),
            MonstersTotal = pkg.ReadInt(),
            Kills = pkg.ReadInt(),
            Boss = pkg.ReadBool(),
            Chained = pkg.ReadBool(),
            HarpoonNext = pkg.ReadBool(),
            Curses = pkg.ReadString(),
            Bait = pkg.ReadString(),
            SwapSeconds = pkg.ReadSingle(),
            Paused = pkg.ReadBool(),
            InFight = pkg.ReadInt(),
            Fighters = pkg.ReadInt(),
            Difficulty = (Difficulty)pkg.ReadInt(),
            NextGroupSeconds = pkg.ReadSingle(),
            Tier = pkg.ReadInt(),
            Center = pkg.ReadVector3(),
            Ready = pkg.ReadInt(),
            ReadyNeeded = pkg.ReadInt(),
            VoteId = pkg.ReadInt(),
            VoteCurse = pkg.ReadString(),
            VoteYes = pkg.ReadInt(),
            VoteEligible = pkg.ReadInt(),
            CanVote = pkg.ReadBool(),
            MyVote = pkg.ReadBool(),
            ChallengeReward = pkg.ReadInt(),
        };
    }

    /// <summary>A fighter's line on the score screen.</summary>
    internal sealed class FighterScore
    {
        public string Name = "";
        public bool Bot;
        public int Kills;
        public float Damage;
        public int Deaths;
    }

    /// <summary>The end of a run, as everyone who took part sees it.</summary>
    internal sealed class RunScore
    {
        /// <summary>How it ended, as announced.</summary>
        public string Headline = "";

        /// <summary>The run's difficulty: each difficulty has its own record.</summary>
        public Difficulty Difficulty = Difficulty.Normal;

        /// <summary>The wave the run ended on.</summary>
        public int Wave;

        public int WavesBeaten;

        /// <summary>The highest wave this arena has seen beaten, this run included (0: none yet).</summary>
        public int BestWave;

        /// <summary>Who beat <see cref="BestWave"/>.</summary>
        public string BestBy = "";

        /// <summary>This run set <see cref="BestWave"/>.</summary>
        public bool NewBest;

        /// <summary>Why this run can't set the record, if it can't.</summary>
        public string Note = "";

        public float Seconds;
        public int Kills;
        public readonly List<FighterScore> Fighters = new List<FighterScore>();

        // Added in 1.6.1, after everything 1.6.0 sends, so the two still read each other's scores:
        // a 1.6.0 game stops before them, and a 1.6.1 game reading a 1.6.0 host's score finds none.

        /// <summary>Whether the host sent the results below (1.6.1 and later).</summary>
        public bool HasHighlights;

        /// <summary>The last wave the run beat (0: none).</summary>
        public int LastBeaten;

        /// <summary>Bosses killed on beaten waves (twins count as two).</summary>
        public int Bosses;

        /// <summary>Curses on the waves the run beat, added up.</summary>
        public int CursesSurvived;

        /// <summary>Secret portal rooms won.</summary>
        public int SecretsWon;

        public ZPackage Write()
        {
            var pkg = new ZPackage();
            pkg.Write(Headline ?? "");
            pkg.Write((int)Difficulty);
            pkg.Write(Wave);
            pkg.Write(WavesBeaten);
            pkg.Write(BestWave);
            pkg.Write(BestBy ?? "");
            pkg.Write(NewBest);
            pkg.Write(Note ?? "");
            pkg.Write(Seconds);
            pkg.Write(Kills);
            pkg.Write(Fighters.Count);
            foreach (FighterScore f in Fighters)
            {
                pkg.Write(f.Name ?? "");
                pkg.Write(f.Bot);
                pkg.Write(f.Kills);
                pkg.Write(f.Damage);
                pkg.Write(f.Deaths);
            }

            pkg.Write(LastBeaten);
            pkg.Write(Bosses);
            pkg.Write(CursesSurvived);
            pkg.Write(SecretsWon);
            return pkg;
        }

        public static RunScore Read(ZPackage pkg)
        {
            var score = new RunScore
            {
                Headline = pkg.ReadString(),
                Difficulty = (Difficulty)pkg.ReadInt(),
                Wave = pkg.ReadInt(),
                WavesBeaten = pkg.ReadInt(),
                BestWave = pkg.ReadInt(),
                BestBy = pkg.ReadString(),
                NewBest = pkg.ReadBool(),
                Note = pkg.ReadString(),
                Seconds = pkg.ReadSingle(),
                Kills = pkg.ReadInt(),
            };
            int count = pkg.ReadInt();
            for (int i = 0; i < count; i++)
            {
                score.Fighters.Add(new FighterScore
                {
                    Name = pkg.ReadString(),
                    Bot = pkg.ReadBool(),
                    Kills = pkg.ReadInt(),
                    Damage = pkg.ReadSingle(),
                    Deaths = pkg.ReadInt(),
                });
            }

            // Four ints a 1.6.1 host adds; a 1.6.0 host's score ends here.
            if (pkg.Size() - pkg.GetPos() >= 4 * sizeof(int))
            {
                score.HasHighlights = true;
                score.LastBeaten = pkg.ReadInt();
                score.Bosses = pkg.ReadInt();
                score.CursesSurvived = pkg.ReadInt();
                score.SecretsWon = pkg.ReadInt();
            }

            return score;
        }

        /// <summary>The awards on the results screen, worked out from the fighters' scores.</summary>
        public List<RunAward> Awards() =>
            RunHighlights.Awards(Fighters.Select(f => (f.Name ?? "", f.Bot, f.Kills, f.Damage, f.Deaths)).ToList());

        /// <summary>Who took part: "Solo", "3 Vikings", "2 Vikings + 1 bot".</summary>
        public string Party() => RunHighlights.Party(Fighters.Count(f => !f.Bot), Fighters.Count(f => f.Bot));

        /// <summary>The score as plain lines, for the console and the log.</summary>
        public IEnumerable<string> Lines()
        {
            bool normal = Difficulty == Difficulty.Normal;
            string mode = normal ? "" : $" on {Difficulty}";
            yield return $"{Headline} {(normal ? "" : $"{Difficulty}. ")}Waves beaten: {WavesBeaten}. Kills: {Kills}. Time: {Clock(Seconds)}.";
            if (NewBest) yield return $"New best for this arena{mode}: wave {BestWave}!";
            else if (BestWave > 0) yield return $"This arena's best{mode}: wave {BestWave} ({BestBy}).";
            if (!string.IsNullOrEmpty(Note)) yield return Note;
            if (HasHighlights)
                yield return $"Party: {Party()}. Bosses defeated: {Bosses}. Curses survived: {CursesSurvived}. Secret rooms won: {SecretsWon}.";
            foreach (RunAward award in Awards()) yield return $"  {award}";
            foreach (FighterScore f in Fighters)
            {
                yield return $"  {f.Name}: {f.Kills} kills, {f.Damage:0} damage, {f.Deaths} death(s)";
            }
        }

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }
    }

    /// <summary>
    /// Who hit what in a run. Damage is applied on the game that owns the creature (usually the
    /// host's), so that game measures each hit on an arena creature and tells the host: how much
    /// health it took, whose hit it was, and whether it was the killing blow.
    /// </summary>
    internal static class GauntletScore
    {
        public const string HitRpc = "ValhallaGauntlet_Hit";
        private const string TreasureDeathRpc = "ValhallaGauntlet_TreasureDeath";

        /// <summary>The highest wave beaten in an arena on Normal, kept on its table, and who beat it.</summary>
        private static readonly int BestWaveKey = "ValhallaGauntlet.BestWave".GetStableHashCode();

        private static readonly int BestByKey = "ValhallaGauntlet.BestBy".GetStableHashCode();

        /// <summary>
        /// Where an arena's table keeps the record for a difficulty. Normal's keys have no suffix:
        /// they're the ones arenas had before there were difficulties.
        /// </summary>
        public static void RecordKeys(Difficulty difficulty, out int waveKey, out int byKey)
        {
            if (difficulty == Difficulty.Normal)
            {
                waveKey = BestWaveKey;
                byKey = BestByKey;
                return;
            }

            waveKey = $"ValhallaGauntlet.BestWave.{difficulty}".GetStableHashCode();
            byKey = $"ValhallaGauntlet.BestBy.{difficulty}".GetStableHashCode();
        }

        /// <summary>Copies every difficulty's record from one table to another, for <c>arena rebuild</c>.</summary>
        public static Dictionary<Difficulty, (int Wave, string By)> ReadRecords(ZDO table)
        {
            var records = new Dictionary<Difficulty, (int, string)>();
            foreach (Difficulty d in System.Enum.GetValues(typeof(Difficulty)))
            {
                RecordKeys(d, out int waveKey, out int byKey);
                int wave = table.GetInt(waveKey);
                if (wave > 0) records[d] = (wave, table.GetString(byKey));
            }

            return records;
        }

        public static void WriteRecords(ZDO table, Dictionary<Difficulty, (int Wave, string By)> records)
        {
            if (records == null) return;
            foreach (KeyValuePair<Difficulty, (int Wave, string By)> record in records)
            {
                RecordKeys(record.Key, out int waveKey, out int byKey);
                table.Set(waveKey, record.Value.Wave);
                table.Set(byKey, record.Value.By ?? "");
            }
        }

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<ZPackage>(HitRpc, (sender, pkg) =>
            {
                if (!RunHost.IsMe || !GauntletRun.Instance) return;
                GauntletRun.Instance.RecordHit(pkg.ReadZDOID(), pkg.ReadZDOID(), pkg.ReadInt(), pkg.ReadSingle(), pkg.ReadBool(),
                    pkg.ReadVector3(), pkg.ReadSingle(), pkg.ReadBool(), pkg.ReadSingle(), pkg.ReadBool());
            });
            ZRoutedRpc.instance.Register<ZPackage>(TreasureDeathRpc, (sender, pkg) =>
            {
                ZNet net = ZNet.instance;
                if (!net || !RunHost.IsMe || !GauntletRun.Instance || !RunHost.Knows(sender)) return;
                ZDOID victim = pkg.ReadZDOID();
                int run = pkg.ReadInt();
                if (victim.IsNone() || run == 0) return;

                // The owner reports before destroying the creature, but its deletion can arrive
                // first. Check ownership while that evidence still exists; the run also accepts
                // only its exact outstanding runner and pays once.
                ZDO zdo = ZDOMan.instance?.GetZDO(victim);
                if (zdo != null && (zdo.GetOwner() != sender || zdo.GetInt(GauntletSpawner.RunKey) != run)) return;
                GauntletRun.Instance.RecordTreasureDeath(victim, run);
            });
        }

        /// <summary>A real runner death, including damage over time and environmental damage with no attacker.</summary>
        public static void ReportTreasureDeath(ZDOID victim, int run)
        {
            ZNet net = ZNet.instance;
            if (!net || victim.IsNone() || run == 0) return;
            if (RunHost.IsMe)
            {
                if (GauntletRun.Instance) GauntletRun.Instance.RecordTreasureDeath(victim, run);
                return;
            }

            long host = RunHost.Address;
            if (host == 0L || ZRoutedRpc.instance == null) return;
            var pkg = new ZPackage();
            pkg.Write(victim);
            pkg.Write(run);
            ZRoutedRpc.instance.InvokeRoutedRPC(host, TreasureDeathRpc, pkg);
        }

        /// <summary>A hit to the game that runs the run: who, on what, how hard, whether it killed, and where and how big the creature was (for Corpse Blast).</summary>
        private static void Report(ZDOID attacker, ZDOID victim, int run, float damage, bool kill, Vector3 at, float maxHealth,
            bool canProc, float remainingHealth, bool canProcOnKill)
        {
            ZNet net = ZNet.instance;
            if (!net) return;
            if (RunHost.IsMe)
            {
                if (GauntletRun.Instance) GauntletRun.Instance.RecordHit(attacker, victim, run, damage, kill, at, maxHealth, canProc, remainingHealth, canProcOnKill);
                return;
            }

            long host = RunHost.Address;
            if (host == 0L || ZRoutedRpc.instance == null) return;
            var pkg = new ZPackage();
            pkg.Write(attacker);
            pkg.Write(victim);
            pkg.Write(run);
            pkg.Write(damage);
            pkg.Write(kill);
            pkg.Write(at);
            pkg.Write(maxHealth);
            pkg.Write(canProc);
            pkg.Write(remainingHealth);
            pkg.Write(canProcOnKill);
            ZRoutedRpc.instance.InvokeRoutedRPC(host, HitRpc, pkg);
        }

        private struct Before
        {
            public float Health;
            public float MaxHealth;
            public Vector3 At;
            public int Run;
            public bool Joined;
            public ZDOID Id;
        }

        /// <summary>
        /// Measures every hit an arena creature takes, on the game that applies it. A creature that
        /// joined the wave on its own (the Elder's roots, a Gjall's ticks) gives damage but no kill.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class CountDamage
        {
            private static void Prefix(Character __instance, out Before __state)
            {
                __state = default;
                ZNetView nview = __instance.m_nview;
                if (__instance.IsPlayer() || !nview || !nview.IsValid() || !nview.IsOwner()) return;
                if (GauntletBot.IsBot(__instance)) return;
                __state.Run = GauntletSpawner.GetRunId(__instance);
                if (__state.Run == 0) return;
                __state.Health = __instance.GetHealth();
                __state.MaxHealth = __instance.GetMaxHealth();
                __state.At = __instance.GetCenterPoint();
                __state.Joined = GauntletSpawner.IsJoined(__instance);
                __state.Id = nview.GetZDO().m_uid;
            }

            private static void Postfix(Character __instance, object[] __args, Before __state)
            {
                if (__state.Run == 0 || __state.Health <= 0f) return;
                HitData hit = __args.Length > 1 ? __args[1] as HitData : null;
                if (hit == null || hit.m_attacker.IsNone()) return;

                // A creature killed outright is already gone from the network.
                ZNetView nview = __instance.m_nview;
                bool gone = !nview || !nview.IsValid();
                float after = gone ? 0f : Mathf.Max(0f, __instance.GetHealth());
                bool kill = (gone || after <= 0f) && !__state.Joined;
                float damage = __state.Health - after;
                if (damage <= 0f && !kill) return;
                Report(hit.m_attacker, __state.Id, __state.Run, damage, kill, __state.At, __state.MaxHealth, PerkHit.CanProc(hit), after, PerkHit.CanProcOnKill(hit));
            }
        }
    }
}
