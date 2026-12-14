using System;

namespace ValhallaGauntlet.Run
{
    // One grid for both the mesh and movement. One instance lasts for one cursed wave.
    internal sealed class SnowTracks
    {
        public static bool Conflicts(Curse a, Curse b) =>
            (a == Curse.DeepSnow && b is Curse.IceRink or Curse.FloorIsLava) ||
            (b == Curse.DeepSnow && a is Curse.IceRink or Curse.FloorIsLava);

        internal readonly int Width;
        internal readonly float Radius, Step;
        internal readonly bool[] Packed;

        // Metres relative to the arena floor. Packed tracks expose the floor beneath.
        internal const float PackedHeight = -.04f;
        internal static float FreshHeight(float drift) => .38f + .25f * Math.Max(0f, Math.Min(1f, drift));

        public SnowTracks(float radius)
        {
            Radius = radius;
            Width = 1 + 2 * Math.Min(126, (int)Math.Ceiling(radius / .4f));
            Step = 2 * Radius / (Width - 1);
            Packed = new bool[Width * Width];
        }

        public bool Inside(float x, float z) => Math.Abs(x) <= Radius && Math.Abs(z) <= Radius &&
            Math.Abs(x) + Math.Abs(z) <= Radius * 1.414214f;

        private int Cell(float p) => (int)Math.Round((p + Radius) / Step);

        public float Speed(float x, float z) =>
            !Inside(x, z) || Packed[Cell(z) * Width + Cell(x)] ? 1f : .6f;

        public bool Pack(float x, float z, float radius = .75f)
        {
            if (!Inside(x, z)) return false;
            bool changed = false;
            int reach = (int)Math.Ceiling(radius / Step);
            int cx = Cell(x), cz = Cell(z);
            for (int j = Math.Max(0, cz - reach); j <= Math.Min(Width - 1, cz + reach); j++)
            for (int i = Math.Max(0, cx - reach); i <= Math.Min(Width - 1, cx + reach); i++)
            {
                int index = j * Width + i;
                if (Packed[index]) continue;
                float dx = i * Step - Radius - x, dz = j * Step - Radius - z;
                if (dx * dx + dz * dz > radius * radius) continue;
                Packed[index] = changed = true;
            }
            return changed;
        }
    }
}
