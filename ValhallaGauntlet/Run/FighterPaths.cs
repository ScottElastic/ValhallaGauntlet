using System;
using System.Linq;

namespace ValhallaGauntlet.Run
{
    /// <summary>The way a player fights for a run, chosen at its start: what the armory hands them, and which perks come more often.</summary>
    internal enum FighterPath
    {
        Warrior,
        Archer,
        Mage,
    }

    /// <summary>
    /// The three paths. A path is chosen once, between the first waves, from the perk panel or
    /// with <c>arena path</c>; whoever hasn't chosen when the wave is about to start is a
    /// Warrior. No game code here, so the tests can use it.
    /// </summary>
    internal static class FighterPaths
    {
        /// <summary>No path chosen yet, as the HUD sends it.</summary>
        public const int None = -1;

        /// <summary>The path of anyone who hasn't chosen by the time the wave starts, and of every bot.</summary>
        public const FighterPath Default = FighterPath.Warrior;

        public static readonly FighterPath[] All = (FighterPath[])Enum.GetValues(typeof(FighterPath));

        public static bool Valid(int path) => path >= 0 && path < All.Length;

        public static string Name(FighterPath path) => path.ToString();

        /// <summary>"Warrior", or "no path" for <see cref="None"/>.</summary>
        public static string Name(int path) => Valid(path) ? Name((FighterPath)path) : "no path";

        /// <summary>What the path brings, for its card.</summary>
        public static string Blurb(FighterPath path) => path switch
        {
            FighterPath.Warrior => "Steel and shields: each biome's heaviest armor, its melee weapons and a shield or two. " +
                                   "Perks of blade and brawn come up more often.",
            FighterPath.Archer => "Each biome's bow, a knife or spear, lighter armor, and arrows in your wardrobe every wave. " +
                                  "Perks of the hunt come up more often.",
            FighterPath.Mage => "A staff from the first wave (fire, frost or poison, a new one each biome), robes, and eitr " +
                                "food in your wardrobe every wave. Magic perks come up more often.",
            _ => "",
        };

        /// <summary>"warrior", "archer", "mage", "1" to "3", or the first letters of one.</summary>
        public static bool TryParse(string text, out FighterPath path)
        {
            path = Default;
            string key = (text ?? "").Trim().ToLowerInvariant();
            if (key.Length == 0) return false;
            if (int.TryParse(key, out int n) && Valid(n - 1))
            {
                path = (FighterPath)(n - 1);
                return true;
            }

            FighterPath[] match = All.Where(p => p.ToString().ToLowerInvariant().StartsWith(key, StringComparison.Ordinal)).ToArray();
            if (match.Length != 1) return false;
            path = match[0];
            return true;
        }
    }
}
