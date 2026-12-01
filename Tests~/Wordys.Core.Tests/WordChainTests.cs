using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Wordys.Core.Tests
{
    public class WordChainTests
    {
        [Test]
        public void TurkishChainUsesDottedAndDotlessLettersAndCompletesAtFive()
        {
            var dictionary = new HashSet<string> { "KAPI", "IRMAK", "KEDİ", "İNCİ", "İPEK" };
            var round = new WordChainRound(GameLanguage.Turkish, "KAPI", dictionary);

            Assert.That(round.NextLetter, Is.EqualTo('I'));
            Assert.That(round.TryAdd("inci"), Is.EqualTo(WordChainMove.WrongLetter));
            Assert.That(round.TryAdd("irxq"), Is.EqualTo(WordChainMove.UnknownWord));
            Assert.That(round.TryAdd(" ırmak "), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.TryAdd("kedi"), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.NextLetter, Is.EqualTo('İ'));
            Assert.That(round.TryAdd("inci"), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.TryAdd("inci"), Is.EqualTo(WordChainMove.Repeated));
            Assert.That(round.Complete, Is.False);
            Assert.That(round.TryAdd("ipek"), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.Complete, Is.True);
            Assert.That(round.TryAdd("kedi"), Is.EqualTo(WordChainMove.Complete));
            Assert.That(round.Words, Is.EqualTo(new[] { "KAPI", "IRMAK", "KEDİ", "İNCİ", "İPEK" }));
        }

        [Test]
        public void StarterRequiresFourMoreDistinctWords()
        {
            var answers = new[] { "CART", "TREE", "EAST", "TIDE", "ECHO", "POND" };
            Assert.That(WordChainRound.PlayableStarters(new[] { "POND", "CART" }, answers),
                Is.EqualTo(new[] { "CART" }));
            Assert.That(WordChainRound.PlayableStarters(new[] { "TREE" }, new[] { "TREE", "EAST" }), Is.Empty);
        }

        [TestCase(GameLanguage.Turkish)]
        [TestCase(GameLanguage.English)]
        public void ShippedAnswerListsProvideMoreThanOnePlayableStarter(GameLanguage language)
        {
            string folder = Path.Combine(TestContext.CurrentContext.TestDirectory, "ChainAnswers", LanguageInfo.Code(language));
            var answers = Enumerable.Range(4, 4).Select(length =>
                WordListParser.Parse(File.ReadAllText(Path.Combine(folder, $"answers_{length}.txt")), language, length).Words)
                .ToList();
            Assert.That(WordChainRound.PlayableStarters(answers[0].Take(32), answers.SelectMany(words => words)).Count,
                Is.GreaterThan(1));
        }
    }
}
