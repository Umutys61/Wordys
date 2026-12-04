using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Game screen overlay (spec §9): back button, level/chapter title (hard levels marked),
/// coins, and the two hint buttons above the scene's grid. The grid and keyboard stay in the scene.
/// </summary>
public class GameHud : ScreenBase
{
    public override AppScreen Id => AppScreen.Game;
    public override bool ShowsNav => false;

    private const float BarHeight = 140;
    private const float HintRowHeight = 96; // BtnSize.Small
    /// <summary>Space reserved above the grid for this HUD.</summary>
    private const float ReservedTop = BarHeight + HintRowHeight + 40;

    private TMP_Text title, subtitle, coinText, revealPrice, eliminatePrice;
    private Button revealButton, eliminateButton, freeHintButton;
    private bool waitingForAd;
    private DateTime lastHintAvailabilityDate;
    private float nextHintDateCheck;
    private GameManager game;
    private HintManager hints;
    private bool legacyHidden;
    private GameObject hardBadge, hintControls;
    private LevelSpec announced;
    private FirstRoundGuide guide;

    public RectTransform CoinIcon { get; private set; }

    protected override void Build(RectTransform root)
    {
        game = AppUI.Instance.Game;
        hints = FindFirstObjectByType<HintManager>();

        var bar = UIKit.HStack(root, 20, new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 22, 10), "Bar", TextAnchor.MiddleCenter, expandWidth: false);
        UIKit.Top(bar, BarHeight);
        bar.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;

        UIKit.IconButton(bar, Icon.Back, () => game.ReturnToMenu());
        UIKit.IconButton(bar, Icon.Help, ShowHowToPlay);

        var titles = UIKit.VStack(bar, 0, null, "Titles", TextAnchor.MiddleCenter);
        UIKit.Size(titles, flexibleWidth: 1);
        title = UIKit.FitLabel(titles, "", 42, "textPrimary", style: FontStyles.Bold);
        UIKit.Size(title, height: 54);
        // Hard level: a red badge with a flame under the title.
        var badgeRow = UIKit.HStack(titles, 0, null, "HardRow", TextAnchor.MiddleCenter, expandWidth: false);
        var badge = UIKit.Tag(badgeRow, "danger", "HardBadge", 16, 4, 6);
        UIKit.IconImage(badge, Icon.Flame, "accentText", 28);
        subtitle = UIKit.Label(badge, "", 26, "accentText", style: FontStyles.Bold);
        subtitle.textWrappingMode = TextWrappingModes.NoWrap;
        hardBadge = badgeRow.gameObject;

        var coinPill = UIKit.Pill(bar, name: "Coins");
        CoinIcon = (RectTransform)UIKit.Coin(coinPill, 50).transform;
        coinText = UIKit.Label(coinPill, "0", 40, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        coinText.textWrappingMode = TextWrappingModes.NoWrap;

        var hintRow = UIKit.HStack(root, 18, new RectOffset((int)UIKit.Margin, (int)UIKit.Margin, 0, 0), "Hints");
        hintControls = hintRow.gameObject;
        UIKit.Top(hintRow, HintRowHeight, BarHeight + 10);
        revealButton = UIKit.Button(hintRow, "", OnReveal, "surfaceAlt", "textPrimary", BtnSize.Small, Icon.Bulb);
        eliminateButton = UIKit.Button(hintRow, "", OnEliminate, "surfaceAlt", "textPrimary", BtnSize.Small, Icon.Eraser);
        revealPrice = UIKit.PriceTag(revealButton, BtnSize.Small, "textPrimary");
        eliminatePrice = UIKit.PriceTag(eliminateButton, BtnSize.Small, "textPrimary");
        freeHintButton = UIKit.Button(hintRow, L.Get("hint_free_ad"), OnFreeHintAd, "coin", "background", BtnSize.Small, Icon.Video);
        foreach (var b in new[] { revealButton, eliminateButton, freeHintButton })
            UIKit.EqualWidth(b);

        guide = FirstRoundGuide.Create(root, hintRow, game);
    }

