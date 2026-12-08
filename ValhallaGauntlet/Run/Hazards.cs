using System;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The arena's own hazards (its traps, and a floor of lava) hurt a fighter as much as they say,
    /// whatever armor the fighter wears. The game takes armor off every hit on a player, and takes
    /// nearly all of a small one: against 40 armor a 6-point stab is 0.2 and a 3-point burn 0.06,
    /// too little even to set them alight. Bots and creatures wear none, so they took it all. So a
    /// hazard's hit on a player is raised by just enough that what armor leaves of it is what the
    /// hazard does. Resistances (a fire resistance mead, say) still count.
    /// </summary>
    internal static class Hazards
    {
        /// <summary>Hurts a character with a hazard's hit, through the game's own damage (blocking, dodging, effects and all).</summary>
        public static void Hurt(Character c, HitData hit)
        {
            if (c is Player player) ThroughArmor(player, hit);
            c.Damage(hit);
        }

        private static void ThroughArmor(Player player, HitData hit)
        {
            float armor = player.GetBodyArmor();
            if (armor <= 0f) return;

            // What resistances leave: each kind of damage scaled by its own factor, so raising
            // them all alike raises this alike.
            HitData resisted = hit.Clone();
            resisted.ApplyResistance(player.GetDamageModifiers(), out _);
            float left = resisted.GetTotalDamage();
            if (left <= 0f) return;

            hit.m_damage.Modify(BeforeArmor(left, armor) / left);
        }

        /// <summary>
        /// The hit that the game's armor brings down to <paramref name="wanted"/>. The game takes
        /// armor straight off a hit of at least twice the armor, and shrinks a smaller one to
        /// hit² / (4 × armor); this undoes that.
        /// </summary>
        internal static float BeforeArmor(float wanted, float armor)
        {
            if (armor <= 0f || wanted <= 0f) return wanted;
            return wanted >= armor ? wanted + armor : 2f * (float)Math.Sqrt(wanted * armor);
        }
    }
}
