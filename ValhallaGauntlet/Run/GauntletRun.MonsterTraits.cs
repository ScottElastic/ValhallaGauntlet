using System.Collections.Generic;
using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    internal partial class GauntletRun
    {
        // Retained after a corpse disappears: a remote owner's death report can arrive after
        // its ZDO deletion. Removed on report, requeue, cleanup or next wave; never paid twice.
        private readonly Dictionary<ZDOID, SpawnOrder> explosiveSources = new Dictionary<ZDOID, SpawnOrder>();

        internal bool IsCurrentTraitWave(int run, int wave) => IsActive && run == runId && wave == Wave &&
            (Phase == RunPhase.Spawning || Phase == RunPhase.Fighting);

        public void ReportMonsterBurst(long sender, ZDOID victim, int run, Vector3 position)
        {
            if (!ZNet.instance || !RunHost.IsMe || !IsActive || site == null || run != runId ||
                (Phase != RunPhase.Spawning && Phase != RunPhase.Fighting)) return;
            if (sender != 0 && !RunHost.Knows(sender)) return;
            if (!explosiveSources.TryGetValue(victim, out SpawnOrder order)) return;
            if (!Finite(position) || !site.Contains(position, LeashMargin)) return;
            ZDO zdo = ZDOMan.instance?.GetZDO(victim);
            long owner = sender == 0 ? ZDOMan.GetSessionID() : sender;
            if (zdo != null && (zdo.GetOwner() != owner || zdo.GetInt(GauntletSpawner.RunKey) != run)) return;

            explosiveSources.Remove(victim);
            var pkg = new ZPackage();
            pkg.Write(victim);
            pkg.Write(runId);
            pkg.Write(Wave);
            pkg.Write(position);
            pkg.Write(MonsterTraits.BurstDamage(order.Creature.Tier));
            ZRoutedRpc.instance?.InvokeRoutedRPC(ZRoutedRpc.Everybody, MonsterTraitEffects.BurstRpc, pkg);
        }

        // Only the run leader schedules volleys. A change of creature owner cannot reset the timer.
        private void TrySpit(Mob mob, Character source)
        {
            if (Paused || !IsCurrentTraitWave(runId, Wave) || !source || source.IsDead() ||
                source.IsTamed() || source.IsBoss() || charmed.ContainsKey(mob.Id) || IsPolymorphed(source)) return;
            if (mob.NextSpit == 0f) mob.NextSpit = Time.time + Random.Range(2f, 6f);
            // Advertise the scheduled volley without delaying it or changing its target checks.
            if (mob.WarnedSpit != mob.NextSpit && mob.NextSpit - Time.time <= 1.25f)
            {
                mob.WarnedSpit = mob.NextSpit;
                GauntletArt.Signal(mob.Id, GauntletArt.Cue.Tar, source.transform.position);
            }
            if (Time.time < mob.NextSpit || UltimateEffects.IsFrozen(source) || source.IsStaggering() ||
                source.InAttack() || !site.Contains(source.transform.position) || site.InArmory(source.transform.position)) return;

            Vector3 from = source.GetCenterPoint();
            float best = 24f * 24f;
            Vector3 aim = Vector3.zero;
            int mask = LayerMask.GetMask("Default", "static_solid", "piece", "terrain");
            foreach (Fighter f in fighters)
            {
                if (!f.InFight || !f.WasAlive || f.Self.IsNone()) continue;
                GameObject go = ZNetScene.instance.FindInstance(f.Self);
                Character target = go ? go.GetComponent<Character>() : null;
                if (!target || target.IsDead() || target.IsTeleporting() || target.IsAttached() ||
                    !site.Contains(target.transform.position) || site.InArmory(target.transform.position)) continue;
                Vector3 point = target.GetCenterPoint();
                float distance = (point - from).sqrMagnitude;
                if (distance < 4f || distance > best ||
                    Physics.Linecast(from, point, mask, QueryTriggerInteraction.Ignore)) continue;
                best = distance;
                aim = point - from;
            }
            if (aim == Vector3.zero) return;
            mob.NextSpit = Time.time + Random.Range(8f, 12f);
            GauntletArt.Signal(mob.Id, GauntletArt.Cue.Fired, from);
            SpitTar(source, from, aim, mob.Order.Creature.Tier);
        }

        // Read the Growth's own projectile and status effect without changing any shared prefab.
        private static bool missingTar;
        private void SpitTar(Character source, Vector3 from, Vector3 aim, int tier)
        {
            GameObject growth = ZNetScene.instance.GetPrefab("BlobTar");
            Humanoid blob = growth ? growth.GetComponent<Humanoid>() : null;
            if (blob && blob.m_defaultItems != null)
            {
                foreach (GameObject item in blob.m_defaultItems)
                {
                    ItemDrop drop = item ? item.GetComponent<ItemDrop>() : null;
                    if (!drop) continue;
                    var shared = drop.m_itemData.m_shared;
                    var attack = shared.m_attack;
                    GameObject prefab = attack?.m_attackProjectile;
                    if (!prefab || !prefab.GetComponent<Projectile>()) continue;

                    var speed = Mathf.Clamp(attack.m_projectileVel, 14f, 24f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 velocity = Quaternion.AngleAxis(i * 7f, Vector3.up) * aim.normalized * speed;
                        var shot = Object.Instantiate(prefab, from, Quaternion.LookRotation(velocity)).GetComponent<Projectile>();
                        velocity.y += 0.5f * shot.m_gravity * aim.magnitude / speed;
                        int status = shared.m_attackStatusEffect ? shared.m_attackStatusEffect.NameHash() :
                            !string.IsNullOrEmpty(shot.m_statusEffect) ? shot.m_statusEffect.GetStableHashCode() : shot.m_statusEffectHash;
                        if (status == 0 && ObjectDB.instance)
                        {
                            var slow = ObjectDB.instance.GetStatusEffect("Tared".GetStableHashCode()) ??
                                       ObjectDB.instance.GetStatusEffect("Tarred".GetStableHashCode());
                            if (slow) status = slow.NameHash();
                        }
                        var hit = new HitData
                        {
                            m_hitType = HitData.HitType.EnemyHit, m_statusEffectHash = status,
                            m_dodgeable = true, m_blockable = true, m_pushForce = 2f,
                        };
                        hit.m_damage.m_blunt = 3f + tier * 2f;
                        hit.m_damage.m_poison = 3f + tier;
                        hit.SetAttacker(source);
                        shot.m_ttl = 2f;
                        TarVolley volley = shot.gameObject.AddComponent<TarVolley>();
                        volley.Run = runId;
                        volley.Wave = Wave;
                        shot.Setup(source, velocity, 5f, hit, drop.m_itemData, null);
                    }
                    return;
                }
            }
            if (missingTar) return;
            missingTar = true;
            Jotunn.Logger.LogWarning("Vomiting: could not find the Growth's tar projectile.");
        }

        private sealed class TarVolley : MonoBehaviour
        {
            public int Run, Wave;
        }

        // Only this volley is limited to participants. Leave ordinary Growth attacks alone.
        [HarmonyLib.HarmonyPatch(typeof(Projectile), "IsValidTarget")]
        private static class TarTargets
        {
            private static bool Prefix(Projectile __instance, IDestructible __0, ref bool __result)
            {
                // Terrain and cover must still stop a shot. Only filter character hits.
                if (!(__0 is Character c) || !__instance.TryGetComponent(out TarVolley tar)) return true;
                var game = Instance;
                __result = game && game.runId == tar.Run && !game.Paused &&
                    game.IsCurrentTraitWave(tar.Run, tar.Wave) && !c.IsDead() &&
                    game.site.Contains(c.transform.position) && !game.site.InArmory(c.transform.position) &&
                    game.fighters.Exists(f => f.InFight && f.Self == c.GetZDOID());
                return false;
            }
        }

        private static bool Finite(Vector3 p) =>
            !float.IsNaN(p.x) && !float.IsInfinity(p.x) && !float.IsNaN(p.y) &&
            !float.IsInfinity(p.y) && !float.IsNaN(p.z) && !float.IsInfinity(p.z);
    }
}
