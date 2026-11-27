using System;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Builds a first SaveData from the PlayerPrefs keys used before the save file existed.
/// Never throws: unreadable old values are skipped.
/// </summary>
public static class LegacyMigration
{
    [Serializable]
    private class OldStats
    {
        public int level = 1;
    }

    public static SaveData FromPlayerPrefs()
    {
        var data = new SaveData { Coins = Math.Max(0, PlayerPrefs.GetInt("PlayerCoins", 0)) };

        // Old builds had one level counter per word length; each journey continues from the highest.
        // "Level_{len}" keys came from the Turkish-only build.
        MigrateJourney(data, GameLanguage.Turkish, includeUnprefixedLevels: true);
        MigrateJourney(data, GameLanguage.English, includeUnprefixedLevels: false);

        if (PlayerPrefs.HasKey("Language"))
        {
            int lang = PlayerPrefs.GetInt("Language");
            if (Enum.IsDefined(typeof(GameLanguage), lang))
                data.Settings.Language = (GameLanguage)lang;
        }

        return data.Repair();
    }

    private static void MigrateJourney(SaveData data, GameLanguage lang, bool includeUnprefixedLevels)
    {
        string code = LanguageInfo.Code(lang);
        int highest = 1;

        for (int len = 4; len <= 7; len++)
        {
            if (includeUnprefixedLevels)
                highest = Mathf.Max(highest, PlayerPrefs.GetInt($"Level_{len}", 1));

            string json = PlayerPrefs.GetString($"Stats_{code}_{len}", null);
            if (string.IsNullOrEmpty(json))
                continue;

            try
            {
                var old = JsonUtility.FromJson<OldStats>(json);
                if (old != null)
                    highest = Mathf.Max(highest, old.level);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Skipping unreadable old stats Stats_{code}_{len}: {e.Message}");
            }
        }

        var journey = data.Journey(lang);
        journey.Level = highest;
        journey.HighestLevel = highest;
    }
}
