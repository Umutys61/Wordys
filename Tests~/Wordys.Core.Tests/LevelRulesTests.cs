using System;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class LevelRulesTests
    {
        [TestCase(1, 4)]
        [TestCase(30, 4)]
        [TestCase(31, 5)]
        [TestCase(100, 5)]
        public void Get_Bands(int level, int expectedLength)
        {
            Assert.That(LevelRules.Get(level).WordLength, Is.EqualTo(expectedLength));
        }

        [Test]
        public void Get_MixedBands_OnlyAllowedLengths()
        {
            var mid = Enumerable.Range(101, 150).Select(l => LevelRules.Get(l).WordLength).ToList();
            Assert.That(mid, Is.All.AnyOf(4, 5, 6));
            Assert.That(mid, Has.Some.EqualTo(6));

            var late = Enumerable.Range(251, 350).Select(l => LevelRules.Get(l).WordLength).ToList();
            Assert.That(late, Is.All.AnyOf(4, 5, 6, 7));
            Assert.That(late, Has.Some.EqualTo(7));
        }

        [Test]
        public void Get_IsDeterministic()
        {
            Assert.That(LevelRules.Get(377).WordLength, Is.EqualTo(LevelRules.Get(377).WordLength));
        }

        [Test]
        public void Get_HardEveryTenth()
        {
            Assert.That(LevelRules.Get(10).IsHard, Is.True);
            Assert.That(LevelRules.Get(10).MaxGuesses, Is.EqualTo(5));
            Assert.That(LevelRules.Get(11).IsHard, Is.False);
            Assert.That(LevelRules.Get(11).MaxGuesses, Is.EqualTo(6));
        }

        [TestCase(1, 1, 1)]
        [TestCase(25, 1, 25)]
        [TestCase(26, 2, 1)]
        public void Get_Chapters(int level, int chapter, int inChapter)
        {
            var spec = LevelRules.Get(level);
            Assert.That(spec.Chapter, Is.EqualTo(chapter));
            Assert.That(spec.LevelInChapter, Is.EqualTo(inChapter));
        }

        [TestCase(1, new[] { 4, 5 })]
        [TestCase(100, new[] { 4, 5 })]
        [TestCase(101, new[] { 4, 5, 6 })]
        [TestCase(250, new[] { 4, 5, 6 })]
        [TestCase(251, new[] { 4, 5, 6, 7 })]
        public void UnlockedLengths(int highest, int[] expected)
        {
            Assert.That(LevelRules.UnlockedLengths(highest), Is.EqualTo(expected));
        }

        [Test]
        public void Get_LevelBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelRules.Get(0));
        }
    }
}
