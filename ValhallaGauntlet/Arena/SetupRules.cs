using System;

namespace ValhallaGauntlet.Arena
{
    // Independent of the Unity panel so a stale preview or button is never the authority.
    internal static class SetupRules
    {
        public const string NeedsEntrance = "Place the entrance first. We recommend world spawn. The walls have no outside gate.";

        public static string BuildProblem(bool runActive, bool requireEntrance, int entrances)
        {
            if (runActive) return "Wait until the run ends before changing the arena.";
            if (requireEntrance && entrances == 0) return NeedsEntrance;
            return null;
        }

        public static bool CanExit(bool inside, bool runActive, bool linked, bool busy) =>
            inside && !runActive && !linked && !busy;

        // Both preview and confirmation use the same effective size for odd settings.
        public static int WallSegments(int configured) => Math.Max(6, configured + (configured & 1));

        public static bool SameSite(float moved, float turned, bool sameLayout) =>
            sameLayout && moved <= 0.25f && Math.Abs(turned) <= 1f;

        // Squared horizontal distance to a preview edge, including the two corners.
        public static bool WithinEdge(float x, float z, float ax, float az, float bx, float bz, float clearance)
        {
            float dx = bx - ax, dz = bz - az;
            float length = dx * dx + dz * dz;
            float t = length > 0f ? ((x - ax) * dx + (z - az) * dz) / length : 0f;
            t = Math.Max(0f, Math.Min(1f, t));
            float rx = x - (ax + dx * t), rz = z - (az + dz * t);
            return rx * rx + rz * rz <= clearance * clearance;
        }

        public static string WelcomeKey(long world) => "ValhallaGauntlet.Seen." + world.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
