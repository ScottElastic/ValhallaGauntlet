using System;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Run;
using ValhallaGauntlet.Ui;

namespace ValhallaGauntlet.Armory
{
    /// <summary>A run-only shop at the arena black forge. All offers use one reserved-payment protocol.</summary>
    internal sealed class ForgeShop : MonoBehaviour
    {
        private const string Rpc = "ValhallaGauntlet_ForgeShop";
        private enum Op { Request, Charge, Paid, Receipt, StockQuery, StockReply }
        private static readonly ForgePurchases book = new ForgePurchases();
        private static int hostRun;
        private static int sequence;
        private static ForgePayment pending;
        private static ZDOID pendingForge;
        private static float retryAt;
        private float tickAt;

        internal sealed class Stock
        {
            public int Run, Own, Team, Ballistas, Available, Upgrades;
            public ZDOID Forge;
            public bool Allowed;
            public string Reason;
            public float HeardAt;
        }
        internal static Stock CurrentStock { get; private set; }
        internal static bool Busy => pending != null;
        internal static void ClearMessage() => LastMessage = "";
        internal static string LastMessage { get; private set; } = "";

        public static void RegisterRpc()
        {
            book.Clear(); hostRun = 0; pending = null; CurrentStock = null; LastMessage = "";
            ForgeCompanions.RegisterRpc();
            ForgeShopPanel.CloseNow();
            ZRoutedRpc.instance.Register<ZPackage>(Rpc, Receive);
        }

        internal static bool IsForge(CraftingStation station) => station &&
            ArenaPieces.IsArena(station.m_nview) && Utils.GetPrefabName(station.gameObject) == ArenaLayout.BlackForge;
        internal static int Price(ForgeOffer offer) => offer switch
        {
            ForgeOffer.BallistaUpgrade => GauntletConfig.BallistaUpgradeCoins.Value,
            ForgeOffer.Ballista => GauntletConfig.BallistaCoins.Value,
            ForgeOffer.Wolf => GauntletConfig.WolfCoins.Value,
            ForgeOffer.Asksvin => GauntletConfig.AsksvinCoins.Value,
            ForgeOffer.Moose => GauntletConfig.MooseCoins.Value,
            ForgeOffer.Star => GauntletConfig.StarCoins.Value, _ => 0
        };
        /// <summary>Whether an offer can be had now, by <paramref name="owner"/>'s fighter: a star needs a companion of theirs with room for one.</summary>
        private static bool Available(ForgeOffer offer, int owner) => ForgeCatalog.Valid(offer) &&
            (offer == ForgeOffer.BallistaUpgrade ? book.CanUpgrade :
                offer == ForgeOffer.Ballista ? ArenaBallistas.Available() :
                offer == ForgeOffer.Star ? ForgeCompanions.CanStar(owner, out _) : ForgeCompanions.Available(offer)) &&
            ForgeCatalog.OnSale(offer, ForgeCompanions.RunTier());
        internal static int Balance()
        {
            GameObject prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(RunCoins.CoinPrefab) : null;
            ItemDrop coin = prefab ? prefab.GetComponent<ItemDrop>() : null;
            return coin && Player.m_localPlayer ? Player.m_localPlayer.GetInventory().CountItems(coin.m_itemData.m_shared.m_name) : 0;
        }
        private static void Message(string text)
        {
            LastMessage = text;
            if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
        }

        internal static void Refresh(CraftingStation forge)
        {
            if (!IsForge(forge) || ZRoutedRpc.instance == null) return;
            Send(RunHost.Address, Op.StockQuery, RunSnapshot.ActiveRun, 0, 0,
                ForgeOffer.Ballista, forge.m_nview.GetZDO().m_uid);
        }

