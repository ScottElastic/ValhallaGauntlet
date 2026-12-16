using System;
using System.Collections.Generic;

namespace ValhallaGauntlet.Arena
{
    /// <summary>A place and heading the arena could go, relative to where the search began.</summary>
    internal readonly struct SiteCandidate
    {
        public readonly float X, Z, Distance, Yaw;

        public SiteCandidate(float x, float z, float yaw)
        {
            X = x;
            Z = z;
            Yaw = yaw;
            Distance = (float)Math.Sqrt(x * x + z * z);
        }
    }

    /// <summary>
    /// The order "Find a spot near me" tries places in, and how it picks between those that pass:
    /// nearest first, in rings, each place in the host's own heading first and then turning
    /// further away from it; flatter ground wins over a shorter walk. Pure, no Unity.
    /// </summary>
    internal static class SiteSearch
    {
        /// <summary>
        /// How far from the host the search looks. The ground has to be loaded under the whole
        /// arena, and the game keeps about two zones (128 m) loaded round the player; the arena
        /// reaches about 58 m from its middle.
        /// </summary>
        public const float MaxDistance = 64f;

        /// <summary>Between one ring of places and the next, and between places on a ring.</summary>
        public const float Step = 16f;

        /// <summary>Ground this even inside the walls is good enough to stop looking.</summary>
        public const float GoodEnough = 2f;

        /// <summary>How many metres of walking one metre less unevenness is worth.</summary>
        public const float MetresPerMetreOfSlope = 12f;

        /// <summary>The headings to try for a place: the host's own first, then 45 degrees either way, and so on round.</summary>
        public static IEnumerable<float> Yaws(float preferred)
        {
            yield return Normalize(preferred);
            for (int turn = 1; turn <= 4; turn++)
            {
                yield return Normalize(preferred + 45f * turn);
                if (turn < 4) yield return Normalize(preferred - 45f * turn);
            }
        }

        /// <summary>Where to look, nearest first: the host's own spot, then rings <see cref="Step"/> apart.</summary>
        public static IEnumerable<(float X, float Z)> Places(float maxDistance = MaxDistance, float step = Step)
        {
            yield return (0f, 0f);
            if (step <= 0f) yield break;
            for (float radius = step; radius <= maxDistance + 0.01f; radius += step)
            {
                int count = Math.Max(6, (int)Math.Round(2.0 * Math.PI * radius / step));
                for (int i = 0; i < count; i++)
                {
                    double angle = 2.0 * Math.PI * i / count;
                    yield return ((float)(radius * Math.Sin(angle)), (float)(radius * Math.Cos(angle)));
                }
            }
        }

        /// <summary>Every place and heading, in the order to try them.</summary>
        public static IEnumerable<SiteCandidate> Candidates(float preferredYaw, float maxDistance = MaxDistance, float step = Step)
        {
            foreach ((float x, float z) in Places(maxDistance, step))
            {
                foreach (float yaw in Yaws(preferredYaw)) yield return new SiteCandidate(x, z, yaw);
            }
        }

        /// <summary>Lower is better: unevenness inside the walls, and the walk there.</summary>
        public static float Cost(float unevenness, float distance) => Math.Max(0f, unevenness) * MetresPerMetreOfSlope + Math.Max(0f, distance);

        /// <summary>Compass words for a direction from the host ("north-east"), with +z as north as on the map.</summary>
        public static string Compass(float x, float z)
        {
            if (x * x + z * z < 1f) return "here";
            double degrees = Math.Atan2(x, z) * 180.0 / Math.PI;
            if (degrees < 0) degrees += 360.0;
            string[] names = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
            return names[(int)Math.Round(degrees / 45.0) % 8];
        }

        private static float Normalize(float yaw)
        {
            yaw %= 360f;
            return yaw < 0f ? yaw + 360f : yaw;
        }
    }
}
