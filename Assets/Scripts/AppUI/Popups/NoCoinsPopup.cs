using System;
using TMPro;
using UnityEngine;

/// <summary>A hint the player cannot pay for: watch an ad for a hint token, or go to the shop.</summary>
public class NoCoinsPopup : Popup
{
    private int cost, coins;
    private bool adAllowed, adLimitReached;
    private Action watchAd, openShop;

    /// <param name="adAllowed">This mode offers rewarded hints at all (the daily word does not).</param>
    public void Setup(int hintCost, int balance, bool adAllowed, bool adLimitReached, Action watchAd, Action openShop)
    {
        cost = hintCost;
        coins = balance;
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
        UIKit.Label(card, L.Get("no_coins_text", cost, coins), UIKit.BodySize, "textSecondary");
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
