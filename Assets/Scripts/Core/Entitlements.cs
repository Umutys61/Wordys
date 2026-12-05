using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Wordys.Core
{
    /// <summary>
    /// What a store purchase unlocks (spec §7.5). Safe to apply again on restore.
    /// Coins (coin packs and the starter packs' coins) are paid only for a real purchase: a delivery that carries
    /// a store transaction id, once per transaction (DeliveredPurchases). A restore (no transaction id) gives back
    /// only the lasting rights: no ads and themes.
    /// </summary>
    public static class Entitlements
    {
        public const string RemoveAds = "remove_ads";
        /// <summary>One-time bundle on sale: remove ads + coins + a theme (EconomyConfig.StarterPack*).</summary>
        public const string StarterPack = "starter_pack_v2";

        /// <summary>
        /// The starter pack sold up to Play version code 5, with 2000 coins. Still registered and delivered with
        /// the contents it was sold with (see CoinPacks.Legacy). The store does not sell the new one while an
        /// order for this one waits for payment (the same bundle would be bought twice).
        /// </summary>
        public const string LegacyStarterPack = "starter_pack";
        public const int LegacyStarterPackCoins = 2000;
        public const string LegacyStarterPackTheme = "gece";

        public static bool IsStarterPack(string productId) => productId == StarterPack || productId == LegacyStarterPack;

        /// <summary>Delivers a cart and records it in the same save. Restores carry only non-consumables.</summary>
        public static bool Deliver(SaveData data, ThemeCatalog catalog, IReadOnlyList<string> products,
            string transactionId, Func<bool> save, out bool changed)
        {
            changed = false;
            string deliveryKey = null;
            if (transactionId != null)
            {
                if (string.IsNullOrWhiteSpace(transactionId) || products.Count == 0)
                    return false;
                using var hash = SHA256.Create();
                deliveryKey = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(transactionId)));
                if (data.DeliveredPurchases.Contains(deliveryKey))
                    return true;

                foreach (string product in products)
                    if (product != RemoveAds && !IsStarterPack(product) && !CoinPacks.IsPack(product) &&
                        catalog?.ThemeForProduct(product) == null)
                        return false;
            }

            int coins = data.Coins;
            bool adsRemoved = data.AdsRemoved;
            bool starterDelivered = data.StarterPackDelivered;
            int ownedCount = data.Themes.Owned.Count;
            foreach (string product in products)
                changed |= Apply(data, catalog, product, paid: transactionId != null);

            if (deliveryKey != null)
                data.DeliveredPurchases.Add(deliveryKey);
            if ((!changed && deliveryKey == null) || save())
                return true;

            data.Coins = coins;
            data.AdsRemoved = adsRemoved;
            data.StarterPackDelivered = starterDelivered;
            data.Themes.Owned.RemoveRange(ownedCount, data.Themes.Owned.Count - ownedCount);
            if (deliveryKey != null)
                data.DeliveredPurchases.Remove(deliveryKey);
            changed = false;
            return false;
        }

        /// <summary>Applies one paid purchase of a product to the save (coins included). True if something changed.</summary>
        public static bool Apply(SaveData d, ThemeCatalog catalog, string productId) => Apply(d, catalog, productId, paid: true);

        /// <param name="paid">False for a restore: only lasting rights, never coins.</param>
        private static bool Apply(SaveData d, ThemeCatalog catalog, string productId, bool paid)
        {
            if (string.IsNullOrEmpty(productId))
                return false;

            // Coin packs are consumable: every delivered purchase adds its coins (the store consumes it after).
            var pack = CoinPacks.Get(productId);
            if (pack != null)
            {
                if (!paid)
                    return false;
                CoinFlow.Earn(d, pack.Coins, "coin_pack");
                return true;
            }

            if (productId == RemoveAds)
            {
                if (d.AdsRemoved)
                    return false;
                d.AdsRemoved = true;
                return true;
            }

            if (productId == StarterPack)
            {
                var c = EconomyConfig.Default;
                return ApplyStarterPack(d, c.StarterPackCoins, c.StarterPackTheme, paid);
            }
            if (productId == LegacyStarterPack)
                return ApplyStarterPack(d, LegacyStarterPackCoins, LegacyStarterPackTheme, paid);

            var theme = catalog?.ThemeForProduct(productId);
            if (theme == null || d.Themes.Owned.Contains(theme.Id))
                return false;
            d.Themes.Owned.Add(theme.Id);
            return true;
        }

        /// <summary>
        /// Remove ads and the theme are entitlements (a restore gives them back). The coins belong to the purchase:
        /// paid with the real purchase only (Deliver pays each transaction once), never by a restore, so a new
        /// device or a reinstall does not pay them again.
        /// </summary>
        private static bool ApplyStarterPack(SaveData d, int coins, string theme, bool paid)
        {
            bool changed = false;
            if (!d.AdsRemoved)
            {
                d.AdsRemoved = true;
                changed = true;
            }
            if (!d.Themes.Owned.Contains(theme))
            {
                d.Themes.Owned.Add(theme);
                changed = true;
            }
            if (!d.StarterPackDelivered)
            {
                d.StarterPackDelivered = true;
                changed = true;
            }
            if (paid)
            {
                CoinFlow.Earn(d, coins, "starter_pack");
                changed = true;
            }
            return changed;
        }
    }
}
