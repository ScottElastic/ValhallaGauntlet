using System;
using System.Collections.Generic;
using System.Linq;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Perks a fighter picks between waves. Each one can be taken more than once, up to its cap,
    /// and lasts the rest of the run. Their numbers go over the network, so new ones go at the end.
    /// </summary>
    internal enum Perk
    {
        Berserker,
        ThickSkin,
        Hearty,
        DeepLungs,
        SecondWind,
        Featherweight,
        FleetFooted,
        Bloodthirst,
        Mending,
        EitrWell,
    }

    /// <summary>
    /// What each perk is called and does, a step at a time. No game code here, so the tests can
    /// use it; the effects themselves are in <see cref="PerkEffects"/>.
    /// </summary>
    internal static class GauntletPerks
    {
        /// <summary>Perks offered at a time.</summary>
        public const int OfferSize = 3;

        /// <summary>The Mistlands' tier: where eitr comes in.</summary>
        public const int MistlandsTier = 5;

        // What one step of each perk adds.
        public const float BerserkerDamage = 0.10f;
        public const float ThickSkinBlock = 0.08f;
        public const float HeartyHealth = 15f;
        public const float DeepLungsStamina = 15f;
        public const float SecondWindRegen = 0.20f;
        public const float FeatherweightSaving = 0.10f;
        public const float FleetFootedSpeed = 0.05f;
        public const float BloodthirstShare = 0.04f;
        public const float MendingPerSecond = 1f;
        public const float EitrWellEitr = 25f;

        public static readonly Perk[] All = (Perk[])Enum.GetValues(typeof(Perk));

        public static int Count => All.Length;

        public static string Name(Perk perk) => perk switch
        {
            Perk.Berserker => "Berserker",
            Perk.ThickSkin => "Thick Skin",
            Perk.Hearty => "Hearty",
            Perk.DeepLungs => "Deep Lungs",
            Perk.SecondWind => "Second Wind",
            Perk.Featherweight => "Featherweight",
            Perk.FleetFooted => "Fleet-footed",
            Perk.Bloodthirst => "Bloodthirst",
            Perk.Mending => "Mending",
            Perk.EitrWell => "Eitr Well",
            _ => perk.ToString(),
        };

        /// <summary>How many times it can be taken.</summary>
        public static int Cap(Perk perk) => perk switch
        {
            Perk.Berserker => 5,
            Perk.ThickSkin => 4,
            Perk.Hearty => 5,
            Perk.DeepLungs => 5,
            Perk.SecondWind => 5,
            Perk.Featherweight => 4,
            Perk.FleetFooted => 4,
            Perk.Bloodthirst => 4,
            Perk.Mending => 3,
            Perk.EitrWell => 4,
            _ => 1,
        };

        /// <summary>The first tier it's offered in: eitr only matters from the Mistlands on.</summary>
        public static int FirstTier(Perk perk) => perk == Perk.EitrWell ? MistlandsTier : 0;

        /// <summary>What the perk does at <paramref name="steps"/> steps, all of them together.</summary>
        public static string Effect(Perk perk, int steps) => perk switch
        {
            Perk.Berserker => $"+{Percent(BerserkerDamage * steps)} damage to the arena's monsters",
            Perk.ThickSkin => $"{Percent(ThickSkinBlock * steps)} less damage from the arena's monsters",
            Perk.Hearty => $"+{HeartyHealth * steps:0} health",
            Perk.DeepLungs => $"+{DeepLungsStamina * steps:0} stamina",
            Perk.SecondWind => $"stamina comes back {Percent(SecondWindRegen * steps)} faster",
            Perk.Featherweight => $"everything costs {Percent(FeatherweightSaving * steps)} less stamina",
            Perk.FleetFooted => $"+{Percent(FleetFootedSpeed * steps)} jog and run speed",
            Perk.Bloodthirst => $"heal {Percent(BloodthirstShare * steps)} of the damage you deal to the arena's monsters",
            Perk.Mending => $"heal {MendingPerSecond * steps:0.#} health a second",
            Perk.EitrWell => $"+{EitrWellEitr * steps:0} eitr",
            _ => "",
        };

        /// <summary>"1 perk pick", "3 perk picks".</summary>
        public static string Picks(int count) => count == 1 ? "1 perk pick" : $"{count} perk picks";

        /// <summary>"Berserker II".</summary>
        public static string Title(Perk perk, int steps) => steps <= 0 ? Name(perk) : $"{Name(perk)} {Roman(steps)}";

        public static string Roman(int n) => n switch
        {
            1 => "I",
            2 => "II",
            3 => "III",
            4 => "IV",
            5 => "V",
            6 => "VI",
            _ => n.ToString(),
        };

        /// <summary>A perk by name, ignoring case, spaces and dashes: "thickskin", "Fleet-footed".</summary>
        public static bool TryParse(string text, out Perk perk)
        {
            string key = Squash(text);
            foreach (Perk p in All)
            {
                if (Squash(Name(p)) != key && Squash(p.ToString()) != key) continue;
                perk = p;
                return true;
            }

            perk = default;
            return false;
        }

        /// <summary>"Berserker II · Hearty I", or "none".</summary>
        public static string List(IList<int> steps)
        {
            var parts = new List<string>();
            foreach (Perk p in All)
            {
                int n = (int)p < steps.Count ? steps[(int)p] : 0;
                if (n > 0) parts.Add(Title(p, n));
            }

            return parts.Count == 0 ? "none" : string.Join(" · ", parts.ToArray());
        }

        private static string Percent(float share) => $"{Math.Round(share * 100f):0}%";

        private static string Squash(string text) =>
            new string((text ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
    }

    /// <summary>
    /// One fighter's perks, kept by the host: what they have, the picks they've earned and not
    /// spent, and the perks on offer to them. An offer has an id, so a pick made from one that has
    /// since changed (a double click, a late message) is turned down. An offer stays until it's
    /// picked from, so waiting a wave doesn't bring a better one.
    /// </summary>
    internal sealed class PerkSheet
    {
        private readonly int[] steps = new int[GauntletPerks.Count];
        private readonly List<Perk> offer = new List<Perk>();

        /// <summary>Picks earned and not spent yet.</summary>
        public int Picks { get; private set; }

        /// <summary>The offer's id; 0 while nothing is on offer.</summary>
        public int OfferId { get; private set; }

        public IReadOnlyList<Perk> Offer => offer;

        public int Steps(Perk perk) => steps[(int)perk];

        /// <summary>Every perk's steps, by its number.</summary>
        public int[] AllSteps => (int[])steps.Clone();

        /// <summary>Steps taken in all.</summary>
        public int Taken => steps.Sum();

        /// <summary>Whether the perk can still be offered: under its cap, and its tier has come.</summary>
        public bool CanTake(Perk perk, int tier) => steps[(int)perk] < GauntletPerks.Cap(perk) && tier >= GauntletPerks.FirstTier(perk);

        /// <summary>More picks. One who had none gets an offer.</summary>
        public void Grant(int picks, int tier, Random rng, Func<int> nextId)
        {
            if (picks <= 0) return;
            Picks += picks;
            if (offer.Count == 0) Roll(tier, rng, nextId);
        }

        /// <summary>
        /// Takes the perk in <paramref name="slot"/> of the offer the fighter was shown. With picks
        /// left, a new offer comes at once. Nothing happens for an offer that's gone, an empty slot
        /// or no picks.
        /// </summary>
        public bool Take(int offerId, int slot, int tier, Random rng, Func<int> nextId, out Perk taken)
        {
            taken = default;
            if (Picks <= 0 || offerId == 0 || offerId != OfferId || slot < 0 || slot >= offer.Count) return false;
            Perk perk = offer[slot];
            if (steps[(int)perk] >= GauntletPerks.Cap(perk)) return false;

            steps[(int)perk]++;
            Picks--;
            taken = perk;
            offer.Clear();
            OfferId = 0;
            if (Picks > 0) Roll(tier, rng, nextId);
            return true;
        }

        /// <summary>A new offer: up to three different perks this fighter can still take. None once they're all capped.</summary>
        public void Roll(int tier, Random rng, Func<int> nextId)
        {
            offer.Clear();
            List<Perk> pool = GauntletPerks.All.Where(p => CanTake(p, tier)).ToList();
            while (offer.Count < GauntletPerks.OfferSize && pool.Count > 0)
            {
                int i = rng.Next(pool.Count);
                offer.Add(pool[i]);
                pool.RemoveAt(i);
            }

            OfferId = offer.Count > 0 ? nextId() : 0;
        }

        public void Clear()
        {
            Array.Clear(steps, 0, steps.Length);
            offer.Clear();
            Picks = 0;
            OfferId = 0;
        }
    }
}
