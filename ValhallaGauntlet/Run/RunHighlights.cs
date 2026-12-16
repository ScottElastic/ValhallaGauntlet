using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Run
{
    /// <summary>One award on the results screen: what for, who, and the number behind it.</summary>
    internal sealed class RunAward
    {
        public string Title = "";
        public string Names = "";
        public string Detail = "";

        public override string ToString() => $"{Title}: {Names} ({Detail})";
    }

    /// <summary>
    /// The results screen's awards and party line, worked out from the fighters' scores on
    /// every game, so they need nothing new from the host. Pure, no Unity.
    /// </summary>
    internal static class RunHighlights
    {
        /// <summary>At most this many names on one award; the rest are counted.</summary>
        public const int MaxNames = 3;

        /// <summary>
        /// The awards for a run with these fighters: MVP, most kills, most damage and who never
        /// fell. A solo run, or one where nobody landed a hit, has none.
        /// </summary>
        public static List<RunAward> Awards(IList<(string Name, bool Bot, int Kills, float Damage, int Deaths)> fighters)
        {
            var awards = new List<RunAward>();
            if (fighters == null || fighters.Count < 2) return awards;

            float totalDamage = fighters.Sum(f => Math.Max(0f, f.Damage));
            int totalKills = fighters.Sum(f => Math.Max(0, f.Kills));
            if (totalDamage <= 0f && totalKills <= 0) return awards;

            // MVP: a share of the party's damage and kills, less a little for each death. Ties go
            // to fewer deaths, then more damage; a tie on all three has no MVP.
            var ranked = fighters
                .Select(f => (f.Name, Points: Points(f, totalDamage, totalKills), f.Deaths, f.Damage))
                .OrderByDescending(f => f.Points).ThenBy(f => f.Deaths).ThenByDescending(f => f.Damage)
                .ToList();
            var top = ranked[0];
            var next = ranked[1];
            bool tied = Math.Abs(top.Points - next.Points) < 0.0001f && top.Deaths == next.Deaths && Math.Abs(top.Damage - next.Damage) < 0.5f;
            if (!tied && top.Points > 0f)
            {
                int share = totalDamage > 0f ? (int)Math.Round(100f * Math.Max(0f, top.Damage) / totalDamage) : 0;
                awards.Add(new RunAward
                {
                    Title = "MVP",
                    Names = top.Name,
                    Detail = share > 0 ? $"{share}% of the party's damage" : "the most kills",
                });
            }

            int mostKills = fighters.Max(f => f.Kills);
            if (mostKills > 0)
            {
                awards.Add(new RunAward
                {
                    Title = "Most kills",
                    Names = NameList(fighters.Where(f => f.Kills == mostKills).Select(f => f.Name)),
                    Detail = mostKills == 1 ? "1 kill" : $"{mostKills} kills",
                });
            }

            float mostDamage = fighters.Max(f => f.Damage);
            if (mostDamage >= 1f)
            {
                awards.Add(new RunAward
                {
                    Title = "Heaviest hitter",
                    Names = NameList(fighters.Where(f => Math.Abs(f.Damage - mostDamage) < 0.5f).Select(f => f.Name)),
                    Detail = $"{mostDamage:N0} damage",
                });
            }

            // Only worth saying when someone else did fall.
            var unbroken = fighters.Where(f => f.Deaths == 0).Select(f => f.Name).ToList();
            if (unbroken.Count > 0 && unbroken.Count < fighters.Count)
            {
                awards.Add(new RunAward { Title = "Unbroken", Names = NameList(unbroken), Detail = "never fell" });
            }

            return awards;
        }

        /// <summary>Who took part, in a few words: "Solo", "3 Vikings", "2 Vikings + 1 bot".</summary>
        public static string Party(int players, int bots)
        {
            players = Math.Max(0, players);
            bots = Math.Max(0, bots);
            string vikings = players == 1 ? (bots == 0 ? "Solo" : "1 Viking") : $"{players} Vikings";
            if (players == 0) vikings = "";
            string botWords = bots == 0 ? "" : bots == 1 ? "1 bot" : $"{bots} bots";
            if (vikings == "") return botWords == "" ? "Nobody" : botWords;
            return botWords == "" ? vikings : $"{vikings} + {botWords}";
        }

        /// <summary>"A", "A & B", "A, B & C", "A, B, C & 2 more".</summary>
        public static string NameList(IEnumerable<string> names)
        {
            List<string> list = names.Where(n => !string.IsNullOrEmpty(n)).ToList();
            if (list.Count == 0) return "";
            if (list.Count == 1) return list[0];
            if (list.Count <= MaxNames) return string.Join(", ", list.Take(list.Count - 1).ToArray()) + " & " + list[list.Count - 1];
            return string.Join(", ", list.Take(MaxNames).ToArray()) + $" & {list.Count - MaxNames} more";
        }

        private static float Points((string Name, bool Bot, int Kills, float Damage, int Deaths) f, float totalDamage, int totalKills)
        {
            float damage = totalDamage > 0f ? Math.Max(0f, f.Damage) / totalDamage : 0f;
            float kills = totalKills > 0 ? Math.Max(0, f.Kills) / (float)totalKills : 0f;
            return 0.6f * damage + 0.4f * kills - 0.05f * Math.Max(0, f.Deaths);
        }
    }
}
