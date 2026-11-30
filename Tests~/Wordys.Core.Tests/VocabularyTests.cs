using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    /// <summary>Sözlüğüm: the list of solved words (1.0 Sprint 2, D).</summary>
    public class VocabularyTests
    {
        [Test]
        public void Add_KeepsEachWordOnceInUpperCase()
        {
            var d = new SaveData();
            Assert.That(Vocabulary.Add(d, GameLanguage.Turkish, "kitap"), Is.True);
            Assert.That(Vocabulary.Add(d, GameLanguage.Turkish, "KİTAP"), Is.False);
            Assert.That(Vocabulary.Add(d, GameLanguage.Turkish, " "), Is.False);
            Assert.That(Vocabulary.Add(d, GameLanguage.English, "kitap"), Is.True, "languages are separate");

            Assert.That(d.FoundWords["tr"], Is.EqualTo(new[] { "KİTAP" }));
            Assert.That(Vocabulary.Count(d, GameLanguage.English), Is.EqualTo(1));
        }

        [Test]
        public void Search_ListsNewestFirstAndFiltersInTheLanguagesOwnCase()
        {
            var d = new SaveData();
            foreach (var w in new[] { "ISLAK", "İRADE", "BALIK", "KİLİM" })
                Vocabulary.Add(d, GameLanguage.Turkish, w);

            Assert.That(Vocabulary.Search(d, GameLanguage.Turkish, null), Is.EqualTo(new[] { "KİLİM", "BALIK", "İRADE", "ISLAK" }));
            Assert.That(Vocabulary.Search(d, GameLanguage.Turkish, "ı"), Is.EqualTo(new[] { "BALIK", "ISLAK" }));
            Assert.That(Vocabulary.Search(d, GameLanguage.Turkish, " il "), Is.EqualTo(new[] { "KİLİM" }));
            Assert.That(Vocabulary.Search(d, GameLanguage.English, "a"), Is.Empty);
        }

        [Test]
        public void Repair_SeedsSolvedDailyWordsFromAnOlderSaveOnce()
        {
            var d = new SaveData();
            var daily = d.DailyFor(GameLanguage.Turkish);
            daily.Archive[3] = new DailyArchiveRound { Word = "ELMAS", Won = true };
            daily.Archive[1] = new DailyArchiveRound { Word = "KAYIK", Won = true };
            daily.Archive[2] = new DailyArchiveRound { Word = "PERDE", Won = false };
            daily.LastWord = "DOLAP";
            daily.LastWon = true;

            d.Repair();
            Assert.That(d.FoundWords["tr"], Is.EqualTo(new[] { "KAYIK", "ELMAS", "DOLAP" }));

            d.FoundWords["tr"].Clear();
            d.Repair();
            Assert.That(d.FoundWords["tr"], Is.Empty, "seeding happens only once");
        }

        [Test]
        public void SaveRoundTrip_KeepsFoundWords()
        {
            var d = new SaveData();
            Vocabulary.Add(d, GameLanguage.English, "crane");
            var loaded = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
            Assert.That(loaded.FoundWords["en"], Is.EqualTo(new[] { "CRANE" }));
        }
    }
}
