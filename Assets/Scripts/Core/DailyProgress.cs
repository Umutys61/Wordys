using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>Daily word results (spec §6.2): one attempt per day, its own streak.</summary>
    public static class DailyProgress
    {
        public static bool HasPlayed(DailyState s, int day) => s.LastPlayedDay == day;

        public static void ApplyResult(DailyState s, int day, bool won, int guessesUsed, IReadOnlyList<string> guesses)
        {
            // The daily streak only continues from yesterday's daily word.
            if (s.LastPlayedDay != day - 1)
                s.Streak = 0;

            if (won)
                JourneyProgress.RecordWin(s, guessesUsed);
            else
                JourneyProgress.RecordLoss(s);

            s.LastPlayedDay = day;
            s.LastWon = won;
            s.LastGuesses = new List<string>(guesses);
            s.InProgressDay = int.MinValue;
            s.InProgressGuesses.Clear();
            s.Hints = new RoundHints();
        }
    }
}
