using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    internal sealed partial class GauntletArt
    {
        // Keep the player, inventory, input, attack events, collision and network identity.
        // Clone under an inactive parent and strip components BEFORE activating the visual.
        private sealed partial class Disguise
        {
            private GameObject body;
            private Animator animator;
            private readonly HashSet<int> floats = new();
            private readonly List<int> swings = new();
            private readonly List<Renderer> hidden = new();
            private readonly List<Renderer> parts = new();
            private int swing;
            private bool attacking, ground;
            private float next;
            private static readonly int Forward = Animator.StringToHash("forward_speed"),
                Side = Animator.StringToHash("sideway_speed"), Ground = Animator.StringToHash("onGround");

            public Disguise(Character c)
            {
                var troll = ZNetScene.instance ? ZNetScene.instance.GetPrefab("Troll") : null;
                if (!troll || !c.m_visual) return;
                body = new GameObject("TrollHeim • skin");
                body.SetActive(false);
                body.transform.SetParent(c.transform, false);
                try
                {
                    var copy = Instantiate(troll, body.transform, false);
                    // Read the render setup and hand socket before Strip removes their components.
                    bool starred = TwoStars(copy);
                    bool carrying = AttachLog(copy);
                    Polymorph.Strip(copy);
                    if (copy.GetComponentInChildren<MonoBehaviour>(true) || copy.GetComponentInChildren<Collider>(true))
                    {
                        Restore();
                        return;
                    }
                    copy.transform.localPosition = Vector3.zero;
                    copy.transform.localRotation = Quaternion.identity;
                    var original = troll.GetComponent<Character>();
                    float height = original && original.m_collider ? original.m_collider.height : 5;
                    copy.transform.localScale = Vector3.one * Mathf.Clamp(2.35f / height, .36f, .8f);
                    copy.SetActive(true);
                    animator = copy.GetComponentInChildren<Animator>(true);
                    if (!animator || !animator.runtimeAnimatorController || !copy.GetComponentInChildren<SkinnedMeshRenderer>(true)) { Restore(); return; }
                    animator.fireEvents = false;
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    body.SetActive(true);
                    foreach (var p in animator.parameters)
                    {
                        if (p.type == AnimatorControllerParameterType.Float) floats.Add(p.nameHash);
                        if (p.type == AnimatorControllerParameterType.Bool && p.nameHash == Ground) ground = true;
                        if (p.type == AnimatorControllerParameterType.Trigger && IsLogSwing(p.name))
                            swings.Add(p.nameHash);
                    }
                    Jotunn.Logger.LogInfo($"TrollHeim appearance: two stars={starred}, log={carrying}, swing triggers={swings.Count}.");
                }
                catch (System.Exception ex)
                {
                    Restore();
                    Jotunn.Logger.LogWarning("TrollHeim kept the enlarged player model: " + ex.Message);
                }
            }

            public void Animate(Character c)
            {
                if (!body || !animator || !c.m_visual)
                {
                    if (hidden.Count > 0) Restore();
                    return;
                }
                if (Time.time >= next)
                {
                    next = Time.time + .12f;
                    c.m_visual.GetComponentsInChildren(true, parts);
                    foreach (var r in parts)
                    {
                        if (!r || r.forceRenderingOff) continue;
                        r.forceRenderingOff = true;
                        hidden.Add(r);
                    }
                }
                Vector3 v = c.transform.InverseTransformDirection(c.GetVelocity());
                if (floats.Contains(Forward)) animator.SetFloat(Forward, v.z);
                if (floats.Contains(Side)) animator.SetFloat(Side, v.x);
                if (ground) animator.SetBool(Ground, c.IsOnGround());
                bool hit = c.InAttack();
                if (hit && !attacking && swings.Count > 0)
                {
                    animator.speed = 1.8f;
                    animator.SetTrigger(swings[swing++ % swings.Count]);
                }
                if (!hit) animator.speed = 1;
                attacking = hit;
                body.transform.localRotation = Quaternion.Euler(hit ? 9 : 0, hit ? -12 : 0, 0);
            }

            public void Restore()
            {
                foreach (Renderer r in hidden) if (r) r.forceRenderingOff = false;
                hidden.Clear();
                if (body) { body.SetActive(false); Destroy(body); }
                body = null;
            }
        }

        private static readonly Dictionary<Color32, Material> pigments = new();
        private static Material Pigment(Color color)
        {
            Color32 key = color;
            if (pigments.TryGetValue(key, out var existing) && existing) return existing;
            var mat = new Material(PerkFx.LineMaterial()) { color = color };
            return pigments[key] = mat;
        }

        private static void ReleaseMaterials()
        {
            foreach (var mat in pigments.Values) if (mat) Destroy(mat);
            pigments.Clear();
        }

        // LevelEffects derives a shared material for each species and star level from
        // the current renderer. Let it see the real coat, even during a mid-run upgrade.
        // LateUpdate then dresses the new level before the frame is rendered.
        [HarmonyPatch(typeof(LevelEffects), nameof(LevelEffects.SetupLevelVisualization))]
        private static class BeforeStarAppearance
        {
            private static void Prefix(LevelEffects __instance)
            {
                var creature = __instance.m_character;
                if (instance && creature && instance.actors.TryGetValue(creature, out var actor))
                    actor.Clothes.RemoveTint();
            }
        }

        // Substitute only visual materials and restore only slots we still own.
        private sealed class Costume
        {
            private static readonly Color Spirit = new(.06f, 1f, .66f, .50f);
            private static readonly Color CompanionSpirit = Shade(Spirit, .70f);
            private readonly Dictionary<Renderer, Material[]> originals = new();
            private Material tint;
            private Mesh echo;
            private SkinnedMeshRenderer source;
            private Matrix4x4 pose;
            private float echoEnd;

            public void Update(Actor a, float time)
            {
                Character c = a.Who;
                if (!c.m_visual || !PerkFx.LineMaterial()) return;
                bool saved = (a.Look & ArtState.Saved) != 0;
                bool stone = (a.Traits & MonsterTrait.Unstoppable) != 0;
                // One skinned body, one material per slot. The original fur never draws
                // underneath the ghost, and Valheim still controls animation and LOD.
                Material wanted = saved ? Pigment(Fade(Gold, .47f)) :
                    a.Warrior > 0 ? Pigment(Fade(Ice, .58f)) :
                    a.Friendly ? Pigment(a.Companion ? CompanionSpirit : Spirit) :
                    stone ? Pigment(new Color(.21f, .24f, .29f)) : null;
                if (wanted != tint)
                {
                    RemoveTint();
                    tint = wanted;
                    if (tint)
                    {
                        foreach (var r in c.m_visual.GetComponentsInChildren<Renderer>(a.Friendly))
                        {
                            if (!(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;
                            var old = r.sharedMaterials;
                            originals.Add(r, old);
                            var next = new Material[old.Length];
                            for (int i = 0; i < next.Length; i++) next[i] = tint;
                            r.sharedMaterials = next;
                        }
                    }
                }

                bool rage = (a.Look & ArtState.Rage) != 0 && a.Attacking;
                bool fast = (a.Traits & MonsterTrait.Fast) != 0 && c.GetVelocity().sqrMagnitude > 5;
                if ((rage || fast) && time >= a.Echo && (c.transform.position - instance.eye).sqrMagnitude < 900)
                {
                    a.Echo = time + .19f;
                    if (!source) source = c.m_visual.GetComponentInChildren<SkinnedMeshRenderer>();
                    if (source && source.sharedMesh && source.sharedMesh.vertexCount < 20000)
                    {
                        if (!echo) echo = new Mesh { name = "Gauntlet afterimage" };
                        source.BakeMesh(echo);
                        pose = source.transform.localToWorldMatrix;
                        echoEnd = time + .18f;
                    }
                }
                if (echo && echoEnd > time)
                {
                    Material trail = Pigment(Fade((a.Look & ArtState.Rage) != 0 ? Blood : Ice, echoEnd - time > .08f ? .23f : .11f));
                    for (int i = 0; i < echo.subMeshCount; i++) Graphics.DrawMesh(echo, pose, trail, 0, null, i, null, false, false);
                }
            }

            public void RemoveTint()
            {
                foreach (var pair in originals)
                {
                    if (!pair.Key) continue;
                    var current = pair.Key.sharedMaterials;
                    for (int i = 0; i < current.Length && i < pair.Value.Length; i++)
                        if (current[i] == tint) current[i] = pair.Value[i];
                    pair.Key.sharedMaterials = current;
                }
                originals.Clear();
                tint = null;
            }

            public void Restore()
            {
                RemoveTint();
                if (echo) Destroy(echo);
                echo = null;
            }
        }
    }
}
