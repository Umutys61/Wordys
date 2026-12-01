using System;
using System.Collections.Generic;
using System.Linq;

namespace Wordys.Core
{
    /// <summary>What an achievement counts. Most values are read from the save; a few are counters kept for it.</summary>
    public enum AchievementMetric
    {
        WordsFound,
        SolvedInOne,
        SolvedInTwo,
        BestJourneyStreak,
        HardLevelsWon,
        ChaptersCompleted,
        DailyWordsPlayed,
        BestDailyStreak,
        NoHintWins,
        FreePlaySixWins,
        FreePlaySevenWins,
        ThemesOwned,
        ClutchWins,
        BestSharpStreak,
        NoYellowWin,
        LengthsSolved,
        LongWins,
        BestLoginStreak,
        WeeklyChests,
        ChestsOpened,
        VocabularyWords,
        FreePlayWins,
        Bilingual,
        NightWin,
        EarlyWin,
        LuckyHardWin,
        CompletedWordChains,
        LongestWordChain,
        WordChainVersusWins
    }

    public enum AchievementMode { Journey, Daily, FreePlay, DailyArchive }

    public struct AchievementRound
    {
        public bool Won;
        public AchievementMode Mode;
        public GameLanguage Language;
        public int WordLength;
        public int GuessesUsed;
        public int MaxGuesses;
        public bool IsHard;
        public bool UsedHint;
        public bool SawYellow;
        public DateTime LocalTime;
    }

    public class AchievementDef
    {
        public string Id;
        public AchievementMetric Metric;
        public int Target;
        public int Reward;
        public bool Hidden;
        public string NameTr, NameEn, DescTr, DescEn;

        public string Name(GameLanguage l) => l == GameLanguage.Turkish ? NameTr : NameEn;
        public string Description(GameLanguage l) => string.Format(l == GameLanguage.Turkish ? DescTr : DescEn, Target);
    }

    /// <summary>Counters that only achievements need (all languages and modes together).</summary>
    public class AchievementState
    {
        public int WordsFound;
        public int SolvedInOne;
        public int SolvedInTwo;
        public int HardLevelsWon;
        public int NoHintWins;
        public int ClutchWins;
        public int SharpStreak;
        public int BestSharpStreak;
        public int NonFreePlayLongWins;
        public int WeeklyChests;
        public bool NoYellowWin;
        public bool NightWin;
        public bool EarlyWin;
        public bool LuckyHardWin;
        /// <summary>WordsFound was filled from the older win statistics once (saves made before achievements).</summary>
        public bool Seeded;
        /// <summary>Ids whose reward was collected.</summary>
        public List<string> Claimed = new List<string>();
        /// <summary>Ids the player was already told about (toast once).</summary>
        public List<string> Announced = new List<string>();
    }

