#if DEBUG
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet
{
    /// <summary>
    /// Debug builds only: <c>gauntletdie</c> kills your character on the spot, to try the death
    /// rules (respawning in the armory, tombstones, giving back what a run put aside) without
    /// waiting for a wave to do it.
    /// </summary>
    internal class DevDieCommand : ConsoleCommand
    {
        public override string Name => "gauntletdie";

        public override string Help => "Debug: die on the spot (turns god mode off)";

        public static void Register() => CommandManager.Instance.AddConsoleCommand(new DevDieCommand());

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (!player || player.IsDead()) return;

            // The game's death code reads the last hit you took, and there's none if nothing has
            // hit you since you spawned.
            player.m_godMode = false;
            if (player.m_lastHit == null) player.m_lastHit = new HitData { m_hitType = HitData.HitType.Undefined };
            player.SetHealth(0f);
            ArenaCommand.Print("Dying. God mode is off; type 'god' again after you respawn.");
        }
    }

    /// <summary>
    /// Debug builds only: <c>gauntletturn [degrees]</c> turns your view (180 by default), to look
    /// at things when the mouse can't, like when the game is driven by a script.
    /// </summary>
    internal class DevTurnCommand : ConsoleCommand
    {
        public override string Name => "gauntletturn";

        public override string Help => "Debug: turn your view by [degrees] (default 180), and level it";

        public static void Register() => CommandManager.Instance.AddConsoleCommand(new DevTurnCommand());

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (!player) return;

            float degrees = args.Length > 0 && float.TryParse(args[0], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float d) ? d : 180f;
            // The camera follows the mouse look, which the game keeps as a yaw and a pitch.
            player.m_lookYaw = Quaternion.Euler(0f, player.m_lookYaw.eulerAngles.y + degrees, 0f);
            player.m_lookPitch = 0f;
            player.SetLookDir(player.m_lookYaw * Vector3.forward);
            ArenaCommand.Print($"Turned {degrees:0} degrees.");
        }
    }
}
#endif
