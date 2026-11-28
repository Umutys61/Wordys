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
    private RewardedAd rewarded;
    private InterstitialAd interstitial;
    private BannerView banner;
    private bool bannerWanted;
    private Rect bannerArea;
    private float rewardedRetry = FirstRetry;
    private float interstitialRetry = FirstRetry;

    public event Action OnStateChanged;

    public bool RewardedReady => rewarded != null && rewarded.CanShowAd();
    public bool InterstitialReady => interstitial != null && interstitial.CanShowAd();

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
            LoadRewarded();
            LoadInterstitial();
            if (bannerWanted)
                ShowBanner();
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

    public void SetBanner(bool visible, Rect screenArea)
    {
        bannerWanted = visible;
        if (visible)
            bannerArea = screenArea;

        if (!started)
            return;
        if (visible)
            ShowBanner();
        else
            banner?.Hide();
    }

    /// <summary>Standard 320x50 banner centred in the home screen's reserved area.</summary>
    private void ShowBanner()
    {
        float scale = MobileAds.Utils.GetDeviceScale();
        if (scale <= 0)
            scale = 1;
        // Unity screen y grows upwards; AdMob positions are in dp from the top-left corner.
        int x = Mathf.RoundToInt(bannerArea.center.x / scale - BannerWidthDp / 2f);
        int y = Mathf.RoundToInt((Screen.height - bannerArea.center.y) / scale - BannerHeightDp / 2f);
        x = Mathf.Max(0, x);
        y = Mathf.Max(0, y);

        if (banner == null)
        {
            banner = new BannerView(config.banner, AdSize.Banner, x, y);
            banner.OnBannerAdLoadFailed += e => Debug.LogWarning($"Banner load failed: {e}");
            banner.LoadAd(new AdRequest());
        }
        else
        {
            banner.SetPosition(x, y);
        }
        banner.Show();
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
