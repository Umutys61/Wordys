using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum GameLanguage
{
    Turkish = 0,
    English = 1
}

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

/// <summary>
/// Per-language rules: alphabet, upper-casing and the folder its word lists live in.
/// </summary>
public static class LanguageInfo
{
    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");

    private static readonly HashSet<char> TurkishAlphabet = new HashSet<char>
    {
        'A','B','C','Ç','D','E','F','G','Ğ','H','I','İ',
        'J','K','L','M','N','O','Ö','P','R','S','Ş',
        'T','U','Ü','V','Y','Z'
    };

    private static readonly HashSet<char> EnglishAlphabet = new HashSet<char>
    {
        'A','B','C','D','E','F','G','H','I','J','K','L','M',
        'N','O','P','Q','R','S','T','U','V','W','X','Y','Z'
    };

    public static CultureInfo Culture(GameLanguage lang) =>
        lang == GameLanguage.Turkish ? Turkish : CultureInfo.InvariantCulture;

    public static HashSet<char> Alphabet(GameLanguage lang) =>
        lang == GameLanguage.Turkish ? TurkishAlphabet : EnglishAlphabet;

    /// <summary>Folder name under Resources/Words/ and the PlayerPrefs key prefix.</summary>
    public static string Code(GameLanguage lang) =>
        lang == GameLanguage.Turkish ? "tr" : "en";

    public static string ToUpper(string text, GameLanguage lang) =>
        text.ToUpper(Culture(lang));

    public static char ToUpper(char c, GameLanguage lang) =>
        char.ToUpper(c, Culture(lang));
}
