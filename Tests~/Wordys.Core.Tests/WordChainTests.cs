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

        [TestCase(GameLanguage.Turkish, "KAPI", "IRMAK", "İNCİ", "İPEK")]
        [TestCase(GameLanguage.English, "CART", "TREE", "TIDE", "ECHO")]
        public void RareBonusComesFromAnswerInitials(GameLanguage lang, string starter, string a, string b, string c)
        {
            var scoring = new WordChainScoring(new[] { a, b, c });
            // TR: I occurs once, İ twice. EN: E occurs once, T twice.
            Assert.That(scoring.Points(lang == GameLanguage.Turkish ? "KAPI" : "TIDE"), Is.EqualTo(7));
            Assert.That(scoring.Points(lang == GameLanguage.Turkish ? "KEDİ" : starter), Is.EqualTo(4));
            Assert.That(scoring.Points("ABCDEF"), Is.EqualTo(8));
            Assert.That(scoring.Points("ABCDEFG"), Is.EqualTo(11));
        }

        [Test]
        public void TimedRoundAddsTimeOnlyForAcceptedWordsAndStopsAtZero()
        {
            var words = new HashSet<string> { "CART", "TREE", "EAST", "TIDE", "ECHO", "OPEN" };
            var round = new WordChainRound(GameLanguage.English, "CART", words, WordChainMode.Timed);
            round.Advance(89.5f);
            Assert.That(round.Seconds, Is.EqualTo(0.5f));
            round.TryAdd("TOTO");
            Assert.That(round.Seconds, Is.EqualTo(0.5f));
            foreach (var word in new[] { "TREE", "EAST", "TIDE", "ECHO", "OPEN" })
                Assert.That(round.TryAdd(word), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.Seconds, Is.EqualTo(15.5f));
            round.Advance(16);
            Assert.That(round.Seconds, Is.Zero);
            Assert.That(round.TryAdd("NEXT"), Is.EqualTo(WordChainMove.Complete));
        }

        [Test]
        public void EndlessCostsLivesForUnknownOrRepeatedWordsButNotBlockedEndings()
        {
            var words = new HashSet<string> { "KARA", "ADAĞ", "ARPA" };
            var round = new WordChainRound(GameLanguage.Turkish, "KARA", words, WordChainMode.Endless);
            round.Advance(1000);
            Assert.That(round.TryAdd("ADAĞ"), Is.EqualTo(WordChainMove.DeadEnd));
            Assert.That(round.Lives, Is.EqualTo(3));
            round.TryAdd("ARPA");
            int score = round.Score;
            Assert.That(round.TryAdd("ARPA"), Is.EqualTo(WordChainMove.Repeated));
            round.TryAdd("AAAA");
            Assert.That(round.Lives, Is.EqualTo(1));
            round.TryAdd("AAAA");
            Assert.That(round.Complete, Is.True);
            Assert.That(round.Score, Is.EqualTo(score));
            Assert.That(round.Words.Count, Is.EqualTo(2));
        }

        [Test]
        public void ChainRecordsRoundTripIndependentlyByMetricModeAndLanguage()
        {
            var save = SaveSerializer.Deserialize(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory,
                "Fixtures", "v1_eski.json")));
            var state = save.WordChain;
            Assert.That(state.LastMode, Is.EqualTo(WordChainMode.Classic));
            state.LastMode = WordChainMode.Timed;
            var lang = GameLanguage.Turkish;
            var mode = WordChainMode.Timed;
            Assert.That(state.Record(lang, mode, 0, 1), Is.False);
            Assert.That(state.Record(lang, mode, 18, 4), Is.True);
            Assert.That(state.Record(lang, mode, 17, 5), Is.True);
            Assert.That(state.Record(lang, mode, 18, 5), Is.False);
            state = SaveSerializer.Deserialize(SaveSerializer.Serialize(save)).WordChain;
            Assert.That(state.LastMode, Is.EqualTo(mode));
            Assert.That((state.Best(lang, mode).Score, state.Best(lang, mode).Length), Is.EqualTo((18, 5)));
            Assert.That(state.Best(GameLanguage.English, mode).Score, Is.Zero);
            Assert.That(state.Best(lang, WordChainMode.Endless).Length, Is.Zero);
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
