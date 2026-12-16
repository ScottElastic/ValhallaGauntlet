using System.Linq;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    internal partial class GauntletRun
    {
        // Carries on across runs; old messages must never reopen a closed gallery.
        private long gallerySequence;

        private void SendGallery(bool ending = false)
        {
            if (site == null) return;
            bool waveOn = !ending && (Phase == RunPhase.Spawning || Phase == RunPhase.Fighting);
            var targets = fighters.Where(f => f.WasAlive && f.InFight && !f.Self.IsNone()).ToList();
            Vector3 seat = site.ToWorld(new Vector3(0f, site.Layout.Rows * 2f + 3f, site.Layout.Apothem + 2f));
            long sequence = ++gallerySequence;
            foreach (Fighter fighter in fighters.Where(f => !f.IsBot))
            {
                Turret mount = seats.Mount(fighter);
                if (!ReferenceEquals(mount, null) && (!mount || !waveOn ||
                    !BallistaAim.Held(Time.time, fighter.MountRenewed, CanDirect(fighter, runId, Wave))))
                    ReleaseMount(fighter);
                var pkg = new ZPackage();
                pkg.Write(runId);
                pkg.Write(sequence);
                pkg.Write(waveOn && fighter.GalleryWave == Wave && !fighter.WasAlive);
                pkg.Write(site.Center);
                pkg.Write(seat);
                pkg.Write(site.Radius);
                pkg.Write(targets.Count);
                foreach (Fighter target in targets)
                {
                    pkg.Write(target.Self);
                    pkg.Write(target.Name);
                }
                if (fighter.PeerId == 0)
                {
                    pkg.SetPos(0); // Local delivery does not serialize into a fresh package like an RPC does.
                    FallenGallery.Receive(pkg);
                }
                else ZRoutedRpc.instance?.InvokeRoutedRPC(fighter.PeerId, FallenGallery.Rpc, pkg);
            }
        }
    }
}
