using System.Collections.Generic;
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
        public bool Chained;
        public bool ChainNext;
        public bool Paused;

        /// <summary>Fighters alive in the arena, of all the run's fighters.</summary>
        public int InFight;

        public int Fighters;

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
            pkg.Write(ChainNext);
            pkg.Write(Paused);
            pkg.Write(InFight);
            pkg.Write(Fighters);
            return pkg;
        }

        public static HudState Read(ZPackage pkg) => new HudState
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
            ChainNext = pkg.ReadBool(),
            Paused = pkg.ReadBool(),
            InFight = pkg.ReadInt(),
            Fighters = pkg.ReadInt(),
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

        public ZPackage Write()
        {
            var pkg = new ZPackage();
            pkg.Write(Headline ?? "");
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

            return pkg;
        }

        public static RunScore Read(ZPackage pkg)
        {
            var score = new RunScore
            {
                Headline = pkg.ReadString(),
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

            return score;
        }

        /// <summary>The score as plain lines, for the console and the log.</summary>
        public IEnumerable<string> Lines()
        {
            yield return $"{Headline} Waves beaten: {WavesBeaten}. Kills: {Kills}. Time: {Clock(Seconds)}.";
            if (NewBest) yield return $"New best for this arena: wave {BestWave}!";
            else if (BestWave > 0) yield return $"This arena's best: wave {BestWave} ({BestBy}).";
            if (!string.IsNullOrEmpty(Note)) yield return Note;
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

        /// <summary>The highest wave beaten in an arena, kept on its table.</summary>
        public static readonly int BestWaveKey = "ValhallaGauntlet.BestWave".GetStableHashCode();

        public static readonly int BestByKey = "ValhallaGauntlet.BestBy".GetStableHashCode();

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<ZPackage>(HitRpc, (sender, pkg) =>
            {
                if (!ZNet.instance || !ZNet.instance.IsServer() || !GauntletRun.Instance) return;
                GauntletRun.Instance.RecordHit(pkg.ReadZDOID(), pkg.ReadInt(), pkg.ReadSingle(), pkg.ReadBool());
            });
        }

        private static void Report(ZDOID attacker, int run, float damage, bool kill)
        {
            ZNet net = ZNet.instance;
            if (!net) return;
            if (net.IsServer())
            {
                if (GauntletRun.Instance) GauntletRun.Instance.RecordHit(attacker, run, damage, kill);
                return;
            }

            ZNetPeer server = net.GetServerPeer();
            if (server == null || ZRoutedRpc.instance == null) return;
            var pkg = new ZPackage();
            pkg.Write(attacker);
            pkg.Write(run);
            pkg.Write(damage);
            pkg.Write(kill);
            ZRoutedRpc.instance.InvokeRoutedRPC(server.m_uid, HitRpc, pkg);
        }

        private struct Before
        {
            public float Health;
            public int Run;
        }

        /// <summary>Measures every hit an arena creature takes, on the game that applies it.</summary>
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
                if (__state.Run != 0) __state.Health = __instance.GetHealth();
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
                bool kill = gone || after <= 0f;
                float damage = __state.Health - after;
                if (damage <= 0f && !kill) return;
                Report(hit.m_attacker, __state.Run, damage, kill);
            }
        }
    }
}
