using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// On each player's own game: the perks the host says they have (<see cref="GauntletPerks"/>),
    /// from their copy of the HUD, for as long as the run goes on. Each perk works where the
    /// game works out what it changes: health, stamina and eitr pools, stamina regen and use,
    /// running and jumping on the player's own game; damage taken, thorns, parries and Undying on
    /// the game that owns the player. Damage dealt is in <see cref="PerkStrikes"/>; the host's part
    /// (wolves, turned monsters, blasts and battle cries) in <c>GauntletRun.Perks</c>.
    ///
    /// The perks stay through a short gap in the host's messages (a lag spike would otherwise
    /// shrink the health pool and cost health), and go as soon as the run ends.
    /// </summary>
    internal class PerkEffects : MonoBehaviour
    {
        /// <summary>The host tells a player they heard a Battle Cry: its steps, and whose it was.</summary>
        public const string BattleCryRpc = "ValhallaGauntlet_BattleCry";

        /// <summary>How long the perks last without word from the host, while the run is on.</summary>
        private const float KeepSeconds = 30f;

        /// <summary>Jotunn's Blood: whose game shows a player how big. On the player's own network object.</summary>
        private static readonly int GiantKey = "ValhallaGauntlet.Giant".GetStableHashCode();

        private static int[] steps = new int[0];
        private static float heardAt = float.NegativeInfinity;
        private static int wave;
        private float mendAt;
        private float scaleAt;

        private static float cryUntil;
        private static float cryDamage;

        private static int undyingWave;
        private static int undyingUsed;
        private static bool cleansePending;
        private static float untouchableUntil;
        internal static int Charges => ArtState.Remaining(Mathf.Min(1, Steps(Perk.Undying)), undyingUsed, undyingWave, wave);
        internal static bool Saved => Time.time < untouchableUntil;

        private static float thunderReady;
        internal static bool UseThunderhead()
        {
            if (Steps(Perk.Thunderhead) == 0 || Time.time < thunderReady) return false;
            thunderReady = Time.time + GauntletPerks.ThunderSeconds;
            return true;
        }

        private static int airJumps;

        /// <summary>Players this game has made bigger, so they're put back when they're not.</summary>
        private static readonly HashSet<Player> giants = new HashSet<Player>();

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
            wave = hud.Wave;
        }

        /// <summary>A new world session, or the end of the run: no perks.</summary>
        public static void Reset()
        {
            steps = new int[0];
            heardAt = float.NegativeInfinity;
            cryUntil = 0f;
            thunderReady = 0f;
            undyingUsed = 0;
            untouchableUntil = 0f;
            cleansePending = false;
        }

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<int, string>(BattleCryRpc, (sender, n, from) =>
            {
                if (RunSnapshot.FromHost(sender)) HearBattleCry(n, from);
            });
        }

        /// <summary>Steps this game's player has of a perk.</summary>
        public static int Steps(Perk perk) =>
            Time.time - heardAt < KeepSeconds && (int)perk < steps.Length ? steps[(int)perk] : 0;

        /// <summary>The extra damage a Battle Cry gives, while it lasts.</summary>
        public static float BattleCryDamage => Time.time < cryUntil ? cryDamage : 0f;

        private static bool IsLocal(Character c) => c && c == Player.m_localPlayer;

        private void Update()
        {
            Player player = Player.m_localPlayer;
            // Damage can be a tick inside SEMan's status loop. Defer removals until Update,
            // after RPC_Damage has also applied the triggering hit's fire/poison payload.
            if (player && (cleansePending || Saved))
            {
                cleansePending = false;
                var se = player.GetSEMan();
                se.RemoveStatusEffect(SEMan.s_statusEffectBurning);
                se.RemoveStatusEffect(SEMan.s_statusEffectPoison);
                se.RemoveStatusEffect(SEMan.s_statusEffectSpirit);
                se.RemoveStatusEffect(SEMan.s_statusEffectFrost);
                se.RemoveStatusEffect(SEMan.s_statusEffectLightning);
                se.RemoveStatusEffect(SEMan.s_statusEffectTared);
            }
            if (player && player.IsOnGround()) airJumps = 0;

            if (Time.time >= scaleAt)
            {
                scaleAt = Time.time + 0.5f;
                UpdateGiants(player);
            }

            // Mending: health back every second.
            if (Time.time < mendAt) return;
            mendAt = Time.time + 1f;
            int mending = Steps(Perk.Mending);
            if (mending <= 0 || !player || player.IsDead() || player.GetHealth() >= player.GetMaxHealth()) return;
            player.Heal(mending * GauntletPerks.MendingPerSecond, false);
        }

        /// <summary>A hit from one of the run's monsters, as the game taking it sees it, and who hit.</summary>
        private static bool FromArenaMonster(HitData hit, out Character attacker)
        {
            attacker = null;
            if (hit.m_attacker.IsNone() || !ZNetScene.instance) return false;
            GameObject go = ZNetScene.instance.FindInstance(hit.m_attacker);
            attacker = go ? go.GetComponent<Character>() : null;
            return attacker && !attacker.IsPlayer() && GauntletSpawner.GetRunId(attacker) != 0;
        }

        /// <summary>Burning, poison and frost ticks were made stronger with the hit that started them.</summary>
        private static bool OverTime(HitData hit) =>
            hit.m_hitType == HitData.HitType.Burning || hit.m_hitType == HitData.HitType.Poisoned ||
            hit.m_hitType == HitData.HitType.Freezing;

        /// <summary>Hearty, Deep Lungs, Eitr Well and Jotunn's Blood: bigger pools, worked out with the food's.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.GetTotalFoodValue))]
        private static class BiggerPools
        {
            private static void Postfix(Player __instance, ref float hp, ref float stamina, ref float eitr)
            {
                if (!IsLocal(__instance)) return;
                hp += Steps(Perk.Hearty) * GauntletPerks.HeartyHealth + Steps(Perk.JotunnsBlood) * GauntletPerks.GiantHealth;
                stamina += Steps(Perk.DeepLungs) * GauntletPerks.DeepLungsStamina;
                eitr = (eitr + Steps(Perk.EitrWell) * GauntletPerks.EitrWellEitr) *
                    (1f + Steps(Perk.ArcaneReserve) * GauntletPerks.EitrCapacity);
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

        /// <summary>Featherweight: everything that uses stamina uses less. Bulwark: blocking uses less again.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.UseStamina))]
        private static class LighterStamina
        {
            private static void Prefix(Player __instance, ref float __0)
            {
                if (__0 <= 0f || !IsLocal(__instance)) return;
                int n = Steps(Perk.Featherweight);
                if (n > 0) __0 *= Mathf.Max(0.1f, 1f - n * GauntletPerks.FeatherweightSaving);
                int bulwark = Blocking ? Steps(Perk.Bulwark) : 0;
                if (bulwark > 0) __0 *= Mathf.Max(0.1f, 1f - bulwark * GauntletPerks.BulwarkSaving);
            }
        }

        /// <summary>While the local player's block is being worked out: the stamina it uses is a block's.</summary>
        private static bool Blocking;

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.BlockAttack))]
        private static class BulwarkBlock
        {
            private static void Prefix(Humanoid __instance) => Blocking = IsLocal(__instance);

            private static void Finalizer() => Blocking = false;
        }

        /// <summary>Arcane Flow: eitr comes back faster.</summary>
        [HarmonyPatch(typeof(SEMan), nameof(SEMan.ModifyEitrRegen))]
        private static class FasterEitr
        {
            private static void Postfix(SEMan __instance, ref float __0)
            {
                if (!IsLocal(__instance.m_character)) return;
                int n = Steps(Perk.ArcaneFlow);
                if (n > 0) __0 *= 1f + n * GauntletPerks.ArcaneFlowRegen;
            }
        }

        /// <summary>Quickdraw: a bow comes to full draw sooner.</summary>
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.GetAttackDrawPercentage))]
        private static class Quickdraw
        {
            private static void Postfix(Humanoid __instance, ref float __result)
            {
                if (__result <= 0f || __result >= 1f || !IsLocal(__instance)) return;
                int n = Steps(Perk.Quickdraw);
                if (n > 0) __result = Mathf.Clamp01(__result * (1f + n * GauntletPerks.QuickdrawSpeed));
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.UseEitr))]
        private static class LighterEitr
        {
            private static void Prefix(Player __instance, ref float __0)
            {
                if (__0 > 0f && IsLocal(__instance))
                    __0 *= Mathf.Max(0.1f, 1f - Steps(Perk.SpellSaver) * GauntletPerks.EitrSaving);
            }
        }

        // Match affordability to the discounted amount actually spent.
        [HarmonyPatch(typeof(Player), nameof(Player.HaveEitr))]
        private static class EnoughEitr
        {
            private static void Prefix(Player __instance, ref float amount)
            {
                if (amount > 0f && IsLocal(__instance))
                    amount *= Mathf.Max(0.1f, 1f - Steps(Perk.SpellSaver) * GauntletPerks.EitrSaving);
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.GetBodyArmor))]
        private static class MoreArmor
        {
            private static void Postfix(Player __instance, ref float __result)
            {
                if (IsLocal(__instance)) __result += Steps(Perk.IronHide) * GauntletPerks.IronHideArmor;
            }
        }

        // Effective levels only: never write saved skill XP or the run's restoration snapshot.
        [HarmonyPatch(typeof(SEMan), nameof(SEMan.ModifySkillLevel))]
        private static class AllSkills
        {
            private static void Postfix(SEMan __instance, Skills.SkillType skill, ref float level)
            {
                if (skill != Skills.SkillType.None && IsLocal(__instance.m_character))
                    level += Steps(Perk.AllRounder) * GauntletPerks.AllSkills;
            }
        }

        [HarmonyPatch(typeof(Skills), nameof(Skills.GetSkillFactor))]
        private static class SkillFactor
        {
            private static void Postfix(Skills __instance, Skills.SkillType skillType, ref float __result)
            {
                if (skillType != Skills.SkillType.None && IsLocal(__instance.m_player) && Steps(Perk.AllRounder) > 0)
                    __result = Mathf.Max(0f, __instance.GetSkillLevel(skillType) / 100f);
            }
        }

        // Vanilla clamps the combat roll at level 100. Extend its range by the excess effective
        // levels so a level-100 fighter still gets a damage benefit from All-rounder.
        private static float SkillOverflow(Skills skills, Skills.SkillType type) =>
            IsLocal(skills.m_player) && Steps(Perk.AllRounder) > 0
                ? Mathf.Max(0f, skills.GetSkillFactor(type) - 1f) * 0.6f : 0f;

        [HarmonyPatch(typeof(Skills), nameof(Skills.GetRandomSkillFactor))]
        private static class SkillDamage
        {
            private static void Postfix(Skills __instance, Skills.SkillType skillType, ref float __result) =>
                __result += SkillOverflow(__instance, skillType);
        }

        [HarmonyPatch(typeof(Skills), nameof(Skills.GetRandomSkillRange))]
        private static class SkillRange
        {
            private static void Postfix(Skills __instance, Skills.SkillType skillType, ref float min, ref float max)
            {
                float extra = SkillOverflow(__instance, skillType);
                min += extra;
                max += extra;
            }
        }

        /// <summary>Fleet-footed: jogging and running are faster. Jotunn's Blood: a little slower.</summary>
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
            IsLocal(player)
                ? (1f + Steps(Perk.FleetFooted) * GauntletPerks.FleetFootedSpeed) * (1f - Steps(Perk.JotunnsBlood) * GauntletPerks.GiantSlow)
                : 1f;

        // ---- Taking hits: Thick Skin, Thorns, Undying (on the game that owns the player)

        /// <summary>Thick Skin: less damage from the run's monsters. Thorns: the monster gets some of it back.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class ThickerSkin
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !IsLocal(__instance) || !__instance.m_nview || !__instance.m_nview.IsOwner()) return;
                if (OverTime(hit) || !FromArenaMonster(hit, out Character attacker)) return;

                int thorns = Steps(Perk.Thorns);
                if (thorns > 0 && !attacker.IsDead() && !__instance.IsDead())
                {
                    float back = hit.GetTotalDamage() * thorns * GauntletPerks.ThornsShare;
                    if (back >= 1f)
                    {
                        var reply = new HitData();
                        reply.m_damage.m_damage = back;
                        reply.m_point = attacker.GetCenterPoint();
                        Vector3 dir = attacker.transform.position - __instance.transform.position;
                        dir.y = 0f;
                        reply.m_dir = dir.sqrMagnitude > 0.01f ? dir.normalized : __instance.transform.forward;
                        reply.m_hitType = HitData.HitType.PlayerHit;
                        reply.SetAttacker(__instance);
                        PerkStrikes.Deal(attacker, reply);
#if DEBUG
                        Jotunn.Logger.LogInfo($"Thorns {thorns}: {back:0.#} back to {attacker.m_name}");
#endif
                    }
                }

                int juggernaut = Steps(Perk.Juggernaut);
                if (juggernaut > 0)
                {
                    float keep = Mathf.Max(0.1f, 1f - juggernaut * GauntletPerks.JuggernautShare);
                    hit.m_staggerMultiplier *= keep;
                    hit.m_pushForce *= keep;
                }

                int stand = Steps(Perk.LastStand);
                if (stand > 0) hit.m_damage.Modify(1f - GauntletPerks.StandBonus(stand, __instance.GetHealthPercentage()));
                int n = Steps(Perk.ThickSkin);
                if (n <= 0) return;
