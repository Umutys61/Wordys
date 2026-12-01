using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Wordys.Core;

namespace Wordys.EconomySim
{
    internal record Profile(string Name, int LevelAttempts, int DailyInterval, int ArchivesPerDay,
        int RewardedAds, double HintChance, int ShieldStock);

    internal record Scenario(string Name, int ThemePricePercent, int QuestRewardPercent, bool NewAchievements = true)
    {
        public int ThemePrice(ThemeDefinition theme) => theme.CoinPrice * ThemePricePercent / 100;
    }

    internal record WeekResult(int Number, DateTime FirstDay, int Days, int Quests, bool Chest, bool Doubled);

    internal record DayResult(int Number, long Earned, long Spent, int Balance, int Level, string[] Themes);

    internal sealed class SimulationResult
    {
        public Profile Profile { get; }
        public List<WeekResult> Weeks { get; } = new List<WeekResult>();
        public List<DayResult> Days { get; } = new List<DayResult>();
        public Dictionary<(string Direction, string Tag), long> Movements { get; } =
            new Dictionary<(string Direction, string Tag), long>();
        public Dictionary<string, int> ThemeDays { get; } = new Dictionary<string, int>(StringComparer.Ordinal);
        public int LevelAttempts, LevelWins, HardAttempts, WinGuesses;
        public int DailyAttempts, DailyWins, ArchiveVisits, ArchiveRounds;
        public int AdsWatched, HintsUsed, ShieldsLeft;
        public int NewAchievementCoins;
        public double AverageWinGuesses => LevelWins == 0 ? 0 : (double)WinGuesses / LevelWins;

        public SimulationResult(Profile profile) => Profile = profile;
    }

    internal sealed class SimulationInputs
    {
        public const GameLanguage Language = GameLanguage.Turkish;

        public ThemeCatalog Themes { get; }
        public IReadOnlyList<ThemeDefinition> CoinThemes { get; }
        public IReadOnlyList<string> DailyCalendar { get; }
        public IReadOnlyDictionary<int, JourneyWordPicker> JourneyPickers { get; }

        public SimulationInputs()
        {
            string output = AppContext.BaseDirectory;
            Themes = new ThemeCatalog(Directory.EnumerateFiles(Path.Combine(output, "Themes"), "*.json")
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => ThemeParser.Parse(File.ReadAllText(path))));
            CoinThemes = Themes.All.Where(theme => theme.UnlockType == "coins" && theme.CoinPrice > 0).ToArray();
            DailyCalendar = ReadWords("daily_5.txt", 5);
            JourneyPickers = Enumerable.Range(4, 4).ToDictionary(length => length, length =>
                new JourneyWordPicker(ReadWords($"answers_{length}.txt", length)));
        }

