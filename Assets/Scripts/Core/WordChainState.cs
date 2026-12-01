using System;
using System.Collections.Generic;

namespace Wordys.Core
{
    public enum WordChainMode { Classic, Timed, Endless }

    public sealed class WordChainRecord
    {
        public int Score;
        public int Length;
    }

    public sealed class WordChainState
    {
        public WordChainMode LastMode;
        public Dictionary<string, WordChainRecord> Records = new Dictionary<string, WordChainRecord>();

        private static string Key(GameLanguage language, WordChainMode mode) =>
            LanguageInfo.Code(language) + "_" + mode.ToString().ToLowerInvariant();

        public WordChainRecord Best(GameLanguage language, WordChainMode mode) =>
            Records.TryGetValue(Key(language, mode), out var record) && record != null ? record : new WordChainRecord();

        public bool Record(GameLanguage language, WordChainMode mode, int score, int length)
        {
            if (length < 2)
                return false;
            var best = Best(language, mode);
            if (score <= best.Score && length <= best.Length)
                return false;
            best.Score = Math.Max(best.Score, score);
            best.Length = Math.Max(best.Length, length);
            Records[Key(language, mode)] = best;
            return true;
        }
    }
}
