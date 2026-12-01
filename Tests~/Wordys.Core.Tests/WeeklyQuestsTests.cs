using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class WeeklyQuestsTests
    {
        private static readonly DateTime Monday = new DateTime(2026, 12, 28);
        private static readonly QuestContext QualifiedWin = new QuestContext
        {
            Hard = true, Guesses = 3, WordLength = 6
        };

        [Test]
        public void WeekStartsAtLocalMondayMidnight()
        {
            int sunday = WeeklyQuests.WeekNumber(Monday.AddMinutes(-1));
            int monday = WeeklyQuests.WeekNumber(Monday);
            Assert.That(monday, Is.EqualTo(sunday + 1));
            Assert.That(WeeklyQuests.WeekNumber(Monday.AddDays(6).AddHours(23)), Is.EqualTo(monday));
        }

        [Test]
        public void NewYearDoesNotSplitTheWeek()
        {
            int week = WeeklyQuests.WeekNumber(Monday);
            Assert.That(WeeklyQuests.WeekNumber(new DateTime(2026, 12, 31, 23, 59, 0)), Is.EqualTo(week));
            Assert.That(WeeklyQuests.WeekNumber(new DateTime(2027, 1, 1)), Is.EqualTo(week));
            Assert.That(WeeklyQuests.WeekNumber(new DateTime(2027, 1, 4)), Is.EqualTo(week + 1));
        }

        [Test]
        public void SameWeekSelectsTheSameThreeDistinctQuests()
        {
            var start = new WeeklyQuestState();
            var reopened = new WeeklyQuestState();
            WeeklyQuests.EnsureWeek(start, Monday);
            WeeklyQuests.EnsureWeek(reopened, Monday.AddDays(6));
            var ids = start.Entries.Select(entry => entry.Id).ToArray();

            Assert.That(ids, Has.Length.EqualTo(3));
            Assert.That(ids, Is.Unique);
            Assert.That(ids, Is.SubsetOf(WeeklyQuests.Pool.Select(quest => quest.Id)));
            Assert.That(reopened.Entries.Select(entry => entry.Id), Is.EqualTo(ids));
        }

        [Test]
        public void ConsecutiveWeeksNeverSelectTheSameTrio()
        {
            var state = new WeeklyQuestState();
            var seen = new HashSet<string>();
            string previous = null;
            for (int offset = 0; offset <= 56; offset++)
            {
                WeeklyQuests.EnsureWeek(state, Monday.AddDays(offset * 7));
                string trio = string.Join(",", state.Entries.Select(entry => entry.Id).OrderBy(id => id));
                Assert.That(trio, Is.Not.EqualTo(previous), $"week offset {offset}");
                seen.Add(trio);
                previous = trio;
            }

            Assert.That(seen, Has.Count.EqualTo(56));
        }

        [TestCase("win_levels", QuestEvent.LevelWon, QuestEvent.FreePlayWon, 15, 150)]
        [TestCase("win_hard", QuestEvent.LevelWon, QuestEvent.FreePlayWon, 3, 200)]
        [TestCase("daily_solve", QuestEvent.DailySolved, QuestEvent.LevelWon, 5, 200)]
        [TestCase("no_hint", QuestEvent.LevelWon, QuestEvent.DailySolved, 8, 200)]
        [TestCase("fast_win", QuestEvent.FreePlayWon, QuestEvent.DayPlayed, 3, 150)]
        [TestCase("free_play", QuestEvent.FreePlayWon, QuestEvent.LevelWon, 5, 150)]
        [TestCase("long_word", QuestEvent.LevelWon, QuestEvent.DayPlayed, 5, 200)]
        public void MatchingEventsAdvanceUpToTargetAndRewardIsPaidOnce(
            string id, QuestEvent matching, QuestEvent unrelated, int target, int reward)
        {
            var (day, state) = BoardWithQuest(id);
            var entry = state.Entries.Single(item => item.Id == id);
            Assert.That(WeeklyQuests.GetDefinition(id).TextKey, Is.EqualTo("quest_" + id));

            WeeklyQuests.Record(state, day, unrelated, QualifiedWin);
            Assert.That(entry.Progress, Is.Zero);
            for (int i = 0; i < target - 1; i++)
                WeeklyQuests.Record(state, day, matching, QualifiedWin);

            Assert.That(entry.Progress, Is.EqualTo(target - 1));
            Assert.That(WeeklyQuests.CanClaim(state, day, id), Is.False);
            Assert.That(WeeklyQuests.Claim(state, day, id), Is.Zero);
            WeeklyQuests.Record(state, day, matching, QualifiedWin);
            WeeklyQuests.Record(state, day, matching, QualifiedWin);

            Assert.That(entry.Progress, Is.EqualTo(target));
            Assert.That(WeeklyQuests.CanClaim(state, day, id), Is.True);
            Assert.That(WeeklyQuests.Claim(state, day, id), Is.EqualTo(reward));
            Assert.That(entry.Claimed, Is.True);
            Assert.That(WeeklyQuests.CanClaim(state, day, id), Is.False);
            Assert.That(WeeklyQuests.Claim(state, day, id), Is.Zero);
        }

        [TestCase("win_hard", QuestEvent.LevelWon, false, false, 3, 6)]
        [TestCase("no_hint", QuestEvent.LevelWon, true, true, 3, 6)]
        [TestCase("fast_win", QuestEvent.LevelWon, true, false, 4, 6)]
        [TestCase("fast_win", QuestEvent.DailySolved, true, false, 0, 6)]
        [TestCase("long_word", QuestEvent.FreePlayWon, true, false, 3, 5)]
        public void WinContextMustMeetTheQuestCondition(
            string id, QuestEvent e, bool hard, bool usedHint, int guesses, int length)
        {
            var (day, state) = BoardWithQuest(id);
            WeeklyQuests.Record(state, day, e, new QuestContext
            {
                Hard = hard, UsedHint = usedHint, Guesses = guesses, WordLength = length
            });

            Assert.That(state.Entries.Single(entry => entry.Id == id).Progress, Is.Zero);
        }

        [TestCase(QuestEvent.LevelWon)]
        [TestCase(QuestEvent.DailySolved)]
        [TestCase(QuestEvent.FreePlayWon)]
        public void FastWinsAndLongWordsCountAcrossModes(QuestEvent e)
        {
            var (fastDay, fast) = BoardWithQuest("fast_win");
            WeeklyQuests.Record(fast, fastDay, e, new QuestContext { Guesses = 2 });
            Assert.That(fast.Entries.Single(entry => entry.Id == "fast_win").Progress, Is.EqualTo(1));

            var (longDay, longWord) = BoardWithQuest("long_word");
            WeeklyQuests.Record(longWord, longDay, e, new QuestContext { WordLength = 7 });
            Assert.That(longWord.Entries.Single(entry => entry.Id == "long_word").Progress, Is.EqualTo(1));
        }

        [Test]
        public void DayPlayedCountsEachLocalDateOnceEvenAfterReload()
        {
            const string id = "streak_days";
            var (day, state) = BoardWithQuest(id);
            WeeklyQuests.Record(state, day.AddHours(1), QuestEvent.DayPlayed, default);
            WeeklyQuests.Record(state, day.AddHours(23), QuestEvent.DayPlayed, default);
            Assert.That(state.Entries.Single(entry => entry.Id == id).Progress, Is.EqualTo(1));

            var saved = SaveSerializer.Serialize(new SaveData { Quests = state });
            state = SaveSerializer.Deserialize(saved).Quests;
            WeeklyQuests.Record(state, day.AddDays(2), QuestEvent.DayPlayed, default);
            WeeklyQuests.Record(state, day, QuestEvent.DayPlayed, default);
            Assert.That(state.Entries.Single(entry => entry.Id == id).Progress, Is.EqualTo(2));

            WeeklyQuests.Record(state, day.AddDays(4), QuestEvent.DayPlayed, default);
            Assert.That(WeeklyQuests.CanClaim(state, day.AddDays(4), id), Is.False);
            WeeklyQuests.Record(state, day.AddDays(5), QuestEvent.DayPlayed, default);
            WeeklyQuests.Record(state, day.AddDays(6), QuestEvent.DayPlayed, default);
            Assert.That(state.Entries.Single(entry => entry.Id == id).Progress, Is.EqualTo(4));
            Assert.That(WeeklyQuests.Claim(state, day.AddDays(6), id), Is.EqualTo(150));
        }

        [Test]
        public void ChestRequiresThreeClaimsAndCannotBeClaimedAgainAfterReload()
        {
            var state = new WeeklyQuestState();
            DateTime sunday = CompleteWeek(state, Monday);

            Assert.That(WeeklyQuests.WeekChestReady(state, sunday), Is.False);
            Assert.That(WeeklyQuests.ClaimWeekChest(state, sunday), Is.Null);
            for (int index = 0; index < state.Entries.Count; index++)
            {
                Assert.That(WeeklyQuests.Claim(state, sunday, state.Entries[index].Id), Is.Positive);
                Assert.That(WeeklyQuests.WeekChestReady(state, sunday),
                    Is.EqualTo(index == state.Entries.Count - 1));
            }

            var chest = WeeklyQuests.ClaimWeekChest(state, sunday);
            Assert.That(chest, Is.Not.Null);
            Assert.That(chest.Coins, Is.EqualTo(300));
            Assert.That(chest.HintTokens, Is.EqualTo(1));
            Assert.That(chest.ThemeId, Is.Null);

            var saved = SaveSerializer.Serialize(new SaveData { Quests = state });
            var restored = SaveSerializer.Deserialize(saved).Quests;
            Assert.That(restored.Entries.Select(entry => entry.Id),
                Is.EqualTo(state.Entries.Select(entry => entry.Id)));
            Assert.That(restored.Entries.Select(entry => entry.Progress),
                Is.EqualTo(state.Entries.Select(entry => entry.Progress)));
            Assert.That(restored.Entries.All(entry => entry.Claimed), Is.True);
            Assert.That(WeeklyQuests.WeekChestReady(restored, sunday), Is.False);
            Assert.That(WeeklyQuests.ClaimWeekChest(restored, sunday), Is.Null);
            Assert.That(WeeklyQuests.Claim(restored, sunday, restored.Entries[0].Id), Is.Zero);

            WeeklyQuests.EnsureWeek(restored, Monday.AddDays(7));
            Assert.That(restored.ChestClaimed, Is.False);
        }

        [Test]
        public void RolloverDiscardsUnclaimedRewardsAndResetsProgress()
        {
            var state = new WeeklyQuestState();
            DateTime sunday = CompleteWeek(state, Monday);
            Assert.That(WeeklyQuests.Claim(state, sunday, state.Entries[0].Id), Is.Positive);
            string unclaimed = state.Entries[1].Id;
            Assert.That(WeeklyQuests.CanClaim(state, sunday, unclaimed), Is.True);

            DateTime nextMonday = Monday.AddDays(7);
            Assert.That(WeeklyQuests.Claim(state, nextMonday, unclaimed), Is.Zero);
            Assert.That(WeeklyQuests.ClaimWeekChest(state, nextMonday), Is.Null);
            Assert.That(state.Week, Is.EqualTo(WeeklyQuests.WeekNumber(nextMonday)));
            Assert.That(state.Entries.All(entry => entry.Progress == 0 && !entry.Claimed), Is.True);
            Assert.That(state.PlayedDays, Is.Zero);
            Assert.That(state.ChestClaimed, Is.False);
        }

        [Test]
        public void UnclaimedChestExpiresAtTheNextLocalMonday()
        {
            var state = new WeeklyQuestState();
            DateTime sunday = CompleteWeek(state, Monday);
            foreach (var entry in state.Entries)
                WeeklyQuests.Claim(state, sunday, entry.Id);

            DateTime nextMonday = Monday.AddDays(7);
            Assert.That(WeeklyQuests.WeekChestReady(state, nextMonday.AddMinutes(-1)), Is.True);
            Assert.That(WeeklyQuests.ClaimWeekChest(state, nextMonday), Is.Null);
        }

        [Test]
        public void MovingTheClockBackAcrossWeeksCannotReopenRewards()
        {
            var (day, state) = BoardWithQuest("streak_days");
            WeeklyQuests.Record(state, day, QuestEvent.DayPlayed, default);
            var originalEntries = state.Entries;

            DateTime previousWeek = day.AddDays(-1);
            WeeklyQuests.Record(state, previousWeek, QuestEvent.DayPlayed, default);
            Assert.That(WeeklyQuests.Claim(state, previousWeek, "streak_days"), Is.Zero);
            Assert.That(WeeklyQuests.ClaimWeekChest(state, previousWeek), Is.Null);
            Assert.That(state.Entries, Is.SameAs(originalEntries));
            Assert.That(state.Week, Is.EqualTo(WeeklyQuests.WeekNumber(day)));
            Assert.That(state.Entries.Single(entry => entry.Id == "streak_days").Progress, Is.EqualTo(1));
        }

        [TestCase("{\"Version\":1,\"Coins\":42}")]
        [TestCase("{\"Version\":2,\"Coins\":42,\"Quests\":null}")]
        [TestCase("{\"Version\":2,\"Coins\":42,\"Quests\":{\"Week\":9999999,\"Entries\":null}}")]
        public void LegacyOrDamagedSaveCanStartAWeek(string json)
        {
            var save = SaveSerializer.Deserialize(json);
            Assert.That(save, Is.Not.Null);
            Assert.That(save.Coins, Is.EqualTo(42));
            Assert.That(save.Version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(save.Quests, Is.Not.Null);

            WeeklyQuests.EnsureWeek(save.Quests, Monday);

            Assert.That(save.Quests.Week, Is.EqualTo(WeeklyQuests.WeekNumber(Monday)));
            Assert.That(save.Quests.Entries, Has.Count.EqualTo(3));
            Assert.That(save.Quests.Entries.All(entry => entry.Progress == 0 && !entry.Claimed), Is.True);
        }

        [Test]
        public void RestrictedPoolSelectsDeterministicDistinctTriosAcrossWeeks()
        {
            var state = new WeeklyQuestState();
            string[] previous = null;
            for (int offset = 0; offset < 200; offset++)
            {
                DateTime day = Monday.AddDays(offset * 7);
                var fresh = new WeeklyQuestState();
                WeeklyQuests.EnsureWeek(state, day, LevelRules.SixLetterUnlock - 1);
                WeeklyQuests.EnsureWeek(fresh, day.AddDays(6), LevelRules.SixLetterUnlock - 1);
                var ids = state.Entries.Select(entry => entry.Id).ToArray();
                Assert.That(ids, Has.Length.EqualTo(3));
                Assert.That(ids, Is.Unique);
                Assert.That(ids, Does.Not.Contain("long_word"));
                Assert.That(ids, Is.Not.EqualTo(previous));
                Assert.That(fresh.Entries.Select(entry => entry.Id), Is.EqualTo(ids));
                previous = ids;
            }
        }

        [Test]
        public void UnlockingLengthOnlyAffectsNewWeeks()
        {
            var (day, _) = BoardWithQuest("long_word");
            var state = new WeeklyQuestState();
            var unlocked = new WeeklyQuestState();
            WeeklyQuests.EnsureWeek(unlocked, day, LevelRules.SixLetterUnlock);
            Assert.That(unlocked.Entries.Select(entry => entry.Id), Does.Contain("long_word"));

            WeeklyQuests.EnsureWeek(state, day.AddDays(-7), LevelRules.SixLetterUnlock - 1);
            var previous = state.Entries;
            WeeklyQuests.EnsureWeek(state, day.AddDays(-1), LevelRules.SixLetterUnlock);
            Assert.That(state.Entries, Is.SameAs(previous));
            WeeklyQuests.EnsureWeek(state, day, LevelRules.SixLetterUnlock);
            Assert.That(state.Entries.Select(entry => entry.Id), Is.EqualTo(unlocked.Entries.Select(entry => entry.Id)));
        }

        [TestCase(QuestRoundKind.Journey, true, "win_levels")]
        [TestCase(QuestRoundKind.Daily, true, "daily_solve")]
        [TestCase(QuestRoundKind.FreePlay, true, "free_play")]
        [TestCase(QuestRoundKind.Journey, false, null)]
        [TestCase(QuestRoundKind.Daily, false, null)]
        [TestCase(QuestRoundKind.FreePlay, false, null)]
        [TestCase(QuestRoundKind.DailyArchive, true, null)]
        [TestCase(QuestRoundKind.DailyArchive, false, null)]
        public void RoundUpdatesOnlyTheMatchingWinAndPlayDay(QuestRoundKind kind, bool won, string winId)
        {
            bool countsDay = kind != QuestRoundKind.DailyArchive;
            foreach (string id in new[] { "win_levels", "daily_solve", "free_play", "streak_days" })
            {
                var (day, state) = BoardWithQuest(id);
                WeeklyQuests.RecordRound(state, day, kind, won, QualifiedWin, LevelRules.SixLetterUnlock);
                var entry = state.Entries.Single(item => item.Id == id);
                bool advanced = id == winId || (id == "streak_days" && countsDay);
                Assert.That(entry.Progress, Is.EqualTo(advanced ? 1 : 0), id);
                Assert.That(state.PlayedDays, Is.EqualTo(countsDay ? 1 : 0));
            }
        }

        [Test]
        public void RoundAndClaimUseTheSuppliedLevelWhenStartingAWeek()
        {
            var (day, _) = BoardWithQuest("long_word");
            var played = new WeeklyQuestState();
            WeeklyQuests.RecordRound(played, day, QuestRoundKind.DailyArchive, true, QualifiedWin, LevelRules.SixLetterUnlock - 1);
            Assert.That(played.Entries, Is.Empty);
            Assert.That(WeeklyQuests.ClaimableCount(played, day), Is.Zero);
            Assert.That(played.Entries, Is.Empty);
            WeeklyQuests.RecordRound(played, day, QuestRoundKind.Journey, true, QualifiedWin, LevelRules.SixLetterUnlock - 1);
            Assert.That(played.Entries.Select(entry => entry.Id), Does.Not.Contain("long_word"));

            var viewed = new WeeklyQuestState();
            Assert.That(WeeklyQuests.CanClaim(viewed, day, "long_word", LevelRules.SixLetterUnlock - 1), Is.False);
            Assert.That(viewed.Entries.Select(entry => entry.Id), Does.Not.Contain("long_word"));
        }

        [Test]
        public void BadgeCountsCompletedQuestsAndThenTheReadyChest()
        {
            var state = new WeeklyQuestState();
            DateTime sunday = CompleteWeek(state, Monday);
            Assert.That(WeeklyQuests.ClaimableCount(state, sunday), Is.EqualTo(3));
            WeeklyQuests.Claim(state, sunday, state.Entries[0].Id);
            Assert.That(WeeklyQuests.ClaimableCount(state, sunday), Is.EqualTo(2));
            foreach (var entry in state.Entries.Skip(1))
                WeeklyQuests.Claim(state, sunday, entry.Id);

            Assert.That(WeeklyQuests.ClaimableCount(state, sunday), Is.EqualTo(1));
            Assert.That(WeeklyQuests.ClaimableCount(state, sunday.AddDays(1)), Is.Zero);
            WeeklyQuests.ClaimWeekChest(state, sunday);
            Assert.That(WeeklyQuests.ClaimableCount(state, sunday), Is.Zero);
        }

        [Test]
        public void TimeLeftUsesTheNextMondayAtMidnight()
        {
            Assert.That(WeeklyQuests.TimeLeft(Monday.AddMinutes(-1)), Is.EqualTo(TimeSpan.FromMinutes(1)));
            Assert.That(WeeklyQuests.TimeLeft(Monday), Is.EqualTo(TimeSpan.FromDays(7)));
        }

        private static (DateTime Day, WeeklyQuestState State) BoardWithQuest(string id)
        {
            var state = new WeeklyQuestState();
            for (int offset = 0; offset < 56; offset++)
            {
                DateTime day = Monday.AddDays(offset * 7);
                WeeklyQuests.EnsureWeek(state, day);
                if (state.Entries.Any(entry => entry.Id == id))
                    return (day, state);
            }

            throw new AssertionException($"Quest {id} did not appear in 56 weeks.");
        }

        private static DateTime CompleteWeek(WeeklyQuestState state, DateTime monday)
        {
            for (int offset = 0; offset < 7; offset++)
            {
                DateTime day = monday.AddDays(offset);
                WeeklyQuests.Record(state, day, QuestEvent.DayPlayed, default);
                WeeklyQuests.Record(state, day, QuestEvent.DailySolved, QualifiedWin);
                WeeklyQuests.Record(state, day, QuestEvent.ChainLinks, new QuestContext { ChainLinks = 4 });
                for (int round = 0; round < 3; round++)
                {
                    WeeklyQuests.Record(state, day, QuestEvent.LevelWon, QualifiedWin);
                    WeeklyQuests.Record(state, day, QuestEvent.FreePlayWon, QualifiedWin);
                }
            }

            return monday.AddDays(6);
        }
    }
}
