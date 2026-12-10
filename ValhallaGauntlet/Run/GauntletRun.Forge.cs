using System.Linq;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    internal partial class GauntletRun
    {
        internal int ForgeOwner(long sender) => PlayerFighter(sender)?.Station ?? -1;
        internal string ForgeOwnerName(int station) => fighters.FirstOrDefault(f => !f.IsBot && f.Station == station)?.Name ?? "Fighter";
        internal Character ForgeLeader(int station)
        {
            Fighter fighter = fighters.FirstOrDefault(f => !f.IsBot && f.Station == station);
            GameObject body = fighter != null && !fighter.Character.IsNone() && ZNetScene.instance
                ? ZNetScene.instance.FindInstance(fighter.Character) : null;
            Character character = body ? body.GetComponent<Character>() : null;
            return character && !character.IsDead() ? character : null;
        }

        internal static void MarkForgeAlly(ZDO zdo, int run) => zdo.Set(AllyKey, run);
    }
}
