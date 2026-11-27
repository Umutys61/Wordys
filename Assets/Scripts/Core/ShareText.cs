using System.Collections.Generic;
using System.Text;

namespace Wordys.Core
{
    /// <summary>Wordle-style emoji result for sharing the daily word.</summary>
    public static class ShareText
    {
        public static string Build(GameLanguage lang, int dayNumber, IReadOnlyList<LetterState[]> rows, bool won, int maxGuesses)
        {
            string title = lang == GameLanguage.Turkish ? "Wordys Günün Kelimesi" : "Wordys Daily";
            string score = won ? rows.Count.ToString() : "X";

            var sb = new StringBuilder();
            sb.Append(title).Append(" #").Append(dayNumber).Append(' ').Append(score).Append('/').Append(maxGuesses);

            foreach (var row in rows)
            {
                sb.Append('\n');
                foreach (var state in row)
                    sb.Append(Emoji(state));
            }

            return sb.ToString();
        }

        private static string Emoji(LetterState state) => state switch
        {
            LetterState.Correct => "🟩",
            LetterState.WrongPlace => "🟨",
            _ => "⬛"
        };
    }
}
