using HarmonyLib;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    internal sealed class SnowFloor : MonoBehaviour
    {
        private static SnowTracks snow;
        private static ArenaSite site;
        private static bool slowedPlayer;
        private TemporarySurface surface;
        private float sampleAt;

        private void LateUpdate()
        {
            var current = CurseEffects.LavaSite;
            if (current == null && CurseEffects.Has(Curse.DeepSnow) && RunHost.IsMe &&
                GauntletRun.Instance && GauntletRun.Instance.IsActive)
                current = GauntletRun.Instance.BallistaSite;
            if (!CurseEffects.Has(Curse.DeepSnow) || current == null || !ZNet.instance)
            {
                if (snow != null) Clear();
                return;
            }
            if (site != current || snow == null)
            {
                Clear();
                site = current;
                snow = new SnowTracks(site.Layout.Apothem);
                if (!ZNet.instance.IsDedicated())
                {
                    var root = new GameObject("Gauntlet • When did it snow?");
                    root.transform.SetPositionAndRotation(site.Center, site.Facing);
                    surface = root.AddComponent<TemporarySurface>();
                    surface.Build(snow);
                }
                sampleAt = 0;
            }

            if (Time.time < sampleAt) return;
            sampleAt = Time.time + .1f;
            bool changed = false;
            // Keep dangerous ground legible, including traps received after the curse.
            foreach (var trap in TrapEffects.ActiveTraps)
            {
                Vector3 p = site.ToLocal(trap.Position);
                float radius = trap.Kind switch
                {
                    TrapKind.Lava => TrapPlan.LavaRadius,
                    TrapKind.Spikes => TrapPlan.StripLength / 2,
                    TrapKind.FireVent => TrapPlan.VentRadius,
                    _ => .6f
                };
                changed |= snow.Pack(p.x, p.z, radius + .45f);
            }
            foreach (var c in Character.GetAllCharacters())
            {
                if (!c || c.IsDead() || !c.IsOnGround() || c.IsFlying()) continue;
                Vector3 p = site.ToLocal(c.transform.position);
                if (Mathf.Abs(p.y) <= .55f) changed |= snow.Pack(p.x, p.z);
            }
            if (changed && surface) surface.Press(snow);
        }

        private void Clear()
        {
            if (surface) Destroy(surface.gameObject);
            surface = null;
            snow = null;
            site = null;
            slowedPlayer = false;
        }

        private void OnDisable() => Clear();

        // Probe just past the footprint. Sampling underfoot would give a trailblazer
        // full speed as soon as their own feet packed the snow.
        private static void Slow(Character c, ref float factor)
        {
            if (snow == null || c.IsFlying() || !c.IsOnGround()) return;
            Vector3 p = site.ToLocal(c.transform.position);
            if (Mathf.Abs(p.y) > .55f || !snow.Inside(p.x, p.z)) return;
            var direction = Quaternion.Inverse(site.Facing) * c.m_moveDir;
            direction.y = 0;
            p += direction.normalized * 1.1f;
            float speed = snow.Speed(p.x, p.z);
            factor *= speed;
            if (!slowedPlayer && speed < 1 && c == Player.m_localPlayer && c.m_moveDir.sqrMagnitude > .01f)
            {
                slowedPlayer = true;
                Jotunn.Logger.LogInfo($"Fresh snow movement verified for the local player ({speed:P0} speed).");
            }
        }

        [HarmonyPatch(typeof(Character), "GetAttackSpeedFactorMovement")]
        private static class CreatureStep
        {
            private static void Postfix(Character __instance, ref float __result) => Slow(__instance, ref __result);
        }

        [HarmonyPatch(typeof(Humanoid), "GetAttackSpeedFactorMovement")]
        private static class FighterStep
        {
            private static void Postfix(Humanoid __instance, ref float __result) => Slow(__instance, ref __result);
        }
    }
}
