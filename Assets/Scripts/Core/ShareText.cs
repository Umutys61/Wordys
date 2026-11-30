using System.Collections.Generic;
using System.Text;

namespace Wordys.Core
{
    /// <summary>The daily word result to share: title, score, streak, the emoji grid and a store link.</summary>
    public static class ShareText
    {
        public const string StoreUrl = "https://play.google.com/store/apps/details?id=com.umutys.wordys";

        public static string Build(GameLanguage lang, int dayNumber, IReadOnlyList<LetterState[]> rows, bool won,
            int maxGuesses, int streak = 0)
        {
            bool tr = lang == GameLanguage.Turkish;
            var sb = new StringBuilder();
            sb.Append(tr ? "Wordys · Günün Kelimesi #" : "Wordys · Daily Word #").Append(dayNumber).Append('\n');

            sb.Append(won ? "🏆 " : "❌ ").Append(won ? rows.Count.ToString() : "X").Append('/').Append(maxGuesses);
            if (streak >= 2)
                sb.Append(" · 🔥 ").Append(streak).Append(tr ? " günlük seri" : "-day streak");
            sb.Append('\n');

            foreach (var row in rows)
            {
                sb.Append('\n');
                foreach (var state in row)
                    sb.Append(Emoji(state));
            }

            sb.Append("\n\n").Append(tr ? "Sen de dene 👉 " : "Can you beat it? 👉 ").Append(StoreUrl);
            return sb.ToString();
        }

        /// <summary>
        /// A journey (level &gt; 0) or free play round. Words differ per player here, so unlike the daily word the
        /// guesses are shown next to their squares, and a lost round names the answer.
        /// </summary>
        public static string BuildRound(GameLanguage lang, int level, int wordLength, IReadOnlyList<string> guesses,
            IReadOnlyList<LetterState[]> rows, bool won, int maxGuesses, string answer)
        {
            bool tr = lang == GameLanguage.Turkish;
            var sb = new StringBuilder("Wordys · ");
            if (level > 0)
                sb.Append(tr ? "Seviye " : "Level ").Append(level);
            else
                sb.Append(tr ? "Serbest Oyun · " : "Free Play · ").Append(wordLength).Append(tr ? " harf" : " letters");
            sb.Append('\n');

            sb.Append(won ? "🏆 " : "❌ ").Append(won ? rows.Count.ToString() : "X").Append('/').Append(maxGuesses).Append('\n');

            for (int r = 0; r < rows.Count; r++)
            {
                sb.Append('\n');
                foreach (var state in rows[r])
                    sb.Append(Emoji(state));
                if (r < guesses.Count)
                    sb.Append(" → ").Append(guesses[r]);
            }
            if (!won && !string.IsNullOrEmpty(answer))
                sb.Append('\n').Append(tr ? "Kelime: " : "The word: ").Append(answer);

            sb.Append("\n\n").Append(tr ? "Sen de dene 👉 " : "Can you beat it? 👉 ").Append(StoreUrl);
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
