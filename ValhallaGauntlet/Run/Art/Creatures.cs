using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    internal sealed partial class GauntletArt
    {
        private void Creature(Actor a, Character c, Vector3 feet, Vector3 mid, Vector3 eyes, Vector3 x,
            Vector3 z, float r, float h, float phase)
        {
            bool Has(MonsterTrait t) => (a.Traits & t) != 0;
            notes.TryGetValue(a.Id, out Note note);
            Vector3 crown = feet + U * (h + .46f);
            float gap = Mathf.Clamp(r * .37f, .06f, .46f);
            if (a.Twin != 0)
            {
                bool sun = a.Twin == 1;
                Color metal = sun ? Gold : Ice;
                Eyes(eyes, x, z, gap, metal);
                Vector3 side = Vector3.Cross((eye - crown).normalized, U).normalized;
                if (sun)
                {
                    Hoop(crown, side * .49f, U * .49f, .22f, Gold);
                    for (int i = 0; i < 8; i++)
                    {
                        float t = i * Tau / 8 + now * .45f;
                        Vector3 d = side * Cos(t) + U * Sin(t);
                        Tube(crown + d * .49f, crown + d * .77f, .093f, 0, Gold);
                    }
                }
                else
                {
                    for (int i = 0; i < 14; i++)
                    {
                        Vector3 Arc(int k, float inset)
                        {
                            float angle = k * Mathf.PI / 14;
                            return crown + U * (Cos(angle) * .67f) - side * (Sin(angle) * inset);
                        }
                        Quad(Arc(i, .62f), Arc(i + 1, .62f), Arc(i + 1, .22f), Arc(i, .22f), Ice);
                    }
                }
                for (int j = -1; j <= 1; j += 2)
                    Rune(mid + x * r * j * 1.1f, z * r * .44f, U * h * .19f, sun ? 9 : 12, metal);
            }

            if (a.Ice > now) Glacier(feet, r, h, a.Ice - now);
            if (a.Chain > now)
            {
                var hud = Ui.GauntletHud.Current;
                Vector3 anchor = feet;
                if (hud != null && Mathf.Abs(hud.Center.y - feet.y) < 45) anchor.y = hud.Center.y;
                Chains(anchor, mid, r, a.Chain - now);
            }
            if (a.Hat > 0)
            {
                float shake = a.Hat < 1.4f ? Sin(now * 37) * .065f : 0;
                if (a.Hat < 1.4f) a.Shake(shake * 160);
                Vector3 p = eyes + U * .091f + x * shake;
                Tube(p - U * .019f, p, .21f, .225f, Violet, 10);
                Tube(p, p + U * .017f, .225f, 0, Violet, 10);
                Tube(p, p + U * .24f, .14f, .047f, Shade(Violet, .78f));
                Tube(p + U * .235f, p + U * .28f - x * .11f, .05f, 0, Violet);
                Tube(p + U * .035f, p + U * .072f, .136f, .122f, Gold);
                Gem(p + z * .135f + U * .053f, .035f, Ice);
                return;
            }
            if (a.Warrior > 0)
            {
                float emerge = Mathf.Clamp01((GauntletUltimates.EinherjarSeconds - a.Warrior) / 1.15f);
                if (emerge < 1)
                {
                    Vector3 p = Vector3.Lerp(a.Gate, feet, emerge) + U * (.13f * Mathf.Abs(Sin(emerge * 10)));
                    Spirit(p, x, z, Fade(Gold, 1 - emerge), emerge * 13);
                }
                Rune(crown - U * .2f, x * .12f, U * .22f, 10, Gold);
                for (int i = 0; i < 7; i++)
                {
                    float t = Mathf.Repeat(phase + i * .71f, 1);
                    Gem(feet + Rad(i * 5 + t) * r + U * h * t, .048f, Fade(Gold, 1 - t));
                }
            }
            if (note != null && note.Raven > now)
            {
                float t = GauntletUltimates.MarkSeconds - (note.Raven - now);
                Vector3 orbit = Rad(t * 2.7f + a.Id.ID % 13);
                Vector3 p = Vector3.Lerp(note.From + U * 1.64f, crown + orbit * (r + .63f), Mathf.Clamp01(t / .76f));
                p += U * (Mathf.Max(0, 1 - t / .76f) * t * 8 + Sin(t * 5) * .13f);
                Raven(p, orbit, t < .76f ? (crown - note.From).normalized : Vector3.Cross(orbit, U), t);
            }
            if (UltimateEffects.IsMarked(c))
                Rune(crown, Vector3.Cross((eye - crown).normalized, U).normalized * .13f, U * .22f, 8, Gold);
            if (a.Friendly && GauntletSpawner.GetRunId(c) != 0)
            {
                float left = note == null ? 10 : note.Charm - now;
                Color green = Fade(Jade, left < 2 ? .6f + Sin(now * 25) * .4f : .88f);
                Eyes(eyes, x, z, gap, green);
                float k = Mathf.Clamp(r, .38f, 1.14f);
                Vector3 helm = eyes + (U * .45f - z * .44f) * k;
                Tube(helm - U * .3f * k, helm + U * .28f * k, k * .69f, k * .3f, green, 8);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = helm + x * s * k * .54f;
                    Vector3 bend = p + (x * s * .53f + U * .44f) * k;
                    Tube(p, bend, k * .18f, k * .1f, green);
                    Tube(bend, bend + (U * .68f - x * s * .26f) * k, k * .11f, 0, green);
                }
            }

            if (Has(MonsterTrait.Vampiric)) Eyes(eyes, x, z, gap, Blood);
            if (Has(MonsterTrait.Vomiting) && !c.IsTamed())
            {
                float age = note == null ? 100 : now - note.Tar;
                float swell = age < 10 && !UltimateEffects.IsFrozen(c) ? Mathf.Clamp01(age) : 0;
                Vector3 mouth = eyes - U * gap * 1.15f + z * gap;
                Gem(mouth, gap * (.7f + 1.72f * swell), Shade(Ash, .33f));
                Gem(mouth + z * gap * (.67f + swell * 1.68f), gap * .36f, Violet);
                for (int i = 0; i < 3; i++)
                {
                    float t = Mathf.Repeat(phase * 1.6f + i * .31f, 1);
                    Gem(mouth + x * (i - 1) * gap - U * t * t * .63f, gap * (1 - t) * .61f, Shade(Ash, .28f));
                }
            }

            for (int i = 0; i < 5 && a.Traits != 0; i++)
            {
                float ang = Tau * i / 5;
                Vector3 n = x * Cos(ang) + z * Sin(ang), side = Vector3.Cross(U, n);
                Vector3 p = mid + n * (r * 1.06f);
                if (Has(MonsterTrait.Armored))
                {
                    Vector3 top = p + U * h * .18f;
                    Gem(top, side * r * .59f, U * h * .143f, n * r * .34f, new Color(.45f, .51f, .6f));
                    Gem(top + n * r * .32f, .052f, Bone);
                    Bar(top - side * r * .48f, top + side * r * .48f, .029f, Ash);
                }
                if (Has(MonsterTrait.Unstoppable)) Rune(p + n * .06f, side * .12f, U * h * .13f, i, Ice);
                if (Has(MonsterTrait.Explosive))
                {
                    float hurt = 1 - Mathf.Clamp01(c.GetHealth() / Mathf.Max(1, c.GetMaxHealth()));
                    Color crack = Color.Lerp(Flame, Gold, hurt * (.65f + .35f * Sin(phase * 16)));
                    Vector3 prev = p - U * h * .31f;
                    for (int j = 1; j < 5; j++)
                    {
                        Vector3 point = p + side * (j % 2 == 1 ? .1f : -.085f) + U * h * (j * .145f - .31f);
                        Bar(prev, point, .018f + hurt * .03f, crack);
                        prev = point;
                    }
                }
                if (Has(MonsterTrait.Regenerating))
                {
                    Vector3 moss = p - U * h * .16f;
                    Bar(moss, moss + side * .25f + U * h * .24f, .035f, Shade(Jade, .38f));
                    Gem(moss, side * .16f, U * .09f, n * .1f, Shade(Jade, .53f));
                    float t = Mathf.Repeat(phase + i * .23f, 1);
                    Gem(moss + U * h * t + n * t * .24f, .054f, Fade(Jade, 1 - t));
                    if (a.Pulse > now) Gem(p, .23f, Fade(Jade, a.Pulse - now));
                }
                if (Has(MonsterTrait.Fiery))
                {
                    float t = Mathf.Repeat(phase * 2 + i * .37f, 1);
                    Vector3 ember = p + U * (t - .41f) * h;
                    Tube(ember, ember + U * .46f - z * .11f, .145f, 0, Fade(Flame, 1 - t));
                    Gem(ember, .064f, Gold);
                }
            }
        }

        private void Raven(Vector3 p, Vector3 x, Vector3 z, float t)
        {
            Color ink = new(.085f, .056f, .16f, .92f);
            Gem(p, x * .14f, U * .16f, z * .39f, ink);
            Gem(p + z * .24f + U * .1f, .14f, ink);
            Tube(p + z * .3f + U * .095f, p + z * .57f, .076f, 0, Gold);
            Eyes(p + z * .32f + U * .14f, x, z, .069f, Ice);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 wing = x * s;
                Vector3 joint = p + wing * .38f + U * (.12f + Sin(t * 10) * .21f);
                Tri(p + z * .18f, joint, p - z * .28f, ink);
                for (int j = 0; j < 5; j++)
                    Feather(joint - z * j * .052f, wing * (.59f - j * .046f) + U * Sin(t * 10 - .6f) * .26f - z * j * .094f, z * .083f, U, ink, Violet);
            }
        }

        private void Glacier(Vector3 p, float r, float h, float remaining)
        {
            r *= 1.6f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 x = Rad(i * Tau / 8), y = Rad((i + 1) * Tau / 8);
                Vector3 a = p + x * r, b = p + y * r;
                Vector3 top = p + U * h * (1.06f + .17f * Sin(i * 7)) + x * r * .72f;
                Tri(a, b, top, Fade(Ice, .32f));
                Tri(b, top, p + U * h * (1.06f + .17f * Sin((i + 1) * 7)) + y * r * .72f, Fade(Ice, .21f));
                Bar(a, top, .021f, Fade(Color.white, .59f));
                if (remaining < 1)
                {
                    Vector3 split = (a + b + top) / 3;
                    Bar(a, split, .022f, Bone);
                    Bar(split, Vector3.Lerp(split, top, 1 - remaining), .019f, Color.white);
                }
            }
        }

        private void Chains(Vector3 feet, Vector3 mid, float r, float remaining)
        {
            for (int k = 0; k < 4; k++)
            {
                Vector3 d = Rad(k * Tau / 4 + .62f);
                Vector3 stake = feet + d * (2.3f + r);
                Tube(stake, stake + U * .57f, .18f, 0, Gold);
                Vector3 start = mid + d * r * .73f;
                Vector3 axis = stake + U * .32f - start;
                Vector3 normal = Vector3.Cross(axis, U).normalized;
                Vector3 vertical = Vector3.Cross(normal, axis.normalized);
                int count = Mathf.Clamp(Mathf.CeilToInt(axis.magnitude / .29f), 6, 28);
                for (int j = 0; j < count; j++)
                {
                    float t = (j + .5f) / count;
                    if (remaining < .92f && t > remaining / .92f) continue;
                    Vector3 p = start + axis * t - U * (.13f * Sin(t * Mathf.PI));
                    Hoop(p, axis * (.74f / count), (j % 2 == 0 ? normal : vertical) * .119f, .35f, j % 2 == 0 ? Gold : Bone, 8);
                }
            }
            Hoop(mid, R * r * 1.31f, F * r * 1.31f, .1f, Gold);
        }
    }
}
