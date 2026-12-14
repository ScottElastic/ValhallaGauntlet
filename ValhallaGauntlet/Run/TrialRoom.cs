using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Ui;

namespace ValhallaGauntlet.Run
{
    /// <summary>Temporary dungeon instance in the same loaded sectors. Never excavate the arena
    /// or put its players below sea level. Only the enemies are networked world objects.</summary>
    internal sealed partial class TrialRoom : MonoBehaviour
    {
        internal static readonly int TrialKey = "ValhallaGauntlet.Trial".GetStableHashCode();
        private const string ReturnKey = "ValhallaGauntlet.VaultExit";
        private static GameObject portal, room;
        internal static bool PortalVisible => portal;
        private static Vector3 surface;
        private static readonly StaticTarget[] barrels = new StaticTarget[SecretTrial.Barrels];
        private static int supplies;
        private static bool down;
        internal static Vector3 Floor(Vector3 center) => center + Vector3.up * 4200;
        internal static bool Contains(Vector3 floor, Vector3 at)
        {
            Vector3 d = at - floor;
            return Mathf.Abs(d.x) < 13 && Mathf.Abs(d.z) < 13 && d.y > -2 && d.y < 9;
        }
        internal static bool Inside => room && Player.m_localPlayer && Contains(room.transform.position, Player.m_localPlayer.transform.position);

        internal static void Sync(HudState hud)
        {
            bool active = hud != null && hud.SecretWave != 0;
            if (!room) { supplies = 0; down = false; }
            bool fight = active && hud.Phase == RunPhase.Trial;
            bool offer = active && hud.Phase == RunPhase.Intermission;
            if (portal && !offer) { Destroy(portal); portal = null; }
            if (room && !fight)
            {
                Recover(Player.m_localPlayer);
                ClearMarks();
                Destroy(room);
                room = null;
                supplies = 0;
                down = false;
            }
            if (!active) return;
            surface = hud.Center;
            if (offer && !portal)
            {
                portal = new GameObject("Gauntlet descent");
                ArenaSite site = ArenaSite.Find(surface);
                portal.transform.SetPositionAndRotation(surface, site?.Facing ?? Quaternion.identity);
                Solid(portal, Vector3.up * 1.55f, new Vector3(3.2f, 3.1f, .42f));
                TrapModels.Scenery(ArenaLayout.Portal, portal.transform, Vector3.zero);
                portal.AddComponent<TrialPortal>();
            }
            if (!fight) return;
            if (!room)
            {
                BuildRoom();
                BuildObjective(hud.SecretWave);
                if (hud.PerkSteps.Length > 0 && Player.m_localPlayer && RunSnapshot.ActiveRun != 0)
                {
                    var exit = new ZPackage();
                    exit.Write(ZNet.instance.GetWorldUID());
                    exit.Write(surface);
                    Player.m_localPlayer.m_customData[ReturnKey] = exit.GetBase64();
                }
            }
            if (hud.SecretWave == 15 && hud.Supplies != supplies) UpdateBarrels(hud.Supplies);
            if (hud.SecretWave is 20 or 25) RefreshMarks(hud.SecretWave, hud.Supplies);
        }

        [HarmonyPatch(typeof(PlayerProfile), nameof(PlayerProfile.SaveLogoutPoint))]
        private static class SaveSafeExit
        {
            private static void Postfix(PlayerProfile __instance)
            {
                if (Inside && RunSnapshot.ActiveRun != 0) __instance.SetLogoutPoint(surface + Vector3.up);
            }
        }

        // A leader disconnect, world save or lost return message must never strand a fighter aloft.
        internal static void Recover(Player player)
        {
            if (!player || !ZNet.instance || !player.m_customData.TryGetValue(ReturnKey, out string saved)) return;
            if (player.IsTeleporting() || player.InIntro()) return;
            ZPackage exit;
            try { exit = new ZPackage(saved); }
            catch (System.FormatException) { player.m_customData.Remove(ReturnKey); return; }
            if (exit.Size() < 20) { player.m_customData.Remove(ReturnKey); return; }
            long world = exit.ReadLong();
            Vector3 center = exit.ReadVector3();
            if (world == ZNet.instance.GetWorldUID() && !player.IsDead() &&
                player.transform.position.y > center.y + 100 && Utils.DistanceXZ(player.transform.position, center) < 40)
            {
                GauntletPlayers.MoveLocal(center + Vector3.up, Quaternion.identity);
            }
            player.m_customData.Remove(ReturnKey);
        }

