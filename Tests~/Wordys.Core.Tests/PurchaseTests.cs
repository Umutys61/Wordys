using System.IO;
using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class PurchaseTests
    {
        private static ThemeCatalog Shipped() =>
            new ThemeCatalog(new[] { "klasik", "orman", "neon" }.Select(id => ThemeParser.Parse(
                File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Themes", id + ".json")))));

        [Test]
        public void Apply_RemoveAds_SetsFlag()
        {
            var d = new SaveData();
            Assert.That(Entitlements.Apply(d, Shipped(), Entitlements.RemoveAds), Is.True);
            Assert.That(d.AdsRemoved, Is.True);
        }

        [Test]
        public void Deliver_FailedWriteRollsBack_ThenRetryAndReloadCreditOnce()
        {
            var data = new SaveData { Coins = 40 };
            var catalog = Shipped();
            var products = new[] { "coins_1000", "coins_1000", "theme_neon", Entitlements.RemoveAds };
            const string transaction = "order-to-deliver";

            Assert.That(Entitlements.Deliver(data, catalog, products, transaction, () => false, out _), Is.False);
            Assert.That(data.Coins, Is.EqualTo(40));
            Assert.That(data.AdsRemoved, Is.False);
            Assert.That(data.Themes.Owned, Does.Not.Contain("neon"));
            Assert.That(data.DeliveredPurchases, Is.Empty);

            string saved = null;
            Assert.That(Entitlements.Deliver(data, catalog, products, transaction, () =>
            {
                saved = SaveSerializer.Serialize(data);
                return true;
            }, out _), Is.True);
            Assert.That(saved, Does.Not.Contain(transaction));
            var reloaded = SaveSerializer.Deserialize(saved);
            Assert.That(Entitlements.Deliver(reloaded, catalog, products, transaction, () => false, out bool changed), Is.True);
            Assert.That(changed, Is.False);
            Assert.That(reloaded.Coins, Is.EqualTo(2040));
            Assert.That(reloaded.AdsRemoved, Is.True);
            Assert.That(reloaded.Themes.Owned, Does.Contain("neon"));
        }

        [Test]
        public void Deliver_RestoreDoesNotCreditConsumables()
        {
            var data = new SaveData();
            var products = new[] { "coins_1000", Entitlements.RemoveAds };
            Assert.That(Entitlements.Deliver(data, Shipped(), products, null, () => true, out _), Is.True);
            Assert.That(data.Coins, Is.Zero);
            Assert.That(data.AdsRemoved, Is.True);
        }

        [Test]
        public void Apply_NeonProduct_OwnsNeon()
        {
            var d = new SaveData();
            Assert.That(Entitlements.Apply(d, Shipped(), "theme_neon"), Is.True);
            Assert.That(d.Themes.Owned, Does.Contain("neon"));
            Assert.That(d.Coins, Is.EqualTo(0));
        }

        [Test]
        public void Apply_Unknown_ReturnsFalse()
        {
            var d = new SaveData();
            Assert.That(Entitlements.Apply(d, Shipped(), "coins_9999"), Is.False);
            Assert.That(Entitlements.Apply(d, Shipped(), null), Is.False);
            Assert.That(d.AdsRemoved, Is.False);
        }

        [Test]
        public void Apply_Twice_NoDuplicate()
        {
            var d = new SaveData();
            var catalog = Shipped();
            Entitlements.Apply(d, catalog, "theme_neon");
            Assert.That(Entitlements.Apply(d, catalog, "theme_neon"), Is.False);
            Assert.That(d.Themes.Owned.Count(id => id == "neon"), Is.EqualTo(1));

            Entitlements.Apply(d, catalog, Entitlements.RemoveAds);
            Assert.That(Entitlements.Apply(d, catalog, Entitlements.RemoveAds), Is.False);
        }

        [Test]
        public void ThemeForProduct_KnownAndUnknown()
        {
            var catalog = Shipped();
            Assert.That(catalog.ThemeForProduct("theme_neon").Id, Is.EqualTo("neon"));
            Assert.That(catalog.ThemeForProduct("nope"), Is.Null);
            Assert.That(catalog.ThemeForProduct(null), Is.Null);
        }

        [Test]
        public void RewardedRules_DoubleCoins_OnlyOnce()
        {
            var d = new SaveData { Coins = 100 };
            var s = new RoundRewardState();
            Assert.That(RewardedRules.CanDoubleCoins(25, false, s), Is.True);
            Assert.That(RewardedRules.ClaimDoubleCoins(d, 25, s), Is.EqualTo(25));
            Assert.That(d.Coins, Is.EqualTo(125));
            Assert.That(RewardedRules.CanDoubleCoins(25, false, s), Is.False);
            Assert.That(RewardedRules.ClaimDoubleCoins(d, 25, s), Is.EqualTo(0));
            Assert.That(d.Coins, Is.EqualTo(125));
        }

        [Test]
        public void RewardedRules_NoCoins_CannotDouble()
        {
            var d = new SaveData();
            var s = new RoundRewardState();
            Assert.That(RewardedRules.CanDoubleCoins(0, false, s), Is.False);
            Assert.That(RewardedRules.ClaimDoubleCoins(d, 0, s), Is.EqualTo(0));
        }

        [Test]
        public void RewardedRules_AlreadyPlayed_CannotDouble()
        {
            Assert.That(RewardedRules.CanDoubleCoins(30, true, new RoundRewardState()), Is.False);
        }
    }
}
