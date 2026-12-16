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
Check(GalleryLease.CanDirect(42, 42, 9, 9, 9, false, false, true), "Fallen fighter in this wave");
Check(!GalleryLease.CanDirect(42, 43, 9, 9, 9, false, false, true), "Reject stale run");
Check(!GalleryLease.CanDirect(42, 42, 9, 8, 9, false, false, true), "Reject stale request");
Check(!GalleryLease.CanDirect(42, 42, 9, 9, 8, false, false, true), "Reject earlier death");
Check(!GalleryLease.CanDirect(42, 42, 9, 9, 9, true, false, true), "Reject living fighter");
Check(!GalleryLease.CanDirect(42, 42, 9, 9, 9, false, true, true), "Reject revival");
Check(!GalleryLease.CanDirect(42, 42, 9, 9, 9, false, false, false), "Reject breaks and pauses");
var seats = new BallistaSeats<object, object>();
var left = new object();
var right = new object();
var alice = new object();
var bob = new object();
foreach (bool aliceFirst in new[] { true, false })
{
    var first = aliceFirst ? alice : bob;
    var second = aliceFirst ? bob : alice;
    Check(seats.TryTake(left, first), "First of two simultaneous requests wins");
    Check(!seats.TryTake(left, second), "Second request cannot share a mount");
    Check(seats.Owner(left) == first && seats.Mount(second) == null, "Losing request gets no controls");
    Check(!seats.TryTake(right, first), "One fighter cannot hold two ballistas");
    Check(!seats.Release(left, second), "Another fighter cannot release the holder");
    Check(seats.TryTake(right, second), "Different fighters can use different mounts");
    Check(seats.Release(left, first) && seats.Mount(first) == null, "Leaving releases the seat");
    Check(seats.Release(right, second) && seats.TryTake(left, second), "Switch to the vacant mount");
    Check(!seats.Release(left, first) && seats.Owner(left) == second, "Late release cannot evict the new owner");
    Check(seats.Release(left, second), "Clean up the final mount");
}
Check(BallistaAim.Held(15.99f, 10, true) && !BallistaAim.Held(16, 10, true), "Stale control times out");
Check(!BallistaAim.Held(10, 10, false) && !BallistaAim.Held(9, 10, true), "Revival and clock reset release control");
Check(BallistaAim.Valid(0, 0) && BallistaAim.Valid(-70, 80) && BallistaAim.Valid(70, -80), "Full manual arc");
Check(!BallistaAim.Valid(71, 0) && !BallistaAim.Valid(0, -81), "Reject out-of-bounds aim");
Check(!BallistaAim.Valid(float.NaN, 0) && !BallistaAim.Valid(0, float.PositiveInfinity), "Reject non-finite aim");
Console.WriteLine($"Gallery lease: {checks} assertions passed.");
