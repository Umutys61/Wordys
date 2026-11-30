using System;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    /// <summary>First-launch experience (1.0 Sprint 2, A).</summary>
    public class OnboardingTests
    {
        private static readonly EconomyConfig C = EconomyConfig.Default;

        [Test]
        public void NewPlayer_PicksLanguageAndGetsTheGuideOnLevelOne()
        {
            var d = new SaveData().Repair();
            Assert.That(Onboarding.NeedsLanguage(d), Is.True);
            Assert.That(Onboarding.ShouldGuide(d, 1), Is.True);
            Assert.That(Onboarding.ShouldGuide(d, 2), Is.False);
        }

        [Test]
        public void FirstRoundEnd_GivesWelcomeCoinsOnceAndEndsTheGuide()
        {
            var d = new SaveData().Repair();
            Assert.That(Onboarding.FinishFirstRound(d, C), Is.EqualTo(50));
            Assert.That(d.Coins, Is.EqualTo(50));
            Assert.That(d.Settings.TutorialSeen, Is.True);
            Assert.That(Onboarding.ShouldGuide(d, 1), Is.False);

            Assert.That(Onboarding.FinishFirstRound(d, C), Is.Zero);
            Assert.That(d.Coins, Is.EqualTo(50));
        }

        [Test]
        public void ExistingPlayer_SkipsEverything()
        {
            var d = new SaveData();
            d.Journey(GameLanguage.Turkish).Played = 3;
            d.Repair();
            Assert.That(Onboarding.NeedsLanguage(d), Is.False);
            Assert.That(Onboarding.ShouldGuide(d, 1), Is.False);
            Assert.That(Onboarding.FinishFirstRound(d, C), Is.Zero);
        }

        [Test]
        public void ChosenLanguageAloneDoesNotSkipTheGuide()
        {
            var d = new SaveData().Repair();
            d.Onboarding.LanguageChosen = true;
            d.Settings.Language = GameLanguage.English;
            var loaded = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
            Assert.That(Onboarding.NeedsLanguage(loaded), Is.False);
            Assert.That(Onboarding.ShouldGuide(loaded, 1), Is.True, "restarting mid-guide keeps the guide");
        }

        [Test]
        public void SuggestedGuess_ShowsAllThreeColoursWhenAWordCan()
        {
            var words = new[] { "KALEM", "BULUT", "KAPLA", "ELMAS", "DOLAP" };
            for (int seed = 0; seed < 5; seed++)
            {
                string w = Onboarding.SuggestFirstGuess("KALAY", words, new Random(seed));
                Assert.That(w, Is.Not.EqualTo("KALAY"));
                var s = GuessScorer.Score(w, "KALAY");
                Assert.That(s, Has.Some.EqualTo(LetterState.Correct));
                Assert.That(s, Has.Some.EqualTo(LetterState.WrongPlace));
                Assert.That(s, Has.Some.EqualTo(LetterState.NotInWord));
            }
        }

        [Test]
        public void SuggestedGuess_NeverTheAnswerAndNullWithoutWords()
        {
            Assert.That(Onboarding.SuggestFirstGuess("KALEM", new[] { "KALEM" }, new Random(1)), Is.Null);
            Assert.That(Onboarding.SuggestFirstGuess("KALEM", new string[0], new Random(1)), Is.Null);
        }
    }
}
