using System;
using UnityEngine;

/// <summary>
/// Stand-in for AdMob. In the editor every ad is "ready" and finishes after a second with a
/// TEST AD toast; with unavailable = true (a build without the SDK) nothing is ever ready.
/// </summary>
public class FakeAdService : IAdService
{
    private readonly bool unavailable;

    public FakeAdService(bool unavailable)
    {
        this.unavailable = unavailable;
    }

    public event Action OnStateChanged;

    public void Initialize() => OnStateChanged?.Invoke();

    public bool RewardedReady => !unavailable;
    public bool InterstitialReady => !unavailable;
    public bool BannerReady => false;
    public Vector2 BannerSizePixels => Vector2.zero;
    public bool PrivacyOptionsRequired => false;

    public void ShowRewarded(Action<bool> onDone)
    {
        if (unavailable)
        {
            onDone?.Invoke(false);
            return;
        }
        Effects.Toast(L.Get("test_ad"));
        After(1f, () => onDone?.Invoke(true));
    }

    public void ShowInterstitial(Action onClosed)
    {
        if (unavailable)
        {
            onClosed?.Invoke();
            return;
        }
        Effects.Toast(L.Get("test_ad"));
        After(1f, () => onClosed?.Invoke());
    }

    public void SetBanner(bool requested, Rect screenArea)
    {
    }

    public void ShowPrivacyOptions()
    {
    }

    private static void After(float seconds, Action action) =>
        Tween.Run(0.01f, Ease.Linear, () => _ => { }, () => true, action, seconds);
}
