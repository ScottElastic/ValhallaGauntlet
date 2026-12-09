using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Bots;

namespace ValhallaGauntlet.Run
{
    /// <summary>
    /// The Golden Fuling: a little gold-covered Fuling that turns up in a wave now and then and
    /// runs from everyone. It never fights back. Catch it (kill it) before it gets away and its
    /// hoard is shared out as coins to every player; the host runs that part (see <see cref="GauntletRun"/>).
    ///
    /// It's a Fuling ("Goblin") with a mark on its network object. Every game that loads it makes it
    /// gold and gives it its name; the game simulating it runs its brain instead of the Fuling's
    /// own: away from the nearest fighter, round the arena, and never towards anyone.
    /// </summary>
    internal class GoldenFuling : MonoBehaviour
    {
        public const string Prefab = "Goblin";
        public const string Name = "Golden Fuling";

        private static readonly int TreasureKey = "ValhallaGauntlet.Treasure".GetStableHashCode();
        private static readonly int HomeKey = "ValhallaGauntlet.Home".GetStableHashCode();
        private static readonly int RoamKey = "ValhallaGauntlet.Roam".GetStableHashCode();

        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f);

        /// <summary>Faster than a jog, slower than a sprint: you can catch it, if you corner it.</summary>
        private const float RunSpeed = 6.5f;

        /// <summary>Anyone nearer than this and it runs.</summary>
        private const float Fright = 25f;

        private static readonly Dictionary<MonsterAI, GoldenFuling> brains = new Dictionary<MonsterAI, GoldenFuling>();

        private MonsterAI ai;
        private Vector3 home;
        private float roam;
        private Vector3 target;
        private bool fleeing;
        private float thinkAt;
        private Vector3 lastSpot;
        private float stuckCheckAt;
        private readonly List<Material> materials = new List<Material>();

        // ---- The host

        /// <summary>Spawns a Golden Fuling at <paramref name="position"/> in <paramref name="site"/>. Returns null if it couldn't.</summary>
        public static Character Spawn(ArenaSite site, Vector3 position, int runId, int tier)
        {
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(Prefab) : null;
            if (!prefab)
            {
                Jotunn.Logger.LogWarning($"No '{Prefab}' in the game; no Golden Fuling.");
                return null;
            }

            GameObject go = Object.Instantiate(prefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            Character character = go.GetComponent<Character>();
            ZNetView nview = go.GetComponent<ZNetView>();
            if (!character || !nview || !nview.IsValid())
            {
                GauntletSpawner.Despawn(go);
                return null;
            }

            ZDO zdo = nview.GetZDO();
            zdo.Set(GauntletSpawner.RunKey, runId);
            zdo.Set(TreasureKey, true);
            zdo.Set(HomeKey, site.Center);
            zdo.Set(RoamKey, site.Layout.Apothem * 0.8f);

            float health = 30f + 30f * Mathf.Max(0, tier);
            character.SetMaxHealth(health);
            character.SetHealth(health);
            if (character.GetBaseAI() is MonsterAI monster) monster.SetDespawnInDay(false);

            GauntletSpawner.ApplyArenaRules(character);
            MakeGolden(character);
            return character;
        }

        // ---- Every game

        public static bool Is(Character character)
        {
            ZNetView nview = character ? character.m_nview : null;
            return nview && nview.IsValid() && nview.GetZDO().GetBool(TreasureKey);
        }

        /// <summary>Gold all over, a glow about it, its name, its speed and its brain. Done on every game that loads it.</summary>
        public static void MakeGolden(Character character)
        {
            if (!character || character.GetComponent<GoldenFuling>()) return;

            character.m_name = Name;
            character.m_runSpeed = RunSpeed;
            character.m_speed = Mathf.Max(character.m_speed, RunSpeed * 0.6f);
            character.m_runTurnSpeed = Mathf.Max(character.m_runTurnSpeed, 400f);
            character.m_acceleration = Mathf.Max(character.m_acceleration, 1.5f);

            ZDO zdo = character.m_nview.GetZDO();
            GoldenFuling brain = character.gameObject.AddComponent<GoldenFuling>();
            brain.home = zdo.GetVec3(HomeKey, character.transform.position);
            brain.roam = zdo.GetFloat(RoamKey, 12f);

            foreach (Renderer renderer in character.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer) continue;
                foreach (Material material in renderer.materials)
                {
                    if (!material) continue;
                    // Renderer.materials creates private copies. They outlive the renderer unless
                    // explicitly destroyed, so release them when this runner dies or unloads.
                    brain.materials.Add(material);
                    if (material.HasProperty("_Color")) material.color = Color.Lerp(material.color, Gold, 0.8f);
                    if (material.HasProperty("_EmissionColor"))
                    {
                        material.EnableKeyword("_EMISSION");
                        material.SetColor("_EmissionColor", Gold * 0.35f);
                    }
                }
            }

            var glow = new GameObject("ValhallaGauntlet_GoldGlow");
            glow.transform.SetParent(character.transform, false);
            glow.transform.localPosition = Vector3.up * 1.2f;
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Gold;
            light.range = 6f;
            light.intensity = 2.2f;
            light.shadows = LightShadows.None;
        }

