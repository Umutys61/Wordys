using System;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Global settings that persist between sessions (currently: the selected language).
/// </summary>
public static class GameSettings
{
    private const string LanguageKey = "Language";

    public static event Action<GameLanguage> OnLanguageChanged;

    private static bool loaded;
    private static GameLanguage language;

    public static GameLanguage Language
    {
        get
        {
            if (!loaded)
            {
                language = (GameLanguage)PlayerPrefs.GetInt(LanguageKey, (int)GameLanguage.Turkish);
                loaded = true;
            }
            return language;
        }
        set
        {
            if (loaded && language == value)
                return;

            language = value;
            loaded = true;
            PlayerPrefs.SetInt(LanguageKey, (int)value);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke(value);
        }
    }

    public static readonly int[] WordLengths = { 4, 5, 6, 7 };
}
