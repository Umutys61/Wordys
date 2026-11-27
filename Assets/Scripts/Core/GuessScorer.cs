namespace Wordys.Core
{
    public static class GuessScorer
    {
        /// <summary>
        /// Wordle scoring: exact matches first, then misplaced letters.
        /// Each target letter can only be claimed once.
        /// Both words must already be upper-cased and the same length.
        /// </summary>
        public static LetterState[] Score(string guess, string target)
        {
            int len = target.Length;
            var result = new LetterState[len];
            var used = new bool[len];

            for (int i = 0; i < len; i++)
            {
                if (guess[i] == target[i])
                {
                    result[i] = LetterState.Correct;
                    used[i] = true;
                }
            }

            for (int i = 0; i < len; i++)
            {
                if (result[i] == LetterState.Correct)
                    continue;

                result[i] = LetterState.NotInWord;

                for (int j = 0; j < len; j++)
                {
                    if (!used[j] && guess[i] == target[j])
                    {
                        result[i] = LetterState.WrongPlace;
                        used[j] = true;
                        break;
                    }
                }
            }

            return result;
        }
    }
}
