using System.Collections.Generic;
using System.Reflection;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet.Bots
{
    /// <summary>
    /// The bot viking: a copy of the Player prefab with the player's controls swapped for the
    /// game's creature AI. It keeps the player's body, animations and gear visuals, so a bot
    /// wears and swings the armory's gear like anyone else. Registered on every game (everyone
    /// runs the mod), so all players see the same bots.
    /// </summary>
    internal static class BotPrefab
    {
        public const string Name = "ValhallaGauntlet_BotViking";

        /// <summary>A humanoid creature whose AI settings the bots start from.</summary>
        private const string AiTemplate = "Goblin";

        /// <summary>Player components that only work on the local player, or that a bot doesn't need.</summary>
        private static readonly string[] PlayerOnly = { "PlayerController", "Talker", "Player", "Skills" };

        public static void Register() => PrefabManager.OnVanillaPrefabsAvailable += Create;

        private static void Create()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;

            GameObject template = PrefabManager.Instance.GetPrefab(AiTemplate);
            MonsterAI templateAi = template ? template.GetComponent<MonsterAI>() : null;
            if (!templateAi)
            {
                Jotunn.Logger.LogWarning($"No '{AiTemplate}' to copy AI settings from; bots are off.");
                return;
            }

            GameObject bot = PrefabManager.Instance.CreateClonedPrefab(Name, "Player");
            Player player = bot.GetComponent<Player>();

            var humanoid = bot.AddComponent<Humanoid>();
            CopyFields(player, humanoid, typeof(MonoBehaviour));
            humanoid.m_name = "Viking";
            humanoid.m_faction = Character.Faction.Players;
            humanoid.m_group = "";
            humanoid.m_boss = false;
            humanoid.m_health = 100f;
            humanoid.m_defaultItems = new GameObject[0];
            humanoid.m_randomWeapon = new GameObject[0];
            humanoid.m_randomArmor = new GameObject[0];
            humanoid.m_randomShield = new GameObject[0];

            var ai = bot.AddComponent<MonsterAI>();
            CopyFields(templateAi, ai, typeof(MonoBehaviour));
            ai.m_viewRange = 50f;
            ai.m_alertRange = 50f;
            ai.m_enableHuntPlayer = false;
            ai.m_attackPlayerObjects = false;
            ai.m_fleeIfLowHealth = 0f;
            ai.m_fleeIfHurtWhenTargetCantBeReached = false;
            ai.m_fleeIfNotAlerted = false;
            ai.m_afraidOfFire = false;
            ai.m_avoidFire = false;
            ai.m_aggravatable = false;
            ai.m_passiveAggresive = false;
            ai.m_sleeping = false;
            ai.m_randomMoveRange = 2f;
            ai.m_consumeItems = new List<ItemDrop>();
            ai.m_idleSound = new EffectList();
            ai.m_alertedEffects = new EffectList();
            ai.m_spawnMessage = "";
            ai.m_deathMessage = "";

            foreach (string type in PlayerOnly)
            {
                Component c = bot.GetComponent(type);
                if (c) Object.DestroyImmediate(c);
            }

            // A bot leaves with the host instead of staying in the world's save.
            bot.GetComponent<ZNetView>().m_persistent = false;
            bot.tag = "Untagged";
            bot.AddComponent<GauntletBot>();

            PrefabManager.Instance.AddPrefab(new CustomPrefab(bot, fixReference: false));
            Jotunn.Logger.LogInfo("Bot viking ready: " +
                                  string.Join(", ", System.Linq.Enumerable.Select(bot.GetComponents<Component>(), c => c.GetType().Name)));
        }

        /// <summary>Copies every field declared from <paramref name="to"/>'s type down to (not including) <paramref name="upTo"/>.</summary>
        private static void CopyFields(Component from, Component to, System.Type upTo)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (System.Type t = to.GetType(); t != null && t != upTo; t = t.BaseType)
            {
                foreach (FieldInfo field in t.GetFields(flags)) field.SetValue(to, field.GetValue(from));
            }
        }
    }
}
