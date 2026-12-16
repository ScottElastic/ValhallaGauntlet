using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Ui;

namespace ValhallaGauntlet.Run
{
    /// <summary>What an ultimate does to a player, as the host tells their game.</summary>
    internal enum UltimateCall
    {
        /// <summary>Berserker: endless stamina and quick healing for a while.</summary>
        Berserker,

        /// <summary>Skjaldborg: much less damage for a while.</summary>
        Shield,

        /// <summary>Hel's Bargain, for the one who struck it: a share of their health.</summary>
        HelsPrice,

        /// <summary>Hel's Bargain, for the one brought back: untouchable for a moment once they're back in the arena.</summary>
        HelsGift,

        /// <summary>Gjallarhorn: berserk, like Berserker, because someone blew the horn.</summary>
        Horn,

        /// <summary>TrollHeim: a troll for a while.</summary>
        Troll,

        /// <summary>Mana Hoarder: endless eitr for a while.</summary>
        Mana,

        /// <summary>Valkyrie: flight for a while.</summary>
        Valkyrie,
    }

    /// <summary>
    /// On every game: the ultimate key (R), and what ultimates do. The key asks the host
    /// (<c>GauntletRun.Ultimates</c>), which says what happens to whom. In the arena, during a
    /// run with an ultimate, the key is the ultimate's: R no longer puts the weapons away there.
    ///
    /// What happens to a player happens on their own game (Berserker, Gjallarhorn, Skjaldborg,
    /// Hel's Bargain). What happens to a monster happens on the game that runs it: Berserk
    /// Shout's and Ginnungagap's flings, Fimbulwinter's and Gleipnir's freeze, Huginn's Mark. A
    /// frozen or marked monster says until when in its network object, so every game shows it and
    /// it stays that way if another game takes it over.
    /// </summary>
    internal class UltimateEffects : MonoBehaviour
    {
        internal static UltimatePower PowerAt(int wave) =>
            new UltimatePower(wave, GauntletConfig.FirstUltimateWave.Value, GauntletConfig.WavesPerTier.Value);

        internal static readonly int EinherjarDamageKey = "ValhallaGauntlet.EinherjarDamage".GetStableHashCode();

        /// <summary>The host tells a player what an ultimate does to them: what, and whose it was.</summary>
        public const string CallRpc = "ValhallaGauntlet_UltimateCall";

        /// <summary>The host asks the game that runs a monster to fling it: where to land.</summary>
        public const string FlingRpc = "ValhallaGauntlet_Fling";

        /// <summary>The host asks the game that runs a monster to freeze it: for how long.</summary>
        public const string FreezeRpc = "ValhallaGauntlet_Freeze";

        /// <summary>The host asks the game that runs a monster to mark it (Huginn's Mark): for how long.</summary>
        public const string MarkRpc = "ValhallaGauntlet_Mark";

        /// <summary>Fimbulwinter: until when a monster is frozen, in the world's time, in milliseconds.</summary>
        private static readonly int FrozenKey = "ValhallaGauntlet.FrozenUntil".GetStableHashCode();

        /// <summary>Huginn's Mark: until when a monster is marked, the same way.</summary>
        private static readonly int MarkedKey = "ValhallaGauntlet.MarkedUntil".GetStableHashCode();

        /// <summary>TrollHeim: until when a player is a troll, on their own network object, so every game shows them troll-sized.</summary>
        private static readonly int TrollKey = "ValhallaGauntlet.TrollUntil".GetStableHashCode();

        /// <summary>Valkyrie: the most speed in the air, across and up or down (the game's own flight is much faster).</summary>
        private const float FlySpeed = 9f;
        private const float ClimbSpeed = 6f;

        /// <summary>Valkyrie: how far inside the walls a flier is kept.</summary>
        private const float WallGap = 1.5f;

        /// <summary>Valkyrie: how long after the flight a fall still doesn't hurt, if the player hasn't landed by then.</summary>
        private const float SoftLandingSeconds = 15f;

        /// <summary>TrollHeim: the least time between one shockwave and the next.</summary>
        private const float QuakeGap = 0.4f;

        private static float trollUntil;
        private static float manaUntil;
        private static float flyUntil;
        private static float softUntil;
        private static float quakeAt;
        private static ArenaSite flySite;

        public static bool Trolling => Time.time < trollUntil;
        private static bool Hoarding => Time.time < manaUntil;
        private static bool Flying => flyUntil > 0f;

        /// <summary>How long a press waits for the host before the key works again.</summary>
        private const float PendingSeconds = 1.5f;

