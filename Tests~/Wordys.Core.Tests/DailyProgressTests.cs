using System.Collections.Generic;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class DailyProgressTests
    {
        [Test]
        public void AnswerSurvivesSaveAndResult_EvenIfNewCalendarSuggestsAnotherWord()
        {
            var save = new SaveData();
            var daily = save.DailyFor(GameLanguage.Turkish);
            Assert.That(DailyProgress.BeginAttempt(daily, 15, "KALEM"), Is.True);
            daily.InProgressGuesses.Add("ARMUT");

            var restored = SaveSerializer.Deserialize(SaveSerializer.Serialize(save));
            daily = restored.DailyFor(GameLanguage.Turkish);
            Assert.That(DailyProgress.BeginAttempt(daily, 15, "ŞEHİR"), Is.False);
            Assert.That(DailyProgress.SavedAnswer(daily, 15), Is.EqualTo("KALEM"));
            Assert.That(daily.InProgressGuesses, Is.EqualTo(new[] { "ARMUT" }));

            DailyProgress.ApplyResult(daily, 15, false, 1, daily.InProgressGuesses);
            daily = SaveSerializer.Deserialize(SaveSerializer.Serialize(restored)).DailyFor(GameLanguage.Turkish);
            Assert.That(DailyProgress.SavedAnswer(daily, 15), Is.EqualTo("KALEM"));
            Assert.That(DailyProgress.SavedAnswer(daily, 16), Is.Null);
            Assert.That(daily.InProgressWord, Is.Null);
        }

        [Test]
        public void SavedAnswer_LegacyWinUsesLastGuess()
        {
            var daily = new DailyState { LastPlayedDay = 4, LastWon = true };
            daily.LastGuesses.AddRange(new[] { "ARMUT", "KALEM" });
            Assert.That(DailyProgress.SavedAnswer(daily, 4), Is.EqualTo("KALEM"));
        }

        [Test]
        public void Archive_RetainsCompletedDailyResultsAndSupportsOldSaves()
        {
            var save = SaveSerializer.Deserialize(
                "{\"Version\":1,\"Daily\":{\"tr\":{\"LastPlayedDay\":10,\"LastWon\":true,\"LastGuesses\":[\"KALEM\"],\"Streak\":1}}}");
            var daily = save.DailyFor(GameLanguage.Turkish);
            Assert.That(save.Version, Is.EqualTo(SaveData.CurrentVersion));

            DailyProgress.BeginAttempt(daily, 11, "ARMUT");
            DailyProgress.ApplyResult(daily, 11, true, 1, new[] { "ARMUT" });
            daily = SaveSerializer.Deserialize(SaveSerializer.Serialize(save)).DailyFor(GameLanguage.Turkish);

            var archived = DailyProgress.OpenArchiveRound(daily, 10, 12, "KİTAP");
            Assert.That(archived.Word, Is.EqualTo("KALEM"));
            Assert.That(archived.Won, Is.True);
            Assert.That(archived.Guesses, Is.EqualTo(new[] { "KALEM" }));
            Assert.That(daily.LastPlayedDay, Is.EqualTo(11));
            Assert.That(daily.Streak, Is.EqualTo(2));
        }

        [Test]
        public void Archive_ResumesYesterdayIndependentlyOfTodaysAttempt()
        {
            var save = new SaveData();
            var daily = save.DailyFor(GameLanguage.Turkish);
            DailyProgress.BeginAttempt(daily, 9, "KALEM");
            daily.InProgressGuesses.Add("ARMUT");
            daily.Hints.EliminatedLetters = "Z";
            DailyProgress.BeginAttempt(daily, 10, "KİTAP");
            var archived = DailyProgress.OpenArchiveRound(daily, 9, 10, "ŞEHİR");
            archived.Guesses.Add("KALEM");
            archived.Won = true;

            daily = SaveSerializer.Deserialize(SaveSerializer.Serialize(save)).DailyFor(GameLanguage.Turkish);
            archived = DailyProgress.OpenArchiveRound(daily, 9, 10, "ŞEHİR");
            Assert.That(archived.Word, Is.EqualTo("KALEM"));
            Assert.That(archived.Guesses, Is.EqualTo(new[] { "ARMUT", "KALEM" }));
            Assert.That(archived.Hints.EliminatedLetters, Is.EqualTo("Z"));
            Assert.That(archived.Won, Is.True);
            Assert.That(daily.InProgressWord, Is.EqualTo("KİTAP"));
            Assert.That(daily.InProgressGuesses, Is.Empty);
            Assert.That(daily.Played, Is.Zero);
            Assert.That(daily.Streak, Is.Zero);
        }

        [TestCase(13, true)]
        [TestCase(12, false)]
        [TestCase(19, true)]
        [TestCase(20, false)]
        [TestCase(21, false)]
        public void Archive_OffersOnlyTheSevenPreviousDays(int day, bool expected)
        {
            Assert.That(DailyProgress.IsArchiveDay(day, 20), Is.EqualTo(expected));
        }

        [Test]
        public void Archive_NeverOffersDaysBeforeTheFirstDailyWord()
        {
            Assert.That(DailyProgress.IsArchiveDay(1, 3), Is.True);
            Assert.That(DailyProgress.IsArchiveDay(0, 3), Is.False);
            Assert.That(DailyProgress.IsArchiveDay(-1, 1), Is.False);
        }

        [Test]
        public void Archive_TrimsExpiredRoundsAndKeepsLanguageProgressSeparate()
        {
            var save = new SaveData();
            var turkish = save.DailyFor(GameLanguage.Turkish);
            DailyProgress.OpenArchiveRound(turkish, 3, 10, "ARMUT");
            DailyProgress.OpenArchiveRound(turkish, 4, 11, "KALEM");

            Assert.That(turkish.Archive.Keys, Is.EqualTo(new[] { 4 }));
            Assert.That(save.DailyFor(GameLanguage.English).Archive, Is.Empty);
        }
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
