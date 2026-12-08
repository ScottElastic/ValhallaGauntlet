using ValhallaGauntlet.Run;

int assertions = 0;
void Check(bool value, string scenario)
{
    if (!value) throw new Exception(scenario);
    assertions++;
}

var vote = new CurseBallot();
Check(!vote.Close(), "No ballot cannot pass");
vote.Begin(1, new long[] { 0 });
Check(!vote.HasMajority, "Solo abstention fails");
Check(!vote.Vote(1, 99, true), "Spectator cannot vote");
Check(!vote.Vote(2, 0, true), "Wrong round cannot vote");
Check(vote.Vote(1, 0, true) && vote.HasMajority, "Host peer zero can opt in solo");
vote.Vote(1, 0, true);
Check(vote.YesCount == 1, "Retransmission is idempotent");
vote.Vote(1, 0, false);
Check(!vote.HasMajority, "Withdrawal revokes consent");
vote.Vote(1, 0, true);
Check(vote.Close(), "Solo opt-in passes at deadline");
Check(!vote.Close() && !vote.Vote(1, 0, false), "Closed ballot cannot resolve twice or change");

vote.Begin(2, new long[] { 0, 10 });
vote.Vote(2, 0, true);
Check(!vote.HasMajority && !vote.Close(), "One of two is a tie, not a majority");
vote.Begin(3, new long[] { 0, 10, 20 });
vote.Vote(3, 0, true);
vote.Vote(3, 10, true);
Check(vote.HasMajority, "Two of three passes");
vote.Refresh(new long[] { 0, 20 });
Check(vote.YesCount == 1 && !vote.HasMajority, "Disconnected yes voter loses vote");
vote.Refresh(new long[] { 0, 10, 20 });
Check(vote.YesCount == 1 && !vote.IsYes(10), "Reconnected voter must opt in again");
vote.Refresh(new long[] { 0 });
Check(vote.HasMajority, "Departed abstainers no longer count");
vote.Refresh(Array.Empty<long>());
Check(!vote.HasMajority && !vote.Close(), "Empty electorate never passes");

vote.Begin(4, new long[] { 0, 10 });
vote.Vote(4, 0, true);
vote.Clear();
Check(!vote.Vote(4, 10, true) && !vote.Close(), "Host cancellation invalidates pending votes");
vote.Begin(5, new long[] { 0, 10, 20, 30 });
Check(!vote.Vote(4, 0, true), "Previous wave packet rejected in new wave");
vote.Vote(5, 0, true);
vote.Vote(5, 10, true);
Check(!vote.HasMajority, "Two of four is a tie");
vote.Vote(5, 20, true);
Check(vote.HasMajority && vote.Close(), "Three of four passes");
vote.Begin(6, new long[] { 0, 0 });
Check(vote.EligibleCount == 1 && vote.YesCount == 0, "Next wave clears consent and deduplicates voters");
Console.WriteLine($"PASS: {assertions} curse ballot assertions");
