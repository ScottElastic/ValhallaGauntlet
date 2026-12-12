using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>Wave flyers stay within a cylinder capped by half an ellipsoid above the walls.</summary>
    internal static class FlightBoundary
    {
        // Moder can switch to walking while still over the rim. Leave space for her body
        // and keep the same limit throughout the takeoff, flight and landing animations.
        internal static float Radius(float apothem, bool boss) =>
            Mathf.Max(4f, apothem - (boss ? 7f : 1.5f));

        // Wider than the flight limit, but inside the walls. The host uses this check
        // independently of the physics owner, including on the armory and pen sides.
        internal static bool Escaped(float apothem, float rim, Vector3 p) =>
            p.x * p.x + p.z * p.z > apothem * apothem || p.y > rim + Rise(rim) + 1f;

        private static float Rise(float rim) => Mathf.Max(20f, 32f - rim);

        // Position is relative to the arena floor center. Preserve tangential motion and
        // downward movement so a boss can still land and a drake can circle its target.
        internal static bool Constrain(float apothem, float rim, bool boss, ref Vector3 p, ref Vector3 v)
        {
            float radius = Radius(apothem, boss);
            float rise = Rise(rim);
            Vector3 horizontal = new Vector3(p.x, 0f, p.z);
            float up = Mathf.Max(0f, p.y - rim);
            float scale = Mathf.Sqrt(horizontal.sqrMagnitude / (radius * radius) + up * up / (rise * rise));
            if (scale < 0.95f) return false;

            Vector3 normal = (horizontal / (radius * radius) + Vector3.up * (up / (rise * rise))).normalized;
            float outward = Vector3.Dot(v, normal);
            v -= normal * (Mathf.Max(0f, outward + 2f) * Mathf.InverseLerp(0.95f, 1f, scale));
            if (scale > 1f)
                p = horizontal / scale + Vector3.up * (Mathf.Min(p.y, rim) + up / scale);
            return true;
        }
    }
}
