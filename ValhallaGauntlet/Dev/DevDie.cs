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
    /// Debug builds only: <c>gauntlethit [damage]</c> hits the nearest arena creature as if you
    /// had struck it, through the game's own damage path, to check the score credits players.
    /// </summary>
    internal class DevHitCommand : ConsoleCommand
    {
        public override string Name => "gauntlethit";

        public override string Help => "Debug: hit the nearest arena creature as if you struck it, for [damage] (default 50)";

        public static void Register() => CommandManager.Instance.AddConsoleCommand(new DevHitCommand());

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (!player || player.IsDead()) return;

            float damage = args.Length > 0 && float.TryParse(args[0], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float d) ? d : 50f;
            Character target = null;
            float nearest = float.MaxValue;
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!c || c.IsPlayer() || c.IsDead() || ValhallaGauntlet.Run.GauntletSpawner.GetRunId(c) == 0 || Bots.GauntletBot.IsBot(c)) continue;
                float distance = Vector3.Distance(c.transform.position, player.transform.position);
                if (distance >= nearest) continue;
                nearest = distance;
                target = c;
            }

            if (!target)
            {
                ArenaCommand.Print("No arena creature nearby.");
                return;
            }

            var hit = new HitData { m_point = target.GetCenterPoint(), m_dir = (target.transform.position - player.transform.position).normalized };
            hit.m_damage.m_damage = damage;
            hit.SetAttacker(player);
            target.Damage(hit);
            ArenaCommand.Print($"Hit {target.GetHoverName()} {nearest:0} m away for {damage:0}.");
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
