using System;
using System.Collections.Generic;
using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    public class AdPolicyTests
    {
        private static readonly EconomyConfig C = EconomyConfig.Default;
        private const long Now = 1_800_000_000;

        /// <summary>Plays levels 1..upTo the way the game will call the policy; returns levels that showed an ad.</summary>
        private static List<int> Simulate(int upTo, bool daily = false, bool adsRemoved = false, AdState s = null)
        {
            s ??= new AdState();
            var shown = new List<int>();
            for (int level = 1; level <= upTo; level++)
            {
                AdPolicy.OnLevelCompleted(s);
                if (AdPolicy.ShouldShowInterstitial(C, s, level, daily, adsRemoved, Now))
                {
                    AdPolicy.OnInterstitialShown(s);
                    shown.Add(level);
                }
            }
            return shown;
        }

        [Test]
        public void NoInterstitial_UpToLevel15() => Assert.That(Simulate(15), Is.Empty);

        [Test]
        public void Interstitial_EveryFourthLevel_After15() =>
            Assert.That(Simulate(24), Is.EqualTo(new[] { 16, 20, 24 }));

        [Test]
        public void NoInterstitial_WhenAdsRemoved() => Assert.That(Simulate(40, adsRemoved: true), Is.Empty);

        [Test]
        public void NoInterstitial_InDailyMode() => Assert.That(Simulate(40, daily: true), Is.Empty);

        [Test]
        public void NoInterstitial_Within120sOfRewarded()
        {
            var s = new AdState { LevelsSinceInterstitial = 10 };
            AdPolicy.OnRewardedWatched(s, Now - 60);
            Assert.That(AdPolicy.ShouldShowInterstitial(C, s, 30, false, false, Now), Is.False);

            AdPolicy.OnRewardedWatched(s, Now - 121);
            Assert.That(AdPolicy.ShouldShowInterstitial(C, s, 30, false, false, Now), Is.True);
        }

        [Test]
        public void FreeHintAds_CapFivePerDay_ResetsNextDay()
        {
            var s = new AdState();
            var day = new DateTime(2026, 12, 10);
            for (int i = 0; i < 5; i++)
            {
                Assert.That(AdPolicy.CanWatchFreeHintAd(C, s, day), Is.True, $"ad {i + 1}");
                AdPolicy.OnFreeHintAdWatched(s, day);
            }
            Assert.That(AdPolicy.CanWatchFreeHintAd(C, s, day), Is.False);
            Assert.That(AdPolicy.CanWatchFreeHintAd(C, s, day.AddDays(1)), Is.True);
        }
    }
}
