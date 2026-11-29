using System;

namespace Wordys.Core
{
    public class RoundOutcome
    {
        /// <summary>Coins for the round itself (chest coins are separate).</summary>
        public int Coins;
        public bool ChapterCompleted;
        /// <summary>Chest opened by finishing the chapter, or null.</summary>
        public ChestContent Chest;
    }

    /// <summary>Applies the result of a round to the save (spec §5.3, §6).</summary>
    public static class JourneyProgress
    {
        public static RoundOutcome ApplyWin(SaveData d, GameLanguage lang, LevelSpec spec, string word,
            int guessesUsed, EconomyConfig c)
        {
            var j = d.Journey(lang);
            MarkUsed(j, spec.WordLength, word);
            RecordWin(j, guessesUsed);

            j.Level = spec.Level + 1;
            j.HighestLevel = Math.Max(j.HighestLevel, j.Level);
            ClearRound(j);

            var outcome = new RoundOutcome
            {
                Coins = RewardCalculator.LevelWin(c, spec.MaxGuesses, guessesUsed, spec.IsHard, j.Streak)
            };
            CoinFlow.Earn(d, outcome.Coins, "level_win");

            if (spec.LevelInChapter == LevelRules.LevelsPerChapter)
            {
                outcome.ChapterCompleted = true;
                outcome.Chest = Chests.ForChapter(spec.Chapter);
                ApplyChest(d, outcome.Chest);
            }

            return outcome;
        }

        public static void ApplyLoss(SaveData d, GameLanguage lang, LevelSpec spec, string word)
        {
            var j = d.Journey(lang);
            MarkUsed(j, spec.WordLength, word); // the answer was revealed, so never ask it again
            RecordLoss(j);
            ClearRound(j);
        }

        private static void ClearRound(JourneyState j)
        {
            j.CurrentWord = null;
            j.CurrentGuesses.Clear();
            j.Hints = new RoundHints();
            j.ExtraGuessUsed = false;
        }

        public static void ApplyChest(SaveData d, ChestContent chest, string source = "chest")
        {
            CoinFlow.Earn(d, chest.Coins, source);
            d.HintTokens += chest.HintTokens;
            if (chest.ThemeId != null && !d.Themes.Owned.Contains(chest.ThemeId))
                d.Themes.Owned.Add(chest.ThemeId);
        }

        public static void RecordWin(ModeStats s, int guessesUsed)
        {
            s.Played++;
            s.Wins++;
            s.Streak++;
            s.BestStreak = Math.Max(s.BestStreak, s.Streak);
            int slot = Math.Min(Math.Max(guessesUsed, 1), s.GuessDistribution.Length) - 1;
            s.GuessDistribution[slot]++;
        }

        public static void RecordLoss(ModeStats s)
        {
            s.Played++;
            s.Streak = 0;
        }

        private static void MarkUsed(JourneyState j, int length, string word)
        {
            // Keep the list in play order: a replayed word moves to the end (most recent).
            var used = j.Used(length);
            used.Remove(word);
            used.Add(word);
        }
    }
}
