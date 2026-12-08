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

var sheet = new PerkSheet();
Check(sheet.Picks == 0 && sheet.OfferId == 0 && sheet.Offer.Count == 0, "A new sheet has nothing");
Check(!sheet.Take(0, 0, Meadows, rng, NextId, out _), "Nothing to take without an offer");

sheet.Grant(0, Meadows, rng, NextId);
Check(sheet.Picks == 0 && sheet.OfferId == 0, "Granting nothing makes no offer");

sheet.Grant(2, Meadows, rng, NextId);
Check(sheet.Picks == 2 && sheet.Offer.Count == GauntletPerks.OfferSize, "Picks come with an offer of three");
Check(sheet.Offer.Distinct().Count() == sheet.Offer.Count, "An offer has no perk twice");
Check(!sheet.Offer.Contains(Perk.EitrWell), "Eitr Well isn't offered before the Mistlands");
int first = sheet.OfferId;
Check(first != 0, "An offer has an id");

sheet.Grant(1, Meadows, rng, NextId);
Check(sheet.Picks == 3 && sheet.OfferId == first, "More picks keep the offer that's up");

Check(!sheet.Take(first + 99, 0, Meadows, rng, NextId, out _), "A stale offer id is turned down");
Check(!sheet.Take(first, 3, Meadows, rng, NextId, out _), "A slot past the offer is turned down");
Check(!sheet.Take(first, -1, Meadows, rng, NextId, out _), "A negative slot is turned down");
Check(sheet.Picks == 3, "Turned-down picks cost nothing");

Perk wanted = sheet.Offer[1];
Check(sheet.Take(first, 1, Meadows, rng, NextId, out Perk got) && got == wanted, "Taking a slot gives that perk");
Check(sheet.Steps(wanted) == 1 && sheet.Picks == 2 && sheet.Taken == 1, "A pick adds a step and spends a pick");
Check(sheet.OfferId != 0 && sheet.OfferId != first, "With picks left, a new offer comes at once");
Check(!sheet.Take(first, 0, Meadows, rng, NextId, out _), "The old offer can't be used twice (double click)");

int second = sheet.OfferId;
Check(sheet.Take(second, 0, Meadows, rng, NextId, out _), "The new offer works");
Check(sheet.Take(sheet.OfferId, 2, Meadows, rng, NextId, out _), "The last pick works");
Check(sheet.Picks == 0 && sheet.OfferId == 0 && sheet.Offer.Count == 0, "No picks left, no offer");
Check(sheet.Taken == 3, "Three steps taken in all");

// Caps: take everything a Meadows run can, and the offers run dry.
var full = new PerkSheet();
int meadowsSteps = GauntletPerks.All.Where(p => GauntletPerks.FirstTier(p) <= Meadows).Sum(GauntletPerks.Cap);
full.Grant(meadowsSteps + 5, Meadows, rng, NextId);
int taken = 0;
while (full.OfferId != 0)
{
    Check(full.Offer.All(p => full.Steps(p) < GauntletPerks.Cap(p)), "Capped perks are never offered");
    Check(full.Take(full.OfferId, rng.Next(full.Offer.Count), Meadows, rng, NextId, out _), "Every offer can be taken from");
    taken++;
    if (taken > 200) break;
}
Check(taken == meadowsSteps, "Every perk can be taken up to its cap");
Check(GauntletPerks.All.Where(p => p != Perk.EitrWell).All(p => full.Steps(p) == GauntletPerks.Cap(p)), "All capped");
Check(full.Picks == 5 && full.OfferId == 0, "Spare picks stay when nothing's left to offer");

// The Mistlands open Eitr Well.
full.Roll(Mistlands, rng, NextId);
Check(full.Offer.Count == 1 && full.Offer[0] == Perk.EitrWell, "From the Mistlands, Eitr Well is offered");
Check(full.Take(full.OfferId, 0, Mistlands, rng, NextId, out Perk eitr) && eitr == Perk.EitrWell, "And can be taken");

// A small pool offers what it has.
var nearly = new PerkSheet();
nearly.Grant(1, Meadows, rng, NextId);
Check(nearly.Offer.Count == 3, "A full pool fills the offer");

// Clearing.
full.Clear();
Check(full.Taken == 0 && full.Picks == 0 && full.OfferId == 0, "Clear empties the sheet");

// Names and text.
Check(GauntletPerks.TryParse("thick skin", out Perk thick) && thick == Perk.ThickSkin, "Names parse with spaces");
Check(GauntletPerks.TryParse("Fleet-footed", out Perk fleet) && fleet == Perk.FleetFooted, "Names parse with dashes");
Check(!GauntletPerks.TryParse("wings", out _), "Unknown names don't parse");
Check(GauntletPerks.Title(Perk.Berserker, 2) == "Berserker II", "Titles use roman numerals");
Check(GauntletPerks.Effect(Perk.Berserker, 3) == "+30% damage to the arena's monsters", "Effects add up the steps");
Check(GauntletPerks.Picks(1) == "1 perk pick" && GauntletPerks.Picks(2) == "2 perk picks", "Picks are counted in words");
Check(GauntletPerks.List(new int[GauntletPerks.Count]) == "none", "No perks reads as none");
var some = new int[GauntletPerks.Count];
some[(int)Perk.Hearty] = 2;
some[(int)Perk.Berserker] = 1;
Check(GauntletPerks.List(some) == "Berserker I · Hearty II", "The list goes in perk order");
Check(GauntletPerks.All.All(p => GauntletPerks.Effect(p, 1).Length > 0 && GauntletPerks.Cap(p) >= 1), "Every perk has text and a cap");

Console.WriteLine($"PASS: {assertions} perk sheet assertions");
