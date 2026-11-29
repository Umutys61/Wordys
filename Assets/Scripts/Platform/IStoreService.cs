using System;
using System.Collections.Generic;

public enum PurchaseResult
{
    Completed,
    Failed,
    AwaitingApproval
}

/// <summary>In-app purchases (spec §7.5): Unity IAP on the device, a fake in the editor.</summary>
public interface IStoreService
{
    void Initialize();

    /// <summary>Connected to the store and products are known.</summary>
    bool Ready { get; }

    /// <summary>The store's localised price text ("₺49,99"), or null if unknown. Never hard-code prices.</summary>
    string PriceOf(string productId);

    bool IsAwaitingApproval(string productId);

    void Buy(string productId, Action<PurchaseResult> onDone);

    /// <summary>Asks the store for earlier purchases again (new device). onDone(true) if the request worked.</summary>
    void Restore(Action<bool> onDone);

    event Action OnStateChanged;

    /// <summary>Persists an order. A null transaction ID denotes a restore.</summary>
    event Func<IReadOnlyList<string>, string, bool> DeliverOrder;
}
