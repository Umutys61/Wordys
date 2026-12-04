using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Get it for coins or a rewarded ad" (a streak shield, a past daily word): title, a line of text, a
/// coin button (dimmed when not affordable) and, when offered, an ad button. Closes after either works.
/// </summary>
public class UnlockPopup : Popup
{
    private string title, message, adKind;
    private int cost;
    private Func<bool> payWithCoins;
    private Action onAdReward;
    private Icon badge = Icon.Gift;
    private Color accent = new Color32(0xE0, 0xA8, 0x1C, 255);
    private bool busy;

    /// <param name="payWithCoins">Spends the coins and grants the item; false if it could not.</param>
    /// <param name="adKind">Analytics kind of the ad; null hides the ad button.</param>
    /// <param name="onAdReward">Grants the item after a watched ad.</param>
    public void Setup(string titleText, string messageText, int coinCost, Func<bool> payWithCoins, string adKind,
        Action onAdReward, Icon icon, Color color)
    {
        title = titleText;
        message = messageText;
        cost = coinCost;
        this.payWithCoins = payWithCoins;
        this.adKind = adKind;
        this.onAdReward = onAdReward;
        badge = icon;
        accent = color;
    }

    public override Color? Accent => accent;
    public override Icon? Badge => badge;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, title, UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        UIKit.Label(card, message, UIKit.BodySize, "textSecondary");

        var coins = UIKit.Button(card, L.Get("pay_coins", cost), PayCoins, size: BtnSize.Large, icon: Icon.Coin, iconRole: "coin");
        coins.interactable = SaveStore.Instance.Data.Coins >= cost;
        if (!coins.interactable)
            UIKit.Button(card, L.Get("go_shop"), NoCoinsPopup.GoToShop, "surfaceAlt", "textPrimary", icon: Icon.Shop);

        if (adKind != null)
        {
            var ad = UIKit.Button(card, L.Get("watch_ad_free"), WatchAd, "coin", "background", icon: Icon.Video);
            ad.interactable = RewardedAds.Ready;
        }
        UIKit.Button(card, L.Get("close"), Close, "surfaceAlt", "textPrimary", BtnSize.Small);
    }

    private void PayCoins()
    {
        if (busy)
            return;
        if (payWithCoins == null || !payWithCoins())
        {
            Effects.Toast(L.Get("not_enough_coins"));
            return;
        }
        SaveStore.Instance.MarkDirty();
        Close();
    }

    private void WatchAd()
    {
        if (busy)
            return;
        busy = true;
        GetComponent<CanvasGroup>().interactable = false;
        RewardedAds.Watch(adKind, earned =>
        {
            if (this == null)
            {
                if (earned)
                    onAdReward?.Invoke();
                return;
            }
            busy = false;
            GetComponent<CanvasGroup>().interactable = true;
            if (!earned)
                return;
            onAdReward?.Invoke();
            SaveStore.Instance.MarkDirty();
            Close();
        });
    }
}
