using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class JourneyProgressTests
    {
        private static readonly EconomyConfig C = EconomyConfig.Default;
        private const GameLanguage Tr = GameLanguage.Turkish;

        private static SaveData AtLevel(int level)
        {
            var d = new SaveData();
            var j = d.Journey(Tr);
            j.Level = level;
            j.HighestLevel = level;
            j.CurrentWord = "KEDİ";
            return d;
        }

        [Test]
        public void ApplyWin_AdvancesLevelAddsCoinsAndMarksWordUsed()
        {
            var d = AtLevel(1);
            var outcome = JourneyProgress.ApplyWin(d, Tr, LevelRules.Get(1), "KEDİ", 1, C);

            var j = d.Journey(Tr);
            Assert.That(j.Level, Is.EqualTo(2));
            Assert.That(outcome.Coins, Is.EqualTo(35));
            Assert.That(d.Coins, Is.EqualTo(35));
            Assert.That(j.Used(4), Does.Contain("KEDİ"));
            Assert.That(j.CurrentWord, Is.Null);
            Assert.That(j.Streak, Is.EqualTo(1));
            Assert.That(outcome.ChapterCompleted, Is.False);
        }

        [Test]
        public void ApplyWin_OnLevel25_GivesChapterChest()
        {
            var d = AtLevel(25);
            var spec = LevelRules.Get(25);
            var outcome = JourneyProgress.ApplyWin(d, Tr, spec, "KEDİ", 6, C);

            Assert.That(outcome.ChapterCompleted, Is.True);
            Assert.That(outcome.Chest, Is.Not.Null);
            Assert.That(d.Coins, Is.EqualTo(outcome.Coins + outcome.Chest.Coins));
            Assert.That(d.HintTokens, Is.EqualTo(outcome.Chest.HintTokens));
        }

        [Test]
        public void ApplyWin_OnLevel100_GivesOrmanTheme()
        {
            var d = AtLevel(100);
            JourneyProgress.ApplyWin(d, Tr, LevelRules.Get(100), "KALEM", 3, C);
            Assert.That(d.Themes.Owned, Does.Contain("orman"));
        }

        [Test]
        public void ApplyLoss_KeepsLevelResetsStreakMarksWordSeen()
        {
            var d = AtLevel(7);
            var j = d.Journey(Tr);
            j.Streak = 4;

            JourneyProgress.ApplyLoss(d, Tr, LevelRules.Get(7), "KEDİ");

            Assert.That(j.Level, Is.EqualTo(7));
            Assert.That(j.Streak, Is.EqualTo(0));
            Assert.That(j.Used(4), Does.Contain("KEDİ"));
            Assert.That(j.CurrentWord, Is.Null);
            Assert.That(j.Played, Is.EqualTo(1));
            Assert.That(j.Wins, Is.EqualTo(0));
        }

        [Test]
        public void ApplyWin_UpdatesHighestLevelAndDistribution()
        {
            var d = AtLevel(3);
            JourneyProgress.ApplyWin(d, Tr, LevelRules.Get(3), "KEDİ", 4, C);
            var j = d.Journey(Tr);
            Assert.That(j.HighestLevel, Is.EqualTo(4));
            Assert.That(j.GuessDistribution[3], Is.EqualTo(1));
            Assert.That(j.BestStreak, Is.EqualTo(1));
        }

        [Test]
        public void ApplyWin_ExtraGuessRow_CountsAsLastSlot()
        {
            // A bought extra row means 7 guesses on a 6-row level: no crash, counts in the last slot, base reward.
            var d = AtLevel(2);
            var outcome = JourneyProgress.ApplyWin(d, Tr, LevelRules.Get(2), "KEDİ", 7, C);
            Assert.That(d.Journey(Tr).GuessDistribution[5], Is.EqualTo(1));
            Assert.That(outcome.Coins, Is.EqualTo(10));
        }
    }
}
