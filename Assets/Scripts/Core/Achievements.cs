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
        ThemesOwned
    }

    public class AchievementDef
    {
        public string Id;
        public AchievementMetric Metric;
        public int Target;
        public int Reward;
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
        /// <summary>WordsFound was filled from the older win statistics once (saves made before achievements).</summary>
        public bool Seeded;
        /// <summary>Ids whose reward was collected.</summary>
        public List<string> Claimed = new List<string>();
        /// <summary>Ids the player was already told about (toast once).</summary>
        public List<string> Announced = new List<string>();
    }

    /// <summary>
    /// Achievements (spec §15, moved into 1.0): about 20, in tiers, each pays coins once when collected.
    /// Progress is read from the save, so it is never lost or double counted.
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
        };

        private static AchievementDef Def(string id, AchievementMetric m, int target, int reward,
            string nameTr, string nameEn, string descTr, string descEn) =>
            new AchievementDef { Id = id, Metric = m, Target = target, Reward = reward, NameTr = nameTr, NameEn = nameEn, DescTr = descTr, DescEn = descEn };

        public static AchievementDef Get(string id) => All.FirstOrDefault(a => a.Id == id);

        /// <summary>Call after every won round (any mode, any language).</summary>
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
                default: return 0;
            }
        }

        private static int FreeWins(SaveData d, int length) =>
            d.FreePlay.Values.Sum(byLength => byLength.TryGetValue(length, out var s) && s != null ? s.Wins : 0);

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
