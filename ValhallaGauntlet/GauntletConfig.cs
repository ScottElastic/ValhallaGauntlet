using BepInEx.Configuration;
using ValhallaGauntlet.Arena;

namespace ValhallaGauntlet
{
    /// <summary>
    /// Tuning knobs. Admin-only and synced by Jotunn, so every player sees the host's values.
    /// </summary>
    internal static class GauntletConfig
    {
        // 1 - Arena
        public static ConfigEntry<int> WallSegments;
        public static ConfigEntry<int> WallRows;
        public static ConfigEntry<int> Stations;

        public static void Bind(ConfigFile cfg)
        {
            const string arena = "1 - Arena";
            WallSegments = Synced(cfg, arena, "WallSegments", 6, new AcceptableValueRange<int>(4, 12),
                "4 m wall pieces per side of the octagon (odd numbers round up). 6 makes an arena about 58 m across. Applies to the next 'arena build'.");
            WallRows = Synced(cfg, arena, "WallRows", 4, new AcceptableValueRange<int>(3, 8),
                "Height of the arena walls in 2 m rows. Applies to the next 'arena build'.");
            Stations = Synced(cfg, arena, "Stations", 4, new AcceptableValueRange<int>(1, ArenaLayout.MaxStations),
                "Gear stations in the armory: one per player, so this is the most players a run supports. Applies to the next 'arena build'.");
        }

        private static ConfigEntry<T> Synced<T>(ConfigFile cfg, string section, string key, T value,
            AcceptableValueBase range, string description)
        {
            return cfg.Bind(section, key, value,
                new ConfigDescription(description, range, new ConfigurationManagerAttributes { IsAdminOnly = true }));
        }
    }
}
