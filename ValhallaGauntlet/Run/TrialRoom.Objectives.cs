using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Ui;

namespace ValhallaGauntlet.Run
{
    internal sealed partial class TrialRoom
    {
        private static readonly LineRenderer[] rings = new LineRenderer[SecretTrial.RelayStops + 1];
        private static readonly Light[] lamps = new Light[SecretTrial.RelayStops + 1];
        private static readonly GameObject[] fires = new GameObject[SecretTrial.RelayStops];

        private static void BuildObjective(int wave)
        {
            if (wave == 10)
            {
                room.AddComponent<TemporarySurface>().Build();
                return;
            }
            if (wave != 20 && wave != 25) return;
            if (wave == 20) TrapModels.OathStone(room.transform);
            for (int i = 0; i < (wave == 20 ? 1 : rings.Length); i++)
            {
                var (x, z) = SecretTrial.Mark(wave, i);
                Vector3 at = new Vector3(x, 0, z);
                if (wave == 25 && i < fires.Length) fires[i] = TrapModels.RelayFlame(room.transform, at);
                lamps[i] = Glow(room.transform, at + Vector3.up * 1.6f, Color.red, 6, 1);
                var ring = rings[i] = lamps[i].gameObject.AddComponent<LineRenderer>();
                ring.sharedMaterial = PerkFx.LineMaterial();
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.positionCount = 64;
                ring.startWidth = ring.endWidth = .16f;
                float radius = wave == 20 ? SecretTrial.HoldRadius : SecretTrial.RelayRadius;
                for (int n = 0; n < ring.positionCount; n++)
                    ring.SetPosition(n, Quaternion.Euler(0, n * 360f / ring.positionCount, 0) *
                        Vector3.forward * radius - Vector3.up * (wave == 20 ? 1.31f : 1.48f));
            }
        }

        private static void RefreshMarks(int wave, int value)
        {
            for (int i = 0; i < (wave == 20 ? 1 : rings.Length); i++)
            {
                bool lit = i < value, next = i == value;
                if (wave == 25 && i < fires.Length && fires[i]) fires[i].SetActive(lit);
                Color c = lit ? new Color(1, .43f, .07f) : next ? new Color(.1f, 1, .93f) : new Color(.27f,.29f,.33f);
                lamps[i].color = c;
                lamps[i].intensity = lit ? 3 : next ? 1.6f : 0;
                if (wave == 20 && !lit) lamps[i].intensity = 0;
                rings[i].startColor = rings[i].endColor = c;
            }
        }

        private static void ClearMarks()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                lamps[i] = null;
                rings[i] = null;
            }
            System.Array.Clear(fires, 0, fires.Length);
        }

        private static int TrialOf(Character c) =>
            c && c.m_nview && c.m_nview.IsValid() ? c.m_nview.GetZDO().GetInt(TrialKey) : 0;

        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class OathPush
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (__instance == Player.m_localPlayer && Inside && hit != null && TrialOf(hit.GetAttacker()) == 20)
                    hit.m_pushForce = Mathf.Max(hit.m_pushForce, 65f);
            }
        }

        // A private swim plane for trial leeches only. The dungeon is above the sea,
        // so never create a persistent liquid simulation or set the player's water level.
        [HarmonyPatch(typeof(Character), nameof(Character.CustomFixedUpdate))]
        private static class MireSwim
        {
            private static void Prefix(Character __instance)
            {
                if (!room || GauntletHud.Current?.SecretWave != 10 || TrialOf(__instance) != 10) return;
                __instance.m_canSwim = true;
                __instance.m_swimDepth = .24f;
                __instance.SetLiquidLevel(room.transform.position.y + TemporarySurface.TarLevel, LiquidType.Water, room.transform);
                if (__instance.GetBaseAI() is MonsterAI ai)
                {
                    ai.m_avoidLand = false;
                    ai.m_avoidWater = false;
                    ai.m_avoidFire = ai.m_afraidOfFire = false;
                    ai.m_fleeIfHurtWhenTargetCantBeReached = false;
                }
            }
        }

        // No ocean navigation mesh exists at the height of the vault. Steer straight
        // across the open floor, letting the creature's normal bite decide when to attack.
        [HarmonyPatch(typeof(BaseAI), nameof(BaseAI.HavePath))]
        private static class MirePath
        {
            private static bool Prefix(BaseAI __instance, Vector3 __0, ref bool __result)
            {
                if (!room || GauntletHud.Current?.SecretWave != 10 || TrialOf(__instance.m_character) != 10) return true;
                __result = Contains(room.transform.position, __0);
                return false;
            }
        }

        [HarmonyPatch(typeof(BaseAI), nameof(BaseAI.MoveTo))]
        private static class MirePursuit
        {
            private static bool Prefix(BaseAI __instance, float __0, Vector3 __1, float __2, bool __3, ref bool __result)
            {
                if (!room || GauntletHud.Current?.SecretWave != 10 || TrialOf(__instance.m_character) != 10) return true;
                __result = __instance.MoveAndAvoid(__0, __1, __2, __3);
                return false;
            }
        }

        [HarmonyPatch(typeof(Humanoid), "GetAttackSpeedFactorMovement")]
        private static class MireSlow
        {
            private static void Postfix(Humanoid __instance, ref float __result)
            {
                if (__instance == Player.m_localPlayer && Inside && !down && GauntletHud.Current?.SecretWave == 10 &&
                    __instance.transform.position.y < room.transform.position.y + TemporarySurface.TarLevel)
                    __result *= .63f;
            }
        }
    }
}
