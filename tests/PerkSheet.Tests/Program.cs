using ValhallaGauntlet.Run;

int assertions = 0;
void Check(bool value, string scenario)
{
    if (!value) throw new Exception(scenario);
    assertions++;
}

var rng = new Random(7);
int sequence = 0;
int NextId() => ++sequence;
const int Meadows = 0;
const int Mistlands = GauntletPerks.MistlandsTier;
PerkDice Dice(int tier, float[] odds = null) => new PerkDice { Tier = tier, Odds = odds ?? GauntletPerks.DefaultOdds, Rng = rng, NextId = NextId };
var meadows = Dice(Meadows);
var mistlands = Dice(Mistlands);

var sheet = new PerkSheet();
Check(sheet.Picks == 0 && sheet.OfferId == 0 && sheet.Offer.Count == 0, "A new sheet has nothing");
Check(!sheet.Take(0, 0, meadows, out _), "Nothing to take without an offer");

sheet.Grant(0, 0, meadows);
Check(sheet.Picks == 0 && sheet.OfferId == 0, "Granting nothing makes no offer");

sheet.Grant(2, 0, meadows);
Check(sheet.Picks == 2 && sheet.Offer.Count == GauntletPerks.OfferSize, "Picks come with an offer of three");
Check(sheet.Offer.Distinct().Count() == sheet.Offer.Count, "An offer has no perk twice");
Check(!sheet.Offer.Contains(Perk.EitrWell), "Eitr Well isn't offered before the Mistlands");
Check(!sheet.OfferBoosted, "Plain picks make a plain offer");
int first = sheet.OfferId;
Check(first != 0, "An offer has an id");

sheet.Grant(1, 0, meadows);
Check(sheet.Picks == 3 && sheet.OfferId == first, "More picks keep the offer that's up");

Check(!sheet.Take(first + 99, 0, meadows, out _), "A stale offer id is turned down");
Check(!sheet.Take(first, 3, meadows, out _), "A slot past the offer is turned down");
Check(!sheet.Take(first, -1, meadows, out _), "A negative slot is turned down");
Check(sheet.Picks == 3, "Turned-down picks cost nothing");

Perk wanted = sheet.Offer[1];
Check(sheet.Take(first, 1, meadows, out Perk got) && got == wanted, "Taking a slot gives that perk");
Check(sheet.Steps(wanted) == 1 && sheet.Picks == 2 && sheet.Taken == 1, "A pick adds a step and spends a pick");
Check(sheet.OfferId != 0 && sheet.OfferId != first, "With picks left, a new offer comes at once");
Check(!sheet.Take(first, 0, meadows, out _), "The old offer can't be used twice (double click)");

int second = sheet.OfferId;
Check(sheet.Take(second, 0, meadows, out _), "The new offer works");
Check(sheet.Take(sheet.OfferId, 2, meadows, out _), "The last pick works");
Check(sheet.Picks == 0 && sheet.OfferId == 0 && sheet.Offer.Count == 0, "No picks left, no offer");
Check(sheet.Taken == 3, "Three steps taken in all");

// Caps: take everything a Meadows run can, and the offers run dry.
var full = new PerkSheet();
int meadowsSteps = GauntletPerks.All.Where(p => GauntletPerks.FirstTier(p) <= Meadows).Sum(GauntletPerks.Cap);
full.Grant(meadowsSteps + 5, 0, meadows);
int taken = 0;
while (full.OfferId != 0)
{
    Check(full.Offer.All(p => full.Steps(p) < GauntletPerks.Cap(p)), "Capped perks are never offered");
    Check(full.Offer.Distinct().Count() == full.Offer.Count, "No perk twice in an offer, however few are left");
    Check(full.Take(full.OfferId, rng.Next(full.Offer.Count), meadows, out _), "Every offer can be taken from");
    taken++;
    if (taken > 500) break;
}
Check(taken == meadowsSteps, "Every perk can be taken up to its cap");
Check(GauntletPerks.All.Where(p => GauntletPerks.FirstTier(p) <= Meadows).All(p => full.Steps(p) == GauntletPerks.Cap(p)), "All capped");
Check(full.Picks == 5 && full.OfferId == 0, "Spare picks stay when nothing's left to offer");

