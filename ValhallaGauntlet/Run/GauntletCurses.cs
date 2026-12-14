using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Cursed waves. Now and then a wave comes with a curse or two: weather, or something
    /// silly. The host rolls them at the start of the intermission before
    /// the wave and announces them (<see cref="GauntletRun"/>). When the wave starts it tells
    /// every game which curses are on, and every game applies them to the characters it
    /// simulates (<see cref="CurseEffects"/>). The curses that need the whole run, Delicious's
    /// pick and Musical Chairs' swaps, are run by the host. Harpooned waves, with the fighters
    /// chained together, are rolled apart from the curses (<see cref="GauntletChains"/>).
    /// </summary>
    internal static class GauntletCurses
    {
        public const string CursesRpc = "ValhallaGauntlet_Curses";

        /// <summary>A game that hears nothing from the host for this long lifts the curses, so a lost connection doesn't leave them on.</summary>
        public const float StaleSeconds = 8f;

        public static readonly Curse[] All = (Curse[])System.Enum.GetValues(typeof(Curse));

        /// <summary>The host's shared-clock start of the current lava curse, including its grace period.</summary>
        private static double lavaStartedAt = double.NegativeInfinity;

        /// <summary>The host's shared-clock start of the current polymorph curse: its clock counts from here.</summary>
        private static double polymorphStartedAt = double.NegativeInfinity;

        public static string Name(Curse curse) => curse switch
        {
            Curse.IceRink => "Ice Rink",
            Curse.DeepSnow => "When did it snow?",
            Curse.MoonGravity => "Moon Gravity",
            Curse.MusicalChairs => "Musical Chairs",
            Curse.GlassCannon => "Glass Cannon",
            Curse.FloorIsLava => "Floor is Lava",
            Curse.FastHorde => "Fast Horde",
            Curse.ArmoredHorde => "Armored Horde",
            Curse.ExplosiveHorde => "Explosive Horde",
            Curse.VampiricHorde => "Vampiric Horde",
            Curse.VomitingHorde => "Vomiting Horde",
            Curse.SeeingStars => "Seeing Stars",
            _ => curse.ToString(),
        };

        /// <summary>What a curse does, as announced.</summary>
        public static string Blurb(Curse curse) => curse switch
        {
            Curse.Blizzard => "a freezing blizzard, so huddle by the braziers",
            Curse.Rain => "a downpour that soaks everyone",
            Curse.Hiccups => "everyone hiccups at the worst moments. Forced jumps cost no stamina",
            Curse.Drunk => "everyone's drunk and won't walk where they mean to",
            Curse.Butterfingers => "now and then you drop your weapon",
            Curse.IceRink => "the floor is ice",
            Curse.DeepSnow => "fresh snow slows fighters and monsters. Follow their tracks to move at full speed",
            Curse.MoonGravity => "jumps go high and falls are slow",
            Curse.Yeet => "every hit sends its target flying",
            Curse.Delicious => "one fighter smells delicious and every monster wants a bite",
            Curse.MusicalChairs => $"fighters swap places every {Mathf.RoundToInt(GauntletConfig.MusicalChairsSeconds.Value)} seconds",
            Curse.Gale => "a howling wind shoves everyone around the arena",
            Curse.GlassCannon => "every hit does double damage, yours and theirs",
            Curse.Blackout => "the sun goes out, so take a torch from the table and keep near the braziers",
            Curse.Mirror => "the world is mirrored, so left is right",
            Curse.Vampire => "your health drains away, and every hit you land heals you",
            Curse.FloorIsLava => $"every {CurseEffects.LavaCycle:0} seconds the ground turns to lava for {CurseEffects.LavaSeconds:0} seconds, " +
                                 $"after a {CurseEffects.LavaWarning:0}-second warning (the HUD counts down to it), so get up on a " +
                                 "low wall or jump, and watch the monsters burn",
            Curse.FastHorde => "wave monsters move 30% faster; bosses and summons are exempt",
            Curse.ArmoredHorde => "wave monsters take 30% less damage; bosses and summons are exempt",
            Curse.ExplosiveHorde => "wave monsters leave a warning ring when killed, then blast nearby fighters; bosses and summons are exempt",
            Curse.VomitingHorde => "wave monsters spit bursts of slowing tar at fighters. Bosses and summons are exempt",
            Curse.VampiricHorde => "wave monsters heal for a quarter of direct health damage dealt to fighters; bosses and summons are exempt",
            Curse.Polymorph => $"every {CurseEffects.PolymorphEvery:0} seconds every fighter turns into a neck, a chicken or a boar for " +
                               $"{CurseEffects.PolymorphLength:0} seconds, and can't attack or block",
            Curse.SeeingStars => "every wave monster has one more star than it would; bosses are exempt",
            _ => "",
        };

        /// <summary>
        /// What sort of curse it is, for the signs by the rune stone (<see cref="Arena.ArenaSigns"/>):
        /// 0 the weather and the world, 1 the fighters, 2 the monsters.
        /// </summary>
        public static int Kind(Curse curse) => curse switch
        {
            Curse.Blizzard or Curse.Rain or Curse.Blackout or Curse.Gale or Curse.MoonGravity or Curse.IceRink or
                Curse.DeepSnow or Curse.FloorIsLava or Curse.Mirror => 0,
            Curse.FastHorde or Curse.ArmoredHorde or Curse.ExplosiveHorde or Curse.VampiricHorde or Curse.VomitingHorde or Curse.SeeingStars => 2,
            _ => 1,
        };

        /// <summary>The curses on the horde itself (<see cref="Kind"/> 2): the strongest, so they start later and come one a wave.</summary>
        public static bool OnHorde(Curse curse) => Kind(curse) == 2;

        /// <summary>Curses that take two fighters (bots count): someone to pick between, to swap with.</summary>
        public static bool NeedsTwo(Curse curse) => curse is Curse.Delicious or Curse.MusicalChairs;

        /// <summary>A wave has one weather at most: each of these sets the sky over the arena.</summary>
        public static bool IsWeather(Curse curse) => curse is Curse.Blizzard or Curse.Rain or Curse.Blackout;

        /// <summary>"Hiccups + Moon Gravity".</summary>
        public static string List(IEnumerable<Curse> curses) => string.Join(" + ", curses.Select(Name).ToArray());

        /// <summary>The announcement for a cursed wave, with what each curse does.</summary>
        public static string Announcement(int wave, IList<Curse> curses) =>
            $"Wave {wave} is CURSED: " +
            string.Join(" and ", curses.Select(c => $"{Name(c).ToUpperInvariant()} ({Blurb(c)})").ToArray()) + "!";

        /// <summary>Other words for a curse that someone might type.</summary>
        private static readonly Dictionary<string, Curse> aliases = new Dictionary<string, Curse>
        {
            ["wind"] = Curse.Gale,
            ["windy"] = Curse.Gale,
            ["windstorm"] = Curse.Gale,
            ["glass"] = Curse.GlassCannon,
            ["dark"] = Curse.Blackout,
            ["darkness"] = Curse.Blackout,
            ["night"] = Curse.Blackout,
            ["mirrored"] = Curse.Mirror,
            ["vampiric"] = Curse.Vampire,
            ["lava"] = Curse.FloorIsLava,
            ["snow"] = Curse.DeepSnow,
            ["whendiditsnow"] = Curse.DeepSnow,
            ["floor"] = Curse.FloorIsLava,
            ["fast"] = Curse.FastHorde,
            ["haste"] = Curse.FastHorde,
            ["armored"] = Curse.ArmoredHorde,
            ["armoured"] = Curse.ArmoredHorde,
            ["explosive"] = Curse.ExplosiveHorde,
            ["vomiting"] = Curse.VomitingHorde,
            ["tar"] = Curse.VomitingHorde,
            ["leech"] = Curse.VampiricHorde,
            ["morph"] = Curse.Polymorph,
            ["chicken"] = Curse.Polymorph,
            ["hen"] = Curse.Polymorph,
            ["neck"] = Curse.Polymorph,
            ["boar"] = Curse.Polymorph,
            ["animals"] = Curse.Polymorph,
            ["stars"] = Curse.SeeingStars,
            ["star"] = Curse.SeeingStars,
            ["starry"] = Curse.SeeingStars,
        };

        /// <summary>A curse by name as typed: "ice", "ice rink", "IceRink", "moon", "chairs", "wind"...</summary>
        public static bool TryParse(string text, out Curse curse)
        {
            curse = default;
            string typed = Simplify(text);
            if (typed.Length == 0) return false;
            foreach (Curse c in All)
            {
                if (Simplify(c.ToString()) == typed)
                {
                    curse = c;
                    return true;
                }
            }

            if (aliases.TryGetValue(typed, out curse)) return true;

            // A unique start of a name, or of a word in it: "moon", "gravity", "musical", "chairs".
            List<Curse> matches = All.Where(c =>
                Simplify(c.ToString()).StartsWith(typed) ||
                Name(c).Split(' ').Any(word => Simplify(word).StartsWith(typed))).ToList();
            if (matches.Count != 1) return false;
            curse = matches[0];
            return true;
        }

        /// <summary>The chains, as someone might ask for them with <c>arena curse</c>: they're not a curse but a wave of their own.</summary>
        public static bool MeansHarpoon(string text) =>
            Simplify(text) is "chain" or "chains" or "chained" or "harpoon" or "harpooned";

        /// <summary>Every curse's name as typed in the console.</summary>
        public static string Names() => string.Join(", ", All.Select(c => Simplify(c.ToString())).ToArray());

        public static MonsterTrait Traits(IEnumerable<Curse> curses) => CurseTraits.From(curses);

        /// <summary>The stars Seeing Stars adds to every wave monster: 1 if it's among <paramref name="curses"/>.</summary>
        public static int ExtraStars(IEnumerable<Curse> curses) => curses != null && curses.Contains(Curse.SeeingStars) ? 1 : 0;

        private static string Simplify(string text) =>
            new string((text ?? "").Where(char.IsLetter).Select(char.ToLowerInvariant).ToArray());

        // ---- Host

        /// <summary>
        /// Tells every game which curses are on, who smells delicious, and where the arena is.
        /// An empty list lifts them all. The host sends it again every few seconds while a wave is
        /// cursed, so a game that missed it, or joined late, catches up.
        /// </summary>
        public static void Send(IList<Curse> curses, ZDOID bait, Vector3 arenaCenter, long target = 0L)
        {
            if (target == 0L) target = ZRoutedRpc.Everybody;
            if (ZRoutedRpc.instance == null) return;
            double now = ZNet.instance ? ZNet.instance.GetTimeSeconds() : Time.time;
            if (!curses.Contains(Curse.FloorIsLava)) lavaStartedAt = double.NegativeInfinity;
            else if (double.IsNegativeInfinity(lavaStartedAt)) lavaStartedAt = now;
            if (!curses.Contains(Curse.Polymorph)) polymorphStartedAt = double.NegativeInfinity;
            else if (double.IsNegativeInfinity(polymorphStartedAt)) polymorphStartedAt = now;
            var pkg = new ZPackage();
            pkg.Write(arenaCenter);
            pkg.Write(bait);
            pkg.Write(curses.Count);
            foreach (Curse curse in curses) pkg.Write((int)curse);
            pkg.Write(lavaStartedAt);
            pkg.Write(polymorphStartedAt);
            ZRoutedRpc.instance.InvokeRoutedRPC(target, CursesRpc, pkg);
        }

        // ---- Every game

        public static void RegisterRpc()
        {
            CurseEffects.Reset();
            lavaStartedAt = polymorphStartedAt = double.NegativeInfinity;
            ZRoutedRpc.instance.Register<ZPackage>(CursesRpc, (sender, pkg) =>
            {
                if (!RunSnapshot.FromHost(sender)) return;
                Vector3 center = pkg.ReadVector3();
                ZDOID bait = pkg.ReadZDOID();
                int count = pkg.ReadInt();
                var curses = new List<Curse>();
                for (int i = 0; i < count; i++) curses.Add((Curse)pkg.ReadInt());
                double lavaStart = pkg.ReadDouble();
                double polymorphStart = pkg.ReadDouble();
                CurseEffects.Receive(curses, bait, center, lavaStart, polymorphStart);
            });
        }
    }
}
