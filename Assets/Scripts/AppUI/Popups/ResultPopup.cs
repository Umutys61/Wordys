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
    private Action<Action<int>> watchForDoubleCoins;
    private RectTransform coinRow, welcomeRow;
    private Button doubleButton;
    private Button chestButton;
    private bool chestViewed;

    public void Setup(RoundResult r, Action continueAction, Action mainMenuAction, Action<Action<int>> watch)
    {
        result = r;
        onContinue = continueAction;
        onMainMenu = mainMenuAction;
        watchForDoubleCoins = watch;
    }

    public override void OnBack() => GoHome();

    public override Color? Accent => result != null && !result.Won ? (Color)new Color32(0xD8, 0x3A, 0x4E, 255) : (Color)new Color32(0x12, 0xA8, 0x6B, 255);
    public override Icon? Badge => result != null && !result.Won ? Icon.Cross : Icon.Trophy;

    public override void Build(RectTransform card)
    {
        var r = result;
        UIKit.Label(card, L.Get(r.Won ? "congrats" : "you_lost"), 66, r.Won ? "accent" : "danger", style: FontStyles.Bold);
        // The next level, inside the window (a toast here would overlap the card's top edge).
        if (r.Won && r.Mode == PlayMode.Journey && !r.AlreadyPlayed)
            UIKit.Label(card, L.Get("level_unlocked", r.Level + 1), 34, "textPrimary", style: FontStyles.Bold);
        if (r.DailyArchiveDay is int day)
            UIKit.Label(card, L.Get("daily_archive_date", DailyProgress.ArchiveDate(day, r.Language)), 36, "textSecondary");
        else if (r.AlreadyPlayed)
            UIKit.Label(card, L.Get("already_played_today"), 36, "textSecondary");

        UIKit.Label(card, L.Get("the_word"), 32, "textSecondary");
        WordTiles(card, r.Word, r.Won);
        if (r.Mode == PlayMode.ThemeTrial)
        {
            UIKit.Label(card, L.Get("theme_trial_complete"), 32, "textSecondary");
            UIKit.Button(card, L.Get("theme_trial_effect"), () =>
                Effects.WinBurst(AppUI.Instance.Game.Grid.GridRect, ThemeManager.Instance.Current), "surfaceAlt", "textPrimary", icon: Icon.Star);
            TrialBuyButtons(card, AppUI.Instance.Game.TrialTheme);
            UIKit.Button(card, L.Get(AppUI.Instance.Game.TrialOrigin == AppScreen.Shop ? "theme_trial_shop" : "theme_trial_back"), GoHome, "surfaceAlt", "textPrimary", icon: Icon.Palette);
            return;
        }

        var meaning = WordDefinitions.Find(r.Word, r.Language);
        if (meaning != null)
        {
            UIKit.Label(card, meaning, UIKit.CaptionSize, "textSecondary");
            if (!r.AlreadyPlayed)
                Services.Analytics?.Log("meaning_shown", ("lang", LanguageInfo.Code(r.Language)), ("won", r.Won));
        }
        if (r.NewInDictionary)
        {
            var added = UIKit.HStack(card, 8, null, "Dictionary", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(added, height: 44);
            UIKit.IconImage(added, Icon.Document, "accent", 32);
            var addedLabel = UIKit.Label(added, L.Get("dict_added"), 28, "accent", style: FontStyles.Bold);
            addedLabel.textWrappingMode = TextWrappingModes.NoWrap;
        }
        if (r.Won && r.GuessesUsed > 0 && r.MaxGuesses > 0)
            UIKit.Label(card, L.Get("solved_in", r.GuessesUsed, r.MaxGuesses), 32, "textSecondary", style: FontStyles.Bold);

        if (r.CoinsEarned > 0 && !r.AlreadyPlayed)
        {
            coinRow = UIKit.HStack(card, 14, null, "Coins", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(coinRow, height: 70);
            UIKit.Coin(coinRow, 56);
            var coins = UIKit.Label(coinRow, L.Get("plus_coins", r.CoinsEarned), 50, "coin", style: FontStyles.Bold);
            coins.textWrappingMode = TextWrappingModes.NoWrap;

            // Hard level paid double: say so next to the coins.
            if (r.Mode == PlayMode.Journey && r.Level > 0 && LevelRules.Get(r.Level).IsHard)
            {
                var badge = UIKit.Tag(coinRow, "danger", "Hard", 16, 4, 6);
                UIKit.IconImage(badge, Icon.Flame, "accentText", 28);
                var x2 = UIKit.Label(badge, "2×", 30, "accentText", style: FontStyles.Bold);
                x2.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        // First round ever: the welcome gift (1.0 Sprint 2, A).
        if (r.WelcomeCoins > 0)
        {
            welcomeRow = UIKit.HStack(card, 12, null, "Welcome", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(welcomeRow, height: 60);
            UIKit.IconImage(welcomeRow, Icon.Gift, "coin", 48);
            var gift = UIKit.Label(welcomeRow, L.Get("welcome_gift", r.WelcomeCoins), 38, "coin", style: FontStyles.Bold);
            gift.textWrappingMode = TextWrappingModes.NoWrap;
        }

        if (r.Won && r.Streak >= 2 && !r.AlreadyPlayed)
        {
            var streakRow = UIKit.HStack(card, 10, null, "Streak", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(streakRow, height: 52);
            UIKit.IconImage(streakRow, Icon.Flame, "tileWrongPlace", 44);
            var streak = UIKit.Label(streakRow, L.Get("streak_n", r.Streak), 38, "textPrimary", style: FontStyles.Bold);
            streak.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // Achievements this round unlocked: a line in the window (a toast would cover the card's top).
        var fresh = r.DailyArchiveDay.HasValue ? null : Achievements.TakeNewlyUnlocked(SaveStore.Instance.Data);
        if (fresh != null && fresh.Count > 0)
        {
            SaveStore.Instance.MarkDirty();
            var achRow = UIKit.HStack(card, 10, null, "Achievement", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(achRow, height: 52);
            UIKit.IconImage(achRow, Icon.Trophy, "coin", 44);
            string text = fresh.Count == 1 ? L.Get("ach_new_one", fresh[0].Name(GameSettings.Language)) : L.Get("ach_new_many", fresh.Count);
            var achLabel = UIKit.Label(achRow, text, 34, "coin", style: FontStyles.Bold);
            achLabel.textWrappingMode = TextWrappingModes.NoWrap;
        }

        if (r.ChapterCompleted && r.Chest != null)
            chestButton = UIKit.Button(card, L.Get("open_chest"), ShowChest, "coin", "background", icon: Icon.Gift);

        if (r.Won && r.Mode != PlayMode.Daily && RewardedRules.CanDoubleCoins(r.CoinsEarned, r.AlreadyPlayed, r.Rewards))
        {
            doubleButton = UIKit.Button(card, L.Get("double_coins_ad"), WatchForDoubleCoins, "coin", "background", icon: Icon.Video);
            RefreshAdButton();
        }

        if (r.Mode == PlayMode.Daily)
        {
            if (r.ShareText != null)
                UIKit.Button(card, L.Get("share"), () => ShareService.ShareText(r.ShareText), "tileWrongPlace", "tileText");
            UIKit.Button(card, L.Get("main_menu"), GoHome, "surfaceAlt", "textPrimary", icon: Icon.Home);
            return;
        }

        string key = r.Mode == PlayMode.Journey && r.Won ? "next_level" : "new_word";
        UIKit.Button(card, L.Get(key), Continue, size: BtnSize.Large, icon: Icon.Play);
        if (r.ShareText == null)
        {
            UIKit.Button(card, L.Get("main_menu"), GoHome, "surfaceAlt", "textPrimary", icon: Icon.Home);
            return;
        }
        // Journey / free play: home and share side by side, so the extra button does not make the window taller.
        var bottom = UIKit.HStack(card, 18, null, "Bottom");
        bottom.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
        UIKit.EqualWidth(UIKit.Button(bottom, L.Get("main_menu"), GoHome, "surfaceAlt", "textPrimary", icon: Icon.Home));
        UIKit.EqualWidth(UIKit.Button(bottom, L.Get("share"), () => ShareService.ShareText(r.ShareText), "tileWrongPlace", "tileText"));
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
                                        !result.RewardAdPending &&
                                        RewardedRules.CanDoubleCoins(result.CoinsEarned, result.AlreadyPlayed, result.Rewards);
    }

    private void WatchForDoubleCoins()
    {
        if (result.RewardAdPending || Services.Ads?.RewardedReady != true)
            return;
        GetComponent<CanvasGroup>().interactable = false;
        watchForDoubleCoins(added =>
        {
            if (this == null)
                return;
            GetComponent<CanvasGroup>().interactable = true;
            if (added > 0 && coinRow != null)
                Effects.CoinFly(coinRow, AppUI.Instance.CoinTarget, 6);
            RefreshAdButton();
        });
    }

    private void Start()
    {
        if (result.AlreadyPlayed)
            return;

        if (!result.Won)
            SfxPlayer.Instance?.Play(Sfx.Lose);
        if (coinRow != null || welcomeRow != null)
        {
            var from = coinRow != null ? coinRow : welcomeRow;
            int count = Mathf.Clamp((result.CoinsEarned + result.WelcomeCoins) / 5, 3, 10);
            Tween.Run(0.01f, Ease.Linear, () => _ => { }, () => from != null,
                () => Effects.CoinFly(from, AppUI.Instance.CoinTarget, count), delay: 0.35f);
        }
    }

    private void ShowChest()
    {
        if (chestViewed || result.RewardAdPending || Host.Has<ChestPopup>())
            return;

        Host.Show<ChestPopup>(popup =>
        {
            popup.Setup(result.Chest, LevelRules.Get(result.Level).Chapter);
            popup.RewardsRevealed += () =>
            {
                if (this == null)
                    return;
                chestViewed = true;
                chestButton.interactable = false;
                UIKit.ButtonLabel(chestButton).text = L.Get("chapter_chest_opened");
            };
        });
    }

    /// <summary>"Keep this theme": coins and/or the store price, right where the player saw it in action.</summary>
    private void TrialBuyButtons(RectTransform card, string id)
    {
        var catalog = ThemeManager.Instance.Catalog;
        var data = SaveStore.Instance.Data;
        var t = id != null ? catalog.Get(id) : null;
        if (t == null || catalog.IsOwned(data, id))
            return;

        UIKit.Label(card, L.Get("theme_trial_keep", t.Name(GameSettings.Language)), 34, "textPrimary", style: FontStyles.Bold);
        if (t.CoinPrice > 0 && (t.UnlockType == "coins" || t.UnlockType == "premium"))
            UIKit.Button(card, t.CoinPrice.ToString(), () =>
            {
                Services.Analytics?.Log("theme_trial_buy_tap", ("theme", id), ("method", "coins"));
                if (!catalog.BuyWithCoins(data, id))
                {
                    Effects.Toast(L.Get("not_enough_coins"));
                    return;
                }
                SaveStore.Instance.MarkDirty();
                SfxPlayer.Instance?.Play(Sfx.Coin);
                KeepTrialTheme(id, "coins");
            }, icon: Icon.Coin, iconRole: "coin");

        if (!string.IsNullOrEmpty(t.ProductId))
        {
            string price = Services.Store.PriceOf(t.ProductId);
            UIKit.Button(card, price ?? L.Get("theme_trial_buy"), () =>
            {
                Services.Analytics?.Log("theme_trial_buy_tap", ("theme", id), ("method", "store"));
                if (Services.Store.PriceOf(t.ProductId) == null)
                {
                    Effects.Toast(L.StoreUnavailableMessage);
                    return;
                }
                Services.Store.Buy(t.ProductId, purchase =>
                {
                    Effects.Toast(L.PurchaseMessage(purchase));
                    if (purchase == PurchaseResult.Completed && catalog.IsOwned(SaveStore.Instance.Data, id) && this != null)
                        KeepTrialTheme(id, "store");
                });
            }, icon: Icon.Shop);
        }
    }

    private void KeepTrialTheme(string id, string method)
    {
        Services.Analytics?.Log("theme_trial_bought", ("theme", id), ("method", method));
        ThemeManager.Instance.Apply(id);
        Effects.Toast(L.Get("theme_bought"));
        GoHome();
    }

    private bool CanLeave()
    {
        if (result.RewardAdPending)
            return false;
        if (chestButton == null || chestViewed)
            return true;
        ShowChest();
        return false;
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
            ThemedGraphic.Attach(tile.gameObject, won ? "tileCorrect" : "tileAbsent", Look.Tile, edge: 8);
            UIKit.Size(img, height: size, width: size);
            var letter = UIKit.Label(tile, c.ToString(), size * 0.55f, "tileText", style: FontStyles.Bold);
            UIKit.Stretch((RectTransform)letter.transform);
        }
    }

    private void Continue()
    {
        if (!CanLeave())
            return;
        Close();
        onContinue?.Invoke();
    }

    private void GoHome()
    {
        if (!CanLeave())
            return;
        Close();
        onMainMenu?.Invoke();
    }
}
