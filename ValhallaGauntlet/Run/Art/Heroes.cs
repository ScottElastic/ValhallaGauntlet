using UnityEngine;

namespace ValhallaGauntlet.Run
{
    internal sealed partial class GauntletArt
    {
        private void Hero(Actor a, Vector3 feet, Vector3 mid, Vector3 eyes, Vector3 right, Vector3 forward, Vector3 velocity)
        {
            int flags = a.Look;
            float scale = a.Who.transform.lossyScale.x;
            Vector3 back = feet + (U * 1.42f - forward * .21f) * scale;
            if ((flags & ArtState.Flight) != 0)
            {
                bool ending = (flags & ArtState.Shedding) != 0;
                float lift = Mathf.Clamp01(.23f + velocity.y * .2f);
                float beat = Sin(now * 6.8f) * (.1f + .62f * lift);
                float fold = a.Attacking ? .5f : 0;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 outwards = right * side;
                    Vector3 elbow = back + (outwards * .69f + U * (.68f + beat * .54f) - forward * .22f) * scale;
                    Vector3 tip = elbow + (outwards * (1.48f - fold) + U * (.21f + beat) - forward * (.65f + fold)) * scale;
                    Tube(back + outwards * .16f, elbow, .12f, .17f, Gold);
                    Tube(elbow, tip, .16f, 0, Bone);
                    for (int i = 0; i < 14; i++)
                    {
                        float t = i / 13f;
                        Vector3 root = t < .35f ? Vector3.Lerp(back, elbow, t / .35f) : Vector3.Lerp(elbow, tip, (t - .35f) / .65f);
                        Vector3 blade = (outwards * (.26f + t * .73f) - U * (.44f + Sin(t * 3) * .6f - t * .38f - beat * t * .52f)
                            - forward * (.18f + t * .28f)) * scale;
                        Vector3 width = (outwards * (1 - t) + U * (.42f + t)) * scale * .16f;
                        Feather(root, blade, width, forward, i % 2 == 0 ? Bone : new Color(.79f, .86f, .98f), Gold);
                        Feather(root + forward * .055f, blade * .53f, width * .84f, forward, Color.white, Bone);
                        if (ending && i % 4 == 0)
                        {
                            float fall = Mathf.Repeat(now * 1.3f + t, 1);
                            Feather(root + blade - U * fall * 1.6f + outwards * fall * .5f, -U * .32f + right * Sin(fall * 8) * .14f, right * .065f, forward, Fade(Bone, 1 - fall), Gold);
                        }
                    }
                }
            }
            if ((flags & ArtState.Rage) != 0)
            {
                Eyes(eyes, right, forward, .066f, Blood);
                for (int i = 0; i < 12; i++)
                {
                    float t = Mathf.Repeat(now * 1.6f + i * .291f, 1);
                    Vector3 p = back + right * (i % 2 == 0 ? .38f : -.38f) * scale + U * t * .61f - forward * t * .56f;
                    Gem(p + Rad(i + t * 3) * .12f, .05f + t * .11f, Fade(Blood, .43f * (1 - t)));
                }
            }
            if ((flags & ArtState.Shield) != 0)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 n = Rad(now * 1.65f + i * Tau / 3);
                    Vector3 x = Vector3.Cross(n, U);
                    Vector3 p = mid + n * scale * 1.04f;
                    Color rim = a.Shield > now ? Color.white : Gold;
                    Tube(p - n * .08f, p, .43f, .41f, rim, 12);
                    Tube(p, p + n * .06f, .39f, .08f, Fade(Ice, a.Shield > now ? .9f : .29f), 12);
                    Hoop(p, x * .43f, U * .43f, .1f, rim);
                    Gem(p + n * .07f, .13f, rim);
                    Rune(p + n * .1f, x * .18f, U * .28f, 3, rim);
                }
            if ((flags & ArtState.Mana) != 0)
            {
                float cast = Mathf.Clamp01((a.AttackTime - now) * 2);
                for (int i = 0; i < 3; i++)
                {
                    float angle = i * Tau / 3 + now * 2 - Mathf.Max(0, a.AttackTime - now) * 6;
                    Vector3 n = Rad(angle);
                    Vector3 p = mid + n * .89f + U * (.54f + Sin(angle * 2) * .26f);
                    Vector3 x = Vector3.Cross(n, U);
                    Gem(p, x * .18f, U * .31f, n * .09f, Ash);
                    Rune(p + n * .097f, x * .087f, U * .15f, 12 + i, Ice);
                    for (int j = 1; j < 7; j++)
                        Gem(p + (Rad(angle - j * .09f) - n) * .89f, .045f, Fade(Ice, cast * (1 - j / 7f)));
                }
            }
            if ((flags & ArtState.Horn) != 0) Rune(back - forward * .22f, right * .23f, U * .34f, 9, Gold);
            int charges = ArtState.Charges(flags);
            for (int i = 0; i < charges; i++)
                Rune(back + right * (i == 0 ? .49f : -.49f) + U * (.35f + Sin(now * 3) * .07f), right * .085f, U * .14f, 15, Gold);
        }

        private void Feather(Vector3 root, Vector3 blade, Vector3 width, Vector3 normal, Color c, Color tip)
        {
            Vector3 basePoint = root + blade * .4f;
            Vector3 ridge = basePoint + normal * .055f;
            Vector3 end = root + blade * .8f;
            Quad(root, basePoint - width, end - width * .5f, ridge, Shade(c, .78f));
            Quad(root, ridge, end + width * .5f, basePoint + width, c);
            Tri(ridge, end - width * .5f, end + width * .5f, c);
            Tri(end - width * .5f, root + blade, end + width * .5f, tip);
        }

        private void Eyes(Vector3 p, Vector3 x, Vector3 z, float gap, Color tint)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 center = p + x * gap * side + z * gap * .8f;
                Gem(center, x * gap * .75f, U * gap * .4f, z * gap * .4f, tint);
                Gem(center, gap * 1.25f, Fade(tint, .22f));
            }
        }
    }
}
