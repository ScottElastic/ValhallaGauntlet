using ValhallaGauntlet.Run;

int checks = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    checks++;
}

foreach (int wave in Enumerable.Range(1, 100))
{
    Check(!SecretTrial.Opens(wave, false), "No skipped-wave portal");
    Check(SecretTrial.Opens(wave, true) == (wave <= 25 && wave % 5 == 0), "Only designated clears");
    Check(SecretTrial.Reward(wave) == (wave <= 25 && wave % 5 == 0 ? 10 : 0), "Rewards");
}
Check(SecretTrial.Risk.Contains("all run coins") && SecretTrial.Risk.Contains("wipe ends the run"), "Portal stakes");
foreach (int wave in new[] { 5, 10, 15 })
foreach (int fighters in Enumerable.Range(1, 10))
foreach (float size in new[] { .6f, 1f, 1.5f })
{
    var trial = new SecretTrial(wave, fighters, size);
    int[] counts = new int[3];
    Check(trial.Result(0, 1) == TrialResult.Wiped, "A wipe always loses");
    Check(trial.Batch(trial.Raid ? 14 : 24, 500) == 0, "Protect simultaneous creature cap");
    int groups = 0;
    while (trial.Left > 0)
    {
        Check(trial.Result(1, 0) == TrialResult.Playing, "No early reward between packs");
        int batch = trial.Batch(0, 3);
        Check(batch > 0 && batch <= trial.Left, "Spawn makes progress");
        groups++;
        for (int i = 0; i < batch; i++)
        {
            counts[trial.NextLevel() - 1]++;
            trial.Added();
        }
        Check(trial.Batch(0, 2) == 0, "Minimum gap");
        if (trial.Left > 0)
        {
            Check(trial.Batch(batch, 4) == 0, "No instant reinforcement");
            Check(trial.Batch(batch, 22) > 0, "Slow kills still receive reinforcements");
        }
    }
    Check(counts.Sum() == trial.Total && trial.Batch(0, 99) == 0, "Finite encounter");
    if (fighters == 1 && size == 1)
        Check(trial.Raid ? groups == 2 && counts[0] == 8 : groups == 3 &&
            counts.SequenceEqual(wave == 5 ? new[] {8, 8, 8} : new[] {0, 6, 6}), "Normal solo balance");
    Check(trial.Result(1, 1) == TrialResult.Playing && trial.Result(1, 0) == TrialResult.Won, "Kill the last enemy");
    Check(trial.Result(0, 0) == TrialResult.Wiped, "Wipe takes precedence over a simultaneous kill");
    Check(!trial.Hit(-1) && !trial.Hit(6), "Ignore invalid barrel ids");
    if (!trial.Raid) { Check(!trial.Hit(0), "Boar pit has no barrels"); continue; }
    for (int slot = 5; slot >= 0; slot--)
    {
        for (int hit = 5; hit > 0; hit--)
        {
            Check(SecretTrial.Hits(trial.Supplies, slot) == hit && trial.Hit(slot), "Packed supply count");
            Check(trial.Integrity == slot * 5 + hit - 1, "No damage bleeds into neighboring barrels");
        }
        Check(!trial.Hit(slot) && trial.Remaining == slot, "A broken barrel breaks only once");
        Check(trial.Result(1, 0) == (slot == 0 ? TrialResult.Lost : TrialResult.Won), "One surviving barrel suffices");
    }
}
foreach (var wave in new[] { 20, 25 })
foreach (var fighters in new[] { 1, 5, 10 })
{
    var trial = new SecretTrial(wave, fighters, 1);
    Check(trial.Timed && trial.Result(1, 0) == TrialResult.Playing, "No reward for clearing a pack");
    Check(trial.Result(0, 0) == TrialResult.Wiped, "Timed wipe");
    Check(trial.Batch(0, 0) == trial.Group, "Immediate first pack");
    trial.Added();
    Check(trial.Batch(0, 5) == 0 && trial.Batch(0, 9) > 0 && trial.Batch(14, 60) == 0, "Timed caps");
    trial.Advance(100, false);
    trial.Advance(100, true);
    Check(trial.Elapsed == trial.Limit && trial.Result(1, 0) == TrialResult.Lost, "Timeout stays final");
}
var oath = new SecretTrial(20, 3, 1);
Check(oath.OnMark(3, .1f, 0) && !oath.OnMark(3.1f, 0, 0) && !oath.OnMark(0, 1, 0), "Oath bounds");
oath.Advance(10, true);
oath.Advance(35, false);
Check(oath.Held == 10 && oath.Display == 0 && oath.Result(3, 4) == TrialResult.Playing, "Hold pauses");
oath.Advance(15, true);
Check(oath.Display == 1 && oath.Result(1, 6) == TrialResult.Won, "Shared hold wins at deadline");
var late = new SecretTrial(20, 1, 1);
late.Advance(36, false);
late.Advance(30, true);
Check(late.Held == 24 && late.Result(1, 1) == TrialResult.Lost, "No credit beyond deadline");
var relay = new SecretTrial(25, 1, 1);
void Visit(float x, float z) => relay.Advance(1, relay.OnMark(x, 0, z));
Visit(0, 0); Visit(8, -6); Visit(0, 9);
Check(relay.Lit == 0, "Wrong order");
Visit(-8, -6); Visit(-8, -6); Visit(0, 9);
Check(relay.Lit == 1, "Must leave the first ring");
Visit(8, -6); Visit(0, 9);
Visit(0, 0);
Check(relay.Lit == 3 && relay.Result(1, 0) == TrialResult.Playing, "Original route is only halfway");
Visit(-9, 4); Visit(0, -9); Visit(9, 4);
Check(relay.Lit == 6 && relay.Display == SecretTrial.RelayStops && relay.Result(1, 0) == TrialResult.Playing,
    "Six outer rings still require a center finish");