    public override void OnShow()
    {
        HideLegacy();
        game.OnRoundInfoChanged += Refresh;
        SaveStore.Instance.OnChanged += Refresh;
        Services.Ads.OnStateChanged += Refresh;
        Refresh();

        // First journey round ever: the guide teaches by playing (FirstRoundGuide). Any other first
        // round (daily word, free play): explain the colours before the first guess.
        var data = SaveStore.Instance.Data;
        bool guided = game.Mode == PlayMode.Journey && game.CurrentLevel != null &&
                      Onboarding.ShouldGuide(data, game.CurrentLevel.Level);
        guide.Refresh();
        if (game.Mode != PlayMode.ThemeTrial && !guided && !data.Settings.TutorialSeen)
            ShowHowToPlay();
    }

    /// <summary>Once per hard level, when it starts: what changes (fewer tries, double coins).</summary>
    private void AnnounceHardLevel(LevelSpec level)
    {
        if (!level.IsHard || ReferenceEquals(level, announced))
            return;
        announced = level;
        Effects.Toast(L.Get("hard_level_toast", level.MaxGuesses));
        Tween.Punch(hardBadge.transform, 0.25f, 0.4f, 0.2f);
    }

    private void ShowHowToPlay()
    {
        if (!AppUI.Instance.Popups.Has<HowToPlayPopup>())
            AppUI.Instance.Popups.Show<HowToPlayPopup>();
    }

    public override void OnHide()
    {
        if (Services.Ads != null)
            Services.Ads.OnStateChanged -= Refresh;
        game.OnRoundInfoChanged -= Refresh;
        if (SaveStore.Instance != null)
            SaveStore.Instance.OnChanged -= Refresh;
    }

    private void OnDestroy()
    {
        if (Services.Ads != null)
            Services.Ads.OnStateChanged -= Refresh;
        if (game != null)
            game.OnRoundInfoChanged -= Refresh;
        if (SaveStore.Instance != null)
            SaveStore.Instance.OnChanged -= Refresh;
    }

