using System;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// End-of-round windows. Same entry points as before; they now open AppUI popups
/// (ResultPopup, ExtraGuessPopup) instead of the old scene popups.
/// </summary>
public class PopupController : MonoBehaviour
{
    private GameManager gameManager;
    private RoundResult lastResult;

    public bool IsOpen => AppUI.Instance != null && AppUI.Instance.Popups.IsOpen;

    public void Init(GameManager manager)
    {
        gameManager = manager;
    }

    public void ShowWin(RoundResult r) => ShowResult(r);

    public void ShowLose(RoundResult r) => ShowResult(r);

    private void ShowResult(RoundResult r)
    {
        lastResult = r;
        AppUI.Instance.Popups.Show<ResultPopup>(p => p.Setup(r, OnContinue, OnMainMenu,
            completed => gameManager.WatchForDoubleCoins(r, completed)));
    }

    /// <summary>Last row failed: offer one more guess for coins or a rewarded ad.</summary>
    public void ShowExtraGuessOffer(int cost, bool canAfford)
    {
        AppUI.Instance.Popups.Show<ExtraGuessPopup>(p =>
            p.Setup(cost, canAfford, gameManager.TryBuyExtraGuess, gameManager.WatchForExtraGuess, gameManager.DeclineExtraGuess));
    }

    // Also bound to the old (hidden) scene popup buttons.
    public void OnContinue()
    {
        AppUI.Instance.Popups.CloseAll();
        AfterResult(gameManager.ContinueAfterPopup);
    }

    public void OnMainMenu()
    {
        AppUI.Instance.Popups.CloseAll();
        AfterResult(gameManager.ReturnToMenu);
    }

    /// <summary>
    /// Spec §7.4: an interstitial may follow a journey level's result screen (never the daily word).
    /// If none is ready, the game goes on at once.
    /// </summary>
    private void AfterResult(Action next)
    {
        var r = lastResult;
        lastResult = null;
        var data = SaveStore.Instance.Data;
        var ads = Services.Ads;

        bool show = r != null && r.Mode == PlayMode.Journey && !r.AlreadyPlayed && ads != null && ads.InterstitialReady &&
                    AdPolicy.ShouldShowInterstitial(gameManager.Economy, data.Ads, r.Level, false, data.AdsRemoved, Services.Now);
        if (!show)
        {
            next();
            return;
        }

        AdPolicy.OnInterstitialShown(data.Ads);
        SaveStore.Instance.MarkDirty();
        Services.Analytics.Log("ad_interstitial", ("level", r.Level));
        ads.ShowInterstitial(next);
    }
}