        /// <summary>Hel's Bargain: how long the grace waits for the player to be back in the arena.</summary>
        private const float GiftWaitSeconds = 60f;

        /// <summary>Berserker: how often the healing ticks.</summary>
        private const float RegenTick = 0.25f;

        /// <summary>How often this game looks for monsters to freeze or thaw.</summary>
        private const float FrozenScan = 0.2f;

        private static float hornUntil;
        internal static int Appearance => ArtState.Pack(Raging, Shielded, Hoarding, flyUntil-Time.time,
            Time.time < hornUntil, PerkEffects.Saved, PerkEffects.Charges);

        private static float rageUntil;
        private static float shieldUntil;
        private static float graceUntil;
        private static float giftUntil;
        private static float giftGrace;
        private static float pendingUntil, secondPendingUntil;
        private float regenAt;
        private float scanAt;

        /// <summary>Monsters this game shows frozen (their animation stopped), to start them again.</summary>
        private static readonly HashSet<Character> stilled = new HashSet<Character>();

        public static bool Raging => Time.time < rageUntil;
        private static bool Shielded => Time.time < shieldUntil;
        private static bool InGrace => Time.time < graceUntil;

        /// <summary>The key's name, as the config has it: "R".</summary>
        public static string SecondKeyName => GauntletConfig.SecondUltimateKey.Value.ToString();
        public static string OfferKey(HudState hud) => GauntletUltimates.Valid(hud.Ultimate) ? SecondKeyName : KeyName;
        public static string KeyName => GauntletConfig.UltimateKey.Value.ToString();

        public static void RegisterRpc()
        {
            Reset();
            ZRoutedRpc.instance.Register<int, string, float>(CallRpc, (sender, call, from, seconds) =>
            {
                if (RunSnapshot.FromHost(sender)) Hear((UltimateCall)call, from, seconds);
            });
        }

        /// <summary>A new world session: nothing going on.</summary>
        public static void Reset()
        {
            hornUntil = rageUntil = shieldUntil = graceUntil = giftUntil = secondPendingUntil = pendingUntil = 0f;
            trollUntil = manaUntil = flyUntil = softUntil = quakeAt = 0f;
            flySite = null;
            stilled.Clear();
        }

        private static bool IsLocal(Character c) => c && c == Player.m_localPlayer;

        // ---- The key

        /// <summary>
        /// Whether the key is the ultimate's right now: this player fights in the run, has an
        /// ultimate, and is in the arena (not the armory). Anywhere else it does what it always did.
        /// </summary>
        private static bool KeyIsUltimate(HudState hud)
        {
            Player player = Player.m_localPlayer;
            if (hud == null || !player || hud.PerkSteps.Length == 0 || !GauntletUltimates.Valid(hud.Ultimate)) return false;
            Vector3 at = player.transform.position;
            return KnownArenas.Near(at, 0f) && !KnownArenas.InArmory(at);
        }

        /// <summary>The ultimate key went down this frame, and the player isn't typing or in a window.</summary>
        private static bool KeyPressed(bool second = false)
        {
            KeyboardShortcut key = second ? GauntletConfig.SecondUltimateKey.Value : GauntletConfig.UltimateKey.Value;
            if (key.MainKey == KeyCode.None || Typing()) return false;
            if (!ZInput.GetKeyDown(key.MainKey, false)) return false;
            return key.Modifiers.All(m => ZInput.GetKey(m, false));
        }

        private static bool Typing() =>
            Console.IsVisible() || (Chat.instance && Chat.instance.HasFocus()) || TextInput.IsVisible() || Menu.IsVisible() ||
            InventoryGui.IsVisible() || Minimap.IsOpen() || StoreGui.IsVisible() || PerkPanel.IsOpen;

