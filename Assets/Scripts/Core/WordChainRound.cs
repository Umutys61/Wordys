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
        public float Seconds { get; private set; }
        public int PlayerLinks { get; private set; }
        public bool ComputerTurn { get; private set; }
        public bool WonVersus { get; private set; }
        internal bool Settled { get; set; }
        public int Lives { get; private set; } = 3;
        public bool Complete => Mode switch
        {
            WordChainMode.Classic => words.Count >= Target,
            WordChainMode.Endless => Lives <= 0,
            WordChainMode.Versus => WonVersus || Lives <= 0 || Seconds <= 0,
            _ => Seconds <= 0
        };

        public void Advance(float seconds)
        {
            if (Mode != WordChainMode.Classic && Mode != WordChainMode.Endless && !ComputerTurn && !Complete && seconds > 0)
                Seconds = Math.Max(0, Seconds - seconds);
        }

        public char NextLetter => words[words.Count - 1][words[words.Count - 1].Length - 1];

        public WordChainRound(GameLanguage language, string starter, ISet<string> dictionary,
            WordChainMode mode = WordChainMode.Classic, WordChainScoring scoring = null)
        {
            this.language = language;
            this.dictionary = dictionary;
            Mode = mode;
            Seconds = mode == WordChainMode.Versus ? 15 : 90;
            this.scoring = scoring ?? new WordChainScoring(dictionary);
            used.Add(starter);
            words.Add(starter);
        }

        public WordChainMove TryAdd(string text)
        {
            if (Complete || ComputerTurn || Settled)
                return WordChainMove.Complete;

            string word = LanguageInfo.ToUpper((text ?? "").Trim().Normalize(), language);
            if (word.Length < MinLength || word.Length > MaxLength || !dictionary.Contains(word))
                return Mistake(WordChainMove.UnknownWord);
            if (word[0] != NextLetter)
                return WordChainMove.WrongLetter;
            if (used.Contains(word))
                return Mistake(WordChainMove.Repeated);
            if (!ValidEnding(word))
                return Mode == WordChainMode.Versus ? Mistake(WordChainMove.DeadEnd) : WordChainMove.DeadEnd;

            used.Add(word);
            Score += scoring.Points(word);
            PlayerLinks++;
            if (Mode == WordChainMode.Timed || Mode == WordChainMode.Daily)
                Seconds += 3;
            ComputerTurn = Mode == WordChainMode.Versus;

            words.Add(word);
            return WordChainMove.Added;
        }

        public string PlayComputer(ILookup<char, string> answers, Random rng)
        {
            if (!ComputerTurn || Complete || Settled)
                return null;

            var candidates = answers[NextLetter].Where(word => !used.Contains(word) && ValidEnding(word)).ToList();
            ComputerTurn = false;
            if (candidates.Count == 0)
            {
                WonVersus = true;
                return null;
            }

            bool tryHard = rng.Next(10) == 0;
            var preferred = tryHard ? candidates.Where(scoring.IsRareEnding).ToList()
                : candidates.Where(word => !scoring.IsRareEnding(word)).ToList();
            if (preferred.Count == 0)
                preferred = candidates;
            // Answer lists are ordered by frequency within each length. Keep the five shortest/commonest.
            var shortlist = preferred.OrderBy(word => word.Length).Take(5).ToList();
            string pick = shortlist[rng.Next(shortlist.Count)];
            used.Add(pick);
            words.Add(pick);
            Seconds = 15;
            return pick;
        }

        public string HintWord(IEnumerable<string> answers) =>
            answers.FirstOrDefault(word => word[0] == NextLetter && !used.Contains(word) && ValidEnding(word));

        private bool ValidEnding(string word) => language != GameLanguage.Turkish || word[word.Length - 1] != 'Ğ';

        private WordChainMove Mistake(WordChainMove move)
        {
            if (Mode == WordChainMode.Endless || Mode == WordChainMode.Versus)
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
