using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class HintPricingTests
    {
        [TestCase(120, 0, 120)]
        [TestCase(120, 1, 240)]
        [TestCase(120, 2, 480)]
        [TestCase(120, 3, 480)]
        [TestCase(80, 1, 160)]
        [TestCase(80, -1, 80)]
        public void PriceDoublesTwiceWithinARound(int baseCost, int uses, int expected) =>
            Assert.That(HintPricing.Cost(baseCost, uses), Is.EqualTo(expected));

        [Test]
        public void OldRoundWithHints_CountsAsOneUseEach()
        {
            var hints = new RoundHints { EliminatedLetters = "ABC" };
            hints.RevealedColumns.Add(1);
            hints.Repair();
            Assert.That((hints.RevealUses, hints.EliminateUses), Is.EqualTo((1, 1)));
        }

        [Test]
        public void UsesSurviveSaveAndReload_EvenAfterTheRevealedRowWasSubmitted()
        {
            var save = new SaveData().Repair();
            save.Journey(GameLanguage.Turkish).Hints.RevealUses = 2;
            var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(save));
            Assert.That(back.Journey(GameLanguage.Turkish).Hints.RevealUses, Is.EqualTo(2));
        }

        [Test]
        public void ResumedDailyWordInTheArchive_KeepsThePrice()
        {
            var daily = new DailyState { InProgressDay = 3, InProgressWord = "KALEM" };
            daily.Hints.RevealUses = 2;
            daily.Hints.EliminateUses = 1;
            var round = DailyProgress.FindArchiveRound(daily, 3);
            Assert.That((round.Hints.RevealUses, round.Hints.EliminateUses), Is.EqualTo((2, 1)));
        }
    }
}
