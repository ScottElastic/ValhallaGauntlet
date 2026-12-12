using System.Collections.Generic;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    internal static class CurseTraits
    {
        internal static MonsterTrait From(IEnumerable<Curse> curses)
        {
            MonsterTrait result = MonsterTrait.None;
            foreach (Curse curse in curses)
                result |= curse switch
                {
                    Curse.FastHorde => MonsterTrait.Fast,
                    Curse.ArmoredHorde => MonsterTrait.Armored,
                    Curse.ExplosiveHorde => MonsterTrait.Explosive,
                    Curse.VampiricHorde => MonsterTrait.Vampiric,
                    Curse.VomitingHorde => MonsterTrait.Vomiting,
                    _ => MonsterTrait.None,
                };
            return result;
        }
    }
}
