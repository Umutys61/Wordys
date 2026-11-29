namespace Wordys.Core
{
    /// <summary>
    /// When the starter pack (Entitlements.StarterPack) is on offer: during the first hours after the
    /// save was created, until it is bought. Players who already removed ads do not see it (its main
    /// part would be worth nothing to them).
    /// </summary>
    public static class StarterOffer
    {
        /// <summary>Starts the offer window the first time it is called; later calls keep the first moment.</summary>
        public static void EnsureFirstLaunch(SaveData d, long nowUnixSeconds)
        {
            if (d.FirstLaunchUnixSeconds <= 0)
                d.FirstLaunchUnixSeconds = nowUnixSeconds;
        }

        public static long SecondsLeft(SaveData d, EconomyConfig c, long nowUnixSeconds)
        {
            if (d.FirstLaunchUnixSeconds <= 0)
                return 0;
            long end = d.FirstLaunchUnixSeconds + c.StarterPackHours * 3600L;
            // A clock moved back before the first launch must not stretch the window.
            if (nowUnixSeconds < d.FirstLaunchUnixSeconds)
                return 0;
            return end > nowUnixSeconds ? end - nowUnixSeconds : 0;
        }

        public static bool IsVisible(SaveData d, EconomyConfig c, long nowUnixSeconds) =>
            !d.StarterPackDelivered && !d.AdsRemoved && SecondsLeft(d, c, nowUnixSeconds) > 0;

        /// <summary>The window opens by itself once, after the given journey level is cleared.</summary>
        public static bool ShouldPopUp(SaveData d, EconomyConfig c, long nowUnixSeconds, int levelJustCleared) =>
            !d.StarterOfferShown && levelJustCleared >= c.StarterPackPopupLevel && IsVisible(d, c, nowUnixSeconds);
    }
}