    /// <summary>
    /// Achievements pay coins once when collected.
    /// Progress uses existing save statistics wherever possible.
    /// </summary>
    public static class Achievements
    {
        public static readonly AchievementDef[] All =
        {
            Def("first_word", AchievementMetric.WordsFound, 1, 20, "İlk Adım", "First Step", "İlk kelimeni bul", "Find your first word"),
            Def("words_10", AchievementMetric.WordsFound, 10, 50, "Kelime Avcısı I", "Word Hunter I", "{0} kelime bul", "Find {0} words"),
            Def("words_100", AchievementMetric.WordsFound, 100, 150, "Kelime Avcısı II", "Word Hunter II", "{0} kelime bul", "Find {0} words"),
            Def("words_500", AchievementMetric.WordsFound, 500, 400, "Kelime Avcısı III", "Word Hunter III", "{0} kelime bul", "Find {0} words"),
            Def("solve_two", AchievementMetric.SolvedInTwo, 1, 100, "Keskin Zeka", "Sharp Mind", "Bir kelimeyi 2 denemede bul", "Solve a word in 2 guesses"),
            Def("solve_one", AchievementMetric.SolvedInOne, 1, 250, "Tek Atış", "One Shot", "Bir kelimeyi ilk denemede bul", "Solve a word on the first guess"),
            Def("streak_5", AchievementMetric.BestJourneyStreak, 5, 75, "Seri Başlangıcı", "On a Roll", "Yolculukta {0}'lik seri yap", "Win {0} journey levels in a row"),
            Def("streak_10", AchievementMetric.BestJourneyStreak, 10, 150, "Seri Ustası", "Streak Master", "Yolculukta {0}'luk seri yap", "Win {0} journey levels in a row"),
            Def("streak_25", AchievementMetric.BestJourneyStreak, 25, 400, "Durdurulamaz", "Unstoppable", "Yolculukta {0}'lik seri yap", "Win {0} journey levels in a row"),
            Def("hard_1", AchievementMetric.HardLevelsWon, 1, 50, "Zor Lokma", "Tough Cookie", "Bir zor seviyeyi geç", "Beat a hard level"),
            Def("hard_10", AchievementMetric.HardLevelsWon, 10, 200, "Zorluk Avcısı", "Challenge Seeker", "{0} zor seviyeyi geç", "Beat {0} hard levels"),
            Def("chapter_1", AchievementMetric.ChaptersCompleted, 1, 100, "İlk Bölüm", "First Chapter", "Bir bölümü bitir", "Finish a chapter"),
            Def("chapter_4", AchievementMetric.ChaptersCompleted, 4, 200, "Yolcu", "Traveller", "{0} bölüm bitir", "Finish {0} chapters"),
            Def("chapter_10", AchievementMetric.ChaptersCompleted, 10, 500, "Kaşif", "Explorer", "{0} bölüm bitir", "Finish {0} chapters"),
            Def("daily_1", AchievementMetric.DailyWordsPlayed, 1, 30, "Günaydın", "Good Morning", "Günün Kelimesi'ni oyna", "Play the Daily Word"),
            Def("daily_streak_7", AchievementMetric.BestDailyStreak, 7, 150, "Sadık Oyuncu", "Regular", "Günün Kelimesi'nde {0} günlük seri", "A {0}-day Daily Word streak"),
            Def("daily_streak_30", AchievementMetric.BestDailyStreak, 30, 500, "Her Günün Kelimesi", "Every Single Day", "Günün Kelimesi'nde {0} günlük seri", "A {0}-day Daily Word streak"),
            Def("no_hint_10", AchievementMetric.NoHintWins, 10, 150, "İpucusuz", "No Help Needed", "İpucu kullanmadan {0} kelime bul", "Find {0} words without hints"),
            Def("free_6", AchievementMetric.FreePlaySixWins, 1, 100, "Altı Harf", "Six Letters", "Serbest Oyun'da 6 harfli bir kelime bul", "Solve a 6-letter word in Free Play"),
            Def("free_7", AchievementMetric.FreePlaySevenWins, 1, 150, "Yedi Harf", "Seven Letters", "Serbest Oyun'da 7 harfli bir kelime bul", "Solve a 7-letter word in Free Play"),
            Def("themes_3", AchievementMetric.ThemesOwned, 3, 200, "Koleksiyoncu", "Collector", "{0} temaya sahip ol", "Own {0} themes"),
            Def("words_1000", AchievementMetric.WordsFound, 1000, 800, "Kelime Avcısı IV", "Word Hunter IV", "{0} kelime bul", "Find {0} words"),
            Def("solve_one_3", AchievementMetric.SolvedInOne, 3, 300, "Keskin Nişancı", "Sharpshooter", "İlk tahminde {0} kelime bul", "Solve {0} words on the first guess"),
            Def("clutch_1", AchievementMetric.ClutchWins, 1, 50, "Kıl Payı", "Close Call", "Son hakkında bir kelime bul", "Solve a word on the final guess"),
            Def("clutch_10", AchievementMetric.ClutchWins, 10, 150, "Son Saniye Ustası", "Clutch Master", "Son hakkında {0} kelime bul", "Solve {0} words on the final guess"),
            Def("sharp_streak_10", AchievementMetric.BestSharpStreak, 10, 300, "İstikrar", "Consistency", "Arka arkaya {0} kelimeyi en fazla 3 tahminde bul", "Solve {0} words in a row in at most 3 guesses each"),
            Def("no_yellow", AchievementMetric.NoYellowWin, 1, 60, "Dosdoğru", "Straight Shot", "Hiç sarı harf görmeden kazan", "Win without seeing any yellow letters"),
            Def("no_hint_50", AchievementMetric.NoHintWins, 50, 250, "İpucusuz II", "No Help Needed II", "İpucu kullanmadan {0} kelime bul", "Find {0} words without hints"),
            Def("all_lengths", AchievementMetric.LengthsSolved, 4, 300, "Her Boydan", "Every Size", "4, 5, 6 ve 7 harfli birer kelime bul", "Solve a word of each length from 4 to 7"),
            Def("long_25", AchievementMetric.LongWins, 25, 250, "Uzun Soluklu", "Long Haul", "En az 6 harfli {0} kelime bul", "Solve {0} words of at least 6 letters"),
            Def("streak_50", AchievementMetric.BestJourneyStreak, 50, 800, "Efsane Seri", "Legendary Streak", "Yolculukta üst üste {0} seviye geç", "Win {0} Journey levels in a row"),
            Def("hard_25", AchievementMetric.HardLevelsWon, 25, 400, "Zorluk Avcısı II", "Challenge Seeker II", "{0} zor seviyeyi geç", "Beat {0} hard levels"),
            Def("hard_50", AchievementMetric.HardLevelsWon, 50, 800, "Zorluk Avcısı III", "Challenge Seeker III", "{0} zor seviyeyi geç", "Beat {0} hard levels"),
            Def("chapter_20", AchievementMetric.ChaptersCompleted, 20, 1000, "Gezgin", "Globetrotter", "{0} bölüm bitir", "Finish {0} chapters"),
            Def("daily_30", AchievementMetric.DailyWordsPlayed, 30, 200, "Takvim", "Calendar", "Günün Kelimesi’ni {0} kez oyna", "Play the Daily Word {0} times"),
            Def("daily_streak_100", AchievementMetric.BestDailyStreak, 100, 1500, "Yüz Gün", "Hundred Days", "Günün Kelimesi’nde {0} günlük seri yap", "Reach a {0}-day Daily Word streak"),
            Def("login_7", AchievementMetric.BestLoginStreak, 7, 100, "Her Gün Buradayım I", "Here Every Day I", "Üst üste {0} gün giriş ödülünü al", "Claim login rewards {0} days in a row"),
            Def("login_30", AchievementMetric.BestLoginStreak, 30, 300, "Her Gün Buradayım II", "Here Every Day II", "Üst üste {0} gün giriş ödülünü al", "Claim login rewards {0} days in a row"),
            Def("weekly_all_1", AchievementMetric.WeeklyChests, 1, 100, "Haftanın Yıldızı I", "Star of the Week I", "Bir hafta sandığı aç", "Open a weekly chest"),
            Def("weekly_all_4", AchievementMetric.WeeklyChests, 4, 400, "Haftanın Yıldızı II", "Star of the Week II", "{0} hafta sandığı aç", "Open {0} weekly chests"),
            Def("chests_10", AchievementMetric.ChestsOpened, 10, 200, "Sandık Avcısı", "Chest Hunter", "{0} bölüm veya hafta sandığı aç", "Open {0} chapter or weekly chests"),
            Def("themes_5", AchievementMetric.ThemesOwned, 5, 200, "Koleksiyoncu II", "Collector II", "{0} temaya sahip ol", "Own {0} themes"),
            Def("themes_10", AchievementMetric.ThemesOwned, 10, 450, "Koleksiyoncu III", "Collector III", "{0} temaya sahip ol", "Own {0} themes"),
            Def("vocab_100", AchievementMetric.VocabularyWords, 100, 200, "Sözlük Kurdu I", "Word Buff I", "Sözlüğüm’e {0} farklı kelime ekle", "Add {0} distinct words to your dictionary"),
            Def("vocab_500", AchievementMetric.VocabularyWords, 500, 500, "Sözlük Kurdu II", "Word Buff II", "Sözlüğüm’e {0} farklı kelime ekle", "Add {0} distinct words to your dictionary"),
            Def("free_25", AchievementMetric.FreePlayWins, 25, 200, "Serbest Ruh", "Free Spirit", "Serbest Oyun’da {0} kez kazan", "Win {0} Free Play rounds"),
            Def("bilingual", AchievementMetric.Bilingual, 1, 150, "İki Dilli", "Bilingual", "Türkçe ve İngilizce birer kelime bul", "Solve a word in both Turkish and English"),
            Def("chain_first", AchievementMetric.CompletedWordChains, 1, 50, "İlk Zincir", "First Chain", "Bir zincir turunu tamamla", "Complete a chain round"),
            Def("chain_ten", AchievementMetric.LongestWordChain, 10, 100, "On Halka", "Ten Links", "Tek turda {0} halka ekle", "Add {0} links in one round"),
            Def("chain_versus", AchievementMetric.WordChainVersusWins, 5, 150, "Zincir Ustası", "Chain Master", "Bilgisayarı {0} kez yen", "Beat the computer {0} times"),
            Def("night_owl", AchievementMetric.NightWin, 1, 50, "Gece Kuşu", "Night Owl", "00.00 ile 04.59 arasında kazan", "Win between 00:00 and 04:59", hidden: true),
            Def("early_bird", AchievementMetric.EarlyWin, 1, 50, "Erkenci", "Early Bird", "05.00 ile 07.59 arasında kazan", "Win between 05:00 and 07:59", hidden: true),
            Def("lucky_hard", AchievementMetric.LuckyHardWin, 1, 150, "Şanslı Gün", "Lucky Day", "Zor seviyeyi ilk tahminde geç", "Beat a hard level on the first guess", hidden: true),
        };

