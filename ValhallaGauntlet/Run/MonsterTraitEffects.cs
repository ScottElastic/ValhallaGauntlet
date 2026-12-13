using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Bots;
using ValhallaGauntlet.Ui;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// Tags live in each monster's ZDO, so reloading and ownership migration never roll or
    /// multiply them again. Damage runs on its victim's owner; healing uses vanilla Heal RPCs.
    /// Death bursts are acknowledged once by the host and executed on each fighter's owner.
    /// Every game draws a Giant bigger and gives a Fiery one a glow (<see cref="TraitLook"/>);
    /// a Regenerating one heals on its owner; Fiery adds fire to its hits on the victim's owner;
    /// an Unstoppable one shrugs off pushes and staggers on its own owner. A Giant's extra health
    /// is set when it's spawned (<see cref="GauntletSpawner"/>).
    /// </summary>
    internal sealed class MonsterTraitEffects : MonoBehaviour
    {
        internal static readonly int TraitsKey = "ValhallaGauntlet.MonsterTraits".GetStableHashCode();
        private const string DeathRpc = "ValhallaGauntlet_TraitDeath";
        internal const string BurstRpc = "ValhallaGauntlet_TraitBurst";
        private static readonly List<Burst> pending = new List<Burst>();
        private static readonly HashSet<ZDOID> seen = new HashSet<ZDOID>();
        private static int seenRun, seenWave;
        private static Material ringMaterial;

        /// <summary>Seconds between heals for Regenerating monsters, and between looks for new monsters with a trait that shows.</summary>
        private const float RegenTick = 1f;
        private const float LookScan = 0.5f;
        private float regenAt, lookAt;

        /// <summary>Marks a monster whose trait looks (a Giant's size, a Fiery one's glow) are on, on this game.</summary>
        private sealed class TraitLook : MonoBehaviour
        {
        }

        private sealed class Burst
        {
            public Vector3 Position;
            public float Damage, Due;
            public int Run, Wave;
            public GameObject Ring;
        }

        internal static MonsterTrait Traits(Character c)
        {
            if (!c || c.IsPlayer() || c.IsBoss() || GauntletBot.IsBot(c) || GoldenFuling.Is(c)) return MonsterTrait.None;
            ZNetView view = c.m_nview;
            if (!view || !view.IsValid() || GauntletSpawner.GetRunId(c) == 0 || GauntletSpawner.IsJoined(c)) return MonsterTrait.None;
            return (MonsterTrait)view.GetZDO().GetInt(TraitsKey) & MonsterTraits.All;
        }

        private static bool Has(Character c, MonsterTrait trait) => (Traits(c) & trait) != 0;
        private static bool Owned(Character c) => c && c.m_nview && c.m_nview.IsValid() && c.m_nview.IsOwner();
        private static bool Fighting(HudState hud, int wave) => hud != null && hud.Wave == wave &&
            (hud.Phase == RunPhase.Spawning || hud.Phase == RunPhase.Fighting);

        public static void RegisterRpc()
        {
            Clear();
            ZRoutedRpc.instance.Register<ZPackage>(DeathRpc, (sender, pkg) =>
            {
                if (!RunHost.IsMe || !GauntletRun.Instance) return;
                GauntletRun.Instance.ReportMonsterBurst(sender, pkg.ReadZDOID(), pkg.ReadInt(), pkg.ReadVector3());
            });
            ZRoutedRpc.instance.Register<ZPackage>(BurstRpc, (sender, pkg) =>
            {
                if (!RunSnapshot.FromHost(sender)) return;
                ZDOID id = pkg.ReadZDOID();
                int run = pkg.ReadInt(), wave = pkg.ReadInt();
                Vector3 position = pkg.ReadVector3();
                float damage = pkg.ReadSingle();
                if (!Fighting(GauntletHud.Current, wave)) return;
                if (run != seenRun || wave != seenWave)
                {
                    Clear();
                    seenRun = run;
                    seenWave = wave;
                }
                if (!seen.Add(id)) return;
                pending.Add(new Burst
                {
                    Position = position, Run = run, Wave = wave, Damage = damage,
                    Due = Time.time + MonsterTraits.BurstDelay, Ring = MakeRing(position),
                });
            });
        }

        private static void Clear()
        {
            foreach (Burst burst in pending) if (burst.Ring) Destroy(burst.Ring);
            pending.Clear();
            seen.Clear();
            seenRun = seenWave = 0;
        }

        private void Update()
        {
            if (Time.time >= lookAt)
            {
                lookAt = Time.time + LookScan;
                DressNewcomers();
            }

            if (Time.time >= regenAt)
            {
                regenAt = Time.time + RegenTick;
                Regenerate();
            }

            if (!Fighting(GauntletHud.Current, seenWave)) { Clear(); return; }
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                Burst burst = pending[i];
                if (Time.time < burst.Due) continue;
                pending.RemoveAt(i);
                if (burst.Ring) Destroy(burst.Ring);
                Detonate(burst);
                // Each client already received the burst. Show it once, even if everybody dodged.
                PerkFx.Show(PerkFxKind.Blast, burst.Position);
            }
        }

        private static void Detonate(Burst burst)
        {
            // No attacker ID: its corpse has already gone. Vanilla rejects hits naming a
            // missing attacker. This is an arena hazard, never a new source of vampiric healing.
            foreach (Character c in new List<Character>(Character.GetAllCharacters()))
            {
                if (!c || c.IsDead() || c.IsTeleporting() || c.IsAttached()) continue;
                bool player = Owned(c) && c == Player.m_localPlayer && RunSnapshot.ActiveRun == burst.Run;
                // The host sends a bot's hit once through vanilla Damage, even if another peer
                // owns it. Ownership changing during the warning cannot duplicate bot hits.
                bool bot = RunHost.IsMe && GauntletRun.Instance &&
                    GauntletRun.Instance.IsCurrentTraitWave(burst.Run, burst.Wave) && GauntletBot.IsBot(c);
                if (!player && !bot) continue;
                if (KnownArenas.InArmory(c.transform.position) || !KnownArenas.Near(c.transform.position, 0f)) continue;
                Vector3 target = c.GetCenterPoint();
                if ((target - burst.Position).sqrMagnitude > MonsterTraits.BurstRadius * MonsterTraits.BurstRadius) continue;
                int mask = LayerMask.GetMask("Default", "static_solid", "piece", "terrain");
                if (Physics.Linecast(burst.Position, target, mask, QueryTriggerInteraction.Ignore)) continue;
                var hit = new HitData
                {
                    m_hitType = HitData.HitType.EnemyHit, m_point = target,
                    m_dir = (target - burst.Position).normalized, m_dodgeable = true, m_blockable = false,
                };
                hit.m_damage.m_blunt = burst.Damage;
                Hazards.Hurt(c, hit);
            }
        }

        /// <summary>
        /// Every game: a Giant is drawn (and its body made) bigger, and a Fiery one glows like
        /// embers, once each, as they come into this game's world.
        /// </summary>
        private static void DressNewcomers()
        {
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!c || c.IsDead() || c.GetComponent<TraitLook>()) continue;
                MonsterTrait traits = Traits(c);
                if ((traits & (MonsterTrait.Giant | MonsterTrait.Fiery)) == 0) continue;
                c.gameObject.AddComponent<TraitLook>();

                if ((traits & MonsterTrait.Giant) != 0) c.transform.localScale *= MonsterTraits.GiantScale;
                if ((traits & MonsterTrait.Fiery) != 0)
                {
                    var glow = new GameObject("Fiery monster glow");
                    glow.transform.SetParent(c.transform, false);
                    glow.transform.position = c.GetCenterPoint();
                    Light light = glow.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.42f, 0.1f);
                    light.range = 4f;
                    light.intensity = 1.8f;
                    light.shadows = LightShadows.None;
                }
            }
        }

        /// <summary>The Regenerating monsters this game runs heal a little every second, showing the numbers.</summary>
        private static void Regenerate()
        {
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!Owned(c) || c.IsDead() || !Has(c, MonsterTrait.Regenerating)) continue;
                float most = c.GetMaxHealth();
                if (c.GetHealth() >= most) continue;
                c.Heal(most * MonsterTraits.RegenPerSecond * RegenTick, true);
            }
        }

        private static GameObject MakeRing(Vector3 center)
        {
            if (!ringMaterial)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (!shader) return null;
                ringMaterial = new Material(shader);
            }
            var go = new GameObject("Explosive monster warning");
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = ringMaterial;
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = 48;
            line.startWidth = line.endWidth = 0.12f;
            line.startColor = line.endColor = new Color(1f, 0.35f, 0.05f, 1f);
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * MonsterTraits.BurstRadius);
            }
            return go;
        }

        private void OnDestroy()
        {
            Clear();
            if (ringMaterial) Destroy(ringMaterial);
            ringMaterial = null;
        }

        [HarmonyPatch(typeof(Character), nameof(Character.GetHoverName))]
        private static class TraitNames
        {
            private static void Postfix(Character __instance, ref string __result)
            {
                MonsterTrait traits = Traits(__instance);
                if (__instance && __instance.m_nview && __instance.m_nview.IsValid())
                {
                    int twin = __instance.m_nview.GetZDO().GetInt(GauntletArt.TwinKey);
                    if (twin != 0) __result += twin == 1 ? " [Sun]" : " [Moon]";
                }
                if (traits != MonsterTrait.None) __result += $" [{MonsterTraits.Names(traits)}]";
                // The game's health bar draws at most two stars: name any more (Seeing Stars, MaxStars above 2).
                int level = __instance.GetLevel();
                if (level > 3 && !__instance.IsPlayer()) __result += $" [{level - 1} stars]";
            }
        }

        // Humanoid overrides this without calling the base method. Patch both implementations
        // once; they cover walking, running, swimming and flying, not attack animation speed.
        [HarmonyPatch(typeof(Character), "GetAttackSpeedFactorMovement")]
        private static class FastCreature
        {
            private static void Postfix(Character __instance, ref float __result)
            {
                if (Has(__instance, MonsterTrait.Fast)) __result *= MonsterTraits.SpeedMultiplier;
            }
        }

        [HarmonyPatch(typeof(Humanoid), "GetAttackSpeedFactorMovement")]
        private static class FastHumanoid
        {
            private static void Postfix(Humanoid __instance, ref float __result)
            {
                if (Has(__instance, MonsterTrait.Fast)) __result *= MonsterTraits.SpeedMultiplier;
            }
        }

        // ApplyDamage receives final damage including DoT ticks. Reducing here, rather than
        // both the initial elemental hit and its ticks, avoids applying armor twice to burns.
        [HarmonyPatch(typeof(Character), nameof(Character.ApplyDamage))]
        private static class ArmoredCreature
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit != null && Owned(__instance) && Has(__instance, MonsterTrait.Armored))
                    hit.m_damage.Modify(MonsterTraits.ArmoredDamage);
            }
        }

        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class VampiricCreature
        {
            private static void Prefix(Character __instance, HitData hit, out float __state)
            {
                __state = -1f;
                if (hit == null || !Owned(__instance) || __instance.IsDead()) return;
                if (!__instance.IsPlayer() && !GauntletBot.IsBot(__instance)) return;
                Character attacker = hit.GetAttacker();
                if (!attacker || attacker.IsDead() || !Has(attacker, MonsterTrait.Vampiric)) return;
                if (__instance.IsPlayer() && RunSnapshot.ActiveRun != GauntletSpawner.GetRunId(attacker)) return;
                if (!KnownArenas.Near(__instance.transform.position, 0f) || KnownArenas.InArmory(__instance.transform.position)) return;
                __state = __instance.GetHealth();
            }

            private static void Postfix(Character __instance, HitData hit, float __state)
            {
                if (__state <= 0f || hit == null) return;
                Character attacker = hit.GetAttacker();
                if (!attacker || attacker.IsDead() || !Has(attacker, MonsterTrait.Vampiric)) return;
                float heal = MonsterTraits.Leech(__state, __instance.GetHealth());
                if (heal > 0f)
                {
                    attacker.Heal(heal, true);
                    PerkFx.Broadcast(PerkFxKind.Leech, __instance.GetCenterPoint(), attacker.GetCenterPoint());
                }
            }
        }

        /// <summary>
        /// On the victim's owner. A Fiery monster's hit on a fighter carries fire as well, which
        /// sets them burning. An Unstoppable monster isn't pushed or staggered by what hits it.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class FieryAndUnstoppable
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !Owned(__instance) || __instance.IsDead()) return;

                if (Has(__instance, MonsterTrait.Unstoppable))
                {
                    hit.m_pushForce = 0f;
                    hit.m_staggerMultiplier = 0f;
                    return;
                }

                if (!__instance.IsPlayer() && !GauntletBot.IsBot(__instance)) return;
                Character attacker = hit.GetAttacker();
                if (!attacker || attacker.IsDead() || !Has(attacker, MonsterTrait.Fiery)) return;
                if (__instance.IsPlayer() && RunSnapshot.ActiveRun != GauntletSpawner.GetRunId(attacker)) return;
                if (!KnownArenas.Near(__instance.transform.position, 0f) || KnownArenas.InArmory(__instance.transform.position)) return;
                float fire = hit.GetTotalDamage() * MonsterTraits.FieryShare;
                if (fire > 0f) hit.m_damage.m_fire += fire;
            }
        }

        [HarmonyPatch(typeof(Character), nameof(Character.OnDeath))]
        private static class ExplosiveDeath
        {
            private static void Prefix(Character __instance)
            {
                // A monster Loki's Trick has turned is on the players' side: it doesn't blow up on them.
                if (!Owned(__instance) || __instance.GetHealth() > 0f || __instance.IsTamed() ||
                    !Has(__instance, MonsterTrait.Explosive)) return;
                ZNet net = ZNet.instance;
                if (!net) return;
                int run = GauntletSpawner.GetRunId(__instance);
                Vector3 at = __instance.GetCenterPoint();
                if (RunHost.IsMe)
                {
                    if (GauntletRun.Instance) GauntletRun.Instance.ReportMonsterBurst(0, __instance.GetZDOID(), run, at);
                }
                else
                {
                    long host = RunHost.Address;
                    if (host == 0L || ZRoutedRpc.instance == null) return;
                    var pkg = new ZPackage();
                    pkg.Write(__instance.GetZDOID());
                    pkg.Write(run);
                    pkg.Write(at);
                    ZRoutedRpc.instance.InvokeRoutedRPC(host, DeathRpc, pkg);
                }
            }
        }
    }
}
