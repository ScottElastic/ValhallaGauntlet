using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Run;

int assertions = 0;
void Check(bool value, string scenario)
{
    if (!value) throw new Exception(scenario);
    assertions++;
}

bool Near(float a, float b) => Math.Abs(a - b) < 0.01f;

// ---- Where "Find a spot near me" looks

List<(float X, float Z)> places = SiteSearch.Places().ToList();
Check(places[0] == (0f, 0f), "The host's own spot comes first");
Check(places.Zip(places.Skip(1)).All(p => Math.Sqrt(p.First.X * p.First.X + p.First.Z * p.First.Z) <=
                                          Math.Sqrt(p.Second.X * p.Second.X + p.Second.Z * p.Second.Z) + 0.01),
    "Places come nearest first");
Check(places.All(p => Math.Sqrt(p.X * p.X + p.Z * p.Z) <= SiteSearch.MaxDistance + 0.01), "No place beyond the loaded ground");
Check(places.Count(p => Near((float)Math.Sqrt(p.X * p.X + p.Z * p.Z), SiteSearch.MaxDistance)) > 0, "The outer ring is searched");
Check(places.Count == places.Distinct().Count(), "No place is tried twice");
Check(SiteSearch.Places(64f, 0f).Count() == 1, "A zero step only tries the host's spot");

List<float> yaws = SiteSearch.Yaws(30f).ToList();
Check(yaws.Count == 8, "Eight headings");
Check(Near(yaws[0], 30f), "The host's own heading first");
Check(Near(yaws[1], 75f) && Near(yaws[2], 345f), "Then 45 degrees either way");
Check(yaws.Distinct().Count() == 8, "Every heading once");
Check(yaws.All(y => y >= 0f && y < 360f), "Headings stay in 0-360");
Check(Near(SiteSearch.Yaws(-90f).First(), 270f), "A negative heading wraps round");

List<SiteCandidate> candidates = SiteSearch.Candidates(0f).ToList();
Check(candidates.Count == places.Count * 8, "Every place with every heading");
Check(candidates.Take(8).All(c => c.X == 0f && c.Z == 0f), "All the host's headings before moving");
Check(Near(candidates[9].Distance, SiteSearch.Step), "The next place is one step away");

Check(SiteSearch.Cost(0f, 60f) < SiteSearch.Cost(6f, 0f), "Flat ground a walk away beats rough ground underfoot");
Check(SiteSearch.Cost(2f, 10f) < SiteSearch.Cost(2f, 30f), "Equally flat: the nearer one");
Check(SiteSearch.Cost(-5f, -5f) == 0f, "Nothing below zero");

Check(SiteSearch.Compass(0f, 0f) == "here", "No offset: here");
Check(SiteSearch.Compass(0f, 50f) == "north", "+z is north, as on the map");
Check(SiteSearch.Compass(50f, 0f) == "east", "+x is east");
Check(SiteSearch.Compass(-30f, -30f) == "south-west", "Diagonals");
Check(SiteSearch.Compass(10f, 40f) == "north", "Rounds to the nearest of eight");

// ---- The results screen

var solo = new List<(string, bool, int, float, int)> { ("Ragna", false, 40, 5000f, 1) };
Check(RunHighlights.Awards(solo).Count == 0, "A solo run has no awards");
Check(RunHighlights.Awards(new List<(string, bool, int, float, int)>()).Count == 0, "Nobody: no awards");
Check(RunHighlights.Awards(null!).Count == 0, "No list: no awards");

var idle = new List<(string, bool, int, float, int)> { ("A", false, 0, 0f, 0), ("B", false, 0, 0f, 2) };
Check(RunHighlights.Awards(idle).Count == 0, "Nobody landed a hit: no awards");

var party = new List<(string, bool, int, float, int)>
{
    ("Ragna", false, 30, 6000f, 0),
    ("Sigrid", false, 34, 3000f, 2),
    ("Bot 1", true, 5, 1000f, 1),
};
List<RunAward> awards = RunHighlights.Awards(party);
RunAward Award(string title) => awards.Single(a => a.Title == title);
Check(Award("MVP").Names == "Ragna", "Most of the damage and no deaths: MVP");
Check(Award("MVP").Detail == "60% of the party's damage", "MVP's share of the damage");
Check(Award("Most kills").Names == "Sigrid" && Award("Most kills").Detail == "34 kills", "Most kills");
Check(Award("Heaviest hitter").Names == "Ragna", "Most damage");
Check(Award("Unbroken").Names == "Ragna" && Award("Unbroken").Detail == "never fell", "Only Ragna never fell");
Check(awards.Select(a => a.Title).SequenceEqual(new[] { "MVP", "Most kills", "Heaviest hitter", "Unbroken" }), "Awards come in order");

var tied = new List<(string, bool, int, float, int)> { ("A", false, 10, 1000f, 0), ("B", false, 10, 1000f, 0) };
List<RunAward> tiedAwards = RunHighlights.Awards(tied);
Check(!tiedAwards.Any(a => a.Title == "MVP"), "A dead heat has no MVP");
Check(tiedAwards.Single(a => a.Title == "Most kills").Names == "A & B", "Tied kills are shared");
Check(!tiedAwards.Any(a => a.Title == "Unbroken"), "Nobody fell: nothing to say about it");

