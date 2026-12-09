using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    internal enum PerkFxKind
    {
        /// <summary>Chain Lightning: an arc from one point to the other.</summary>
        Arc,

        /// <summary>Corpse Blast: an explosion.</summary>
        Blast,

        /// <summary>Shield Slam: a shock ring, <c>b.x</c> metres across.</summary>
        Slam,

        /// <summary>Loki's Trick: a monster turned.</summary>
        Charm,

        /// <summary>Undying: a fighter who should have died.</summary>
        Undying,

        /// <summary>Battle Cry: a fighter who heard it.</summary>
        BattleCry,
        Polymorph,
    }

    /// <summary>
    /// What the rarer perks look like, on every game near them. Most of it is borrowed from the
    /// game (the Staff of Embers' blast, a boar's taming hearts, the Forsaken powers' bursts), looked
    /// up by name; anything this version of the game doesn't have is skipped, with a note in the log,
    /// and drawn lines stand in where they can.
    /// </summary>
    internal class PerkFx : MonoBehaviour
    {
        private const string FxRpc = "ValhallaGauntlet_PerkFx";

        /// <summary>Further than this from the player, there's nothing to see.</summary>
        private const float SeenFrom = 90f;

        private static PerkFx instance;
        private static Material lineMaterial;
        private static bool lineSearched;
        private static readonly Dictionary<PerkFxKind, EffectList> borrowed = new Dictionary<PerkFxKind, EffectList>();
        private static readonly HashSet<PerkFxKind> searched = new HashSet<PerkFxKind>();

        private void Awake()
        {
            instance = this;
        }

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<int, Vector3, Vector3>(FxRpc, (sender, kind, a, b) => Show((PerkFxKind)kind, a, b));
        }

        /// <summary>Shows it here and on every other game.</summary>
        public static void Broadcast(PerkFxKind kind, Vector3 a, Vector3 b = default)
        {
            if (ZRoutedRpc.instance == null)
            {
                Show(kind, a, b);
                return;
            }

            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, FxRpc, (int)kind, a, b);
        }

        /// <summary>Shows it on this game only.</summary>
        public static void Show(PerkFxKind kind, Vector3 a, Vector3 b = default)
        {
            Player player = Player.m_localPlayer;
            Vector3 from = player ? player.transform.position : (GameCamera.instance ? GameCamera.instance.transform.position : a);
            if (Vector3.Distance(from, a) > SeenFrom) return;

            switch (kind)
            {
                case PerkFxKind.Polymorph:
                    Ring(a, 2.5f, new Color(0.8f, 0.35f, 1f), 0.5f);
                    break;
                case PerkFxKind.Arc:
                    Bolt(a, b);
                    break;
                case PerkFxKind.Blast:
                    if (!Borrowed(kind, a)) Ring(a, GauntletPerks.CorpseBlastRadius * 2f, new Color(1f, 0.45f, 0.1f), 0.35f);
                    break;
                case PerkFxKind.Slam:
                    Borrowed(kind, a);
                    Ring(a, Mathf.Max(1f, b.x), new Color(0.85f, 0.85f, 1f), 0.3f);
                    break;
                case PerkFxKind.Charm:
                    if (!Borrowed(kind, a)) Ring(a, 2f, new Color(0.3f, 1f, 0.45f), 0.5f);
                    break;
                case PerkFxKind.Undying:
                    Borrowed(kind, a);
                    Ring(a, 3f, new Color(1f, 0.8f, 0.25f), 0.6f);
                    break;
                case PerkFxKind.BattleCry:
                    if (!Borrowed(kind, a)) Ring(a, 2.5f, new Color(1f, 0.3f, 0.2f), 0.4f);
                    break;
            }
        }

        // ---- Borrowed from the game

        private static bool Borrowed(PerkFxKind kind, Vector3 at)
        {
            EffectList effects = Find(kind);
            if (effects == null || effects.m_effectPrefabs == null || effects.m_effectPrefabs.Length == 0) return false;
            effects.Create(at, Quaternion.identity);
            return true;
        }

        private static EffectList Find(PerkFxKind kind)
        {
            if (borrowed.TryGetValue(kind, out EffectList found)) return found;
            if (!ZNetScene.instance || !ObjectDB.instance || !searched.Add(kind)) return null;

            EffectList effects = kind switch
            {
                PerkFxKind.Blast => ProjectileHit("StaffFireball"),
                PerkFxKind.Slam => ItemEffects("SledgeStagbreaker"),
                PerkFxKind.Charm => TamedHearts("Boar") ?? TamedHearts("Wolf"),
                PerkFxKind.Undying => PowerBurst("GP_Bonemass") ?? PowerBurst("GP_Moder"),
                PerkFxKind.BattleCry => PowerBurst("GP_Eikthyr"),
                _ => null,
            };

            if (effects == null || effects.m_effectPrefabs == null || effects.m_effectPrefabs.Length == 0)
            {
                Jotunn.Logger.LogInfo($"No game effect found for the perk effect {kind}: it's drawn instead.");
                return null;
            }

            borrowed[kind] = effects;
            return effects;
        }

        /// <summary>The hit of what an item shoots: the Staff of Embers' fireball going off.</summary>
        private static EffectList ProjectileHit(string item)
        {
            GameObject prefab = ObjectDB.instance.GetItemPrefab(item);
            ItemDrop drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
            GameObject shot = drop ? drop.m_itemData.m_shared.m_attack?.m_attackProjectile : null;
            Projectile projectile = shot ? shot.GetComponent<Projectile>() : null;
            return projectile ? NotEmpty(projectile.m_hitEffects) : null;
        }

        /// <summary>The thump of an item's hit on the ground: the Stagbreaker's slam.</summary>
        private static EffectList ItemEffects(string item)
        {
            GameObject prefab = ObjectDB.instance.GetItemPrefab(item);
            ItemDrop drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
            if (!drop) return null;
            ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
            return NotEmpty(shared.m_hitTerrainEffect) ?? NotEmpty(shared.m_triggerEffect) ?? NotEmpty(shared.m_hitEffect);
        }

        private static EffectList TamedHearts(string creature)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(creature);
            Tameable tameable = prefab ? prefab.GetComponent<Tameable>() : null;
            return tameable ? NotEmpty(tameable.m_tamedEffect) : null;
        }

        /// <summary>The burst a Forsaken power starts with.</summary>
        private static EffectList PowerBurst(string power)
        {
            StatusEffect se = ObjectDB.instance.GetStatusEffect(power.GetStableHashCode());
            return se ? NotEmpty(se.m_startEffects) : null;
        }

        private static EffectList NotEmpty(EffectList effects) =>
            effects != null && effects.m_effectPrefabs != null && effects.m_effectPrefabs.Length > 0 ? effects : null;

        // ---- Drawn

        /// <summary>A jagged bolt of light from one point to another, gone in a blink.</summary>
        private static void Bolt(Vector3 from, Vector3 to)
        {
            LineRenderer line = MakeLine("GauntletArc", new Color(0.65f, 0.85f, 1f), 0.09f);
            if (!line) return;

            const int points = 9;
            line.positionCount = points;
            Vector3 along = to - from;
            Vector3 side = Vector3.Cross(along.normalized, Vector3.up);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            for (int i = 0; i < points; i++)
            {
                float t = i / (points - 1f);
                Vector3 p = from + along * t;
                if (i > 0 && i < points - 1)
                {
                    p += side * Random.Range(-0.35f, 0.35f) + Vector3.up * Random.Range(-0.3f, 0.3f);
                }

                line.SetPosition(i, p);
            }

            Flash(to, new Color(0.6f, 0.8f, 1f), 0.25f);
            Fade(line, 0.25f);
        }

        /// <summary>A ring on the ground, spreading out to <paramref name="diameter"/> and fading.</summary>
        private static void Ring(Vector3 at, float diameter, Color color, float seconds)
        {
            LineRenderer line = MakeLine("GauntletRing", color, 0.12f);
            if (!line || !instance) return;
            line.loop = true;
            line.positionCount = 32;
            instance.StartCoroutine(Spread(line, at + Vector3.up * 0.15f, diameter / 2f, seconds));
            Flash(at + Vector3.up, color, seconds);
        }

        private static IEnumerator Spread(LineRenderer line, Vector3 at, float radius, float seconds)
        {
            float t = 0f;
            Color start = line.startColor;
            while (line && t < seconds)
            {
                float r = Mathf.Lerp(0.3f, radius, t / seconds);
                for (int i = 0; i < line.positionCount; i++)
                {
                    float a = i / (float)line.positionCount * Mathf.PI * 2f;
                    line.SetPosition(i, at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                }

                Color c = start;
                c.a = 1f - t / seconds;
                line.startColor = line.endColor = c;
                t += Time.deltaTime;
                yield return null;
            }

            if (line) Destroy(line.gameObject);
        }

        private static void Flash(Vector3 at, Color color, float seconds)
        {
            var go = new GameObject("GauntletFlash");
            go.transform.position = at;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 6f;
            light.intensity = 2.5f;
            Destroy(go, seconds);
        }

        private static void Fade(LineRenderer line, float seconds)
        {
            if (instance) instance.StartCoroutine(FadeOut(line, seconds));
            else Destroy(line.gameObject, seconds);
        }

        private static IEnumerator FadeOut(LineRenderer line, float seconds)
        {
            float t = 0f;
            Color start = line.startColor;
            while (line && t < seconds)
            {
                Color c = start;
                c.a = 1f - t / seconds;
                line.startColor = line.endColor = c;
                t += Time.deltaTime;
                yield return null;
            }

            if (line) Destroy(line.gameObject);
        }

        private static LineRenderer MakeLine(string name, Color color, float width)
        {
            Material material = LineMaterial();
            if (!material) return null;
            var go = new GameObject(name);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.numCapVertices = 2;
            line.startColor = line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        /// <summary>A plain glowing line: Unity's sprite shader, which takes the line's colour as it is.</summary>
        private static Material LineMaterial()
        {
            if (lineMaterial || lineSearched) return lineMaterial;
            lineSearched = true;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader) lineMaterial = new Material(shader);
            else Jotunn.Logger.LogInfo("No line shader found: the perks' arcs and rings won't be drawn.");
            return lineMaterial;
        }
    }
}
