using UnityEngine;
using Wordys.Core;

/// <summary>
/// Builds a first SaveData from the PlayerPrefs keys used before the save file existed.
/// </summary>
public static class LegacyMigration
{
    [System.Serializable]
    private class OldStats
    {
        public int level = 1;
    }

    public static SaveData FromPlayerPrefs()
    {
        var data = new SaveData { Coins = PlayerPrefs.GetInt("PlayerCoins", 0) };

        // Old builds had one level counter per word length; the journey continues from the highest.
        int highest = 1;
        for (int len = 4; len <= 7; len++)
        {
            highest = Mathf.Max(highest, PlayerPrefs.GetInt($"Level_{len}", 1));

            string json = PlayerPrefs.GetString($"Stats_tr_{len}", null);
            if (!string.IsNullOrEmpty(json))
            {
                var old = JsonUtility.FromJson<OldStats>(json);
                if (old != null)
                    highest = Mathf.Max(highest, old.level);
            }
        }

        var tr = data.Journey(GameLanguage.Turkish);
        tr.Level = highest;
        tr.HighestLevel = highest;

        if (PlayerPrefs.HasKey("Language"))
            data.Settings.Language = (GameLanguage)PlayerPrefs.GetInt("Language");

        return data;
    }
}
