using System;
using System.Reflection;
using Newtonsoft.Json.Linq;

namespace Wordys.Core
{
    /// <summary>
    /// Every economy and ad-frequency number in one place (spec §7).
    /// Starting values; tune them here after playtesting.
    /// </summary>
    public class EconomyConfig
    {
        // Earning
        public int WinBase = 5;
        public int WinPerUnusedRow = 1;
        public int HardMultiplier = 2;
        public int FreePlayWin = 2;
        /// <summary>The daily habit is worth more than a level (everything was cut on 4 Dec 2026 after the first reviews).</summary>
        public int DailyWordWin = 25;
        /// <summary>Coins for login calendar days 1..6; day 7 is a chest.</summary>
        public int[] LoginRewards = { 10, 15, 20, 25, 30, 40 };
        /// <summary>One-time gift when the guided first round ends (first launch).</summary>
        public int WelcomeBonus = 50;

        // Spending
        public int HintRevealCost = 120;
        public int HintEliminateCost = 80;
        public int ExtraGuessCost = 80;
        /// <summary>Neon / Çini for coins (their real-money price stays); the theme files carry the same number.</summary>
        public int PremiumThemeCoinCost = 6000;
        /// <summary>A past daily word beyond the free one of the day (or a rewarded ad).</summary>
        public int ArchiveDayCost = 100;
        /// <summary>Streak shield: keeps the daily streak over one missed day.</summary>
        public int StreakShieldCost = 300;
        public int MaxStreakShields = 2;

        // Starter pack (starter_pack): remove ads + coins + a theme, offered in the first hours only.
        public int StarterPackCoins = 800;
        public string StarterPackTheme = "gece";
        public int StarterPackHours = 72;
        /// <summary>The offer also opens once as a window after this journey level.</summary>
        public int StarterPackPopupLevel = 5;

        // Ads
        public int MaxFreeHintAdsPerDay = 5;
        /// <summary>Interstitials only after this level.</summary>
        public int InterstitialMinLevel = 15;
        public int InterstitialEvery = 4;
        public int InterstitialRewardedCooldownSeconds = 120;

        private static JObject remote;

        /// <summary>The built-in numbers with the last valid Remote Config values laid over them (a fresh copy each call).</summary>
        public static EconomyConfig Default
        {
            get
            {
                var config = new EconomyConfig();
                if (remote != null)
                    Overlay(config, remote);
                return config;
            }
        }

        /// <summary>
        /// Takes a JSON object keyed by field name, e.g. {"WinBase":12,"LoginRewards":[20,30,40,50,60,90]}.
        /// All or nothing: unknown keys, wrong types or negative numbers reject the whole text and the previous
        /// values stay. An empty text clears the overrides. Returns whether the text was accepted.
        /// </summary>
        public static bool ApplyRemote(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                remote = null;
                return true;
            }
            try
            {
                if (!(JToken.Parse(json) is JObject parsed))
                    return false;
                Overlay(new EconomyConfig(), parsed);
                remote = parsed;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void Overlay(EconomyConfig target, JObject values)
        {
            foreach (var pair in values)
            {
                var field = typeof(EconomyConfig).GetField(pair.Key, BindingFlags.Public | BindingFlags.Instance);
                if (field == null)
                    throw new FormatException("Unknown economy key " + pair.Key);

                if (field.FieldType == typeof(int))
                    field.SetValue(target, NonNegative(pair.Value));
                else if (field.FieldType == typeof(string))
                    field.SetValue(target, pair.Value.Type == JTokenType.String ? (string)pair.Value : throw new FormatException(pair.Key));
                else if (field.FieldType == typeof(int[]))
                {
                    if (!(pair.Value is JArray array) || array.Count == 0)
                        throw new FormatException(pair.Key);
                    var list = new int[array.Count];
                    for (int i = 0; i < list.Length; i++)
                        list[i] = NonNegative(array[i]);
                    field.SetValue(target, list);
                }
            }
        }

        private static int NonNegative(JToken token)
        {
            if (token.Type != JTokenType.Integer)
                throw new FormatException("Not an integer: " + token);
            int value = (int)token;
            if (value < 0)
                throw new FormatException("Negative: " + value);
            return value;
        }
    }
}
