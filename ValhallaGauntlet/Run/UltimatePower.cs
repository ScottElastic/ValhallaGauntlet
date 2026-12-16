using System;

namespace ValhallaGauntlet.Run
{
    /// <summary>One rank for the whole arena. Both slots and late starts use
    /// the current wave. Keep improving for one interval past the last default biome.</summary>
    internal readonly struct UltimatePower
    {
        public const int MaxRank = 6;
        private readonly int steps;

        public UltimatePower(int wave, int firstWave, int wavesPerTier)
        {
            int elapsed = Math.Max(0, wave) - Math.Max(1, firstWave);
            steps = Math.Min(MaxRank - 1, Math.Max(0, elapsed) / Math.Max(1, wavesPerTier));
        }

        public int Rank => steps + 1;

        // Timed buffs and control keep their opening values. Flight is half its old length at every rank.
        public float BerserkerSeconds => GauntletUltimates.BerserkerSeconds;
        public float HornSeconds => GauntletUltimates.HornSeconds;
        public float ShieldSeconds => GauntletUltimates.ShieldSeconds;
        public float HelGraceSeconds => GauntletUltimates.HelGraceSeconds;
        public float TrollSeconds => GauntletUltimates.TrollSeconds;
        public float ManaSeconds => GauntletUltimates.ManaSeconds;
        public float ValkyrieSeconds => GauntletUltimates.ValkyrieSeconds + .5f * steps;
        public float UnbindSeconds => GauntletUltimates.UnbindSeconds;
        public float FlingMarkSeconds => GauntletUltimates.FlingMarkSeconds;
        public float FreezeSeconds => GauntletUltimates.FreezeSeconds;
        public float BossFreezeSeconds => GauntletUltimates.BossFreezeSeconds;
        public float BindSeconds => GauntletUltimates.BindSeconds;

        // Percentage attacks already benefit from rising enemy health.
        public float ThorShare => GauntletUltimates.ThorShare;
        public float ThorBossShare => GauntletUltimates.ThorBossShare;
        public float AmbushBossShare => .08f;
        public int AmbushCount => 4 + steps / 2;
        public int MarkCount => GauntletUltimates.MarkCount + steps / 2;
        public float SurtrRadius => GauntletUltimates.SurtrRadius + .2f * steps;

        // Keep the summons useful against later packs, with half the previous growth.
        public int EinherjarLevel => steps < 2 ? 2 : 3;
        public int EinherjarHealth => 650 + 125 * steps;
        public float EinherjarDamage => 1.25f + .25f * steps;
    }
}
