using System.Collections.Generic;

namespace Wordys.Core
{
    public class ParseResult
    {
        /// <summary>Words in file order (file order = how common the word is).</summary>
        public List<string> Words = new List<string>();

        /// <summary>Lines dropped for wrong length or letters outside the alphabet.</summary>
        public int Skipped;
    }

    /// <summary>
    /// Reads a word list file: one word per line, case-insensitive,
    /// blank lines and lines starting with '#' are ignored.
    /// </summary>
    public static class WordListParser
    {
        public static ParseResult Parse(string text, GameLanguage lang, int? length = null)
        {
            var result = new ParseResult();
            if (string.IsNullOrEmpty(text))
                return result;

            var seen = new HashSet<string>();

            foreach (var raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;

                string word = LanguageInfo.ToUpper(line, lang);

                if ((length.HasValue && word.Length != length.Value) || !AllInAlphabet(word, lang))
                {
                    result.Skipped++;
                    continue;
                }

                if (seen.Add(word))
                    result.Words.Add(word);
            }

            return result;
        }

        private static bool AllInAlphabet(string word, GameLanguage lang)
        {
            foreach (char c in word)
                if (!LanguageInfo.IsInAlphabet(c, lang))
                    return false;
            return true;
        }
    }
}
