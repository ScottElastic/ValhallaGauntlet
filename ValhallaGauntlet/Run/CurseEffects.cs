using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Bots;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// On every game: the wave's curses, applied to the characters this game simulates (its own
    /// player, and the bots and creatures it owns) while they're in the arena. The armory is
    /// safe: nothing here reaches inside it. The host says which curses are on
    /// (<see cref="GauntletCurses"/>); the chains are drawn and pulled by <see cref="GauntletChains"/>.
    ///
    /// - Blizzard and Rain force the weather on games near the arena. The game's own rules then
    ///   make you freeze or get wet; the arena's fires stay lit and the armory stays dry and warm.
    /// - Hiccups make players and bots jump now and then; Butterfingers make players drop what's
    ///   in their hands; Drunk turns the way players walk.
    /// - Ice Rink, Moon Gravity and Yeet change how everything in the arena moves, creatures too.
    /// - Delicious points every arena creature at one fighter.
    /// </summary>
    internal class CurseEffects : MonoBehaviour
    {
        // Hiccups: seconds between hiccups, and a retry while airborne.
        private const float HiccupMin = 2.5f;
        private const float HiccupMax = 7f;
        private const float HiccupRetry = 0.3f;

        // Butterfingers: seconds between drops, and the grace at the start of the wave.
        private const float DropMin = 12f;
        private const float DropMax = 25f;
        private const float DropGraceMin = 5f;
        private const float DropGraceMax = 12f;

        /// <summary>Drunk: most degrees the way you walk is turned, from two slow wobbles added up.</summary>
        private const float DrunkSwing = 50f;
        private const float DrunkWobble = 25f;

        /// <summary>Ice Rink: seconds for your speed to catch up with what you're trying to do (two thirds of the way).</summary>
        private const float IceLag = 0.7f;

        /// <summary>Moon Gravity: share of gravity taken away while airborne.</summary>
        private const float MoonLift = 0.7f;

        /// <summary>Moon Gravity: no fall counts as longer than this, so slow falls don't hurt.</summary>
        private const float MoonSafeFall = 3f;

        /// <summary>Yeet: how many times harder hits push.</summary>
        private const float YeetPush = 4f;

        /// <summary>Yeet: upward launch per m/s of push, and its cap (low enough that the landing doesn't hurt).</summary>
        private const float YeetLift = 0.6f;

        private const float YeetMaxLift = 8f;

        private static readonly string[] BlizzardWeather = { "SnowStorm", "Twilight_SnowStorm", "Snow" };
        private static readonly string[] RainWeather = { "ThunderStorm", "Rain", "LightRain" };

        private static readonly HashSet<Curse> active = new HashSet<Curse>();
        private static ZDOID bait = ZDOID.None;
        private static Vector3 center;
        private static float heardAt = float.NegativeInfinity;
        private static ArenaSite site;
        private static float siteRetry;

        /// <summary>The weather this game forced, so only ours is undone.</summary>
        private static string forcedWeather;

        private static readonly HashSet<string> missingWeather = new HashSet<string>();
        private static readonly Dictionary<ZDOID, float> hiccupAt = new Dictionary<ZDOID, float>();
        private static float dropAt;
        private static float hiccupScan;
        private static Character baitCharacter;
        private static float baitLookup;

        /// <summary>A new world session: no curses.</summary>
        public static void Reset()
        {
            active.Clear();
            bait = ZDOID.None;
            heardAt = float.NegativeInfinity;
            site = null;
            forcedWeather = null;
            hiccupAt.Clear();
            baitCharacter = null;
        }

        public static void Receive(List<Curse> curses, ZDOID newBait, Vector3 arenaCenter)
        {
            foreach (Curse curse in new List<Curse>(active))
            {
                if (!curses.Contains(curse)) Lifted(curse);
            }

            foreach (Curse curse in curses)
            {
                if (!active.Contains(curse)) Started(curse);
            }

            active.Clear();
            foreach (Curse curse in curses) active.Add(curse);
            if (bait != newBait) baitLookup = 0f;
            bait = newBait;
            heardAt = Time.time;
            if (site == null || Vector3.Distance(site.Center, arenaCenter) > 1f)
            {
                center = arenaCenter;
                site = ArenaSite.Find(arenaCenter);
                siteRetry = Time.time + 2f;
            }
        }

        public static bool Has(Curse curse) => active.Contains(curse);

        /// <summary>Whether this game's player is the one who smells delicious.</summary>
        public static bool LocalIsBait =>
            Has(Curse.Delicious) && !bait.IsNone() && Player.m_localPlayer && Player.m_localPlayer.GetZDOID() == bait;

        private static void Started(Curse curse)
        {
            switch (curse)
            {
                case Curse.Butterfingers:
                    dropAt = Time.time + Random.Range(DropGraceMin, DropGraceMax);
                    break;
                case Curse.Hiccups:
                    hiccupAt.Clear();
                    break;
            }
        }

        private static void Lifted(Curse curse)
        {
            Player player = Player.m_localPlayer;
            if (curse == Curse.Rain && player) player.GetSEMan().RemoveStatusEffect(SEMan.s_statusEffectWet, true);
            if (curse == Curse.Delicious) baitCharacter = null;
        }

        /// <summary>In the arena and out of the armory: where the curses bite.</summary>
        public static bool InCursedArea(Vector3 position)
        {
            if (site != null) return site.Contains(position, 2f) && !site.InArmory(position);
            return Utils.DistanceXZ(position, center) < 25f;
        }

        /// <summary>A character this game simulates, alive and in the arena: one the curses act on.</summary>
        private static bool Subject(Character c)
        {
            if (active.Count == 0 || !c) return false;
            ZNetView view = c.m_nview;
            if (!view || !view.IsValid() || !view.IsOwner()) return false;
            if (c.IsDead() || c.IsAttached() || c.IsDebugFlying() || c.IsTeleporting()) return false;
            return InCursedArea(c.transform.position);
        }

        private void Update()
        {
            if (active.Count > 0 && Time.time - heardAt > GauntletCurses.StaleSeconds)
            {
                foreach (Curse curse in active) Lifted(curse);
                active.Clear();
                bait = ZDOID.None;
            }

            if (active.Count > 0 && site == null && Time.time >= siteRetry)
            {
                siteRetry = Time.time + 2f;
                site = ArenaSite.Find(center);
            }

            UpdateWeather();

            Player player = Player.m_localPlayer;
            if (active.Count == 0 || !player) return;

            if (Has(Curse.Hiccups)) UpdateHiccups();
            if (!Subject(player)) return;
            if (Has(Curse.Butterfingers)) UpdateButterfingers(player);
        }

        // ---- Weather

        /// <summary>
        /// Forces a storm on this game while it's near a cursed arena, and gives the weather back
        /// when the curse lifts or the player walks away. The game's own rules do the rest:
        /// freezing in a blizzard, wet in the rain.
        /// </summary>
        private static void UpdateWeather()
        {
            EnvMan env = EnvMan.instance;
            if (!env)
            {
                forcedWeather = null;
                return;
            }

            string want = null;
            Player player = Player.m_localPlayer;
            if (player && active.Count > 0 && NearArena(player.transform.position))
            {
                if (Has(Curse.Blizzard)) want = Weather(BlizzardWeather);
                else if (Has(Curse.Rain)) want = Weather(RainWeather);
            }

            if (want == forcedWeather) return;
            if (want != null)
            {
                env.SetForceEnvironment(want);
            }
            else if (env.m_forceEnv == forcedWeather)
            {
                env.SetForceEnvironment("");
            }

            forcedWeather = want;
        }

        private static bool NearArena(Vector3 position) =>
            site != null ? site.Contains(position, 25f) : Utils.DistanceXZ(position, center) < 60f;

        /// <summary>The first of these weathers the game has.</summary>
        private static string Weather(string[] names)
        {
            foreach (string name in names)
            {
                if (EnvMan.instance.GetEnv(name) != null) return name;
            }

            if (missingWeather.Add(names[0]))
            {
                Jotunn.Logger.LogWarning($"None of these weathers is in the game: {string.Join(", ", names)}. The curse goes without its weather.");
            }

            return null;
        }

        // ---- Hiccups

        /// <summary>The player and the bots this game runs hiccup, each on their own clock.</summary>
        private static void UpdateHiccups()
        {
            hiccupScan -= Time.deltaTime;
            if (hiccupScan > 0f) return;
            hiccupScan = 0.1f;

            foreach (Character c in Character.GetAllCharacters())
            {
                if (c != Player.m_localPlayer && !GauntletBot.IsBot(c)) continue;
                if (!Subject(c) || c.IsSwimming()) continue;

                ZDOID id = c.GetZDOID();
                if (!hiccupAt.TryGetValue(id, out float due))
                {
                    hiccupAt[id] = Time.time + Random.Range(HiccupMin, HiccupMax);
                    continue;
                }

                if (Time.time < due) continue;
                if (!c.IsOnGround())
                {
                    hiccupAt[id] = Time.time + HiccupRetry;
                    continue;
                }

                hiccupAt[id] = Time.time + Random.Range(HiccupMin, HiccupMax);
                c.Jump(true);
                if (c == Player.m_localPlayer) c.Message(MessageHud.MessageType.TopLeft, "*hic*");
            }
        }

        // ---- Butterfingers

        /// <summary>Now and then the weapon (or else whatever's in the left hand) slips out of the player's hands.</summary>
        private static void UpdateButterfingers(Player player)
        {
            if (Time.time < dropAt) return;
            dropAt = Time.time + Random.Range(DropMin, DropMax);
            if (player.InAttack() || player.IsTeleporting()) return;

            ItemDrop.ItemData item = player.GetRightItem() ?? player.GetLeftItem();
            if (item == null) return;
            string name = item.m_shared.m_name;
            if (player.DropItem(player.GetInventory(), item, item.m_stack))
            {
                player.Message(MessageHud.MessageType.Center, $"Butterfingers! You dropped your {name}.");
            }
        }

        // ---- Delicious

        private static Character Bait()
        {
            if (bait.IsNone()) return null;
            if (baitCharacter && baitCharacter.GetZDOID() == bait) return baitCharacter;
            if (Time.time < baitLookup) return null;
            baitLookup = Time.time + 0.5f;
            GameObject go = ZNetScene.instance ? ZNetScene.instance.FindInstance(bait) : null;
            baitCharacter = go ? go.GetComponent<Character>() : null;
            return baitCharacter;
        }

        // ---- Patches

        /// <summary>Drunk: the way the player walks wobbles off to one side, then the other.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
        private static class DrunkWalk
        {
            private static void Prefix(Player __instance, ref Vector3 movedir)
            {
                if (!Has(Curse.Drunk) || __instance != Player.m_localPlayer || movedir.sqrMagnitude < 0.01f) return;
                if (!InCursedArea(__instance.transform.position)) return;
                float t = Time.time;
                float angle = DrunkSwing * Mathf.Sin(t * 1.1f) + DrunkWobble * Mathf.Sin(t * 2.7f + 1f);
                movedir = Quaternion.Euler(0f, angle, 0f) * movedir;
            }
        }

        /// <summary>
        /// Ice Rink and Moon Gravity, for every character this game moves. On ice the speed you
        /// had a moment ago carries on, and your own move only slowly takes over; under moon
        /// gravity most of gravity is taken away while you're in the air.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.UpdateMotion))]
        private static class CursedMotion
        {
            private static void Prefix(Character __instance, out Vector3? __state)
            {
                __state = null;
                if (!Has(Curse.IceRink) || !__instance.m_body || __instance.IsFlying() || __instance.IsSwimming()) return;
                if (Subject(__instance)) __state = __instance.m_body.linearVelocity;
            }

            private static void Postfix(Character __instance, float dt, Vector3? __state)
            {
                if (active.Count == 0) return;
                Rigidbody body = __instance.m_body;
                if (!body) return;

                if (__state.HasValue && __instance.IsOnGround())
                {
                    Vector3 before = __state.Value;
                    Vector3 now = body.linearVelocity;
                    float grip = 1f - Mathf.Exp(-dt / IceLag);
                    now.x = Mathf.Lerp(before.x, now.x, grip);
                    now.z = Mathf.Lerp(before.z, now.z, grip);
                    body.linearVelocity = now;
                }

                if (Has(Curse.MoonGravity) && !__instance.IsOnGround() && !__instance.IsFlying() && !__instance.IsSwimming() &&
                    Subject(__instance))
                {
                    body.linearVelocity += -Physics.gravity * (MoonLift * dt);
                    float safe = __instance.transform.position.y + MoonSafeFall;
                    if (__instance.m_maxAirAltitude > safe) __instance.m_maxAirAltitude = safe;
                }
            }
        }

        /// <summary>Yeet: hits push much harder, and a hard enough push lifts its target off the ground.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.ApplyPushback), typeof(Vector3), typeof(float))]
        private static class YeetHits
        {
            private static void Prefix(Character __instance, ref float pushForce, out bool __state)
            {
                __state = false;
                if (pushForce <= 0f || !Has(Curse.Yeet) || !Subject(__instance)) return;
                pushForce *= YeetPush;
                __state = true;
            }

            private static void Postfix(Character __instance, Vector3 dir, bool __state)
            {
                if (!__state || dir == Vector3.zero || !__instance.m_body || __instance.IsFlying()) return;
                float lift = Mathf.Min(YeetMaxLift, __instance.m_pushForce.magnitude * YeetLift);
                if (lift < 2f) return; // too heavy to lift
                Vector3 velocity = __instance.m_body.linearVelocity;
                __instance.ForceJump(new Vector3(velocity.x, Mathf.Max(velocity.y, lift), velocity.z), false);
            }
        }

        /// <summary>Delicious: every arena creature this game runs goes for the fighter who smells delicious.</summary>
        [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateTarget))]
        private static class DeliciousTarget
        {
            private static void Postfix(MonsterAI __instance, ref bool canHearTarget, ref bool canSeeTarget)
            {
                if (!Has(Curse.Delicious) || bait.IsNone()) return;
                Character me = __instance.m_character;
                if (!me || GauntletBot.IsBot(me) || GauntletSpawner.GetRunId(me) == 0) return;

                Character target = Bait();
                if (!target || target.IsDead() || !InCursedArea(target.transform.position)) return;
                if (__instance.m_targetCreature != target)
                {
                    __instance.m_targetCreature = target;
                    __instance.m_targetStatic = null;
                    __instance.SetTargetInfo(target.GetZDOID());
                }

                __instance.m_timeSinceSensedTargetCreature = 0f;
                __instance.SetAlerted(true);
                canHearTarget = true;
                canSeeTarget = true;
            }
        }
    }
}
