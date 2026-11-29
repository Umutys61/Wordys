using System;
using UnityEngine;
using Wordys.Core;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

public enum NotificationAccess
{
    Allowed,
    NeedsPermission,
    Blocked
}

/// <summary>
/// Daily word reminders as local notifications (no server). Every time the app goes to the
/// background the next few are planned again from the save (DailyReminder), so they always match
/// today's state: played or not, and the current streak. Android only; elsewhere it does nothing.
/// </summary>
public class NotificationScheduler : MonoBehaviour
{
    private const string Channel = "daily_word";
    private const string SmallIcon = "wordys_small";
    private const string AskedKey = "notif_permission_asked";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        var go = new GameObject("Notifications");
        DontDestroyOnLoad(go);
        go.AddComponent<NotificationScheduler>();
    }

    /// <summary>The package also compiles in the editor (for type checks); only a real phone may call into it.</summary>
    private static bool OnDevice => Application.platform == RuntimePlatform.Android;

    public static NotificationAccess Access
    {
        get
        {
#if UNITY_ANDROID
            if (OnDevice)
            {
                switch (AndroidNotificationCenter.UserPermissionToPost)
                {
                    case PermissionStatus.Allowed:
                        var channel = AndroidNotificationCenter.GetNotificationChannel(Channel);
                        return channel.Id == Channel && channel.Importance == Importance.None
                            ? NotificationAccess.Blocked : NotificationAccess.Allowed;
                    case PermissionStatus.NotRequested:
                    case PermissionStatus.RequestPending:
                        return NotificationAccess.NeedsPermission;
                    default:
                        return NotificationAccess.Blocked;
                }
            }
#endif
            return NotificationAccess.Allowed;
        }
    }

    public static void OpenSystemSettings()
    {
#if UNITY_ANDROID
        if (!OnDevice)
            return;
        try
        {
            bool appAllowed = AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed;
            AndroidNotificationCenter.OpenNotificationSettings(appAllowed ? Channel : null);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Could not open notification settings: {e.Message}");
            Effects.Toast(L.Get("notif_settings_unavailable"));
        }
#endif
    }

    private void Start()
    {
#if UNITY_ANDROID
        if (!OnDevice)
            return;
        AndroidNotificationCenter.Initialize();
        AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(
            Channel, L.Get("notif_channel"), L.Get("notif_channel_desc"), Importance.Default));
        // The player is here now: reminders already shown are no longer needed.
        AndroidNotificationCenter.CancelAllDisplayedNotifications();
        Reschedule();
#endif
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            Reschedule();
    }

    private void OnApplicationQuit() => Reschedule();

    public static void Reschedule()
    {
#if UNITY_ANDROID
        if (!OnDevice)
            return;
        try
        {
            AndroidNotificationCenter.CancelAllScheduledNotifications();
            if (!GameSettings.Notifications || SaveStore.Instance == null)
                return;
            if (Access != NotificationAccess.Allowed)
                return;

            var now = DateTime.Now;
            var lang = GameSettings.Language;
            var status = HubSummary.Daily(SaveStore.Instance.Data.DailyFor(lang), now);
            foreach (var r in DailyReminder.Plan(now, status.PlayedToday, status.Streak, lang))
            {
                var n = new AndroidNotification(r.Title, r.Text, r.FireTime) { SmallIcon = SmallIcon };
                AndroidNotificationCenter.SendNotification(n, Channel);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Could not schedule reminders: {e.Message}");
        }
#endif
    }

    /// <summary>
    /// Asks Android 13+ for permission to post, once, at a moment the player already likes the game
    /// (never on the very first launch). Later the Settings switch can ask again.
    /// </summary>
    public static void AskOnce()
    {
        if (PlayerPrefs.GetInt(AskedKey, 0) == 1)
            return;
        PlayerPrefs.SetInt(AskedKey, 1);
        PlayerPrefs.Save();
        Ask();
    }

    public static void Ask()
    {
#if UNITY_ANDROID
        if (!OnDevice)
            return;
        try
        {
            new PermissionRequest();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Notification permission request failed: {e.Message}");
        }
#endif
    }
}
