using System;
using UnityEngine;

/// <summary>
/// Coin wallet. The balance lives in SaveStore.Data.Coins; this class keeps the
/// old API and raises OnCoinChange whenever the save changes.
/// </summary>
public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }

    public event Action<int> OnCoinChange;

    private int lastBroadcast = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        SaveStore.Instance.OnChanged += Broadcast;
        Broadcast();
    }

    private void OnDestroy()
    {
        if (SaveStore.Instance != null)
            SaveStore.Instance.OnChanged -= Broadcast;
    }

    public int GetCoins() => SaveStore.Instance.Data.Coins;

    /// <summary>Adds coins; source names where they came from (analytics, see CoinFlow).</summary>
    public void AddCoins(int amount, string source = "other")
    {
        if (amount < 0)
        {
            Debug.LogWarning("Cannot add negative coins.");
            return;
        }

        Wordys.Core.CoinFlow.Earn(SaveStore.Instance.Data, amount, source);
        SaveStore.Instance.MarkDirty();
    }

    /// <summary>Spends coins if affordable; sink names what they were spent on.</summary>
    public bool SpendCoins(int amount, string sink = "other")
    {
        if (amount < 0)
        {
            Debug.LogWarning("Cannot spend negative coins.");
            return false;
        }

        if (!Wordys.Core.CoinFlow.Spend(SaveStore.Instance.Data, amount, sink))
            return false;
        SaveStore.Instance.MarkDirty();
        return true;
    }

    private void Broadcast()
    {
        int coins = GetCoins();
        if (coins == lastBroadcast)
            return;
        lastBroadcast = coins;
        OnCoinChange?.Invoke(coins);
    }

    // Debug buttons in the scene
    public void AddTestCoins() => AddCoins(1000);
    public void SpendTestCoins() => SpendCoins(5);
}
