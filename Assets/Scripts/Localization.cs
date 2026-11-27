using System.Collections.Generic;
using Wordys.Core;

/// <summary>
/// UI strings for every supported language. Use L.Get("key") in code,
/// or add a LocalizedText component to a TMP text in the scene.
/// </summary>
public static class L
{
    // key -> { Turkish, English }
    private static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>
    {
        { "level",            new[] { "Seviye: {0}",           "Level: {0}" } },
        { "letters",          new[] { "{0} Harf",              "{0} Letters" } },
        { "main_menu",        new[] { "ANA MENÜ",              "MAIN MENU" } },
        { "next_level",       new[] { "SONRAKİ BÖLÜM",         "NEXT LEVEL" } },
        { "try_again",        new[] { "TEKRAR DENE",           "TRY AGAIN" } },
        { "new_word",         new[] { "YENİ KELİME",           "NEW WORD" } },
        { "close",            new[] { "KAPAT",                 "CLOSE" } },
        { "congrats",         new[] { "TEBRİKLER!",            "WELL DONE!" } },
        { "level_complete",   new[] { "Bölüm Tamamlandı!",     "Level Complete!" } },
        { "you_lost",         new[] { "KAYBETTİN",             "YOU LOST" } },
        { "win_info",         new[] { "Kelime: {0}\n+{1} altın", "Word: {0}\n+{1} coins" } },
        { "lose_info",        new[] { "Doğru kelime: {0}",     "The word was: {0}" } },
        { "statistics",       new[] { "İSTATİSTİKLER",         "STATISTICS" } },
        { "guess_dist",       new[] { "TAHMİN DAĞILIMI",       "GUESS DISTRIBUTION" } },
        { "played",           new[] { "Oyun",                  "Played" } },
        { "wins",             new[] { "Galibiyet",             "Wins" } },
        { "win_pct",          new[] { "Kazanma %",             "Win %" } },
        { "streak",           new[] { "Seri",                  "Streak" } },
        { "best_streak",      new[] { "En İyi Seri",           "Best Streak" } },
        { "hint",             new[] { "İpucu",                 "Hint" } },
        { "ad_area",          new[] { "REKLAM ALANI",          "AD AREA" } },
        { "language",         new[] { "TÜRKÇE",                "ENGLISH" } },
        { "stat_row",         new[] { "{0} Harf:  Seviye {1}  |  Oynanan {2}", "{0} Letters:  Level {1}  |  Played {2}" } },
    };

    public static string Get(string key)
    {
        if (!Strings.TryGetValue(key, out var values))
            return key;

        int index = (int)GameSettings.Language;
        return index < values.Length ? values[index] : values[0];
    }

    public static string Get(string key, params object[] args) =>
        string.Format(Get(key), args);
}
