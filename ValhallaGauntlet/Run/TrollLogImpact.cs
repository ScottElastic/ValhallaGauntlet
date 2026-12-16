using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;

namespace ValhallaGauntlet.Run
{
    [HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
    internal static class TrollLogImpact
    {
        private static bool Wood(GameObject go) => go &&
            (go.GetComponentInChildren<TreeLog>(true) || Utils.GetPrefabName(go) == "PineTree_Snow_log_half_frost_troll");

        private static void Prefix(Projectile __instance, Vector3 __1)
        {
            Character owner = __instance.m_owner;
            if (!owner || GauntletSpawner.GetRunId(owner) == 0 ||
                !TrollDebris.ThrownLog(Utils.GetPrefabName(__instance.gameObject), KnownArenas.Near(__1, 0f))) return;

            // Preserve collision damage and impact FX. Change the thrown instance only.
            __instance.m_stayAfterHitStatic = __instance.m_stayAfterHitDynamic = false;
            __instance.m_stayTTL = .15f;
            if (Wood(__instance.m_spawnOnHit)) __instance.m_spawnOnHit = null;
            __instance.m_randomSpawnOnHit?.RemoveAll(Wood);
        }
    }
}
