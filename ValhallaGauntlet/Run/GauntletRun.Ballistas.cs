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

        internal bool CanBuyBallista(long sender, int run, ZDOID forgeId, out string reason)
        {
            reason = "Ballistas can only be bought between waves at this run's black forge.";
            if (!IsActive || run != runId || Phase != RunPhase.Intermission || Paused ||
                site == null || !GauntletConfig.PutGearAside.Value || PlayerFighter(sender) == null) return false;
            GameObject forge = ZNetScene.instance ? ZNetScene.instance.FindInstance(forgeId) : null;
            CraftingStation station = forge ? forge.GetComponent<CraftingStation>() : null;
            if (!BallistaShop.IsForge(station)) return false;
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
