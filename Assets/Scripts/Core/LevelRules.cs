using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    public class LevelSpec
    {
        public int Level;
        public int WordLength;
        public bool IsHard;
        public int MaxGuesses;
        public int Chapter;
        public int LevelInChapter;
    }

    /// <summary>
    /// Journey structure (spec §5): which word length a level uses,
    /// hard levels and chapters.
    /// </summary>
    public static class LevelRules
    {
        public const int LevelsPerChapter = 25;
        public const int NormalGuesses = 6;
        public const int HardGuesses = 5;

        // Moved earlier in 1.0.1 (were 31 / 101 / 251): testers waited too long for longer words.
        public const int FiveLetterUnlock = 16;
        public const int SixLetterUnlock = 61;
        public const int SevenLetterUnlock = 151;

        // (length, weight %) for the mixed bands
        private static readonly (int length, int weight)[] MidBand = { (4, 20), (5, 30), (6, 50) };
        private static readonly (int length, int weight)[] LateBand = { (4, 10), (5, 30), (6, 30), (7, 30) };

        public static LevelSpec Get(int level)
        {
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level), level, "Levels start at 1.");

            bool hard = level % 10 == 0;

            return new LevelSpec
            {
                Level = level,
                WordLength = LengthFor(level),
                IsHard = hard,
                MaxGuesses = hard ? HardGuesses : NormalGuesses,
                Chapter = (level - 1) / LevelsPerChapter + 1,
                LevelInChapter = (level - 1) % LevelsPerChapter + 1
            };
        }

        /// <summary>Word lengths in the order they open, with the journey level where each opens.</summary>
        public static readonly (int length, int level)[] LengthSteps =
        {
            (4, 1), (5, FiveLetterUnlock), (6, SixLetterUnlock), (7, SevenLetterUnlock)
        };

        /// <summary>Longest word length open at this journey level.</summary>
        public static int MaxLengthAt(int level)
        {
            int max = 4;
            foreach (var (length, at) in LengthSteps)
                if (level >= at) max = length;
            return max;
        }

        /// <summary>The next length still to open after this level and the level where it opens; (0, 0) when all are open.</summary>
        public static (int length, int level) NextLength(int level)
        {
            foreach (var step in LengthSteps)
                if (level < step.level) return step;
            return (0, 0);
        }

        public static IReadOnlyList<int> UnlockedLengths(int highestLevelReached)
        {
            var lengths = new List<int> { 4, 5 };
            if (highestLevelReached >= SixLetterUnlock) lengths.Add(6);
            if (highestLevelReached >= SevenLetterUnlock) lengths.Add(7);
            return lengths;
        }

        private static int LengthFor(int level)
        {
            if (level < FiveLetterUnlock) return 4;
            if (level < SixLetterUnlock) return 5;
            return PickWeighted(level, level < SevenLetterUnlock ? MidBand : LateBand);
        }

        /// <summary>Deterministic pick: the same level always gets the same length.</summary>
        private static int PickWeighted(int level, (int length, int weight)[] band)
        {
            uint roll = unchecked((uint)level * 2654435761u) % 100;
            uint cumulative = 0;
            foreach (var (length, weight) in band)
            {
                cumulative += (uint)weight;
                if (roll < cumulative)
                    return length;
            }
            return band[band.Length - 1].length;
        }
    }
}
