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
                  $"Cleared {cleared} trees, rocks and plants. The armory is straight ahead, through the iron gate, " +
                  "and its portal out is upstairs.");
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
                  $"{2f * layout.Apothem:0} m across, walls {2 * layout.Rows} m high, {layout.Stations} lockers, " +
                  $"{layout.SpawnPoints.Count} spawn pens. {count} of its {layout.Pieces.Count} pieces are loaded.");
            if (zdo.GetInt(ArenaPieces.LayoutKey) < ArenaLayout.Version) Print(OutdatedLayout);
        }

        /// <summary>What a run, and 'arena info', say about an arena built to an older layout.</summary>
        internal const string OutdatedLayout =
            "This arena needs the updated double gate and inward-facing wardrobes. " +
            "Type 'arena rebuild' near it to bring it up to date (its records are kept).";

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

        internal static bool Leveling { get; private set; }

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
                Leveling = true;
                try { compiler.DoOperation(target, Vector3.zero, settings); }
                finally { Leveling = false; }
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

                Quaternion rotation = Quaternion.Euler(0f, yaw + p.Yaw + Turn(prefab), 0f);
                Vector3 position = origin + facing * p.Position + rotation * Offset(prefab, p.Align);
                GameObject piece = Object.Instantiate(prefab, position, rotation);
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
                    zdo.Set(ArenaPieces.LayoutKey, ArenaLayout.Version);
                    Run.GauntletScore.WriteRecords(zdo, records);
                }
            }

            return placed;
        }

        /// <summary>
        /// From a placement's position to where its piece's pivot goes, in the piece's own space
        /// (see <see cref="PieceAlign"/>), from the piece's colliders. Nothing for a piece without any.
        /// </summary>
        private static Vector3 Offset(GameObject prefab, PieceAlign align)
        {
            if (align == PieceAlign.Pivot) return Vector3.zero;
            Bounds? found = ArenaCommand.ColliderBounds(prefab);
            if (!found.HasValue) return Vector3.zero;
            Bounds b = found.Value;
            // A couple of centimetres off a wall, so the two don't flicker into each other.
            float back = -b.center.z;
            if (align == PieceAlign.Back)
            {
                // Wardrobe doors face local -Z. Keep its +Z back against the same wall after turning it.
                back = prefab.name == ArenaLayout.Wardrobe ? -0.02f - b.max.z : 0.02f - b.min.z;
            }
            return new Vector3(-b.center.x, -b.min.y, back);
        }

        private static readonly Dictionary<string, float> turns = new Dictionary<string, float>();

        /// <summary>
        /// Degrees a piece is turned by, beyond its placement, to face the way the layout means:
        /// stairs rise towards their +z, a curse sign is read from its +z. Worked out from the
        /// prefab, once each.
        /// </summary>
        private static float Turn(GameObject prefab)
        {
            string name = prefab.name;
            if (turns.TryGetValue(name, out float turn)) return turn;
            turn = 0f;
            if (name == ArenaLayout.Wardrobe || (name == ArenaLayout.Stair && !RisesForward(prefab))) turn = 180f;
            if (prefab.GetComponentInChildren<Sign>(true) && !ArenaPieces.SignReadsFromFront(prefab)) turn = 180f;
            turns[name] = turn;
            if (turn != 0f) Jotunn.Logger.LogInfo($"'{name}' faces the other way from the arena's plan; it's turned round.");
            return turn;
        }

        /// <summary>
        /// Whether a stair rises towards its +z: its upper snap points (where the next piece goes) are
        /// further along than its lower ones. Without snap points to tell, it's taken to.
        /// </summary>
        private static bool RisesForward(GameObject prefab)
        {
            Bounds? box = ArenaCommand.ColliderBounds(prefab);
            float middle = box.HasValue ? box.Value.center.y : 0.5f;
            float high = 0f, low = 0f;
            int highs = 0, lows = 0;
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (t == prefab.transform || !t.CompareTag("snappoint")) continue;
                Vector3 p = prefab.transform.InverseTransformPoint(t.position);
                if (p.y > middle)
                {
                    high += p.z;
                    highs++;
                }
                else
                {
                    low += p.z;
                    lows++;
                }
            }

            if (highs == 0 || lows == 0) return true;
            return high / highs >= low / lows - 0.01f;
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
