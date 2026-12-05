#if DEBUG
using Jotunn.Entities;
using Jotunn.Managers;

namespace ValhallaGauntlet
{
    /// <summary>
    /// Debug builds only: <c>gauntletwear</c> halves the durability of everything you carry, to try
    /// the armory's repairs without a fight.
    /// </summary>
    internal class DevWearCommand : ConsoleCommand
    {
        public override string Name => "gauntletwear";

        public override string Help => "Debug: halve the durability of everything you carry";

        public static void Register() => CommandManager.Instance.AddConsoleCommand(new DevWearCommand());

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (!player) return;

            int worn = 0;
            foreach (ItemDrop.ItemData item in player.GetInventory().GetAllItems())
            {
                if (!item.m_shared.m_useDurability) continue;
                item.m_durability = item.GetMaxDurability() / 2f;
                worn++;
            }

            ArenaCommand.Print($"Wore {worn} item(s) down to half durability.");
        }
    }
}
#endif
