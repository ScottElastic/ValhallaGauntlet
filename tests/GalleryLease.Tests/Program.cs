using ValhallaGauntlet.Run;

int checks = 0;
void Check(bool condition, string scenario)
{
    if (!condition) throw new Exception(scenario);
    checks++;
}

var lease = new GalleryLease();
Check(!lease.Allows(42, 0), "No host message cannot hold a respawn");
Check(!lease.Accept(0, 42, 1, true, 0), "Bystanders cannot spectate");
Check(!lease.Accept(42, 41, 1, true, 0), "Another run cannot grant permission");
Check(lease.Accept(42, 42, 1, true, 10), "Current run grants permission");
Check(lease.Allows(42, 10), "Death may enter immediately after authorization");
Check(!lease.Allows(43, 10), "Changing runs releases the old death");
Check(lease.Allows(42, 15.99f), "The lease survives short packet gaps");
Check(!lease.Allows(42, 16), "A missing host releases at the timeout boundary");
Check(!lease.Accept(42, 42, 1, true, 16), "A duplicate cannot extend a dead host's lease");
Check(!lease.Allows(42, 16), "Duplicate remains expired");
Check(lease.Accept(42, 42, 2, true, 20), "New heartbeat renews permission");
Check(lease.Accept(42, 42, 3, false, 21), "Break, skip or stop releases permission");
Check(!lease.Allows(42, 21), "Release is immediate");
Check(!lease.Accept(42, 42, 2, true, 22), "Delayed wave packet cannot reopen a break");
Check(!lease.Allows(42, 22), "Delayed packet leaves respawn free");
Check(lease.Accept(43, 43, 1, true, 30), "A new run has its own sequence");
Check(!lease.Accept(43, 42, 100, true, 31), "Old run cannot overwrite new run");
Check(lease.Allows(43, 31), "Old run did not disturb current permission");
Check(!lease.Allows(43, 29), "A clock reset cannot preserve a lease");
lease.Clear();
Check(!lease.Allows(43, 31), "Logout clears permission");
Check(lease.Accept(43, 43, 1, true, 0), "A fresh world session accepts a fresh sequence");
Console.WriteLine($"Gallery lease: {checks} assertions passed.");
