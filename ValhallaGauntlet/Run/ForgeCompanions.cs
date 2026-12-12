using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Bots;
using ValhallaGauntlet.Ui;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Animals bought at the black forge, separate from Wolf Pack's per-wave summons. One is its
    /// buyer's for the whole run: at each break it's back to full health, and one that was killed
    /// comes back then, in its place, at no cost.
    /// </summary>
    internal static class ForgeCompanions
    {
        internal static readonly int RunKey = "ValhallaGauntlet.ForgeCompanion".GetStableHashCode();
        private static readonly int OwnerKey = "ValhallaGauntlet.CompanionOwner".GetStableHashCode();
        private static readonly int SlotKey = "ValhallaGauntlet.CompanionSlot".GetStableHashCode();
        private static readonly Dictionary<int, ZDOID> live = new Dictionary<int, ZDOID>();

        /// <summary>What each bought place holds, and for whom, so a killed companion can come back.</summary>
        private static readonly Dictionary<int, (ForgeOffer Offer, int Owner)> bought = new Dictionary<int, (ForgeOffer, int)>();

        /// <summary>Places whose companion was killed: it comes back at the next break.</summary>
        private static readonly HashSet<int> fallen = new HashSet<int>();

        private static int currentRun;
        private static RunPhase previousPhase = RunPhase.Idle;

        internal static void Reset()
        {
            live.Clear(); bought.Clear(); fallen.Clear(); currentRun = 0; previousPhase = RunPhase.Idle;
        }

        internal static int RunOf(Character character) => character && character.m_nview && character.m_nview.IsValid()
            ? character.m_nview.GetZDO().GetInt(RunKey) : 0;

        internal static bool Available(ForgeOffer offer)
        {
            if (!ForgeCatalog.Companion(offer) || !ZNetScene.instance) return false;
            GameObject prefab = ZNetScene.instance.GetPrefab(ForgeCatalog.Prefab(offer));
            return prefab && prefab.GetComponent<Character>() && prefab.GetComponent<MonsterAI>() &&
                prefab.GetComponent<Tameable>() && prefab.GetComponent<ZNetView>();
        }

        internal static bool Build(GauntletRun game, ForgeOffer offer, int slot, int owner)
        {
            if (!game || game.BallistaRun == 0 || !Available(offer) || live.ContainsKey(slot)) return false;
            GameObject creature = null;
            bool success = false;
            try
            {
                Vector3 at = Rally(game, slot);
                creature = Object.Instantiate(ZNetScene.instance.GetPrefab(ForgeCatalog.Prefab(offer)), at,
                    game.BallistaSite.Rotation(Vector3.back));
                Character character = creature.GetComponent<Character>();
                ZNetView view = character ? character.m_nview : null;
                if (!view || !view.IsValid()) return false;
                ZDO zdo = view.GetZDO();
                zdo.Set(RunKey, game.BallistaRun);
                zdo.Set(OwnerKey, owner);
                zdo.Set(SlotKey, slot);
                GauntletRun.MarkForgeAlly(zdo, game.BallistaRun);
                zdo.Set(ZDOVars.s_tamedName, $"{game.ForgeOwnerName(owner)}'s {ForgeCatalog.Name(offer)}");
                character.SetLevel(1); // Native animal stats; no hidden stars or wave scaling.
                creature.GetComponent<MonsterAI>().MakeTame();
                ApplyRules(character);
                live.Add(slot, zdo.m_uid);
                bought[slot] = (offer, owner);
                fallen.Remove(slot);
                success = true;
                return true;
            }
            finally { if (!success && creature) GauntletSpawner.Despawn(creature); }
        }

        /// <summary>The run's biome on this machine: the host's own wave, or the HUD's.</summary>
        internal static int RunTier()
        {
            GauntletRun game = GauntletRun.Instance;
            if (game && game.IsActive && RunHost.IsMe)
                return WavePlanner.TierFor(game.Wave, GauntletConfig.ToWaveSettings());
            return GauntletHud.Current?.Tier ?? 0;
        }

        /// <summary>How many times its own health and damage a bought companion has now (see <see cref="ForgeCatalog.Strength"/>).</summary>
        private static float Strength(Character character)
        {
            if (!character || RunOf(character) == 0) return 1f;
            ForgeOffer? offer = ForgeCatalog.OfferFor(Utils.GetPrefabName(character.gameObject));
            return offer.HasValue ? ForgeCatalog.Strength(offer.Value, RunTier(), GauntletConfig.CompanionGrowth.Value) : 1f;
        }

        /// <summary>
        /// Past its home biome a companion keeps up: it takes less damage and deals more, by its
        /// strength there. On whichever machine applies the hit, so nothing is stored.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class GrowWithTheBiomes
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null) return;
                float taken = Strength(__instance);
                if (taken > 1f) hit.ApplyModifier(1f / taken);
                float dealt = Strength(hit.GetAttacker());
                if (dealt > 1f) hit.ApplyModifier(dealt);
            }
        }

        private static Vector3 Rally(GauntletRun game, int slot) =>
            game.BallistaSite.ToWorld(game.BallistaSite.Layout.GateFront +
                new Vector3(-6f + 4f * (slot % 4), 0.4f, -5f - 4f * (slot / 4)));

        internal static List<int> Tick(GauntletRun game)
        {
            var dead = new List<int>();
            if (!RunHost.IsMe || !ZNetScene.instance || ZDOMan.instance == null) return dead;
            int run = game ? game.BallistaRun : 0;
            if (run != currentRun)
            {
                foreach (ZDOID id in live.Values) GauntletSpawner.Destroy(ZDOMan.instance.GetZDO(id));
                live.Clear();
                bought.Clear();
                fallen.Clear();
                currentRun = run;
                previousPhase = RunPhase.Idle;
            }
            // Clean loaded remnants after a crash/restart, including creatures no longer in the roster.
            foreach (Character character in Character.GetAllCharacters().ToList())
                if (RunOf(character) != 0 && RunOf(character) != run) GauntletSpawner.Despawn(character.gameObject);
            if (run == 0) return dead;

            bool enteredBreak = game.Phase == RunPhase.Intermission && previousPhase != RunPhase.Intermission;
            bool enteredWave = (game.Phase == RunPhase.Spawning || game.Phase == RunPhase.Fighting) &&
                previousPhase == RunPhase.Intermission;
            foreach (var entry in live.ToList())
            {
                ZDO zdo = ZDOMan.instance.GetZDO(entry.Value);
                if (zdo == null || zdo.GetBool(ZDOVars.s_dead))
                {
                    live.Remove(entry.Key); fallen.Add(entry.Key); continue;
                }
                GameObject body = ZNetScene.instance.FindInstance(entry.Value);
                Character character = body ? body.GetComponent<Character>() : null;
                if (character && character.IsDead())
                {
                    live.Remove(entry.Key); fallen.Add(entry.Key); continue;
                }
                if (!zdo.IsOwner()) zdo.SetOwner(ZDOMan.GetSessionID());
                bool escaped = !game.BallistaSite.Contains(zdo.GetPosition(), 3f) ||
                    game.BallistaSite.InArmory(zdo.GetPosition()) ||
                    zdo.GetPosition().y < game.BallistaSite.Center.y - 2f;
                if (enteredBreak || enteredWave || escaped) Move(character, zdo, Rally(game, entry.Key));
                if (enteredBreak && character && !character.IsDead()) character.SetHealth(character.GetMaxHealth());
                if (!character) continue; // Unloaded animals retain their slot until their saved object is gone.
                ApplyRules(character);
                MonsterAI ai = character.GetComponent<MonsterAI>();
                Character leader = game.ForgeLeader(zdo.GetInt(OwnerKey));
                bool follow = game.BallistasArmed && leader && !game.BallistaSite.InArmory(leader.transform.position);
                ai.SetFollowTarget(follow ? leader.gameObject : null);
                if (!game.BallistasArmed)
                {
                    ai.m_targetCreature = null;
                    ai.m_targetStatic = null;
                    ai.StopMoving();
                }
            }

            // Between rounds the killed come back, fresh, in their places. A place whose animal
            // can't be made any more is given up, so its buyer can spend it on something else.
            if (game.Phase == RunPhase.Intermission)
            {
                foreach (int slot in fallen.ToList())
                {
                    fallen.Remove(slot);
                    if (bought.TryGetValue(slot, out (ForgeOffer Offer, int Owner) what) && Build(game, what.Offer, slot, what.Owner)) continue;
                    bought.Remove(slot);
                    dead.Add(slot);
                }
            }

            previousPhase = game.Phase;
            return dead;
        }

        private static void Move(Character character, ZDO zdo, Vector3 position)
        {
            if (character)
            {
                character.transform.position = position;
                Rigidbody body = character.GetComponent<Rigidbody>();
                if (body) { body.position = position; body.linearVelocity = Vector3.zero; }
            }
            zdo.SetPosition(position);
        }

        private static void ApplyRules(Character character)
        {
            character.SetTamed(true);
            GauntletSpawner.SuppressLoot(character);
            MonsterAI ai = character.GetComponent<MonsterAI>();
            ai.SetDespawnInDay(false);
            ai.SetEventCreature(false);
            ai.SetHuntPlayer(false);
            ai.m_fallAsleepDistance = 0f;
            ai.Wakeup();
            if (ai.m_consumeItems != null && ai.m_consumeItems.Count > 0) ai.m_consumeItems = new List<ItemDrop>();
            Tameable tame = character.GetComponent<Tameable>();
            tame.m_unsummonDistance = 0f;
            tame.m_unsummonOnOwnerLogoutSeconds = 0f;
        }

        [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
        private static class WaitBetweenWaves
        {
            private static bool Prefix(MonsterAI __instance, ref bool __result)
            {
                Character character = __instance.GetComponent<Character>();
                if (RunOf(character) == 0) return true;
                if (RunHost.IsMe && GauntletRun.Instance &&
                    GauntletRun.Instance.BallistaRun == RunOf(character) && GauntletRun.Instance.BallistasArmed) return true;
                __instance.StopMoving();
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(Procreation), "Procreate")]
        private static class NoBreeding
        {
            private static bool Prefix(Procreation __instance) => RunOf(__instance.GetComponent<Character>()) == 0;
        }

        [HarmonyPatch(typeof(Tameable), nameof(Tameable.IsHungry))]
        private static class FedForTheRun
        {
            private static void Postfix(Tameable __instance, ref bool __result)
            { if (RunOf(__instance.GetComponent<Character>()) != 0) __result = false; }
        }

        private static bool Friendly(Character character) => character && (character.IsPlayer() ||
            character.IsTamed() || GauntletBot.IsBot(character) || GauntletRun.AllyOf(character) != 0);

        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class NoFriendlyFire
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(Character __instance, HitData hit)
            {
                Character attacker = hit?.GetAttacker();
                if (!attacker) return true;
                return !((RunOf(__instance) != 0 || RunOf(attacker) != 0) &&
                    Friendly(__instance) && Friendly(attacker));
            }
        }
    }
}
