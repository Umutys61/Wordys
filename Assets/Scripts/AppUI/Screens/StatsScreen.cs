using System;
using TMPro;
using UnityEngine;
using Wordys.Core;

/// <summary>Statistics for the current language: journey, daily word, free play per length (spec §9).</summary>
public class StatsScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Stats;

    private RectTransform list;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var scroll = UIKit.ScrollList(content, out list, 30);
        UIKit.Stretch((RectTransform)scroll.transform);
    }

    public override void OnShow() => Rebuild();

    private void Rebuild()
    {
        UIKit.Clear(list);
        Title(list, L.Get("statistics"));

        var data = SaveStore.Instance.Data;
        var lang = GameSettings.Language;

        var journey = data.Journey(lang);
        var j = Section(L.Get("journey"));
        Numbers(j, (journey.Level, "level_label"), (HubSummary.Chapter(journey).Chapter, "chapter_label"), (journey.Played, "played"));
        Numbers(j, (HubSummary.WinPercent(journey), "win_pct"), (journey.Streak, "streak"), (journey.BestStreak, "best_streak"));
        Distribution(j, journey.GuessDistribution);

        var daily = data.DailyFor(lang);
        var d = Section(L.Get("daily_word"));
        int dailyStreak = HubSummary.Daily(daily, DateTime.Now).Streak;
        Numbers(d, (daily.Played, "played"), (HubSummary.WinPercent(daily), "win_pct"), (dailyStreak, "streak"), (daily.BestStreak, "best_streak"));

        var f = Section(L.Get("free_play"));
        var unlocked = LevelRules.UnlockedLengths(journey.HighestLevel);
        bool any = false;
        foreach (int length in GameSettings.WordLengths)
        {
            var stats = data.FreePlayStats(lang, length);
            if (stats.Played == 0 && !Contains(unlocked, length))
                continue;
            any = true;
            var row = UIKit.HStack(f, 10, null, $"Free{length}");
            UIKit.Size(row, height: 60);
            UIKit.Label(row, L.Get("free_row", length), 36, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
            UIKit.Label(row, L.Get("free_row_stats", stats.Played, HubSummary.WinPercent(stats)), 34, "textSecondary", TextAlignmentOptions.Right);
        }
        if (!any)
            UIKit.Label(f, L.Get("no_games_yet"), 34, "textSecondary");
    }

    private RectTransform Section(string title)
    {
        var card = UIKit.Card(list, title, spacing: 20, padding: 34);
        UIKit.Label(card, title, 44, "accent", TextAlignmentOptions.Left, FontStyles.Bold);
        return card;
    }

    private static void Numbers(Transform parent, params (int value, string key)[] cells)
    {
        var row = UIKit.HStack(parent, 10, null, "Numbers");
        UIKit.Size(row, height: 130);
        foreach (var (value, key) in cells)
        {
            var cell = UIKit.VStack(row, 2, null, key, TextAnchor.MiddleCenter);
            UIKit.EqualWidth(cell);
            UIKit.Label(cell, value.ToString(), 56, "textPrimary", style: FontStyles.Bold);
            var label = UIKit.Label(cell, L.Get(key), 26, "textSecondary");
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = 26;
        }
    }

    /// <summary>Wins by guess count, including the additional Journey row.</summary>
    private static void Distribution(Transform parent, int[] counts)
    {
        UIKit.Label(parent, L.Get("guess_dist"), 32, "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);

        int max = 1;
        foreach (int c in counts)
            max = Math.Max(max, c);

        for (int i = 0; i < counts.Length; i++)
        {
            var row = UIKit.Rect(parent, $"Bar{i + 1}");
            UIKit.Size(row, height: 52);

            var number = UIKit.Label(row, (i + 1).ToString(), 32, "textPrimary", style: FontStyles.Bold);
            var nrt = (RectTransform)number.transform;
            nrt.anchorMin = new Vector2(0, 0);
            nrt.anchorMax = new Vector2(0, 1);
            nrt.pivot = new Vector2(0, 0.5f);
            nrt.offsetMin = Vector2.zero;
            nrt.offsetMax = new Vector2(50, 0);

            var track = UIKit.Rect(row, "Track");
            UIKit.Stretch(track, 64, 4, 0, 4);
            var fill = UIKit.Panel(track, counts[i] > 0 ? "tileCorrect" : "surfaceAlt", "Fill", Look.Raised, 0.4f, 6);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Max(0.08f, counts[i] / (float)max), 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;

            var count = UIKit.Label(fill, counts[i].ToString(), 30, "tileText", TextAlignmentOptions.Right, FontStyles.Bold);
            UIKit.Stretch((RectTransform)count.transform, 0, 0, 16, 0);
        }
    }

    private static bool Contains(System.Collections.Generic.IReadOnlyList<int> list, int value)
    {
        foreach (int v in list)
            if (v == value)
                return true;
        return false;
    }
}
