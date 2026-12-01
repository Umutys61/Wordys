using System;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class AchievementsTests
    {
        private static SaveData Fresh() => new SaveData().Repair();

        [Test]
        public void IdsAreUnique_AndEveryAchievementPays()
        {
            Assert.That(Achievements.All.Select(a => a.Id).Distinct().Count(), Is.EqualTo(Achievements.All.Length));
            Assert.That(Achievements.All.All(a => a.Reward > 0 && a.Target > 0), Is.True);
            Assert.That(Achievements.All.Length, Is.EqualTo(50));
        }

        [Test]
        public void FirstWin_UnlocksFirstWord_ClaimPaysOnce()
        {
            var d = Fresh();
            var first = Achievements.Get("first_word");
            Assert.That(Achievements.IsUnlocked(d, first), Is.False);

            Achievements.RecordWin(d, 4, false, false);
            Assert.That(Achievements.CanClaim(d, first), Is.True);

            int coins = d.Coins;
            Assert.That(Achievements.Claim(d, first), Is.EqualTo(first.Reward));
            Assert.That(d.Coins, Is.EqualTo(coins + first.Reward));
            Assert.That(Achievements.Claim(d, first), Is.EqualTo(0));
            Assert.That(d.Coins, Is.EqualTo(coins + first.Reward));
        }

        [Test]
        public void RecordRoundPreservesLegacyWinCounters()
        {
            var d = Fresh();
            Record(d, guesses: 1, hard: true);
            Record(d, guesses: 2, hint: true);
            Record(d, guesses: 5);
            Record(d, won: false, guesses: 1, hard: true);
            Record(d, mode: AchievementMode.DailyArchive, guesses: 1);
            var s = d.Achievements;
            Assert.That(s.WordsFound, Is.EqualTo(3));
            Assert.That(s.SolvedInOne, Is.EqualTo(1));
            Assert.That(s.SolvedInTwo, Is.EqualTo(2));
            Assert.That(s.HardLevelsWon, Is.EqualTo(1));
            Assert.That(s.NoHintWins, Is.EqualTo(2));
        }

        [Test]
        public void ValuesReadFromSave()
        {
            var d = Fresh();
            d.Journey(GameLanguage.Turkish).BestStreak = 6;
            d.Journey(GameLanguage.English).HighestLevel = 101; // 4 chapters done
            d.DailyFor(GameLanguage.Turkish).BestStreak = 7;
            d.FreePlayStats(GameLanguage.English, 7).Wins = 1;
            d.Themes.Owned.AddRange(new[] { "orman", "gece" });

            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("streak_5")), Is.True);
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("streak_10")), Is.False);
            Assert.That(Achievements.Value(d, AchievementMetric.ChaptersCompleted), Is.EqualTo(4));
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("daily_streak_7")), Is.True);
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("free_7")), Is.True);
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("free_6")), Is.False);
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("themes_3")), Is.True);
        }

        [Test]
        public void Progress_IsCappedAtTarget()
        {
            var d = Fresh();
            for (int i = 0; i < 15; i++) Achievements.RecordWin(d, 3, false, false);
            Assert.That(Achievements.Progress(d, Achievements.Get("words_10")), Is.EqualTo(10));
            Assert.That(Achievements.Progress(d, Achievements.Get("words_100")), Is.EqualTo(15));
        }

        [Test]
        public void NewlyUnlocked_ReturnedOnce()
        {
            var d = Fresh();
            Achievements.RecordWin(d, 1, false, false);
            var fresh = Achievements.TakeNewlyUnlocked(d).Select(a => a.Id).ToList();
            Assert.That(fresh, Is.EquivalentTo(new[] { "first_word", "solve_one", "solve_two" }));
            Assert.That(Achievements.TakeNewlyUnlocked(d), Is.Empty);
        }

        [Test]
        public void OldSave_SeedsWordsFoundFromStats_Once()
        {
            var d = new SaveData();
            d.Journey(GameLanguage.Turkish).Wins = 12;
            d.DailyFor(GameLanguage.English).Wins = 3;
            d.FreePlayStats(GameLanguage.Turkish, 5).Wins = 2;
            d.Repair();
            Assert.That(d.Achievements.WordsFound, Is.EqualTo(17));
            d.Repair();
            Assert.That(d.Achievements.WordsFound, Is.EqualTo(17));
        }

        [Test]
        public void SaveRoundTrip_KeepsAchievements()
        {
            var d = Fresh();
            Achievements.RecordWin(d, 2, true, false);
            Achievements.Claim(d, Achievements.Get("first_word"));
            var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
            Assert.That(back.Achievements.WordsFound, Is.EqualTo(1));
            Assert.That(back.Achievements.Claimed, Does.Contain("first_word"));
        }

        [Test]
        public void ClutchAndNoYellowRequireAWin()
        {
            var d = Fresh();
            Record(d, won: false, guesses: 7, max: 7, yellow: false);
            Assert.That(Progress(d, "clutch_10"), Is.Zero);
            Assert.That(Progress(d, "no_yellow"), Is.Zero);

            Record(d, guesses: 6, max: 7);
            Assert.That(Progress(d, "clutch_1"), Is.Zero);
            Assert.That(Progress(d, "no_yellow"), Is.Zero);

            Record(d, guesses: 5, max: 5, hard: true);
            Record(d, guesses: 7, max: 7, yellow: false);
            Assert.That(Progress(d, "clutch_1"), Is.EqualTo(1));
            Assert.That(Progress(d, "clutch_10"), Is.EqualTo(2));
            Assert.That(Progress(d, "no_yellow"), Is.EqualTo(1));
        }

        [Test]
        public void SharpStreakResetsOnLossAndSlowWinAndKeepsItsBest()
        {
            var d = Fresh();
            for (int i = 0; i < 9; i++)
                Record(d, guesses: 3);

            Record(d, won: false);
            Record(d, guesses: 2);
            Assert.That(Progress(d, "sharp_streak_10"), Is.EqualTo(9));

            Record(d, guesses: 4);
            for (int i = 0; i < 9; i++)
                Record(d, mode: AchievementMode.Daily);
            Assert.That(Progress(d, "sharp_streak_10"), Is.EqualTo(9));

            d = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
            Record(d, mode: AchievementMode.FreePlay);
            Record(d, won: false);
            Assert.That(Progress(d, "sharp_streak_10"), Is.EqualTo(10));
        }

        [TestCase(0, 0, true, 1, 0)]
        [TestCase(4, 59, true, 1, 0)]
        [TestCase(5, 0, true, 0, 1)]
        [TestCase(7, 59, true, 0, 1)]
        [TestCase(8, 0, true, 0, 0)]
        [TestCase(4, 59, false, 0, 0)]
        [TestCase(5, 0, false, 0, 0)]
        public void LocalWinTimeDeterminesHiddenAchievements(int hour, int minute, bool won, int night, int early)
        {
            var d = Fresh();
            Record(d, won: won, time: new DateTime(2026, 12, 1, hour, minute, 0));
            Assert.That(Progress(d, "night_owl"), Is.EqualTo(night));
            Assert.That(Progress(d, "early_bird"), Is.EqualTo(early));
        }

        [Test]
        public void LuckyHardRequiresAFirstGuessHardWin()
        {
            var d = Fresh();
            Record(d, hard: true, won: false, guesses: 1);
            Record(d, guesses: 1);
            Record(d, hard: true, guesses: 2);
            Assert.That(Progress(d, "lucky_hard"), Is.Zero);
            Record(d, hard: true, guesses: 1);
            Assert.That(Progress(d, "lucky_hard"), Is.EqualTo(1));
            Assert.That(Achievements.All.Where(a => a.Hidden).Select(a => a.Id),
                Is.EquivalentTo(new[] { "night_owl", "early_bird", "lucky_hard" }));
        }

        [Test]
        public void CollectionUsesSavedWordsAndFreePlayStats()
        {
            var d = Fresh();
            Vocabulary.Add(d, GameLanguage.Turkish, "KALE");
            Vocabulary.Add(d, GameLanguage.Turkish, "KALEM");
            Vocabulary.Add(d, GameLanguage.Turkish, "kalem");
            Assert.That(Progress(d, "bilingual"), Is.Zero);

            Vocabulary.Add(d, GameLanguage.English, "PLANET");
            Assert.That(Progress(d, "bilingual"), Is.EqualTo(1));
            Assert.That(Progress(d, "vocab_100"), Is.EqualTo(3));
            Assert.That(Progress(d, "all_lengths"), Is.EqualTo(3));
            Assert.That(Progress(d, "long_25"), Is.EqualTo(1));

            d.FreePlayStats(GameLanguage.Turkish, 7).Wins = 3;
            d.FreePlayStats(GameLanguage.English, 4).Wins = 2;
            Record(d, mode: AchievementMode.FreePlay, length: 7);
            Record(d, mode: AchievementMode.Journey, length: 6);
            Record(d, won: false, mode: AchievementMode.Journey, length: 6);
            Assert.That(Progress(d, "all_lengths"), Is.EqualTo(4));
            Assert.That(Progress(d, "long_25"), Is.EqualTo(4));
            Assert.That(Progress(d, "free_25"), Is.EqualTo(5));
        }

        [Test]
        public void LoginStreakSurvivesCalendarWrapSaveAndMissedDays()
        {
            var d = Fresh();
            var start = new DateTime(2026, 12, 1);
            for (int day = 0; day < 30; day++)
            {
                var date = start.AddDays(day);
                Assert.That(LoginCalendar.Claim(d.Login, date).CanClaim, Is.True);
                Assert.That(LoginCalendar.Claim(d.Login, date).CanClaim, Is.False);
                if (day == 6)
                {
                    Assert.That(Progress(d, "login_7"), Is.EqualTo(7));
                    d = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
                }
            }

            Assert.That(Progress(d, "login_30"), Is.EqualTo(30));
            Assert.That(LoginCalendar.Claim(d.Login, start.AddDays(28)).CanClaim, Is.False);
            Assert.That(d.Login.CurrentStreak, Is.EqualTo(30));
            LoginCalendar.Claim(d.Login, start.AddDays(31));
            Assert.That(d.Login.CurrentStreak, Is.EqualTo(1));
            Assert.That(Progress(d, "login_30"), Is.EqualTo(30));
        }

        [Test]
        public void ChestsCombineCompletedChaptersAndUniqueWeeklyClaims()
        {
            var d = Fresh();
            d.Journey(GameLanguage.Turkish).HighestLevel = 1 + 4 * LevelRules.LevelsPerChapter;
            d.Journey(GameLanguage.English).HighestLevel = 1 + 2 * LevelRules.LevelsPerChapter;
            var monday = new DateTime(2026, 12, 7);

            JourneyProgress.ApplyChest(d, Chests.ForLoginDay7());
            Assert.That(Progress(d, "chests_10"), Is.EqualTo(6));

            for (int week = 0; week < 4; week++)
            {
                var date = monday.AddDays(week * 7);
                int highest = QuestRewards.HighestLevel(d);
                Assert.That(QuestRewards.ClaimChest(d, date), Is.Null);
                foreach (var entry in d.Quests.Entries)
                {
                    entry.Progress = WeeklyQuests.GetDefinition(entry.Id).Target;
                    QuestRewards.ClaimQuest(d, date, entry.Id);
                }
                var chest = QuestRewards.ClaimChest(d, date);
                Assert.That(chest, Is.Not.Null);
                Assert.That(QuestRewards.ClaimChest(d, date), Is.Null);
                JourneyProgress.ApplyChest(d, Chests.Bonus(chest), "chest_double");
                Assert.That(Progress(d, "weekly_all_4"), Is.EqualTo(week + 1));
                Assert.That(Progress(d, "chests_10"), Is.EqualTo(7 + week));
                d = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
            }

            Assert.That(Progress(d, "weekly_all_1"), Is.EqualTo(1));
        }

        private static int Progress(SaveData d, string id) => Achievements.Progress(d, Achievements.Get(id));

        private static void Record(SaveData d, bool won = true, int guesses = 3, int max = 6,
            bool hard = false, bool hint = false, bool yellow = true, int length = 4,
            AchievementMode mode = AchievementMode.Journey, DateTime time = default) =>
            Achievements.RecordRound(d, new AchievementRound
            {
                Won = won,
                Mode = mode,
                Language = GameLanguage.Turkish,
                WordLength = length,
                GuessesUsed = guesses,
                MaxGuesses = max,
                IsHard = hard,
                UsedHint = hint,
                SawYellow = yellow,
                LocalTime = time
            });

        [Test]
        public void TurkishDescriptionsFillTheTarget() =>
            Assert.That(Achievements.Get("words_100").Description(GameLanguage.Turkish), Is.EqualTo("100 kelime bul"));
    }
}
