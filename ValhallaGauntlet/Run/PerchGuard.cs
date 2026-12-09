using UnityEngine;
using ValhallaGauntlet.Arena;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// No camping up high during a wave. The columns have points on top, but a player who still
    /// finds a footing above <see cref="MaxHeight"/> (a column, the top of a wall, a pen) is
    /// pricked and pushed back towards the middle every second they stand there, through their
    /// armor. The low walls (2 m) are fine to stand on, and so is the armory, upper floor and all.
    /// Every game minds its own player; the host's HUD says when a wave is on.
    /// </summary>
    internal class PerchGuard : MonoBehaviour
    {
        /// <summary>Feet this high above the arena's floor count as perched.</summary>
        public const float MaxHeight = 3.5f;

        /// <summary>Seconds up there before the first prick, and between pricks.</summary>
        private const float Grace = 1f;

        private const float Interval = 1f;

        /// <summary>A prick takes this share of the player's health, and at least <see cref="MinDamage"/>.</summary>
        private const float HealthShare = 0.1f;

        private const float MinDamage = 5f;
        private const float Push = 40f;
        private const float MessageEvery = 4f;

        private float perchedSince = -1f;
        private float nextPrick;
        private float nextMessage;
        private float nextCheck;

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.2f;

            Player player = Player.m_localPlayer;
            ArenaSite site = Perched(player);
            if (site == null)
            {
                perchedSince = -1f;
                return;
            }

            if (perchedSince < 0f)
            {
                perchedSince = Time.time;
                nextPrick = Time.time + Grace;
            }

            if (Time.time >= nextMessage)
            {
                nextMessage = Time.time + MessageEvery;
                player.Message(MessageHud.MessageType.Center, "No perching during a wave! Get down and fight.");
            }

            if (Time.time < nextPrick) return;
            nextPrick = Time.time + Interval;
            Prick(player, site);
        }

        /// <summary>The arena the player is perched up high in, during a wave, or null.</summary>
        private static ArenaSite Perched(Player player)
        {
            if (!player || player.IsDead() || player.IsTeleporting() || player.IsAttached() || !player.IsOnGround()) return null;

            HudState hud = Ui.GauntletHud.Current;
            if (hud == null || (hud.Phase != RunPhase.Spawning && hud.Phase != RunPhase.Fighting) || hud.Paused) return null;

            Vector3 feet = player.transform.position;
            ArenaSite site = KnownArenas.SiteAt(feet, 3f);
            if (site == null || site.InArmory(feet)) return null;
            return feet.y - site.Center.y > MaxHeight ? site : null;
        }

        /// <summary>A stab through the armor, and a shove towards the middle of the arena.</summary>
        private static void Prick(Player player, ArenaSite site)
        {
            Vector3 feet = player.transform.position;
            Vector3 toMiddle = site.Center - feet;
            toMiddle.y = 0f;
            toMiddle = toMiddle.sqrMagnitude > 0.01f ? toMiddle.normalized : -player.transform.forward;

            var hit = new HitData
            {
                m_hitType = HitData.HitType.Turret,
                m_point = feet + Vector3.up * 0.2f,
                m_dir = (toMiddle + Vector3.up * 0.3f).normalized,
                m_pushForce = Push,
                m_blockable = false,
                m_dodgeable = false,
            };
            hit.m_damage.m_pierce = Mathf.Max(MinDamage, player.GetMaxHealth() * HealthShare);
            Hazards.Hurt(player, hit);
        }
    }
}
