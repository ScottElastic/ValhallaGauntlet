using System.Collections.Generic;

namespace ValhallaGauntlet.Run
{
    /// <summary>A single intermission's explicit, revocable votes. Abstention is not consent.</summary>
    internal sealed class CurseBallot
    {
        private readonly HashSet<long> eligible = new HashSet<long>();
        private readonly HashSet<long> yes = new HashSet<long>();
        public int Id { get; private set; }
        public bool Open { get; private set; }
        public int EligibleCount => eligible.Count;
        public int YesCount => yes.Count;
        public bool HasMajority => eligible.Count > 0 && yes.Count > eligible.Count / 2;
        public bool CanVote(long voter) => Open && eligible.Contains(voter);
        public bool IsYes(long voter) => yes.Contains(voter);

        public void Begin(int id, IEnumerable<long> voters)
        {
            Clear();
            Id = id;
            Open = true;
            Refresh(voters);
        }

        public void Refresh(IEnumerable<long> voters)
        {
            if (!Open) return;
            eligible.Clear();
            eligible.UnionWith(voters);
            yes.IntersectWith(eligible);
        }

        public bool Vote(int id, long voter, bool accept)
        {
            if (id != Id || !CanVote(voter)) return false;
            if (accept) yes.Add(voter);
            else yes.Remove(voter);
            return true;
        }

        public bool Close()
        {
            if (!Open) return false;
            bool passed = HasMajority;
            Open = false;
            return passed;
        }

        public void Clear()
        {
            Id = 0;
            Open = false;
            eligible.Clear();
            yes.Clear();
        }
    }
}
