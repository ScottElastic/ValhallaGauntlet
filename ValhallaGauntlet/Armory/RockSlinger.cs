using System;
using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet.Armory
{
    /// <summary>The Meadows mage's single-target alternative to Cinders and Rime.</summary>
    internal static class RockSlinger
    {
        public const string Prefab = "VG_RockSlinger";
        private const string StonePrefab = "VG_RockSlingerStone";

        public static bool Configure(GameObject staff, ItemDrop.ItemData.SharedData shared)
        {
            var manager = PrefabManager.Instance;
            GameObject source = manager.GetPrefab("Greydwarf_throw_projectile");
            if (!source)
            {
                var throwItem = manager.GetPrefab("Greydwarf_throw")?.GetComponent<ItemDrop>();
                source = throwItem?.m_itemData.m_shared.m_attack?.m_attackProjectile;
            }
            if (!source || !source.GetComponent<Projectile>() || shared.m_attack == null) return false;

            // A separate network prefab keeps Split Cast working and leaves enemy throws alone.
            GameObject stone = manager.CreateClonedPrefab(StonePrefab, source);
            Projectile shot = stone ? stone.GetComponent<Projectile>() : null;
            if (!shot) return false;
            shot.m_aoe = 0f;
            shot.m_hitOwner = shot.m_hitFriendly = false;
            shot.m_respawnItemOnHit = shot.m_spawnOnTtl = false;
            shot.m_spawnOnHit = null;
            shot.m_randomSpawnOnHit = new System.Collections.Generic.List<GameObject>();
            shot.m_statusEffect = "";
            shot.m_gravity = 9f;
            shot.m_drag = 0f;
            shot.m_ttl = 3f;
            shot.m_rayRadius = .14f;
            manager.AddPrefab(new CustomPrefab(stone, fixReference: false));

            Tune(shared);
            shared.m_attack.m_attackProjectile = stone;
            GameObject sound = manager.GetPrefab("sfx_stonegolem_attack_wosh");
            if (sound) shared.m_attack.m_triggerEffect = new EffectList
            {
                m_effectPrefabs = new[] { new EffectList.EffectData { m_prefab = sound, m_enabled = true, m_variant = -1 } }
            };

            // A missing cosmetic asset must never block the item or its upgrade recipe.
            try { Reskin(staff, shared); }
            catch (Exception ex) { Jotunn.Logger.LogWarning($"Rock Slinger appearance: {ex.Message}"); }
            return true;
        }

        // Keep the casting animation, skill and Galdr upgrades. Replace all fire damage and effects.
        internal static void Tune(ItemDrop.ItemData.SharedData shared)
        {
            shared.m_damages = new HitData.DamageTypes { m_blunt = 40f };
            shared.m_damagesPerLevel = new HitData.DamageTypes { m_blunt = 14f };
            shared.m_attackStatusEffect = null;
            shared.m_spawnOnHit = shared.m_spawnOnHitTerrain = null;
            shared.m_startEffect = shared.m_holdStartEffect = shared.m_triggerEffect = new EffectList();
            shared.m_hitEffect = shared.m_hitTerrainEffect = shared.m_trailStartEffect = new EffectList();
            Attack cast = shared.m_attack;
            cast.m_attackEitr = 8f;
            cast.m_projectiles = cast.m_projectileBursts = 1;
            cast.m_projectileVel = 32f;
            cast.m_launchAngle = 0f;
            cast.m_spawnOnHit = cast.m_spawnOnTrigger = null;
            cast.m_spawnOnHitChance = 0f;
            cast.m_startEffect = cast.m_triggerEffect = cast.m_burstEffect = new EffectList();
            cast.m_hitEffect = cast.m_hitTerrainEffect = cast.m_trailStartEffect = new EffectList();
            if (shared.m_secondaryAttack != null) shared.m_secondaryAttack.m_attackAnimation = "";
        }

        private static void Reskin(GameObject staff, ItemDrop.ItemData.SharedData shared)
        {
            Transform root = staff.transform.Find("attach") ?? staff.transform;
            foreach (Light light in root.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (ParticleSystemRenderer sparks in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                sparks.enabled = false;
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (!materials[i]) continue;
                    Material slate = new Material(materials[i]);
                    if (slate.HasProperty("_Color")) slate.color = new Color(.52f, .68f, .64f);
                    if (slate.HasProperty("_EmissionColor")) slate.SetColor("_EmissionColor", new Color(.08f, .36f, .30f));
                    materials[i] = slate;
                }
                renderer.sharedMaterials = materials;
            }

            // Use only the stone mesh and material, never a pickup, collider or network object.
            MeshFilter rock = PrefabManager.Instance.GetPrefab("Stone")?.GetComponentInChildren<MeshFilter>(true);
            MeshFilter shaft = root.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh)
                .OrderByDescending(m => m.sharedMesh.bounds.size.sqrMagnitude).FirstOrDefault();
            if (shaft && rock && rock.sharedMesh && rock.GetComponent<MeshRenderer>())
            {
                Bounds bounds = shaft.sharedMesh.bounds;
                int axis = bounds.size.x > bounds.size.y ? 0 : 1;
                if (bounds.size.z > bounds.size[axis]) axis = 2;
                Vector3 end = Vector3.zero;
                end[axis] = bounds.extents[axis];
                Vector3 a = root.InverseTransformPoint(shaft.transform.TransformPoint(bounds.center + end));
                Vector3 b = root.InverseTransformPoint(shaft.transform.TransformPoint(bounds.center - end));
                Vector3 head = a.sqrMagnitude >= b.sqrMagnitude ? a : b;
                Vector3 along = (head - (a + b) * .5f).normalized;
                Vector3 across = Vector3.Cross(along, Mathf.Abs(along.z) < .9f ? Vector3.forward : Vector3.up).normalized;
                CrownStone(root, rock, head - along * .09f, .32f, 20f);
                CrownStone(root, rock, head - along * .21f + across * .12f, .16f, 65f);
                CrownStone(root, rock, head - along * .21f - across * .12f, .16f, -65f);
            }

            Sprite icon = RenderManager.Instance.Render(root.gameObject, RenderManager.IsometricRotation);
            if (icon) shared.m_icons = new[] { icon };
        }

        private static void CrownStone(Transform root, MeshFilter rock, Vector3 center, float size, float angle)
        {
            Bounds bounds = rock.sharedMesh.bounds;
            float span = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (span <= .001f) return;
            var stone = new GameObject("Cairn");
            stone.layer = root.gameObject.layer;
            stone.transform.SetParent(root, false);
            stone.transform.localScale = Vector3.one * (size / span);
            stone.transform.localRotation = Quaternion.Euler(angle, 30f, angle);
            stone.transform.localPosition = center - stone.transform.localRotation * (bounds.center * (size / span));
            stone.AddComponent<MeshFilter>().sharedMesh = rock.sharedMesh;
            stone.AddComponent<MeshRenderer>().sharedMaterials = rock.GetComponent<MeshRenderer>().sharedMaterials;
        }
    }
}
