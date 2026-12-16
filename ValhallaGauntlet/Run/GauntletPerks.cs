using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Perks a fighter picks between waves. Each one can be taken more than once, up to its cap,
    /// and lasts the rest of the run. Their numbers go over the network, so new ones go at the end.
    /// </summary>
    internal enum Perk
    {
        // Stable network order. Tier() determines rarity.
        Berserker,
        ThickSkin,
        Hearty,
        DeepLungs,
        SecondWind,
        Featherweight,
        FleetFooted,
        Bloodthirst,
        Mending,
        EitrWell,

        Frostbite,
        Venom,
        Firebrand,
        Thorns,
        Executioner,
        ShieldSlam,
        BattleCry,

        ChainLightning,
        Yeeter,
        ValkyrieWings,
        CorpseBlast,
        SplittingShot,
        JotunnsBlood,
        WolfPack,

        LokisTrick,
        Undying,

        // A path's own, offered only to those who walk it (see GauntletPerks.PathOf).
        Bulwark,
        Juggernaut,
        Cleave,
        Deadeye,
        Quickdraw,
        PinningShot,
        Spellweaver,
        ArcaneFlow,
        SoulSiphon,

        // Append only: existing perk numbers travel over the network. Arcane Flow is the
        // mage's path perk above.
        Polymorph,
        Lucky,
        AllRounder,
        SpellSaver,
        IronHide,
        ArcaneReserve,
        SplitCast,
        FirstBlood,
        LastStand,
        Thunderhead,
    }

    /// <summary>How rare a perk is. The rarer ones are offered less often, and change how you fight.</summary>
    internal enum PerkTier
    {
        Common,
        Rare,
        Epic,
        Legendary,
    }

    /// <summary>What an offer is rolled with: the coming wave's biome tier, the tier odds for it, the dice and the next offer id.</summary>
    internal sealed class PerkDice
    {
        public int Tier;
        public float[] Odds = GauntletPerks.DefaultOdds;
        public Random Rng = new Random();
        public Func<int> NextId = () => 1;

        /// <summary>The fighter's path (<see cref="FighterPaths.None"/>: none yet, and every perk is open to them).</summary>
        public int Path = FighterPaths.None;

        /// <summary>How much likelier a perk of the fighter's own path is, within its tier, than any other.</summary>
        public float PathWeight = GauntletPerks.DefaultPathWeight;
    }

    /// <summary>
    /// What each perk is called and does, a step at a time, and how offers are rolled. No game
    /// code here, so the tests can use it; the effects themselves are in <see cref="PerkEffects"/>
    /// and <see cref="PerkStrikes"/>, and the host's part in <c>GauntletRun.Perks</c>.
    /// </summary>
    internal static class GauntletPerks
    {
        /// <summary>Perks offered at a time.</summary>
        public const int OfferSize = 3;

        /// <summary>The Mistlands' tier: where eitr comes in.</summary>
        public const int MistlandsTier = 5;

        public const int TierCount = 4;

        /// <summary>A perk of your own path is this many times likelier to come up, within its tier.</summary>
        public const float DefaultPathWeight = 3f;

        // The paths' own perks.
        public const float BulwarkSaving = 0.15f;
        public const float JuggernautShare = 0.40f;
        public const float CleaveRadius = 3f;
        public const float CleaveShare = 0.25f;
        public const float DeadeyeDamage = 0.08f;
        public const float QuickdrawSpeed = 0.15f;
        public const float PinStagger = 1f;
        public const float PinFrost = 0.10f;
        public const float SpellweaverDamage = 0.08f;
        public const float ArcaneFlowRegen = 0.20f;
        public const float SiphonShare = 0.05f;

        // What one step of each perk adds.
        public const float BerserkerDamage = 0.10f;
        public const float ThickSkinBlock = 0.08f;
        public const float HeartyHealth = 15f;
        public const float DeepLungsStamina = 15f;
        public const float SecondWindRegen = 0.20f;
        public const float FeatherweightSaving = 0.10f;
        public const float FleetFootedSpeed = 0.05f;
        public const float BloodthirstShare = 0.04f;
        public const float OpeningDamage = .20f;
        public const float LastStandBlock = .15f;
        public const float ThunderSeconds = 6f;
        public const float ThunderDamage = .75f;

        public static float OpeningBonus(int rank, float targetHealth) => targetHealth >= .8f ? rank * OpeningDamage : 0f;
        public static float StandBonus(int rank, float health) => health <= .35f ? rank * LastStandBlock : 0f;
        public const float MendingPerSecond = 1f;
        public const float EitrWellEitr = 25f;

        /// <summary>Frostbite, Venom and Firebrand: a share of every hit, added as frost, poison or fire.</summary>
        public const float FrostbiteShare = 0.15f;
        public const float VenomShare = 0.25f;
        public const float FirebrandShare = 0.20f;

        /// <summary>Thorns: the share of a monster's hit it takes back.</summary>
        public const float ThornsShare = 0.20f;

        /// <summary>Executioner: more damage to monsters below this much of their health.</summary>
        public const float ExecutionerBelow = 0.30f;
        public const float ExecutionerDamage = 0.30f;

        /// <summary>Shield Slam: how far the slam reaches, and the share of the parried hit it deals.</summary>
        public const float ShieldSlamRadius = 3f;
        public const float ShieldSlamRadiusStep = 1.5f;
        public const float ShieldSlamShare = 0.40f;

        /// <summary>Battle Cry: who hears it, and what it gives them, for how long.</summary>
        public const float BattleCryRange = 15f;
        public const float BattleCryStamina = 20f;
        public const float BattleCryDamage = 0.10f;
        public const float BattleCrySeconds = 6f;

        /// <summary>Chain Lightning: how far an arc jumps, and the share of the hit each arc deals.</summary>
        public const float ChainRange = 8f;
        public const float ChainShare = 0.30f;

        /// <summary>Yeeter: the chance a hit launches its target.</summary>
        public const float YeeterChance = 0.20f;

        /// <summary>Corpse Blast: the share of the dead monster's health the blast deals, and its reach.</summary>
        public const float CorpseBlastShare = 0.25f;
        public const float CorpseBlastRadius = 4f;

        /// <summary>Splitting Shot: extra arrows per step, one either side.</summary>
        public const int SplitArrows = 2;

        /// <summary>Split Cast: aim halfway between two shots at rank I, down the middle at rank II.</summary>
        public const float SplitCastDamage = 0.75f;
        public const float SplitAngle = 6f;
        public static float CastAngle(int rank, int index) => (index - rank * 0.5f) * SplitAngle;

        /// <summary>Jotunn's Blood: how much bigger, the health and reach that come with it, and how much slower.</summary>
        public const float GiantScale = 0.30f;
        public const float GiantHealth = 50f;
        public const float GiantReach = 0.25f;
        public const float GiantSlow = 0.08f;

        /// <summary>Loki's Trick: the chance a hit turns a monster, and for how long.</summary>
        public const float LokiChance = 0.05f;
        public const float LokiSeconds = 10f;
        public const float ControlCooldown = 30f;
        public const float PolymorphChance = 0.05f;
        public const float PolymorphSeconds = 10f;
        public const float LuckWeight = 0.10f;
        public const int AllSkills = 10;
        public const float EitrCapacity = 0.10f;
        public const float EitrSaving = 0.10f;
        public const float IronHideArmor = 5f;

        /// <summary>Undying: how long you can't be hurt after it saves you.</summary>
        public const float UndyingSeconds = 2f;

        /// <summary>The tier odds (Common, Rare, Epic, Legendary) for the first offers, and from <see cref="LateOddsWave"/> on.</summary>
        public static readonly float[] DefaultOdds = { 55f, 24f, 15.5f, 5.5f };
        public static readonly float[] DefaultLateOdds = { 42.5f, 27f, 19.5f, 11f };

        /// <summary>The wave the late odds are reached by; they move towards them a little every wave before it.</summary>
        public const int LateOddsWave = 20;

        public static readonly Perk[] All = (Perk[])Enum.GetValues(typeof(Perk));

        public static int Count => All.Length;

        public static string Name(Perk perk) => perk switch
        {
            Perk.FirstBlood => "First Blood",
            Perk.LastStand => "Last Stand",
            Perk.Thunderhead => "Thunderhead",
            Perk.Berserker => "Berserker",
            Perk.ThickSkin => "Thick Skin",
            Perk.Hearty => "Hearty",
            Perk.DeepLungs => "Deep Lungs",
            Perk.SecondWind => "Second Wind",
            Perk.Featherweight => "Featherweight",
            Perk.FleetFooted => "Fleet-footed",
            Perk.Bloodthirst => "Bloodthirst",
            Perk.Mending => "Mending",
            Perk.EitrWell => "Eitr Well",
            Perk.Frostbite => "Frostbite",
            Perk.Venom => "Venom",
            Perk.Firebrand => "Firebrand",
            Perk.Thorns => "Thorns",
            Perk.Executioner => "Executioner",
            Perk.ShieldSlam => "Shield Slam",
            Perk.BattleCry => "Battle Cry",
            Perk.ChainLightning => "Chain Lightning",
            Perk.Yeeter => "Yeeter",
            Perk.ValkyrieWings => "Valkyrie Wings",
            Perk.CorpseBlast => "Corpse Blast",
            Perk.SplittingShot => "Splitting Shot",
            Perk.SplitCast => "Split Cast",
            Perk.JotunnsBlood => "Jotunn's Blood",
            Perk.WolfPack => "Wolf Pack",
            Perk.LokisTrick => "Loki's Trick",
            Perk.Undying => "Undying",
            Perk.Bulwark => "Bulwark",
            Perk.Juggernaut => "Juggernaut",
            Perk.Cleave => "Cleave",
            Perk.Deadeye => "Deadeye",
            Perk.Quickdraw => "Quickdraw",
            Perk.PinningShot => "Pinning Shot",
            Perk.Spellweaver => "Spellweaver",
            Perk.ArcaneFlow => "Arcane Flow",
            Perk.SoulSiphon => "Soul Siphon",
            Perk.Polymorph => "Polymorph",
            Perk.Lucky => "Lucky",
            Perk.AllRounder => "All-rounder",
            Perk.SpellSaver => "Spell Saver",
            Perk.IronHide => "Iron Hide",
            Perk.ArcaneReserve => "Arcane Reserve",
            _ => perk.ToString(),
        };

        public static PerkTier Tier(Perk perk) => perk switch
        {
            Perk.Frostbite or Perk.Venom or Perk.Firebrand or Perk.Thorns or Perk.Executioner or Perk.ShieldSlam or Perk.BattleCry
                or Perk.Juggernaut or Perk.Quickdraw or Perk.ArcaneFlow or Perk.FirstBlood or Perk.Yeeter or Perk.Lucky
                => PerkTier.Rare,
            Perk.ChainLightning or Perk.ValkyrieWings or Perk.SplitCast or Perk.JotunnsBlood or Perk.WolfPack
                or Perk.Bloodthirst or Perk.LastStand or Perk.LokisTrick
                or Perk.Cleave or Perk.PinningShot or Perk.SoulSiphon
                => PerkTier.Epic,
            Perk.CorpseBlast or Perk.SplittingShot or Perk.Thunderhead or Perk.Undying or Perk.Polymorph => PerkTier.Legendary,
            _ => PerkTier.Common,
        };

        public static string TierName(PerkTier tier) => tier.ToString();

        /// <summary>How many times it can be taken.</summary>
        public static int Cap(Perk perk) => perk switch
        {
            Perk.Berserker => 5,
            Perk.ThickSkin => 4,
            Perk.Hearty => 5,
            Perk.DeepLungs => 5,
            Perk.SecondWind => 5,
            Perk.Featherweight => 4,
            Perk.FleetFooted => 4,
            Perk.Bloodthirst or Perk.LastStand or Perk.FirstBlood => 2,
            Perk.Thunderhead => 1,
            Perk.Mending => 3,
            Perk.EitrWell => 4,
            Perk.Lucky or Perk.AllRounder => 5,
            Perk.SpellSaver or Perk.ArcaneReserve => 4,
            Perk.IronHide => 4,
            Perk.ValkyrieWings => 2,
            Perk.SplittingShot or Perk.SplitCast => 2,
            Perk.JotunnsBlood => 1,
            Perk.WolfPack => 2,
            Perk.Undying => 1,
            Perk.Bulwark => 4,
            Perk.Juggernaut => 2,
            Perk.Deadeye => 5,
            Perk.Spellweaver => 5,
            Perk.ArcaneFlow => 4,
            _ => 3,
        };

        /// <summary>
        /// The first tier it's offered in: eitr only matters from the Mistlands on, except to a
        /// mage, who has a staff from the first wave.
        /// </summary>
        public static int FirstTier(Perk perk, int path = FighterPaths.None) =>
            (perk is Perk.EitrWell or Perk.SpellSaver or Perk.ArcaneReserve) && path != (int)FighterPath.Mage ? MistlandsTier : 0;

        /// <summary>The path a perk belongs to, which offers it more often; null for one that suits anyone.</summary>
        public static FighterPath? PathOf(Perk perk) => perk switch
        {
            Perk.Berserker or Perk.ThickSkin or Perk.Hearty or Perk.Bloodthirst or Perk.Thorns or Perk.Executioner or
                Perk.ShieldSlam or Perk.BattleCry or Perk.Yeeter or Perk.JotunnsBlood or
                Perk.Bulwark or Perk.Juggernaut or Perk.Cleave or Perk.IronHide => FighterPath.Warrior,
            Perk.Featherweight or Perk.FleetFooted or Perk.Venom or Perk.ValkyrieWings or Perk.SplittingShot or
                Perk.Deadeye or Perk.Quickdraw or Perk.PinningShot => FighterPath.Archer,
            Perk.EitrWell or Perk.Frostbite or Perk.Firebrand or Perk.ChainLightning or Perk.CorpseBlast or Perk.LokisTrick or
                Perk.Spellweaver or Perk.ArcaneFlow or Perk.SoulSiphon or Perk.SplitCast or
                Perk.Polymorph or Perk.SpellSaver or Perk.ArcaneReserve => FighterPath.Mage,
            _ => null,
        };

        /// <summary>A path's very own perk, no use to anyone else: offered only on that path (or to someone with none yet).</summary>
        public static bool PathOnly(Perk perk) => perk == Perk.SplitCast || (perk >= Perk.Bulwark && perk <= Perk.SoulSiphon);

        /// <summary>Whether the perk can be offered in <paramref name="tier"/> to a fighter on <paramref name="path"/>.</summary>
        public static bool OfferedTo(Perk perk, int tier, int path) =>
            tier >= FirstTier(perk, path) &&
            (!PathOnly(perk) || path == FighterPaths.None || PathOf(perk) == (FighterPath)path);

        /// <summary>How likely a perk is to be picked within its tier: a perk of the fighter's path is <see cref="PerkDice.PathWeight"/> times likelier.</summary>
        public static double Weight(Perk perk, PerkDice dice) =>
            dice.Path != FighterPaths.None && PathOf(perk) == (FighterPath)dice.Path ? Math.Max(1f, dice.PathWeight) : 1.0;

        /// <summary>How far Shield Slam reaches at <paramref name="steps"/> steps.</summary>
        public static float SlamRadius(int steps) => ShieldSlamRadius + ShieldSlamRadiusStep * steps;

        /// <summary>What the perk does at <paramref name="steps"/> steps, all of them together.</summary>
        public static string Effect(Perk perk, int steps) => perk switch
        {
            Perk.FirstBlood => $"+{Percent(OpeningDamage * steps)} damage against monsters at 80% health or higher",
            Perk.LastStand => $"take {Percent(LastStandBlock * steps)} less direct monster damage at 35% health or lower",
            Perk.Thunderhead => $"every {ThunderSeconds:0} s your next direct hit adds {Percent(ThunderDamage)} lightning damage",
            Perk.Berserker => $"+{Percent(BerserkerDamage * steps)} damage to the arena's monsters",
            Perk.ThickSkin => $"{Percent(ThickSkinBlock * steps)} less damage from the arena's monsters",
            Perk.Hearty => $"+{HeartyHealth * steps:0} health",
            Perk.DeepLungs => $"+{DeepLungsStamina * steps:0} stamina",
            Perk.SecondWind => $"stamina comes back {Percent(SecondWindRegen * steps)} faster",
            Perk.Featherweight => $"everything costs {Percent(FeatherweightSaving * steps)} less stamina",
            Perk.FleetFooted => $"+{Percent(FleetFootedSpeed * steps)} jog and run speed",
            Perk.Bloodthirst => $"heal {Percent(BloodthirstShare * steps)} of the damage you deal to the arena's monsters",
            Perk.Mending => $"heal {MendingPerSecond * steps:0.#} health a second",
            Perk.EitrWell => $"+{EitrWellEitr * steps:0} eitr",
            Perk.Frostbite => $"your hits deal {Percent(FrostbiteShare * steps)} more as frost, which slows monsters down",
            Perk.Venom => $"your hits deal {Percent(VenomShare * steps)} more as poison, which hurts over time",
            Perk.Firebrand => $"your hits deal {Percent(FirebrandShare * steps)} more as fire, which sets monsters burning",
            Perk.Thorns => $"monsters that hit you take {Percent(ThornsShare * steps)} of the hit back",
            Perk.Executioner => $"+{Percent(ExecutionerDamage * steps)} damage to monsters under {Percent(ExecutionerBelow)} health",
            Perk.ShieldSlam => $"a perfect parry knocks down every monster within {SlamRadius(steps):0.#} m and deals " +
                               $"{Percent(ShieldSlamShare * steps)} of the parried hit",
            Perk.BattleCry => $"your kills give you and fighters within {BattleCryRange:0} m {BattleCryStamina * steps:0} stamina " +
                              $"and +{Percent(BattleCryDamage * steps)} damage for {BattleCrySeconds:0} s",
            Perk.ChainLightning => $"your hits arc to {steps + 1} more monsters nearby, each struck for " +
                                   $"{Percent(ChainShare)} of the hit as lightning",
            Perk.Yeeter => $"{Percent(YeeterChance * steps)} of your hits launch their target into the air (not bosses)",
            Perk.ValkyrieWings => steps == 1 ? "jump once more in the air" : $"jump {steps} more times in the air",
            Perk.CorpseBlast => $"monsters you kill explode, dealing {Percent(CorpseBlastShare * steps)} of their health " +
                                $"to monsters within {CorpseBlastRadius:0} m",
            Perk.SplitCast => $"elemental staff shots split into {1 + steps} at {Percent(SplitCastDamage)} damage each",
            Perk.SplittingShot => $"your arrows and bolts split into {1 + SplitArrows * steps}",
            Perk.JotunnsBlood => $"grow {Percent(GiantScale * steps)} bigger: +{GiantHealth * steps:0} health and " +
                                 $"{Percent(GiantReach * steps)} more reach, but {Percent(GiantSlow * steps)} slower",
            Perk.WolfPack => steps == 1 ? "a tame wolf fights beside you every wave" : $"{steps} tame wolves fight beside you every wave",
            Perk.LokisTrick => $"{Percent(LokiChance * steps)} chance on a direct hit to turn a monster for up to {LokiSeconds:0} s. {ControlCooldown:0} s cooldown per monster. Excludes bosses and the last enemy.",
            Perk.Polymorph => $"{Percent(PolymorphChance * steps)} chance on a direct hit to turn a monster into a chicken for {PolymorphSeconds:0} s; keeps health, {ControlCooldown:0} s cooldown per monster (not bosses)",
            Perk.Lucky => $"+{Percent(LuckWeight * steps)} relative weight for Rare, Epic and Legendary in your future offers",
            Perk.AllRounder => $"+{AllSkills * steps} to all effective skills for this run, even above 100",
            Perk.ArcaneReserve => $"+{Percent(EitrCapacity * steps)} maximum eitr, including food and Eitr Well",
            Perk.SpellSaver => $"everything costs {Percent(EitrSaving * steps)} less eitr",
            Perk.IronHide => $"+{IronHideArmor * steps:0} armor",
            Perk.Undying => $"once per wave, survive at 1 HP, cleanse damaging effects and gain {UndyingSeconds:0} s of immunity",
            Perk.Bulwark => $"blocking costs {Percent(Math.Min(0.9f, BulwarkSaving * steps))} less stamina",
            Perk.Juggernaut => $"monsters' hits stagger you and knock you back {Percent(Math.Min(0.9f, JuggernautShare * steps))} less",
            Perk.Cleave => $"your melee hits also strike every other monster within {CleaveRadius:0} m of the one you hit, " +
                           $"for {Percent(CleaveShare * steps)} of the hit",
            Perk.Deadeye => $"+{Percent(DeadeyeDamage * steps)} damage with bows and crossbows",
            Perk.Quickdraw => $"bows draw {Percent(QuickdrawSpeed * steps)} faster",
            Perk.PinningShot => $"your arrows and bolts stagger {Percent(PinStagger * steps)} harder and deal " +
                                $"{Percent(PinFrost * steps)} more as frost, which slows monsters down",
            Perk.Spellweaver => $"+{Percent(SpellweaverDamage * steps)} damage with staves",
            Perk.ArcaneFlow => $"eitr comes back {Percent(ArcaneFlowRegen * steps)} faster",
            Perk.SoulSiphon => $"your staves' hits give you back {Percent(SiphonShare * steps)} of their damage as eitr",
            _ => "",
        };

        /// <summary>"1 perk pick", "3 perk picks".</summary>
        public static string Picks(int count) => count == 1 ? "1 perk pick" : $"{count} perk picks";

        /// <summary>"Berserker II".</summary>
        public static string Title(Perk perk, int steps) => steps <= 0 ? Name(perk) : $"{Name(perk)} {Roman(steps)}";

        public static string Roman(int n) => n switch
        {
            1 => "I",
            2 => "II",
            3 => "III",
            4 => "IV",
            5 => "V",
            6 => "VI",
            _ => n.ToString(),
        };

        /// <summary>A perk by name, ignoring case, spaces, dashes and apostrophes: "thickskin", "Fleet-footed", "lokis trick".</summary>
        public static bool TryParse(string text, out Perk perk)
        {
            string key = Squash(text);
            foreach (Perk p in All)
            {
                if (Squash(Name(p)) != key && Squash(p.ToString()) != key) continue;
                perk = p;
                return true;
            }

            perk = default;
            return false;
        }

        /// <summary>"Berserker II · Hearty I", or "none".</summary>
        public static string List(IList<int> steps)
        {
            var parts = new List<string>();
            foreach (Perk p in All)
            {
                int n = (int)p < steps.Count ? steps[(int)p] : 0;
                if (n > 0) parts.Add(Title(p, n));
            }

            return parts.Count == 0 ? "none" : string.Join(" · ", parts.ToArray());
        }

        // ---- Tier odds

        /// <summary>
        /// The tier odds for an offer made before <paramref name="wave"/>: <paramref name="first"/>
        /// at wave 1, moving evenly towards <paramref name="late"/>, reached at <see cref="LateOddsWave"/>.
        /// </summary>
        public static float[] OddsFor(int wave, float[] first, float[] late)
        {
            first ??= DefaultOdds;
            late ??= first;
            float t = Math.Max(0f, Math.Min(1f, (wave - 1) / (float)(LateOddsWave - 1)));
            var odds = new float[TierCount];
            for (int i = 0; i < TierCount; i++)
            {
                float a = i < first.Length ? first[i] : 0f;
                float b = i < late.Length ? late[i] : 0f;
                odds[i] = Math.Max(0f, a + (b - a) * t);
            }

            return odds;
        }

        /// <summary>Luck increases non-Common weights relatively, before the challenge tier boost. Never mutates config odds.</summary>
        public static float[] WithLuck(float[] odds, int steps)
        {
            var result = Weights(odds, false);
            float factor = 1f + Math.Max(0, Math.Min(Cap(Perk.Lucky), steps)) * LuckWeight;
            for (int i = 1; i < TierCount; i++) result[i] *= factor;
            return result;
        }

        public static bool IsLegacyOdds(string text, bool late) => TryParseOdds(text, out float[] odds) &&
            (odds.SequenceEqual(late ? new[] { 20f, 30f, 30f, 20f } : new[] { 35f, 30f, 25f, 10f }) ||
             odds.SequenceEqual(late ? new[] { 65f, 24f, 9f, 2f } : new[] { 75f, 18f, 6f, 1f }));

        /// <summary>Four odds, Common to Legendary, as the config writes them: "35, 30, 25, 10". Any scale; they're shares of their sum.</summary>
        public static bool TryParseOdds(string text, out float[] odds)
        {
            odds = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string[] parts = text.Split(new[] { ',', ';', '/', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != TierCount) return false;

            var parsed = new float[TierCount];
            for (int i = 0; i < TierCount; i++)
            {
                string part = parts[i].TrimEnd('%');
                if (!float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed[i]) || parsed[i] < 0f ||
                    float.IsNaN(parsed[i]) || float.IsInfinity(parsed[i]))
                {
                    return false;
                }
            }

            if (parsed.Sum() <= 0f) return false;
            odds = parsed;
            return true;
        }

        /// <summary>"Common 35% · Rare 30% · Epic 25% · Legendary 10%".</summary>
        public static string OddsText(float[] odds)
        {
            float sum = odds.Take(TierCount).Sum();
            if (sum <= 0f) return "none";
            return string.Join(" · ", Enumerable.Range(0, TierCount)
                .Select(i => $"{TierName((PerkTier)i)} {odds[i] / sum * 100f:0.#}%").ToArray());
        }

        /// <summary>The weight of each tier for one card. A boosted card (a curse challenge's pick) is a tier better: no Commons.</summary>
        public static float[] Weights(float[] odds, bool boosted)
        {
            var w = new float[TierCount];
            for (int i = 0; i < TierCount; i++) w[i] = odds != null && i < odds.Length ? Math.Max(0f, odds[i]) : 0f;
            return boosted ? new[] { 0f, w[0], w[1], w[2] + w[3] } : w;
        }

        /// <summary>
        /// The tier of one card, out of the tiers <paramref name="pool"/> still has. A tier with
        /// nothing left to offer gives its share to the others. A boosted card stays Rare or better
        /// while any of those are left.
        /// </summary>
        public static PerkTier RollTier(float[] odds, bool boosted, ICollection<Perk> pool, Random rng)
        {
            var has = new bool[TierCount];
            foreach (Perk p in pool) has[(int)Tier(p)] = true;

            float[] w = Weights(odds, boosted);
            float total = 0f;
            for (int i = 0; i < TierCount; i++)
            {
                if (has[i]) total += w[i];
            }

            if (total <= 0f)
            {
                // No odds for what's left: any tier still there (Rare or better, for a boosted card).
                List<int> left = Enumerable.Range(0, TierCount).Where(i => has[i] && (!boosted || i > 0)).ToList();
                if (left.Count == 0) left = Enumerable.Range(0, TierCount).Where(i => has[i]).ToList();
                return left.Count == 0 ? PerkTier.Common : (PerkTier)left[rng.Next(left.Count)];
            }

            double roll = rng.NextDouble() * total;
            int last = 0;
            for (int i = 0; i < TierCount; i++)
            {
                if (!has[i] || w[i] <= 0f) continue;
                last = i;
                roll -= w[i];
                if (roll < 0) return (PerkTier)i;
            }

            return (PerkTier)last;
        }

        private static string Percent(float share) => $"{Math.Round(share * 100f):0}%";

        private static string Squash(string text) =>
            new string((text ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
    }

    /// <summary>
    /// One fighter's perks, kept by the host: what they have, the picks they've earned and not
    /// spent, and the perks on offer to them. An offer has an id, so a pick made from one that has
    /// since changed (a double click, a late message) is turned down. An offer stays until it's
    /// picked from, so waiting a wave doesn't bring a better one.
    ///
    /// Some picks are boosted (the curse challenge's): their offers come a tier better. They're
    /// offered first.
    /// </summary>
    internal sealed class PerkSheet
    {
        private readonly int[] steps = new int[GauntletPerks.Count];
        private readonly List<Perk> offer = new List<Perk>();

        /// <summary>Picks earned and not spent yet, boosted ones included.</summary>
        public int Picks { get; private set; }

        /// <summary>The boosted picks among <see cref="Picks"/>.</summary>
        public int BoostedPicks { get; private set; }

        /// <summary>The offer's id; 0 while nothing is on offer.</summary>
        public int OfferId { get; private set; }

        /// <summary>The offer on show was rolled for a boosted pick.</summary>
        public bool OfferBoosted { get; private set; }

        public IReadOnlyList<Perk> Offer => offer;

        public int Steps(Perk perk) => steps[(int)perk];

        /// <summary>Every perk's steps, by its number.</summary>
        public int[] AllSteps => (int[])steps.Clone();

        /// <summary>Steps taken in all.</summary>
        public int Taken => steps.Sum();

        /// <summary>Whether the perk can still be offered: under its cap, its tier has come, and it's for this fighter's path.</summary>
        public bool CanTake(Perk perk, int tier, int path = FighterPaths.None) =>
            steps[(int)perk] < GauntletPerks.Cap(perk) && GauntletPerks.OfferedTo(perk, tier, path);

        /// <summary>More picks, <paramref name="boosted"/> of them on top of <paramref name="picks"/>. One who had none gets an offer.</summary>
        public void Grant(int picks, int boosted, PerkDice dice)
        {
            picks = Math.Max(0, picks);
            boosted = Math.Max(0, boosted);
            if (picks + boosted <= 0) return;
            Picks += picks + boosted;
            BoostedPicks += boosted;
            if (offer.Count == 0) Roll(dice);
        }

        /// <summary>A step of a perk, outright, for testing (<c>arena perk give</c>). Not past its cap. The offer stays.</summary>
        public bool Give(Perk perk)
        {
            if (steps[(int)perk] >= GauntletPerks.Cap(perk)) return false;
            steps[(int)perk]++;
            return true;
        }

        /// <summary>
        /// Takes the perk in <paramref name="slot"/> of the offer the fighter was shown. With picks
        /// left, a new offer comes at once. Nothing happens for an offer that's gone, an empty slot
        /// or no picks.
        /// </summary>
        public bool Take(int offerId, int slot, PerkDice dice, out Perk taken)
        {
            taken = default;
            if (Picks <= 0 || offerId == 0 || offerId != OfferId || slot < 0 || slot >= offer.Count) return false;
            Perk perk = offer[slot];
            if (steps[(int)perk] >= GauntletPerks.Cap(perk)) return false;

            steps[(int)perk]++;
            Picks--;
            if (OfferBoosted && BoostedPicks > 0) BoostedPicks--;
            BoostedPicks = Math.Min(BoostedPicks, Picks);
            taken = perk;
            offer.Clear();
            OfferId = 0;
            OfferBoosted = false;
            if (Picks > 0) Roll(dice);
            return true;
        }

        /// <summary>
        /// A new offer: up to three different perks this fighter can still take, each card's tier
        /// rolled with the dice's odds, and within it the fighter's own path's perks likelier. None
        /// once they're all capped.
        /// </summary>
        public void Roll(PerkDice dice)
        {
            offer.Clear();
            OfferBoosted = BoostedPicks > 0;
            List<Perk> pool = GauntletPerks.All.Where(p => CanTake(p, dice.Tier, dice.Path)).ToList();
            float[] odds = GauntletPerks.WithLuck(dice.Odds, Steps(Perk.Lucky));
            while (offer.Count < GauntletPerks.OfferSize && pool.Count > 0)
            {
                PerkTier tier = GauntletPerks.RollTier(odds, OfferBoosted, pool, dice.Rng);
                List<Perk> inTier = pool.Where(p => GauntletPerks.Tier(p) == tier).ToList();
                Perk pick = PickWeighted(inTier, dice);
                offer.Add(pick);
                pool.Remove(pick);
            }

            OfferId = offer.Count > 0 ? dice.NextId() : 0;
            if (offer.Count == 0) OfferBoosted = false;
        }

        private static Perk PickWeighted(List<Perk> perks, PerkDice dice)
        {
            double total = perks.Sum(p => GauntletPerks.Weight(p, dice));
            double roll = dice.Rng.NextDouble() * total;
            foreach (Perk p in perks)
            {
                roll -= GauntletPerks.Weight(p, dice);
                if (roll < 0) return p;
            }

            return perks[perks.Count - 1];
        }

        /// <summary>
        /// The fighter has just chosen their path: an offer on show now is rolled again, so it
        /// leans their way too. Nothing for one with no offer.
        /// </summary>
        public void Reroll(PerkDice dice)
        {
            if (offer.Count > 0 || Picks > 0) Roll(dice);
        }

        public void Clear()
        {
            Array.Clear(steps, 0, steps.Length);
            offer.Clear();
            Picks = 0;
            BoostedPicks = 0;
            OfferId = 0;
            OfferBoosted = false;
        }
    }
}
