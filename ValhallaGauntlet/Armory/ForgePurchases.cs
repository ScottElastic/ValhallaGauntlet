using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Armory
{
    // One transaction namespace for every product; a reserved offer/price cannot be swapped at payment.
    internal sealed class ForgePurchases
    {
        public const int Mounts = ForgeCatalog.Mounts;
        public const double PaymentSeconds = 20;
        public enum Status { Waiting, Purchased, Rejected }
        public sealed class Order
        {
            public long Buyer;
            public long Owner; // Fighter station, stable for reconnects within the run.
            public int Request;
            public ForgeOffer Offer;
            public int Slot;
            public int Cost;
            public double Deadline;
            public Status State;
            public bool Active;
        }

        private readonly Dictionary<(long, int), Order> orders = new Dictionary<(long, int), Order>();
        public Order Find(long buyer, int request) => orders.TryGetValue((buyer, request), out Order order) ? order : null;
        public int Purchased => orders.Values.Count(o => o.State == Status.Purchased);
        private static bool InUse(Order o) => o.State == Status.Waiting || (o.State == Status.Purchased && o.Active);
        public int Ballistas => orders.Values.Count(o => o.Offer == ForgeOffer.Ballista && InUse(o));
        public int Companions(long owner = -1) => orders.Values.Count(o => ForgeCatalog.Companion(o.Offer) &&
            InUse(o) && (owner < 0 || o.Owner == owner));
        public int Upgrades => orders.Values.Count(o => o.Offer == ForgeOffer.BallistaUpgrade && o.Active);
        public bool CanUpgrade => orders.Values.Any(o => o.Offer == ForgeOffer.Ballista && o.Active) &&
            orders.Values.Count(o => o.Offer == ForgeOffer.BallistaUpgrade && InUse(o)) < ForgeCatalog.MaxBallistaUpgrades;

        // Keep terminal receipts. Replayed payments must never rebuild a lost defense.
        public void LoseCamp()
        {
            foreach (Order o in orders.Values)
            {
                o.Active = false;
                if (o.State == Status.Waiting) o.State = Status.Rejected;
            }
        }

        public void Clear() => orders.Clear();
        public void Expire(double now)
        {
            foreach (Order o in orders.Values)
                if (o.State == Status.Waiting && now >= o.Deadline) o.State = Status.Rejected;
        }

        public Order Reserve(long buyer, int request, int cost, double now, ForgeOffer offer = ForgeOffer.Ballista,
            long owner = -1, int teamLimit = ForgeCatalog.TeamCompanions, int personalLimit = ForgeCatalog.PersonalCompanions)
        {
            Expire(now);
            Order existing = Find(buyer, request);
            if (existing != null) return existing;
            if (request <= 0 || cost <= 0 || !ForgeCatalog.Valid(offer) || orders.Count >= 1024) return null;
            if (owner < 0) owner = buyer;
            int slot = 0; // An upgrade (a companion's star) takes no place.
            if (offer == ForgeOffer.BallistaUpgrade && !CanUpgrade) slot = -1;
            if (!ForgeCatalog.Upgrade(offer))
            {
                bool companion = ForgeCatalog.Companion(offer);
                int capacity = companion ? Math.Max(0, teamLimit) : Mounts;
                var busy = new HashSet<int>(orders.Values.Where(o => InUse(o) && !ForgeCatalog.Upgrade(o.Offer) &&
                    ForgeCatalog.Companion(o.Offer) == companion).Select(o => o.Slot));
                slot = Enumerable.Range(0, capacity).Where(i => !busy.Contains(i)).DefaultIfEmpty(-1).First();
                if (busy.Count >= capacity || (companion && Companions(owner) >= personalLimit)) slot = -1;
            }
            if (orders.Values.Any(o => o.Owner == owner && o.State == Status.Waiting)) slot = -1;
            var order = new Order
            {
                Buyer = buyer, Owner = owner, Request = request, Offer = offer, Cost = cost, Slot = slot,
                Deadline = now + PaymentSeconds, State = slot < 0 ? Status.Rejected : Status.Waiting
            };
            orders.Add((buyer, request), order);
            return order;
        }

        public Order Complete(long buyer, int request, bool paid, double now, Func<int, bool> build)
        {
            Expire(now);
            Order order = Find(buyer, request);
            if (order == null || order.State != Status.Waiting) return order;
            order.State = Status.Rejected;
            if (paid && build(order.Slot))
            {
                order.Active = true;
                order.State = Status.Purchased;
            }
            return order;
        }

        public void RetireCompanion(int slot)
        {
            foreach (Order order in orders.Values)
                if (ForgeCatalog.Companion(order.Offer) && order.Slot == slot &&
                    order.State == Status.Purchased && order.Active) order.Active = false;
            // Keep Purchased as the terminal receipt, so a late acknowledgement cannot respawn it or refund it.
        }
    }

    internal sealed class ForgePayment
    {
        public readonly int Run;
        public readonly int Request;
        public readonly int Cost;
        public readonly ForgeOffer Offer;
        public bool Answered { get; private set; }
        public bool Paid { get; private set; }
        public bool Settled { get; private set; }
        public ForgePayment(int run, int request, int cost, ForgeOffer offer = ForgeOffer.Ballista)
        { Run = run; Request = request; Cost = cost; Offer = offer; }

        public bool Pay(int price, bool eligible, int balance, Action<int> debit)
        {
            if (Settled || Answered) return Paid;
            Answered = true;
            if (!eligible || price != Cost || Cost <= 0 || balance < Cost) return false;
            debit(Cost);
            Paid = true;
            return true;
        }

        public void Settle(bool purchased, Action<int> refund)
        {
            if (Settled) return;
            Settled = true;
            if (Paid && !purchased) refund(Cost);
        }
    }
}
