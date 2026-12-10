using System;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet.Armory
{
    /// <summary>The element of a mage's staff, rolled for each biome.</summary>
    internal enum StaffElement
    {
        Fire,
        Frost,
        Poison,
    }

    /// <summary>
    /// The armory's own staves, so a mage can cast from the Meadows on: copies of the Mistlands'
    /// Staff of Embers (fire) and Staff of Frost (frost, and poison with its damage turned to
    /// poison), much weaker at 1 star and stronger with each one. The armory hands them out at a
    /// star per biome, so a Mistlands one (6 stars) is about as strong as the real thing. They
    /// don't wear out and can't be crafted, but the Galdr table upgrades them (<see cref="ArenaRecipes"/>).
    /// </summary>
    internal static class StaffClones
    {
        public const string FirePrefab = "VG_StaffCinders";
        public const string FrostPrefab = "VG_StaffRime";
        public const string PoisonPrefab = "VG_StaffVenom";

        public const int MaxQuality = 8;

        /// <summary>The share of the template's damage at 1 star, and what each star adds: 30%, 43%, 56% ... 95% at 6, 121% at 8.</summary>
        public const float BaseShare = 0.30f;
        public const float ShareStep = 0.13f;

        /// <summary>The share of the template's eitr a cast costs.</summary>
        public const float EitrShare = 0.6f;

        public static string Prefab(StaffElement element) => element switch
        {
            StaffElement.Fire => FirePrefab,
            StaffElement.Poison => PoisonPrefab,
            _ => FrostPrefab,
        };

        public static bool IsClone(string prefab) => prefab == FirePrefab || prefab == FrostPrefab || prefab == PoisonPrefab;

        /// <summary>The stars a tier's staff has: one more each biome.</summary>
        public static int QualityFor(int tier) => Mathf.Clamp(tier + 1, 1, MaxQuality);

        public static void Register() => PrefabManager.OnVanillaPrefabsAvailable += Create;

        private static void Create()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            Make(FirePrefab, "StaffFireball", "Staff of Cinders",
                "One of the arena's staves: a lesser Staff of Embers, hurling fire that bursts where it lands.", d => d);
            Make(FrostPrefab, "StaffIceShards", "Staff of Rime",
                "One of the arena's staves: a lesser Staff of Frost, spraying shards of ice that slow what they hit.", d => d);
            Make(PoisonPrefab, "StaffIceShards", "Staff of Venom",
                "One of the arena's staves: its shards carry venom, which keeps hurting long after they hit.",
                d => new HitData.DamageTypes { m_poison = d.GetTotalDamage() * 1.2f });
        }

        private static void Make(string name, string template, string title, string description,
            Func<HitData.DamageTypes, HitData.DamageTypes> convert)
        {
            if (!PrefabManager.Instance.GetPrefab(template))
            {
                Jotunn.Logger.LogWarning($"No '{template}' to make {title} from; mages get none.");
                return;
            }

            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(name, template);
            ItemDrop drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
            if (!drop)
            {
                Jotunn.Logger.LogWarning($"Couldn't make {title}.");
                return;
            }

            ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
            HitData.DamageTypes full = convert(shared.m_damages);
            HitData.DamageTypes base1 = full;
            base1.Modify(BaseShare);
            HitData.DamageTypes perStar = full;
            perStar.Modify(ShareStep);

            shared.m_name = title;
            shared.m_description = description;
            shared.m_damages = base1;
            shared.m_damagesPerLevel = perStar;
            shared.m_maxQuality = MaxQuality;
            shared.m_useDurability = false;
            if (shared.m_attack != null) shared.m_attack.m_attackEitr *= EitrShare;
            if (shared.m_secondaryAttack != null) shared.m_secondaryAttack.m_attackEitr *= EitrShare;

            ItemManager.Instance.AddItem(new CustomItem(prefab, false));
            ArenaRecipes.Add(prefab);
        }
    }
}
