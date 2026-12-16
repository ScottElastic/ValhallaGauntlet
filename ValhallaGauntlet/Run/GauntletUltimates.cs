using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Ultimates: one big move each fighter chooses (from <c>15 - Ultimates / FirstWave</c> on)
    /// from their path's own, and uses once a wave with <c>UltimateKey</c> (R). Their numbers go over the network, so new
    /// ones go at the end.
    /// </summary>
    internal enum Ultimate
    {
        Berserker,
        BerserkShout,
        Fimbulwinter,
        Skjaldborg,
        HelsBargain,
        ThorsWrath,
        Ginnungagap,
        Gleipnir,
        HuginnsMark,
        Gjallarhorn,
        Einherjar,
        TrollHeim,
        ManaHoarder,
        Valkyrie,
        SurtrsRing,
        RuneOfUnbinding,
        LokisAmbush,
    }

    /// <summary>
    /// What each ultimate is called and does, and its numbers. No game code here; the effects are
    /// in <see cref="UltimateEffects"/> (each player's own game, and the game that runs each
    /// monster) and the host's part in <c>GauntletRun.Ultimates</c>.
    /// </summary>
    internal static class GauntletUltimates
    {
        /// <summary>No ultimate (yet), as the HUD sends it.</summary>
        public const int None = -1;

        /// <summary>Berserker: how long, and the share of the fighter's most health that comes back every second.</summary>
        public const float BerserkerSeconds = 14f;
        public const float BerserkerRegen = 0.05f;

        /// <summary>Berserk Shout: how far short of the wall the monsters land, and how high they fly.</summary>
        public const float ShoutWallGap = 2.5f;
        public const float ShoutLift = 7f;
        public const float FlingMarkSeconds = 5f;

        /// <summary>Berserk Shout: how hard a boss is shoved instead (bosses don't fly).</summary>
        public const float ShoutBossPush = 120f;

        /// <summary>Fimbulwinter: how long every monster is frozen solid; bosses thaw sooner.</summary>
        public const float FreezeSeconds = 5f;
        public const float BossFreezeSeconds = 2.5f;

        /// <summary>Skjaldborg: who's inside the shield wall, how much less damage they take, and for how long.</summary>
        public const float ShieldRange = 15f;
        public const float ShieldBlock = 0.75f;
        public const float ShieldSeconds = 12f;

        /// <summary>Hel's Bargain: the share of their health it costs the one who strikes it, and how long the one brought back can't be hurt.</summary>
        public const float HelPrice = 0.30f;
        public const float HelGraceSeconds = 8f;

        /// <summary>Thor's Wrath: strikes on every monster, a second apart, each a share of its most health as lightning (less on bosses).</summary>
        public const int ThorStrikes = 3;
        public const float ThorStrikeGap = 1f;
        public const float ThorShare = 0.12f;
        public const float ThorBossShare = 0.04f;

        /// <summary>Ginnungagap: how far in front of the fighter the monsters are pulled to, and how tightly they bunch.</summary>
        public const float VoidReach = 5f;
        public const float VoidScatter = 1.5f;

        /// <summary>Gleipnir: how long the biggest monster is bound.</summary>
        public const float BindSeconds = 12f;

        /// <summary>Huginn's Mark: how many monsters, for how long, and how much more damage they take (bosses less).</summary>
        public const int MarkCount = 3;
        public const float MarkSeconds = 15f;
        public const float MarkDamage = 1f;
        public const float MarkBossDamage = 0.5f;

        /// <summary>Gjallarhorn: how long every fighter goes berserk.</summary>
        public const float HornSeconds = 9f;

        /// <summary>Call of the Einherjar: how many come, and for how long.</summary>
        public const int EinherjarCount = 4;
        public const float EinherjarSeconds = 25f;

        /// <summary>TrollHeim: how long, how big, how much harder the fighter hits, and the shockwave round each hit.</summary>
        public const float TrollSeconds = 10f;
        public const float TrollScale = 1.8f;
        public const float TrollDamage = 0.5f;
        public const float TrollQuakeRadius = 3f;

        /// <summary>Mana Hoarder: how long eitr is endless.</summary>
        public const float ManaSeconds = 16f;

        /// <summary>Valkyrie: how long the flight lasts, and how high over the arena floor it goes.</summary>
        public const float ValkyrieSeconds = 10f;
        public const float ValkyrieCeiling = 12f;

        /// <summary>Surtr's Ring: how long, how far round the fighter, and each second's fire, as a share of a monster's most health (less on bosses).</summary>
        public const float SurtrSeconds = 12f;
        public const float SurtrRadius = 10f;
        public const float SurtrShare = 0.04f;
        public const float SurtrBossShare = 0.01f;

        /// <summary>Rune of Unbinding: how long the curses and traps are lifted.</summary>
        public const float UnbindSeconds = 30f;

        public const float AmbushShare = .55f;

        public static readonly Ultimate[] All = (Ultimate[])Enum.GetValues(typeof(Ultimate));

        public static bool Valid(int id) => id >= 0 && id < All.Length;

        public static string Name(Ultimate ultimate) => ultimate switch
        {
            Ultimate.Berserker => "Berserker",
            Ultimate.BerserkShout => "Berserk Shout",
            Ultimate.Fimbulwinter => "Fimbulwinter",
            Ultimate.Skjaldborg => "Skjaldborg",
            Ultimate.HelsBargain => "Hel's Bargain",
            Ultimate.ThorsWrath => "Thor's Wrath",
            Ultimate.Ginnungagap => "Ginnungagap",
            Ultimate.Gleipnir => "Gleipnir",
            Ultimate.HuginnsMark => "Huginn's Mark",
            Ultimate.Gjallarhorn => "Gjallarhorn",
            Ultimate.Einherjar => "Call of the Einherjar",
            Ultimate.TrollHeim => "TrollHeim",
            Ultimate.ManaHoarder => "Mana Hoarder",
            Ultimate.Valkyrie => "Valkyrie",
            Ultimate.SurtrsRing => "Surtr's Ring",
            Ultimate.RuneOfUnbinding => "Rune of Unbinding",
            Ultimate.LokisAmbush => "Loki's Ambush",
            _ => ultimate.ToString(),
        };

        /// <summary>"Berserker", or "none".</summary>
        public static string NameOf(int id) => Valid(id) ? Name((Ultimate)id) : "none";

        public static bool Scales(Ultimate ultimate) => ultimate is Ultimate.Valkyrie or Ultimate.Einherjar
            or Ultimate.HuginnsMark or Ultimate.LokisAmbush or Ultimate.SurtrsRing;

        public static string Effect(Ultimate ultimate, UltimatePower power) => ultimate switch
        {
            Ultimate.Berserker => $"for {power.BerserkerSeconds:0} s your stamina never runs out and you heal " +
                                  $"{Percent(BerserkerRegen)} of your health every second",
            Ultimate.BerserkShout => $"fling monsters to the walls (shove bosses) and mark them for {power.FlingMarkSeconds:0} s of extra damage",
            Ultimate.Fimbulwinter => $"every monster in the arena freezes solid for {power.FreezeSeconds:0.##} s (bosses for {power.BossFreezeSeconds:0.##} s)",
            Ultimate.Skjaldborg => $"a shield wall: you and every fighter within {ShieldRange:0} m take {Percent(ShieldBlock)} less damage " +
                                   $"for {power.ShieldSeconds:0} s",
            Ultimate.HelsBargain => $"a friend who fell this wave comes back at their tombstone, untouchable for {power.HelGraceSeconds:0} s " +
                                    $"to grab their gear. Hel takes {Percent(HelPrice)} of your health for it",
            Ultimate.ThorsWrath => $"lightning strikes every monster in the arena {ThorStrikes} times, each for {Percent(power.ThorShare)} " +
                                   $"of its health ({Percent(power.ThorBossShare)} on bosses)",
            Ultimate.Ginnungagap => $"pull monsters into a heap (drag bosses closer) and mark them for {power.FlingMarkSeconds:0} s of extra damage",
            Ultimate.Gleipnir => $"the biggest monster in the arena, boss or not, is bound in chains for {power.BindSeconds:0} s: " +
                                 "it can't move or attack",
            Ultimate.HuginnsMark => $"Odin's ravens mark the {power.MarkCount} toughest monsters: they take {Percent(MarkDamage)} more damage " +
                                    $"for {MarkSeconds:0} s ({Percent(MarkBossDamage)} more for bosses)",
            Ultimate.Gjallarhorn => $"Heimdall's horn: every fighter in the arena goes berserk for {power.HornSeconds:0} s, " +
                                    "with endless stamina and fast healing",
            Ultimate.Einherjar => $"{EinherjarCount} draugr fight for you for {EinherjarSeconds:0} s, each with {power.EinherjarHealth} HP and {power.EinherjarDamage:0.##}x damage after stars",
            Ultimate.TrollHeim => $"for {power.TrollSeconds:0.##} s you're a troll: huge, unhurt by anything, hitting {Percent(TrollDamage)} harder, " +
                                  "and every hit knocks monsters flat",
            Ultimate.ManaHoarder => $"endless eitr for {power.ManaSeconds:0} s: your staffs cast for free",
            Ultimate.Valkyrie => $"fly for {power.ValkyrieSeconds:0.#} s (jump to rise, crouch to sink), and land softly",
            Ultimate.SurtrsRing => $"a ring of fire {power.SurtrRadius:0.##} m round you for {SurtrSeconds:0} s: every monster inside burns",
            Ultimate.RuneOfUnbinding => $"this wave's curses lift and its traps go harmless for {power.UnbindSeconds:0} s",
            Ultimate.LokisAmbush => $"pin the {power.AmbushCount} strongest foes for 4 s and strike for {Percent(AmbushShare)} of max health " +
                                    $"(bosses: 2 s and {Percent(power.AmbushBossShare)})",
            _ => "",
        };

        /// <summary>
        /// The path whose fighters can choose it: blade, shield and battle cry for the warrior; the
        /// hunt's marks, snares and tricks for the archer; storms, fire, frost and the dead for the mage.
        /// </summary>
        public static FighterPath PathOf(Ultimate ultimate) => ultimate switch
        {
            Ultimate.Berserker or Ultimate.BerserkShout or Ultimate.Skjaldborg or Ultimate.Gjallarhorn or
                Ultimate.Einherjar or Ultimate.TrollHeim => FighterPath.Warrior,
            Ultimate.Ginnungagap or Ultimate.Gleipnir or Ultimate.HuginnsMark or Ultimate.Valkyrie or
                Ultimate.LokisAmbush => FighterPath.Archer,
            _ => FighterPath.Mage,
        };

        /// <summary>A path's ultimates, in their usual order.</summary>
        public static IEnumerable<Ultimate> Of(FighterPath path) => All.Where(u => PathOf(u) == path);

        /// <summary>Only worth offering with another player in the run.</summary>
        public static bool NeedsTeam(Ultimate ultimate) => ultimate == Ultimate.HelsBargain || ultimate == Ultimate.Gjallarhorn;

        /// <summary>
        /// The first tier it's worth having in: endless eitr only matters with a staff, which a mage
        /// has from the first wave and anyone else only from the Mistlands on.
        /// </summary>
        public static int FirstTier(Ultimate ultimate, int path = FighterPaths.None) =>
            ultimate == Ultimate.ManaHoarder && path != (int)FighterPath.Mage ? GauntletPerks.MistlandsTier : 0;

        /// <summary>Whether it's worth offering to a fighter on <paramref name="path"/> in a run like this one.</summary>
        public static bool Fits(Ultimate ultimate, bool team, int tier, int path) =>
            (team || !NeedsTeam(ultimate)) && tier >= FirstTier(ultimate, path);

        /// <summary>An ultimate by name, ignoring case, spaces, dashes and apostrophes: "fimbulwinter", "Hel's Bargain", "berserkshout".</summary>
        public static bool TryParse(string text, out Ultimate ultimate)
        {
            string key = Squash(text);
            foreach (Ultimate u in All)
            {
                if (Squash(Name(u)) != key && Squash(u.ToString()) != key) continue;
                ultimate = u;
                return true;
            }

            ultimate = default;
            return false;
        }

        private static string Percent(float share) => $"{share * 100f:0.#}%";

        private static string Squash(string text) =>
            new string((text ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
    }

    /// <summary>
    /// One fighter's ultimate, kept by the host: the one they chose (kept for the run), or the
    /// ones on offer until they do, and the wave they last used it in.
    /// </summary>
    internal sealed class UltimateSheet
    {
        private readonly List<Ultimate> offer = new List<Ultimate>();

        /// <summary>The ultimate chosen, or <see cref="GauntletUltimates.None"/>.</summary>
        public int Chosen { get; private set; } = GauntletUltimates.None;

        public bool Has => GauntletUltimates.Valid(Chosen);

        /// <summary>The offer's id; 0 while nothing is on offer.</summary>
        public int OfferId { get; private set; }

        public IReadOnlyList<Ultimate> Offer => offer;

        /// <summary>The wave it was last used in; 0 for never.</summary>
        public int UsedWave { get; set; }

        public bool UsedIn(int wave) => UsedWave == wave;

        /// <summary>
        /// Every ultimate of the fighter's <paramref name="path"/> to choose from, for a fighter who
        /// has none yet. One that needs a teammate is left out of a run without another player
        /// (<paramref name="team"/>). Nothing on offer without a path: it comes once they have one.
        /// </summary>
        public void OfferPath(int path, bool team, int tier, Func<int> nextId, int exclude = GauntletUltimates.None)
        {
            offer.Clear();
            OfferId = 0;
            if (Has || !FighterPaths.Valid(path)) return;
            offer.AddRange(GauntletUltimates.Of((FighterPath)path).Where(u => (int)u != exclude && GauntletUltimates.Fits(u, team, tier, path)));
            OfferId = offer.Count > 0 ? nextId() : 0;
        }

        /// <summary>Takes the ultimate in <paramref name="slot"/> of the offer the fighter was shown; nothing for an offer that's gone.</summary>
        public bool Take(int offerId, int slot, out Ultimate taken)
        {
            taken = default;
            if (Has || offerId == 0 || offerId != OfferId || slot < 0 || slot >= offer.Count) return false;
            taken = offer[slot];
            Give(taken);
            return true;
        }

        /// <summary>Sets the ultimate outright (<c>arena ult give</c>), ready to use at once.</summary>
        public void Give(Ultimate ultimate)
        {
            Chosen = (int)ultimate;
            offer.Clear();
            OfferId = 0;
            UsedWave = 0;
        }

        public void Clear()
        {
            Chosen = GauntletUltimates.None;
            offer.Clear();
            OfferId = 0;
            UsedWave = 0;
        }
    }
}
