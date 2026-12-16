using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Ui
{
    /// <summary>
    /// The gauntlet panel: the way in for someone who has just installed the mod. It opens by
    /// itself once per world on this device (until they tick "Don't show this again")
    /// and with <c>17 - Gauntlet panel / Key</c> (F7) any time. The host and admins set up the
    /// arena and its entrance portal from it, with a preview, instead of the console. Everyone
    /// gets how to play, how to reach an arena, the last run's results and the feedback links.
    /// </summary>
    internal sealed class GauntletPanel : MonoBehaviour
    {
        private enum Page { Home, Setup, HowTo, Join, ConfirmBuild, ConfirmMove }

        public const string FeedbackUrl = "https://github.com/ScottElastic/ValhallaGauntlet/discussions/17";
        public const string BugUrl = "https://github.com/ScottElastic/ValhallaGauntlet/issues/new";
        public const string GuideUrl = "https://github.com/ScottElastic/ValhallaGauntlet/blob/main/docs/player-guide.md";

        private const float Width = 780f;

        /// <summary>The panel opens by itself this long after the player first appears in a world, once nothing else is in the way.</summary>
        private const float WelcomeDelay = 4f;

        private static readonly Color Faint = new Color(0.75f, 0.72f, 0.66f);
        private static readonly Color Done = new Color(0.55f, 0.9f, 0.55f);
        private static readonly Color Warn = new Color(1f, 0.55f, 0.4f);

        private static GauntletPanel instance;

        private GameObject root;
        private RectTransform rect;
        private bool blocking;
        private Page page;
        private float refreshAt;
        private string message = "";
        private float rebuildArmedUntil;

        private ArenaPlacement.Proposal proposal;
        private Button portalButton;
        private bool offerExit;
        private Vector3 moveFrom, moveForward;

        // Cache the local preference lookup for this session. No character or world data leaves the game.
        private ZNet welcomedIn;
        private float playerSeenAt = -1f;

        // Lines and buttons that change while the panel is open.
        private Text status, arenaState, previewState, portalState, messageText, joinText;
        private Button previewButton, findButton, buildButton, rebuildButton, mapButton;
        private Text previewLabel, rebuildLabel;

        public static bool IsOpen => instance && instance.root;

        public static string KeyName => GauntletConfig.PanelKey.Value.ToString();

        private void Awake() => instance = this;

        private void OnDestroy()
        {
            Close();
            if (instance == this) instance = null;
        }

        public static void CloseNow()
        {
            if (instance) instance.Close();
        }

        private void Update()
        {
            Player player = Player.m_localPlayer;
            if (!player || !ZNet.instance)
            {
                if (!ZNet.instance) welcomedIn = null;
                playerSeenAt = -1f;
                if (root || blocking) Close();
                return;
            }

            if (playerSeenAt < 0f) playerSeenAt = Time.time;

            if (welcomedIn != ZNet.instance && GauntletConfig.ShowWelcome.Value && Time.time - playerSeenAt >= WelcomeDelay && CanWelcome(player))
            {
                long world = ZNet.instance.GetWorldUID();
                if (world != 0)
                {
                    if (PlayerPrefs.HasKey(SetupRules.WelcomeKey(world))) welcomedIn = ZNet.instance;
                    else Open(Page.Home);
                }
            }

            if (KeyPressed())
            {
                if (root || blocking) Close();
                else Open(ArenaPlacement.Active && ArenaBuilder.CanManage ? Page.Setup : Page.Home);
                return;
            }

            if (!root)
            {
                if (blocking) Close();
                return;
            }
            if (player.IsDead() || player.IsTeleporting() || PerkPanel.IsOpen || ForgeShopPanel.IsOpen)
            {
                Close();
                return;
            }

            if (Time.unscaledTime >= refreshAt) Refresh();
        }

        /// <summary>Whether now is a good moment for the welcome: in the world, nothing open, no run on.</summary>
        private static bool CanWelcome(Player player)
        {
            if (player.IsDead() || player.InIntro() || player.IsTeleporting() || !Hud.instance) return false;
            if (Menu.IsVisible() || InventoryGui.IsVisible() || Minimap.IsOpen() || StoreGui.IsVisible() || Console.IsVisible() ||
                TextInput.IsVisible() || (Chat.instance && Chat.instance.HasFocus())) return false;
            if (PerkPanel.IsOpen || ForgeShopPanel.IsOpen) return false;
            return GauntletHud.Current == null && !GauntletHud.ScoreVisible && !ArenaPlacement.Active;
        }

        private static bool KeyPressed()
        {
            KeyboardShortcut key = GauntletConfig.PanelKey.Value;
            if (key.MainKey == KeyCode.None) return false;
            if (Console.IsVisible() || (Chat.instance && Chat.instance.HasFocus()) || TextInput.IsVisible()) return false;
            if (!IsOpen && (Menu.IsVisible() || InventoryGui.IsVisible() || Minimap.IsOpen() || StoreGui.IsVisible())) return false;
            if (!ZInput.GetKeyDown(key.MainKey, false)) return false;
            return key.Modifiers.All(m => ZInput.GetKey(m, false));
        }

        private void Open(Page to)
        {
            PerkPanel.CloseNow();
            ForgeShopPanel.CloseNow();
            if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
            ArenaDirectory.Forget();
            Show(to);
            if (!root) return;
            welcomedIn = ZNet.instance;
            long world = ZNet.instance.GetWorldUID();
            if (world != 0 && !PlayerPrefs.HasKey(SetupRules.WelcomeKey(world)))
            {
                PlayerPrefs.SetInt(SetupRules.WelcomeKey(world), 1);
                PlayerPrefs.Save();
            }
            if (!blocking)
            {
                GUIManager.BlockInput(true);
                blocking = true;
            }
        }

        private void Close()
        {
            if (root) Destroy(root);
            root = null;
            rect = null;
            message = "";
            if (blocking)
            {
                GUIManager.BlockInput(false);
                blocking = false;
            }
        }

        /// <summary>Builds a page, replacing whatever the panel showed.</summary>
        private void Show(Page to)
        {
            if ((to == Page.Setup || to == Page.ConfirmBuild || to == Page.ConfirmMove) && !ArenaBuilder.CanManage)
                to = Page.Home;
            offerExit = to == Page.Home && ArenaPortal.CanLeave(Player.m_localPlayer, out _);
            if (root) Destroy(root);
            root = null;
            status = arenaState = previewState = portalState = messageText = joinText = null;
            portalButton = previewButton = findButton = buildButton = rebuildButton = mapButton = null;
            previewLabel = rebuildLabel = null;
            page = to;
            rebuildArmedUntil = 0f;

            float height = to switch
            {
                Page.Home => HomeHeight(),
                Page.Setup => 720f,
                Page.ConfirmBuild => 400f,
                Page.ConfirmMove => 400f,
                Page.HowTo => 690f,
                _ => 520f,
            };
            if (!MakePanel(height))
            {
                Close(); // never leave input blocked behind a panel that isn't there
                return;
            }

            switch (to)
            {
                case Page.Home: BuildHome(); break;
                case Page.Setup: BuildSetup(); break;
                case Page.ConfirmBuild: Confirmation(false); break;
                case Page.ConfirmMove: Confirmation(true); break;
                case Page.HowTo: BuildHowTo(); break;
                default: BuildJoin(); break;
            }

            Refresh();
        }

        private bool MakePanel(float height)
        {
            Transform parent = GUIManager.CustomGUIFront ? GUIManager.CustomGUIFront.transform : null;
            if (!parent || !GUIManager.Instance.AveriaSerifBold) return false;
            root = GUIManager.Instance.CreateWoodpanel(parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                Width, height, false);
            root.name = "ValhallaGauntletPanel";
            rect = (RectTransform)root.transform;
            if (parent is RectTransform canvas)
            {
                float fit = Mathf.Min(1f, (canvas.rect.width - 24f) / Width, (canvas.rect.height - 24f) / height);
                rect.localScale = Vector3.one * Mathf.Max(0.35f, fit);
            }

            return true;
        }

        // ---- Home: the welcome

        private bool ShowResultsButton => GauntletHud.HasScore;

        private float HomeHeight() => 610f + (offerExit ? 56f : 0f) + (ShowResultsButton ? 56f : 0f);

        private void BuildHome()
        {
            bool manage = ArenaBuilder.CanManage;
            Title("VALHALLA GAUNTLET", 18f, 54);
            Label(Font, 22, GUIManager.Instance.ValheimBeige, 80f, 30f, "The gods await your challenge.");
            status = Label(Font, 18, GUIManager.Instance.ValheimYellow, 118f, 50f, "");

            float y = 178f;
            if (offerExit) AddButton("Leave Arena", 0f, ref y, () =>
            {
                message = ArenaPortal.Leave();
                if (message == null) Close();
                else Refresh();
            });
            if (manage) AddButton(ArenaDirectory.Arenas.Count > 0 ? "Arena Setup" : "Create an Arena", 0f, ref y, () => Show(Page.Setup));
            AddButton("How to Play", 0f, ref y, () => Show(Page.HowTo));
            AddButton("Join an Existing Arena", 0f, ref y, () => Show(Page.Join));
            if (ShowResultsButton)
            {
                AddButton("Last Run's Results", 0f, ref y, () =>
                {
                    Close();
                    GauntletHud.ShowLastScore();
                });
            }

            AddButton("Dismiss", 0f, ref y, Close);
            if (!manage)
            {
                Label(Font, 15, Faint, y - 4f, 22f, "Only the host or an admin can create an arena.");
                y += 18f;
            }

            y += 14f;
            Label(Font, 16, Faint, y, 44f, "Enjoying Valhalla Gauntlet? Tell us your highest wave, favorite curse or what you'd change.");
            y += 48f;
            Button(-120f, y, 220f, 40f, "Share Feedback", () => OpenUrl(FeedbackUrl));
            Button(120f, y, 220f, 40f, "Report a Bug", () => OpenUrl(BugUrl));
            y += 56f;
            Toggle(y, "Don't welcome me in new worlds", !GauntletConfig.ShowWelcome.Value,
                on => GauntletConfig.ShowWelcome.Value = !on);
            y += 36f;
            Label(Font, 15, Faint, y, 22f, $"Press [{KeyName}] any time to open this panel. [Esc] closes it.");
            y += 22f;
            Label(Font, 13, Faint, y, 20f, $"Valhalla Gauntlet {ValhallaGauntletPlugin.PluginVersion}");
        }

        private static string HomeStatus()
        {
            Player player = Player.m_localPlayer;
            if (!player) return "";
            HudState hud = GauntletHud.Current;
            if (hud != null) return $"A run is on: wave {hud.Wave}. Fight well!";
            if (KnownArenas.SiteAt(player.transform.position) != null)
                return "You're in the arena. Gather at the rune stone and press E to begin.";

            bool manage = ArenaBuilder.CanManage;
            if (ArenaDirectory.Nearest(player.transform.position, out ArenaDirectory.KnownArena arena))
            {
                string where = Where(arena.Center);
                string update = arena.Outdated && manage ? " It needs a rebuild for this version: open Arena Setup near it." : "";
                if (arena.OutsideDoor.HasValue && !ArenaBuilder.RunActive)
                    return $"Walk in at the torchlit armory doors {Where(arena.OutsideDoor.Value)}, or use the portal.";
                return $"This world has an arena {where}.{update}";
            }

            return manage
                ? "No arena in this world yet. Create one in a couple of minutes, no console needed."
                : "No arena found yet. Look for the gauntlet's portal, or ask your host to create an arena.";
        }

        // ---- Setup: building the arena and its portal

        private void BuildSetup()
        {
            Title("Arena Setup", 16f, 42);

            float y = 66f;
            Heading("1 · Place the entrance portal", y);
            portalState = Label(Font, 17, GUIManager.Instance.ValheimBeige, y + 28f, 24f, "", TextAnchor.MiddleLeft);
            Label(Font, 15, Faint, y + 52f, 44f,
                "We recommend world spawn. After a wipe, Vikings without a bed respawn there. Face clear ground. " +
                "The portal appears 4 m ahead. Leave it here and build the arena elsewhere.",
                TextAnchor.UpperLeft);
            y += 102f;
            portalButton = Button(0f, y, 300f, 42f, "Place Portal Here", PlaceEntrance);
            y += 58f;

            Heading("2 · Build the arena", y);
            arenaState = Label(Font, 17, GUIManager.Instance.ValheimBeige, y + 28f, 24f, "", TextAnchor.MiddleLeft);
            Label(Font, 15, Faint, y + 52f, 44f,
                "Keep the walls over 40 m from the entrance. Face the way the armory should go. Green fits, red tells " +
                $"you what to change. Press [{KeyName}] again to review the site.",
                TextAnchor.UpperLeft);
            y += 104f;
            previewButton = Button(-240f, y, 220f, 42f, "Preview Here", () =>
            {
                if (ArenaPlacement.Active && !ArenaPlacement.Searching)
                {
                    ArenaPlacement.Stop();
                    message = "Preview stopped.";
                    Refresh();
                    return;
                }

                message = ArenaPlacement.StartFollowing();
                if (ArenaPlacement.Active) Close();
                else Refresh();
            });
            previewLabel = previewButton.GetComponentInChildren<Text>();
            findButton = Button(0f, y, 240f, 42f, "Find a Spot Near Me", () =>
            {
                message = ArenaPlacement.StartSearch();
                if (ArenaPlacement.Active) Close();
                else Refresh();
            });
            buildButton = Button(240f, y, 220f, 42f, "Build the Arena", () =>
            {
                if (!ArenaPlacement.Ready) return;
                proposal = ArenaPlacement.Review();
                Show(Page.ConfirmBuild);
            });
            y += 50f;
            previewState = Label(Font, 16, Faint, y, 44f, "");
            y += 48f;
            rebuildButton = Button(-140f, y, 260f, 38f, "Rebuild Nearby Arena", Rebuild);
            rebuildLabel = rebuildButton.GetComponentInChildren<Text>();
            Label(Font, 14, Faint, y + 2f, 36f,
                "Updates an older arena in place, keeping its records. Empty its chests and wardrobes first.",
                TextAnchor.MiddleLeft, left: Width / 2f + 20f, right: 40f);
            y += 54f;

            Heading("3 · Start a run", y);
            Label(Font, 15, Faint, y + 28f, 44f,
                "Use the portal or walk through the torchlit doors behind the armory. Outside doors lock for the run. " +
                "Through the inner gate, press E at the rune stone once everyone is inside.",
                TextAnchor.UpperLeft);
            y += 80f;
            messageText = Label(Font, 16, GUIManager.Instance.ValheimYellow, y, 52f, "");
            Button(-120f, 662f, 200f, 40f, "Back", () => Show(Page.Home));
            Button(120f, 662f, 200f, 40f, "Close", Close);
        }

        private void PlaceEntrance()
        {
            Player player = Player.m_localPlayer;
            if (!player || !ArenaBuilder.CanManage || ArenaBuilder.RunActive) return;
            ArenaDirectory.Forget();
            if (ArenaDirectory.EntrancePortals.Count > 0)
            {
                moveFrom = player.transform.position;
                moveForward = player.transform.forward;
                Show(Page.ConfirmMove);
                return;
            }
            message = ArenaPortal.Place();
            Refresh();
        }

        private void Confirmation(bool moving)
        {
            Title(moving ? "Move the entrance?" : "Build the arena?", 24f, 42);
            Label(Font, 22, GUIManager.Instance.ValheimYellow, 92f, 56f, moving
                ? "The old entrance will disappear for everyone."
                : $"The center is {Where(proposal.Center)}. The site extends about {proposal.Radius:0} m from it.");
            Label(Font, 19, GUIManager.Instance.ValheimBeige, 154f, 124f, moving
                ? "The new entrance will stand 4 m ahead of you. Tell your party where to find it. Their old map pins will stay in place."
                : "Building permanently levels and paves the ground. It clears trees, rocks and ruins. Removing the arena later won't restore the terrain.\n\nUse a test world if you're unsure.");
            Button(-149f, 310f, 240f, 48f, "Cancel", () => Show(Page.Setup));
            Button(149f, 310f, 260f, 48f, moving ? "Move Entrance" : "Confirm Build", () =>
            {
                if (page != (moving ? Page.ConfirmMove : Page.ConfirmBuild)) return;
                Player player = Player.m_localPlayer;
                if (!player || !ArenaBuilder.CanManage || ArenaBuilder.RunActive) { Close(); return; }
                if (!moving)
                {
                    message = string.Join(" ", ArenaPlacement.Build(proposal).ToArray());
                    if (!ArenaPlacement.Active) { Show(Page.Home); return; }
                }
                else if (Vector3.Distance(moveFrom, player.transform.position) > 0.25f ||
                    Vector3.Angle(moveForward, player.transform.forward) > 1f)
                    message = "You moved. Check the new entrance position and try again.";
                else message = ArenaPortal.Place();
                ArenaDirectory.Forget();
                Show(Page.Setup);
            });
        }

        private void Rebuild()
        {
            if (Time.unscaledTime > rebuildArmedUntil)
            {
                rebuildArmedUntil = Time.unscaledTime + 5f;
                message = "Rebuilding replaces every arena piece, and with them anything left in its chests and wardrobes. Click again to rebuild.";
                Refresh();
                return;
            }

            rebuildArmedUntil = 0f;
            Player player = Player.m_localPlayer;
            message = player ? string.Join(" ", ArenaBuilder.RebuildNear(player.transform.position).ToArray()) : "";
            ArenaDirectory.Forget();
            Refresh();
        }

        // ---- How to play

        private void BuildHowTo()
        {
            Title("How to Play", 16f, 42);
            const string body =
                "<color=#FFB75E>Start.</color> Gather in the arena or its armory and press E at the rune stone. Shift+E picks " +
                "Easy, Normal or Hard first. Your own gear and skills are put aside and come back when the run ends.\n\n" +
                "<color=#FFB75E>Between waves</color> the armory restocks your gear and food. Press P to choose your path " +
                "(warrior, archer or mage), then your perks, and from wave 10 your ultimates (R and F). Ring the ready bell " +
                "to skip the wait.\n\n" +
                "<color=#FFB75E>Every wave</color> can bring curses, traps and harpoon chains. Vote at the rune stone to take " +
                "on an extra curse for more coins and perk picks.\n\n" +
                "<color=#FFB75E>Spend coins</color> at the forges: upgrades at the Forge, companions and ballistas at the Black Forge.\n\n" +
                "<color=#FFB75E>Secret portals</color> open after waves 5, 10, 15, 20 and 25. Everyone presses E on it to go in. " +
                "Win 10 coins and a perk pick. A failed objective costs all run coins. A party wipe ends the run.\n\n" +
                "<color=#FFB75E>Fallen?</color> Watch from the gallery and press 4 for a free ballista. You're back at the next break.\n\n" +
                "<color=#FFB75E>Done?</color> Shift+E twice at the rune stone ends a run early.";
            Text text = Label(Font, 17, GUIManager.Instance.ValheimBeige, 70f, 520f, body, TextAnchor.UpperLeft);
            text.supportRichText = true;
            Button(-230f, 622f, 200f, 40f, "Back", () => Show(Page.Home));
            Button(0f, 622f, 220f, 40f, "Player Guide", () => OpenUrl(GuideUrl));
            Button(230f, 622f, 200f, 40f, "Close", Close);
        }

        // ---- Join

        private void BuildJoin()
        {
            Title("Join an Existing Arena", 16f, 42);
            joinText = Label(Font, 17, GUIManager.Instance.ValheimBeige, 70f, 300f, "", TextAnchor.UpperLeft);
            joinText.supportRichText = true;
            mapButton = Button(0f, 384f, 320f, 42f, "Mark It on My Map", MarkMap);
            messageText = Label(Font, 16, GUIManager.Instance.ValheimYellow, 432f, 24f, "");
            Button(-120f, 462f, 200f, 40f, "Back", () => Show(Page.Home));
            Button(120f, 462f, 200f, 40f, "Close", Close);
        }

        private static string JoinText(out bool canMark)
        {
            canMark = false;
            Player player = Player.m_localPlayer;
            if (!player) return "";
            var lines = new List<string>();
            if (KnownArenas.SiteAt(player.transform.position) != null)
            {
                lines.Add("From the armory, go through the inner iron gate. The rune stone is on your right. Press E to start once everyone is here.");
            }
            else
            {
                lines.Add("Look for <color=#FFB75E>Portal to the Valhalla Gauntlet</color> near world spawn. It leads upstairs in the armory.");
                Vector3 me = player.transform.position;
                if (ArenaDirectory.EntrancePortals.Count > 0)
                {
                    Vector3 portal = ArenaDirectory.EntrancePortals.OrderBy(p => Utils.DistanceXZ(p, me)).First();
                    lines.Add($"The nearest entrance portal this game knows of is {Where(portal)}.");
                    canMark = true;
                }

                if (ArenaDirectory.Nearest(me, out ArenaDirectory.KnownArena arena))
                {
                    if (arena.OutsideDoor.HasValue)
                        lines.Add($"On foot, look for the torchlit Armory sign {Where(arena.OutsideDoor.Value)}. " +
                                  "The outside doors lock from the start of a run until it ends.");
                    else lines.Add($"The arena is {Where(arena.Center)}. This older arena has no outside doors.");
                    canMark = true;
                }

                if (!canMark) lines.Add("This game doesn't know where either is yet: they show up here once you've been near them, or once the host has built them.");
            }

            if (ArenaDirectory.EntrancePortals.Count == 0)
                lines.Add($"No entrance? Ask your host or admin to press [{KeyName}] near world spawn and choose Place Portal Here in setup.");
            lines.Add($"Everyone in the world needs Valhalla Gauntlet {ValhallaGauntletPlugin.PluginVersion.Substring(0, ValhallaGauntletPlugin.PluginVersion.LastIndexOf('.'))}.x, the host or server too.");
            return string.Join("\n\n", lines.ToArray());
        }

        private void MarkMap()
        {
            Player player = Player.m_localPlayer;
            if (!player || !Minimap.instance) return;
            int pins = 0;
            if (ArenaDirectory.Nearest(player.transform.position, out ArenaDirectory.KnownArena arena))
            {
                if (arena.OutsideDoor.HasValue) Pin(arena.OutsideDoor.Value, "Armory doors");
                Pin(arena.Center, "Valhalla Gauntlet");
                pins++;
            }

            foreach (Vector3 portal in ArenaDirectory.EntrancePortals)
            {
                Pin(portal, "Gauntlet portal");
                pins++;
            }

            message = pins == 0 ? "Nothing to mark yet." : "Marked on your map. Press M to see it.";
            Refresh();
        }

        /// <summary>Pins a place on the map once: a second click doesn't add a second pin, and the player's own pins are left alone.</summary>
        private static void Pin(Vector3 at, string name)
        {
            if (Minimap.instance.m_pins.Any(p => p.m_name == name && Utils.DistanceXZ(p.m_pos, at) < 5f)) return;
            Minimap.instance.AddPin(at, Minimap.PinType.Icon3, name, true, false);
        }

        // ---- Keeping the open page up to date

        private void Refresh()
        {
            refreshAt = Time.unscaledTime + 0.5f;
            if (!root) return;
            Player player = Player.m_localPlayer;
            if (!player) return;

            if (status) status.text = !string.IsNullOrEmpty(message) ? message :
                offerExit && !ArenaBuilder.RunActive ? "No portal out? Leave Arena takes you to clear ground outside the walls." : HomeStatus();
            if (messageText) messageText.text = message;

            if (page == Page.Setup)
            {
                ZNetView table = ArenaBuilder.FindTable(player.transform.position, out _);
                bool outdated = ArenaBuilder.IsOutdated(table);
                if (table)
                {
                    arenaState.text = outdated
                        ? "An arena stands here, built for an older version: rebuild it below."
                        : table.GetZDO().GetInt(ArenaPieces.LayoutKey) < ArenaLayout.OutsideDoorVersion
                            ? "Playable. Rebuild to add outside armory doors."
                            : $"Done: an arena stands {Where(table.transform.position)}.";
                    arenaState.color = outdated ? Warn : Done;
                }
                else if (ArenaDirectory.Nearest(player.transform.position, out ArenaDirectory.KnownArena arena))
                {
                    arenaState.text = $"Done: this world's arena is {Where(arena.Center)}. You can build another well away from it.";
                    arenaState.color = Done;
                }
                else
                {
                    arenaState.text = "No arena yet.";
                    arenaState.color = GauntletHud.Current != null ? Warn : GUIManager.Instance.ValheimBeige;
                }

                bool runOn = ArenaBuilder.RunActive;
                bool entrance = ArenaDirectory.EntrancePortals.Count > 0;
                portalButton.interactable = !runOn;
                portalButton.GetComponentInChildren<Text>().text = entrance ? "Move Entrance Here" : "Place Portal Here";
                string preview = ArenaPlacement.Status;
                previewState.text = runOn ? "A run is on: arena setup waits until it ends." :
                    !entrance ? SetupRules.NeedsEntrance : preview != "" ? preview : "The preview is off.";
                previewState.color = runOn || !entrance ? Warn : ArenaPlacement.Ready ? Done : ArenaPlacement.Active && !ArenaPlacement.Searching ? Warn : Faint;
                previewLabel.text = ArenaPlacement.Active && !ArenaPlacement.Searching ? "Stop Preview" : "Preview Here";
                previewButton.interactable = !runOn && (entrance || ArenaPlacement.Active);
                findButton.interactable = !runOn && entrance && !ArenaPlacement.Searching;
                buildButton.interactable = !runOn && entrance && ArenaPlacement.Ready;
                rebuildButton.gameObject.SetActive(table);
                rebuildButton.interactable = !runOn;
                rebuildLabel.text = Time.unscaledTime <= rebuildArmedUntil ? "Click Again to Rebuild" : outdated ? "Rebuild (Needed)" : "Rebuild Nearby Arena";

                IReadOnlyList<Vector3> portals = ArenaDirectory.EntrancePortals;
                if (portals.Count > 0)
                {
                    Vector3 me = player.transform.position;
                    portalState.text = $"Done: the entrance portal stands {Where(portals.OrderBy(p => Utils.DistanceXZ(p, me)).First())}.";
                    portalState.color = Done;
                }
                else
                {
                    portalState.text = "No entrance portal yet.";
                    portalState.color = GUIManager.Instance.ValheimBeige;
                }
            }
            else if (page == Page.Join)
            {
                joinText.text = JoinText(out bool canMark);
                mapButton.gameObject.SetActive(canMark);
            }
        }

        /// <summary>"here", or "120 m north-east of you".</summary>
        private static string Where(Vector3 at)
        {
            Player player = Player.m_localPlayer;
            if (!player) return "nearby";
            Vector3 offset = at - player.transform.position;
            float distance = Utils.DistanceXZ(at, player.transform.position);
            if (distance < 10f) return "right here";
            return $"{distance:0} m {SiteSearch.Compass(offset.x, offset.z)} of you";
        }

        private void OpenUrl(string url)
        {
            Application.OpenURL(url);
            message = "Opened in your web browser. Thank you!";
            Jotunn.Logger.LogInfo($"Opened {url}");
            Refresh();
        }

        // ---- Building blocks

        private static Font Font => GUIManager.Instance.AveriaSerifBold;

        private void Title(string text, float top, int size)
        {
            Font norse = GUIManager.Instance.NorseBold ? GUIManager.Instance.NorseBold : Font;
            Text title = Label(norse, size, GUIManager.Instance.ValheimOrange, top, size + 10f, text);
            title.resizeTextForBestFit = false;
        }

        private void Heading(string text, float top) =>
            Label(Font, 22, GUIManager.Instance.ValheimOrange, top, 28f, text, TextAnchor.MiddleLeft);

        private void AddButton(string label, float x, ref float top, UnityAction onClick)
        {
            Button(x, top, 360f, 46f, label, onClick);
            top += 56f;
        }

        private Button Button(float x, float top, float width, float height, string label, UnityAction onClick)
        {
            GameObject go = GUIManager.Instance.CreateButton(label, rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(x, -top - height / 2f), width, height);
            Button button = go.GetComponent<Button>();
            button.onClick.AddListener(onClick);
            return button;
        }

        private void Toggle(float top, string label, bool on, UnityAction<bool> changed)
        {
            GameObject go = GUIManager.Instance.CreateToggle(rect, 28f, 28f);
            var toggleRect = (RectTransform)go.transform;
            toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(0.5f, 1f);
            toggleRect.pivot = new Vector2(0.5f, 0.5f);
            toggleRect.anchoredPosition = new Vector2(-180f, -top - 15f);
            Toggle toggle = go.GetComponent<Toggle>();
            toggle.isOn = on;
            toggle.onValueChanged.AddListener(changed);
            Label(Font, 17, GUIManager.Instance.ValheimBeige, top, 30f, label, TextAnchor.MiddleLeft, left: Width / 2f - 156f, right: 40f);
        }

        private Text Label(Font font, int size, Color color, float top, float height, string value,
            TextAnchor align = TextAnchor.MiddleCenter, float left = 48f, float right = 48f) =>
            Label(rect, font, size, color, top, height, value, align, left, right);

        private static Text Label(RectTransform parent, Font font, int size, Color color, float top, float height, string value,
            TextAnchor align, float left, float right)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.offsetMin = new Vector2(left, -top - height);
            r.offsetMax = new Vector2(-right, -top);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Max(10, size - 5);
            text.resizeTextMaxSize = size;
            text.text = value;
            return text;
        }

        [HarmonyPatch(typeof(Menu), nameof(Menu.Update))]
        private static class EscapeCloses
        {
            private static bool Prefix()
            {
                if (!IsOpen || !ZInput.GetKeyDown(KeyCode.Escape, false)) return true;
                CloseNow();
                return false;
            }
        }
    }
}
