using BepInEx;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    // The arena, lockers and tethers need code on every player's game, so everyone in
    // the world must run Valhalla Gauntlet, at the same minor version.
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    internal class ValhallaGauntletPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.valhallagauntlet.valheim";
        public const string PluginName = "ValhallaGauntlet";
        public const string PluginVersion = "1.6.2";

        private void Awake()
        {
            GauntletConfig.Bind(Config);
            CommandManager.Instance.AddConsoleCommand(new ArenaCommand());
            new Harmony(PluginGUID).PatchAll();
            gameObject.AddComponent<GauntletRun>();
            gameObject.AddComponent<TrialRoom>();
            gameObject.AddComponent<GauntletChains>();
            gameObject.AddComponent<CurseEffects>();
            gameObject.AddComponent<LavaFloor>();
            gameObject.AddComponent<SnowFloor>();
            gameObject.AddComponent<PerkEffects>();
            gameObject.AddComponent<PerkFx>();
            gameObject.AddComponent<GauntletArt>();
            gameObject.AddComponent<UltimateEffects>();
            gameObject.AddComponent<TrapEffects>();
            gameObject.AddComponent<Armory.ForgeShop>();
            gameObject.AddComponent<PerchGuard>();
            gameObject.AddComponent<Polymorph>();
            gameObject.AddComponent<MonsterTraitEffects>();
            gameObject.AddComponent<FallenGallery>();
            gameObject.AddComponent<Ui.GauntletHud>();
            gameObject.AddComponent<Ui.PerkPanel>();
            gameObject.AddComponent<Ui.ForgeShopPanel>();
            gameObject.AddComponent<Ui.GauntletPanel>();
            gameObject.AddComponent<Arena.ArenaPlacement>();
            Bots.BotPrefab.Register();
            Arena.ArenaProps.Register();
            TrapModels.Register();
            Armory.StaffClones.Register();
            Armory.MageRobeClones.Register();
#if DEBUG
            DevDump.Hook();
            DevWearCommand.Register();
            DevDieCommand.Register();
            DevTurnCommand.Register();
            DevHitCommand.Register();
#endif

            Jotunn.Logger.LogInfo($"{PluginName} {PluginVersion} loaded. In game, press {GauntletConfig.PanelKey.Value} for the gauntlet panel: create an arena, learn how to play, or find the way in.");
        }
    }
}
