using System.Collections.Generic;
using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    internal partial class GauntletRun
    {
        // Retained after a corpse disappears: a remote owner's death report can arrive after
        // its ZDO deletion. Removed on report, requeue, cleanup or next wave; never paid twice.
        private readonly Dictionary<ZDOID, SpawnOrder> explosiveSources = new Dictionary<ZDOID, SpawnOrder>();

        internal bool IsCurrentTraitWave(int run, int wave) => IsActive && run == runId && wave == Wave &&
            (Phase == RunPhase.Spawning || Phase == RunPhase.Fighting);

        public void ReportMonsterBurst(long sender, ZDOID victim, int run, Vector3 position)
        {
            if (!ZNet.instance || !ZNet.instance.IsServer() || !IsActive || site == null || run != runId ||
                (Phase != RunPhase.Spawning && Phase != RunPhase.Fighting)) return;
            if (sender != 0 && ZNet.instance.GetPeer(sender) == null) return;
            if (!explosiveSources.TryGetValue(victim, out SpawnOrder order)) return;
            if (!Finite(position) || !site.Contains(position, LeashMargin)) return;
            ZDO zdo = ZDOMan.instance?.GetZDO(victim);
            long owner = sender == 0 ? ZDOMan.GetSessionID() : sender;
            if (zdo != null && (zdo.GetOwner() != owner || zdo.GetInt(GauntletSpawner.RunKey) != run)) return;

            explosiveSources.Remove(victim);
            var pkg = new ZPackage();
            pkg.Write(victim);
            pkg.Write(runId);
            pkg.Write(Wave);
            pkg.Write(position);
            pkg.Write(MonsterTraits.BurstDamage(order.Creature.Tier));
            ZRoutedRpc.instance?.InvokeRoutedRPC(ZRoutedRpc.Everybody, MonsterTraitEffects.BurstRpc, pkg);
        }

        private static bool Finite(Vector3 p) =>
            !float.IsNaN(p.x) && !float.IsInfinity(p.x) && !float.IsNaN(p.y) &&
            !float.IsInfinity(p.y) && !float.IsNaN(p.z) && !float.IsInfinity(p.z);
    }
}