        /// <summary>
        /// <c>arena ult</c>: this player's ultimate, or what's on offer. <c>arena ult 2</c> or
        /// <c>arena ult fimbulwinter</c> picks from the offer; <c>arena ult use</c> is the key.
        /// </summary>
        public static string Command(string arg)
        {
            HudState hud = GauntletHud.Current;
            if (hud == null) return "No run is on near you.";
            if (hud.PerkSteps.Length == 0) return "You're not fighting in this run, so you have no ultimate.";

            string text = arg?.Trim().ToLowerInvariant() ?? "";
            if (text == "use" || text == "use2")
            {
                bool second = text == "use2";
                string why = Use(hud, second);
                return why == null ? $"Unleashing {GauntletUltimates.NameOf(second ? hud.SecondUltimate : hud.Ultimate)}..." : why.Length > 0 ? why : "Not right now.";
            }

            UltimatePower power = PowerAt(hud.Wave);
            var offer = hud.UltimateOffer.Where(GauntletUltimates.Valid).Select(u => (Ultimate)u).ToList();
            if (text.Length == 0)
            {
                string Slot(int id, bool spent, string key) => !GauntletUltimates.Valid(id) ? "" :
                    $"[{key}] {GauntletUltimates.NameOf(id)}" +
                    (GauntletUltimates.Scales((Ultimate)id) ? $" (rank {power.Rank})" : "") +
                    $" · {GauntletUltimates.Effect((Ultimate)id, power)}. " +
                    (spent ? "Spent. Back next wave." : "Ready.") + "\n";
                string chosen = Slot(hud.Ultimate, hud.UltimateUsed, KeyName) + Slot(hud.SecondUltimate, hud.SecondUsed, SecondKeyName);
                if (offer.Count == 0 && chosen.Length > 0) return chosen.TrimEnd();
                if (offer.Count == 0)
                {
                    return GauntletConfig.Ultimates.Value
                        ? $"No ultimate yet: you choose one in the break before wave {GauntletConfig.FirstUltimateWave.Value}."
                        : "Ultimates are off ('15 - Ultimates' in the config).";
                }

                IEnumerable<string> choices = offer.Select((u, i) => $"{i + 1}) {GauntletUltimates.Name(u)}: {GauntletUltimates.Effect(u, power)}");
                return chosen + $"Choose your ultimate [{OfferKey(hud)}]: {string.Join("; ", choices.ToArray())}. Pick with 'arena ult <1-{offer.Count}>' or the perk panel " +
                       $"([{PerkPanel.KeyName}]) between waves.";
            }

            if (!PerkPanel.CanChooseUltimate(hud))
            {
                return offer.Count == 0 ? "You have no ultimate to choose." : "Ultimates are chosen between waves.";
            }

            int slot = int.TryParse(text, out int n) ? n - 1 : -1;
            if (slot < 0 && GauntletUltimates.TryParse(text, out Ultimate named)) slot = offer.IndexOf(named);
            if (slot < 0 || slot >= offer.Count)
                return $"Pick 1 to {offer.Count}, or one of: {string.Join(", ", offer.Select(GauntletUltimates.Name).ToArray())}.";

            PerkPanel.AskUltimate(hud.UltimateOfferId, slot);
            return $"Asked for {GauntletUltimates.Name(offer[slot])}.";
        }

        /// <summary>Asks the host to unleash this player's ultimate. Null if asked; otherwise why not.</summary>
        private static string Use(HudState hud, bool second)
        {
            Player player = Player.m_localPlayer;
            if (hud == null || !player || hud.PerkSteps.Length == 0) return "You're not fighting in a run.";
            int id = second ? hud.SecondUltimate : hud.Ultimate;
            if (!GauntletUltimates.Valid(id))
            {
                return hud.UltimateOfferId != 0
                    ? $"Choose your ultimate first: open the perk panel ([{PerkPanel.KeyName}]) between waves."
                    : $"No ultimate yet: they come with wave {(second ? GauntletConfig.SecondUltimateWave : GauntletConfig.FirstUltimateWave).Value}.";
            }

            string name = GauntletUltimates.NameOf(id);
            if (hud.Phase != RunPhase.Spawning && hud.Phase != RunPhase.Fighting) return $"{name} is for the fight.";
            if (second ? hud.SecondUsed : hud.UltimateUsed) return $"{name} is spent: it's back next wave.";
            if (player.IsDead()) return "";
            if (Time.time < (second ? secondPendingUntil : pendingUntil)) return "";

            if (second) secondPendingUntil = Time.time + PendingSeconds;
            else pendingUntil = Time.time + PendingSeconds;
            ArenaProps.ToHost(GauntletRun.UltimateUseRpc, hud.Wave, second);
            return null;
        }

        private void Update()
        {
            HudState hud = GauntletHud.Current;
            bool second = SecondPressed(hud);
            if (second || (KeyPressed() && KeyIsUltimate(hud)))
            {
                string why = Use(hud, second);
                if (!string.IsNullOrEmpty(why) && Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, why);
            }

            Player player = Player.m_localPlayer;
            if (RunSnapshot.ActiveRun == 0)
            {
                // Not in a run (any more): nothing carries on past it. A long loading screen on
                // the way back from Hel can lose the HUD for a while, so that isn't the test.
                hornUntil = rageUntil = shieldUntil = giftUntil = graceUntil = manaUntil = 0f;
                if (trollUntil > 0f) EndTroll(player);
                if (Flying) EndFlight(player, false);
            }

            UpdateRage(player);
            UpdateGift(player);
            UpdateTroll(player);
            UpdateFlight(player);
        }