        internal static void Request(CraftingStation station, ForgeOffer offer)
        {
            Player player = Player.m_localPlayer;
            if (!ForgeCatalog.Valid(offer) || !IsForge(station) || !player || player.IsDead() || !station.InUseDistance(player)) return;
            if (RunSnapshot.ActiveRun == 0 || !RunSnapshot.GearPutAside)
            { Message("Shop with run coins while your own gear is put aside."); return; }
            int cost = Price(offer);
            if (cost <= 0) { Message("That purchase is disabled."); return; }
            if (pending != null) { Message("Your purchase is still being processed."); return; }
            if (Balance() < cost) { Message($"{ForgeCatalog.Name(offer)} costs {RunCoins.Text(cost)}."); return; }
            pending = new ForgePayment(RunSnapshot.ActiveRun, ++sequence, cost, offer);
            pendingForge = station.m_nview.GetZDO().m_uid;
            LastMessage = $"Buying {ForgeCatalog.Name(offer)}...";
            retryAt = Time.unscaledTime + 2f;
            SendRequest();
        }

        private static void SendRequest()
        {
            if (pending == null || ZRoutedRpc.instance == null) return;
            Send(RunHost.Address, pending.Answered ? Op.Paid : Op.Request,
                pending.Run, pending.Request, pending.Cost, pending.Offer, pendingForge, pending.Paid);
        }

        private static void Send(long peer, Op op, int run, int request, int cost, ForgeOffer offer, ZDOID forge,
            bool paid = false, ForgePurchases.Status status = ForgePurchases.Status.Waiting, string message = "",
            int own = 0, int team = 0, int ballistas = 0, int available = 0, bool allowed = false, int upgrades = 0)
        {
            if (ZRoutedRpc.instance == null) return;
            var pkg = new ZPackage();
            pkg.Write((int)op); pkg.Write(run); pkg.Write(request); pkg.Write(cost); pkg.Write((int)offer);
            pkg.Write(forge); pkg.Write(paid); pkg.Write((int)status); pkg.Write(message);
            pkg.Write(own); pkg.Write(team); pkg.Write(ballistas); pkg.Write(available); pkg.Write(allowed); pkg.Write(upgrades);
            if (peer == ZRoutedRpc.instance.m_id) { pkg.SetPos(0); Receive(peer, pkg); }
            else ZRoutedRpc.instance.InvokeRoutedRPC(peer, Rpc, pkg);
        }

        private static void Receive(long sender, ZPackage pkg)
        {
            try
            {
                Op op = (Op)pkg.ReadInt();
                int run = pkg.ReadInt(), request = pkg.ReadInt(), price = pkg.ReadInt();
                ForgeOffer offer = (ForgeOffer)pkg.ReadInt();
                ZDOID forge = pkg.ReadZDOID();
                bool paid = pkg.ReadBool();
                var status = (ForgePurchases.Status)pkg.ReadInt();
                string message = pkg.ReadString();
                int own = pkg.ReadInt(), team = pkg.ReadInt(), ballistas = pkg.ReadInt(), available = pkg.ReadInt();
                bool allowed = pkg.ReadBool();
                int upgrades = pkg.ReadInt();
                if (op == Op.StockQuery || op == Op.Request || op == Op.Paid)
                {
                    if (!RunHost.IsMe) return;
                    if (op == Op.StockQuery) { HostStock(sender, run, forge); return; }
                    if (request <= 0 || !ForgeCatalog.Valid(offer)) return;
                    HostRequest(sender, op, run, request, offer, forge, paid);
                    return;
                }
                if (!RunSnapshot.FromHost(sender)) return;
                if (op == Op.StockReply)
                {
                    if (run != RunSnapshot.ActiveRun) return;
                    CurrentStock = new Stock { Run = run, Forge = forge, Own = own, Team = team, Ballistas = ballistas,
                        Upgrades = upgrades, Available = available, Allowed = allowed, Reason = message, HeardAt = Time.unscaledTime };
                    return;
                }
                if (pending == null || pending.Run != run || pending.Request != request || pending.Offer != offer) return;
                if (op == Op.Charge)
                {
                    Player player = Player.m_localPlayer;
                    ItemDrop.ItemData coin = ArmoryStock.MakeItem(RunCoins.CoinPrefab, 1);
                    bool eligible = player && !player.IsDead() && RunSnapshot.ActiveRun == run &&
                        RunSnapshot.GearPutAside && coin != null;
                    Inventory inventory = eligible ? player.GetInventory() : null;
                    int balance = inventory != null ? inventory.CountItems(coin.m_shared.m_name) : 0;
                    pending.Pay(price, eligible, balance, amount => inventory.RemoveItem(coin.m_shared.m_name, amount));
                    SendRequest();
                }
                else if (op == Op.Receipt && status != ForgePurchases.Status.Waiting)
                {
                    bool bought = status == ForgePurchases.Status.Purchased;
                    pending.Settle(bought, amount =>
                    {
                        if (RunSnapshot.ActiveRun == run && RunSnapshot.GearPutAside)
                            RunCoins.Give(new GauntletPlayer { PeerId = 0 }, amount, " refunded for the forge purchase");
                    });
                    pending = null;
                    Message(bought ? (offer == ForgeOffer.Ballista ? "Ballista purchased! Unlimited ammo for this run." :
                        offer == ForgeOffer.BallistaUpgrade ? "Tempered bolts! All team ballistas upgraded." :
                        offer == ForgeOffer.Star ? "Star purchased! Your companion with the fewest stars has one more." :
                        $"{ForgeCatalog.Name(offer)} purchased! Waiting in the arena; it's yours for the run.") : message);
                    GameObject forgeObject = ZNetScene.instance ? ZNetScene.instance.FindInstance(forge) : null;
                    if (forgeObject) Refresh(forgeObject.GetComponent<CraftingStation>());
                }
            }
            catch (Exception e) { Jotunn.Logger.LogWarning($"Forge purchase message failed: {e.Message}"); }
        }

