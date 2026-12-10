using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Armory
{
    // Pure transaction state: the host reserves a mount before asking the inventory owner to pay.
    internal sealed class BallistaPurchases
    {
        public const int Mounts = 4;
        public const double PaymentSeconds = 20;
        public enum Status { Waiting, Purchased, Rejected }
        public sealed class Order
        {
            public long Buyer;
            public int Request;
            public int Slot;
            public int Cost;
            public double Deadline;
            public Status State;
        }

        private readonly Dictionary<(long, int), Order> orders = new Dictionary<(long, int), Order>();
        public Order Find(long buyer, int request) => orders.TryGetValue((buyer, request), out Order order) ? order : null;
        public int Purchased => orders.Values.Count(o => o.State == Status.Purchased);
        public void Clear() => orders.Clear();
        public void Expire(double now)
        {
            foreach (Order o in orders.Values)
                if (o.State == Status.Waiting && now >= o.Deadline) o.State = Status.Rejected;
        }

        public Order Reserve(long buyer, int request, int cost, double now)
        {
            Expire(now);
            Order existing = Find(buyer, request);
            if (existing != null) return existing;
            if (request <= 0 || cost <= 0 || orders.Count >= 1024) return null;
            var busy = new HashSet<int>(orders.Values.Where(o => o.State != Status.Rejected).Select(o => o.Slot));
            int slot = Enumerable.Range(0, Mounts).Where(i => !busy.Contains(i)).DefaultIfEmpty(-1).First();
            // Limit each player to one pending payment, even if two requests arrive together.
            if (orders.Values.Any(o => o.Buyer == buyer && o.State == Status.Waiting)) slot = -1;
            var order = new Order
            {
                Buyer = buyer, Request = request, Cost = cost, Slot = slot,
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
            // A failure or exception releases the reservation. Repeated acknowledgements never build twice.
            order.State = Status.Rejected;
            if (paid && build(order.Slot)) order.State = Status.Purchased;
            return order;
        }
    }

    internal sealed class BallistaPayment
    {
        public readonly int Run;
        public readonly int Request;
        public readonly int Cost;
        public bool Answered { get; private set; }
        public bool Paid { get; private set; }
        public bool Settled { get; private set; }
        public BallistaPayment(int run, int request, int cost) { Run = run; Request = request; Cost = cost; }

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