        private static AchievementDef Def(string id, AchievementMetric m, int target, int reward,
            string nameTr, string nameEn, string descTr, string descEn, bool hidden = false) =>
            new AchievementDef { Id = id, Metric = m, Target = target, Reward = reward, Hidden = hidden, NameTr = nameTr, NameEn = nameEn, DescTr = descTr, DescEn = descEn };

        public static AchievementDef Get(string id) => All.FirstOrDefault(a => a.Id == id);

        /// <summary>Call once after applying the result and recording a solved word in Vocabulary.</summary>
        public static void RecordRound(SaveData d, AchievementRound r)
        {
            var s = d.Achievements;
            s.SharpStreak = r.Won && r.GuessesUsed >= 1 && r.GuessesUsed <= 3 ? s.SharpStreak + 1 : 0;
            s.BestSharpStreak = Math.Max(s.BestSharpStreak, s.SharpStreak);
            if (!r.Won)
                return;

            // Archive rounds did not contribute to the original win counters.
            if (r.Mode != AchievementMode.DailyArchive)
                RecordWin(d, r.GuessesUsed, r.IsHard, r.UsedHint);

            if (r.MaxGuesses > 0 && r.GuessesUsed == r.MaxGuesses) s.ClutchWins++;
            if (r.WordLength >= 6 && r.Mode != AchievementMode.FreePlay) s.NonFreePlayLongWins++;
            s.NoYellowWin |= !r.SawYellow;
            s.LuckyHardWin |= r.IsHard && r.GuessesUsed == 1;
            if (r.LocalTime != default)
            {
                s.NightWin |= r.LocalTime.Hour < 5;
                s.EarlyWin |= r.LocalTime.Hour >= 5 && r.LocalTime.Hour < 8;
            }
        }

