using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The host's part in ultimates (<see cref="GauntletUltimates"/>): from <c>FirstWave</c> on,
    /// every player without one is offered all of their path's; they choose one in the perk panel between
    /// waves, and use it once a wave in the fight. A player's game asks for it
    /// (<see cref="UltimateEffects"/>); the host checks it's allowed, marks it used and makes it
    /// happen: on the player's own game for what happens to them, on the game that runs each
    /// monster for what happens to the monsters.
    /// </summary>
    internal partial class GauntletRun
    {
        /// <summary>A player picks an ultimate from their offer: its id and the slot.</summary>
        public const string UltimatePickRpc = "ValhallaGauntlet_UltimatePick";

        /// <summary>A player unleashes their ultimate: the wave they pressed it in.</summary>
        public const string UltimateUseRpc = "ValhallaGauntlet_UltimateUse";

        private static bool UltimatesOn => GauntletConfig.Ultimates.Value;

        private UltimatePower CurrentPower => UltimateEffects.PowerAt(Wave);

        /// <summary>The first wave ultimates can be used in; they're offered in the break before it.</summary>
        private static int FirstUltimateWave => Mathf.Max(1, GauntletConfig.FirstUltimateWave.Value);

        public static void RegisterUltimateRpc()
        {
            ZRoutedRpc.instance.Register<int, int>(UltimatePickRpc, (sender, offer, slot) =>
            {
                if (RunHost.IsMe && Instance) Instance.OnUltimatePick(sender, offer, slot);
            });
            ZRoutedRpc.instance.Register<int>(UltimateUseRpc, (sender, wave) =>
            {
                if (RunHost.IsMe && Instance) Instance.OnUltimateUse(sender, wave);
            });
        }

        private Fighter PlayerFighter(long sender)
        {
            if (ZRoutedRpc.instance == null) return null;
            long peer = sender == ZRoutedRpc.instance.m_id ? 0L : sender;
            return fighters.FirstOrDefault(x => !x.IsBot && x.PeerId == peer);
        }

        private static GauntletPlayer Who(Fighter f) => new GauntletPlayer { PeerId = f.PeerId, Name = f.Name };

        // ---- Choosing one

        /// <summary>
        /// From the first ultimate wave on, every player who has none (and nothing on offer) gets
        /// all of their path's to choose from. True if anyone got an offer.
        /// </summary>
        private bool OfferUltimates()
        {
            bool any = false;
            foreach (Fighter f in fighters) any |= OfferUltimate(f);
            return any;
        }

        /// <summary>
        /// One player's offer, once ultimates are unlocked: their path's ultimates, if they have a
        /// path and no ultimate or offer yet. A player who chooses their path later gets theirs then.
        /// </summary>
        private bool OfferUltimate(Fighter f)
        {
            if (!UltimatesOn || Wave < FirstUltimateWave || f.IsBot || f.Ultimates.Has || f.Ultimates.OfferId != 0) return false;
            bool team = fighters.Count(g => !g.IsBot) >= 2;
            f.Ultimates.OfferPath(f.Path, team, PerkTier(), NextPerkOffer);
            return f.Ultimates.OfferId != 0;
        }

        private void AnnounceUltimates() =>
            Announce("ULTIMATES unlocked! Open the perk panel to choose yours from your path's: one big move, once a wave, for the rest of the run.");

        /// <summary>A player chose an ultimate from the panel, between waves. A pick from an offer that's gone is turned down.</summary>
        public void OnUltimatePick(long sender, int offerId, int slot)
        {
            if (!IsActive) return;
            Fighter f = PlayerFighter(sender);
            if (f == null) return;
            if (Phase != RunPhase.Intermission)
            {
                GauntletPlayers.Message(Who(f), MessageHud.MessageType.Center, "Ultimates are chosen between waves.");
                return;
            }

            if (f.Ultimates.Take(offerId, slot, out Ultimate ultimate))
            {
                GauntletPlayers.Message(Who(f), MessageHud.MessageType.Center,
                    $"Your ultimate: {GauntletUltimates.Name(ultimate)}! Once a wave, in the fight: {GauntletUltimates.Effect(ultimate, CurrentPower)}.");
                Jotunn.Logger.LogInfo($"{f.Name} chose the ultimate {GauntletUltimates.Name(ultimate)}.");
            }

            SendHud();
        }

        /// <summary><c>arena ult give &lt;name&gt;</c>: the host takes an ultimate outright, ready to use at once, to try it.</summary>
        public string GiveUltimate(string name)
        {
            if (RunHost.CommandRefusal("give ultimates") is string no) return no;
            if (!IsActive) return "Start a run first (arena start).";
            if (string.IsNullOrWhiteSpace(name) || !GauntletUltimates.TryParse(name, out Ultimate ultimate))
                return $"Give which ultimate? One of: {string.Join(", ", GauntletUltimates.All.Select(GauntletUltimates.Name).ToArray())}.";
            Fighter f = fighters.FirstOrDefault(x => !x.IsBot && x.PeerId == 0L);
            if (f == null) return "You're not fighting in this run.";

            f.Ultimates.Give(ultimate);
            Jotunn.Logger.LogInfo($"{f.Name} gave themselves the ultimate {GauntletUltimates.Name(ultimate)}.");
            SendHud();
            return $"{GauntletUltimates.Name(ultimate)}: {GauntletUltimates.Effect(ultimate, CurrentPower)}. Ready now: press [{UltimateEffects.KeyName}] in the fight.";
        }

        /// <summary>Each player's ultimate, for <c>arena status</c>.</summary>
        private string UltimateSummary() =>
            string.Join("; ", fighters.Where(f => !f.IsBot && (f.Ultimates.Has || f.Ultimates.OfferId != 0))
                .Select(f => $"{f.Name}: " + (f.Ultimates.Has
                    ? GauntletUltimates.NameOf(f.Ultimates.Chosen) + (f.Ultimates.UsedIn(Wave) ? " (used)" : "")
                    : "choosing"))
                .ToArray());

        /// <summary>This player's ultimate, for their copy of the HUD.</summary>
        private static void FillUltimate(HudState hud, Fighter f, int wave)
        {
            if (f == null)
            {
                hud.Ultimate = GauntletUltimates.None;
                hud.UltimateOfferId = 0;
                hud.UltimateOffer = new int[0];
                hud.UltimateUsed = false;
                return;
            }

            hud.Ultimate = f.Ultimates.Chosen;
            hud.UltimateOfferId = f.Ultimates.OfferId;
            hud.UltimateOffer = f.Ultimates.Offer.Select(u => (int)u).ToArray();
            hud.UltimateUsed = f.Ultimates.UsedIn(wave);
        }

        // ---- Using it

        /// <summary>A player pressed their ultimate key in the fight: once a wave, alive and in the arena.</summary>
        public void OnUltimateUse(long sender, int wave)
        {
            if (!IsActive) return;
            Fighter f = PlayerFighter(sender);
            if (f == null || wave != Wave) return;

            GauntletPlayer who = Who(f);
            if (!f.Ultimates.Has)
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center, "You have no ultimate yet.");
                return;
            }

            var ultimate = (Ultimate)f.Ultimates.Chosen;
            string name = GauntletUltimates.Name(ultimate);
            if (Phase != RunPhase.Spawning && Phase != RunPhase.Fighting)
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center, $"{name} is for the fight.");
                return;
            }

            if (f.Ultimates.UsedIn(Wave))
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center, $"{name} is spent: it's back next wave.");
                return;
            }

            if (!f.WasAlive || !f.InFight)
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center, $"Get into the fight to use {name}.");
                return;
            }

            if (!Unleash(f, ultimate, out string refused))
            {
                GauntletPlayers.Message(who, MessageHud.MessageType.Center, refused);
                return;
            }

            f.Ultimates.UsedWave = Wave;
            Jotunn.Logger.LogInfo($"{f.Name} unleashed {name} on wave {Wave}.");
            SendHud();
        }

        /// <summary>Makes it happen. False, with <paramref name="refused"/> saying why, if it would do nothing (it isn't spent then).</summary>
        private bool Unleash(Fighter f, Ultimate ultimate, out string refused)
        {
            refused = null;
            UltimatePower power = CurrentPower;
            switch (ultimate)
            {
                case Ultimate.Berserker:
                    PerkFx.Broadcast(PerkFxKind.Rage, f.Position);
                    Tell(f, UltimateCall.Berserker, f.Name, power.BerserkerSeconds);
                    AnnounceUltimate(f, "BERSERKER! Nothing tires them.");
                    return true;

                case Ultimate.BerserkShout:
                    int flung = Shout(f, power.FlingMarkSeconds);
                    if (flung == 0)
                    {
                        refused = "No monsters to shout at yet. Save it for when they come.";
                        return false;
                    }

                    PerkFx.Broadcast(PerkFxKind.Shout, f.Position, new Vector3(site.Layout.Apothem * 2f, 0f, 0f));
                    AnnounceUltimate(f, flung == 1 ? "BERSERK SHOUT! A monster goes flying." : $"BERSERK SHOUT! {flung} monsters go flying.");
                    return true;

                case Ultimate.Fimbulwinter:
                    int frozen = Freeze(power);
                    if (frozen == 0)
                    {
                        refused = "No monsters to freeze yet. Save it for when they come.";
                        return false;
                    }

                    PerkFx.Broadcast(PerkFxKind.Freeze, f.Position, new Vector3(site.Layout.Apothem * 2f, power.FreezeSeconds, 0f));
                    AnnounceUltimate(f, frozen == 1 ? "FIMBULWINTER! A monster freezes solid." : $"FIMBULWINTER! {frozen} monsters freeze solid.");
                    return true;

                case Ultimate.Skjaldborg:
                    List<Fighter> shielded = ShieldWall(f, power.ShieldSeconds);
                    PerkFx.Broadcast(PerkFxKind.Shield, f.Position, new Vector3(GauntletUltimates.ShieldRange * 2f, 0f, 0f));
                    string others = shielded.Count > 1
                        ? " with " + string.Join(" and ", shielded.Where(g => g != f).Select(g => g.Name).ToArray())
                        : "";
                    AnnounceUltimate(f, $"SKJALDBORG! Shields up{others}.");
                    return true;

                case Ultimate.HelsBargain:
                    return HelsBargain(f, out refused);

                case Ultimate.ThorsWrath:
                    int struck = CallLightning(f, power);
                    if (struck == 0)
                    {
                        refused = "No monsters for Thor to strike yet. Save it for when they come.";
                        return false;
                    }

                    PerkFx.Broadcast(PerkFxKind.Storm, site.Center);
                    AnnounceUltimate(f, struck == 1 ? "THOR'S WRATH! Lightning falls on a monster." : $"THOR'S WRATH! Lightning falls on {struck} monsters.");
                    return true;

                case Ultimate.Ginnungagap:
                    int pulled = PullIntoVoid(f, power.FlingMarkSeconds, out Vector3 heap);
                    if (pulled == 0)
                    {
                        refused = "No monsters for the void to swallow yet. Save it for when they come.";
                        return false;
                    }

                    PerkFx.Broadcast(PerkFxKind.Void, heap);
                    AnnounceUltimate(f, pulled == 1 ? "GINNUNGAGAP! The void pulls a monster in." : $"GINNUNGAGAP! The void pulls {pulled} monsters into a heap.");
                    return true;

                case Ultimate.Gleipnir:
                    string bound = Bind(power.BindSeconds);
                    if (bound == null)
                    {
                        refused = "No monster to bind yet. Save it for when they come.";
                        return false;
                    }

                    AnnounceUltimate(f, $"GLEIPNIR! The {bound} is bound in chains.");
                    return true;

                case Ultimate.HuginnsMark:
                    List<string> marked = Mark(f.Position, power.MarkCount);
                    if (marked.Count == 0)
                    {
                        refused = "No monsters for the ravens to mark yet. Save it for when they come.";
                        return false;
                    }

                    PerkFx.Broadcast(PerkFxKind.Ravens, f.Position);
                    AnnounceUltimate(f, $"HUGINN'S MARK! Odin's ravens mark {Words(marked)}.");
                    return true;

                case Ultimate.Gjallarhorn:
                    List<Fighter> heard = fighters.Where(g => !g.IsBot && g.WasAlive && (g == f || g.InFight)).ToList();
                    foreach (Fighter g in heard)
                    {
                        Tell(g, UltimateCall.Horn, f.Name, power.HornSeconds);
                        PerkFx.Broadcast(PerkFxKind.Rage, g.Position);
                    }

                    PerkFx.Broadcast(PerkFxKind.Horn, f.Position);
                    GauntletSounds.Broadcast(GauntletSound.WarHorn, f.Position);
                    AnnounceUltimate(f, "GJALLARHORN! Every fighter goes berserk.");
                    return true;

                case Ultimate.Einherjar:
                    int risen = SummonEinherjar(f, power);
                    if (risen == 0)
                    {
                        refused = "Nobody answered the call: this game has no draugr to send.";
                        return false;
                    }

                    PerkFx.Broadcast(PerkFxKind.Gate, f.Position);
                    AnnounceUltimate(f, $"CALL OF THE EINHERJAR! {risen} draugr warriors rise from Valhalla.");
                    return true;

                case Ultimate.TrollHeim:
                    PerkFx.Broadcast(PerkFxKind.Troll, f.Position);
                    Tell(f, UltimateCall.Troll, f.Name, power.TrollSeconds);
                    AnnounceUltimate(f, "TROLLHEIM! A troll stomps into the fight.");
                    return true;

                case Ultimate.ManaHoarder:
                    PerkFx.Broadcast(PerkFxKind.Mana, f.Position);
                    Tell(f, UltimateCall.Mana, f.Name, power.ManaSeconds);
                    AnnounceUltimate(f, "MANA HOARDER! Their eitr never runs dry.");
                    return true;

                case Ultimate.Valkyrie:
                    PerkFx.Broadcast(PerkFxKind.Wings, f.Position);
                    Tell(f, UltimateCall.Valkyrie, f.Name, power.ValkyrieSeconds);
                    AnnounceUltimate(f, "VALKYRIE! They take to the air.");
                    return true;

                case Ultimate.SurtrsRing:
                    LightRing(f, power.SurtrRadius);
                    AnnounceUltimate(f, "SURTR'S RING! Fire rises all around them.");
                    return true;

                case Ultimate.RuneOfUnbinding:
                    if (!Unbind(power.UnbindSeconds, out refused)) return false;
                    AnnounceUltimate(f, $"RUNE OF UNBINDING! The curses lift and the traps fall still for {power.UnbindSeconds:0} seconds.");
                    return true;

                case Ultimate.LokisDice:
                    if (rolling)
                    {
                        refused = "The dice don't roll themselves.";
                        return false;
                    }

                    return RollDice(f, out refused);
            }

            refused = "That ultimate doesn't do anything yet.";
            return false;
        }

        /// <summary>"the Troll", "the Troll and the Draugr", "the Troll, the Draugr and the Skeleton".</summary>
        private static string Words(List<string> names)
        {
            List<string> the = names.Select(n => "the " + n).ToList();
            if (the.Count <= 1) return the.FirstOrDefault() ?? "";
            return string.Join(", ", the.Take(the.Count - 1).ToArray()) + " and " + the.Last();
        }

        /// <summary>Everyone near the arena hears it: "Testies: FIMBULWINTER! 6 monsters freeze solid."</summary>
        private void AnnounceUltimate(Fighter f, string what)
        {
            string message = rolling ? $"{f.Name}: LOKI'S DICE roll... {what}" : $"{f.Name}: {what}";
            GauntletPlayers.ShowLocal(MessageHud.MessageType.TopLeft, message);
            foreach (long peer in Audience()) GauntletPlayers.MessagePeer(peer, MessageHud.MessageType.TopLeft, message);
            Jotunn.Logger.LogInfo(message);
        }

        /// <summary>Tells one player's game what an ultimate does to them, and whose it was.</summary>
        private static void Tell(Fighter f, UltimateCall call, string from, float seconds = 0f)
        {
            if (f.IsBot || ZRoutedRpc.instance == null) return;
            ZRoutedRpc.instance.InvokeRoutedRPC(PeerTarget(f.PeerId), UltimateEffects.CallRpc, (int)call, from ?? "", seconds);
        }

        /// <summary>A monster's most health: from the creature itself if this game has it, or its network object, or its kind.</summary>
        private static float MaxHealth(ZDO zdo)
        {
            ZNetView view = ZNetScene.instance ? ZNetScene.instance.FindInstance(zdo) : null;
            Character c = view ? view.GetComponent<Character>() : null;
            if (c) return c.GetMaxHealth();
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null;
            Character kind = prefab ? prefab.GetComponent<Character>() : null;
            return zdo.GetFloat(ZDOVars.s_maxHealth, kind ? kind.m_health : 100f);
        }

        /// <summary>A monster's health now, the same way.</summary>
        private static float Health(ZDO zdo)
        {
            ZNetView view = ZNetScene.instance ? ZNetScene.instance.FindInstance(zdo) : null;
            Character c = view ? view.GetComponent<Character>() : null;
            return c ? c.GetHealth() : zdo.GetFloat(ZDOVars.s_health, MaxHealth(zdo));
        }

        /// <summary>What a monster is called, in the player's language: "Troll".</summary>
        private static string MobName(ZDO zdo)
        {
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null;
            Character c = prefab ? prefab.GetComponent<Character>() : null;
            return c ? Arena.ArenaProps.Localize(c.m_name) : "monster";
        }

        /// <summary>The wave's monsters, alive and not turned to the fighters' side, with their network objects.</summary>
        private IEnumerable<(Mob Mob, ZDO Zdo)> LiveMobs()
        {
            if (ZDOMan.instance == null) yield break;
            foreach (Mob mob in mobs)
            {
                if (charmed.ContainsKey(mob.Id)) continue;
                ZDO zdo = ZDOMan.instance.GetZDO(mob.Id);
                if (zdo == null || zdo.GetOwner() == 0L || zdo.GetBool(ZDOVars.s_dead)) continue;
                yield return (mob, zdo);
            }
        }

        /// <summary>Berserk Shout: every monster is flung away from the fighter, to land just short of the wall behind it.</summary>
        private int Shout(Fighter f, float markSeconds)
        {
            int n = 0;
            Vector3 from = f.Position;
            foreach ((Mob mob, ZDO zdo) in LiveMobs())
            {
                Vector3 at = zdo.GetPosition();
                Vector3 away = at - from;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = at - site.Center;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
                Vector3 land = site.WallPoint(at, away.normalized, GauntletUltimates.ShoutWallGap);
                ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, UltimateEffects.FlingRpc, land);
                ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, UltimateEffects.MarkRpc, markSeconds);
                n++;
            }

            return n;
        }

        /// <summary>Fimbulwinter: every monster freezes, on the game that runs it.</summary>
        private int Freeze(UltimatePower power)
        {
            int n = 0;
            foreach ((Mob mob, ZDO zdo) in LiveMobs())
            {
                bool boss = mob.Order != null && mob.Order.Boss;
                float seconds = boss ? power.BossFreezeSeconds : power.FreezeSeconds;
                ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, UltimateEffects.FreezeRpc, seconds);
                PerkFx.Broadcast(PerkFxKind.Frozen, zdo.GetPosition() + Vector3.up);
                n++;
            }

            return n;
        }

        /// <summary>Skjaldborg: the fighter and every other player near them, alive in the run. Bots aren't shielded.</summary>
        private List<Fighter> ShieldWall(Fighter f, float seconds)
        {
            float reach = GauntletUltimates.ShieldRange * GauntletUltimates.ShieldRange;
            List<Fighter> shielded = fighters
                .Where(g => !g.IsBot && g.WasAlive && (g == f || (g.Position - f.Position).sqrMagnitude <= reach))
                .ToList();
            foreach (Fighter g in shielded) Tell(g, UltimateCall.Shield, f.Name, seconds);
            return shielded;
        }

        // ---- Hel's Bargain

        /// <summary>
        /// The player who fell first this wave, and is still watching from the gallery, is let go:
        /// their game respawns them, and <see cref="Revive"/> puts them back where they fell. It
        /// costs the one who struck the bargain a share of their health. With nobody to bring back, it
        /// isn't spent.
        /// </summary>
        private bool HelsBargain(Fighter f, out string refused)
        {
            refused = null;
            Fighter fallen = fighters
                .Where(g => !g.IsBot && g != f && !g.WasAlive && !g.Reviving && g.GalleryWave == Wave &&
                            players.Any(p => p.PeerId == g.PeerId))
                .OrderBy(g => g.FellTime)
                .FirstOrDefault();
            if (fallen == null)
            {
                refused = "Hel has nobody to give back: no one has fallen this wave.";
                return false;
            }

            fallen.GalleryWave = 0; // out of the gallery: their game lets them respawn
            fallen.Reviving = true;
            Tell(f, UltimateCall.HelsPrice, fallen.Name);
            GauntletPlayers.Message(Who(fallen), MessageHud.MessageType.Center, $"{f.Name} strikes a bargain with Hel for you. Get up!");
            PerkFx.Broadcast(PerkFxKind.Hel, f.Position, fallen.FellAt);
            AnnounceUltimate(f, $"HEL'S BARGAIN! {fallen.Name} walks back from the dead.");
            return true;
        }

        /// <summary>
        /// A player Hel's Bargain let go has respawned: back to where they fell (their tombstone
        /// is there), not the armory. False if the wave is over by now.
        /// </summary>
        private bool Revive(Fighter f, bool waveOn)
        {
            f.Reviving = false;
            if (!waveOn || site == null) return false;
            Vector3 spot = site.Contains(f.FellAt) && !site.InArmory(f.FellAt)
                ? f.FellAt
                : site.ToWorld(site.Layout.GateFront);
            Vector3 toCenter = site.Center - spot;
            toCenter.y = 0f;
            Quaternion facing = toCenter.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toCenter) : site.Rotation(Vector3.back);
            Teleport(f, spot + Vector3.up * 0.3f, facing); // only the spot counts as arriving: the game may turn the first try down
            float grace = CurrentPower.HelGraceSeconds;
            Tell(f, UltimateCall.HelsGift, "", grace);
            GauntletPlayers.Message(Who(f), MessageHud.MessageType.Center,
                $"Back from Hel! Your tombstone is right here: grab your gear. Nothing can hurt you for {grace:0} seconds.");
            Jotunn.Logger.LogInfo($"{f.Name} came back from Hel's Bargain and was sent to {spot}.");
            return true;
        }

        // ---- Thor's Wrath

        /// <summary>A lightning strike still to come: when, on what, and whose it is (the kill counts for them).</summary>
        private struct Strike
        {
            public float At;
            public ZDOID Target;
            public ZDOID Attacker;
            public float Share;
        }

        private readonly List<Strike> strikes = new List<Strike>();

        /// <summary>Thor's Wrath: strikes for every monster, a second apart, each monster starting a moment after the last.</summary>
        private int CallLightning(Fighter f, UltimatePower power)
        {
            int n = 0;
            foreach ((Mob mob, ZDO _) in LiveMobs())
            {
                bool boss = mob.Order != null && mob.Order.Boss;
                float start = Time.time + (float)rng.NextDouble() * 0.4f;
                for (int i = 0; i < GauntletUltimates.ThorStrikes; i++)
                {
                    strikes.Add(new Strike { At = start + i * GauntletUltimates.ThorStrikeGap, Target = mob.Id, Attacker = f.Self,
                        Share = boss ? power.ThorBossShare : power.ThorShare });
                }

                n++;
            }

            return n;
        }

        /// <summary>One strike: lightning, a share of the monster's most health, through the game's own damage on the game that runs it.</summary>
        private void StrikeNow(Strike s)
        {
            if (ZDOMan.instance == null || ZRoutedRpc.instance == null || charmed.ContainsKey(s.Target)) return;
            ZDO zdo = ZDOMan.instance.GetZDO(s.Target);
            if (zdo == null || zdo.GetOwner() == 0L || zdo.GetBool(ZDOVars.s_dead)) return;

            Vector3 at = zdo.GetPosition();
            var hit = new HitData();
            hit.m_damage.m_lightning = MaxHealth(zdo) * s.Share;
            hit.m_point = at + Vector3.up;
            hit.m_dir = Vector3.down;
            hit.m_hitType = HitData.HitType.PlayerHit;
            // The game turns down a hit from an attacker that's gone (a fighter who fell since).
            hit.m_attacker = ZDOMan.instance.GetZDO(s.Attacker) != null ? s.Attacker : ZDOID.None;
            ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, "RPC_Damage", hit);
            PerkFx.Broadcast(PerkFxKind.Thunder, at);
        }

        // ---- Ginnungagap

        /// <summary>
        /// Ginnungagap: every monster is flung to a heap a few metres in front of the fighter (short
        /// of the wall), a little apart so they don't stack. Bosses are dragged closer.
        /// </summary>
        private int PullIntoVoid(Fighter f, float markSeconds, out Vector3 heap)
        {
            Vector3 forward = Vector3.zero;
            ZDO me = f.Character.IsNone() || ZDOMan.instance == null ? null : ZDOMan.instance.GetZDO(f.Character);
            if (me != null) forward = me.GetRotation() * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = site.Center - f.Position;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 far = site.WallPoint(f.Position, forward, 3f);
            heap = Utils.DistanceXZ(far, f.Position) > GauntletUltimates.VoidReach ? f.Position + forward * GauntletUltimates.VoidReach : far;

            int n = 0;
            foreach ((Mob _, ZDO zdo) in LiveMobs())
            {
                Vector2 scatter = Random.insideUnitCircle * GauntletUltimates.VoidScatter;
                Vector3 land = heap + new Vector3(scatter.x, 0f, scatter.y);
                ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, UltimateEffects.FlingRpc, land);
                ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, UltimateEffects.MarkRpc, markSeconds);
                n++;
            }

            return n;
        }

        // ---- Gleipnir

        /// <summary>Gleipnir: the monster with the most health (a boss, if there is one) is bound: frozen, in chains. Its name, or null for none.</summary>
        private string Bind(float seconds)
        {
            ZDO biggest = null;
            float most = 0f;
            foreach ((Mob _, ZDO zdo) in LiveMobs())
            {
                float health = MaxHealth(zdo);
                if (health <= most) continue;
                most = health;
                biggest = zdo;
            }

            if (biggest == null) return null;
            ZRoutedRpc.instance.InvokeRoutedRPC(biggest.GetOwner(), biggest.m_uid, UltimateEffects.FreezeRpc, seconds);
            PerkFx.Broadcast(PerkFxKind.Bind, biggest.GetPosition(), new Vector3(seconds, 0f, 0f));
            return MobName(biggest);
        }

        // ---- Huginn's Mark

        /// <summary>Huginn's Mark: the monsters with the most health left are marked, on the game that runs each. Their names.</summary>
        private List<string> Mark(Vector3 origin, int count)
        {
            var names = new List<string>();
            List<ZDO> toughest = LiveMobs().Select(m => m.Zdo).OrderByDescending(Health).Take(count).ToList();
            foreach (ZDO zdo in toughest)
            {
                ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, UltimateEffects.MarkRpc, GauntletUltimates.MarkSeconds);
                GauntletArt.Signal(zdo.m_uid, GauntletArt.Cue.Raven, origin);
                PerkFx.Broadcast(PerkFxKind.Marked, zdo.GetPosition() + Vector3.up * 2f);
                names.Add(MobName(zdo));
            }

            return names;
        }

        // ---- Call of the Einherjar

        private const string EinherjarPrefab = "Draugr";

        /// <summary>The einherjar out now, and when each goes back to Valhalla.</summary>
        private readonly Dictionary<ZDOID, float> einherjar = new Dictionary<ZDOID, float>();

        /// <summary>
        /// Call of the Einherjar: draugr with their own rank bonuses rise around
        /// the fighter and follow them. They go after a while, or with the wave.
        /// </summary>
        private int SummonEinherjar(Fighter f, UltimatePower power)
        {
            if (!ZNetScene.instance) return 0;
            GameObject prefab = ZNetScene.instance.GetPrefab(EinherjarPrefab);
            if (!prefab)
            {
                Jotunn.Logger.LogWarning($"No '{EinherjarPrefab}' in this game: Call of the Einherjar has nobody to send.");
                return 0;
            }

            GameObject leader = !f.Character.IsNone() ? ZNetScene.instance.FindInstance(f.Character) : null;
            int n = 0;
            for (int i = 0; i < GauntletUltimates.EinherjarCount; i++)
            {
                float yaw = i * 360f / GauntletUltimates.EinherjarCount + Random.Range(-20f, 20f);
                Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
                Vector3 at = f.Position + facing * Vector3.forward * 2.5f + Vector3.up * 0.5f;
                if (!site.Contains(at) || site.InArmory(at)) at = f.Position + Vector3.up * 0.5f;

                GameObject go = Object.Instantiate(prefab, at, facing);
                Character warrior = go.GetComponent<Character>();
                ZNetView view = go.GetComponent<ZNetView>();
                if (!warrior || !view || !view.IsValid())
                {
                    GauntletSpawner.Despawn(go);
                    continue;
                }

                ZDO zdo = view.GetZDO();
                zdo.Set(AllyKey, runId);
                GauntletArt.Stamp(zdo, GauntletArt.WarriorKey, GauntletUltimates.EinherjarSeconds);
                zdo.Set(GauntletArt.GateKey, f.Position);
                zdo.Set(ZDOVars.s_tamedName, $"{f.Name}'s einherjar");
                zdo.Set(UltimateEffects.EinherjarDamageKey, power.EinherjarDamage);
                warrior.SetLevel(power.EinherjarLevel);
                GauntletSpawner.SetMostHealth(warrior, power.EinherjarHealth);
                warrior.SetTamed(true);
                if (warrior.GetBaseAI() is MonsterAI ai)
                {
                    ai.SetDespawnInDay(false);
                    if (leader) ai.SetFollowTarget(leader);
                }

                allies.Add(zdo.m_uid);
                einherjar[zdo.m_uid] = Time.time + GauntletUltimates.EinherjarSeconds;
                PerkFx.Broadcast(PerkFxKind.Einherjar, at);
                n++;
            }

            return n;
        }

        // ---- Every frame of a wave, and the end of one

        /// <summary>Lightning that's due falls, and einherjar whose time is up go back to Valhalla.</summary>
        private void UpdateUltimates()
        {
            for (int i = strikes.Count - 1; i >= 0; i--)
            {
                if (Time.time < strikes[i].At) continue;
                Strike s = strikes[i];
                strikes.RemoveAt(i);
                StrikeNow(s);
            }

            UpdateRings();
            UpdateUnbinding();
            UpdateHexes();

            if (einherjar.Count == 0 || ZDOMan.instance == null) return;
            foreach (KeyValuePair<ZDOID, float> e in einherjar.Where(e => Time.time >= e.Value).ToList())
            {
                einherjar.Remove(e.Key);
                allies.Remove(e.Key);
                ZDO zdo = ZDOMan.instance.GetZDO(e.Key);
                if (zdo == null) continue;
                PerkFx.Broadcast(PerkFxKind.Einherjar, zdo.GetPosition());
                GauntletSpawner.Destroy(zdo);
            }
        }

        /// <summary>Rings of fire burn once a second, and go out when their time is up or their fighter falls.</summary>
        private void UpdateRings()
        {
            if (ZDOMan.instance == null || ZRoutedRpc.instance == null) return;
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                FireRing ring = rings[i];
                if (Time.time >= ring.Until || !ring.Caster.WasAlive)
                {
                    rings.RemoveAt(i);
                    continue;
                }

                if (Time.time < ring.NextBurn) continue;
                ring.NextBurn += RingTick;
                Burn(ring);
            }
        }

        /// <summary>The rune fades: the curses and traps come back as they were (the traps keep their rhythm).</summary>
        private void UpdateUnbinding()
        {
            if (unboundUntil <= 0f || Time.time < unboundUntil) return;
            unboundUntil = 0f;
            SendCurses();
            if (traps.Count > 0) SendTraps();
            if (activeCurses.Count > 0 || (traps.Count > 0 && trapsArmed)) Announce("The Rune of Unbinding fades: the curses and traps are back!");
        }

        /// <summary>Loki's curses wear off, and the hexed keep hearing theirs until they do.</summary>
        private void UpdateHexes()
        {
            if (hexes.Count == 0) return;
            List<Fighter> done = hexes.Where(h => Time.time >= h.Value.Until || !fighters.Contains(h.Key)).Select(h => h.Key).ToList();
            foreach (Fighter f in done)
            {
                hexes.Remove(f);
                GauntletPlayers.Message(Who(f), MessageHud.MessageType.TopLeft, "Loki's curse wears off.");
            }

            if (done.Count > 0 || Time.time >= hexResendAt)
            {
                hexResendAt = Time.time + HexResendSeconds;
                SendCurses();
            }
        }

        /// <summary>Well inside how long a game keeps curses it hasn't heard of again (<see cref="GauntletCurses.StaleSeconds"/>).</summary>
        private const float HexResendSeconds = 3f;

        /// <summary>
        /// The wave is over (or the run): nobody is on their way back from Hel, no lightning is
        /// still to fall, and the einherjar went with the wave's allies (<see cref="ClearAllies"/>).
        /// </summary>
        private void ClearUltimates()
        {
            foreach (Fighter f in fighters) f.Reviving = false;
            strikes.Clear();
            einherjar.Clear();
            rings.Clear();
            hexes.Clear();
            unboundUntil = 0f;
        }

        // ---- Surtr's Ring

        /// <summary>A ring of fire round a fighter: until when, and when it next burns.</summary>
        private sealed class FireRing
        {
            public Fighter Caster;
            public float Until;
            public float NextBurn;
            public float Radius;
        }

        private readonly List<FireRing> rings = new List<FireRing>();

        private const float RingTick = 1f;

        private void LightRing(Fighter f, float radius)
        {
            rings.Add(new FireRing { Caster = f, Radius = radius, Until = Time.time + GauntletUltimates.SurtrSeconds, NextBurn = Time.time });
            PerkFx.Broadcast(PerkFxKind.Surtr, WhereNow(f), new Vector3(radius * 2f, RingTick + 0.1f, 1f));
        }

        /// <summary>Where a fighter is right now, from their network object, or where the host last saw them.</summary>
        private static Vector3 WhereNow(Fighter f)
        {
            ZDO zdo = f.Self.IsNone() || ZDOMan.instance == null ? null : ZDOMan.instance.GetZDO(f.Self);
            return zdo != null ? zdo.GetPosition() : f.Position;
        }

        /// <summary>Once a second: every monster inside the ring takes fire, in the fighter's name, which sets it burning.</summary>
        private void Burn(FireRing ring)
        {
            Vector3 at = WhereNow(ring.Caster);
            PerkFx.Broadcast(PerkFxKind.Surtr, at, new Vector3(ring.Radius * 2f, RingTick + 0.1f, 0f));
            foreach ((Mob mob, ZDO zdo) in LiveMobs())
            {
                Vector3 p = zdo.GetPosition();
                if (Utils.DistanceXZ(p, at) > ring.Radius) continue;
                bool boss = mob.Order != null && mob.Order.Boss;
                var hit = new HitData();
                hit.m_damage.m_fire = MaxHealth(zdo) * (boss ? GauntletUltimates.SurtrBossShare : GauntletUltimates.SurtrShare);
                hit.m_point = p + Vector3.up;
                Vector3 dir = p - at;
                dir.y = 0f;
                hit.m_dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                hit.m_hitType = HitData.HitType.PlayerHit;
                hit.m_attacker = ZDOMan.instance.GetZDO(ring.Caster.Self) != null ? ring.Caster.Self : ZDOID.None;
                ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, "RPC_Damage", hit);
            }
        }

        // ---- Rune of Unbinding

        /// <summary>Until when this wave's curses and traps are lifted.</summary>
        private float unboundUntil;

        private bool Unbound => unboundUntil > 0f && Time.time < unboundUntil;

        /// <summary>The curses every game should have on now: none while the rune holds.</summary>
        private List<Curse> CursesOn() => Unbound ? new List<Curse>() : activeCurses;

        /// <summary>The traps bite only while armed and not unbound.</summary>
        private bool TrapsBite => trapsArmed && !Unbound;

        private bool Unbind(float seconds, out string refused)
        {
            refused = null;
            bool cursed = activeCurses.Count > 0 || hexes.Count > 0;
            bool trapped = traps.Count > 0 && trapsArmed;
            if (!cursed && !trapped)
            {
                refused = "This wave has no curse or trap to lift. Save it for one that does.";
                return false;
            }

            unboundUntil = Time.time + seconds;
            hexes.Clear();
            SendCurses();
            if (traps.Count > 0) SendTraps();
            if (site != null) PerkFx.Broadcast(PerkFxKind.Rune, site.Center, new Vector3(site.Layout.Apothem * 2f, 0f, 0f));
            return true;
        }

        // ---- Loki's Dice

        /// <summary>The curses Loki can put on one fighter alone: ones that act on the player's own game.</summary>
        private static readonly Curse[] HexCurses =
        {
            Curse.Blizzard, Curse.Hiccups, Curse.Drunk, Curse.Butterfingers, Curse.IceRink, Curse.MoonGravity, Curse.Blackout, Curse.Mirror,
        };

        /// <summary>Fighters Loki cursed alone, with what and until when.</summary>
        private readonly Dictionary<Fighter, (Curse Curse, float Until)> hexes = new Dictionary<Fighter, (Curse Curse, float Until)>();

        private float hexResendAt;

        /// <summary>While the dice roll, the ultimate they land on is announced as theirs.</summary>
        private bool rolling;

        /// <summary>
        /// Loki's Dice: one roll in ten turns on the fighter (a curse on them alone). Otherwise
        /// every other ultimate that fits the run, in a random order, until one does something.
        /// </summary>
        private bool RollDice(Fighter f, out string refused)
        {
            refused = null;
            if (rng.Next(CurrentPower.DiceBackfire) == 0 && Hex(f)) return true;

            bool team = fighters.Count(g => !g.IsBot) >= 2;
            int tier = PerkTier();
            List<Ultimate> faces = GauntletUltimates.All
                .Where(u => u != Ultimate.LokisDice && GauntletUltimates.Fits(u, team, tier, f.Path))
                .OrderBy(_ => rng.Next())
                .ToList();

            rolling = true;
            try
            {
                foreach (Ultimate face in faces)
                {
                    if (!Unleash(f, face, out _)) continue;
                    PerkFx.Broadcast(PerkFxKind.Die, f.Position, new Vector3((int)face, 0, 0));
                    Jotunn.Logger.LogInfo($"Loki's Dice rolled {GauntletUltimates.Name(face)} for {f.Name}.");
                    return true;
                }
            }
            finally
            {
                rolling = false;
            }

            refused = "The dice found nothing to do yet. Save them for when the monsters come.";
            return false;
        }

        /// <summary>The dice turn on the fighter: a curse on their game alone, for a while. False if there's none left to give.</summary>
        private bool Hex(Fighter f)
        {
            if (f.IsBot) return false;
            List<Curse> free = HexCurses.Where(c => !activeCurses.Contains(c)).ToList();
            if (free.Count == 0) return false;
            Curse curse = free[rng.Next(free.Count)];
            hexes[f] = (curse, Time.time + GauntletUltimates.HexSeconds);
            SendCurses();
            PerkFx.Broadcast(PerkFxKind.Hex, f.Position);
            string name = GauntletCurses.Name(curse);
            AnnounceUltimate(f, $"LOKI'S DICE turn on them! {name} on {f.Name} alone for {GauntletUltimates.HexSeconds:0} seconds.");
            GauntletPlayers.Message(Who(f), MessageHud.MessageType.Center,
                $"Loki laughs! {name} is on you, and only you, for {GauntletUltimates.HexSeconds:0} seconds.");
            return true;
        }

        /// <summary>
        /// After the curses go to everyone: each hexed fighter's game gets them again with Loki's on
        /// top. The fighter's own game hears it last, so theirs is the one it keeps.
        /// </summary>
        private void SendHexes(List<Curse> on)
        {
            if (site == null) return;
            foreach (KeyValuePair<Fighter, (Curse Curse, float Until)> hex in hexes)
            {
                if (hex.Key.IsBot) continue;
                var theirs = new List<Curse>(on);
                if (!theirs.Contains(hex.Value.Curse)) theirs.Add(hex.Value.Curse);
                GauntletCurses.Send(theirs, bait, site.Center, PeerTarget(hex.Key.PeerId));
            }
        }
    }
}