        private void Update()
        {
            if (!Player.m_localPlayer || !ZNet.instance) return;
            if ((room || portal) && GauntletHud.Current == null) Sync(null);
            if (!room)
            {
                if (Player.m_localPlayer.m_customData.ContainsKey(ReturnKey)) Recover(Player.m_localPlayer);
                return;
            }
            if (RunSnapshot.ActiveRun == 0 || !Player.m_localPlayer.m_customData.ContainsKey(ReturnKey)) return;
            Vector3 pos = Player.m_localPlayer.transform.position;
            if (pos.y > surface.y + 100 && !Contains(Floor(surface), pos))
                GauntletPlayers.MoveLocal(surface + Vector3.up, Quaternion.identity);
        }

        // CheckDeath runs after ordinary mitigation and Undying. A knockout sends the
        // fighter out with their inventory intact, so a tombstone is never sealed inside.
        [HarmonyPatch(typeof(Character), nameof(Character.CheckDeath))]
        private static class Knockout
        {
            private static bool Prefix(Character __instance)
            {
                if (__instance != Player.m_localPlayer || !Inside || __instance.GetHealth() > 0 ||
                    RunSnapshot.ActiveRun == 0 || GauntletHud.Current?.Phase != RunPhase.Trial) return true;
                __instance.SetHealth(Mathf.Max(1, __instance.GetMaxHealth() * .25f));
                if (!down)
                {
                    down = true;
                    GauntletPlayers.MoveLocal(surface + Vector3.up, Quaternion.identity);
                    ArenaProps.ToHost(GauntletRun.FallenRpc, RunSnapshot.ActiveRun, GauntletHud.Current.SecretWave);
                }
                return false;
            }
        }

        private static void Solid(GameObject go, Vector3 center, Vector3 size)
        {
            go.layer = LayerMask.NameToLayer(go == room ? "static_solid" : "piece");
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        private static void BuildRoom()
        {
            room = new GameObject("Gauntlet vault");
            Transform t = room.transform;
            t.position = Floor(surface);
            Solid(room, Vector3.down * .5f, new Vector3(26, 1, 26));
            Solid(room, Vector3.up * 8.5f, new Vector3(26, 1, 26));
            for (int x = -10; x <= 10; x += 4)
            for (int z = -10; z <= 10; z += 4)
            {
                TrapModels.Scenery(ArenaLayout.Floor, t, new Vector3(x, -.52f, z));
                TrapModels.Scenery(ArenaLayout.Floor, t, new Vector3(x, 8.5f, z));
            }
            for (int side = 0; side < 4; ++side)
            {
                int yaw = side * 90;
                Quaternion turn = Quaternion.Euler(0, yaw, 0);
                Solid(room, turn * new Vector3(0, 4, 12.5f), side % 2 == 0 ? new Vector3(26, 8, 1) : new Vector3(1, 8, 26));
                for (int row = 0; row < 4; row++)
                for (int x = -10; x <= 10; x += 4)
                    TrapModels.Scenery(ArenaLayout.Wall, t, turn * new Vector3(x, 1 + 2 * row, 12.5f), yaw);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 at = turn * new Vector3(6 * i, .65f, 11.6f);
                    GameObject flame = TrapModels.Scenery(ArenaLayout.Torch, t, at, yaw);
                    if (!flame || !flame.GetComponentInChildren<Light>())
                        Glow(t, at + Vector3.up, new Color(1, .46f, .13f), 9, 1.5f);
                }
            }
            Glow(t, Vector3.up * 5, new Color(.34f, .54f, .65f), 13, .7f);
        }

        internal static Light Glow(Transform parent, Vector3 point, Color color, float range, float intensity)
        {
            var go = new GameObject("Vault light");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = point;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
            return light;
        }

        internal static Vector3 BarrelOffset(int slot) => Quaternion.Euler(0, 60 * slot, 0) * Vector3.forward * 1.42f;

        private static void UpdateBarrels(int value)
        {
            supplies = value;
            for (int i = 0; i < barrels.Length; i++)
            {
                int hits = SecretTrial.Hits(value, i);
                if (hits == 0)
                {
                    if (barrels[i]) Destroy(barrels[i].gameObject);
                    barrels[i] = null;
                    continue;
                }
                if (!barrels[i])
                {
                    var go = new GameObject("Camp provisions");
                    go.transform.SetParent(room.transform, false);
                    go.transform.localPosition = BarrelOffset(i);
                    Solid(go, Vector3.up * .64f, new Vector3(1.1f, 1.28f, 1.1f));
                    var model = TrapModels.Scenery(ArenaLayout.Barrel, go.transform, Vector3.zero, 60 * i);
                    if (model) model.transform.localScale *= 1.35f;
                    barrels[i] = go.AddComponent<StaticTarget>();
                    go.AddComponent<TrialBarrel>().Slot = i;
                    Glow(go.transform, Vector3.up * 1.5f, Color.yellow, 2.4f, 1.2f);
                }
                barrels[i].GetComponentInChildren<Light>().color = hits <= 2 ? Color.red : new Color(1, .7f, .27f);
            }
        }

