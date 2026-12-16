using System.Collections.Generic;

namespace ValhallaGauntlet.Run
{
    // Only the run host mutates this table. Claims are resolved in arrival order on the game thread.
    internal sealed class BallistaSeats<TGun, TFighter> where TGun : class where TFighter : class
    {
        private readonly Dictionary<TGun, TFighter> seats = new Dictionary<TGun, TFighter>();
        private readonly Dictionary<TFighter, TGun> mounts = new Dictionary<TFighter, TGun>();

        public TFighter Owner(TGun gun) => seats.TryGetValue(gun, out var owner) ? owner : null;
        public TGun Mount(TFighter fighter) => mounts.TryGetValue(fighter, out var gun) ? gun : null;

        public bool TryTake(TGun gun, TFighter fighter)
        {
            if (gun == null || fighter == null || seats.ContainsKey(gun) || mounts.ContainsKey(fighter)) return false;
            seats.Add(gun, fighter);
            mounts.Add(fighter, gun);
            return true;
        }

        public bool Release(TGun gun, TFighter fighter)
        {
            if (gun == null || fighter == null || Owner(gun) != fighter) return false;
            mounts.Remove(fighter);
            return seats.Remove(gun);
        }
    }

    internal static class BallistaAim
    {
        public const float Arc = 70f;
        public const float Tilt = 80f;

        // Inclusive bounds reject NaN and infinity too. Never accept a client position, hit or damage.
        public static bool Valid(float yaw, float pitch) =>
            yaw >= -Arc && yaw <= Arc && pitch >= -Tilt && pitch <= Tilt;

        public static bool Held(float now, float renewed, bool eligible) =>
            eligible && now >= renewed && now - renewed < GalleryLease.Timeout;
    }

    /// <summary>A short, ordered host permission to defer a fallen fighter's respawn.</summary>
    internal sealed class GalleryLease
    {
        internal const float Timeout = 6f;
        private int run;
        private long sequence;
        private bool watching;
        private float heard;

        public bool Accept(int activeRun, int incomingRun, long incomingSequence, bool watch, float now)
        {
            if (activeRun == 0 || incomingRun != activeRun) return false;
            if (run == incomingRun && incomingSequence <= sequence) return false;
            run = incomingRun;
            sequence = incomingSequence;
            watching = watch;
            heard = now;
            return true;
        }

        public bool Allows(int activeRun, float now) =>
            watching && run != 0 && run == activeRun && now >= heard && now - heard < Timeout;

        // Authority comes from the host's roster, never from the client's camera mode.
        internal static bool CanDirect(int run, int requestedRun, int wave, int requestedWave,
            int fellOn, bool alive, bool reviving, bool armed) =>
            armed && run != 0 && requestedRun == run && wave > 0 && requestedWave == wave &&
            fellOn == wave && !alive && !reviving;

        public void Clear()
        {
            run = 0;
            sequence = 0;
            watching = false;
        }
    }
}
