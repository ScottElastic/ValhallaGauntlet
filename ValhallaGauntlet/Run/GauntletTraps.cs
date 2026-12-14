using System.Collections.Generic;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>A trap as every game has it: where it is in the world, how big, how hard it hits, and this game's model of it.</summary>
    internal sealed class LiveTrap
    {
        public TrapKind Kind;
        public int Slot;

        /// <summary>On the arena floor.</summary>
        public Vector3 Position;

        /// <summary>World degrees: the spot's direction out from the middle of the arena.</summary>
        public float Yaw;

        /// <summary>A sweeping log's reach, a lava pool's radius; nothing for the others.</summary>
        public float Size;

        public float Damage;

        // This game's model (TrapModels).
        public GameObject Model;
        public LavaSurface Lava;
        public Transform Beam;
        public GameObject Fire;
        public Vector3 FireScale = Vector3.one;
        public VentState? ShownVent;
#if DEBUG
        public int Hits;
#endif
    }

    /// <summary>
    /// Traps over the network. The host rolls each wave's traps (<see cref="TrapPlan"/>) and tells
    /// every game where they are, how hard they hit, and whether they're armed: the wave's traps
    /// show, harmless, through the break before it, and are armed when it starts. It says it
    /// again every second, so a game that missed it, or joined late, catches up. Every game draws
    /// them and makes them hurt the characters it simulates (<see cref="TrapEffects"/>); a game
    /// that hears nothing for a while takes them away, so they don't outlast a host who left.
    /// </summary>
    internal static class GauntletTraps
    {
        public const string TrapsRpc = "ValhallaGauntlet_Traps";

        /// <summary>A game that hears nothing from the host for this long takes the traps away.</summary>
        public const float StaleSeconds = 8f;

        /// <summary>Most traps a message is read for.</summary>
        private const int MaxTraps = 32;

        /// <summary>The clock every game shares: the host's.</summary>
        public static double Now => ZNet.instance ? ZNet.instance.GetTimeSeconds() : Time.timeAsDouble;

        /// <summary>Where a spot is, relative to the arena's middle and facing, as in <see cref="Arena.ArenaLayout"/>.</summary>
        public static Vector3 LocalPosition(TrapSlot slot, float apothem) =>
            Quaternion.Euler(0f, slot.Angle, 0f) * Vector3.forward * (slot.Distance * apothem);

        // ---- Host

        /// <summary>
        /// Tells every game the traps: <paramref name="plan"/> changes whenever they do;
        /// <paramref name="armed"/> and <paramref name="armedAt"/> (on <see cref="Now"/>) say whether
        /// and since when they hurt. An empty list takes them away.
        /// </summary>
        public static void Send(ArenaSite site, IList<PlacedTrap> traps, int plan, bool armed, double armedAt, int tier, float damageScale)
        {
            if (ZRoutedRpc.instance == null || site == null) return;
            float apothem = site.Layout.Apothem;
            var pkg = new ZPackage();
            pkg.Write(plan);
            pkg.Write(armed);
            pkg.Write(armedAt);
            pkg.Write(traps.Count);
            foreach (PlacedTrap trap in traps)
            {
                TrapSlot slot = TrapPlan.Slot(trap.Slot);
                Quaternion facing = site.Facing * Quaternion.Euler(0f, slot.Angle, 0f);
                pkg.Write((int)trap.Kind);
                pkg.Write(trap.Slot);
                pkg.Write(site.ToWorld(LocalPosition(slot, apothem)));
                pkg.Write(facing.eulerAngles.y);
                pkg.Write(trap.Kind == TrapKind.Sweeper ? TrapPlan.SweeperRadius(trap.Slot, apothem)
                    : trap.Kind == TrapKind.Lava ? TrapPlan.LavaRadius : 0f);
                pkg.Write(TrapPlan.Damage(trap.Kind, tier) * damageScale);
            }

            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, TrapsRpc, pkg);
        }

        // ---- Every game

        public static void RegisterRpc()
        {
            TrapEffects.Reset();
            ZRoutedRpc.instance.Register<ZPackage>(TrapsRpc, (sender, pkg) =>
            {
                if (!RunSnapshot.FromHost(sender)) return;
                int plan = pkg.ReadInt();
                bool armed = pkg.ReadBool();
                double armedAt = pkg.ReadDouble();
                int count = Mathf.Clamp(pkg.ReadInt(), 0, MaxTraps);
                var traps = new List<LiveTrap>();
                for (int i = 0; i < count; i++)
                {
                    var trap = new LiveTrap();
                    trap.Kind = (TrapKind)pkg.ReadInt();
                    trap.Slot = pkg.ReadInt();
                    trap.Position = pkg.ReadVector3();
                    trap.Yaw = pkg.ReadSingle();
                    trap.Size = pkg.ReadSingle();
                    trap.Damage = pkg.ReadSingle();
                    traps.Add(trap);
                }

                TrapEffects.Receive(plan, armed, armedAt, traps);
            });
        }
    }
}