        private void LateUpdate()
        {
            // After the game's own animation updates, which would start a frozen monster moving again.
            if (Time.time >= scanAt)
            {
                scanAt = Time.time + FrozenScan;
                ScanFrozen();
            }

            foreach (Character c in stilled)
            {
                if (c && c.m_animator) c.m_animator.speed = 0f;
            }
        }

        // ---- What the host says happens to this player

        private static void Hear(UltimateCall call, string from, float seconds)
        {
            Player player = Player.m_localPlayer;
            if (!player) return;
            string whose = string.IsNullOrEmpty(from) || from == player.GetPlayerName() ? "" : $" ({from})";
            switch (call)
            {
                case UltimateCall.Berserker:
                case UltimateCall.Horn:
                    if (player.IsDead()) return;
                    if (seconds <= 0f) seconds = GauntletUltimates.BerserkerSeconds;
                    if (call == UltimateCall.Horn) hornUntil = Time.time + seconds;
                    rageUntil = Mathf.Max(rageUntil, Time.time + seconds);
                    player.AddStamina(player.GetMaxStamina());
                    string cry = call == UltimateCall.Horn ? $"GJALLARHORN{whose}!" : "BERSERKER!";
                    player.Message(MessageHud.MessageType.Center, $"{cry} Endless stamina and fast healing for {seconds:0} seconds.");
                    break;

                case UltimateCall.Shield:
                    if (player.IsDead()) return;
                    if (seconds <= 0f) seconds = GauntletUltimates.ShieldSeconds;
                    shieldUntil = Mathf.Max(shieldUntil, Time.time + seconds);
                    player.Message(MessageHud.MessageType.TopLeft,
                        $"Skjaldborg{whose}! {Mathf.RoundToInt(GauntletUltimates.ShieldBlock * 100f)}% less damage for {seconds:0} seconds.");
                    break;

                case UltimateCall.HelsPrice:
                    if (player.IsDead()) return;
                    player.SetHealth(Mathf.Max(1f, player.GetHealth() * (1f - GauntletUltimates.HelPrice)));
                    player.Message(MessageHud.MessageType.TopLeft, $"Hel takes her price for {from}: {GauntletUltimates.HelPrice:P0} of your health.");
                    break;

                case UltimateCall.HelsGift:
                    giftGrace = seconds > 0f ? seconds : GauntletUltimates.HelGraceSeconds;
                    giftUntil = Time.time + GiftWaitSeconds;
                    break;

                case UltimateCall.Troll:
                    if (player.IsDead()) return;
                    if (seconds <= 0f) seconds = GauntletUltimates.TrollSeconds;
                    trollUntil = Mathf.Max(trollUntil, Time.time + seconds);
                    SetTrollMark(player, seconds);
                    player.Message(MessageHud.MessageType.Center,
                        $"TROLLHEIM! You're a troll for {seconds:0.#} seconds: nothing hurts you, and every hit knocks them flat.");
                    break;

                case UltimateCall.Mana:
                    if (player.IsDead()) return;
                    if (seconds <= 0f) seconds = GauntletUltimates.ManaSeconds;
                    manaUntil = Mathf.Max(manaUntil, Time.time + seconds);
                    player.AddEitr(player.GetMaxEitr());
                    player.Message(MessageHud.MessageType.Center, $"MANA HOARDER! Endless eitr for {seconds:0} seconds: cast away.");
                    break;

                case UltimateCall.Valkyrie:
                    if (player.IsDead()) return;
                    if (seconds <= 0f) seconds = GauntletUltimates.ValkyrieSeconds;
                    StartFlight(player, seconds);
                    break;
            }
        }

        // ---- TrollHeim: troll-sized, unhurt, and every hit a knockdown

        /// <summary>Says on the player's own network object until when they're a troll, so every game scales them.</summary>
        private static void SetTrollMark(Player player, float seconds)
        {
            if (!player || !player.m_nview || !player.m_nview.IsValid() || !player.m_nview.IsOwner()) return;
            long until = seconds > 0f ? Now() + (long)(seconds * 1000f) : 0L;
            player.m_nview.GetZDO().Set(TrollKey, until);
        }

        private static void UpdateTroll(Player player)
        {
            if (trollUntil > 0f && (Time.time >= trollUntil || !player || player.IsDead())) EndTroll(player);
        }

