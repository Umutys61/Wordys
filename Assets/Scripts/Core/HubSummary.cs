using System;

namespace Wordys.Core
{
    public class ChapterProgress
    {
        public int Chapter;
        /// <summary>Levels already finished in this chapter (0..24).</summary>
        public int Done;
        public int Total = LevelRules.LevelsPerChapter;
        public int LevelsToChest;
    }

    public class DailyStatus
    {
        public bool PlayedToday;
        public bool Won;
        /// <summary>Streak as it should be shown today (0 if a day was missed).</summary>
        public int Streak;
        public int SecondsUntilNext;
    }

    /// <summary>Numbers the home and stats screens show (spec §9).</summary>
    public static class HubSummary
    {
        public static ChapterProgress Chapter(JourneyState j)
        {
            int level = Math.Max(1, j.Level);
            int done = (level - 1) % LevelRules.LevelsPerChapter;
            return new ChapterProgress
            {
                Chapter = (level - 1) / LevelRules.LevelsPerChapter + 1,
                Done = done,
                LevelsToChest = LevelRules.LevelsPerChapter - done
            };
        }

        public static DailyStatus Daily(DailyState d, DateTime now)
        {
            int today = DailyWord.DayNumber(now);
            // Alive if played yesterday or today, or if the shields held can cover the days missed since.
            int anchor = DailyProgress.StreakAnchor(d);
            bool streakAlive = d.LastPlayedDay != int.MinValue &&
                               (anchor >= today - 1 || today - 1 - anchor <= d.Shields);
            double secondsLeft = (now.Date.AddDays(1) - now).TotalSeconds;

            return new DailyStatus
            {
                PlayedToday = d.LastPlayedDay == today,
                Won = d.LastPlayedDay == today && d.LastWon,
                Streak = streakAlive ? d.Streak : 0,
                SecondsUntilNext = Math.Max(0, (int)Math.Ceiling(secondsLeft))
            };
        }

        public static int WinPercent(ModeStats s) =>
            s.Played == 0 ? 0 : (int)Math.Round(100.0 * s.Wins / s.Played, MidpointRounding.AwayFromZero);
    }
}
