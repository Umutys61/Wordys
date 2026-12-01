using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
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
            Assert.That(DailyWord.DayNumber(new DateTime(2026, 11, 30)), Is.EqualTo(0));
            Assert.That(DailyWord.DayNumber(new DateTime(2026, 11, 27)), Is.EqualTo(-3));
        }

        [Test]
        public void WordFor_WrapsAround()
        {
            var list = new List<string> { "KALEM", "ARMUT", "KÖPEK" };
            Assert.That(DailyWord.WordFor(1, list), Is.EqualTo("KALEM"));
            Assert.That(DailyWord.WordFor(4, list), Is.EqualTo("KALEM"));
            Assert.That(DailyWord.WordFor(0, list), Is.EqualTo("KÖPEK"));
            Assert.That(DailyWord.WordFor(-3, list), Is.EqualTo("KÖPEK"));
        }

        // 1.0.1: 15 words removed in the Codex 15 review (days 8+ shifted; 1.0.0 was internal test only).
        [TestCase("en", "0FAAAECAE92A18C4BEF07609F27C1351F67B83CB4F053E91822AFF84BCDC6DF8")]
        [TestCase("tr", "90EAA4FA7DDE883F3E19768C88CB0B1A79C817DE7BB8DA4487CFE0EAB0B65605")]
        public void ShippedCalendar_PreservesEveryDateAssignment(string language, string expectedHash)
        {
            string text = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "DailyCalendars",
                language, "daily_5.txt")).Replace("\r\n", "\n").Trim();
            Assert.That(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))), Is.EqualTo(expectedHash));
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
            string text = ShareText.Build(GameLanguage.Turkish, 128, rows, true, 6, streak: 5);
            Assert.That(text, Is.EqualTo("Wordys · Günün Kelimesi #128\n🏆 2/6 · 🔥 5 günlük seri\n\n⬛🟨⬛⬛⬛\n🟩🟩🟩🟩🟩\n\n" +
                                         "Sen de dene 👉 " + ShareText.StoreUrl));
        }

        [Test]
        public void Build_English_Loss()
        {
            var rows = new List<LetterState[]>();
            for (int i = 0; i < 6; i++) rows.Add(Row("NNNNN"));
            string text = ShareText.Build(GameLanguage.English, 3, rows, false, 6);
            var lines = text.Split('\n');
            Assert.That(lines[0], Is.EqualTo("Wordys · Daily Word #3"));
            Assert.That(lines[1], Is.EqualTo("❌ X/6"), "a streak under 2 is not mentioned");
            Assert.That(lines[lines.Length - 1], Does.EndWith(ShareText.StoreUrl));
            Assert.That(lines.Length, Is.EqualTo(11));
        }

        [Test]
        public void BuildRound_Journey_ShowsLevelAndWords()
        {
            var rows = new List<LetterState[]> { Row("NWNNN"), Row("CCCCC") };
            var guesses = new List<string> { "MASAL", "KALEM" };
            string text = ShareText.BuildRound(GameLanguage.Turkish, 42, 5, guesses, rows, true, 6, "KALEM");
            Assert.That(text, Is.EqualTo("Wordys · Seviye 42\n🏆 2/6\n\n⬛🟨⬛⬛⬛ → MASAL\n🟩🟩🟩🟩🟩 → KALEM\n\n" +
                                         "Sen de dene 👉 " + ShareText.StoreUrl));
        }

        [Test]
        public void BuildRound_FreePlayLoss_NamesTheWord()
        {
            var rows = new List<LetterState[]> { Row("NNNNNN") };
            var guesses = new List<string> { "ORANGE" };
            string text = ShareText.BuildRound(GameLanguage.English, 0, 6, guesses, rows, false, 1, "PLANET");
            var lines = text.Split('\n');
            Assert.That(lines[0], Is.EqualTo("Wordys · Free Play · 6 letters"));
            Assert.That(lines[1], Is.EqualTo("❌ X/1"));
            Assert.That(lines[3], Is.EqualTo("⬛⬛⬛⬛⬛⬛ → ORANGE"));
            Assert.That(lines[4], Is.EqualTo("The word: PLANET"));
            Assert.That(lines[lines.Length - 1], Does.EndWith(ShareText.StoreUrl));
        }
    }
}