        /// <summary>Legacy win counters. Call RecordRound when the full round context is available.</summary>
        public static void RecordWin(SaveData d, int guessesUsed, bool hardLevel, bool usedHint)
        {
            var s = d.Achievements;
            s.WordsFound++;
            if (guessesUsed == 1) s.SolvedInOne++;
            if (guessesUsed <= 2) s.SolvedInTwo++;
            if (hardLevel) s.HardLevelsWon++;
            if (!usedHint) s.NoHintWins++;
        }

        public static int Value(SaveData d, AchievementMetric m)
        {
            var s = d.Achievements;
            switch (m)
            {
                case AchievementMetric.CompletedWordChains: return d.WordChain.CompletedChains;
                case AchievementMetric.LongestWordChain: return d.WordChain.LongestPlayerChain;
                case AchievementMetric.WordChainVersusWins: return d.WordChain.VersusWins;
                case AchievementMetric.WordsFound: return s.WordsFound;
                case AchievementMetric.SolvedInOne: return s.SolvedInOne;
                case AchievementMetric.SolvedInTwo: return s.SolvedInTwo;
                case AchievementMetric.HardLevelsWon: return s.HardLevelsWon;
                case AchievementMetric.NoHintWins: return s.NoHintWins;
                case AchievementMetric.BestJourneyStreak:
                    return d.Journeys.Values.Select(j => j.BestStreak).DefaultIfEmpty(0).Max();
                case AchievementMetric.ChaptersCompleted:
                    return d.Journeys.Values.Select(j => (j.HighestLevel - 1) / LevelRules.LevelsPerChapter).DefaultIfEmpty(0).Max();
                case AchievementMetric.DailyWordsPlayed:
                    return d.Daily.Values.Sum(x => x.Played);
                case AchievementMetric.BestDailyStreak:
                    return d.Daily.Values.Select(x => x.BestStreak).DefaultIfEmpty(0).Max();
                case AchievementMetric.FreePlaySixWins: return FreeWins(d, 6);
                case AchievementMetric.FreePlaySevenWins: return FreeWins(d, 7);
                case AchievementMetric.ThemesOwned: return d.Themes.Owned.Count;
                case AchievementMetric.ClutchWins: return s.ClutchWins;
                case AchievementMetric.BestSharpStreak: return s.BestSharpStreak;
                case AchievementMetric.NoYellowWin: return s.NoYellowWin ? 1 : 0;
                case AchievementMetric.LengthsSolved:
                    return Enumerable.Range(4, 4).Count(length => FreeWins(d, length) > 0 ||
                        d.FoundWords.Values.Any(words => words.Any(word => word?.Length == length)));
                case AchievementMetric.LongWins:
                    // Known dictionary words provide a historical lower bound without double counting wins.
                    return Math.Max(s.NonFreePlayLongWins + FreeWinsFrom(d, 6),
                        d.FoundWords.Values.Sum(words => words.Count(word => word?.Length >= 6)));
                case AchievementMetric.BestLoginStreak: return d.Login.BestStreak;
                case AchievementMetric.WeeklyChests: return s.WeeklyChests;
                case AchievementMetric.ChestsOpened:
                    return s.WeeklyChests + d.Journeys.Values.Sum(j => (j.HighestLevel - 1) / LevelRules.LevelsPerChapter);
                case AchievementMetric.VocabularyWords:
                    return Vocabulary.Count(d, GameLanguage.Turkish) + Vocabulary.Count(d, GameLanguage.English);
                case AchievementMetric.FreePlayWins: return FreeWinsFrom(d, 0);
                case AchievementMetric.Bilingual:
                    return Vocabulary.Count(d, GameLanguage.Turkish) > 0 && Vocabulary.Count(d, GameLanguage.English) > 0 ? 1 : 0;
                case AchievementMetric.NightWin: return s.NightWin ? 1 : 0;
                case AchievementMetric.EarlyWin: return s.EarlyWin ? 1 : 0;
                case AchievementMetric.LuckyHardWin: return s.LuckyHardWin ? 1 : 0;
                default: return 0;
            }
        }

