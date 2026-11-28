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
        Analytics = new LogAnalytics();

        Store.OnEntitlement += HandleEntitlement;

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
    }

    private static void HandleEntitlement(string productId)
    {
        if (SaveStore.Instance == null)
            return;

        var data = SaveStore.Instance.Data;
        if (!Entitlements.Apply(data, ThemeManager.Instance.Catalog, productId))
            return;

        SaveStore.Instance.MarkDirty();
        Analytics.Log("purchase", ("product", productId));
        if (productId == Entitlements.RemoveAds)
            Ads.SetBanner(false, default);
        ThemeManager.Instance.Refresh();
    }

    /// <summary>Unix time now, for AdPolicy.</summary>
    public static long Now => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
}
