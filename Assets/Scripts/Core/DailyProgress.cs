using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>Daily word results (spec §6.2): one attempt per day, its own streak.</summary>
    public static class DailyProgress
    {
        public const int ArchiveDays = 7;

        /// <summary>The seven days before today, never before the first daily word (day 1).</summary>
        public static bool IsArchiveDay(int day, int today) => day >= 1 && day < today && day >= today - ArchiveDays;

        public static string ArchiveDate(int day, GameLanguage language) =>
            DailyWord.Epoch.AddDays(day - 1).ToString(
                language == GameLanguage.Turkish ? "d MMMM" : "MMMM d", LanguageInfo.Culture(language));

        public static DailyArchiveRound FindArchiveRound(DailyState s, int day)
        {
            if (s.Archive.TryGetValue(day, out var archived))
                return archived;
            if (HasPlayed(s, day))
                return new DailyArchiveRound
                {
                    Word = SavedAnswer(s, day),
                    Won = s.LastWon,
                    Guesses = new List<string>(s.LastGuesses)
                };
            if (s.InProgressDay == day)
                return new DailyArchiveRound
                {
                    Word = s.InProgressWord,
                    Guesses = new List<string>(s.InProgressGuesses),
                    Hints = new RoundHints
                    {
                        Used = s.Hints.Used,
                        RevealedColumns = new List<int>(s.Hints.RevealedColumns),
                        EliminatedLetters = s.Hints.EliminatedLetters
                    }
                };
            return null;
        }

        public static DailyArchiveRound OpenArchiveRound(DailyState s, int day, int today, string word)
        {
            if (!IsArchiveDay(day, today))
                throw new ArgumentOutOfRangeException(nameof(day));

            var round = FindArchiveRound(s, day) ?? new DailyArchiveRound();
            if (string.IsNullOrEmpty(round.Word))
                round.Word = word;
            s.Archive[day] = round;
            TrimArchive(s, today);
            return round;
        }

        private static void KeepPreviousRound(DailyState s, int day, int today)
        {
            if (IsArchiveDay(day, today) && !s.Archive.ContainsKey(day))
                s.Archive[day] = FindArchiveRound(s, day);
        }

        private static void TrimArchive(DailyState s, int today)
        {
            foreach (int day in new List<int>(s.Archive.Keys))
                if (day < today - ArchiveDays)
                    s.Archive.Remove(day);
        }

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
                KeepPreviousRound(s, s.InProgressDay, day);
                TrimArchive(s, day);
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
            KeepPreviousRound(s, s.LastPlayedDay, day);
            TrimArchive(s, day);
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
