using System.Collections.Generic;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// On every game: the traps the host says the arena has (<see cref="GauntletTraps"/>), drawn
    /// (<see cref="TrapModels"/>) and moving on the clock every game shares, so everyone sees a
    /// log in the same place and a vent flare at the same moment. Once armed, and after a few
    /// seconds' grace, they hurt the characters this game simulates (its own player, and the
    /// bots and creatures it owns), monsters and fighters alike:
    ///
    /// - A spike strip stabs whatever stands on it, once a second; jumping over it is safe.
    /// - A fire vent smoulders, then flares: whatever is in the flames burns, twice a second.
    /// - A sweeping log knocks down whatever it hits that isn't above it, once a pass; jump it,
    ///   or roll through it.
    /// - A lava pool burns whatever stands in it, twice a second; over it in the air is safe.
    ///
    /// Bosses take half and aren't knocked about; the Golden Fuling is never hurt. Armor doesn't
    /// soften a trap (see <see cref="Hazards"/>).
    /// </summary>
    internal class TrapEffects : MonoBehaviour
    {
        /// <summary>How often the traps look for what's in them.</summary>
        private const float ScanSeconds = 0.1f;

        /// <summary>Feet this far below a trap's floor or above it still count as on the floor.</summary>
        private const float Below = 0.6f;
        private const float SpikeReach = 0.4f;
        private const float LavaReach = 0.4f;

        /// <summary>A sweeping log's knock-down: how hard it pushes, and how sure the stagger is.</summary>
        private const float SweeperPush = 40f;
        private const float SweeperStagger = 100f;

        /// <summary>The most of a character's width that counts when a trap reaches for it.</summary>
        private const float MaxWidth = 0.6f;

        private static readonly List<LiveTrap> live = new List<LiveTrap>();
        internal static IReadOnlyList<LiveTrap> ActiveTraps => live;

        /// <summary>When each character may next be hurt by each trap.</summary>
        private static readonly Dictionary<(int Character, int Trap), float> nextHit = new Dictionary<(int, int), float>();

        private static int plan;
        private static bool armed;
        private static double armedAt;
        private static float heardAt = float.NegativeInfinity;
        private static float scanAt;

        /// <summary>A new world session: no traps.</summary>
        public static void Reset()
        {
            Clear();
            heardAt = float.NegativeInfinity;
        }

        /// <summary>What the host says the traps are.</summary>
        public static void Receive(int newPlan, bool isArmed, double isArmedAt, List<LiveTrap> traps)
        {
            heardAt = Time.time;
            armed = isArmed;
            armedAt = isArmedAt;
            if (newPlan != plan || traps.Count != live.Count)
            {
                Clear();
                plan = newPlan;
                foreach (LiveTrap trap in traps)
                {
                    TrapModels.Build(trap);
                    live.Add(trap);
                }

                if (live.Count > 0) Jotunn.Logger.LogInfo($"Traps in the arena: {Describe()}.");
                return;
            }

            // The same traps: only how hard they hit may have changed (the wave's biome is known when it starts).
            for (int i = 0; i < live.Count; i++) live[i].Damage = traps[i].Damage;
        }

        private static void Clear()
        {
            foreach (LiveTrap trap in live) TrapModels.Destroy(trap);
            live.Clear();
            nextHit.Clear();
            plan = 0;
            armed = false;
        }

        private static string Describe()
        {
            var placed = new List<PlacedTrap>();
            foreach (LiveTrap trap in live) placed.Add(new PlacedTrap(trap.Kind, trap.Slot));
            return TrapPlan.Describe(placed);
        }

        private void Update()
        {
            if (live.Count == 0) return;
            if (Time.time - heardAt > GauntletTraps.StaleSeconds)
            {
                // The host has gone quiet (it left, or the run is over and we missed it).
                Clear();
                return;
            }

            double since = armed ? GauntletTraps.Now - armedAt : -1.0;
            foreach (LiveTrap trap in live)
            {
                // The optional portal occupies the centre during the break. Keep the
                // rolled trap and restore its model and collider when the portal closes.
                if (trap.Slot == TrapPlan.Centre && trap.Model)
                {
                    bool visible = armed || !TrialRoom.PortalVisible;
                    if (trap.Model.activeSelf != visible) trap.Model.SetActive(visible);
                    if (!visible) continue;
                }
                TrapModels.Animate(trap, since);
            }

            if (!armed || since < TrapPlan.GraceSeconds || Time.time < scanAt) return;
            scanAt = Time.time + ScanSeconds;
            Hurt(since);
        }

        // ---- Hurting

        /// <summary>A character this game simulates, alive and not out of reach: one the traps act on.</summary>
        private static bool Subject(Character c)
        {
            if (!c) return false;
            ZNetView view = c.m_nview;
            if (!view || !view.IsValid() || !view.IsOwner()) return false;
            if (c.IsDead() || c.IsAttached() || c.IsDebugFlying() || c.IsTeleporting()) return false;
            return !GoldenFuling.Is(c);
        }

        private static void Hurt(double since)
        {
            float now = Time.time;
            foreach (Character c in new List<Character>(Character.GetAllCharacters()))
            {
                if (!Subject(c)) continue;
                Vector3 feet = c.transform.position;
                float width = Mathf.Min(c.GetRadius(), MaxWidth);
                for (int i = 0; i < live.Count; i++)
                {
                    LiveTrap trap = live[i];
                    if (trap.Damage <= 0f || !Touches(trap, c, feet, width, since, out Vector3 push)) continue;

                    var key = (c.GetInstanceID(), i);
                    if (nextHit.TryGetValue(key, out float at) && now < at) continue;
                    nextHit[key] = now + Cooldown(trap.Kind);
                    Hit(trap, c, feet, push);
                }
            }
        }

        private static float Cooldown(TrapKind kind) => kind switch
        {
            TrapKind.Spikes => TrapPlan.SpikeTick,
            TrapKind.FireVent => TrapPlan.VentTick,
            TrapKind.Lava => TrapPlan.LavaTick,
            _ => TrapPlan.SweeperCooldown,
        };

        /// <summary>Whether a trap has a character, and which way it knocks it.</summary>
        private static bool Touches(LiveTrap trap, Character c, Vector3 feet, float width, double since, out Vector3 push)
        {
            push = Vector3.zero;
            Vector3 offset = feet - trap.Position;
            float up = offset.y;
            if (up < -Below) return false;

            switch (trap.Kind)
            {
                case TrapKind.Spikes:
                {
                    if (c.IsFlying() || up > SpikeReach) return false;
                    Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, trap.Yaw, 0f)) * offset;
                    return Mathf.Abs(local.x) <= TrapPlan.StripLength / 2f + width &&
                           Mathf.Abs(local.z) <= TrapPlan.StripDepth / 2f + width;
                }

                case TrapKind.FireVent:
                {
                    if (up > TrapPlan.FlameHeight || TrapPlan.Vent(trap.Slot, since) != VentState.Flame) return false;
                    offset.y = 0f;
                    return offset.magnitude <= TrapPlan.VentRadius + width / 2f;
                }

                case TrapKind.Lava:
                {
                    if (c.IsFlying() || up > LavaReach) return false;
                    offset.y = 0f;
                    return offset.magnitude <= TrapPlan.LavaRadius + width / 2f;
                }

                default:
                {
                    if (up > TrapPlan.BeamTop) return false;
                    offset.y = 0f;
                    Vector3 along = Quaternion.Euler(0f, trap.Yaw + TrapPlan.SweeperAngle(trap.Slot, since), 0f) * Vector3.forward;
                    Vector3 across = Vector3.Cross(Vector3.up, along);
                    float a = Vector3.Dot(offset, along);
                    if (Mathf.Abs(a) > trap.Size + width) return false;
                    if (Mathf.Abs(Vector3.Dot(offset, across)) > TrapPlan.BeamThickness / 2f + width) return false;

                    // The way the log is moving where it meets them, and a little out from the post.
                    push = across * (TrapPlan.SweeperDirection(trap.Slot) * Mathf.Sign(a));
                    if (offset.sqrMagnitude > 0.01f) push += offset.normalized * 0.3f;
                    push.Normalize();
                    return true;
                }
            }
        }

        private static void Hit(LiveTrap trap, Character c, Vector3 feet, Vector3 push)
        {
            bool boss = c.IsBoss();
            float damage = trap.Damage * (boss ? 0.5f : 1f);
            var hit = new HitData
            {
                m_hitType = HitData.HitType.Turret,
                m_point = feet + Vector3.up * (trap.Kind == TrapKind.Spikes || trap.Kind == TrapKind.Lava ? 0.2f : 0.8f),
                m_dir = push != Vector3.zero ? push : Vector3.up,
                m_blockable = false,
                m_dodgeable = trap.Kind == TrapKind.Sweeper,
            };

            switch (trap.Kind)
            {
                case TrapKind.Spikes:
                    hit.m_damage.m_pierce = damage;
                    break;
                case TrapKind.FireVent:
                case TrapKind.Lava:
                    hit.m_damage.m_fire = damage;
                    break;
                default:
                    hit.m_damage.m_blunt = damage;
                    if (!boss)
                    {
                        hit.m_pushForce = SweeperPush;
                        hit.m_staggerMultiplier = SweeperStagger;
                    }
                    break;
            }

            Hazards.Hurt(c, hit);
#if DEBUG
            if (trap.Hits++ < 3) Jotunn.Logger.LogInfo($"Trap {TrapPlan.Name(trap.Kind)} {trap.Slot}: hit {c.m_name} for {damage:0.#}.");
#endif
        }
    }
}
