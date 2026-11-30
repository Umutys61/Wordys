using System;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class LeaderboardsTests
    {
        private static long Utc(int y, int mo, int d, int h, int mi = 0) =>
            new DateTimeOffset(y, mo, d, h, mi, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        [Test]
        public void WeekStart_IsSundayMidnightPacific_Winter()
        {
            // Wed 2 Dec 2026 12:00 UTC (PST, -8): week began Sun 29 Nov 00:00 PST = 08:00 UTC.
            Assert.That(Leaderboards.WeekStart(Utc(2026, 12, 2, 12)), Is.EqualTo(Utc(2026, 11, 29, 8)));
        }

        [Test]
        public void WeekStart_IsSundayMidnightPacific_Summer()
        {
            // Wed 1 Jul 2026 (PDT, -7): week began Sun 28 Jun 00:00 PDT = 07:00 UTC.
            Assert.That(Leaderboards.WeekStart(Utc(2026, 7, 1, 12)), Is.EqualTo(Utc(2026, 6, 28, 7)));
        }

        [Test]
        public void WeekStart_RollsOverExactlyAtPacificMidnight()
        {
            long sunday = Utc(2026, 11, 29, 8);
            Assert.That(Leaderboards.WeekStart(sunday - 1), Is.EqualTo(Utc(2026, 11, 22, 8)));
            Assert.That(Leaderboards.WeekStart(sunday), Is.EqualTo(sunday));
        }

        [Test]
        public void WeekStart_WeekWithDstSwitch()
        {
            // DST 2026 starts Sun 8 Mar. That Sunday 00:00 is still PST (08:00 UTC).
            Assert.That(Leaderboards.WeekStart(Utc(2026, 3, 10, 12)), Is.EqualTo(Utc(2026, 3, 8, 8)));
            // DST 2026 ends Sun 1 Nov. That Sunday 00:00 is still PDT (07:00 UTC).
            Assert.That(Leaderboards.WeekStart(Utc(2026, 11, 3, 12)), Is.EqualTo(Utc(2026, 11, 1, 7)));
        }

        [Test]
        public void RecordLevelUp_CountsWithinWeek_ResetsNextWeek_PerLanguage()
        {
            var d = new SaveData();
            long mon = Utc(2026, 11, 30, 12);
            Assert.That(Leaderboards.RecordLevelUp(d, GameLanguage.Turkish, mon), Is.EqualTo(1));
            Assert.That(Leaderboards.RecordLevelUp(d, GameLanguage.Turkish, mon + 3600), Is.EqualTo(2));
            Assert.That(Leaderboards.ThisWeek(d, GameLanguage.English, mon), Is.EqualTo(0), "languages are separate");

            long nextWeek = mon + 7 * 86400;
            Assert.That(Leaderboards.ThisWeek(d, GameLanguage.Turkish, nextWeek), Is.EqualTo(0));
            Assert.That(Leaderboards.RecordLevelUp(d, GameLanguage.Turkish, nextWeek), Is.EqualTo(1));
        }

        [Test]
        public void HighestLevel_UsesCurrentLevelToo()
        {
            var d = new SaveData();
            var j = d.Journey(GameLanguage.Turkish);
            j.Level = 12;
            j.HighestLevel = 9; // an older save
            Assert.That(Leaderboards.HighestLevel(d, GameLanguage.Turkish), Is.EqualTo(12));
        }

        [Test]
        public void HighestLevel_ZeroForUnplayedLanguage()
        {
            var d = new SaveData();
            Assert.That(Leaderboards.HighestLevel(d, GameLanguage.English), Is.EqualTo(0));
            Assert.That(d.Journeys.ContainsKey("en"), Is.False, "asking must not create a journey");
            d.Journey(GameLanguage.English); // opened but still on level 1
            Assert.That(Leaderboards.HighestLevel(d, GameLanguage.English), Is.EqualTo(0));
        }

        [Test]
        public void OldSaveWithoutClimbs_IsRepaired()
        {
            var d = new SaveData { WeeklyClimbs = null }.Repair();
            Assert.That(d.WeeklyClimbs, Is.Not.Null);
        }
    }
}
