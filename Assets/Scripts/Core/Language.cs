using System.Collections.Generic;
using System.Globalization;

namespace Wordys.Core
{
    public enum GameLanguage
    {
        Turkish = 0,
        English = 1
    }

    /// <summary>
    /// Per-language rules: alphabet, upper-casing and the code used for
    /// word list folders and save keys.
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

        public static IReadOnlyCollection<char> Alphabet(GameLanguage lang) =>
            lang == GameLanguage.Turkish ? TurkishAlphabet : EnglishAlphabet;

        public static bool IsInAlphabet(char upperLetter, GameLanguage lang) =>
            (lang == GameLanguage.Turkish ? TurkishAlphabet : EnglishAlphabet).Contains(upperLetter);

        /// <summary>"tr" or "en": word list folder name and save key.</summary>
        public static string Code(GameLanguage lang) =>
            lang == GameLanguage.Turkish ? "tr" : "en";

        /// <summary>
        /// First-launch language from the device (Unity's SystemLanguage name):
        /// Turkish devices get Turkish, everything else English.
        /// </summary>
        public static GameLanguage FromSystemLanguage(string unitySystemLanguageName) =>
            unitySystemLanguageName == "Turkish" ? GameLanguage.Turkish : GameLanguage.English;

        public static string ToUpper(string text, GameLanguage lang) =>
            text.ToUpper(Culture(lang));

        public static char ToUpper(char c, GameLanguage lang) =>
            char.ToUpper(c, Culture(lang));
    }
}
