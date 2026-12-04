using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Wordys.Core.Tests
{
    public class WordChainTests
    {
        private static ILookup<char, string> ByFirstLetter(IEnumerable<string> words) => words.ToLookup(word => word[0]);

        [Test]
        public void TurkishChainUsesDottedAndDotlessLettersAndCompletesAtFive()
        {
            var dictionary = new HashSet<string> { "KAPI", "IRMAK", "KEDİ", "İNCİ", "İPEK" };
            var round = new WordChainRound(GameLanguage.Turkish, "KAPI", ByFirstLetter(dictionary));

            Assert.That(round.NextLetter, Is.EqualTo('I'));
            Assert.That(round.TryAdd("inci"), Is.EqualTo(WordChainMove.WrongLetter));
            Assert.That(round.TryAdd("ırxq"), Is.EqualTo(WordChainMove.UnknownWord));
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
            var words = new[] { "CART", "TREE", "EAST", "TIDE", "ECHO", "OPEN", "NEXT" };
            var round = new WordChainRound(GameLanguage.English, "CART", ByFirstLetter(words), WordChainMode.Timed);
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
        public void EndlessCostsLivesForUnknownOrRepeatedWords()
        {
            var words = new[] { "KARA", "ARPA", "AKMA" };
            var round = new WordChainRound(GameLanguage.Turkish, "KARA", ByFirstLetter(words), WordChainMode.Endless);
            round.Advance(1000);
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

        [TestCase(GameLanguage.Turkish, "DANS", "SU", "ULUSLARARASI")]
        [TestCase(GameLanguage.English, "KNEE", "EX", "XYLOPHONE")]
        // RAY / TIP: real words that Zemberek also lists as abbreviations; they used to be dropped.
        [TestCase(GameLanguage.Turkish, "KAR", "RAY", "YARDIMSEVER")]
        [TestCase(GameLanguage.Turkish, "SAAT", "TIP", "PEYGAMBER")]
        public void ShippedDictionaryAcceptsShortAndLongPlayerWords(GameLanguage language, string starter, string shortWord, string longWord)
        {
            string path = Path.Combine(TestContext.CurrentContext.TestDirectory, "ChainAnswers", LanguageInfo.Code(language), "chain_extra.txt");
            var words = WordListParser.Parse(File.ReadAllText(path), language).Words;
            var round = new WordChainRound(language, starter, ByFirstLetter(words));

            Assert.That(round.TryAdd(longWord), Is.EqualTo(WordChainMove.WrongLetter));
            Assert.That(round.TryAdd(shortWord), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.TryAdd(longWord), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.Words, Is.EqualTo(new[] { starter, shortWord, longWord }));
        }

        [Test]
        public void AValidWordWithNoContinuationEndsClassicWithoutCompletionReward()
        {
            var round = new WordChainRound(GameLanguage.Turkish, "SAN", ByFirstLetter(new[] { "NE", "EN" }));
            Assert.That(round.TryAdd("NE"), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.TryAdd("EN"), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.Blocked && round.Complete, Is.True);
            Assert.That(round.Lives, Is.EqualTo(3));
            var save = new SaveData();
            Assert.That(WordChainState.Settle(save, round, GameLanguage.Turkish, 1, DailyWord.Epoch).Coins, Is.Zero);
            Assert.That(save.WordChain.CompletedChains, Is.Zero);
        }

        [TestCase(WordChainMode.Classic)]
        [TestCase(WordChainMode.Timed)]
        [TestCase(WordChainMode.Endless)]
        [TestCase(WordChainMode.Daily)]
        [TestCase(WordChainMode.Versus)]
        public void AWordEndingOnALetterNothingStartsWithIsRejectedWithoutPenalty(WordChainMode mode)
        {
            var words = new[] { "KARA", "ADAĞ", "ARPA", "AKMA" };
            var round = new WordChainRound(GameLanguage.Turkish, "KARA", ByFirstLetter(words), mode,
                computerAnswers: ByFirstLetter(words));
            float seconds = round.Seconds;
            Assert.That(round.TryAdd("adağ"), Is.EqualTo(WordChainMove.DeadEnding));
            Assert.That(round.Complete, Is.False);
            Assert.That((round.Lives, round.Score, round.Seconds, round.Words.Count), Is.EqualTo((3, 0, seconds, 1)));
            Assert.That(round.TryAdd("arpa"), Is.EqualTo(WordChainMove.Added));
        }

        [Test]
        public void VersusRejectsAnEndingTheComputerCanNeverAnswerButOtherModesAllowIt()
        {
            var answers = ByFirstLetter(new[] { "CART", "TIDE", "ECHO" });
            var dictionary = ByFirstLetter(new[] { "CART", "TAX", "XYLEM", "TIDE", "ECHO", "MAT" });
            var versus = new WordChainRound(GameLanguage.English, "CART", dictionary, WordChainMode.Versus, computerAnswers: answers);
            Assert.That(versus.TryAdd("TAX"), Is.EqualTo(WordChainMove.DeadEnding));
            Assert.That(versus.ComputerTurn, Is.False);
            var timed = new WordChainRound(GameLanguage.English, "CART", dictionary, WordChainMode.Timed, computerAnswers: answers);
            Assert.That(timed.TryAdd("TAX"), Is.EqualTo(WordChainMove.Added));
        }

        [Test]
        public void TheComputerAndTheHintNeverOfferADeadEnding()
        {
            var answers = ByFirstLetter(new[] { "EĞ", "ECHO", "OĞ", "OPEN", "NE" });
            var dictionary = ByFirstLetter(new[] { "SAKE", "EĞ", "ECHO", "OĞ", "OPEN", "NE" });
            for (int seed = 0; seed < 20; seed++)
            {
                var round = new WordChainRound(GameLanguage.Turkish, "SAKE", dictionary, WordChainMode.Versus, computerAnswers: answers);
                Assert.That(round.HintWord(answers), Is.EqualTo("ECHO"));
                Assert.That(round.TryAdd("ECHO"), Is.EqualTo(WordChainMove.Added));
                Assert.That(round.PlayComputer(answers, new Random(seed)), Is.EqualTo("OPEN"));
            }
        }

        [Test]
        public void AOneLetterWordCanBeHintedAndPlayed()
        {
            string path = Path.Combine(TestContext.CurrentContext.TestDirectory, "ChainAnswers", "en", "chain_extra.txt");
            var words = WordListParser.Parse(File.ReadAllText(path), GameLanguage.English).Words;
            var round = new WordChainRound(GameLanguage.English, "AREA", ByFirstLetter(words));
            Assert.That(round.HintWord(ByFirstLetter(Array.Empty<string>())), Is.EqualTo("A"));
            Assert.That(round.TryAdd("a"), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.TryAdd("A"), Is.EqualTo(WordChainMove.Repeated));
        }

        [Test]
        public void VersusComputerLosesWhenOnlyThePlayerDictionaryHasAReply()
        {
            var curated = ByFirstLetter(new[] { "CART", "TIDE", "ECHO", "OAT" });
            var dictionary = ByFirstLetter(new[] { "CART", "TIDE", "ECHO", "OAT", "TOMATO" });
            var round = new WordChainRound(GameLanguage.English, "CART", dictionary, WordChainMode.Versus, computerAnswers: curated);
            Assert.That(round.TryAdd("TIDE"), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.PlayComputer(curated, new Random(1)), Is.EqualTo("ECHO"));
            Assert.That(round.WonVersus, Is.False);
            Assert.That(round.TryAdd("OAT"), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.PlayComputer(curated, new Random(1)), Is.Null);
            Assert.That(round.WonVersus, Is.True);
            Assert.That(round.Complete, Is.True);
            Assert.That(WordChainState.Settle(new SaveData(), round, GameLanguage.English, 1, DailyWord.Epoch).Coins,
                Is.EqualTo(25));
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
        public void ComputerUsesEveryLengthAndFavoursCommonWords()
        {
            // 50 words per length 4..7, all K...A, most common first within each length (as in the answer files).
            var pool = new List<string>();
            for (int length = 4; length <= 7; length++)
                for (int i = 0; i < 50; i++)
                    pool.Add("K" + (char)('B' + i / 25) + (char)('B' + i % 25) + new string('O', length - 4) + "A");
            Assert.That(pool.Distinct().Count(), Is.EqualTo(200));
            var answers = pool.ToLookup(word => word[0]);
            var dictionary = pool.Concat(new[] { "SAAT", "TEK", "ASK" }).ToLookup(word => word[0]);
            var scoring = new WordChainScoring(pool);
            var lengths = new Dictionary<int, int>();
            int firstHalf = 0, secondHalf = 0;
            var picked = new HashSet<string>();
            for (int seed = 0; seed < 2000; seed++)
            {
                var round = new WordChainRound(GameLanguage.English, "SAAT", dictionary, WordChainMode.Versus, scoring);
                Assert.That(round.TryAdd("TEK"), Is.EqualTo(WordChainMove.Added));
                string pick = round.PlayComputer(answers, new Random(seed));
                lengths[pick.Length] = lengths.TryGetValue(pick.Length, out int n) ? n + 1 : 1;
                int rank = pool.IndexOf(pick) % 50;
                if (rank < 25) firstHalf++; else secondHalf++;
                picked.Add(pick);
            }
            Assert.That(lengths.Keys, Is.EquivalentTo(new[] { 4, 5, 6, 7 }));
            Assert.That(lengths.Values.Min(), Is.GreaterThan(2000 * 0.15));
            Assert.That(firstHalf, Is.GreaterThan(secondHalf));
            Assert.That(picked.Count, Is.GreaterThan(100));
        }

        [Test]
        public void ComputerSkipsUsedWordsAndWinsOrLosesOnTheCorrectTurn()
        {
            var words = new[] { "CART", "TACO", "OATH", "HOME", "ECHO", "ONCE", "OTTER", "ROAD" };
            var answers = words.ToLookup(word => word[0]);
            var scoring = new WordChainScoring(words);
            string Run(int seed)
            {
                var round = new WordChainRound(GameLanguage.English, "CART", answers, WordChainMode.Versus, scoring);
                round.Advance(14);
                Assert.That(round.TryAdd("TACO"), Is.EqualTo(WordChainMove.Added));
                round.Advance(20);
                Assert.That(round.Seconds, Is.EqualTo(1));
                Assert.That(round.TryAdd("OATH"), Is.EqualTo(WordChainMove.Complete));
                var pick = round.PlayComputer(answers, new Random(seed));
                Assert.That(pick, Is.AnyOf("OATH", "ONCE", "OTTER"));
                Assert.That(round.Seconds, Is.EqualTo(15));
                Assert.That(round.PlayerLinks, Is.EqualTo(1));
                round.Advance(15);
                Assert.That(round.Complete, Is.True);
                Assert.That(round.WonVersus, Is.False);
                return pick;
            }
            Assert.That(Run(123), Is.EqualTo(Run(123)));

            var loop = new[] { "CART", "TARC" };
            var won = new WordChainRound(GameLanguage.English, "CART", ByFirstLetter(loop), WordChainMode.Versus);
            won.TryAdd("TARC");
            Assert.That(won.PlayComputer(loop.ToLookup(word => word[0]), new Random(1)), Is.Null);
            Assert.That(won.WonVersus && won.Complete, Is.True);

            var lost = new WordChainRound(GameLanguage.English, "CART", ByFirstLetter(loop), WordChainMode.Versus);
            for (int i = 0; i < 3; i++)
                Assert.That(lost.TryAdd("TAAA"), Is.EqualTo(WordChainMove.UnknownWord));
            Assert.That(lost.Complete, Is.True);
            Assert.That(lost.WonVersus, Is.False);
        }

        [TestCase(WordChainMode.Timed)]
        [TestCase(WordChainMode.Endless)]
        public void HighScoresPayAtMostFortyCoins(WordChainMode mode)
        {
            var words = Enumerable.Range(0, 40)
                .Select(i => $"AAA{(char)('A' + i / 26)}{(char)('A' + i % 26)}AA").ToHashSet();
            var round = new WordChainRound(GameLanguage.English, "AREA", ByFirstLetter(words), mode);
            foreach (string word in words)
                Assert.That(round.TryAdd(word), Is.EqualTo(WordChainMove.Added));
            Assert.That(round.Score, Is.GreaterThan(400));
            var save = new SaveData();
            int startingCoins = save.Coins;
            Assert.That(WordChainState.Settle(save, round, GameLanguage.English, 1, DailyWord.Epoch).Coins,
                Is.EqualTo(40));
            Assert.That(save.Coins - startingCoins, Is.EqualTo(40));
        }

        [Test]
        public void DailyHasStableSeedAndASingleAttemptAcrossLanguagesAndReload()
        {
            var date = DailyWord.Epoch.AddDays(19);
            int day = DailyWord.DayNumber(date);
            var starters = new[] { "CART", "POND", "PLUM", "TIME", "RAFT" };
            Assert.That(WordChainState.DailyStarter(day, starters), Is.EqualTo("RAFT"));
            Assert.That(WordChainState.DailyStarter(DailyWord.DayNumber(DateTime.SpecifyKind(date.AddHours(12), DateTimeKind.Utc)), starters),
                Is.EqualTo(WordChainState.DailyStarter(day, starters)));
            var save = SaveSerializer.Deserialize("{\"WordChain\":null}");
            var english = new WordChainRound(GameLanguage.English, "RAFT", ByFirstLetter(new[] { "TREE", "EAST" }), WordChainMode.Daily);
            Assert.That(english.TryAdd("TREE"), Is.EqualTo(WordChainMove.Added));
            Assert.That(save.WordChain.StartDaily(day, english), Is.True);
            save = SaveSerializer.Deserialize(SaveSerializer.Serialize(save));
            Assert.That(save.WordChain.DailyLength, Is.EqualTo(1));
            Assert.That(save.WordChain.DailyScore, Is.EqualTo(english.Score));
            var turkish = new WordChainRound(GameLanguage.Turkish, "KAPI", ByFirstLetter(new[] { "IRMAK", "KART" }), WordChainMode.Daily);
            Assert.That(turkish.TryAdd("IRMAK"), Is.EqualTo(WordChainMove.Added));
            Assert.That(save.WordChain.StartDaily(day, turkish), Is.False);
            Assert.That(save.WordChain.StartDaily(day - 1, turkish), Is.False);
            Assert.That(save.WordChain.StartDaily(day + 1, turkish), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DailyWithoutAnAcceptedWordLeavesTheAttemptAvailable(bool timedOut)
        {
            var save = new SaveData();
            var dictionary = ByFirstLetter(new[] { "TREE", "EAST" });
            var round = new WordChainRound(GameLanguage.English, "CART", dictionary, WordChainMode.Daily);
            Assert.That(round.TryAdd("TOTO"), Is.EqualTo(WordChainMove.UnknownWord));
            Assert.That(save.WordChain.StartDaily(1, round), Is.False);
            if (timedOut)
                round.Advance(90);

            Assert.That(WordChainState.Settle(save, round, GameLanguage.English, 1, DailyWord.Epoch), Is.EqualTo((0, false, false)));
            Assert.That(save.WordChain.DailyDay, Is.Null);
            Assert.That(save.WordChain.CanStartDaily(1), Is.True);

            var retry = new WordChainRound(GameLanguage.English, "CART", dictionary, WordChainMode.Daily);
            Assert.That(retry.TryAdd("TREE"), Is.EqualTo(WordChainMove.Added));
            Assert.That(save.WordChain.StartDaily(1, retry), Is.True);
            Assert.That(WordChainState.Settle(save, retry, GameLanguage.English, 1, DailyWord.Epoch).Coins, Is.Zero);
            Assert.That(save.WordChain.CanStartDaily(1), Is.False);
        }

        [Test]
        public void RewardsCreditOnceRespectDailyCapAndCarryIntoQuestAndAchievements()
        {
            var now = DailyWord.Epoch;
            while (WeeklyQuests.WeekNumber(now) % 8 != 0)
                now = now.AddDays(1);
            int day = DailyWord.DayNumber(now);
            var save = new SaveData();
            int before = save.Coins;
            var words = ByFirstLetter(new[] { "CART", "TREE", "EAST", "TIDE", "ECHO", "OPEN", "OATH" });
            (int Coins, bool LimitReached, bool Record) Play(WordChainMode mode, DateTime date)
            {
                var round = new WordChainRound(GameLanguage.English, "CART", words, mode);
                if (mode == WordChainMode.Daily && !save.WordChain.CanStartDaily(day))
                    return default;
                foreach (string word in new[] { "TREE", "EAST", "TIDE", "ECHO" })
                {
                    round.TryAdd(word);
                    if (mode == WordChainMode.Daily && round.PlayerLinks == 1)
                        Assert.That(save.WordChain.StartDaily(day, round), Is.True);
                }
                round.Advance(120);
                var payout = WordChainState.Settle(save, round, GameLanguage.English, day, date);
                Assert.That(WordChainState.Settle(save, round, GameLanguage.English, day, date).Coins, Is.Zero);
                return payout;
            }
            Assert.That(Play(WordChainMode.Classic, now).Coins, Is.EqualTo(15));
            Assert.That(Play(WordChainMode.Timed, now).Coins, Is.EqualTo(1));
            Assert.That(Play(WordChainMode.Endless, now).Coins, Is.EqualTo(1));
            var versus = new WordChainRound(GameLanguage.English, "CART", ByFirstLetter(new[] { "CART", "TREE", "EAST" }), WordChainMode.Versus);
            versus.TryAdd("TREE");
            versus.PlayComputer(Array.Empty<string>().ToLookup(word => word[0]), new Random(2));
            Assert.That(WordChainState.Settle(save, versus, GameLanguage.English, day, now).Coins, Is.EqualTo(25));
            Assert.That(Play(WordChainMode.Daily, now).Coins, Is.EqualTo(30));
            Assert.That(Play(WordChainMode.Daily, now).Coins, Is.Zero);
            Assert.That(save.WordChain.DailyLength, Is.EqualTo(4));
            Assert.That(save.WordChain.DailyScore, Is.EqualTo(16));
            for (int i = 0; i < 3; i++)
                Assert.That(Play(WordChainMode.Classic, now).Coins, Is.EqualTo(15));
            Assert.That(Play(WordChainMode.Classic, now), Is.EqualTo((3, true, false)));
            save = SaveSerializer.Deserialize(SaveSerializer.Serialize(save));
            Assert.That(save.Coins - before, Is.EqualTo(120));
            Assert.That(Play(WordChainMode.Classic, now.AddDays(-1)).Coins, Is.Zero);
            Assert.That(Play(WordChainMode.Classic, now.AddDays(1)).Coins, Is.EqualTo(15));
            var quest = save.Quests.Entries.Single(entry => entry.Id == "chain_links");
            Assert.That(quest.Progress, Is.EqualTo(25));
            Assert.That(Achievements.IsUnlocked(save, Achievements.Get("chain_first")), Is.True);
            Assert.That(Achievements.IsUnlocked(save, Achievements.Get("chain_ten")), Is.False);
            Assert.That(Achievements.IsUnlocked(save, Achievements.Get("chain_versus")), Is.False);
            save.WordChain.LongestPlayerChain = 10;
            save.WordChain.VersusWins = 5;
            Assert.That(Achievements.IsUnlocked(save, Achievements.Get("chain_ten")), Is.True);
            Assert.That(Achievements.IsUnlocked(save, Achievements.Get("chain_versus")), Is.True);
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
