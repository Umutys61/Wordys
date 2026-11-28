using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Wordys.Core
{
    /// <summary>What a store purchase unlocks (spec §7.5). Safe to apply again on restore.</summary>
    public static class Entitlements
    {
        public const string RemoveAds = "remove_ads";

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
                    if (product != RemoveAds && !CoinPacks.IsPack(product) && catalog?.ThemeForProduct(product) == null)
                        return false;
            }

            int coins = data.Coins;
            bool adsRemoved = data.AdsRemoved;
            int ownedCount = data.Themes.Owned.Count;
            foreach (string product in products)
                if (transactionId != null || !CoinPacks.IsPack(product))
                    changed |= Apply(data, catalog, product);

            if (deliveryKey != null)
                data.DeliveredPurchases.Add(deliveryKey);
            if ((!changed && deliveryKey == null) || save())
                return true;

            data.Coins = coins;
            data.AdsRemoved = adsRemoved;
            data.Themes.Owned.RemoveRange(ownedCount, data.Themes.Owned.Count - ownedCount);
            if (deliveryKey != null)
                data.DeliveredPurchases.Remove(deliveryKey);
            changed = false;
            return false;
        }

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
