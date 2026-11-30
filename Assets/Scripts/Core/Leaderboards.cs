using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>Levels climbed in one leaderboard week, for one language.</summary>
    public class WeeklyClimb
    {
        /// <summary>Start of the week the count belongs to (UTC seconds, see Leaderboards.WeekStart).</summary>
        public long WeekStart;
        public int Levels;
    }

    /// <summary>
    /// Two Play Games leaderboards per language: the highest journey level reached, and the levels climbed
    /// this week (so newer players can top a board too). Play Games resets weekly boards at midnight between
    /// Saturday and Sunday, Pacific time; our weekly count resets at the same moment, so the board's weekly view
    /// shows exactly this week's count.
    /// </summary>
    public static class Leaderboards
    {
        public enum Board { HighestLevel, WeeklyLevels }

        /// <summary>A journey level was won: counts one level for this week. Returns this week's count.</summary>
        public static int RecordLevelUp(SaveData d, GameLanguage lang, long nowUnix)
        {
            var climb = Climb(d, lang);
            long week = WeekStart(nowUnix);
            if (climb.WeekStart != week)
            {
                climb.WeekStart = week;
                climb.Levels = 0;
            }
            climb.Levels++;
            return climb.Levels;
        }

        /// <summary>Levels climbed this week (0 when the stored count is from an earlier week).</summary>
        public static int ThisWeek(SaveData d, GameLanguage lang, long nowUnix)
        {
            d.WeeklyClimbs.TryGetValue(LanguageInfo.Code(lang), out var climb);
            return climb != null && climb.WeekStart == WeekStart(nowUnix) ? climb.Levels : 0;
        }

        /// <summary>
        /// The highest level reached (the level the player is now on counts as reached); 0 while no level of this
        /// language was won yet, so a language never played sends nothing.
        /// </summary>
        public static int HighestLevel(SaveData d, GameLanguage lang)
        {
            if (!d.Journeys.TryGetValue(LanguageInfo.Code(lang), out var j) || j == null)
                return 0;
            int level = Math.Max(j.HighestLevel, j.Level);
            return level > 1 ? level : 0;
        }

        /// <summary>Start of the leaderboard week holding this moment: the last Sunday 00:00 Pacific time, as UTC seconds.</summary>
        public static long WeekStart(long unixUtc)
        {
            var utc = DateTimeOffset.FromUnixTimeSeconds(unixUtc).UtcDateTime;
            var local = utc + PacificOffset(utc);
            var sunday = local.Date.AddDays(-(int)local.DayOfWeek);
            // DST switches happen at 02:00, so Sunday 00:00 still has the offset from before the switch;
            // probe it at 00:00 PST (08:00 UTC), which is before either switch moment.
            var sundayUtc = sunday - PacificOffset(sunday.AddHours(8));
            return new DateTimeOffset(DateTime.SpecifyKind(sundayUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
        }

        /// <summary>
        /// US Pacific offset from UTC at a moment: -7 h in daylight time (second Sunday of March 10:00 UTC to
        /// first Sunday of November 09:00 UTC), -8 h otherwise. Computed by hand: time zone lookups are not
        /// reliable on every phone.
        /// </summary>
        public static TimeSpan PacificOffset(DateTime utc)
        {
            int y = utc.Year;
            var dstStart = NthSunday(y, 3, 2).AddHours(10); // 02:00 PST = 10:00 UTC
            var dstEnd = NthSunday(y, 11, 1).AddHours(9);   // 02:00 PDT = 09:00 UTC
            return utc >= dstStart && utc < dstEnd ? TimeSpan.FromHours(-7) : TimeSpan.FromHours(-8);
        }

        private static DateTime NthSunday(int year, int month, int n)
        {
            var first = new DateTime(year, month, 1);
            int toSunday = ((int)DayOfWeek.Sunday - (int)first.DayOfWeek + 7) % 7;
            return first.AddDays(toSunday + 7 * (n - 1));
        }

        private static WeeklyClimb Climb(SaveData d, GameLanguage lang)
        {
            string code = LanguageInfo.Code(lang);
            if (!d.WeeklyClimbs.TryGetValue(code, out var climb) || climb == null)
                d.WeeklyClimbs[code] = climb = new WeeklyClimb();
            return climb;
        }
    }
}
