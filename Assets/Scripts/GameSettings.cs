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

    public static bool Haptics
    {
        get => Settings?.Haptics ?? true;
        set => Set(s => s.Haptics = value);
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
