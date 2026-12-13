using System.Collections.Generic;
using UnityEngine;

namespace ValhallaGauntlet.Run
{
    internal sealed partial class GauntletArt
    {
        private sealed partial class Disguise
        {
            private readonly HashSet<string> logAnimations = new(System.StringComparer.OrdinalIgnoreCase);

            // The inactive visual never runs LevelEffects.Start. Supply its own Character for
            // Valheim's material lookup, then run only the visual half of a two-star level-up.
            // Never call SetLevel, change the player's scale, or touch a live creature.
            private static bool TwoStars(GameObject copy)
            {
                const int level = 3;
                Character troll = copy.GetComponent<Character>();
                bool applied = false;
                foreach (var fx in copy.GetComponentsInChildren<LevelEffects>(true))
                {
                    if (!troll || fx.m_levelSetups == null || fx.m_levelSetups.Count < level - 1) continue;
                    Vector3 scale = fx.transform.localScale;
                    fx.m_character = troll;
                    fx.SetupLevelVisualization(level);
                    fx.transform.localScale = scale; // Keep TrollHeim's existing camera and reach.
                    applied = true;
                }
                return applied;
            }

            private bool AttachLog(GameObject copy)
            {
                var equipment = copy.GetComponentInChildren<VisEquipment>(true);
                if (!equipment) return false;

                // The two moves share the same appearance. Mount just one visual, never an
                // inventory item, ItemDrop, or live attack. The entire copy is still inactive.
                bool attached = false;
                foreach (string name in new[] { "troll_log_swing_h", "troll_log_swing_v" })
                {
                    GameObject item = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(name) : null;
                    if (!item) item = ZNetScene.instance.GetPrefab(name);
                    if (!item) continue;
                    var drop = item.GetComponent<ItemDrop>();
                    var attack = drop ? drop.m_itemData?.m_shared?.m_attack : null;
                    if (attack != null && !string.IsNullOrEmpty(attack.m_attackAnimation))
                    {
                        logAnimations.Add(attack.m_attackAnimation);
                        for (int i = 0; i < attack.m_attackRandomAnimations; i++)
                            logAnimations.Add(attack.m_attackAnimation + i);
                    }
                    if (attached) continue;
                    Transform attach = item.transform.Find("attach");
                    if (!attach || !attach.GetComponentInChildren<Renderer>(true)) continue;
                    bool left = drop && drop.m_itemData?.m_shared?.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft;
                    Transform hand = left ? equipment.m_leftHand : equipment.m_rightHand;
                    if (!hand || !hand.IsChildOf(copy.transform)) continue;
                    // Match VisEquipment's world-preserving reparent, including imported hand
                    // bone scaling. Both parents are inside the same inactive costume.
                    var log = Instantiate(attach.gameObject, copy.transform, false);
                    log.transform.SetParent(hand, true);
                    Transform offset = item.transform.Find("equipoffset");
                    log.transform.localPosition = offset ? offset.position : Vector3.zero;
                    log.transform.localRotation = offset ? offset.rotation : Quaternion.identity;
                    log.SetActive(true);
                    attached = true;
                }
                return attached;
            }

            private bool IsLogSwing(string trigger)
            {
                // Also recognize the stock controller if a mod replaces the item definition.
                return logAnimations.Contains(trigger) ||
                       string.Equals(trigger, "swing_logh", System.StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(trigger, "swing_logv", System.StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
