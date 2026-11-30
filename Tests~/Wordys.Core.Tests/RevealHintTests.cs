using System.Collections.Generic;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class RevealHintTests
    {
        [Test]
        public void SkipsColumnsAGuessAlreadyFoundGreen()
        {
            // ADAM against an A___ word: the first A is already green, so "Göster" must not reveal it again.
            var columns = RevealHint.Candidates("ARZU", new[] { "ADAM" }, new List<int> { 0, 1, 2, 3 });
            Assert.That(columns, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void KeepsColumnsWhereTheLetterWasOnlyYellow()
        {
            var columns = RevealHint.Candidates("KALE", new[] { "AKIL", "KEDİ" }, new List<int> { 0, 1, 2, 3 });
            Assert.That(columns, Is.EqualTo(new[] { 1, 2, 3 }));
        }

        [Test]
        public void EmptyWhenEveryFreeColumnIsAlreadyKnown()
        {
            var columns = RevealHint.Candidates("KALE", new[] { "KALP" }, new List<int> { 0, 1, 2 });
            Assert.That(columns, Is.Empty);
        }
    }
}
