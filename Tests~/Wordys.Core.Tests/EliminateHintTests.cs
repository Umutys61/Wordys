using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class EliminateHintTests
    {
        [Test]
        public void Pick_ReturnsThreeLettersNotInTarget()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var picked = EliminateHint.Pick("KALEM", GameLanguage.Turkish, new List<char>(), new Random(seed));
                Assert.That(picked.Count, Is.EqualTo(3));
                Assert.That(picked.Distinct().Count(), Is.EqualTo(3));
                Assert.That(picked, Has.None.AnyOf('K', 'A', 'L', 'E', 'M'));
                Assert.That(picked.All(c => LanguageInfo.IsInAlphabet(c, GameLanguage.Turkish)), Is.True);
            }
        }

        [Test]
        public void Pick_SkipsAlreadyAbsent()
        {
            var candidates = LanguageInfo.Alphabet(GameLanguage.Turkish).Where(c => !"KALEM".Contains(c)).ToList();
            var keep = new[] { candidates[3], candidates[7] };
            var absent = candidates.Except(keep).ToList();

            var picked = EliminateHint.Pick("KALEM", GameLanguage.Turkish, absent, new Random(1));
            Assert.That(picked, Is.EquivalentTo(keep));
        }

        [Test]
        public void Pick_NothingLeft_ReturnsEmpty()
        {
            var absent = LanguageInfo.Alphabet(GameLanguage.Turkish).Where(c => !"KALEM".Contains(c)).ToList();
            Assert.That(EliminateHint.Pick("KALEM", GameLanguage.Turkish, absent, new Random(1)), Is.Empty);
        }

        [Test]
        public void Pick_English_UsesEnglishAlphabet()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var picked = EliminateHint.Pick("APPLE", GameLanguage.English, new List<char>(), new Random(seed));
                Assert.That(picked, Has.None.AnyOf('Ç', 'Ğ', 'İ', 'Ö', 'Ş', 'Ü', 'A', 'P', 'L', 'E'));
            }
        }
    }
}
