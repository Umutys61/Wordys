using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>"Harf Ele" hint (spec §7.3): greys out letters that are not in the word.</summary>
    public static class EliminateHint
    {
        public const int Count = 3;

        /// <summary>
        /// Up to three random alphabet letters that are not in the target and not already known to be absent.
        /// Empty when nothing is left to eliminate (the caller must not charge for the hint then).
        /// </summary>
        public static List<char> Pick(string target, GameLanguage lang, ICollection<char> alreadyAbsent, Random rng)
        {
            var candidates = new List<char>();
            foreach (char c in LanguageInfo.Alphabet(lang))
                if (target.IndexOf(c) < 0 && !alreadyAbsent.Contains(c))
                    candidates.Add(c);
            candidates.Sort(); // the alphabet is a set; sort so a seed always gives the same picks

            var picked = new List<char>(Count);
            while (picked.Count < Count && candidates.Count > 0)
            {
                int i = rng.Next(candidates.Count);
                picked.Add(candidates[i]);
                candidates.RemoveAt(i);
            }
            return picked;
        }
    }
}
