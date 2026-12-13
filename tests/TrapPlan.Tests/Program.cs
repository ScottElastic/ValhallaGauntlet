using ValhallaGauntlet.Run;

int assertions = 0;
void Check(bool value, string scenario)
{
    if (!value) throw new Exception(scenario);
    assertions++;
}

var rng = new Random(11);
var settings = new TrapSettings { Enabled = true, FirstWave = 2, SpikeStrips = 2, MaxTraps = 4, MoreEvery = 3 };
bool Fits(PlacedTrap t) => TrapPlan.Slot(t.Slot).Allows(t.Kind);
bool NoSharedSpots(List<PlacedTrap> traps) => traps.Select(t => t.Slot).Distinct().Count() == traps.Count;

// ---- How many

Check(TrapPlan.SpikeCount(1, settings) == 0 && TrapPlan.RolledCount(1, settings) == 0, "No traps before the first trap wave");
Check(TrapPlan.SpikeCount(2, settings) == 2 && TrapPlan.RolledCount(2, settings) == 1, "The first trap wave has its spikes and one more");
Check(TrapPlan.RolledCount(4, settings) == 1 && TrapPlan.RolledCount(5, settings) == 2, "One more every three waves");
Check(TrapPlan.RolledCount(8, settings) == 3 && TrapPlan.RolledCount(11, settings) == 4, "Still climbing");
Check(TrapPlan.RolledCount(40, settings) == 4, "Never more than MaxTraps");
Check(TrapPlan.SpikeCount(40, settings) == 2, "Spike strips stay the same");
Check(TrapPlan.SpikeCount(5, settings with { SpikeStrips = 9 }) == TrapPlan.MaxSpikeStrips, "Spike strips are capped at their spots");
Check(TrapPlan.RolledCount(5, settings with { MoreEvery = 0 }) == 4, "A zero step doesn't divide by zero");
Check(TrapPlan.RolledCount(5, settings with { MaxTraps = 0 }) == 0, "MaxTraps 0 leaves only the spikes");
Check(TrapPlan.SpikeCount(5, settings with { Enabled = false }) == 0 && TrapPlan.RolledCount(5, settings with { Enabled = false }) == 0, "Turned off: none");

// ---- The roll

for (int wave = 1; wave <= 30; wave++)
{
    for (int i = 0; i < 20; i++)
    {
        List<PlacedTrap> traps = TrapPlan.Roll(wave, settings, null, false, rng);
        int spikes = traps.Count(t => t.Kind == TrapKind.Spikes);
        Check(spikes == TrapPlan.SpikeCount(wave, settings), $"Wave {wave} has its spike strips");
        Check(traps.Count - spikes == TrapPlan.RolledCount(wave, settings), $"Wave {wave} has its rolled traps");
        Check(traps.All(Fits), $"Wave {wave}'s traps are in spots that take them");
        Check(NoSharedSpots(traps), $"Wave {wave}'s traps don't share a spot");
    }
}

List<PlacedTrap> two = TrapPlan.Roll(2, settings, null, false, rng);
Check(two.Where(t => t.Kind == TrapKind.Spikes).Select(t => t.Slot).OrderBy(s => s).SequenceEqual(new[] { 0, 1 }), "Two spike strips go in front of opposite pens");
Check(TrapPlan.Slot(0).Angle + 180f == TrapPlan.Slot(1).Angle, "The first two spike spots face each other");

var kinds = new HashSet<TrapKind>();
for (int i = 0; i < 200; i++) foreach (PlacedTrap t in TrapPlan.Roll(11, settings, null, false, rng)) kinds.Add(t.Kind);
Check(kinds.SetEquals(TrapPlan.All), "Every kind of trap comes up");

var noLava = new HashSet<TrapKind>();
for (int i = 0; i < 200; i++) foreach (PlacedTrap t in TrapPlan.Roll(11, settings with { NoLava = true }, null, false, rng)) noLava.Add(t.Kind);
Check(!noLava.Contains(TrapKind.Lava) && noLava.Contains(TrapKind.FireVent) && noLava.Contains(TrapKind.Sweeper), "LavaPools off: the dice never pick lava");
List<PlacedTrap> askedLava = TrapPlan.Roll(11, settings with { NoLava = true }, new[] { TrapKind.Lava }, false, rng);
Check(askedLava.Count(t => t.Kind == TrapKind.Lava) == 1, "LavaPools off: arena trap lava still puts one in");
for (int i = 0; i < 50; i++)
{
    List<PlacedTrap> many = TrapPlan.Roll(30, settings with { MaxTraps = 8, MoreEvery = 1 }, null, false, rng);
    Check(many.Count - TrapPlan.SpikeCount(30, settings) == 8 && many.All(Fits) && NoSharedSpots(many), "Eight rolled traps always find spots");
}

