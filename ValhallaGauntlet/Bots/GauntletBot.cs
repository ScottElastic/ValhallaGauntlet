using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Bots
{
    /// <summary>
    /// A bot viking: a stand-in for another player, to try runs with more fighters alone. It
    /// takes a gear station, counts toward wave size and the table, wears and swings the gear
    /// the armory hands out, and fights the waves.
    ///
    /// The host's run gives the orders through the bot's network object (name, gear, health,
    /// where to wait, whether to fight). This component carries them out on whichever game
    /// simulates the bot, which is the host unless another player is nearer.
    /// </summary>
    internal class GauntletBot : MonoBehaviour
    {
        /// <summary>The run a bot belongs to. Non-zero marks a character as a bot.</summary>
        public static readonly int RunKey = "ValhallaGauntlet.BotRun".GetStableHashCode();
        public static readonly int NameKey = "ValhallaGauntlet.BotName".GetStableHashCode();
        public static readonly int GearKey = "ValhallaGauntlet.BotGear".GetStableHashCode();
        public static readonly int HealthKey = "ValhallaGauntlet.BotHealth".GetStableHashCode();
        public static readonly int HomeKey = "ValhallaGauntlet.BotHome".GetStableHashCode();
        public static readonly int FightKey = "ValhallaGauntlet.BotFight".GetStableHashCode();

        public static readonly string[] Names =
        {
            "Astrid", "Bjorn", "Sigrid", "Leif", "Freydis", "Ragnar", "Gudrun", "Halfdan",
        };

        private const float TickSeconds = 0.5f;
        private const float SearchRange = 80f;
        private const int MaxWeapons = 3;

        /// <summary>Health regained per second, as a share of the most: slow in a fight, quick between waves.</summary>
        private const float FightRegen = 0.01f;
        private const float RestRegen = 0.05f;

        private static readonly Vector3[] SkinTones =
        {
            new Vector3(1f, 1f, 1f), new Vector3(0.9f, 0.8f, 0.7f), new Vector3(0.7f, 0.55f, 0.45f), new Vector3(0.5f, 0.38f, 0.3f),
        };

        private static readonly Vector3[] HairColors =
        {
            new Vector3(1f, 0.85f, 0.55f), new Vector3(0.45f, 0.3f, 0.2f), new Vector3(0.7f, 0.3f, 0.15f),
            new Vector3(0.12f, 0.1f, 0.09f), new Vector3(0.6f, 0.6f, 0.6f),
        };

        private ZNetView nview;
        private Humanoid humanoid;
        private MonsterAI ai;
        private string equipped;
        private float timer;

        private void Awake()
        {
            nview = GetComponent<ZNetView>();
            humanoid = GetComponent<Humanoid>();
            ai = GetComponent<MonsterAI>();
        }

        private void Update()
        {
            if (!nview || !nview.IsValid() || !nview.IsOwner() || !humanoid || !ai || humanoid.IsDead()) return;
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = TickSeconds;

            ZDO zdo = nview.GetZDO();
            bool fight = zdo.GetBool(FightKey);
            KeepHealth(zdo, fight);
            KeepGear(zdo);
            if (fight) Fight(zdo);
            else Rest(zdo);
        }

        private void KeepHealth(ZDO zdo, bool fight)
        {
            float max = zdo.GetFloat(HealthKey);
            if (max <= 0f) return;
            if (Mathf.Abs(humanoid.GetMaxHealth() - max) > 0.5f) humanoid.SetMaxHealth(max);
            if (humanoid.GetHealth() < max) humanoid.Heal(max * (fight ? FightRegen : RestRegen) * TickSeconds, false);
        }

        /// <summary>Makes the inventory match the gear list: wears the armor and shield, holds the newest weapon.</summary>
        private void KeepGear(ZDO zdo)
        {
            string gear = zdo.GetString(GearKey);
            if (gear == equipped || humanoid.InAttack()) return;
            equipped = gear;

            humanoid.UnequipAllItems();
            Inventory inventory = humanoid.GetInventory();
            inventory.RemoveAll();

            ItemDrop.ItemData weapon = null;
            foreach (string name in gear.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                ItemDrop.ItemData item = ArmoryStock.MakeItem(name, 1);
                if (item == null || !inventory.AddItem(item)) continue;
                if (IsWeapon(item.m_shared)) weapon = item;
                else humanoid.EquipItem(item, false);
            }

            if (weapon != null) humanoid.EquipItem(weapon, false);
        }

        /// <summary>Goes for the nearest creature of the run when it has nothing to fight, and otherwise keeps up with the players.</summary>
        private void Fight(ZDO zdo)
        {
            Character target = ai.GetTargetCreature();
            if (!target || target.IsDead())
            {
                Character enemy = NearestEnemy(zdo.GetInt(RunKey));
                if (enemy) ai.SetTarget(enemy);
            }

            if (!ai.IsAlerted()) ai.SetAlerted(true);
            Player player = NearestPlayer();
            ai.SetFollowTarget(player ? player.gameObject : null);
        }

        /// <summary>Waits by its gear station.</summary>
        private void Rest(ZDO zdo)
        {
            ai.SetFollowTarget(null);
            ai.SetPatrolPoint(zdo.GetVec3(HomeKey, transform.position));
        }

        private Character NearestEnemy(int run)
        {
            Character best = null;
            float bestDistance = SearchRange;
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!c || c.IsDead() || c.IsPlayer() || GauntletSpawner.GetRunId(c) != run) continue;
                float d = Vector3.Distance(c.transform.position, transform.position);
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = c;
            }

            return best;
        }

        private Player NearestPlayer()
        {
            Player best = null;
            float bestDistance = SearchRange;
            foreach (Player p in Player.GetAllPlayers())
            {
                if (!p || p.IsDead()) continue;
                float d = Vector3.Distance(p.transform.position, transform.position);
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = p;
            }

            return best;
        }

        // ---- Orders from the host's run

        public static bool IsBot(Character character)
        {
            ZNetView view = character ? character.m_nview : null;
            return view && view.IsValid() && view.GetZDO().GetInt(RunKey) != 0;
        }

        /// <summary>A new bot at <paramref name="position"/>, waiting there, with a random look. Returns its id, or none.</summary>
        public static ZDOID Spawn(Vector3 position, Quaternion rotation, int runId, string name, float health,
            List<string> gear, System.Random rng)
        {
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(BotPrefab.Name) : null;
            if (!prefab) return ZDOID.None;

            GameObject go = Object.Instantiate(prefab, position, rotation);
            ZNetView view = go.GetComponent<ZNetView>();
            Humanoid character = go.GetComponent<Humanoid>();
            if (!view || !view.IsValid() || !character)
            {
                Object.Destroy(go);
                return ZDOID.None;
            }

            ZDO zdo = view.GetZDO();
            zdo.Set(RunKey, runId);
            zdo.Set(NameKey, name);
            zdo.Set(HomeKey, position);
            zdo.Set(FightKey, false);
            zdo.Set(HealthKey, health);
            zdo.Set(GearKey, string.Join(",", gear));
            character.SetMaxHealth(health);
            character.SetHealth(health);

            VisEquipment look = go.GetComponent<VisEquipment>();
            if (look)
            {
                bool female = rng.Next(2) == 1;
                look.SetModel(female ? 1 : 0);
                look.SetSkinColor(SkinTones[rng.Next(SkinTones.Length)]);
                look.SetHairColor(HairColors[rng.Next(HairColors.Length)]);
                look.SetHairItem(("Hair" + rng.Next(1, 39)).GetStableHashCode());
                look.SetBeardItem((female ? "BeardNone" : "Beard" + rng.Next(1, 27)).GetStableHashCode());
            }

            return zdo.m_uid;
        }

        /// <summary>Whether a bot is alive, and where.</summary>
        public static bool IsAlive(ZDOID id, out Vector3 position)
        {
            position = Vector3.zero;
            ZDO zdo = id.IsNone() || ZDOMan.instance == null ? null : ZDOMan.instance.GetZDO(id);
            if (zdo == null) return false;
            position = zdo.GetPosition();
            return zdo.GetFloat(ZDOVars.s_health, 1f) > 0f;
        }

        /// <summary>New orders: fight, or wait at <paramref name="home"/>. Also its gear and health.</summary>
        public static void Order(ZDOID id, bool fight, Vector3 home, float health, List<string> gear)
        {
            ZDO zdo = Claim(id);
            if (zdo == null) return;
            zdo.Set(FightKey, fight);
            zdo.Set(HomeKey, home);
            zdo.Set(HealthKey, health);
            zdo.Set(GearKey, string.Join(",", gear));
        }

        public static void SetFighting(ZDOID id, bool fight)
        {
            ZDO zdo = Claim(id);
            zdo?.Set(FightKey, fight);
        }

        /// <summary>Puts a bot somewhere, whoever simulates it, and heals it to full.</summary>
        public static void Move(ZDOID id, Vector3 position, Quaternion rotation, bool heal)
        {
            ZDO zdo = Claim(id);
            if (zdo == null) return;

            ZNetView view = ZNetScene.instance.FindInstance(zdo);
            if (view)
            {
                view.transform.SetPositionAndRotation(position, rotation);
                Rigidbody body = view.GetComponent<Rigidbody>();
                if (body)
                {
                    body.position = position;
                    body.linearVelocity = Vector3.zero;
                }

                Character character = view.GetComponent<Character>();
                if (heal && character) character.SetHealth(character.GetMaxHealth());
            }

            zdo.SetPosition(position);
            zdo.SetRotation(rotation);
        }

        public static void Despawn(ZDOID id)
        {
            if (id.IsNone() || ZDOMan.instance == null) return;
            GauntletSpawner.Destroy(ZDOMan.instance.GetZDO(id));
        }

        /// <summary>Removes loaded bots that don't belong to <paramref name="runId"/> (0: all of them).</summary>
        public static int DespawnOthers(int runId)
        {
            int removed = 0;
            foreach (Character c in Character.GetAllCharacters().ToList())
            {
                if (!IsBot(c) || c.m_nview.GetZDO().GetInt(RunKey) == runId) continue;
                GauntletSpawner.Despawn(c.gameObject);
                removed++;
            }

            return removed;
        }

        /// <summary>
        /// Adds armory gear (oldest first) to a bot's list. A bot keeps its newest few melee
        /// weapons, its newest shield, and the best armor piece of each kind: a bot can't cast, so
        /// a mage robe with less armor than what it wears stays on the rack, as do bows and staves.
        /// </summary>
        public static void AddGear(List<string> gear, IEnumerable<string> names)
        {
            foreach (string name in names)
            {
                ItemDrop.ItemData.SharedData shared = Shared(name);
                if (shared == null) continue;
                if (IsWeapon(shared))
                {
                    gear.Add(name);
                    List<string> weapons = gear.Where(g => IsWeapon(Shared(g))).ToList();
                    if (weapons.Count > MaxWeapons) gear.Remove(weapons[0]);
                }
                else if (IsWorn(shared.m_itemType))
                {
                    ItemDrop.ItemData.ItemType type = shared.m_itemType;
                    bool better = type == ItemDrop.ItemData.ItemType.Shield ||
                                  gear.All(g => Shared(g)?.m_itemType != type || Shared(g).m_armor <= shared.m_armor);
                    if (!better) continue;
                    gear.RemoveAll(g => Shared(g)?.m_itemType == type);
                    gear.Add(name);
                }
            }
        }

        /// <summary>
        /// Health for a bot in a tier: more than a player has with that biome's food, since a bot
        /// can't block, dodge or drink meads.
        /// </summary>
        public static float HealthFor(int tier) => 120f + 40f * Mathf.Max(0, tier);

        private static ZDO Claim(ZDOID id)
        {
            ZDO zdo = id.IsNone() || ZDOMan.instance == null ? null : ZDOMan.instance.GetZDO(id);
            if (zdo != null && !zdo.IsOwner()) zdo.SetOwner(ZDOMan.GetSessionID());
            return zdo;
        }

        private static ItemDrop.ItemData.SharedData Shared(string name)
        {
            GameObject prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(name) : null;
            ItemDrop drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
            return drop ? drop.m_itemData.m_shared : null;
        }

        private static bool IsWeapon(ItemDrop.ItemData.SharedData shared)
        {
            if (shared == null) return false;
            ItemDrop.ItemData.ItemType type = shared.m_itemType;
            if (type != ItemDrop.ItemData.ItemType.OneHandedWeapon && type != ItemDrop.ItemData.ItemType.TwoHandedWeapon &&
                type != ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
            {
                return false;
            }

            Skills.SkillType skill = shared.m_skillType;
            return skill != Skills.SkillType.Bows && skill != Skills.SkillType.Crossbows &&
                   skill != Skills.SkillType.ElementalMagic && skill != Skills.SkillType.BloodMagic;
        }

        private static bool IsWorn(ItemDrop.ItemData.ItemType type) =>
            type == ItemDrop.ItemData.ItemType.Helmet || type == ItemDrop.ItemData.ItemType.Chest ||
            type == ItemDrop.ItemData.ItemType.Legs || type == ItemDrop.ItemData.ItemType.Shoulder ||
            type == ItemDrop.ItemData.ItemType.Shield;

        // ---- Every game

        /// <summary>A bot's own name over its head and on its health bar.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.GetHoverName))]
        private static class BotName
        {
            private static void Postfix(Character __instance, ref string __result)
            {
                if (IsBot(__instance)) __result = __instance.m_nview.GetZDO().GetString(NameKey, __result);
            }
        }

        /// <summary>
        /// Players and bots can't hurt each other, as players can't without PvP. Anything else hurts a
        /// bot less than a player (<see cref="GauntletConfig.BotDamageTaken"/>), since a bot can't
        /// block, dodge or drink meads.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class BotDamage
        {
            private static bool Prefix(Character __instance, object[] __args)
            {
                HitData hit = __args.Length > 1 ? __args[1] as HitData : null;
                if (hit == null) return true;

                bool targetIsBot = IsBot(__instance);
                Character attacker = hit.GetAttacker();
                if (attacker && attacker != __instance)
                {
                    bool botInvolved = targetIsBot || IsBot(attacker);
                    bool bothFriendly = (__instance.IsPlayer() || targetIsBot) && (attacker.IsPlayer() || IsBot(attacker));
                    if (botInvolved && bothFriendly) return false;
                }

                if (targetIsBot) hit.m_damage.Modify(GauntletConfig.BotDamageTaken.Value);
                return true;
            }
        }
    }
}