// The Mistlands open Eitr Well.
full.Roll(mistlands);
Check(full.Offer.Count == 3 && full.Offer.All(p => GauntletPerks.FirstTier(p) == Mistlands), "Mistlands offers mage Commons from the newly unlocked pool");
Check(full.CanTake(Perk.EitrWell, Mistlands) && full.Take(full.OfferId, 0, mistlands, out _), "Eitr Well unlocks and the mage offer can be taken");

// Clearing.
full.Clear();
Check(full.Taken == 0 && full.Picks == 0 && full.BoostedPicks == 0 && full.OfferId == 0, "Clear empties the sheet");

// ---- Tiers

foreach (PerkTier t in Enum.GetValues<PerkTier>())
{
    Check(GauntletPerks.All.Any(p => GauntletPerks.Tier(p) == t), $"{t} has perks");
}
Check(GauntletPerks.Count == 45 && (int)Perk.SplitCast == 41, "Split Cast appends to the network perk list");
Check(GauntletPerks.Cap(Perk.SplitCast) == 2 && GauntletPerks.Tier(Perk.SplitCast) == PerkTier.Epic &&
      GauntletPerks.Effect(Perk.SplitCast, 1).Contains("2 at 75%") &&
      GauntletPerks.Effect(Perk.SplitCast, 2).Contains("3 at 75%"), "Two levels of Split Cast");
Check(Enumerable.Range(0, 2).Select(i => GauntletPerks.CastAngle(1, i)).SequenceEqual(new[] { -3f, 3f }), "Rank I fans equally");
Check(Enumerable.Range(0, 3).Select(i => GauntletPerks.CastAngle(2, i)).SequenceEqual(new[] { -6f, 0f, 6f }), "Rank II retains a central shot");
foreach (var path in FighterPaths.All)
    Check(GauntletPerks.OfferedTo(Perk.SplitCast, Meadows, (int)path) == (path == FighterPath.Mage), "Only mages get Split Cast");
Check(GauntletUltimates.All.Length == 17, "All ultimates available");
foreach (var ult in GauntletUltimates.All)
{
    Check(GauntletUltimates.TryParse(GauntletUltimates.Name(ult), out var chosen) && chosen == ult, "Ultimate names round trip");
    Check(GauntletUltimates.Effect(ult, default).Length > 0, "Ultimate has a description");
}
Check(GauntletUltimates.FlingMarkSeconds < GauntletUltimates.MarkSeconds, "Dedicated mark lasts longer than displacement marks");
Check(GauntletUltimates.BindSeconds > GauntletUltimates.FreezeSeconds, "Single-target binding outlasts mass freeze");
Check((int)Perk.FirstBlood == 42 && (int)Perk.Thunderhead == 44, "Append only");
Check(GauntletPerks.OpeningBonus(2, .8f) == .4f && GauntletPerks.OpeningBonus(2, .79f) == 0 &&
      GauntletPerks.StandBonus(2, .35f) == .3f && GauntletPerks.StandBonus(1, .36f) == 0, "Health thresholds");
Check(GauntletPerks.Tier(Perk.Bloodthirst) == PerkTier.Epic && GauntletPerks.Cap(Perk.Bloodthirst) == 2 &&
      GauntletPerks.Tier(Perk.SplittingShot) == PerkTier.Legendary && GauntletPerks.Tier(Perk.Yeeter) == PerkTier.Rare,
      "Sustain and multiplicative damage cost rarer picks");
Check(GauntletPerks.Tier(Perk.Frostbite) == PerkTier.Rare && GauntletPerks.Tier(Perk.ChainLightning) == PerkTier.Epic &&
      GauntletPerks.Tier(Perk.Undying) == PerkTier.Legendary, "Tiers as planned");

// Ranks follow the wave, including late starts, early test grants and custom pacing.
UltimatePower Power(int wave) => new(wave, 10, 3);
Check(Power(1).Rank == 1 && Power(9).Rank == 1, "No negative rank before the unlock");
Check(new UltimatePower(8, 5, 4).Rank == 1 && new UltimatePower(9, 5, 4).Rank == 2, "Custom unlock and wave interval");
Check(new UltimatePower(6, 1, 1).Rank == 6, "One wave per tier");
Check(Power(int.MaxValue).Rank == UltimatePower.MaxRank, "Endless waves cap the upgrades");

