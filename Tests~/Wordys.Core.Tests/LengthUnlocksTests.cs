using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class LengthUnlocksTests
    {
        [TestCase(1, 4)]
        [TestCase(15, 4)]
        [TestCase(16, 5)]
        [TestCase(60, 5)]
        [TestCase(61, 6)]
        [TestCase(151, 7)]
        [TestCase(900, 7)]
        public void MaxLengthAt(int level, int expected) =>
            Assert.That(LevelRules.MaxLengthAt(level), Is.EqualTo(expected));

        [TestCase(1, 5, 16)]
        [TestCase(15, 5, 16)]
        [TestCase(16, 6, 61)]
        [TestCase(150, 7, 151)]
        [TestCase(151, 0, 0)]
        public void NextLength(int level, int length, int at) =>
            Assert.That(LevelRules.NextLength(level), Is.EqualTo((length, at)));

        [Test]
        public void NewPlayer_CelebratesFiveAtLevel16_Once()
        {
            var d = new SaveData();
            var j = d.Journey(GameLanguage.Turkish);
            j.Level = j.HighestLevel = 15;
            Assert.That(LengthUnlocks.Pending(j), Is.EqualTo(0));

            j.Level = j.HighestLevel = 16;
            Assert.That(LengthUnlocks.Pending(j), Is.EqualTo(5));
            int coins = d.Coins;
            Assert.That(LengthUnlocks.Celebrate(d, j, 5), Is.EqualTo(LengthUnlocks.Reward(5)));
            Assert.That(d.Coins, Is.EqualTo(coins + LengthUnlocks.Reward(5)));

            Assert.That(LengthUnlocks.Pending(j), Is.EqualTo(0));
            Assert.That(LengthUnlocks.Celebrate(d, j, 5), Is.EqualTo(0), "paid once");
        }

        [Test]
        public void OldSave_PastOldThreshold_IsNotCongratulatedAgain()
        {
            var j = new JourneyState { Level = 40, HighestLevel = 40 }; // had 5 letters since level 31
            Assert.That(LengthUnlocks.Pending(j), Is.EqualTo(0));
        }

        [Test]
        public void OldSave_BetweenNewAndOldThreshold_GetsTheNewLength()
        {
            var j = new JourneyState { Level = 20, HighestLevel = 20 }; // was still on 4 letters
            Assert.That(LengthUnlocks.Pending(j), Is.EqualTo(5));

            var k = new JourneyState { Level = 80, HighestLevel = 80 }; // had 5, now 6 opens
            Assert.That(LengthUnlocks.Pending(k), Is.EqualTo(6));
        }
    }
}
