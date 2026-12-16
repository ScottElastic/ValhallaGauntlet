using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Ui
{
    /// <summary>
    /// On every game: the perk panel. Between waves, a player with a perk pick opens it with
    /// <c>PerkKey</c> (P) and picks one of the three perks on offer; the pick goes to the host,
    /// which sends the next offer back with the HUD. The panel frees the mouse and holds the
    /// player still while it's open, and closes when the wave starts or the picks run out.
    /// </summary>
    internal class PerkPanel : MonoBehaviour
    {
        public const string PerkRpc = "ValhallaGauntlet_Perk";

        private const float Width = 980f;
        private const float Height = 490f;
        private const float CardWidth = 295f;
        private const float CardHeight = 260f;

        /// <summary>Where the cards start, below the title and the line under it.</summary>
        private const float CardsTop = 106f;

        /// <summary>The path cards are taller: they list each path's ultimates too.</summary>
        private const float PathCardHeight = 300f;

        /// <summary>A path's ultimates, more than fit in a row: smaller cards, three to a row.</summary>
        private const float SmallCardHeight = 205f;
        private const float RowGap = 14f;
        private const int Columns = 3;

        /// <summary>How long a pick waits for the host's answer before the buttons work again.</summary>
        private const float PendingSeconds = 3f;

        private static readonly Color Faint = new Color(0.75f, 0.72f, 0.66f);
        private static readonly Color CardColor = new Color(0f, 0f, 0f, 0.35f);

        private static PerkPanel instance;

        private GameObject root;
        private readonly List<Button> buttons = new List<Button>();
        private int shownOffer = -1;
        private int shownPicks = -1;

        /// <summary>The panel shows the ultimates on offer, not perks.</summary>
        private bool shownUltimate;

        /// <summary>The panel shows the three paths, not perks.</summary>
        private bool shownPath;

        /// <summary>The panel has opened by itself for this run's path choice; it doesn't again until the next run.</summary>
        private bool pathPrompted;
        private float pendingUntil;
        private bool blocking;

        public static bool IsOpen => instance && instance.root;

        private void Awake()
        {
            instance = this;
        }

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<int, int>(PerkRpc, (sender, offer, slot) =>
            {
                if (RunHost.IsMe && GauntletRun.Instance) GauntletRun.Instance.OnPerkPick(sender, offer, slot);
            });
        }

        /// <summary>Asks the host for the perk in <paramref name="slot"/> of offer <paramref name="offerId"/>.</summary>
        public static void Ask(int offerId, int slot) => ArenaProps.ToHost(PerkRpc, offerId, slot);

        /// <summary>Asks the host for the ultimate in <paramref name="slot"/> of offer <paramref name="offerId"/>.</summary>
        public static void AskUltimate(int offerId, int slot) => ArenaProps.ToHost(GauntletRun.UltimatePickRpc, offerId, slot);

        /// <summary>The colour of an ultimate: a deep red, beyond Legendary's gold.</summary>
        public static readonly Color UltimateColor = new Color(1f, 0.3f, 0.22f);

        /// <summary>Asks the host for a path.</summary>
        public static void AskPath(FighterPath path) => ArenaProps.ToHost(GauntletRun.PathRpc, (int)path);

        /// <summary>Whether this player can choose their path now: they're fighting, have none yet, and it's between waves.</summary>
        public static bool CanChoosePath(HudState hud)
        {
            Player player = Player.m_localPlayer;
            return hud != null && player && !player.IsDead() && hud.PerkSteps.Length > 0 && hud.Phase == RunPhase.Intermission &&
                   !FighterPaths.Valid(hud.Path);
        }

        /// <summary>The colour of a path's card: steel red, hunter's green, arcane blue.</summary>
        public static Color PathColor(FighterPath path) => path switch
        {
            FighterPath.Archer => new Color(0.45f, 0.82f, 0.36f),
            FighterPath.Mage => new Color(0.42f, 0.62f, 1f),
            _ => new Color(0.95f, 0.42f, 0.3f),
        };

        /// <summary><c>arena path</c> says this player's path, or how to choose one; <c>arena path mage</c> chooses, like the panel does.</summary>
        public static string PathCommand(string arg)
        {
            HudState hud = GauntletHud.Current;
            if (hud == null) return "No run is on near you.";
            if (hud.PerkSteps.Length == 0) return "You're not fighting in this run.";
            if (FighterPaths.Valid(hud.Path)) return $"You're on the {FighterPaths.Name(hud.Path)} path for this run. It's chosen once.";

            if (string.IsNullOrWhiteSpace(arg))
            {
                IEnumerable<string> paths = FighterPaths.All.Select(p => $"{FighterPaths.Name(p)}: {FighterPaths.Blurb(p)}");
                return $"Choose your path with 'arena path warrior|archer|mage' or [{KeyName}] between waves. " + string.Join(" ", paths.ToArray());
            }

            if (!FighterPaths.TryParse(arg, out FighterPath path)) return "Pick warrior, archer or mage.";
            if (!CanChoosePath(hud)) return "Paths are chosen between waves.";
            AskPath(path);
            return $"Asked for the {FighterPaths.Name(path)} path.";
        }

        /// <summary>Whether this player can choose their ultimate now: they have some on offer, and it's between waves.</summary>
        public static bool CanChooseUltimate(HudState hud)
        {
            Player player = Player.m_localPlayer;
            return hud != null && player && !player.IsDead() && hud.PerkSteps.Length > 0 && hud.Phase == RunPhase.Intermission &&
                   hud.UltimateOfferId != 0 && hud.UltimateOffer.Length > 0;
        }

        /// <summary>
        /// <c>arena perks</c> lists this player's perks and what's on offer; <c>arena perk 2</c> or
        /// <c>arena perk berserker</c> picks from the offer, like the panel does.
        /// </summary>
        public static string Command(string arg)
        {
            HudState hud = GauntletHud.Current;
            if (hud == null) return "No run is on near you.";
            if (hud.PerkSteps.Length == 0) return "You're not fighting in this run, so you have no perks.";

            var offer = hud.PerkOffer.Select(p => (Perk)p).ToList();
            if (string.IsNullOrWhiteSpace(arg))
            {
                string text = $"Your perks: {GauntletPerks.List(hud.PerkSteps)}. {GauntletPerks.Picks(hud.PerkPicks)} to spend.";
                Player player = Player.m_localPlayer;
                if (player)
                {
                    text += $" Most health {player.GetMaxHealth():0}, stamina {player.GetMaxStamina():0}, eitr {player.GetMaxEitr():0}.";
                }

                if (offer.Count == 0) return text;
                IEnumerable<string> choices = offer.Select((p, i) =>
                    $"{i + 1}) [{GauntletPerks.TierName(GauntletPerks.Tier(p))}] {GauntletPerks.Title(p, hud.Steps(p) + 1)}: " +
                    GauntletPerks.Effect(p, hud.Steps(p) + 1));
                if (hud.PerkBoosted) text += " This offer is the curse challenge's: a tier better.";
                return $"{text} On offer: {string.Join("; ", choices.ToArray())}. Pick with 'arena perk <1-{offer.Count}>' or [{KeyName}] between waves.";
            }

            if (!CanPick(hud, out string why)) return why ?? "You can't pick a perk now.";
            int slot = int.TryParse(arg.Trim(), out int n) ? n - 1 : -1;
            if (slot < 0 && GauntletPerks.TryParse(arg, out Perk named)) slot = offer.IndexOf(named);
            if (slot < 0 || slot >= offer.Count)
                return $"Pick 1 to {offer.Count}, or one of: {string.Join(", ", offer.Select(GauntletPerks.Name).ToArray())}.";

            Ask(hud.PerkOfferId, slot);
            return $"Asked for {GauntletPerks.Title(offer[slot], hud.Steps(offer[slot]) + 1)}.";
        }

        /// <summary>The key's name, as the config has it: "P".</summary>
        public static string KeyName => GauntletConfig.PerkKey.Value.ToString();

        /// <summary>
        /// Whether this player can pick a perk now. If not, <paramref name="why"/> says why, or is
        /// null when there's nothing to say (no run, or not in it).
        /// </summary>
        public static bool CanPick(HudState hud, out string why)
        {
            why = null;
            Player player = Player.m_localPlayer;
            if (hud == null || !player || hud.PerkSteps.Length == 0) return false;
            if (hud.PerkPicks <= 0)
            {
                why = "No perk picks to spend. Every wave you beat earns one.";
                return false;
            }

            if (hud.Phase != RunPhase.Intermission)
            {
                why = $"{GauntletPerks.Picks(hud.PerkPicks)} to spend between waves.";
                return false;
            }

            if (hud.PerkOfferId == 0 || hud.PerkOffer.Length == 0)
            {
                why = "You have every perk you can take.";
                return false;
            }

            if (player.IsDead())
            {
                why = null;
                return false;
            }

            return true;
        }

        private void Update()
        {
            HudState hud = GauntletHud.Current;
            bool path = CanChoosePath(hud);
            bool ultimate = !path && CanChooseUltimate(hud);
            bool can = path | ultimate | CanPick(hud, out string why);
            if (!can && hud != null && hud.UltimateOfferId != 0 && hud.Phase != RunPhase.Intermission)
            {
                why = "Your ultimate is chosen between waves.";
            }

            if (hud == null || FighterPaths.Valid(hud.Path)) pathPrompted = false;

            if (IsOpen && !can)
            {
                Close();
                return;
            }

            if (KeyPressed())
            {
                if (IsOpen) Close();
                else if (can) Open(hud);
                else if (why != null && Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, why);
                return;
            }

            // The run has just begun: the paths come up by themselves, once.
            if (path && !IsOpen && !pathPrompted && !Typing())
            {
                pathPrompted = true;
                Open(hud);
                return;
            }

            if (!IsOpen) return;
            bool changed = path != shownPath || ultimate != shownUltimate ||
                           (!path && (ultimate ? hud.UltimateOfferId != shownOffer : hud.PerkOfferId != shownOffer || hud.PerkPicks != shownPicks));
            if (changed) Build(hud);
            else if (pendingUntil > 0f && Time.time >= pendingUntil) SetPending(false);
        }

        private void OnDestroy()
        {
            Close();
        }

        /// <summary>The perk key, unless the player is typing or another window is up.</summary>
        private static bool KeyPressed()
        {
            KeyboardShortcut key = GauntletConfig.PerkKey.Value;
            if (key.MainKey == KeyCode.None || Typing()) return false;
            if (!ZInput.GetKeyDown(key.MainKey, false)) return false;
            return key.Modifiers.All(m => ZInput.GetKey(m, false));
        }

        private static bool Typing() =>
            ForgeShopPanel.IsOpen || GauntletPanel.IsOpen || Console.IsVisible() || (Chat.instance && Chat.instance.HasFocus()) || TextInput.IsVisible() ||
            (!IsOpen && (Menu.IsVisible() || InventoryGui.IsVisible() || Minimap.IsOpen() || StoreGui.IsVisible()));

        private void Open(HudState hud)
        {
            Build(hud);
            if (!root) return;
            if (!blocking)
            {
                GUIManager.BlockInput(true);
                blocking = true;
            }
        }

        public static void CloseNow()
        {
            if (instance) instance.Close();
        }

        private void Close()
        {
            if (root) Destroy(root);
            root = null;
            buttons.Clear();
            shownOffer = shownPicks = -1;
            pendingUntil = 0f;
            if (blocking)
            {
                GUIManager.BlockInput(false);
                blocking = false;
            }
        }

        /// <summary>The panel for the offer the HUD has now: three cards, what you have, and how to close it.</summary>
        private void Build(HudState hud)
        {
            if (root) Destroy(root);
            root = null;
            buttons.Clear();
            pendingUntil = 0f;

            Transform parent = GUIManager.CustomGUIFront ? GUIManager.CustomGUIFront.transform : null;
            Font font = GUIManager.Instance.AveriaSerifBold;
            Font titleFont = GUIManager.Instance.NorseBold ? GUIManager.Instance.NorseBold : font;
            if (!parent || !font) return;

            bool paths = CanChoosePath(hud);
            bool ultimates = !paths && CanChooseUltimate(hud);
            float height = paths ? PanelHeight(PathCardHeight) : ultimates ? PanelHeight(UltimateCardsHeight(UltimateCount(hud))) : Height;
            root = GUIManager.Instance.CreateWoodpanel(parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), Width, height, false);
            root.name = "ValhallaGauntletPerks";
            var rect = (RectTransform)root.transform;
            if (paths)
            {
                BuildPaths(rect, font, titleFont, hud);
                return;
            }

            shownPath = false;
            if (ultimates)
            {
                BuildUltimates(rect, font, titleFont, hud);
                return;
            }

            shownUltimate = false;
            shownOffer = hud.PerkOfferId;
            shownPicks = hud.PerkPicks;

            Label(rect, titleFont, 42, GUIManager.Instance.ValheimOrange, new Vector2(0f, -16f), new Vector2(-40f, 46f), "Choose a perk");
            Label(rect, font, 20, hud.PerkBoosted ? TierColor(PerkTier.Legendary) : GUIManager.Instance.ValheimBeige,
                new Vector2(0f, -66f), new Vector2(-40f, 28f),
                hud.PerkBoosted
                    ? $"The curse challenge's pick: every card a tier better! {GauntletPerks.Picks(hud.PerkPicks)} to spend."
                    : $"{GauntletPerks.Picks(hud.PerkPicks)} to spend. Perks last the rest of the run.");

            for (int slot = 0; slot < hud.PerkOffer.Length && slot < GauntletPerks.OfferSize; slot++)
            {
                float x = (slot - (hud.PerkOffer.Length - 1) / 2f) * (CardWidth + 20f);
                Card(rect, font, (Perk)hud.PerkOffer[slot], hud, slot, x);
            }

            Label(rect, font, 18, Faint, new Vector2(0f, -378f), new Vector2(-60f, 48f),
                $"Your perks: {GauntletPerks.List(hud.PerkSteps)}", wrap: true);
            Label(rect, font, 16, Faint, new Vector2(0f, -436f), new Vector2(-40f, 24f), $"[{KeyName}] or [Esc] to close");
        }

        /// <summary>The colour of a tier: grey, blue, purple, gold.</summary>
        public static Color TierColor(PerkTier tier) => tier switch
        {
            PerkTier.Rare => new Color(0.35f, 0.62f, 1f),
            PerkTier.Epic => new Color(0.74f, 0.42f, 1f),
            PerkTier.Legendary => new Color(1f, 0.72f, 0.18f),
            _ => new Color(0.78f, 0.76f, 0.72f),
        };

        /// <summary>
        /// A perk on offer: its tier, in the tier's colour along the top, its name at the next step,
        /// what that step adds up to, where you are with it, and the button.
        /// </summary>
        private void Card(RectTransform panel, Font font, Perk perk, HudState hud, int slot, float x)
        {
            var go = new GameObject("Perk", typeof(RectTransform));
            var card = (RectTransform)go.transform;
            card.SetParent(panel, false);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            card.anchoredPosition = new Vector2(x, -106f);
            card.sizeDelta = new Vector2(CardWidth, CardHeight);
            Image background = go.AddComponent<Image>();
            PerkTier tier = GauntletPerks.Tier(perk);
            Color color = TierColor(tier);
            background.color = tier == PerkTier.Common ? CardColor : new Color(color.r * 0.3f, color.g * 0.3f, color.b * 0.3f, 0.45f);

            var bar = new GameObject("Tier", typeof(RectTransform));
            var barRect = (RectTransform)bar.transform;
            barRect.SetParent(card, false);
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(0f, 5f);
            Image barImage = bar.AddComponent<Image>();
            barImage.color = color;
            barImage.raycastTarget = false;

            int have = hud.Steps(perk);
            int next = have + 1;
            int cap = GauntletPerks.Cap(perk);
            Label(card, font, 15, color, new Vector2(0f, -9f), new Vector2(-16f, 20f), GauntletPerks.TierName(tier).ToUpperInvariant());
            Label(card, font, 25, tier == PerkTier.Common ? GUIManager.Instance.ValheimOrange : color, new Vector2(0f, -30f),
                new Vector2(-16f, 34f), GauntletPerks.Title(perk, next));
            Label(card, font, 19, GUIManager.Instance.ValheimBeige, new Vector2(0f, -68f), new Vector2(-24f, 100f),
                Capitalize(GauntletPerks.Effect(perk, next)) + ".", wrap: true);
            Label(card, font, 16, Faint, new Vector2(0f, -172f), new Vector2(-16f, 24f),
                have > 0 ? $"You have {GauntletPerks.Roman(have)} of {GauntletPerks.Roman(cap)}" : $"New · up to {GauntletPerks.Roman(cap)}");

            GameObject button = GUIManager.Instance.CreateButton("Take it", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), 190f, 44f);
            Button b = button.GetComponent<Button>();
            if (!b) return;
            int offer = hud.PerkOfferId;
            b.onClick.AddListener(() => Pick(offer, slot));
            buttons.Add(b);
        }

        private void Pick(int offer, int slot)
        {
            if (pendingUntil > 0f) return;
            SetPending(true);
            Ask(offer, slot);
        }

        // ---- Paths

        /// <summary>The three paths, as cards. The ultimate and the perk picks come after.</summary>
        private void BuildPaths(RectTransform rect, Font font, Font titleFont, HudState hud)
        {
            shownPath = true;
            shownUltimate = false;
            shownOffer = shownPicks = -1;

            Label(rect, titleFont, 42, GUIManager.Instance.ValheimOrange, new Vector2(0f, -16f), new Vector2(-40f, 46f), "Choose your PATH");
            Label(rect, font, 20, GUIManager.Instance.ValheimBeige, new Vector2(0f, -66f), new Vector2(-40f, 28f),
                "For the whole run: what the armory hands you each biome, and which perks come up most.");

            int count = FighterPaths.All.Length;
            for (int slot = 0; slot < count; slot++)
            {
                float x = (slot - (count - 1) / 2f) * (CardWidth + 20f);
                PathCard(rect, font, FighterPaths.All[slot], x);
            }

            string after = hud.UltimateOfferId != 0 ? "Then your ultimate" : hud.PerkPicks > 0 ? $"Then {GauntletPerks.Picks(hud.PerkPicks)}" : "";
            Footer(rect, font, PathCardHeight, "You choose once. Whoever hasn't chosen when the wave is about to start is a Warrior." +
                (after.Length > 0 ? $" {after}." : ""));
        }

        /// <summary>The panel's height around cards this tall: the title above, the note and close hint below.</summary>
        private static float PanelHeight(float cardsHeight) => CardsTop + cardsHeight + 124f;

        /// <summary>The note under cards this tall, and the close hint.</summary>
        private static void Footer(RectTransform rect, Font font, float cardsHeight, string note)
        {
            float bottom = CardsTop + cardsHeight;
            Label(rect, font, 18, Faint, new Vector2(0f, -(bottom + 12f)), new Vector2(-60f, 48f), note, wrap: true);
            Label(rect, font, 16, Faint, new Vector2(0f, -(bottom + 70f)), new Vector2(-40f, 24f), $"[{KeyName}] or [Esc] to close");
        }

        private void PathCard(RectTransform panel, Font font, FighterPath path, float x)
        {
            var go = new GameObject("Path", typeof(RectTransform));
            var card = (RectTransform)go.transform;
            card.SetParent(panel, false);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            card.anchoredPosition = new Vector2(x, -CardsTop);
            card.sizeDelta = new Vector2(CardWidth, PathCardHeight);
            Image background = go.AddComponent<Image>();
            Color color = PathColor(path);
            background.color = new Color(color.r * 0.3f, color.g * 0.3f, color.b * 0.3f, 0.5f);

            var bar = new GameObject("Tier", typeof(RectTransform));
            var barRect = (RectTransform)bar.transform;
            barRect.SetParent(card, false);
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(0f, 5f);
            Image barImage = bar.AddComponent<Image>();
            barImage.color = color;
            barImage.raycastTarget = false;

            Label(card, font, 15, color, new Vector2(0f, -9f), new Vector2(-16f, 20f), "PATH");
            Label(card, font, 25, color, new Vector2(0f, -30f), new Vector2(-16f, 34f), FighterPaths.Name(path));
            Label(card, font, 17, GUIManager.Instance.ValheimBeige, new Vector2(0f, -68f), new Vector2(-24f, 112f),
                FighterPaths.Blurb(path), wrap: true);
            string ultimates = string.Join(", ", GauntletUltimates.Of(path).Select(GauntletUltimates.Name).ToArray());
            Label(card, font, 14, UltimateColor, new Vector2(0f, -184f), new Vector2(-24f, 56f), $"Ultimates: {ultimates}", wrap: true);

            GameObject button = GUIManager.Instance.CreateButton("Walk it", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 34f), 190f, 44f);
            Button b = button.GetComponent<Button>();
            if (!b) return;
            b.onClick.AddListener(() =>
            {
                if (pendingUntil > 0f) return;
                SetPending(true);
                AskPath(path);
            });
            buttons.Add(b);
        }

        // ---- Ultimates

        /// <summary>How many ultimates are on offer.</summary>
        private static int UltimateCount(HudState hud) => hud.UltimateOffer.Count(GauntletUltimates.Valid);

        /// <summary>
        /// How tall the ultimate cards are in all: one row of full cards for three or fewer, rows
        /// of three smaller ones for more.
        /// </summary>
        private static float UltimateCardsHeight(int count)
        {
            if (count <= Columns) return CardHeight;
            int rows = (count + Columns - 1) / Columns;
            return rows * SmallCardHeight + (rows - 1) * RowGap;
        }

        /// <summary>The ultimates on offer, all of the path's: cards in the ultimate's red. The perk picks come after.</summary>
        private void BuildUltimates(RectTransform rect, Font font, Font titleFont, HudState hud)
        {
            shownUltimate = true;
            shownOffer = hud.UltimateOfferId;
            shownPicks = hud.PerkPicks;

            UltimatePower power = UltimateEffects.PowerAt(hud.Wave);
            string path = FighterPaths.Valid(hud.Path) ? $"the {FighterPaths.Name(hud.Path)}'s ultimates" : "the ultimates";
            Label(rect, titleFont, 42, UltimateColor, new Vector2(0f, -16f), new Vector2(-40f, 46f), GauntletUltimates.Valid(hud.Ultimate) ? "Choose your SECOND ULTIMATE" : "Choose your ULTIMATE");
            Label(rect, font, 20, GUIManager.Instance.ValheimBeige, new Vector2(0f, -66f), new Vector2(-40f, 28f),
                $"Choose from {path}. Press [{UltimateEffects.OfferKey(hud)}] once per wave.");

            int count = UltimateCount(hud);
            bool small = count > Columns;
            float height = small ? SmallCardHeight : CardHeight;
            int shown = 0;
            for (int slot = 0; slot < hud.UltimateOffer.Length; slot++)
            {
                if (!GauntletUltimates.Valid(hud.UltimateOffer[slot])) continue;
                int row = shown / Columns;
                int inRow = Mathf.Min(Columns, count - row * Columns);
                float x = (shown % Columns - (inRow - 1) / 2f) * (CardWidth + 20f);
                float y = CardsTop + row * (height + RowGap);
                UltimateCard(rect, font, (Ultimate)hud.UltimateOffer[slot], power, hud.UltimateOfferId, slot, x, y, small);
                shown++;
            }

            string after = hud.PerkPicks > 0 ? $" Then {GauntletPerks.Picks(hud.PerkPicks)} to spend." : "";
            Footer(rect, font, UltimateCardsHeight(count), $"Your choice lasts all run. Ranked powers grow to rank {UltimatePower.MaxRank}.{after}");
        }

        /// <summary>One ultimate's card, <paramref name="y"/> down from the panel's top. A small card leaves out its headings.</summary>
        private void UltimateCard(RectTransform panel, Font font, Ultimate ultimate, UltimatePower power, int offerId, int slot, float x, float y, bool small)
        {
            var go = new GameObject("Ultimate", typeof(RectTransform));
            var card = (RectTransform)go.transform;
            card.SetParent(panel, false);
            card.anchorMin = card.anchorMax = new Vector2(0.5f, 1f);
            card.pivot = new Vector2(0.5f, 1f);
            card.anchoredPosition = new Vector2(x, -y);
            card.sizeDelta = new Vector2(CardWidth, small ? SmallCardHeight : CardHeight);
            Image background = go.AddComponent<Image>();
            Color color = UltimateColor;
            background.color = new Color(color.r * 0.3f, color.g * 0.3f, color.b * 0.3f, 0.5f);

            var bar = new GameObject("Tier", typeof(RectTransform));
            var barRect = (RectTransform)bar.transform;
            barRect.SetParent(card, false);
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(0f, 5f);
            Image barImage = bar.AddComponent<Image>();
            barImage.color = color;
            barImage.raycastTarget = false;

            string effect = (GauntletUltimates.Scales(ultimate) ? $"Rank {power.Rank} · " : "") +
                Capitalize(GauntletUltimates.Effect(ultimate, power)) + ".";
            if (small)
            {
                Label(card, font, 23, color, new Vector2(0f, -10f), new Vector2(-16f, 32f), GauntletUltimates.Name(ultimate));
                Label(card, font, 16, GUIManager.Instance.ValheimBeige, new Vector2(0f, -44f), new Vector2(-22f, 104f), effect, wrap: true);
            }
            else
            {
                Label(card, font, 15, color, new Vector2(0f, -9f), new Vector2(-16f, 20f), "ULTIMATE");
                Label(card, font, 25, color, new Vector2(0f, -30f), new Vector2(-16f, 34f), GauntletUltimates.Name(ultimate));
                Label(card, font, 19, GUIManager.Instance.ValheimBeige, new Vector2(0f, -68f), new Vector2(-24f, 100f), effect, wrap: true);
                Label(card, font, 16, Faint, new Vector2(0f, -172f), new Vector2(-16f, 24f), $"Once a wave · [{UltimateEffects.OfferKey(GauntletHud.Current)}]");
            }

            GameObject button = GUIManager.Instance.CreateButton("Take it", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                small ? new Vector2(0f, 28f) : new Vector2(0f, 34f), 190f, small ? 40f : 44f);
            Button b = button.GetComponent<Button>();
            if (!b) return;
            b.onClick.AddListener(() =>
            {
                if (pendingUntil > 0f) return;
                SetPending(true);
                AskUltimate(offerId, slot);
            });
            buttons.Add(b);
        }

        /// <summary>While a pick is on its way to the host, the buttons wait, so one click can't become two picks.</summary>
        private void SetPending(bool pending)
        {
            pendingUntil = pending ? Time.time + PendingSeconds : 0f;
            foreach (Button b in buttons)
            {
                if (b) b.interactable = !pending;
            }
        }

        private static string Capitalize(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);

        private static Text Label(RectTransform parent, Font font, int size, Color color, Vector2 position, Vector2 sizeDelta,
            string content, bool wrap = false)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;

            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = wrap ? TextAnchor.UpperCenter : TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = size;
            text.raycastTarget = false;
            text.text = content;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(1f, -1f);
            return text;
        }

        /// <summary>Esc closes the panel instead of opening the game's menu.</summary>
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
