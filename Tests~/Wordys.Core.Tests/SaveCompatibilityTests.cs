using System;
using System.IO;
using NUnit.Framework;

namespace Wordys.Core.Tests
{
    public class SaveCompatibilityTests
    {
        [Test]
        public void VersionOnePreservesProgressAndSeedsAchievements()
        {
            var save = Load("v1_eski");
            var journey = save.Journeys["tr"];
            var daily = save.Daily["tr"];
            Assert.Multiple(() =>
            {
                Assert.That(save.Coins, Is.EqualTo(275));
                Assert.That(save.HintTokens, Is.EqualTo(2));
                Assert.That(save.AdsRemoved, Is.True);
                Assert.That(journey.Level, Is.EqualTo(8));
                Assert.That(journey.HighestLevel, Is.EqualTo(8));
                Assert.That(journey.UsedWords[4], Is.EqualTo(new[] { "KALE" }));
                Assert.That(journey.CurrentWord, Is.EqualTo("KAYA"));
                AssertStats(journey, 9, 7, 2, 4, 0, 1, 4, 1, 1, 0, 0);
                AssertStats(daily, 3, 2, 2, 2, 0, 1, 0, 1, 0, 0);
                Assert.That(daily.LastPlayedDay, Is.EqualTo(311));
                Assert.That(daily.LastWon, Is.True);
                Assert.That(daily.LastGuesses, Is.EqualTo(new[] { "KAVUN", "KALEM" }));
                AssertStats(save.FreePlay["tr"][5], 4, 3, 1, 2, 0, 0, 3, 0, 0, 0);
                Assert.That(save.Themes.Owned, Is.EqualTo(new[] { "klasik", "gece" }));
                Assert.That(save.Themes.Selected, Is.EqualTo("gece"));
                Assert.That(save.Login.LastClaimedDay, Is.EqualTo(2));
                Assert.That(save.Settings.Language, Is.EqualTo(GameLanguage.Turkish));
                Assert.That(save.Settings.Sound, Is.False);
                Assert.That(save.Achievements.Seeded, Is.True);
                Assert.That(save.Achievements.WordsFound, Is.EqualTo(12));
            });
        }

        [Test]
        public void PreSprintVersionTwoPreservesPlayerData()
        {
            var save = Load("v2_sprint1_oncesi");
            var journey = save.Journeys["tr"];
            var daily = save.Daily["tr"];
            var free = save.FreePlay["tr"][5];
            var achievements = save.Achievements;
            Assert.Multiple(() =>
            {
                Assert.That(save.Coins, Is.EqualTo(1200));
                Assert.That(save.HintTokens, Is.EqualTo(4));
                Assert.That(save.AdsRemoved, Is.True);
                Assert.That(save.DeliveredPurchases, Is.EquivalentTo(new[] { "fixture-order-001" }));
                Assert.That(journey.Level, Is.EqualTo(40));
                Assert.That(journey.HighestLevel, Is.EqualTo(76));
                Assert.That((journey.HighestLevel - 1) / LevelRules.LevelsPerChapter, Is.EqualTo(3));
                Assert.That(journey.CurrentGuesses, Is.EqualTo(new[] { "KAYIT" }));
                Assert.That(journey.Hints.RevealedColumns, Is.EqualTo(new[] { 0 }));
                Assert.That(journey.ExtraGuessUsed, Is.True);
                AssertStats(journey, 84, 75, 4, 11, 1, 7, 26, 22, 12, 5, 2);
                Assert.That(daily.LastPlayedDay, Is.EqualTo(324));
                Assert.That(daily.LastWord, Is.EqualTo("KALEM"));
                Assert.That(daily.LastWon, Is.True);
                AssertStats(daily, 12, 10, 9, 9, 0, 3, 4, 2, 1, 0);
                Assert.That(daily.Archive.Keys, Is.EquivalentTo(new[] { 315, 316, 318, 320, 323, 324 }));
                Assert.That(daily.Archive[315].Won, Is.False);
                Assert.That(daily.Archive[316].Won, Is.True);
                Assert.That(daily.Archive[316].Guesses, Is.EqualTo(new[] { "SEFER", "SEPET" }));
                Assert.That(daily.Archive[323].Won, Is.Null);
                AssertStats(free, 12, 8, 3, 5, 0, 1, 3, 3, 1, 0);
                Assert.That(free.CurrentWord, Is.EqualTo("SEPET"));
                Assert.That(free.CurrentGuesses, Is.EqualTo(new[] { "SEFER" }));
                Assert.That(save.Themes.Owned, Is.EqualTo(new[] { "klasik", "gece" }));
                Assert.That(save.Themes.Selected, Is.EqualTo("gece"));
                Assert.That(achievements.WordsFound, Is.EqualTo(93));
                Assert.That(achievements.SolvedInOne, Is.EqualTo(1));
                Assert.That(achievements.SolvedInTwo, Is.EqualTo(11));
                Assert.That(achievements.HardLevelsWon, Is.EqualTo(7));
                Assert.That(achievements.NoHintWins, Is.EqualTo(67));
                Assert.That(achievements.Claimed, Is.EqualTo(new[] { "words_10" }));
                Assert.That(achievements.Announced, Is.EqualTo(new[] { "words_10", "words_50" }));
                Assert.That(daily.Shields, Is.Zero);
                Assert.That(save.StarterPackDelivered, Is.False);
                Assert.That(save.StarterOfferShown, Is.False);
                Assert.That(save.Quests.Entries, Is.Empty);
            });
        }

