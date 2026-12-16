using ValhallaGauntlet.Armory;
using Status = ValhallaGauntlet.Armory.ForgePurchases.Status;

int checks = 0;
void Check(bool ok, string why) { if (!ok) throw new Exception(why); checks++; }
var book = new ForgePurchases();
var one = book.Reserve(10, 1, 50, 0);
Check(one.State == Status.Waiting && one.Slot == 0, "First purchase reserves mount zero");
Check(ReferenceEquals(one, book.Reserve(10, 1, 999, 1)), "Retry keeps original transaction");
Check(one.Cost == 50, "Price cannot change after reservation");
Check(book.Reserve(10, 2, 50, 1).State == Status.Rejected, "One pending payment per buyer");
int builds = 0;
Check(book.Complete(11, 1, true, 1, _ => { builds++; return true; }) == null, "Another buyer cannot acknowledge payment");
Check(builds == 0, "Unreserved payment cannot spawn");
book.Complete(10, 1, true, 1, _ => { builds++; return true; });
book.Complete(10, 1, true, 2, _ => { builds++; return true; });
Check(builds == 1 && book.Purchased == 1, "Repeated payment builds exactly once");

book = new ForgePurchases();
for (int buyer = 0; buyer < 4; buyer++) Check(book.Reserve(buyer, 1, 50, 0).Slot == buyer, "Simultaneous buyers get distinct mounts");
Check(book.Reserve(99, 1, 50, 0).State == Status.Rejected, "The fifth buyer is rejected before payment");
book.Complete(0, 1, false, 1, _ => throw new Exception("Unpaid build"));
Check(book.Reserve(99, 2, 50, 2).Slot == 0, "Failed payment releases its mount");
book.Expire(30);
Check(book.Complete(99, 2, true, 31, _ => throw new Exception("Expired build")).State == Status.Rejected,
    "Late payment cannot revive an expired reservation");
Check(book.Reserve(99, 3, 50, 31).Slot == 0, "Expired mount can be bought in a new transaction");
book.Complete(99, 3, true, 32, _ => false);
Check(book.Purchased == 0, "Failed build does not count as a purchase");
Check(book.Reserve(99, 4, 50, 33).Slot == 0, "Failed build releases the mount");
try { book.Complete(99, 4, true, 34, _ => throw new InvalidOperationException()); } catch (InvalidOperationException) { }
Check(book.Find(99, 4).State == Status.Rejected, "Exception during spawn leaves a refundable, terminal result");
Check(book.Reserve(99, 5, 0, 35) == null, "Disabled pricing never creates a free purchase");

int balance = 50, debits = 0, refunds = 0;
var payment = new ForgePayment(7, 1, 50);
Action<int> debit = cost => { balance -= cost; debits++; };
Action<int> refund = cost => { balance += cost; refunds++; };
Check(payment.Pay(50, true, balance, debit), "Owner pays an eligible reserved purchase");
Check(payment.Pay(50, true, balance, debit), "Lost acknowledgement resends successful payment");
Check(balance == 0 && debits == 1, "Repeated charge never removes coins twice");
payment.Settle(false, refund);
payment.Settle(false, refund);
Check(balance == 50 && refunds == 1, "Repeated failure refunds exactly once");
payment.Pay(50, true, balance, debit);
Check(debits == 1, "Late charge cannot reopen a settled transaction");

foreach (var input in new[] { (51, true, 50), (50, false, 50), (50, true, 49) })
{
    var rejected = new ForgePayment(7, 2, 50);
    Check(!rejected.Pay(input.Item1, input.Item2, input.Item3, _ => throw new Exception("Invalid debit")),
        "Changed price, wrong run/dead buyer or insufficient funds never charges");
    rejected.Settle(false, _ => throw new Exception("Uncharged refund"));
}
var bought = new ForgePayment(7, 3, 50);
bought.Pay(50, true, 50, _ => { });
bought.Settle(true, _ => throw new Exception("Successful purchase refund"));
bought.Settle(false, _ => throw new Exception("Replayed rejection refund"));
Check(bought.Settled && bought.Paid, "Successful purchase stays final even if a rejection is replayed");

