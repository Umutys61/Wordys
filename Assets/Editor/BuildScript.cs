using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Wordys.EditorTools
{
    /// <summary>
    /// Android release build, callable from the menu or from the command line:
    /// Unity -batchmode -quit -buildTarget Android -executeMethod Wordys.EditorTools.BuildScript.BuildAndroid
    ///       -versionName 1.0.0 -versionCode 1 [-ads test|live]
    /// -ads defaults to test: the AAB asks only for Google's test ads (closed/internal test). Only "-ads live"
    /// (production) compiles WORDYS_LIVE_ADS in, and only for that one build: it is never saved in the project.
    /// Signing comes from environment variables (never from the repo):
    /// WORDYS_KEYSTORE, WORDYS_KEYSTORE_PASS, WORDYS_KEY_ALIAS, WORDYS_KEY_PASS.
    /// </summary>
    public static class BuildScript
    {
        public const string PackageName = "com.umutys.wordys";
        private const string IconPath = "Assets/Textures/AppIcon.png";
        private static readonly string[] AndroidDefines = { "WORDYS_ADMOB", "WORDYS_IAP" };
        /// <summary>Real ad units (AdsConfig/AdUnitPolicy). Passed per build, never stored in ProjectSettings.</summary>
        public const string LiveAdsDefine = "WORDYS_LIVE_ADS";

        [MenuItem("Wordys/Apply Android Player Settings")]
        public static void ApplyPlayerSettings()
        {
            var android = NamedBuildTarget.Android;

            PlayerSettings.companyName = "Umutys";
            PlayerSettings.productName = "Wordys";
            PlayerSettings.SetApplicationIdentifier(android, PackageName);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            // Smaller download: strip unused engine/.NET code (Medium is safe with the link.xml files of
            // Wordys.Core, AdMob and Newtonsoft) and let IL2CPP generate size-optimised native code.
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release);

            // No "Made with Unity" splash: the game's own opening (LaunchScreen) leads into the home screen
            // (Android 12+ still shows the system's icon splash for a moment, as for every app).
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            // A stored WORDYS_LIVE_ADS would turn every later build (closed test too) into a real-ads build.
            var defines = PlayerSettings.GetScriptingDefineSymbols(android)
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(d => d != LiveAdsDefine)
                .Union(AndroidDefines)
                .ToArray();
            PlayerSettings.SetScriptingDefineSymbols(android, string.Join(";", defines));

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            else
                Debug.LogWarning($"App icon missing at {IconPath} (run tools/make_store_art.py).");

            ApplyAdMobAppId();
            NotificationSetup.Apply();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Copies the app id from Resources/ads_config.json into the Google Mobile Ads plugin settings
        /// (its settings class is internal, so it is reached by reflection). Without it the app crashes on start.
        /// </summary>
        private static void ApplyAdMobAppId()
        {
            var config = JsonUtility.FromJson<AdsConfig>(File.ReadAllText("Assets/Resources/ads_config.json"));
            var type = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            var load = type?.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (load == null)
            {
                Debug.LogWarning("Google Mobile Ads settings not found; is the plugin installed?");
                return;
            }

            var settings = (UnityEngine.Object)load.Invoke(null, null);
            var so = new SerializedObject(settings);
            so.FindProperty("adMobAndroidAppId").stringValue = config.appId;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            if (config.IsTest)
                Debug.LogWarning("AdMob is using Google's TEST app id (fine for testing, replace before production).");
        }

        public static void BuildAndroid()
        {
            try
            {
                string versionName = Arg("-versionName") ?? PlayerSettings.bundleVersion;
                int versionCode = int.TryParse(Arg("-versionCode"), out int code) ? code : PlayerSettings.Android.bundleVersionCode;
                string ads = (Arg("-ads") ?? "test").Trim().ToLowerInvariant();
                if (ads != "test" && ads != "live")
                {
                    Fail($"-ads must be test or live, not '{ads}'.");
                    return;
                }
                bool liveAds = ads == "live";

                ApplyPlayerSettings();
                PlayerSettings.bundleVersion = versionName;
                PlayerSettings.Android.bundleVersionCode = versionCode;
                EditorUserBuildSettings.buildAppBundle = true;
                // Native crash symbols inside the bundle: Play Console's Android vitals then shows
                // readable stack traces for crashes and ANRs, with no crash SDK in the game.
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;

                if (!ApplySigning())
                {
                    Fail("Signing environment variables are missing (WORDYS_KEYSTORE, WORDYS_KEYSTORE_PASS, WORDYS_KEY_ALIAS, WORDYS_KEY_PASS).");
                    return;
                }

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                Directory.CreateDirectory("Builds");
                // The name says which ads are inside, so a test-ads bundle is not mistaken for the production one.
                string output = liveAds
                    ? $"Builds/Wordys-{versionName}-{versionCode}-live-ads.aab"
                    : $"Builds/Wordys-{versionName}-{versionCode}-test-ads.aab";
                Debug.Log(liveAds
                    ? "Ads: LIVE build (real AdMob units) - production track only."
                    : "Ads: TEST build (Google test units) - for internal/closed testing.");

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    extraScriptingDefines = liveAds ? new[] { LiveAdsDefine } : Array.Empty<string>(),
                    options = BuildOptions.None
                });

                if (report.summary.result != BuildResult.Succeeded)
                {
                    Fail($"Build {report.summary.result} with {report.summary.totalErrors} error(s).");
                    return;
                }

                Debug.Log($"Build succeeded: {output} ({report.summary.totalSize / (1024 * 1024)} MB)");
            }
            catch (Exception e)
            {
                Fail(e.ToString());
            }
        }

        /// <summary>
        /// Test APK for the developer's own phone: development build (Google test ads, test coins button),
        /// package com.umutys.wordys.dev named "Wordys Test" so it sits next to the Play version, signed with
        /// the debug key. Player settings are restored afterwards, so the release setup never changes.
        /// Unity -batchmode -quit -buildTarget Android -executeMethod Wordys.EditorTools.BuildScript.BuildTestApk
        /// </summary>
        [MenuItem("Wordys/Build test APK")]
        public static void BuildTestApk()
        {
            var android = NamedBuildTarget.Android;
            ApplyPlayerSettings();
            string id = PlayerSettings.GetApplicationIdentifier(android);
            string name = PlayerSettings.productName;
            bool customKey = PlayerSettings.Android.useCustomKeystore;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            string error = null;
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, PackageName + ".dev");
                PlayerSettings.productName = "Wordys Test";
                PlayerSettings.Android.useCustomKeystore = false;
                EditorUserBuildSettings.buildAppBundle = false;
                UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.None;

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                Directory.CreateDirectory("Builds");
                const string output = "Builds/Wordys-Test.apk";
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                    error = $"Test APK {report.summary.result} with {report.summary.totalErrors} error(s).";
                else
                    Debug.Log($"Build succeeded: {output} ({report.summary.totalSize / (1024 * 1024)} MB)");
            }
            catch (Exception e)
            {
                error = e.ToString();
            }
            finally
            {
                // Restore before Fail: in batch mode Fail quits Unity at once.
                PlayerSettings.SetApplicationIdentifier(android, id);
                PlayerSettings.productName = name;
                PlayerSettings.Android.useCustomKeystore = customKey;
                EditorUserBuildSettings.buildAppBundle = bundle;
                AssetDatabase.SaveAssets();
            }
            if (error != null)
                Fail(error);
        }

        /// <summary>Windows development build used for the automated screenshot tour (ScreenshotTour).</summary>
        public static void BuildWindowsTour()
        {
            try
            {
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = "Builds/WinTour/Wordys.exe",
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                    Fail($"Windows build {report.summary.result}");
                else
                    Debug.Log("Build succeeded: Builds/WinTour/Wordys.exe");
            }
            catch (Exception e)
            {
                Fail(e.ToString());
            }
        }

        /// <summary>
        /// Windows build for the Play Store screenshots (ScreenshotTour "-wordysStore"): not a development build,
        /// so no watermark; the tour code is compiled in through the WORDYS_STORE_SHOTS define.
        /// </summary>
        public static void BuildWindowsStore()
        {
            try
            {
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = "Builds/WinStore/Wordys.exe",
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    extraScriptingDefines = new[] { "WORDYS_STORE_SHOTS" },
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    Fail($"Windows store build {report.summary.result}");
                else
                    Debug.Log("Build succeeded: Builds/WinStore/Wordys.exe");
            }
            catch (Exception e)
            {
                Fail(e.ToString());
            }
        }

        private static bool ApplySigning()
        {
            string keystore = Environment.GetEnvironmentVariable("WORDYS_KEYSTORE");
            string storePass = Environment.GetEnvironmentVariable("WORDYS_KEYSTORE_PASS");
            string alias = Environment.GetEnvironmentVariable("WORDYS_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("WORDYS_KEY_PASS");
            if (string.IsNullOrEmpty(keystore) || string.IsNullOrEmpty(storePass) || string.IsNullOrEmpty(alias) || string.IsNullOrEmpty(keyPass))
                return false;

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keyaliasPass = keyPass;
            return true;
        }

        private static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        private static void Fail(string message)
        {
            Debug.LogError("BUILD FAILED: " + message);
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}
