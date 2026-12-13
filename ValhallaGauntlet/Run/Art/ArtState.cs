using System;

namespace ValhallaGauntlet.Run
{
    // Packed on the owner, decoded on each viewer. Never send per-frame animation progress.
    internal static class ArtState
    {
        internal const int Rage = 1, Shield = 2, Mana = 4, Flight = 8, Shedding = 16, Horn = 32, Saved = 64;

        internal static int Pack(bool rage, bool shield, bool mana, float flightLeft, bool horn, bool saved, int charges) =>
            (rage ? Rage : 0) | (shield ? Shield : 0) | (mana ? Mana : 0) |
            (flightLeft > 0 ? Flight : 0) | (flightLeft > 0 && flightLeft <= 2 ? Shedding : 0) |
            (rage && horn ? Horn : 0) | (saved ? Saved : 0) | (Math.Min(2, Math.Max(0, charges)) << 8);

        internal static int Charges(int flags) => Math.Min(2, (flags >> 8) & 3);

        internal static int Remaining(int steps, int spent, int lastWave, int wave) =>
            Math.Max(0, steps - (lastWave == wave ? spent : 0));

        // Forge pets and Wolf Pack carry the ally tag. Loki leaves the wave tag in
        // place and switches tame state. Einherjar already have their own spectral look.
        internal static bool FriendlyBody(bool ally, bool waveMonster, bool joined, bool tamed, bool einherjar) =>
            !einherjar && (ally || (waveMonster && !joined && tamed));

        // Stroke pairs on a 3-by-3 grid, indexed by Ultimate. The last face is the hex.
        internal static readonly string[] Strokes = {
            "171535", "170408", "170826", "170204", "170426", "170228",
            "08260268", "170626", "171315", "060228", "170424", "17022628",
            "04066228", "170242", "171335", "08261735", "170828"
        };
    }
}
