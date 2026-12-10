using System;
using HarmonyLib;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet.Armory
{
    /// <summary>Shift+Use at the arena black forge. Host reserves a mount; the inventory owner pays once.</summary>
    internal sealed class BallistaShop : MonoBehaviour
    {
        private const string Rpc = "ValhallaGauntlet_BallistaShop";
        private enum Op { Request, Charge, Paid, Receipt }
        private static readonly BallistaPurchases book = new BallistaPurchases();
        private static int hostRun;
        private static int sequence;
        private static BallistaPayment pending;
        private static ZDOID pendingForge;
        private static float retryAt;
        private float tickAt;

        public static void RegisterRpc()
        {
            book.Clear();
            hostRun = 0;
            pending = null;
            ZRoutedRpc.instance.Register<ZPackage>(Rpc, Receive);
        }

        internal static bool IsForge(CraftingStation station) => station &&
            ArenaPieces.IsArena(station.m_nview) && Utils.GetPrefabName(station.gameObject) == ArenaLayout.BlackForge;

        private static void Message(string text)
        {
            if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
        }

        private static void Request(CraftingStation station)
        {
            Player player = Player.m_localPlayer;
            int cost = GauntletConfig.BallistaCoins.Value;
            if (!player || player.IsDead() || !station.InUseDistance(player)) return;
            if (RunSnapshot.ActiveRun == 0 || !RunSnapshot.GearPutAside)
            {
                Message("Ballistas are bought with run coins, while your own gear is put aside.");
                return;
            }
            if (cost <= 0) { Message("Ballista purchases are disabled."); return; }
            if (pending != null) { Message("Your ballista purchase is still being processed."); return; }
            ItemDrop.ItemData coin = ArmoryStock.MakeItem(RunCoins.CoinPrefab, 1);
            if (coin == null || player.GetInventory().CountItems(coin.m_shared.m_name) < cost)
            {
                Message($"A ballista costs {RunCoins.Text(cost)}.");
                return;
            }
            pending = new BallistaPayment(RunSnapshot.ActiveRun, ++sequence, cost);
            pendingForge = station.m_nview.GetZDO().m_uid;
            retryAt = Time.unscaledTime + 2f;
            SendRequest();
        }

        private static void SendRequest()
        {
            if (pending == null || ZRoutedRpc.instance == null) return;
            Send(ZRoutedRpc.instance.GetServerPeerID(), pending.Answered ? Op.Paid : Op.Request,
                pending.Run, pending.Request, pending.Cost, pendingForge, pending.Paid);
        }

        private static void Send(long peer, Op op, int run, int request, int cost, ZDOID forge,
            bool paid = false, BallistaPurchases.Status status = BallistaPurchases.Status.Waiting, string message = "")
        {
            if (ZRoutedRpc.instance == null) return;
            var pkg = new ZPackage();
            pkg.Write((int)op); pkg.Write(run); pkg.Write(request); pkg.Write(cost);
            pkg.Write(forge); pkg.Write(paid); pkg.Write((int)status); pkg.Write(message);
            if (peer == ZRoutedRpc.instance.m_id) { pkg.SetPos(0); Receive(peer, pkg); }
            else ZRoutedRpc.instance.InvokeRoutedRPC(peer, Rpc, pkg);
        }

        private static void Receive(long sender, ZPackage pkg)
        {
            try
            {
                Op op = (Op)pkg.ReadInt();
                int run = pkg.ReadInt(), request = pkg.ReadInt(), price = pkg.ReadInt();
                ZDOID forge = pkg.ReadZDOID();
                bool paid = pkg.ReadBool();
                var status = (BallistaPurchases.Status)pkg.ReadInt();
                string message = pkg.ReadString();
                if (request <= 0) return;
                if (op == Op.Request || op == Op.Paid)
                {
                    if (!ZNet.instance || !ZNet.instance.IsServer()) return;
                    HostRequest(sender, op, run, request, forge, paid);
                    return;
                }
                if (!RunSnapshot.FromHost(sender) || pending == null ||
                    pending.Run != run || pending.Request != request) return;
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
                else if (op == Op.Receipt && status != BallistaPurchases.Status.Waiting)
                {
                    bool bought = status == BallistaPurchases.Status.Purchased;
                    pending.Settle(bought, amount =>
                    {
                        // Never bring run currency back into a restored personal inventory or a later run.
                        if (RunSnapshot.ActiveRun == run && RunSnapshot.GearPutAside)
                            RunCoins.Give(new GauntletPlayer { PeerId = 0 }, amount, " refunded for the ballista");
                    });
                    pending = null;
                    Message(bought ? "Ballista purchased! Unlimited ammo for this run." : message);
                }
            }
            catch (Exception e) { Jotunn.Logger.LogWarning($"Ballista purchase message failed: {e.Message}"); }
        }

        private static void HostRequest(long sender, Op op, int run, int request, ZDOID forge, bool paid)
        {
            SyncRun();
            GauntletRun game = GauntletRun.Instance;
            if (!game || run == 0 || run != hostRun)
            {
                Reject(sender, run, request, "That run has ended.");
                return;
            }
            book.Expire(Time.unscaledTime);
            BallistaPurchases.Order order = book.Find(sender, request);
            if (op == Op.Request && order == null)
            {
                if (!game.CanBuyBallista(sender, run, forge, out string why))
                {
                    Reject(sender, run, request, why);
                    return;
                }
                if (!ArenaBallistas.Available())
                {
                    Reject(sender, run, request, "The ballista or its ammunition could not be loaded. No coins spent.");
                    return;
                }
                order = book.Reserve(sender, request, GauntletConfig.BallistaCoins.Value, Time.unscaledTime);
            }
            if (op == Op.Paid && order != null)
            {
                try
                {
                    order = book.Complete(sender, request, paid, Time.unscaledTime,
                        slot => ArenaBallistas.Build(game.BallistaSite, run, slot));
                }
                catch (Exception e) { Jotunn.Logger.LogWarning($"Ballista build failed: {e.Message}"); }
            }
            if (order == null) { Reject(sender, run, request, "The purchase is unavailable. Try again between waves."); return; }
            if (order.State == BallistaPurchases.Status.Waiting)
                Send(sender, Op.Charge, run, request, order.Cost, forge);
            else
                Send(sender, Op.Receipt, run, request, order.Cost, forge, status: order.State,
                    message: "No ballista purchased: the mounts are full, payment expired, or payment/build failed. Any charged coins are refunded.");
        }

        private static void Reject(long sender, int run, int request, string message) =>
            Send(sender, Op.Receipt, run, request, 0, ZDOID.None, status: BallistaPurchases.Status.Rejected, message: message);

        private static void SyncRun()
        {
            int run = GauntletRun.Instance ? GauntletRun.Instance.BallistaRun : 0;
            if (hostRun == run) return;
            hostRun = run;
            book.Clear();
            ArenaBallistas.Sweep(run);
        }

        private void Update()
        {
            if (Time.unscaledTime < tickAt) return;
            tickAt = Time.unscaledTime + 0.5f;
            if (!ZNet.instance || !ZNetScene.instance || ZRoutedRpc.instance == null) return;
            if (pending != null && pending.Run != RunSnapshot.ActiveRun) pending = null;
            if (pending != null && Time.unscaledTime >= retryAt)
            {
                retryAt = Time.unscaledTime + 2f;
                SendRequest(); // Lost/repeated messages reuse the same transaction and never charge twice.
            }
            if (!ZNet.instance.IsServer()) return;
            SyncRun();
            book.Expire(Time.unscaledTime);
            ArenaBallistas.Sweep(hostRun);
        }

        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.GetHoverText))]
        private static class ShopHint
        {
            private static void Postfix(CraftingStation __instance, ref string __result)
            {
                if (!IsForge(__instance) || GauntletConfig.BallistaCoins.Value <= 0) return;
                __result += $"\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] Buy ballista — {RunCoins.Text(GauntletConfig.BallistaCoins.Value)}" +
                    "\nFour wall mounts · unlimited ammo · this run only";
                __result = ArenaProps.Localize(__result);
            }
        }

        [HarmonyPatch(typeof(CraftingStation), nameof(CraftingStation.Interact))]
        private static class ShopUse
        {
            private static bool Prefix(CraftingStation __instance, Humanoid __0, bool __1, bool __2, ref bool __result)
            {
                if (!__2 || !IsForge(__instance)) return true;
                if (!__1 && __0 == Player.m_localPlayer) Request(__instance);
                __result = false;
                return false;
            }
        }
    }
}
