using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    internal partial class GauntletRun
    {
        private static readonly int PolymorphKey = "ValhallaGauntlet.Polymorph".GetStableHashCode();
        private const string ChickenPrefab = "Chicken";

        private sealed class PolymorphState
        {
            public Mob Mob;
            public float Until;
            public float MaxHealth;
            public float HealthCeiling;
        }

        private readonly Dictionary<ZDOID, PolymorphState> polymorphed = new Dictionary<ZDOID, PolymorphState>();
        // Late damage/death reports for the removed form must not award a second kill or proc.
        private readonly HashSet<ZDOID> replacedMonsters = new HashSet<ZDOID>();

        public static bool IsPolymorphed(Character c) => c && c.m_nview && c.m_nview.IsValid() &&
            c.m_nview.GetZDO().GetBool(PolymorphKey);

        /// <summary>Every peer applies these, including after an ownership transfer or reload.</summary>
        public static void ApplyPolymorphRules(Character c)
        {
            if (!IsPolymorphed(c)) return;
            GauntletSpawner.SuppressLoot(c);
            Growup grow = c.GetComponent<Growup>();
            if (grow) grow.enabled = false;
            Procreation breed = c.GetComponent<Procreation>();
            if (breed) breed.enabled = false;
            Tameable tame = c.GetComponent<Tameable>();
            if (tame) tame.enabled = false;
        }

        /// <summary>Replace one tracked enemy in place: no extra kill, spawn budget or loot.</summary>
        private bool TryPolymorph(Mob mob, ZDO original, float remainingHealth, float reportedMaxHealth)
        {
            if (!ZNetScene.instance) return false;
            GameObject prefab = ZNetScene.instance.GetPrefab(ChickenPrefab);
            ZNetView originalView = ZNetScene.instance.FindInstance(original);
            Character source = originalView ? originalView.GetComponent<Character>() : null;
            if (!prefab || !source || source.IsDead() || source.IsBoss() || source.IsTamed() || GoldenFuling.Is(source)) return false;
            // The owner's hit report can beat its ZDO update to the host. Never restore pre-hit health.
            float health = Mathf.Min(source.GetHealth(), remainingHealth);
            float maxHealth = reportedMaxHealth;
            if (health <= 0f || maxHealth <= 0f) return false;

            GameObject go = Object.Instantiate(prefab, original.GetPosition(), source.transform.rotation);
            Character chicken = go.GetComponent<Character>();
            ZNetView view = go.GetComponent<ZNetView>();
            if (!chicken || !view || !view.IsValid())
            {
                GauntletSpawner.Despawn(go);
                return false;
            }

            ZDO zdo = view.GetZDO();
            zdo.Set(GauntletSpawner.RunKey, runId);
            zdo.Set(PolymorphKey, true);
            GauntletArt.Stamp(zdo, GauntletArt.HatKey, GauntletPerks.PolymorphSeconds);
            SetFormHealth(chicken, maxHealth, health);
            GauntletSpawner.ApplyArenaRules(chicken);
            ApplyPolymorphRules(chicken);

            ZDOID old = mob.Id;
            mob.Id = zdo.m_uid;
            mob.OutsideSeconds = mob.OwnerlessSeconds = 0f;
            polymorphed[mob.Id] = new PolymorphState
            {
                Mob = mob, Until = Time.time + GauntletPerks.PolymorphSeconds, MaxHealth = maxHealth, HealthCeiling = health,
            };
            replacedMonsters.Add(old);
            explosiveSources.Remove(old); // Removing a form is not an explosive death.
            GauntletSpawner.Destroy(original);
            PerkFx.Broadcast(PerkFxKind.Polymorph, chicken.GetCenterPoint());
            return true;
        }

        private static void SetFormHealth(Character c, float maximum, float health)
        {
            c.m_nview.GetZDO().Set(GauntletSpawner.MaxHealthKey, maximum);
            c.SetMaxHealth(maximum);
            // SetHealth can skip a write when health equals the prefab's cached initial value.
            // Seed the ZDO explicitly so its missing-health fallback cannot become the new maximum.
            c.m_nview.GetZDO().Set(ZDOVars.s_health, health);
            c.SetHealth(health);
        }

        private void MaintainPolymorphs()
        {
            foreach (KeyValuePair<ZDOID, PolymorphState> entry in polymorphed.ToList())
            {
                PolymorphState state = entry.Value;
                ZDO zdo = ZDOMan.instance.GetZDO(entry.Key);
                if (zdo == null || !mobs.Contains(state.Mob))
                {
                    // A killed chicken stays dead; leashed/requeued creatures use the original order.
                    polymorphed.Remove(entry.Key);
                    continue;
                }
                if (Time.time < state.Until || !ZNetScene.instance) continue;
                ZNetView view = ZNetScene.instance.FindInstance(zdo);
                Character chicken = view ? view.GetComponent<Character>() : null;
                if (!chicken || chicken.IsDead() || chicken.GetHealth() <= 0f) continue;

                float health = Mathf.Min(chicken.GetHealth(), state.HealthCeiling);
                if (health <= 0f) continue;
                Character restored = GauntletSpawner.Spawn(state.Mob.Order, zdo.GetPosition(), runId);
                if (!restored) continue; // Keep tracking the chicken and retry, never lose a wave slot.
                SetFormHealth(restored, state.MaxHealth, Mathf.Min(health, state.MaxHealth));
                state.Mob.Id = restored.GetZDOID();
                state.Mob.OutsideSeconds = state.Mob.OwnerlessSeconds = 0f;
                if ((state.Mob.Order.Traits & MonsterTrait.Explosive) != 0)
                    explosiveSources[state.Mob.Id] = state.Mob.Order;
                replacedMonsters.Add(entry.Key);
                polymorphed.Remove(entry.Key);
                GauntletSpawner.Destroy(zdo);
                PerkFx.Broadcast(PerkFxKind.Polymorph, restored.GetCenterPoint());
            }
        }
    }
}
