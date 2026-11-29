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

        /// <summary>
        /// 3-streak ×1.1, 5-streak ×1.25, 10-streak ×1.5 (cap). Softer than the first ×1.2 / ×1.5 / ×2:
        /// strong players sat at ×2 almost always and, with the rewarded 2×, earned four times the base
        /// (economy review 30 Nov 2026).
        /// </summary>
        public static double StreakMultiplier(int streak)
        {
            if (streak >= 10) return 1.5;
            if (streak >= 5) return 1.25;
            if (streak >= 3) return 1.1;
            return 1.0;
        }
    }
}
