using UnityEngine;

/// <summary>
/// AdMob ids from Resources/ads_config.json. The file holds the real Wordys ids; in the editor and in
/// development builds the ad units are swapped for Google's official test units, because tapping your
/// own real ads can get the AdMob account suspended. The app id stays real (test units work with any app id).
/// </summary>
[System.Serializable]
public class AdsConfig
{
    public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
    public const string TestRewarded = "ca-app-pub-3940256099942544/5224354917";
    public const string TestInterstitial = "ca-app-pub-3940256099942544/1033173712";
    public const string TestBanner = "ca-app-pub-3940256099942544/6300978111";

    public string appId;
    public string rewarded;
    public string interstitial;
    public string banner;

    public bool IsTest => appId == TestAppId;
    /// <summary>True when the ad units are Google's test units (editor, development build, or no real ids yet).</summary>
    public bool UsesTestUnits => rewarded == TestRewarded;

    public static AdsConfig Load()
    {
        var file = Resources.Load<TextAsset>("ads_config");
        if (file == null)
        {
            Debug.LogError("Resources/ads_config.json missing; ads disabled.");
            return new AdsConfig();
        }
        var config = JsonUtility.FromJson<AdsConfig>(file.text);
        return Debug.isDebugBuild ? config.WithTestUnits() : config;
    }

    public AdsConfig WithTestUnits() => new AdsConfig
    {
        appId = appId,
        rewarded = TestRewarded,
        interstitial = TestInterstitial,
        banner = TestBanner
    };
}