        [Test]
        public void OlderSaveUsesExistingProgressAndDefaultsNewRoundCounters()
        {
            var save = Load("v2_sprint1_oncesi");
            Assert.Multiple(() =>
            {
                Assert.That(Achievements.Progress(save, Achievements.Get("themes_5")), Is.EqualTo(2));
                Assert.That(Achievements.Progress(save, Achievements.Get("chapter_20")), Is.EqualTo(3));
                Assert.That(Achievements.Progress(save, Achievements.Get("free_25")), Is.EqualTo(8));
                Assert.That(Achievements.Progress(save, Achievements.Get("daily_30")), Is.EqualTo(12));
                Assert.That(Achievements.Progress(save, Achievements.Get("daily_streak_100")), Is.EqualTo(9));
                Assert.That(Achievements.Progress(save, Achievements.Get("streak_50")), Is.EqualTo(11));
                Assert.That(Achievements.Progress(save, Achievements.Get("solve_one_3")), Is.EqualTo(1));
                Assert.That(Achievements.Progress(save, Achievements.Get("hard_50")), Is.EqualTo(7));
                Assert.That(Achievements.Progress(save, Achievements.Get("no_hint_50")), Is.EqualTo(50));
                Assert.That(Achievements.Progress(save, Achievements.Get("words_1000")), Is.EqualTo(93));
                Assert.That(Achievements.Progress(save, Achievements.Get("chests_10")), Is.EqualTo(3));
                Assert.That(Achievements.Progress(save, Achievements.Get("vocab_500")), Is.EqualTo(3));
                Assert.That(Achievements.Progress(save, Achievements.Get("no_yellow")), Is.Zero);
                Assert.That(Achievements.Progress(save, Achievements.Get("clutch_10")), Is.Zero);
                Assert.That(Achievements.Progress(save, Achievements.Get("sharp_streak_10")), Is.Zero);
                Assert.That(Achievements.Progress(save, Achievements.Get("long_25")), Is.Zero);
            });
        }

