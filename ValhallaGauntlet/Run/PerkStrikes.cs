using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Bots;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// On each player's own game: what their perks add to the hits they land on the arena's
    /// monsters, worked out as the hit leaves their game (the monster's own game then applies it,
    /// resistances and all). Berserker, Executioner and a Battle Cry make it harder; Frostbite,
    /// Venom and Firebrand add frost, poison and fire, which the game turns into its own slowing,
    /// sickness and burning; Bloodthirst heals. Then the strikes: Chain Lightning arcs to monsters
    /// nearby, Yeeter launches the monster (on the game that runs it), and Loki's Trick asks the
    /// host to turn it. Splitting Shot splits arrows and bolts as they're shot.
    ///
    /// Hits a perk deals itself (an arc, a blast, thorns) get none of this, so nothing chains forever.
    /// </summary>
    internal static class PerkStrikes
    {
        /// <summary>Asks the game that runs a creature to launch it: the hit's direction.</summary>
        public const string LaunchRpc = "ValhallaGauntlet_Launch";

        /// <summary>Asks the host to turn a monster (Loki's Trick).</summary>
        public const string CharmRpc = "ValhallaGauntlet_Charm";

        /// <summary>Splitting Shot: degrees between arrows.</summary>
        private const float SplitAngle = 6f;

        /// <summary>Yeeter: how fast a launched monster goes up and away, and the shove that comes with it.</summary>
        private const float LaunchUp = 9f;
        private const float LaunchAway = 5f;
        private const float LaunchPush = 60f;

        private static readonly List<Character> near = new List<Character>();

        /// <summary>While a perk deals its own hit: no perk adds to that one.</summary>
        public static bool Dealing { get; private set; }

        /// <summary>A hit a perk deals itself, from this game.</summary>
        public static void Deal(Character target, HitData hit)
        {
            if (!target) return;
            Dealing = true;
            try
            {
                target.Damage(hit);
            }
            finally
            {
                Dealing = false;
            }
        }

        /// <summary>One of the run's monsters, alive and not turned to the fighters' side.</summary>
        public static bool IsArenaMonster(Character c) =>
            c && !c.IsPlayer() && !c.IsDead() && !c.IsTamed() && GauntletSpawner.GetRunId(c) != 0 && !GauntletBot.IsBot(c);

        private static int Steps(Perk perk) => PerkEffects.Steps(perk);

        /// <summary>Burning, poison and frost ticks were made stronger with the hit that started them.</summary>
        private static bool OverTime(HitData hit) =>
            hit.m_hitType == HitData.HitType.Burning || hit.m_hitType == HitData.HitType.Poisoned ||
            hit.m_hitType == HitData.HitType.Freezing;

        [HarmonyPatch(typeof(Character), nameof(Character.Damage), typeof(HitData))]
        private static class HarderHits
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                Player player = Player.m_localPlayer;
                if (Dealing || hit == null || !player || hit.m_attacker != player.GetZDOID() || __instance == player) return;
                if (OverTime(hit) || !IsArenaMonster(__instance)) return;

#if DEBUG
                float before = hit.GetTotalDamage();
#endif
                float scale = 1f + Steps(Perk.Berserker) * GauntletPerks.BerserkerDamage + PerkEffects.BattleCryDamage;
                int execute = Steps(Perk.Executioner);
                if (execute > 0 && __instance.GetHealthPercentage() < GauntletPerks.ExecutionerBelow)
                {
                    scale += execute * GauntletPerks.ExecutionerDamage;
                }

                if (scale != 1f) hit.m_damage.Modify(scale);
                float dealt = hit.GetTotalDamage();
                if (dealt <= 0f) return;

                hit.m_damage.m_frost += dealt * Steps(Perk.Frostbite) * GauntletPerks.FrostbiteShare;
                hit.m_damage.m_poison += dealt * Steps(Perk.Venom) * GauntletPerks.VenomShare;
                hit.m_damage.m_fire += dealt * Steps(Perk.Firebrand) * GauntletPerks.FirebrandShare;
#if DEBUG
                if (hit.GetTotalDamage() != before)
                    Jotunn.Logger.LogInfo($"Perks: hit on {__instance.m_name} {before:0.#} -> {hit.GetTotalDamage():0.#} ({hit.m_damage})");
#endif

                int bloodthirst = Steps(Perk.Bloodthirst);
                if (bloodthirst > 0 && !player.IsDead())
                {
                    float heal = dealt * bloodthirst * GauntletPerks.BloodthirstShare;
                    if (heal > 0f) player.Heal(heal, true);
                }

                Chain(player, __instance, dealt, Steps(Perk.ChainLightning));
                Yeet(player, __instance, hit, Steps(Perk.Yeeter));
                Trick(__instance, Steps(Perk.LokisTrick));
            }
        }

        // ---- Chain Lightning

        /// <summary>Lightning jumps from the monster hit to the nearest monster it hasn't struck, and on, once per step and once more.</summary>
        private static void Chain(Player player, Character first, float dealt, int steps)
        {
            if (steps <= 0) return;
            float damage = dealt * GauntletPerks.ChainShare;
            if (damage < 0.5f) return;

            var struck = new HashSet<Character> { first };
            Character from = first;
            for (int jump = 0; jump < steps + 1; jump++)
            {
                near.Clear();
                Character.GetCharactersInRange(from.transform.position, GauntletPerks.ChainRange, near);
                Character next = null;
                float best = float.MaxValue;
                foreach (Character c in near)
                {
                    if (struck.Contains(c) || !IsArenaMonster(c)) continue;
                    float d = (c.transform.position - from.transform.position).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    next = c;
                }

                if (!next) break;
                struck.Add(next);
                Vector3 a = from.GetCenterPoint();
                Vector3 b = next.GetCenterPoint();
                var hit = new HitData();
                hit.m_damage.m_lightning = damage;
                hit.m_point = b;
                hit.m_dir = (b - a).normalized;
                hit.m_hitType = HitData.HitType.PlayerHit;
                hit.SetAttacker(player);
                Deal(next, hit);
                PerkFx.Broadcast(PerkFxKind.Arc, a, b);
                from = next;
            }
        }

        // ---- Yeeter

        private static void Yeet(Player player, Character target, HitData hit, int steps)
        {
            if (steps <= 0 || target.IsBoss() || Random.value >= steps * GauntletPerks.YeeterChance) return;
            Vector3 dir = hit.m_dir;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = target.transform.position - player.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = player.transform.forward;
            target.m_nview.InvokeRPC(LaunchRpc, dir.normalized);
        }

        /// <summary>On the game that runs it: up it goes.</summary>
        private static void Launch(Character c, Vector3 dir)
        {
            if (!c || !c.m_nview || !c.m_nview.IsOwner() || c.IsDead() || c.IsBoss() || c.IsFlying() || !c.m_body) return;
            c.ApplyPushback(dir, LaunchPush);
            Vector3 v = dir * LaunchAway;
            v.y = LaunchUp;
            c.ForceJump(v, false);
        }

        /// <summary>Every creature can be launched, by whoever's game runs it.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Awake))]
        private static class Launchable
        {
            private static void Postfix(Character __instance)
            {
                if (__instance.IsPlayer() || !__instance.m_nview || !__instance.m_nview.IsValid()) return;
                Character c = __instance;
                __instance.m_nview.Register<Vector3>(LaunchRpc, (sender, dir) => Launch(c, dir));
            }
        }

        // ---- Loki's Trick

        private static void Trick(Character target, int steps)
        {
            if (steps <= 0 || target.IsBoss() || Random.value >= steps * GauntletPerks.LokiChance) return;
            ArenaProps.ToHost(CharmRpc, target.GetZDOID());
        }

        // ---- Splitting Shot

        /// <summary>An arrow or bolt this player shoots comes with more, fanned out either side.</summary>
        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
        private static class SplitArrows
        {
            private static bool splitting;

            private static void Postfix(Projectile __instance, Character owner, Vector3 velocity, float hitNoise, HitData hitData,
                ItemDrop.ItemData item, ItemDrop.ItemData ammo)
            {
                if (splitting || !owner || owner != Player.m_localPlayer || item == null || !ZNetScene.instance) return;
                Skills.SkillType skill = item.m_shared.m_skillType;
                if (skill != Skills.SkillType.Bows && skill != Skills.SkillType.Crossbows) return;
                int steps = Steps(Perk.SplittingShot);
                if (steps <= 0) return;

                GameObject prefab = ZNetScene.instance.GetPrefab(Utils.GetPrefabName(__instance.gameObject));
                if (!prefab) return;

                splitting = true;
                try
                {
                    for (int k = 1; k <= steps * GauntletPerks.SplitArrows / 2; k++)
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 v = Quaternion.AngleAxis(side * SplitAngle * k, Vector3.up) * velocity;
                            GameObject go = Object.Instantiate(prefab, __instance.transform.position, Quaternion.LookRotation(v));
                            IProjectile projectile = go.GetComponent<IProjectile>();
                            if (projectile == null)
                            {
                                ZNetScene.instance.Destroy(go);
                                continue;
                            }

                            projectile.Setup(owner, v, hitNoise, hitData?.Clone(), item, ammo);
                        }
                    }
                }
                finally
                {
                    splitting = false;
                }
            }
        }
    }
}
