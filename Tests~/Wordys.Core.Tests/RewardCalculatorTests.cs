using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class RewardCalculatorTests
    {
        private static readonly EconomyConfig C = EconomyConfig.Default;

        [Test]
        public void LevelWin_FirstTryNormal() =>
            Assert.That(RewardCalculator.LevelWin(C, 6, 1, false, 1), Is.EqualTo(35));

        [Test]
        public void LevelWin_LastTry() =>
            Assert.That(RewardCalculator.LevelWin(C, 6, 6, false, 1), Is.EqualTo(10));

        [Test]
        public void LevelWin_Hard() =>
            Assert.That(RewardCalculator.LevelWin(C, 5, 2, true, 1), Is.EqualTo(50));

        [TestCase(1, 1.0)]
        [TestCase(2, 1.0)]
        [TestCase(3, 1.1)]
        [TestCase(4, 1.1)]
        [TestCase(5, 1.25)]
        [TestCase(9, 1.25)]
        [TestCase(10, 1.5)]
        [TestCase(50, 1.5)]
        public void StreakMultiplier(int streak, double expected) =>
            Assert.That(RewardCalculator.StreakMultiplier(streak), Is.EqualTo(expected).Within(1e-9));

        [Test]
        public void LevelWin_WithStreak() =>
            Assert.That(RewardCalculator.LevelWin(C, 6, 3, false, 5), Is.EqualTo(31));
    }
}
