using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class WordListParserTests
    {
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