for (int rank = 1; rank <= UltimatePower.MaxRank; rank++)
{
    int wave = 10 + 3 * (rank - 1);
    UltimatePower now = Power(wave);
    Check(now.Rank == rank && Power(wave + 2).Rank == rank, $"Rank {rank} lasts three waves");
    Check(now.EinherjarLevel == (rank <= 2 ? 2 : 3), "Draugr stop at two stars");
    Check(now.BossFreezeSeconds * 2 == now.FreezeSeconds && now.FreezeSeconds < GauntletUltimates.BindSeconds,
        "Boss thaw and separation of chains and ice");
    Check(now.FlingMarkSeconds < GauntletUltimates.MarkSeconds, "Ravens always outlast displacement marks");
    Check(now.ValkyrieSeconds == (19 + rank) / 2f, "Half the old flight at every rank");
    Check(now.MarkCount == 3 + (rank - 1) / 2 && now.AmbushCount == 4 + (rank - 1) / 2,
        "Target counts grow every second rank");
    foreach (var ult in GauntletUltimates.All.Where(ult => !GauntletUltimates.Scales(ult)))
        Check(GauntletUltimates.Effect(ult, now) == GauntletUltimates.Effect(ult, Power(10)), $"{ult} stays at base strength");
    Check(now.ThorShare == .12f && now.ThorBossShare == .04f && now.AmbushBossShare == .08f, "Health shares stay fixed");
}
var peak = Power(25);
Check(GauntletUltimates.All.Count(GauntletUltimates.Scales) == 5, "Only five powers still grow");
foreach (var ult in GauntletUltimates.All)
    Check(GauntletUltimates.Scales(ult) == (GauntletUltimates.Effect(ult, peak) != GauntletUltimates.Effect(ult, Power(10))),
        $"Rank label matches actual scaling for {ult}");
Check(peak.EinherjarHealth == 1275 && peak.EinherjarDamage == 2.5f && GauntletUltimates.EinherjarCount == 4, "Capped summons");
Check(peak.AmbushCount == 6 && peak.MarkCount == 5 && peak.SurtrRadius == 11f, "Utility caps");
Check(peak.TrollSeconds == 10f && peak.HelGraceSeconds == 8f && peak.UnbindSeconds == 30f, "Protection caps");
Check(peak.ValkyrieSeconds == 12.5f && Power(int.MaxValue).ValkyrieSeconds == 12.5f, "Endless flight cap");

var primary = new UltimateSheet();
var secondary = new UltimateSheet();
primary.Give(Ultimate.LokisAmbush);
secondary.OfferPath((int)FighterPath.Archer, false, 7, NextId, primary.Chosen);
Check(!secondary.Offer.Contains(Ultimate.LokisAmbush) && secondary.Offer.Count == 4, "Unique second choices");
Check(!secondary.Take(secondary.OfferId + 1, 0, out _) && secondary.Take(secondary.OfferId, 0, out _), "Second offer validates its id");
primary.UsedWave = 20;
Check(!secondary.UsedIn(20) && primary.UsedIn(20), "Separate casts");
secondary.UsedWave = 20;
Check(!secondary.UsedIn(21) && !primary.UsedIn(21), "Both recharge");

// Odds move from the first to the late ones by wave 20, and stay.
float[] at1 = GauntletPerks.OddsFor(1, GauntletPerks.DefaultOdds, GauntletPerks.DefaultLateOdds);
float[] at20 = GauntletPerks.OddsFor(GauntletPerks.LateOddsWave, GauntletPerks.DefaultOdds, GauntletPerks.DefaultLateOdds);
float[] at40 = GauntletPerks.OddsFor(40, GauntletPerks.DefaultOdds, GauntletPerks.DefaultLateOdds);
float[] at10 = GauntletPerks.OddsFor(10, GauntletPerks.DefaultOdds, GauntletPerks.DefaultLateOdds);
Check(at1.SequenceEqual(GauntletPerks.DefaultOdds), "Wave 1 has the first odds");
Check(at20.SequenceEqual(GauntletPerks.DefaultLateOdds) && at40.SequenceEqual(GauntletPerks.DefaultLateOdds), "Wave 20 on has the late odds");
Check(at10[3] > at1[3] && at10[3] < at20[3] && at10[0] < at1[0], "Halfway, Legendary is up and Common down");

