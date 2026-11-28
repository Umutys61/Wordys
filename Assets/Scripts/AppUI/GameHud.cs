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
    private const float HintRowHeight = 110;
    /// <summary>Space reserved above the grid for this HUD.</summary>
    private const float ReservedTop = BarHeight + HintRowHeight + 40;

    private TMP_Text title, subtitle, coinText;
    private Button revealButton, eliminateButton, freeHintButton;
    private bool waitingForAd;
    private GameManager game;
    private HintManager hints;
    private bool legacyHidden;

    public RectTransform CoinIcon { get; private set; }

    protected override void Build(RectTransform root)
    {
        game = AppUI.Instance.Game;
        hints = FindFirstObjectByType<HintManager>();

        var bar = UIKit.HStack(root, 20, new RectOffset(30, 30, 20, 10), "Bar", TextAnchor.MiddleCenter, expandWidth: false);
        UIKit.Top(bar, BarHeight);

        var back = UIKit.Button(bar, "<", () => game.ReturnToMenu(), "surface", "textPrimary", height: 100, fontSize: 56);
        UIKit.Size(back, height: 100, width: 110);

        var titles = UIKit.VStack(bar, 0, null, "Titles", TextAnchor.MiddleCenter);
        UIKit.Size(titles, flexibleWidth: 1);
        title = UIKit.Label(titles, "", 42, "textPrimary", style: FontStyles.Bold);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        subtitle = UIKit.Label(titles, "", 30, "danger", style: FontStyles.Bold);

        var coinPill = UIKit.HStack(bar, 12, new RectOffset(20, 26, 10, 10), "Coins", TextAnchor.MiddleLeft, expandWidth: false);
        coinPill.gameObject.AddComponent<Image>();
        ThemedGraphic.Attach(coinPill.gameObject, "surface", panelSprite: true);
        CoinIcon = (RectTransform)UIKit.Dot(coinPill, "coin", 46).transform;
        coinText = UIKit.Label(coinPill, "0", 40, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        coinText.textWrappingMode = TextWrappingModes.NoWrap;
        UIKit.Size(coinPill, width: 220);

        var hintRow = UIKit.HStack(root, 24, new RectOffset(40, 40, 0, 0), "Hints");
        UIKit.Top(hintRow, HintRowHeight, BarHeight + 10);
        revealButton = UIKit.Button(hintRow, "", OnReveal, "surfaceAlt", "textPrimary", height: HintRowHeight, fontSize: 38);
        eliminateButton = UIKit.Button(hintRow, "", OnEliminate, "surfaceAlt", "textPrimary", height: HintRowHeight, fontSize: 38);
        freeHintButton = UIKit.Button(hintRow, L.Get("hint_free_ad"), OnFreeHintAd, "coin", "background", height: HintRowHeight, fontSize: 34);
    }

    public override void OnShow()
    {
        HideLegacy();
        game.OnRoundInfoChanged += Refresh;
        SaveStore.Instance.OnChanged += Refresh;
        Services.Ads.OnStateChanged += Refresh;
        Refresh();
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
                subtitle.text = game.CurrentLevel.IsHard ? L.Get("hard_level") : "";
                break;
            case PlayMode.FreePlay:
                title.text = L.Get("free_play_n", game.CurrentWordLength);
                subtitle.text = "";
                break;
            default:
                title.text = L.Get("daily_word");
                subtitle.text = "";
                break;
        }
        subtitle.gameObject.SetActive(subtitle.text.Length > 0);

        var data = SaveStore.Instance.Data;
        coinText.text = data.Coins.ToString();

        int tokens = data.HintTokens;
        var economy = game.Economy;
        UIKit.ButtonLabel(revealButton).text = tokens > 0 ? L.Get("hint_reveal_token", tokens) : L.Get("hint_reveal", economy.HintRevealCost);
        UIKit.ButtonLabel(eliminateButton).text = tokens > 0 ? L.Get("hint_eliminate_token", tokens) : L.Get("hint_eliminate", economy.HintEliminateCost);
        eliminateButton.interactable = hints == null || hints.CanEliminate();
        freeHintButton.interactable = !waitingForAd && Services.Ads != null && Services.Ads.RewardedReady;
    }

    /// <summary>Rewarded ad → one hint token, at most EconomyConfig.MaxFreeHintAdsPerDay a day (spec §7.4).</summary>
    private void OnFreeHintAd()
    {
        var data = SaveStore.Instance.Data;
        if (!AdPolicy.CanWatchFreeHintAd(game.Economy, data.Ads, DateTime.Now))
        {
            Effects.Toast(L.Get("free_hint_limit"));
            return;
        }
        if (!Services.Ads.RewardedReady)
        {
            Effects.Toast(L.Get("ad_not_ready"));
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

    private void OnReveal() => Report(hints != null ? hints.UseHint() : HintResult.NotNow);

    private void OnEliminate()
    {
        var result = hints != null ? hints.UseEliminate() : HintResult.NotNow;
        if (result == HintResult.NothingLeft)
        {
            eliminateButton.interactable = false;
            Effects.Toast(L.Get("nothing_to_eliminate"));
            return;
        }
        Report(result);
        Refresh();
    }

    private static void Report(HintResult result)
    {
        if (result == HintResult.NotEnoughCoins)
            Effects.Toast(L.Get("not_enough_coins"));
    }
}
