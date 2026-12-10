using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet.Armory
{
    /// <summary>Early-biome eitr-weave: one star per biome, replaced by real robes in the Mistlands.</summary>
    internal static class MageRobeClones
    {
        public const string Chest = "VG_ApprenticeRobe";
        public const string Legs = "VG_ApprenticeTrousers";
        public const string Hood = "VG_ApprenticeHood";
        public const int MaxQuality = 5;
        public const float BaseArmor = 2f;
        public const float ArmorPerQuality = 2f;
        public const float EitrRegen = 0.05f;

        public static void Register() => PrefabManager.OnVanillaPrefabsAvailable += Create;

        private static void Create()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            Make(Chest, "ArmorMageChest", "Apprentice Robe");
            Make(Legs, "ArmorMageLegs", "Apprentice Trousers");
            Make(Hood, "HelmetMage", "Apprentice Hood");
        }

        private static void Make(string name, string template, string title)
        {
            if (!PrefabManager.Instance.GetPrefab(template))
            {
                Jotunn.Logger.LogWarning($"No '{template}' to make {title} from.");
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
            shared.m_name = title;
            shared.m_description = "The arena's apprentice eitr-weave. Light protection that grows with each biome, with a little faster eitr recovery.";
            shared.m_armor = BaseArmor;
            shared.m_armorPerLevel = ArmorPerQuality;
            shared.m_maxQuality = MaxQuality;
            shared.m_eitrRegenModifier = EitrRegen;
            shared.m_setName = "";
            shared.m_setSize = 0;
            shared.m_setStatusEffect = null;
            shared.m_equipStatusEffect = null;
            shared.m_useDurability = false;
            ItemManager.Instance.AddItem(new CustomItem(prefab, false));
            ArenaRecipes.Add(prefab); // upgraded at the Galdr table, like real eitr-weave
        }
    }
}
