using System;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Player settings, stored in the save file (SaveData.Settings).
/// On first launch the language follows the device language.
/// </summary>
public static class GameSettings
{
    public static event Action<GameLanguage> OnLanguageChanged;
    /// <summary>Raised when any setting changes (language, sound, haptics).</summary>
    public static event Action OnSettingsChanged;

    public static readonly int[] WordLengths = { 4, 5, 6, 7 };

    private static SettingsState Settings => SaveStore.Instance != null ? SaveStore.Instance.Data.Settings : null;

    private static GameLanguage DeviceLanguage =>
        LanguageInfo.FromSystemLanguage(Application.systemLanguage.ToString());

    public static bool LargeKeys
    {
        get => Settings?.LargeKeys == true;
        set
        {
            var s = Settings;
            if (s == null || s.LargeKeys == value)
                return;
            s.LargeKeys = value;
            SaveStore.Instance.MarkDirty();
            OnSettingsChanged?.Invoke();
        }
    }

    public static GameLanguage Language
    {
        get
        {
            var s = Settings;
            if (s == null)
                return DeviceLanguage;
            if (s.Language == null)
            {
                s.Language = DeviceLanguage;
                SaveStore.Instance.MarkDirty();
            }
            return s.Language.Value;
        }
        set
        {
            var s = Settings;
            if (s == null || s.Language == value)
                return;
            s.Language = value;
            SaveStore.Instance.MarkDirty();
            OnLanguageChanged?.Invoke(value);
            OnSettingsChanged?.Invoke();
        }
    }

    public static bool Sound
    {
        get => Settings?.Sound ?? true;
        set => Set(s => s.Sound = value);
    }

    public static bool Music
    {
        get => Settings?.Music ?? true;
        set => Set(s => s.Music = value);
    }

    public static bool ShowTileMarkers
    {
        get => Settings?.ShowTileMarkers ?? true;
        set => Set(s => s.ShowTileMarkers = value);
    }

    public static bool Haptics
    {
        get => Settings?.Haptics ?? true;
        set => Set(s => s.Haptics = value);
    }

    public static bool Notifications
    {
        get => Settings?.Notifications ?? true;
        set
        {
            Set(s => s.Notifications = value);
            if (value)
                NotificationScheduler.Ask();
            NotificationScheduler.Reschedule();
        }
    }

    /// <summary>30, 60, or 0 = the highest refresh rate the screen supports.</summary>
    public static int FrameRate
    {
        get => Settings?.FrameRate ?? 60;
        set
        {
            Set(s => s.FrameRate = value);
            ApplyFrameRate();
        }
    }

    /// <summary>Highest refresh rate of this screen in Hz (60 when unknown).</summary>
    public static int MaxRefreshRate
    {
        get
        {
            double best = Screen.currentResolution.refreshRateRatio.value;
            foreach (var r in Screen.resolutions)
                best = Math.Max(best, r.refreshRateRatio.value);
            int hz = (int)Math.Round(best);
            return hz >= 30 ? Math.Min(hz, 165) : 60;
        }
    }

    /// <summary>Fastest rate the game offers: the screen's top rate, at most 120 (the phone maximum).</summary>
    public static int TopFrameRate => Math.Min(MaxRefreshRate, 120);

    /// <summary>
    /// Without this Unity draws only 30 frames per second on Android, which feels laggy.
    /// VSync stays off so targetFrameRate decides (Android paces frames to the display itself).
    /// </summary>
    public static void ApplyFrameRate()
    {
        int rate = FrameRate;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = rate == 0 ? TopFrameRate : Math.Min(rate, MaxRefreshRate);
    }

    private static void Set(Action<SettingsState> change)
    {
        var s = Settings;
        if (s == null)
            return;
        change(s);
        SaveStore.Instance.MarkDirty();
        OnSettingsChanged?.Invoke();
    }
}
