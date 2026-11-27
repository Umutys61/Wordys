using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class JourneyWordPickerTests
    {
        private static List<string> Words(int n) => Enumerable.Range(0, n).Select(i => $"W{i:D4}").ToList();

        [Test]
        public void Pick_ChoosesFromFirstTenUnused()
        {
            var list = Words(50);
            var picker = new JourneyWordPicker(list);
            var used = list.Take(5).ToList();

            for (int seed = 0; seed < 1000; seed++)
            {
                int index = list.IndexOf(picker.Pick(used, new Random(seed)));
                Assert.That(index, Is.InRange(5, 14));
            }
        }

        [Test]
        public void Pick_NeverReturnsUsedWhileUnusedExist()
        {
            var list = Words(12);
            var picker = new JourneyWordPicker(list);
            var used = list.Where((w, i) => i != 7).ToList(); // only W0007 unused

            for (int seed = 0; seed < 100; seed++)
                Assert.That(picker.Pick(used, new Random(seed)), Is.EqualTo("W0007"));
        }

        [Test]
        public void Pick_WhenPoolExhausted_ReturnsWordNotInRecent()
        {
            var list = Words(300);
            var picker = new JourneyWordPicker(list);
            var used = list.ToList(); // all used, in order
            var recent = new HashSet<string>(used.Skip(used.Count - 100));

            for (int seed = 0; seed < 500; seed++)
            {
                string word = picker.Pick(used, new Random(seed));
                Assert.That(list.IndexOf(word), Is.GreaterThanOrEqualTo(150), "must come from the hard half");
                Assert.That(recent.Contains(word), Is.False, "must avoid the last 100 used");
            }
        }

        [Test]
        public void Pick_SameSeed_SameWord()
        {
            var picker = new JourneyWordPicker(Words(40));
            var used = new List<string>();
            Assert.That(picker.Pick(used, new Random(42)), Is.EqualTo(picker.Pick(used, new Random(42))));
        }

        [Test]
        public void Pick_EmptyList_Throws()
        {
            var picker = new JourneyWordPicker(new List<string>());
            Assert.Throws<InvalidOperationException>(() => picker.Pick(new List<string>(), new Random(1)));
        }
    }
}