        private static void EndTroll(Player player)
        {
            bool was = trollUntil > 0f;
            trollUntil = 0f;
            SetTrollMark(player, 0f);
            if (was && player && !player.IsDead()) player.Message(MessageHud.MessageType.TopLeft, "You shrink back to your own size.");
        }

        /// <summary>How much bigger TrollHeim makes a player, on any game: 1 when they're not a troll.</summary>
        public static float SizeOf(Player p)
        {
            if (!p || !p.m_nview || !p.m_nview.IsValid() || !ZNet.instance) return 1f;
            long until = p.m_nview.GetZDO().GetLong(TrollKey, 0L);
            return until > 0L && until > Now() ? GauntletUltimates.TrollScale : 1f;
        }

        /// <summary>A troll's hits: harder, and each one knocks its target and the monsters round it flat.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Damage), typeof(HitData))]
        private static class TrollFists
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                Player player = Player.m_localPlayer;
                if (!Trolling || PerkStrikes.Dealing || hit == null || !player || hit.m_attacker != player.GetZDOID() || __instance == player) return;
                if (hit.m_hitType == HitData.HitType.Burning || hit.m_hitType == HitData.HitType.Poisoned ||
                    hit.m_hitType == HitData.HitType.Freezing || !PerkStrikes.IsArenaMonster(__instance))
                {
                    return;
                }

