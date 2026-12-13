using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Local scenery only. Copy the terrain material, never the Heightmap itself. In particular
    /// there is no terrain collider, damage source, network object or write to a world paint mask.
    /// </summary>
    internal sealed class LavaSurface : MonoBehaviour
    {
        private static readonly int MaskId = Shader.PropertyToID("_ClearedMaskTex");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private readonly List<Mesh> meshes = new();
        private readonly List<Material> materials = new();
        private Texture2D mask;
        private MeshRenderer liquid, cracks;
        private MaterialPropertyBlock heat;
        private GameObject splash;
        private Transform effects;
        private float floorRadius;
        private AudioSource rumble;
        private Light glow;
        private bool floor, hot;
        private float phase, nextSplash, nextLookup;
        private int splashCount;
        private static bool loggedNative, loggedFallback;

        internal static LavaSurface Build(Transform root, bool wholeFloor, float radius, int seed)
        {
            var go = new GameObject(wholeFloor ? "Gauntlet • molten floor" : "Gauntlet • lava pool");
            go.transform.SetParent(root, false);
            var view = go.AddComponent<LavaSurface>();
            try
            {
                view.floor = wholeFloor;
                view.phase = seed * 2.39996f;
                view.Initialize(radius);
                return view;
            }
            catch (Exception ex)
            {
                Jotunn.Logger.LogWarning("Lava scenery unavailable: " + ex);
                go.SetActive(false);
                Destroy(go);
                return null;
            }
        }

        private void Initialize(float radius)
        {
            var footprint = floor && CurseEffects.LavaSite != null
                ? LavaFootprint.Floor(radius)
                : LavaFootprint.Disc(radius);
            float y = floor ? .055f : .10f;
            var points = new List<Vector3>(footprint.Count);
            foreach (var p in footprint) points.Add(new Vector3(p.X, y, p.Z));

            // All vertices belong wholly to Ashlands. The alpha of the paint mask selects
            // molten ground within that biome. Heightmap uses UV0 for that private mask.
            var ash = Heightmap.GetBiomeColor(Heightmap.Biome.AshLands);
            liquid = Layer("Molten surface", points, radius, ash);
            liquid.enabled = !floor;
            SelectMaterial();
            if (floor)
            {
                if (PerkFx.LineMaterial())
                {
                    cracks = Layer("Warning fissures", Fissures(points), radius, Color.white);
                    cracks.sharedMaterial = PerkFx.LineMaterial();
                    heat = new MaterialPropertyBlock();
                }
            }
            else
            {
                BuildRim(radius);
                var lamp = new GameObject("Magma glow");
                lamp.transform.SetParent(transform, false);
                lamp.transform.localPosition = Vector3.up * .78f;
                glow = lamp.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(1f, .33f, .065f);
                glow.range = 2 * radius + 2;
                glow.shadows = LightShadows.None;
            }

            // Optional dressing should never take down the surface or interfere with hit ticks.
            try
            {
                floorRadius = radius;
                effects = new GameObject("Magma bubbles").transform;
                effects.SetParent(transform, false);
                effects.gameObject.SetActive(false);
                TrapModels.AddLavaBubbles(effects, floor ? radius * .65f : radius * .55f, y, floor);
                splash = TrapModels.SmallSplash(transform);
                AddSound();
            }
            catch (Exception ex) { Jotunn.Logger.LogWarning("Extra lava effects skipped: " + ex.Message); }
        }

        private Material Own(Material mat)
        {
            materials.Add(mat);
            return mat;
        }

        private void SelectMaterial()
        {
            nextLookup = float.PositiveInfinity;
            try
            {
                Heightmap map = Heightmap.FindHeightmap(transform.position);
                Material source = map ? (map.m_materialInstance ? map.m_materialInstance : map.m_material) : null;
                if (!source) nextLookup = Time.time + 2; // a late zone load
                else if (source.shader && source.shader.isSupported)
                {
                    var lava = Own(new Material(source) { name = "Gauntlet • Ashlands terrain" });
                    mask = new Texture2D(4, 4, TextureFormat.RGBA32, false, true)
                    {
                        name = "Gauntlet • isolated lava mask",
                        wrapMode = TextureWrapMode.Clamp
                    };
                    var pixels = new Color32[16];
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(0, 0, 0, 255);
                    mask.SetPixels32(pixels);
                    mask.Apply(false, true);
                    lava.SetTexture(MaskId, mask);
                    if (lava.GetTexture(MaskId) == mask)
                    {
                        liquid.sharedMaterial = lava;
                        if (!loggedNative)
                        {
                            Jotunn.Logger.LogInfo($"Gauntlet lava: isolated Ashlands surface using {source.shader.name}.");
                            loggedNative = true;
                        }
                        return;
                    }
                }
            }
            catch (Exception ex) { Jotunn.Logger.LogWarning("Ashlands shader unavailable: " + ex.Message); }

            if (!loggedFallback)
            {
                Jotunn.Logger.LogWarning("Gauntlet lava: using the black forge fallback.");
                loggedFallback = true;
            }
            if (liquid.sharedMaterial) return;
            Material forge = TrapModels.PoolMaterial();
            if (forge)
            {
                var fallback = Own(new Material(forge));
                if (floor && fallback.HasProperty("_MainTex")) fallback.mainTextureScale = Vector2.one * 20;
                liquid.sharedMaterial = fallback;
            }
            else if (PerkFx.LineMaterial())
            {
                liquid.sharedMaterial = Own(new Material(PerkFx.LineMaterial()) { color = new Color(1, .23f, .015f) });
            }
        }

        private MeshRenderer Layer(string title, List<Vector3> points, float radius, Color32 color)
        {
            var go = new GameObject(title);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { name = title };
            meshes.Add(mesh);
            var uv = new Vector2[points.Count];
            var colors = new Color32[points.Count];
            var indices = new int[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                indices[i] = i;
                colors[i] = color;
                uv[i] = new Vector2(.5f + points[i].x / (2 * radius), .5f + points[i].z / (2 * radius));
            }
            mesh.SetVertices(points);
            mesh.uv = uv;
            mesh.colors32 = colors;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        // Broken basalt shoulders sit on the boundary. Keep the outer edge jagged and
        // the inner edge almost circular so the pool still reads as a 2.2 m hazard.
        private void BuildRim(float radius)
        {
            var rocks = new List<Vector3>();
            var rng = new System.Random(407 + (int)(phase * 100));
            Vector3 Point(int index, float distance, float height)
            {
                var p = LavaFootprint.Radial(index * 2 * Math.PI / LavaFootprint.PoolSides, distance);
                return new Vector3(p.X, height, p.Z);
            }
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                rocks.Add(a); rocks.Add(b); rocks.Add(c);
                rocks.Add(a); rocks.Add(c); rocks.Add(d);
            }
            Vector3 Ridge(int i) => Point(i, radius + .04f + .12f * (float)rng.NextDouble(),
                .12f + .23f * (float)rng.NextDouble());
            Vector3 Outside(int i) => Point(i, radius + .23f + .23f * (float)rng.NextDouble(), -.02f);
            Vector3 first = Ridge(0), edge = Outside(0), ridge = first, outer = edge;
            for (int i = 1; i <= LavaFootprint.PoolSides; i++)
            {
                bool last = i == LavaFootprint.PoolSides;
                Vector3 next = last ? first : Ridge(i), far = last ? edge : Outside(i);
                Face(Point(i - 1, radius - .02f, .08f), ridge, next, Point(i, radius - .02f, .08f));
                Face(ridge, outer, far, next);
                ridge = next;
                outer = far;
            }
            var rim = Layer("Basalt rim", rocks, radius * .42f, Color.white);
            Material stone = TrapModels.RimMaterial();
            if (!stone) stone = PerkFx.LineMaterial();
            if (!stone) { rim.enabled = false; return; }
            var rock = Own(new Material(stone) { name = "Gauntlet • basalt" });
            if (rock.HasProperty(ColorId)) rock.SetColor(ColorId, new Color(.22f, .19f, .19f));
            rim.sharedMaterial = rock;
        }

        // Every fork stays in one convex triangle, including at the narrow gate.
        private static List<Vector3> Fissures(List<Vector3> floorPoints)
        {
            var lines = new List<Vector3>();
            var rng = new System.Random(128);
            for (int i = 0; i < floorPoints.Count; i += 3)
            {
                Vector3 a = floorPoints[i], b = floorPoints[i + 1], c = floorPoints[i + 2];
                int paths = Mathf.Clamp(Mathf.RoundToInt(Vector3.Distance(b, c) / 4), 1, 12);
                for (int j = 0; j < paths; j++)
                {
                    float along = (j + .5f) / paths;
                    Vector3 from = Vector3.Lerp(a, Vector3.Lerp(b, c, along), .05f + .12f * (j % 3));
                    for (int k = 1; k <= 12; k++)
                    {
                        float drift = ((float)rng.NextDouble() - .5f) * .82f / paths;
                        Vector3 to = Vector3.Lerp(a, Vector3.Lerp(b, c, along + drift), .2f + .79f * k / 12);
                        Vector3 side = Vector3.Cross(Vector3.up, to - from).normalized * (.024f + .038f * (float)rng.NextDouble());
                        lines.Add(from - side); lines.Add(to - side); lines.Add(to + side);
                        lines.Add(from - side); lines.Add(to + side); lines.Add(from + side);
                        from = to;
                    }
                }
            }
            return lines;
        }

        private void AddSound()
        {
            GameObject loop = AudioMan.instance ? AudioMan.instance.m_lavaLoopPrefab : null;
            if (!loop && ZNetScene.instance) loop = ZNetScene.instance.GetPrefab("sfx_magma_loop");
            if (!loop) return;
            var sample = loop.GetComponentInChildren<AudioSource>(true);
            var bank = loop.GetComponentInChildren<ZSFX>(true);
            AudioClip clip = sample ? sample.clip : null;
            if (!clip && bank && bank.m_audioClips?.Length > 0) clip = bank.m_audioClips[0];
            if (!clip) return;
            rumble = gameObject.AddComponent<AudioSource>();
            rumble.playOnAwake = false;
            rumble.loop = true;
            rumble.clip = clip;
            rumble.dopplerLevel = 0;
            rumble.spatialBlend = 1;
            rumble.rolloffMode = AudioRolloffMode.Linear;
            rumble.minDistance = floor ? 25 : 1;
            rumble.maxDistance = floor ? 45 : 9;
            rumble.volume = 0;
            if (sample) rumble.outputAudioMixerGroup = sample.outputAudioMixerGroup;
        }

        internal void Show(bool active)
        {
            if (hot == active) return;
            hot = active;
            if (floor)
            {
                liquid.enabled = active;
                if (cracks) cracks.enabled = !active;
            }
            if (effects) effects.gameObject.SetActive(active);
            if (splash) splash.SetActive(false);
            nextSplash = Time.time + .22f + Mathf.Repeat(phase, 1);
        }

        private void Update()
        {
            if (Time.time >= nextLookup) SelectMaterial();
            float t = Time.time + phase;
            float pulse = .5f + .32f * Mathf.Sin(t * 4.2f) + .18f * Mathf.Sin(t * 9.7f);
            if (glow) glow.intensity = hot ? 1.35f + .55f * pulse : .4f;
            if (floor && !hot && cracks)
            {
                float warning = 1 - Mathf.Clamp01(CurseEffects.LavaCountdown / CurseEffects.LavaWarning);
                heat.SetColor(ColorId, new Color(1, .12f + pulse * .4f, .025f, .26f + warning * .62f));
                cracks.SetPropertyBlock(heat);
            }
            if (rumble)
            {
                float volume = hot ? (floor ? .18f : .12f) : 0;
                rumble.volume = Mathf.MoveTowards(rumble.volume, volume, Time.deltaTime * .45f);
                if (hot && !rumble.isPlaying) rumble.Play();
                if (!hot && rumble.volume <= 0 && rumble.isPlaying) rumble.Stop();
            }
            if (!splash || !hot || Time.time < nextSplash) return;
            splash.SetActive(false);
            float angle = phase + ++splashCount * 2.39996f;
            Vector3 offset = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            Vector3 origin = Vector3.zero;
            if (floor && Player.m_localPlayer)
            {
                origin = transform.InverseTransformPoint(Player.m_localPlayer.transform.position);
                origin.y = 0;
                origin = Vector3.ClampMagnitude(origin, floorRadius * .65f);
            }
            splash.transform.localPosition = origin + offset * (floor ? floorRadius * .23f : 1.04f) + Vector3.up * .1f;
            splash.SetActive(true);
            nextSplash = Time.time + (floor ? .88f : 2.9f + Mathf.Abs(Mathf.Sin(angle)) * 2);
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in meshes) if (mesh) Destroy(mesh);
            foreach (Material material in materials) if (material) Destroy(material);
            if (mask) Destroy(mask);
        }
    }
}
