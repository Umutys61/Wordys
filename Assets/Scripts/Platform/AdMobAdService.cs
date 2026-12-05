#if WORDYS_ADMOB && UNITY_ANDROID && !UNITY_EDITOR
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

/// <summary>
/// AdMob behind IAdService (spec §7.4, §14). Order: UMP consent → MobileAds.Initialize → load ads.
/// Nothing is requested unless consent allows it. Failed loads retry after 5, 10, 20 … 120 seconds.
/// All SDK callbacks are moved to the main thread.
/// </summary>
public class AdMobAdService : IAdService
{
    private const float FirstRetry = 5f;
    private const float MaxRetry = 120f;
    private const float BannerWidthDp = 320f;
    private const float BannerHeightDp = 50f;

    private AdsConfig config;
    private bool started;
    private bool initialized;
    private RewardedAd rewarded;
    private InterstitialAd interstitial;
    private BannerView banner;
    private bool bannerWanted;
    private bool bannerLoaded;
    private bool bannerLoading;
    private bool bannerRetryPending;
    /// <summary>True only between ShowBanner and the next Hide: the banner is on screen.</summary>
    private bool bannerOnScreen;
    private float bannerRetry = FirstRetry;
    private float rewardedRetry = FirstRetry;
    private float interstitialRetry = FirstRetry;

    public event Action OnStateChanged;

    public bool RewardedReady => rewarded != null && rewarded.CanShowAd();
    public bool InterstitialReady => interstitial != null && interstitial.CanShowAd();
    public bool BannerReady => bannerLoaded && ConsentInformation.CanRequestAds();
    public Vector2 BannerSizePixels => new Vector2(BannerWidthDp, BannerHeightDp) * BannerScale;

    public bool PrivacyOptionsRequired =>
        ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

    public void Initialize()
    {
        MainThread.Ensure();
        config = AdsConfig.Load();
        if (string.IsNullOrEmpty(config.appId))
            return;

        ConsentInformation.Update(new ConsentRequestParameters(), updateError => MainThread.Post(() =>
        {
            if (updateError != null)
                Debug.LogWarning($"Consent info update failed: {updateError.Message}");

            ConsentForm.LoadAndShowConsentFormIfRequired(formError => MainThread.Post(() =>
            {
                if (formError != null)
                    Debug.LogWarning($"Consent form: {formError.Message}");
                StartAds();
            }));
        }));
    }

    /// <summary>Initialises the SDK once consent allows ad requests.</summary>
    private void StartAds()
    {
        Changed();
        if (started || !ConsentInformation.CanRequestAds())
            return;
        started = true;

        MobileAds.Initialize(_ => MainThread.Post(() =>
        {
            initialized = true;
            LoadRewarded();
            LoadInterstitial();
            LoadBannerIfNeeded();
        }));
    }

    private void Changed() => OnStateChanged?.Invoke();

    #region Rewarded

