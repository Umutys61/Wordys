using System.Collections.Generic;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class DailyProgressTests
    {
        private static readonly List<string> Guesses = new List<string> { "KALEM" };

        [Test]
        public void Win_OnConsecutiveDays_ContinuesStreak()
        {
            var s = new DailyState();
            DailyProgress.ApplyResult(s, 10, true, 1, Guesses);
            DailyProgress.ApplyResult(s, 11, true, 1, Guesses);
            Assert.That(s.Streak, Is.EqualTo(2));
            Assert.That(s.LastPlayedDay, Is.EqualTo(11));
            Assert.That(s.LastWon, Is.True);
        }

        [Test]
        public void Win_AfterMissedDay_RestartsStreak()
        {
            var s = new DailyState();
            DailyProgress.ApplyResult(s, 1, true, 1, Guesses);
            DailyProgress.ApplyResult(s, 10, true, 1, Guesses);
            Assert.That(s.Streak, Is.EqualTo(1));
            Assert.That(s.BestStreak, Is.EqualTo(1));
        }

        [Test]
        public void Loss_ResetsStreakAndStoresGuesses()
        {
            var s = new DailyState { Streak = 3, LastPlayedDay = 4 };
            DailyProgress.ApplyResult(s, 5, false, 6, new List<string> { "ARMUT", "KAPAK" });
            Assert.That(s.Streak, Is.EqualTo(0));
            Assert.That(s.LastWon, Is.False);
            Assert.That(s.LastGuesses, Is.EqualTo(new[] { "ARMUT", "KAPAK" }));
        }

        [Test]
        public void ApplyResult_ClearsInProgress()
        {
            var s = new DailyState { InProgressDay = 5 };
            s.InProgressGuesses.Add("ARMUT");
            DailyProgress.ApplyResult(s, 5, true, 2, Guesses);
            Assert.That(s.InProgressGuesses, Is.Empty);
        }

        [Test]
        public void NewSave_HasNotPlayedAnyDay()
        {
            var s = new DailyState();
            Assert.That(DailyProgress.HasPlayed(s, 0), Is.False);
            Assert.That(DailyProgress.HasPlayed(s, 1), Is.False);
        }
    }
}