        // On the peer simulating the raider, direct the normal attack at real cover.
        // A defender can draw aggro at close range or intercept the projectile.
        [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateTarget))]
        private static class RaidTargets
        {
            private static void Postfix(MonsterAI __instance)
            {
                if (!room || supplies == 0 || !__instance.m_nview || !__instance.m_nview.IsValid() ||
                    __instance.m_nview.GetZDO().GetInt(TrialKey) != 15) return;
                Vector3 from = __instance.transform.position;
                Player defender = Player.GetClosestPlayer(from, 2.8f);
                if (defender && !defender.IsDead())
                {
                    __instance.m_targetCreature = defender;
                    __instance.m_targetStatic = null;
                    return;
                }
                float nearest = float.MaxValue;
                StaticTarget closest = null;
                foreach (StaticTarget barrel in barrels)
                {
                    if (!barrel) continue;
                    float distance = (from - barrel.transform.position).sqrMagnitude;
                    if (distance < nearest) { nearest = distance; closest = barrel; }
                }
                if (!closest) return;
                __instance.m_targetCreature = null;
                __instance.m_targetStatic = closest;
                __instance.m_lastKnownTargetPos = closest.GetCenter();
            }
        }
    }

    internal sealed class TrialBarrel : MonoBehaviour, IDestructible
    {
        internal int Slot;
        public DestructibleType GetDestructibleType() => DestructibleType.Default;

        public void Damage(HitData hit)
        {
            Character attacker = hit?.GetAttacker();
            if (!attacker || !attacker.m_nview || !attacker.m_nview.IsValid() ||
                attacker.m_nview.GetZDO().GetInt(TrialRoom.TrialKey) != 15) return;
            ArenaProps.ToHost(GauntletRun.SupplyRpc, hit.m_attacker, Slot);
        }
    }

    internal sealed class TrialPortal : MonoBehaviour, Hoverable, Interactable
    {
        private Light glow;
        private Material ink;
        private readonly LineRenderer[] rings = new LineRenderer[3];

        private void Awake()
        {
            Color teal = new Color(.12f, 1f, .79f);
            glow = TrialRoom.Glow(transform, Vector3.up * 1.5f, teal, 8, 2);
            Shader shader = Shader.Find("Sprites/Default");
            if (!shader) return;
            ink = new Material(shader);
            for (int i = 0; i < rings.Length; i++)
            {
                var rim = new GameObject("Portal current");
                rim.transform.SetParent(transform, false);
                rim.transform.localPosition = Vector3.up * 1.55f;
                var ring = rings[i] = rim.AddComponent<LineRenderer>();
                ring.sharedMaterial = ink;
                ring.useWorldSpace = false;
                ring.startColor = i == 1 ? Color.white : teal;
                ring.endColor = new Color(.2f, .35f, 1f, 0);
                ring.startWidth = .11f;
                ring.endWidth = .008f;
                ring.positionCount = 65;
                for (int j = 0; j <= 64; j++)
                {
                    float a = j * .145f;
                    ring.SetPosition(j, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (1.34f - .018f * j));
                }
            }
        }

        private void Update()
        {
            glow.intensity = 2 + .45f * Mathf.Sin(Time.time * 3);
            for (int i = 0; i < rings.Length; i++)
                if (rings[i]) rings[i].transform.localRotation = Quaternion.Euler(0, 0, i * 120 + Time.time * 75);
        }

        private void OnDestroy() { if (ink) Destroy(ink); }
        public string GetHoverName() => "Secret portal";
        public float GetHoverOffset() => 0;
        public string GetHoverText()
        {
            HudState hud = GauntletHud.Current;
            if (hud == null || hud.SecretWave == 0) return "";
            int wave = hud.SecretWave;
            string action = hud.OptedIn ? "Withdraw" : "Join the team";
            string perk = GauntletConfig.Perks.Value ? " + 1 perk pick" : "";
            string goal = SecretTrial.Goal(wave);
            return ArenaProps.Localize($"<color=orange>{SecretTrial.Name(wave)}</color> · {SecretTrial.Reward(wave)} coins{perk}\n" +
                goal + "\n" + SecretTrial.Risk(wave) + $"\n{ArenaProps.Key(false)} {action} · Everyone must join");
        }
        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            HudState hud = GauntletHud.Current;
            if (hold || user != Player.m_localPlayer || hud == null || hud.SecretWave == 0 || !RunSnapshot.GearPutAside) return false;
            ArenaProps.ToHost(GauntletRun.PortalRpc, RunSnapshot.ActiveRun, hud.SecretWave);
            return true;
        }
        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    }
}
