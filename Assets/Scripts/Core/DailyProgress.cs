using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>Daily word results (spec §6.2): one attempt per day, its own streak.</summary>
    public static class DailyProgress
    {
        public static bool HasPlayed(DailyState s, int day) => s.LastPlayedDay == day;

        public static string SavedAnswer(DailyState s, int day)
        {
            if (HasPlayed(s, day))
            {
                if (!string.IsNullOrEmpty(s.LastWord))
                    return s.LastWord;
                // Older saves have no answer field. A winning guess is the original answer.
                if (s.LastWon && s.LastGuesses.Count > 0)
                    return s.LastGuesses[s.LastGuesses.Count - 1];
            }
            return s.InProgressDay == day ? s.InProgressWord : null;
        }

        public static bool BeginAttempt(DailyState s, int day, string answer)
        {
            if (s.InProgressDay != day)
            {
                s.InProgressDay = day;
                s.InProgressWord = null;
                s.InProgressGuesses.Clear();
                s.Hints = new RoundHints();
            }
            if (!string.IsNullOrEmpty(s.InProgressWord))
                return false;

            s.InProgressWord = answer;
            return true;
        }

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
            s.LastWord = s.InProgressDay == day ? s.InProgressWord : null;
            s.LastWon = won;
            s.LastGuesses = new List<string>(guesses);
            s.InProgressDay = int.MinValue;
            s.InProgressWord = null;
            s.InProgressGuesses.Clear();
            s.Hints = new RoundHints();
        }
    }
}
