using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Run
{
    /// <summary>A trap in the arena. Their numbers go over the network, so new ones go at the end.</summary>
    internal enum TrapKind
    {
        Spikes,
        FireVent,
        Sweeper,

        /// <summary>A pool of lava (the black forge's) on the arena floor: it burns whatever walks in.</summary>
        Lava,
    }

    /// <summary>What a fire vent is doing.</summary>
    internal enum VentState
    {
        Idle,
        Warning,
        Flame,
    }

    /// <summary>
    /// A spot in the arena a trap can go. Like <see cref="Arena.ArenaLayout"/>, an angle of 0 points
    /// at the armory gate and 90 to its right (seen from the middle); the distance is a share of the
    /// apothem (centre to the middle of a wall), so the spots scale with the arena.
    /// </summary>
    internal readonly struct TrapSlot
    {
        public readonly int Id;
        public readonly float Angle;
        public readonly float Distance;
        public readonly TrapKind[] Kinds;

        public TrapSlot(int id, float angle, float distance, params TrapKind[] kinds)
        {
            Id = id;
            Angle = angle;
            Distance = distance;
            Kinds = kinds;
        }

        public bool Allows(TrapKind kind) => Array.IndexOf(Kinds, kind) >= 0;
    }

    /// <summary>A trap on a wave: what it is, and which <see cref="TrapSlot"/> it's in.</summary>
    internal readonly struct PlacedTrap
    {
        public readonly TrapKind Kind;
        public readonly int Slot;

        public PlacedTrap(TrapKind kind, int slot)
        {
            Kind = kind;
            Slot = slot;
        }
    }

    /// <summary>The host's settings for the traps (<c>13 - Traps</c>).</summary>
    internal struct TrapSettings
    {
        public bool Enabled;
        public int FirstWave;
        public int SpikeStrips;
        public int MaxTraps;
        public int MoreEvery;

        /// <summary>Lava pools are left out of the dice (<c>LavaPools</c> off); <c>arena trap lava</c> still puts one in.</summary>
        public bool NoLava;
    }

    /// <summary>
    /// The arena's traps, which hurt monsters and fighters alike. From <c>FirstWave</c> on, spike
    /// strips lie across the paths from the pens to the middle on every wave. On top of them the
    /// host rolls fire vents, sweeping logs and lava pools for each wave, one more every
    /// <c>MoreEvery</c> waves, up to <c>MaxTraps</c>. A wave's traps show, harmless, through the
    /// break before it, and work from a few seconds after it starts until it ends.
    ///
    /// Everything here is plain numbers, so the tests can use it; <see cref="GauntletTraps"/> sends
    /// the traps and <see cref="TrapEffects"/> shows them and makes them hurt.
    /// </summary>
    internal static class TrapPlan
    {
        // ---- Sizes, in metres

        /// <summary>A spike strip's length, across the path, and depth, along it.</summary>
        public const float StripLength = 6f;
        public const float StripDepth = 1.2f;

        /// <summary>How tall a spike strip's spikes stand: low enough to step on, and to jump.</summary>
        public const float SpikeHeight = 0.5f;

        /// <summary>A fire vent's flames reach this far from its middle.</summary>
        public const float VentRadius = 1.6f;

        /// <summary>A vent's flames reach this high.</summary>
        public const float FlameHeight = 3f;

        /// <summary>A sweeping log turns at this height, and this thick: jump it.</summary>
        public const float BeamHeight = 0.55f;
        public const float BeamThickness = 0.45f;
        public const float BeamTop = BeamHeight + BeamThickness / 2f;

        /// <summary>A lava pool's radius.</summary>
        public const float LavaRadius = 2.2f;

        // ---- Timing, in seconds

        /// <summary>Nothing hurts this soon after a wave starts.</summary>
        public const float GraceSeconds = 3f;

        /// <summary>A fire vent: from one flame to the next, of warning (smoke and sparks), and of flame.</summary>
        public const float VentCycle = 9f;
        public const float VentWarning = 2f;
        public const float VentFlame = 2f;

        /// <summary>A fire vent burns what's in it this often.</summary>
        public const float VentTick = 0.5f;

        /// <summary>Spikes stab what stands on them this often.</summary>
        public const float SpikeTick = 1f;

        /// <summary>A lava pool burns what's in it this often.</summary>
        public const float LavaTick = 0.5f;

        /// <summary>A sweeping log turns this many degrees a second.</summary>
        public const float SweeperSpeed = 45f;

        /// <summary>A sweeping log hits the same thing again no sooner than this (it takes 4 s to come round).</summary>
        public const float SweeperCooldown = 1.5f;

        // ---- The spots

        public const int Centre = 4;

        public static readonly TrapSlot[] Slots =
        {
            // Spike strips across the diagonals, between the pens and the columns: opposite pairs first.
            new TrapSlot(0, 45f, 0.64f, TrapKind.Spikes),
            new TrapSlot(1, 225f, 0.64f, TrapKind.Spikes),
            new TrapSlot(2, 135f, 0.64f, TrapKind.Spikes),
            new TrapSlot(3, 315f, 0.64f, TrapKind.Spikes),

            // The middle.
            new TrapSlot(Centre, 0f, 0f, TrapKind.Sweeper, TrapKind.FireVent, TrapKind.Lava),

            // An inner ring, inside the low walls, on the four sides.
            new TrapSlot(5, 0f, 0.3f, TrapKind.FireVent, TrapKind.Lava),
            new TrapSlot(6, 90f, 0.3f, TrapKind.FireVent, TrapKind.Lava),
            new TrapSlot(7, 180f, 0.3f, TrapKind.FireVent, TrapKind.Lava),
            new TrapSlot(8, 270f, 0.3f, TrapKind.FireVent, TrapKind.Lava),

            // Behind the low walls on three sides; the fourth is the way out of the armory.
            new TrapSlot(9, 90f, 0.77f, TrapKind.Sweeper, TrapKind.FireVent, TrapKind.Lava),
            new TrapSlot(10, 180f, 0.77f, TrapKind.Sweeper, TrapKind.FireVent, TrapKind.Lava),
            new TrapSlot(11, 270f, 0.77f, TrapKind.Sweeper, TrapKind.FireVent, TrapKind.Lava),
        };

        /// <summary>The traps the dice pick from, on top of the spike strips.</summary>
        public static readonly TrapKind[] Rolled = { TrapKind.FireVent, TrapKind.Sweeper, TrapKind.Lava };

        public const int MaxSpikeStrips = 4;

        public static TrapSlot Slot(int id) => id >= 0 && id < Slots.Length ? Slots[id] : Slots[0];

        /// <summary>A sweeping log's reach: longer in the open middle than behind the low walls.</summary>
        public static float SweeperRadius(int slot, float apothem) =>
            slot == Centre ? Clamp(apothem * 0.15f, 2.5f, 5f) : Clamp(apothem * 0.135f, 2.5f, 4f);

        /// <summary>How far from its spot a trap reaches, any way: for keeping traps clear of each other and the arena's pieces.</summary>
        public static float Reach(TrapKind kind, int slot, float apothem) => kind switch
        {
            TrapKind.Spikes => (float)Math.Sqrt(StripLength * StripLength / 4f + StripDepth * StripDepth / 4f),
            TrapKind.FireVent => VentRadius,
            TrapKind.Lava => LavaRadius,
            _ => SweeperRadius(slot, apothem) + BeamThickness / 2f,
        };

        // ---- What a wave gets

        public static int SpikeCount(int wave, TrapSettings s) =>
            s.Enabled && wave >= s.FirstWave ? Clamp(s.SpikeStrips, 0, MaxSpikeStrips) : 0;

        /// <summary>Fire vents, sweeping logs and lava pools on a wave: one from the first trap wave, one more every <c>MoreEvery</c> waves.</summary>
        public static int RolledCount(int wave, TrapSettings s)
        {
            if (!s.Enabled || wave < s.FirstWave) return 0;
            int count = 1 + (wave - s.FirstWave) / Math.Max(1, s.MoreEvery);
            return Clamp(count, 0, Math.Max(0, s.MaxTraps));
        }

        /// <summary>
        /// A wave's traps: its spike strips, then the fire vents, sweeping logs and lava pools the
        /// dice give it, a third each, each in a free spot that takes it, unless <paramref name="off"/>
        /// (<c>arena trap none</c>). Whatever <c>arena trap</c> asked for comes on top, if there's room.
        /// </summary>
        public static List<PlacedTrap> Roll(int wave, TrapSettings s, IEnumerable<TrapKind> forced, bool off, Random rng)
        {
            var traps = new List<PlacedTrap>();
            if (!off)
            {
                int spikes = SpikeCount(wave, s);
                for (int i = 0; i < spikes; i++) TryAdd(traps, TrapKind.Spikes, rng);

                int rolled = RolledCount(wave, s);
                TrapKind[] dice = s.NoLava ? Rolled.Where(k => k != TrapKind.Lava).ToArray() : Rolled;
                for (int i = 0; i < rolled; i++)
                {
                    // The dice's kind if there's a spot for it, or the next that has one.
                    int first = rng.Next(dice.Length);
                    for (int k = 0; k < dice.Length && !TryAdd(traps, dice[(first + k) % dice.Length], rng); k++)
                    {
                    }
                }
            }

            foreach (TrapKind kind in forced ?? Enumerable.Empty<TrapKind>()) TryAdd(traps, kind, rng);
            return traps;
        }

        /// <summary>One more trap in a free spot that takes it: spike strips in order, the rest anywhere. False if there's no room.</summary>
        public static bool TryAdd(List<PlacedTrap> traps, TrapKind kind, Random rng)
        {
            List<TrapSlot> free = Slots.Where(slot => slot.Allows(kind) && traps.All(t => t.Slot != slot.Id)).ToList();
            if (free.Count == 0) return false;
            TrapSlot pick = kind == TrapKind.Spikes ? free[0] : free[rng.Next(free.Count)];
            traps.Add(new PlacedTrap(kind, pick.Id));
            return true;
        }

        /// <summary>
        /// A hit from a trap, before resistances (armor doesn't soften it), in the wave's biome tier (0 the Meadows):
        /// spikes pierce once a second, a vent burns twice a second in its flames, a log hits once
        /// a pass and knocks you down, lava burns twice a second. Bosses take half.
        /// </summary>
        public static float Damage(TrapKind kind, int tier)
        {
            tier = Math.Max(0, tier);
            return kind switch
            {
                TrapKind.Spikes => 6f + 6f * tier,
                TrapKind.FireVent => 5f + 5f * tier,
                TrapKind.Lava => 3f + 3f * tier,
                _ => 12f + 10f * tier,
            };
        }

        // ---- The clocks, from when the wave started (every game reads the same network clock)

        /// <summary>When a vent's cycle starts, so the vents don't all go at once.</summary>
        public static float VentPhase(int slot) => (slot * 2.3f) % VentCycle;

        /// <summary>
        /// What a vent is doing <paramref name="sinceArmed"/> seconds into the wave: idle, a
        /// warning, then flame. A flame whose warning started before the wave did doesn't come, so
        /// there's always a warning first. Negative: the wave hasn't started.
        /// </summary>
        public static VentState Vent(int slot, double sinceArmed)
        {
            if (sinceArmed < 0) return VentState.Idle;
            double t = (sinceArmed + VentPhase(slot)) % VentCycle;
            double warnAt = VentCycle - VentFlame - VentWarning;
            if (t < warnAt) return VentState.Idle;
            double warnedSince = sinceArmed - (t - warnAt);
            if (warnedSince < -1e-6) return VentState.Idle; // a warning that started with the wave counts
            return t >= VentCycle - VentFlame ? VentState.Flame : VentState.Warning;
        }

        /// <summary>Which way a sweeping log turns: neighbours the opposite way.</summary>
        public static float SweeperDirection(int slot) => slot % 2 == 0 ? 1f : -1f;

        /// <summary>A sweeping log's angle in degrees, relative to its spot, <paramref name="sinceArmed"/> seconds into the wave (standing still before it).</summary>
        public static float SweeperAngle(int slot, double sinceArmed)
        {
            double start = slot * 37.0;
            double turned = Math.Max(0.0, sinceArmed) * SweeperSpeed * SweeperDirection(slot);
            return (float)((start + turned) % 360.0 + 360.0) % 360f;
        }

        // ---- Words

        public static readonly TrapKind[] All = (TrapKind[])Enum.GetValues(typeof(TrapKind));

        public static string Name(TrapKind kind) => kind switch
        {
            TrapKind.Spikes => "spike strip",
            TrapKind.FireVent => "fire vent",
            TrapKind.Lava => "lava pool",
            _ => "sweeping log",
        };

        public static string Plural(TrapKind kind) => Name(kind) + "s";

        /// <summary>"a spike strip", "2 fire vents".</summary>
        public static string Count(TrapKind kind, int count) => count == 1 ? $"a {Name(kind)}" : $"{count} {Plural(kind)}";

        /// <summary>How to live with it, as announced.</summary>
        public static string Blurb(TrapKind kind) => kind switch
        {
            TrapKind.Spikes => "stay off them, or lead monsters over them",
            TrapKind.FireVent => "it smokes, then flares",
            TrapKind.Lava => "it burns whatever walks in, so go round it and lead monsters through",
            _ => "jump it or roll through it",
        };

        /// <summary>"2 spike strips, a fire vent and a sweeping log", or "no traps".</summary>
        public static string Describe(IEnumerable<PlacedTrap> traps)
        {
            List<PlacedTrap> list = (traps ?? Enumerable.Empty<PlacedTrap>()).ToList();
            List<string> parts = All
                .Select(kind => (kind, count: list.Count(t => t.Kind == kind)))
                .Where(x => x.count > 0)
                .Select(x => Count(x.kind, x.count))
                .ToList();
            if (parts.Count == 0) return "no traps";
            if (parts.Count == 1) return parts[0];
            return string.Join(", ", parts.Take(parts.Count - 1).ToArray()) + " and " + parts[parts.Count - 1];
        }

        /// <summary>The break's word on the coming wave's traps, with how to handle each, or "" if it has none.</summary>
        public static string Announcement(int wave, IEnumerable<PlacedTrap> traps)
        {
            List<PlacedTrap> list = (traps ?? Enumerable.Empty<PlacedTrap>()).ToList();
            if (list.Count == 0) return "";
            IEnumerable<string> howTo = All
                .Where(kind => list.Any(t => t.Kind == kind))
                .Select(kind => $"{(list.Count(t => t.Kind == kind) == 1 ? Name(kind) : Plural(kind))}: {Blurb(kind)}");
            return $"TRAPS on wave {wave}: {Describe(list)} ({string.Join("; ", howTo.ToArray())}). They hurt monsters too.";
        }

        private static readonly Dictionary<string, TrapKind> names = new Dictionary<string, TrapKind>
        {
            ["spikes"] = TrapKind.Spikes,
            ["spike"] = TrapKind.Spikes,
            ["spikestrip"] = TrapKind.Spikes,
            ["spikestrips"] = TrapKind.Spikes,
            ["strip"] = TrapKind.Spikes,
            ["stakes"] = TrapKind.Spikes,
            ["vent"] = TrapKind.FireVent,
            ["vents"] = TrapKind.FireVent,
            ["firevent"] = TrapKind.FireVent,
            ["fire"] = TrapKind.FireVent,
            ["flame"] = TrapKind.FireVent,
            ["jet"] = TrapKind.FireVent,
            ["log"] = TrapKind.Sweeper,
            ["logs"] = TrapKind.Sweeper,
            ["sweepinglog"] = TrapKind.Sweeper,
            ["sweeper"] = TrapKind.Sweeper,
            ["sweep"] = TrapKind.Sweeper,
            ["swing"] = TrapKind.Sweeper,
            ["beam"] = TrapKind.Sweeper,
            ["lava"] = TrapKind.Lava,
            ["lavapool"] = TrapKind.Lava,
            ["pool"] = TrapKind.Lava,
            ["magma"] = TrapKind.Lava,
        };

        /// <summary>A trap by name as typed: "spikes", "vent", "fire vent", "log", "sweeper", "lava"...</summary>
        public static bool TryParse(string text, out TrapKind kind)
        {
            string typed = new string((text ?? "").Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());
            return names.TryGetValue(typed, out kind);
        }

        /// <summary>The names <c>arena trap</c> takes.</summary>
        public const string Names = "spikes, vent, log, lava";

        private static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;

        private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
