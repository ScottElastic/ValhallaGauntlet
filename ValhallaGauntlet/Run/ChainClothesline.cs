using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Bots;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The clothesline: two chained fighters who run at a monster together, with the chain spread
    /// between them, knock it down.
    ///
    /// The game that simulates a chain's first end watches that chain, so each chain is watched
    /// once. Each end's speed is measured from where it is frame to frame, which works the same
    /// for a character this game simulates and for one it only sees. When both ends move across
    /// the chain's line the same way, fast enough (<c>ClotheslineSpeed</c>), every arena creature
    /// the chain passes through is hit: the game's own forced stagger (any hit with a stagger
    /// multiplier of 100 or more staggers), a push, and a little blunt damage, credited to
    /// whichever end was nearer. A staggered creature takes double damage, so the payoff is
    /// whatever the fighters hit it with next.
    /// </summary>
    internal partial class GauntletChains
    {
        public const string ClotheslineRpc = "ValhallaGauntlet_Clothesline";

        /// <summary>A chain catches nothing unless its ends are at least this share of its length apart.</summary>
        private const float MinSpread = 0.4f;

        /// <summary>How far past a creature's own radius the chain still catches it.</summary>
        private const float CatchMargin = 0.35f;

        /// <summary>Contact this close to either end is someone running into the creature, not the chain.</summary>
        private const float EndMargin = 0.08f;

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
            if (spread < Mathf.Max(2f, length * MinSpread) || spread > length + Slack + 1f) return;
            Vector3 along = span / spread;

            // Both ends must cross the chain's line the same way, fast enough.
            Vector3 across = Vector3.Cross(Vector3.up, along);
            float speedA = Vector3.Dot(link.VelA, across);
            float speedB = Vector3.Dot(link.VelB, across);
            if (speedA < 0f)
            {
                across = -across;
                speedA = -speedA;
                speedB = -speedB;
            }

            if (Mathf.Min(speedA, speedB) < GauntletConfig.ClotheslineSpeed.Value) return;

            Vector3 from = a.GetCenterPoint();
            Vector3 to = b.GetCenterPoint();
            float sag = Sag(Vector3.Distance(from, to));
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
                if (point.y < p.y - 0.6f || point.y > p.y + c.GetHeight() + 0.3f) continue;

                ZDOID id = c.GetZDOID();
                if (knockedUntil.TryGetValue(id, out float until) && Time.time < until) continue;
                knockedUntil[id] = Time.time + (c.IsBoss() ? BossKnockdownCooldown : KnockdownCooldown);

                KnockDown(c, t < 0.5f ? a : b, across, point);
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
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, ClotheslineRpc, text);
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