Check(TrapPlan.Roll(10, settings, null, off: true, rng).Count == 0, "arena trap none keeps them all off");
List<PlacedTrap> forcedOnly = TrapPlan.Roll(10, settings, new[] { TrapKind.Sweeper }, off: true, rng);
Check(forcedOnly.Count == 1 && forcedOnly[0].Kind == TrapKind.Sweeper && Fits(forcedOnly[0]), "none, then a trap, gives only that trap");
List<PlacedTrap> early = TrapPlan.Roll(1, settings, new[] { TrapKind.FireVent, TrapKind.Spikes }, false, rng);
Check(early.Count == 2 && early.All(Fits) && NoSharedSpots(early), "Asked-for traps come before the first trap wave");
Check(TrapPlan.Roll(1, settings with { Enabled = false }, new[] { TrapKind.Sweeper }, false, rng).Count == 1, "Asked-for traps come even with the dice off");

var full = new List<PlacedTrap>();
while (TrapPlan.TryAdd(full, TrapKind.Sweeper, rng)) { }
Check(full.Count == TrapPlan.Slots.Count(s => s.Allows(TrapKind.Sweeper)), "Sweeping logs fill every spot that takes one");
Check(!TrapPlan.TryAdd(full, TrapKind.Sweeper, rng), "Then there's no room");
Check(NoSharedSpots(full), "Filling up never doubles a spot");
var allSpikes = new List<PlacedTrap>();
while (TrapPlan.TryAdd(allSpikes, TrapKind.Spikes, rng)) { }
Check(allSpikes.Count == TrapPlan.MaxSpikeStrips, "Four spike spots");

// ---- The spots don't run into each other or the arena (the numbers below are ArenaLayout's)