// Each default is exactly halfway between 0.16 and the first 0.17 playtest.
Check(at1.SequenceEqual(new[] { 55f, 24f, 15.5f, 5.5f }), "Initial odds match the requested midpoint");
Check(at20.SequenceEqual(new[] { 42.5f, 27f, 19.5f, 11f }), "Late odds match the requested midpoint");
Check(at1.Sum() == 100f && at20.Sum() == 100f, "Both default tables sum to 100");
Check(GauntletPerks.IsLegacyOdds("75,18,6,1", false) && GauntletPerks.IsLegacyOdds("65,24,9,2", true),
    "First playtest defaults also migrate");
Check(!GauntletPerks.IsLegacyOdds("55,24,15.5,5.5", false) &&
      !GauntletPerks.IsLegacyOdds("42.5,27,19.5,11", true), "Midpoint defaults need no further migration");

// Parsing the config's odds.
Check(GauntletPerks.TryParseOdds("35, 30, 25, 10", out float[] parsed) && parsed.SequenceEqual(new[] { 35f, 30f, 25f, 10f }), "Odds parse");
Check(GauntletPerks.TryParseOdds("1/1/1/1", out _) && GauntletPerks.TryParseOdds("0.5 0.3 0.15 0.05", out _), "Odds parse with other separators");
Check(GauntletPerks.TryParseOdds("40%, 30%, 20%, 10%", out _), "Odds parse with percent signs");
Check(!GauntletPerks.TryParseOdds("35, 30, 25", out _), "Three numbers don't parse");
Check(!GauntletPerks.TryParseOdds("35, -30, 25, 10", out _), "Negative odds don't parse");
Check(!GauntletPerks.TryParseOdds("0, 0, 0, 0", out _), "All zero doesn't parse");
Check(!GauntletPerks.TryParseOdds("lots", out _) && !GauntletPerks.TryParseOdds("", out _), "Nonsense doesn't parse");
Check(GauntletPerks.OddsText(GauntletPerks.DefaultOdds) == "Common 55% · Rare 24% · Epic 15.5% · Legendary 5.5%", "Odds read out");

// Tiers come out at their odds (each card, while every tier has perks to offer).
var everyPerk = GauntletPerks.All.ToList();
var counts = new int[GauntletPerks.TierCount];
const int rolls = 40000;
for (int i = 0; i < rolls; i++) counts[(int)GauntletPerks.RollTier(GauntletPerks.DefaultOdds, false, everyPerk, rng)]++;
for (int i = 0; i < GauntletPerks.TierCount; i++)
{
    float share = counts[i] / (float)rolls * 100f;
    Check(Math.Abs(share - GauntletPerks.DefaultOdds[i]) < 1.5f, $"{(PerkTier)i} comes up {GauntletPerks.DefaultOdds[i]}% of the time (saw {share:0.0}%)");
}

// A boosted card is a tier better: no Commons, Legendary at Epic's and Legendary's odds together.
Array.Clear(counts);
for (int i = 0; i < rolls; i++) counts[(int)GauntletPerks.RollTier(GauntletPerks.DefaultOdds, true, everyPerk, rng)]++;
Check(counts[0] == 0, "A boosted card is never Common");
Check(Math.Abs(counts[3] / (float)rolls * 100f - 21f) < 1.5f, "A boosted card is Legendary 21% of the time");

// A tier with nothing left gives way.
var commonsOnly = GauntletPerks.All.Where(p => GauntletPerks.Tier(p) == PerkTier.Common).ToList();
Check(Enumerable.Range(0, 200).All(_ => GauntletPerks.RollTier(GauntletPerks.DefaultOdds, false, commonsOnly, rng) == PerkTier.Common),
    "With only Commons left, the card is Common");
Check(GauntletPerks.RollTier(GauntletPerks.DefaultOdds, true, commonsOnly, rng) == PerkTier.Common, "Even a boosted one, if that's all there is");
var noLegends = GauntletPerks.All.Where(p => GauntletPerks.Tier(p) != PerkTier.Legendary).ToList();
Check(Enumerable.Range(0, 500).All(_ => GauntletPerks.RollTier(GauntletPerks.DefaultOdds, false, noLegends, rng) != PerkTier.Legendary),
    "Capped Legendaries are never rolled");
