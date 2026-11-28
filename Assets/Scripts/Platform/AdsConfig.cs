using UnityEngine;

/// <summary>AdMob ids from Resources/ads_config.json (Google test ids until the real ones are filled in).</summary>
[System.Serializable]
public class AdsConfig
{
    public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";

    public string appId;
    public string rewarded;
    public string interstitial;
    public string banner;

    public bool IsTest => appId == TestAppId;

    public static AdsConfig Load()
    {
        var file = Resources.Load<TextAsset>("ads_config");
        if (file == null)
        {
            Debug.LogError("Resources/ads_config.json missing; ads disabled.");
            return new AdsConfig();
        }
        return JsonUtility.FromJson<AdsConfig>(file.text);
    }
}
