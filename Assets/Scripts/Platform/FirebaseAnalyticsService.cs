#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Crashlytics;
using Firebase.Extensions;
using UnityEngine;

/// <summary>
/// Gameplay events to Firebase Analytics (Android). Events logged before Firebase is ready wait in a
/// short queue. Ad storage, ad user data and ad personalisation are always off; analytics storage follows
/// the player's consent (ApplyConsent). The events carry no personal data (spec §13).
/// </summary>
public class FirebaseAnalyticsService : IAnalytics
{
    private const int MaxQueued = 50;

    private readonly LogAnalytics console = new LogAnalytics();
    private readonly Queue<(string name, Parameter[] parameters)> queued = new Queue<(string, Parameter[])>();
    private bool ready, failed;

    public FirebaseAnalyticsService()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled || task.Result != DependencyStatus.Available)
            {
                failed = true;
                queued.Clear();
                Debug.LogWarning($"Firebase unavailable: {(task.IsFaulted ? task.Exception?.GetBaseException().Message : task.Result.ToString())}");
                return;
            }

            ApplyConsent();
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
            if (Services.Ads != null)
                Services.Ads.OnStateChanged += ApplyConsent; // consent form answered, privacy options changed
            ready = true;
            RemoteEconomy.Start();
            while (queued.Count > 0)
            {
                var (name, parameters) = queued.Dequeue();
                Send(name, parameters);
            }
        });
    }

    private bool? storageGranted;

    /// <summary>
    /// Ads data stays off for everyone. Analytics storage (the app instance ID on the device) follows
    /// the AdMob consent form (UMP): granted where no consent is needed, and in the EEA/UK only once the
    /// player allowed "store and/or access information on a device" (TCF purpose 1). Until then Firebase
    /// runs in its consent mode without identifiers.
    /// </summary>
    private void ApplyConsent()
    {
        bool granted = StorageConsent();
        if (storageGranted == granted)
            return;
        storageGranted = granted;
        try { Crashlytics.IsCrashlyticsCollectionEnabled = granted; } // starts off via WordysPrivacy.androidlib
        catch (Exception e) { Debug.LogWarning($"Crashlytics switch failed: {e.Message}"); }
        var on = Firebase.Analytics.ConsentStatus.Granted;
        var off = Firebase.Analytics.ConsentStatus.Denied;
        FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, Firebase.Analytics.ConsentStatus>
        {
            { ConsentType.AnalyticsStorage, granted ? on : off },
            { ConsentType.AdStorage, off },
            { ConsentType.AdUserData, off },
            { ConsentType.AdPersonalization, off },
        });
    }

    private static bool StorageConsent()
    {
#if WORDYS_ADMOB
        try
        {
            switch (GoogleMobileAds.Ump.Api.ConsentInformation.ConsentStatus)
            {
                case GoogleMobileAds.Ump.Api.ConsentStatus.NotRequired:
                    return true;
                case GoogleMobileAds.Ump.Api.ConsentStatus.Obtained:
                    return TcfPurposeOneConsent();
                default:
                    return false; // not asked yet or refused: no identifiers
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Consent status unavailable: {e.Message}");
            return false;
        }
#else
        return false;
#endif
    }

    /// <summary>UMP stores the TCF answers in the app's default SharedPreferences ("1" first = purpose 1 allowed).</summary>
    private static bool TcfPurposeOneConsent()
    {
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        using var manager = new AndroidJavaClass("android.preference.PreferenceManager");
        using var prefs = manager.CallStatic<AndroidJavaObject>("getDefaultSharedPreferences", activity);
        if (prefs.Call<int>("getInt", "IABTCF_gdprApplies", 0) != 1)
            return true;
        string purposes = prefs.Call<string>("getString", "IABTCF_PurposeConsents", "");
        return !string.IsNullOrEmpty(purposes) && purposes[0] == '1';
    }

    public void Log(string eventName, params (string key, object value)[] parameters)
    {
        console.Log(eventName, parameters);
        if (failed)
            return;

        var converted = new Parameter[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
            converted[i] = Convert(parameters[i].key, parameters[i].value);

        if (ready)
            Send(eventName, converted);
        else if (queued.Count < MaxQueued)
            queued.Enqueue((eventName, converted));
    }

    private static void Send(string name, Parameter[] parameters)
    {
        try
        {
            FirebaseAnalytics.LogEvent(name, parameters);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Analytics event {name} failed: {e.Message}");
        }
    }

    /// <summary>Numbers stay numbers (Firebase can sum and average them); bools become 0/1.</summary>
    private static Parameter Convert(string key, object value)
    {
        switch (value)
        {
            case bool b: return new Parameter(key, b ? 1L : 0L);
            case int n: return new Parameter(key, (long)n);
            case long n: return new Parameter(key, n);
            case float f: return new Parameter(key, (double)f);
            case double d: return new Parameter(key, d);
            default: return new Parameter(key, value?.ToString() ?? "");
        }
    }
}
#endif