Check(GauntletPerks.RollTier(new[] { 1f, 0f, 0f, 0f }, false, noLegends.Where(p => GauntletPerks.Tier(p) == PerkTier.Epic).ToList(), rng) == PerkTier.Epic,
    "A pool with only unweighted tiers still gives a card");

// Only-Legendary odds give Legendary cards while there are any, then the rest.
var legendOdds = Dice(Meadows, new[] { 0f, 0f, 0f, 1f });
var lucky = new PerkSheet();
lucky.Grant(1, 0, legendOdds);
Check(lucky.Offer.Count == 3, "An offer has three cards even when one tier is short of perks");
Check(lucky.Offer.Count(p => GauntletPerks.Tier(p) == PerkTier.Legendary) == 3, "All three Legendaries are offered");

// Boosted picks: offered first, a tier better, and spent with the offer they made.
var boosted = new PerkSheet();
boosted.Grant(1, 1, meadows);
Check(boosted.Picks == 2 && boosted.BoostedPicks == 1 && boosted.OfferBoosted, "A boosted pick makes the first offer");
Check(boosted.Offer.All(p => GauntletPerks.Tier(p) != PerkTier.Common), "A boosted offer has no Commons");
Check(boosted.Take(boosted.OfferId, 0, meadows, out _), "A boosted offer can be taken from");
Check(boosted.BoostedPicks == 0 && boosted.Picks == 1 && !boosted.OfferBoosted, "Then the plain pick's offer comes");
Check(boosted.Take(boosted.OfferId, 0, meadows, out _) && boosted.Picks == 0, "And the plain pick is spent");

var later = new PerkSheet();
later.Grant(1, 0, meadows);
int plainOffer = later.OfferId;
later.Grant(0, 1, meadows);
Check(later.OfferId == plainOffer && !later.OfferBoosted && later.BoostedPicks == 1, "A boosted pick doesn't replace the offer that's up");
Check(later.Take(plainOffer, 0, meadows, out _) && later.OfferBoosted && later.BoostedPicks == 1, "The next offer is the boosted one");

// Names and text.
Check(GauntletPerks.TryParse("thick skin", out Perk thick) && thick == Perk.ThickSkin, "Names parse with spaces");
Check(GauntletPerks.TryParse("Fleet-footed", out Perk fleet) && fleet == Perk.FleetFooted, "Names parse with dashes");
Check(GauntletPerks.TryParse("lokis trick", out Perk loki) && loki == Perk.LokisTrick, "Names parse without apostrophes");
Check(GauntletPerks.TryParse("Jotunn's Blood", out Perk giant) && giant == Perk.JotunnsBlood, "Names parse with apostrophes");
Check(!GauntletPerks.TryParse("wings", out _), "Unknown names don't parse");
Check(GauntletPerks.Title(Perk.Berserker, 2) == "Berserker II", "Titles use roman numerals");
Check(GauntletPerks.Effect(Perk.Berserker, 3) == "+30% damage to the arena's monsters", "Effects add up the steps");
Check(GauntletPerks.Effect(Perk.SplittingShot, 2) == "your arrows and bolts split into 5", "Splitting Shot counts its arrows");
Check(GauntletPerks.Effect(Perk.ChainLightning, 1).StartsWith("your hits arc to 2 more monsters"), "Chain Lightning counts its arcs");
Check(GauntletPerks.Cap(Perk.Undying) == 1 && GauntletPerks.Effect(Perk.Undying, 1).Contains("cleanse"), "One cleansing save");
Check(GauntletPerks.Picks(1) == "1 perk pick" && GauntletPerks.Picks(2) == "2 perk picks", "Picks are counted in words");
Check(GauntletPerks.List(new int[GauntletPerks.Count]) == "none", "No perks reads as none");
var some = new int[GauntletPerks.Count];
some[(int)Perk.Hearty] = 2;
some[(int)Perk.Berserker] = 1;
some[(int)Perk.WolfPack] = 1;
Check(GauntletPerks.List(some) == "Berserker I · Hearty II · Wolf Pack I", "The list goes in perk order");
Check(GauntletPerks.All.All(p => GauntletPerks.Effect(p, 1).Length > 0 && GauntletPerks.Cap(p) >= 1), "Every perk has text and a cap");
Check(GauntletPerks.All.Select(GauntletPerks.Name).Distinct().Count() == GauntletPerks.Count, "Every perk has its own name");

