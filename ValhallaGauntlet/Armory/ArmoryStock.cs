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
        /// Restocks for <paramref name="wave"/>: that wave's gear (or, with <paramref name="cumulative"/>,
        /// all gear up to it) for each of <paramref name="players"/> stations, then the table.
        /// Returns a short description for the log.
        /// </summary>
        public static string Restock(ArenaSite site, int wave, int players, bool cumulative, ref bool bowGiven,
            System.Random rng)
        {
            RemoveLeftovers(site);

            int per = GauntletConfig.WavesPerTier.Value;
            int tier = Waves.WavePlanner.TierFor(wave, GauntletConfig.ToWaveSettings());

            var names = new List<string>();
            for (int w = cumulative ? 1 : wave; w <= wave; w++) names.AddRange(ArmoryCatalog.GearFor(w, per));
            List<ItemDrop.ItemData> gear = names.Select(n => MakeItem(n, 1)).Where(i => i != null).ToList();
            if (gear.Any(i => i.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow)) bowGiven = true;

            ItemDrop.ItemData arrows = null;
            if (bowGiven && GauntletConfig.Arrows.Value > 0)
            {
                arrows = MakeItem(ArmoryCatalog.Arrows[Mathf.Min(tier, ArmoryCatalog.Arrows.Length - 1)],
                    GauntletConfig.Arrows.Value);
            }

            Dictionary<string, ZNetView> roles = site.FindRoles();
            int stations = Mathf.Min(players, site.Layout.Stations);
            string placement = "";
            for (int s = 0; s < stations; s++)
            {
                string placed = StockStation(site, roles, s, gear, arrows);
                if (s == 0) placement = placed;
            }

            List<string> table = SetTable(site, roles, tier, players, rng);

            string gearText = gear.Count > 0 ? string.Join(", ", gear.Select(i => i.m_dropPrefab.name)) : "nothing new";
            return $"Restocked {stations} station(s) for wave {wave}: {gearText}" +
                   (arrows != null ? $", {arrows.m_stack} {arrows.m_dropPrefab.name}" : "") +
                   $". Station 1: {placement}. Table: {string.Join(", ", table)}.";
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

        /// <summary>Removes what earlier restocks left on the table and floors.</summary>
        public static int RemoveLeftovers(ArenaSite site)
        {
            var doomed = ArenaBuilder.Within(site.Center, site.Radius)
                .Where(n => n.GetComponent<ItemDrop>() && n.GetZDO().GetInt(RestockKey) == 1)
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
                    DropAt(item, floor + along * (0.5f * dropped++ - 0.5f));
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

        /// <summary>Food and meads for each player, laid out along the table top.</summary>
        private static List<string> SetTable(ArenaSite site, Dictionary<string, ZNetView> roles, int tier, int players,
            System.Random rng)
        {
            var items = new List<ItemDrop.ItemData>();

            int perPlayer = Mathf.Clamp(GauntletConfig.FoodsPerPlayer.Value, 0, 3);
            for (int p = 0; p < players; p++)
            {
                foreach (string food in PickFoods(tier, perPlayer, rng))
                {
                    ItemDrop.ItemData item = MakeItem(food, 1);
                    if (item != null) items.Add(item);
                }

                ItemDrop.ItemData mead = MakeItem(ArmoryCatalog.HealthMead(tier), 1);
                if (mead != null) items.Add(mead);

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

        /// <summary>Different foods from the tier, topped up from lower tiers when it has too few.</summary>
        private static IEnumerable<string> PickFoods(int tier, int count, System.Random rng)
        {
            var picks = new List<string>();
            for (int t = Mathf.Min(tier, ArmoryCatalog.Food.Length - 1); t >= 0 && picks.Count < count; t--)
            {
                List<string> pool = ArmoryCatalog.Food[t]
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

        /// <summary>A fresh item at full durability, or null if the game has no such item.</summary>
        private static ItemDrop.ItemData MakeItem(string prefabName, int stack)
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
            item.m_quality = 1;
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
