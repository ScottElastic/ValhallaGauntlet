using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Bots;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The clothesline: a chain swept into a monster knocks it down.
    ///
    /// The game that simulates a chain's first end watches that chain, so each chain is watched
    /// once. Each end's speed is measured from where it is frame to frame, which works the same
    /// for a character this game simulates and for one it only sees. Where the chain meets a
    /// creature it moves at a mix of its two ends' speeds, weighted by how near each end is: two
    /// fighters running the same way sweep the whole chain, one fighter running sweeps the half
    /// nearest them. When that sweep, plus the creature's own run at the chain, is fast enough
    /// (<c>ClotheslineSpeed</c>), the creature is hit: the game's own forced stagger (any hit with
    /// a stagger multiplier of 100 or more staggers), a push, and a little blunt damage, credited
    /// to whichever end was nearer. A staggered creature takes double damage, so the payoff is
    /// whatever the fighters hit it with next. A chain held still knocks nothing down.
    /// </summary>
    internal partial class GauntletChains
    {
        public const string ClotheslineRpc = "ValhallaGauntlet_Clothesline";

        /// <summary>A chain catches nothing unless its ends are at least this share of its length apart, and at least <see cref="MinSpreadMetres"/>.</summary>
        private const float MinSpread = 0.25f;
        private const float MinSpreadMetres = 1.5f;

        /// <summary>How far past a creature's own radius the chain still catches it.</summary>
        private const float CatchMargin = 0.6f;

        /// <summary>How far below a creature's feet, and above its head, the chain still catches it.</summary>
        private const float BelowMargin = 1f;
        private const float AboveMargin = 0.5f;

        /// <summary>Contact this close to either end is someone running into the creature, not the chain.</summary>
        private const float EndMargin = 0.08f;

        /// <summary>Where it meets a creature, the chain itself must sweep at least this fast (m/s).</summary>
        private const float MinSweep = 1f;

        /// <summary>Seconds before the same creature can be knocked down again; longer for a boss.</summary>
        private const float KnockdownCooldown = 2.5f;
        private const float BossKnockdownCooldown = 8f;

        /// <summary>The hit's push, about a heavy weapon's.</summary>
        private const float PushForce = 40f;

        /// <summary>A stagger multiplier the game treats as "always stagger".</summary>
        private const float ForcedStagger = 100f;

        /// <summary>Faster than this from one frame to the next is a teleport, not a run.</summary>
        private const float TeleportSpeed = 25f;

        /// <summary>How quickly the measured speed follows the movement, in seconds.</summary>
        private const float SpeedSmoothing = 0.12f;

        private static readonly Dictionary<ZDOID, float> knockedUntil = new Dictionary<ZDOID, float>();
        private static readonly List<string> knocked = new List<string>();
        private static float forgetTimer;
        private static float nearMissLogAt;

        /// <summary>Called every frame for each chain whose two ends are alive and near each other.</summary>
        private static void Clothesline(Link link, Character a, Character b)
        {
            Vector3 pa = a.transform.position;
            Vector3 pb = b.transform.position;
            Track(link, pa, pb, Time.deltaTime);
            if (!GauntletConfig.Clothesline.Value || !a.m_nview.IsOwner()) return;

            Vector3 span = pb - pa;
            span.y = 0f;
            float spread = span.magnitude;
            if (spread < Mathf.Max(MinSpreadMetres, length * MinSpread) || spread > length + Slack + 1f) return;
            Vector3 along = span / spread;
            Vector3 across = Vector3.Cross(Vector3.up, along);

            // Neither end moving across the chain: nothing on it moves fast enough to hit.
            float sweepA = Vector3.Dot(link.VelA, across);
            float sweepB = Vector3.Dot(link.VelB, across);
            if (Mathf.Max(Mathf.Abs(sweepA), Mathf.Abs(sweepB)) < MinSweep) return;

            Vector3 from = a.GetCenterPoint();
            Vector3 to = b.GetCenterPoint();
            float sag = Sag(Vector3.Distance(from, to));
            float needed = GauntletConfig.ClotheslineSpeed.Value;
            knocked.Clear();
            foreach (Character c in Character.GetAllCharacters().ToList())
            {
                if (!c || c.IsDead() || c.IsPlayer() || !c.m_nview || !c.m_nview.IsValid()) continue;
                if (GauntletBot.IsBot(c) || GauntletSpawner.GetRunId(c) == 0) continue;

                Vector3 p = c.transform.position;
                Vector3 offset = p - pa;
                offset.y = 0f;
                float t = Vector3.Dot(offset, along) / spread;
                if (t < EndMargin || t > 1f - EndMargin) continue;

                Vector3 sideways = offset - along * (t * spread);
                if (sideways.magnitude > c.GetRadius() + CatchMargin) continue;

                // The chain, where it crosses the creature, at the height it's drawn at.
                Vector3 point = Vector3.Lerp(from, to, t);
                point.y -= sag * 4f * t * (1f - t);
                if (point.y < p.y - BelowMargin || point.y > p.y + c.GetHeight() + AboveMargin) continue;

                // How fast the chain sweeps there, and how fast it and the creature meet.
                float sweep = Mathf.Lerp(sweepA, sweepB, t);
                if (Mathf.Abs(sweep) < MinSweep) continue;
                Vector3 direction = sweep > 0f ? across : -across;
                Vector3 run = c.GetVelocity();
                run.y = 0f;
                float closing = Mathf.Abs(sweep) - Vector3.Dot(run, direction);
                if (closing < needed)
                {
                    NearMiss(c, t, Mathf.Abs(sweep), closing, needed);
                    continue;
                }

                ZDOID id = c.GetZDOID();
                if (knockedUntil.TryGetValue(id, out float until) && Time.time < until) continue;
                knockedUntil[id] = Time.time + (c.IsBoss() ? BossKnockdownCooldown : KnockdownCooldown);

                KnockDown(c, t < 0.5f ? a : b, direction, point);
                knocked.Add(c.GetHoverName());
            }

            if (knocked.Count > 0) Brag(a, b, knocked);
            ForgetOldKnockdowns();
        }

        /// <summary>Each end's speed across the ground, smoothed, from where it was the frame before.</summary>
        private static void Track(Link link, Vector3 a, Vector3 b, float dt)
        {
            if (!link.Tracked || dt <= 0f)
            {
                link.LastA = a;
                link.LastB = b;
                link.VelA = Vector3.zero;
                link.VelB = Vector3.zero;
                link.Tracked = dt > 0f;
                return;
            }

            link.VelA = Follow(link.VelA, (a - link.LastA) / dt, dt);
            link.VelB = Follow(link.VelB, (b - link.LastB) / dt, dt);
            link.LastA = a;
            link.LastB = b;
        }

        private static Vector3 Follow(Vector3 speed, Vector3 measured, float dt)
        {
            measured.y = 0f;
            if (measured.magnitude > TeleportSpeed) return Vector3.zero;
            return Vector3.Lerp(speed, measured, 1f - Mathf.Exp(-dt / SpeedSmoothing));
        }

        /// <summary>
        /// The hit, sent to the game that simulates the creature like any other. A stagger
        /// multiplier of 100 or more makes the game stagger it whatever its stagger bar says.
        /// </summary>
        private static void KnockDown(Character creature, Character by, Vector3 direction, Vector3 point)
        {
            var hit = new HitData
            {
                m_staggerMultiplier = ForcedStagger,
                m_pushForce = PushForce,
                m_dir = direction,
                m_point = point,
                m_blockable = false,
                m_dodgeable = false,
            };
            hit.m_damage.m_blunt = creature.GetMaxHealth() * Mathf.Max(0f, GauntletConfig.ClotheslineDamage.Value);
            hit.SetAttacker(by);
            creature.Damage(hit);
        }

        /// <summary>Tells everyone who knocked down what.</summary>
        private static void Brag(Character a, Character b, List<string> creatures)
        {
            if (ZRoutedRpc.instance == null) return;
            string what = creatures.Count == 1 ? creatures[0] : $"{creatures.Count} monsters";
            string text = $"CLOTHESLINE! {a.GetHoverName()} and {b.GetHoverName()} knocked down {what}!";
            Jotunn.Logger.LogInfo(text);
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, ClotheslineRpc, text);
        }

        /// <summary>Debug builds: what kept a creature the chain touched on its feet, at most once a second.</summary>
        [System.Diagnostics.Conditional("DEBUG")]
        private static void NearMiss(Character c, float t, float sweep, float closing, float needed)
        {
            if (Time.time < nearMissLogAt) return;
            nearMissLogAt = Time.time + 1f;
            Jotunn.Logger.LogInfo($"Clothesline near miss: {Utils.GetPrefabName(c.gameObject)} {t:0.00} along the chain, " +
                                  $"chain sweeping {sweep:0.0} m/s, meeting it at {closing:0.0} m/s of the {needed:0.0} needed.");
        }

        private static void RegisterClotheslineRpc()
        {
            knockedUntil.Clear();
            ZRoutedRpc.instance.Register<string>(ClotheslineRpc, (sender, text) =>
            {
                if (Player.m_localPlayer) GauntletPlayers.ShowLocal(MessageHud.MessageType.TopLeft, GauntletPlayers.Localize(text));
            });
        }

        private static void ForgetOldKnockdowns()
        {
            forgetTimer -= Time.deltaTime;
            if (forgetTimer > 0f) return;
            forgetTimer = 10f;
            foreach (ZDOID id in knockedUntil.Where(k => Time.time >= k.Value).Select(k => k.Key).ToList()) knockedUntil.Remove(id);
        }
    }
}