// Cooldowns are shared by target, are not extended by rejected hits, and survive object-id replacement.
var cooldown = new PerkCooldown<object>();
object monster = new object(), other = new object();
Check(cooldown.TryStart(monster, 100f, 30f), "First proc starts the cooldown");
Check(!cooldown.TryStart(monster, 100f, 30f), "Another player cannot proc simultaneously");
Check(!cooldown.TryStart(monster, 110f, 30f), "The charm ending does not reset the cooldown");
Check(!cooldown.TryStart(monster, 129.999f, 30f), "Still blocked just before 30 seconds");
Check(cooldown.TryStart(other, 110f, 30f), "Different monsters have independent cooldowns");
Check(cooldown.TryStart(monster, 130f, 30f), "Rejected attempts did not extend the deadline");
Check(!cooldown.Ready(monster, 131f), "A new proc starts its own cooldown");
cooldown.Clear();
Check(cooldown.Ready(monster, 0f), "Next wave/run clears cooldowns");
Check((int)Perk.LokisTrick == 24 && (int)Perk.Undying == 25 && (int)Perk.Bulwark == 26 && (int)Perk.SoulSiphon == 34 &&
      (int)Perk.Polymorph == 35 && (int)Perk.ArcaneReserve == 40,
    "Old network perk numbers are unchanged; the playtest perks come after the path perks");
Check(new[] { Perk.Polymorph, Perk.Lucky, Perk.AllRounder, Perk.SpellSaver, Perk.IronHide, Perk.ArcaneReserve }.All(p => !GauntletPerks.PathOnly(p)),
    "The playtest perks are offered on every path");
Check(GauntletPerks.PathOnly(Perk.ArcaneFlow) && GauntletPerks.PathOf(Perk.ArcaneFlow) == FighterPath.Mage,
    "Arcane Flow stays the mage's own");
Check(GauntletPerks.LokiChance == 0.05f && GauntletPerks.PolymorphChance == 0.05f && GauntletPerks.ControlCooldown == 30f,
    "Both control perks are 5% per stack with a 30-second cooldown");
Check(GauntletPerks.PolymorphSeconds == 10f && GauntletPerks.Tier(Perk.Polymorph) == PerkTier.Legendary,
    "Polymorph is a 10-second legendary");
foreach (Perk mage in new[] { Perk.EitrWell, Perk.SpellSaver, Perk.ArcaneReserve })
{
    Check(!new PerkSheet().CanTake(mage, Meadows) && new PerkSheet().CanTake(mage, Mistlands),
        "Eitr perk starts when eitr equipment is available");
    Check(GauntletPerks.OfferedTo(mage, Meadows, (int)FighterPath.Mage), "A mage, with a staff from wave 1, gets eitr perks from the start");
}

// Luck preserves custom odds, is relative (not percentage points), and affects only its owner.
float[] baseOdds = (float[])GauntletPerks.DefaultOdds.Clone();
Check(GauntletPerks.WithLuck(baseOdds, 0).SequenceEqual(baseOdds), "Zero luck preserves odds");
float[] luckOdds = GauntletPerks.WithLuck(baseOdds, 5);
Check(baseOdds.SequenceEqual(GauntletPerks.DefaultOdds), "Luck never mutates shared config/dice");
Check(luckOdds.SequenceEqual(new[] { 55f, 36f, 23.25f, 8.25f }), "Five stacks add 50% relative rare-tier weights");
Check(GauntletPerks.WithLuck(baseOdds, 999).SequenceEqual(luckOdds), "Luck respects its cap");
Check(GauntletPerks.WithLuck(new[] { 100f, 0f, 0f, 0f }, 5)[3] == 0, "Luck respects a disabled tier");
Check(GauntletPerks.IsLegacyOdds("35,30,25,10", false) && GauntletPerks.IsLegacyOdds("20 30 30 20", true),
    "Old defaults are recognized for migration");
