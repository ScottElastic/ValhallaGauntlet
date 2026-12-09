using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Armory;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// A fighter's own side of a run, on every player's game. When the host's run takes them in,
    /// their skills (and, by default, their inventory) are put aside and their skills raised, so
    /// anyone can pick up any weapon; when the run ends, everything is given back as it was.
    ///
    /// What was put aside is saved with the character, so it survives a crash or quitting
    /// mid-run: leaving a run any other way than its end gives it back the next time the
    /// character spawns.
    /// </summary>
    internal static class RunSnapshot
    {
        public const string JoinRpc = "ValhallaGauntlet_Join";
        public const string LeaveRpc = "ValhallaGauntlet_Leave";

        /// <summary>On tombstones and dropped items of a run, the run's id. The host clears them away when the run ends.</summary>
        public static readonly int RunItemKey = "ValhallaGauntlet.RunItem".GetStableHashCode();

        private const string DataKey = "ValhallaGauntlet.PutAside";
        private const int DataVersion = 1;

        /// <summary>The run this game's player fights in, or 0. Not saved: logging out leaves the run.</summary>
        public static int ActiveRun { get; private set; }

        /// <summary>Whether this run put the player's inventory aside, so what they drop or die with belongs to the run.</summary>
        public static bool GearPutAside { get; private set; }

        private static int skillLevel;
        private static bool restoreOnSpawn;

        // ---- From the host

        /// <summary>Takes this game's player into a run: puts their things aside and raises their skills.</summary>
        public static void Join(int runId, int level, bool putAside)
        {
            Player player = Player.m_localPlayer;
            if (!player || player.IsDead() || runId == 0 || ActiveRun == runId) return;

            // Left over from a run that never gave it back: give that back first, so nothing is put aside twice.
            if (HasPutAside(player)) Restore(player);

            if (!Save(player, runId, putAside)) return;
            if (putAside)
            {
                player.UnequipAllItems();
                player.GetInventory().RemoveAll();
            }

            ActiveRun = runId;
            GearPutAside = putAside;
            RunCoins.Reset();
            skillLevel = level;
            restoreOnSpawn = false;
            SetSkills(player, exact: true);
            if (putAside) InventoryRows.Widen(player);

            string what = putAside ? "Your gear and skills are" : "Your skills are";
            string raised = level > 0 ? $" Every skill is {level} for now, and grows with every wave." : "";
            player.Message(MessageHud.MessageType.TopLeft, $"{what} put aside until the run ends.{raised}");
            Jotunn.Logger.LogInfo($"Joined run {runId}: gear put aside {putAside}, skills raised to {level}.");
        }

        /// <summary>The run is over for this game's player: gives back what was put aside, now or when they respawn.</summary>
        public static void Leave(int runId)
        {
            if (ActiveRun != 0 && runId != 0 && runId != ActiveRun) return;
            FallenGallery.Clear();
            ActiveRun = 0;
            GearPutAside = false;

            Player player = Player.m_localPlayer;
            if (!player || player.IsDead())
            {
                restoreOnSpawn = true;
                return;
            }

            if (HasPutAside(player)) Restore(player);
        }

        /// <summary><c>arena restore</c>: a way out if something went wrong and nothing came back.</summary>
        public static string RestoreCommand()
        {
            Player player = Player.m_localPlayer;
            if (!player) return "Load a world first.";
            if (ActiveRun != 0) return "You're in a run. Your things come back when it ends (or type 'arena stop' if you're the host).";
            if (!HasPutAside(player)) return "Nothing of yours is put aside.";
            return Restore(player) ? "Your gear and skills are back." : "Couldn't give your things back. See BepInEx/LogOutput.log.";
        }

        // ---- Saving and restoring

        private static bool HasPutAside(Player player) => player.m_customData.ContainsKey(DataKey);

        private static bool Save(Player player, int runId, bool withInventory)
        {
            try
            {
                var pkg = new ZPackage();
                pkg.Write(DataVersion);
                pkg.Write(runId);
                pkg.Write(withInventory);

                var inventory = new ZPackage();
                if (withInventory) player.GetInventory().Save(inventory);
                pkg.Write(inventory);

                var skills = new ZPackage();
                player.GetSkills().Save(skills);
                pkg.Write(skills);

                player.m_customData[DataKey] = pkg.GetBase64();
                return true;
            }
            catch (System.Exception e)
            {
                Jotunn.Logger.LogError($"Couldn't put your things aside, so they stay with you: {e}");
                return false;
            }
        }

        private static bool Restore(Player player)
        {
            if (!player.m_customData.TryGetValue(DataKey, out string data)) return false;
            try
            {
                var pkg = new ZPackage(data);
                int version = pkg.ReadInt();
                if (version != DataVersion) throw new System.InvalidOperationException($"unknown data version {version}");
                int runId = pkg.ReadInt();
                bool withInventory = pkg.ReadBool();
                ZPackage inventory = pkg.ReadPackage();
                ZPackage skills = pkg.ReadPackage();

                if (withInventory)
                {
                    // The run's gear goes; what was put aside comes back, worn as it was, in the usual four rows.
                    player.UnequipAllItems();
                    player.GetInventory().RemoveAll();
                    InventoryRows.Narrow(player);
                    player.GetInventory().Load(inventory);
                    player.EquipInventoryItems();
                }

                player.GetSkills().Load(skills);
                player.m_customData.Remove(DataKey);

                player.Message(MessageHud.MessageType.TopLeft,
                    withInventory ? "Your own gear and skills are back." : "Your skills are back as they were.");
                Jotunn.Logger.LogInfo($"Gave back what run {runId} put aside (inventory: {withInventory}).");
                return true;
            }
            catch (System.Exception e)
            {
                // Keep the saved copy: nothing is lost, and 'arena restore' can try again.
                Jotunn.Logger.LogError($"Couldn't give back what a run put aside: {e}");
                return false;
            }
        }

        /// <summary>
        /// Every skill at the run's level: exactly, when the run starts (so a player's own high
        /// skills don't carry in), and at least, after that (so what they learn in the run stays).
        /// </summary>
        private static void SetSkills(Player player, bool exact)
        {
            if (skillLevel <= 0) return;
            Skills skills = player.GetSkills();
            foreach (Skills.SkillDef def in skills.m_skills)
            {
                if (def.m_skill == Skills.SkillType.None) continue;
                Skills.Skill skill = skills.GetSkill(def.m_skill);
                if (!exact && skill.m_level >= skillLevel) continue;
                skill.m_level = skillLevel;
                skill.m_accumulator = 0f;
            }
        }

        private static void RaiseSkills(Player player) => SetSkills(player, exact: false);

        /// <summary>The host says what the skills are at for this wave: they go up with each one.</summary>
        public static void SkillsFor(int level)
        {
            Player player = Player.m_localPlayer;
            if (ActiveRun == 0 || level <= skillLevel || skillLevel <= 0 || !player || player.IsDead() || !HasPutAside(player)) return;
            skillLevel = Mathf.Min(100, level);
            RaiseSkills(player);
            player.Message(MessageHud.MessageType.TopLeft, $"Your skills grow: every skill is at least {skillLevel} now.");
        }

        /// <summary>
        /// Back from the dead in the middle of a run: skills raised again (a death lowers them). On
        /// a fresh login, or once the run is over: everything back.
        /// </summary>
        private static void OnSpawned(Player player)
        {
            if (!HasPutAside(player)) return;
            if (ActiveRun == 0 || restoreOnSpawn)
            {
                restoreOnSpawn = false;
                Restore(player);
            }
            else
            {
                RaiseSkills(player);
                if (GearPutAside) InventoryRows.Widen(player); // a new body comes with four rows
                RunCoins.OnSpawned(player);
            }
        }

        /// <summary>Only the host gives run orders.</summary>
        internal static bool FromHost(long sender)
        {
            ZNet net = ZNet.instance;
            if (!net) return false;
            if (net.IsServer()) return ZRoutedRpc.instance != null && sender == ZRoutedRpc.instance.m_id;
            ZNetPeer server = net.GetServerPeer();
            return server != null && sender == server.m_uid;
        }

        // ---- Patches, on every game

        /// <summary>A new world session: not in a run, and the run messages are listened for.</summary>
        [HarmonyPatch(typeof(Game), nameof(Game.Start))]
        private static class GameStart
        {
            private static void Postfix()
            {
                ActiveRun = 0;
                GearPutAside = false;
                restoreOnSpawn = false;

                ZRoutedRpc.instance.Register<int, int, bool>(JoinRpc, (sender, run, level, putAside) =>
                {
                    if (FromHost(sender)) Join(run, level, putAside);
                });
                ZRoutedRpc.instance.Register<int>(LeaveRpc, (sender, run) =>
                {
                    if (FromHost(sender)) Leave(run);
                });
                GauntletPlayers.RegisterRpc();
                GauntletChains.RegisterRpc();
                GauntletCurses.RegisterRpc();
                GauntletTraps.RegisterRpc();
                MonsterTraitEffects.RegisterRpc();
                GauntletScore.RegisterRpc();
                Ui.GauntletHud.RegisterRpc();
                Arena.ArenaProps.RegisterRpc();
                GauntletSounds.RegisterRpc();
                Ui.PerkPanel.RegisterRpc();
                PerkEffects.RegisterRpc();
                PerkFx.RegisterRpc();
                GauntletRun.RegisterPerkRpc();
                GauntletRun.RegisterUltimateRpc();
                GauntletRun.RegisterPathRpc();
                RunCoins.RegisterRpc();
                UltimateEffects.RegisterRpc();
                PerkEffects.Reset();
                FallenGallery.RegisterRpc();
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
        private static class PlayerSpawned
        {
            private static void Postfix(Player __instance)
            {
                if (__instance == Player.m_localPlayer) OnSpawned(__instance);
            }
        }

        /// <summary>A fighter's tombstone holds the run's gear, so the run clears it away when it ends.</summary>
        [HarmonyPatch(typeof(TombStone), nameof(TombStone.Setup))]
        private static class TombStoneSetup
        {
            private static void Postfix(TombStone __instance)
            {
                if (ActiveRun == 0 || !GearPutAside || !__instance.m_nview || !__instance.m_nview.IsValid()) return;
                __instance.m_nview.GetZDO().Set(RunItemKey, ActiveRun);
            }
        }

        /// <summary>So is what a fighter drops: none of it leaves the arena once the run is over.</summary>
        [HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.DropItem))]
        private static class DropItem
        {
            private static void Postfix(ItemDrop __result)
            {
                if (ActiveRun == 0 || !GearPutAside || !__result || !__result.m_nview || !__result.m_nview.IsValid()) return;
                if (__result.m_nview.GetZDO().GetInt(ArmoryStock.RestockKey) != 0) return;
                __result.m_nview.GetZDO().Set(RunItemKey, ActiveRun);
            }
        }
    }
}
