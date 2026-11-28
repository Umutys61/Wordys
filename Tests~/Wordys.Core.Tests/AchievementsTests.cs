using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class AchievementsTests
    {
        private static SaveData Fresh() => new SaveData().Repair();

        [Test]
        public void IdsAreUnique_AndEveryAchievementPays()
        {
            Assert.That(Achievements.All.Select(a => a.Id).Distinct().Count(), Is.EqualTo(Achievements.All.Length));
            Assert.That(Achievements.All.All(a => a.Reward > 0 && a.Target > 0), Is.True);
            Assert.That(Achievements.All.Length, Is.InRange(18, 24));
        }

        [Test]
        public void FirstWin_UnlocksFirstWord_ClaimPaysOnce()
        {
            var d = Fresh();
            var first = Achievements.Get("first_word");
            Assert.That(Achievements.IsUnlocked(d, first), Is.False);

            Achievements.RecordWin(d, 4, false, false);
            Assert.That(Achievements.CanClaim(d, first), Is.True);

            int coins = d.Coins;
            Assert.That(Achievements.Claim(d, first), Is.EqualTo(first.Reward));
            Assert.That(d.Coins, Is.EqualTo(coins + first.Reward));
            Assert.That(Achievements.Claim(d, first), Is.EqualTo(0));
            Assert.That(d.Coins, Is.EqualTo(coins + first.Reward));
        }

        [Test]
        public void RecordWin_CountsGuessesHardAndHints()
        {
            var d = Fresh();
            Achievements.RecordWin(d, 1, true, false);
            Achievements.RecordWin(d, 2, false, true);
            Achievements.RecordWin(d, 5, false, false);
            var s = d.Achievements;
            Assert.That(s.WordsFound, Is.EqualTo(3));
            Assert.That(s.SolvedInOne, Is.EqualTo(1));
            Assert.That(s.SolvedInTwo, Is.EqualTo(2));
            Assert.That(s.HardLevelsWon, Is.EqualTo(1));
            Assert.That(s.NoHintWins, Is.EqualTo(2));
        }

        [Test]
        public void ValuesReadFromSave()
        {
            var d = Fresh();
            d.Journey(GameLanguage.Turkish).BestStreak = 6;
            d.Journey(GameLanguage.English).HighestLevel = 101; // 4 chapters done
            d.DailyFor(GameLanguage.Turkish).BestStreak = 7;
            d.FreePlayStats(GameLanguage.English, 7).Wins = 1;
            d.Themes.Owned.AddRange(new[] { "orman", "gece" });

            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("streak_5")), Is.True);
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("streak_10")), Is.False);
            Assert.That(Achievements.Value(d, AchievementMetric.ChaptersCompleted), Is.EqualTo(4));
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("daily_streak_7")), Is.True);
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("free_7")), Is.True);
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("free_6")), Is.False);
            Assert.That(Achievements.IsUnlocked(d, Achievements.Get("themes_3")), Is.True);
        }

        [Test]
        public void Progress_IsCappedAtTarget()
        {
            var d = Fresh();
            for (int i = 0; i < 15; i++) Achievements.RecordWin(d, 3, false, false);
            Assert.That(Achievements.Progress(d, Achievements.Get("words_10")), Is.EqualTo(10));
            Assert.That(Achievements.Progress(d, Achievements.Get("words_100")), Is.EqualTo(15));
        }

        [Test]
        public void NewlyUnlocked_ReturnedOnce()
        {
            var d = Fresh();
            Achievements.RecordWin(d, 1, false, false);
            var fresh = Achievements.TakeNewlyUnlocked(d).Select(a => a.Id).ToList();
            Assert.That(fresh, Is.EquivalentTo(new[] { "first_word", "solve_one", "solve_two" }));
            Assert.That(Achievements.TakeNewlyUnlocked(d), Is.Empty);
        }

        [Test]
        public void OldSave_SeedsWordsFoundFromStats_Once()
        {
            var d = new SaveData();
            d.Journey(GameLanguage.Turkish).Wins = 12;
            d.DailyFor(GameLanguage.English).Wins = 3;
            d.FreePlayStats(GameLanguage.Turkish, 5).Wins = 2;
            d.Repair();
            Assert.That(d.Achievements.WordsFound, Is.EqualTo(17));
            d.Repair();
            Assert.That(d.Achievements.WordsFound, Is.EqualTo(17));
        }

        [Test]
        public void SaveRoundTrip_KeepsAchievements()
        {
            var d = Fresh();
            Achievements.RecordWin(d, 2, true, false);
            Achievements.Claim(d, Achievements.Get("first_word"));
            var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
            Assert.That(back.Achievements.WordsFound, Is.EqualTo(1));
            Assert.That(back.Achievements.Claimed, Does.Contain("first_word"));
        }

        [Test]
        public void TurkishDescriptionsFillTheTarget() =>
            Assert.That(Achievements.Get("words_100").Description(GameLanguage.Turkish), Is.EqualTo("100 kelime bul"));
    }
}
