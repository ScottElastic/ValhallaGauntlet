using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// What the traps look like, on every game: copies of the game's own pieces with everything but
    /// their looks taken out (no colliders, no network, no damage or warmth of their own), so they're
    /// only pictures, and <see cref="TrapEffects"/> does the hurting. A spike strip is a row of
    /// sharpened stakes, a fire vent an iron fire pit whose fire smoulders, then flares, a
    /// sweeping log a log turning on a post, and a lava pool an Ashlands surface in a
    /// ring of stone, bubbling and glowing. They aren't networked: every game builds its own from
    /// what the host says. If a piece is missing, plain shapes stand in. Only a sweeping log's post is
    /// solid: you go round it.
    /// </summary>
    internal static class TrapModels
    {
        private static readonly string[] StakesTemplates = { "piece_sharpstakes", "piece_dvergr_sharpstakes" };
        private static readonly string[] LogTemplates = { "wood_pole_log_4", "wood_pole_log", "wood_pole2" };
        private static readonly string[] PostTemplates = { "wood_pole_log", "wood_pole2" };
        private static readonly string[] VentTemplates = { "fire_pit_iron", "fire_pit", "piece_brazierfloor01" };
        private const string StoneTemplate = "stone_wall_1x1";

        /// <summary>Keep the forge material as a fallback for unsupported terrain shaders.</summary>
        private const string LavaTemplate = "blackforge";
        private static readonly string[] BubbleTemplates = { "fx_lavabubbling" };
        private const string FireName = "trap_fire";

        /// <summary>A fire vent's pit, across.</summary>
        private const float VentWidth = 2.4f;

        /// <summary>A sweeping log's post: as tall as this, and this thick.</summary>
        private const float PostHeight = 1.2f;
        private const float PostWidth = 0.4f;

        /// <summary>A fire vent's fire while it warns, and while it flames, against its usual size.</summary>
        private static readonly Vector3 WarningScale = new Vector3(0.35f, 0.35f, 0.35f);
        private static readonly Vector3 FlameScale = new Vector3(1.3f, 2.2f, 1.3f);

        /// <summary>Inactive, so nothing under it wakes up: the templates.</summary>
        private static GameObject holder;

        private static Template stakes, log, post, vent, cube, cylinder, bubbles, splash;
        private static Template gate, barrel, torch, wall, floor, oath, brazier;
        private static Material basalt;

        /// <summary>The black forge's lava, and the copy of it a pool wears; null if there's no black forge.</summary>
        private static Material lavaMaterial, poolMaterial;

        private sealed class Template
        {
            public GameObject Prefab;

            /// <summary>Its looks' box, in its own space.</summary>
            public Bounds Bounds;
        }

        public static void Register() => PrefabManager.OnVanillaPrefabsAvailable += Create;

        private static void Create()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            holder = new GameObject("ValhallaGauntlet_TrapModels");
            holder.SetActive(false);
            Object.DontDestroyOnLoad(holder);

            Material stone = StoneMaterial();
            cube = Primitive(PrimitiveType.Cube, stone, new Vector3(1f, 1f, 1f));
            cylinder = Primitive(PrimitiveType.Cylinder, stone, new Vector3(1f, 2f, 1f));

            gate = Copy("gate", new[] { Arena.ArenaLayout.Portal });
            barrel = Copy("barrel", new[] { Arena.ArenaLayout.Barrel });
            wall = Copy("vault", new[] { Arena.ArenaLayout.Wall });
            floor = Copy("paving", new[] { Arena.ArenaLayout.Floor });
            torch = Copy("sconce", new[] { Arena.ArenaLayout.Torch }, GatherFire);
            oath = BloodPlatform();
            brazier = Copy("relay", new[] { "piece_brazierfloor01", "fire_pit" }, GatherFire);

            stakes = Copy("stakes", StakesTemplates);
            log = Copy("log", LogTemplates);
            post = Copy("post", PostTemplates);
            vent = Copy("vent", VentTemplates, GatherFire);
            bubbles = Copy("bubbles", BubbleTemplates, LoopParticles);
            splash = Copy("splash", new[] { "fx_lavasplash_small" }, PrepareSplash);
            GameObject rock = PrefabManager.Instance.GetPrefab("lavarock_ashlands1");
            MeshRenderer basaltRenderer = rock ? rock.GetComponentInChildren<MeshRenderer>(true) : null;
            basalt = basaltRenderer ? basaltRenderer.sharedMaterial : stone;
            lavaMaterial = LavaMaterial();

            var missing = new List<string>();
            if (stakes == null) missing.Add("stakes");
            if (log == null) missing.Add("log");
            if (post == null) missing.Add("post");
            if (vent == null) missing.Add("fire pit");
            if (bubbles == null) missing.Add("lava bubbles");
            if (splash == null) missing.Add("small lava splash");
            if (missing.Count > 0)
                Jotunn.Logger.LogWarning($"No {string.Join(", ", missing.ToArray())} for trap visuals. Missing effects are skipped and simple shapes stand in for missing models.");
        }

        // ---- Templates

        /// <summary>A copy of the first of <paramref name="names"/> the game has, with only its looks left.</summary>
        private static Template Copy(string name, string[] names, Action<GameObject> prepare = null)
        {
            foreach (string candidate in names)
            {
                GameObject prefab = PrefabManager.Instance.GetPrefab(candidate);
                if (!prefab) continue;

                GameObject copy = Object.Instantiate(prefab, holder.transform, false);
                copy.name = $"trap_{name}";
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.identity;
                copy.transform.localScale = Vector3.one;
                prepare?.Invoke(copy);
                Strip(copy);
                return new Template { Prefab = copy, Bounds = LocalBounds(copy) };
            }

            return null;
        }

        private static Template Primitive(PrimitiveType type, Material material, Vector3 size)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = $"trap_{type}";
            shape.transform.SetParent(holder.transform, false);
            Collider collider = shape.GetComponent<Collider>();
            if (collider) Object.DestroyImmediate(collider);
            Renderer renderer = shape.GetComponent<Renderer>();
            if (renderer && material) renderer.sharedMaterial = material;
            return new Template { Prefab = shape, Bounds = new Bounds(Vector3.zero, size) };
        }

        /// <summary>The arena's stone, for the plain shapes.</summary>
        private static Material StoneMaterial()
        {
            GameObject wall = PrefabManager.Instance.GetPrefab(StoneTemplate);
            Renderer renderer = wall ? wall.GetComponentInChildren<MeshRenderer>(true) : null;
            return renderer ? renderer.sharedMaterial : null;
        }

        /// <summary>The lava in the black forge: the first of its materials named for lava, or null.</summary>
        private static Material LavaMaterial()
        {
            GameObject forge = PrefabManager.Instance.GetPrefab(LavaTemplate);
            if (!forge) return null;
            foreach (Renderer renderer in forge.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material && material.name.IndexOf("lava", StringComparison.OrdinalIgnoreCase) >= 0) return material;
                }
            }

            return null;
        }

        /// <summary>The forge's lava for a pool, its texture tiled for the size, or null.</summary>
        internal static Material PoolMaterial()
        {
            if (poolMaterial || !lavaMaterial) return poolMaterial;
            poolMaterial = new Material(lavaMaterial) { name = "trap_lava" };
            if (poolMaterial.HasProperty("_MainTex")) poolMaterial.mainTextureScale = Vector2.one * 2f;
            return poolMaterial;
        }

        /// <summary>Bubbling that goes on as long as the pool is there.</summary>
        private static void LoopParticles(GameObject effect)
        {
            foreach (ParticleSystem particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particles.main;
                main.loop = true;
                main.playOnAwake = true;
            }
        }

        /// <summary>
        /// A fire pit's fire (what it shows while it burns) gathered under one <see cref="FireName"/>
        /// object, which the vent turns on, off and up. Its wood goes: a vent has none.
        /// </summary>
        private static void GatherFire(GameObject pit)
        {
            var fire = new GameObject(FireName);
            fire.transform.SetParent(pit.transform, false);

            Fireplace fireplace = pit.GetComponentInChildren<Fireplace>(true);
            if (fireplace)
            {
                var parts = new List<GameObject>();
                if (fireplace.m_enabledObject) parts.Add(fireplace.m_enabledObject);
                GameObject quality = fireplace.m_enabledObjectHigh ? fireplace.m_enabledObjectHigh : fireplace.m_enabledObjectLow;
                if (quality && !parts.Contains(quality)) parts.Add(quality);
                if (fireplace.m_enabledObjectHigh && fireplace.m_enabledObjectLow && fireplace.m_enabledObjectLow != quality)
                    fireplace.m_enabledObjectLow.SetActive(false);

                foreach (GameObject part in parts)
                {
                    if (parts.Exists(other => other != part && part.transform.IsChildOf(other.transform)))
                    {
                        part.SetActive(true);
                        continue;
                    }

                    part.transform.SetParent(fire.transform, true);
                    part.SetActive(true);
                }

                if (fireplace.m_fullObject) fireplace.m_fullObject.SetActive(false);
                if (fireplace.m_halfObject) fireplace.m_halfObject.SetActive(false);
                if (fireplace.m_emptyObject) fireplace.m_emptyObject.SetActive(true);
            }

            // So the fire grows and shrinks with the object it's under.
            foreach (ParticleSystem particles in fire.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = particles.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }

            fire.SetActive(false);
        }

        /// <summary>Whether a component is part of the looks: kept.</summary>
        private static bool Looks(Component c) =>
            c is Transform || c is MeshFilter || c is Renderer || c is LODGroup || c is ParticleSystem || c is Light ||
            c is AudioSource || c is LightFlicker || c is LightLod || c is ZSFX;

        private static bool Network(Component c) => c is ZNetView || c is ZSyncTransform;

        /// <summary>
        /// Takes out everything but the looks: the piece's behaviour (its damage, warmth, smoke),
        /// then its physics, then its network parts, in that order, as each may need the next.
        /// </summary>
        private static void Strip(GameObject root)
        {
            DestroyAll(root, c => c is MonoBehaviour && !Looks(c) && !Network(c));
            DestroyAll(root, c => c is Joint);
            DestroyAll(root, c => !Looks(c) && !Network(c) && !(c is Rigidbody));
            DestroyAll(root, c => c is Rigidbody);
            DestroyAll(root, c => c is ZSyncTransform);
            DestroyAll(root, c => c is ZNetView);
        }

        private static void DestroyAll(GameObject root, Func<Component, bool> doomed)
        {
            // Backwards: a component that needs another comes after it.
            Component[] all = root.GetComponentsInChildren<Component>(true);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                if (all[i] && doomed(all[i])) Object.DestroyImmediate(all[i]);
            }
        }

        /// <summary>The box round what a template shows, in its own space (its fire not counted).</summary>
        private static Bounds LocalBounds(GameObject root)
        {
            bool any = false;
            var bounds = new Bounds();
            Matrix4x4 toRoot = root.transform.worldToLocalMatrix;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh || !Shown(root.transform, filter.transform)) continue;
                Matrix4x4 m = toRoot * filter.transform.localToWorldMatrix;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 local = mesh.center + Vector3.Scale(mesh.extents,
                        new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f));
                    Vector3 point = m.MultiplyPoint3x4(local);
                    if (!any) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    any = true;
                }
            }

            return any ? bounds : new Bounds(Vector3.zero, Vector3.one);
        }

        /// <summary>Shown when it's built: on, as is everything between it and the root, and not the fire.</summary>
        private static bool Shown(Transform root, Transform t)
        {
            for (; t && t != root; t = t.parent)
            {
                if (!t.gameObject.activeSelf || t.name == FireName) return false;
            }

            return true;
        }

        // Temporary dungeon scenery uses the same stripped models as traps. No fuel,
        // smoke, storage, portal links, structural damage or saved pieces.
        internal static GameObject Scenery(string piece, Transform parent, Vector3 point, float yaw = 0)
        {
            Template model = piece switch
            {
                Arena.ArenaLayout.Portal => gate,
                Arena.ArenaLayout.Barrel => barrel,
                Arena.ArenaLayout.Torch => torch,
                Arena.ArenaLayout.Wall => wall,
                _ => floor
            };
            if (model == null) return null;
            GameObject copy = Object.Instantiate(model.Prefab, parent, false);
            copy.transform.localPosition = point;
            copy.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (model == torch)
            {
                Transform fire = copy.transform.Find(FireName);
                if (fire) fire.gameObject.SetActive(true);
            }
            copy.SetActive(true);
            return copy;
        }

        private static Template BloodPlatform()
        {
            // Prefer the altar accepting blood, even when the two boss room
            // variants have different names or the game is localized.
            string[] candidates = { "offeraltar_FrozenKing_bossroom", "offeraltar_FrozenKing" };
            foreach (var name in candidates)
            {
                var prefab = PrefabManager.Instance.GetPrefab(name);
                var bowl = prefab ? prefab.GetComponentInChildren<OfferingBowl>(true) : null;
                if (!bowl || !bowl.m_bossItem ||
                    bowl.m_bossItem.name.IndexOf("blood", StringComparison.OrdinalIgnoreCase) < 0) continue;
                Jotunn.Logger.LogInfo($"Blood Oath uses {name} ({bowl.m_bossItem.name}).");
                return Copy("oath", new[] { name });
            }
            return Copy("oath", candidates);
        }

        internal static void OathStone(Transform parent)
        {
            // Only a stripped visual. The real offering script would summon a boss.
            Place(oath ?? cylinder, parent, Vector3.up * .08f, new Vector3(6, .24f, 6), true);
        }

        internal static GameObject RelayFlame(Transform parent, Vector3 at)
        {
            if (brazier == null) return Scenery(Arena.ArenaLayout.Torch, parent, at);
            var copy = Place(brazier, parent, at + Vector3.up * .5f, new Vector3(1.3f, 1, 1.3f), true);
            var fire = copy.transform.Find(FireName);
            return fire ? fire.gameObject : copy;
        }

        // ---- Building

        /// <summary>This game's model of a trap, on the floor where the host put it, facing out from the middle.</summary>
        public static void Build(LiveTrap trap)
        {
            var root = new GameObject($"ValhallaGauntlet_Trap_{trap.Kind}_{trap.Slot}");
            root.transform.SetPositionAndRotation(trap.Position, Quaternion.Euler(0f, trap.Yaw, 0f));
            trap.Model = root;
            switch (trap.Kind)
            {
                case TrapKind.Spikes:
                    BuildSpikes(root.transform);
                    break;
                case TrapKind.FireVent:
                    BuildVent(trap, root.transform);
                    break;
                case TrapKind.Lava:
                    if (ZNet.instance && ZNet.instance.IsDedicated()) break;
                    trap.Lava = LavaSurface.Build(root.transform, false, TrapPlan.LavaRadius, trap.Slot);
                    if (!trap.Lava) BuildFallbackPool(root.transform);
                    break;
                default:
                    BuildSweeper(trap, root.transform);
                    break;
            }

            ShowVent(trap, VentState.Idle);
        }

        public static void Destroy(LiveTrap trap)
        {
            if (trap.Model) Object.Destroy(trap.Model);
            trap.Model = null;
            trap.Lava = null;
            trap.Beam = null;
            trap.Fire = null;
        }

        /// <summary>Stakes in a row across the path (the model's x), low enough to jump.</summary>
        private static void BuildSpikes(Transform root)
        {
            const float length = TrapPlan.StripLength;
            if (stakes != null)
            {
                Vector3 size = stakes.Bounds.size;
                float width = Mathf.Max(0.5f, Mathf.Max(size.x, size.z));
                int count = Mathf.Clamp(Mathf.RoundToInt(length / width), 1, 8);
                float tile = length / count;
                for (int i = 0; i < count; i++)
                {
                    var centre = new Vector3(-length / 2f + tile * (i + 0.5f), TrapPlan.SpikeHeight / 2f, 0f);
                    Place(stakes, root, centre, new Vector3(tile, TrapPlan.SpikeHeight, TrapPlan.StripDepth), keepUp: true);
                }

                return;
            }

            // Plain shapes: a board with a row of posts sticking up out of it.
            Place(cube, root, new Vector3(0f, 0.05f, 0f), new Vector3(length, 0.1f, TrapPlan.StripDepth), keepUp: true);
            for (int i = 0; i < 12; i++)
            {
                var centre = new Vector3(-length / 2f + length * (i + 0.5f) / 12f, TrapPlan.SpikeHeight / 2f, (i % 2 == 0 ? -0.25f : 0.25f));
                Place(cylinder, root, centre, new Vector3(0.08f, TrapPlan.SpikeHeight, 0.08f), keepUp: true);
            }
        }

        /// <summary>A fire pit, its fire off until the vent warns.</summary>
        private static void BuildVent(LiveTrap trap, Transform root)
        {
            if (vent != null)
            {
                Bounds b = vent.Bounds;
                float scale = VentWidth / Mathf.Max(0.3f, Mathf.Max(b.size.x, b.size.z));
                GameObject pit = Object.Instantiate(vent.Prefab, root, false);
                pit.transform.localRotation = Quaternion.identity;
                pit.transform.localScale = Vector3.one * scale;
                pit.transform.localPosition = new Vector3(-b.center.x * scale, -b.min.y * scale, -b.center.z * scale);
                Transform fire = pit.transform.Find(FireName);
                trap.Fire = fire && fire.childCount > 0 ? fire.gameObject : null;
            }
            else
            {
                Place(cylinder, root, new Vector3(0f, 0.08f, 0f), new Vector3(VentWidth, 0.16f, VentWidth), keepUp: true);
            }

            if (!trap.Fire)
            {
                // Plain shapes: a glowing column for the fire.
                GameObject flame = Place(cylinder, root, new Vector3(0f, 0.6f, 0f), new Vector3(1f, 1.2f, 1f), keepUp: true);
                Renderer renderer = flame.GetComponent<Renderer>();
                if (renderer) renderer.material.color = new Color(1f, 0.45f, 0.1f);
                trap.Fire = flame;
            }

            trap.FireScale = trap.Fire.transform.localScale;
        }

        internal static Material RimMaterial() => basalt;

        private static void PrepareSplash(GameObject effect)
        {
            // Keep clones dormant until the first splash, including during the warning.
            effect.SetActive(false);
            foreach (ParticleSystem particle in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particle.main;
                main.loop = false;
                main.playOnAwake = true;
                main.stopAction = ParticleSystemStopAction.None;
            }
        }

        internal static GameObject SmallSplash(Transform parent)
        {
            if (splash == null) return null;
            var instance = Object.Instantiate(splash.Prefab, parent, false);
            instance.SetActive(false);
            return instance;
        }

        internal static void AddLavaBubbles(Transform parent, float radius, float y, bool floor)
        {
            if (bubbles == null) return;
            int count = floor ? 9 : 4;
            for (int i = 0; i < count; i++)
            {
                var effect = Object.Instantiate(bubbles.Prefab, parent, false);
                Vector3 offset = i == 0 ? Vector3.zero :
                    Quaternion.Euler(0, 360f * i / (count - 1), 0) * Vector3.forward * radius;
                effect.transform.localPosition = offset + Vector3.up * y;
                effect.SetActive(true);
            }
        }

        // Last resort if even constructing a custom mesh fails.
        private static void BuildFallbackPool(Transform root)
        {
            const float radius = TrapPlan.LavaRadius;
            Place(cylinder, root, new Vector3(0f, 0.04f, 0f), new Vector3(2f * radius + 0.5f, 0.08f, 2f * radius + 0.5f), keepUp: true);
            GameObject pool = Place(cylinder, root, new Vector3(0f, 0.06f, 0f), new Vector3(2f * radius, 0.08f, 2f * radius), keepUp: true);
            Renderer renderer = pool.GetComponent<Renderer>();
            if (renderer)
            {
                Material lava = PoolMaterial();
                if (lava) renderer.sharedMaterial = lava;
                else renderer.material.color = new Color(1f, 0.35f, 0.05f);
            }

            AddLavaBubbles(root, radius * .55f, .1f, false);

            var glow = new GameObject("lava_glow");
            glow.transform.SetParent(root, false);
            glow.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.45f, 0.15f);
            light.range = 2f * radius + 2f;
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
        }

        /// <summary>A post, and a log across it at <see cref="TrapPlan.BeamHeight"/>, reaching out both ways, that turns on it.</summary>
        private static void BuildSweeper(LiveTrap trap, Transform root)
        {
            Place(post ?? cylinder, root, new Vector3(0f, PostHeight / 2f, 0f), new Vector3(PostWidth, PostHeight, PostWidth), keepUp: true);

            // The post is solid: you go round it. The log isn't: it knocks you down instead.
            var solid = new GameObject("post_solid");
            int layer = LayerMask.NameToLayer("piece");
            if (layer >= 0) solid.layer = layer;
            solid.transform.SetParent(root, false);
            solid.transform.localPosition = new Vector3(0f, PostHeight / 2f, 0f);
            var capsule = solid.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.radius = PostWidth / 2f;
            capsule.height = PostHeight;

            var beam = new GameObject("beam").transform;
            beam.SetParent(root, false);
            beam.localPosition = new Vector3(0f, TrapPlan.BeamHeight, 0f);
            float reach = Mathf.Max(1f, trap.Size);
            Place(log ?? cylinder, beam, Vector3.zero,
                new Vector3(TrapPlan.BeamThickness, TrapPlan.BeamThickness, reach * 2f), keepUp: false);
            trap.Beam = beam;
        }

        /// <summary>
        /// A copy of a template filling a box (<paramref name="size"/>, centred on <paramref name="centre"/>,
        /// in the parent's space), turned so its longest side lies along the box's. With
        /// <paramref name="keepUp"/>, only turned about the up axis, so what stands up stays up.
        /// </summary>
        private static GameObject Place(Template template, Transform parent, Vector3 centre, Vector3 size, bool keepUp)
        {
            Bounds b = template.Bounds;
            int from = Longest(b.size, keepUp);
            int to = Longest(size, keepUp);
            Quaternion turn = Quaternion.FromToRotation(Axis(from), Axis(to));

            var scale = new Vector3();
            for (int i = 0; i < 3; i++)
            {
                Vector3 onto = turn * Axis(i);
                int j = Mathf.Abs(onto.x) > 0.5f ? 0 : Mathf.Abs(onto.y) > 0.5f ? 1 : 2;
                scale[i] = size[j] / Mathf.Max(0.01f, b.size[i]);
            }

            GameObject copy = Object.Instantiate(template.Prefab, parent, false);
            copy.SetActive(true);
            Transform t = copy.transform;
            t.localRotation = turn;
            t.localScale = scale;
            t.localPosition = centre - turn * Vector3.Scale(b.center, scale);
            return copy;
        }

        private static int Longest(Vector3 size, bool keepUp)
        {
            if (keepUp) return size.z > size.x ? 2 : 0;
            return size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
        }

        private static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

        // ---- Moving

        /// <summary>
        /// Moves a trap's model to where it is <paramref name="sinceArmed"/> seconds into the wave
        /// (negative: not armed): a log turns, a vent smoulders and flares.
        /// </summary>
        public static void Animate(LiveTrap trap, double sinceArmed)
        {
            if (trap.Lava) trap.Lava.Show(sinceArmed >= TrapPlan.GraceSeconds);
            if (trap.Beam) trap.Beam.localRotation = Quaternion.Euler(0f, TrapPlan.SweeperAngle(trap.Slot, sinceArmed), 0f);
            if (trap.Kind == TrapKind.FireVent) ShowVent(trap, TrapPlan.Vent(trap.Slot, sinceArmed));
        }

        private static void ShowVent(LiveTrap trap, VentState state)
        {
            if (!trap.Fire || trap.ShownVent == state) return;
            trap.ShownVent = state;
            trap.Fire.SetActive(state != VentState.Idle);
            trap.Fire.transform.localScale = Vector3.Scale(trap.FireScale, state == VentState.Flame ? FlameScale : WarningScale);
        }
    }
}
