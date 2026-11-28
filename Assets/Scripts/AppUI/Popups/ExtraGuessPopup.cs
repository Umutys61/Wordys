using System;
using TMPro;
using UnityEngine;

/// <summary>Last row failed on a journey level: one more guess for coins (spec §5.3). Ad option is shown but off.</summary>
public class ExtraGuessPopup : Popup
{
    private int cost;
    private bool canAfford;
    private Func<bool> onBuy;
    private Action onDecline;

    public void Setup(int price, bool affordable, Func<bool> buy, Action decline)
    {
        cost = price;
        canAfford = affordable;
        onBuy = buy;
        onDecline = decline;
    }

    public override void OnBack() => Decline();

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("extra_guess_title"), 62, "danger", style: FontStyles.Bold);
        UIKit.Label(card, canAfford ? L.Get("extra_guess_offer", cost) : L.Get("extra_guess_no_coins", cost), 40, "textPrimary");

        var buy = UIKit.Button(card, L.Get("extra_guess_buy", cost), Buy, height: 130);
        buy.interactable = canAfford;

        var ad = UIKit.Button(card, L.Get("watch_ad_soon"), null, "surfaceAlt", "textSecondary", height: 100, fontSize: 34);
        ad.interactable = false; // Plan 3

        UIKit.Button(card, L.Get("give_up"), Decline, "surfaceAlt", "textPrimary", height: 110, fontSize: 40);
    }

    private void Buy()
    {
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
        Close();
        onDecline?.Invoke();
    }
}
