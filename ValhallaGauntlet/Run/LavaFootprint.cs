using System;
using System.Collections.Generic;

namespace ValhallaGauntlet.Run
{
    // Render geometry only, in metres relative to the arena or trap. Vertices are grouped
    // in upward-facing triangles. Nothing here is used for hit detection or world painting.
    internal static class LavaFootprint
    {
        internal const int PoolSides = 48;
        internal static (float X, float Z) Radial(double angle, float radius) =>
            ((float)Math.Sin(angle) * radius, (float)Math.Cos(angle) * radius);

        internal static List<(float X, float Z)> Disc(float radius)
        {
            var points = new List<(float, float)>(PoolSides * 3);
            for (int i = 0; i < PoolSides; i++)
            {
                points.Add((0, 0));
                points.Add(Radial(2 * Math.PI * i / PoolSides, radius));
                points.Add(Radial(2 * Math.PI * (i + 1) / PoolSides, radius));
            }
            return points;
        }

        // Match ArenaLayout.AddSide, AddPen and AddArmoryGate. Extend through each pen,
        // but only one metre into the 2 m gate, up to the safe room threshold.
        internal static List<(float X, float Z)> Floor(float apothem)
        {
            var points = new List<(float, float)>();
            for (int side = 0; side < 8; side++)
            {
                double angle = side * Math.PI / 4;
                var n = Radial(angle, 1);
                (float X, float Z) At(float across, float depth) =>
                    (n.X * (apothem + depth) + n.Z * across, n.Z * (apothem + depth) - n.X * across);
                float half = apothem * (float)Math.Tan(Math.PI / 8);
                points.Add((0, 0));
                points.Add(At(-half, 0));
                points.Add(At(half, 0));
                if (side != 0 && (side & 1) == 0) continue;
                float width = side == 0 ? 1 : 4;
                float reach = side == 0 ? 1 : 9;
                points.Add(At(-width, 0));
                points.Add(At(-width, reach));
                points.Add(At(width, reach));
                points.Add(At(width, reach));
                points.Add(At(width, 0));
                points.Add(At(-width, 0));
            }
            return points;
        }
    }
}
