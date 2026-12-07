using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Armory
{
    /// <summary>
    /// Fills the armory between waves: gear on each player's station, arrows at its foot, and
    /// food and meads on the table. Runs on the host, which takes over the stands to write
    /// them. Taking things works the vanilla way: E on an armor stand slot drops its item, hold E
    /// on an item stand, E to pick up from the table or floor.
    /// </summary>
    internal static class ArmoryStock
    {
        /// <summary>Set (to 1) on items a restock put on the table or floor, so the next one can clear them away.</summary>
        public static readonly int RestockKey = "ValhallaGauntlet.Restock".GetStableHashCode();

        private static readonly HashSet<string> warnedMissing = new HashSet<string>();

        /// <summary>Item names the game doesn't know. Checked once per run start.</summary>
        public static List<string> MissingItems()
        {
            if (!ObjectDB.instance) return new List<string>();
            return ArmoryCatalog.AllItems().Where(name => !ObjectDB.instance.GetItemPrefab(name)).ToList();
        }

        /// <summary>
        /// Armory items that wear out but can't be repaired at any of the armory's crafting
        /// stations (a recipe that moved to another station in a game update). Checked once per run start.
        /// </summary>
        public static List<string> UnrepairableItems()
        {
            var result = new List<string>();
            if (!ObjectDB.instance) return result;
            foreach (string name in ArmoryCatalog.AllItems())
            {
                GameObject prefab = ObjectDB.instance.GetItemPrefab(name);
                ItemDrop drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
                if (!drop) continue;
                ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
                if (!shared.m_useDurability || !shared.m_canBeReparied) continue;

                Recipe recipe = ObjectDB.instance.GetRecipe(drop.m_itemData);
                bool repairable = recipe &&
                                  (IsArmoryStation(recipe.m_repairStation) || IsArmoryStation(recipe.m_craftingStation));
                if (!repairable) result.Add(name);
            }

            return result;
        }

        private static bool IsArmoryStation(CraftingStation station) =>
            station && ArenaLayout.CraftingStations.Contains(Utils.GetPrefabName(station.gameObject));

        /// <summary>
        /// Restocks for <paramref name="wave"/>: that wave's gear (or, with <paramref name="cumulative"/>,
        /// all gear up to it) on each of <paramref name="stations"/>, food and meads on the table
        /// for <paramref name="people"/>, and with <paramref name="spoils"/> random extras in the
        /// spoils chest. <paramref name="gearNames"/> gets the gear handed out, oldest first, for
        /// the bots, who take theirs straight off the rack, and <paramref name="bossMead"/> the mead
        /// against the boss ahead, if the table has one. Returns a short description for the log.
        /// </summary>
        public static string Restock(ArenaSite site, int wave, ICollection<int> stations, int people, bool cumulative,
            bool spoils, ref bool bowGiven, System.Random rng, out List<string> gearNames, out ArmoryCatalog.BossMead bossMead)
        {
            RemoveLeftovers(site);

            int per = GauntletConfig.WavesPerTier.Value;
            int tier = Waves.WavePlanner.TierFor(wave, GauntletConfig.ToWaveSettings());

            var names = new List<string>();
            for (int w = cumulative ? 1 : wave; w <= wave; w++) names.AddRange(ArmoryCatalog.GearFor(w, per));
            List<ItemDrop.ItemData> gear = names.Select(n => MakeItem(n, 1)).Where(i => i != null).ToList();
            if (cumulative) gear = NewestPerSlot(gear);
            gearNames = gear.Select(i => i.m_dropPrefab.name).ToList();
            if (gear.Any(i => i.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow)) bowGiven = true;

            // Newest first on the stations, so the latest gear gets the stands and the rest the floor.
            if (cumulative) gear.Reverse();

            ItemDrop.ItemData arrows = null;
            if (bowGiven && GauntletConfig.Arrows.Value > 0)
            {
                arrows = MakeItem(ArmoryCatalog.Arrows[Mathf.Min(tier, ArmoryCatalog.Arrows.Length - 1)],
                    GauntletConfig.Arrows.Value);
            }

            Dictionary<string, ZNetView> roles = site.FindRoles();
            string placement = "";
            int stocked = 0;
            foreach (int s in stations)
            {
                if (s < 0 || s >= site.Layout.Stations) continue;
                string placed = StockStation(site, roles, s, gear, arrows);
                if (stocked++ == 0) placement = placed;
            }

            bossMead = RollBossMead(wave, rng);
            List<string> table = SetTable(site, roles, tier, people, bossMead, rng);
            List<string> extras = spoils ? AddSpoils(site, roles, wave, tier, people, rng) : new List<string>();
            string berries = FillBerries(site, roles, people);

            string gearText = gear.Count > 0 ? string.Join(", ", gearNames) : "nothing new";
            return $"Restocked {stocked} station(s) for wave {wave}: {gearText}" +
                   (arrows != null ? $", {arrows.m_stack} {arrows.m_dropPrefab.name}" : "") +
                   $". First station: {placement}. Table: {string.Join(", ", table)}." +
                   (spoils ? $" Spoils: {(extras.Count > 0 ? string.Join(", ", extras) : "none")}." : "") +
                   $" Berry barrel: {berries}.";
        }

        /// <summary>
        /// For a run started past wave 1: of all the gear up to that wave, only the newest for each
        /// slot (each armor piece, and the mage set's apart; a shield; a bow; a weapon per skill
        /// and grip), rather than every piece since the Meadows. Staves are all kept, as each is a
        /// different spell. Still oldest first.
        /// </summary>
        private static List<ItemDrop.ItemData> NewestPerSlot(List<ItemDrop.ItemData> gear)
        {
            var last = new Dictionary<string, int>();
            for (int i = 0; i < gear.Count; i++) last[SlotOf(gear[i])] = i;
            return gear.Where((item, i) => last[SlotOf(item)] == i).ToList();
        }

        private static string SlotOf(ItemDrop.ItemData item)
        {
            ItemDrop.ItemData.SharedData shared = item.m_shared;
            string name = item.m_dropPrefab.name;
            switch (shared.m_itemType)
            {
                case ItemDrop.ItemData.ItemType.Helmet:
                case ItemDrop.ItemData.ItemType.Chest:
                case ItemDrop.ItemData.ItemType.Legs:
                case ItemDrop.ItemData.ItemType.Shoulder:
                case ItemDrop.ItemData.ItemType.Utility:
                    bool mage = name.IndexOf("Mage", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    return (mage ? "mage " : "") + shared.m_itemType;
                case ItemDrop.ItemData.ItemType.Shield:
                case ItemDrop.ItemData.ItemType.Bow:
                    return shared.m_itemType.ToString();
                case ItemDrop.ItemData.ItemType.OneHandedWeapon:
                case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
                case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
                    bool magic = shared.m_skillType == Skills.SkillType.ElementalMagic || shared.m_skillType == Skills.SkillType.BloodMagic;
                    return magic ? name : $"{shared.m_itemType} {shared.m_skillType}";
                default:
                    return name;
            }
        }

        /// <summary>
        /// Random extras in the spoils chest, <see cref="GauntletConfig.SpoilsPerPlayer"/> per
        /// fighter: picks from the tier's spoils, or now and then a 2 star (3 on the tier's last
        /// wave) copy of gear the tier has handed out. They pile up until someone takes them.
        /// </summary>
        private static List<string> AddSpoils(ArenaSite site, Dictionary<string, ZNetView> roles, int wave, int tier,
            int people, System.Random rng) =>
            AddSpoils(site, roles, wave, tier, Mathf.Max(0, GauntletConfig.SpoilsPerPlayer.Value) * people,
                ArmoryCatalog.UpgradeChance, rng);

        /// <summary>
        /// The Golden Fuling's hoard, in the spoils chest: two treasures per fighter (three at
        /// least), half of them starred copies of the tier's gear. Returns what it added.
        /// </summary>
        public static List<string> AddHoard(ArenaSite site, int wave, int people, System.Random rng)
        {
            int tier = Waves.WavePlanner.TierFor(wave, GauntletConfig.ToWaveSettings());
            return AddSpoils(site, site.FindRoles(), wave, tier, Mathf.Max(3, 2 * people), ArmoryCatalog.HoardUpgradeChance, rng);
        }

        public static List<string> AddCurseReward(ArenaSite site, int wave, int count, System.Random rng)
        {
            int tier = Waves.WavePlanner.TierFor(wave, GauntletConfig.ToWaveSettings());
            return AddSpoils(site, site.FindRoles(), wave, tier, count, ArmoryCatalog.UpgradeChance, rng);
        }

        /// <summary>
        /// <paramref name="count"/> treasures in the spoils chest: picks from the tier's spoils,
        /// or (with <paramref name="upgradeChance"/>) a starred copy of gear the tier has handed out.
        /// </summary>
        private static List<string> AddSpoils(ArenaSite site, Dictionary<string, ZNetView> roles, int wave, int tier,
            int count, double upgradeChance, System.Random rng)
        {
            var added = new List<string>();
            if (count <= 0) return added;

            (string Prefab, int Stack)[] pool = ArmoryCatalog.Spoils[Mathf.Min(tier, ArmoryCatalog.Spoils.Length - 1)];
            int per = Mathf.Max(1, GauntletConfig.WavesPerTier.Value);
            List<string> upgradable = ArmoryCatalog.TierGearSoFar(wave, per);
            int stars = wave % per == 0 ? 3 : 2;

            Container chest = FindContainer(roles, ArenaLayout.RoleChest);
            Vector3 floor = site.ToWorld(site.Layout.ArmoryCenter) + site.Facing * new Vector3(0f, 0f, 1.6f);

            for (int i = 0; i < count; i++)
            {
                ItemDrop.ItemData item;
                if (upgradable.Count > 0 && rng.NextDouble() < upgradeChance)
                {
                    item = MakeItem(upgradable[rng.Next(upgradable.Count)], 1, stars);
                }
                else
                {
                    (string prefab, int stack) = pool[rng.Next(pool.Length)];
                    item = MakeItem(prefab, stack);
                }

                if (item == null) continue;
                added.Add(item.m_quality > 1 ? $"{item.m_dropPrefab.name} ({item.m_quality} stars)"
                    : item.m_stack > 1 ? $"{item.m_stack} {item.m_dropPrefab.name}" : item.m_dropPrefab.name);
                if (!PutInChest(chest, item)) DropAt(item, floor + site.Facing * new Vector3(Random.Range(-2f, 2f), 0f, 0f));
            }

            return added;
        }

        /// <summary>
        /// Tops the barrel up to <see cref="ArmoryCatalog.FoodClearersPerFighter"/> Bukeperries per
        /// fighter, so there are always some to clear your food with, without them piling up.
        /// Returns what it did, for the log.
        /// </summary>
        private static string FillBerries(ArenaSite site, Dictionary<string, ZNetView> roles, int people)
        {
            Container barrel = FindContainer(roles, ArenaLayout.RoleBerries);
            if (!barrel) return "not built (arena rebuild adds it)";

            ItemDrop.ItemData berry = MakeItem(ArmoryCatalog.FoodClearer, 1);
            if (berry == null) return "no such item";

            int want = ArmoryCatalog.FoodClearersPerFighter * Mathf.Max(1, people);
            int have = barrel.GetInventory().GetAllItems()
                .Where(i => i.m_shared.m_name == berry.m_shared.m_name)
                .Sum(i => i.m_stack);
            if (have >= want) return $"{have} already";

            berry.m_stack = Mathf.Min(want - have, berry.m_shared.m_maxStackSize);
            int added = berry.m_stack;
            if (!PutInChest(barrel, berry))
            {
                DropAt(berry, barrel.transform.position + site.Facing * new Vector3(0f, 0.3f, 1f));
                return $"full, {added} on the floor";
            }

            return $"{have + added} ({added} added)";
        }

        private static Container FindContainer(Dictionary<string, ZNetView> roles, string role) =>
            roles.TryGetValue(role, out ZNetView view) && view ? view.GetComponent<Container>() : null;

        private static bool PutInChest(Container chest, ItemDrop.ItemData item)
        {
            if (!chest) return false;
            ZNetView nview = chest.m_nview;
            if (!nview || !nview.IsValid()) return false;
            if (!nview.IsOwner()) nview.ClaimOwnership();
            return chest.GetInventory().AddItem(item);
        }

        /// <summary>Empties the spoils chest and the berry barrel, for a fresh run or the end of one.</summary>
        public static void ClearChests(ArenaSite site)
        {
            Dictionary<string, ZNetView> roles = site.FindRoles();
            foreach (string role in new[] { ArenaLayout.RoleChest, ArenaLayout.RoleBerries })
            {
                Container chest = FindContainer(roles, role);
                ZNetView view = chest ? chest.m_nview : null;
                if (!view || !view.IsValid()) continue;
                if (!view.IsOwner()) view.ClaimOwnership();
                chest.GetInventory().RemoveAll();
            }
        }

        /// <summary>Empties every station's stands, for a fresh run or the end of one.</summary>
        public static void ClearStations(ArenaSite site)
        {
            Dictionary<string, ZNetView> roles = site.FindRoles();
            for (int s = 0; s < site.Layout.Stations; s++)
            {
                ArmorStand armor = site.FindArmorStand(roles, s);
                if (armor)
                {
                    for (int i = 0; i < armor.m_slots.Count; i++) ClearArmorSlot(armor, i);
                }

                for (int slot = 0; slot < 2; slot++)
                {
                    ItemStand stand = site.FindItemStand(roles, s, slot);
                    if (stand) ClearItemStand(stand);
                }
            }
        }

        /// <summary>
        /// Removes what earlier restocks left on the table and floors. With <paramref name="runItems"/>,
        /// also what fighters dropped or died with during a run (they had their own gear put aside).
        /// </summary>
        public static int RemoveLeftovers(ArenaSite site, bool runItems = false)
        {
            var doomed = ArenaBuilder.Within(site.Center, site.Radius)
                .Where(n => (n.GetComponent<ItemDrop>() && n.GetZDO().GetInt(RestockKey) == 1) ||
                            (runItems && n.GetZDO().GetInt(RunSnapshot.RunItemKey) != 0 &&
                             (n.GetComponent<ItemDrop>() || n.GetComponent<TombStone>())))
                .ToList();
            foreach (ZNetView nview in doomed)
            {
                if (!nview.IsOwner()) nview.ClaimOwnership();
                ZNetScene.instance.Destroy(nview.gameObject);
            }

            return doomed.Count;
        }

        /// <summary>
        /// Armor goes on the armor stand. Weapons go on the two item stands, then the armor
        /// stand's hands; shields try the armor stand first. Whatever doesn't fit, and the arrows,
        /// goes on the floor in front of the station. New gear replaces what's still on a stand.
        /// Returns where each item went, for the log.
        /// </summary>
        private static string StockStation(ArenaSite site, Dictionary<string, ZNetView> roles, int station,
            List<ItemDrop.ItemData> gear, ItemDrop.ItemData arrows)
        {
            var onArmor = new List<string>();
            var onWall = new List<string>();
            var onFloor = new List<string>();

            ArmorStand armor = site.FindArmorStand(roles, station);
            ItemStand[] wall = { site.FindItemStand(roles, station, 0), site.FindItemStand(roles, station, 1) };
            if (!armor)
            {
                Jotunn.Logger.LogWarning($"Station {station + 1}'s armor stand isn't loaded; its gear goes on the floor.");
            }

            Vector3 floor = armor
                ? armor.transform.position + armor.transform.forward * 1.1f
                : site.ToWorld(site.Layout.ArmoryCenter);
            Vector3 along = armor ? armor.transform.right : site.Facing * Vector3.right;
            Vector3 outward = armor ? armor.transform.forward : site.Facing * Vector3.forward;

            var usedSlots = new HashSet<int>();
            int nextWall = 0;
            int dropped = 0;
            foreach (ItemDrop.ItemData item in gear)
            {
                ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
                string name = item.m_dropPrefab.name;
                bool placed = false;
                if (IsWorn(type) || type == ItemDrop.ItemData.ItemType.Shield)
                {
                    placed = TryArmorStand(armor, item, usedSlots);
                    if (placed) onArmor.Add(name);
                }

                if (!placed && !IsWorn(type))
                {
                    while (!placed && nextWall < wall.Length)
                    {
                        ItemStand stand = wall[nextWall++];
                        if (stand && stand.CanAttach(item)) placed = PutOnItemStand(stand, item);
                    }

                    if (placed) onWall.Add(name);
                    else if (TryArmorStand(armor, item, usedSlots))
                    {
                        placed = true;
                        onArmor.Add(name);
                    }
                }

                if (!placed)
                {
                    // Rows of four in front of the station, so a big hand-out stays at its own station.
                    int column = dropped % 4;
                    int row = dropped / 4;
                    dropped++;
                    DropAt(item, floor + along * (0.5f * column - 0.75f) + outward * (0.45f * row));
                    onFloor.Add(name);
                }
            }

            if (arrows != null)
            {
                DropAt(arrows, floor - along * 0.6f);
                onFloor.Add(arrows.m_dropPrefab.name);
            }

            string List(List<string> names) => names.Count > 0 ? string.Join(", ", names) : "-";
            return $"armor stand [{List(onArmor)}], wall [{List(onWall)}], floor [{List(onFloor)}]";
        }

        /// <summary>
        /// The mead against the boss ahead, for the table: always before the boss's own wave, and
        /// before each of the waves leading up to it a <c>BossMeadChance</c> roll. None if no boss
        /// with a mead is near.
        /// </summary>
        private static ArmoryCatalog.BossMead RollBossMead(int wave, System.Random rng)
        {
            ArmoryCatalog.BossMead mead = ArmoryCatalog.BossMeadAhead(wave, GauntletConfig.ToWaveSettings(), out int bossWave);
            if (mead == null) return null;
            if (bossWave != wave && rng.NextDouble() >= GauntletConfig.BossMeadChance.Value) return null;
            return MakeItem(mead.Prefab, 1) != null ? mead : null;
        }

        /// <summary>Food and meads for each player, laid out along the table top, with <paramref name="bossMead"/> for each if there is one.</summary>
        private static List<string> SetTable(ArenaSite site, Dictionary<string, ZNetView> roles, int tier, int players,
            ArmoryCatalog.BossMead bossMead, System.Random rng)
        {
            var items = new List<ItemDrop.ItemData>();

            int perPlayer = Mathf.Clamp(GauntletConfig.FoodsPerPlayer.Value, 0, 3);
            int eitrPerPlayer = Mathf.Clamp(GauntletConfig.EitrFoodsPerPlayer.Value, 0, 3);
            for (int p = 0; p < players; p++)
            {
                IEnumerable<string> foods = PickFoods(ArmoryCatalog.Food, tier, perPlayer, rng)
                    .Concat(PickFoods(ArmoryCatalog.EitrFood, tier, eitrPerPlayer, rng));
                foreach (string food in foods)
                {
                    ItemDrop.ItemData item = MakeItem(food, 1);
                    if (item != null) items.Add(item);
                }

                ItemDrop.ItemData mead = MakeItem(ArmoryCatalog.HealthMead(tier), 1);
                if (mead != null) items.Add(mead);

                ItemDrop.ItemData against = bossMead != null ? MakeItem(bossMead.Prefab, 1) : null;
                if (against != null) items.Add(against);

                if (rng.NextDouble() < GauntletConfig.ExtraMeadChance.Value)
                {
                    var extras = ArmoryCatalog.ExtraMeads.Where(m => m.Tier <= tier).ToList();
                    ItemDrop.ItemData extra = extras.Count > 0 ? MakeItem(extras[rng.Next(extras.Count)].Prefab, 1) : null;
                    if (extra != null) items.Add(extra);
                }
            }

            roles.TryGetValue(ArenaLayout.RoleTable, out ZNetView table);
            Transform t = table ? table.transform : null;
            Vector3 center = t ? t.position : site.ToWorld(site.Layout.ArmoryCenter);
            Vector3 length = t ? t.right : site.Facing * Vector3.right;
            Vector3 width = t ? t.forward : site.Facing * Vector3.forward;
            float top = TableTop(table, center.y + 1f);

            // Two rows along the 6.4 m oak table, kept clear of its ends.
            int columns = Mathf.Max(1, (items.Count + 1) / 2);
            for (int i = 0; i < items.Count; i++)
            {
                float x = Mathf.Lerp(-2.6f, 2.6f, (i / 2 + 0.5f) / columns);
                float z = (i & 1) == 0 ? -0.35f : 0.35f;
                Vector3 position = center + length * x + width * z;
                position.y = top + 0.15f;
                DropAt(items[i], position);
            }

            return items.GroupBy(i => i.m_dropPrefab.name).Select(g => $"{g.Count()}x {g.Key}").ToList();
        }

        /// <summary>Different foods from the tier's list, topped up from lower tiers when it has too few.</summary>
        private static IEnumerable<string> PickFoods(string[][] lists, int tier, int count, System.Random rng)
        {
            var picks = new List<string>();
            for (int t = Mathf.Min(tier, lists.Length - 1); t >= 0 && picks.Count < count; t--)
            {
                List<string> pool = lists[t]
                    .Where(f => !picks.Contains(f) && ObjectDB.instance.GetItemPrefab(f))
                    .OrderBy(_ => rng.Next())
                    .ToList();
                picks.AddRange(pool.Take(count - picks.Count));
            }

            return picks;
        }

        private static bool IsWorn(ItemDrop.ItemData.ItemType type) =>
            type == ItemDrop.ItemData.ItemType.Helmet || type == ItemDrop.ItemData.ItemType.Chest ||
            type == ItemDrop.ItemData.ItemType.Legs || type == ItemDrop.ItemData.ItemType.Shoulder ||
            type == ItemDrop.ItemData.ItemType.Utility;

        /// <summary>A fresh item at full durability and the given quality (capped at the item's most), or null if the game has no such item.</summary>
        internal static ItemDrop.ItemData MakeItem(string prefabName, int stack, int quality = 1)
        {
            GameObject prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(prefabName) : null;
            ItemDrop drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
            if (!drop)
            {
                if (warnedMissing.Add(prefabName)) Jotunn.Logger.LogWarning($"Unknown item '{prefabName}', skipping it.");
                return null;
            }

            ItemDrop.ItemData item = drop.m_itemData.Clone();
            item.m_dropPrefab = prefab;
            item.m_quality = Mathf.Clamp(quality, 1, Mathf.Max(1, item.m_shared.m_maxQuality));
            item.m_stack = Mathf.Clamp(stack, 1, Mathf.Max(1, item.m_shared.m_maxStackSize));
            item.m_durability = item.GetMaxDurability();
            item.m_equipped = false;
            item.m_worldLevel = Game.m_worldLevel;
            return item;
        }

        // ---- Armor stands: slot i keeps its item in ZDO keys "i_item", "i_variant" and "i_itemData".

        private static bool TryArmorStand(ArmorStand armor, ItemDrop.ItemData item, HashSet<int> used)
        {
            if (!armor) return false;

            // Helmets, capes and weapons need an attach point to show on the stand (chest and legs don't).
            ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
            if (type != ItemDrop.ItemData.ItemType.Chest && type != ItemDrop.ItemData.ItemType.Legs && !HasAttachPoint(item))
            {
                return false;
            }

            for (int i = 0; i < armor.m_slots.Count; i++)
            {
                ArmorStand.ArmorStandSlot slot = armor.m_slots[i];
                if (used.Contains(i) || slot.m_supportedTypes.Count == 0 || !armor.CanAttach(slot, item)) continue;
                PutOnArmorStand(armor, i, item);
                used.Add(i);
                return true;
            }

            return false;
        }

        private static void PutOnArmorStand(ArmorStand armor, int index, ItemDrop.ItemData item)
        {
            ZNetView nview = armor.m_nview;
            if (!nview.IsOwner()) nview.ClaimOwnership();
            ZDO zdo = nview.GetZDO();
            int hash = item.m_dropPrefab.name.GetStableHashCode();
            zdo.Set((index + "_item").GetStableHashCode(), hash);
            zdo.Set((index + "_variant").GetStableHashCode(), item.m_variant);
            ItemDrop.SaveToZDO(item, zdo, index);
            nview.InvokeRPC(ZNetView.Everybody, "RPC_SetVisualItem", index, hash, item.m_variant);
        }

        private static void ClearArmorSlot(ArmorStand armor, int index)
        {
            if (!armor.HaveAttachment(index)) return;
            ZNetView nview = armor.m_nview;
            if (!nview.IsOwner()) nview.ClaimOwnership();
            nview.GetZDO().Set((index + "_item").GetStableHashCode(), 0);
            nview.InvokeRPC(ZNetView.Everybody, "RPC_SetVisualItem", index, 0, 0);
        }

        private static bool HasAttachPoint(ItemDrop.ItemData item)
        {
            Transform root = item.m_dropPrefab.transform;
            for (int i = 0; i < root.childCount; i++)
            {
                string name = root.GetChild(i).name;
                if (name == "attach" || name == "attach_skin") return true;
            }

            return false;
        }

        // ---- Item stands: one item in ZDOVars.s_item and s_itemData.

        private static bool PutOnItemStand(ItemStand stand, ItemDrop.ItemData item)
        {
            ZNetView nview = stand.m_nview;
            if (!nview || !nview.IsValid()) return false;
            if (!nview.IsOwner()) nview.ClaimOwnership();
            ZDO zdo = nview.GetZDO();
            int hash = item.m_dropPrefab.name.GetStableHashCode();
            zdo.Set(ZDOVars.s_item, hash);
            zdo.Set(ZDOVars.s_variant, item.m_variant);
            zdo.Set(ZDOVars.s_quality, item.m_quality);
            zdo.Set(ZDOVars.s_type, 0);
            ItemDrop.SaveToZDO(item, zdo);
            nview.InvokeRPC(ZNetView.Everybody, "SetVisualItem", hash, item.m_variant, item.m_quality, 0);
            return true;
        }

        private static void ClearItemStand(ItemStand stand)
        {
            ZNetView nview = stand.m_nview;
            if (!nview || !nview.IsValid() || !stand.HaveAttachment()) return;
            if (!nview.IsOwner()) nview.ClaimOwnership();
            nview.GetZDO().Set(ZDOVars.s_item, 0);
            nview.InvokeRPC(ZNetView.Everybody, "SetVisualItem", 0, 0, 0, 0);
        }

        // ---- Loose items

        private static void DropAt(ItemDrop.ItemData item, Vector3 position)
        {
            ItemDrop drop = ItemDrop.DropItem(item, item.m_stack, position + Vector3.up * 0.3f,
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            if (!drop) return;
            drop.m_nview.GetZDO().Set(RestockKey, 1);
            drop.m_autoPickup = false;
        }

        /// <summary>
        /// <paramref name="count"/> of an item at the two ends of the armory table, clear of the
        /// food (for Blackout's torches). They go with the next restock like everything else
        /// there. Returns how many it put out.
        /// </summary>
        public static int PutOnTableEnd(ArenaSite site, string prefabName, int count)
        {
            Dictionary<string, ZNetView> roles = site.FindRoles();
            roles.TryGetValue(ArenaLayout.RoleTable, out ZNetView table);
            Transform t = table ? table.transform : null;
            Vector3 center = t ? t.position : site.ToWorld(site.Layout.ArmoryCenter);
            Vector3 length = t ? t.right : site.Facing * Vector3.right;
            Vector3 width = t ? t.forward : site.Facing * Vector3.forward;
            float top = TableTop(table, center.y + 1f);

            int placed = 0;
            for (int i = 0; i < count; i++)
            {
                ItemDrop.ItemData item = MakeItem(prefabName, 1);
                if (item == null) break;
                float x = (i & 1) == 0 ? 2.95f : -2.95f;
                float z = ((i / 2) % 3 - 1) * 0.3f;
                Vector3 position = center + length * x + width * z;
                position.y = top + 0.15f;
                DropAt(item, position);
                placed++;
            }

            return placed;
        }

        private static float TableTop(ZNetView table, float fallback)
        {
            if (!table) return fallback;
            float top = float.MinValue;
            foreach (Collider c in table.GetComponentsInChildren<Collider>())
            {
                if (!c.isTrigger) top = Mathf.Max(top, c.bounds.max.y);
            }

            return top > float.MinValue ? top : fallback;
        }

        /// <summary>
        /// Restocked items have to be picked up on purpose (E), so walking past the table doesn't
        /// sweep up everyone's food. Applies on every player's game.
        /// </summary>
        [HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.Awake))]
        private static class NoAutoPickup
        {
            private static void Postfix(ItemDrop __instance)
            {
                ZNetView nview = __instance.m_nview;
                if (nview && nview.IsValid() && nview.GetZDO().GetInt(RestockKey) == 1) __instance.m_autoPickup = false;
            }
        }
    }
}
