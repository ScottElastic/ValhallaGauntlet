using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Armory;

namespace ValhallaGauntlet.Run
{
    internal partial class GauntletRun
    {
        internal int BallistaRun => IsActive ? runId : 0;
        internal ArenaSite BallistaSite => site;
        internal bool BallistasArmed => IsActive && !Paused &&
            (Phase == RunPhase.Spawning || Phase == RunPhase.Fighting);

        private readonly BallistaSeats<Turret, Fighter> seats = new BallistaSeats<Turret, Fighter>();

        private bool CanDirect(Fighter f, int run, int wave) => f != null &&
            GalleryLease.CanDirect(runId, run, Wave, wave, f.GalleryWave, f.WasAlive, f.Reviving, BallistasArmed);

        private void ReleaseMount(Fighter f)
        {
            Turret gun = seats.Mount(f);
            if (seats.Release(gun, f) && gun) ArenaBallistas.SetOperator(gun, 0L);
        }

        internal bool Manned(Turret gun)
        {
            Fighter f = seats.Owner(gun);
            if (f == null) return false;
            if (BallistaAim.Held(Time.time, f.MountRenewed, CanDirect(f, runId, Wave))) return true;
            ReleaseMount(f);
            return false;
        }

        internal void ControlBallista(long sender, int run, int wave, ZDOID mount, bool take)
        {
            if (!RunHost.IsMe || run != runId || wave != Wave || !ZNetScene.instance) return;
            Fighter f = PlayerFighter(sender);
            if (f == null || mount.IsNone()) return;
            GameObject obj = ZNetScene.instance.FindInstance(mount);
            Turret gun = obj ? obj.GetComponent<Turret>() : null;
            if (!gun || ArenaBallistas.RunOf(gun.m_nview) != runId) return;
            if (!take)
            {
                if (seats.Owner(gun) == f) ReleaseMount(f);
                return;
            }
            if (!CanDirect(f, run, wave)) return;
            if (Manned(gun))
            {
                if (seats.Owner(gun) == f) f.MountRenewed = Time.time;
                return;
            }
            if (!seats.TryTake(gun, f)) return;
            f.MountRenewed = Time.time;
            f.NextAim = 0f;
            ArenaBallistas.SetOperator(gun, sender);
        }

        internal void AimBallista(long sender, int run, int wave, ZDOID mount, float yaw, float pitch, bool fire)
        {
            if (!RunHost.IsMe || !BallistaAim.Valid(yaw, pitch)) return;
            Fighter f = PlayerFighter(sender);
            if (!CanDirect(f, run, wave) || (!fire && Time.time < f.NextAim)) return;
            Turret gun = seats.Mount(f);
            if (!gun || ArenaBallistas.RunOf(gun.m_nview) != runId || gun.m_nview.GetZDO().m_uid != mount ||
                !Manned(gun) || !gun.m_nview.IsOwner()) return;
            if (fire && gun.IsCoolingDown()) return;
            f.NextAim = Time.time + .05f;
            ArenaBallistas.Drive(gun, yaw, pitch, fire);
        }

        internal bool CanBuyForge(long sender, int run, ZDOID forgeId, out string reason)
        {
            reason = "Supplies can only be bought between waves at this run's black forge.";
            if (!IsActive || run != runId || Phase != RunPhase.Intermission || Paused ||
                site == null || !GauntletConfig.PutGearAside.Value || PlayerFighter(sender) == null) return false;
            GameObject forge = ZNetScene.instance ? ZNetScene.instance.FindInstance(forgeId) : null;
            CraftingStation station = forge ? forge.GetComponent<CraftingStation>() : null;
            if (!ForgeShop.IsForge(station)) return false;
            Placement expected = site.Layout.Pieces.First(p => p.Prefab == ArenaLayout.BlackForge);
            if (Vector3.Distance(forge.transform.position, site.ToWorld(expected.Position)) > 1f) return false;
            GauntletPlayers.Collect(players);
            long peer = sender == ZRoutedRpc.instance.m_id ? 0L : sender;
            if (!players.Any(p => p.PeerId == peer && p.Alive &&
                Vector3.Distance(p.Position, forge.transform.position) <= 7f)) return false;
            reason = "";
            return true;
        }

        internal bool BallistaEnemy(Character character)
        {
            if (!BallistasArmed || !ArenaBallistas.Hostile(character) ||
                GauntletSpawner.GetRunId(character) != runId || site.InArmory(character.transform.position)) return false;
            ZDOID id = character.GetZDOID();
            if (charmed.ContainsKey(id) || !mobs.Any(m => m.Id == id)) return false;
            // Do not shoot penned/queued monsters through the gates before they enter the arena.
            Vector3 local = site.ToLocal(character.transform.position);
            return site.Layout.DistanceToWall(Vector3.zero, new Vector3(local.x, 0, local.z).normalized) + 1f >=
                new Vector2(local.x, local.z).magnitude;
        }
    }
}
