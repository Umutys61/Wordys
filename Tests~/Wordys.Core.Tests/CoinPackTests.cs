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
                Is.EqualTo(new[] { ("coins_400", 400), ("coins_1200", 1200), ("coins_3500", 3500) }));
            Assert.That(CoinPacks.IsPack("coins_1200"), Is.True);
            Assert.That(CoinPacks.IsPack("theme_neon"), Is.False);
        }

        [Test]
        public void EveryPurchase_AddsCoins_AgainAndAgain()
        {
            var d = new SaveData().Repair();
            Assert.That(Entitlements.Apply(d, null, "coins_400"), Is.True);
            Assert.That(Entitlements.Apply(d, null, "coins_400"), Is.True);
            Assert.That(d.Coins, Is.EqualTo(800));
            Entitlements.Apply(d, null, "coins_3500");
            Assert.That(d.Coins, Is.EqualTo(4300));
        }

        [Test]
        public void PackIds_DoNotClashWithThemeProducts()
        {
            foreach (var p in CoinPacks.Registered)
                Assert.That(p.ProductId, Is.Not.EqualTo(Entitlements.RemoveAds).And.Not.StartWith("theme_"));
        }
    }
}
