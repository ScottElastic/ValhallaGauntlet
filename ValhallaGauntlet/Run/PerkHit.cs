namespace ValhallaGauntlet.Run
{
    /// <summary>Reserved HitType bytes survive HitData.Clone and the game's RPC serialization.
    /// They preserve attacker credit while distinguishing hit and kill proc eligibility.</summary>
    internal static class PerkHit
    {
        public const HitData.HitType ArenaBallista = (HitData.HitType)249;
        public const HitData.HitType Secondary = (HitData.HitType)250;
        public const HitData.HitType ChainLightning = (HitData.HitType)251;

        public static void Mark(HitData hit, bool allowKillProcs = true) =>
            hit.m_hitType = allowKillProcs ? Secondary : ChainLightning;

        public static bool CanProc(HitData hit) => hit != null && hit.m_hitType != ArenaBallista && hit.m_hitType != Secondary && hit.m_hitType != ChainLightning &&
            hit.m_hitType != HitData.HitType.Burning && hit.m_hitType != HitData.HitType.Poisoned &&
            hit.m_hitType != HitData.HitType.Freezing;

        // Preserve the existing Corpse Blast cascade and other kill perks; lightning alone
        // must not trigger any perk, even when its arc lands the killing blow.
        public static bool CanProcOnKill(HitData hit) => CanProc(hit) || hit?.m_hitType == Secondary;
    }
}
