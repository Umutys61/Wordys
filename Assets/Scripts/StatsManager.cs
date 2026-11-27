using System;
using System.Collections.Generic;
using UnityEngine;
using Wordys.Core;

[Serializable]
public class GameStats
{
    public int level = 1;
    public int totalGames;
    public int totalWins;
    public int currentStreak;
    public int bestStreak;
    public int[] guessDistribution = new int[6];

    public float GetWinPercentage()
    {
        if (totalGames == 0) return 0f;
        return (float)totalWins / totalGames * 100f;
    }
}

/// <summary>
/// Single source of truth for progress: one GameStats per (language, word length).
/// </summary>
public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance { get; private set; }

    public event Action OnStatsChanged;

    [SerializeField] private int maxLevel = 5000;

    private readonly Dictionary<string, GameStats> cache = new Dictionary<string, GameStats>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private static string Key(GameLanguage lang, int length) =>
        $"Stats_{LanguageInfo.Code(lang)}_{length}";

    public GameStats Get(GameLanguage lang, int length)
    {
        string key = Key(lang, length);
        if (cache.TryGetValue(key, out var stats))
            return stats;

        if (PlayerPrefs.HasKey(key))
        {
            stats = JsonUtility.FromJson<GameStats>(PlayerPrefs.GetString(key));
        }
        else
        {
            stats = new GameStats();

            // Carry over progress saved by the old single-language version.
            if (lang == GameLanguage.Turkish && PlayerPrefs.HasKey($"Level_{length}"))
            {
                stats.level = PlayerPrefs.GetInt($"Level_{length}", 1);
                stats.totalGames = PlayerPrefs.GetInt($"Games_{length}", 0);
            }
        }

        if (stats.guessDistribution == null || stats.guessDistribution.Length != 6)
            stats.guessDistribution = new int[6];

        cache[key] = stats;
        return stats;
    }

    public void RecordWin(GameLanguage lang, int length, int attempts)
    {
        var stats = Get(lang, length);
        stats.totalGames++;
        stats.totalWins++;
        stats.currentStreak++;
        stats.bestStreak = Mathf.Max(stats.bestStreak, stats.currentStreak);
        stats.level = Mathf.Min(stats.level + 1, maxLevel);

        int index = Mathf.Clamp(attempts - 1, 0, stats.guessDistribution.Length - 1);
        stats.guessDistribution[index]++;

        Save(lang, length, stats);
    }

    public void RecordLoss(GameLanguage lang, int length)
    {
        var stats = Get(lang, length);
        stats.totalGames++;
        stats.currentStreak = 0;
        Save(lang, length, stats);
    }

    private void Save(GameLanguage lang, int length, GameStats stats)
    {
        PlayerPrefs.SetString(Key(lang, length), JsonUtility.ToJson(stats));
        PlayerPrefs.Save();
        OnStatsChanged?.Invoke();
    }
}
