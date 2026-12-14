using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    // Only a renderer. Neither liquid simulation nor terrain painting belongs in a saved world.
    internal sealed class TemporarySurface : MonoBehaviour
    {
        internal const float TarLevel = .52f;
        private Mesh mesh;
        private Vector3[] points;
        private Material owned;
        private float rippleAt;
        private bool tar;

        internal void Build(SnowTracks snow = null)
        {
            tar = snow == null;
            int n = snow?.Width ?? 33;
            float radius = snow?.Radius ?? 12.1f;
            points = new Vector3[n * n];
            var uv = new Vector2[n * n];
            var colors = new Color32[n * n];
            var indices = new List<int>(6 * n * n);
            Material mat = tar ? TarMaterial() : SnowMaterial();
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int i = z * n + x;
                Vector2 unit = new Vector2((float)x / (n - 1), (float)z / (n - 1));
                float u = radius * (2 * unit.x - 1), v = radius * (2 * unit.y - 1);
                uv[i] = tar ? unit : new Vector2(u, v) * .25f;
                colors[i] = Color.white;
                float height = TarLevel;
                if (!tar)
                {
                    float drift = Mathf.PerlinNoise(u * .32f, v * .32f);
                    height = SnowTracks.FreshHeight(drift);
                    // Cool shadows in the troughs, with the dimmed snow tint as the maximum.
                    colors[i] = Color.Lerp(new Color(.72f, .81f, .91f), Color.white, drift);
                }
                points[i] = new Vector3(u, height, v);
                if (x == 0 || z == 0 || (!tar && !snow.Inside(u - snow.Step * .5f, v - snow.Step * .5f))) continue;
                indices.Add(i - n - 1); indices.Add(i - 1); indices.Add(i);
                indices.Add(i - n - 1); indices.Add(i); indices.Add(i - n);
            }
            mesh = new Mesh { name = tar ? "Vault tar" : "Deep North drifts" };
            mesh.MarkDynamic();
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.colors32 = colors;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private Material TarMaterial()
        {
            var prefab = PrefabManager.Instance.GetPrefab("TarLiquid");
            var renderer = prefab ? prefab.GetComponentInChildren<MeshRenderer>(true) : null;
            if (renderer && renderer.sharedMaterial && renderer.sharedMaterial.shader.isSupported)
                return renderer.sharedMaterial;
            return Fallback(new Color(.075f, .058f, .048f));
        }

        private Material SnowMaterial()
        {
            // Custom/Heightmap can accept a mask yet render no snow outside the
            // Deep North. Use our own opaque geometry in every biome.
            Material snow = Fallback(new Color(.45f, .475f, .50f));
            var prefab = PrefabManager.Instance.GetPrefab("WallSnow1");
            var renderer = prefab ? prefab.GetComponentInChildren<MeshRenderer>(true) : null;
            Material wall = renderer ? renderer.sharedMaterial : null;
            if (wall && wall.HasProperty("_MainTex") && wall.mainTexture &&
                wall.mainTexture.wrapMode == TextureWrapMode.Repeat && snow.shader.name == "Standard")
                snow.mainTexture = wall.mainTexture;
            snow.name = "Gauntlet • snow";
            Jotunn.Logger.LogInfo($"Snow surface active (raised drifts, {snow.shader.name}).");
            return snow;
        }

        private Material Fallback(Color color)
        {
            Shader shader = Shader.Find("Standard");
            owned = shader ? new Material(shader) : new Material(PerkFx.LineMaterial());
            owned.color = color;
            if (shader) owned.SetFloat("_Glossiness", tar ? .92f : .14f);
            return owned;
        }

        internal void Press(SnowTracks snow)
        {
            for (int i = 0; i < points.Length; i++)
            {
                if (!snow.Packed[i]) continue;
                points[i].y = SnowTracks.PackedHeight;
            }
            mesh.vertices = points;
            mesh.RecalculateNormals();
        }

        private void Update()
        {
            if (!tar || !mesh || Time.time < rippleAt) return;
            float t = Time.time;
            rippleAt = t + .08f;
            for (int i = 0; i < points.Length; i++)
                points[i].y = TarLevel + .025f * Mathf.Sin(t * 2 + points[i].x) * Mathf.Cos(t + points[i].z * 1.5f);
            mesh.vertices = points;
            mesh.RecalculateNormals();
        }

        private void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (owned) Destroy(owned);
        }
    }
}
