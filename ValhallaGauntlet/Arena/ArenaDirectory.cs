using System.Collections.Generic;
using UnityEngine;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The arenas and entrance portals this game knows of anywhere in the world, from their
    /// network objects: on the host that's every one; another game knows those near it and those
    /// the server has sent. For the gauntlet panel's status lines and map pins. Looking through
    /// every object takes a while, so the answer is kept for a few seconds.
    /// </summary>
    internal static class ArenaDirectory
    {
        private const float KeepSeconds = 5f;

        internal readonly struct KnownArena
        {
            public readonly Vector3 Center;
            public readonly bool Outdated;

            public readonly Vector3? OutsideDoor;

            public KnownArena(ZDO table)
            {
                Center = table.GetVec3(ArenaPieces.CenterKey, table.GetPosition());
                int version = table.GetInt(ArenaPieces.LayoutKey);
                Outdated = version < ArenaLayout.MinimumPlayableVersion;
                OutsideDoor = null;
                if (version >= ArenaLayout.OutsideDoorVersion)
                    OutsideDoor = Center + Quaternion.Euler(0f, table.GetFloat(ArenaPieces.YawKey), 0f) *
                        ArenaLayout.OutsideDoor(table.GetInt(ArenaPieces.SegmentsKey));
            }
        }

        private static readonly List<KnownArena> arenas = new List<KnownArena>();
        private static readonly List<Vector3> portals = new List<Vector3>();
        private static float lookedAt = float.NegativeInfinity;
        private static ZDOMan lookedIn;

        /// <summary>Every arena this game knows of: the centre of its floor, and whether it wants a rebuild.</summary>
        public static IReadOnlyList<KnownArena> Arenas
        {
            get
            {
                Refresh();
                return arenas;
            }
        }

        /// <summary>Where the gauntlet's entrance portal stands, as far as this game knows.</summary>
        public static IReadOnlyList<Vector3> EntrancePortals
        {
            get
            {
                Refresh();
                return portals;
            }
        }

        /// <summary>The known arena nearest a point, if any.</summary>
        public static bool Nearest(Vector3 from, out KnownArena nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            foreach (KnownArena arena in Arenas)
            {
                float d = Utils.DistanceXZ(arena.Center, from);
                if (d >= best) continue;
                best = d;
                nearest = arena;
            }

            return best < float.MaxValue;
        }

        /// <summary>Look again next time: something was just built, rebuilt or put up.</summary>
        public static void Forget() => lookedAt = float.NegativeInfinity;

        private static void Refresh()
        {
            ZDOMan zdos = ZDOMan.instance;
            if (zdos == null)
            {
                arenas.Clear();
                portals.Clear();
                lookedIn = null;
                return;
            }

            if (zdos == lookedIn && Time.unscaledTime - lookedAt < KeepSeconds) return;
            lookedIn = zdos;
            lookedAt = Time.unscaledTime;
            arenas.Clear();
            portals.Clear();

            foreach (ZDO zdo in All(ArenaLayout.Table))
            {
                if (zdo.GetInt(ArenaPieces.ArenaKey) != 1 || zdo.GetString(ArenaPieces.RoleKey) != ArenaLayout.RoleTable) continue;
                arenas.Add(new KnownArena(zdo));
            }

            foreach (ZDO zdo in All(ArenaLayout.Portal))
            {
                if (zdo.GetInt(ArenaPieces.OuterPortalKey) == 1) portals.Add(zdo.GetPosition());
            }
        }

        private static HashSet<ZDO> All(string prefab)
        {
            var found = new List<ZDO>();
            int index = 0;
            while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(prefab, found, ref index))
            {
            }

            var valid = new HashSet<ZDO>();
            foreach (ZDO zdo in found)
            {
                if (zdo != null && zdo.IsValid()) valid.Add(zdo);
            }

            return valid;
        }
    }
}
