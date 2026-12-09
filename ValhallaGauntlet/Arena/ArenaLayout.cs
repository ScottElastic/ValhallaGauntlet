using System.Collections.Generic;
using UnityEngine;

namespace ValhallaGauntlet.Arena
{
    /// <summary>One piece of the arena, relative to the arena's centre and facing.</summary>
    internal readonly struct Placement
    {
        public readonly string Prefab;

        /// <summary>x = right, y = up from the arena floor, z = towards the armory.</summary>
        public readonly Vector3 Position;

        /// <summary>Degrees, added to the arena's facing.</summary>
        public readonly float Yaw;

        /// <summary>What the round loop needs to find again (a station's stand, the table), or null.</summary>
        public readonly string Role;

        public Placement(string prefab, Vector3 position, float yaw, string role = null)
        {
            Prefab = prefab;
            Position = position;
            Yaw = yaw;
            Role = role;
        }
    }

    /// <summary>
    /// Where every piece of the arena goes. Pure geometry: nothing here touches the world, so the
    /// same settings always give the same arena and the round loop can recompute spawn points
    /// from the stored settings.
    ///
    /// The arena is a regular octagon of stone walls. Side 0 faces the way the builder looked and
    /// has the armory behind it, reached through an iron gate. The diagonal sides (1, 3, 5, 7)
    /// each open into a walled pen that the waves spawn in. Each side is <see cref="Segments"/>
    /// 4 m wall pieces long and <see cref="Rows"/> 2 m rows high.
    /// </summary>
    internal sealed class ArenaLayout
    {
        public const string Wall = "stone_wall_4x2";      // 4 x 2 x 1 m, pivot in the middle
        public const string Pillar = "stone_pillar";      // 1 x 2 x 1 m, pivot in the middle
        public const string Block1 = "stone_wall_1x1";    // 1 x 1 x 1 m
        public const string Block2 = "stone_wall_2x1";    // 2 x 1 x 1 m
        public const string Gate = "iron_grate";          // 2 x 3 m door, pivot 1 m above its foot
        public const string Column = "blackmarble_column_3"; // 2 x 8 x 2 m, pivot in the middle
        public const string Brazier = "piece_brazierfloor01"; // pivot 0.95 m above its foot
        public const string Torch = "piece_groundtorch";  // pivot 0.65 m above its foot
        public const string ArmorStand = "ArmorStand";
        public const string ItemStand = "itemstand";      // wall-mounted
        public const string Table = "piece_table_oak";    // 6.45 x 1.85 m
        public const string Workbench = "piece_workbench"; // 3 x 1.1 m
        public const string Forge = "forge";              // 1.8 x 1 m
        public const string BlackForge = "blackforge";    // 3.6 x 1 m, centred 0.05 m right of its pivot
        public const string MageTable = "piece_magetable"; // 2.65 x 2.2 m, reaching 1.4 m behind its pivot
        public const string Chest = "piece_chest";        // reinforced chest, 1.85 x 0.95 m, if there's no wardrobe
        public const string Wardrobe = "piece_chest_warderobe"; // 1.35 x 0.85 m, 2.1 m tall
        public const string Portal = "portal_wood";       // 4.2 x 1.2 m, 3.3 m tall, facing +z
        public const string Barrel = "piece_chest_barrel"; // 0.8 x 0.8 m, pivot at its foot

        // The break room's comfort.
        public const string LoxRug = "rug_fur";
        public const string WolfRug = "rug_wolf";
        public const string Throne = "piece_throne01";
        public const string Bench = "piece_bench01";
        public const string Chair = "piece_chair";
        public const string Banner = "piece_banner01";
        public const string Banner2 = "piece_banner02";
        public const string Maypole = "piece_maypole";
        public const string JackOTurnip = "piece_jackoturnip";

        // Either side of the armory gate, in the arena: the mod's own pieces (see ArenaProps).
        public const string RuneStone = ArenaProps.RuneStoneName; // 3 x 1.7 m, 4.5 m tall
        public const string ReadyBell = ArenaProps.ReadyBellName; // 2.6 x 0.6 m, 3 m tall

