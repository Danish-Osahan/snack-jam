using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

namespace SnackJam.Game
{
    /// <summary>
    /// Real-money purchases through Unity IAP 5: coin packs and the world bundle, all consumable. The ids must exist as
    /// in-app purchases in App Store Connect (docs/store/README.md). In the editor Unity IAP runs its fake store, which
    /// approves every purchase. A purchase is granted to the Wallet, then confirmed, so an interrupted one is granted
    /// when the store hands it back on the next start.
    /// </summary>
    public static class Store
    {
        public sealed class Pack
        {
            public readonly string Id, Fallback; // Fallback: the price shown until the store answers with the local one
            public readonly int Coins, Trays;
            public Pack(string id, string fallback, int coins, int trays) { Id = id; Fallback = fallback; Coins = coins; Trays = trays; }
        }

        public static readonly Pack Coins500 = new("com.snackjam.game.coins500", "$0.99", 500, 0);
        public static readonly Pack Coins1500 = new("com.snackjam.game.coins1500", "$2.99", 1500, 0);
        public static readonly Pack Coins4000 = new("com.snackjam.game.coins4000", "$6.99", 4000, 0);
        public static readonly Pack Bundle = new("com.snackjam.game.bundle", "$2.99", 2000, 3);
        public static readonly Pack[] Packs = { Coins500, Coins1500, Coins4000, Bundle };

        /// <summary>Prices arrived, or a purchase was granted or failed: screens showing the store redraw.</summary>
        public static event Action Changed;

        static PurchasingController iap;
        static string store;

        public static bool Ready => iap != null && iap.GetProducts(store).Count > 0;

        public static async void Connect()
        {
            if (iap != null) return;
            store = UnityIAPServices.GetDefaultStore();
            iap = new PurchasingController(store);
            iap.OnStoreConnected += _ => iap.FetchProducts(Packs.Select(p => new ProductDefinition(p.Id, ProductType.Consumable)).ToList(), store);
            iap.OnStoreDisconnected += (_, d) => Debug.Log($"Store: disconnected, {d.message}");
            iap.OnProductsFetched += (_, products) => Changed?.Invoke();
            iap.OnProductsFetchFailed += (_, f) => Debug.Log($"Store: {f.FailedFetchProducts.Count} products not found, {f.FailureReason}");
            iap.OnPurchasePending += (_, order) =>
            {
                foreach (var item in order.CartOrdered.Items())
                    if (Packs.FirstOrDefault(p => p.Id == item.Product.definition.id) is { } pack)
                    {
                        Grant(pack);
                        var m = item.Product.metadata;
                        Analytics.Purchase(pack.Id, m.localizedPrice, m.isoCurrencyCode);
                        Analytics.Coins(true, pack.Coins, "pack", pack.Id);
                    }
                iap.ConfirmPurchase(order);
                Changed?.Invoke();
            };
            iap.OnPurchaseConfirmed += (_, _) => { };
            iap.OnPurchaseFailed += (_, f) => { Debug.Log($"Store: purchase failed, {f.FailureReason}"); Changed?.Invoke(); };
            iap.OnPurchaseDeferred += (_, _) => { }; // Ask to Buy: granted later through OnPurchasePending
            try { await iap.Connect(); }
            catch (Exception e) { Debug.Log($"Store: could not connect, {e.Message}"); }
        }

        /// <summary>The store's local price ("₹89", "$0.99"), or the fallback before it answers.</summary>
        public static string PriceOf(Pack p) => iap?.GetProductById(p.Id, store)?.metadata.localizedPriceString is { Length: > 0 } s ? s : p.Fallback;

        /// <summary>Opens the platform's purchase sheet. False if the store is not ready, so the caller can say so.</summary>
        public static bool Buy(Pack p)
        {
            var product = iap?.GetProductById(p.Id, store);
            if (product == null || !product.availableToPurchase) return false;
            iap.PurchaseProduct(product);
            return true;
        }

        public static void Grant(Pack p)
        {
            Wallet.Earn(p.Coins);
            if (p.Trays > 0) Wallet.Give(Wallet.Item.Tray, p.Trays);
            PlayerPrefs.Save();
        }
    }
}
