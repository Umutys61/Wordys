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
        { "stat_row",         new[] { "{0} Harf:  Serbest  |  Oynanan {1}  |  Kazanılan {2}", "{0} Letters:  Free play  |  Played {1}  |  Won {2}" } },
        { "play_level",       new[] { "OYNA · Seviye {0}",     "PLAY · Level {0}" } },
        { "daily_word",       new[] { "GÜNÜN KELİMESİ",        "DAILY WORD" } },
        { "free_play_n",      new[] { "SERBEST · {0} Harf",    "FREE PLAY · {0} Letters" } },
        { "extra_guess_title", new[] { "SON ŞANS!",            "LAST CHANCE!" } },
        { "extra_guess_offer", new[] { "{0} altın ver, bir tahmin hakkı daha kazan.", "Pay {0} coins for one more guess." } },
        { "extra_guess_no_coins", new[] { "Bir tahmin hakkı daha {0} altın. Yeterli altının yok.", "One more guess costs {0} coins. Not enough coins." } },
        { "extra_guess_buy",  new[] { "+1 HAK ({0})",          "+1 GUESS ({0})" } },
        { "give_up",          new[] { "VAZGEÇ",                "GIVE UP" } },
        { "streak_n",         new[] { "Seri: {0}",          "Streak: {0}" } },
        { "chest_opened",     new[] { "Bölüm sandığı: +{0} altın, +{1} ipucu", "Chapter chest: +{0} coins, +{1} hints" } },
        { "theme_unlocked",   new[] { "Yeni tema açıldı: {0}", "New theme unlocked: {0}" } },
        { "copied",           new[] { "Sonuç panoya kopyalandı", "Result copied to clipboard" } },
        { "already_played_today", new[] { "Bugünün kelimesini oynadın!", "You already played today's word!" } },
        { "word_is",          new[] { "Kelime: {0}",           "Word: {0}" } },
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
