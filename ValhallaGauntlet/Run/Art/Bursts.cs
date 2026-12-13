using System.Collections.Generic;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    internal sealed partial class GauntletArt
    {
        private struct Flash
        {
            public PerkFxKind Kind;
            public Vector3 A, B;
            public float Start, Duration;
        }

        private readonly List<Flash> flashes = new(192);

        internal static void Burst(PerkFxKind kind, Vector3 at, Vector3 data)
        {
            if (!instance || !Player.m_localPlayer) return;
            float duration = kind switch
            {
                PerkFxKind.Storm => GauntletUltimates.ThorStrikeGap * (GauntletUltimates.ThorStrikes - 1) + 1,
                PerkFxKind.Freeze => data.y > 0f ? Mathf.Min(data.y, 8f) : GauntletUltimates.FreezeSeconds,
                PerkFxKind.Horn or PerkFxKind.Gate or PerkFxKind.Rune => 2.2f,
                PerkFxKind.Die or PerkFxKind.Hex or PerkFxKind.Hel => 1.66f,
                PerkFxKind.Undying => 1.2f,
                PerkFxKind.Void or PerkFxKind.Shout or PerkFxKind.Polymorph => 1.18f,
                PerkFxKind.Surtr => 1.06f,
                PerkFxKind.Dust or PerkFxKind.Spark or PerkFxKind.Leech or PerkFxKind.Shatter => .53f,
                PerkFxKind.Scorch or PerkFxKind.Einherjar or PerkFxKind.Slam => .85f,
                _ => 0
            };
            if (duration <= 0 || !Valid(at) || !Valid(data)) return;
            var list = instance.flashes;
            if (list.Count >= 160 && duration < 1) return;
            if (list.Count >= 192) list.RemoveAt(0);
            list.Add(new Flash { Kind = kind, A = at, B = data, Duration = duration, Start = Time.time });
            if (kind != PerkFxKind.Dust || data.x >= 1) GauntletSounds.ArtSound(kind, at);
        }

        private static bool Valid(Vector3 v) => v.sqrMagnitude < 1e10f;

        private void DrawBursts()
        {
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                Flash f = flashes[i];
                float t = (now - f.Start) / f.Duration;
                if (t >= 1) { flashes.RemoveAt(i); continue; }
                opacity = Mathf.Clamp01((1 - t) * 5);
                DrawFlash(f.Kind, f.A, f.B, t);
            }
            opacity = 1;
        }

        private void DrawFlash(PerkFxKind kind, Vector3 p, Vector3 b, float t)
        {
            Vector3 z = (GameCamera.instance ? GameCamera.instance.transform.position : eye) - p; z.y = 0;
            z = z.sqrMagnitude < .2f ? -Player.m_localPlayer.transform.forward : z.normalized;
            Vector3 x = Vector3.Cross(U, z);
            float rise = Sin(t * Mathf.PI);
            switch (kind)
            {
                case PerkFxKind.Shout:
                    Wolf(p + U * (2.6f + rise), x, z, t);
                    break;
                case PerkFxKind.Horn:
                    Vector3 horn = p + U * (3 + rise);
                    for (int j = 0; j < 14; j++)
                    {
                        Vector3 Bend(float u) => horn + x * (u - .5f) * 3 + U * (u * u * 1.7f - u * .43f);
                        float u = j / 14f, v = (j + 1) / 14f;
                        Tube(Bend(u), Bend(v), .085f + .64f * u * u, .085f + .64f * v * v, j % 4 == 0 ? Bone : Gold, 10);
                    }
                    Gem(horn + x * 1.4f + U * 1.27f, .53f, Shade(Ash, .7f));
                    break;
                case PerkFxKind.Gate:
                    float width = Mathf.Min(1, t * 6, (1 - t) * 4) * 1.5f;
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 jamb = p + x * k * width;
                        Bar(jamb, jamb + U * 3.4f, .12f, Gold);
                        Bar(jamb + U * 3.4f, p + U * 4.55f, .16f, Bone);
                        for (int i = 0; i < 5; i++) Rune(jamb + U * (.45f + i * .62f) + z * .14f, x * .12f, U * .21f, i, Gold);
                        Tri(jamb, jamb + U * 3.4f, p + U * 4.55f, Fade(Gold, .17f));
                        Tri(jamb, p, p + U * 4.55f, Fade(Bone, .22f));
                    }
                    break;
                case PerkFxKind.Storm:
                    Vector3 sky = p + U * 14;
                    for (int j = 0; j < 22; j++)
                    {
                        Vector3 cloud = sky + Rad(j * 4 + t * .4f) * (4 + j % 4 * 4) + U * Sin(j * 4) * 1.6f;
                        Gem(cloud, R * 7, U * 2.6f, F * 6, Fade(Ash, .62f));
                    }
                    Vector3 handle = sky - U * 6;
                    Bar(handle, handle + U * 4, .25f, Gold);
                    Vector3 hammer = handle + U * 3.6f;
                    Tube(hammer - x * 2.3f, hammer + x * 2.3f, 1.31f, 1.31f, Ice, 8);
                    for (int i = -1; i <= 1; i += 2) Gem(hammer + x * i * 2.22f, x * .48f, U * 1.31f, z * 1.31f, Bone);
                    Rune(hammer + z * 1.35f, x * .55f, U * .86f, 5, Ash);
                    break;
                case PerkFxKind.Void:
                    Vector3 heart = p + U * 1.6f;
                    float size = Mathf.Min(1, t * 5, (1 - t) * 4);
                    Gem(heart, size * 1.22f, Color.black);
                    for (int i = 0; i < 42; i++)
                    {
                        float u = Mathf.Repeat(t * 1.6f + i * .17f, 1);
                        float ang = i * 2.4f + t * 11 + u * u * 3;
                        Vector3 Orbit(float a) => heart + (Rad(a) + U * Cos(a) * .38f) * ((1 - u) * (1 - u) * 5 + 1.3f) * size;
                        Bar(Orbit(ang), Orbit(ang - .46f), .082f, Color.Lerp(Violet, Ice, u * u));
                        if (i % 3 == 0) Gem(Orbit(ang), .24f * (1 - u), Ash);
                    }
                    break;
                case PerkFxKind.Freeze:
                    float radius = Mathf.Min(48, b.x * .55f);
                    for (int i = 0; i < 144; i++)
                    {
                        float u = Mathf.Repeat(t * 1.4f + i * .361f, 1);
                        Vector3 here = p + Rad(i * 2.4f + t * .09f) * radius * (i % 19 + 1) / 20f;
                        Gem(here + U * (12 - 12 * u), .063f, Color.white);
                        if (i < 48)
                        {
                            Vector3 d = Rad(i * Tau / 48);
                            Vector3 end = p + U * .11f + d * radius * Mathf.Clamp01(t * 4);
                            Bar(end, end - d * 1.8f, .048f, Ice);
                        }
                    }
                    break;
                case PerkFxKind.Rune:
                    float sizeRune = Mathf.Min(25, b.x * .39f) * Mathf.Min(t * 4, 1);
                    Vector3 floor = p + U * .18f;
                    Hoop(floor, R * sizeRune, F * sizeRune, .017f, Ice, 48);
                    Rune(floor, R * sizeRune * .37f, F * sizeRune * .54f, 15, Bone);
                    for (int i = 0; i < 16; i++)
                    {
                        Vector3 d = Rad(i * Tau / 16);
                        Rune(floor + d * sizeRune * .81f, Vector3.Cross(U, d) * sizeRune * .056f, d * sizeRune * .092f, i, Ice);
                    }
                    break;
                case PerkFxKind.Surtr:
                    for (int i = 0; i < 36; i++)
                    {
                        float angle = i * Tau / 36;
                        Vector3 rock = p + U * .16f + Rad(angle) * (Mathf.Min(12, b.x * .5f) - .25f);
                        Vector3 split = rock + Rad(angle + 1.13f) * .73f;
                        Bar(rock, split, .065f, Flame);
                        Bar(split, split + Rad(angle + .15f) * .45f, .041f, Gold);
                        float flame = Mathf.Repeat(t + i * .31f, 1);
                        Tube(rock, rock + U * Sin(flame * 3.14f) * 1.26f, .16f, 0, Fade(Flame, 1 - flame));
                        Gem(rock + U * flame * 2, .069f, Fade(Gold, 1 - flame));
                    }
                    break;
                case PerkFxKind.Die:
                case PerkFxKind.Hex:
                    Die(p + U * (3.1f + rise * .65f), z, t, kind == PerkFxKind.Hex ? (int)Ultimate.LokisDice : (int)b.x);
                    break;
                case PerkFxKind.Hel:
                    Vector3 soul = Vector3.Lerp(p, b, Mathf.Clamp01(t * 1.3f)) + U * rise * 2.5f;
                    Spirit(soul, x, z, Fade(Violet, .68f), 0);
                    Spirit(b + U * Mathf.Clamp01((t - .57f) * 3) * 1.65f, x, z, Fade(Ice, Mathf.Clamp01((t - .48f) * 4)), 0);
                    break;
                case PerkFxKind.Undying:
                    Spirit(p + U * (rise * 1.46f) + z * rise * .51f, x, z, Fade(Gold, .67f), 0);
                    Scatter(p + U * 1.8f, t, Gold, 1.5f);
                    break;
                case PerkFxKind.Polymorph:
                    for (int i = 0; i < 22; i++)
                    {
                        Vector3 d = Rad(i * 2.4f);
                        Vector3 pos = p + d * t * (.5f + i % 5 * .46f) + U * (rise * (.56f + i % 4 * .36f) - t * .19f);
                        Feather(pos, d * .18f + U * Sin(i + t * 7) * .26f, Vector3.Cross(U, d) * .066f, U, Bone, Violet);
                    }
                    break;
                case PerkFxKind.Leech:
                    for (int j = 0; j < 7; j++)
                    {
                        float u = Mathf.Clamp01(t * 1.6f - j * .09f);
                        Gem(Vector3.Lerp(p, b, u) + U * Sin(u * 3.14f) * .77f, .1f, Blood);
                    }
                    break;
                case PerkFxKind.Scorch:
                    Gem(p, R * .13f, U * .024f, F * .24f, Fade(Ash, 1 - t));
                    Gem(p + U * .022f, R * .069f, U * .022f, F * .16f, Fade(Flame, 1 - t));
                    break;
                case PerkFxKind.Dust:
                case PerkFxKind.Slam:
                    float strength = kind == PerkFxKind.Slam ? 2 : b.x;
                    Hoop(p + U * .04f, R * t * strength, F * t * strength, .09f, Fade(Bone, .4f * (1 - t)));
                    Scatter(p, t, Fade(Bone, .4f), strength);
                    break;
                default:
                    Scatter(p, t, kind == PerkFxKind.Shatter ? Ice : Gold, kind == PerkFxKind.Spark ? .68f : 1.45f);
                    break;
            }
        }

        private void Scatter(Vector3 p, float t, Color c, float size)
        {
            for (int j = 0; j < 13; j++)
            {
                Vector3 d = Rad(j * 2.4f);
                Vector3 q = p + (d * t + U * Sin(Mathf.PI * t) * (.24f + j % 4 * .25f)) * size;
                Gem(q, d * .12f, U * .07f, Vector3.Cross(U, d) * .055f, Fade(c, 1 - t));
            }
        }

        private void Spirit(Vector3 p, Vector3 x, Vector3 z, Color color, float walk)
        {
            Gem(p + U * 1.23f, x * .46f, U * .58f, z * .26f, color);
            Gem(p + U * 1.91f, .28f, color);
            for (int i = -1; i <= 1; i += 2)
            {
                float step = Sin(walk) * i;
                Bar(p + U * 1.48f + x * .32f * i, p + U * .87f + x * .54f * i - z * step * .29f, .098f, color);
                Bar(p + U * .9f + x * .15f * i, p + U * .11f + x * .26f * i + z * step * .32f, .13f, color);
                Tube(p + U * 2 + x * .15f * i, p + U * 2.29f + x * .42f * i, .075f, 0, color);
            }
        }

        private void Wolf(Vector3 p, Vector3 x, Vector3 z, float t)
        {
            Color fur = Fade(Ice, .82f);
            Gem(p, x * 1.46f, U * 1.52f, z * .97f, fur);
            for (int i = -1; i <= 1; i += 2)
            {
                Tube(p + x * i * .72f + U * .71f, p + x * i * 1.3f + U * 2.06f, .51f, 0, fur);
                Tube(p + x * i * .71f, p + x * i * 1.71f - U * .83f, .63f, 0, Shade(fur, .69f));
                Gem(p + x * i * .46f + z * .76f + U * .19f, x * .27f, U * .09f, z * .1f, Gold);
            }
            Tube(p + z * .48f - U * .36f, p + z * 1.66f, .62f, .32f, Bone);
            Gem(p + z * 1.68f, .35f, Ash);
            Tube(p - U * .93f, p + z * 1.44f - U * (.56f + .58f * Sin(t * 3)), .42f, .23f, fur);
        }

        private void Die(Vector3 p, Vector3 facing, float t, int result)
        {
            float spin = Mathf.Pow(Mathf.Max(0, 1 - t * 1.7f), 2);
            Quaternion q = Quaternion.LookRotation(facing) * Quaternion.Euler(720 * spin, 1080 * spin, 360 * spin);
            for (int i = 0; i < 6; i++)
            {
                Quaternion face = q * (i < 4 ? Quaternion.Euler(0, i * 90, 0) : Quaternion.Euler(i == 4 ? 90 : -90, 0, 0));
                Vector3 x = face * R * .47f, y = face * U * .47f, z = face * F * .47f, side = p + z;
                if (Vector3.Dot(z, facing) <= .001f) continue;
                Quad(side - x - y, side + x - y, side + x + y, side - x + y, Ash);
                Bar(side - x - y, side + x - y, .024f, Gold);
                Bar(side - x - y, side - x + y, .024f, Gold);
                Rune(side + z * .04f, x * .47f, y * .68f, result + i, i == 0 ? Jade : Gold);
            }
            if (result == (int)Ultimate.LokisDice && t > .51f)
                for (int j = 0; j < 9; j++) Gem(p + Rad(j * 4) * t + U * (t - .5f) * 2, .34f, Fade(Jade, .24f));
        }
    }
}
