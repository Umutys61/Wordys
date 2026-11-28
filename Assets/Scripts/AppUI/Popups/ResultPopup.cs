using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>End of a round (spec §9): the word, coins, streak, chest, share (daily) and what to do next.</summary>
public class ResultPopup : Popup
{
    private RoundResult result;
    private Action onContinue, onMainMenu;
    private RectTransform coinRow;
    private Button doubleButton;
    private readonly RoundRewardState rewards = new RoundRewardState();

    public void Setup(RoundResult r, Action continueAction, Action mainMenuAction)
    {
        result = r;
        onContinue = continueAction;
        onMainMenu = mainMenuAction;
    }

    public override void OnBack() => GoHome();

    public override void Build(RectTransform card)
    {
        var r = result;
        UIKit.Label(card, L.Get(r.Won ? "congrats" : "you_lost"), 66, r.Won ? "accent" : "danger", style: FontStyles.Bold);
        if (r.AlreadyPlayed)
            UIKit.Label(card, L.Get("already_played_today"), 36, "textSecondary");

        UIKit.Label(card, L.Get("the_word"), 32, "textSecondary");
        WordTiles(card, r.Word, r.Won);

        if (r.CoinsEarned > 0 && !r.AlreadyPlayed)
        {
            coinRow = UIKit.HStack(card, 14, null, "Coins", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(coinRow, height: 70);
            UIKit.Dot(coinRow, "coin", 54);
            var coins = UIKit.Label(coinRow, L.Get("plus_coins", r.CoinsEarned), 50, "coin", style: FontStyles.Bold);
            coins.textWrappingMode = TextWrappingModes.NoWrap;
        }

        if (r.Won && r.Streak >= 2 && !r.AlreadyPlayed)
            UIKit.Label(card, L.Get("streak_n", r.Streak), 38, "textPrimary", style: FontStyles.Bold);

        if (r.ChapterCompleted && r.Chest != null)
        {
            UIKit.Label(card, L.Get("chest_opened", r.Chest.Coins, r.Chest.HintTokens), 36, "coin", style: FontStyles.Bold);
            if (r.Chest.ThemeId != null)
            {
                var theme = ThemeManager.Instance.Catalog.Get(r.Chest.ThemeId);
                UIKit.Label(card, L.Get("theme_unlocked", theme != null ? theme.Name(GameSettings.Language) : r.Chest.ThemeId),
                    36, "accent", style: FontStyles.Bold);
            }
        }

        if (r.Won && RewardedRules.CanDoubleCoins(r.CoinsEarned, r.AlreadyPlayed, rewards))
        {
            doubleButton = UIKit.Button(card, L.Get("double_coins_ad"), WatchForDoubleCoins, "coin", "background", height: 110, fontSize: 38);
            RefreshAdButton();
        }

        if (r.ShareText != null)
            UIKit.Button(card, L.Get("share"), () => ShareService.ShareText(r.ShareText), "tileWrongPlace", "tileText", height: 120);

        if (r.Mode != PlayMode.Daily)
        {
            string key = r.Mode == PlayMode.Journey && r.Won ? "next_level" : "new_word";
            UIKit.Button(card, L.Get(key), Continue, height: 130);
        }
        UIKit.Button(card, L.Get("main_menu"), GoHome, "surfaceAlt", "textPrimary", height: 110, fontSize: 40);
    }

    private void OnEnable()
    {
        if (Services.Ads != null)
            Services.Ads.OnStateChanged += RefreshAdButton;
    }

    private void OnDisable()
    {
        if (Services.Ads != null)
            Services.Ads.OnStateChanged -= RefreshAdButton;
    }

    private void RefreshAdButton()
    {
        if (doubleButton != null)
            doubleButton.interactable = Services.Ads != null && Services.Ads.RewardedReady &&
                                        RewardedRules.CanDoubleCoins(result.CoinsEarned, result.AlreadyPlayed, rewards);
    }

    private void WatchForDoubleCoins()
    {
        doubleButton.interactable = false; // one tap = one ad
        Services.Ads.ShowRewarded(earned =>
        {
            if (this == null)
                return;
            if (earned)
            {
                var data = SaveStore.Instance.Data;
                int added = RewardedRules.ClaimDoubleCoins(data, result.CoinsEarned, rewards);
                AdPolicy.OnRewardedWatched(data.Ads, Services.Now);
                SaveStore.Instance.MarkDirty();
                Services.Analytics.Log("ad_rewarded", ("kind", "double_coins"));
                if (added > 0 && coinRow != null)
                    Effects.CoinFly(coinRow, AppUI.Instance.CoinTarget, 6);
            }
            RefreshAdButton();
        });
    }

    private void Start()
    {
        if (result.AlreadyPlayed)
            return;

        if (!result.Won)
            SfxPlayer.Instance?.Play(Sfx.Lose);
        if (result.ChapterCompleted)
            SfxPlayer.Instance?.Play(Sfx.Chest);
        if (result.Won && result.Mode == PlayMode.Journey)
            Effects.Toast(L.Get("level_up", SaveStore.Instance.Data.Journey(AppUI.Instance.Game.RoundLanguage).Level));

        if (coinRow != null)
        {
            var from = coinRow;
            int count = Mathf.Clamp(result.CoinsEarned / 5, 3, 10);
            Tween.Run(0.01f, Ease.Linear, () => _ => { }, () => from != null,
                () => Effects.CoinFly(from, AppUI.Instance.CoinTarget, count), delay: 0.35f);
        }
    }

    /// <summary>Row of tiles spelling the answer: green when solved, grey when not.</summary>
    private static void WordTiles(Transform parent, string word, bool won)
    {
        var row = UIKit.HStack(parent, 10, null, "Word", TextAnchor.MiddleCenter, expandWidth: false);
        float size = Mathf.Min(110f, 760f / Mathf.Max(1, word.Length));
        UIKit.Size(row, height: size);
        foreach (char c in word)
        {
            var tile = UIKit.Rect(row, c.ToString());
            var img = tile.gameObject.AddComponent<Image>();
            ThemedGraphic.Attach(tile.gameObject, won ? "tileCorrect" : "tileAbsent", tileSprite: true);
            UIKit.Size(img, height: size, width: size);
            var letter = UIKit.Label(tile, c.ToString(), size * 0.55f, "tileText", style: FontStyles.Bold);
            UIKit.Stretch((RectTransform)letter.transform);
        }
    }

    private void Continue()
    {
        Close();
        onContinue?.Invoke();
    }

    private void GoHome()
    {
        Close();
        onMainMenu?.Invoke();
    }
}
