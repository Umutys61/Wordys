using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Home screen weekly quests card "A1 · Detaylı" (1.0 Sprint 3, C): the three quests with a bar and a count
/// (or "AL" when done), the week chest notches under them, a gold dot when something can be claimed.
/// The whole card opens the quests window; rewards are claimed only there.
/// </summary>
public class WeeklyQuestCard : MonoBehaviour
{
    private const float RowHeight = 52;

    private RectTransform content, dot;
    private Color color;
    private DateTime shownDate;

    public static WeeklyQuestCard Create(Transform parent, Color color, Action onTap)
    {
        var rt = UIKit.Card(parent, "WeeklyQuests", spacing: 0, padding: 0);
        var img = rt.GetComponent<Image>();
        img.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        var colors = button.colors;
        colors.pressedColor = colors.highlightedColor = colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            SfxPlayer.Instance?.Play(Sfx.Button);
            onTap?.Invoke();
        });
        UIKit.CornerGlow(rt, color);

        var card = rt.gameObject.AddComponent<WeeklyQuestCard>();
        card.color = color;
        card.content = UIKit.VStack(rt, 14, new RectOffset(28, 28, 22, 24), "Content", TextAnchor.UpperLeft);
        PressSink.Add(rt.gameObject, card.content);

        // Something to claim: a gold dot on the top-right corner.
        card.dot = UIKit.Panel(rt, "coin", "Dot", Look.Flat, 0.5f);
        card.dot.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        card.dot.anchorMin = card.dot.anchorMax = new Vector2(1, 1);
        card.dot.sizeDelta = new Vector2(22, 22);
        card.dot.anchoredPosition = new Vector2(-22, -22);
        return card;
    }

    /// <summary>
    /// Called every second while Home is open: redraws only when the date changed since the last draw
    /// (days left, "Son gün!" on Sunday, a new week on Monday).
    /// </summary>
    public void RefreshIfDayChanged(SaveData d, DateTime localNow)
    {
        if (localNow.Date != shownDate)
            Refresh(d, localNow);
    }

    /// <summary>Starts the week if needed (new Monday) and redraws the card.</summary>
    public void Refresh(SaveData d, DateTime localNow)
    {
        shownDate = localNow.Date;
        var state = d.Quests;
        WeeklyQuests.EnsureWeek(state, localNow, QuestRewards.HighestLevel(d));
        dot.gameObject.SetActive(WeeklyQuests.ClaimableCount(state, localNow) > 0);

        UIKit.Clear(content);
        Header(WeeklyQuests.TimeLeft(localNow));
        int claimed = 0;
        foreach (var entry in state.Entries)
        {
            QuestRow(entry);
            if (entry.Claimed)
                claimed++;
        }
        ChestLine(claimed, state.ChestClaimed);
    }

    private void Header(TimeSpan left)
    {
        var head = Row("Head", 64, 16);
        UIKit.TintBadge(UIKit.IconBadge(head, Icon.Target, "accent", "accentText", 60), color);
        var title = UIKit.FitLabel(head, L.Get("weekly_title"), 32, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(title, flexibleWidth: 1);

        bool lastDay = left.TotalDays < 1;
        string role = lastDay ? "coin" : "textSecondary";
        UIKit.IconImage(head, Icon.Clock, role, 30);
        var days = UIKit.Label(head, lastDay ? L.Get("weekly_last_day") : L.Get("weekly_days_left", (int)left.TotalDays),
            26, role, TextAlignmentOptions.Right, FontStyles.Bold);
        days.textWrappingMode = TextWrappingModes.NoWrap;
        // Room for the dot in the corner.
        UIKit.Size(UIKit.Rect(head, "DotSpace"), width: 18);
    }

    private void QuestRow(WeeklyQuestEntry entry)
    {
        var def = WeeklyQuests.GetDefinition(entry.Id);
        bool done = entry.Progress >= def.Target;
        var row = Row(entry.Id, RowHeight, 18);
        if (entry.Claimed)
            row.gameObject.AddComponent<CanvasGroup>().alpha = 0.5f;

        var text = UIKit.FitLabel(row, L.Get(def.TextKey, def.Target), 28, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        text.fontSizeMin = 20;
        UIKit.Size(text, width: 0, flexibleWidth: 1.7f);

        UIKit.ProgressBar(row, out var fill, 16, done ? "coin" : "accent");
        if (!done)
            fill.GetComponent<ThemedGraphic>().FixedColor = color;
        UIKit.SetProgress(fill, Mathf.Clamp01(entry.Progress / (float)def.Target));
        UIKit.Size(fill.parent.GetComponent<Image>(), height: 16, width: 0, flexibleWidth: 1);

        // Right column, fixed width so the bars line up: count, "AL" or a tick.
        var end = UIKit.HStack(row, 0, null, "End", TextAnchor.MiddleRight, expandWidth: false);
        end.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        UIKit.Size(end, width: 96);
        if (entry.Claimed)
            UIKit.IconImage(end, Icon.Check, "accent", 34);
        else if (done)
        {
            var pill = UIKit.Pill(end, "coin", "Claim", 4);
            pill.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(16, 16, 2, 6);
            var label = UIKit.Label(pill, L.Get("weekly_claim"), 24, "background", style: FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }
        else
        {
            var count = UIKit.Label(end, $"{Math.Min(entry.Progress, def.Target)}/{def.Target}", 26, "textSecondary",
                TextAlignmentOptions.Right, FontStyles.Bold);
            count.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    private void ChestLine(int claimed, bool chestClaimed)
    {
        var line = UIKit.Panel(content, "textSecondary", "Line", Look.Flat, 0, alpha: 0.15f);
        UIKit.Size(line, height: 2);

        var row = Row("Chest", 40, 12);
        var gift = UIKit.IconImage(row, Icon.Gift, "accent", 30);
        gift.GetComponent<ThemedGraphic>().FixedColor = color;
        bool ready = claimed >= WeeklyQuests.QuestsPerWeek && !chestClaimed;
        string key = chestClaimed ? "weekly_chest_done" : ready ? "weekly_chest_ready" : "weekly_chest_line";
        var label = UIKit.FitLabel(row, L.Get(key), 24, ready ? "coin" : "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);
        UIKit.Size(label, flexibleWidth: 1);

        for (int i = 0; i < WeeklyQuests.QuestsPerWeek; i++)
        {
            // Filled notches in the quest colour; empty ones a faint line colour (seen on light themes too).
            bool filled = i < claimed;
            var notch = UIKit.Panel(row, "textSecondary", "Notch", Look.Flat, 0.5f, alpha: filled ? 1f : 0.25f);
            UIKit.Size(notch, height: 10, width: 30);
            if (filled)
                notch.GetComponent<ThemedGraphic>().FixedColor = color;
        }
    }

    /// <summary>A left-aligned row of the card whose children keep their own height (centred vertically).</summary>
    private RectTransform Row(string name, float height, float spacing)
    {
        var row = UIKit.HStack(content, spacing, null, name, TextAnchor.MiddleLeft);
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        UIKit.Size(row, height: height);
        return row;
    }
}
