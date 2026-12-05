using System.Text.RegularExpressions;

namespace Wordys.Core
{
    public enum AdServingMode
    {
        /// <summary>Google's public test units: never earn, safe to tap.</summary>
        Test,
        /// <summary>Wordys' real AdMob units.</summary>
        Live
    }

    /// <summary>
    /// Whether a build may request real AdMob ads. Real ads need every condition at once: a build made on
    /// purpose for production (the WORDYS_LIVE_ADS define, set only by the release build script's live
    /// mode), not a development build, the release package name, and well-formed ids that all belong to
    /// one non-test publisher. Anything else (a closed-test build, a test APK, a typo in ads_config.json)
    /// falls back to Google's test units, so a wrong setup can never show real ads by accident.
    /// </summary>
    public static class AdUnitPolicy
    {
        public const string ReleasePackage = "com.umutys.wordys";
        public const string GoogleTestPublisher = "3940256099942544";

        // \z, not $: $ would also accept a trailing newline.
        private static readonly Regex AppIdPattern = new Regex(@"^ca-app-pub-([0-9]{16})~[0-9]{10}\z");
        private static readonly Regex UnitIdPattern = new Regex(@"^ca-app-pub-([0-9]{16})/[0-9]{10}\z");

        public static AdServingMode Decide(bool liveAdsBuild, bool developmentBuild, string packageName,
            string appId, string rewarded, string interstitial, string banner, out string reason)
        {
            if (!liveAdsBuild)
                return Test("build made with test ads", out reason);
            if (developmentBuild)
                return Test("development build", out reason);
            if (packageName != ReleasePackage)
                return Test($"package is not {ReleasePackage}", out reason);

            string publisher = Publisher(AppIdPattern, appId);
            if (publisher == null)
                return Test("app id malformed", out reason);
            if (publisher == GoogleTestPublisher)
                return Test("app id is Google's test id", out reason);

            foreach (var (name, unit) in new[] { ("rewarded", rewarded), ("interstitial", interstitial), ("banner", banner) })
                if (Publisher(UnitIdPattern, unit) != publisher)
                    return Test($"{name} unit malformed or not this app's publisher", out reason);

            reason = "live build, release package, valid ids";
            return AdServingMode.Live;
        }

        public static bool IsGoogleTestUnit(string unitId) => Publisher(UnitIdPattern, unitId) == GoogleTestPublisher;

        private static string Publisher(Regex pattern, string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            var match = pattern.Match(id);
            return match.Success ? match.Groups[1].Value : null;
        }

        private static AdServingMode Test(string why, out string reason)
        {
            reason = why;
            return AdServingMode.Test;
        }
    }
}
