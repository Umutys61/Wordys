using System.Collections.Generic;
using System;
using System.IO;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class SaveSerializerTests
    {
        [Test]
        public void FreePlayRound_RestoresByLanguageAndLengthAndKeepsOldStats()
        {
            var data = SaveSerializer.Deserialize(@"{""FreePlay"":{""tr"":{""4"":{""Wins"":3,""Played"":4}}}}");
            var round = data.FreePlayStats(GameLanguage.Turkish, 4);
            Assert.That(round.CurrentWord, Is.Null);
            Assert.That(round.Wins, Is.EqualTo(3));

            round.CurrentWord = "MASA";
            round.CurrentGuesses.Add("KALE");
            round.Hints.Used = true;
            round.Hints.RevealedColumns.Add(2);
            data.FreePlayStats(GameLanguage.Turkish, 5).CurrentWord = "KALEM";
            data.FreePlayStats(GameLanguage.English, 4).CurrentWord = "BOOK";

            data = SaveSerializer.Deserialize(SaveSerializer.Serialize(data));
            round = data.FreePlayStats(GameLanguage.Turkish, 4);
            Assert.That(round.CurrentWord, Is.EqualTo("MASA"));
            Assert.That(round.CurrentGuesses, Is.EqualTo(new[] { "KALE" }));
            Assert.That(round.Hints.Used && round.Hints.RevealedColumns.Contains(2), Is.True);

            round.ClearRound();
            Assert.That(round.CurrentWord, Is.Null);
            Assert.That(round.CurrentGuesses, Is.Empty);
            Assert.That(round.Hints.Used, Is.False);
            Assert.That(round.Wins, Is.EqualTo(3));
            Assert.That(data.FreePlayStats(GameLanguage.Turkish, 5).CurrentWord, Is.EqualTo("KALEM"));
            Assert.That(data.FreePlayStats(GameLanguage.English, 4).CurrentWord, Is.EqualTo("BOOK"));
        }

        [Test]
        public void SaveFile_UnreadablePrimaryCannotBeOverwrittenEvenAfterUnlock()
        {
            InSaveDirectory(path =>
            {
                string valid = SaveSerializer.Serialize(new SaveData { Coins = 500 });
                File.WriteAllText(path, valid);
                File.WriteAllText(path + ".bak", SaveSerializer.Serialize(new SaveData { Coins = 450 }));
                var file = new SaveFile(path);
                using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    Assert.That(file.Load().Coins, Is.EqualTo(450));
                Assert.That(file.WritesBlocked, Is.True);
                Assert.Throws<InvalidOperationException>(() => file.Write(new SaveData(), true));
                Assert.That(File.ReadAllText(path), Is.EqualTo(valid));
                Assert.That(new SaveFile(path).Load().Coins, Is.EqualTo(500));
            });
        }

        [Test]
        public void SaveFile_CorruptPrimaryRestoresBackupWithoutReplacingItWithCorruption()
        {
            InSaveDirectory(path =>
            {
                var file = new SaveFile(path);
                Assert.That(file.Load(), Is.Null);
                file.Write(new SaveData { Coins = 150 }, true);
                file.Write(new SaveData { Coins = 200 }, true);
                file.Write(new SaveData { Coins = 300 }, true);
                File.WriteAllText(path, "{");

                var recovered = new SaveFile(path);
                var data = recovered.Load();
                Assert.That(recovered.RecoveredBackup, Is.True);
                Assert.That(recovered.WritesBlocked, Is.False);
                Assert.That(data.Coins, Is.EqualTo(200));
                recovered.Write(data, true);
                Assert.That(File.ReadAllText(path + ".corrupt"), Is.EqualTo("{"));
                Assert.That(SaveSerializer.Deserialize(File.ReadAllText(path + ".bak")).Coins, Is.EqualTo(200));
                Assert.That(new SaveFile(path).Load().Coins, Is.EqualTo(200));
            });
        }

        [Test]
        public void SaveFile_CorruptPrimaryWithoutBackup_StartsOverAndKeepsCorruptCopy()
        {
            InSaveDirectory(path =>
            {
                File.WriteAllText(path, "{");
                var file = new SaveFile(path);
                Assert.That(file.Load(), Is.Null);
                Assert.That(file.WritesBlocked, Is.False);
                Assert.That(file.DiscardedCorrupt, Is.True);
                file.Write(new SaveData { Coins = 70 }, true);
                Assert.That(new SaveFile(path).Load().Coins, Is.EqualTo(70));
                Assert.That(File.ReadAllText(path + ".corrupt"), Is.EqualTo("{"));
            });
        }

        private static void InSaveDirectory(Action<string> run)
        {
            var directory = Directory.CreateTempSubdirectory("wordys-save-");
            string path = Path.Combine(directory.FullName, "save.json");
            try
            {
                run(path);
            }
            finally
            {
                foreach (var file in directory.EnumerateFiles())
                    file.Delete();
                directory.Delete();
            }
        }

        [Test]
        public void RoundTrip_PreservesEverything()
        {
            var d = new SaveData { Coins = 1240, HintTokens = 3, AdsRemoved = true };
            var tr = d.Journey(GameLanguage.Turkish);
            tr.Level = 37; tr.HighestLevel = 37; tr.Streak = 5; tr.CurrentWord = "KALEM";
            tr.UsedWords[4] = new List<string> { "KEDİ", "MASA" };
            tr.GuessDistribution[2] = 7;
            var en = d.Journey(GameLanguage.English);
            en.Level = 3; en.CurrentWord = "BOOK";
            d.FreePlayStats(GameLanguage.Turkish, 5).Wins = 4;
            d.DailyFor(GameLanguage.English).LastPlayedDay = 12;
            d.Login.LastClaimDate = "2026-12-10"; d.Login.LastClaimedDay = 3;
            d.Ads.LevelsSinceInterstitial = 2;
            d.Themes.Owned.Add("orman"); d.Themes.Selected = "orman";
            d.Settings.Language = GameLanguage.English; d.Settings.Haptics = false;

            var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));

            Assert.That(back.Coins, Is.EqualTo(1240));
            Assert.That(back.HintTokens, Is.EqualTo(3));
            Assert.That(back.AdsRemoved, Is.True);
            var btr = back.Journey(GameLanguage.Turkish);
            Assert.That(btr.Level, Is.EqualTo(37));
            Assert.That(btr.Streak, Is.EqualTo(5));
            Assert.That(btr.CurrentWord, Is.EqualTo("KALEM"));
            Assert.That(btr.UsedWords[4], Is.EqualTo(new[] { "KEDİ", "MASA" }));
            Assert.That(btr.GuessDistribution[2], Is.EqualTo(7));
            Assert.That(back.Journey(GameLanguage.English).CurrentWord, Is.EqualTo("BOOK"));
            Assert.That(back.FreePlayStats(GameLanguage.Turkish, 5).Wins, Is.EqualTo(4));
            Assert.That(back.DailyFor(GameLanguage.English).LastPlayedDay, Is.EqualTo(12));
            Assert.That(back.Login.LastClaimedDay, Is.EqualTo(3));
            Assert.That(back.Ads.LevelsSinceInterstitial, Is.EqualTo(2));
            Assert.That(back.Themes.Owned, Is.EqualTo(new[] { "klasik", "orman" }));
            Assert.That(back.Themes.Selected, Is.EqualTo("orman"));
            Assert.That(back.Settings.Language, Is.EqualTo(GameLanguage.English));
            Assert.That(back.Settings.Haptics, Is.False);
        }

        [Test]
        public void Journeys_AreIndependentPerLanguage()
        {
            var d = new SaveData();
            d.Journey(GameLanguage.Turkish).Level = 5;
            Assert.That(d.Journey(GameLanguage.English).Level, Is.EqualTo(1));
        }

        [Test]
        public void RoundHints_PersistAcrossReloadAndResetAtEndOfRound()
        {
            var data = new SaveData();
            var journey = data.Journey(GameLanguage.Turkish);
            journey.CurrentGuesses.Add("KALE");
            journey.Hints.Used = true;
            journey.Hints.RevealedColumns.Add(2);
            var daily = data.DailyFor(GameLanguage.English);
            daily.Hints.Used = true;
            daily.Hints.EliminatedLetters = "QXZ";

            var reloaded = SaveSerializer.Deserialize(SaveSerializer.Serialize(data));
            journey = reloaded.Journey(GameLanguage.Turkish);
            daily = reloaded.DailyFor(GameLanguage.English);
            Assert.That(journey.CurrentGuesses, Is.EqualTo(new[] { "KALE" }));
            Assert.That(journey.Hints.RevealedColumns, Is.EqualTo(new[] { 2 }));
            Assert.That(daily.Hints.EliminatedLetters, Is.EqualTo("QXZ"));
            Assert.That(journey.Hints.Used && daily.Hints.Used, Is.True);

            JourneyProgress.ApplyLoss(reloaded, GameLanguage.Turkish, LevelRules.Get(1), "MASA");
            DailyProgress.ApplyResult(daily, 1, true, 1, new[] { "BRICK" });
            Assert.That(journey.Hints.Used || daily.Hints.Used, Is.False);
            Assert.That(journey.Hints.RevealedColumns, Is.Empty);
            Assert.That(daily.Hints.EliminatedLetters, Is.Empty);
        }

        [TestCase("{not json")]
        [TestCase("")]
        [TestCase(null)]
        public void Deserialize_Garbage_ReturnsNull(string text)
        {
            Assert.That(SaveSerializer.Deserialize(text), Is.Null);
        }

        [Test]
        public void Deserialize_FutureVersion_StillReadsKnownFields()
        {
            var d = SaveSerializer.Deserialize("{\"Version\":3,\"Coins\":40,\"NewThing\":1}");
            Assert.That(d, Is.Not.Null);
            Assert.That(d.Coins, Is.EqualTo(40));
        }

        [Test]
        public void Deserialize_NullSections_AreRestored()
        {
            var d = SaveSerializer.Deserialize("{\"Coins\":5,\"Themes\":null,\"Login\":null,\"Ads\":null,\"Settings\":null,\"Journeys\":null,\"FreePlay\":null,\"Daily\":null}");
            Assert.That(d.Coins, Is.EqualTo(5));
            Assert.That(d.Themes.Owned, Does.Contain("klasik"));
            Assert.That(d.Login, Is.Not.Null);
            Assert.That(d.Ads, Is.Not.Null);
            Assert.That(d.Settings, Is.Not.Null);
            Assert.That(d.Journey(GameLanguage.Turkish).Level, Is.EqualTo(1));
            Assert.That(d.FreePlayStats(GameLanguage.Turkish, 4), Is.Not.Null);
            Assert.That(d.DailyFor(GameLanguage.Turkish), Is.Not.Null);
        }

        [Test]
        public void Deserialize_DeepDamage_IsRepaired()
        {
            var d = SaveSerializer.Deserialize(@"{
              ""Journeys"": { ""tr"": { ""Level"": 0, ""HighestLevel"": -3, ""UsedWords"": null, ""CurrentGuesses"": null, ""GuessDistribution"": [1,2] },
                              ""en"": null },
              ""FreePlay"": { ""tr"": { ""4"": null }, ""en"": null },
              ""Daily"": { ""tr"": { ""LastGuesses"": null, ""InProgressGuesses"": null, ""GuessDistribution"": null } }
            }");

            var tr = d.Journey(GameLanguage.Turkish);
            Assert.That(tr.Level, Is.EqualTo(1));
            Assert.That(tr.HighestLevel, Is.EqualTo(1));
            Assert.That(tr.Used(4), Is.Empty);
            Assert.That(tr.CurrentGuesses, Is.Empty);
            Assert.That(tr.GuessDistribution.Length, Is.EqualTo(7));
            Assert.That(tr.GuessDistribution[1], Is.EqualTo(2), "known values are kept");
            Assert.That(d.Journey(GameLanguage.English).Level, Is.EqualTo(1));
            Assert.That(d.FreePlayStats(GameLanguage.Turkish, 4).GuessDistribution.Length, Is.EqualTo(6));
            Assert.That(d.FreePlayStats(GameLanguage.English, 5), Is.Not.Null);
            var daily = d.DailyFor(GameLanguage.Turkish);
            Assert.That(daily.LastGuesses, Is.Empty);
            Assert.That(daily.InProgressGuesses, Is.Empty);
            Assert.That(daily.GuessDistribution.Length, Is.EqualTo(6));
        }

        [Test]
        public void Deserialize_LegacySixGuessCountsRemainInTheirOriginalSlots()
        {
            var data = SaveSerializer.Deserialize(@"{""Journeys"":{""tr"":{""GuessDistribution"":[1,2,3,4,5,6]}}}");
            var journey = data.Journey(GameLanguage.Turkish);
            Assert.That(journey.GuessDistribution, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 0 }));

            JourneyProgress.RecordWin(journey, 7);
            var reloaded = SaveSerializer.Deserialize(SaveSerializer.Serialize(data));
            Assert.That(reloaded.Journey(GameLanguage.Turkish).GuessDistribution, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 1 }));
        }

        [Test]
        public void Repair_HighestLevelNeverBelowLevel()
        {
            var d = SaveSerializer.Deserialize(@"{ ""Journeys"": { ""tr"": { ""Level"": 40, ""HighestLevel"": 12 } } }");
            Assert.That(d.Journey(GameLanguage.Turkish).HighestLevel, Is.EqualTo(40));
        }

        [Test]
        public void Defaults_NewSave()
        {
            var d = new SaveData();
            Assert.That(d.Themes.Owned, Is.EqualTo(new[] { "klasik" }));
            Assert.That(d.Themes.Selected, Is.EqualTo("klasik"));
            Assert.That(d.Coins, Is.EqualTo(0));
        }

        [Test]
        public void Deserialize_OwnedThemes_DoNotDuplicateDefault()
        {
            var d = new SaveData();
            var back = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
            Assert.That(back.Themes.Owned, Is.EqualTo(new[] { "klasik" }));
        }
    }
}
