#if WORDYS_IAP && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using Store = UnityEngine.Purchasing.StoreController;

/// <summary>
/// Unity IAP 5 behind IStoreService (spec §7.5). Non-consumables: remove_ads, theme_neon, theme_cini;
/// consumables: the coin packs (CoinPacks), which are never re-granted by a restore.
/// Connect → fetch products → fetch purchases (old purchases become entitlements again).
/// A pending order is granted first and then confirmed, so a crash in between re-delivers it.
/// </summary>
public class UnityStoreService : IStoreService
{
    private static readonly string[] ProductIds = { Wordys.Core.Entitlements.RemoveAds, "theme_neon", "theme_cini" };
    private const float ReconnectSeconds = 30f;

    private Store controller;
    private readonly Dictionary<string, Action<bool>> pendingBuys = new Dictionary<string, Action<bool>>();
    private Action<bool> pendingRestore;
    private bool connecting;

    public bool Ready { get; private set; }

    public event Action OnStateChanged;
    public event Action<string> OnEntitlement;

    public void Initialize()
    {
        MainThread.Ensure();
        controller = UnityIAPServices.StoreController();

        controller.OnStoreDisconnected += _ => MainThread.Post(() =>
        {
            Ready = false;
            Changed();
            MainThread.Delay(ReconnectSeconds, Connect);
        });
        controller.OnProductsFetched += _ => MainThread.Post(() =>
        {
            Ready = true;
            Changed();
            controller.FetchPurchases();
        });
        controller.OnProductsFetchFailed += failure => MainThread.Post(() =>
        {
            Debug.LogWarning($"IAP products fetch failed: {failure}");
            MainThread.Delay(ReconnectSeconds, FetchProducts);
        });
        controller.OnPurchasesFetched += orders => MainThread.Post(() =>
        {
            // Old purchases come back as entitlements; coin packs were already paid out (and consumed).
            foreach (var order in orders.ConfirmedOrders)
                Grant(order, includeCoinPacks: false);
            FinishRestore(true);
        });
        controller.OnPurchasesFetchFailed += failure => MainThread.Post(() =>
        {
            Debug.LogWarning($"IAP purchases fetch failed: {failure}");
            FinishRestore(false);
        });
        controller.OnPurchasePending += order => MainThread.Post(() =>
        {
            Grant(order);
            controller.ConfirmPurchase(order);
        });
        controller.OnPurchaseConfirmed += order => MainThread.Post(() =>
        {
            bool ok = order is ConfirmedOrder;
            if (!ok)
                Debug.LogWarning($"IAP confirmation failed: {(order as FailedOrder)?.Details}");
            FinishBuys(order, ok);
        });
        controller.OnPurchaseFailed += order => MainThread.Post(() =>
        {
            Debug.LogWarning($"IAP purchase failed: {order.FailureReason} {order.Details}");
            FinishBuys(order, false);
        });

        Connect();
    }

    private async void Connect()
    {
        if (connecting)
            return;
        connecting = true;
        try
        {
            await controller.Connect();
            FetchProducts();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"IAP connect failed: {e.Message}");
            MainThread.Delay(ReconnectSeconds, Connect);
        }
        finally
        {
            connecting = false;
        }
    }

    private void FetchProducts()
    {
        var definitions = new List<ProductDefinition>();
        foreach (var id in ProductIds)
            definitions.Add(new ProductDefinition(id, ProductType.NonConsumable));
        foreach (var pack in Wordys.Core.CoinPacks.All)
            definitions.Add(new ProductDefinition(pack.ProductId, ProductType.Consumable));
        controller.FetchProducts(definitions);
    }

    public string PriceOf(string productId)
    {
        if (!Ready || productId == null)
            return null;
        var product = controller.GetProductById(productId);
        return product != null && product.availableToPurchase ? product.metadata.localizedPriceString : null;
    }

    public void Buy(string productId, Action<bool> onDone)
    {
        var product = Ready && productId != null ? controller.GetProductById(productId) : null;
        if (product == null || !product.availableToPurchase || pendingBuys.ContainsKey(productId))
        {
            onDone?.Invoke(false);
            return;
        }
        pendingBuys[productId] = onDone;
        controller.PurchaseProduct(product);
    }

    public void Restore(Action<bool> onDone)
    {
        if (!Ready)
        {
            onDone?.Invoke(false);
            return;
        }
        pendingRestore = onDone;
        controller.FetchPurchases();
    }

    private void Grant(Order order, bool includeCoinPacks = true)
    {
        foreach (var item in order.CartOrdered.Items())
        {
            string id = item.Product.definition.id;
            if (!includeCoinPacks && Wordys.Core.CoinPacks.IsPack(id))
                continue;
            OnEntitlement?.Invoke(id);
        }
    }

    private void FinishBuys(Order order, bool ok)
    {
        foreach (var item in order.CartOrdered.Items())
        {
            string id = item.Product.definition.id;
            if (pendingBuys.TryGetValue(id, out var callback))
            {
                pendingBuys.Remove(id);
                callback?.Invoke(ok);
            }
        }
        Changed();
    }

    private void FinishRestore(bool ok)
    {
        var callback = pendingRestore;
        pendingRestore = null;
        callback?.Invoke(ok);
        Changed();
    }

    private void Changed() => OnStateChanged?.Invoke();
}
#endif