// Multiplayer ordering stress: retries, expiry, declined payments and spawn failures.
for (int seed = 0; seed < 200; seed++)
{
    var rng = new Random(seed);
    var purchases = new ForgePurchases();
    var requests = new int[10];
    var occupied = new HashSet<int>();
    double clock = 0;
    for (int step = 0; step < 100; step++)
    {
        int buyer = rng.Next(10);
        double now = clock += rng.Next(3);
        bool retry = requests[buyer] > 0 && rng.Next(3) == 0;
        int request = retry ? requests[buyer] : ++requests[buyer];
        var order = purchases.Reserve(buyer, request, 50, now);
        if (rng.Next(3) != 0 && order != null)
            purchases.Complete(buyer, request, rng.Next(4) != 0, clock += rng.Next(25), slot =>
            {
                if (rng.Next(5) == 0) return false;
                Check(occupied.Add(slot), "No two completed purchases occupy the same mount");
                return true;
            });
        Check(purchases.Purchased == occupied.Count && purchases.Purchased <= 4, "Purchases never exceed four mounts");
    }
    purchases.Clear();
    Check(purchases.Purchased == 0 && purchases.Reserve(0, 1, 50, 0).Slot == 0, "Next run begins with empty mounts");
}

Check(ForgeCatalog.DefaultPrice(ForgeOffer.Wolf) == 30 && ForgeCatalog.DefaultPrice(ForgeOffer.Asksvin) == 45 &&
    ForgeCatalog.DefaultPrice(ForgeOffer.Moose) == 60 && ForgeCatalog.PersonalCompanions == 1, "One premium companion per fighter");
// Mixed purchases share personal/team limits but do not consume ballista mounts.
book = new ForgePurchases();
for (int i = 0; i < 3; i++)
{
    ForgeOffer offer = (ForgeOffer)(i + 1);
    var pet = book.Reserve(10, i + 1, ForgeCatalog.DefaultPrice(offer), 0, offer, owner: 5 + i);
    Check(pet.State == Status.Waiting && pet.Slot == i, "Different species share one companion pool");
    book.Complete(10, i + 1, true, 1, _ => true);
}
Check(book.Companions(5) == 1 && book.Companions() == 3 && book.Ballistas == 0, "Three pets use no ballista mounts");
Check(book.Reserve(77, 1, 60, 2, ForgeOffer.Moose, owner: 5).State == Status.Rejected,
    "Reconnect with a new peer ID does not reset the personal limit");
var mount = book.Reserve(10, 4, 30, 2, owner: 5);
Check(mount.State == Status.Waiting && mount.Slot == 0, "A full pet roster can still buy a ballista");
book.Complete(10, 4, true, 3, _ => true);
book.RetireCompanion(0);
Check(book.Companions(5) == 0 && book.Companions() == 2 && book.Ballistas == 1, "Pet death frees its slot without retiring the matching ballista slot");
var deadReceipt = book.Complete(10, 1, true, 4, _ => throw new Exception("Dead pet respawned"));
Check(deadReceipt.State == Status.Purchased && !deadReceipt.Active, "Death preserves the paid receipt and never respawns");
var replacement = book.Reserve(77, 2, 40, 4, ForgeOffer.Moose, owner: 5);
Check(replacement.State == Status.Waiting && replacement.Slot == 0, "A replacement requires a new purchase");
Check(book.Reserve(10, 5, 30, 4, owner: 5).State == Status.Rejected, "One pending payment per owner across offers and peers");
Check(ReferenceEquals(replacement, book.Reserve(77, 2, 1, 5, ForgeOffer.Ballista, owner: 99)),
    "A retried transaction cannot swap its offer, owner or price");
Check(replacement.Offer == ForgeOffer.Moose && replacement.Cost == 40 && replacement.Owner == 5,
    "Reserved product and price remain frozen");
book.Complete(77, 2, true, 5, _ => true);
book.Complete(10, 1, true, 6, _ => throw new Exception("Old receipt replaced the new pet"));
Check(book.Companions(5) == 1 && book.Companions() == 3, "Old acknowledgements cannot disturb a replacement");
Check(book.Reserve(12, 1, 15, 0, (ForgeOffer)999) == null, "Unknown product is rejected");
book.Clear();
Check(book.Companions() == 0 && book.Ballistas == 0, "Ending the run clears all product capacity");

// Simultaneous reservations count against the team cap before clients pay.
for (int i = 0; i < ForgeCatalog.TeamCompanions; i++)
    Check(book.Reserve(i, 1, 15, 0, ForgeOffer.Wolf).State == Status.Waiting, "Team pet slot reserved");
