using System.Linq;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class CoinPackTests
    {
        [Test]
        public void ThreePacks_AsAgreed()
        {
            Assert.That(CoinPacks.All.Select(p => (p.ProductId, p.Coins)),
                Is.EqualTo(new[] { ("coins_1000", 1000), ("coins_3000", 3000), ("coins_8000", 8000) }));
            Assert.That(CoinPacks.IsPack("coins_3000"), Is.True);
            Assert.That(CoinPacks.IsPack("theme_neon"), Is.False);
        }

        [Test]
        public void EveryPurchase_AddsCoins_AgainAndAgain()
        {
            var d = new SaveData().Repair();
            Assert.That(Entitlements.Apply(d, null, "coins_1000"), Is.True);
            Assert.That(Entitlements.Apply(d, null, "coins_1000"), Is.True);
            Assert.That(d.Coins, Is.EqualTo(2000));
            Entitlements.Apply(d, null, "coins_8000");
            Assert.That(d.Coins, Is.EqualTo(10000));
        }

        [Test]
        public void PackIds_DoNotClashWithThemeProducts()
        {
            foreach (var p in CoinPacks.All)
                Assert.That(p.ProductId, Is.Not.EqualTo(Entitlements.RemoveAds).And.Not.StartWith("theme_"));
        }
    }
}