Check(!GauntletPerks.IsLegacyOdds("70,20,9,1", false) && !GauntletPerks.IsLegacyOdds("bad", true),
    "Customized or malformed odds are not overwritten by migration");
var normalSheet = new PerkSheet();
var luckSheet = new PerkSheet();
for (int i = 0; i < 5; i++) luckSheet.Give(Perk.Lucky);
var normalDice = new PerkDice { Tier = Mistlands, Odds = baseOdds, Rng = new Random(123), NextId = NextId };
var luckDice = new PerkDice { Tier = Mistlands, Odds = baseOdds, Rng = new Random(123), NextId = NextId };
int ordinaryRare = 0, luckyRare = 0;
for (int i = 0; i < 10000; i++)
{
    normalSheet.Roll(normalDice); luckSheet.Roll(luckDice);
    ordinaryRare += normalSheet.Offer.Count(p => GauntletPerks.Tier(p) != PerkTier.Common);
    luckyRare += luckSheet.Offer.Count(p => GauntletPerks.Tier(p) != PerkTier.Common);
}
Check(luckyRare > ordinaryRare + 1800, "Luck materially improves actual future offers");
Check(normalSheet.Steps(Perk.Lucky) == 0, "Luck is not shared with other players");
Check(baseOdds.SequenceEqual(GauntletPerks.DefaultOdds), "Rolling either player's offers preserves shared dice");
luckSheet.Clear();
Check(luckSheet.Steps(Perk.Lucky) == 0 && luckSheet.Steps(Perk.AllRounder) == 0, "Run end removes new perks");

Check(ArtState.FriendlyBody(true, false, false, true, false), "Forge companion or Wolf Pack wolf");
Check(ArtState.FriendlyBody(true, false, false, false, false), "Ally tag can arrive before the tame update");
Check(!ArtState.FriendlyBody(false, false, false, true, false), "Leave ordinary pets alone");
Check(!ArtState.FriendlyBody(false, true, true, true, false), "Leave unrelated creatures joining the wave alone");
Check(!ArtState.FriendlyBody(true, false, false, true, true), "Keep Einherjar spectral");
Check(ArtState.FriendlyBody(false, true, false, true, false) &&
      !ArtState.FriendlyBody(false, true, false, false, false), "Loki's tint ends when the monster becomes hostile");

// Run the same compact appearance encoding used by both ends of a multiplayer session.
for (int bits = 0; bits < 64; bits++)
foreach (float flight in new[] { -1f, 0, .1f, 2, 2.01f, 20 })
foreach (int charges in new[] { 0, 1, 2 })
{
    bool Flag(int bit) => (bits & bit) != 0;
    int look = ArtState.Pack(Flag(1),Flag(2),Flag(4),flight,Flag(8),Flag(16),charges);
    Check(ArtState.Charges(look) == charges, "Each spare Undying rune survives concurrent buffs");
    Check((look & 7) == (bits & 7), "Rage, shield and mana stack independently");
    Check(((look & ArtState.Flight)!=0) == (flight>0), "Flight visibility");
    Check(((look & ArtState.Shedding)!=0) == (flight>0 && flight<=2), "Feathers only during final two seconds");
    Check(((look & ArtState.Horn)!=0) == (Flag(8)&&Flag(1)), "No horn after rage ends");
    Check(((look & ArtState.Saved)!=0) == Flag(16), "Grace colour never consumes a charge");
}
Check(ArtState.Remaining(2,1,4,4)==1 && ArtState.Remaining(2,2,4,4)==0 &&
      ArtState.Remaining(2,2,4,5)==2, "Wave changes restore both Undying runes");
Check(ArtState.Strokes.Length == GauntletUltimates.All.Length, "One rune per ultimate");
var faces = new HashSet<string>();
foreach (string glyph in ArtState.Strokes)
{
    Check(glyph.Length % 2 == 0 && glyph.All(v=>v>='0' && v<='8'), "Valid rune endpoints");
    string shape = string.Join(",",glyph.Chunk(2).Select(pair=>new string(pair.Order().ToArray())).Order());
    Check(faces.Add(shape),"Rune shapes are unique");
}

Console.WriteLine($"PASS: {assertions} perk sheet assertions; ordinary rare+ cards {ordinaryRare}/30000, max-luck {luckyRare}/30000");
