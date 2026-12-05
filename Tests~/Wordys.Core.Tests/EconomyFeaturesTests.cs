using System.Collections.Generic;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    /// <summary>Coin flow, streak shields, archive access, starter pack and doubled chests (1.0 Sprint 1).</summary>
    public class EconomyFeaturesTests
    {
        private static readonly EconomyConfig C = EconomyConfig.Default;

        // ---- coin flow ---------------------------------------------------------------------------

        [Test]
        public void CoinFlow_ReportsEarnAndSpendWithTheirSource()
        {
            var moves = new List<(int, string)>();
            void Listen(int amount, string source) => moves.Add((amount, source));
            CoinFlow.Moved += Listen;
            try
            {
                var d = new SaveData { Coins = 100 };
                CoinFlow.Earn(d, 40, "level_win");
                Assert.That(CoinFlow.Spend(d, 50, "hint_reveal"), Is.True);
                Assert.That(CoinFlow.Spend(d, 500, "theme"), Is.False);
                CoinFlow.Earn(d, 0, "nothing");
                CoinFlow.Earn(d, -5, "bad");

                Assert.That(d.Coins, Is.EqualTo(90));
                Assert.That(moves, Is.EqualTo(new[] { (40, "level_win"), (-50, "hint_reveal") }));
            }
            finally
            {
                CoinFlow.Moved -= Listen;
            }
        }

        // ---- streak shields ----------------------------------------------------------------------

        private static DailyState PlayedOn(int day, int streak, int shields = 0) =>
            new DailyState { LastPlayedDay = day, Streak = streak, Shields = shields };

        [Test]
        public void Shield_CoversAMissedDay_AndTheStreakContinues()
        {
            var s = PlayedOn(10, 4, shields: 1);
            DailyProgress.ApplyResult(s, 12, true, 3, new[] { "KALEM" }); // day 11 missed

            Assert.That(s.Streak, Is.EqualTo(5));
            Assert.That(s.Shields, Is.Zero);
            Assert.That(s.ShieldsJustUsed, Is.EqualTo(1));
        }

        [Test]
        public void Shields_NotEnoughForTheGap_AreKeptAndTheStreakEnds()
        {
            var s = PlayedOn(10, 6, shields: 2);
            DailyProgress.ApplyResult(s, 14, true, 3, new[] { "KALEM" }); // days 11-13 missed

            Assert.That(s.Streak, Is.EqualTo(1));
            Assert.That(s.Shields, Is.EqualTo(2));
            Assert.That(s.ShieldsJustUsed, Is.Zero);
        }

        [Test]
        public void Shields_AreNotSpentWithoutAStreakOrWithoutAGap()
        {
            var noStreak = PlayedOn(10, 0, shields: 1);
            Assert.That(DailyProgress.ApplyShields(noStreak, 12), Is.Zero);
            var playedYesterday = PlayedOn(11, 3, shields: 1);
            Assert.That(DailyProgress.ApplyShields(playedYesterday, 12), Is.Zero);
            Assert.That(playedYesterday.Shields, Is.EqualTo(1));
        }

        [Test]
        public void Shield_AppliedEarly_IsNotSpentTwice()
        {
            var s = PlayedOn(10, 4, shields: 2);
            Assert.That(DailyProgress.ApplyShields(s, 12), Is.EqualTo(1)); // home screen on day 12
            Assert.That(DailyProgress.ApplyShields(s, 12), Is.Zero);
            DailyProgress.ApplyResult(s, 12, true, 2, new[] { "KALEM" });
            Assert.That((s.Streak, s.Shields), Is.EqualTo((5, 1)));
        }

        [Test]
        public void HomeSummary_ShowsAStreakThatShieldsWillSave()
        {
            var s = PlayedOn(DailyWord.DayNumber(new System.DateTime(2027, 1, 10)), 7, shields: 1);
            var twoDaysLater = new System.DateTime(2027, 1, 12, 9, 0, 0);
            Assert.That(HubSummary.Daily(s, twoDaysLater).Streak, Is.EqualTo(7));
            s.Shields = 0;
            Assert.That(HubSummary.Daily(s, twoDaysLater).Streak, Is.Zero);
        }

        [Test]
        public void Shields_ByAdOncePerDay_AndByCoins_UpToTheCap()
        {
            var d = new SaveData { Coins = 1000 };
            var s = new DailyState();
            Assert.That(DailyProgress.AddShieldFromAd(s, C, 20), Is.True);
            Assert.That(DailyProgress.AddShieldFromAd(s, C, 20), Is.False);
            Assert.That(DailyProgress.BuyShield(d, s, C), Is.True);
            Assert.That(d.Coins, Is.EqualTo(1000 - C.StreakShieldCost));
            Assert.That(DailyProgress.BuyShield(d, s, C), Is.False); // at the cap of 2
            Assert.That(DailyProgress.AddShieldFromAd(s, C, 21), Is.False);
            Assert.That(s.Shields, Is.EqualTo(C.MaxStreakShields));
        }

        [Test]
        public void BuyShield_WithoutEnoughCoins_Fails()
        {
            var d = new SaveData { Coins = C.StreakShieldCost - 1 };
            var s = new DailyState();
            Assert.That(DailyProgress.BuyShield(d, s, C), Is.False);
            Assert.That((s.Shields, d.Coins), Is.EqualTo((0, C.StreakShieldCost - 1)));
        }

        [Test]
        public void OldSave_GetsShieldDefaults()
        {
            var save = SaveSerializer.Deserialize("{\"Version\":2,\"Daily\":{\"tr\":{\"LastPlayedDay\":5,\"Streak\":3}}}");
            var s = save.DailyFor(GameLanguage.Turkish);
            Assert.That((s.Shields, s.StreakBridgedTo, s.ArchiveFreeDay), Is.EqualTo((0, int.MinValue, int.MinValue)));
        }

        // ---- archive access --------------------------------------------------------------------

        [Test]
        public void Archive_OneFreePastDayPerDay_ThenPaid_AndStartedDaysStayOpen()
        {
            var s = new DailyState();
            Assert.That(DailyProgress.AccessFor(s, 18, 20), Is.EqualTo(DailyProgress.ArchiveAccess.Free));
            DailyProgress.UseFreeArchive(s, 20);
            DailyProgress.OpenArchiveRound(s, 18, 20, "KALEM");

            Assert.That(DailyProgress.AccessFor(s, 18, 20), Is.EqualTo(DailyProgress.ArchiveAccess.Open));
            Assert.That(DailyProgress.AccessFor(s, 17, 20), Is.EqualTo(DailyProgress.ArchiveAccess.Paid));
            Assert.That(DailyProgress.AccessFor(s, 17, 21), Is.EqualTo(DailyProgress.ArchiveAccess.Free));
        }

        // ---- starter pack ------------------------------------------------------------------------

        private const long T0 = 1_800_000_000;

        [Test]
        public void StarterOffer_VisibleForTheFirst72Hours_Only()
        {
            var d = new SaveData();
            StarterOffer.EnsureFirstLaunch(d, T0);
            StarterOffer.EnsureFirstLaunch(d, T0 + 999);
            Assert.That(d.FirstLaunchUnixSeconds, Is.EqualTo(T0));
            Assert.That(StarterOffer.IsVisible(d, C, T0 + 71 * 3600), Is.True);
            Assert.That(StarterOffer.IsVisible(d, C, T0 + 72 * 3600), Is.False);
            Assert.That(StarterOffer.IsVisible(d, C, T0 - 10), Is.False); // clock moved back
        }

        [Test]
        public void StarterOffer_HiddenOnceBoughtOrAdsRemoved_PopsUpOnceAfterLevel5()
        {
            var d = new SaveData();
            StarterOffer.EnsureFirstLaunch(d, T0);
            Assert.That(StarterOffer.ShouldPopUp(d, C, T0 + 60, 4), Is.False);
            Assert.That(StarterOffer.ShouldPopUp(d, C, T0 + 60, 5), Is.True);
            d.StarterOfferShown = true;
            Assert.That(StarterOffer.ShouldPopUp(d, C, T0 + 60, 6), Is.False);

            var removed = new SaveData { AdsRemoved = true };
            StarterOffer.EnsureFirstLaunch(removed, T0);
            Assert.That(StarterOffer.IsVisible(removed, C, T0 + 60), Is.False);
        }

        [Test]
        public void StarterPack_GivesItsContents_CoinsOnlyOnce()
        {
            var d = new SaveData { Coins = 10 };
            var pack = new[] { Entitlements.StarterPack };
            Assert.That(Entitlements.Deliver(d, null, pack, "order-1", () => true, out bool changed), Is.True);
            Assert.That(changed, Is.True);
            Assert.That(d.AdsRemoved, Is.True);
            Assert.That(d.Themes.Owned, Does.Contain(C.StarterPackTheme));
            Assert.That(d.Coins, Is.EqualTo(10 + C.StarterPackCoins));

            // A restore and the same order again: nothing new.
            Assert.That(Entitlements.Deliver(d, null, pack, null, () => true, out changed), Is.True);
            Assert.That(changed, Is.False);
            Assert.That(Entitlements.Deliver(d, null, pack, "order-1", () => true, out changed), Is.True);
            Assert.That(changed, Is.False);
            Assert.That(d.Coins, Is.EqualTo(10 + C.StarterPackCoins));
        }

        [Test]
        public void StarterPack_FailedSave_RollsEverythingBack()
        {
            var d = new SaveData { Coins = 10 };
            bool ok = Entitlements.Deliver(d, null, new[] { Entitlements.StarterPack }, "order-1", () => false, out bool changed);
            Assert.That(ok, Is.False);
            Assert.That(changed, Is.False);
            Assert.That((d.Coins, d.AdsRemoved, d.StarterPackDelivered), Is.EqualTo((10, false, false)));
            Assert.That(d.Themes.Owned, Does.Not.Contain(C.StarterPackTheme));
        }

        // ---- chests ------------------------------------------------------------------------------

        [Test]
        public void ChestBonus_RepeatsCoinsAndTokens_NeverTheTheme()
        {
            var chest = Chests.ForChapter(Chests.OrmanChapter);
            var bonus = Chests.Bonus(chest);
            Assert.That((bonus.Coins, bonus.HintTokens, bonus.ThemeId), Is.EqualTo((chest.Coins, chest.HintTokens, (string)null)));
        }

        // ---- tuned numbers -----------------------------------------------------------------------

        [Test]
        public void Economy_ReviewNumbers()
        {
            Assert.That(C.DailyWordWin, Is.EqualTo(25));
            Assert.That((C.StreakShieldCost, C.MaxStreakShields, C.ArchiveDayCost), Is.EqualTo((150, 2, 60)));
            // Help in a round costs more than a collectable: an extra guess is worth more than any single hint.
            Assert.That(C.ExtraGuessCost, Is.EqualTo(150).And.GreaterThan(C.HintRevealCost));
            Assert.That((C.StarterPackCoins, C.StarterPackTheme, C.StarterPackHours), Is.EqualTo((800, "gece", 72)));
        }
    }
}
