namespace Wordys.Core
{
    /// <summary>
    /// Every economy and ad-frequency number in one place (spec §7).
    /// Starting values; tune them here after playtesting.
    /// </summary>
    public class EconomyConfig
    {
        // Earning
        public int WinBase = 10;
        public int WinPerUnusedRow = 5;
        public int HardMultiplier = 2;
        public int FreePlayWin = 5;
        public int DailyWordWin = 30;
        /// <summary>Coins for login calendar days 1..6; day 7 is a chest.</summary>
        public int[] LoginRewards = { 20, 30, 40, 50, 60, 80 };

        // Spending
        public int HintRevealCost = 50;
        public int HintEliminateCost = 30;
        public int ExtraGuessCost = 80;
        public int PremiumThemeCoinCost = 6000;

        // Ads
        public int MaxFreeHintAdsPerDay = 5;
        /// <summary>Interstitials only after this level.</summary>
        public int InterstitialMinLevel = 15;
        public int InterstitialEvery = 4;
        public int InterstitialRewardedCooldownSeconds = 120;

        public static EconomyConfig Default => new EconomyConfig();
    }
}