Check(book.Companions() == 12 && book.Reserve(99, 1, 25, 1, ForgeOffer.Asksvin).State == Status.Rejected,
    "Unpaid reservations cannot overbook the team cap");
book.Complete(0, 1, false, 2, _ => throw new Exception("Unpaid pet"));
Check(book.Reserve(99, 2, 40, 3, ForgeOffer.Moose).Slot == 0, "Failed payment releases capacity for another species");
book.Expire(25);
Check(book.Companions() == 0, "Expired pet reservations release all team capacity");
Check(book.Complete(99, 2, true, 26, _ => throw new Exception("Expired pet")).State == Status.Rejected,
    "Late companion payment never spawns an expired reservation");

// Mixed-product multiplayer stress includes death, re-purchase, retries and reconnects.
for (int seed = 0; seed < 100; seed++)
{
    var rng = new Random(seed);
    var purchases = new ForgePurchases();
    var next = new int[8];
    var pets = new Dictionary<int, long>();
    var mounts = new HashSet<int>();
    double now = 0;
    for (int step = 0; step < 200; step++)
    {
        now += rng.Next(3);
        if (pets.Count > 0 && rng.Next(5) == 0)
        {
            int dead = pets.Keys.ElementAt(rng.Next(pets.Count));
            pets.Remove(dead);
            purchases.RetireCompanion(dead);
        }
        int owner = rng.Next(next.Length);
        long buyer = owner + 100 * rng.Next(2);
        ForgeOffer offer = (ForgeOffer)rng.Next(4);
        var order = purchases.Reserve(buyer, ++next[owner], ForgeCatalog.DefaultPrice(offer), now, offer, owner);
        if (rng.Next(4) != 0)
            purchases.Complete(buyer, order.Request, rng.Next(4) != 0, now, slot =>
            {
                if (rng.Next(5) == 0) return false;
                if (ForgeCatalog.Companion(order.Offer))
                {
                    Check(!pets.ContainsKey(slot), "Live companions never share a slot");
                    pets.Add(slot, owner);
                }
                else Check(mounts.Add(slot), "Ballista mounts remain distinct during mixed purchases");
                return true;
            });
        // Successful receipts remain final, even for retired companions and later replacements.
        foreach (var old in Enumerable.Range(0, next[owner]).Select(i => purchases.Find(buyer, i + 1))
            .Where(o => o != null && o.State == Status.Purchased))
            purchases.Complete(buyer, old.Request, true, now, _ => throw new Exception("Replay spawned twice"));
        Check(pets.Count <= 12 && mounts.Count <= 4 && purchases.Companions() <= 12,
            "Team limits hold with concurrent payments, retries and deaths");
        Check(Enumerable.Range(0, 8).All(o => purchases.Companions(o) <= 1 && pets.Values.Count(p => p == o) <= 1),
            "Personal limits hold across reconnects and species");
    }
}

var camp = new ForgePurchases();
Check(!camp.CanUpgrade && !ForgeCatalog.Companion(ForgeOffer.BallistaUpgrade), "Requires a paid mount");
camp.Reserve(1, 1, 30, 0);
camp.Complete(1, 1, true, 1, _ => true);
for (int i = 2; i <= 4; i++) camp.Reserve(i, 1, 20, 1, ForgeOffer.BallistaUpgrade);
Check(camp.Find(4, 1).State == Status.Rejected && camp.Upgrades == 0, "Reserve only two ranks, no boost until paid");
for (int i = 2; i <= 3; i++) camp.Complete(i, 1, true, 2, _ => true);
Check(camp.Upgrades == 2 && camp.Ballistas == 1 && camp.Companions() == 0, "Upgrades take no mounts");
Check(ForgeCatalog.BoltDamage(30, 2) == 342 && ForgeCatalog.BoltDamage(int.MaxValue, 99) == 405, "Wave scaling and cap");
camp.Reserve(5, 1, 15, 3, ForgeOffer.Wolf);
camp.Complete(5, 1, true, 4, _ => true);
camp.Complete(1, 1, true, 5, _ => throw new Exception("Repeated payment rebuilt a mount"));
Check(camp.Upgrades == 2 && camp.Ballistas == 1 && camp.Companions() == 1, "Receipts keep every active purchase");
camp.Clear();
Check(camp.Upgrades == 0 && camp.Ballistas == 0 && camp.Companions() == 0, "Run end resets the shop");

Console.WriteLine($"PASS: {checks} forge purchase checks (ballistas and companions).");