                hit.m_damage.Modify(1f + GauntletUltimates.TrollDamage);
                hit.m_pushForce = Mathf.Max(hit.m_pushForce, 60f);
                hit.m_staggerMultiplier = Mathf.Max(hit.m_staggerMultiplier, 100f); // the game's own forced stagger
                Quake(player, __instance, hit.GetTotalDamage());
            }
        }

        /// <summary>The ground shakes where a troll hits: the monsters round the target are knocked down too, and hurt a little.</summary>
        private static void Quake(Player player, Character target, float damage)
        {
            if (Time.time < quakeAt) return;
            quakeAt = Time.time + QuakeGap;
            Vector3 at = target.transform.position;
            var near = new List<Character>();
            Character.GetCharactersInRange(at, GauntletUltimates.TrollQuakeRadius, near);
            foreach (Character c in near)
            {
                if (c == target || !PerkStrikes.IsArenaMonster(c)) continue;
                Vector3 dir = c.transform.position - at;
                dir.y = 0f;
                var hit = new HitData();
                hit.m_damage.m_blunt = Mathf.Max(1f, damage * 0.25f);
                hit.m_point = c.GetCenterPoint();
                hit.m_dir = dir.sqrMagnitude > 0.01f ? dir.normalized : player.transform.forward;
                hit.m_pushForce = 60f;
                hit.m_staggerMultiplier = 100f;
                hit.m_hitType = HitData.HitType.PlayerHit;
                hit.SetAttacker(player);
                PerkStrikes.Deal(c, hit);
            }

            PerkFx.Broadcast(PerkFxKind.Slam, at, new Vector3(GauntletUltimates.TrollQuakeRadius * 2f, 0f, 0f));
        }

        // ---- Mana Hoarder: eitr that never runs out

        [HarmonyPatch(typeof(Player), nameof(Player.UseEitr))]
        private static class HoardedEitr
        {
            private static void Prefix(Player __instance, ref float __0)
            {
                if (Hoarding && __0 > 0f && IsLocal(__instance)) __0 = 0f;
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.HaveEitr))]
        private static class HoardedHaveEitr
        {
            private static void Postfix(Player __instance, ref bool __result)
            {
                if (Hoarding && IsLocal(__instance)) __result = true;
            }
        }

        // ---- Valkyrie: the game's own flight, kept inside the arena, and a soft landing

        private static void StartFlight(Player player, float seconds)
        {
            flySite = KnownArenas.SiteAt(player.transform.position);
            flyUntil = Mathf.Max(flyUntil, Time.time + seconds);
            softUntil = 0f;
            player.m_debugFly = true;
            player.m_maxAirAltitude = player.transform.position.y;
            string up = ZInput.IsGamepadActive() ? "jump" : "Space";
            string down = ZInput.IsGamepadActive() ? "crouch" : "Ctrl";
            player.Message(MessageHud.MessageType.Center, $"VALKYRIE! Fly for {seconds:0} seconds: {up} to rise, {down} to sink.");
        }

        private static void UpdateFlight(Player player)
        {
            if (Flying)
            {
                if (!player || player.IsDead()) EndFlight(player, false);
                else if (Time.time >= flyUntil) EndFlight(player, true);
                else if (!player.m_debugFly) player.m_debugFly = true; // something else switched it off
            }

            if (softUntil <= 0f) return;
            if (!player || player.IsDead() || Time.time >= softUntil || (player.IsOnGround() && !Flying))
            {
                softUntil = 0f;
                return;
            }

            // The fall is counted from here, so it never hurts.
            player.m_maxAirAltitude = player.transform.position.y;
        }

        private static void EndFlight(Player player, bool tell)
        {
            flyUntil = 0f;
            flySite = null;
            if (!player) return;
            player.m_debugFly = false;
            if (player.m_body) player.m_body.useGravity = true;
            player.m_maxAirAltitude = player.transform.position.y;
            softUntil = Time.time + SoftLandingSeconds;
            if (tell && !player.IsDead()) player.Message(MessageHud.MessageType.TopLeft, "Your wings fold: down you float.");
        }

        /// <summary>
        /// After the game's flight sets the player's speed: no faster than <see cref="FlySpeed"/>,
        /// and held inside the arena's walls and under its ceiling.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.UpdateDebugFly))]
        private static class ValkyrieFlight
        {
            private static void Postfix(Character __instance)
            {
                if (!Flying || !IsLocal(__instance) || !__instance.m_body) return;
                Rigidbody body = __instance.m_body;
                Vector3 v = body.linearVelocity;
                var across = new Vector3(v.x, 0f, v.z);
                if (across.magnitude > FlySpeed) across = across.normalized * FlySpeed;
                v = new Vector3(across.x, Mathf.Clamp(v.y, -ClimbSpeed, ClimbSpeed), across.z);

                if (flySite != null)
                {
                    Vector3 p = body.position;
                    Vector3 out_ = p - flySite.Center;
                    out_.y = 0f;
                    float room = flySite.Layout.Apothem - WallGap;
                    if (out_.magnitude > room)
                    {
                        Vector3 n = out_.normalized;
                        float outward = Vector3.Dot(v, n);
                        if (outward > 0f) v -= n * outward;
                        v -= n * Mathf.Min(3f, out_.magnitude - room); // eased back in
                    }

                    float ceiling = flySite.Center.y + GauntletUltimates.ValkyrieCeiling;
                    if (p.y > ceiling) v.y = Mathf.Min(v.y, -1f);
                }

                body.linearVelocity = v;
            }
        }

        /// <summary>Berserker: health back every tick while it lasts.</summary>
        private void UpdateRage(Player player)
        {
            if (!Raging || Time.time < regenAt) return;
            regenAt = Time.time + RegenTick;
            if (!player || player.IsDead() || player.GetHealth() >= player.GetMaxHealth()) return;
            player.Heal(player.GetMaxHealth() * GauntletUltimates.BerserkerRegen * RegenTick, false);
        }

        /// <summary>Hel's Bargain: the grace starts once the player is back on their feet in the arena.</summary>
        private static void UpdateGift(Player player)
        {
            if (giftUntil <= 0f) return;
            if (Time.time >= giftUntil)
            {
                giftUntil = 0f;
                return;
            }

            if (!player || player.IsDead() || player.IsTeleporting()) return;
            Vector3 at = player.transform.position;
            if (!KnownArenas.Near(at, 0f) || KnownArenas.InArmory(at)) return;
            giftUntil = 0f;
            graceUntil = Time.time + giftGrace;
            PerkFx.Broadcast(PerkFxKind.Undying, at);
        }

        // ---- Berserker: stamina

        [HarmonyPatch(typeof(Player), nameof(Player.UseStamina))]
        private static class RageStamina
        {
            private static void Prefix(Player __instance, ref float __0)
            {
                if (Raging && __0 > 0f && IsLocal(__instance)) __0 = 0f;
            }
        }

        [HarmonyPatch(typeof(Player), nameof(Player.HaveStamina))]
        private static class RageHaveStamina
        {
            private static void Postfix(Player __instance, ref bool __result)
            {
                if (Raging && IsLocal(__instance)) __result = true;
            }
        }

        // ---- Skjaldborg and Hel's grace: less damage, or none (on the game that owns the player)

        /// <summary>Before Undying looks at the hit, so a hit the shield or the grace takes doesn't use it up.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.ApplyDamage))]
        [HarmonyPriority(Priority.First)]
        private static class ShieldWall
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !IsLocal(__instance) || __instance.IsDead()) return;
                if (InGrace || Trolling) hit.m_damage.Modify(0f);
                else if (Shielded)
                {
                    GauntletArt.ShieldHit(__instance);
                    hit.m_damage.Modify(1f - GauntletUltimates.ShieldBlock);
                }
            }
        }

        private static bool SecondPressed(HudState hud) => hud != null &&
            (hud.Phase == RunPhase.Spawning || hud.Phase == RunPhase.Fighting) &&
            GauntletUltimates.Valid(hud.SecondUltimate) && KeyPressed(true) && KeyIsUltimate(hud);

        [HarmonyPatch(typeof(Player), nameof(Player.StartGuardianPower))]
        private static class KeepGuardianPower
        {
            private static bool Prefix(Player __instance) => !IsLocal(__instance) || !SecondPressed(GauntletHud.Current);
        }

        // ---- The key: R puts the weapons away, except when it's the ultimate's

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.HideHandItems))]
        private static class KeepWeaponsOut
        {
            private static bool Prefix(Humanoid __instance)
            {
                if (!IsLocal(__instance)) return true;
                if (SecondPressed(GauntletHud.Current)) return false;
                if (!KeyPressed()) return true;
                return !KeyIsUltimate(GauntletHud.Current);
            }
        }

        // ---- Monsters: flung, frozen and marked, on the game that runs them

        /// <summary>Every creature can be flung, frozen and marked, by whoever's game runs it.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Awake))]
        private static class Registered
        {
            private static void Postfix(Character __instance)
            {
                if (__instance.IsPlayer() || !__instance.m_nview || !__instance.m_nview.IsValid()) return;
                Character c = __instance;
                __instance.m_nview.Register<Vector3>(FlingRpc, (sender, land) =>
                {
                    if (RunSnapshot.FromHost(sender)) Fling(c, land);
                });
                __instance.m_nview.Register<float>(FreezeRpc, (sender, seconds) =>
                {
                    if (RunSnapshot.FromHost(sender)) Freeze(c, seconds);
                });
                __instance.m_nview.Register<float>(MarkRpc, (sender, seconds) =>
                {
                    if (RunSnapshot.FromHost(sender)) Mark(c, seconds);
                });
            }
        }

        private static bool Owned(Character c) => c && c.m_nview && c.m_nview.IsValid() && c.m_nview.IsOwner();

        /// <summary>
        /// Berserk Shout and Ginnungagap: up and over, to land at <paramref name="land"/>. Bosses
        /// and flyers don't fly; they're shoved that way instead.
        /// </summary>
        private static void Fling(Character c, Vector3 land)
        {
            if (!Owned(c) || c.IsDead()) return;
            Vector3 away = land - c.transform.position;
            away.y = 0f;
            float distance = away.magnitude;
            Vector3 dir = distance > 0.01f ? away / distance : c.transform.forward;
            if (c.IsBoss() || c.IsFlying() || !c.m_body)
            {
                c.ApplyPushback(dir, GauntletUltimates.ShoutBossPush);
                c.Stagger(dir);
                return;
            }

            // Thrown up at ShoutLift, it's in the air 2 × lift / g: fast enough sideways to cover the distance in that.
            float gravity = Mathf.Max(1f, -Physics.gravity.y);
            float airborne = 2f * GauntletUltimates.ShoutLift / gravity;
            Vector3 v = dir * Mathf.Min(distance / airborne, 30f);
            v.y = GauntletUltimates.ShoutLift;
            c.ForceJump(v, false);
        }

        /// <summary>Fimbulwinter and Gleipnir: frozen until then, said in the monster's network object so every game sees it.</summary>
        private static void Freeze(Character c, float seconds)
        {
            if (!Owned(c) || c.IsDead() || !ZNet.instance || seconds <= 0f) return;
            long until = Now() + (long)(seconds * 1000f);
            ZDO zdo = c.m_nview.GetZDO();
            GauntletArt.Stamp(zdo, seconds >= GauntletUltimates.BindSeconds ? GauntletArt.ChainKey : GauntletArt.IceKey, seconds);
            if (zdo.GetLong(FrozenKey, 0L) < until) zdo.Set(FrozenKey, until);
            if (c.GetBaseAI() is BaseAI ai) ai.StopMoving();
        }

        private static long Now() => ZNet.instance ? (long)(ZNet.instance.GetTimeSeconds() * 1000.0) : 0L;

        /// <summary>Huginn's Mark: marked until then, the same way.</summary>
        private static void Mark(Character c, float seconds)
        {
            if (!Owned(c) || c.IsDead() || !ZNet.instance || seconds <= 0f) return;
            long until = Now() + (long)(seconds * 1000f);
            ZDO zdo = c.m_nview.GetZDO();
            if (zdo.GetLong(MarkedKey, 0L) < until) zdo.Set(MarkedKey, until);
        }

        /// <summary>Whether a monster carries Huginn's Mark now, on any game.</summary>
        public static bool IsMarked(Character c)
        {
            if (!c || c.IsPlayer() || !c.m_nview || !c.m_nview.IsValid() || !ZNet.instance) return false;
            long until = c.m_nview.GetZDO().GetLong(MarkedKey, 0L);
            return until > 0L && until > Now();
        }

        /// <summary>Apply the summon bonus once where the hit lands. Only the four summoned
        /// draugr carry this value, and only monsters from their own run qualify.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class EinherjarStrike
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null) return;
                int run = GauntletSpawner.GetRunId(__instance);
                if (run == 0) return;
                Character attacker = hit.GetAttacker();
                if (GauntletRun.AllyOf(attacker) != run) return;
                float damage = attacker.m_nview.GetZDO().GetFloat(EinherjarDamageKey, 1f);
                if (damage > 1f) hit.ApplyModifier(damage);
            }
        }

        /// <summary>A marked monster takes more from every hit (on the game that runs it, where the hit lands).</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.ApplyDamage))]
        private static class MarkedPrey
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !IsMarked(__instance) || __instance.IsDead()) return;
                float more = __instance.IsBoss() ? GauntletUltimates.MarkBossDamage : GauntletUltimates.MarkDamage;
                hit.m_damage.Modify(1f + more);
            }
        }

        /// <summary>Everyone can see which monsters the ravens marked: it's in their name.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.GetHoverName))]
        private static class MarkedName
        {
            private static void Postfix(Character __instance, ref string __result)
            {
                if (IsMarked(__instance)) __result = "<color=#ffd24a>MARKED</color> " + __result;
            }
        }

        /// <summary>Whether a monster is frozen now, on any game.</summary>
        public static bool IsFrozen(Character c)
        {
            if (!c || c.IsPlayer() || !c.m_nview || !c.m_nview.IsValid() || !ZNet.instance) return false;
            long until = c.m_nview.GetZDO().GetLong(FrozenKey, 0L);
            return until > 0L && until > Now();
        }

        /// <summary>Frozen monsters stand still on every game; thawed ones move again.</summary>
        private static void ScanFrozen()
        {
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!c || c.IsPlayer()) continue;
                bool frozen = IsFrozen(c) && !c.IsDead();
                if (frozen) stilled.Add(c);
                else if (stilled.Remove(c) && c.m_animator) c.m_animator.speed = 1f;
            }

            stilled.RemoveWhere(c => !c);
        }

        // A frozen monster doesn't move, think or attack (on the game that runs it).

        [HarmonyPatch(typeof(Character), "GetAttackSpeedFactorMovement")]
        private static class FrozenCreature
        {
            private static void Postfix(Character __instance, ref float __result)
            {
                if (IsFrozen(__instance)) __result = 0f;
            }
        }

        [HarmonyPatch(typeof(Humanoid), "GetAttackSpeedFactorMovement")]
        private static class FrozenHumanoid
        {
            private static void Postfix(Humanoid __instance, ref float __result)
            {
                if (IsFrozen(__instance)) __result = 0f;
            }
        }

        [HarmonyPatch(typeof(BaseAI), nameof(BaseAI.UpdateAI))]
        private static class FrozenMind
        {
            private static bool Prefix(BaseAI __instance, ref bool __result) => Thinks(__instance, ref __result);
        }

        [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
        private static class FrozenMonsterMind
        {
            private static bool Prefix(MonsterAI __instance, ref bool __result) => Thinks(__instance, ref __result);
        }

        private static bool Thinks(BaseAI ai, ref bool result)
        {
            if (!ai || !IsFrozen(ai.m_character)) return true;
            ai.StopMoving();
            result = false;
            return false;
        }

        [HarmonyPatch(typeof(Character), nameof(Character.StartAttack))]
        private static class FrozenArms
        {
            private static bool Prefix(Character __instance, ref bool __result) => Attacks(__instance, ref __result);
        }

        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
        private static class FrozenHumanoidArms
        {
            private static bool Prefix(Humanoid __instance, ref bool __result) => Attacks(__instance, ref __result);
        }

        private static bool Attacks(Character c, ref bool result)
        {
            if (!IsFrozen(c)) return true;
            result = false;
            return false;
        }
    }
}
