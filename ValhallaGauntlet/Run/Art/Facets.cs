using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ValhallaGauntlet.Run
{
    // One dynamic, vertex-coloured mesh for the whole arena. No per-feather objects, lights,
    // colliders or scripts. The sprite shader draws both sides and respects scene depth.
    internal sealed partial class GauntletArt
    {
        private static readonly Vector3 U = Vector3.up, R = Vector3.right, F = Vector3.forward;
        private static readonly Color Gold = new(1, .74f, .21f), Bone = new(1, .96f, .79f),
            Ice = new(.41f, .85f, 1), Jade = new(.16f, 1, .54f), Blood = new(1, .075f, .04f),
            Ash = new(.13f, .15f, .21f), Violet = new(.63f, .33f, 1), Flame = new(1, .32f, .035f);
        private const float Tau = Mathf.PI * 2;
        private static float Sin(float t) => Mathf.Sin(t);
        private static float Cos(float t) => Mathf.Cos(t);
        private static Vector3 Rad(float a) => R * Cos(a) + F * Sin(a);
        private static Color Fade(Color c, float a) { c.a *= Mathf.Clamp01(a); return c; }
        private static Color Shade(Color c, float k) => new(c.r * k, c.g * k, c.b * k, c.a);

        private readonly List<Vector3> vertices = new(16384);
        private readonly List<Color32> colors = new(16384);
        private readonly List<int> indices = new(24576);
        private Mesh mesh;
        private GameObject canvas;
        private float opacity = 1;

        private void Submit()
        {
            if (vertices.Count == 0)
            {
                if (canvas && canvas.activeSelf) canvas.SetActive(false);
                return;
            }
            if (!canvas)
            {
                if (!PerkFx.LineMaterial()) return;
                canvas = new GameObject("Gauntlet • arena effects");
                if (!mesh)
                {
                    mesh = new Mesh { name = "Gauntlet facets", indexFormat = IndexFormat.UInt32 };
                    mesh.MarkDynamic();
                }
                canvas.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = canvas.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = PerkFx.LineMaterial();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.allowOcclusionWhenDynamic = false;
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, true);
            if (!canvas.activeSelf) canvas.SetActive(true);
        }

        private void Tri(Vector3 a, Vector3 b, Vector3 c, Color tint)
        {
            int n = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            Color32 pigment = Fade(tint, opacity);
            colors.Add(pigment); colors.Add(pigment); colors.Add(pigment);
            indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
        {
            Tri(a, b, c, tint);
            Tri(c, d, a, tint);
        }

        private void Gem(Vector3 p, Vector3 x, Vector3 y, Vector3 z, Color tint)
        {
            Tri(p + y, p + x, p + z, tint);
            Tri(p + y, p + z, p - x, Shade(tint, .82f));
            Tri(p + y, p - x, p - z, tint);
            Tri(p + y, p - z, p + x, Shade(tint, .91f));
            Color dark = Shade(tint, .62f);
            Tri(p - y, p + x, p + z, dark); Tri(p - y, p + z, p - x, Shade(tint, .48f));
            Tri(p - y, p - x, p - z, dark); Tri(p - y, p - z, p + x, Shade(tint, .74f));
        }

        private void Gem(Vector3 p, float size, Color c) => Gem(p, R * size, U * size, F * size, c);

        // Tapered, faceted tube. A zero end radius makes a spike.
        private void Tube(Vector3 a, Vector3 b, float r, float end, Color c, int sides = 5)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? F : U).normalized;
            Vector3 y = Vector3.Cross(axis, x);
            Vector3 last = x;
            for (int i = 1; i <= sides; i++)
            {
                float t = Tau * i / sides;
                Vector3 d = x * Cos(t) + y * Sin(t);
                Color tint = Shade(c, .83f + .17f * Sin(t));
                Tri(a + last * r, a + d * r, b + d * end, tint);
                if (end > 0) Tri(b + d * end, b + last * end, a + last * r, tint);
                last = d;
            }
        }

        private void Bar(Vector3 a, Vector3 b, float r, Color tint) => Tube(a, b, r, r, tint, 3);

        private void Hoop(Vector3 p, Vector3 x, Vector3 y, float width, Color c, int steps = 12)
        {
            Vector3 prev = x;
            for (int i = 1; i <= steps; i++)
            {
                float t = Tau * i / steps;
                Vector3 d = x * Cos(t) + y * Sin(t);
                Quad(p + prev * (1 - width), p + prev, p + d, p + d * (1 - width), c);
                prev = d;
            }
        }

        private void Rune(Vector3 p, Vector3 x, Vector3 y, int face, Color c)
        {
            string path = ArtState.Strokes[Mathf.Abs(face % ArtState.Strokes.Length)];
            Vector3 Point(int i) => p + x * (i % 3 - 1) + y * (1 - i / 3);
            for (int i = 0; i < path.Length; i += 2)
                Bar(Point(path[i] - '0'), Point(path[i + 1] - '0'), y.magnitude * .075f, c);
        }
    }
}
