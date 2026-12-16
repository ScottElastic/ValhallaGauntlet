using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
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
    /// - Ice Rink, Moon Gravity, Yeet and Gale change how everything in the arena moves, creatures
    ///   too. Gale also turns the game's own wind on games near the arena to blow the way it pushes.
    /// - Delicious points every arena creature at one fighter.
    /// - Glass Cannon doubles every hit on a fighter or an arena creature; Vampire drains the
    ///   fighters' health and heals them for a share of what they hit for.
    /// - Blackout turns games near the arena to a dark night of their own (a weather made here,
    ///   from the game's clear night, darker); the world's clock isn't touched.
    /// - Mirror flips this game's picture left to right while its player is in the arena.
    /// - Floor is Lava burns everything this game simulates that's standing on the arena's
    ///   ground while the floor is lava, on a clock every game shares. Armor doesn't soften the burn
    ///   (see <see cref="Hazards"/>).
    /// - Polymorph turns the fighters into animals now and then, on a clock every game shares
    ///   (<see cref="Polymorph"/> draws them and keeps them from fighting).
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


        /// <summary>Moon Gravity: share of gravity taken away while airborne.</summary>
        private const float MoonLift = 0.7f;

        /// <summary>
        /// Moon Gravity: the lift stops this far below the top of the arena's walls, so nobody
        /// floats out over them; above it, gravity is back to full.
        /// </summary>
        private const float MoonCeiling = 4f;

        /// <summary>Moon Gravity: no fall counts as longer than this, so slow falls don't hurt.</summary>
        private const float MoonSafeFall = 3f;

        /// <summary>Yeet: how many times harder hits push.</summary>
        private const float YeetPush = 4f;

        /// <summary>Yeet: upward launch per m/s of push, and its cap (low enough that the landing doesn't hurt).</summary>
        private const float YeetLift = 0.6f;

        private const float YeetMaxLift = 8f;

        /// <summary>Gale: how fast (m/s) the wind carries you along at its strongest, and its share of that in a lull.</summary>
        private const float GaleSpeed = 2f;
        private const float GaleLull = 0.5f;

        /// <summary>Gale: seconds for the wind to come all the way round the compass (a whole number of times a day), and its swing either side.</summary>
        private const float GaleTurnSeconds = 150f;
        private const float GaleSwing = 35f;

        /// <summary>Gale: seconds from one gust to the next, and for an airborne character to catch the wind's speed.</summary>
        private const float GaleGustSeconds = 9f;
        private const float GaleAirLag = 1f;

        private static readonly string[] BlizzardWeather = { "SnowStorm", "Twilight_SnowStorm", "Snow" };
        private static readonly string[] RainWeather = { "ThunderStorm", "Rain", "LightRain" };

        /// <summary>Blackout: the weather made for it, and the game's own it's made from.</summary>
        private const string BlackoutWeatherName = "ValhallaGauntlet_Blackout";
        private static readonly string[] BlackoutBase = { "Clear", "Twilight_Clear", "Misty" };

        /// <summary>Blackout: how much of the clear night's light is left.</summary>
        private const float BlackoutLight = 0.45f;

        /// <summary>Vampire: share of most health drained a second, never below <see cref="VampireFloor"/> of it.</summary>
        private const float VampireDrain = 0.015f;
        private const float VampireFloor = 0.25f;

        /// <summary>Vampire: share of the damage a fighter's hit does that heals them.</summary>
        private const float VampireBite = 0.33f;
        private const float VampireTick = 0.5f;

        /// <summary>Floor is Lava: seconds from one lava to the next, of lava, and of warning before it.</summary>
        public const float LavaCycle = 18f;
        public const float LavaSeconds = 4f;
        public const float LavaWarning = 3f;

        /// <summary>Floor is Lava: no lava this soon after the curse starts.</summary>
        private const float LavaGrace = 6f;

        /// <summary>Floor is Lava: share of most health burned each tick on the floor (half for a boss).</summary>
        private const float LavaBurn = 0.02f;
        private const float LavaTick = 0.5f;

        /// <summary>What the floor is doing, for the screen.</summary>
        public enum LavaState
        {
            None,
            Warning,
            Lava,
        }

        /// <summary>Floor is Lava, as this game's player sees it: nothing away from the arena.</summary>
        public static LavaState LocalLava { get; private set; }

        /// <summary>
        /// Floor is Lava, while it's on: seconds to the next lava (or, while the floor is lava,
        /// until it cools). Below 0 when the curse is off.
        /// </summary>
        public static float LavaCountdown { get; private set; } = -1f;

        /// <summary>Floor is Lava: whether the floor is lava just now, near the arena or not.</summary>
        public static bool LavaFlowing { get; private set; }

        private static double lavaStartedAt = double.NegativeInfinity;
        private static double polymorphStartedAt = double.NegativeInfinity;
        private static float lavaTickAt;
        private static float vampireTickAt;
        private static int terrainLayer = -1;
        private static MirrorView mirror;

        private static readonly HashSet<Curse> active = new HashSet<Curse>();
        private static ZDOID bait = ZDOID.None;
        private static Vector3 center;
        private static float heardAt = float.NegativeInfinity;
        private static ArenaSite site;
        internal static ArenaSite LavaSite => site;
        internal static Vector3 LavaCenter => center;
        private static float siteRetry;

        /// <summary>The weather this game forced, so only ours is undone.</summary>
        private static string forcedWeather;

        /// <summary>Whether this game is blowing the game's wind for a gale, so only ours is undone.</summary>
        private static bool windForced;

        private static readonly HashSet<string> missingWeather = new HashSet<string>();
        private static readonly Dictionary<ZDOID, float> hiccupAt = new Dictionary<ZDOID, float>();
        private static float dropAt;
        private static float hiccupScan;
        private static Character baitCharacter;
        private static float baitLookup;

        /// <summary>A new world session: no curses.</summary>
        public static void Reset()
        {
            if (mirror) mirror.enabled = false;
            active.Clear();
            bait = ZDOID.None;
            heardAt = float.NegativeInfinity;
            site = null;
            forcedWeather = null;
            windForced = false;
            hiccupAt.Clear();
            baitCharacter = null;
            LocalLava = LavaState.None;
            LavaCountdown = -1f;
            lavaStartedAt = polymorphStartedAt = double.NegativeInfinity;
            lavaTickAt = vampireTickAt = 0f;
            mirror = null;
        }

        public static void Receive(List<Curse> curses, ZDOID newBait, Vector3 arenaCenter, double lavaStart, double polymorphStart)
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
            lavaStartedAt = lavaStart;
            polymorphStartedAt = polymorphStart;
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
            UpdateWind();
            UpdateMirror();
            UpdateLava();

            Player player = Player.m_localPlayer;
            if (active.Count == 0 || !player) return;

            if (Has(Curse.Hiccups)) UpdateHiccups();
            if (Has(Curse.Vampire)) UpdateVampire();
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
            if (TrialRoom.Inside) want = BlackoutWeather(env);
            else if (player && active.Count > 0 && NearArena(player.transform.position))
            {
                if (Has(Curse.Blizzard)) want = Weather(BlizzardWeather);
                else if (Has(Curse.Rain)) want = Weather(RainWeather);
                else if (Has(Curse.Blackout)) want = BlackoutWeather(env);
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

        // ---- Gale

        /// <summary>
        /// The gale right now, the same on every game: worked out from the world's clock, which the
        /// server keeps in step everywhere. It comes slowly round the compass, swinging either side
        /// as it goes, and blows in gusts. The angle is the game's own wind angle (degrees, towards
        /// x = sin, z = cos).
        /// </summary>
        private static void Gale(out float angle, out float strength)
        {
            float t = ZNet.instance ? (float)(ZNet.instance.GetTimeSeconds() % 86400.0) : Time.time;
            float swing = GaleSwing * Mathf.Sin(t * 2f * Mathf.PI / 47f);
            angle = Mathf.Repeat(360f * t / GaleTurnSeconds + swing, 360f);
            strength = Mathf.Lerp(GaleLull, 1f, 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / GaleGustSeconds));
        }

        /// <summary>The speed the gale carries things along at right now.</summary>
        private static Vector3 GaleWind()
        {
            Gale(out float angle, out float strength);
            float radians = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians)) * (GaleSpeed * strength);
        }

        /// <summary>
        /// A gale's wind on this game while it's near the cursed arena: the game's own wind blows the
        /// gale's way at its strength, so capes, banners, flames and the wind's roar show where it's
        /// pushing. The wind is given back when the curse lifts or the player walks away.
        /// </summary>
        private static void UpdateWind()
        {
            EnvMan env = EnvMan.instance;
            if (!env)
            {
                windForced = false;
                return;
            }

            Player player = Player.m_localPlayer;
            if (Has(Curse.Gale) && player && NearArena(player.transform.position))
            {
                Gale(out float angle, out float strength);
                env.SetDebugWind(angle, strength);
                windForced = true;
            }
            else if (windForced)
            {
                env.ResetDebugWind();
                windForced = false;
            }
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

        // ---- Blackout

        /// <summary>
        /// Blackout's weather: the game's clear night, darker still, and dark all day. It's made
        /// once on each game that needs it. Only the light changes: the world's clock goes on, so
        /// nothing else in the world thinks it's night.
        /// </summary>
        private static string BlackoutWeather(EnvMan env)
        {
            if (env.GetEnv(BlackoutWeatherName) != null) return BlackoutWeatherName;
            string from = Weather(BlackoutBase);
            EnvSetup source = from != null ? env.GetEnv(from) : null;
            if (source == null) return null;

            EnvSetup dark = source.Clone();
            dark.m_name = BlackoutWeatherName;
            dark.m_default = false;
            dark.m_alwaysDark = true;
            dark.m_isCold = dark.m_isColdAtNight = dark.m_isFreezing = dark.m_isFreezingAtNight = dark.m_isWet = false;
            dark.m_ambColorDay = dark.m_ambColorNight = source.m_ambColorNight * BlackoutLight;
            dark.m_sunColorMorning = dark.m_sunColorEvening = dark.m_sunColorDay = dark.m_sunColorNight = source.m_sunColorNight * BlackoutLight;
            dark.m_fogColorMorning = dark.m_fogColorEvening = dark.m_fogColorDay = dark.m_fogColorNight = source.m_fogColorNight * BlackoutLight;
            dark.m_fogColorSunMorning = dark.m_fogColorSunEvening = dark.m_fogColorSunDay = dark.m_fogColorSunNight = source.m_fogColorSunNight * BlackoutLight;
            dark.m_fogDensityMorning = dark.m_fogDensityEvening = dark.m_fogDensityDay = dark.m_fogDensityNight = source.m_fogDensityNight;
            dark.m_lightIntensityDay = dark.m_lightIntensityNight = source.m_lightIntensityNight * BlackoutLight;
            dark.m_auroraIntensityMorning = dark.m_auroraIntensityEvening = dark.m_auroraIntensityDay = dark.m_auroraIntensityNight = 0f;
            dark.m_cloudOpacityMorning = dark.m_cloudOpacityEvening = dark.m_cloudOpacityDay = dark.m_cloudOpacityNight = Mathf.Max(source.m_cloudOpacityNight, 0.8f);
            env.AppendEnvironment(dark);
            return BlackoutWeatherName;
        }

        // ---- Mirror

        /// <summary>Mirror: this game's picture flips while its player is in the cursed arena.</summary>
        private static void UpdateMirror()
        {
            Player player = Player.m_localPlayer;
            bool want = Has(Curse.Mirror) && player && InCursedArea(player.transform.position);
            if (!want && !mirror) return;
            if (!mirror)
            {
                Camera camera = GameCamera.instance ? GameCamera.instance.m_camera : null;
                if (!camera) return;
                mirror = camera.GetComponent<MirrorView>();
                if (!mirror) mirror = camera.gameObject.AddComponent<MirrorView>();
            }

            if (mirror.enabled != want) mirror.enabled = want;
        }

        // EnemyHud projects these labels afresh each frame. Reflect only their anchors,
        // leaving the glyphs, boss bar and the rest of the HUD readable.
        [HarmonyPatch(typeof(EnemyHud), nameof(EnemyHud.UpdateHuds))]
        private static class MirrorNames
        {
            private static void Postfix(EnemyHud __instance)
            {
                if (!mirror || !mirror.isActiveAndEnabled) return;
                foreach (var data in __instance.m_huds.Values)
                {
                    if (!data.m_character || data.m_character.IsBoss() || !data.m_gui || !data.m_gui.activeSelf) continue;
                    Transform label = data.m_gui.transform;
                    Vector3 p = label.position;
                    p.x = Screen.width - p.x;
                    label.position = p;
                }
            }
        }

        // ---- Vampire

        /// <summary>Vampire: the player and the bots this game runs lose health, down to a quarter of it.</summary>
        private static void UpdateVampire()
        {
            if (Time.time < vampireTickAt) return;
            vampireTickAt = Time.time + VampireTick;
            foreach (Character c in Character.GetAllCharacters())
            {
                if (c != Player.m_localPlayer && !GauntletBot.IsBot(c)) continue;
                if (!Subject(c)) continue;
                float most = c.GetMaxHealth();
                float floor = most * VampireFloor;
                float health = c.GetHealth();
                if (health <= floor) continue;
                c.SetHealth(Mathf.Max(floor, health - most * VampireDrain * VampireTick));
            }
        }

        // ---- Floor is Lava

        /// <summary>
        /// Floor is Lava: what the floor is doing (from the world's clock, so every game agrees),
        /// and on lava, a burn twice a second for everything this game runs that's on the ground.
        /// </summary>
        private static void UpdateLava()
        {
            LocalLava = LavaState.None;
            LavaCountdown = -1f;
            LavaFlowing = false;
            if (!Has(Curse.FloorIsLava)) return;

            LavaState now = LavaNow(out float countdown);
            LavaCountdown = countdown;
            LavaFlowing = now == LavaState.Lava;
            Player player = Player.m_localPlayer;
            if (player && NearArena(player.transform.position)) LocalLava = now;
            if (now != LavaState.Lava || Time.time < lavaTickAt) return;
            lavaTickAt = Time.time + LavaTick;

            foreach (Character c in new List<Character>(Character.GetAllCharacters()))
            {
                if (!Subject(c) || !c.IsOnGround() || c.IsFlying() || c.IsSwimming() || !OnFloor(c)) continue;
                var hit = new HitData { m_point = c.transform.position + Vector3.up * 0.3f, m_dir = Vector3.up };
                hit.m_damage.m_fire = c.GetMaxHealth() * LavaBurn * (c.IsBoss() ? 0.5f : 1f);
                Hazards.Hurt(c, hit);
            }
        }

        /// <summary>
        /// The lava's clock: a warning, then lava, every <see cref="LavaCycle"/> seconds. A lava
        /// whose warning began before the curse had been on <see cref="LavaGrace"/> seconds
        /// doesn't come, so there's always a warning first. <paramref name="countdown"/> is the
        /// seconds to the next lava, or while the floor is lava, until it cools.
        /// </summary>
        private static LavaState LavaNow(out float countdown)
        {
            double clock = ZNet.instance ? ZNet.instance.GetTimeSeconds() : Time.time;
            double phase = clock % LavaCycle;

            // This cycle's lava, or the next one whose warning comes after the grace. Use the
            // host's start time, not when this game heard of the curse: otherwise delivery
            // latency could make different games skip different lavas.
            double lavaAt = clock - phase + (LavaCycle - LavaSeconds);
            while (lavaAt - LavaWarning < lavaStartedAt + LavaGrace) lavaAt += LavaCycle;

            if (clock >= lavaAt)
            {
                countdown = (float)(lavaAt + LavaSeconds - clock);
                return LavaState.Lava;
            }

            countdown = (float)(lavaAt - clock);
            return countdown <= LavaWarning ? LavaState.Warning : LavaState.None;
        }

        // ---- Polymorph

        /// <summary>Polymorph: seconds from one change to the next, and how long one lasts (the config's, which every game shares).</summary>
        public static float PolymorphEvery => Mathf.Max(5f, GauntletConfig.PolymorphEvery.Value);

        public static float PolymorphLength => Mathf.Clamp(GauntletConfig.PolymorphLength.Value, 1f, PolymorphEvery - 2f);

        /// <summary>
        /// Polymorph's clock, which every game agrees on: the fighters change every
        /// <see cref="PolymorphEvery"/> seconds from the curse's start, for
        /// <see cref="PolymorphLength"/>. True while they're changed, with
        /// <paramref name="countdown"/> the seconds until they're back; otherwise the seconds to the
        /// next change (below 0 when the curse is off). <paramref name="round"/> counts the changes.
        /// </summary>
        public static bool PolymorphNow(out float countdown, out int round)
        {
            countdown = -1f;
            round = 0;
            if (!Has(Curse.Polymorph) || double.IsInfinity(polymorphStartedAt)) return false;

            double clock = ZNet.instance ? ZNet.instance.GetTimeSeconds() : Time.time;
            double since = clock - polymorphStartedAt;
            if (since < 0d) since = 0d;
            round = (int)(since / PolymorphEvery);
            double phase = since - round * (double)PolymorphEvery;
            if (round > 0 && phase < PolymorphLength)
            {
                countdown = (float)(PolymorphLength - phase);
                return true;
            }

            countdown = (float)(PolymorphEvery - phase);
            return false;
        }

        /// <summary>Standing on the ground itself, not on a piece (a wall, a column, a step).</summary>
        private static bool OnFloor(Character c)
        {
            Collider ground = c.GetLastGroundCollider();
            if (!ground) return false;
            if (terrainLayer < 0) terrainLayer = LayerMask.NameToLayer("terrain");
            return ground.gameObject.layer == terrainLayer || ground.GetComponentInParent<Heightmap>() != null;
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
                // Jump checks the cost and OnJump spends it synchronously. Only the
                // curse gets a free jump, even if another jump happens this frame.
                float usualCost = c.m_jumpStaminaUsage;
                try
                {
                    c.m_jumpStaminaUsage = 0f;
                    c.Jump(true);
                }
                finally { c.m_jumpStaminaUsage = usualCost; }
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
        /// Ice Rink, for every character this game moves. Once a physics step the game walks a
        /// character by changing its body's speed straight to the one it wants: one push, in
        /// <c>Character.UpdateWalking</c>. On ice only a small share of that push gets through, so
        /// the speed you had carries on and your own move only slowly takes over.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.UpdateWalking))]
        private static class IceWalking
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                MethodInfo addForce = AccessTools.Method(typeof(Rigidbody), nameof(Rigidbody.AddForce),
                    new[] { typeof(Vector3), typeof(ForceMode) });
                MethodInfo push = AccessTools.Method(typeof(IceWalking), nameof(Push));
                int replaced = 0;
                foreach (CodeInstruction instruction in instructions)
                {
                    if (!instruction.Calls(addForce))
                    {
                        yield return instruction;
                        continue;
                    }

                    // body, change, mode are on the stack: add the character and call Push instead.
                    var self = new CodeInstruction(OpCodes.Ldarg_0);
                    self.labels.AddRange(instruction.labels);
                    self.blocks.AddRange(instruction.blocks);
                    yield return self;
                    yield return new CodeInstruction(OpCodes.Call, push);
                    replaced++;
                }

                if (replaced != 1)
                {
                    Jotunn.Logger.LogWarning($"Ice Rink: expected 1 push in Character.UpdateWalking, found {replaced}. Ice may not slide.");
                }
            }

            private static void Push(Rigidbody body, Vector3 change, ForceMode mode, Character character)
            {
                if (Has(Curse.IceRink) && OnIce(character))
                {
                    float grip = IceGrip;
                    change.x *= grip;
                    change.z *= grip;
                }

                body.AddForce(change, mode);
            }
        }

        /// <summary>
        /// Ice Rink: the share of a walking push that gets through, each physics step. Over
        /// <c>IceSlide</c> seconds a character's speed gets two thirds of the way to what they're
        /// trying to do: running, turning or stopping.
        /// </summary>
        private static float IceGrip => 1f - Mathf.Exp(-Time.fixedDeltaTime / Mathf.Max(0.1f, GauntletConfig.IceSlide.Value));

        /// <summary>
        /// Ice Rink: no grip underfoot. The game gives a character standing still a grippy body, so
        /// it stops at once when you let go of the keys; on ice it keeps sliding.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.UpdateBodyFriction))]
        private static class IceFriction
        {
            private static void Postfix(Character __instance)
            {
                if (!Has(Curse.IceRink) || !__instance.m_collider || !OnIce(__instance)) return;
                PhysicsMaterial material = __instance.m_collider.material;
                material.staticFriction = 0f;
                material.dynamicFriction = 0f;
                material.frictionCombine = PhysicsMaterialCombine.Minimum;
            }
        }

        private static bool OnIce(Character c) =>
            c && c.IsOnGround() && !c.IsFlying() && !c.IsSwimming() && Subject(c);

        /// <summary>
        /// Moon Gravity and Gale, for every character this game moves. Under moon gravity most of
        /// gravity is taken away while you're in the air, and no fall is long enough to hurt. A
        /// gale carries everything along with it.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.UpdateMotion))]
        private static class CursedMotion
        {
            private static void Postfix(Character __instance, float dt)
            {
                if (!Has(Curse.MoonGravity) && !Has(Curse.Gale)) return;
                Rigidbody body = __instance.m_body;
                if (!body || __instance.IsFlying() || __instance.IsSwimming() || !Subject(__instance)) return;
                bool grounded = __instance.IsOnGround();

                if (Has(Curse.MoonGravity) && !grounded && BelowMoonCeiling(__instance.transform.position))
                {
                    body.linearVelocity += -Physics.gravity * (MoonLift * dt);
                    float safe = __instance.transform.position.y + MoonSafeFall;
                    if (__instance.m_maxAirAltitude > safe) __instance.m_maxAirAltitude = safe;
                }

                if (Has(Curse.Gale)) Blow(__instance, body, grounded, dt);
            }
        }

        /// <summary>Whether moon gravity still lifts at <paramref name="position"/>: anywhere up to <see cref="MoonCeiling"/> below the top of the walls.</summary>
        private static bool BelowMoonCeiling(Vector3 position) =>
            site == null || position.y < site.Center.y + site.Layout.WallHeight - MoonCeiling;

        /// <summary>
        /// Gale. On the ground, the game's walking push sets a character's speed back to its own
        /// every physics step, so the wind adds its speed every step too, and the character drifts
        /// along at the wind's speed on top of its own. On ice the walking push only partly gets
        /// through, and so does the wind, for the same drift. In the air nothing sets the speed
        /// back, so there the wind only brings a character up to its speed.
        /// </summary>
        private static void Blow(Character character, Rigidbody body, bool grounded, float dt)
        {
            Vector3 wind = GaleWind();
            if (grounded)
            {
                if (Has(Curse.IceRink) && OnIce(character)) wind *= IceGrip;
                body.AddForce(wind, ForceMode.VelocityChange);
                return;
            }

            float speed = wind.magnitude;
            if (speed < 0.01f) return;
            Vector3 direction = wind / speed;
            float along = Vector3.Dot(body.linearVelocity, direction);
            if (along >= speed) return;
            body.AddForce(direction * Mathf.Min(speed - along, speed * dt / GaleAirLag), ForceMode.VelocityChange);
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
                if (!me || GauntletBot.IsBot(me) || GauntletSpawner.GetRunId(me) == 0 || me.IsTamed()) return; // turned by Loki's Trick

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

        /// <summary>
        /// Glass Cannon and Vampire, on the game that takes the hit. Glass Cannon doubles every
        /// hit on a fighter or an arena creature in the cursed arena. Vampire heals the fighter who
        /// hit an arena creature for a share of the health it took.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class CursedHits
        {
            private static void Prefix(Character __instance, object[] __args, out float __state)
            {
                __state = -1f;
                if (!Has(Curse.GlassCannon) && !Has(Curse.Vampire)) return;
                HitData hit = __args.Length > 1 ? __args[1] as HitData : null;
                if (hit == null || hit.m_attacker.IsNone()) return;
                ZNetView nview = __instance.m_nview;
                if (!nview || !nview.IsValid() || !nview.IsOwner() || __instance.IsDead()) return;
                if (!InCursedArea(__instance.transform.position)) return;

                bool fighter = __instance.IsPlayer() || GauntletBot.IsBot(__instance);
                bool creature = !fighter && GauntletSpawner.GetRunId(__instance) != 0;
                if (!fighter && !creature) return;
                if (Has(Curse.GlassCannon)) hit.m_damage.Modify(2f);
                if (Has(Curse.Vampire) && creature) __state = __instance.GetHealth();
            }

            private static void Postfix(Character __instance, object[] __args, float __state)
            {
                if (__state <= 0f) return;
                HitData hit = __args[1] as HitData;
                if (hit == null) return;

                ZNetView nview = __instance.m_nview;
                float after = nview && nview.IsValid() ? Mathf.Max(0f, __instance.GetHealth()) : 0f;
                float dealt = __state - after;
                if (dealt <= 0f) return;

                GameObject go = ZNetScene.instance ? ZNetScene.instance.FindInstance(hit.m_attacker) : null;
                Character attacker = go ? go.GetComponent<Character>() : null;
                if (!attacker || attacker.IsDead() || (!attacker.IsPlayer() && !GauntletBot.IsBot(attacker))) return;
                if (!InCursedArea(attacker.transform.position)) return;
                attacker.Heal(dealt * VampireBite, true);
            }
        }
    }

    /// <summary>Mirror: flips the camera's finished picture left to right. The HUD is drawn after it, so it reads as usual.</summary>
    internal class MirrorView : MonoBehaviour
    {
        private static readonly Vector2 Flip = new Vector2(-1f, 1f);
        private static readonly Vector2 Shift = new Vector2(1f, 0f);

        private void OnRenderImage(RenderTexture source, RenderTexture destination) =>
            Graphics.Blit(source, destination, Flip, Shift);
    }
}
