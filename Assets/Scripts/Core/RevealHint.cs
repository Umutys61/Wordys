using System.Collections.Generic;

namespace Wordys.Core
{
    /// <summary>"Göster" hint: which columns of the current row are worth revealing.</summary>
    public static class RevealHint
    {
        /// <summary>
        /// The free columns whose letter no earlier guess has already found in place (green): revealing
        /// those tells the player nothing new. Empty when nothing new is left (the caller must not charge).
        /// </summary>
        public static List<int> Candidates(string target, IReadOnlyList<string> guesses, IReadOnlyList<int> freeColumns)
        {
            var result = new List<int>();
            foreach (int column in freeColumns)
            {
                bool known = false;
                foreach (var guess in guesses)
                    if (guess != null && column < guess.Length && column < target.Length && guess[column] == target[column])
                    {
                        known = true;
                        break;
                    }
                if (!known)
                    result.Add(column);
            }
            return result;
        }
    }
}