    private void LoadRewarded()
    {
        RewardedAd.Load(config.rewarded, new AdRequest(), (ad, error) => MainThread.Post(() =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning($"Rewarded load failed: {error}");
                MainThread.Delay(rewardedRetry, LoadRewarded);
                rewardedRetry = Mathf.Min(MaxRetry, rewardedRetry * 2);
            }
            else
            {
                rewardedRetry = FirstRetry;
                rewarded = ad;
            }
            Changed();
        }));
    }

    public void ShowRewarded(Action<bool> onDone)
    {
        if (!RewardedReady)
        {
            onDone?.Invoke(false);
            return;
        }

        var ad = rewarded;
        rewarded = null;
        bool earned = false;
        bool finished = false;

        void Finish()
        {
            if (finished)
                return;
            finished = true;
            ad.Destroy();
            onDone?.Invoke(earned);
            LoadRewarded();
            Changed();
        }

        ad.OnAdFullScreenContentClosed += () => MainThread.Post(Finish);
        ad.OnAdFullScreenContentFailed += e => MainThread.Post(Finish);
        ad.Show(_ => earned = true);
        Changed();
    }

    #endregion

    #region Interstitial

    private void LoadInterstitial()
    {
        InterstitialAd.Load(config.interstitial, new AdRequest(), (ad, error) => MainThread.Post(() =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning($"Interstitial load failed: {error}");
                MainThread.Delay(interstitialRetry, LoadInterstitial);
                interstitialRetry = Mathf.Min(MaxRetry, interstitialRetry * 2);
            }
            else
            {
                interstitialRetry = FirstRetry;
                interstitial = ad;
            }
            Changed();
        }));
    }

    public void ShowInterstitial(Action onClosed)
    {
        if (!InterstitialReady)
        {
            onClosed?.Invoke();
            return;
        }

        var ad = interstitial;
        interstitial = null;
        bool finished = false;

        void Finish()
        {
            if (finished)
                return;
            finished = true;
            ad.Destroy();
            onClosed?.Invoke();
            LoadInterstitial();
            Changed();
        }

        ad.OnAdFullScreenContentClosed += () => MainThread.Post(Finish);
        ad.OnAdFullScreenContentFailed += e => MainThread.Post(Finish);
        ad.Show();
    }

    #endregion

    #region Banner

    public void SetBanner(bool requested, Rect screenArea)
    {
        bannerWanted = requested;
        if (requested && BannerReady && screenArea.width > 0 && screenArea.height > 0)
            ShowBanner(screenArea);
        else
            HideBanner();
        LoadBannerIfNeeded();
    }

    /// <summary>
    /// The plugin's Hide makes the view invisible and pauses it, so a hidden banner does not refresh
    /// (checked in googlemobileads-unity.aar, Banner.hide → setVisibility(INVISIBLE) + pause).
    /// </summary>
    private void HideBanner()
    {
        bannerOnScreen = false;
        banner?.Hide();
    }

    private void LoadBannerIfNeeded()
    {
        if (!initialized || !bannerWanted || bannerLoaded || bannerLoading || bannerRetryPending ||
            !ConsentInformation.CanRequestAds())
            return;

        if (banner == null)
        {
            banner = new BannerView(config.banner, AdSize.Banner, AdPosition.Bottom);
            banner.OnBannerAdLoaded += () => MainThread.Post(() =>
            {
                bannerLoading = false;
                bannerRetry = FirstRetry;
                if (bannerLoaded)
                    return;
                HideBanner();
                bannerLoaded = true;
                Changed();
            });
            // AdMob counts an impression once a pixel is on screen, so this should only fire while shown.
            // A warning here in logcat means an impression was recorded for a hidden banner: fix before release.
            banner.OnAdImpressionRecorded += () => MainThread.Post(() =>
            {
                if (bannerOnScreen)
                    Debug.Log("Ads: banner impression recorded while on screen");
                else
                    Debug.LogWarning("Ads: banner impression recorded while HIDDEN");
            });
            banner.OnBannerAdLoadFailed += error => MainThread.Post(() =>
            {
                Debug.LogWarning($"Banner load failed: {error}");
                bannerLoading = false;
                bannerLoaded = false;
                HideBanner();
                bannerRetryPending = true;
                MainThread.Delay(bannerRetry, () =>
                {
                    bannerRetryPending = false;
                    LoadBannerIfNeeded();
                });
                bannerRetry = Mathf.Min(MaxRetry, bannerRetry * 2);
                Changed();
            });
        }
        bannerLoading = true;
        HideBanner();
        banner.LoadAd(new AdRequest());
    }

    private static float BannerScale
    {
        get
        {
            float scale = MobileAds.Utils.GetDeviceScale();
            return scale > 0 ? scale : 1;
        }
    }

    /// <summary>Standard 320x50 banner centred in the home screen's reserved area.</summary>
    private void ShowBanner(Rect bannerArea)
    {
        float scale = BannerScale;
        // Unity screen y grows upwards; AdMob positions are in dp from the top-left corner.
        int x = Mathf.RoundToInt(bannerArea.center.x / scale - BannerWidthDp / 2f);
        int y = Mathf.RoundToInt((Screen.height - bannerArea.center.y) / scale - BannerHeightDp / 2f);
        x = Mathf.Max(0, x);
        y = Mathf.Max(0, y);

        banner.SetPosition(x, y);
        banner.Show();
        bannerOnScreen = true;
    }

    #endregion

    public void ShowPrivacyOptions()
    {
        ConsentForm.ShowPrivacyOptionsForm(error => MainThread.Post(() =>
        {
            if (error != null)
                Debug.LogWarning($"Privacy options form: {error.Message}");
            StartAds();
        }));
    }
}
#endif
