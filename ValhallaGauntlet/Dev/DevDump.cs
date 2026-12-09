#if DEBUG
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Jotunn.Managers;
using UnityEngine;
using ValhallaGauntlet.Arena;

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
                             "piece_chest", "piece_chest_wood", "piece_chest_blackmetal", "piece_chest_private", "piece_table_oak", "ArmorStand",
                             "piece_chest_warderobe", "incinerator", "blackmarble_tip", "stone_stair", "stone_floor", "stone_floor_2x2", "sign" })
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

                sb.AppendLine("# break room pieces: prefab | comfort | group | collider bounds");
                foreach (string name in new[]
                         {
                             ArenaLayout.LoxRug, ArenaLayout.WolfRug, ArenaLayout.Throne, ArenaLayout.Bench,
                             ArenaLayout.Chair, ArenaLayout.Banner, ArenaLayout.Banner2, ArenaLayout.Maypole, ArenaLayout.JackOTurnip,
                             ArenaLayout.Table, ArenaLayout.Brazier, ArenaLayout.Torch,
                         })
                {
                    GameObject prefab = PrefabManager.Instance.GetPrefab(name);
                    Piece piece = prefab ? prefab.GetComponent<Piece>() : null;
                    sb.AppendLine(piece
                        ? $"{name} | {piece.m_comfort} | {piece.m_comfortGroup} | {ArenaCommand.DescribeBounds(prefab)}"
                        : $"{name}: missing");
                }

                sb.AppendLine("# every comfort piece: prefab | comfort | group");
                foreach (Piece piece in PrefabManager.Cache.GetPrefabs(typeof(Piece)).Values.OfType<Piece>()
                             .Where(p => p.m_comfort > 0).OrderBy(p => p.m_comfortGroup).ThenBy(p => p.name))
                {
                    sb.AppendLine($"{piece.name} | {piece.m_comfort} | {piece.m_comfortGroup}");
                }

                sb.AppendLine("# rest");
                foreach (StatusEffect se in PrefabManager.Cache.GetPrefabs(typeof(StatusEffect)).Values.OfType<StatusEffect>())
                {
                    if (se is SE_Cozy cozy) sb.AppendLine($"{se.name}: resting for {cozy.m_delay} s gives {(cozy.m_statusEffect ?? "-")}");
                    if (se is SE_Rested rested) sb.AppendLine($"{se.name}: lasts {rested.m_baseTTL} s + {rested.m_TTLPerComfortLevel} s per comfort level, radius {SE_Rested.c_ComfortRadius}");
                }

                sb.AppendLine("# environments (for the Blizzard and Rain curses)");
                EnvMan env = EnvMan.instance ? EnvMan.instance : PrefabManager.Cache.GetPrefabs(typeof(EnvMan)).Values.OfType<EnvMan>().FirstOrDefault();
                sb.AppendLine(env
                    ? string.Join(", ", env.m_environments.Select(e => $"{e.m_name}{(e.m_isFreezing ? " (freezing)" : e.m_isCold ? " (cold)" : "")}{(e.m_isWet ? " (wet)" : "")}{(e.m_alwaysDark ? " (dark)" : "")}"))
                    : "EnvMan not found at the main menu");
                if (env)
                {
                    sb.AppendLine("# biome music: biome | morning | day | evening | night");
                    foreach (BiomeEnvSetup biome in env.m_biomes)
                    {
                        sb.AppendLine($"{biome.m_biome} | {biome.m_musicMorning} | {biome.m_musicDay} | {biome.m_musicEvening} | {biome.m_musicNight}");
                    }
                }

                sb.AppendLine("# music: name | loop | clips");
                MusicMan music = MusicMan.instance ? MusicMan.instance : PrefabManager.Cache.GetPrefabs(typeof(MusicMan)).Values.OfType<MusicMan>().FirstOrDefault();
                if (music)
                {
                    foreach (MusicMan.NamedMusic m in music.m_music)
                    {
                        sb.AppendLine($"{m.m_name} | {m.m_loop} | {string.Join(", ", (m.m_clips ?? new AudioClip[0]).Where(c => c).Select(c => c.name))}");
                    }
                }
                else
                {
                    sb.AppendLine("MusicMan not found at the main menu");
                }

                sb.AppendLine("# sounds: prefab | clips");
                foreach (ZSFX sfx in PrefabManager.Cache.GetPrefabs(typeof(ZSFX)).Values.OfType<ZSFX>().OrderBy(s => s.name))
                {
                    sb.AppendLine($"{sfx.name} | {string.Join(", ", (sfx.m_audioClips ?? new AudioClip[0]).Where(c => c).Select(c => c.name))}");
                }

                sb.AppendLine("# networked prefabs that might stand in for a rune stone, bell or horn");
                var lookFor = new System.Text.RegularExpressions.Regex("rune|bell|gong|horn|statue|stone|totem|altar|vegvisir|marker|sign|drum",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                foreach (ZNetView nview in PrefabManager.Cache.GetPrefabs(typeof(ZNetView)).Values.OfType<ZNetView>().OrderBy(n => n.name))
                {
                    if (!lookFor.IsMatch(nview.name)) continue;
                    string comps = string.Join(", ", nview.GetComponents<Component>().Select(c => c.GetType().Name)
                        .Where(n => n != "Transform" && n != "ZNetView"));
                    sb.AppendLine($"{nview.name}: {comps} | {ArenaCommand.DescribeBounds(nview.gameObject)}");
                }

                sb.AppendLine("# effects that might do for a horn, cheer or coins");
                var effects = new System.Text.RegularExpressions.Regex("horn|cheer|victor|bell|gong|coin|firework|levelup|offering|activat|spawn|GP_|raid|event",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                foreach (ZNetView nview in PrefabManager.Cache.GetPrefabs(typeof(ZNetView)).Values.OfType<ZNetView>().OrderBy(n => n.name))
                {
                    if (!nview.name.StartsWith("fx_") && !nview.name.StartsWith("vfx_") && !nview.name.StartsWith("sfx_")) continue;
                    if (effects.IsMatch(nview.name)) sb.AppendLine(nview.name);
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
