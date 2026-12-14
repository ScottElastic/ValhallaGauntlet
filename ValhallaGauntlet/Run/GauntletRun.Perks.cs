using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The host's part in the rarer perks: Wolf Pack's wolves, monsters turned by Loki's Trick,
    /// Corpse Blast's explosions and Battle Cry. The host knows everyone's perks, sees every kill
    /// (<see cref="RecordHit"/>) and runs the waves, so these are decided here; what they look like
    /// goes to every game (<see cref="PerkFx"/>).
    /// </summary>
    internal partial class GauntletRun
    {
        /// <summary>An arena ally and its run. Wolf Pack summons expire per wave; bought companions persist.</summary>
        private static readonly int AllyKey = "ValhallaGauntlet.Ally".GetStableHashCode();

        private const string WolfPrefab = "Wolf";

        /// <summary>Where wolves come out: around the spot in front of the gate the fighters are sent to.</summary>
        private const float WolfScatter = 2.5f;

        private readonly List<ZDOID> allies = new List<ZDOID>();

        /// <summary>Monsters Loki's Trick has turned, and when they turn back.</summary>
        private readonly Dictionary<ZDOID, float> charmed = new Dictionary<ZDOID, float>();

        private bool warnedNoWolf;

        /// <summary>The run an arena ally fights for; 0 for anything else.</summary>
        public static int AllyOf(Character c)
        {
            ZNetView view = c ? c.m_nview : null;
            return view && view.IsValid() ? view.GetZDO().GetInt(AllyKey) : 0;
        }

        private static long PeerTarget(long peer) => peer == 0L && ZRoutedRpc.instance != null ? ZRoutedRpc.instance.m_id : peer;

        // ---- Wolf Pack

        /// <summary>A wolf for each step of Wolf Pack, by each fighter who has it, as the wave starts.</summary>
        private void SpawnWolves()
        {
            if (!PerksOn || site == null || !ZNetScene.instance) return;
            List<Fighter> owners = fighters.Where(f => !f.IsBot && f.Perks.Steps(Perk.WolfPack) > 0).ToList();
            if (owners.Count == 0) return;

            GameObject prefab = ZNetScene.instance.GetPrefab(WolfPrefab);
            if (!prefab)
            {
                if (!warnedNoWolf) Jotunn.Logger.LogWarning($"No '{WolfPrefab}' in this game: Wolf Pack has no wolves.");
                warnedNoWolf = true;
                return;
            }

            int tier = PerkTier();
            foreach (Fighter f in owners)
            {
                int n = f.Perks.Steps(Perk.WolfPack);
                GameObject leader = !f.Character.IsNone() ? ZNetScene.instance.FindInstance(f.Character) : null;
                for (int i = 0; i < n; i++)
                {
                    Vector2 offset = Random.insideUnitCircle * WolfScatter;
                    Vector3 at = site.ToWorld(site.Layout.GateFront + new Vector3(offset.x, 0.5f, offset.y));
                    GameObject go = Object.Instantiate(prefab, at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                    Character wolf = go.GetComponent<Character>();
                    ZNetView view = go.GetComponent<ZNetView>();
                    if (!wolf || !view || !view.IsValid())
                    {
                        GauntletSpawner.Despawn(go);
                        continue;
                    }

                    ZDO zdo = view.GetZDO();
                    zdo.Set(AllyKey, runId);
                    GauntletSpawner.SuppressLoot(wolf);
                    zdo.Set(ZDOVars.s_tamedName, n == 1 ? $"{f.Name}'s wolf" : $"{f.Name}'s wolf {i + 1}");
                    wolf.SetLevel(WolfLevel(tier));
                    float health = WolfHealth(tier);
                    wolf.SetMaxHealth(health);
                    wolf.SetHealth(health);
                    wolf.SetTamed(true);
                    if (wolf.GetBaseAI() is MonsterAI ai)
                    {
                        ai.SetDespawnInDay(false);
                        if (leader) ai.SetFollowTarget(leader);
                    }

                    allies.Add(zdo.m_uid);
                }

                GauntletPlayers.Message(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, MessageHud.MessageType.TopLeft,
                    n == 1 ? "Your wolf joins the fight!" : $"Your {n} wolves join the fight!");
            }
        }

        /// <summary>Stars for the wolves: none in the Meadows, two by the Plains.</summary>
        private static int WolfLevel(int tier) => 1 + Mathf.Clamp(tier / 2, 0, 2);

        /// <summary>A wolf's health, growing with the biome so it lasts a while against what's there.</summary>
        private static float WolfHealth(int tier) => 120f + 130f * Mathf.Max(0, tier);

        /// <summary>The wave is over (or the run): the wolves go, and turned monsters stop being turned.</summary>
        private void ClearAllies()
        {
            if (ZDOMan.instance != null)
            {
                foreach (ZDOID id in allies) GauntletSpawner.Destroy(ZDOMan.instance.GetZDO(id));
                foreach (ZDOID id in charmed.Keys.ToList()) SetTamed(ZDOMan.instance.GetZDO(id), false);
            }

            allies.Clear();
            charmed.Clear();
            charmCooldown.Clear();
            polymorphCooldown.Clear();
            polymorphed.Clear();
            replacedMonsters.Clear();
        }

        // ---- Loki's Trick

        /// <summary>A fighter's hit turned a monster: it fights for them for a while. Not a boss, and only one of the wave's.</summary>
        private readonly PerkCooldown<SpawnOrder> charmCooldown = new PerkCooldown<SpawnOrder>();
        private readonly PerkCooldown<SpawnOrder> polymorphCooldown = new PerkCooldown<SpawnOrder>();

        // The roster can still contain dead enemies until the next maintenance tick.
        // Summons don't delay a clear and an already charmed enemy isn't an opponent.
        private bool HasWaveOpponent(ZDOID except)
        {
            foreach (Mob other in mobs)
            {
                if (other.Id == except || other.Joined || charmed.ContainsKey(other.Id)) continue;
                ZDO z = ZDOMan.instance.GetZDO(other.Id);
                if (z == null || !z.HasOwner() || !site.Contains(z.GetPosition())) continue;
                if (z.GetBool(ZDOVars.s_dead) || z.GetBool(ZDOVars.s_tamed) || z.GetFloat(ZDOVars.s_health, 1f) <= 0) continue;
                ZNetView view = ZNetScene.instance.FindInstance(z);
                if (view && view.TryGetComponent(out Character c) && (c.IsDead() || c.GetHealth() <= 0 || c.IsTamed())) continue;
                return true;
            }
            return false;
        }

        private void OnControlHit(Fighter f, ZDOID id, float remainingHealth, float maxHealth)
        {
            if (!PerksOn || f.IsBot || !f.InFight || !IsActive ||
                (Phase != RunPhase.Spawning && Phase != RunPhase.Fighting)) return;
            Mob mob = mobs.FirstOrDefault(m => m.Id == id);
            if (mob == null || mob.Joined || mob.Order.Boss || charmed.ContainsKey(id) || polymorphed.ContainsKey(id)) return;
            ZDO zdo = ZDOMan.instance?.GetZDO(id);
            if (zdo == null || zdo.GetBool(ZDOVars.s_tamed)) return;

            int morph = f.Perks.Steps(Perk.Polymorph);
            if (morph > 0 && polymorphCooldown.Ready(mob.Order, Time.time) &&
                rng.NextDouble() < morph * GauntletPerks.PolymorphChance && TryPolymorph(mob, zdo, remainingHealth, maxHealth))
            {
                polymorphCooldown.TryStart(mob.Order, Time.time, GauntletPerks.ControlCooldown);
                return;
            }

            int loki = f.Perks.Steps(Perk.LokisTrick);
            if (loki <= 0 || !charmCooldown.Ready(mob.Order, Time.time) || !HasWaveOpponent(id) ||
                rng.NextDouble() >= loki * GauntletPerks.LokiChance) return;
            charmCooldown.TryStart(mob.Order, Time.time, GauntletPerks.ControlCooldown);
            charmed[id] = Time.time + GauntletPerks.LokiSeconds;
            SetTamed(zdo, true);
            GauntletArt.Signal(id, GauntletArt.Cue.Charm, zdo.GetPosition());
            PerkFx.Broadcast(PerkFxKind.Charm, zdo.GetPosition() + Vector3.up);
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(zdo.GetPrefab()) : null;
            Character c = prefab ? prefab.GetComponent<Character>() : null;
            string name = c ? Arena.ArenaProps.Localize(c.m_name) : "monster";
            GauntletPlayers.Message(new GauntletPlayer { PeerId = f.PeerId, Name = f.Name }, MessageHud.MessageType.TopLeft,
                $"Loki's Trick! The {name} fights for you for {GauntletPerks.LokiSeconds:0} seconds.");
        }

        /// <summary>Turns a creature (or back), on whichever game runs it.</summary>
        private static void SetTamed(ZDO zdo, bool tamed)
        {
            if (zdo == null || ZRoutedRpc.instance == null || zdo.GetOwner() == 0L) return;
            ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, "RPC_SetTamed", tamed);
        }

        /// <summary>Every maintenance tick: turned monsters whose time is up turn back, and dead wolves are forgotten.</summary>
        private void MaintainPerks()
        {
            if (ZDOMan.instance == null) return;
            if (charmed.Count > 0)
            {
                bool release = queue.Count == 0 && !HasWaveOpponent(ZDOID.None);
                foreach (KeyValuePair<ZDOID, float> entry in charmed.ToList())
                {
                    if (!release && Time.time < entry.Value) continue;
                    charmed.Remove(entry.Key);
                    ZDO zdo = ZDOMan.instance.GetZDO(entry.Key);
                    if (zdo == null) continue;
                    SetTamed(zdo, false);
                    PerkFx.Broadcast(PerkFxKind.Charm, zdo.GetPosition() + Vector3.up);
                }
            }

            MaintainPolymorphs();
            allies.RemoveAll(id => ZDOMan.instance.GetZDO(id) == null);
        }

        // ---- Kills: Corpse Blast and Battle Cry

        /// <summary>A player's kill, as the host hears of it: the blast and the cry, if they have them.</summary>
        private void OnPerkKill(Fighter f, ZDOID victim, Vector3 at, float maxHealth)
        {
            if (!PerksOn || f.IsBot) return;
            int blast = f.Perks.Steps(Perk.CorpseBlast);
            if (blast > 0 && maxHealth > 0f) Blast(f, victim, at, maxHealth * blast * GauntletPerks.CorpseBlastShare);
            int cry = f.Perks.Steps(Perk.BattleCry);
            if (cry > 0) Cry(f, at, cry);
        }

        /// <summary>
        /// Corpse Blast: the monster goes off, half fire and half blunt, on the wave's monsters
        /// nearby. Kills count for the fighter and can cascade into another Corpse Blast.
        /// </summary>
        private void Blast(Fighter f, ZDOID victim, Vector3 at, float damage)
        {
            PerkFx.Broadcast(PerkFxKind.Blast, at);
            if (ZRoutedRpc.instance == null || f.Self.IsNone()) return;
            float reach = GauntletPerks.CorpseBlastRadius * GauntletPerks.CorpseBlastRadius;
            foreach (Mob mob in mobs)
            {
                if (mob.Id == victim || charmed.ContainsKey(mob.Id)) continue;
                ZDO zdo = ZDOMan.instance.GetZDO(mob.Id);
                if (zdo == null || zdo.GetOwner() == 0L) continue;
                Vector3 p = zdo.GetPosition();
                if ((p - at).sqrMagnitude > reach) continue;

                Vector3 dir = p - at;
                dir.y = 0f;
                var hit = new HitData();
                hit.m_damage.m_fire = damage * 0.5f;
                hit.m_damage.m_blunt = damage * 0.5f;
                hit.m_point = p + Vector3.up;
                hit.m_dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                hit.m_pushForce = 40f;
                PerkHit.Mark(hit);
                hit.m_attacker = f.Self;
                ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), zdo.m_uid, "RPC_Damage", hit);
            }
        }

        /// <summary>Battle Cry: every player in the run near the kill hears it.</summary>
        private void Cry(Fighter f, Vector3 at, int steps)
        {
            if (ZRoutedRpc.instance == null) return;
            float reach = GauntletPerks.BattleCryRange * GauntletPerks.BattleCryRange;
            foreach (Fighter g in fighters)
            {
                if (g.IsBot || g.Character.IsNone() || (g.Position - at).sqrMagnitude > reach) continue;
                ZRoutedRpc.instance.InvokeRoutedRPC(PeerTarget(g.PeerId), PerkEffects.BattleCryRpc, steps, f.Name);
            }
        }
    }
}