Visit(0, 0);
Check(relay.Result(1, 9) == TrialResult.Won && relay.Result(0, 0) == TrialResult.Wiped, "Relay finish and wipe");
for (int i = 0; i <= SecretTrial.RelayStops; i++)
{
    var (x, z) = SecretTrial.Mark(25, i);
    Check(Math.Abs(x) + SecretTrial.RelayRadius < 12 && Math.Abs(z) + SecretTrial.RelayRadius < 12, "Ring inside walls");
    for (int j = 0; j < i; j++)
    {
        var (u, v) = SecretTrial.Mark(25, j);
        Check(Math.Pow(x-u, 2) + Math.Pow(z-v, 2) > Math.Pow(2 * SecretTrial.RelayRadius, 2), "Distinct rings");
    }
}
var brokenCamp = new SecretTrial(15, 2, 1);
for (int i = 0; i < SecretTrial.Barrels; ++i)
    while (brokenCamp.Hit(i)) { }
Check(brokenCamp.Result(1, 5) == TrialResult.Lost && brokenCamp.Result(0, 5) == TrialResult.Wiped,
    "One survivor loses coins, no survivors end the run");
Check(late.Result(0, 1) == TrialResult.Wiped, "Wipe takes precedence over timeout");


Check((int)Curse.VomitingHorde == 22 && (int)Curse.DeepSnow == 23, "Stable curse IDs");
Check(SnowTracks.FreshHeight(-.1f) == .38f && SnowTracks.FreshHeight(1.1f) == .63f,
    "Fresh drifts are raised above the floor even without terrain shader displacement");
Check(SnowTracks.PackedHeight < 0 && SnowTracks.FreshHeight(0) < SnowTracks.FreshHeight(.5f) &&
    SnowTracks.FreshHeight(.5f) < SnowTracks.FreshHeight(1), "Tracks expose the floor between varied drifts");
foreach (Curse c in Enum.GetValues<Curse>())
    Check(SnowTracks.Conflicts(c, Curse.DeepSnow) == (c is Curse.IceRink or Curse.FloorIsLava) &&
        SnowTracks.Conflicts(c, Curse.DeepSnow) == SnowTracks.Conflicts(Curse.DeepSnow, c), "Floor conflicts");
foreach (float radius in new[] { 14f, 25f, 48f })
{
    var snow = new SnowTracks(radius);
    Check(snow.Speed(0, 0) == .6f && snow.Speed(radius, radius) == 1 && !snow.Pack(0, radius + 1), "Octagon");
    Check(snow.Pack(0, 0) && !snow.Pack(0, 0) && snow.Speed(0, 0) == 1 && snow.Speed(1.1f, 0) == .6f, "Fresh edge");
    for (int i = 0; i <= 12; i++) snow.Pack(i * .7f, 0);
    Check(snow.Speed(4, .2f) == 1 && snow.Speed(4, 2) == .6f, "Trail through snow");
    Check(snow.Pack(-radius, 0) && snow.Pack(0, radius), "Boundary tracks");
}
Console.WriteLine($"PASS: {checks} trial and snow checks.");