        [Test]
        public void OlderCalendarAndCurrentWeeklyChestRemainRecognized()
        {
            var save = SaveSerializer.Deserialize(@"{
                ""Version"": 2,
                ""Login"": { ""LastClaimDate"": ""2026-12-07"", ""LastClaimedDay"": 7 },
                ""Quests"": { ""ChestClaimed"": true }
            }");
            Assert.That(Achievements.Progress(save, Achievements.Get("login_7")), Is.EqualTo(7));
            Assert.That(Achievements.Progress(save, Achievements.Get("weekly_all_1")), Is.EqualTo(1));

            LoginCalendar.Claim(save.Login, new DateTime(2026, 12, 8));
            Assert.That(Achievements.Progress(save, Achievements.Get("login_30")), Is.EqualTo(8));
            Assert.That(save.Repair().Achievements.WeeklyChests, Is.EqualTo(1));
        }

        [TestCase("v1_eski", true)]
        [TestCase("v2_sprint1_oncesi", true)]
        [TestCase("v2_yeni_oyuncu", false)]
        public void OnboardingDependsOnWhetherThePlayerHasPlayed(string fixture, bool alreadyPlayed)
        {
            var save = Load(fixture);
            Assert.Multiple(() =>
            {
                Assert.That(save.Onboarding.LanguageChosen, Is.EqualTo(alreadyPlayed));
                Assert.That(save.Onboarding.GuideDone, Is.EqualTo(alreadyPlayed));
                Assert.That(save.Onboarding.WelcomeGiven, Is.EqualTo(alreadyPlayed));
                Assert.That(Onboarding.ShouldGuide(save, 1), Is.EqualTo(!alreadyPlayed));
            });
        }

        [Test]
        public void FoundWordsSeedsOnlyUniqueDailyWinsInOrder()
        {
            var save = Load("v2_sprint1_oncesi");
            Assert.That(save.FoundWordsSeeded, Is.True);
            Assert.That(save.FoundWords["tr"], Is.EqualTo(new[] { "SEPET", "PAMUK", "KALEM" }));
        }

        [Test]
        public void VersionOneRecoversDailyWinFromTheFinalGuess()
        {
            var save = Load("v1_eski");
            Assert.That(Vocabulary.Search(save, GameLanguage.Turkish, null), Is.EqualTo(new[] { "KALEM" }));
        }

        [TestCase("v1_eski")]
        [TestCase("v2_sprint1_oncesi")]
        [TestCase("v2_yeni_oyuncu")]
        [TestCase("bozuk_alanlar")]
        public void RepairIsIdempotent(string fixture)
        {
            var save = Load(fixture);
            string canonical = SaveSerializer.Serialize(save);
            Assert.That(SaveSerializer.Serialize(save.Repair()), Is.EqualTo(canonical));
            Assert.That(SaveSerializer.Serialize(save.Repair()), Is.EqualTo(canonical));
        }

        [TestCase("v1_eski")]
        [TestCase("v2_sprint1_oncesi")]
        [TestCase("v2_yeni_oyuncu")]
        [TestCase("bozuk_alanlar")]
        public void SaveRoundTripKeepsCanonicalText(string fixture)
        {
            string canonical = SaveSerializer.Serialize(Load(fixture));
            var restored = SaveSerializer.Deserialize(canonical);
            Assert.That(restored, Is.Not.Null);
            Assert.That(SaveSerializer.Serialize(restored), Is.EqualTo(canonical));
        }

        [Test]
        public void NullSectionsAreRebuiltWithoutDiscardingTheBalance()
        {
            var save = Load("bozuk_alanlar");
            Assert.Multiple(() =>
            {
                Assert.That(save.Coins, Is.EqualTo(95));
                Assert.That(save.Journeys, Is.Empty);
                Assert.That(save.FreePlay["tr"], Is.Empty);
                Assert.That(save.FreePlay["en"][5].CurrentGuesses, Is.Empty);
                Assert.That(save.Daily["tr"].Archive, Is.Empty);
                Assert.That(save.Daily["en"].Archive, Is.Empty);
                Assert.That(save.Daily["en"].LastGuesses, Is.Empty);
                Assert.That(save.Daily["en"].Hints.RevealedColumns, Is.Empty);
                Assert.That(save.Login, Is.Not.Null);
                Assert.That(save.Ads, Is.Not.Null);
                Assert.That(save.Settings, Is.Not.Null);
                Assert.That(save.Themes.Owned, Is.EqualTo(new[] { "klasik" }));
                Assert.That(save.Themes.Selected, Is.EqualTo("klasik"));
                Assert.That(save.Achievements.Claimed, Is.Empty);
                Assert.That(save.Quests.Entries, Is.Empty);
                Assert.That(save.Onboarding.LanguageChosen, Is.False);
                Assert.That(save.FoundWords["tr"], Is.Empty);
            });
        }