        private void Awake()
        {
            ai = GetComponent<MonsterAI>();
            if (ai) brains[ai] = this;
        }

        private void OnDestroy()
        {
            // The MonsterAI component may already be destroyed when Unity calls this. Its
            // managed reference is still the dictionary key even when Unity's bool is false.
            if (!ReferenceEquals(ai, null)) brains.Remove(ai);
            foreach (Material material in materials)
            {
                if (material) Object.Destroy(material);
            }
            materials.Clear();
        }

        // ---- Its brain, on the game simulating it

        private void Think(float dt)
        {
            Vector3 here = transform.position;
            if (Time.time >= thinkAt)
            {
                Character threat = NearestThreat(here, out List<Vector3> threats);
                fleeing = threat;
                target = fleeing ? AwayFrom(here, threats) : Wander();
                thinkAt = Time.time + (fleeing ? Random.Range(0.6f, 1.1f) : Random.Range(3f, 5f));
            }

            // Stuck against a wall or a column: somewhere else, now.
            if (Time.time >= stuckCheckAt)
            {
                if (fleeing && Utils.DistanceXZ(here, lastSpot) < 0.6f) thinkAt = 0f;
                lastSpot = here;
                stuckCheckAt = Time.time + 1f;
            }

            if (ai.MoveTo(dt, target, 1f, fleeing)) thinkAt = 0f;
        }

        /// <summary>The nearest fighter (a player or a bot) within <see cref="Fright"/>, and where all of them are.</summary>
        private static Character NearestThreat(Vector3 here, out List<Vector3> threats)
        {
            threats = new List<Vector3>();
            Character nearest = null;
            float best = Fright;
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!c || c.IsDead() || (!c.IsPlayer() && !GauntletBot.IsBot(c))) continue;
                float distance = Utils.DistanceXZ(here, c.transform.position);
                if (distance > Fright) continue;
                threats.Add(c.transform.position);
                if (distance < best)
                {
                    best = distance;
                    nearest = c;
                }
            }

            return nearest;
        }

        /// <summary>
        /// The best of a dozen spots round the arena: as far as can be from everyone, and not the
        /// far side of someone, so it doesn't run past them to get there.
        /// </summary>
        private Vector3 AwayFrom(Vector3 here, List<Vector3> threats)
        {
            Vector3 best = here;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < 12; i++)
            {
                Vector2 offset = Random.insideUnitCircle * roam;
                Vector3 spot = home + new Vector3(offset.x, 0f, offset.y);
                Vector3 way = spot - here;
                way.y = 0f;
                float length = way.magnitude;
                if (length < 3f) continue;
                way /= length;

                float score = 0f;
                float nearest = float.PositiveInfinity;
                foreach (Vector3 threat in threats)
                {
                    nearest = Mathf.Min(nearest, Utils.DistanceXZ(spot, threat));
                    Vector3 toThreat = threat - here;
                    toThreat.y = 0f;
                    float ahead = Vector3.Dot(toThreat, way);
                    if (ahead > 0f && ahead < length)
                    {
                        // How close the run would pass to them.
                        float pass = (toThreat - way * ahead).magnitude;
                        if (pass < 4f) score -= (4f - pass) * 6f;
                    }
                }

                score += nearest;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = spot;
                }
            }

            return best;
        }

        private Vector3 Wander()
        {
            Vector2 offset = Random.insideUnitCircle * roam * 0.6f;
            return home + new Vector3(offset.x, 0f, offset.y);
        }

        /// <summary>
        /// Report an actual death before the network object goes away. A missing object alone
        /// isn't a catch, and poison, fire and other damage without a fighter must count too.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.OnDeath))]
        private static class ReportDeath
        {
            private static void Prefix(Character __instance)
            {
                ZNetView nview = __instance.m_nview;
                if (!nview || !nview.IsValid() || !nview.IsOwner() || !Is(__instance)) return;
                if (__instance.GetHealth() > 0f) return;
                GauntletScore.ReportTreasureDeath(nview.GetZDO().m_uid, GauntletSpawner.GetRunId(__instance));
            }
        }

        /// <summary>
        /// On the game simulating it, the Golden Fuling's brain runs instead of the Fuling's own: it
        /// never hunts, never attacks, only runs.
        /// </summary>
        [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateAI))]
        private static class RunInsteadOfFight
        {
            private static bool Prefix(MonsterAI __instance, float dt, ref bool __result)
            {
                if (brains.Count == 0 || !brains.TryGetValue(__instance, out GoldenFuling brain)) return true;
                ZNetView nview = __instance.m_nview;
                if (!nview || !nview.IsValid() || !nview.IsOwner())
                {
                    __result = false;
                    return false;
                }

                if (!__instance.m_character || __instance.m_character.IsDead()) return true;
                brain.Think(dt);
                __result = true;
                return false;
            }
        }
    }
}
