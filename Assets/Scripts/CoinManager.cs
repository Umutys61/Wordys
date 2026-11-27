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

    public void AddCoins(int amount)
    {
        if (amount < 0)
        {
            Debug.LogWarning("Cannot add negative coins.");
            return;
        }

        SaveStore.Instance.Data.Coins += amount;
        SaveStore.Instance.MarkDirty();
    }

    public bool SpendCoins(int amount)
    {
        if (amount < 0)
        {
            Debug.LogWarning("Cannot spend negative coins.");
            return false;
        }

        var data = SaveStore.Instance.Data;
        if (data.Coins < amount)
            return false;

        data.Coins -= amount;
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
