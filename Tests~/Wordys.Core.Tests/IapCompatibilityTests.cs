using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Wordys.Core.Tests
{
    /// <summary>
    /// Store products across the 4 Dec 2026 economy change (Play code 5 → 6). Code 5 sold coins_1000 / 3000 / 8000
    /// for 1000 / 3000 / 8000 coins and starter_pack with 2000 coins. An order paid on code 5 can be delivered by
    /// code 6 (pending payment, app closed before delivery), so the old ids keep their old contents and the new
    /// amounts are sold under new ids. Also: no purchase pays twice, and a failed delivery loses nothing.
    /// </summary>
    public class IapCompatibilityTests
    {
        private static readonly (string Id, int Coins)[] Code5Packs =
            { ("coins_1000", 1000), ("coins_3000", 3000), ("coins_8000", 8000) };

        [TearDown]
        public void ClearRemote() => EconomyConfig.ApplyRemote("");

        private static bool Deliver(SaveData d, string transaction, params string[] products) =>
            Entitlements.Deliver(d, null, products, transaction, () => true, out _);

        // ---- ids and amounts ---------------------------------------------------------------------

        [Test]
        public void LegacyPacks_PayWhatCode5Promised()
        {
            Assert.That(CoinPacks.Legacy.Select(p => (p.ProductId, p.Coins)), Is.EqualTo(Code5Packs));
            foreach (var (id, coins) in Code5Packs)
                Assert.That(CoinPacks.Get(id).Coins, Is.EqualTo(coins), id);
            Assert.That((Entitlements.LegacyStarterPack, Entitlements.LegacyStarterPackCoins, Entitlements.LegacyStarterPackTheme),
                Is.EqualTo(("starter_pack", 2000, "gece")));
        }

        [Test]
        public void Shop_SellsOnlyNewIds_StoreKnowsAll()
        {
            var sold = CoinPacks.All.Select(p => p.ProductId).ToList();
            var legacy = CoinPacks.Legacy.Select(p => p.ProductId).ToList();
            Assert.That(sold.Intersect(legacy), Is.Empty);
            Assert.That(CoinPacks.Registered.Select(p => p.ProductId), Is.Unique.And.EquivalentTo(sold.Concat(legacy)));
            Assert.That(Entitlements.StarterPack, Is.Not.EqualTo(Entitlements.LegacyStarterPack));
            Assert.That(Entitlements.IsStarterPack(Entitlements.StarterPack) && Entitlements.IsStarterPack(Entitlements.LegacyStarterPack));
            // Each id that names an amount pays exactly that amount.
            foreach (var pack in CoinPacks.Registered)
                Assert.That(pack.ProductId, Is.EqualTo("coins_" + pack.Coins));
        }

        // ---- late code-5 orders ------------------------------------------------------------------

        [TestCase("coins_1000", 1000)]
        [TestCase("coins_3000", 3000)]
        [TestCase("coins_8000", 8000)]
        public void LateCode5CoinOrder_PaysThePromisedAmount(string product, int promised)
        {
            var d = new SaveData { Coins = 50 }.Repair();
            Assert.That(Deliver(d, "GPA.kod5-" + product, product), Is.True);
            Assert.That(d.Coins, Is.EqualTo(50 + promised));
        }

        [Test]
        public void LateCode5Order_OnRealCode5Save_AddsOnlyItsCoins()
        {
            var d = LoadCode5Save();
            string before = SaveSerializer.Serialize(d);
            Assert.That(Deliver(d, "GPA.kod5-bekleyen", "coins_8000"), Is.True);
            Assert.That(d.Coins, Is.EqualTo(4321 + 8000));
            Assert.That(d.DeliveredPurchases.Count, Is.EqualTo(2));

            // Everything else is as code 5 left it.
            var after = JObject.Parse(SaveSerializer.Serialize(d));
            var old = JObject.Parse(before);
            after.Remove("Coins"); old.Remove("Coins");
            after.Remove("DeliveredPurchases"); old.Remove("DeliveredPurchases");
            Assert.That(JToken.DeepEquals(after, old), Is.True);
        }

        [Test]
        public void LateCode5StarterOrder_GivesCode5Contents()
        {
            var d = new SaveData { Coins = 10 }.Repair();
            Assert.That(Deliver(d, "GPA.kod5-starter", Entitlements.LegacyStarterPack), Is.True);
            Assert.That((d.Coins, d.AdsRemoved, d.StarterPackDelivered), Is.EqualTo((10 + 2000, true, true)));
            Assert.That(d.Themes.Owned, Does.Contain("gece"));
            // The new pack is no longer offered to this player.
            StarterOffer.EnsureFirstLaunch(d, 1_000);
            Assert.That(StarterOffer.IsVisible(d, EconomyConfig.Default, 1_060), Is.False);
        }

        [Test]
        public void NewStarterPack_GivesCode6Contents()
        {
            var d = new SaveData { Coins = 10 }.Repair();
            Assert.That(Deliver(d, "GPA.kod6-starter", Entitlements.StarterPack), Is.True);
            Assert.That((d.Coins, d.AdsRemoved), Is.EqualTo((10 + 800, true)));
            Assert.That(d.Themes.Owned, Does.Contain("gece"));
        }

        [Test]
        public void RemoteStarterCoins_ChangeOnlyTheNewPack()
        {
            Assert.That(EconomyConfig.ApplyRemote("{\"StarterPackCoins\":100}"), Is.True);
            var legacy = new SaveData().Repair();
            var fresh = new SaveData().Repair();
            Deliver(legacy, "a", Entitlements.LegacyStarterPack);
            Deliver(fresh, "b", Entitlements.StarterPack);
            Assert.That((legacy.Coins, fresh.Coins), Is.EqualTo((2000, 100)));
        }

        // ---- double rewards ----------------------------------------------------------------------

        [Test]
        public void SameTransaction_PaysOnce_AlsoAfterReload([Values("coins_3000", "coins_1200")] string product)
        {
            var d = new SaveData().Repair();
            int coins = CoinPacks.Get(product).Coins;
            Assert.That(Deliver(d, "GPA.1", product), Is.True);
            Assert.That(Entitlements.Deliver(d, null, new[] { product }, "GPA.1", () => true, out bool changed), Is.True);
            Assert.That(changed, Is.False);

            var reloaded = SaveSerializer.Deserialize(SaveSerializer.Serialize(d));
            Assert.That(Deliver(reloaded, "GPA.1", product), Is.True);
            Assert.That(reloaded.Coins, Is.EqualTo(coins));
        }

        [Test]
        public void TwoTransactions_OfOnePack_PayTwice()
        {
            var d = new SaveData().Repair();
            Deliver(d, "GPA.1", "coins_400");
            Deliver(d, "GPA.2", "coins_400");
            Assert.That(d.Coins, Is.EqualTo(800));
        }

        [Test]
        public void Restore_NeverPaysCoinPacks()
        {
            var d = new SaveData().Repair();
            var all = CoinPacks.Registered.Select(p => p.ProductId).ToArray();
            Assert.That(Entitlements.Deliver(d, null, all, null, () => true, out bool changed), Is.True);
            Assert.That((d.Coins, changed), Is.EqualTo((0, false)));
        }

        /// <summary>Each real purchase pays its own coins once; two different packs are two purchases.</summary>
        [Test]
        public void EachStarterPurchase_PaysItsOwnCoinsOnce()
        {
            var d = new SaveData().Repair();
            Deliver(d, "GPA.1", Entitlements.LegacyStarterPack);
            Deliver(d, "GPA.2", Entitlements.StarterPack);
            Deliver(d, "GPA.1", Entitlements.LegacyStarterPack);
            Deliver(d, "GPA.2", Entitlements.StarterPack);
            Assert.That(d.Coins, Is.EqualTo(2000 + 800));
        }

        /// <summary>Reinstall / new phone / cleared data: the restore gives back no ads and the theme, not the coins.</summary>
        [Test]
        public void StarterRestore_OnWipedSave_GivesRightsNotCoins([Values("starter_pack", "starter_pack_v2")] string product)
        {
            var d = new SaveData().Repair();
            Assert.That(Entitlements.Deliver(d, null, new[] { product }, null, () => true, out bool changed), Is.True);
            Assert.That(changed, Is.True);
            Assert.That((d.Coins, d.AdsRemoved, d.StarterPackDelivered), Is.EqualTo((0, true, true)));
            Assert.That(d.Themes.Owned, Does.Contain("gece"));

            // Every later launch fetches it again: still nothing to pay.
            Assert.That(Entitlements.Deliver(d, null, new[] { product }, null, () => true, out changed), Is.True);
            Assert.That((d.Coins, changed), Is.EqualTo((0, false)));
        }

        /// <summary>A restore that runs first must not swallow the coins of a late, still unpaid code-5 order.</summary>
        [Test]
        public void RestoreFirst_ThenLateCode5StarterOrder_StillPays()
        {
            var d = new SaveData().Repair();
            Entitlements.Deliver(d, null, new[] { Entitlements.LegacyStarterPack }, null, () => true, out _);
            Assert.That(Deliver(d, "GPA.kod5-starter", Entitlements.LegacyStarterPack), Is.True);
            Assert.That(d.Coins, Is.EqualTo(2000));
        }

        /// <summary>A failed save during a restore keeps nothing half-written.</summary>
        [Test]
        public void StarterRestore_FailedSave_RollsBack()
        {
            var d = new SaveData().Repair();
            Assert.That(Entitlements.Deliver(d, null, new[] { Entitlements.StarterPack }, null, () => false, out _), Is.False);
            Assert.That((d.AdsRemoved, d.StarterPackDelivered), Is.EqualTo((false, false)));
            Assert.That(d.Themes.Owned, Does.Not.Contain("gece"));
        }

        [Test]
        public void Code5Save_WithStarterDelivered_RestoreChangesNothing()
        {
            var d = LoadCode5Save();
            var products = new[] { Entitlements.LegacyStarterPack, Entitlements.RemoveAds, "coins_1000" };
            Assert.That(Entitlements.Deliver(d, null, products, null, () => true, out bool changed), Is.True);
            Assert.That((d.Coins, changed), Is.EqualTo((4321, false)));
        }

        // ---- missing deliveries ------------------------------------------------------------------

        [Test]
        public void FailedSave_LegacyOrder_RollsBack_RetryPaysOnce()
        {
            var d = new SaveData { Coins = 7 }.Repair();
            var cart = new[] { "coins_8000", Entitlements.LegacyStarterPack };
            Assert.That(Entitlements.Deliver(d, null, cart, "GPA.late", () => false, out _), Is.False);
            Assert.That((d.Coins, d.AdsRemoved, d.StarterPackDelivered, d.DeliveredPurchases.Count), Is.EqualTo((7, false, false, 0)));
            Assert.That(d.Themes.Owned, Does.Not.Contain("gece"));

            Assert.That(Entitlements.Deliver(d, null, cart, "GPA.late", () => true, out _), Is.True);
            Assert.That(Entitlements.Deliver(d, null, cart, "GPA.late", () => true, out _), Is.True);
            Assert.That(d.Coins, Is.EqualTo(7 + 8000 + 2000));
        }

        /// <summary>
        /// A cart with an id the code does not know is refused whole (no half delivery) and stays unconfirmed:
        /// this is what would happen to a late code-5 order if a legacy id were ever removed from the code.
        /// </summary>
        [Test]
        public void UnknownProduct_RefusesTheWholeCart()
        {
            var d = new SaveData().Repair();
            Assert.That(Deliver(d, "GPA.x", "coins_1000", "coins_9999"), Is.False);
            Assert.That((d.Coins, d.DeliveredPurchases.Count), Is.EqualTo((0, 0)));
            foreach (var pack in CoinPacks.Registered)
                Assert.That(Deliver(new SaveData().Repair(), "GPA." + pack.ProductId, pack.ProductId), Is.True, pack.ProductId);
            Assert.That(Deliver(new SaveData().Repair(), "GPA.s1", Entitlements.LegacyStarterPack), Is.True);
            Assert.That(Deliver(new SaveData().Repair(), "GPA.s2", Entitlements.StarterPack), Is.True);
        }

        // ---- Remote Config -----------------------------------------------------------------------

        /// <summary>docs/store/remote-config-economy.json is accepted and equals the built-in numbers, key for key.</summary>
        [Test]
        public void RemoteConfigJson_MatchesTheBuiltInEconomy()
        {
            string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "RemoteConfig", "economy.json"));
            var fields = typeof(EconomyConfig).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.That(JObject.Parse(json).Properties().Select(p => p.Name), Is.EquivalentTo(fields.Select(f => f.Name)));

            Assert.That(EconomyConfig.ApplyRemote(json), Is.True);
            var remote = EconomyConfig.Default;
            var builtIn = new EconomyConfig();
            foreach (var field in fields)
                Assert.That(field.GetValue(remote), Is.EqualTo(field.GetValue(builtIn)), field.Name);
        }

        private static SaveData LoadCode5Save()
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "v2_kod5_odeyen.json");
            var d = SaveSerializer.Deserialize(File.ReadAllText(path));
            Assert.That((d.Coins, d.AdsRemoved, d.StarterPackDelivered), Is.EqualTo((4321, true, true)));
            return d;
        }
    }
}