const float Margin = 0.3f;
float tan22 = MathF.Tan(22.5f * MathF.PI / 180f);
(float X, float Z) At(float angle, float distance)
{
    float rad = angle * MathF.PI / 180f;
    return (MathF.Sin(rad) * distance, MathF.Cos(rad) * distance);
}
float Distance((float X, float Z) a, (float X, float Z) b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
float Reach(TrapSlot slot, float apothem) => slot.Kinds.Max(k => TrapPlan.Reach(k, slot.Id, apothem));

for (int segments = 4; segments <= 12; segments += 2)
{
    float apothem = 4f * segments / (2f * tan22);
    float cornerRadius = apothem / MathF.Cos(22.5f * MathF.PI / 180f);

    foreach (TrapSlot a in TrapPlan.Slots)
    {
        var at = At(a.Angle, a.Distance * apothem);
        float reach = Reach(a, apothem);

        // Other spots.
        foreach (TrapSlot b in TrapPlan.Slots.Where(b => b.Id > a.Id))
        {
            float gap = Distance(at, At(b.Angle, b.Distance * apothem)) - reach - Reach(b, apothem);
            Check(gap >= Margin, $"{segments} segments: spots {a.Id} and {b.Id} are clear of each other ({gap:0.00} m)");
        }

        // The outer walls (their inner face is at the apothem, and the octagon is narrowest there).
        Check(a.Distance * apothem + reach <= apothem - Margin, $"{segments} segments: spot {a.Id} is inside the walls");

        // The four columns on the diagonals (2 x 2 m).
        for (int i = 0; i < 4; i++)
        {
            float gap = Distance(at, At(45f + 90f * i, apothem * 0.38f)) - reach - 1.42f;
            Check(gap >= Margin, $"{segments} segments: spot {a.Id} is clear of column {i} ({gap:0.00} m)");
        }

        // The four low walls on the sides: 8 m long, 1 m thick.
        for (int i = 0; i < 4; i++)
        {
            float rad = 90f * i * MathF.PI / 180f;
            float along = at.X * MathF.Cos(rad) - at.Z * MathF.Sin(rad);
            float outward = at.X * MathF.Sin(rad) + at.Z * MathF.Cos(rad);
            float alongGap = MathF.Max(0f, MathF.Abs(along) - 4f);
            float outGap = MathF.Max(0f, MathF.Abs(outward - apothem * 0.55f) - 0.5f);
            float gap = MathF.Sqrt(alongGap * alongGap + outGap * outGap) - reach;
            Check(gap >= Margin, $"{segments} segments: spot {a.Id} is clear of low wall {i} ({gap:0.00} m)");
        }

        // The braziers in the corners.
        for (int i = 0; i < 8; i++)
        {
            float gap = Distance(at, At(45f * i + 22.5f, cornerRadius - 1.5f)) - reach - 0.5f;
            Check(gap >= Margin, $"{segments} segments: spot {a.Id} is clear of brazier {i} ({gap:0.00} m)");
        }

        // The way out of the armory: 8 m either side of the gate, from the low wall to the gate.
        var gate = At(0f, apothem - 3f);
        Check(a.Distance < 0.5f || Distance(at, gate) - reach >= 4f, $"{segments} segments: spot {a.Id} keeps clear of the gate");
    }
}

// ---- The clocks

Check(TrapPlan.Vent(4, -1) == VentState.Idle, "Vents are idle before the wave");
for (int slot = 0; slot < TrapPlan.Slots.Length; slot++)
{
    VentState last = VentState.Idle;
    bool flamed = false;
    for (double t = 0; t < 40; t += 0.05)
    {
        VentState now = TrapPlan.Vent(slot, t);
        if (now == VentState.Flame)
        {
            Check(last != VentState.Idle, $"Vent {slot}: a warning always comes before the flame (at {t:0.00} s)");
            flamed = true;
        }

        last = now;
    }

    Check(flamed, $"Vent {slot} flares within 40 s");
}

int flames = 0;
for (double t = 0; t < TrapPlan.VentCycle * 10; t += 0.01) if (TrapPlan.Vent(5, 100 + t) == VentState.Flame) flames++;
Check(Math.Abs(flames * 0.01 - TrapPlan.VentFlame * 10) < 0.1, "A vent flames for VentFlame seconds a cycle");
Check(TrapPlan.VentPhase(5) != TrapPlan.VentPhase(6), "Vents don't all go at once");

Check(TrapPlan.SweeperAngle(4, -5) == TrapPlan.SweeperAngle(4, 0), "A log stands still before the wave");
float a1 = TrapPlan.SweeperAngle(4, 1), a0 = TrapPlan.SweeperAngle(4, 0);
Check(MathF.Abs(((a1 - a0 + 540f) % 360f) - 180f - TrapPlan.SweeperSpeed * TrapPlan.SweeperDirection(4)) < 0.01f, "A log turns SweeperSpeed a second");
Check(TrapPlan.SweeperDirection(9) == -TrapPlan.SweeperDirection(10), "Neighbouring logs turn opposite ways");
Check(TrapPlan.SweeperAngle(9, 1e6) >= 0f && TrapPlan.SweeperAngle(9, 1e6) < 360f, "Angles stay within a turn");

// ---- Damage and words

foreach (TrapKind kind in TrapPlan.All)
{
    Check(TrapPlan.Damage(kind, 0) > 0f, $"{kind} hurts in the Meadows");
    Check(TrapPlan.Damage(kind, 5) > TrapPlan.Damage(kind, 1), $"{kind} hurts more in later biomes");
    Check(TrapPlan.Damage(kind, -3) == TrapPlan.Damage(kind, 0), $"{kind}: a bad tier counts as the Meadows");
    Check(TrapPlan.Blurb(kind).Length > 0 && TrapPlan.Name(kind).Length > 0, $"{kind} has words");
}

Check(TrapPlan.TryParse("Spikes", out TrapKind k1) && k1 == TrapKind.Spikes, "spikes parses");
Check(TrapPlan.TryParse("fire vent", out TrapKind k2) && k2 == TrapKind.FireVent, "fire vent parses");
Check(TrapPlan.TryParse("LOG", out TrapKind k3) && k3 == TrapKind.Sweeper, "log parses");
Check(TrapPlan.TryParse("sweeping-log", out TrapKind k4) && k4 == TrapKind.Sweeper, "sweeping-log parses");
Check(TrapPlan.TryParse("Lava", out TrapKind k5) && k5 == TrapKind.Lava && TrapPlan.TryParse("lava pool", out TrapKind k6) && k6 == TrapKind.Lava, "lava parses");
Check(!TrapPlan.TryParse("pit", out _) && !TrapPlan.TryParse("", out _) && !TrapPlan.TryParse(null, out _), "Unknown names don't parse");
Check(TrapPlan.Describe(new[] { new PlacedTrap(TrapKind.Lava, 0), new PlacedTrap(TrapKind.Lava, 5) }) == "2 lava pools", "Lava pools count in words");

var described = new List<PlacedTrap> { new(TrapKind.Sweeper, 4), new(TrapKind.Spikes, 0), new(TrapKind.Spikes, 1), new(TrapKind.FireVent, 5) };
Check(TrapPlan.Describe(described) == "2 spike strips, a fire vent and a sweeping log", "Describe counts in words, in trap order");
Check(TrapPlan.Describe(new[] { new PlacedTrap(TrapKind.FireVent, 5) }) == "a fire vent", "One trap");
Check(TrapPlan.Describe(new List<PlacedTrap>()) == "no traps", "No traps");
Check(TrapPlan.Announcement(3, new List<PlacedTrap>()) == "", "No traps, no announcement");
string said = TrapPlan.Announcement(7, described);
Check(said.StartsWith("TRAPS on wave 7: 2 spike strips, a fire vent and a sweeping log (") && said.Contains("spike strips: stay off them") &&
      said.Contains("sweeping log: jump it"), "The announcement says what's coming and how to handle it");

// The visual meshes have no colliders. Check the exact triangles used by the renderer.
double Cross((float X, float Z) a, (float X, float Z) b, (float X, float Z) p) =>
    (b.Z - a.Z) * (p.X - a.X) - (b.X - a.X) * (p.Z - a.Z);

double Area(List<(float X, float Z)> vertices)
{
    double total = 0;
    for (int i = 0; i < vertices.Count; i += 3)
    {
        double area = Cross(vertices[i], vertices[i + 1], vertices[i + 2]) / 2;
        Check(area > 0, "Lava triangles face upward and have area");
        total += area;
    }
    return total;
}

bool Covered(List<(float X, float Z)> vertices, (float X, float Z) p)
{
    for (int i = 0; i < vertices.Count; i += 3)
    {
        var a = vertices[i]; var b = vertices[i + 1]; var c = vertices[i + 2];
        if (Cross(a, b, p) >= -.0001 && Cross(b, c, p) >= -.0001 && Cross(c, a, p) >= -.0001) return true;
    }
    return false;
}

var pool = LavaFootprint.Disc(TrapPlan.LavaRadius);
Check(Math.Abs(Area(pool) / (Math.PI * TrapPlan.LavaRadius * TrapPlan.LavaRadius) - 1) < .004,
    "Round trap coverage follows the existing damage radius");
for (int angle = 0; angle < 360; angle++)
{
    double rad = angle * Math.PI / 180;
    Check(Covered(pool, LavaFootprint.Radial(rad, TrapPlan.LavaRadius - .01f)), "No gaps inside a pool");
    Check(!Covered(pool, LavaFootprint.Radial(rad, TrapPlan.LavaRadius + .01f)), "No molten edge outside the pool");
}

foreach (float apothem in new[] { 19.31f, 28.97f, 38.63f })
{
    var floor = LavaFootprint.Floor(apothem);
    double expected = 8 * apothem * apothem * Math.Tan(Math.PI / 8) + 4 * 8 * 9 + 2;
    Check(Math.Abs(Area(floor) - expected) < .01, "Octagon with four pens and gate threshold");
    Check(Covered(floor, (0, apothem + .95f)), "Gate remains hot up to threshold");
    for (int x = -12; x <= 12; x++)
        Check(!Covered(floor, (x, apothem + 1.01f)), "No visible lava in the safe armory");
    for (int side = 0; side < 8; side++)
    {
        double rad = side * Math.PI / 4;
        Check(Covered(floor, LavaFootprint.Radial(rad, apothem - .05f)), "Lava reaches each wall");
        Check(Covered(floor, LavaFootprint.Radial(rad, apothem + 8.9f)) == (side % 2 == 1), "Only diagonal pens extend");
        Check(!Covered(floor, LavaFootprint.Radial(rad, apothem + 9.1f)), "Lava stops at the back wall");
    }
}

Console.WriteLine($"PASS: {assertions} trap plan assertions");
