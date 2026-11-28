namespace Wordys.Core
{
    /// <summary>What a store purchase unlocks (spec §7.5). Safe to apply again on restore.</summary>
    public static class Entitlements
    {
        public const string RemoveAds = "remove_ads";

        /// <summary>Applies a purchased product to the save. True if something changed.</summary>
        public static bool Apply(SaveData d, ThemeCatalog catalog, string productId)
        {
            if (string.IsNullOrEmpty(productId))
                return false;

            // Coin packs are consumable: every delivered purchase adds its coins (the store consumes it after).
            var pack = CoinPacks.Get(productId);
            if (pack != null)
            {
                d.Coins += pack.Coins;
                return true;
            }

            if (productId == RemoveAds)
            {
                if (d.AdsRemoved)
                    return false;
                d.AdsRemoved = true;
                return true;
            }

            var theme = catalog?.ThemeForProduct(productId);
            if (theme == null || d.Themes.Owned.Contains(theme.Id))
                return false;
            d.Themes.Owned.Add(theme.Id);
            return true;
        }
    }
}
