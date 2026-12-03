using System.IO;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class WordListParserTests
    {
        [Test]
        public void ShippedTurkishWordListsExcludeReportedWords()
        {
            string root = TestContext.CurrentContext.TestDirectory;
            string folder = Path.Combine(root, "ChainAnswers", "tr");
            var files = Enumerable.Range(4, 4).SelectMany(length => new[]
                { Path.Combine(folder, $"answers_{length}.txt"), Path.Combine(folder, $"allowed_{length}.txt") })
                .Append(Path.Combine(folder, "chain_extra.txt"))
                .Append(Path.Combine(root, "DailyCalendars", "tr", "daily_5.txt"));
            foreach (string file in files)
            {
                var words = WordListParser.Parse(File.ReadAllText(file), GameLanguage.Turkish).Words;
                Assert.That(words, Has.None.Matches<string>(word =>
                    word == "AZGIN" || word == "AZGINCA" || word == "AZGINLIK" ||
                    word == "TACİZ" || word == "TACİZCİ" || word == "TACİZCİLİK"), Path.GetFileName(file));
            }
        }

        [TestCase(4, 350, 900)]
        [TestCase(5, 700, 1700)]
        [TestCase(6, 550, 1400)]
        [TestCase(7, 400, 1000)]
        public void TurkishAnswersKeepTheV1OrderAndGrow(int length, int v1Count, int target)
        {
            string root = TestContext.CurrentContext.TestDirectory;
            var v1 = WordListParser.Parse(File.ReadAllText(Path.Combine(root, "Fixtures", "tr_answers_v1", $"answers_{length}.txt")),
                GameLanguage.Turkish, length).Words;
            var now = WordListParser.Parse(File.ReadAllText(Path.Combine(root, "ChainAnswers", "tr", $"answers_{length}.txt")),
                GameLanguage.Turkish, length).Words;
            Assert.That(v1.Count, Is.EqualTo(v1Count));
            Assert.That(now.Take(v1Count), Is.EqualTo(v1));
            Assert.That(now.Count, Is.GreaterThan(v1Count).And.LessThanOrEqualTo(target));
        }

        [Test]
        public void TurkishListsAcceptEverydayRootsButNotInflectionsOrNames()
        {
            string folder = Path.Combine(TestContext.CurrentContext.TestDirectory, "ChainAnswers", "tr");
            var all = Enumerable.Range(4, 4).Select(length => Path.Combine(folder, $"allowed_{length}.txt"))
                .Append(Path.Combine(folder, "chain_extra.txt"))
                .SelectMany(file => WordListParser.Parse(File.ReadAllText(file), GameLanguage.Turkish).Words)
                .ToHashSet();
            Assert.That(all, Does.Contain("ABİ").And.Contain("SELFİ"));
            Assert.That(all, Has.None.Matches<string>(w =>
                w == "EVLER" || w == "GELDİ" || w == "BENİM" || w == "OLDU" || w == "ALYA" || w == "REMZİ"));
        }

        [Test]
        public void Parse_Turkish_UppercasesDottedAndDotlessI()
        {
            var r = WordListParser.Parse("kedi\nılık", GameLanguage.Turkish, 4);
            Assert.That(r.Words, Is.EqualTo(new[] { "KEDİ", "ILIK" }));
        }

        [Test]
        public void Parse_KeepsFileOrderAndRemovesDuplicates()
        {
            var r = WordListParser.Parse("MASA\nKAPI\nmasa\nOKUL", GameLanguage.Turkish, 4);
            Assert.That(r.Words, Is.EqualTo(new[] { "MASA", "KAPI", "OKUL" }));
        }

        [Test]
        public void Parse_SkipsWrongLengthAndForeignLetters()
        {
            var r = WordListParser.Parse("KALEM\nDEFTER\nQUEEN\nKİTAP", GameLanguage.Turkish, 5);
            Assert.That(r.Words, Is.EqualTo(new[] { "KALEM", "KİTAP" }));
            Assert.That(r.Skipped, Is.EqualTo(2));
        }

        [Test]
        public void Parse_English_RejectsTurkishLetters()
        {
            var r = WordListParser.Parse("APPLE\nÇANTA", GameLanguage.English, 5);
            Assert.That(r.Words, Is.EqualTo(new[] { "APPLE" }));
            Assert.That(r.Skipped, Is.EqualTo(1));
        }

        [Test]
        public void Parse_IgnoresBlankLinesCommentsAndCRLF()
        {
            var r = WordListParser.Parse("# yorum\r\nKALEM\r\n\r\n", GameLanguage.Turkish, 5);
            Assert.That(r.Words, Is.EqualTo(new[] { "KALEM" }));
            Assert.That(r.Skipped, Is.EqualTo(0));
        }
    }
}
