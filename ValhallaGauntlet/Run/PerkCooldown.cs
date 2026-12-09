using System.Collections.Generic;

namespace ValhallaGauntlet.Run
{
    /// <summary>Host-owned cooldowns, keyed by spawn order so ownership changes and requeues cannot reset them.</summary>
    internal sealed class PerkCooldown<T>
    {
        private readonly Dictionary<T, float> readyAt = new Dictionary<T, float>();

        public bool Ready(T target, float now) => !readyAt.TryGetValue(target, out float until) || now >= until;

        public bool TryStart(T target, float now, float seconds)
        {
            if (!Ready(target, now)) return false;
            readyAt[target] = now + seconds;
            return true;
        }

        public void Clear() => readyAt.Clear();
    }
}
