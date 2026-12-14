using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Bots;
using ValhallaGauntlet.Ui;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Animals bought at the black forge, separate from Wolf Pack's per-wave summons. One is its
    /// buyer's for the whole run: at each break it's back to full health, and one that was killed
    /// comes back then, in its place, at no cost. Its buyer can let it go (Shift+E twice on it) to
    /// free its place for another.
    /// </summary>
    internal static class ForgeCompanions
    {
        internal static readonly int RunKey = "ValhallaGauntlet.ForgeCompanion".GetStableHashCode();
        private static readonly int OwnerKey = "ValhallaGauntlet.CompanionOwner".GetStableHashCode();
        private static readonly int SlotKey = "ValhallaGauntlet.CompanionSlot".GetStableHashCode();

        /// <summary>Its buyer's name, so each game can tell which companions are its player's.</summary>
        private static readonly int OwnerNameKey = "ValhallaGauntlet.CompanionOwnerName".GetStableHashCode();

        /// <summary>A player's game to the one that runs the run: let this companion of mine go.</summary>
        private const string ReleaseRpc = "ValhallaGauntlet_ReleaseCompanion";

        /// <summary>How long the second Shift+E that confirms a release may take.</summary>
        private const float ConfirmSeconds = 5f;

        private static ZDOID confirming = ZDOID.None;
        private static float confirmUntil;
        private static readonly Dictionary<int, ZDOID> live = new Dictionary<int, ZDOID>();

        /// <summary>What each bought place holds, for whom and with how many stars (level), so a killed companion comes back the same.</summary>
        private static readonly Dictionary<int, (ForgeOffer Offer, int Owner, int Level)> bought = new Dictionary<int, (ForgeOffer, int, int)>();

        /// <summary>The animals whose own fighting settings have been logged, once each.</summary>
        private static readonly HashSet<ForgeOffer> logged = new HashSet<ForgeOffer>();

        /// <summary>Places whose companion was killed: it comes back at the next break.</summary>
        private static readonly HashSet<int> fallen = new HashSet<int>();

        private static int currentRun;
        private static RunPhase previousPhase = RunPhase.Idle;

        internal static void LoseCamp()
        {
            foreach (ZDOID id in live.Values) GauntletSpawner.Destroy(ZDOMan.instance.GetZDO(id));
            Reset();
        }

        internal static void Reset()
        {
            live.Clear(); bought.Clear(); fallen.Clear(); currentRun = 0; previousPhase = RunPhase.Idle;
            confirming = ZDOID.None;
        }

        /// <summary>A new world session (from <see cref="ForgeShop"/>): nothing bought yet, and releases are listened for.</summary>
        internal static void RegisterRpc()
        {
            Reset();
            ZRoutedRpc.instance.Register<ZDOID>(ReleaseRpc, (sender, id) =>
            {
                if (RunHost.IsMe) ForgeShop.HostRelease(sender, id);
            });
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

        /// <param name="level">1 plus its stars.</param>
        internal static bool Build(GauntletRun game, ForgeOffer offer, int slot, int owner, int level = 1)
        {
            if (!game || game.BallistaRun == 0 || !Available(offer) || live.ContainsKey(slot)) return false;
            GameObject creature = null;
            bool success = false;
            level = Mathf.Clamp(level, 1, 1 + ForgeCatalog.MaxStars);
            LogOwnRules(offer);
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
                zdo.Set(OwnerNameKey, game.ForgeOwnerName(owner));
                GauntletRun.MarkForgeAlly(zdo, game.BallistaRun);
                zdo.Set(ZDOVars.s_tamedName, $"{game.ForgeOwnerName(owner)}'s {ForgeCatalog.Name(offer)}");
                character.SetLevel(level); // Its own stats and the stars bought for it; no wave scaling.
                creature.GetComponent<MonsterAI>().MakeTame();
                ApplyRules(character);
                live.Add(slot, zdo.m_uid);
                bought[slot] = (offer, owner, level);
                fallen.Remove(slot);
                success = true;
                return true;
            }
            finally { if (!success && creature) GauntletSpawner.Despawn(creature); }
        }

        /// <summary>
        /// On the game that runs the run: <paramref name="sender"/> lets one of their companions go.
        /// It leaves for good, and its place is free for another purchase (<paramref name="slot"/>; -1
        /// if nothing was let go). Says what happened, for the player.
        /// </summary>
        internal static string Release(GauntletRun game, long sender, ZDOID id, out int slot)
        {
            slot = -1;
            if (!game || game.BallistaRun == 0 || ZDOMan.instance == null) return "The run has ended.";
            int found = -1;
            foreach (var entry in live)
            {
                if (entry.Value == id) { found = entry.Key; break; }
            }

            ZDO zdo = ZDOMan.instance.GetZDO(id);
            if (found < 0 || zdo == null || zdo.GetBool(ZDOVars.s_dead)) return "That companion can't be released now.";
            int owner = zdo.GetInt(OwnerKey);
            if (game.ForgeOwner(sender) != owner) return $"That's {game.ForgeOwnerName(owner)}'s companion: only they can release it.";
            string name = bought.TryGetValue(found, out (ForgeOffer Offer, int Owner, int Level) what)
                ? ForgeCatalog.Name(what.Offer).ToLowerInvariant() : "companion";
            live.Remove(found);
            bought.Remove(found);
            fallen.Remove(found);
            GameObject body = ZNetScene.instance ? ZNetScene.instance.FindInstance(id) : null;
            if (body) GauntletSpawner.Despawn(body);
            else GauntletSpawner.Destroy(zdo);
            slot = found;
            return $"Your {name} goes free. Its place is open for another companion.";
        }

        /// <summary>
        /// The place of <paramref name="owner"/>'s companion that a star goes to: the one with the
        /// fewest, alive or waiting to come back, if any has room for one (false: none has).
        /// </summary>
        internal static bool CanStar(int owner, out int slot)
        {
            slot = -1;
            int fewest = int.MaxValue;
            if (owner < 0) return false;
            foreach (var entry in bought)
            {
                var what = entry.Value;
                if (what.Owner != owner || what.Level >= 1 + ForgeCatalog.MaxStars) continue;
                if (what.Level < fewest || (what.Level == fewest && entry.Key < slot))
                {
                    fewest = what.Level;
                    slot = entry.Key;
                }
            }

            return slot >= 0;
        }

        /// <summary>
        /// On the game that runs the run: one more star for <paramref name="owner"/>'s companion with
        /// the fewest (see <see cref="CanStar"/>). One that's alive gets it now, with its health
        /// filled up; one that was killed comes back with it.
        /// </summary>
        internal static bool AddStar(int owner)
        {
            if (!CanStar(owner, out int slot)) return false;
            var what = bought[slot];
            int level = what.Level + 1;
            if (live.TryGetValue(slot, out ZDOID id))
            {
                ZDO zdo = ZDOMan.instance?.GetZDO(id);
                GameObject body = ZNetScene.instance ? ZNetScene.instance.FindInstance(id) : null;
                Character character = body ? body.GetComponent<Character>() : null;
                if (zdo == null || zdo.GetBool(ZDOVars.s_dead)) return false;
                if (!zdo.IsOwner()) zdo.SetOwner(ZDOMan.GetSessionID());
                if (character)
                {
                    character.SetLevel(level);
                    character.SetHealth(character.GetMaxHealth());
                }
                else zdo.Set(ZDOVars.s_level, level);
            }

            bought[slot] = (what.Offer, what.Owner, level);
            return true;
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
                if (game.BallistasArmed) Engage(ai, run);
                bool follow = game.BallistasArmed && !ai.m_targetCreature && leader && !game.BallistaSite.InArmory(leader.transform.position);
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
                    if (bought.TryGetValue(slot, out (ForgeOffer Offer, int Owner, int Level) what) &&
                        Build(game, what.Offer, slot, what.Owner, what.Level)) continue;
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

        /// <summary>For bug reports: how the game itself sets up an animal to fight, once each.</summary>
        private static void LogOwnRules(ForgeOffer offer)
        {
            if (!logged.Add(offer) || !ZNetScene.instance) return;
            GameObject prefab = ZNetScene.instance.GetPrefab(ForgeCatalog.Prefab(offer));
            MonsterAI ai = prefab ? prefab.GetComponent<MonsterAI>() : null;
            if (!ai) return;
            Jotunn.Logger.LogInfo($"{ForgeCatalog.Name(offer)} companions, as the game sets them up: flee if not alerted {ai.m_fleeIfNotAlerted}, " +
                $"flee below {ai.m_fleeIfLowHealth:0.##} health, passive {ai.m_passiveAggresive}, aggravatable {ai.m_aggravatable}, " +
                $"alert range {ai.m_alertRange:0.#}, view range {ai.m_viewRange:0.#}. Companions never flee.");
        }

        // Scan at the forge's maintenance cadence. Keep a live target so a crowd
        // crossing paths doesn't interrupt a slower animal's wind-up.
        private static bool Enemy(Character c, int run) =>
            ArenaBallistas.Hostile(c) && GauntletSpawner.GetRunId(c) == run;

        private static void Engage(MonsterAI ai, int run)
        {
            Character target = ai.m_targetCreature;
            if (!Enemy(target, run))
            {
                target = null;
                float best = ai.m_viewRange * ai.m_viewRange;
                Vector3 here = ai.transform.position;
                foreach (Character c in Character.GetAllCharacters())
                {
                    if (!Enemy(c, run)) continue;
                    float d = (c.transform.position - here).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    target = c;
                }
            }
            ai.m_targetStatic = null;
            ai.m_targetCreature = target;
            if (!target) return;
            ai.SetTargetInfo(target.GetZDOID());
            ai.m_lastKnownTargetPos = target.transform.position;
            ai.m_timeSinceSensedTargetCreature = 0f;
            ai.SetAlerted(true);
        }

        [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateTarget))]
        private static class GuardArena
        {
            private static void Postfix(MonsterAI __instance, ref bool canHearTarget, ref bool canSeeTarget)
            {
                int run = RunOf(__instance.m_character);
                if (run == 0) return;
                __instance.m_targetStatic = null;
                if (!Enemy(__instance.m_targetCreature, run))
                {
                    __instance.m_targetCreature = null;
                    canHearTarget = canSeeTarget = false;
                    return;
                }
                canHearTarget = true;
                __instance.SetAlerted(true);
            }
        }

        private static void ApplyRules(Character character)
        {
            character.SetTamed(true);
            GauntletSpawner.SuppressLoot(character);
            MonsterAI ai = character.GetComponent<MonsterAI>();
            ai.SetDespawnInDay(false);
            ai.SetEventCreature(false);
            ai.SetHuntPlayer(false);

            // A companion fights: it never runs from what hasn't alarmed it (which the game allows
            // animals that don't hunt players), or when it's hurt.
            ai.m_fleeIfNotAlerted = false;
            ai.m_fleeIfHurtWhenTargetCantBeReached = false;
            ai.m_avoidFire = ai.m_afraidOfFire = false;
            ai.m_passiveAggresive = false;
            ai.m_attackPlayerObjects = false;
            // Read, never change, the wolf prefab. Keep species-specific attacks and movement.
            MonsterAI wolf = ZNetScene.instance.GetPrefab("Wolf")?.GetComponent<MonsterAI>();
            if (wolf)
            {
                ai.m_alertRange = Mathf.Max(ai.m_alertRange, wolf.m_alertRange);
                ai.m_viewRange = Mathf.Max(ai.m_viewRange, wolf.m_viewRange);
                ai.m_viewAngle = Mathf.Max(ai.m_viewAngle, wolf.m_viewAngle);
                ai.m_hearRange = Mathf.Max(ai.m_hearRange, wolf.m_hearRange);
                ai.m_circleTargetInterval = wolf.m_circleTargetInterval;
            }
            ai.m_fleeIfLowHealth = 0f;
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

        /// <summary>Whether a companion is this game's player's (by name: only for what they're shown).</summary>
        private static bool Mine(Character character) => Player.m_localPlayer && RunOf(character) != 0 &&
            character.m_nview.GetZDO().GetString(OwnerNameKey) == Player.m_localPlayer.GetPlayerName();

        /// <summary>A companion can't be renamed in a run; its buyer is offered to release it instead.</summary>
        [HarmonyPatch(typeof(Tameable), nameof(Tameable.GetHoverText))]
        private static class ReleaseHint
        {
            private static void Postfix(Tameable __instance, ref string __result)
            {
                Character character = __instance.GetComponent<Character>();
                if (RunOf(character) == 0 || string.IsNullOrEmpty(__result)) return;
                int cut = __result.LastIndexOf('\n');
                if (cut >= 0 && __result.IndexOf(ArenaProps.Localize("$hud_rename"), cut, System.StringComparison.Ordinal) >= 0)
                    __result = __result.Substring(0, cut);
                if (Mine(character)) __result = ArenaProps.Localize($"{__result}\n{ArenaProps.Key(true)} Release (frees its place)");
            }
        }

        /// <summary>
        /// Shift+E on a companion, which would rename it, asks to release it; a second one within
        /// <see cref="ConfirmSeconds"/> lets it go. E still pets it.
        /// </summary>
        [HarmonyPatch(typeof(Tameable), nameof(Tameable.Interact))]
        private static class ReleaseOnAltUse
        {
            private static bool Prefix(Tameable __instance, Humanoid user, bool hold, bool alt, ref bool __result)
            {
                Character character = __instance.GetComponent<Character>();
                if (!alt || RunOf(character) == 0) return true;
                __result = true;
                if (!hold && user && user == Player.m_localPlayer) AskRelease(__instance, character);
                return false;
            }
        }

        private static void AskRelease(Tameable tame, Character character)
        {
            Player player = Player.m_localPlayer;
            string name = tame.GetHoverName();
            if (!Mine(character))
            {
                player.Message(MessageHud.MessageType.Center, $"Only its buyer can release {name}.");
                return;
            }

            ZDOID id = character.GetZDOID();
            if (confirming != id || Time.time > confirmUntil)
            {
                confirming = id;
                confirmUntil = Time.time + ConfirmSeconds;
                player.Message(MessageHud.MessageType.Center, ArenaProps.Localize(
                    $"{ArenaProps.Key(true)} again to release {name}. It leaves for good, with no coins back, and frees its place."));
                return;
            }

            confirming = ZDOID.None;
            ArenaProps.ToHost(ReleaseRpc, id);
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
