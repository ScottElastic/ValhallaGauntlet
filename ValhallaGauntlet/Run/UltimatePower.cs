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

        // Keep healing, invulnerability and damage reduction bounded by duration.
        public float BerserkerSeconds => GauntletUltimates.BerserkerSeconds + steps;
        public float HornSeconds => GauntletUltimates.HornSeconds + steps;
        public float ShieldSeconds => GauntletUltimates.ShieldSeconds + steps;
        public float HelGraceSeconds => GauntletUltimates.HelGraceSeconds + steps;
        public float TrollSeconds => GauntletUltimates.TrollSeconds + .5f * steps;
        public float ManaSeconds => GauntletUltimates.ManaSeconds + steps;
        public float ValkyrieSeconds => GauntletUltimates.ValkyrieSeconds + steps;
        public float UnbindSeconds => GauntletUltimates.UnbindSeconds + 3 * steps;

        public float FlingMarkSeconds => GauntletUltimates.FlingMarkSeconds + steps;
        public float FreezeSeconds => GauntletUltimates.FreezeSeconds + .5f * steps;
        public float BossFreezeSeconds => GauntletUltimates.BossFreezeSeconds + .25f * steps;
        public float BindSeconds => GauntletUltimates.BindSeconds + steps;
        public int MarkCount => GauntletUltimates.MarkCount + steps;

        // These already scale with enemy health. Widen the ring and nudge each strike.
        public float SurtrRadius => GauntletUltimates.SurtrRadius + .4f * steps;
        public float ThorShare => GauntletUltimates.ThorShare + .005f * steps;
        public float ThorBossShare => GauntletUltimates.ThorBossShare + .002f * steps;
        public int AmbushCount => 4 + steps;
        public float AmbushBossShare => .08f + .01f * steps;

        // Four bodies at every rank. Damage is applied after the native star bonus.
        public int EinherjarLevel => steps == 0 ? 2 : 3;
        public int EinherjarHealth => 650 + 250 * steps;
        public float EinherjarDamage => 1.25f + .5f * steps;
    }
}