        private static int FreeWins(SaveData d, int length) =>
            d.FreePlay.Values.Sum(byLength => byLength.TryGetValue(length, out var s) && s != null ? s.Wins : 0);

        private static int FreeWinsFrom(SaveData d, int minLength) =>
            d.FreePlay.Values.Sum(byLength => byLength
                .Where(entry => entry.Key >= minLength).Sum(entry => entry.Value?.Wins ?? 0));

        /// <summary>Progress toward the target, capped at the target.</summary>
        public static int Progress(SaveData d, AchievementDef a) => Math.Min(a.Target, Value(d, a.Metric));

        public static bool IsUnlocked(SaveData d, AchievementDef a) => Value(d, a.Metric) >= a.Target;
        public static bool IsClaimed(SaveData d, AchievementDef a) => d.Achievements.Claimed.Contains(a.Id);
        public static bool CanClaim(SaveData d, AchievementDef a) => IsUnlocked(d, a) && !IsClaimed(d, a);

        public static int UnlockedCount(SaveData d) => All.Count(a => IsUnlocked(d, a));
        public static int ClaimableCount(SaveData d) => All.Count(a => CanClaim(d, a));

        /// <summary>Pays the reward once. Returns the coins added (0 if not claimable).</summary>
        public static int Claim(SaveData d, AchievementDef a)
        {
            if (a == null || !CanClaim(d, a))
                return 0;
            d.Achievements.Claimed.Add(a.Id);
            CoinFlow.Earn(d, a.Reward, "achievement");
            return a.Reward;
        }

        /// <summary>Achievements unlocked since the last call (each returned once, for a "new achievement" toast).</summary>
        public static List<AchievementDef> TakeNewlyUnlocked(SaveData d)
        {
            var fresh = All.Where(a => IsUnlocked(d, a) && !d.Achievements.Announced.Contains(a.Id)).ToList();
            foreach (var a in fresh)
                d.Achievements.Announced.Add(a.Id);
            return fresh;
        }
    }
}