        public const string RoleTable = "table";
        public const string RoleRuneStone = "runestone";
        public const string RoleBell = "bell";
        public const string RoleArmorStand = "armor";     // "armor:<station>"
        public const string RoleItemStand = "item";       // "item:<station>:<slot>"
        public const string RoleChest = "chest";
        public const string RolePortal = "portal";
        public const string RoleBerries = "berries";

        /// <summary>The armory's crafting stations, where gear is repaired. Recipes name them by prefab.</summary>
        public static readonly string[] CraftingStations = { Workbench, Forge, BlackForge, MageTable };

        public const int MaxStations = 8;

        private static readonly float Tan22 = Mathf.Tan(22.5f * Mathf.Deg2Rad);
        private static readonly float Cos22 = Mathf.Cos(22.5f * Mathf.Deg2Rad);

        public readonly int Segments;
        public readonly int Rows;
        public readonly int Stations;

        /// <summary>Length of one side's inner face.</summary>
        public readonly float SideLength;

        /// <summary>Centre to the middle of a side's inner face.</summary>
        public readonly float Apothem;

        /// <summary>Centre to an inner corner.</summary>
        public readonly float CornerRadius;

        public readonly List<Placement> Pieces = new List<Placement>();

        /// <summary>Middle of each spawn pen, at floor level.</summary>
        public readonly List<Vector3> SpawnPoints = new List<Vector3>();

        /// <summary>
        /// Where each pen opens into the arena, 4 m inside the walls. Bosses arrive here: most of
        /// them don't fit in a pen.
        /// </summary>
        public readonly List<Vector3> PenMouths = new List<Vector3>();

        /// <summary>In front of each gear station: where its bot waits out the intermission.</summary>
        public readonly List<Vector3> StationFronts = new List<Vector3>();

        /// <summary>Middle of the armory floor.</summary>
        public Vector3 ArmoryCenter { get; private set; }

        /// <summary>Inside the armory, between the gate and the table.</summary>
        public Vector3 ArmoryEntry { get; private set; }

        /// <summary>In the arena, 3 m in front of the armory gate.</summary>
        public Vector3 GateFront { get; private set; }

        /// <summary>Farthest any piece reaches from the centre, horizontally.</summary>
        public float Footprint { get; private set; }

        public ArenaLayout(int segments, int rows, int stations)
        {
            // An even count puts a seam in the middle of every side, where gates and pens go.
            Segments = Mathf.Max(4, segments + (segments & 1));
            // The armory gate is 3 m tall and the wall above it is built from 1 m blocks up to 4 m.
            Rows = Mathf.Max(3, rows);
            Stations = Mathf.Clamp(stations, 1, MaxStations);

            SideLength = 4f * Segments;
            Apothem = SideLength / (2f * Tan22);
            CornerRadius = Apothem / Cos22;

            for (int side = 0; side < 8; side++)
            {
                AddSide(side);
                AddCorner(side);
            }

            AddArmory();
            AddCover();

            foreach (Placement p in Pieces)
            {
                float reach = new Vector2(p.Position.x, p.Position.z).magnitude + 1.5f;
                if (reach > Footprint) Footprint = reach;
            }
        }

        /// <summary>
        /// Whether a point (relative to the centre, as in <see cref="Placement.Position"/>) is
        /// inside the walls: the octagon, the armory or a pen. The ground there has to be levelled;
        /// outside it can stay as it is.
        /// </summary>
        public bool Covers(Vector3 p)
        {
            bool inOctagon = true;
            for (int side = 0; side < 8; side++)
            {
                if (Vector3.Dot(p, Normal(side * 45f)) > Apothem + 1f) inOctagon = false;
            }

            if (inOctagon) return true;

            for (int side = 0; side < 8; side++)
            {
                if (side != 0 && !IsPenSide(side)) continue;
                float along = Vector3.Dot(p, Tangent(side * 45f));
                float @out = Vector3.Dot(p, Normal(side * 45f)) - Apothem;
                float halfWidth = side == 0 ? 9f : 5f;
                float depth = side == 0 ? 14f : 10f;
                if (Mathf.Abs(along) <= halfWidth && @out >= 0f && @out <= depth) return true;
            }

            return false;
        }

