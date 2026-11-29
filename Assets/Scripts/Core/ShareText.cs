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

        private static string Emoji(LetterState state) => state switch
        {
            LetterState.Correct => "🟩",
            LetterState.WrongPlace => "🟨",
            _ => "⬛"
        };
    }
}
