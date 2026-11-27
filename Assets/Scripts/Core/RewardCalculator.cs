using System;

namespace Wordys.Core
{
    public static class RewardCalculator
    {
        /// <summary>
        /// Coins for winning a journey level:
        /// (base + per unused row) × hard multiplier × streak multiplier, rounded.
        /// </summary>
        /// <param name="streakAfterWin">Win streak including this win.</param>
        public static int LevelWin(EconomyConfig c, int maxGuesses, int guessesUsed, bool isHard, int streakAfterWin)
        {
            int unusedRows = Math.Max(0, maxGuesses - guessesUsed);
            double coins = c.WinBase + c.WinPerUnusedRow * unusedRows;
            if (isHard)
                coins *= c.HardMultiplier;
            coins *= StreakMultiplier(streakAfterWin);
            return (int)Math.Round(coins, MidpointRounding.AwayFromZero);
        }

        /// <summary>3-streak ×1.2, 5-streak ×1.5, 10-streak ×2 (cap).</summary>
        public static double StreakMultiplier(int streak)
        {
            if (streak >= 10) return 2.0;
            if (streak >= 5) return 1.5;
            if (streak >= 3) return 1.2;
            return 1.0;
        }
    }
}
