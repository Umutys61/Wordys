using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>What the first-launch experience has already done (1.0 Sprint 2, A).</summary>
    public class OnboardingState
    {
        /// <summary>The player picked the game language on the first screen.</summary>
        public bool LanguageChosen;
        /// <summary>The guided first round ended (or the player already knew the game).</summary>
        public bool GuideDone;
        /// <summary>The one-time welcome coins were given.</summary>
        public bool WelcomeGiven;
        /// <summary>Word Chain was opened once (the Free Play card stops saying "New").</summary>
        public bool WordChainSeen;
    }

    /// <summary>
    /// First launch: pick the language (the device's one suggested), play the first level with a guide that
    /// suggests a first guess and explains the colours on it, then a welcome gift when that round ends.
    /// </summary>
    public static class Onboarding
    {
        public static bool NeedsLanguage(SaveData d) => !d.Onboarding.LanguageChosen;

        /// <summary>The guide runs on journey level 1 until the first round ends.</summary>
        public static bool ShouldGuide(SaveData d, int journeyLevel) => !d.Onboarding.GuideDone && journeyLevel == 1;

        /// <summary>
        /// Ends the guide when the first journey round ends (won or lost) and gives the welcome coins once.
        /// Returns the coins given (0 when already given).
        /// </summary>
        public static int FinishFirstRound(SaveData d, EconomyConfig c)
        {
            d.Onboarding.GuideDone = true;
            d.Settings.TutorialSeen = true;
            if (d.Onboarding.WelcomeGiven)
                return 0;
            d.Onboarding.WelcomeGiven = true;
            CoinFlow.Earn(d, c.WelcomeBonus, "welcome");
            return c.WelcomeBonus;
        }

        /// <summary>
        /// Saves from players who already played (before this feature, or a reinstall with a restored save)
        /// skip the whole first-launch experience.
        /// </summary>
        public static void SkipForExistingPlayer(SaveData d)
        {
            if (!HasPlayed(d))
                return;
            d.Onboarding.LanguageChosen = true;
            d.Onboarding.GuideDone = true;
            d.Onboarding.WelcomeGiven = true;
        }

        private static bool HasPlayed(SaveData d)
        {
            foreach (var j in d.Journeys.Values)
                if (j != null && (j.Played > 0 || j.HighestLevel > 1))
                    return true;
            foreach (var daily in d.Daily.Values)
                if (daily != null && daily.Played > 0)
                    return true;
            foreach (var byLength in d.FreePlay.Values)
                if (byLength != null)
                    foreach (var s in byLength.Values)
                        if (s != null && s.Played > 0)
                            return true;
            return false;
        }

        /// <summary>
        /// A first guess for the guide that lights up the board: a word from the list (not the answer) whose
        /// score shows a green, a yellow and a grey tile, or as many of the three as any word manages.
        /// The search starts at a random place in the list so it is not always the same word.
        /// </summary>
        public static string SuggestFirstGuess(string target, IReadOnlyList<string> words, Random random)
        {
            if (string.IsNullOrEmpty(target) || words == null || words.Count == 0)
                return null;

            string best = null;
            int bestScore = -1;
            int start = random.Next(words.Count);
            for (int n = 0; n < words.Count; n++)
            {
                string w = words[(start + n) % words.Count];
                if (w == null || w.Length != target.Length || w == target)
                    continue;
                int score = Variety(GuessScorer.Score(w, target));
                if (score > bestScore)
                {
                    best = w;
                    bestScore = score;
                    if (score == 7)
                        break;
                }
            }
            return best;
        }

        /// <summary>Green 4 + yellow 2 + grey 1, each counted once: 7 = all three colours on the row.</summary>
        private static int Variety(LetterState[] states)
        {
            bool correct = false, present = false, absent = false;
            foreach (var s in states)
            {
                correct |= s == LetterState.Correct;
                present |= s == LetterState.WrongPlace;
                absent |= s == LetterState.NotInWord;
            }
            return (correct ? 4 : 0) + (present ? 2 : 0) + (absent ? 1 : 0);
        }
    }
}
