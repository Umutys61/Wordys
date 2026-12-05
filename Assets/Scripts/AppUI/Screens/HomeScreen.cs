using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Home "hub" (spec §9 B): tile logo, chapter card, big PLAY button and four cards
/// (daily word, daily reward, free play, how to play), banner space at the bottom.
/// Achievements come in 1.1; until then their slot teaches the rules instead of saying "coming soon".
/// </summary>
public class HomeScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Home;

    private static readonly string[] LogoRoles = { "tileCorrect", "tileWrongPlace", "tileCorrect", "tileAbsent", "tileCorrect", "tileWrongPlace" };

    private TMP_Text chapterNumber, chapterTitle, chapterCount, chapterChest, hardText;
    private GameObject hardBadge;
    private float nextLogoWave;
    private ThemedGraphic chapterBadge, chapterBadgeIcon, chapterNumberColor, chapterFillColor;
    private RectTransform chapterFill, logo;
    private ThemedGraphic[] roadNodes, roadNodeTexts, roadLinks;
    private TMP_Text roadCaption;
    private Button playButton;
    private TMP_Text dailyStatus, dailySub, loginStatus, loginSub, freeStatus, freeSub, achStatus, achSub;
    private ThemedGraphic achSubColor;
    private ThemedGraphic dailyStatusColor, loginStatusColor;
    private RectTransform adArea, homeStack;
    private WeeklyQuestCard weeklyCard;
    private float nextRefresh;
    private bool bannerPending;

    /// <summary>
    /// Empty strip (canvas units, about 18 dp on a 1080 px wide phone) kept free of anything tappable below the
    /// banner (bottom tabs) and above it (home cards). AdMob names closeness to buttons and navigation as a main
    /// cause of accidental ad clicks and asks for a non-clickable buffer; it gives no exact size.
    /// </summary>
    private const float BannerGap = 48;

    private static SaveData Data => SaveStore.Instance.Data;

    // Hub card colours (fixed, like the settings and achievement badges): each card is recognisable.
    private static readonly Color DailyColor = new Color32(0x12, 0xA8, 0x6B, 255);
    private static readonly Color RewardColor = new Color32(0xE0, 0xA0, 0x1A, 255);
    private static readonly Color FreeColor = new Color32(0x2F, 0x6F, 0xD8, 255);
    private static readonly Color AchievementColor = new Color32(0x7A, 0x4F, 0xD6, 255);
    public static readonly Color QuestColor = new Color32(0xE2, 0x56, 0x8F, 255);


    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);

        // Centred vertically: on tall phones the spare height is shared above and below; on short ones
        // (16:9) the page scrolls.
        var scroll = UIKit.ScrollList(content, out var stack, UIKit.Gap + 6,
            new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 8, 20));
        homeStack = (RectTransform)scroll.transform;
        // No rubber band: a page that fits stays still under the finger.
        scroll.movementType = ScrollRect.MovementType.Clamped;
        UIKit.Stretch(homeStack);
        stack.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        stack.gameObject.AddComponent<LayoutElement>();
        stack.gameObject.AddComponent<FillViewport>();

        BuildLogo(stack);
        BuildChapterCard(stack);

        playButton = UIKit.Button(stack, "", () => AppUI.Instance.Menu.OnPlayJourney(), size: BtnSize.Hero, icon: Icon.Play);
        BuildHardBadge(playButton.transform);

        var row1 = UIKit.HStack(stack, UIKit.Gap, null, "Row1");
        UIKit.Size(row1, height: 230);
        CardButton(row1, Icon.Calendar, DailyColor, L.Get("daily_word"), () => AppUI.Instance.Popups.Show<DailyArchivePopup>(), out dailyStatus, out dailySub);
        dailyStatusColor = dailyStatus.GetComponent<ThemedGraphic>();
        CardButton(row1, Icon.Gift, RewardColor, L.Get("daily_reward"), OpenDailyReward, out loginStatus, out loginSub);
        loginStatusColor = loginStatus.GetComponent<ThemedGraphic>();

        var row2 = UIKit.HStack(stack, UIKit.Gap, null, "Row2");
        UIKit.Size(row2, height: 230);
        CardButton(row2, Icon.Grid, FreeColor, L.Get("game_modes"), () => AppUI.Instance.Popups.Show<GameModesPopup>(), out freeStatus, out freeSub);
        CardButton(row2, Icon.Trophy, AchievementColor, L.Get("achievements"), () => AppUI.Instance.Show(AppScreen.Achievements),
            out achStatus, out achSub);
        achSubColor = achSub.GetComponent<ThemedGraphic>();

        weeklyCard = WeeklyQuestCard.Create(stack, QuestColor, OpenWeeklyQuests);

        var ad = UIKit.Rect(content, "AdArea");
        UIKit.Bottom(ad, 0, BannerGap, UIKit.Margin, UIKit.Margin);
        adArea = ad;
        adArea.gameObject.SetActive(false);
    }

    /// <summary>"WORDYS" spelled in raised letter tiles, coloured like a solved guess.</summary>
    private void BuildLogo(Transform parent)
    {
        logo = UIKit.HStack(parent, 12, null, "Logo", TextAnchor.MiddleCenter, expandWidth: false);
        UIKit.Size(logo, height: 118);
        const string word = "WORDYS";
        for (int i = 0; i < word.Length; i++)
        {
            var tile = UIKit.Panel(logo, LogoRoles[i], word[i].ToString(), Look.Tile, edge: 10);
            UIKit.Size(tile, height: 112, width: 112);
            var letter = UIKit.Label(tile, word[i].ToString(), 68, "tileText", style: FontStyles.Bold);
            UIKit.Stretch((RectTransform)letter.transform, 0, 0, 0, 10);
        }
    }

    /// <summary>"Hard · 2×" sticker on the PLAY button's top-right corner, shown on hard levels.</summary>
    private void BuildHardBadge(Transform button)
    {
        // The PLAY button clips its children (shine mask), so the sticker lives on a holder that
        // follows the button from outside and can stick out over its edge.
        var holder = UIKit.Rect(button.parent, "HardBadgeHolder");
        holder.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var follow = holder.gameObject.AddComponent<FollowRect>();
        follow.Target = (RectTransform)button;

        // Straight, flat capsule sitting on the button's top edge (the tilted raised pill looked crooked).
        var badge = UIKit.Tag(holder, "danger", "HardBadge", 18, 4, 6);
        var fitter = badge.gameObject.AddComponent<ContentSizeFitter>();
        // Width follows the text; height is fixed (Baloo's tall line box would make the capsule a blob).
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        badge.anchorMin = badge.anchorMax = new Vector2(1, 1);
        badge.pivot = new Vector2(1, 0.5f);
        badge.sizeDelta = new Vector2(0, 46);
        badge.anchoredPosition = new Vector2(-28, 0);
        UIKit.IconImage(badge, Icon.Flame, "accentText", 26);
        hardText = UIKit.Label(badge, "", 24, "accentText", style: FontStyles.Bold);
        hardText.textWrappingMode = TextWrappingModes.NoWrap;
        hardBadge = badge.gameObject;
    }

    private void BuildChapterCard(Transform parent)
    {
        // Card "A · Düz": the chapter colour lives in the badge, the chapter number and the bar.
        var card = UIKit.Card(parent, "ChapterCard", spacing: 16, padding: 28);

        var header = UIKit.HStack(card, 20, null, "Header", TextAnchor.MiddleLeft, expandWidth: false);
        header.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        var badge = UIKit.IconBadge(header, Icon.Gift, "coin", "background", 84);
        chapterBadge = badge.GetComponent<ThemedGraphic>();
        chapterBadgeIcon = badge.GetComponentsInChildren<ThemedGraphic>()[1];

        var titles = UIKit.VStack(header, 2, null, "Titles", TextAnchor.MiddleLeft);
        UIKit.Size(titles, flexibleWidth: 1);
        chapterNumber = UIKit.Label(titles, "", UIKit.CaptionSize, "accent", TextAlignmentOptions.Left, FontStyles.Bold);
        chapterNumberColor = chapterNumber.GetComponent<ThemedGraphic>();
        chapterTitle = UIKit.FitLabel(titles, "", UIKit.HeadingSize, "textPrimary", TextAlignmentOptions.Left);

        chapterCount = UIKit.Label(header, "", 40, "textSecondary", TextAlignmentOptions.Right, FontStyles.Bold);
        chapterCount.textWrappingMode = TextWrappingModes.NoWrap;

        var progress = UIKit.HStack(card, 14, null, "ChestProgress", TextAnchor.MiddleLeft, expandWidth: false);
        progress.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        var track = UIKit.ProgressBar(progress, out chapterFill, 34);
        UIKit.Size(track, width: 0, flexibleWidth: 1);
        chapterFillColor = chapterFill.GetComponent<ThemedGraphic>();

        var destination = UIKit.HStack(progress, 8, null, "ChestGoal", TextAnchor.MiddleRight, expandWidth: false);
        destination.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        chapterChest = UIKit.FitLabel(destination, "", UIKit.CaptionSize, "textPrimary", TextAlignmentOptions.Right);
        UIKit.Size(chapterChest, width: 242);
        UIKit.IconBadge(destination, Icon.Chest, "surfaceAlt", "textPrimary", 60);

        BuildLengthRoad(card);
    }

    /// <summary>
    /// Word-length road under the chapter bar: 4 ━ 5 ━ 6 ━ 7 (open ones in the chapter colour) and how many
    /// levels are left until the next length, so players know longer words are coming.
    /// </summary>
    private void BuildLengthRoad(Transform card)
    {
        var steps = LevelRules.LengthSteps;
        var row = UIKit.HStack(card, 14, null, "LengthRoad", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Size(row, height: 48);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

        var nodes = UIKit.HStack(row, 0, null, "Nodes", TextAnchor.MiddleLeft, expandWidth: false);
        nodes.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        roadNodes = new ThemedGraphic[steps.Length];
        roadNodeTexts = new ThemedGraphic[steps.Length];
        roadLinks = new ThemedGraphic[steps.Length - 1];
        for (int i = 0; i < steps.Length; i++)
        {
            if (i > 0)
            {
                var link = UIKit.Panel(nodes, "surfaceAlt", "Link", Look.Flat, 0.5f, 0);
                UIKit.Size(link, height: 6, width: 26);
                roadLinks[i - 1] = link.GetComponent<ThemedGraphic>();
            }
            var node = UIKit.Panel(nodes, "surfaceAlt", "Node" + steps[i].length, Look.Flat, 0.5f, 0);
            UIKit.Size(node, height: 44, width: 44);
            var text = UIKit.Label(node, steps[i].length.ToString(), 26, "textSecondary", style: FontStyles.Bold);
            UIKit.Stretch((RectTransform)text.transform);
            roadNodes[i] = node.GetComponent<ThemedGraphic>();
            roadNodeTexts[i] = text.GetComponent<ThemedGraphic>();
        }

        roadCaption = UIKit.FitLabel(row, "", UIKit.CaptionSize, "textSecondary", TextAlignmentOptions.Right, FontStyles.Bold);
        UIKit.Size(roadCaption, flexibleWidth: 1);
    }

    private void RefreshLengthRoad(int level, Color color)
    {
        var steps = LevelRules.LengthSteps;
        var next = LevelRules.NextLength(level);
        for (int i = 0; i < steps.Length; i++)
        {
            bool open = level >= steps[i].level;
            bool isNext = steps[i].length == next.length;
            // Open: filled in the chapter colour. Next: ring of the chapter colour (text). Later: quiet grey.
            roadNodes[i].FixedColor = open ? color : (Color?)null;
            roadNodes[i].Role = "surfaceAlt";
            roadNodeTexts[i].FixedColor = open ? Color.white : isNext ? color : (Color?)null;
            roadNodeTexts[i].Role = "textSecondary";
            if (i > 0)
                roadLinks[i - 1].FixedColor = open ? color : (Color?)null;
        }

        int left = next.level - level;
        roadCaption.text = next.length == 0 ? L.Get("length_all_open")
            : left == 1 ? L.Get("length_next_one", next.length)
            : L.Get("length_next", next.length, left);
    }

    /// <summary>
    /// Shortcut tile "B · Köşeden renk sızan": flat card whose own colour seeps in from the top-left
    /// corner; icon badge, title, status line and a small line under it. Shrinks a little while held.
    /// </summary>
    private static Button CardButton(Transform parent, Icon icon, Color color, string title, Action onClick,
        out TMP_Text status, out TMP_Text sub)
    {
        var rt = UIKit.FlatCard(parent, "surface", title);
        var img = rt.GetComponent<Image>();
        img.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        var colors = button.colors;
        colors.disabledColor = new Color(1, 1, 1, 0.55f);
        colors.pressedColor = colors.highlightedColor = colors.selectedColor = Color.white;
        button.colors = colors;
        if (onClick != null)
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Instance?.Play(Sfx.Button);
                onClick();
            });
        UIKit.EqualWidth(rt);
        UIKit.CornerGlow(rt, color);

        var content = UIKit.VStack(rt, 10, new RectOffset(24, 20, 20, 20), "Content", TextAnchor.MiddleLeft);
        UIKit.Stretch(content);

        // Badge and title on one row; status lines span the card width.
        var head = UIKit.HStack(content, 14, null, "Head", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Size(head, height: 72);
        head.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        UIKit.TintBadge(UIKit.IconBadge(head, icon, "accent", "accentText", 68), color);
        var titleLabel = UIKit.FitLabel(head, title, 34, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(titleLabel, flexibleWidth: 1);
        titleLabel.textWrappingMode = TextWrappingModes.Normal;
        titleLabel.fontSizeMin = 24;

        status = UIKit.FitLabel(content, "", 30, "textSecondary", TextAlignmentOptions.Left);
        sub = UIKit.FitLabel(content, "", 26, "textSecondary", TextAlignmentOptions.Left, FontStyles.Normal);

        PressSink.Add(rt.gameObject, content);
        return button;
    }

    public override void OnShow()
    {
        AppUI.Instance.Popups.OnClosed += Refresh;
        AppUI.Instance.Popups.OnOpened += UpdateBanner;
        Services.Ads.OnStateChanged += QueueBannerUpdate;
        SaveStore.Instance.OnChanged += QueueBannerUpdate;
        Refresh();
        AnimateLogo();
        LaunchScreen.WhenGone(() => AchievementToast.Check(0.6f));
        LaunchScreen.WhenGone(QueueBannerUpdate);

        int highest = Data.Journey(GameSettings.Language).HighestLevel;
        var save = SaveStore.Instance;

        // A streak shield saved the daily streak in the last round: say so once.
        var daily = Data.DailyFor(GameSettings.Language);
        if (daily.ShieldsJustUsed > 0)
        {
            Effects.Toast(L.Get("shield_used", daily.ShieldsJustUsed, daily.Streak));
            Services.Analytics?.Log("streak_freeze_used", ("shields", daily.ShieldsJustUsed), ("streak", daily.Streak));
            daily.ShieldsJustUsed = 0;
            save.MarkDirty();
        }

        // Starter pack: opens by itself once, back on the home screen after the first levels.
        if (!AppUI.Instance.FirstHomeShow && !AppUI.Instance.Popups.IsOpen &&
            StarterOffer.ShouldPopUp(Data, EconomyConfig.Default, Services.Now, highest - 1))
        {
            Data.StarterOfferShown = true;
            save.MarkDirty();
            Services.Analytics?.Log("starter_pack_shown");
            AppUI.Instance.Popups.Show<StarterPackPopup>();
            return;
        }

        // One system prompt per visit at most: the review sheet first (later levels), else notifications.
        if (!ReviewPrompt.MaybeAsk(highest) && highest > 3 && GameSettings.Notifications)
            NotificationScheduler.AskOnce();

        if (AppUI.Instance.FirstHomeShow && (save.WritesBlocked || save.RecoveredBackup || save.DiscardedCorrupt))
        {
            string warning = save.WritesBlocked ? "save_read_only" : save.RecoveredBackup ? "save_recovered" : "save_reset";
            LaunchScreen.WhenGone(() => Effects.Toast(L.Get(warning)));
            return;
        }

        // New players can claim from the card while the first round introduces the rules.
        if (AppUI.Instance.FirstHomeShow && Data.Settings.TutorialSeen &&
            LoginCalendar.GetStatus(Data.Login, DateTime.Now).CanClaim)
            OpenDailyReward();
    }

    public override void OnHide()
    {
        AppUI.Instance.Popups.OnClosed -= Refresh;
        AppUI.Instance.Popups.OnOpened -= UpdateBanner;
        if (Services.Ads != null)
            Services.Ads.OnStateChanged -= QueueBannerUpdate;
        if (SaveStore.Instance != null)
            SaveStore.Instance.OnChanged -= QueueBannerUpdate;
        Services.Ads?.SetBanner(false, default);
    }

    private void OnDestroy()
    {
        if (Services.Ads != null)
            Services.Ads.OnStateChanged -= QueueBannerUpdate;
        if (SaveStore.Instance != null)
            SaveStore.Instance.OnChanged -= QueueBannerUpdate;
        if (AppUI.Instance != null && AppUI.Instance.Popups != null)
        {
            AppUI.Instance.Popups.OnClosed -= Refresh;
            AppUI.Instance.Popups.OnOpened -= UpdateBanner;
        }
    }

    /// <summary>Logo tiles hop one after another when the screen opens.</summary>
    private void AnimateLogo()
    {
        if (logo == null)
            return;
        for (int i = 0; i < logo.childCount; i++)
            Tween.Punch(logo.GetChild(i), 0.12f, 0.28f, i * 0.06f);
    }

    /// <summary>Banner only on the home screen, inside the reserved area, unless ads were removed (spec §7.4).</summary>
    private void UpdateBanner()
    {
        if (Services.Ads == null)
            return;
        // Native banners draw above the UI, so hide it while a popup is open.
        bool request = !Data.AdsRemoved && isActiveAndEnabled && !AppUI.Instance.Popups.IsOpen && !LaunchScreen.IsShowing;
        bool show = request && Services.Ads.BannerReady;
        float height = 0;
        if (show)
        {
            var size = Services.Ads.BannerSizePixels;
            show = size.x <= ScreenRect(adArea).width;
            if (show)
                height = Mathf.Ceil(size.y / AppUI.Instance.Canvas.scaleFactor);
        }
        if (adArea.rect.height != height)
        {
            adArea.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            // Cards end a full gap above the banner; the banner sits a full gap above the bottom tabs.
            UIKit.Stretch(homeStack, bottom: show ? BannerGap + height + BannerGap : 0);
        }
        adArea.gameObject.SetActive(show);
        Services.Ads.SetBanner(request, show ? ScreenRect(adArea) : default);
    }

    private void QueueBannerUpdate() => bannerPending = true;

    private void OnRectTransformDimensionsChange() => QueueBannerUpdate();

    private readonly Vector3[] bannerCorners = new Vector3[4];

    private Rect ScreenRect(RectTransform rt)
    {
        rt.GetWorldCorners(bannerCorners); // overlay canvas: world = screen pixels
        return new Rect(bannerCorners[0].x, bannerCorners[0].y,
            bannerCorners[2].x - bannerCorners[0].x, bannerCorners[2].y - bannerCorners[0].y);
    }

    private void LateUpdate()
    {
        // Place the banner once the layout has its final size (first frame after showing).
        if (bannerPending)
        {
            bannerPending = false;
            UpdateBanner();
        }
    }

    private void OpenDailyReward()
    {
        if (!AppUI.Instance.Popups.Has<DailyRewardPopup>())
            AppUI.Instance.Popups.Show<DailyRewardPopup>();
    }

    private void Update()
    {
        // Once a second: the daily-word countdown, and a new day flips the cards.
        if (Time.unscaledTime < nextRefresh)
            return;
        nextRefresh = Time.unscaledTime + 1f;
        RefreshCards();

        // Every few seconds the logo tiles do a little wave, so the screen never feels frozen.
        if (Time.unscaledTime >= nextLogoWave)
        {
            if (nextLogoWave > 0)
                AnimateLogo();
            nextLogoWave = Time.unscaledTime + 7f;
        }
    }

    private void OpenWeeklyQuests() => AppUI.Instance.Popups.Show<WeeklyQuestsPopup>();

    private void Refresh()
    {
        if (SaveStore.Instance == null)
            return;

        var lang = GameSettings.Language;
        var journey = Data.Journey(lang);
        var chapter = HubSummary.Chapter(journey);
        var info = Chapters.Get(chapter.Chapter);
        var color = ThemeColors.Chapter(chapter.Chapter);
        chapterNumber.text = L.Get("chapter_card", chapter.Chapter).ToUpperInvariant();
        chapterTitle.text = info.Name(lang);
        chapterNumberColor.FixedColor = color;
        chapterBadge.FixedColor = color;
        chapterBadgeIcon.FixedColor = Color.white;
        chapterFillColor.FixedColor = color;
        chapterCount.text = $"{chapter.Done}/{chapter.Total}";
        UIKit.SetProgress(chapterFill, chapter.Done / (float)chapter.Total);
        chapterChest.text = chapter.LevelsToChest == 1
            ? L.Get("level_to_chest_one")
            : L.Get("levels_to_chest", chapter.LevelsToChest);
        RefreshLengthRoad(journey.Level, color);

        UIKit.ButtonLabel(playButton).text = L.Get("play_level", journey.Level);
        weeklyCard.Refresh(Data, DateTime.Now);
        var spec = LevelRules.Get(journey.Level);
        hardText.text = L.Get("hard_level_sticker", spec.MaxGuesses);
        hardBadge.SetActive(spec.IsHard);

        var lengths = LevelRules.UnlockedLengths(journey.HighestLevel);
        freeStatus.text = L.Get("game_modes_status", string.Join(" · ", lengths));
        // Word Chain lives inside the Free Play window: point at it until it was opened once.
        freeSub.text = Data.Onboarding.WordChainSeen ? L.Get("tap_to_play") : L.Get("word_chain_new");

        QueueBannerUpdate();
        RefreshCards();
    }

    private void RefreshCards()
    {
        if (SaveStore.Instance == null || dailyStatus == null)
            return;

        var now = DateTime.Now;
        weeklyCard.RefreshIfDayChanged(Data, now);
        var daily = HubSummary.Daily(Data.DailyFor(GameSettings.Language), now);
        if (daily.PlayedToday)
        {
            dailyStatus.text = L.Get("daily_done");
            dailyStatusColor.Role = "textSecondary";
            dailySub.text = L.Get("daily_next", TimeSpan.FromSeconds(daily.SecondsUntilNext).ToString(@"hh\:mm\:ss"));
        }
        else
        {
            dailyStatus.text = L.Get("daily_ready");
            dailyStatusColor.Role = "tileCorrect";
            dailySub.text = daily.Streak > 0 ? L.Get("streak_n", daily.Streak) : L.Get("tap_to_play");
        }

        int claimable = Achievements.ClaimableCount(Data);
        achStatus.text = L.Get("ach_progress", Achievements.UnlockedCount(Data), Achievements.All.Length);
        achSub.text = claimable > 0 ? L.Get("ach_claimable", claimable) : L.Get("tap_to_open_short");
        achSubColor.Role = claimable > 0 ? "coin" : "textSecondary";

        var login = LoginCalendar.GetStatus(Data.Login, now);
        if (login.CanClaim)
        {
            loginStatus.text = L.Get("login_ready", login.Day);
            loginStatusColor.Role = "coin";
            loginSub.text = L.Get("tap_to_claim");
        }
        else
        {
            loginStatus.text = L.Get("login_claimed");
            loginStatusColor.Role = "textSecondary";
            loginSub.text = L.Get("login_day", login.Day);
        }
    }
}
