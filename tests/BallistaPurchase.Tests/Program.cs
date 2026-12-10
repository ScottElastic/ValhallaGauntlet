using ValhallaGauntlet.Armory;
using Status = ValhallaGauntlet.Armory.BallistaPurchases.Status;

int checks = 0;
void Check(bool ok, string why) { if (!ok) throw new Exception(why); checks++; }
var book = new BallistaPurchases();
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

book = new BallistaPurchases();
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
var payment = new BallistaPayment(7, 1, 50);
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
    var rejected = new BallistaPayment(7, 2, 50);
    Check(!rejected.Pay(input.Item1, input.Item2, input.Item3, _ => throw new Exception("Invalid debit")),
        "Changed price, wrong run/dead buyer or insufficient funds never charges");
    rejected.Settle(false, _ => throw new Exception("Uncharged refund"));
}
var bought = new BallistaPayment(7, 3, 50);
bought.Pay(50, true, 50, _ => { });
bought.Settle(true, _ => throw new Exception("Successful purchase refund"));
bought.Settle(false, _ => throw new Exception("Replayed rejection refund"));
Check(bought.Settled && bought.Paid, "Successful purchase stays final even if a rejection is replayed");

// Multiplayer ordering stress: retries, expiry, declined payments and spawn failures.
for (int seed = 0; seed < 200; seed++)
{
    var rng = new Random(seed);
    var purchases = new BallistaPurchases();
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
Console.WriteLine($"PASS: {checks} ballista purchase checks.");