        private static IReadOnlyList<string> ReadWords(string file, int length)
        {
            string text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Words", file));
            var words = WordListParser.Parse(text, Language, length).Words;
            if (words.Count == 0)
                throw new InvalidDataException($"Kelime listesi boş: {file}");

            return words;
        }
    }

    internal sealed class EconomySimulation
    {
        // Start with a new player while a full week of daily archives is already available.
        public static readonly DateTime Start = DailyWord.Epoch.AddDays(DailyProgress.ArchiveDays);

        // Simulated player skill per guess. LevelRules supplies the round length and difficulty.
        private const double FirstGuessChance = 0.08;
        private const double ImprovementPerGuess = 0.105;
        private const double HardPenalty = 0.06;
        private const double LongWordPenaltyPerLetter = 0.025;
        private const double HintBenefit = 0.12;
        private const double YellowChancePerMiss = 0.65;

        private static readonly HashSet<string> LegacyAchievementIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "first_word", "words_10", "words_100", "words_500", "solve_two", "solve_one",
            "streak_5", "streak_10", "streak_25", "hard_1", "hard_10", "chapter_1", "chapter_4", "chapter_10",
            "daily_1", "daily_streak_7", "daily_streak_30", "no_hint_10", "free_6", "free_7", "themes_3"
        };

        private readonly SimulationInputs inputs;
        private readonly Random random;
        private readonly Random contextRandom;
        private readonly EconomyConfig economy = EconomyConfig.Default;
        private readonly SaveData save = new SaveData().Repair();
        private readonly SimulationResult result;
        private readonly Scenario scenario;
        private Action deferredJourneyBonus;
        private int adsLeft;
        private long earnedToday, spentToday;

        private Profile Profile => result.Profile;
        private JourneyState Journey => save.Journey(SimulationInputs.Language);
        private DailyState Daily => save.DailyFor(SimulationInputs.Language);

        public EconomySimulation(Profile profile, SimulationInputs inputs, int seed, Scenario scenario)
        {
            this.inputs = inputs;
            this.scenario = scenario;
            random = new Random(seed);
            contextRandom = new Random(seed ^ 0x23D47);
            result = new SimulationResult(profile);
        }

        public SimulationResult Run(int days)
        {
            CoinFlow.Moved += RecordMovement;
            try
            {
                for (int index = 0; index < days; index++)
                    PlayDay(Start.AddDays(index), index + 1);
            }
            finally
            {
                CoinFlow.Moved -= RecordMovement;
            }

            result.ShieldsLeft = Daily.Shields;
            return result;
        }

        private void PlayDay(DateTime date, int number)
        {
            int openingBalance = save.Coins;
            var existingThemes = new HashSet<string>(save.Themes.Owned, StringComparer.Ordinal);
            earnedToday = spentToday = 0;
            adsLeft = Profile.RewardedAds;
            deferredJourneyBonus = null;

            var login = LoginCalendar.Claim(save.Login, date);
            if (login.CanClaim && login.Day == 7)
                JourneyProgress.ApplyChest(save, Chests.ForLoginDay7());
            else if (login.CanClaim)
                CoinFlow.Earn(save, economy.LoginRewards[login.Day - 1], "login");

            int today = DailyWord.DayNumber(date);
            DailyProgress.ApplyShields(Daily, today);
            while (Daily.Shields < Profile.ShieldStock && DailyProgress.BuyShield(save, Daily, economy))
            {
                // Replenish only up to the stock chosen for the profile.
            }
            if ((number - 1) % Profile.DailyInterval == 0)
                PlayToday(date, today);

            PlayArchive(date, today);
            for (int round = 0; round < Profile.LevelAttempts; round++)
                PlayJourney(date);

            ClaimWeeklyRewards(date);

            foreach (var achievement in Achievements.All)
            {
                bool isNew = !LegacyAchievementIds.Contains(achievement.Id);
                if (isNew && !scenario.NewAchievements)
                    continue;

                int coins = Achievements.Claim(save, achievement);
                if (isNew)
                    result.NewAchievementCoins += coins;
            }
            foreach (var theme in inputs.CoinThemes)
            {
                if (inputs.Themes.IsOwned(save, theme.Id))
                    continue;
                if (!BuyTheme(theme))
                    break;
                result.ThemeDays.Add(theme.Id, number);
            }

            if (openingBalance + earnedToday - spentToday != save.Coins)
                throw new InvalidOperationException($"Altın hareketi toplamı {number}. günün bakiyesiyle eşleşmiyor.");

            result.Days.Add(new DayResult(number, earnedToday, spentToday, save.Coins, Journey.Level,
                save.Themes.Owned.Where(id => !existingThemes.Contains(id)).ToArray()));
        }

        private void PlayJourney(DateTime date)
        {
            var spec = LevelRules.Get(Journey.Level);
            string word = inputs.JourneyPickers[spec.WordLength].Pick(Journey.Used(spec.WordLength), random);
            bool hintUsed = random.NextDouble() < Profile.HintChance && UseHint();
            var round = PlayRound(spec.WordLength, spec.MaxGuesses, spec.IsHard, hintUsed);
            RecordQuest(date, QuestRoundKind.Journey, round, spec.WordLength, spec.IsHard, hintUsed);
            result.LevelAttempts++;
            if (spec.IsHard)
                result.HardAttempts++;

            if (!round.Won)
            {
                JourneyProgress.ApplyLoss(save, SimulationInputs.Language, spec, word);
                RecordAchievement(date, AchievementMode.Journey, round, word, spec.MaxGuesses, spec.IsHard, hintUsed);
                return;
            }

            var outcome = JourneyProgress.ApplyWin(save, SimulationInputs.Language, spec, word, round.Guesses, economy);
            AdPolicy.OnLevelCompleted(save.Ads);
            RecordAchievement(date, AchievementMode.Journey, round, word, spec.MaxGuesses, spec.IsHard, hintUsed);
            result.LevelWins++;
            result.WinGuesses += round.Guesses;

            if (outcome.Chest != null)
                OfferJourneyBonus(date, () => JourneyProgress.ApplyChest(save, Chests.Bonus(outcome.Chest), "chest_double"));
            else
            {
                var rewards = new RoundRewardState();
                if (RewardedRules.CanDoubleCoins(outcome.Coins, false, rewards))
                    OfferJourneyBonus(date, () => RewardedRules.ClaimDoubleCoins(save, outcome.Coins, rewards));
            }
        }

        private void PlayToday(DateTime date, int today)
        {
            string word = DailyWord.WordFor(today, inputs.DailyCalendar);
            DailyProgress.BeginAttempt(Daily, today, word);
            var round = PlayRound(word.Length, LevelRules.NormalGuesses, hard: false, hintUsed: false);
            DailyProgress.ApplyResult(Daily, today, round.Won, round.Guesses, GuessRows(word, round));
            RecordQuest(date, QuestRoundKind.Daily, round, word.Length);
            RecordAchievement(date, AchievementMode.Daily, round, word, LevelRules.NormalGuesses);
            result.DailyAttempts++;
            if (round.Won)
            {
                CoinFlow.Earn(save, economy.DailyWordWin, "daily_win");
                result.DailyWins++;
            }
        }

        private void PlayArchive(DateTime date, int today)
        {
            if (Profile.ArchivesPerDay == 0)
                return;

            var days = Enumerable.Range(today - DailyProgress.ArchiveDays, DailyProgress.ArchiveDays)
                .Where(day => DailyProgress.IsArchiveDay(day, today))
                .OrderBy(day => DailyProgress.FindArchiveRound(Daily, day)?.Won.HasValue == true);
            int visits = 0;
            foreach (int day in days)
            {
                if (visits >= Profile.ArchivesPerDay)
                    break;
                switch (DailyProgress.AccessFor(Daily, day, today))
                {
                    case DailyProgress.ArchiveAccess.Free:
                        DailyProgress.UseFreeArchive(Daily, today);
                        break;
                    case DailyProgress.ArchiveAccess.Paid:
                        if (!WatchAd(date) && !CoinFlow.Spend(save, economy.ArchiveDayCost, "archive_day"))
                            continue;
                        break;
                }

                var archive = DailyProgress.OpenArchiveRound(Daily, day, today, DailyWord.WordFor(day, inputs.DailyCalendar));
                visits++;
                result.ArchiveVisits++;
                if (archive.Won.HasValue)
                    continue;

                var round = PlayRound(archive.Word.Length, LevelRules.NormalGuesses, hard: false, hintUsed: false);
                archive.Guesses.AddRange(GuessRows(archive.Word, round));
                archive.Won = round.Won;
                RecordQuest(date, QuestRoundKind.DailyArchive, round, archive.Word.Length);
                RecordAchievement(date, AchievementMode.DailyArchive, round, archive.Word, LevelRules.NormalGuesses);
                result.ArchiveRounds++;
            }
        }

        private void RecordAchievement(DateTime date, AchievementMode mode, (bool Won, int Guesses) round,
            string word, int maxGuesses, bool hard = false, bool hintUsed = false)
        {
            if (round.Won)
                Vocabulary.Add(save, SimulationInputs.Language, word);

            // The skill model generates guess counts, so model color and local time independently.
            int misses = round.Guesses - (round.Won ? 1 : 0);
            bool sawYellow = contextRandom.NextDouble() < 1 - Math.Pow(1 - YellowChancePerMiss, misses);
            Achievements.RecordRound(save, new AchievementRound
            {
                Won = round.Won,
                Mode = mode,
                Language = SimulationInputs.Language,
                WordLength = word.Length,
                GuessesUsed = round.Guesses,
                MaxGuesses = maxGuesses,
                IsHard = hard,
                UsedHint = hintUsed,
                SawYellow = sawYellow,
                LocalTime = date.AddHours(contextRandom.Next(24))
            });
        }

        private void RecordQuest(DateTime date, QuestRoundKind kind, (bool Won, int Guesses) round,
            int length, bool hard = false, bool hintUsed = false)
        {
            var context = new QuestContext
            {
                Hard = hard, UsedHint = hintUsed, Guesses = round.Guesses, WordLength = length
            };
            WeeklyQuests.RecordRound(save.Quests, date, kind, round.Won, context, QuestRewards.HighestLevel(save));
        }

        private void ClaimWeeklyRewards(DateTime date)
        {
            int weekNumber = WeeklyQuests.WeekNumber(date);
            if (result.Weeks.Count == 0 || result.Weeks[^1].Number != weekNumber)
                result.Weeks.Add(new WeekResult(weekNumber, date, 0, 0, false, false));

            int highestLevel = QuestRewards.HighestLevel(save);
            WeeklyQuests.EnsureWeek(save.Quests, date, highestLevel);
            foreach (var entry in save.Quests.Entries)
            {
                if (scenario.QuestRewardPercent == 100)
                    QuestRewards.ClaimQuest(save, date, entry.Id);
                else
                {
                    int reward = WeeklyQuests.Claim(save.Quests, date, entry.Id, highestLevel);
                    if (reward > 0)
                        CoinFlow.Earn(save, reward * scenario.QuestRewardPercent / 100, "quest");
                }
            }

            var chest = QuestRewards.ClaimChest(save, date);
            bool doubled = chest != null && WatchAd(date);
            if (doubled)
                JourneyProgress.ApplyChest(save, Chests.Bonus(chest), "quest_chest");
            if (deferredJourneyBonus != null && WatchAd(date))
                deferredJourneyBonus();

            var week = result.Weeks[^1];
            result.Weeks[^1] = week with
            {
                Days = week.Days + 1,
                Quests = save.Quests.Entries.Count(entry => entry.Claimed),
                Chest = save.Quests.ChestClaimed,
                Doubled = week.Doubled || doubled
            };
        }

        private void OfferJourneyBonus(DateTime date, Action apply)
        {
            // Let the weekly chest use the final ad before falling back to a Journey bonus.
            if (adsLeft == 1 && !save.Quests.ChestClaimed)
            {
                deferredJourneyBonus ??= apply;
            }
            else if (WatchAd(date))
                apply();
        }

        private bool BuyTheme(ThemeDefinition theme)
        {
            if (scenario.ThemePricePercent == 100)
                return inputs.Themes.BuyWithCoins(save, theme.Id);
            if (!CoinFlow.Spend(save, scenario.ThemePrice(theme), "theme"))
                return false;
            save.Themes.Owned.Add(theme.Id);
            return true;
        }

        private bool UseHint()
        {
            bool reveal = random.Next(2) == 0;
            int price = reveal ? economy.HintRevealCost : economy.HintEliminateCost;
            if (save.HintTokens > 0)
                save.HintTokens--;
            else if (!CoinFlow.Spend(save, price, reveal ? "hint_reveal" : "hint_eliminate"))
                return false;

            result.HintsUsed++;
            return true;
        }

        private (bool Won, int Guesses) PlayRound(int length, int maxGuesses, bool hard, bool hintUsed)
        {
            for (int guess = 1; guess <= maxGuesses; guess++)
            {
                double chance = FirstGuessChance + ImprovementPerGuess * (guess - 1)
                    - LongWordPenaltyPerLetter * (length - 4)
                    - (hard ? HardPenalty : 0) + (hintUsed ? HintBenefit : 0);
                if (random.NextDouble() < Math.Clamp(chance, 0, 1))
                    return (true, guess);
            }
            return (false, maxGuesses);
        }

        private static string[] GuessRows(string word, (bool Won, int Guesses) round)
        {
            var guesses = Enumerable.Repeat(string.Empty, round.Guesses).ToArray();
            if (round.Won)
                guesses[guesses.Length - 1] = word;
            return guesses;
        }

        private bool WatchAd(DateTime date)
        {
            if (adsLeft <= 0)
                return false;

            adsLeft--;
            result.AdsWatched++;
            AdPolicy.OnRewardedWatched(save.Ads, new DateTimeOffset(date, TimeSpan.Zero).ToUnixTimeSeconds());
            return true;
        }

        private void RecordMovement(int amount, string tag)
        {
            string direction = amount > 0 ? "Gelir" : "Gider";
            long absolute = Math.Abs((long)amount);
            var key = (direction, tag);
            result.Movements[key] = result.Movements.TryGetValue(key, out long total) ? total + absolute : absolute;
            if (amount > 0)
                earnedToday += absolute;
            else
                spentToday += absolute;
        }
    }
}
