using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Home "hub" (spec §9 B): chapter card, big PLAY button and four cards
/// (daily word, daily reward, free play, achievements), banner space at the bottom.
/// </summary>
public class HomeScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Home;

    private TMP_Text chapterTitle, chapterCount, chapterChest, hardHint;
    private RectTransform chapterFill;
    private Button playButton;
    private TMP_Text dailyStatus, dailySub, loginStatus, loginSub, freeStatus;
    private ThemedGraphic dailyStatusColor, loginStatusColor;
    private GameObject adArea;
    private float nextRefresh;
    private bool bannerPending;

    private static SaveData Data => SaveStore.Instance.Data;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);

        const float adHeight = 150;
        var stack = UIKit.VStack(content, 28, new RectOffset(48, 48, 0, 20), "Stack");
        UIKit.Stretch(stack, 0, 0, 0, adHeight + 10);

        var logo = UIKit.Label(stack, "WORDYS", 120, "accent", style: FontStyles.Bold);
        logo.characterSpacing = 14;

        BuildChapterCard(stack);

        playButton = UIKit.Button(stack, "", () => AppUI.Instance.Menu.OnPlayJourney(), height: 200, fontSize: 64);
        hardHint = UIKit.Label(stack, "", 34, "danger", style: FontStyles.Bold);

        var row1 = UIKit.HStack(stack, 24, null, "Row1");
        UIKit.Size(row1, height: 250);
        CardButton(row1, L.Get("daily_word"), () => AppUI.Instance.Menu.OnPlayDaily(), out dailyStatus, out dailySub);
        dailyStatusColor = dailyStatus.GetComponent<ThemedGraphic>();
        CardButton(row1, L.Get("daily_reward"), OpenDailyReward, out loginStatus, out loginSub);
        loginStatusColor = loginStatus.GetComponent<ThemedGraphic>();

        var row2 = UIKit.HStack(stack, 24, null, "Row2");
        UIKit.Size(row2, height: 250);
        CardButton(row2, L.Get("free_play"), () => AppUI.Instance.Popups.Show<FreePlayPopup>(), out freeStatus, out var freeSub);
        freeSub.text = L.Get("tap_to_play");
        var achievements = CardButton(row2, L.Get("achievements"), null, out var achStatus, out var achSub);
        achStatus.text = L.Get("coming_soon");
        achSub.text = "";
        achievements.interactable = false;

        var ad = UIKit.Rect(content, "AdArea");
        UIKit.Bottom(ad, adHeight, 0, 48, 48);
#if UNITY_EDITOR
        // Placeholder so the banner's space is visible in the editor; on the device AdMob draws here.
        var placeholder = UIKit.Panel(ad, "surfaceAlt", "Placeholder", rounded: true, alpha: 0.6f);
        UIKit.Stretch(placeholder);
        UIKit.Stretch((RectTransform)UIKit.Label(placeholder, L.Get("ad_area"), 32, "textSecondary").transform);
