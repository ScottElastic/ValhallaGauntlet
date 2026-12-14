namespace ValhallaGauntlet.Run
{
    // Only the specific Deep North troll props. Ordinary tree logs and rocks are world objects.
    internal static class TrollDebris
    {
        internal static readonly string[] Prefabs =
        {
            "TrollFrost_Dead", "TrollFrost_Frac", "TrollFrost_Frac_arm", "TrollFrost_Frac_legs",
            "PineTree_Snow_log_half_frost_troll"
        };

        internal static bool Remove(string prefab, bool inside, bool armory, float height) =>
            inside && !armory && height >= -2f && height <= 10f &&
            System.Array.IndexOf(Prefabs, prefab) >= 0;
    }
}
