using HarmonyLib;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// On each player's own game: the perks the host says they have (<see cref="GauntletPerks"/>),
    /// from their copy of the HUD, for as long as the run goes on. Each perk works where the
    /// game works out what it changes: health, stamina and eitr pools, stamina regen and use, and
    /// running on the player's own game; damage dealt on the attacker's game, before the hit is
    /// sent; damage taken on the game that owns the player.
    ///
    /// The perks stay through a short gap in the host's messages (a lag spike would otherwise
    /// shrink the health pool and cost health), and go as soon as the run ends.
    /// </summary>
    internal class PerkEffects : MonoBehaviour
    {
        /// <summary>How long the perks last without word from the host, while the run is on.</summary>
        private const float KeepSeconds = 30f;

        private static int[] steps = new int[0];
        private static float heardAt = float.NegativeInfinity;
        private float mendAt;

        /// <summary>The host's latest word on the run, from <see cref="Ui.GauntletHud.Show"/>.</summary>
        public static void Heard(HudState hud)
        {
            if (hud == null || !hud.Active)
            {
                Reset();
                return;
            }

            steps = hud.PerkSteps ?? new int[0];
            heardAt = Time.time;
        }

        /// <summary>A new world session, or the end of the run: no perks.</summary>
        public static void Reset()
        {
            steps = new int[0];
            heardAt = float.NegativeInfinity;
        }

        /// <summary>Steps this game's player has of a perk.</summary>
        public static int Steps(Perk perk) =>
            Time.time - heardAt < KeepSeconds && (int)perk < steps.Length ? steps[(int)perk] : 0;

        private static bool IsLocal(Character c) => c && c == Player.m_localPlayer;

        /// <summary>Mending: health back every second.</summary>
        private void Update()
        {
            if (Time.time < mendAt) return;
            mendAt = Time.time + 1f;
            Player player = Player.m_localPlayer;
            int mending = Steps(Perk.Mending);
            if (mending <= 0 || !player || player.IsDead() || player.GetHealth() >= player.GetMaxHealth()) return;
            player.Heal(mending * GauntletPerks.MendingPerSecond, false);
        }

        /// <summary>A hit from one of the run's monsters, as the game taking it sees it.</summary>
        private static bool FromArenaMonster(HitData hit)
        {
            if (hit.m_attacker.IsNone() || !ZNetScene.instance) return false;
            GameObject go = ZNetScene.instance.FindInstance(hit.m_attacker);
            Character attacker = go ? go.GetComponent<Character>() : null;
            return attacker && !attacker.IsPlayer() && GauntletSpawner.GetRunId(attacker) != 0;
        }

        /// <summary>Burning, poison and frost ticks were made stronger with the hit that started them.</summary>
        private static bool OverTime(HitData hit) =>
            hit.m_hitType == HitData.HitType.Burning || hit.m_hitType == HitData.HitType.Poisoned ||
            hit.m_hitType == HitData.HitType.Freezing;

        /// <summary>Hearty, Deep Lungs and Eitr Well: bigger pools, worked out with the food's.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.GetTotalFoodValue))]
        private static class BiggerPools
        {
            private static void Postfix(Player __instance, ref float hp, ref float stamina, ref float eitr)
            {
                if (!IsLocal(__instance)) return;
                hp += Steps(Perk.Hearty) * GauntletPerks.HeartyHealth;
                stamina += Steps(Perk.DeepLungs) * GauntletPerks.DeepLungsStamina;
                eitr += Steps(Perk.EitrWell) * GauntletPerks.EitrWellEitr;
            }
        }

        /// <summary>Second Wind: stamina comes back faster.</summary>
        [HarmonyPatch(typeof(SEMan), nameof(SEMan.ModifyStaminaRegen))]
        private static class FasterStamina
        {
            private static void Postfix(SEMan __instance, ref float staminaMultiplier)
            {
                if (!IsLocal(__instance.m_character)) return;
                staminaMultiplier *= 1f + Steps(Perk.SecondWind) * GauntletPerks.SecondWindRegen;
            }
        }

        /// <summary>Featherweight: everything that uses stamina uses less.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.UseStamina))]
        private static class LighterStamina
        {
            private static void Prefix(Player __instance, ref float __0)
            {
                if (__0 <= 0f || !IsLocal(__instance)) return;
                int n = Steps(Perk.Featherweight);
                if (n > 0) __0 *= Mathf.Max(0.1f, 1f - n * GauntletPerks.FeatherweightSaving);
            }
        }

        /// <summary>Fleet-footed: jogging and running are faster.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.GetJogSpeedFactor))]
        private static class FasterJog
        {
            private static void Postfix(Player __instance, ref float __result) => __result *= SpeedFactor(__instance);
        }

        [HarmonyPatch(typeof(Player), nameof(Player.GetRunSpeedFactor))]
        private static class FasterRun
        {
            private static void Postfix(Player __instance, ref float __result) => __result *= SpeedFactor(__instance);
        }

        private static float SpeedFactor(Player player) =>
            IsLocal(player) ? 1f + Steps(Perk.FleetFooted) * GauntletPerks.FleetFootedSpeed : 1f;

        /// <summary>
        /// Berserker and Bloodthirst, on the attacker's game as the hit leaves it: harder hits on
        /// the run's monsters, and health back for a share of them (before the monster's own
        /// resistances, which the attacker's game doesn't know).
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Damage), typeof(HitData))]
        private static class HarderHits
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                Player player = Player.m_localPlayer;
                if (hit == null || !player || hit.m_attacker != player.GetZDOID() || __instance == player) return;
                if (OverTime(hit) || GauntletSpawner.GetRunId(__instance) == 0) return;

                int berserker = Steps(Perk.Berserker);
                if (berserker > 0)
                {
#if DEBUG
                    float before = hit.GetTotalDamage();
#endif
                    hit.m_damage.Modify(1f + berserker * GauntletPerks.BerserkerDamage);
#if DEBUG
                    Jotunn.Logger.LogInfo($"Berserker {berserker}: hit on {__instance.m_name} {before:0.#} -> {hit.GetTotalDamage():0.#}");
#endif
                }

                int bloodthirst = Steps(Perk.Bloodthirst);
                if (bloodthirst <= 0 || player.IsDead()) return;
                float heal = hit.GetTotalDamage() * bloodthirst * GauntletPerks.BloodthirstShare;
                if (heal > 0f) player.Heal(heal, true);
#if DEBUG
                Jotunn.Logger.LogInfo($"Bloodthirst {bloodthirst}: {heal:0.##} health back");
#endif
            }
        }

        /// <summary>Thick Skin: less damage from the run's monsters, on the game that owns the player.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class ThickerSkin
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !IsLocal(__instance) || !__instance.m_nview || !__instance.m_nview.IsOwner()) return;
                int n = Steps(Perk.ThickSkin);
                if (n <= 0 || !FromArenaMonster(hit)) return;
#if DEBUG
                float before = hit.GetTotalDamage();
#endif
                hit.m_damage.Modify(Mathf.Max(0.1f, 1f - n * GauntletPerks.ThickSkinBlock));
#if DEBUG
                Jotunn.Logger.LogInfo($"Thick Skin {n}: hit taken {before:0.#} -> {hit.GetTotalDamage():0.#}");
#endif
            }
        }
    }
}
