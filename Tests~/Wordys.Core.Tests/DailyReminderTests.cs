using System;
using NUnit.Framework;

namespace Wordys.Core.Tests
{
    public class DailyReminderTests
    {
        private static readonly DateTime Morning = new DateTime(2026, 12, 5, 9, 0, 0);
        private static readonly DateTime Night = new DateTime(2026, 12, 5, 22, 0, 0);

        [Test]
        public void NotPlayedYet_RemindsThisEveningFirst()
        {
            var plan = DailyReminder.Plan(Morning, false, 0, GameLanguage.Turkish);
            Assert.That(plan.Count, Is.EqualTo(3));
            Assert.That(plan[0].FireTime, Is.EqualTo(new DateTime(2026, 12, 5, 19, 0, 0)));
            Assert.That(plan[0].Title, Is.EqualTo("Günün Kelimesi hazır"));
            Assert.That(plan[2].Title, Is.EqualTo("Wordys seni özledi"));
        }

        [Test]
        public void PlayedToday_SkipsToday_AndMentionsStreakTomorrow()
        {
            var plan = DailyReminder.Plan(Morning, true, 5, GameLanguage.English);
            Assert.That(plan[0].FireTime, Is.EqualTo(new DateTime(2026, 12, 6, 19, 0, 0)));
            Assert.That(plan[0].Title, Is.EqualTo("🔥 5-day streak"));
            Assert.That(plan[1].Title, Does.Not.Contain("🔥"), "the streak is gone after a missed day");
        }

        [Test]
        public void NotPlayed_StreakWarningTonight()
        {
            var plan = DailyReminder.Plan(Morning, false, 7, GameLanguage.Turkish);
            Assert.That(plan[0].Title, Is.EqualTo("🔥 7 günlük serin var"));
        }

        [Test]
        public void AfterTheReminderHour_StartsTomorrow_AndNeverInThePast()
        {
            var plan = DailyReminder.Plan(Night, false, 0, GameLanguage.Turkish);
            Assert.That(plan.Count, Is.EqualTo(3));
            Assert.That(plan[0].FireTime, Is.EqualTo(new DateTime(2026, 12, 6, 19, 0, 0)));
            foreach (var r in plan)
                Assert.That(r.FireTime, Is.GreaterThan(Night));
        }

        [Test]
        public void AtMostThreeDaysAhead()
        {
            var plan = DailyReminder.Plan(Morning, true, 0, GameLanguage.Turkish);
            Assert.That(plan.Count, Is.EqualTo(3));
            Assert.That(plan[2].FireTime, Is.EqualTo(new DateTime(2026, 12, 8, 19, 0, 0)));
        }
    }
}
