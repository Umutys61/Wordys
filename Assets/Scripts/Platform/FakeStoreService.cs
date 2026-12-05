using System;
using System.Collections.Generic;

/// <summary>
/// Stand-in for Unity IAP. In the editor purchases always succeed (sample prices);
/// with unavailable = true (a build without IAP) the store is never ready.
/// </summary>
public class FakeStoreService : IStoreService
{
    private static readonly Dictionary<string, string> SamplePrices = new Dictionary<string, string>
    {
        { Wordys.Core.Entitlements.RemoveAds, "₺79,99 (test)" },
        { Wordys.Core.Entitlements.StarterPack, "₺79,99 (test)" },
        { "theme_neon", "₺49,99 (test)" },
        { "theme_cini", "₺49,99 (test)" },
        { "theme_kalp", "₺49,99 (test)" },
        { "coins_400", "₺24,99 (test)" },
        { "coins_1200", "₺59,99 (test)" },
        { "coins_3500", "₺119,99 (test)" },
    };

    private readonly bool unavailable;

    public FakeStoreService(bool unavailable)
    {
        this.unavailable = unavailable;
    }

    public event Action OnStateChanged;
    public event Func<IReadOnlyList<string>, string, bool> DeliverOrder;

    public bool Ready => !unavailable;

    public void Initialize() => OnStateChanged?.Invoke();

    public string PriceOf(string productId) =>
        !unavailable && productId != null && SamplePrices.TryGetValue(productId, out var price) ? price : null;

    public bool IsAwaitingApproval(string productId) => false;

    public void Buy(string productId, Action<PurchaseResult> onDone)
    {
        if (unavailable || PriceOf(productId) == null)
        {
            onDone?.Invoke(PurchaseResult.Failed);
            return;
        }
        bool delivered = DeliverOrder?.Invoke(new[] { productId }, Guid.NewGuid().ToString("N")) == true;
        onDone?.Invoke(delivered ? PurchaseResult.Completed : PurchaseResult.Failed);
    }

    public void Restore(Action<bool> onDone) => onDone?.Invoke(!unavailable);
}
