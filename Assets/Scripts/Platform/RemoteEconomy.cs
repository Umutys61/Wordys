#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Economy and ad-frequency numbers from Firebase Remote Config, so they can be tuned without a new release.
/// The Remote Config key "economy" holds a JSON object keyed by EconomyConfig field names, e.g.
/// {"WinBase":12,"InterstitialEvery":5}. Values fetched in one session are activated at the next start
/// (the economy never changes under the player mid-session); a bad text is ignored as a whole.
/// Call once, after Firebase is available.
/// </summary>
public static class RemoteEconomy
{
    private const string Key = "economy";

    public static void Start()
    {
        try
        {
            var config = FirebaseRemoteConfig.DefaultInstance;
            config.SetDefaultsAsync(new Dictionary<string, object> { { Key, "" } }).ContinueWithOnMainThread(_ =>
                config.ActivateAsync().ContinueWithOnMainThread(activated =>
                {
                    // What an earlier session fetched is in effect from the first screen on.
                    Apply(config);
                    config.FetchAsync(TimeSpan.FromHours(12)).ContinueWithOnMainThread(fetched =>
                    {
                        if (fetched.IsFaulted || fetched.IsCanceled)
                            Debug.Log("Remote Config fetch failed (offline?), keeping the current economy.");
                    });
                }));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Remote Config unavailable: {e.Message}");
        }
    }

    private static void Apply(FirebaseRemoteConfig config)
    {
        string json = config.GetValue(Key).StringValue;
        if (!EconomyConfig.ApplyRemote(json))
            Debug.LogWarning("Remote Config 'economy' ignored: invalid text.");
        else if (!string.IsNullOrWhiteSpace(json))
            Debug.Log("Remote Config economy applied.");
    }
}
#endif