#endif
        adArea = ad.gameObject;
    }

    private void BuildChapterCard(Transform parent)
    {
        var card = UIKit.Card(parent, "ChapterCard", spacing: 14, padding: 30);

        var header = UIKit.HStack(card, 10, null, "Header");
        chapterTitle = UIKit.Label(header, "", 46, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        chapterCount = UIKit.Label(header, "", 40, "textSecondary", TextAlignmentOptions.Right, FontStyles.Bold);

        UIKit.ProgressBar(card, out chapterFill, 30);
        chapterChest = UIKit.Label(card, "", 34, "textSecondary", TextAlignmentOptions.Left);
    }

    /// <summary>Tappable card: title, status line (accent when something waits) and a small line under it.</summary>
    private static Button CardButton(Transform parent, string title, Action onClick, out TMP_Text status, out TMP_Text sub)
    {
        var rt = UIKit.Rect(parent, title);
        var img = rt.gameObject.AddComponent<Image>();
        ThemedGraphic.Attach(rt.gameObject, "surface", panelSprite: true);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        var colors = button.colors;
        colors.disabledColor = new Color(1, 1, 1, 0.5f);
        button.colors = colors;
        if (onClick != null)
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Instance?.Play(Sfx.Button);
                onClick();
            });

        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(28, 28, 26, 26);
        v.spacing = 10;
        v.childAlignment = TextAnchor.UpperLeft;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        UIKit.EqualWidth(rt);
        UIKit.Label(rt, title, 36, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        status = UIKit.Label(rt, "", 32, "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);
        sub = UIKit.Label(rt, "", 28, "textSecondary", TextAlignmentOptions.Left);
        return button;
    }

    public override void OnShow()
    {
        AppUI.Instance.Popups.OnClosed += Refresh;
        AppUI.Instance.Popups.OnOpened += UpdateBanner;
        Refresh();

        // First home screen of the session: offer the daily reward (spec §7.2).
        if (AppUI.Instance.FirstHomeShow && LoginCalendar.GetStatus(Data.Login, DateTime.Now).CanClaim)
            OpenDailyReward();
    }

    public override void OnHide()
    {
        AppUI.Instance.Popups.OnClosed -= Refresh;
        AppUI.Instance.Popups.OnOpened -= UpdateBanner;
        Services.Ads?.SetBanner(false, default);
    }

    /// <summary>Banner only on the home screen, inside the reserved area, unless ads were removed (spec §7.4).</summary>
    private void UpdateBanner()
    {
        if (Services.Ads == null)
            return;
        // Native banners draw above the UI, so hide it while a popup is open.
        bool show = !Data.AdsRemoved && isActiveAndEnabled && !AppUI.Instance.Popups.IsOpen;
        Services.Ads.SetBanner(show, show ? ScreenRect((RectTransform)adArea.transform) : default);
    }

    private static Rect ScreenRect(RectTransform rt)
    {
        var corners = new Vector3[4];
        rt.GetWorldCorners(corners); // overlay canvas: world = screen pixels
        return new Rect(corners[0].x, corners[0].y, corners[2].x - corners[0].x, corners[2].y - corners[0].y);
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

    private void OnDestroy()
    {
        if (AppUI.Instance != null && AppUI.Instance.Popups != null)
        {
            AppUI.Instance.Popups.OnClosed -= Refresh;
            AppUI.Instance.Popups.OnOpened -= UpdateBanner;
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
    }

    private void Refresh()
    {
        if (SaveStore.Instance == null)
            return;

        var lang = GameSettings.Language;
        var journey = Data.Journey(lang);
        var chapter = HubSummary.Chapter(journey);
        chapterTitle.text = L.Get("chapter_card", chapter.Chapter);
        chapterCount.text = $"{chapter.Done}/{chapter.Total}";
        UIKit.SetProgress(chapterFill, chapter.Done / (float)chapter.Total);
        chapterChest.text = L.Get("levels_to_chest", chapter.LevelsToChest);

        UIKit.ButtonLabel(playButton).text = L.Get("play_level", journey.Level);
        var spec = LevelRules.Get(journey.Level);
        hardHint.text = spec.IsHard ? L.Get("hard_level_hint", spec.MaxGuesses) : "";
        hardHint.gameObject.SetActive(spec.IsHard);

        var lengths = LevelRules.UnlockedLengths(journey.HighestLevel);
        freeStatus.text = string.Join(" · ", lengths);

        adArea.SetActive(!Data.AdsRemoved);
        bannerPending = true;
        RefreshCards();
    }

    private void RefreshCards()
    {
        if (SaveStore.Instance == null || dailyStatus == null)
            return;

        var now = DateTime.Now;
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
            dailyStatusColor.Role = "accent";
            dailySub.text = daily.Streak > 0 ? L.Get("streak_n", daily.Streak) : L.Get("tap_to_play");
        }

        var login = LoginCalendar.GetStatus(Data.Login, now);
        if (login.CanClaim)
        {
            loginStatus.text = L.Get("login_ready", login.Day);
            loginStatusColor.Role = "coin";
            loginSub.text = L.Get("claim");
        }
        else
        {
            loginStatus.text = L.Get("login_claimed");
            loginStatusColor.Role = "textSecondary";
            loginSub.text = L.Get("login_day", login.Day);
        }
    }
}