    /// <summary>The scene's own title, level text, hint and back buttons are replaced by this HUD.</summary>
    private void HideLegacy()
    {
        var panel = AppUI.Instance.GamePanel;
        if (panel == null)
            return;

        if (!legacyHidden)
        {
            legacyHidden = true;
            GameLayoutFitter.Attach(panel);
            foreach (var path in new[] { "Hint", "BackBtn", "PopupCanvas", "GameLayout/TitleText", "GameLayout/LevelText" })
            {
                var t = panel.transform.Find(path);
                if (t != null)
                    t.gameObject.SetActive(false);
            }
        }

        // Make room for the HUD above the grid (and for a notch).
        var layout = panel.transform.Find("GameLayout");
        var group = layout != null ? layout.GetComponent<VerticalLayoutGroup>() : null;
        if (group != null)
        {
            group.padding.top = Mathf.RoundToInt(ReservedTop + AppUI.Instance.TopInset);
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)layout);
        }
    }

    private void Refresh()
    {
        if (title == null || game == null)
            return;

        switch (game.Mode)
        {
            case PlayMode.Journey when game.CurrentLevel != null:
                title.text = L.Get("level_chapter", game.CurrentLevel.Level, game.CurrentLevel.Chapter);
                subtitle.text = game.CurrentLevel.IsHard ? L.Get("hard_level_badge") : "";
                AnnounceHardLevel(game.CurrentLevel);
                break;
            case PlayMode.ThemeTrial:
                title.text = L.Get("theme_trial_title");
                subtitle.text = "";
                break;
            case PlayMode.FreePlay:
                title.text = L.Get("free_play_n", game.CurrentWordLength);
                subtitle.text = "";
                break;
            default:
                title.text = game.DailyArchiveDay is int day
                    ? DailyProgress.ArchiveDate(day, game.RoundLanguage)
                    : L.Get("daily_word");
                subtitle.text = "";
                break;
        }
        hardBadge.SetActive(subtitle.text.Length > 0);

        var data = SaveStore.Instance.Data;
        coinText.text = data.Coins.ToString();
        hintControls.SetActive(game.Mode != PlayMode.ThemeTrial);
        if (game.Mode == PlayMode.ThemeTrial)
            return;

        int tokens = data.HintTokens;
        // With hint tokens the button says how many are left; otherwise "Reveal [coin] price".
        SetHintLabel(revealButton, revealPrice, tokens, "hint_reveal_token", "hint_reveal_name", game.RevealCost);
        SetHintLabel(eliminateButton, eliminatePrice, tokens, "hint_eliminate_token", "hint_eliminate_name", game.EliminateCost);
        eliminateButton.interactable = hints == null || hints.CanEliminate();
        RefreshRewardedHint();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextHintDateCheck)
            return;
        nextHintDateCheck = Time.unscaledTime + 1f;
        if (lastHintAvailabilityDate != DateTime.Today)
            RefreshRewardedHint();
    }

    private void RefreshRewardedHint()
    {
        if (freeHintButton == null || game == null || SaveStore.Instance == null)
            return;
        lastHintAvailabilityDate = DateTime.Today;
        bool allowRewardedHint = game.Mode != PlayMode.Daily;
        freeHintButton.gameObject.SetActive(allowRewardedHint);
        if (!allowRewardedHint)
            return;
        bool canWatch = AdPolicy.CanWatchFreeHintAd(game.Economy, SaveStore.Instance.Data.Ads, lastHintAvailabilityDate);
        UIKit.ButtonLabel(freeHintButton).text = L.Get(canWatch ? "hint_free_ad" : "free_hint_limit_short");
        freeHintButton.interactable = canWatch && !waitingForAd && Services.Ads?.RewardedReady == true;
    }

    private static void SetHintLabel(Button button, TMP_Text price, int tokens, string tokenKey, string nameKey, int cost)
    {
        UIKit.ButtonLabel(button).text = tokens > 0 ? L.Get(tokenKey, tokens) : L.Get(nameKey);
        price.transform.parent.gameObject.SetActive(tokens <= 0);
        price.text = cost.ToString();
    }

    /// <summary>Rewarded ad → one hint token, at most EconomyConfig.MaxFreeHintAdsPerDay a day (spec §7.4).</summary>
    private void OnFreeHintAd()
    {
        if (game.Mode == PlayMode.Daily || game.Mode == PlayMode.ThemeTrial || waitingForAd)
            return;

        var data = SaveStore.Instance.Data;
        if (!AdPolicy.CanWatchFreeHintAd(game.Economy, data.Ads, DateTime.Now))
        {
            RefreshRewardedHint();
            Effects.Toast(L.Get("free_hint_limit"));
            return;
        }
        if (!Services.Ads.RewardedReady)
        {
            Effects.Toast(L.AdUnavailableMessage);
            return;
        }

        waitingForAd = true;
        Refresh();
        Services.Ads.ShowRewarded(earned =>
        {
            waitingForAd = false;
            if (earned)
            {
                data.HintTokens++;
                AdPolicy.OnFreeHintAdWatched(data.Ads, DateTime.Now);
                AdPolicy.OnRewardedWatched(data.Ads, Services.Now);
                SaveStore.Instance.MarkDirty();
                Services.Analytics.Log("ad_rewarded", ("kind", "free_hint"));
                SfxPlayer.Instance?.Play(Sfx.Coin);
            }
            if (this != null)
                Refresh();
        });
    }

    private void OnReveal()
    {
        var result = hints != null ? hints.UseHint() : HintResult.NotNow;
        if (result == HintResult.NothingLeft)
        {
            Effects.Toast(L.Get("nothing_to_reveal"));
            return;
        }
        Report(result, "hint_reveal", game.RevealCost);
        Refresh();
    }

    private void OnEliminate()
    {
        var result = hints != null ? hints.UseEliminate() : HintResult.NotNow;
        if (result == HintResult.NothingLeft)
        {
            eliminateButton.interactable = false;
            Effects.Toast(L.Get("nothing_to_eliminate"));
            return;
        }
        Report(result, "hint_eliminate", game.EliminateCost);
        Refresh();
    }

    private void Report(HintResult result, string kind, int cost)
    {
        if (result != HintResult.NotEnoughCoins || AppUI.Instance.Popups.Has<NoCoinsPopup>())
            return;
        var data = SaveStore.Instance.Data;
        Services.Analytics?.Log("hint_no_coins", ("kind", kind), ("cost", cost));
        AppUI.Instance.Popups.Show<NoCoinsPopup>(p => p.Setup(cost, data.Coins,
            game.Mode != PlayMode.Daily,
            !AdPolicy.CanWatchFreeHintAd(game.Economy, data.Ads, DateTime.Now),
            OnFreeHintAd,
            () =>
            {
                Services.Analytics?.Log("hint_no_coins_shop");
                AppUI.Instance.Show(AppScreen.Shop);
            }));
    }

    /// <summary>For the screenshot tour.</summary>
    public Button RevealButton => revealButton;
}
