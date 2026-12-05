#if WORDYS_IAP && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using Store = UnityEngine.Purchasing.StoreController;

/// <summary>
/// Unity IAP 5 behind IStoreService (spec §7.5). Non-consumables: remove_ads, the starter packs, the premium themes;
/// consumables: the coin packs (CoinPacks), which are never re-granted by a restore. Legacy products (sold up to
/// code 5) stay registered so that their late orders are still delivered, with the contents they were sold with.
/// Connect → fetch products → fetch purchases (old purchases become entitlements again).
/// A pending order and its delivery key are saved together before confirmation.
/// </summary>
public class UnityStoreService : IStoreService
{
    private static readonly string[] ProductIds =
    {
        Wordys.Core.Entitlements.RemoveAds, Wordys.Core.Entitlements.StarterPack, Wordys.Core.Entitlements.LegacyStarterPack,
        "theme_neon", "theme_cini", "theme_kalp"
    };
    private const float ReconnectSeconds = 30f;

    private Store controller;
    private readonly Dictionary<string, Action<PurchaseResult>> pendingBuys = new Dictionary<string, Action<PurchaseResult>>();
    private readonly HashSet<string> awaitingApproval = new HashSet<string>();
    private readonly HashSet<string> deliveryRetries = new HashSet<string>();
    private Action<bool> pendingRestore;
    private bool connecting;

    public bool Ready { get; private set; }

    public event Action OnStateChanged;
    public event Func<IReadOnlyList<string>, string, bool> DeliverOrder;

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
            awaitingApproval.Clear();
            foreach (var order in orders.DeferredOrders)
                TrackAwaitingApproval(order);
            foreach (var order in orders.PendingOrders)
                TrackAwaitingApproval(order);
            // Old purchases come back as entitlements; coin packs were already paid out (and consumed).
            bool restored = true;
            foreach (var order in orders.ConfirmedOrders)
                restored &= Deliver(order, null);
            FinishRestore(restored);
        });
        controller.OnPurchasesFetchFailed += failure => MainThread.Post(() =>
        {
            Debug.LogWarning($"IAP purchases fetch failed: {failure}");
            FinishRestore(false);
        });
        controller.OnPurchaseDeferred += order => MainThread.Post(() =>
        {
            TrackAwaitingApproval(order);
            FinishBuys(order, PurchaseResult.AwaitingApproval);
        });
        controller.OnPurchasePending += order => MainThread.Post(() => DeliverPending(order));
        controller.OnPurchaseConfirmed += order => MainThread.Post(() =>
        {
            bool ok = order is ConfirmedOrder;
            if (!ok)
                Debug.LogWarning($"IAP confirmation failed: {(order as FailedOrder)?.Details}");
            FinishBuys(order, ok ? PurchaseResult.Completed : PurchaseResult.Failed);
        });
        controller.OnPurchaseFailed += order => MainThread.Post(() =>
        {
            Debug.LogWarning($"IAP purchase failed: {order.FailureReason} {order.Details}");
            FinishBuys(order, PurchaseResult.Failed);
        });

        Application.focusChanged += RefreshAwaitingPurchases;
        Connect();
    }

    private void RefreshAwaitingPurchases(bool focused)
    {
        if (focused && Ready && pendingRestore == null && awaitingApproval.Count > 0)
            controller.FetchPurchases();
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
        foreach (var pack in Wordys.Core.CoinPacks.Registered)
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

    /// <summary>
    /// The new starter pack also counts as waiting while a legacy starter pack order waits for its payment:
    /// otherwise the player could pay for the same bundle (no ads + theme) twice.
    /// </summary>
    public bool IsAwaitingApproval(string productId) =>
        awaitingApproval.Contains(productId) ||
        (productId == Wordys.Core.Entitlements.StarterPack && awaitingApproval.Contains(Wordys.Core.Entitlements.LegacyStarterPack));

    public void Buy(string productId, Action<PurchaseResult> onDone)
    {
        if (IsAwaitingApproval(productId))
        {
            onDone?.Invoke(PurchaseResult.AwaitingApproval);
            return;
        }
        var product = Ready && productId != null ? controller.GetProductById(productId) : null;
        if (product == null || !product.availableToPurchase || pendingBuys.ContainsKey(productId))
        {
            onDone?.Invoke(PurchaseResult.Failed);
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

    private void DeliverPending(PendingOrder order)
    {
        string transactionId = order.Info.TransactionID;
        if (string.IsNullOrWhiteSpace(transactionId))
        {
            Debug.LogWarning("IAP pending order is missing its transaction ID.");
            FinishBuys(order, PurchaseResult.Failed);
            return;
        }

        if (Deliver(order, transactionId))
        {
            deliveryRetries.Remove(transactionId);
            controller.ConfirmPurchase(order);
        }
        else if (deliveryRetries.Add(transactionId))
        {
            MainThread.Delay(ReconnectSeconds, () =>
            {
                if (deliveryRetries.Remove(transactionId))
                    DeliverPending(order);
            });
        }
    }

    private bool Deliver(Order order, string transactionId)
    {
        var products = new List<string>();
        foreach (var item in order.CartOrdered.Items())
        {
            for (int i = 0; i < item.Quantity; i++)
                products.Add(item.Product.definition.id);
        }
        return DeliverOrder?.Invoke(products, transactionId) == true;
    }

    private void TrackAwaitingApproval(Order order)
    {
        foreach (var item in order.CartOrdered.Items())
            awaitingApproval.Add(item.Product.definition.id);
    }

    private void FinishBuys(Order order, PurchaseResult result)
    {
        foreach (var item in order.CartOrdered.Items())
        {
            string id = item.Product.definition.id;
            if (result != PurchaseResult.AwaitingApproval)
                awaitingApproval.Remove(id);
            if (pendingBuys.TryGetValue(id, out var callback))
            {
                pendingBuys.Remove(id);
                callback?.Invoke(result);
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
