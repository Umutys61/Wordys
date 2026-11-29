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
        { "main_menu",        new[] { "ANA SAYFA",             "HOME" } },
        { "next_level",       new[] { "SONRAKİ SEVİYE",        "NEXT LEVEL" } },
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
        { "chapter_done",     new[] { "{0}. BÖLÜM TAMAMLANDI!", "CHAPTER {0} COMPLETE!" } },
        { "tap_to_open",      new[] { "Açmak için sandığa dokun", "Tap the chest to open it" } },
        { "open_chest",       new[] { "SANDIĞI AÇ",            "OPEN CHEST" } },
        { "collect",          new[] { "TOPLA",                 "COLLECT" } },
        { "next_chapter",     new[] { "Sıradaki bölüm: {0}",   "Next chapter: {0}" } },
        { "plus_n",           new[] { "+{0}",                  "+{0}" } },
        { "theme_unlocked",   new[] { "Yeni tema açıldı: {0}", "New theme unlocked: {0}" } },
        { "copied",           new[] { "Sonuç panoya kopyalandı", "Result copied to clipboard" } },
        { "already_played_today", new[] { "Bugünün kelimesini oynadın!", "You already played today's word!" } },
        { "word_is",          new[] { "Kelime: {0}",           "Word: {0}" } },

        // Plan 2: navigation and bars
        { "nav_home",         new[] { "Ana Sayfa",             "Home" } },
        { "nav_shop",         new[] { "Mağaza",                "Shop" } },
        { "nav_themes",       new[] { "Temalar",               "Themes" } },
        { "nav_stats",        new[] { "İstatistik",            "Stats" } },
        { "settings",         new[] { "AYARLAR",               "SETTINGS" } },
        { "back",             new[] { "GERİ",                  "BACK" } },
        { "coming_soon",      new[] { "Yakında",               "Coming soon" } },

        // Home
        { "chapter_card",     new[] { "Bölüm {0}",             "Chapter {0}" } },
        { "levels_to_chest",  new[] { "Sandığa {0} seviye",    "{0} levels to the chest" } },
        { "hard_level_sticker", new[] { "ZOR · {0} hak · 2×",  "HARD · {0} tries · 2×" } },
        { "ach_progress",     new[] { "{0}/{1} tamamlandı",    "{0}/{1} done" } },
        { "ach_claimable",    new[] { "{0} ödül seni bekliyor", "{0} rewards waiting" } },
        { "ach_new_one",      new[] { "Yeni başarım: {0}",     "Achievement: {0}" } },
        { "ach_new_many",     new[] { "{0} yeni başarım!",     "{0} new achievements!" } },
        { "how_to_play_card", new[] { "NASIL OYNANIR",         "HOW TO PLAY" } },
        { "how_to_play_status", new[] { "Kurallar ve renkler", "Rules and colours" } },
        { "tap_to_open_short", new[] { "Açmak için dokun",     "Tap to open" } },
        { "hard_level_hint",  new[] { "Zor seviye: {0} tahmin hakkı", "Hard level: {0} guesses" } },
        { "daily_ready",      new[] { "Bugünkü kelime hazır",  "Today's word is ready" } },
        { "daily_done",       new[] { "Bugün tamamlandı",      "Done for today" } },
        { "daily_next",       new[] { "Yeni kelime {0}",       "Next word in {0}" } },
        { "daily_reward",     new[] { "GÜNLÜK ÖDÜL",           "DAILY REWARD" } },
        { "login_day",        new[] { "{0}. gün",              "Day {0}" } },
        { "login_ready",      new[] { "{0}. gün ödülü hazır",  "Day {0} reward ready" } },
        { "login_claimed",    new[] { "Bugün alındı",          "Claimed today" } },
        { "claim",            new[] { "AL",                    "CLAIM" } },
        { "day7_chest",       new[] { "7. GÜN SANDIĞI",        "DAY 7 CHEST" } },
        { "weekly_reward",    new[] { "Haftalık Ödül",         "Weekly Reward" } },
        { "see_you_tomorrow", new[] { "Takvim yarın baştan başlıyor", "The calendar starts again tomorrow" } },
        { "claimed",          new[] { "ALINDI",                "CLAIMED" } },
        { "chest",            new[] { "Sandık",                "Chest" } },
        { "free_play",        new[] { "SERBEST OYUN",          "FREE PLAY" } },
        { "achievements",     new[] { "BAŞARIMLAR",            "ACHIEVEMENTS" } },
        { "unlocks_at",       new[] { "Seviye {0}'de açılır",  "Unlocks at level {0}" } },
        { "n_letters_btn",    new[] { "{0} HARF",              "{0} LETTERS" } },
        { "plus_coins",       new[] { "+{0} altın",            "+{0} coins" } },
        { "plus_hints",       new[] { "+{0} ipucu",            "+{0} hints" } },
        { "tap_to_play",      new[] { "Oynamak için dokun",    "Tap to play" } },
        { "tap_to_claim",     new[] { "Almak için dokun",      "Tap to claim" } },
        { "n_letters_list",   new[] { "{0} harf",              "{0} letters" } },

        // Game screen
        { "hard_level",       new[] { "ZOR SEVİYE",            "HARD LEVEL" } },
        { "hard_level_badge", new[] { "ZOR SEVİYE · 2×",       "HARD LEVEL · 2×" } },
        { "hard_level_toast", new[] { "Zor seviye! {0} hak, 2× altın", "Hard level! {0} tries, 2× coins" } },
        { "level_chapter",    new[] { "Seviye {0} · Bölüm {1}", "Level {0} · Chapter {1}" } },
        { "hint_reveal",      new[] { "Göster {0}",            "Reveal {0}" } },
        { "hint_eliminate",   new[] { "Ele {0}",               "Remove {0}" } },
        { "hint_reveal_name", new[] { "Göster",                "Reveal" } },
        { "hint_eliminate_name", new[] { "Ele",                "Remove" } },
        { "hint_token",       new[] { "{0} jeton",             "{0} tokens" } },
        { "hint_reveal_token", new[] { "Göster · {0} jeton",   "Reveal · {0} tokens" } },
        { "hint_eliminate_token", new[] { "Ele · {0} jeton",  "Remove · {0} tokens" } },
        { "not_enough_coins", new[] { "Yeterli altının yok",   "Not enough coins" } },
        { "nothing_to_eliminate", new[] { "Elenecek harf kalmadı", "No letters left to eliminate" } },
        { "not_in_list",      new[] { "Sözlükte yok",          "Not in word list" } },
        { "level_up",         new[] { "Seviye {0}!",           "Level {0}!" } },
        { "level_unlocked",   new[] { "Seviye {0} açıldı",     "Level {0} unlocked" } },
        { "solved_in",        new[] { "{0}/{1} denemede buldun", "Solved in {0}/{1}" } },
        { "share",            new[] { "PAYLAŞ",                "SHARE" } },
        { "double_coins_ad",  new[] { "2× altın (reklam)",     "2× coins (ad)" } },
        { "extra_guess_ad",   new[] { "Reklam izle: +1 hak",   "Watch an ad: +1 guess" } },
        { "hint_free_ad",     new[] { "+1 İpucu",              "+1 Hint" } },
        { "free_hint_limit",  new[] { "Bugünlük bedava ipucu hakkın bitti", "No more free hints today" } },
        { "ad_not_ready",     new[] { "Reklam şu an hazır değil", "No ad available right now" } },
        { "test_ad",          new[] { "TEST REKLAMI",          "TEST AD" } },
        { "store_unavailable", new[] { "Mağaza kullanılamıyor", "Store unavailable" } },
        { "owned",            new[] { "SAHİPSİN",              "OWNED" } },
        { "purchase_done",    new[] { "Satın alma tamamlandı", "Purchase complete" } },
        { "purchase_failed",  new[] { "Satın alma tamamlanmadı", "Purchase not completed" } },
        { "purchase_pending", new[] { "Ödeme onayı bekleniyor", "Waiting for payment approval" } },
        { "purchase_pending_short", new[] { "Bekliyor", "Pending" } },
        { "save_read_only",   new[] { "Kayıt açılamadı. Bu oturum kaydedilmeyecek. Oyunu yeniden başlat.", "Could not open your save. This session will not be saved. Restart the game." } },
        { "save_reset",       new[] { "Kayıt bozuktu, oyun baştan başlıyor.", "Your save was damaged, so the game starts over." } },
        { "save_recovered",   new[] { "Son sağlam kayıt geri yüklendi.", "Your last valid backup was restored." } },
        { "daily_unavailable", new[] { "Günün Kelimesi şu anda açılamıyor.", "The daily puzzle is unavailable." } },
        { "restore_done",     new[] { "Satın almalar kontrol edildi", "Purchases checked" } },
        { "restore_failed",   new[] { "Geri yükleme yapılamadı", "Could not restore" } },
        { "privacy_options",  new[] { "Gizlilik seçenekleri (reklam izni)", "Privacy options (ad consent)" } },
        { "the_word",         new[] { "Kelime",                "The word" } },

        // How to play
        { "how_to_play",      new[] { "NASIL OYNANIR?",        "HOW TO PLAY" } },
        { "htp_intro",        new[] { "Gizli kelimeyi {0} denemede bul. Her tahmin sözlükte olan bir kelime olmalı. Kutuların renkleri ve simgeleri ipucu verir:",
                                      "Find the hidden word in {0} tries. Every guess must be a real word. Tile colours and symbols give you clues:" } },
        { "htp_correct",      new[] { "<b>{0}</b> kelimede var ve doğru yerde.", "<b>{0}</b> is in the word, in the right spot." } },
        { "htp_wrong_place",  new[] { "<b>{0}</b> kelimede var ama başka yerde.", "<b>{0}</b> is in the word, but in another spot." } },
        { "htp_absent",       new[] { "<b>{0}</b> kelimede yok.",  "<b>{0}</b> is not in the word." } },
        { "htp_hard",         new[] { "Her 10. seviye <b>zor seviye</b>: {0} hak, 2× altın.", "Every 10th level is a <b>hard level</b>: {0} tries, 2× coins." } },
        { "htp_hints",        new[] { "<b>Göster</b> bir harfi yerine koyar, <b>Ele</b> yanlış harfleri klavyeden siler.",
                                      "<b>Reveal</b> places one letter, <b>Remove</b> clears wrong letters from the keyboard." } },
        { "got_it",           new[] { "ANLADIM",               "GOT IT" } },

        // Themes and shop
        { "selected",         new[] { "SEÇİLİ",                "SELECTED" } },
        { "select",           new[] { "SEÇ",                   "SELECT" } },
        { "buy_coins",        new[] { "{0} altın",             "{0} coins" } },
        { "unlock_chapter",   new[] { "Bölüm {0} ödülü",       "Chapter {0} reward" } },
        { "premium",          new[] { "Mağazada",              "In the shop" } },
        { "preview",          new[] { "Önizleme",              "Preview" } },
        { "tap_to_preview",   new[] { "Önizlemek için dokun",  "Tap to preview" } },
        { "theme_bought",     new[] { "Tema açıldı!",          "Theme unlocked!" } },
        { "shop",             new[] { "MAĞAZA",                "SHOP" } },
        { "themes",           new[] { "TEMALAR",               "THEMES" } },
        { "remove_ads",       new[] { "Reklamları Kaldır",     "Remove Ads" } },
        { "remove_ads_desc",  new[] { "Banner ve ara reklamlar kalkar. Ödüllü reklamlar isteğe bağlı kalır.", "No more banners or interstitials. Rewarded ads stay optional." } },
        { "theme_named",      new[] { "{0} Teması",            "{0} Theme" } },
        { "theme_desc_neon",  new[] { "Parlayan kutular, yıldızlar ve synth sesleri.", "Glowing tiles, stars and synth sounds." } },
        { "theme_desc_cini",  new[] { "İznik çinisi desenleri, kobalt mavisi ve turkuaz.", "Iznik tile patterns in cobalt blue and turquoise." } },
        { "coin_packs",       new[] { "Altın Paketleri",       "Coin Packs" } },
        { "pack_popular",     new[] { "EN POPÜLER",            "POPULAR" } },
        { "pack_best",        new[] { "EN AVANTAJLI",          "BEST VALUE" } },
        { "no_banner",        new[] { "Ana sayfada banner yok", "No banner on the home screen" } },
        { "no_interstitial",  new[] { "Seviye aralarında reklam yok", "No ads between levels" } },
        { "rewarded_optional", new[] { "Ödüllü reklamlar isteğe bağlı kalır", "Rewarded ads stay optional" } },
        { "coin_themes",      new[] { "Altınla Açılan Temalar", "Themes for Coins" } },
        { "coin_themes_desc", new[] { "Defter, Yıldızlı Gece ve Uzay'ı altınla; Orman ve Okyanus'u bölüm sandıklarıyla aç.", "Unlock Notebook, Starry Night and Space with coins, and Forest and Ocean from chapter chests." } },
        { "go_to_themes",     new[] { "TEMALARA GİT",          "SEE THEMES" } },
        { "restore",          new[] { "Satın almaları geri yükle", "Restore purchases" } },

        // Stats
        { "journey",          new[] { "YOLCULUK",              "JOURNEY" } },
        { "level_label",      new[] { "Seviye",                "Level" } },
        { "chapter_label",    new[] { "Bölüm",                 "Chapter" } },
        { "highest_level",    new[] { "En Yüksek",             "Highest" } },
        { "free_row",         new[] { "{0} harf", "{0} letters" } },
        { "free_row_stats",   new[] { "Oyun {0} · Kazanma %{1}", "Played {0} · Win {1}%" } },
        { "no_games_yet",     new[] { "Henüz oyun yok",        "No games yet" } },

        // Settings
        { "sound",            new[] { "Ses",                   "Sound" } },
        { "haptics",          new[] { "Titreşim",              "Vibration" } },
        { "music",            new[] { "Müzik",                 "Music" } },
        { "on",               new[] { "AÇIK",                  "ON" } },
        { "off",              new[] { "KAPALI",                "OFF" } },
        { "language_label",   new[] { "Dil",                   "Language" } },
        { "privacy",          new[] { "Gizlilik politikası",   "Privacy policy" } },
        { "credits",          new[] { "Emeği geçenler ve lisanslar", "Credits & licences" } },
        { "terms",            new[] { "Kullanım koşulları",    "Terms of service" } },
        { "contact",          new[] { "İletişim ve destek",    "Contact & support" } },
        { "version",          new[] { "Sürüm {0}",             "Version {0}" } },
        { "test_coins",       new[] { "+1000 altın (test)",    "+1000 coins (test)" } },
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

    public static string PurchaseMessage(PurchaseResult result) => Get(result switch
    {
        PurchaseResult.Completed => "purchase_done",
        PurchaseResult.AwaitingApproval => "purchase_pending",
        _ => "purchase_failed"
    });
}
