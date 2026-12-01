using System;
using System.Collections.Generic;
using System.Linq;

namespace Wordys.Core
{
    public enum WordChainMove { Added, WrongLetter, UnknownWord, Repeated, Complete }

    /// <summary>One starter word followed by four distinct words linked by their outer letters.</summary>
    public sealed class WordChainRound
    {
        public const int Target = 5;
        public const int MinLength = 4;
        public const int MaxLength = 7;

        private readonly GameLanguage language;
        private readonly ISet<string> dictionary;
        private readonly List<string> words = new List<string>();

        public IReadOnlyList<string> Words => words;
        public bool Complete => words.Count == Target;
        public char NextLetter => words[words.Count - 1][words[words.Count - 1].Length - 1];

        public WordChainRound(GameLanguage language, string starter, ISet<string> dictionary)
        {
            this.language = language;
            this.dictionary = dictionary;
            words.Add(starter);
        }

        public WordChainMove TryAdd(string text)
        {
            if (Complete)
                return WordChainMove.Complete;

            string word = LanguageInfo.ToUpper((text ?? "").Trim().Normalize(), language);
            if (word.Length < MinLength || word.Length > MaxLength || !dictionary.Contains(word))
                return WordChainMove.UnknownWord;
            if (word[0] != NextLetter)
                return WordChainMove.WrongLetter;
            if (words.Contains(word))
                return WordChainMove.Repeated;

            words.Add(word);
            return WordChainMove.Added;
        }

        /// <summary>Only offer starting words with a route to the target in the shipped answer lists.</summary>
        public static List<string> PlayableStarters(IEnumerable<string> candidates, IEnumerable<string> answers)
        {
            var byFirst = answers.ToLookup(word => word[0]);
            var starters = new List<string>();
            foreach (string word in candidates)
            {
                var used = new HashSet<string> { word };
                if (CanExtend(word[word.Length - 1], used, byFirst))
                    starters.Add(word);
            }
            return starters;
        }

        private static bool CanExtend(char letter, HashSet<string> used, ILookup<char, string> byFirst)
        {
            if (used.Count == Target)
                return true;

            foreach (string next in byFirst[letter])
            {
                if (!used.Add(next))
                    continue;
                if (CanExtend(next[next.Length - 1], used, byFirst))
                    return true;
                used.Remove(next);
            }
            return false;
        }
    }
}
