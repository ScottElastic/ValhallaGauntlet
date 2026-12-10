using System;

namespace ValhallaGauntlet.Armory
{
    internal enum ForgeOffer { Ballista, Wolf, Asksvin, Moose }

    internal static class ForgeCatalog
    {
        public const int Mounts = 4;
        public const int TeamCompanions = 12;
        public const int PersonalCompanions = 3;
        public static readonly ForgeOffer[] Offers = { ForgeOffer.Ballista, ForgeOffer.Wolf, ForgeOffer.Asksvin, ForgeOffer.Moose };
        public static bool Valid(ForgeOffer offer) => offer >= ForgeOffer.Ballista && offer <= ForgeOffer.Moose;
        public static bool Companion(ForgeOffer offer) => Valid(offer) && offer != ForgeOffer.Ballista;
        public static string Name(ForgeOffer offer) => offer switch
        {
            ForgeOffer.Ballista => "Ballista", ForgeOffer.Wolf => "Wolf",
            ForgeOffer.Asksvin => "Asksvin", ForgeOffer.Moose => "Moose", _ => "Unknown"
        };
        public static string Prefab(ForgeOffer offer) => offer switch
        {
            ForgeOffer.Ballista => "piece_turret", ForgeOffer.Wolf => "Wolf",
            ForgeOffer.Asksvin => "Asksvin", ForgeOffer.Moose => "Moose", _ => ""
        };
        public static int DefaultPrice(ForgeOffer offer) => offer switch
        {
            ForgeOffer.Ballista => 30, ForgeOffer.Wolf => 15, ForgeOffer.Asksvin => 25, ForgeOffer.Moose => 40, _ => 0
        };
        public static string Description(ForgeOffer offer) => offer == ForgeOffer.Ballista
            ? "Unbreakable wall defense. Unlimited ammo for this run."
            : "Tamed ally. Joins each wave and stays until killed. No free respawns.";
    }
}
