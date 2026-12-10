using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Armory;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The host's part in paths (<see cref="FighterPaths"/>) and in the skills that grow with the
    /// waves. Each player chooses warrior, archer or mage once, between the waves at the start
    /// (the perk panel, or <c>arena path</c>); the armory then stocks their wardrobe with their
    /// path's gear for the biome, and their perk offers lean their path's way. Anyone who hasn't
    /// chosen when the wave is about to start is a warrior.
    /// </summary>
    internal partial class GauntletRun
    {
        /// <summary>A player chooses their path: its number.</summary>
        public const string PathRpc = "ValhallaGauntlet_Path";

        public static void RegisterPathRpc()
        {
            ZRoutedRpc.instance.Register<int>(PathRpc, (sender, path) =>
            {
                if (ZNet.instance && ZNet.instance.IsServer() && Instance) Instance.OnPathPick(sender, path);
            });
        }

        /// <summary>
        /// Every skill's level for <paramref name="wave"/>: <c>StartSkill</c>, and <c>SkillPerWave</c>
        /// more for each wave after the first, up to 100. 0 leaves skills alone.
        /// </summary>
        public static int SkillFor(int wave)
        {
            int start = GauntletConfig.StartSkill.Value;
            if (start <= 0) return 0;
            return Mathf.Clamp(start + Mathf.Max(0, GauntletConfig.SkillPerWave.Value) * (Mathf.Max(1, wave) - 1), 1, 100);
        }

        /// <summary>A player chose their path from the panel or the command. Only once, and between waves.</summary>
        public void OnPathPick(long sender, int path)
        {
            if (!IsActive) return;
            Fighter f = PlayerFighter(sender);
            if (f == null || !FighterPaths.Valid(path)) return;

            if (FighterPaths.Valid(f.Path))
            {
                GauntletPlayers.Message(Who(f), MessageHud.MessageType.Center,
                    $"You're on the {FighterPaths.Name(f.Path)} path for this run.");
                SendHud();
                return;
            }

            if (Phase != RunPhase.Intermission)
            {
                GauntletPlayers.Message(Who(f), MessageHud.MessageType.Center, "Paths are chosen between waves.");
                return;
            }

            TakePath(f, (FighterPath)path, chosen: true);
            SendHud();
        }

        /// <summary>
        /// The wave is about to start: anyone who hasn't chosen a path is a warrior, with the
        /// gear to match in their wardrobe, while there's still time to grab it.
        /// </summary>
        private void AssignMissingPaths()
        {
            bool any = false;
            foreach (Fighter f in fighters.Where(f => !f.IsBot && !FighterPaths.Valid(f.Path)))
            {
                TakePath(f, FighterPaths.Default, chosen: false);
                any = true;
            }

            if (any) SendHud();
        }

        /// <summary>The fighter walks <paramref name="path"/>: their wardrobe gets its gear now, and their perk offer leans its way.</summary>
        private void TakePath(Fighter f, FighterPath path, bool chosen)
        {
            f.Path = (int)path;
            int tier = PerkTier();
            ArmoryStock.StationOrder order = Outfit(f, tier);
            string placed = order != null ? ArmoryStock.StockStations(site, new List<ArmoryStock.StationOrder> { order }, tier, rng) : "-";
            f.Perks.Reroll(Dice(f));
            bool ultimate = OfferUltimate(f);

            string name = FighterPaths.Name(path);
            if (chosen)
            {
                string food = path == FighterPath.Mage ? ", eitr food included" : "";
                Announce($"{f.Name} takes the {name} path! Their gear is waiting in their wardrobe in the armory{food}.");
            }
            else
            {
                Announce($"{f.Name} didn't choose a path, so it's the {name}'s. Their gear is in their wardrobe: quick, grab it!");
            }

            Jotunn.Logger.LogInfo($"{f.Name} is a {name}. Stocked {placed}.");
            if (ultimate)
            {
                GauntletPlayers.Message(Who(f), MessageHud.MessageType.Center,
                    $"Your {name} ultimates are on offer: choose yours in the perk panel [{Ui.PerkPanel.KeyName}].");
            }
        }
    }
}
