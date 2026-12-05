using UnityEngine;
using Wordys.Core;

/// <summary>
/// AdMob ids from Resources/ads_config.json (the real Wordys ids). Whether this build may use them is decided by
/// <see cref="AdUnitPolicy"/>: only a release AAB built with "-Ads live" (the WORDYS_LIVE_ADS define) on the release
/// package gets the real ad units. Every other build (closed-test AAB, test APK, editor, a wrong config) gets Google's
/// official test units, because tapping your own real ads can get the AdMob account suspended.
/// The app id stays real (test units work with any app id).
/// </summary>
[System.Serializable]
public class AdsConfig
{
    public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
    public const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";
    public const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";
    public const string TestBanner = "ca-app-pub-3940256099942544/6300978111";

#if WORDYS_LIVE_ADS
    public const bool LiveAdsBuild = true;
    /// <summary>Kept as a string in the build so tools/check_aab_ads.py can tell which mode an AAB was made with.</summary>
    public const string BuildMarker = "WORDYS_ADS_BUILD=live";
#else
    public const bool LiveAdsBuild = false;
    public const string BuildMarker = "WORDYS_ADS_BUILD=test";
#endif

    public string appId;
    public string rewarded;
    public string interstitial;
    public string banner;

    /// <summary>Which units this config serves; set by <see cref="Load"/>.</summary>
    [System.NonSerialized] public AdServingMode Mode = AdServingMode.Test;

    public bool IsTest => appId == TestAppId;

    public static AdsConfig Load()
    {
        var file = Resources.Load<TextAsset>("ads_config");
        if (file == null)
        {
            Debug.LogError("Resources/ads_config.json missing; ads disabled.");
            return new AdsConfig();
        }
        var config = JsonUtility.FromJson<AdsConfig>(file.text) ?? new AdsConfig();
        var mode = AdUnitPolicy.Decide(LiveAdsBuild, Debug.isDebugBuild, Application.identifier,
            config.appId, config.rewarded, config.interstitial, config.banner, out string reason);
        // One line in logcat per launch, so a tester's phone shows which ads it asks for.
        Debug.Log($"Ads: {mode} units ({reason}; {BuildMarker})");
        if (mode == AdServingMode.Live)
        {
            config.Mode = AdServingMode.Live;
            return config;
        }
        return config.WithTestUnits();
    }

    public AdsConfig WithTestUnits() => new AdsConfig
    {
        appId = appId,
        rewarded = TestRewarded,
        interstitial = TestInterstitial,
        banner = TestBanner,
        Mode = AdServingMode.Test
    };
}
