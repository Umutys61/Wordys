using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Weekly quests window (1.0 Sprint 3, C): each quest with its bar and reward, "200 AL" once done,
/// the week chest under them. Rewards are claimed only here; the chest opens in the chapter chest window.
/// </summary>
public class WeeklyQuestsPopup : Popup
{
    private RectTransform list;
    private TMP_Text subtitle;

    private static SaveData Data => SaveStore.Instance.Data;

    public override Color? Accent => HomeScreen.QuestColor;
    public override Icon? Badge => Icon.Target;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("weekly_popup_title"), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        subtitle = UIKit.Label(card, "", UIKit.CaptionSize, "textSecondary", style: FontStyles.Bold);
        list = UIKit.VStack(card, 16, null, "Quests");
        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary");
        Fill();
    }

    private void Fill()
    {
        var now = DateTime.Now;
        var state = Data.Quests;
        WeeklyQuests.EnsureWeek(state, now, QuestRewards.HighestLevel(Data));
        var left = WeeklyQuests.TimeLeft(now);
        subtitle.text = L.Get("weekly_new_in", (int)left.TotalDays, left.Hours);

        UIKit.Clear(list);
        int claimed = 0;
        foreach (var entry in state.Entries)
        {
            QuestRow(entry);
            if (entry.Claimed)
                claimed++;
        }
        ChestRow(claimed, state.ChestClaimed, WeeklyQuests.WeekChestReady(state, now, QuestRewards.HighestLevel(Data)));
    }

    private void QuestRow(WeeklyQuestEntry entry)
    {
        var def = WeeklyQuests.GetDefinition(entry.Id);
        bool done = entry.Progress >= def.Target;
        bool claimable = done && !entry.Claimed;

        var row = UIKit.Panel(list, "surfaceAlt", entry.Id, Look.Flat);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(22, 22, 18, 18);
        h.spacing = 20;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        if (claimable)
            UIKit.Tint(row, ThemeColors.Get("coin"), 0.14f);
        if (entry.Claimed)
            row.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;

        // Quest icon in a soft box of the quest colour (gold once done).
        var color = claimable ? ThemeColors.Get("coin") : HomeScreen.QuestColor;
        var box = UIKit.Panel(row, "surface", "IconBox", Look.Flat, 0.3f);
        box.GetComponent<ThemedGraphic>().FixedColor = new Color(color.r, color.g, color.b, 0.16f);
        UIKit.Size(box, height: 72, width: 72);
        var icon = UIKit.IconImage(box, IconFor(entry.Id), "accent", 40);
        icon.GetComponent<ThemedGraphic>().FixedColor = color;
        var irt = icon.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = new Vector2(40, 40);
        irt.anchoredPosition = Vector2.zero;

        var middle = UIKit.VStack(row, 10, null, "Text", TextAnchor.MiddleLeft);
        UIKit.Size(middle, width: 0, flexibleWidth: 1);
        var text = UIKit.FitLabel(middle, L.Get(def.TextKey, def.Target), 32, "textPrimary", TextAlignmentOptions.Left);
        text.fontSizeMin = 22;
        UIKit.ProgressBar(middle, out var fill, 16, done ? "coin" : "accent");
        if (!done)
            fill.GetComponent<ThemedGraphic>().FixedColor = HomeScreen.QuestColor;
        UIKit.SetProgress(fill, Mathf.Clamp01(entry.Progress / (float)def.Target));

        if (claimable)
        {
            var button = UIKit.Button(row, $"{def.Reward} {L.Get("weekly_claim")}", null, "coin", "background", BtnSize.Small);
            var label = UIKit.ButtonLabel(button);
            UIKit.Size(button, button.GetComponent<LayoutElement>().preferredHeight,
                Mathf.Ceil(label.GetPreferredValues(label.text).x) + 72);
            button.onClick.AddListener(() => Claim(entry.Id, (RectTransform)button.transform));
        }
        else if (entry.Claimed)
            UIKit.IconImage(row, Icon.Check, "accent", 44);
        else
        {
            var reward = UIKit.HStack(row, 8, null, "Reward", TextAnchor.MiddleRight, expandWidth: false);
            reward.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
            UIKit.Coin(reward, 36);
            var amount = UIKit.Label(reward, def.Reward.ToString(), 32, "coin", style: FontStyles.Bold);
            amount.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    private void ChestRow(int claimed, bool chestClaimed, bool ready)
    {
        var chest = UIKit.Card(list, "Chest", "surface", 14, 22, TextAnchor.MiddleLeft);
        // The card's own hairline in the quest colour marks the chest as the week's goal.
        var q = HomeScreen.QuestColor;
        chest.Find("Hairline").GetComponent<ThemedGraphic>().FixedColor = new Color(q.r, q.g, q.b, 0.6f);

        var row = UIKit.HStack(chest, 20, null, "Row", TextAnchor.MiddleLeft);
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        var gift = UIKit.IconImage(row, Icon.Gift, "accent", 64);
        gift.GetComponent<ThemedGraphic>().FixedColor = HomeScreen.QuestColor;

        var texts = UIKit.VStack(row, 2, null, "Texts", TextAnchor.MiddleLeft);
        UIKit.Size(texts, width: 0, flexibleWidth: 1);
        UIKit.FitLabel(texts, chestClaimed ? L.Get("weekly_chest_done") : L.Get("weekly_chest"), 32, "textPrimary",
            TextAlignmentOptions.Left);
        var hint = UIKit.Label(texts, L.Get("weekly_chest_hint", WeeklyQuests.ChestCoins, WeeklyQuests.ChestHints),
            UIKit.CaptionSize, "textSecondary", TextAlignmentOptions.Left);
        hint.fontSizeMin = 20;

        for (int i = 0; i < WeeklyQuests.QuestsPerWeek; i++)
        {
            // Filled notches in the quest colour; empty ones a faint line colour (seen on light themes too).
            bool filled = i < claimed;
            var notch = UIKit.Panel(row, "textSecondary", "Notch", Look.Flat, 0.5f, alpha: filled ? 1f : 0.25f);
            UIKit.Size(notch, height: 12, width: 34);
            if (filled)
                notch.GetComponent<ThemedGraphic>().FixedColor = HomeScreen.QuestColor;
        }

        if (ready)
            UIKit.Button(chest, L.Get("weekly_open_chest"), OpenChest, "coin", "background", BtnSize.Medium, Icon.Gift);
    }

    private void Claim(string id, RectTransform from)
    {
        int coins = QuestRewards.ClaimQuest(Data, DateTime.Now, id);
        if (coins <= 0)
            return;
        SaveStore.Instance.MarkDirty();
        Services.Analytics?.Log("quest_complete", ("quest", id), ("reward", coins));
        Effects.CoinFly(from, AppUI.Instance.CoinTarget, Mathf.Clamp(coins / 20, 4, 10));
        SfxPlayer.Instance?.Play(Sfx.Coin);
        Haptics.Success();
        Fill();
    }

    private void OpenChest()
    {
        var chest = QuestRewards.ClaimChest(Data, DateTime.Now);
        if (chest == null)
            return;
        SaveStore.Instance.MarkDirty();
        Services.Analytics?.Log("quest_week_done");
        var left = WeeklyQuests.TimeLeft(DateTime.Now);
        var host = Host;
        Close();
        host.Show<ChestPopup>(p => p.Setup(chest, L.Get("weekly_chest_done"), L.Get("weekly_chest"),
            HomeScreen.QuestColor, L.Get("weekly_new_in", (int)left.TotalDays, left.Hours)));
    }

    private static Icon IconFor(string id)
    {
        switch (id)
        {
            case "win_levels": return Icon.Bolt;
            case "win_hard": return Icon.Flame;
            case "daily_solve": return Icon.Calendar;
            case "no_hint": return Icon.Bulb;
            case "fast_win": return Icon.Star;
            case "free_play": return Icon.Grid;
            case "long_word": return Icon.Document;
            default: return Icon.Check;
        }
    }
}
