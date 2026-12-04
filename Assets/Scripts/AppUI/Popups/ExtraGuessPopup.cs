using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>Last row failed on a journey level: one more guess for coins or a rewarded ad (spec §5.3, §7.4).</summary>
public class ExtraGuessPopup : Popup
{
    private int cost;
    private bool canAfford;
    private Func<bool> onBuy;
    private Action onDecline;
    private Action<Action<bool>> watchForExtraGuess;
    private Button adButton;
    private bool waitingForAd;

    public void Setup(int price, bool affordable, Func<bool> buy, Action<Action<bool>> watch, Action decline)
    {
        watchForExtraGuess = watch;
        cost = price;
        canAfford = affordable;
        onBuy = buy;
        onDecline = decline;
    }

    public override void OnBack() => Decline();

    public override Color? Accent => (Color)new Color32(0xE8, 0x83, 0x1E, 255);
    public override Icon? Badge => Icon.Grid;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("extra_guess_title"), 62, "danger", style: FontStyles.Bold);
        UIKit.Label(card, canAfford ? L.Get("extra_guess_offer", cost) : L.Get("extra_guess_no_coins", cost), 40, "textPrimary");

        var buy = UIKit.Button(card, L.Get("extra_guess_buy", cost), Buy, size: BtnSize.Large, icon: Icon.Coin, iconRole: "coin");
        buy.interactable = canAfford;
        // The round stays saved with its rows used up: coming back to the level offers the extra guess again.
        if (!canAfford)
            UIKit.Button(card, L.Get("go_shop"), NoCoinsPopup.GoToShop, "surfaceAlt", "textPrimary", icon: Icon.Shop);

        adButton = UIKit.Button(card, L.Get("extra_guess_ad"), WatchAd, "coin", "background", icon: Icon.Video);
        RefreshAdButton();

        UIKit.Button(card, L.Get("give_up"), Decline, "surfaceAlt", "textPrimary");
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
        if (adButton != null)
            adButton.interactable = !waitingForAd && Services.Ads != null && Services.Ads.RewardedReady;
    }

    private void WatchAd()
    {
        if (waitingForAd || Services.Ads?.RewardedReady != true)
            return;
        waitingForAd = true;
        GetComponent<CanvasGroup>().interactable = false;
        RefreshAdButton();
        watchForExtraGuess(granted =>
        {
            if (this == null)
                return;
            waitingForAd = false;
            GetComponent<CanvasGroup>().interactable = true;
            if (granted)
            {
                Close();
                return;
            }
            RefreshAdButton();
        });
    }

    private void Buy()
    {
        if (waitingForAd)
            return;
        if (onBuy != null && onBuy())
        {
            SfxPlayer.Instance?.Play(Sfx.Coin);
            Close();
        }
        else
        {
            Effects.Toast(L.Get("not_enough_coins"));
        }
    }

    private void Decline()
    {
        if (waitingForAd)
            return;
        Close();
        onDecline?.Invoke();
    }
}
