using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// <c>arena build</c>, <c>clear</c> and <c>info</c>: checks the site, clears and levels it,
    /// and places the pieces from <see cref="ArenaLayout"/> around the player.
    /// </summary>
    internal static class ArenaBuilder
    {
        /// <summary>The game can't move ground further than this from where the world generator put it.</summary>
        private const float MaxLevelDelta = 8f;

        /// <summary>How far from the player <c>clear</c> and <c>info</c> look for an arena.</summary>
        internal const float SearchRadius = 150f;

        /// <summary>Things in the way that are cleared without asking.</summary>
        private static readonly System.Type[] Clearable =
        {
            typeof(TreeBase), typeof(TreeLog), typeof(MineRock), typeof(MineRock5),
            typeof(Destructible), typeof(Pickable), typeof(PickableItem),
        };

        /// <summary>Things that stop a build: they matter to the world and shouldn't be deleted.</summary>
        private static readonly System.Type[] Landmarks =
        {
            typeof(Teleport), typeof(OfferingBowl), typeof(Vegvisir), typeof(Trader), typeof(RuneStone),
        };

        public static void Build()
        {
            Player player = Player.m_localPlayer;
            if (!player)
            {
                Print("Load a world first.");
                return;
            }

            if (!ZNet.instance.IsServer() && !SynchronizationManager.Instance.PlayerIsAdmin)
            {
                Print("Only the host or an admin can build the arena.");
                return;
            }

            ZNetView existing = FindTable(player.transform.position, out _);
            if (existing)
            {
                float distance = Vector3.Distance(existing.transform.position, player.transform.position);
                Print($"There's already an arena {distance:0} m from here. Type 'arena clear' near it first.");
                return;
            }

            var layout = new ArenaLayout(GauntletConfig.WallSegments.Value, GauntletConfig.WallRows.Value,
                GauntletConfig.Stations.Value);
            Vector3 center = player.transform.position;
            float yaw = player.transform.rotation.eulerAngles.y;
            float radius = layout.Footprint + 2f;

            if (!CheckSite(layout, center, yaw, radius, out float floor, out string problem))
            {
                Print(problem);
                return;
            }

            int cleared = ClearSite(center, radius);
            LevelGround(center, floor, radius);
            Vector3 origin = new Vector3(center.x, floor, center.z);
            int placed = PlacePieces(layout, origin, yaw, out List<string> missing);

            if (Mathf.Abs(player.transform.position.y - floor) > 0.3f)
            {
                player.TeleportTo(origin + Vector3.up * 0.2f, player.transform.rotation, distantTeleport: false);
            }

            Print($"Built the arena: {placed} pieces, {2f * layout.Apothem:0} m across, floor at {floor:0.0} m. " +
                  $"Cleared {cleared} trees, rocks and plants. The armory is straight ahead, through the iron gate.");
            if (missing.Count > 0)
            {
                Print($"Missing prefabs (skipped): {string.Join(", ", missing.Distinct())}");
            }
        }

        public static void Clear()
        {
            Player player = Player.m_localPlayer;
            if (!player)
            {
                Print("Load a world first.");
                return;
            }

            if (!ZNet.instance.IsServer() && !SynchronizationManager.Instance.PlayerIsAdmin)
            {
                Print("Only the host or an admin can remove the arena.");
                return;
            }

            if (Run.GauntletRun.Instance && Run.GauntletRun.Instance.IsActive)
            {
                Print("A run is on. Type 'arena stop' first.");
                return;
            }

            List<ZNetView> pieces = Within(player.transform.position, SearchRadius).Where(ArenaPieces.IsArena).ToList();
            if (pieces.Count == 0)
            {
                Print($"No arena within {SearchRadius:0} m.");
                return;
            }

            foreach (ZNetView nview in pieces)
            {
                nview.ClaimOwnership();
                ZNetScene.instance.Destroy(nview.gameObject);
            }

            Print($"Removed {pieces.Count} arena pieces. The ground stays levelled and paved.");
        }

        /// <summary>
        /// Builds the nearby arena again where it stands, facing the same way, with the current
        /// layout and config: how an arena from an older version gets new pieces.
        /// </summary>
        public static void Rebuild()
        {
            Player player = Player.m_localPlayer;
            if (!player)
            {
                Print("Load a world first.");
                return;
            }

            if (!ZNet.instance.IsServer() && !SynchronizationManager.Instance.PlayerIsAdmin)
            {
                Print("Only the host or an admin can rebuild the arena.");
                return;
            }

            if (Run.GauntletRun.Instance && Run.GauntletRun.Instance.IsActive)
            {
                Print("A run is on. Type 'arena stop' first.");
                return;
            }

            ZNetView table = FindTable(player.transform.position, out _);
            if (!table)
            {
                Print($"No arena within {SearchRadius:0} m. Build one with: arena build");
                return;
            }

            ZDO settings = table.GetZDO();
            Vector3 origin = settings.GetVec3(ArenaPieces.CenterKey, table.transform.position);
            float yaw = settings.GetFloat(ArenaPieces.YawKey);
            var records = Run.GauntletScore.ReadRecords(settings);
            var layout = new ArenaLayout(GauntletConfig.WallSegments.Value, GauntletConfig.WallRows.Value,
                GauntletConfig.Stations.Value);
            float radius = layout.Footprint + 2f;

            // Checked before anything is removed, so a failed check leaves the old arena standing.
            if (!CheckSite(layout, origin, yaw, radius, out _, out string problem))
            {
                Print(problem);
                return;
            }

            List<ZNetView> old = Within(origin, SearchRadius).Where(ArenaPieces.IsArena).ToList();
            foreach (ZNetView nview in old)
            {
                nview.ClaimOwnership();
                ZNetScene.instance.Destroy(nview.gameObject);
            }

            ClearSite(origin, radius);
            LevelGround(origin, origin.y, radius);
            int placed = PlacePieces(layout, origin, yaw, out List<string> missing, records);
            Print($"Rebuilt the arena in place: removed {old.Count} old pieces, placed {placed}.");
            if (missing.Count > 0)
            {
                Print($"Missing prefabs (skipped): {string.Join(", ", missing.Distinct())}");
            }
        }

        public static void Info()
        {
            Player player = Player.m_localPlayer;
            if (!player)
            {
                Print("Load a world first.");
                return;
            }

            ZNetView table = FindTable(player.transform.position, out int count);
            if (!table)
            {
                Print($"No arena within {SearchRadius:0} m. Stand where you want its centre, face where the " +
                      "armory should go, and type: arena build");
                return;
            }

            ZDO zdo = table.GetZDO();
            Vector3 center = zdo.GetVec3(ArenaPieces.CenterKey, table.transform.position);
            var layout = new ArenaLayout(zdo.GetInt(ArenaPieces.SegmentsKey), zdo.GetInt(ArenaPieces.RowsKey),
                zdo.GetInt(ArenaPieces.StationsKey));
            float distance = Vector3.Distance(player.transform.position, center);
            Print($"Arena centre {center.x:0}, {center.z:0} (floor {center.y:0.0} m), {distance:0} m from you. " +
                  $"{2f * layout.Apothem:0} m across, walls {2 * layout.Rows} m high, {layout.Stations} gear stations, " +
                  $"{layout.SpawnPoints.Count} spawn pens. {count} of its {layout.Pieces.Count} pieces are loaded.");
        }

        /// <summary>
        /// Finds the floor height and whether the site works: no no-build zone or landmark, no
        /// player buildings, and ground inside the walls close enough to the floor to level.
        /// </summary>
        private static bool CheckSite(ArenaLayout layout, Vector3 center, float yaw, float radius,
            out float floor, out string problem)
        {
            floor = center.y;
            problem = null;

            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            float min = float.MaxValue, max = float.MinValue;
            for (float x = -radius; x <= radius; x += 2f)
            {
                for (float z = -radius; z <= radius; z += 2f)
                {
                    var local = new Vector3(x, 0f, z);
                    if (!layout.Covers(local)) continue;
                    Vector3 p = center + facing * local;
                    if (!Heightmap.GetHeight(p, out float h))
                    {
                        problem = "Part of the area isn't loaded yet. Wait a moment and try again.";
                        return false;
                    }

                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                    if (Location.IsInsideNoBuildLocation(p))
                    {
                        problem = "Too close to a place where building isn't allowed (such as the start, a trader or a boss altar).";
                        return false;
                    }
                }
            }

            if (max - min > 2f * MaxLevelDelta)
            {
                problem = $"The ground inside the walls would vary by {max - min:0} m, and the arena can only even out " +
                          $"{2f * MaxLevelDelta:0} m. Find flatter ground, face another way, or lower WallSegments in the config.";
                return false;
            }

            Heightmap.GetHeight(center, out float ground);
            floor = Mathf.Clamp(ground, max - MaxLevelDelta, min + MaxLevelDelta);

            float water = ZoneSystem.instance.m_waterLevel;
            if (floor < water + 1f)
            {
                floor = water + 1f;
                if (floor > min + MaxLevelDelta)
                {
                    problem = "Too much of the area is under water. Move further inland.";
                    return false;
                }
            }

            int buildings = 0;
            foreach (ZNetView nview in Within(center, radius))
            {
                if (Landmarks.Any(t => nview.GetComponentInChildren(t)))
                {
                    problem = $"There's a landmark in the way ({Utils.GetPrefabName(nview.gameObject)}). Build somewhere else.";
                    return false;
                }

                Piece piece = nview.GetComponent<Piece>();
                if (piece && piece.IsPlacedByPlayer()) buildings++;
            }

            if (buildings > 0)
            {
                problem = $"{buildings} built pieces are inside the arena's {2f * radius:0} m footprint. " +
                          "Build somewhere else or move them.";
                return false;
            }

            return true;
        }

        /// <summary>Removes trees, rocks, plants and ruins (pieces nobody built) from the site.</summary>
        private static int ClearSite(Vector3 center, float radius)
        {
            var doomed = new List<ZNetView>();
            foreach (ZNetView nview in Within(center, radius))
            {
                if (nview.GetComponent<Character>()) continue;
                if (ArenaPieces.IsOuterPortal(nview)) continue;
                Piece piece = nview.GetComponent<Piece>();
                bool ruin = piece && !piece.IsPlacedByPlayer();
                if (ruin || Clearable.Any(t => nview.GetComponent(t))) doomed.Add(nview);
            }

            foreach (ZNetView nview in doomed)
            {
                nview.ClaimOwnership();
                ZNetScene.instance.Destroy(nview.gameObject);
            }

            return doomed.Count;
        }

        /// <summary>
        /// Levels and paves a circle. The game's own terrain operations are sent as a prefab hash,
        /// which can't carry a custom radius, so this applies the operation directly on each
        /// terrain chunk's compiler, which saves and shares it like any other edit.
        /// </summary>
        private static void LevelGround(Vector3 center, float floor, float radius)
        {
            var settings = new TerrainOp.Settings
            {
                m_level = true,
                m_levelRadius = radius,
                m_square = false,
                m_levelOffset = 0f,
                m_raise = false,
                m_smooth = false,
                m_paintCleared = true,
                m_paintType = TerrainModifier.PaintType.Paved,
                m_paintRadius = radius,
                m_paintStrength = 1f,
                m_paintExp = 0.01f,
                m_paintHeightCheck = false,
                m_halfOffset = false,
            };

            var maps = new List<Heightmap>();
            Heightmap.FindHeightmap(center, radius, maps);
            Vector3 target = new Vector3(center.x, floor, center.z);
            foreach (Heightmap map in maps)
            {
                TerrainComp compiler = map.GetAndCreateTerrainCompiler();
                if (!compiler) continue;
                if (!compiler.IsOwner()) compiler.m_nview.ClaimOwnership();
                compiler.DoOperation(target, Vector3.zero, settings);
            }
        }

        /// <param name="records">The arena's records (see <see cref="Run.GauntletScore"/>), kept through a rebuild.</param>
        private static int PlacePieces(ArenaLayout layout, Vector3 origin, float yaw, out List<string> missing,
            Dictionary<Difficulty, (int Wave, string By)> records = null)
        {
            missing = new List<string>();
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            int placed = 0;
            foreach (Placement p in layout.Pieces)
            {
                GameObject prefab = ZNetScene.instance.GetPrefab(p.Prefab);
                // The wardrobe came with the Deep North; without it the spoils go in a reinforced chest.
                if (!prefab && p.Prefab == ArenaLayout.Wardrobe) prefab = ZNetScene.instance.GetPrefab(ArenaLayout.Chest);
                if (!prefab)
                {
                    missing.Add(p.Prefab);
                    continue;
                }

                GameObject piece = Object.Instantiate(prefab, origin + facing * p.Position,
                    Quaternion.Euler(0f, yaw + p.Yaw, 0f));
                ArenaPieces.Tag(piece, p.Role);
                placed++;

                if (p.Role == ArenaLayout.RoleTable)
                {
                    ZDO zdo = piece.GetComponent<ZNetView>().GetZDO();
                    zdo.Set(ArenaPieces.CenterKey, origin);
                    zdo.Set(ArenaPieces.YawKey, yaw);
                    zdo.Set(ArenaPieces.SegmentsKey, layout.Segments);
                    zdo.Set(ArenaPieces.RowsKey, layout.Rows);
                    zdo.Set(ArenaPieces.StationsKey, layout.Stations);
                    Run.GauntletScore.WriteRecords(zdo, records);
                }
            }

            return placed;
        }

        /// <summary>The arena's table (which holds its settings) near a point, and how many arena pieces are loaded there.</summary>
        internal static ZNetView FindTable(Vector3 near, out int pieces)
        {
            ZNetView table = null;
            pieces = 0;
            foreach (ZNetView nview in Within(near, SearchRadius))
            {
                if (!ArenaPieces.IsArena(nview)) continue;
                pieces++;
                if (nview.GetZDO().GetString(ArenaPieces.RoleKey) == ArenaLayout.RoleTable) table = nview;
            }

            return table;
        }

        /// <summary>Networked objects loaded within a horizontal distance of a point.</summary>
        internal static List<ZNetView> Within(Vector3 center, float radius)
        {
            var found = new List<ZNetView>();
            foreach (ZNetView nview in ZNetScene.instance.m_instances.Values)
            {
                if (!nview || !nview.IsValid()) continue;
                Vector3 d = nview.transform.position - center;
                if (d.x * d.x + d.z * d.z <= radius * radius) found.Add(nview);
            }

            return found;
        }

        private static void Print(string message) => ArenaCommand.Print(message);
    }
}
