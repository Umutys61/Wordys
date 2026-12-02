using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Overall progress, rewards ready to claim and achievements grouped by category.
/// </summary>
public class AchievementsScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Achievements;
    public override bool ShowsNav => false;

    private struct Category
    {
        public string Key;
        public Icon Icon;
        public Color Color;
        public AchievementMetric[] Metrics;
    }

    private static readonly Category[] Categories =
    {
        new Category { Key = "ach_cat_words", Icon = Icon.Grid, Color = new Color32(0x12, 0xA8, 0x6B, 255),
            Metrics = new[] { AchievementMetric.WordsFound, AchievementMetric.SolvedInTwo, AchievementMetric.SolvedInOne, AchievementMetric.NoHintWins } },
        new Category { Key = "ach_cat_mastery", Icon = Icon.Target, Color = new Color32(0x0E, 0x8F, 0x86, 255),
            Metrics = new[] { AchievementMetric.ClutchWins, AchievementMetric.BestSharpStreak, AchievementMetric.NoYellowWin } },
        new Category { Key = "ach_cat_streaks", Icon = Icon.Flame, Color = new Color32(0xE8, 0x6A, 0x1E, 255),
            Metrics = new[] { AchievementMetric.BestJourneyStreak } },
        new Category { Key = "ach_cat_hard", Icon = Icon.Bolt, Color = new Color32(0xD8, 0x3A, 0x6E, 255),
            Metrics = new[] { AchievementMetric.HardLevelsWon } },
        new Category { Key = "ach_cat_chapters", Icon = Icon.Trophy, Color = new Color32(0x2F, 0x6F, 0xD8, 255),
            Metrics = new[] { AchievementMetric.ChaptersCompleted } },
        new Category { Key = "ach_cat_daily", Icon = Icon.Calendar, Color = new Color32(0x14, 0x9C, 0xB8, 255),
            Metrics = new[] { AchievementMetric.DailyWordsPlayed, AchievementMetric.BestDailyStreak } },
        new Category { Key = "ach_cat_habit", Icon = Icon.Gift, Color = new Color32(0xE0, 0x8A, 0x12, 255),
            Metrics = new[] { AchievementMetric.BestLoginStreak, AchievementMetric.WeeklyChests, AchievementMetric.ChestsOpened } },
        new Category { Key = "ach_cat_explore", Icon = Icon.Star, Color = new Color32(0x7A, 0x4F, 0xD6, 255),
            Metrics = new[] { AchievementMetric.LengthsSolved, AchievementMetric.LongWins, AchievementMetric.FreePlayWins,
                AchievementMetric.FreePlaySixWins, AchievementMetric.FreePlaySevenWins, AchievementMetric.Bilingual } },
        new Category { Key = "word_chain", Icon = Icon.Grid, Color = new Color32(0x2F, 0x6F, 0xD8, 255),
            Metrics = new[] { AchievementMetric.CompletedWordChains, AchievementMetric.LongestWordChain, AchievementMetric.WordChainVersusWins } },
        new Category { Key = "ach_cat_collection", Icon = Icon.Palette, Color = new Color32(0xC4, 0x4F, 0xB0, 255),
            Metrics = new[] { AchievementMetric.ThemesOwned, AchievementMetric.VocabularyWords } },
        new Category { Key = "ach_cat_secret", Icon = Icon.Lock, Color = new Color32(0x5A, 0x60, 0x78, 255),
            Metrics = new[] { AchievementMetric.NightWin, AchievementMetric.EarlyWin, AchievementMetric.LuckyHardWin } },
    };

    private static readonly Color Bronze = new Color32(0xD9, 0x8A, 0x4E, 255);
    private static readonly Color Silver = new Color32(0xB8, 0xC4, 0xD0, 255);
    private static readonly Color Gold = new Color32(0xFF, 0xC8, 0x43, 255);

    private const float BadgeSize = 88;

    private RectTransform list, readySection, readyRows;
    private readonly Dictionary<string, RectTransform> categorySlots = new Dictionary<string, RectTransform>();

    private static SaveData Data => SaveStore.Instance.Data;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);

        var header = UIKit.HStack(content, 20, new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 0, 0), "Header",
            TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Top(header, 110);
        header.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        UIKit.IconButton(header, Icon.Back, () => AppUI.Instance.Back());
        var title = UIKit.FitLabel(header, L.Get("achievements"), UIKit.TitleSize, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(title, flexibleWidth: 1);

        var scroll = UIKit.ScrollList(content, out list, 18);
        UIKit.Stretch((RectTransform)scroll.transform, 0, 120, 0, 0);
    }

    public override void OnShow() => Rebuild();

    private void Rebuild()
    {
        UIKit.Clear(list);
        categorySlots.Clear();
        Summary();
        readySection = UIKit.VStack(list, 18, null, "ReadyRewards");
        UIKit.SectionLabel(readySection, L.Get("ach_ready_rewards"));
        UIKit.Button(readySection, L.Get("claim_all"), ClaimAll, "accent", "accentText", BtnSize.Medium, Icon.Coin, "coin");
        readyRows = UIKit.VStack(readySection, 18, null, "Rewards");
        foreach (var cat in Categories)
        {
            // In the category's metric order, then by target (tiers I, II, III one after another).
            var defs = Achievements.All.Where(a => cat.Metrics.Contains(a.Metric))
                .OrderBy(a => System.Array.IndexOf(cat.Metrics, a.Metric)).ThenBy(a => a.Target).ToList();
            if (defs.Count == 0)
                continue;
            var group = UIKit.VStack(list, 18, null, cat.Key);
            UIKit.SectionLabel(group, L.Get(cat.Key));
            bool hasRows = false;
            foreach (var a in defs)
            {
                if (Achievements.CanClaim(Data, a))
                {
                    Row(readyRows, a, cat);
                    // Keep the original order for when the collected reward returns to its category.
                    var slot = UIKit.Rect(group, a.Id);
                    slot.gameObject.SetActive(false);
                    categorySlots.Add(a.Id, slot);
                }
                else
                {
                    Row(group, a, cat);
                    hasRows = true;
                }
            }
            group.gameObject.SetActive(hasRows);
        }
        readySection.gameObject.SetActive(categorySlots.Count > 0);
    }

    // ---- summary ---------------------------------------------------------------

    private void Summary()
    {
        var d = Data;
        int done = Achievements.UnlockedCount(d), total = Achievements.All.Length;

        var card = UIKit.Card(list, "Summary", "surface", 0, 28);
        var row = UIKit.HStack(card, 26, null, "Row", TextAnchor.MiddleLeft, expandWidth: false);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

        var count = UIKit.Panel(row, "coin", "Count", Look.Flat, 0.5f, 0);
        UIKit.Size(count, height: 128, width: 128);
        var countText = UIKit.FitLabel(count, $"{done}/{total}", 42, "background");
        UIKit.Stretch((RectTransform)countText.transform, 10, 0, 10, 10);

        var texts = UIKit.VStack(row, 10, null, "Texts", TextAnchor.MiddleLeft);
        UIKit.Size(texts, flexibleWidth: 1);
        UIKit.FitLabel(texts, L.Get("ach_overall"), 38, "textPrimary", TextAlignmentOptions.Left);
        UIKit.ProgressBar(texts, out var fill, 28, "coin");
        UIKit.SetProgress(fill, done / (float)total);
    }

    // ---- rows --------------------------------------------------------------------

    private RectTransform Row(Transform parent, AchievementDef a, Category cat)
    {
        var d = Data;
        var lang = GameSettings.Language;
        bool claimable = Achievements.CanClaim(d, a);
        bool claimed = Achievements.IsClaimed(d, a);
        // Hidden achievements stay a mystery ("???", lock) until they are unlocked.
        bool secret = a.Hidden && !Achievements.IsUnlocked(d, a);

        var card = UIKit.FlatCard(parent, "surface", a.Id, alpha: claimed ? 0.55f : 1f);
        var row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(24, 24, 22, 22);
        row.spacing = 22;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;

        var badge = UIKit.IconBadge(card, secret ? Icon.Lock : cat.Icon, "accent", "accentText", BadgeSize);
        UIKit.TintBadge(badge, claimed ? Color.Lerp(cat.Color, Color.gray, 0.6f) : cat.Color);

        var texts = UIKit.VStack(card, 6, null, "Texts", TextAnchor.MiddleLeft);
        UIKit.Size(texts, flexibleWidth: 1);
        var nameLine = UIKit.HStack(texts, 12, null, "Name", TextAnchor.MiddleLeft, expandWidth: false);
        nameLine.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        var name = UIKit.Label(nameLine, secret ? "???" : a.Name(lang), 36, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        name.textWrappingMode = TextWrappingModes.NoWrap;
        TierChip(nameLine, a);

        if (secret)
        {
            UIKit.Label(texts, L.Get("ach_secret_desc"), 28, "textSecondary", TextAlignmentOptions.Left, FontStyles.Italic);
        }
        else if (claimable || claimed)
        {
            UIKit.Label(texts, a.Description(lang), 28, "textSecondary", TextAlignmentOptions.Left);
        }
        else
        {
            int progress = Achievements.Progress(d, a);
            var line = UIKit.HStack(texts, 10, null, "Line", TextAnchor.MiddleLeft);
            var desc = UIKit.FitLabel(line, a.Description(lang), 28, "textSecondary", TextAlignmentOptions.Left, FontStyles.Normal);
            UIKit.Size(desc, flexibleWidth: 1);
            var count = UIKit.Label(line, $"{progress}/{a.Target}", 28, "textPrimary", TextAlignmentOptions.Right, FontStyles.Bold);
            count.textWrappingMode = TextWrappingModes.NoWrap;
            UIKit.ProgressBar(texts, out var fill, 26);
            UIKit.SetProgress(fill, progress / (float)a.Target);
        }

        if (claimable)
        {
            var claim = UIKit.Button(card, "+" + a.Reward, () => Claim(a), "accent", "accentText", BtnSize.Small, Icon.Coin, "coin");
            UIKit.Size(claim, height: 96, width: 200);
        }
        else if (claimed)
        {
            UIKit.IconBadge(card, Icon.Check, "accent", "accentText", 64);
        }
        else
        {
            var reward = UIKit.HStack(card, 6, null, "Reward", TextAnchor.MiddleRight, expandWidth: false);
            reward.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
            UIKit.Coin(reward, 34);
            var text = UIKit.Label(reward, a.Reward.ToString(), 30, "textSecondary", style: FontStyles.Bold);
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }
        return card;
    }

    /// <summary>Bronze / silver / gold tag for achievements that come in tiers (same metric, rising targets).</summary>
    private static void TierChip(Transform parent, AchievementDef a)
    {
        var tiers = Achievements.All.Where(x => x.Metric == a.Metric).OrderBy(x => x.Target).ToList();
        if (tiers.Count < 2)
            return;
        int tier = Mathf.Min(tiers.IndexOf(a), 2);
        Color color = tier == 0 ? Bronze : tier == 1 ? Silver : Gold;
        string key = tier == 0 ? "tier_bronze" : tier == 1 ? "tier_silver" : "tier_gold";

        var chip = UIKit.Rect(parent, "Tier");
        var back = UIKit.Panel(chip, "surfaceAlt", "Back", Look.Flat, 0.5f);
        back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        UIKit.Stretch(back);
        back.GetComponent<ThemedGraphic>().FixedColor = new Color(color.r, color.g, color.b, 0.2f);
        var h = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(14, 14, 2, 2);
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false; // otherwise the chip claims all spare width in the name line
        chip.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0;
        var label = UIKit.Label(chip, L.Get(key), 22, "textPrimary", style: FontStyles.Bold);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.characterSpacing = 4;
        UIKit.Fixed(label, color);
    }

    // ---- claiming -----------------------------------------------------------------

    private void Claim(AchievementDef a)
    {
        int added = Achievements.Claim(Data, a);
        if (added <= 0)
            return;
        Collected(readyRows.Find(a.Id) as RectTransform, added, new[] { a });
    }

    private void ClaimAll()
    {
        int added = 0;
        var claimed = Achievements.All.Where(x => Achievements.CanClaim(Data, x)).ToList();
        foreach (var a in claimed)
            added += Achievements.Claim(Data, a);
        if (added <= 0)
            return;
        Effects.Toast(L.Get("plus_n", added));
        Collected(readySection, added, claimed);
    }

    /// <summary>
    /// Coins fly first; the save is written after they land, and only the touched rows are rebuilt
    /// (rebuilding the whole list and writing the file in the same frame made the claim stutter on phones).
    /// </summary>
    private void Collected(RectTransform from, int added, IReadOnlyList<AchievementDef> claimed)
    {
        SaveStore.Instance.MarkDirty(saveDelay: 1.2f);
        SfxPlayer.Instance?.Play(Sfx.Chest);
        if (from != null && AppUI.Instance.TopBar != null)
            Effects.CoinFly(from, AppUI.Instance.TopBar.CoinIcon, Mathf.Clamp(added / 25, 3, 12));

        foreach (var a in claimed)
        {
            if (!categorySlots.Remove(a.Id, out var slot))
                continue;
            var ready = readyRows.Find(a.Id);
            ready.gameObject.SetActive(false);
            Object.Destroy(ready.gameObject);

            var cat = Categories.FirstOrDefault(c => c.Metrics.Contains(a.Metric));
            var group = slot.parent;
            Row(group, a, cat).SetSiblingIndex(slot.GetSiblingIndex());
            Object.Destroy(slot.gameObject);
            group.gameObject.SetActive(true);
        }
        readySection.gameObject.SetActive(categorySlots.Count > 0);
    }
}
