using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    internal static class ArenaBallistas
    {
        internal const string Prefab = "piece_turret";
        internal const string Ammo = "TurretBoltWood";
        internal const string Role = "ballista";
        internal static readonly int RunKey = "ValhallaGauntlet.BallistaRun".GetStableHashCode();
        private static readonly int RangeKey = "ValhallaGauntlet.BallistaRange".GetStableHashCode();
        private static readonly int SightMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");

        internal static bool Available() => ZNetScene.instance &&
            ZNetScene.instance.GetPrefab(Prefab)?.GetComponent<Turret>() &&
            ZNetScene.instance.GetPrefab(Ammo)?.GetComponent<ItemDrop>() &&
            ZNetScene.instance.GetPrefab(ArenaLayout.Floor);

        internal static int RunOf(ZNetView view) => view && view.IsValid() ? view.GetZDO().GetInt(RunKey) : 0;
        private static bool IsBallista(Turret turret) => turret && RunOf(turret.m_nview) != 0;
        internal static bool Hostile(Character c) => c && !c.IsPlayer() && !c.IsDead() &&
            !c.IsTamed() && !Bots.GauntletBot.IsBot(c) && c.m_faction != Character.Faction.Players && GauntletRun.AllyOf(c) == 0 && GauntletSpawner.GetRunId(c) != 0;

        internal static bool Build(ArenaSite site, int run, int slot)
        {
            if (site == null || !Available() || !ZNet.instance.IsServer()) return false;
            var made = new List<GameObject>();
            bool success = false;
            try
            {
                // The four solid walls, away from the open monster pens. Foundations extend inward.
                float yaw = (slot + 1) * 90f;
                Vector3 outward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Vector3 local = outward * (site.Layout.Apothem - 0.75f);
                local.y = site.Layout.WallHeight;
                Quaternion facing = site.Rotation(-outward);
                GameObject platform = Place(ArenaLayout.Floor, site.ToWorld(local) - Vector3.up, facing);
                made.Add(platform);
                Stamp(platform, run, $"ballista-base:{slot}");
                GameObject piece = Place(Prefab, site.ToWorld(local) + Vector3.up * 0.05f, facing);
                made.Add(piece);
                Stamp(piece, run, $"{Role}:{slot}");
                Turret turret = piece.GetComponent<Turret>();
                turret.m_nview.GetZDO().Set(RangeKey, site.Layout.Apothem * 2f + 10f);
                if (!Configure(turret)) return false;
                success = true;
                Jotunn.Logger.LogInfo($"Bought arena ballista {slot + 1} for run {run}.");
                return true;
            }
            finally
            {
                if (!success)
                    foreach (GameObject piece in made)
                        if (piece) ZNetScene.instance.Destroy(piece);
            }
        }

        private static GameObject Place(string name, Vector3 foot, Quaternion facing)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(name);
            Bounds? bounds = ArenaCommand.ColliderBounds(prefab);
            Vector3 offset = bounds.HasValue ? new Vector3(-bounds.Value.center.x, -bounds.Value.min.y, -bounds.Value.center.z) : Vector3.zero;
            return UnityEngine.Object.Instantiate(prefab, foot + facing * offset, facing);
        }

        private static void Stamp(GameObject piece, int run, string role)
        {
            ZNetView view = piece ? piece.GetComponent<ZNetView>() : null;
            if (!view || !view.IsValid()) throw new InvalidOperationException("Ballista piece has no network object.");
            view.GetZDO().Set(RunKey, run);
            ArenaPieces.Tag(piece, role);
        }

        private static bool Configure(Turret turret)
        {
            GameObject ammo = ZNetScene.instance ? ZNetScene.instance.GetPrefab(Ammo) : null;
            if (!turret || !ammo) return false;
            turret.m_defaultAmmo = ammo.GetComponent<ItemDrop>();
            turret.m_maxAmmo = 0; // Vanilla explicitly supports infinite ammunition with a default ammo item.
            turret.m_targetPlayers = false;
            turret.m_targetTamed = false;
            turret.m_targetTamedConfig = false;
            turret.m_targetEnemies = true;
            turret.m_horizontalAngle = 70f;
            turret.m_viewDistance = turret.m_nview.GetZDO().GetFloat(RangeKey, 70f);
            turret.m_attackCooldown = 3f;
            return turret.m_defaultAmmo;
        }

        // Also catches saved remnants after a host crash as their sectors load.
        internal static void Sweep(int run)
        {
            if (!ZNetScene.instance || !ZNet.instance || !ZNet.instance.IsServer()) return;
            foreach (ZNetView view in ZNetScene.instance.m_instances.Values.ToList())
            {
                int ownerRun = RunOf(view);
                if (ownerRun == 0) continue;
                if (!view.IsOwner()) view.ClaimOwnership();
                if (ownerRun != run) ZNetScene.instance.Destroy(view.gameObject);
            }
        }

        private static bool Armed(Turret turret) => ZNet.instance && ZNet.instance.IsServer() &&
            GauntletRun.Instance && GauntletRun.Instance.BallistasArmed &&
            RunOf(turret.m_nview) == GauntletRun.Instance.BallistaRun;

        private static bool ClearShot(Turret turret, Character target)
        {
            Vector3 from = turret.m_eye.transform.position;
            Vector3 to = target.GetCenterPoint();
            if (Vector3.Distance(from, to) > turret.m_viewDistance) return false;
            Vector3 flat = to - turret.transform.position;
            flat.y = 0;
            if (Vector3.Angle(turret.transform.forward, flat) > turret.m_horizontalAngle) return false;
            // Ignore the firing turret and character colliders; terrain and arena cover still block shots.
            return !Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to),
                SightMask, QueryTriggerInteraction.Ignore).Any(hit =>
                    !hit.collider.transform.IsChildOf(turret.transform) &&
                    !hit.collider.GetComponentInParent<Character>());
        }

        [HarmonyPatch(typeof(Turret), "FixedUpdate")]
        private static class Settings
        {
            private static bool Prefix(Turret __instance) => !IsBallista(__instance) || Configure(__instance);
        }

        [HarmonyPatch(typeof(Turret), "UpdateTarget")]
        private static class WaveTargets
        {
            private static bool Prefix(Turret __instance, float __0)
            {
                if (!IsBallista(__instance)) return true;
                Character target = null;
                if (Armed(__instance))
                {
                    __instance.m_updateTargetTimer -= __0;
                    bool valid = GauntletRun.Instance.BallistaEnemy(__instance.m_target);
                    if (__instance.m_updateTargetTimer > 0 && valid) return false;
                    __instance.m_updateTargetTimer = 0.5f;
                    target = Character.GetAllCharacters()
                        .Where(c => GauntletRun.Instance.BallistaEnemy(c) && ClearShot(__instance, c))
                        .OrderBy(c => (c.transform.position - __instance.transform.position).sqrMagnitude).FirstOrDefault();
                }
                if (target != __instance.m_target)
                    __instance.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_SetTarget", target ? target.GetZDOID() : ZDOID.None);
                return false;
            }
        }

        [HarmonyPatch(typeof(Turret), "UpdateAttack")]
        private static class OnlyDuringWaves
        {
            private static bool Prefix(Turret __instance) => !IsBallista(__instance) ||
                (Armed(__instance) && GauntletRun.Instance.BallistaEnemy(__instance.m_target) && ClearShot(__instance, __instance.m_target));
        }

        private static int firingRun;
        [HarmonyPatch(typeof(Turret), nameof(Turret.ShootProjectile))]
        private static class ArenaShot
        {
            private static bool Prefix(Turret __instance, out int __state)
            {
                __state = firingRun;
                if (!IsBallista(__instance)) return true;
                if (!Armed(__instance) || !GauntletRun.Instance.BallistaEnemy(__instance.m_target) ||
                    !ClearShot(__instance, __instance.m_target)) return false;
                firingRun = RunOf(__instance.m_nview);
                return true;
            }
            private static void Finalizer(int __state) => firingRun = __state;
        }

        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
        private static class MarkShot
        {
            private static void Prefix(Projectile __instance, HitData __3)
            {
                if (firingRun == 0 || __3 == null) return;
                int tier = WavePlanner.TierFor(GauntletRun.Instance.Wave, GauntletConfig.ToWaveSettings());
                __3.m_damage = new HitData.DamageTypes { m_pierce = 25f + 15f * Mathf.Clamp(tier, 0, 7) };
                __3.m_hitType = PerkHit.ArenaBallista;
                __instance.m_aoe = 0f;
                __instance.m_respawnItemOnHit = false; // Infinite ammunition must not produce loot.
                if (__instance.m_nview && __instance.m_nview.IsValid()) __instance.m_nview.GetZDO().Set(RunKey, firingRun);
            }
        }

        [HarmonyPatch(typeof(Projectile), "IsValidTarget")]
        private static class BoltsPassFriends
        {
            private static bool Prefix(Projectile __instance, IDestructible __0, ref bool __result)
            {
                int run = RunOf(__instance.m_nview);
                if (run == 0 || !(__0 is Character c)) return true;
                __result = GauntletRun.Instance && GauntletRun.Instance.BallistaRun == run &&
                    GauntletRun.Instance.BallistaEnemy(c);
                return false;
            }
        }

        // The hit marker survives the network damage RPC, covering targets owned by another player.
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class NoFriendlyDamage
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(Character __instance, HitData hit) =>
                hit == null || hit.m_hitType != PerkHit.ArenaBallista || Hostile(__instance);
        }

        [HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
        private static class HarmlessWorldImpact
        {
            private static void Prefix(Projectile __instance, Collider __0)
            {
                if (RunOf(__instance.m_nview) == 0) return;
                GameObject hit = __0 ? Projectile.FindHitObject(__0) : null;
                if (hit && hit.GetComponent<Character>()) return;
                // Still stop on terrain, cover and buildings, without damaging them or trees.
                __instance.m_damage = default;
                __instance.m_attackForce = 0f;
                __instance.m_statusEffectHash = 0;
            }
        }

        [HarmonyPatch(typeof(Turret), nameof(Turret.UseItem))]
        private static class NoReloadOrTrophies
        {
            private static bool Prefix(Turret __instance, ref bool __result)
            {
                if (!IsBallista(__instance)) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(Turret), nameof(Turret.GetHoverText))]
        private static class Description
        {
            private static bool Prefix(Turret __instance, ref string __result)
            {
                if (!IsBallista(__instance)) return true;
                __result = "Arena Ballista\nUnlimited ammo · wave enemies only · this run only";
                return false;
            }
        }
    }
}
