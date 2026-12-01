namespace Wordys.Core
{
    /// <summary>
    /// "Now 5-letter words!": one celebration (with a small coin gift) the first time a journey reaches a level
    /// where a longer word length opens (LevelRules.LengthSteps).
    /// </summary>
    public static class LengthUnlocks
    {
        // Thresholds before 1.0.1. A save that had already reached a length under them has seen those words,
        // so it is not congratulated for them again.
        private const int OldFive = 31, OldSix = 101, OldSeven = 251;

        public static int Reward(int length) => length switch { 5 => 100, 6 => 150, 7 => 200, _ => 0 };

        /// <summary>The length to celebrate now, or 0. Fills CelebratedLength for saves made before it existed.</summary>
        public static int Pending(JourneyState j)
        {
            if (j == null)
                return 0;
            if (j.CelebratedLength == 0)
                j.CelebratedLength = j.HighestLevel >= OldSeven ? 7 : j.HighestLevel >= OldSix ? 6 : j.HighestLevel >= OldFive ? 5 : 4;
            int open = LevelRules.MaxLengthAt(j.Level);
            return open > j.CelebratedLength ? open : 0;
        }

        /// <summary>Marks the length as celebrated and pays its gift once. Returns the coins added.</summary>
        public static int Celebrate(SaveData d, JourneyState j, int length)
        {
            if (d == null || j == null || length <= j.CelebratedLength)
                return 0;
            j.CelebratedLength = length;
            int coins = Reward(length);
            CoinFlow.Earn(d, coins, "length_unlock");
            return coins;
        }
    }
}
