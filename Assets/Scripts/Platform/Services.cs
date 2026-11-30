using System.Collections.Generic;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Picks the real or fake ad/store/analytics services for this platform and applies purchases to the save.
/// Initialised once by AppUI.
/// </summary>
public static class Services
{
    public static IAdService Ads { get; private set; }
    public static IStoreService Store { get; private set; }
    public static IAnalytics Analytics { get; private set; }
    public static ILeaderboardService Boards { get; private set; }

    public static void Init()
    {
        if (Ads != null)
            return;
        MainThread.Ensure();

#if UNITY_EDITOR
        Ads = new FakeAdService(unavailable: false);
        Store = new FakeStoreService(unavailable: false);
#else
#if WORDYS_ADMOB && UNITY_ANDROID
        Ads = new AdMobAdService();
#else
        Ads = new FakeAdService(unavailable: true);
#endif
#if WORDYS_IAP
        Store = new UnityStoreService();
#else
        Store = new FakeStoreService(unavailable: true);
#endif
#endif
#if WORDYS_PGS && UNITY_ANDROID && !UNITY_EDITOR
        Boards = new PlayGamesLeaderboardService();
#else
        Boards = new NoLeaderboardService(pretend: Application.isEditor || (Debug.isDebugBuild && !Application.isMobilePlatform));
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        Analytics = new FirebaseAnalyticsService();
#else
        Analytics = new LogAnalytics();
#endif
        // Every coin in and out, under Firebase's own event names so its economy reports pick them up.
        CoinFlow.Moved += (amount, source) =>
        {
            if (amount > 0)
                Analytics.Log("earn_virtual_currency", ("virtual_currency_name", "coins"), ("value", amount), ("source", source));
            else
                Analytics.Log("spend_virtual_currency", ("virtual_currency_name", "coins"), ("value", -amount), ("item_name", source));
        };
        if (SaveStore.Instance.WritesBlocked)
            Store = new FakeStoreService(unavailable: true);

        Store.DeliverOrder += HandleOrder;

        // Ads and the store must never take the game down.
        try
        {
            Ads.Initialize();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Ads init failed: {e}");
        }
        try
        {
            Store.Initialize();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Store init failed: {e}");
        }
        LeaderboardSync.Attach(Boards);
        try
        {
            Boards.Initialize();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Leaderboards init failed: {e}");
        }
    }

    private static bool HandleOrder(IReadOnlyList<string> products, string transactionId)
    {
        var save = SaveStore.Instance;
        if (save == null || !Entitlements.Deliver(save.Data, ThemeManager.Instance.Catalog,
                products, transactionId, () => save.Save(flushToDisk: true), out bool changed))
            return false;

        if (changed)
            MainThread.Post(() =>
            {
                save.NotifyChanged();
                if (transactionId != null)
                    foreach (string product in products)
                        Analytics.Log("purchase", ("product", product));
                if (save.Data.AdsRemoved)
                    Ads.SetBanner(false, default);
                ThemeManager.Instance.Refresh();
            });
        return true;
    }

    /// <summary>Unix time now, for AdPolicy.</summary>
    public static long Now => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
}
