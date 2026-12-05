using NUnit.Framework;
using Wordys.Core;

namespace Wordys.Core.Tests
{
    /// <summary>Real ads only when every safety condition holds; anything else falls back to Google's test units.</summary>
    public class AdUnitPolicyTests
    {
        private const string App = "ca-app-pub-8768835915949156~7436738820";
        private const string Rewarded = "ca-app-pub-8768835915949156/8594868280";
        private const string Interstitial = "ca-app-pub-8768835915949156/8536700528";
        private const string Banner = "ca-app-pub-8768835915949156/3883139645";
        private const string Package = AdUnitPolicy.ReleasePackage;

        private static AdServingMode Decide(bool live = true, bool debug = false, string package = Package,
            string app = App, string rewarded = Rewarded, string interstitial = Interstitial, string banner = Banner) =>
            AdUnitPolicy.Decide(live, debug, package, app, rewarded, interstitial, banner, out _);

        [Test]
        public void LiveBuildWithValidRealIdsServesRealAds() =>
            Assert.AreEqual(AdServingMode.Live, Decide());

        [Test]
        public void BuildWithoutLiveFlagServesTestAds()
        {
            Assert.AreEqual(AdServingMode.Test, AdUnitPolicy.Decide(false, false, Package, App, Rewarded, Interstitial,
                Banner, out string reason));
            StringAssert.Contains("test", reason);
        }

        [Test]
        public void DevelopmentBuildServesTestAdsEvenWithLiveFlag() =>
            Assert.AreEqual(AdServingMode.Test, Decide(debug: true));

        [TestCase("com.umutys.wordys.dev")]
        [TestCase("com.umutys.Wordys")]
        [TestCase("")]
        [TestCase(null)]
        public void OtherPackageServesTestAds(string package) =>
            Assert.AreEqual(AdServingMode.Test, Decide(package: package));

        [TestCase(null)]
        [TestCase("")]
        [TestCase("ca-app-pub-8768835915949156/7436738820")] // unit separator in the app id
        [TestCase("ca-app-pub-876883591594915~7436738820")] // 15-digit publisher
        [TestCase("ca-app-pub-3940256099942544~3347511713")] // Google's test app id
        [TestCase(" ca-app-pub-8768835915949156~7436738820")]
        [TestCase("ca-app-pub-8768835915949156~7436738820\n")]
        public void BadAppIdServesTestAds(string app) =>
            Assert.AreEqual(AdServingMode.Test, Decide(app: app));

        [TestCase(null)]
        [TestCase("")]
        [TestCase("ca-app-pub-8768835915949156~8594868280")] // app separator in a unit id
        [TestCase("ca-app-pub-3940256099942544/5224354917")] // Google's test rewarded unit
        [TestCase("ca-app-pub-1111111111111111/8594868280")] // another publisher's unit
        [TestCase("ca-app-pub-8768835915949156/859486828")] // 9-digit unit
        public void BadUnitServesTestAds(string unit)
        {
            Assert.AreEqual(AdServingMode.Test, Decide(rewarded: unit));
            Assert.AreEqual(AdServingMode.Test, Decide(interstitial: unit));
            Assert.AreEqual(AdServingMode.Test, Decide(banner: unit));
        }

        [Test]
        public void ReasonNamesTheFailedCondition()
        {
            AdUnitPolicy.Decide(true, false, "com.umutys.wordys.dev", App, Rewarded, Interstitial, Banner, out string reason);
            StringAssert.Contains("package", reason);
            AdUnitPolicy.Decide(true, false, Package, App, Rewarded, Interstitial, "nope", out reason);
            StringAssert.Contains("banner", reason);
        }

        [TestCase("ca-app-pub-3940256099942544/5224354917", true)]
        [TestCase("ca-app-pub-3940256099942544/1033173712", true)]
        [TestCase("ca-app-pub-3940256099942544/6300978111", true)]
        [TestCase("ca-app-pub-8768835915949156/8594868280", false)]
        [TestCase(null, false)]
        public void RecognisesGoogleTestUnits(string unit, bool expected) =>
            Assert.AreEqual(expected, AdUnitPolicy.IsGoogleTestUnit(unit));
    }
}
