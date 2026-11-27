using System;
using System.Collections.Generic;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class DailyWordTests
    {
        [Test]
        public void DayNumber_Epoch_IsOne()
        {
            Assert.That(DailyWord.DayNumber(new DateTime(2026, 12, 1)), Is.EqualTo(1));
            Assert.That(DailyWord.DayNumber(new DateTime(2026, 12, 2, 23, 59, 0)), Is.EqualTo(2));
            Assert.That(DailyWord.DayNumber(new DateTime(2026, 11, 15)), Is.EqualTo(1));
        }

        [Test]
        public void WordFor_WrapsAround()
        {
            var list = new List<string> { "KALEM", "ARMUT", "KÖPEK" };
            Assert.That(DailyWord.WordFor(1, list), Is.EqualTo("KALEM"));
            Assert.That(DailyWord.WordFor(4, list), Is.EqualTo("KALEM"));
        }
    }

    public class ShareTextTests
    {
        private static LetterState[] Row(string code)
        {
            var row = new LetterState[code.Length];
            for (int i = 0; i < code.Length; i++)
                row[i] = code[i] == 'C' ? LetterState.Correct : code[i] == 'W' ? LetterState.WrongPlace : LetterState.NotInWord;
            return row;
        }

        [Test]
        public void Build_Turkish_Win()
        {
            var rows = new List<LetterState[]> { Row("NWNNN"), Row("CCCCC") };
            string text = ShareText.Build(GameLanguage.Turkish, 128, rows, true, 6);
            Assert.That(text, Is.EqualTo("Wordys Günün Kelimesi #128 2/6\n⬛🟨⬛⬛⬛\n🟩🟩🟩🟩🟩"));
        }

        [Test]
        public void Build_English_Loss()
        {
            var rows = new List<LetterState[]>();
            for (int i = 0; i < 6; i++) rows.Add(Row("NNNNN"));
            string text = ShareText.Build(GameLanguage.English, 3, rows, false, 6);
            Assert.That(text.Split('\n')[0], Is.EqualTo("Wordys Daily #3 X/6"));
            Assert.That(text.Split('\n').Length, Is.EqualTo(7));
        }
    }
}
