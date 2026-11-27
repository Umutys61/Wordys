using System;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class HubSummaryTests
    {
        [TestCase(1, 1, 0, 25)]
        [TestCase(37, 2, 11, 14)]
        [TestCase(25, 1, 24, 1)]
        [TestCase(26, 2, 0, 25)]
        public void Chapter(int level, int chapter, int done, int toChest)
        {
            var p = HubSummary.Chapter(new JourneyState { Level = level });
            Assert.That(p.Chapter, Is.EqualTo(chapter));
            Assert.That(p.Done, Is.EqualTo(done));
            Assert.That(p.Total, Is.EqualTo(25));
            Assert.That(p.LevelsToChest, Is.EqualTo(toChest));
        }

        private static readonly DateTime Today = new DateTime(2026, 12, 10, 15, 0, 0);
        private static int TodayNumber => DailyWord.DayNumber(Today);

        [Test]
        public void Daily_NotPlayed()
        {
            var s = HubSummary.Daily(new DailyState(), Today);
            Assert.That(s.PlayedToday, Is.False);
            Assert.That(s.Streak, Is.EqualTo(0));
        }

        [Test]
        public void Daily_PlayedToday_Won()
        {
            var d = new DailyState { LastPlayedDay = TodayNumber, LastWon = true, Streak = 3 };
            var s = HubSummary.Daily(d, Today);
            Assert.That(s.PlayedToday, Is.True);
            Assert.That(s.Won, Is.True);
            Assert.That(s.Streak, Is.EqualTo(3));
        }

        [Test]
        public void Daily_StreakShownZero_AfterMissedDay()
        {
            var d = new DailyState { LastPlayedDay = TodayNumber - 2, Streak = 5 };
            Assert.That(HubSummary.Daily(d, Today).Streak, Is.EqualTo(0));
        }

        [Test]
        public void Daily_StreakKept_WhenPlayedYesterday()
        {
            var d = new DailyState { LastPlayedDay = TodayNumber - 1, Streak = 5 };
            Assert.That(HubSummary.Daily(d, Today).Streak, Is.EqualTo(5));
        }

        [Test]
        public void Daily_SecondsUntilNext()
        {
            Assert.That(HubSummary.Daily(new DailyState(), new DateTime(2026, 12, 10, 23, 59, 30)).SecondsUntilNext, Is.EqualTo(30));
            Assert.That(HubSummary.Daily(new DailyState(), new DateTime(2026, 12, 10, 0, 0, 0)).SecondsUntilNext, Is.EqualTo(86400));
        }

        [Test]
        public void Daily_SecondsUntilNext_NeverNegative()
        {
            var lastTick = new DateTime(2026, 12, 10, 23, 59, 59, 999);
            Assert.That(HubSummary.Daily(new DailyState(), lastTick).SecondsUntilNext, Is.GreaterThanOrEqualTo(0));
        }

        [TestCase(0, 0, 0)]
        [TestCase(3, 2, 67)]
        [TestCase(8, 1, 13)]
        public void WinPercent(int played, int wins, int expected) =>
            Assert.That(HubSummary.WinPercent(new ModeStats { Played = played, Wins = wins }), Is.EqualTo(expected));
    }
}
