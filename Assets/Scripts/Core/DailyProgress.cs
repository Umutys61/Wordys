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
                        EliminatedLetters = s.Hints.EliminatedLetters,
                        RevealUses = s.Hints.RevealUses,
                        EliminateUses = s.Hints.EliminateUses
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

        // ---- streak shields ----------------------------------------------------------------------

        /// <summary>The day the streak counts from: the last daily word played, or a day covered by shields.</summary>
        public static int StreakAnchor(DailyState s) => Math.Max(s.LastPlayedDay, s.StreakBridgedTo);

        /// <summary>
        /// Covers missed days with shields, one shield per day, so the streak survives. Only when all the
        /// missed days can be covered; otherwise nothing is spent and the streak will end as before.
        /// Returns the shields spent (also added to ShieldsJustUsed for the home screen's note).
        /// </summary>
        public static int ApplyShields(DailyState s, int today)
        {
            if (s.LastPlayedDay == int.MinValue || s.Streak <= 0)
                return 0;
            int missed = today - 1 - StreakAnchor(s);
            if (missed <= 0 || missed > s.Shields)
                return 0;
            s.Shields -= missed;
            s.StreakBridgedTo = today - 1;
            s.ShieldsJustUsed += missed;
            return missed;
        }

        public static bool CanAddShield(DailyState s, EconomyConfig c) => s.Shields < c.MaxStreakShields;

        /// <summary>One shield per day may come from a rewarded ad.</summary>
        public static bool CanEarnShieldByAd(DailyState s, EconomyConfig c, int today) =>
            CanAddShield(s, c) && s.ShieldAdDay != today;

        public static bool AddShieldFromAd(DailyState s, EconomyConfig c, int today)
        {
            if (!CanEarnShieldByAd(s, c, today))
                return false;
            s.Shields++;
            s.ShieldAdDay = today;
            return true;
        }

        public static bool BuyShield(SaveData d, DailyState s, EconomyConfig c)
        {
            if (!CanAddShield(s, c) || !CoinFlow.Spend(d, c.StreakShieldCost, "streak_shield"))
                return false;
            s.Shields++;
            return true;
        }

        // ---- archive access --------------------------------------------------------------------

        public enum ArchiveAccess
        {
            /// <summary>Already played or started: open it freely.</summary>
            Open,
            /// <summary>Today's free past day is still unused.</summary>
            Free,
            /// <summary>Costs coins or a rewarded ad.</summary>
            Paid
        }

        public static ArchiveAccess AccessFor(DailyState s, int day, int today)
        {
            if (FindArchiveRound(s, day) != null)
                return ArchiveAccess.Open;
            return s.ArchiveFreeDay == today ? ArchiveAccess.Paid : ArchiveAccess.Free;
        }

        /// <summary>Marks today's free past day as used (call when a Free day is opened).</summary>
        public static void UseFreeArchive(DailyState s, int today) => s.ArchiveFreeDay = today;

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
            // The daily streak only continues from yesterday's daily word, or from a day a shield covered.
            ApplyShields(s, day);
            if (StreakAnchor(s) != day - 1)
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
