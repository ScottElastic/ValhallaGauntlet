using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Armory
{
    /// <summary>
    /// Fills the armory between waves: gear, arrows and eitr food in each player's wardrobe, an
    /// even share of the spoils in every player's wardrobe after a beaten wave, and food and meads
    /// on the table. Runs on the host, which takes over a wardrobe to fill it. Whatever doesn't fit
    /// goes on the floor in front of it.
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

        /// <summary>What one player's wardrobe gets: gear (kit entries, best first), and whether arrows or eitr food come with it.</summary>
        public sealed class StationOrder
        {
            public int Station;
            public List<string> Gear = new List<string>();
            public bool Arrows;
            public bool EitrFood;
        }

        /// <summary>
        /// Restocks for <paramref name="wave"/>: each of <paramref name="orders"/> in its wardrobe,
        /// food and meads on the table for <paramref name="people"/>, and, unless
        /// <paramref name="spoilsFor"/> is null, <c>SpoilsPerPlayer</c> random extras in each of
        /// those stations' wardrobes. <paramref name="bossMead"/> gets the mead against the boss
        /// ahead, if the table has one. Returns a short description for the log.
        /// </summary>
        public static string Restock(ArenaSite site, int wave, IList<StationOrder> orders, int people, IList<int> spoilsFor,
            System.Random rng, out ArmoryCatalog.BossMead bossMead)
        {
            RemoveLeftovers(site);

            int tier = Waves.WavePlanner.TierFor(wave, GauntletConfig.ToWaveSettings());
            Dictionary<string, ZNetView> roles = site.FindRoles();
            string stations = StockStations(site, roles, orders, tier, rng);

            bossMead = RollBossMead(wave, rng);
            List<string> table = SetTable(site, roles, tier, people, bossMead, rng);
            string spoils = spoilsFor != null ? AddSpoils(site, roles, wave, tier, spoilsFor, rng) : null;
            string berries = FillBerries(site, roles, people);

            return $"Restocked for wave {wave}: {stations}. Table: {string.Join(", ", table)}." +
                   (spoils != null ? $" Spoils: {spoils}." : "") +
                   $" Berry barrel: {berries}.";
        }

        /// <summary>Stocks just <paramref name="orders"/>' wardrobes, for <paramref name="tier"/>: a player who has just chosen their path. Returns what went where, for the log.</summary>
        public static string StockStations(ArenaSite site, IList<StationOrder> orders, int tier, System.Random rng) =>
            StockStations(site, site.FindRoles(), orders, tier, rng);

        private static string StockStations(ArenaSite site, Dictionary<string, ZNetView> roles, IList<StationOrder> orders, int tier,
            System.Random rng)
        {
            var report = new List<string>();
            int eitrFoods = Mathf.Clamp(GauntletConfig.EitrFoodsPerPlayer.Value, 0, 3);
            foreach (StationOrder order in orders)
            {
                if (order.Station < 0 || order.Station >= site.Layout.Stations) continue;
                List<ItemDrop.ItemData> items = order.Gear.Select(MakeKitItem).Where(i => i != null).ToList();

                if (order.Arrows && GauntletConfig.Arrows.Value > 0)
                {
                    items.Add(MakeItem(ArmoryCatalog.Arrows[Mathf.Min(tier, ArmoryCatalog.Arrows.Length - 1)], GauntletConfig.Arrows.Value));
                }

                if (order.EitrFood)
                {
                    items.AddRange(PickFoods(ArmoryCatalog.EitrFood, tier, eitrFoods, rng, fill: true).Select(f => MakeItem(f, 1)));
                }

                items.RemoveAll(i => i == null);
                if (items.Count == 0) continue;
                report.Add($"wardrobe {order.Station + 1} {PutInWardrobe(site, roles, order.Station, items)}");
            }

            return report.Count > 0 ? string.Join("; ", report) : "no wardrobe needed anything";
        }

        /// <summary>An item from a kit entry: "BowDraugrFang*3" is the bow at 3 stars.</summary>
        private static ItemDrop.ItemData MakeKitItem(string entry)
        {
            string prefab = ArmoryCatalog.Prefab(entry, out int quality);
            return MakeItem(prefab, 1, quality);
        }

        /// <summary>
        /// <see cref="GauntletConfig.SpoilsPerPlayer"/> random extras in each of <paramref name="stations"/>'
        /// wardrobes: picks from the tier's spoils, or now and then a 2 star (3 on the tier's last
        /// wave) copy of gear the tier has handed out. Each player gets as many as the next, and
        /// they pile up until taken (or obliterated). Returns what went where, for the log.
        /// </summary>
        private static string AddSpoils(ArenaSite site, Dictionary<string, ZNetView> roles, int wave, int tier,
            IList<int> stations, System.Random rng)
        {
            int each = Mathf.Max(0, GauntletConfig.SpoilsPerPlayer.Value);
            if (each == 0 || stations.Count == 0) return "none";

            (string Prefab, int Stack)[] pool = ArmoryCatalog.Spoils[Mathf.Min(tier, ArmoryCatalog.Spoils.Length - 1)];
            int per = Mathf.Max(1, GauntletConfig.WavesPerTier.Value);
            List<string> upgradable = ArmoryCatalog.TierGear(tier);
            int stars = wave % per == 0 ? 3 : 2;

            var report = new List<string>();
            foreach (int station in stations)
            {
                var items = new List<ItemDrop.ItemData>();
                for (int i = 0; i < each; i++)
                {
                    ItemDrop.ItemData item;
                    if (upgradable.Count > 0 && rng.NextDouble() < ArmoryCatalog.UpgradeChance)
                    {
                        item = MakeItem(upgradable[rng.Next(upgradable.Count)], 1, stars);
                    }
                    else
                    {
                        (string prefab, int stack) = pool[rng.Next(pool.Length)];
                        item = MakeItem(prefab, stack);
                    }

                    if (item != null) items.Add(item);
                }

                if (items.Count > 0) report.Add($"wardrobe {station + 1} {PutInWardrobe(site, roles, station, items)}");
            }

            return report.Count > 0 ? string.Join("; ", report) : "none";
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
            // Another peer may have last owned this wardrobe. Read its latest saved contents
            // before adding, then save the compact layout through Inventory.Changed.
            chest.Load();
            ArenaPieces.SizeWardrobe(chest);
            Inventory inventory = chest.GetInventory();
            if (inventory == null) return false;
            bool added = inventory.AddItem(item);
            if (ArenaPieces.TryNumbered(ArenaPieces.RoleOf(nview), ArenaLayout.RoleWardrobe, out _) &&
                WardrobePacking.Compact(inventory)) inventory.Changed();
            return added;
        }

        private static void Empty(Container container)
        {
            ZNetView view = container ? container.m_nview : null;
            if (!view || !view.IsValid()) return;
            if (!view.IsOwner()) view.ClaimOwnership();
            container.GetInventory().RemoveAll();
        }

        /// <summary>Empties the berry barrel, for a fresh run or the end of one.</summary>
        public static void ClearChests(ArenaSite site) => Empty(FindContainer(site.FindRoles(), ArenaLayout.RoleBerries));

        /// <summary>Empties every locker's wardrobe and obliterator and takes the names off them, for a fresh run or the end of one.</summary>
        public static void ClearStations(ArenaSite site)
        {
            Dictionary<string, ZNetView> roles = site.FindRoles();
            for (int s = 0; s < site.Layout.Stations; s++)
            {
                Empty(site.FindWardrobe(roles, s));
                ZNetView obliterator = site.FindObliterator(roles, s);
                Empty(obliterator ? obliterator.GetComponentInChildren<Container>() : null);
            }

            SetOwners(site, new Dictionary<int, string>());
        }

        /// <summary>
        /// Puts each fighter's name on their locker (by station), and takes it off the others: the
        /// wardrobe and obliterator say whose they are (see <see cref="ArenaPieces"/>).
        /// </summary>
        public static void SetOwners(ArenaSite site, IDictionary<int, string> owners)
        {
            Dictionary<string, ZNetView> roles = site.FindRoles();
            for (int s = 0; s < site.Layout.Stations; s++)
            {
                owners.TryGetValue(s, out string owner);
                Container wardrobe = site.FindWardrobe(roles, s);
                SetOwner(wardrobe ? wardrobe.m_nview : null, owner ?? "");
                SetOwner(site.FindObliterator(roles, s), owner ?? "");
            }
        }

        private static void SetOwner(ZNetView view, string owner)
        {
            if (!view || !view.IsValid() || view.GetZDO().GetString(ArenaPieces.OwnerKey) == owner) return;
            if (!view.IsOwner()) view.ClaimOwnership();
            view.GetZDO().Set(ArenaPieces.OwnerKey, owner);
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
        /// Puts <paramref name="items"/> in a station's wardrobe, in order. What doesn't fit (or
        /// everything, if the wardrobe isn't loaded) goes on the floor in front of it, in rows of
        /// four. Returns where each item went, for the log.
        /// </summary>
        private static string PutInWardrobe(ArenaSite site, Dictionary<string, ZNetView> roles, int station,
            List<ItemDrop.ItemData> items)
        {
            var inside = new List<string>();
            var onFloor = new List<string>();

            Container wardrobe = site.FindWardrobe(roles, station);
            if (!wardrobe)
            {
                Jotunn.Logger.LogWarning($"Station {station + 1}'s wardrobe isn't loaded; its things go on the floor.");
            }

            Vector3 front = station < site.Layout.StationFronts.Count
                ? site.ToWorld(site.Layout.StationFronts[station])
                : site.ToWorld(site.Layout.ArmoryCenter);
            Vector3 outward = wardrobe ? wardrobe.transform.forward : site.Facing * Vector3.back;
            Vector3 along = Vector3.Cross(Vector3.up, outward);

            foreach (ItemDrop.ItemData item in items)
            {
                string name = item.m_stack > 1 ? $"{item.m_stack} {item.m_dropPrefab.name}"
                    : item.m_quality > 1 ? $"{item.m_dropPrefab.name} ({item.m_quality} stars)" : item.m_dropPrefab.name;
                if (PutInChest(wardrobe, item))
                {
                    inside.Add(name);
                    continue;
                }

                int column = onFloor.Count % 4;
                int row = onFloor.Count / 4;
                DropAt(item, front + along * (0.5f * column - 0.75f) - outward * (0.45f * row));
                onFloor.Add(name);
            }

            string List(List<string> names) => names.Count > 0 ? string.Join(", ", names) : "-";
            return onFloor.Count > 0 ? $"[{List(inside)}], floor [{List(onFloor)}]" : $"[{List(inside)}]";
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
            for (int p = 0; p < players; p++)
            {
                IEnumerable<string> foods = PickFoods(ArmoryCatalog.Food, tier, perPlayer, rng);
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

            // Preserve the main table's unique role: it also stores the arena's identity.
            var tables = new List<ZNetView>();
            if (roles.TryGetValue(ArenaLayout.RoleTable, out ZNetView main) && main) tables.Add(main);
            foreach (var pair in roles.OrderBy(p => p.Key))
                if (ArenaPieces.TryNumbered(pair.Key, ArenaLayout.RoleFoodTable, out _) && pair.Value)
                    tables.Add(pair.Value);
            if (tables.Count == 0) tables.Add(null); // Defensive fallback for a partially loaded arena.

            for (int n = 0; n < tables.Count; n++)
            {
                ZNetView table = tables[n];
                Transform t = table ? table.transform : null;
                Vector3 center = t ? t.position : site.ToWorld(site.Layout.ArmoryCenter);
                Vector3 length = t ? t.right : site.Facing * Vector3.right;
                Vector3 width = t ? t.forward : site.Facing * Vector3.forward;
                float top = TableTop(table, center.y + 1f);
                int count = (items.Count + tables.Count - 1 - n) / tables.Count;
                int columns = Mathf.Max(1, (count + 1) / 2);
                for (int slot = 0; slot < count; slot++)
                {
                    float x = Mathf.Lerp(-2.6f, 2.6f, (slot / 2 + 0.5f) / columns);
                    float z = (slot & 1) == 0 ? -0.35f : 0.35f;
                    Vector3 position = center + length * x + width * z;
                    position.y = top + 0.15f;
                    DropAt(items[n + slot * tables.Count], position);
                }
            }

            return items.GroupBy(i => i.m_dropPrefab.name).Select(g => $"{g.Count()}x {g.Key}").ToList();
        }

        /// <summary>Different foods from the tier's list, topped up from lower tiers when it has too few.</summary>
        /// <remarks>With <paramref name="fill"/>, repeats picks when the biomes so far have fewer kinds than <paramref name="count"/>.</remarks>
        private static IEnumerable<string> PickFoods(string[][] lists, int tier, int count, System.Random rng, bool fill = false)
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

            for (int i = 0; fill && picks.Count > 0 && picks.Count < count; i++) picks.Add(picks[i]);

            return picks;
        }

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
                float z = ((i / 2) % 5 - 2) * 0.3f; // five a side across the 1.85 m table: room for ten fighters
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
