using System;
using System.Collections.Generic;
using System.Linq;

namespace Wordys.Core
{
    public enum WordChainMove { Added, WrongLetter, UnknownWord, Repeated, DeadEnd, Complete }

    /// <summary>Tracks linked words, score and the end condition of the selected mode.</summary>
    public sealed class WordChainRound
    {
        public const int Target = 5;
        public const int MinLength = 4;
        public const int MaxLength = 7;

        private readonly GameLanguage language;
        private readonly ISet<string> dictionary;
        private readonly List<string> words = new List<string>();

        public IReadOnlyList<string> Words => words;
        private readonly HashSet<string> used = new HashSet<string>();
        private readonly WordChainScoring scoring;
        public WordChainMode Mode { get; }
        public int Score { get; private set; }
        public float Seconds { get; private set; } = 90;
        public int Lives { get; private set; } = 3;
        public bool Complete => Mode == WordChainMode.Classic ? words.Count >= Target
            : Mode == WordChainMode.Timed ? Seconds <= 0 : Lives <= 0;

        public void Advance(float seconds)
        {
            if (Mode == WordChainMode.Timed && !Complete && seconds > 0)
                Seconds = Math.Max(0, Seconds - seconds);
        }

        public char NextLetter => words[words.Count - 1][words[words.Count - 1].Length - 1];

        public WordChainRound(GameLanguage language, string starter, ISet<string> dictionary,
            WordChainMode mode = WordChainMode.Classic, WordChainScoring scoring = null)
        {
            this.language = language;
            this.dictionary = dictionary;
            Mode = mode;
            this.scoring = scoring ?? new WordChainScoring(dictionary);
            used.Add(starter);
            words.Add(starter);
        }

        public WordChainMove TryAdd(string text)
        {
            if (Complete)
                return WordChainMove.Complete;

            string word = LanguageInfo.ToUpper((text ?? "").Trim().Normalize(), language);
            if (word.Length < MinLength || word.Length > MaxLength || !dictionary.Contains(word))
                return Mistake(WordChainMove.UnknownWord);
            if (word[0] != NextLetter)
                return WordChainMove.WrongLetter;
            if (used.Contains(word))
                return Mistake(WordChainMove.Repeated);
            if (language == GameLanguage.Turkish && word[word.Length - 1] == 'Ğ')
                return WordChainMove.DeadEnd;

            used.Add(word);
            Score += scoring.Points(word);
            if (Mode == WordChainMode.Timed)
                Seconds += 3;

            words.Add(word);
            return WordChainMove.Added;
        }

        private WordChainMove Mistake(WordChainMove move)
        {
            if (Mode == WordChainMode.Endless)
                Lives--;
            return move;
        }

        /// <summary>Only offer starting words with a route to the target in the shipped answer lists.</summary>
        public static List<string> PlayableStarters(IEnumerable<string> candidates, IEnumerable<string> answers)
        {
            var byFirst = answers.Where(word => word[word.Length - 1] != 'Ğ').ToLookup(word => word[0]);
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
