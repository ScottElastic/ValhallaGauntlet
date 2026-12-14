using System.Collections.Generic;
using HarmonyLib;
using ValhallaGauntlet.Arena;
using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Turns <see cref="SpawnOrder"/>s into creatures in the arena's pens, and keeps them arena
    /// creatures on every player's game.
    ///
    /// The host spawns everything, but whichever game is nearest may end up simulating a
    /// creature. Level, health, hunting and the run tag live on the creature's network object
    /// and travel with it. Faction, loot and the boss "defeated" key are prefab fields the network
    /// doesn't carry, so every game (everyone runs the mod) reapplies them when a tagged creature
    /// loads: see <see cref="CharacterAwake"/>.
    /// </summary>
    internal static class GauntletSpawner
    {
        /// <summary>ZDO key holding the run id. Finds a run's creatures again after a reload.</summary>
        public static readonly int RunKey = "ValhallaGauntlet.Run".GetStableHashCode();

        /// <summary>The most health a creature was given (a boss's share, a Giant's), kept if the game works its health out again.</summary>
        public static readonly int MaxHealthKey = "ValhallaGauntlet.MaxHealth".GetStableHashCode();

        /// <summary>ZDO key marking a creature that joined a wave on its own (see <see cref="Adopt"/>).</summary>
        private static readonly int JoinedKey = "ValhallaGauntlet.Joined".GetStableHashCode();

        private const float PenScatter = 2.5f;

        private static readonly HashSet<string> warnedMissing = new HashSet<string>();

        /// <summary>Spawns one creature at <paramref name="position"/>. Returns null if it couldn't.</summary>
        public static Character Spawn(SpawnOrder order, Vector3 position, int runId)
        {
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(order.Creature.Prefab) : null;
            if (!prefab)
            {
                if (warnedMissing.Add(order.Creature.Prefab))
                {
                    Jotunn.Logger.LogWarning($"Unknown creature prefab '{order.Creature.Prefab}', skipping it.");
                }
                return null;
            }

            Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject go = Object.Instantiate(prefab, position, rotation);

            Character character = go.GetComponent<Character>();
            ZNetView nview = go.GetComponent<ZNetView>();
            if (!character || !nview || !nview.IsValid())
            {
                Jotunn.Logger.LogWarning($"Prefab '{order.Creature.Prefab}' isn't a networked creature, removing it.");
                Despawn(go);
                return null;
            }

            if (order.Boss && order.BossCount == 2)
                nview.GetZDO().Set(GauntletArt.TwinKey, order.BossIndex + 1);
            if (order.Level > 1) character.SetLevel(order.Level);

            // Health lives on the network object and only the owner (us, right now) can set it. A
            // boss's share was clamped before splitting in the planner: clamping here to 5% would
            // give twins too much health when the configured single-boss share is 5%.
            float health = order.Boss ? order.BossHealthFraction : 1f;
            if ((order.Traits & MonsterTrait.Giant) != 0) health *= MonsterTraits.GiantHealth;
            if (!Mathf.Approximately(health, 1f)) SetMostHealth(character, character.GetMaxHealth() * health);
            if (character.GetBaseAI() is MonsterAI monster) monster.SetDespawnInDay(false);

            nview.GetZDO().Set(RunKey, runId);
            nview.GetZDO().Set(MonsterTraitEffects.TraitsKey, (int)order.Traits);
            ApplyArenaRules(character);
            MakeHostile(character);
            return character;
        }

        /// <summary>
        /// Gives a creature this much health, full, and keeps it there if the game works out its
        /// health again (on a new level, say): see <see cref="KeepMostHealth"/>.
        /// </summary>
        internal static void SetMostHealth(Character character, float health)
        {
            health = Mathf.Max(1f, health);
            character.m_nview.GetZDO().Set(MaxHealthKey, health);
            character.SetMaxHealth(health);
            character.SetHealth(health);
        }

        /// <summary>The game works a creature's most health out from its prefab and level; a creature given its own keeps that.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.SetupMaxHealth))]
        private static class KeepMostHealth
        {
            private static void Postfix(Character __instance)
            {
                ZNetView view = __instance.m_nview;
                if (!view || !view.IsValid() || !view.IsOwner()) return;
                float health = view.GetZDO().GetFloat(MaxHealthKey);
                if (health > 0f && Mathf.Abs(__instance.GetMaxHealth() - health) > 0.5f) __instance.SetMaxHealth(health);
            }
        }

        /// <summary>
        /// Makes a creature that turned up in the arena during a wave one of the run's: the roots
        /// the Elder raises, the ticks a Gjall spits out, or anything else hostile that got in. It
        /// follows the arena rules from then on and is cleared with the wave. It's marked as joined,
        /// so it isn't counted: not in the monsters left, and not as a kill. Only the host does this.
        /// </summary>
        public static void Adopt(Character character, int runId)
        {
            ZNetView nview = character ? character.m_nview : null;
            if (!nview || !nview.IsValid()) return;
            if (!nview.IsOwner()) nview.ClaimOwnership();
            if (character.GetBaseAI() is MonsterAI monster) monster.SetDespawnInDay(false);
            nview.GetZDO().Set(RunKey, runId);
            nview.GetZDO().Set(JoinedKey, true);
            ApplyArenaRules(character);
            MakeHostile(character);
        }

        /// <summary>Whether a run's creature joined its wave on its own rather than being spawned by it.</summary>
        public static bool IsJoined(Character character)
        {
            ZNetView nview = character ? character.m_nview : null;
            return nview && nview.IsValid() && nview.GetZDO().GetBool(JoinedKey);
        }

        /// <summary>A point in a pen, scattered a little so a group doesn't spawn inside itself.</summary>
        public static Vector3 PenPoint(ArenaSite site, int pen)
        {
            Vector2 offset = Random.insideUnitCircle * PenScatter;
            Vector3 local = site.Layout.SpawnPoints[pen] + new Vector3(offset.x, 0.3f, offset.y);
            return site.ToWorld(local);
        }

        /// <summary>Where a boss arrives: just inside the arena from a pen's opening.</summary>
        public static Vector3 BossPoint(ArenaSite site, int pen) =>
            site.ToWorld(site.Layout.PenMouths[pen] + Vector3.up * 0.5f);

        public static int GetRunId(Character character)
        {
            ZNetView nview = character ? character.m_nview : null;
            if (!nview || !nview.IsValid()) return 0;
            return nview.GetZDO().GetInt(RunKey);
        }

        /// <summary>
        /// Settings that aren't saved with the creature: one faction (so a mixed wave fights the
        /// players, not itself), no loot unless the config allows it (the armory hands out the
        /// gear), and no world progress from arena bosses.
        /// </summary>
        public static void ApplyArenaRules(Character character)
        {
            if (!character) return;

            // Boss faction is hostile to players but not to the other monster factions.
            character.m_faction = Character.Faction.Boss;
            character.m_defeatSetGlobalKey = "";

            if (!GauntletConfig.CreatureLoot.Value)
            {
                SuppressLoot(character);
            }
        }

        /// <summary>Remove loot only from this instance, never from a shared prefab list.</summary>
        public static void SuppressLoot(Character character)
        {
            CharacterDrop drops = character ? character.GetComponent<CharacterDrop>() : null;
            if (drops) drops.m_drops = new List<CharacterDrop.Drop>();
        }

        // Check the persistent tags at drop time too: a late-arriving tag must not leak loot.
        [HarmonyPatch(typeof(CharacterDrop), nameof(CharacterDrop.GenerateDropList))]
        private static class NoAllyLoot
        {
            private static bool Prefix(CharacterDrop __instance, ref List<KeyValuePair<GameObject, int>> __result)
            {
                Character c = __instance.GetComponent<Character>();
                bool trial = c && c.m_nview && c.m_nview.IsValid() && c.m_nview.GetZDO().GetInt(TrialRoom.TrialKey) != 0;
                if (!trial && GauntletRun.AllyOf(c) == 0 && !GauntletRun.IsPolymorphed(c)) return true;
                __result = new List<KeyValuePair<GameObject, int>>();
                return false;
            }
        }

        /// <summary>Points a creature at the players. Only the game simulating it can.</summary>
        public static void MakeHostile(Character character)
        {
            BaseAI ai = character ? character.GetBaseAI() : null;
            if (!ai || !character.m_nview.IsOwner()) return;

            if (!ai.m_huntPlayer) ai.SetHuntPlayer(true);
            if (!ai.IsAlerted()) ai.Alert();
        }

        private static readonly int DomeCenter = "ValhallaGauntlet.DomeCenter".GetStableHashCode();
        private static readonly int DomeRadius = "ValhallaGauntlet.DomeApothem".GetStableHashCode();
        private static readonly int DomeRim = "ValhallaGauntlet.DomeRim".GetStableHashCode();

        // Each Moder keeps her own arena reference across reloads and changes of owner.
        // Other bosses and wild dragons never get this marker.
        internal static void BindModer(ZDO zdo, ArenaSite site)
        {
            zdo.Set(DomeCenter, site.Center);
            zdo.Set(DomeRim, site.Layout.WallHeight);
            zdo.Set(DomeRadius, site.Layout.Apothem);
        }

        // Only the simulating peer steers arena flyers. Slide along the curved surface
        // instead of destroying and respawning an escaped boss with full health.
        [HarmonyPatch(typeof(Character), nameof(Character.CustomFixedUpdate))]
        private static class FlightDome
        {
            private static void Postfix(Character __instance)
            {
                Character c = __instance;
                if ((!c.IsFlying() && !c.IsBoss()) || c.IsPlayer() || !c.m_body || GetRunId(c) == 0 ||
                    !c.m_nview.IsOwner() || c.IsDead()) return;

                Rigidbody body = c.m_body;
                ZDO zdo = c.m_nview.GetZDO();
                float apothem = zdo.GetFloat(DomeRadius);
                Vector3 center;
                float rim;
                bool moder = apothem > 0f;
                if (moder)
                {
                    center = zdo.GetVec3(DomeCenter, Vector3.zero);
                    rim = zdo.GetFloat(DomeRim);
                }
                else
                {
                    if (!c.IsFlying()) return;
                    ArenaSite site = KnownArenas.SiteAt(body.position, 12f);
                    if (site == null) return;
                    center = site.Center;
                    rim = site.Layout.WallHeight;
                    apothem = site.Layout.Apothem;
                }

                Vector3 p = body.position - center;
                Vector3 v = body.linearVelocity;
                if (!FlightBoundary.Constrain(apothem, rim, moder || c.IsBoss(), ref p, ref v)) return;
                body.linearVelocity = v;
                if (p != body.position - center) body.position = center + p;
            }
        }

        public static void Despawn(GameObject go)
        {
            if (!go) return;
            ZNetView nview = go.GetComponent<ZNetView>();
            if (nview && nview.IsValid())
            {
                ReleaseBoss(nview.GetZDO());
                if (!nview.IsOwner()) nview.ClaimOwnership();
                nview.Destroy();
            }
            else
            {
                Object.Destroy(go);
            }
        }

        /// <summary>Removes a creature by its network object, loaded here or not, whoever simulates it.</summary>
        public static void Destroy(ZDO zdo)
        {
            if (zdo == null || ZDOMan.instance == null) return;

            ZNetView view = ZNetScene.instance ? ZNetScene.instance.FindInstance(zdo) : null;
            if (view)
            {
                Despawn(view.gameObject);
                return;
            }

            ReleaseBoss(zdo);
            zdo.SetOwner(ZDOMan.GetSessionID());
            ZDOMan.instance.DestroyZDO(zdo);
        }

        /// <summary>
        /// An alerted boss counts toward the world's active bosses (which can block portals) until
        /// it dies. A boss removed without dying has to come off that count.
        /// </summary>
        private static void ReleaseBoss(ZDO zdo)
        {
            if (zdo == null || ZoneSystem.instance == null || !zdo.GetBool(ZDOVars.s_bossCount)) return;
            zdo.Set(ZDOVars.s_bossCount, false);
            ZoneSystem.instance.GetGlobalKey(GlobalKeys.activeBosses, out float active);
            ZoneSystem.instance.SetGlobalKey(GlobalKeys.activeBosses, Mathf.Max(0f, active - 1f));
        }

        /// <summary>Reapplies the arena rules whenever any game loads an arena creature.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Awake))]
        private static class CharacterAwake
        {
            private static void Postfix(Character __instance)
            {
                if (__instance.IsPlayer()) return;
                if (GauntletRun.AllyOf(__instance) != 0) SuppressLoot(__instance);
                if (GetRunId(__instance) == 0) return;
                ApplyArenaRules(__instance);
                GauntletRun.ApplyPolymorphRules(__instance);
                if (GoldenFuling.Is(__instance)) GoldenFuling.MakeGolden(__instance);
            }
        }
    }
}
