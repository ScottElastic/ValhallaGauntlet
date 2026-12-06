#if DEBUG
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet
{
    /// <summary>Debug builds only: writes item, recipe, piece and Player prefab facts to BepInEx/ValhallaGauntlet-dump.txt at the main menu.</summary>
    internal static class DevDump
    {
        public static void Hook() => PrefabManager.OnVanillaPrefabsAvailable += Write;

        private static void Write()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Write;
            var sb = new StringBuilder();
            try
            {
                var recipes = PrefabManager.Cache.GetPrefabs(typeof(Recipe)).Values.OfType<Recipe>()
                    .Where(r => r.m_item).GroupBy(r => r.m_item.name).ToDictionary(g => g.Key, g => g.First());

                sb.AppendLine("# items: prefab | type | skill | maxQuality | armor | station | minLevel | repairStation");
                foreach (ItemDrop drop in PrefabManager.Cache.GetPrefabs(typeof(ItemDrop)).Values.OfType<ItemDrop>()
                             .OrderBy(d => d.name))
                {
                    ItemDrop.ItemData.SharedData s = drop.m_itemData.m_shared;
                    recipes.TryGetValue(drop.name, out Recipe r);
                    sb.AppendLine($"{drop.name} | {s.m_itemType} | {s.m_skillType} | {s.m_maxQuality} | {s.m_armor} | " +
                                  $"{(r && r.m_craftingStation ? r.m_craftingStation.name : "-")} | {(r ? r.m_minStationLevel : 0)} | " +
                                  $"{(r && r.m_repairStation ? r.m_repairStation.name : "-")}");
                }

                sb.AppendLine("# food: prefab | health | stamina | eitr | seconds | station level");
                foreach (ItemDrop drop in PrefabManager.Cache.GetPrefabs(typeof(ItemDrop)).Values.OfType<ItemDrop>()
                             .OrderBy(d => d.name))
                {
                    ItemDrop.ItemData.SharedData s = drop.m_itemData.m_shared;
                    if (s.m_food <= 0f && s.m_foodStamina <= 0f && s.m_foodEitr <= 0f) continue;
                    recipes.TryGetValue(drop.name, out Recipe r);
                    sb.AppendLine($"{drop.name} | {s.m_food:0} | {s.m_foodStamina:0} | {s.m_foodEitr:0} | {s.m_foodBurnTime:0} | " +
                                  $"{(r && r.m_craftingStation ? r.m_craftingStation.name + " " + r.m_minStationLevel : "-")}");
                }

                sb.AppendLine("# pieces");
                foreach (string name in new[] { "piece_workbench", "forge", "blackforge", "piece_magetable", "piece_artisanstation",
                             "piece_chest", "piece_chest_wood", "piece_chest_blackmetal", "piece_chest_private", "piece_table_oak", "ArmorStand" })
                {
                    GameObject prefab = PrefabManager.Instance.GetPrefab(name);
                    if (!prefab)
                    {
                        sb.AppendLine($"{name}: missing");
                        continue;
                    }

                    CraftingStation station = prefab.GetComponent<CraftingStation>();
                    sb.AppendLine($"{name}: {ArenaCommand.DescribeBounds(prefab)}" +
                                  (station ? $" station '{station.m_name}' roof={station.m_craftRequireRoof} fire={station.m_craftRequireFire} range={station.m_rangeBuild}" : ""));
                }

                sb.AppendLine("# Player prefab");
                GameObject player = PrefabManager.Instance.GetPrefab("Player");
                foreach (Transform t in player.GetComponentsInChildren<Transform>(true))
                {
                    string comps = string.Join(", ", t.GetComponents<Component>().Select(c => c.GetType().Name));
                    if (t == player.transform || comps != "Transform") sb.AppendLine($"{Path(t, player.transform)} [{LayerMask.LayerToName(t.gameObject.layer)}]: {comps}");
                }

                Player p = player.GetComponent<Player>();
                sb.AppendLine($"health {p.m_health} walk {p.m_walkSpeed} run {p.m_runSpeed} speed {p.m_speed} faction {p.m_faction} " +
                              $"unarmed {(p.m_unarmedWeapon ? p.m_unarmedWeapon.name : "-")} defaults {p.m_defaultItems?.Length} " +
                              $"death [{string.Join(", ", p.m_deathEffects.m_effectPrefabs.Select(e => e.m_prefab ? e.m_prefab.name : "-"))}]");
                VisEquipment vis = player.GetComponent<VisEquipment>();
                sb.AppendLine($"vis isPlayer {vis.m_isPlayer} models {vis.m_models?.Length}");

                GameObject goblin = PrefabManager.Instance.GetPrefab("Goblin");
                MonsterAI ai = goblin ? goblin.GetComponent<MonsterAI>() : null;
                if (ai)
                {
                    sb.AppendLine($"Goblin AI view {ai.m_viewRange} hear {ai.m_hearRange} alert {ai.m_alertRange} path {ai.m_pathAgentType} " +
                                  $"hunt {ai.m_enableHuntPlayer} chase {ai.m_maxChaseDistance} minAttack {ai.m_minAttackInterval} " +
                                  $"circle {ai.m_circulateWhileCharging} fleeLow {ai.m_fleeIfLowHealth} layer {LayerMask.LayerToName(goblin.layer)}");
                }
            }
            catch (System.Exception e)
            {
                sb.AppendLine(e.ToString());
            }

            File.WriteAllText(System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "ValhallaGauntlet-dump.txt"), sb.ToString());
            Jotunn.Logger.LogInfo("Wrote ValhallaGauntlet-dump.txt");
        }

        private static string Path(Transform t, Transform root)
        {
            var parts = new List<string>();
            for (; t && t != root; t = t.parent) parts.Insert(0, t.name);
            return parts.Count == 0 ? root.name : string.Join("/", parts);
        }
    }
}
#endif