        /// <summary>
        /// v2_kod5_odeyen.json was written by the Core of Play code 5 (commit 6b571d2) for a paying player: premium
        /// themes, no ads, claimed achievements, a streak shield, a round in progress with hints. Code 6 changed prices
        /// and rewards; opening that file (repair + first-start theme check on a light phone) must not change any value
        /// that was on disk, only add the new fields.
        /// </summary>
        [Test]
        public void CodeFiveSaveKeepsEveryStoredValue()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "v2_kod5_odeyen.json");
            string before = File.ReadAllText(path);
            var save = SaveSerializer.Deserialize(before);
            Assert.That(save, Is.Not.Null);
            StartTheme.Apply(save, phoneIsLight: true);
            var after = Newtonsoft.Json.Linq.JToken.Parse(SaveSerializer.Serialize(save));

            var changed = new System.Collections.Generic.List<string>();
            foreach (var leaf in Newtonsoft.Json.Linq.JToken.Parse(before).SelectTokens("$..*"))
                if (!leaf.HasValues && !Newtonsoft.Json.Linq.JToken.DeepEquals(leaf, after.SelectToken(leaf.Path)))
                    changed.Add(leaf.Path);
            Assert.That(changed, Is.Empty, "values changed on load");

            var journey = save.Journeys["tr"];
            Assert.Multiple(() =>
            {
                Assert.That(save.Coins, Is.EqualTo(4321));
                Assert.That(save.HintTokens, Is.EqualTo(6));
                Assert.That(save.AdsRemoved && save.StarterPackDelivered, Is.True);
                Assert.That(save.Themes.Owned, Is.EqualTo(new[] { "klasik", "gece", "orman", "neon", "cini" }));
                Assert.That(save.Themes.Selected, Is.EqualTo("neon"));
                Assert.That(save.Achievements.Claimed, Has.Count.EqualTo(5));
                Assert.That(save.Daily["tr"].Shields, Is.EqualTo(1));
                Assert.That((journey.Level, journey.HighestLevel), Is.EqualTo((40, 76)));
                // The saved round's hints count toward the new rising price.
                Assert.That((journey.Hints.RevealUses, journey.Hints.EliminateUses), Is.EqualTo((1, 1)));
                Assert.That(HintPricing.Cost(EconomyConfig.Default.HintRevealCost, journey.Hints.RevealUses), Is.EqualTo(240));
                Assert.That(save.Settings.StartThemeChecked && !save.Settings.LargeKeys, Is.True);
            });
        }

        private static SaveData Load(string fixture)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture + ".json");
            var save = SaveSerializer.Deserialize(File.ReadAllText(path));
            Assert.That(save, Is.Not.Null, fixture);
            Assert.That(save.Version, Is.EqualTo(SaveData.CurrentVersion));
            return save;
        }

        private static void AssertStats(ModeStats stats, int played, int wins, int streak, int best, params int[] distribution)
        {
            Assert.That(stats.Played, Is.EqualTo(played));
            Assert.That(stats.Wins, Is.EqualTo(wins));
            Assert.That(stats.Streak, Is.EqualTo(streak));
            Assert.That(stats.BestStreak, Is.EqualTo(best));
            Assert.That(stats.GuessDistribution, Is.EqualTo(distribution));
        }
    }
}
