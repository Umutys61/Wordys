using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class GuessScorerTests
    {
        // C = Correct, W = WrongPlace, N = NotInWord
        [TestCase("KALEM", "KALEM", "CCCCC")]
        [TestCase("ARMUT", "KALEM", "WNWNN")]   // A and M exist elsewhere
        [TestCase("KAPAK", "KALEM", "CCNNN")]   // second A and K already used by exact matches
        [TestCase("AABBB", "XAAXX", "WCNNN")]   // target has two A's
        [TestCase("ELELE", "LEVEL", "WWWWN")]   // no exact match; two E and two L misplaced, third E extra
        public void Score_MatchesWordleRules(string guess, string target, string expected)
        {
            LetterState[] result = GuessScorer.Score(guess, target);

            string actual = new string(result.Select(ToCode).ToArray());
            Assert.That(actual, Is.EqualTo(expected));
        }

        private static char ToCode(LetterState s) => s switch
        {
            LetterState.Correct => 'C',
            LetterState.WrongPlace => 'W',
            LetterState.NotInWord => 'N',
            _ => '?'
        };
    }
}
