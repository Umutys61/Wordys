using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>
    /// "Sözlüğüm": every word the player has solved, per language, oldest first and without repeats.
    /// Shown newest first, with the word's meaning, in the Statistics screen's fourth tab.
    /// </summary>
    public static class Vocabulary
    {
        /// <summary>Adds a solved word. Returns false when it was already in the list (or empty).</summary>
        public static bool Add(SaveData d, GameLanguage lang, string word)
        {
            if (string.IsNullOrWhiteSpace(word))
                return false;
            var list = ListFor(d, lang);
            string upper = LanguageInfo.ToUpper(word.Trim(), lang);
            if (list.Contains(upper))
                return false;
            list.Add(upper);
            return true;
        }

        public static int Count(SaveData d, GameLanguage lang) =>
            d.FoundWords.TryGetValue(LanguageInfo.Code(lang), out var list) && list != null ? list.Count : 0;

        /// <summary>
        /// Words to show, newest first. With a query, only words containing it (case-insensitive in the
        /// language's own rules, so "ı" finds "I" and "i" finds "İ" in Turkish).
        /// </summary>
        public static List<string> Search(SaveData d, GameLanguage lang, string query)
        {
            var result = new List<string>();
            if (!d.FoundWords.TryGetValue(LanguageInfo.Code(lang), out var list) || list == null)
                return result;
            string q = string.IsNullOrWhiteSpace(query) ? null : LanguageInfo.ToUpper(query.Trim(), lang);
            for (int i = list.Count - 1; i >= 0; i--)
                if (q == null || list[i].IndexOf(q, StringComparison.Ordinal) >= 0)
                    result.Add(list[i]);
            return result;
        }

        /// <summary>
        /// Saves from before Sözlüğüm: fill in the daily words already solved (the only solved words
        /// an older save names; journey history keeps lost words too, so it is left out).
        /// </summary>
        public static void Seed(SaveData d)
        {
            foreach (var pair in d.Daily)
            {
                var daily = pair.Value;
                if (daily == null)
                    continue;
                var lang = pair.Key == "en" ? GameLanguage.English : GameLanguage.Turkish;
                var days = new List<int>(daily.Archive.Keys);
                days.Sort();
                foreach (int day in days)
                    if (daily.Archive[day]?.Won == true)
                        Add(d, lang, daily.Archive[day].Word);
                // The first save format had no LastWord: a won round's final guess is the answer.
                if (daily.LastWon)
                    Add(d, lang, !string.IsNullOrEmpty(daily.LastWord) ? daily.LastWord
                        : daily.LastGuesses?.Count > 0 ? daily.LastGuesses[daily.LastGuesses.Count - 1] : null);
            }
        }

        private static List<string> ListFor(SaveData d, GameLanguage lang)
        {
            string key = LanguageInfo.Code(lang);
            if (!d.FoundWords.TryGetValue(key, out var list) || list == null)
                d.FoundWords[key] = list = new List<string>();
            return list;
        }
    }
}
