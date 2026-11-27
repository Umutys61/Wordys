using System;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class LoginCalendarTests
    {
        private static readonly DateTime D = new DateTime(2026, 12, 10);

        [Test]
        public void FirstEverClaim_IsDayOne()
        {
            var s = new LoginState();
            var status = LoginCalendar.GetStatus(s, D);
            Assert.That(status.CanClaim, Is.True);
            Assert.That(status.Day, Is.EqualTo(1));

            LoginCalendar.Claim(s, D);
            Assert.That(s.LastClaimDate, Is.EqualTo("2026-12-10"));
            Assert.That(s.LastClaimedDay, Is.EqualTo(1));
        }

        [Test]
        public void ConsecutiveDays_Advance()
        {
            var s = new LoginState();
            for (int i = 0; i < 8; i++)
            {
                var claimed = LoginCalendar.Claim(s, D.AddDays(i));
                Assert.That(claimed.Day, Is.EqualTo(i % 7 + 1), $"day offset {i}");
            }
        }

        [Test]
        public void MissedDay_ResetsToOne()
        {
            var s = new LoginState { LastClaimDate = "2026-12-08", LastClaimedDay = 4 };
            var status = LoginCalendar.GetStatus(s, D);
            Assert.That(status.CanClaim, Is.True);
            Assert.That(status.Day, Is.EqualTo(1));
        }

        [Test]
        public void SameDayTwice_CannotClaim()
        {
            var s = new LoginState();
            LoginCalendar.Claim(s, D);
            var second = LoginCalendar.Claim(s, D.AddHours(5));
            Assert.That(second.CanClaim, Is.False);
            Assert.That(second.Day, Is.EqualTo(1));
            Assert.That(s.LastClaimedDay, Is.EqualTo(1));
        }

        [Test]
        public void Claim_WhenClockMovedBack_DoesNothing()
        {
            var s = new LoginState { LastClaimDate = "2026-12-10", LastClaimedDay = 3 };
            var result = LoginCalendar.Claim(s, new DateTime(2026, 12, 8));
            Assert.That(result.CanClaim, Is.False);
            Assert.That(s.LastClaimDate, Is.EqualTo("2026-12-10"));
            Assert.That(s.LastClaimedDay, Is.EqualTo(3));
        }
    }

    public class ChestsTests
    {
        [Test]
        public void ForChapter_CoinsInRange()
        {
            for (int chapter = 1; chapter <= 200; chapter++)
                Assert.That(Chests.ForChapter(chapter).Coins, Is.InRange(100, 200));
        }

        [Test]
        public void ForChapter_FourGivesOrman()
        {
            Assert.That(Chests.ForChapter(4).ThemeId, Is.EqualTo("orman"));
            Assert.That(Chests.ForChapter(5).ThemeId, Is.Null);
        }

        [Test]
        public void ForLoginDay7_IsFixed()
        {
            var chest = Chests.ForLoginDay7();
            Assert.That(chest.Coins, Is.EqualTo(150));
            Assert.That(chest.HintTokens, Is.EqualTo(1));
        }
    }
}
