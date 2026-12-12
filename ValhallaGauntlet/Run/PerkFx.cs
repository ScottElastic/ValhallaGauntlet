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
        /// <summary>Berserker (the ultimate): a fighter going berserk.</summary>
        Rage,

        /// <summary>Berserk Shout: a shock ring, <c>b.x</c> metres across.</summary>
        Shout,

        /// <summary>Fimbulwinter: a ring of frost, <c>b.x</c> metres across.</summary>
        Freeze,

        /// <summary>Fimbulwinter: one monster frozen.</summary>
        Frozen,

        /// <summary>Skjaldborg: a shield wall, <c>b.x</c> metres across.</summary>
        Shield,

        /// <summary>Hel's Bargain: struck.</summary>
        Hel,

        /// <summary>Thor's Wrath: lightning from the sky onto a monster.</summary>
        Thunder,

        /// <summary>Ginnungagap: the void closing on the point the monsters are pulled to.</summary>
        Void,

        /// <summary>Gleipnir: chains around a monster, for <c>b.x</c> seconds.</summary>
        Bind,

        /// <summary>Huginn's Mark: the ravens set out from the fighter.</summary>
        Ravens,

        /// <summary>Huginn's Mark: one monster marked (above its head).</summary>
        Marked,

        /// <summary>Call of the Einherjar: a warrior rising, or going back.</summary>
        Einherjar,

        /// <summary>TrollHeim: a fighter turning troll.</summary>
        Troll,

        /// <summary>Mana Hoarder: a fighter's eitr overflowing.</summary>
        Mana,

        /// <summary>Valkyrie: a fighter taking wing.</summary>
        Wings,

        /// <summary>Surtr's Ring: a ring of fire <c>b.x</c> metres across for <c>b.y</c> seconds, lit with a burst if <c>b.z</c> is 1.</summary>
        Surtr,

        /// <summary>Rune of Unbinding: the whole arena, <c>b.x</c> metres across, freed.</summary>
        Rune,

        /// <summary>Loki's Dice turning on a fighter.</summary>
        Hex,

        /// <summary>Polymorph (the perk): a monster turning into a chicken, or back.</summary>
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
            ZRoutedRpc.instance.Register<int, Vector3, Vector3>(FxRpc, (sender, kind, a, b) =>
            {
                if (ZNet.instance && !ZNet.instance.IsDedicated()) Show((PerkFxKind)kind, a, b);
            });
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
                case PerkFxKind.Rage:
                    Borrowed(kind, a);
                    Ring(a, 5f, new Color(1f, 0.15f, 0.1f), 0.6f);
                    break;
                case PerkFxKind.Shout:
                    Borrowed(kind, a);
                    Ring(a, Mathf.Max(4f, b.x), new Color(1f, 0.85f, 0.7f), 0.7f);
                    break;
                case PerkFxKind.Freeze:
                    Borrowed(kind, a);
                    Ring(a, Mathf.Max(4f, b.x), new Color(0.6f, 0.9f, 1f), 1f);
                    break;
                case PerkFxKind.Frozen:
                    if (!Borrowed(kind, a)) Ring(a, 2f, new Color(0.7f, 0.95f, 1f), 0.5f);
                    break;
                case PerkFxKind.Shield:
                    Borrowed(kind, a);
                    Ring(a, Mathf.Max(2f, b.x), new Color(1f, 0.82f, 0.35f), 0.8f);
                    break;
                case PerkFxKind.Hel:
                    Borrowed(kind, a);
                    Ring(a, 6f, new Color(0.55f, 0.3f, 0.85f), 1f);
                    break;
                case PerkFxKind.Thunder:
                    Vector3 sky = a + new Vector3(Random.Range(-2f, 2f), 18f, Random.Range(-2f, 2f));
                    Bolt(sky, a + Vector3.up * 0.5f);
                    Bolt(sky, a + Vector3.up * 0.5f);
                    Borrowed(kind, a);
                    break;
                case PerkFxKind.Void:
                    Borrowed(kind, a);
                    Ring(a, 14f, new Color(0.35f, 0.1f, 0.55f), 0.8f, inward: true);
                    break;
                case PerkFxKind.Bind:
                    Borrowed(kind, a);
                    Shackles(a, Mathf.Max(1f, b.x));
                    break;
                case PerkFxKind.Ravens:
                    Borrowed(kind, a);
                    Ring(a, 6f, new Color(0.15f, 0.15f, 0.25f), 0.8f);
                    break;
                case PerkFxKind.Marked:
                    Ring(a, 1.6f, new Color(1f, 0.82f, 0.3f), 1.2f, inward: true);
                    break;
                case PerkFxKind.Einherjar:
                    Borrowed(kind, a);
                    Ring(a, 2.5f, new Color(1f, 0.92f, 0.6f), 0.7f);
                    break;
                case PerkFxKind.Troll:
                    Borrowed(kind, a);
                    Ring(a, 6f, new Color(0.45f, 0.65f, 0.35f), 0.8f);
                    break;
                case PerkFxKind.Mana:
                    Ring(a, 4f, new Color(0.55f, 0.45f, 1f), 0.8f);
                    Ring(a, 2f, new Color(0.4f, 0.8f, 1f), 0.6f, inward: true);
                    break;
                case PerkFxKind.Wings:
                    Borrowed(kind, a);
                    Ring(a, 5f, new Color(0.95f, 0.95f, 1f), 0.7f);
                    break;
                case PerkFxKind.Surtr:
                    if (b.z > 0.5f) Borrowed(kind, a);
                    float seconds = Mathf.Max(0.3f, b.y);
                    float radius = Mathf.Max(1f, b.x / 2f);
                    Circle(a, radius, new Color(1f, 0.4f, 0.05f), seconds);
                    Circle(a, Mathf.Max(0.5f, radius - 0.35f), new Color(1f, 0.8f, 0.2f), seconds);
                    break;
                case PerkFxKind.Rune:
                    Borrowed(kind, a);
                    Ring(a, Mathf.Max(10f, b.x), new Color(0.75f, 0.9f, 1f), 1.5f);
                    break;
                case PerkFxKind.Hex:
                    Ring(a, 3f, new Color(0.35f, 0.9f, 0.3f), 0.8f, inward: true);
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
                PerkFxKind.Rage => PowerBurst("GP_Eikthyr"),
                PerkFxKind.Shout => ItemEffects("SledgeStagbreaker") ?? PowerBurst("GP_Eikthyr"),
                PerkFxKind.Freeze => PowerBurst("GP_Moder"),
                PerkFxKind.Frozen => ProjectileHit("StaffIceShards"),
                PerkFxKind.Shield => PowerBurst("GP_Bonemass"),
                PerkFxKind.Hel => PowerBurst("GP_Yagluth") ?? PowerBurst("GP_TheElder"),
                PerkFxKind.Thunder => ProjectileHit("StaffLightning") ?? ItemEffects("MaceSilver"),
                PerkFxKind.Void => PowerBurst("GP_Fader") ?? PowerBurst("GP_TheElder"),
                PerkFxKind.Bind => ItemEffects("SledgeIron"),
                PerkFxKind.Ravens => PowerBurst("GP_Queen") ?? PowerBurst("GP_Eikthyr"),
                PerkFxKind.Einherjar => ProjectileHit("StaffSkeleton") ?? PowerBurst("GP_Bonemass"),
                PerkFxKind.Troll => Alerted("Troll") ?? PowerBurst("GP_Eikthyr"),
                PerkFxKind.Wings => PowerBurst("GP_Moder"),
                PerkFxKind.Surtr => ProjectileHit("StaffFireball"),
                PerkFxKind.Rune => PowerBurst("GP_TheElder") ?? PowerBurst("GP_Bonemass"),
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

        /// <summary>The roar a creature gives when it spots someone: a troll's bellow.</summary>
        private static EffectList Alerted(string creature)
        {
            GameObject prefab = ZNetScene.instance.GetPrefab(creature);
            BaseAI ai = prefab ? prefab.GetComponent<BaseAI>() : null;
            return ai ? NotEmpty(ai.m_alertedEffects) : null;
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

        /// <summary>
        /// A ring on the ground, spreading out to <paramref name="diameter"/> and fading (or, inward,
        /// closing from it to a point).
        /// </summary>
        private static void Ring(Vector3 at, float diameter, Color color, float seconds, bool inward = false)
        {
            LineRenderer line = MakeLine("GauntletRing", color, 0.12f);
            if (!line || !instance) return;
            line.loop = true;
            line.positionCount = 32;
            instance.StartCoroutine(Spread(line, at + Vector3.up * 0.15f, diameter / 2f, seconds, inward));
            Flash(at + Vector3.up, color, seconds);
        }

        private static IEnumerator Spread(LineRenderer line, Vector3 at, float radius, float seconds, bool inward = false)
        {
            float t = 0f;
            Color start = line.startColor;
            while (line && t < seconds)
            {
                float r = inward ? Mathf.Lerp(radius, 0.2f, t / seconds) : Mathf.Lerp(0.3f, radius, t / seconds);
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

        /// <summary>Gleipnir: three loops of chain around a monster, from its feet up, that hold for a while and then fade.</summary>
        private static void Shackles(Vector3 at, float seconds)
        {
            if (!instance) return;
            var steel = new Color(0.8f, 0.85f, 0.95f);
            for (int i = 0; i < 3; i++)
            {
                LineRenderer line = MakeLine("GauntletChain", steel, 0.08f);
                if (!line) return;
                line.loop = true;
                line.positionCount = 24;
                float r = 1.3f - i * 0.2f;
                Vector3 centre = at + Vector3.up * (0.5f + i * 0.7f);
                float tilt = (i - 1) * 0.25f;
                for (int k = 0; k < line.positionCount; k++)
                {
                    float a = k / (float)line.positionCount * Mathf.PI * 2f;
                    line.SetPosition(k, centre + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * tilt, Mathf.Sin(a) * r));
                }

                instance.StartCoroutine(HoldThenFade(line, seconds));
            }

            Flash(at + Vector3.up, steel, 0.6f);
        }

        /// <summary>A ring on the ground that holds its size for a while and fades at the end: Surtr's fire.</summary>
        private static void Circle(Vector3 at, float radius, Color color, float seconds)
        {
            if (!instance) return;
            LineRenderer line = MakeLine("GauntletCircle", color, 0.18f);
            if (!line) return;
            line.loop = true;
            line.positionCount = 48;
            Vector3 centre = at + Vector3.up * 0.2f;
            for (int k = 0; k < line.positionCount; k++)
            {
                float a = k / (float)line.positionCount * Mathf.PI * 2f;
                line.SetPosition(k, centre + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }

            Flash(at + Vector3.up, color, seconds);
            instance.StartCoroutine(HoldThenFade(line, seconds, Mathf.Min(0.4f, seconds / 2f)));
        }

        private static IEnumerator HoldThenFade(LineRenderer line, float seconds, float fade = 1f)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - fade));
            if (line) yield return FadeOut(line, fade);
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
