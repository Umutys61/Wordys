using System;
using System.Collections.Generic;
using System.Linq;

namespace Wordys.Core
{
    public enum WordChainMove { Added, WrongLetter, UnknownWord, Repeated, Complete, DeadEnding }

    /// <summary>Tracks linked words, score and the end condition of the selected mode.</summary>
    public sealed class WordChainRound
    {
        public const int Target = 5;
        private readonly GameLanguage language;
        private readonly ILookup<char, string> dictionary;
        private readonly ILookup<char, string> computerAnswers;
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
        public bool Blocked { get; private set; }
        internal bool Settled { get; set; }
        public int Lives { get; private set; } = 3;
        public bool Complete => Blocked || (Mode switch
        {
            WordChainMode.Classic => words.Count >= Target,
            WordChainMode.Endless => Lives <= 0,
            WordChainMode.Versus => WonVersus || Lives <= 0 || Seconds <= 0,
            _ => Seconds <= 0
        });

        public void Advance(float seconds)
        {
            if (Mode != WordChainMode.Classic && Mode != WordChainMode.Endless && !ComputerTurn && !Complete && seconds > 0)
                Seconds = Math.Max(0, Seconds - seconds);
        }

        public char NextLetter => words[words.Count - 1][words[words.Count - 1].Length - 1];

        public WordChainRound(GameLanguage language, string starter, ILookup<char, string> dictionary,
            WordChainMode mode = WordChainMode.Classic, WordChainScoring scoring = null,
            ILookup<char, string> computerAnswers = null)
        {
            this.language = language;
            this.dictionary = dictionary;
            this.computerAnswers = computerAnswers;
            Mode = mode;
            Seconds = mode == WordChainMode.Versus ? 15 : 90;
            this.scoring = scoring ?? new WordChainScoring(dictionary.SelectMany(group => group));
            used.Add(starter);
            words.Add(starter);
        }

        public WordChainMove TryAdd(string text)
        {
            if (Complete || ComputerTurn || Settled)
                return WordChainMove.Complete;

            string word = LanguageInfo.ToUpper((text ?? "").Trim().Normalize(), language);
            if (word.Length == 0)
                return Mistake(WordChainMove.UnknownWord);
            if (word[0] != NextLetter)
                return WordChainMove.WrongLetter;
            if (!dictionary[NextLetter].Contains(word))
                return Mistake(WordChainMove.UnknownWord);
            if (used.Contains(word))
                return Mistake(WordChainMove.Repeated);
            // A real word, so no life is lost; it just cannot be played.
            if (IsDeadEnding(word))
                return WordChainMove.DeadEnding;

            used.Add(word);
            Score += scoring.Points(word);
            PlayerLinks++;
            if (Mode == WordChainMode.Timed || Mode == WordChainMode.Daily)
                Seconds += 3;
            ComputerTurn = Mode == WordChainMode.Versus;

            words.Add(word);
            if (!ComputerTurn && !Complete)
                Blocked = !dictionary[NextLetter].Any(next => !used.Contains(next));
            return WordChainMove.Added;
        }

        public string PlayComputer(ILookup<char, string> answers, Random rng)
        {
            if (!ComputerTurn || Complete || Settled)
                return null;

            var candidates = answers[NextLetter].Where(word => !used.Contains(word) && !IsDeadEnding(word)).ToList();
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
            // Any length is equally likely; within a length (ordered by frequency) u² favours the common words.
            var byLength = preferred.GroupBy(word => word.Length).ToList();
            var group = byLength[rng.Next(byLength.Count)].ToList();
            double u = rng.NextDouble();
            string pick = group[(int)(group.Count * u * u)];
            used.Add(pick);
            words.Add(pick);
            Seconds = 15;
            Blocked = !dictionary[NextLetter].Any(next => !used.Contains(next));
            return pick;
        }

        public string HintWord(ILookup<char, string> answers) =>
            answers[NextLetter].FirstOrDefault(word => !used.Contains(word) && !IsDeadEnding(word))
            ?? dictionary[NextLetter].FirstOrDefault(word => !used.Contains(word) && !IsDeadEnding(word));

        /// <summary>
        /// No word starts with the last letter at all (Turkish Ğ); against the computer, none it could
        /// ever answer with (also English X). Such a word would end or win the round on the spot.
        /// </summary>
        private bool IsDeadEnding(string word)
        {
            char last = word[word.Length - 1];
            return !dictionary[last].Any() || Mode == WordChainMode.Versus && computerAnswers != null && !computerAnswers[last].Any();
        }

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
