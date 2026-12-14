using System;

namespace ValhallaGauntlet.Run
{
    internal enum TrialResult { Playing, Won, Lost, Cancelled }

    /// <summary>One optional fight, never a numbered wave. Only the run leader mutates this.</summary>
    internal sealed class SecretTrial
    {
        public const int Barrels = 6;
        public const int HitsPerBarrel = 5;
        public const int CoinLoss = 5;
        public const int HoldSeconds = 25;
        public const int RelayStops = 3;
        public const float HoldRadius = 3f, RelayRadius = 2f;
        public static bool Opens(int beatenWave, bool cleared) => cleared && beatenWave is 5 or 10 or 15 or 20 or 25;
        public static string Name(int wave) => wave switch
        {
            5 => "The Boar Pit", 10 => "The Black Mire", 15 => "Camp Raid",
            20 => "Blood Oath", 25 => "The Last Light", _ => ""
        };
        public static int Reward(int wave) => Opens(wave, true) ? wave + 5 : 0;
        public static string Goal(int wave) => wave switch
        {
            5 => "Survive the stampede",
            10 => "Kill the leeches. Tar slows you down",
            15 => "Keep at least one barrel standing",
            20 => "Hold the platform for 25 seconds in total",
            25 => "Light three braziers in order and return to the center",
            _ => ""
        };
        public static string Risk(int wave) => wave switch
        {
            15 => "Wipe or lose every barrel: lose all run coins, companions and ballistas",
            20 or 25 => "Wipe or time out: lose up to 5 coins each",
            _ => "Wipe: lose up to 5 coins each"
        };

        public readonly int Wave, Total, Group;
        public bool Timed => Wave is 20 or 25;
        public float Limit => Wave == 20 ? 60 : 30;
        public float Elapsed { get; private set; }
        public float Held { get; private set; }
        public int Lit { get; private set; }
        public bool Occupied { get; private set; }
        // One integer on the wire. Barrels, platform occupancy or the next relay stop.
        public int Display => Raid ? Supplies : Wave == 20 ? (Occupied ? 1 : 0) : Lit;
        private bool Complete => Wave == 20 ? Held >= HoldSeconds : Lit > RelayStops;

        // The leader scores the same mark that clients render. Stop three is the return home.
        public static (float X, float Z) Mark(int wave, int step) => wave != 25 ? (0, 0) : step switch
        {
            0 => (-8, -6),
            1 => (8, -6),
            2 => (0, 9),
            _ => (0, 0)
        };

        public bool OnMark(float x, float y, float z)
        {
            if (!Timed || y < -.2f || y > .55f) return false;
            var (u, v) = Mark(Wave, Lit);
            float r = Wave == 20 ? HoldRadius : RelayRadius;
            return (x - u) * (x - u) + (z - v) * (z - v) <= r * r;
        }

        // One shared clock regardless of how many teammates are inside the ring.
        public void Advance(float seconds, bool inside)
        {
            if (!Timed || seconds <= 0 || Elapsed >= Limit || Complete) return;
            seconds = Math.Min(seconds, Limit - Elapsed);
            Elapsed += seconds;
            Occupied = inside;
            if (!inside) return;
            if (Wave == 20) Held = Math.Min(HoldSeconds, Held + seconds);
            else ++Lit;
        }

        public string Prefab => Wave switch
        {
            5 => "Boar", 10 => "Leech", 15 => "Dverger",
            20 => Spawned % 3 == 2 ? "Troll" : "GoblinBrute",
            25 => Spawned % 3 == 2 ? "Fenring" : "Wolf",
            _ => throw new InvalidOperationException()
        };
        public bool Raid => Wave == 15;
        public int Spawned { get; private set; }
        public int Left => Total - Spawned;
        public int Supplies { get; private set; }
        public int Remaining { get; private set; }
        public int Integrity { get; private set; }

        public SecretTrial(int wave, int players, float size)
        {
            if (!Opens(wave, true)) throw new ArgumentOutOfRangeException(nameof(wave));
            Wave = wave;
            int extra = Math.Max(0, Math.Min(10, players) - 1);
            int count = wave switch
            {
                5 => 24 + 6 * extra, 10 => 12 + 4 * extra, 15 => 8 + 3 * extra,
                20 => 3 + extra, _ => 5 + extra
            };
            if (Timed)
            {
                Group = Math.Min(10, Math.Max(2, (int)Math.Round(count * size)));
                Total = Group * (wave == 20 ? 6 : 5);
                return;
            }
            int max = wave == 5 ? 72 : wave == 10 ? 48 : 32;
            Total = Math.Min(max, Math.Max(wave == 5 ? 12 : 4, (int)Math.Round(count * size)));
            Group = Math.Min(Raid ? 10 : 18, (Total + (Raid ? 1 : 2)) / (Raid ? 2 : 3));
            if (!Raid) return;
            Remaining = Barrels;
            Integrity = Barrels * HitsPerBarrel;
            for (int i = 0; i < Barrels; i++) Supplies |= HitsPerBarrel << (i * 4);
        }

        public static int Hits(int supplies, int slot) => (supplies >> (4 * slot)) & 15;

        public bool Hit(int slot)
        {
            if (!Raid || slot < 0 || slot >= Barrels || Hits(Supplies, slot) == 0) return false;
            Supplies -= 1 << (slot * 4);
            if (Hits(Supplies, slot) == 0) Remaining--;
            Integrity--;
            return true;
        }

        // Eight of each level in a normal solo run. No pack is all two-stars.
        public int NextLevel() => Wave switch
        {
            5 => 1 + Spawned % 3, 10 => 2 + Spawned % 2, 25 => 3, _ => 1
        };
        public void Added() => Spawned++;
        public int Batch(int live, float elapsed)
        {
            if (Timed)
            {
                if (Spawned > 0 && elapsed < (Wave == 20 ? 9 : 6)) return 0;
                return Math.Min(Left, Math.Min(Group, Math.Max(0, Math.Min(Group * 2, 14) - live)));
            }
            if (Spawned > 0 && (elapsed < 3 || (live > Group / 3 && elapsed < (Raid ? 22 : 12)))) return 0;
            return Math.Min(Left, Math.Min(Group, Math.Max(0, (Raid ? 14 : 24) - live)));
        }

        public TrialResult Result(int standing, int live)
        {
            if (standing == 0 || (Raid && Remaining == 0)) return TrialResult.Lost;
            if (Timed) return Complete ? TrialResult.Won : Elapsed >= Limit ? TrialResult.Lost : TrialResult.Playing;
            return Left == 0 && live == 0 ? TrialResult.Won : TrialResult.Playing;
        }
    }
}