        /// <summary>Whether a point (relative to the centre) is inside the armory's walls.</summary>
        public bool InArmory(Vector3 p)
        {
            // Side 0 faces +z, so the armory runs along x and out along z.
            float @out = p.z - Apothem;
            return Mathf.Abs(p.x) <= 8f && @out >= 1f && @out <= 13f;
        }

        private static bool IsPenSide(int side) => (side & 1) == 1;

        /// <summary>Outward direction of a side.</summary>
        private static Vector3 Normal(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        /// <summary>
        /// How far from <paramref name="p"/> (relative to the centre, inside the octagon) along
        /// <paramref name="dir"/> the octagon's walls are. Height doesn't count.
        /// </summary>
        public float DistanceToWall(Vector3 p, Vector3 dir)
        {
            p.y = 0f;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return 0f;
            dir.Normalize();
            float nearest = float.MaxValue;
            for (int side = 0; side < 8; side++)
            {
                Vector3 n = Normal(side * 45f);
                float toward = Vector3.Dot(dir, n);
                if (toward <= 0.0001f) continue;
                float t = (Apothem - Vector3.Dot(p, n)) / toward;
                if (t < nearest) nearest = t;
            }

            return nearest == float.MaxValue ? 0f : Mathf.Max(0f, nearest);
        }

        /// <summary>Along a side, left to right as seen from the centre.</summary>
        private static Vector3 Tangent(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.right;

        /// <summary>
        /// A point on side <paramref name="side"/>: <paramref name="along"/> metres along it from its
        /// middle, <paramref name="out"/> metres out from its inner face, <paramref name="up"/> above the floor.
        /// </summary>
        private Vector3 OnSide(int side, float along, float @out, float up)
        {
            float yaw = side * 45f;
            return Normal(yaw) * (Apothem + @out) + Tangent(yaw) * along + Vector3.up * up;
        }

        private void Add(string prefab, Vector3 position, float yaw, string role = null) =>
            Pieces.Add(new Placement(prefab, position, yaw, role));

        private static float RowHeight(int row) => 1f + 2f * row;

        private void AddSide(int side)
        {
            float yaw = side * 45f;
            int middleLeft = Segments / 2 - 1;
            int middleRight = Segments / 2;

            for (int i = 0; i < Segments; i++)
            {
                float along = -SideLength / 2f + 2f + 4f * i;
                bool middle = i == middleLeft || i == middleRight;
                for (int row = 0; row < Rows; row++)
                {
                    if (middle && IsPenSide(side)) continue;         // open into the pen
                    if (middle && side == 0 && row < 2) continue;    // armory gate, built below
                    Add(Wall, OnSide(side, along, 0.5f, RowHeight(row)), yaw);
                }
            }

            if (side == 0) AddArmoryGate();
            else if (IsPenSide(side)) AddPen(side);
        }

        /// <summary>Fills the outer wedge where two sides meet.</summary>
        private void AddCorner(int side)
        {
            float yaw = side * 45f + 22.5f;
            for (int row = 0; row < Rows; row++)
            {
                Add(Pillar, Normal(yaw) * (CornerRadius + 0.5f) + Vector3.up * RowHeight(row), yaw);
            }
        }

        /// <summary>The middle 8 m of side 0 below 4 m: a 2 m iron gate in 1 m stone blocks.</summary>
        private void AddArmoryGate()
        {
            for (int level = 0; level < 4; level++)
            {
                float up = 0.5f + level;
                foreach (float sign in new[] { -1f, 1f })
                {
                    Add(Block2, OnSide(0, sign * 3f, 0.5f, up), 0f);
                    Add(Block1, OnSide(0, sign * 1.5f, 0.5f, up), 0f);
                }

                if (level == 3) Add(Block2, OnSide(0, 0f, 0.5f, up), 0f); // lintel
            }

            Add(Gate, OnSide(0, 0f, 0.5f, 1f), 0f);

            // In the arena, against the wall either side of the gate and facing the middle: the
            // rune stone that starts a run, and the bell fighters ring when they're ready.
            Add(RuneStone, OnSide(0, -6.5f, -1.3f, 0f), 180f, RoleRuneStone);
            Add(ReadyBell, OnSide(0, 6.5f, -1f, 0f), 180f, RoleBell);
        }

        /// <summary>An 8 x 8 m walled pen behind the opening in a diagonal side.</summary>
        private void AddPen(int side)
        {
            float yaw = side * 45f;
            for (int row = 0; row < Rows; row++)
            {
                float up = RowHeight(row);
                foreach (float sign in new[] { -1f, 1f })
                {
                    Add(Wall, OnSide(side, sign * 4.5f, 3f, up), yaw + 90f);
                    Add(Wall, OnSide(side, sign * 4.5f, 7f, up), yaw + 90f);
                    Add(Wall, OnSide(side, sign * 2f, 9.5f, up), yaw);
                    Add(Pillar, OnSide(side, sign * 4.5f, 9.5f, up), yaw);
                }
            }

            SpawnPoints.Add(OnSide(side, 0f, 5f, 0f));
            PenMouths.Add(OnSide(side, 0f, -4f, 0f));
        }

        /// <summary>
        /// A 16 x 12 m room behind side 0 (inside: 8 m either side of the gate, 1 to 13 m out),
        /// with the gear stations along its walls, the dining table in the middle, crafting
        /// stations either side of the gate, the Galdr table and the spoils wardrobe halfway along
        /// the side walls, and the portal out between the table and the back stations.
        /// </summary>
        private void AddArmory()
        {
            for (int row = 0; row < Rows; row++)
            {
                float up = RowHeight(row);
                foreach (float sign in new[] { -1f, 1f })
                {
                    foreach (float @out in new[] { 3f, 7f, 11f })
                    {
                        Add(Wall, OnSide(0, sign * 8.5f, @out, up), 90f);
                    }

                    Add(Wall, OnSide(0, sign * 2f, 13.5f, up), 0f);
                    Add(Wall, OnSide(0, sign * 6f, 13.5f, up), 0f);
                    Add(Pillar, OnSide(0, sign * 8.5f, 13.5f, up), 0f);
                }
            }

            ArmoryCenter = OnSide(0, 0f, 7f, 0f);
            ArmoryEntry = OnSide(0, 0f, 3f, 0f);
            GateFront = OnSide(0, 0f, -3f, 0f);
            Add(Table, ArmoryCenter, 0f, RoleTable);

            foreach (float sign in new[] { -1f, 1f })
            {
                Add(Torch, OnSide(0, sign * 7.3f, 1.8f, 0.65f), 0f);
                Add(Torch, OnSide(0, sign * 7.3f, 12.2f, 0.65f), 0f);
            }

            for (int station = 0; station < Stations; station++)
            {
                AddStation(station);
            }

            // Against the gate wall, facing into the room: workbench and forge left of the gate,
            // black forge right of it.
            Add(Workbench, OnSide(0, -5.3f, 1.7f, 0f), 0f);
            Add(Forge, OnSide(0, -2.6f, 1.6f, 0f), 0f);
            Add(BlackForge, OnSide(0, 5f, 1.6f, 0f), 0f);

            // Between the gate and the black forge: a barrel of Bukeperries, to empty your stomach
            // and eat something else.
            Add(Barrel, OnSide(0, 2.2f, 1.6f, 0f), 0f, RoleBerries);

            // Halfway along the side walls, between the side stations, facing into the room: the
            // Galdr table, and the spoils in a wardrobe (ArenaPieces makes it hold plenty).
            Add(MageTable, OnSide(0, -6.5f, 7f, 0f), 90f);
            Add(Wardrobe, OnSide(0, 7.45f, 7f, 0f), -90f, RoleChest);

            // Between the table and the back stations, facing them: the portal out, linked to
            // the one the host puts up elsewhere (at the world's spawn, say) with 'arena portal'.
            // Who comes through it from there steps out towards the gear.
            Add(Portal, OnSide(0, 0f, 9.5f, 0f), 0f, RolePortal);

            AddBreakroom();
        }

        /// <summary>
        /// Comfort, for the Rested the armory gives between waves (<see cref="Breakroom"/>): a lox
        /// rug where players arrive, a wolf rug and a chair at the left end of the table, a throne
        /// at its right end and a bench along its front, banners high on the side walls, a maypole
        /// and a jack-o-turnip. All of it keeps to the middle of the room, within reach of every
        /// corner, and clear of the stations' spots (the side stations included) and the paths to
        /// them. (A hearth stood between the table and the back stations, and made the room tight.)
        /// </summary>
        private void AddBreakroom()
        {
            Add(LoxRug, OnSide(0, 0f, 3.9f, 0.03f), 0f);
            Add(WolfRug, OnSide(0, -4.6f, 7f, 0.03f), 90f);
            Add(Chair, OnSide(0, -4.4f, 7f, 0f), 90f);          // facing the table
            Add(Throne, OnSide(0, 4.6f, 7f, 0f), -90f);         // facing the table
            Add(Bench, OnSide(0, 0f, 5.2f, 0f), 0f);
            Add(Banner, OnSide(0, -7.9f, 9.6f, 4.5f), 90f);
            Add(Banner2, OnSide(0, 7.9f, 9.6f, 4.5f), -90f);
            Add(Maypole, OnSide(0, 4.6f, 9.9f, 0f), 0f);
            Add(JackOTurnip, OnSide(0, -4.4f, 8.3f, 0f), 90f);
        }

        /// <summary>
        /// Stations 0-3 stand along the back wall, 4-5 on the left wall and 6-7 on the right.
        /// Each is an armor stand with two item stands on the wall behind it. The side stations
        /// keep to the ends of their walls, leaving the middle for the Galdr table and the chest.
        /// </summary>
        private void AddStation(int station)
        {
            Vector3 wallPoint;   // on the wall's inner face, at floor level
            Vector3 inward;      // from the wall into the room
            if (station < 4)
            {
                wallPoint = OnSide(0, -6f + 4f * station, 13f, 0f);
                inward = -Vector3.forward;
            }
            else
            {
                float sign = station < 6 ? -1f : 1f;
                float @out = (station & 1) == 0 ? 3.8f : 10.2f;
                wallPoint = OnSide(0, sign * 8f, @out, 0f);
                inward = new Vector3(-sign, 0f, 0f);
            }

            Vector3 along = Vector3.Cross(Vector3.up, inward);
            float facing = Quaternion.LookRotation(inward).eulerAngles.y;

            Add(ArmorStand, wallPoint + inward * 0.6f, facing, $"{RoleArmorStand}:{station}");
            StationFronts.Add(wallPoint + inward * 1.8f);
            Add(ItemStand, wallPoint + along * -1.1f + Vector3.up * 1.5f, facing, $"{RoleItemStand}:{station}:0");
            Add(ItemStand, wallPoint + along * 1.1f + Vector3.up * 1.5f, facing, $"{RoleItemStand}:{station}:1");
        }

        /// <summary>
        /// Tall columns on the diagonals (in line with the pens), low walls between them, and a
        /// brazier in every corner for light.
        /// </summary>
        private void AddCover()
        {
            float columnRadius = Apothem * 0.38f;
            float wallRadius = Apothem * 0.55f;
            for (int i = 0; i < 4; i++)
            {
                float diagonal = 45f + 90f * i;
                Add(Column, Normal(diagonal) * columnRadius + Vector3.up * 4f, diagonal);

                float cardinal = 90f * i;
                foreach (float sign in new[] { -1f, 1f })
                {
                    Add(Wall, Normal(cardinal) * wallRadius + Tangent(cardinal) * (sign * 2f) + Vector3.up, cardinal);
                }
            }

            for (int corner = 0; corner < 8; corner++)
            {
                float yaw = corner * 45f + 22.5f;
                Add(Brazier, Normal(yaw) * (CornerRadius - 1.5f) + Vector3.up * 0.95f, yaw);
            }
        }
    }
}
