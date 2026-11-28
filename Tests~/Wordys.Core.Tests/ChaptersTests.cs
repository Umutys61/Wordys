using System.Collections.Generic;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class ChaptersTests
    {
        [Test]
        public void FirstChapter_HasName()
        {
            var c = Chapters.Get(1);
            Assert.That(c.Number, Is.EqualTo(1));
            Assert.That(c.NameTr, Is.EqualTo("İlk Harfler"));
            Assert.That(c.NameEn, Is.EqualTo("First Letters"));
            Assert.That(c.Name(GameLanguage.English), Is.EqualTo("First Letters"));
        }

        [Test]
        public void OrmanChestChapter_IsForestPath() =>
            Assert.That(Chapters.Get(Chests.OrmanChapter).NameTr, Is.EqualTo("Orman Yolu"));

        [Test]
        public void NamesRepeatWithRomanNumerals()
        {
            Assert.That(Chapters.Get(Chapters.Count + 1).NameTr, Is.EqualTo("İlk Harfler II"));
            Assert.That(Chapters.Get(Chapters.Count * 2 + 4).NameEn, Is.EqualTo("Forest Path III"));
            Assert.That(Chapters.Get(Chapters.Count + 1).Color, Is.EqualTo(Chapters.Get(1).Color));
        }

        [Test]
        public void EndlessChapters_StillGetAName() =>
            Assert.That(Chapters.Get(Chapters.Count * 15 + 1).NameEn, Is.EqualTo("First Letters 16"));

        [Test]
        public void BelowOne_ClampsToFirst() => Assert.That(Chapters.Get(0).Number, Is.EqualTo(1));

        [Test]
        public void EveryChapterInOneRound_IsDistinct_AndHasAColour()
        {
            var tr = new HashSet<string>();
            var en = new HashSet<string>();
            for (int i = 1; i <= Chapters.Count; i++)
            {
                var c = Chapters.Get(i);
                Assert.That(tr.Add(c.NameTr) && en.Add(c.NameEn), Is.True, $"duplicate name at chapter {i}");
                Assert.That(c.Color, Does.Match("^#[0-9A-F]{6}$"));
            }
        }
    }
}
