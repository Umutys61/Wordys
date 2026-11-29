#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using Firebase;
using Firebase.Analytics;
using Firebase.Extensions;
using UnityEngine;

/// <summary>
/// Gameplay events to Firebase Analytics (Android). Events logged before Firebase is ready wait in a
/// short queue. Only analytics storage is granted: no ad personalisation or ad user data, and the
/// events carry no personal data (spec §13).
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

            FirebaseAnalytics.SetConsent(new Dictionary<ConsentType, ConsentStatus>
            {
                { ConsentType.AnalyticsStorage, ConsentStatus.Granted },
                { ConsentType.AdStorage, ConsentStatus.Denied },
                { ConsentType.AdUserData, ConsentStatus.Denied },
                { ConsentType.AdPersonalization, ConsentStatus.Denied },
            });
            FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
            ready = true;
            while (queued.Count > 0)
            {
                var (name, parameters) = queued.Dequeue();
                Send(name, parameters);
            }
        });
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
