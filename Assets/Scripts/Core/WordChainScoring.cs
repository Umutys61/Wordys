using System;
using System.Collections.Generic;
using System.Linq;

namespace Wordys.Core
{
    public sealed class WordChainScoring
    {
        private readonly HashSet<char> rare;

        public WordChainScoring(IEnumerable<string> answers)
        {
            var counts = answers.Distinct().GroupBy(word => word[0])
                .Select(group => (Letter: group.Key, Count: group.Count()))
                .OrderBy(entry => entry.Count).ToList();
            rare = new HashSet<char>();
            if (counts.Count == 0)
                return;
            int threshold = counts[(int)Math.Ceiling(counts.Count * 0.2) - 1].Count;
            foreach (var entry in counts.Where(entry => entry.Count <= threshold))
                rare.Add(entry.Letter);
        }

        public bool IsRareEnding(string word) => rare.Contains(word[word.Length - 1]);

        public int Points(string word) => word.Length + (word.Length == 7 ? 4 : word.Length == 6 ? 2 : 0)
            + (IsRareEnding(word) ? 3 : 0);
    }
}