        private static void HostStock(long sender, int run, ZDOID forge)
        {
            SyncRun();
            GauntletRun game = GauntletRun.Instance;
            string why = "Start a run to buy supplies.";
            bool allowed = game && game.CanBuyForge(sender, run, forge, out why);
            int owner = game ? game.ForgeOwner(sender) : -1;
            int available = 0;
            if (allowed) foreach (ForgeOffer offer in ForgeCatalog.Offers)
                if (Available(offer, owner)) available |= 1 << (int)offer;
            Send(sender, Op.StockReply, run, 0, 0, ForgeOffer.Ballista, forge,
                message: why, own: owner >= 0 ? book.Companions(owner) : 0, team: book.Companions(),
                ballistas: book.Ballistas, available: available, allowed: allowed, upgrades: book.Upgrades);
        }

        private static void HostRequest(long sender, Op op, int run, int request, ForgeOffer offer, ZDOID forge, bool paid)
        {
            SyncRun();
            GauntletRun game = GauntletRun.Instance;
            if (!game || run == 0 || run != hostRun)
            { Reject(sender, run, request, offer, forge, "That run has ended."); return; }
            book.Expire(Time.unscaledTime);
            ForgePurchases.Order order = book.Find(sender, request);
            if (op == Op.Request && order == null)
            {
                if (!game.CanBuyForge(sender, run, forge, out string why))
                { Reject(sender, run, request, offer, forge, why); return; }
                if (ForgeCatalog.Valid(offer) && !ForgeCatalog.OnSale(offer, ForgeCompanions.RunTier()))
                { Reject(sender, run, request, offer, forge, $"{ForgeCatalog.Name(offer)} companions are sold from {ForgeCatalog.FirstBiome(offer)} on. No coins spent."); return; }
                if (offer == ForgeOffer.Star && !Available(offer, game.ForgeOwner(sender)))
                { Reject(sender, run, request, offer, forge, $"None of your companions has room for another star (up to {ForgeCatalog.MaxStars}). No coins spent."); return; }
                if (!Available(offer, game.ForgeOwner(sender)))
                { Reject(sender, run, request, offer, forge, $"{ForgeCatalog.Name(offer)} is unavailable in this game. No coins spent."); return; }
                order = book.Reserve(sender, request, Price(offer), Time.unscaledTime, offer, game.ForgeOwner(sender),
                    GauntletConfig.TeamCompanions.Value, GauntletConfig.PersonalCompanions.Value);
            }
            if (op == Op.Paid && order != null)
            {
                try
                {
                    order = book.Complete(sender, request, paid && offer == order.Offer && game.Phase == RunPhase.Intermission, Time.unscaledTime,
                        slot => order.Offer switch
                        {
                            ForgeOffer.BallistaUpgrade => true, // the paid order itself grants the rank
                            ForgeOffer.Ballista => ArenaBallistas.Build(game.BallistaSite, run, slot),
                            ForgeOffer.Star => ForgeCompanions.AddStar((int)order.Owner),
                            _ => ForgeCompanions.Build(game, order.Offer, slot, (int)order.Owner)
                        });
                }
                catch (Exception e) { Jotunn.Logger.LogWarning($"Forge purchase spawn failed: {e.Message}"); }
            }
            if (order == null)
            { Reject(sender, run, request, offer, forge, "Purchase unavailable. Try again between waves."); return; }
            if (order.State == ForgePurchases.Status.Waiting)
                Send(sender, Op.Charge, run, request, order.Cost, order.Offer, forge);
            else
                Send(sender, Op.Receipt, run, request, order.Cost, order.Offer, forge, status: order.State,
                    message: "No purchase: capacity reached, payment expired, or payment/spawn failed. Any charged coins are refunded.");
        }

