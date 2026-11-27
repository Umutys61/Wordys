using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>
    /// Picks the next journey word for one word length.
    /// Common words are used up first, so levels naturally get harder.
    /// The caller records the picked word as used when the level ends.
    /// </summary>
    public class JourneyWordPicker
    {
        private const int Window = 10;
        private const int RecentMemory = 100;

        private readonly IReadOnlyList<string> ranked;

        /// <param name="rankedAnswers">Answers ordered from most to least common.</param>
        public JourneyWordPicker(IReadOnlyList<string> rankedAnswers)
        {
            ranked = rankedAnswers;
        }

        /// <param name="used">Words already played at this length, oldest first.</param>
        public string Pick(IReadOnlyList<string> used, Random rng)
        {
            if (ranked.Count == 0)
                throw new InvalidOperationException("The answer list is empty.");

            var usedSet = new HashSet<string>(used);

            var candidates = new List<string>(Window);
            foreach (var word in ranked)
            {
                if (usedSet.Contains(word))
                    continue;
                candidates.Add(word);
                if (candidates.Count == Window)
                    break;
            }

            if (candidates.Count == 0)
                candidates = ExhaustedCandidates(used);

            return candidates[rng.Next(candidates.Count)];
        }

        /// <summary>
        /// Every word was played: replay from the harder half,
        /// avoiding the most recently played ones.
        /// </summary>
        private List<string> ExhaustedCandidates(IReadOnlyList<string> used)
        {
            int hardHalfCount = ranked.Count - ranked.Count / 2;
            // Remember fewer words than the hard half holds, so at least one word is always fresh.
            int memory = Math.Max(0, Math.Min(RecentMemory, hardHalfCount - 1));
            var recent = new HashSet<string>();
            for (int i = Math.Max(0, used.Count - memory); i < used.Count; i++)
                recent.Add(used[i]);

            var hardHalf = new List<string>();
            var fresh = new List<string>();
            for (int i = ranked.Count / 2; i < ranked.Count; i++)
            {
                hardHalf.Add(ranked[i]);
                if (!recent.Contains(ranked[i]))
                    fresh.Add(ranked[i]);
            }

            return fresh.Count > 0 ? fresh : hardHalf;
        }
    }
}
