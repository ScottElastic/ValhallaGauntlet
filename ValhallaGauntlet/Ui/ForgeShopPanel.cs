using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Ui
{
    internal sealed class ForgeShopPanel : MonoBehaviour
    {
        private const float Width = 720f, Height = 738f;
        private static ForgeShopPanel instance;
        private GameObject root;
        private CraftingStation forge;
        private int openedRun;
        private bool blocking;
        private float refreshAt;
        private Text balance, counts, status;
        private readonly Dictionary<ForgeOffer, Button> buttons = new Dictionary<ForgeOffer, Button>();
        private readonly Dictionary<ForgeOffer, Text> prices = new Dictionary<ForgeOffer, Text>();
        public static bool IsOpen => instance && instance.root;

        private void Awake() => instance = this;
        private void OnDestroy() { Close(); if (instance == this) instance = null; }
        internal static void Open(CraftingStation station)
        {
            if (!instance || !ForgeShop.IsForge(station)) return;
            PerkPanel.CloseNow();
            if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
            instance.Close();
            instance.forge = station;
            instance.openedRun = RunSnapshot.ActiveRun;
            ForgeShop.ClearMessage();
            instance.Build();
            if (!instance.root) return;
            GUIManager.BlockInput(true);
            instance.blocking = true;
            ForgeShop.Refresh(station);
            instance.refreshAt = Time.unscaledTime + 1f;
            instance.UpdateContents();
        }

        public static void CloseNow() { if (instance) instance.Close(); }
        private void Close()
        {
            if (root) Destroy(root);
            root = null; forge = null;
            buttons.Clear(); prices.Clear();
            if (blocking) { GUIManager.BlockInput(false); blocking = false; }
        }

        private void Update()
        {
            if (!root) return;
            Player player = Player.m_localPlayer;
            HudState hud = GauntletHud.Current;
            if (!player || player.IsDead() || !forge || !forge.InUseDistance(player) ||
                openedRun != RunSnapshot.ActiveRun || (openedRun != 0 && (hud == null || hud.Phase != RunPhase.Intermission)))
            { Close(); return; }
            if (Time.unscaledTime >= refreshAt)
            { refreshAt = Time.unscaledTime + 1f; ForgeShop.Refresh(forge); }
            UpdateContents();
        }

        private void UpdateContents()
        {
            ForgeShop.Stock stock = ForgeShop.CurrentStock;
            bool fresh = stock != null && stock.Run == openedRun && forge &&
                stock.Forge == forge.m_nview.GetZDO().m_uid && Time.unscaledTime - stock.HeardAt < 4f;
            int coins = ForgeShop.Balance();
            balance.text = $"Gold coins: <color=#FFD479>{coins}</color>";
            counts.text = fresh
                ? $"Your companions: {stock.Own}/{GauntletConfig.PersonalCompanions.Value}     Team: {stock.Team}/{GauntletConfig.TeamCompanions.Value}     Ballistas: {stock.Ballistas}/{ForgeCatalog.Mounts}   Bolts {stock.Upgrades}/2 · {ForgeCatalog.BoltDamage(GauntletHud.Current?.Wave ?? 1, stock.Upgrades)} dmg"
                : "Checking available places...";
            status.text = ForgeShop.Busy ? "Processing your purchase..." : !fresh ? "Waiting for the host..." :
                !stock.Allowed ? stock.Reason : ForgeShop.LastMessage;
            foreach (ForgeOffer offer in ForgeCatalog.Offers)
            {
                int cost = ForgeShop.Price(offer);
                bool available = fresh && (stock.Available & (1 << (int)offer)) != 0;
                bool room = fresh && (offer == ForgeOffer.Ballista ? stock.Ballistas < ForgeCatalog.Mounts :
                    ForgeCatalog.Upgrade(offer) ||
                    stock.Own < GauntletConfig.PersonalCompanions.Value && stock.Team < GauntletConfig.TeamCompanions.Value);
                string action = cost <= 0 ? "Disabled" : !fresh ? "Checking..." : !stock.Allowed ? $"{cost} coins" :
                    !available ? (offer == ForgeOffer.BallistaUpgrade ? (stock.Ballistas == 0 ? "Buy ballista first" : "At limit") :
                        offer == ForgeOffer.Star ? "No companion" :
                        ForgeCatalog.OnSale(offer, GauntletHud.Current?.Tier ?? 0) ? "Unavailable" :
                        $"From {ForgeCatalog.FirstBiome(offer).Replace("the ", "")}") :
                    !room ? "At limit" : $"Buy · {cost} coins";
                prices[offer].text = action;
                buttons[offer].interactable = fresh && stock.Allowed && available && room &&
                    cost > 0 && coins >= cost && !ForgeShop.Busy;
            }
        }

        private void Build()
        {
            Transform parent = GUIManager.CustomGUIFront ? GUIManager.CustomGUIFront.transform : null;
            Font font = GUIManager.Instance.AveriaSerifBold;
            if (!parent || !font) return;
            root = GUIManager.Instance.CreateWoodpanel(parent, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Width, Height, false);
            root.name = "ValhallaGauntletForgeShop";
            var rect = (RectTransform)root.transform;
            if (parent is RectTransform canvas)
            {
                float fit = Mathf.Min(1f, (canvas.rect.width - 24f) / Width, (canvas.rect.height - 24f) / Height);
                rect.localScale = Vector3.one * Mathf.Max(0.35f, fit);
            }
            Label(rect, GUIManager.Instance.NorseBold ? GUIManager.Instance.NorseBold : font, 38, 18, 44,
                "Black Forge · Arena Shop", TextAnchor.MiddleCenter);
            balance = Label(rect, font, 22, 66, 30, "", TextAnchor.MiddleCenter);
            counts = Label(rect, font, 16, 100, 28, "", TextAnchor.MiddleCenter);

            // Six visible choices; opening the panel never spends coins.
            for (int i = 0; i < ForgeCatalog.Offers.Length; i++)
            {
                ForgeOffer offer = ForgeCatalog.Offers[i];
                float y = 140f + i * 84f;
                Text title = Label(rect, font, 23, y, 28, ForgeCatalog.Name(offer), TextAnchor.MiddleLeft);
                var titleRect = (RectTransform)title.transform;
                titleRect.offsetMax = new Vector2(-218f, titleRect.offsetMax.y);
                Text detail = Label(rect, font, 16, y + 29f, 40f, ForgeCatalog.Description(offer), TextAnchor.UpperLeft);
                var detailRect = (RectTransform)detail.transform;
                detailRect.offsetMax = new Vector2(-218f, detailRect.offsetMax.y);
                detail.horizontalOverflow = HorizontalWrapMode.Wrap;

                GameObject button = GUIManager.Instance.CreateButton("Buy", rect,
                    new Vector2(1, 1), new Vector2(1, 1), new Vector2(-112f, -y - 31f), 174f, 46f);
                Button click = button.GetComponent<Button>();
                click.onClick.AddListener(() => ForgeShop.Request(forge, offer));
                buttons[offer] = click;
                prices[offer] = button.GetComponentInChildren<Text>();
            }
            status = Label(rect, font, 16, 650, 42, "", TextAnchor.UpperCenter);
            status.horizontalOverflow = HorizontalWrapMode.Wrap;
            GameObject close = GUIManager.Instance.CreateButton("Close [Esc]", rect,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0f, -710f), 180f, 34f);
            close.GetComponent<Button>().onClick.AddListener(CloseNow);
        }

        private static Text Label(RectTransform parent, Font font, int size, float top, float height,
            string value, TextAnchor align)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.anchoredPosition = new Vector2(0, -top);
            rect.sizeDelta = new Vector2(-48f, height);
            Text text = go.AddComponent<Text>();
            text.font = font; text.fontSize = size; text.color = GUIManager.Instance.ValheimBeige;
            text.alignment = align; text.raycastTarget = false; text.text = value;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = size - 2; text.resizeTextMaxSize = size;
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
