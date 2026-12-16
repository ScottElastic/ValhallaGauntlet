using System.Collections.Generic;
using UnityEngine;

namespace ValhallaGauntlet.Arena
{
    /// <summary>What a <see cref="Placement"/>'s position means for its piece.</summary>
    internal enum PieceAlign
    {
        /// <summary>The position is the piece's pivot.</summary>
        Pivot,

        /// <summary>
        /// The position is the middle of the piece's foot: the builder stands it there, centred,
        /// whatever its pivot (from its colliders). For a piece whose size isn't known here.
        /// </summary>
        Base,

        /// <summary>
        /// The position is the middle of the piece's back, at its foot: the builder puts it there
        /// with its back to a wall, whatever its pivot and depth (from its colliders).
        /// </summary>
        Back,
    }

    /// <summary>One piece of the arena, relative to the arena's centre and facing.</summary>
    internal readonly struct Placement
    {
        public readonly string Prefab;

        /// <summary>x = right, y = up from the arena floor, z = towards the armory. See <see cref="Align"/>.</summary>
        public readonly Vector3 Position;

        /// <summary>Degrees, added to the arena's facing.</summary>
        public readonly float Yaw;

        /// <summary>What the round loop needs to find again (a wardrobe, the table), or null.</summary>
        public readonly string Role;

        public readonly PieceAlign Align;

        public Placement(string prefab, Vector3 position, float yaw, string role = null, PieceAlign align = PieceAlign.Pivot)
        {
            Prefab = prefab;
            Position = position;
            Yaw = yaw;
            Role = role;
            Align = align;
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
        // Layout 5 has the inner double gate and wardrobes. Layout 6 adds an optional way in.
        public const int MinimumPlayableVersion = 5;
        public const int OutsideDoorVersion = 6;
        public const int Version = OutsideDoorVersion;

        public const string Wall = "stone_wall_4x2";      // 4 x 2 x 1 m, pivot in the middle
        public const string Pillar = "stone_pillar";      // 1 x 2 x 1 m, pivot in the middle
        public const string Block1 = "stone_wall_1x1";    // 1 x 1 x 1 m
        public const string Block2 = "stone_wall_2x1";    // 2 x 1 x 1 m
        public const string Floor = "stone_floor";        // 4 x 1 x 4 m, pivot in the middle
        public const string Floor2 = "stone_floor_2x2";   // 2 x 1 x 2 m, pivot in the middle
        public const string Stair = "stone_stair";        // 2 m wide, 2 m long, 1 m high, pivot in the middle of its foot
        public const string Gate = "iron_grate";          // 2 x 3 m door, pivot 1 m above its foot
        public const string Column = "blackmarble_column_3"; // 2 x 8 x 2 m, pivot in the middle
        public const string ColumnTip = "blackmarble_tip"; // the point on a column's top
        public const string Brazier = "piece_brazierfloor01"; // pivot 0.95 m above its foot
        public const string Torch = "piece_groundtorch";  // pivot 0.65 m above its foot
        public const string Sign = "sign";                // 1 x 0.55 m board, pivot in the middle
        public const string Table = "piece_table_oak";    // 6.45 x 1.85 m
        public const string Workbench = "piece_workbench"; // 3 x 1.1 m
        public const string Forge = "forge";              // 1.8 x 1 m
        public const string BlackForge = "blackforge";    // 3.6 x 1 m, centred 0.05 m right of its pivot
        public const string MageTable = "piece_magetable"; // 2.65 x 2.2 m, reaching 1.4 m behind its pivot
        public const string Wardrobe = "piece_chest_warderobe"; // 1.35 x 0.85 m, 2.1 m tall
        public const string Chest = "piece_chest";        // reinforced chest, 1.85 x 0.95 m, if there's no wardrobe
        public const string Obliterator = "incinerator";  // the obliterator: what goes in and is pulled for is gone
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
        public const string RoleFoodTable = "food-table"; // numbered; main table remains the arena anchor
        public const string RoleBukeSign = "buke-sign";
        public const string RoleRuneStone = "runestone";
        public const string RoleBell = "bell";
        public const string RoleWardrobe = "wardrobe";       // "wardrobe:<station>"
        public const string RoleObliterator = "obliterator"; // "obliterator:<station>"
        public const string RoleSign = "sign";               // "sign:<n>", see ArenaSigns
        public const string RoleStationSign = "station-sign"; // "station-sign:<n>", see StationSigns
        public const string RoleOutsideLeft = "outside-left";
        public const string RoleOutsideRight = "outside-right";
        public const string RoleEntranceSign = "armory-entrance";
        public const string RolePortal = "portal";
        public const string RoleBerries = "berries";

        /// <summary>The armory's crafting stations, where gear is repaired. Recipes name them by prefab.</summary>
        public static readonly string[] CraftingStations = { Workbench, Forge, BlackForge, MageTable };

        /// <summary>Lockers in the armory, one per player: the most players a run takes.</summary>
        public const int MaxStations = 10;

        /// <summary>
        /// The armory's inside: this far either side of the gate, and from 1 m out (the arena
        /// wall's outer face) to this far out. Side 0 is at least this wide, so the armory fits behind it.
        /// </summary>
        public const float ArmoryHalfWidth = 12f;
        public const float ArmoryBack = 25f;

        /// <summary>The top of the armory's upper floor, where its portal is. The room below is a metre lower.</summary>
        public const float UpperFloor = 5f;

        /// <summary>The stairs up: along the back wall, from here (a little left of the middle, seen from the gate) rising to the right, a metre a step.</summary>
        private const float StairsFrom = -4f;
        private const int StairSteps = 5;
        // The clear four-metre bay ends where the first stair begins.
        private const float DoorX = StairsFrom - 2f;
        public static Vector3 OutsideDoor(int segments) =>
            new Vector3(DoorX, 0f, ApothemFor(SetupRules.WallSegments(segments)) + ArmoryBack + 0.5f);

        private static float ApothemFor(int segments) => 4f * segments / (2f * Tan22);

        /// <summary>The lockers: half along each side wall, from front to back, this far apart.</summary>
        private const float FirstLocker = 5.4f;
        private const float LockerPitch = 3.8f;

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

        /// <summary>In front of each locker's wardrobe: where its bot waits out the intermission.</summary>
        public readonly List<Vector3> StationFronts = new List<Vector3>();

        /// <summary>Middle of the armory floor.</summary>
        public Vector3 ArmoryCenter { get; private set; }

        /// <summary>Inside the armory, between the gate and the table.</summary>
        public Vector3 ArmoryEntry { get; private set; }

        /// <summary>In the arena, 3 m in front of the armory gate.</summary>
        public Vector3 GateFront { get; private set; }

        /// <summary>Farthest any piece reaches from the centre, horizontally.</summary>
        public float Footprint { get; private set; }

        /// <summary>Height of the arena's walls.</summary>
        public float WallHeight => 2f * Rows;

        public ArenaLayout(int segments, int rows, int stations, int version = Version)
        {
            // An even count puts a seam in the middle of every side, where gates and pens go. Six
            // makes side 0 as wide as the armory behind it.
            Segments = SetupRules.WallSegments(segments);
            // The armory gate is 3 m tall and the wall above it is built from 1 m blocks up to 4 m;
            // the armory's upper floor is at 5 m and wants walls round it.
            Rows = Mathf.Max(5, rows);
            Stations = Mathf.Clamp(stations, 1, MaxStations);

            SideLength = 4f * Segments;
            Apothem = ApothemFor(Segments);
            CornerRadius = Apothem / Cos22;

            for (int side = 0; side < 8; side++)
            {
                AddSide(side);
                AddCorner(side);
            }

            AddArmory(version);
            AddCover();

            foreach (Placement p in Pieces)
            {
                float reach = new Vector2(p.Position.x, p.Position.z).magnitude + 1.5f;
                if (reach > Footprint) Footprint = reach;
            }
        }

        private List<(Vector3[] Points, bool Closed)> clearanceEdges;

        // Use the preview's actual corners. A radial margin misses spots alongside the armory.
        internal bool NearFootprint(Vector3 local, float margin)
        {
            if (Covers(local)) return true;
            if (margin <= 0f) return false;
            clearanceEdges ??= Outline();
            foreach (var edge in clearanceEdges)
            {
                Vector3[] p = edge.Points;
                int end = edge.Closed ? p.Length : p.Length - 1;
                for (int i = 0; i < end; i++)
                {
                    Vector3 a = p[i], b = p[(i + 1) % p.Length];
                    if (SetupRules.WithinEdge(local.x, local.z, a.x, a.z, b.x, b.z, margin)) return true;
                }
            }
            return false;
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
                float halfWidth = side == 0 ? ArmoryHalfWidth + 1f : 5f;
                float depth = side == 0 ? ArmoryBack + 1f : 10f;
                if (Mathf.Abs(along) <= halfWidth && @out >= 0f && @out <= depth) return true;
            }

            return false;
        }

        /// <summary>
        /// The edge of the ground <see cref="Covers"/> takes in, relative to the centre: the octagon,
        /// closed, then the armory and each pen as three sides standing out from it. What the
        /// placement preview draws.
        /// </summary>
        public List<(Vector3[] Points, bool Closed)> Outline()
        {
            var lines = new List<(Vector3[], bool)>();
            float corner = (Apothem + 1f) / Mathf.Cos(22.5f * Mathf.Deg2Rad);
            var octagon = new Vector3[8];
            for (int i = 0; i < 8; i++) octagon[i] = Normal(i * 45f + 22.5f) * corner;
            lines.Add((octagon, true));

            for (int side = 0; side < 8; side++)
            {
                if (side != 0 && !IsPenSide(side)) continue;
                float halfWidth = side == 0 ? ArmoryHalfWidth + 1f : 5f;
                float depth = side == 0 ? ArmoryBack + 1f : 10f;
                Vector3 along = Tangent(side * 45f), @out = Normal(side * 45f);
                Vector3 wall = @out * (Apothem + 1f), far = @out * (Apothem + depth);
                lines.Add((new[] { wall - along * halfWidth, far - along * halfWidth, far + along * halfWidth, wall + along * halfWidth }, false));
            }

            return lines;
        }

        /// <summary>Whether a point (relative to the centre) is inside the armory's walls, on either floor.</summary>
        public bool InArmory(Vector3 p)
        {
            // Side 0 faces +z, so the armory runs along x and out along z.
            float @out = p.z - Apothem;
            return Mathf.Abs(p.x) <= ArmoryHalfWidth && @out >= 1f && @out <= ArmoryBack;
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

        private void Add(string prefab, Vector3 position, float yaw, string role = null, PieceAlign align = PieceAlign.Pivot) =>
            Pieces.Add(new Placement(prefab, position, yaw, role, align));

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

        /// <summary>The middle 8 m of side 0 below 4 m: two 2 m iron gates in 1 m stone blocks.</summary>
        private void AddArmoryGate()
        {
            for (int level = 0; level < 4; level++)
            {
                float up = 0.5f + level;
                foreach (float sign in new[] { -1f, 1f })
                {
                    Add(Block2, OnSide(0, sign * 3f, 0.5f, up), 0f);
                    if (level == 3) Add(Block1, OnSide(0, sign * 1.5f, 0.5f, up), 0f);
                }

                if (level == 3) Add(Block2, OnSide(0, 0f, 0.5f, up), 0f); // lintel
            }

            // The iron grate hinges on local +X. Leave the full four metres clear between the jambs.
            Add(Gate, OnSide(0, -1f, 0.5f, 1f), 180f);
            Add(Gate, OnSide(0,  1f, 0.5f, 1f), 0f);

            // In the arena, against the wall either side of the gate and facing the middle: the
            // rune stone that starts a run, and the bell fighters ring when they're ready.
            Add(RuneStone, OnSide(0, -6.5f, -1.3f, 0f), 180f, RoleRuneStone);
            Add(ReadyBell, OnSide(0, 6.5f, -1f, 0f), 180f, RoleBell);

            // On the wall left of the rune stone, two by two and facing the middle: what the
            // curses are (ArenaSigns). Left to right, top to bottom, as seen from the arena.
            for (int n = 0; n < ArenaSigns.Count; n++)
            {
                float along = n % 2 == 0 ? -10.15f : -9f;
                float up = n < 2 ? 2.25f : 1.6f;
                Add(Sign, OnSide(0, along, -0.06f, up), 180f, $"{RoleSign}:{n}");
            }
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

        // The same 2 x 3 m iron leaves as the inner gate. Keep the stair landing and the
        // locker aisle clear, and put the lights outside both leaves' swing arcs.
        internal static IEnumerable<Placement> BackWall(int rows, float apothem, int version)
        {
            float z = apothem + ArmoryBack + 0.5f;
            bool entrance = version >= OutsideDoorVersion;
            for (int row = 0; row < rows; row++)
            for (float x = 2f - ArmoryHalfWidth; x < ArmoryHalfWidth; x += 4f)
            {
                if (entrance && x == DoorX && row < 2) continue;
                yield return new Placement(Wall, new Vector3(x, RowHeight(row), z), 0f);
            }

            if (!entrance) yield break;
            foreach (int side in new[] { -1, 1 })
            {
                float x = DoorX + side;
                yield return new Placement(Gate, new Vector3(x, 1f, z), side < 0 ? 180f : 0f,
                    side < 0 ? RoleOutsideLeft : RoleOutsideRight);
                yield return new Placement(Block2, new Vector3(x, 3.5f, z), 0f);
                yield return new Placement(Torch, new Vector3(DoorX + side * 3f, 0.65f, z + 1.2f), 0f);
            }
            yield return new Placement(Sign, new Vector3(DoorX, 3.5f, z + 0.56f), 0f, RoleEntranceSign);
        }

        /// <summary>
        /// A 24 x 24 m room behind side 0 (inside: 12 m either side of the gate, 1 to 25 m out),
        /// with a floor above it at <see cref="UpperFloor"/>. Downstairs: the crafting stations
        /// and the berry barrel along the gate wall, a locker per player along the side walls,
        /// the dining table in the middle, and the stairs up along the back wall. Upstairs: the
        /// portal out, where nobody walks into it by accident between waves.
        /// </summary>
        private void AddArmory(int version)
        {
            Pieces.AddRange(BackWall(Rows, Apothem, version));
            for (int row = 0; row < Rows; row++)
            {
                float up = RowHeight(row);
                foreach (float sign in new[] { -1f, 1f })
                {
                    for (float @out = 3f; @out < ArmoryBack; @out += 4f)
                    {
                        Add(Wall, OnSide(0, sign * (ArmoryHalfWidth + 0.5f), @out, up), 90f);
                    }

                    Add(Pillar, OnSide(0, sign * (ArmoryHalfWidth + 0.5f), ArmoryBack + 0.5f, up), 0f);
                }
            }

            ArmoryCenter = OnSide(0, 0f, 13f, 0f);
            ArmoryEntry = OnSide(0, 0f, 3.5f, 0f);
            GateFront = OnSide(0, 0f, -3f, 0f);
            Add(Table, ArmoryCenter, 0f, RoleTable);
            Add(Table, OnSide(0, 0f, 9f, 0f), 0f, RoleFoodTable + ":0");
            Add(Table, OnSide(0, 0f, 17f, 0f), 0f, RoleFoodTable + ":1");

            // Light, under the upper floor: the corners, and either side of the table.
            foreach (float sign in new[] { -1f, 1f })
            {
                Add(Torch, OnSide(0, sign * 11.3f, 1.8f, 0.65f), 0f);
                Add(Torch, OnSide(0, sign * 11.3f, 24.2f, 0.65f), 0f);
                Add(Torch, OnSide(0, sign * 7f, 9f, 0.65f), 0f);
                Add(Torch, OnSide(0, sign * 7f, 17f, 0.65f), 0f);
            }

            // Against the gate wall, facing into the room: the Galdr table, workbench and forge
            // left of the gate; a barrel of Bukeperries (to empty your stomach and eat something
            // else) and the black forge right of it.
            Add(MageTable, OnSide(0, -8.7f, 2.5f, 0f), 0f);
            Add(Workbench, OnSide(0, -5.9f, 1.7f, 0f), 0f);
            const float forge = -3.2f, blackForge = 5.5f;
            Add(Forge, OnSide(0, forge, 1.6f, 0f), 0f);
            Add(Barrel, OnSide(0, 3f, 1.6f, 0f), 0f, RoleBerries);
            Add(Sign, OnSide(0, 3f, 1.6f, 2.2f), 0f, RoleBukeSign);
            Add(BlackForge, OnSide(0, blackForge, 1.6f, 0f), 0f);

            // One board on the gate wall above each station, under the upper floor.
            Add(Sign, OnSide(0, -5.9f, 1.06f, 3.3f), 0f, $"{RoleStationSign}:0");
            Add(Sign, OnSide(0, forge, 1.06f, 3.3f), 0f, $"{RoleStationSign}:1");
            Add(Sign, OnSide(0, blackForge, 1.06f, 3.3f), 0f, $"{RoleStationSign}:2");
            Add(Sign, OnSide(0, -8.7f, 1.06f, 3.3f), 0f, $"{RoleStationSign}:3"); // the table is 2.7 m tall

            for (int station = 0; station < Stations; station++)
            {
                AddLocker(station);
            }

            AddBreakroom();
            AddUpperFloor();
        }

        /// <summary>
        /// A player's locker: a wardrobe, where their gear, food and spoils go, and beside it an
        /// obliterator, for what they don't want. Even stations stand along the left wall and odd
        /// ones along the right, front to back, so a small party's lockers are near the gate.
        /// </summary>
        private void AddLocker(int station)
        {
            float side = station % 2 == 0 ? -1f : 1f;
            float @out = FirstLocker + LockerPitch * (station / 2);
            float facing = side < 0f ? 90f : -90f;
            var inward = new Vector3(-side, 0f, 0f);

            Vector3 wardrobe = OnSide(0, side * ArmoryHalfWidth, @out - 0.95f, 0f);
            Vector3 obliterator = OnSide(0, side * ArmoryHalfWidth, @out + 0.85f, 0f);
            Add(Wardrobe, wardrobe, facing, $"{RoleWardrobe}:{station}", PieceAlign.Back);
            Add(Obliterator, obliterator, facing, $"{RoleObliterator}:{station}", PieceAlign.Back);
            StationFronts.Add(wardrobe + inward * 2f);
        }

        /// <summary>
        /// Comfort, for the Rested the armory gives between waves (<see cref="Breakroom"/>): a lox
        /// rug where players arrive, a wolf rug and a chair at the left end of the table, a throne
        /// at its right end and a bench along its front, banners on the back wall, a maypole and
        /// a jack-o-turnip. All of it keeps to the middle of the room, clear of the lockers and
        /// the paths to them.
        /// </summary>
        private void AddBreakroom()
        {
            Add(LoxRug, OnSide(0, 0f, 3.9f, 0.03f), 0f);
            Add(WolfRug, OnSide(0, -4.6f, 13f, 0.03f), 90f);
            Add(Chair, OnSide(0, -4.4f, 13f, 0f), 90f);          // facing the table
            Add(Throne, OnSide(0, 4.6f, 13f, 0f), -90f);         // facing the table
            Add(Bench, OnSide(0, 0f, 11.2f, 0f), 0f);
            Add(Banner, OnSide(0, -9f, ArmoryBack - 0.1f, UpperFloor - 1.4f), 180f);
            Add(Banner2, OnSide(0, 9f, ArmoryBack - 0.1f, UpperFloor - 1.4f), 180f);
            Add(Maypole, OnSide(0, 4.6f, 15.9f, 0f), 0f);
            Add(JackOTurnip, OnSide(0, -4.4f, 14.3f, 0f), 90f);
        }

        /// <summary>
        /// The upper floor: stone over the whole room, but for the stairwell at the back, with the
        /// portal in the middle facing the stairs (who comes through it steps out towards them)
        /// and a torch in each corner. The stairs are solid stone under their steps.
        /// </summary>
        private void AddUpperFloor()
        {
            float slab = UpperFloor - 0.5f;
            for (float @out = 3f; @out < ArmoryBack - 4f; @out += 4f)
            {
                for (float along = -ArmoryHalfWidth + 2f; along < ArmoryHalfWidth; along += 4f)
                {
                    Add(Floor, OnSide(0, along, @out, slab), 0f);
                }
            }

            // The back 4 m in 2 m slabs, to leave the stairwell open.
            for (float @out = ArmoryBack - 3f; @out < ArmoryBack; @out += 2f)
            {
                for (float along = -ArmoryHalfWidth + 1f; along < ArmoryHalfWidth; along += 2f)
                {
                    if (!InStairwell(along, @out)) Add(Floor2, OnSide(0, along, @out, slab), 0f);
                }
            }

            for (int step = 0; step < StairSteps; step++)
            {
                float along = StairsFrom + 2f * step + 1f;
                Add(Stair, OnSide(0, along, ArmoryBack - 1f, step), 90f); // rising to the right
                for (int below = 0; below < step; below++)
                {
                    Add(Floor2, OnSide(0, along, ArmoryBack - 1f, below + 0.5f), 0f);
                }
            }

            Add(Portal, OnSide(0, 0f, 11f, UpperFloor), 0f, RolePortal);
            foreach (float sign in new[] { -1f, 1f })
            {
                Add(Torch, OnSide(0, sign * 11.3f, 1.8f, UpperFloor + 0.65f), 0f);
                Add(Torch, OnSide(0, sign * 11.3f, 24.2f, UpperFloor + 0.65f), 0f);
            }
        }

        /// <summary>Whether a 2 m slab of the upper floor would be over the stairs, where heads need the room.</summary>
        private static bool InStairwell(float along, float @out) =>
            @out > ArmoryBack - 2f && along > StairsFrom + 2f && along < StairsFrom + 2f * StairSteps;

        /// <summary>
        /// Tall columns on the diagonals (in line with the pens), each with a point on top, low walls
        /// between them, and a brazier in every corner for light.
        /// </summary>
        private void AddCover()
        {
            float columnRadius = Apothem * 0.38f;
            float wallRadius = Apothem * 0.55f;
            for (int i = 0; i < 4; i++)
            {
                float diagonal = 45f + 90f * i;
                Add(Column, Normal(diagonal) * columnRadius + Vector3.up * 4f, diagonal);
                Add(ColumnTip, Normal(diagonal) * columnRadius + Vector3.up * 8f, diagonal, null, PieceAlign.Base);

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