var deathsBreakTie = new List<(string, bool, int, float, int)> { ("A", false, 10, 1000f, 0), ("B", false, 10, 1000f, 0), ("C", false, 0, 0f, 3) };
Check(!RunHighlights.Awards(deathsBreakTie).Any(a => a.Title == "MVP"), "Equal points and deaths: still no MVP");

var killsOnly = new List<(string, bool, int, float, int)> { ("A", false, 3, 0f, 0), ("B", false, 1, 0f, 0) };
List<RunAward> killAwards = RunHighlights.Awards(killsOnly);
Check(killAwards.Single(a => a.Title == "MVP").Detail == "the most kills", "Kills without damage still find an MVP");
Check(!killAwards.Any(a => a.Title == "Heaviest hitter"), "No damage: no heaviest hitter");
Check(RunHighlights.Awards(new List<(string, bool, int, float, int)> { ("A", false, 1, 10f, 0), ("B", false, 0, 0f, 0) })
    .Single(a => a.Title == "Most kills").Detail == "1 kill", "One kill reads as one");

var many = Enumerable.Range(1, 6).Select(i => ($"V{i}", false, 2, 100f, 0)).ToList();
many.Add(("Fell", false, 0, 0f, 1));
Check(RunHighlights.Awards(many).Single(a => a.Title == "Unbroken").Names == "V1, V2, V3 & 3 more", "Long lists are cut short");

Check(RunHighlights.NameList(new[] { "A" }) == "A", "One name");
Check(RunHighlights.NameList(new[] { "A", "B", "C" }) == "A, B & C", "Three names");
Check(RunHighlights.NameList(new[] { "", "A" }) == "A", "Blank names are left out");

Check(RunHighlights.Party(1, 0) == "Solo", "One Viking, no bots: solo");
Check(RunHighlights.Party(1, 3) == "1 Viking + 3 bots", "One Viking and bots");
Check(RunHighlights.Party(3, 0) == "3 Vikings", "Three Vikings");
Check(RunHighlights.Party(2, 1) == "2 Vikings + 1 bot", "One bot");
Check(RunHighlights.Party(0, 2) == "2 bots", "Only bots");
Check(RunHighlights.Party(0, 0) == "Nobody", "Nobody");

// Fresh setup and the final confirmation use the same policy. The console remains scriptable.
Check(SetupRules.BuildProblem(false, true, 0) == SetupRules.NeedsEntrance, "Panel needs an entrance first");
Check(SetupRules.BuildProblem(false, true, 1) == null, "Placed entrance unlocks building");
Check(SetupRules.BuildProblem(false, false, 0) == null, "Console can create a standalone test arena");
foreach (bool viaPanel in new[] { false, true })
foreach (int count in new[] { 0, 1 })
    Check(SetupRules.BuildProblem(true, viaPanel, count) != null, "No builds during an active run");

foreach (var (configured, actual) in new[] { (5, 6), (6, 6), (7, 8), (8, 8), (9, 10), (10, 10), (11, 12), (12, 12) })
    Check(SetupRules.WallSegments(configured) == actual, $"Wall setting {configured} previews and confirms at {actual}");
Check(SetupRules.SameSite(0, 0, true), "Unchanged preview");
Check(!SetupRules.SameSite(0.26f, 0, true), "Moved center requires review");
Check(!SetupRules.SameSite(0, -2, true), "Rotated arena requires review");
Check(!SetupRules.SameSite(0, 0, false), "Changed settings require review");
Check(SetupRules.WelcomeKey(7301) == SetupRules.WelcomeKey(7301), "Same world after rejoin");
Check(SetupRules.WelcomeKey(7301) != SetupRules.WelcomeKey(7302), "World preferences independent");

for (int flags = 0; flags < 16; flags++)
    Check(SetupRules.CanExit((flags & 1) != 0, (flags & 2) != 0, (flags & 4) != 0, (flags & 8) != 0) ==
        (flags == 1), "Exit only from inside an unlinked, idle arena with an available player");

// Test distances to side and end segments, not just the center of the arena.
Check(SetupRules.WithinEdge(53, 46, 13, 30, 13, 55, 40), "Exactly 40 m alongside the armory is refused");
Check(!SetupRules.WithinEdge(53.1f, 46, 13, 30, 13, 55, 40), "Beyond 40 m");
Check(SetupRules.WithinEdge(37, 87, 13, 30, 13, 55, 40), "Armory corner at radius");
Check(!SetupRules.WithinEdge(37, 88, 13, 30, 13, 55, 40), "Beyond the armory corner");
Check(SetupRules.WithinEdge(0, 0, -4, -4, 4, 4, 0), "Point on a diagonal");
Check(SetupRules.WithinEdge(3, 4, 0, 0, 0, 0, 5), "Zero length wall");

Console.WriteLine($"PASS: {assertions} onboarding assertions");
