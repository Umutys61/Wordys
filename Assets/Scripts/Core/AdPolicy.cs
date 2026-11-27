using System;
using System.Globalization;

namespace Wordys.Core
{
    public class AdState
    {
        public int LevelsSinceInterstitial;
        public long LastRewardedUnixSeconds;
        /// <summary>yyyy-MM-dd the free-hint counter belongs to.</summary>
        public string FreeHintAdsDate;
        public int FreeHintAdsToday;
    }

    /// <summary>
    /// When ads may appear (spec §7.4). No ad SDK here, only the rules.
    /// Call order after a level: OnLevelCompleted → ShouldShowInterstitial →
    /// OnInterstitialShown if one was shown.
    /// </summary>
    public static class AdPolicy
    {
        public static bool ShouldShowInterstitial(EconomyConfig c, AdState s, int completedLevel,
            bool isDailyMode, bool adsRemoved, long nowUnixSeconds)
        {
            if (adsRemoved || isDailyMode || completedLevel <= c.InterstitialMinLevel)
                return false;
            if (nowUnixSeconds - s.LastRewardedUnixSeconds < c.InterstitialRewardedCooldownSeconds)
                return false;
            return s.LevelsSinceInterstitial >= c.InterstitialEvery;
        }

        public static void OnLevelCompleted(AdState s) => s.LevelsSinceInterstitial++;

        public static void OnInterstitialShown(AdState s) => s.LevelsSinceInterstitial = 0;

        public static void OnRewardedWatched(AdState s, long nowUnixSeconds) =>
            s.LastRewardedUnixSeconds = nowUnixSeconds;

        public static bool CanWatchFreeHintAd(EconomyConfig c, AdState s, DateTime today) =>
            CountFor(s, today) < c.MaxFreeHintAdsPerDay;

        public static void OnFreeHintAdWatched(AdState s, DateTime today)
        {
            int count = CountFor(s, today);
            s.FreeHintAdsDate = Key(today);
            s.FreeHintAdsToday = count + 1;
        }

        private static int CountFor(AdState s, DateTime today) =>
            s.FreeHintAdsDate == Key(today) ? s.FreeHintAdsToday : 0;

        private static string Key(DateTime d) => d.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
