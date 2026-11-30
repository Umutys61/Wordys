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
        /// <summary>The daily habit is worth more than a level (30 → 50, economy review 30 Nov 2026).</summary>
        public int DailyWordWin = 50;
        /// <summary>Coins for login calendar days 1..6; day 7 is a chest.</summary>
        public int[] LoginRewards = { 20, 30, 40, 50, 60, 80 };
        /// <summary>One-time gift when the guided first round ends (first launch).</summary>
        public int WelcomeBonus = 50;

        // Spending
        public int HintRevealCost = 50;
        public int HintEliminateCost = 30;
        public int ExtraGuessCost = 80;
        /// <summary>Neon / Çini for coins (their real-money price stays); the theme files carry the same number.</summary>
        public int PremiumThemeCoinCost = 12000;
        /// <summary>A past daily word beyond the free one of the day (or a rewarded ad).</summary>
        public int ArchiveDayCost = 100;
        /// <summary>Streak shield: keeps the daily streak over one missed day.</summary>
        public int StreakShieldCost = 300;
        public int MaxStreakShields = 2;

        // Starter pack (starter_pack): remove ads + coins + a theme, offered in the first hours only.
        public int StarterPackCoins = 2000;
        public string StarterPackTheme = "gece";
        public int StarterPackHours = 72;
        /// <summary>The offer also opens once as a window after this journey level.</summary>
        public int StarterPackPopupLevel = 5;

        // Ads
        public int MaxFreeHintAdsPerDay = 5;
        /// <summary>Interstitials only after this level.</summary>
        public int InterstitialMinLevel = 15;
        public int InterstitialEvery = 4;
        public int InterstitialRewardedCooldownSeconds = 120;

        public static EconomyConfig Default => new EconomyConfig();
    }
}
