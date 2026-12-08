namespace ValhallaGauntlet.Run
{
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

        public void Clear()
        {
            run = 0;
            sequence = 0;
            watching = false;
        }
    }
}
