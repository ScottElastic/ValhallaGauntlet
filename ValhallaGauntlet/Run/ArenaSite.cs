using System.Collections.Generic;
using UnityEngine;
using ValhallaGauntlet.Arena;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// A built arena in the world: its layout, recomputed from the settings stored on its table,
    /// and the pieces a run works with (the gate and the lockers).
    /// </summary>
    internal sealed class ArenaSite
    {
        public readonly ArenaLayout Layout;

        /// <summary>Centre of the arena floor.</summary>
        public readonly Vector3 Center;

        public readonly Quaternion Facing;

        /// <summary>The <see cref="ArenaLayout.Version"/> it was built to (0: before there was one). Layout 5 still works without the outside doors.</summary>
        public readonly int LayoutVersion;

        private ArenaSite(ArenaLayout layout, Vector3 center, float yaw, int layoutVersion)
        {
            Layout = layout;
            Center = center;
            Facing = Quaternion.Euler(0f, yaw, 0f);
            LayoutVersion = layoutVersion;
        }

        /// <summary>Has all pieces required to play.</summary>
        public bool Playable => LayoutVersion >= ArenaLayout.MinimumPlayableVersion;

        /// <summary>The arena whose table is within <see cref="ArenaBuilder.SearchRadius"/> of a point, or null.</summary>
        public static ArenaSite Find(Vector3 near) => FromTable(ArenaBuilder.FindTable(near, out _));

        /// <summary>The arena an arena table belongs to, from the settings stored on it, or null.</summary>
        public static ArenaSite FromTable(ZNetView table)
        {
            if (!table || !table.IsValid()) return null;

            ZDO zdo = table.GetZDO();
            if (zdo.GetInt(ArenaPieces.SegmentsKey) == 0) return null; // still being built
            var layout = new ArenaLayout(zdo.GetInt(ArenaPieces.SegmentsKey), zdo.GetInt(ArenaPieces.RowsKey),
                zdo.GetInt(ArenaPieces.StationsKey), zdo.GetInt(ArenaPieces.LayoutKey));
            return new ArenaSite(layout, zdo.GetVec3(ArenaPieces.CenterKey, table.transform.position),
                zdo.GetFloat(ArenaPieces.YawKey), zdo.GetInt(ArenaPieces.LayoutKey));
        }

        public Vector3 ToWorld(Vector3 local) => Center + Facing * local;

        public Vector3 ToLocal(Vector3 world) => Quaternion.Inverse(Facing) * (world - Center);

        /// <summary>A direction relative to the arena, in the world.</summary>
        public Quaternion Rotation(Vector3 localDirection) =>
            Quaternion.LookRotation(Facing * localDirection, Vector3.up);

        /// <summary>Inside the arena's walls (the octagon, armory or a pen), give or take <paramref name="margin"/> metres.</summary>
        public bool Contains(Vector3 world, float margin = 0f)
        {
            Vector3 local = ToLocal(world);
            if (Layout.Covers(local)) return true;
            if (margin <= 0f) return false;

            // Covers is a union of convex shapes; scaling the point back towards the centre is a
            // cheap, slightly generous stand-in for growing them by the margin.
            float distance = new Vector2(local.x, local.z).magnitude;
            if (distance <= margin) return true;
            return Layout.Covers(local * ((distance - margin) / distance));
        }

        public bool InArmory(Vector3 world) => Layout.InArmory(ToLocal(world));

        /// <summary>
        /// The spot <paramref name="gap"/> metres short of the arena's wall, going from
        /// <paramref name="from"/> along <paramref name="dir"/>, at the same height. Where it's
        /// already that close (or outside), where it is.
        /// </summary>
        public Vector3 WallPoint(Vector3 from, Vector3 dir, float gap)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return from;
            dir.Normalize();
            float distance = Layout.DistanceToWall(ToLocal(from), Quaternion.Inverse(Facing) * dir) - gap;
            return distance > 0f ? from + dir * distance : from;
        }

        /// <summary>How far a run looks for its pieces and items.</summary>
        public float Radius => Layout.Footprint + 5f;

        /// <summary>Loaded arena pieces, by role.</summary>
        public Dictionary<string, ZNetView> FindRoles()
        {
            var roles = new Dictionary<string, ZNetView>();
            foreach (ZNetView nview in ArenaBuilder.Within(Center, Radius))
            {
                if (!ArenaPieces.IsArena(nview)) continue;
                string role = nview.GetZDO().GetString(ArenaPieces.RoleKey);
                if (!string.IsNullOrEmpty(role)) roles[role] = nview;
            }

            return roles;
        }

        public ZNetView FindPortal() => Find(ArenaLayout.RolePortal);

        public ZNetView FindTable() => Find(ArenaLayout.RoleTable);

        /// <summary>A station's wardrobe (or the chest that stands in for one), if it's loaded.</summary>
        public Container FindWardrobe(Dictionary<string, ZNetView> roles, int station) =>
            roles.TryGetValue($"{ArenaLayout.RoleWardrobe}:{station}", out ZNetView v) && v ? v.GetComponentInChildren<Container>() : null;

        /// <summary>A station's obliterator, if it's loaded.</summary>
        public ZNetView FindObliterator(Dictionary<string, ZNetView> roles, int station) =>
            roles.TryGetValue($"{ArenaLayout.RoleObliterator}:{station}", out ZNetView v) && v ? v : null;

        // Keep the outside doors separate from the wave gate. Cache only this site's two
        // tagged leaves. If a zone unloads, bind to the replacement views when it returns.
        private Door outsideLeft, outsideRight;

        public void SetOutsideDoors(bool locked)
        {
            if (LayoutVersion < ArenaLayout.OutsideDoorVersion) return;
            if (!Valid(outsideLeft) || !Valid(outsideRight))
            {
                Vector3 at = ToWorld(ArenaLayout.OutsideDoor(Layout.Segments));
                foreach (ZNetView view in ArenaBuilder.Within(at, 3f))
                {
                    string role = ArenaPieces.RoleOf(view);
                    if (role == ArenaLayout.RoleOutsideLeft) outsideLeft = view.GetComponent<Door>();
                    if (role == ArenaLayout.RoleOutsideRight) outsideRight = view.GetComponent<Door>();
                }
            }

            ArenaGate.Set(outsideLeft, open: false, locked: locked);
            ArenaGate.Set(outsideRight, open: false, locked: locked);
        }

        private static bool Valid(Door leaf) => leaf && leaf.m_nview && leaf.m_nview.IsValid();

        /// <summary>The inner gate alone opens during a break.</summary>
        public void SetInnerGate(bool open, bool locked)
        {
            Vector3 gate = ToWorld(Layout.GateFront);
            foreach (ZNetView nview in ArenaBuilder.Within(gate, 6f))
            {
                if (!ArenaPieces.IsArena(nview)) continue;
                Door door = nview.GetComponent<Door>();
                if (door && !ArenaGate.IsOutside(door)) ArenaGate.Set(door, open, locked);
            }
        }

        private ZNetView Find(string role)
        {
            FindRoles().TryGetValue(role, out ZNetView nview);
            return nview;
        }
    }
}
