using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Shop (spec §9, §7.5): Remove Ads (with what it removes) and every premium theme (with a preview board)
/// at the store's localised price, a way to the coin themes, and restore.
/// </summary>
public class ShopScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Shop;

    private RectTransform stack;
    private bool busy;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var scroll = UIKit.ScrollList(content, out stack, 30, new RectOffset(40, 40, 0, 60));
        UIKit.Stretch((RectTransform)scroll.transform);
    }

    public override void OnShow()
    {
        Services.Store.OnStateChanged += Rebuild;
        SaveStore.Instance.OnChanged += Rebuild;
        Rebuild();
    }

    public override void OnHide()
    {
        if (Services.Store != null)
            Services.Store.OnStateChanged -= Rebuild;
        if (SaveStore.Instance != null)
            SaveStore.Instance.OnChanged -= Rebuild;
    }

    private void OnDestroy() => OnHide();

    private void Rebuild()
    {
        if (stack == null)
            return;
        UIKit.Clear(stack);

        var data = SaveStore.Instance.Data;
        var catalog = ThemeManager.Instance.Catalog;

        Title(stack, L.Get("shop"));

        var ads = Product(Icon.Video, "danger", L.Get("remove_ads"), Entitlements.RemoveAds, data.AdsRemoved, crossed: true);
        foreach (var key in new[] { "no_banner", "no_interstitial", "rewarded_optional" })
            Benefit(ads, L.Get(key));
        BuyButton(ads, Entitlements.RemoveAds, data.AdsRemoved);

        // Premium themes (sold in the store) come from the theme files: a new one needs no code here.
        foreach (var theme in catalog.All)
        {
            if (theme.UnlockType != "premium" || string.IsNullOrEmpty(theme.ProductId))
                continue;
            bool owned = catalog.IsOwned(data, theme.Id);
            var card = Product(Icon.Palette, "tileWrongPlace", L.Get("theme_named", theme.Name(GameSettings.Language)), theme.ProductId, owned);
            ThemesScreen.MiniBoard(card, theme);
            string descKey = "theme_desc_" + theme.Id;
            string desc = L.Get(descKey);
            if (desc != descKey)
                UIKit.Label(card, desc, 32, "textSecondary");
            BuyButton(card, theme.ProductId, owned);
        }

        // Themes for coins live on the Themes screen; point there instead of repeating them.
        var more = Product(Icon.Palette, "coin", L.Get("coin_themes"), null, false);
        UIKit.Label(more, L.Get("coin_themes_desc"), 32, "textSecondary", TextAlignmentOptions.Left);
        UIKit.Button(more, L.Get("go_to_themes"), () => AppUI.Instance.Show(AppScreen.Themes), "surfaceAlt", "textPrimary",
            icon: Icon.Palette);

        var restore = UIKit.Button(stack, L.Get("restore"), Restore, "surfaceAlt", "textSecondary", BtnSize.Small);
        restore.interactable = Services.Store.Ready && !busy;
    }

    /// <summary>Card with an icon badge and title; crossed draws a red slash over the icon ("no ads").</summary>
    private RectTransform Product(Icon icon, string badgeRole, string title, string productId, bool owned, bool crossed = false)
    {
        var card = UIKit.Card(stack, title, spacing: 18, padding: 30);
        var head = UIKit.HStack(card, 18, null, "Head", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Size(head, height: 88);
        head.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        var badge = UIKit.IconBadge(head, icon, badgeRole, badgeRole == "coin" ? "background" : "textPrimary", 84);
        if (crossed)
        {
            var slash = UIKit.Panel(badge, "textPrimary", "Slash", Look.Flat, 0.5f);
            slash.sizeDelta = new Vector2(70, 9);
            slash.anchoredPosition = new Vector2(0, 4);
            slash.localEulerAngles = new Vector3(0, 0, 40);
        }
        var titleLabel = UIKit.FitLabel(head, title, UIKit.HeadingSize, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(titleLabel, flexibleWidth: 1);
        if (owned)
            UIKit.IconImage(head, Icon.Check, "accent", 56);
        return card;
    }

    private static void Benefit(Transform card, string text)
    {
        var row = UIKit.HStack(card, 14, new RectOffset(6, 0, 0, 0), "Benefit", TextAnchor.MiddleLeft, expandWidth: false);
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        UIKit.IconImage(row, Icon.Check, "accent", 40);
        var label = UIKit.Label(row, text, 32, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(label, flexibleWidth: 1);
    }

    private void BuyButton(Transform card, string productId, bool owned)
    {
        string price = PriceText.Display(Services.Store.PriceOf(productId));
        string text = owned ? L.Get("owned") : price ?? L.Get("store_unavailable");
        // No price yet (store offline): a quiet grey button instead of a dimmed big green one.
        bool unavailable = !owned && price == null;
        var buy = UIKit.Button(card, text, () => Buy(productId), unavailable ? "surfaceAlt" : "accent",
            unavailable ? "textSecondary" : "accentText", unavailable ? BtnSize.Medium : BtnSize.Large,
            owned ? Icon.Check : (Icon?)null);
        buy.interactable = !owned && price != null && !busy;
    }

    private void Buy(string productId)
    {
        busy = true;
        Rebuild();
        Services.Store.Buy(productId, ok =>
        {
            busy = false;
            Effects.Toast(L.Get(ok ? "purchase_done" : "purchase_failed"));
            if (ok)
                SfxPlayer.Instance?.Play(Sfx.Chest);
            Rebuild();
        });
    }

    private void Restore()
    {
        busy = true;
        Rebuild();
        Services.Store.Restore(ok =>
        {
            busy = false;
            Effects.Toast(L.Get(ok ? "restore_done" : "restore_failed"));
            Rebuild();
        });
    }
}