        private static void Reject(long sender, int run, int request, ForgeOffer offer, ZDOID forge, string message) =>
            Send(sender, Op.Receipt, run, request, 0, offer, forge, status: ForgePurchases.Status.Rejected, message: message);

        /// <summary>On the game that runs the run: a player lets one of their companions go (see <see cref="ForgeCompanions.Release"/>).</summary>
        internal static void HostRelease(long sender, ZDOID id)
        {
            SyncRun();
            string text = ForgeCompanions.Release(GauntletRun.Instance, sender, id, out int slot);
            if (slot >= 0) book.RetireCompanion(slot);
            Jotunn.Logger.LogInfo($"Companion release: {text}");
            if (ZRoutedRpc.instance != null && sender == ZRoutedRpc.instance.m_id) GauntletPlayers.ShowLocal(MessageHud.MessageType.Center, text);
            else GauntletPlayers.MessagePeer(sender, MessageHud.MessageType.Center, text);
        }

        internal static int BoltDamage => ForgeCatalog.BoltDamage(GauntletRun.Instance.Wave, book.Upgrades);

        internal static void LoseCamp()
        {
            book.LoseCamp();
            ArenaBallistas.Sweep(0);
            ForgeCompanions.LoseCamp();
        }

        private static void SyncRun()
        {
            GauntletRun game = GauntletRun.Instance;
            int run = game ? game.BallistaRun : 0;
            if (hostRun != run) { hostRun = run; book.Clear(); }
            ArenaBallistas.Sweep(run);
            foreach (int slot in ForgeCompanions.Tick(game)) book.RetireCompanion(slot);
            book.Expire(Time.unscaledTime);
        }

        private void Update()
        {
            if (Time.unscaledTime < tickAt) return;
            tickAt = Time.unscaledTime + 0.5f;
            if (!ZNet.instance || !ZNetScene.instance || ZRoutedRpc.instance == null) return;
            if (pending != null && pending.Run != RunSnapshot.ActiveRun) pending = null;
            if (pending != null && Time.unscaledTime >= retryAt)
            { retryAt = Time.unscaledTime + 2f; SendRequest(); }
            if (RunHost.IsMe) SyncRun();
        }

        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.GetHoverText))]
        private static class ShopHint
        {
            private static void Postfix(CraftingStation __instance, ref string __result)
            {
                if (!IsForge(__instance)) return;
                __result += "\n" + ArenaProps.Key(true) + " Buy and upgrade companions and ballistas\nBetween waves · gold coins · this run only";
                __result = ArenaProps.Localize(__result);
            }
        }

        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.Interact))]
        private static class ShopUse
        {
            private static bool Prefix(CraftingStation __instance, Humanoid __0, bool __1, bool __2, ref bool __result)
            {
                if (!__2 || !IsForge(__instance)) return true;
                if (!__1 && __0 == Player.m_localPlayer && __instance.InUseDistance(Player.m_localPlayer))
                    ForgeShopPanel.Open(__instance);
                __result = false;
                return false;
            }
        }
    }
}