#if DEBUG
                float before = hit.GetTotalDamage();
#endif
                hit.m_damage.Modify(Mathf.Max(0.1f, 1f - n * GauntletPerks.ThickSkinBlock));
#if DEBUG
                Jotunn.Logger.LogInfo($"Thick Skin {n}: hit taken {before:0.#} -> {hit.GetTotalDamage():0.#}");
#endif
            }
        }

        /// <summary>
        /// Undying: the hit that would kill the player leaves them at 1 health instead, and nothing
        /// hurts them for a moment after. One save per wave.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.ApplyDamage))]
        private static class Undying
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !IsLocal(__instance) || __instance.IsDead()) return;
                if (Time.time < untouchableUntil)
                {
                    hit.m_damage.Modify(0f);
                    return;
                }

                int n = Mathf.Min(1, Steps(Perk.Undying));
                if (n <= 0) return;
                if (undyingWave != wave)
                {
                    undyingWave = wave;
                    undyingUsed = 0;
                }

                float coming = hit.GetTotalDamage() * Game.m_localDamgeTakenRate;
                float health = __instance.GetHealth();
                if (coming <= 0f || health - coming > 0f || undyingUsed >= n) return;

                undyingUsed++;
                cleansePending = true;
                untouchableUntil = Time.time + GauntletPerks.UndyingSeconds;
                hit.m_damage.Modify(Mathf.Max(0f, health - 1f) / coming);
                PerkFx.Broadcast(PerkFxKind.Undying, __instance.transform.position);
                __instance.Message(MessageHud.MessageType.Center, "Undying! Cleansed. Immune for 2s. No saves left this wave.");
                Jotunn.Logger.LogInfo($"Undying saved the player from {coming:0.#} damage at {health:0.#} health.");
            }
        }

        // ---- Battle Cry

        /// <summary>A Battle Cry from a kill near this player: stamina now, harder hits for a few seconds.</summary>
        private static void HearBattleCry(int n, string from)
        {
            Player player = Player.m_localPlayer;
            if (!player || player.IsDead() || n <= 0) return;
            bool fresh = Time.time >= cryUntil;
            player.AddStamina(n * GauntletPerks.BattleCryStamina);
            cryDamage = Mathf.Max(fresh ? 0f : cryDamage, n * GauntletPerks.BattleCryDamage);
            cryUntil = Time.time + GauntletPerks.BattleCrySeconds;
            if (!fresh) return;
            PerkFx.Show(PerkFxKind.BattleCry, player.transform.position);
            string whose = string.IsNullOrEmpty(from) || from == player.GetPlayerName() ? "" : $" ({from})";
            player.Message(MessageHud.MessageType.TopLeft, $"Battle Cry{whose}! +{Mathf.RoundToInt(cryDamage * 100f)}% damage for a few seconds.");
        }

        // ---- Shield Slam

        /// <summary>Shield Slam: a perfect parry knocks down the monsters around the player and hurts them.</summary>
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.BlockAttack))]
        private static class ShieldSlam
        {
            private static void Prefix(Humanoid __instance, HitData hit, out float __state)
            {
                __state = 0f;
                if (hit == null || !IsLocal(__instance) || Steps(Perk.ShieldSlam) <= 0) return;
                if (Vector3.Dot(hit.m_dir, __instance.transform.forward) > 0f) return;
                ItemDrop.ItemData blocker = __instance.GetCurrentBlocker();
                if (blocker == null) return;
                bool parry = blocker.m_shared.m_timedBlockBonus > 1f && __instance.m_blockTimer != -1f && __instance.m_blockTimer < 0.25f;
                if (parry) __state = Mathf.Max(1f, hit.GetTotalDamage());
            }

            private static void Postfix(Humanoid __instance, float __state)
            {
                if (__state <= 0f || __instance.IsDead()) return;
                int n = Steps(Perk.ShieldSlam);
                float radius = GauntletPerks.SlamRadius(n);
                float damage = __state * n * GauntletPerks.ShieldSlamShare;
                Vector3 at = __instance.transform.position;

                var near = new List<Character>();
                Character.GetCharactersInRange(at, radius, near);
                foreach (Character c in near)
                {
                    if (!PerkStrikes.IsArenaMonster(c)) continue;
                    Vector3 dir = c.transform.position - at;
                    dir.y = 0f;
                    var hit = new HitData();
                    hit.m_damage.m_blunt = damage;
                    hit.m_point = c.GetCenterPoint();
                    hit.m_dir = dir.sqrMagnitude > 0.01f ? dir.normalized : __instance.transform.forward;
                    hit.m_pushForce = 80f;
                    hit.m_staggerMultiplier = 100f; // the game's own forced stagger
                    hit.m_hitType = HitData.HitType.PlayerHit;
                    hit.SetAttacker(__instance);
                    PerkStrikes.Deal(c, hit);
                }

                PerkFx.Broadcast(PerkFxKind.Slam, at, new Vector3(radius * 2f, 0f, 0f));
            }
        }

        // ---- Valkyrie Wings

        /// <summary>Valkyrie Wings: jump again in the air, once a step, until the player lands.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Jump))]
        private static class AirJump
        {
            private static bool Prefix(Character __instance)
            {
                if (!IsLocal(__instance)) return true;
                int n = Steps(Perk.ValkyrieWings);
                if (n <= 0 || airJumps >= n || __instance.IsOnGround() || __instance.InLiquidSwimDepth()) return true;
                if (__instance.IsDead() || __instance.IsDebugFlying() || __instance.IsEncumbered() || __instance.InDodge() || __instance.IsKnockedBack() ||
                    __instance.IsStaggering() || __instance.InAttack() || __instance.IsAttached() || GrapplingPoint.m_localGrappler)
                {
                    return true;
                }

                if (!__instance.HaveStamina(__instance.m_jumpStaminaUsage))
                {
                    Hud.instance?.StaminaBarEmptyFlash();
                    return false;
                }

                airJumps++;
                __instance.UseStamina(__instance.m_jumpStaminaUsage);
                Vector3 v = __instance.m_body.linearVelocity;
                v.y = Mathf.Max(v.y, __instance.m_jumpForce);
                if (__instance is Player player) v += player.m_moveDir * __instance.m_jumpForceForward;
                __instance.ForceJump(v);
                __instance.m_maxAirAltitude = __instance.transform.position.y; // the fall is counted from here
                return false;
            }
        }

        // ---- Jotunn's Blood

        /// <summary>
        /// Jotunn's Blood: this player says how big they are on their own network object, and every
        /// game shows each player that size.
        /// </summary>
        private static void UpdateGiants(Player local)
        {
            if (local && local.m_nview && local.m_nview.IsValid() && local.m_nview.IsOwner())
            {
                int mine = Steps(Perk.JotunnsBlood);
                ZDO zdo = local.m_nview.GetZDO();
                if (zdo.GetInt(GiantKey) != mine) zdo.Set(GiantKey, mine);
            }

            foreach (Player p in Player.GetAllPlayers())
            {
                if (!p || !p.m_nview || !p.m_nview.IsValid()) continue;
                int n = p.m_nview.GetZDO().GetInt(GiantKey);
                float troll = UltimateEffects.SizeOf(p); // TrollHeim, on top
                bool big = n > 0 || troll != 1f;
                if (!big && !giants.Contains(p)) continue;
                float size = (1f + Mathf.Max(0, n) * GauntletPerks.GiantScale) * troll;
                if (Mathf.Abs(p.transform.localScale.x - size) > 0.01f) p.transform.localScale = Vector3.one * size;
                if (big) giants.Add(p);
                else giants.Remove(p);
            }

            giants.RemoveWhere(p => !p);
        }

        /// <summary>Jotunn's Blood: longer reach with every swing.</summary>
        [HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
        private static class LongerReach
        {
            private static void Prefix(Attack __instance, out float __state)
            {
                __state = 0f;
                if (!IsLocal(__instance.m_character)) return;
                int n = Steps(Perk.JotunnsBlood);
                if (n <= 0) return;
                __state = __instance.m_attackRange;
                __instance.m_attackRange *= 1f + n * GauntletPerks.GiantReach;
            }

            private static void Postfix(Attack __instance, float __state)
            {
                if (__state > 0f) __instance.m_attackRange = __state;
            }
        }
    }
}
