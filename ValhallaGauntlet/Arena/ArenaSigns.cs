using System.Collections.Generic;
using System.Linq;
using ValhallaGauntlet.Run;
using ValhallaGauntlet.Ui;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The signs on the wall by the rune stone, which explain the curses: how they work, then one
    /// sign for each kind, with what every curse of that kind does. A sign's board shows its
    /// title; looking at it shows the rest. The words come from here rather than the sign, so
    /// they follow the config and the mod's version, and nobody can write over them.
    /// </summary>
    internal static class ArenaSigns
    {
        public const int Count = 4;

        /// <summary>What sign <paramref name="n"/>'s board says.</summary>
        public static string Title(int n) => n switch
        {
            0 => "CURSES: how they work",
            1 => "Weather and world curses",
            2 => "Fighter curses",
            _ => "Horde curses",
        };

        /// <summary>What looking at sign <paramref name="n"/> shows.</summary>
        public static string Hover(int n) => ArenaProps.Localize(string.Join("\n", (n <= 0 ? HowTheyWork() : Kind(n - 1)).ToArray()));

        private static List<string> HowTheyWork()
        {
            var lines = new List<string> { Title(0) };
            if (GauntletConfig.CurseChance.Value <= 0f)
            {
                lines.Add(Small("Curses are off in this game's config."));
            }
            else
            {
                lines.Add(Small($"From wave {GauntletConfig.FirstCursedWave.Value}, a wave can come cursed: one curse, sometimes two."));
                lines.Add(Small("They're announced in the break before the wave, and the HUD shows them."));
                lines.Add(Small("The signs beside this one say what each curse does."));
            }

            if (GauntletConfig.CurseVote.Value)
            {
                lines.Add(Small($"The curse challenge: in the break, the rune stone offers one more curse. Vote for it there {ArenaProps.Key(false)}."));
                lines.Add(Small("If more than half of you vote for it, the wave gets it."));
                lines.Add(Small($"Beat that wave and each of you gets {Reward()}."));
            }

            string now = Now(out bool next);
            if (now.Length > 0) lines.Add($"{(next ? "Next wave" : "This wave")}: <color=orange>{now}</color>");
            return lines;
        }

        /// <summary>The curses of one kind (see <see cref="GauntletCurses.Kind"/>), each with what it does.</summary>
        private static List<string> Kind(int kind)
        {
            var lines = new List<string> { Title(kind + 1) };
            List<string> now = Now(out bool next).Split(new[] { " + " }, System.StringSplitOptions.RemoveEmptyEntries).ToList();
            foreach (Curse curse in GauntletCurses.All.Where(c => GauntletCurses.Kind(c) == kind && GauntletConfig.CurseEnabled(c)))
            {
                string name = GauntletCurses.Name(curse);
                string mark = now.Contains(name) ? $" <b>({(next ? "next wave" : "this wave")})</b>" : "";
                lines.Add(Small($"<color=orange>{name}</color>: {GauntletCurses.Blurb(curse)}{mark}"));
            }

            if (lines.Count == 1) lines.Add(Small("None of these are on in this game's config."));
            else if (kind == 2) lines.Insert(1, Small($"From wave {GauntletConfig.FirstHordeCurseWave.Value}, and one a wave at most."));
            return lines;
        }

        /// <summary>The curse challenge's reward, from the config: "10 coins and 1 extra perk pick".</summary>
        private static string Reward()
        {
            var parts = new List<string>();
            int coins = GauntletConfig.ChallengeCoins.Value;
            int picks = GauntletConfig.ChallengePerkPicks.Value;
            if (coins > 0) parts.Add($"{coins} coins (for upgrades at the forge)");
            if (picks > 0) parts.Add(picks == 1 ? "an extra perk pick" : $"{picks} extra perk picks");
            return parts.Count > 0 ? string.Join(" and ", parts.ToArray()) : "the glory";
        }

        /// <summary>The curses on this wave, or in a break the coming wave's ("Hiccups + Yeet"), or "".</summary>
        private static string Now(out bool next)
        {
            HudState run = GauntletHud.Current;
            next = run != null && run.Phase == RunPhase.Intermission;
            return run?.Curses ?? "";
        }

        private static string Small(string text) => $"<size=14>{text}</size>";
    }
}
