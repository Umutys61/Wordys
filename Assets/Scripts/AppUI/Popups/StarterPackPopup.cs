using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Starter pack offer (no ads + coins + a theme, first hours only). Opens by itself once after the
/// first levels (StarterOffer.ShouldPopUp); the shop shows the same contents as a card.
/// </summary>
public class StarterPackPopup : Popup
{
    public static readonly Color PackColor = new Color32(0xE0, 0x6A, 0x1C, 255);

    private bool busy;
    private TMP_Text timer;
    private float nextTick;

    public override Color? Accent => PackColor;
    public override Icon? Badge => Icon.Gift;

    public override void Build(RectTransform card)
    {
        UIKit.Label(card, L.Get("starter_pack"), UIKit.TitleSize, "textPrimary", style: FontStyles.Bold);
        timer = UIKit.Label(card, TimeLeft(), UIKit.CaptionSize + 2, "danger", style: FontStyles.Bold);
        Contents(card);

        string price = PriceText.Display(Services.Store.PriceOf(Entitlements.StarterPack));
        var buy = UIKit.Button(card, price ?? L.NoPriceLabel, Buy, price != null ? "accent" : "surfaceAlt",
            price != null ? "accentText" : "textSecondary", BtnSize.Large);
        buy.interactable = !Services.Store.IsAwaitingApproval(Entitlements.StarterPack);
        UIKit.Button(card, L.Get("maybe_later"), Close, "surfaceAlt", "textPrimary", BtnSize.Small);
    }

    /// <summary>The three things in the pack, one row each.</summary>
    public static void Contents(Transform card)
    {
        var economy = EconomyConfig.Default;
        var theme = ThemeManager.Instance.Catalog.Get(economy.StarterPackTheme);
        string themeName = theme != null ? theme.Name(GameSettings.Language) : economy.StarterPackTheme;
        Row(card, Icon.Video, AdsRowColor, L.Get("remove_ads"));
        Row(card, Icon.Coin, null, L.Get("starter_coins", economy.StarterPackCoins.ToString("N0",
            System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))));
        Row(card, Icon.Palette, new Color32(0x7A, 0x4F, 0xD6, 255), L.Get("theme_named", themeName));
    }

    private static readonly Color AdsRowColor = new Color32(0xD8, 0x3A, 0x4E, 255);

    private static void Row(Transform card, Icon icon, Color? color, string text)
    {
        var row = UIKit.HStack(card, 18, new RectOffset(6, 0, 0, 0), "Item", TextAnchor.MiddleLeft, expandWidth: false);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        if (icon == Icon.Coin)
            UIKit.Coin(row, 64);
        else
            UIKit.TintBadge(UIKit.IconBadge(row, icon, "accent", "accentText", 64), color ?? PackColor);
        var label = UIKit.Label(row, text, 36, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        UIKit.Size(label, flexibleWidth: 1);
    }

    /// <summary>"12 h 5 min left".</summary>
    public static string TimeLeft()
    {
        long left = StarterOffer.SecondsLeft(SaveStore.Instance.Data, EconomyConfig.Default, Services.Now);
        return L.Get("starter_left", left / 3600, left % 3600 / 60);
    }

    private void Update()
    {
        if (timer == null || Time.unscaledTime < nextTick)
            return;
        nextTick = Time.unscaledTime + 1f;
        timer.text = TimeLeft();
    }

    private void Buy()
    {
        if (busy)
            return;
        if (Services.Store.PriceOf(Entitlements.StarterPack) == null)
        {
            Effects.Toast(L.StoreUnavailableMessage);
            return;
        }
        busy = true;
        GetComponent<CanvasGroup>().interactable = false;
        Services.Analytics?.Log("starter_pack_tap", ("place", "popup"));
        Services.Store.Buy(Entitlements.StarterPack, result =>
        {
            Effects.Toast(L.PurchaseMessage(result));
            if (this == null)
                return;
            busy = false;
            GetComponent<CanvasGroup>().interactable = true;
            if (result == PurchaseResult.Completed)
            {
                SfxPlayer.Instance?.Play(Sfx.Chest);
                Close();
            }
        });
    }
}
