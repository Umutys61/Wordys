using System;
using TMPro;
using UnityEngine;

/// <summary>Not enough coins: a way to the shop, and for a hint also an ad for a hint token.</summary>
public class NoCoinsPopup : Popup
{
    private string message;
    private bool adAllowed, adLimitReached;
    private Action watchAd, openShop;

    /// <summary>A purchase (a theme, ...) the player cannot pay for.</summary>
    public static void ForPurchase(int cost)
    {
        var app = AppUI.Instance;
        if (app.Popups.Has<NoCoinsPopup>())
            return;
        Services.Analytics?.Log("no_coins", ("cost", cost));
        int balance = SaveStore.Instance.Data.Coins;
        app.Popups.Show<NoCoinsPopup>(p => p.Setup(L.Get("no_coins_buy", cost, balance), false, false, null, GoToShop));
    }

    /// <summary>Closes whatever is open (a result window too) and shows the shop.</summary>
    public static void GoToShop()
    {
        Services.Analytics?.Log("no_coins_shop");
        AppUI.Instance.Popups.CloseAll();
        AppUI.Instance.Show(AppScreen.Shop);
    }

    /// <param name="adAllowed">A hint in a mode that offers rewarded hints (the daily word does not).</param>
    public void Setup(string text, bool adAllowed, bool adLimitReached, Action watchAd, Action openShop)
    {
        message = text;
        this.adAllowed = adAllowed;
        this.adLimitReached = adLimitReached;
        this.watchAd = watchAd;
        this.openShop = openShop;
    }

    public override Color? Accent => new Color32(0xE0, 0xA8, 0x1C, 255);
    public override Icon? Badge => Icon.Bulb;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("no_coins_title"), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        UIKit.Label(card, message, UIKit.BodySize, "textSecondary");
        if (adAllowed)
        {
            var ad = UIKit.Button(card, L.Get(adLimitReached ? "free_hint_limit_short" : "no_coins_ad"), () =>
            {
                Close();
                watchAd();
            }, "coin", "background", BtnSize.Large, Icon.Video);
            ad.interactable = !adLimitReached && RewardedAds.Ready;
        }
        UIKit.Button(card, L.Get("go_shop"), () =>
        {
            Close();
            openShop();
        }, icon: Icon.Shop);
        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary", BtnSize.Small);
    }
}
