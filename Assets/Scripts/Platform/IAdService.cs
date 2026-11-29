using System;
using UnityEngine;

/// <summary>
/// Ads behind one interface (spec §7.4): AdMob on the device, a fake in the editor.
/// Callbacks always arrive on the main thread. The game never waits for an ad.
/// </summary>
public interface IAdService
{
    void Initialize();

    bool RewardedReady { get; }
    /// <summary>onDone(true) only if the player earned the reward.</summary>
    void ShowRewarded(Action<bool> onDone);

    bool InterstitialReady { get; }
    void ShowInterstitial(Action onClosed);

    bool BannerReady { get; }
    Vector2 BannerSizePixels { get; }

    /// <summary>Requests a banner while eligible. An empty area keeps it hidden until layout is ready.</summary>
    void SetBanner(bool requested, Rect screenArea);

    /// <summary>The consent (UMP) form says a "privacy options" entry point is required.</summary>
    bool PrivacyOptionsRequired { get; }
    void ShowPrivacyOptions();

    /// <summary>Readiness changed (ad loaded, failed, consent finished).</summary>
    event Action OnStateChanged;
}
