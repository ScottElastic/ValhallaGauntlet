using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using ValhallaGauntlet.Bots;
using Object = UnityEngine.Object;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The Polymorph curse, on every game. Every <see cref="CurseEffects.PolymorphEvery"/> seconds
    /// each fighter in the arena (players and bots) turns into a neck, a chicken or a boar for
    /// <see cref="CurseEffects.PolymorphLength"/> seconds: their body is hidden and the animal's
    /// looks (the game's own creature, stripped to its looks and walking when they walk) are
    /// drawn in its place. While they're an animal they can't attack or block. Nothing is sent
    /// over the network: the clock is the one every game shares, and which animal each fighter
    /// becomes comes from their id and the round, so every game draws the same.
    /// </summary>
    internal class Polymorph : MonoBehaviour
    {
        /// <summary>The animals, with the game's names for them (the first the game has), their names and how big they're drawn.</summary>
        private static readonly (string[] Prefabs, string Name, float Scale)[] Animals =
        {
            (new[] { "Neck" }, "neck", 1.1f),
            (new[] { "Hen", "Chicken" }, "chicken", 1.6f),
            (new[] { "Boar" }, "boar", 1.1f),
        };

        /// <summary>A puff of smoke for the change, the first of these the game has.</summary>
        private static readonly string[] PoofNames = { "fx_ArtisanPress_Poof", "fx_summon_start", "vfx_Potion_stamina_medium" };

        private static readonly int ForwardSpeed = Animator.StringToHash("forward_speed");
        private static readonly int SidewaySpeed = Animator.StringToHash("sideway_speed");
        private static readonly int TurnSpeed = Animator.StringToHash("turn_speed");
        private static readonly int OnGround = Animator.StringToHash("onGround");
        private static readonly int InWater = Animator.StringToHash("inWater");

        private sealed class Animal
        {
            public GameObject Template;
            public EffectList Sound;
            public string Name;
            public float Scale;
        }

        private sealed class Changed
        {
            public Character Who;
            public GameObject Body;
            public Animator Animator;
            public HashSet<int> Parameters;
            public readonly List<Renderer> Hidden = new List<Renderer>();
            public int Round;
        }

        /// <summary>Inactive, so nothing under it wakes up: the animal templates.</summary>
        private static GameObject holder;

        private static Animal[] animals;
        private static GameObject poof;
        private static bool built;

        private static readonly Dictionary<Character, Changed> changed = new Dictionary<Character, Changed>();

        /// <summary>Whether a character is an animal just now, so can't fight.</summary>
        public static bool IsChanged(Character c) => c && changed.ContainsKey(c);

        private void Update()
        {
            bool on = CurseEffects.PolymorphNow(out float left, out int round);
            if (!on)
            {
                if (changed.Count > 0) RestoreAll();
                return;
            }

            var still = new HashSet<Character>();
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!Eligible(c)) continue;
                still.Add(c);
                if (changed.TryGetValue(c, out Changed was))
                {
                    if (was.Round == round) continue;
                    Restore(was, puff: false);
                }

                Change(c, round, left);
            }

            foreach (Changed c in changed.Values.ToList())
            {
                if (!c.Who || !still.Contains(c.Who)) Restore(c, puff: c.Who);
            }
        }

        private void LateUpdate()
        {
            foreach (Changed c in changed.Values)
            {
                if (!c.Who) continue;
                HideBody(c);
                Animate(c);
            }
        }

        /// <summary>A fighter in the arena (a player or a bot), alive, out of the armory.</summary>
        private static bool Eligible(Character c) =>
            c && !c.IsDead() && (c is Player || GauntletBot.IsBot(c)) && CurseEffects.InCursedArea(c.transform.position);

        // ---- Changing

        private static void Change(Character c, int round, float left)
        {
            if (!Build()) return;
            Animal animal = Pick(c.GetZDOID(), round);
            if (animal == null) return;

            GameObject body = Object.Instantiate(animal.Template, c.transform, false);
            body.name = $"Polymorph_{animal.Name}";
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            body.transform.localScale = Vector3.one * animal.Scale;
            body.SetActive(true);

            Animator animator = body.GetComponentInChildren<Animator>();
            HashSet<int> parameters = null;
            if (animator)
            {
                animator.fireEvents = false; // its event handlers were taken out with the rest
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                parameters = new HashSet<int>(animator.parameters.Select(p => p.nameHash));
            }

            var now = new Changed { Who = c, Body = body, Animator = animator, Parameters = parameters, Round = round };
            changed[c] = now;
            HideBody(now);

            Vector3 at = c.transform.position + Vector3.up * 0.6f;
            Puff(at);
            animal.Sound?.Create(at, Quaternion.identity, c.transform);

            if (c == Player.m_localPlayer)
            {
                c.Message(MessageHud.MessageType.Center,
                    $"POLYMORPH! You're a {animal.Name} for {Mathf.CeilToInt(left)} seconds: no attacking, no blocking. Run!");
            }
        }

        private static void Restore(Changed c, bool puff)
        {
            changed.Remove(c.Who);
            if (c.Body) Object.Destroy(c.Body);
            foreach (Renderer renderer in c.Hidden)
            {
                if (renderer) renderer.enabled = true;
            }

            if (puff && c.Who) Puff(c.Who.transform.position + Vector3.up * 0.6f);
        }

        private static void RestoreAll()
        {
            foreach (Changed c in changed.Values.ToList()) Restore(c, puff: c.Who);
            changed.Clear();
        }

        /// <summary>
        /// Hides the fighter's own body: everything drawn under their visual. Gear the game puts
        /// on them while they're an animal (a new weapon, say) is hidden too, and everything comes
        /// back when they change back.
        /// </summary>
        private static void HideBody(Changed c)
        {
            GameObject visual = c.Who.m_visual;
            if (!visual) return;
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                renderer.enabled = false;
                c.Hidden.Add(renderer);
            }
        }

        /// <summary>The animal walks when its fighter walks.</summary>
        private static void Animate(Changed c)
        {
            if (!c.Animator || c.Parameters == null) return;
            Vector3 velocity = c.Who.GetVelocity();
            Vector3 local = c.Who.transform.InverseTransformDirection(velocity);
            Set(c, ForwardSpeed, local.z);
            Set(c, SidewaySpeed, local.x);
            Set(c, TurnSpeed, 0f);
            if (c.Parameters.Contains(OnGround)) c.Animator.SetBool(OnGround, c.Who.IsOnGround());
            if (c.Parameters.Contains(InWater)) c.Animator.SetBool(InWater, false);
        }

        private static void Set(Changed c, int parameter, float value)
        {
            if (c.Parameters.Contains(parameter)) c.Animator.SetFloat(parameter, value);
        }

        /// <summary>Which animal a fighter becomes in a round: the same on every game.</summary>
        private static Animal Pick(ZDOID id, int round)
        {
            unchecked
            {
                uint x = (uint)id.UserID * 2654435761u ^ (uint)(id.UserID >> 32) * 2246822519u ^ id.ID * 3266489917u ^
                         (uint)round * 668265263u;
                x ^= x >> 15;
                x *= 2246822519u;
                x ^= x >> 13;
                int first = (int)(x % (uint)animals.Length);
                for (int i = 0; i < animals.Length; i++)
                {
                    Animal animal = animals[(first + i) % animals.Length];
                    if (animal != null) return animal;
                }
            }

            return null;
        }

        private static void Puff(Vector3 at)
        {
            if (!poof) return;
            GameObject smoke = Object.Instantiate(poof, at, Quaternion.identity);
            Object.Destroy(smoke, 4f);
        }

        // ---- The animals

        /// <summary>Makes the animal templates the first time they're needed. False if the game has none of them.</summary>
        private static bool Build()
        {
            if (built) return animals.Any(a => a != null);
            if (!ZNetScene.instance) return false;
            built = true;

            holder = new GameObject("ValhallaGauntlet_Polymorph");
            holder.SetActive(false);
            Object.DontDestroyOnLoad(holder);

            animals = new Animal[Animals.Length];
            var missing = new List<string>();
            for (int i = 0; i < Animals.Length; i++)
            {
                GameObject prefab = Animals[i].Prefabs.Select(Find).FirstOrDefault(p => p);
                if (!prefab)
                {
                    missing.Add(Animals[i].Name);
                    continue;
                }

                GameObject copy = Object.Instantiate(prefab, holder.transform, false);
                copy.name = $"polymorph_{Animals[i].Name}";
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.identity;
                copy.transform.localScale = Vector3.one;
                Strip(copy);

                BaseAI ai = prefab.GetComponent<BaseAI>();
                EffectList sound = ai ? ai.m_idleSound : null;
                animals[i] = new Animal
                {
                    Template = copy,
                    Sound = sound != null && sound.m_effectPrefabs != null && sound.m_effectPrefabs.Length > 0 ? sound : null,
                    Name = Animals[i].Name,
                    Scale = Animals[i].Scale,
                };
            }

            // A puff of smoke that's only a picture: nothing with a network part, which would
            // turn up on every game once per game.
            poof = PoofNames.Select(Find).FirstOrDefault(p => p && !p.GetComponentInChildren<ZNetView>(true));

            if (missing.Count > 0) Jotunn.Logger.LogWarning($"Polymorph: no {string.Join(", ", missing.ToArray())} to turn fighters into.");
            if (!poof) Jotunn.Logger.LogWarning("Polymorph: no puff of smoke found; the change has none.");
            return animals.Any(a => a != null);
        }

        private static GameObject Find(string name)
        {
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(name) : null;
            return prefab ? prefab : PrefabManager.Instance.GetPrefab(name);
        }

        /// <summary>
        /// Takes out everything but the looks and the animator: the creature's behaviour (its AI,
        /// its character), its physics, then its network parts, in that order, as each may need the next.
        /// </summary>
        internal static void Strip(GameObject root)
        {
            DestroyAll(root, c => c is MonoBehaviour && !Network(c));
            DestroyAll(root, c => c is Joint);
            DestroyAll(root, c => !Looks(c) && !Network(c) && !(c is Rigidbody));
            DestroyAll(root, c => c is Rigidbody);
            DestroyAll(root, c => c is ZSyncTransform);
            DestroyAll(root, c => c is ZNetView);
        }

        private static bool Looks(Component c) =>
            c is Transform || c is MeshFilter || c is Renderer || c is LODGroup || c is Animator || c is ParticleSystem;

        private static bool Network(Component c) => c is ZNetView || c is ZSyncTransform;

        private static void DestroyAll(GameObject root, Func<Component, bool> doomed)
        {
            // Backwards: a component that needs another comes after it.
            Component[] all = root.GetComponentsInChildren<Component>(true);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                if (all[i] && doomed(all[i])) Object.DestroyImmediate(all[i]);
            }
        }

        // ---- No fighting as an animal

        // Found at run time, through the base classes, as either may be declared on Character or Humanoid.

        [HarmonyPatch]
        private static class NoAttacking
        {
            private static MethodBase TargetMethod() => AccessTools.Method(typeof(Humanoid), nameof(Humanoid.StartAttack));

            private static bool Prefix(Character __instance, ref bool __result)
            {
                if (!IsChanged(__instance)) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch]
        private static class NoBlocking
        {
            private static MethodBase TargetMethod() => AccessTools.Method(typeof(Humanoid), nameof(Humanoid.BlockAttack));

            private static bool Prefix(Character __instance, ref bool __result)
            {
                if (!IsChanged(__instance)) return true;
                __result = false;
                return false;
            }
        }
    }
}
