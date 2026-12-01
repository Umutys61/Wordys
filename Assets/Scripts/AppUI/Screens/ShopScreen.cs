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

    // Card colours (fixed, like the achievement categories): red no-ads, purple premium, gold coins.
    private static readonly Color AdsColor = new Color32(0xD8, 0x3A, 0x4E, 255);
    private static readonly Color PremiumColor = new Color32(0x7A, 0x4F, 0xD6, 255);
    private static readonly Color CoinColor = new Color32(0xE0, 0xA0, 0x1A, 255);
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

        // Starter pack: first hours only, on top while it lasts.
        if (StarterOffer.IsVisible(data, EconomyConfig.Default, Services.Now))
        {
            var pack = Product(Icon.Gift, StarterPackPopup.PackColor, L.Get("starter_pack"), Entitlements.StarterPack, false);
            UIKit.Label(pack, StarterPackPopup.TimeLeft(), UIKit.CaptionSize + 2, "danger", TextAlignmentOptions.Left, FontStyles.Bold);
            StarterPackPopup.Contents(pack);
            BuyButton(pack, Entitlements.StarterPack, false);
        }

        CoinPackRow();

        UIKit.SectionLabel(stack, L.Get("shop_section_premium"));
        var ads = Product(Icon.Video, AdsColor, L.Get("remove_ads"), Entitlements.RemoveAds, data.AdsRemoved, crossed: true);
        foreach (var key in new[] { "no_banner", "no_interstitial", "rewarded_optional" })
            Benefit(ads, L.Get(key));
        BuyButton(ads, Entitlements.RemoveAds, data.AdsRemoved);

        // Premium themes (sold in the store) come from the theme files: a new one needs no code here.
        foreach (var theme in catalog.All)
        {
            if (theme.UnlockType != "premium" || string.IsNullOrEmpty(theme.ProductId))
                continue;
            bool owned = catalog.IsOwned(data, theme.Id);
            var card = Product(Icon.Palette, PremiumColor, L.Get("theme_named", theme.Name(GameSettings.Language)), theme.ProductId, owned);
            ThemesScreen.MiniBoard(card, theme);
            string descKey = "theme_desc_" + theme.Id;
            string desc = L.Get(descKey);
            if (desc != descKey)
                UIKit.Label(card, desc, 32, "textSecondary");
            BuyButton(card, theme.ProductId, owned);
        }

        // Themes for coins live on the Themes screen; point there instead of repeating them.
        UIKit.SectionLabel(stack, L.Get("shop_section_more"));
        var more = Product(Icon.Palette, CoinColor, L.Get("coin_themes"), null, false);
        UIKit.Label(more, L.Get("coin_themes_desc"), 32, "textSecondary", TextAlignmentOptions.Left);
        UIKit.Button(more, L.Get("go_to_themes"), () => AppUI.Instance.Show(AppScreen.Themes), "surfaceAlt", "textPrimary",
            icon: Icon.Palette);

        var restore = UIKit.Button(stack, L.Get("restore"), Restore, "surfaceAlt", "textSecondary", BtnSize.Small);
        restore.interactable = !busy;
    }

    /// <summary>Card with an icon badge and title; crossed draws a red slash over the icon ("no ads").</summary>
    private RectTransform Product(Icon icon, Color color, string title, string productId, bool owned, bool crossed = false)
    {
        var card = UIKit.Card(stack, title, spacing: 18, padding: 30);
        UIKit.CornerGlow(card, color, 0.2f);
        var head = UIKit.HStack(card, 18, null, "Head", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Size(head, height: 88);
        head.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        var badge = UIKit.IconBadge(head, icon, "accent", "accentText", 84);
        UIKit.TintBadge(badge, color);
        if (crossed)
        {
            var slash = UIKit.Panel(badge, "textPrimary", "Slash", Look.Flat, 0.5f);
            slash.GetComponent<ThemedGraphic>().FixedColor = Color.white;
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
        bool awaiting = Services.Store.IsAwaitingApproval(productId);
        string text = owned ? L.Get("owned") : awaiting ? L.Get("purchase_pending_short") : price ?? L.NoPriceLabel;
        // No price yet (store offline): a quiet grey button instead of a dimmed big green one. It still answers a
        // tap with the reason (no internet / store not reachable) instead of doing nothing.
        bool unavailable = !owned && (awaiting || price == null);
        var buy = UIKit.Button(card, text, () => Buy(productId), unavailable ? "surfaceAlt" : "accent",
            unavailable ? "textSecondary" : "accentText", unavailable ? BtnSize.Medium : BtnSize.Large,
            owned ? Icon.Check : (Icon?)null);
        buy.interactable = !owned && !busy;
    }

    /// <summary>Three coin packs side by side: coin pile, amount, ribbon, store price.</summary>
    private void CoinPackRow()
    {
        UIKit.SectionLabel(stack, L.Get("coin_packs"));
        var row = UIKit.HStack(stack, 18, null, "CoinPacks");
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
        for (int i = 0; i < CoinPacks.All.Count; i++)
        {
            var pack = CoinPacks.All[i];
            var card = UIKit.Card(row, pack.ProductId, spacing: 10, padding: 18);
            UIKit.CornerGlow(card, CoinColor, 0.2f);
            UIKit.EqualWidth(card);

            // Ribbon (or an empty line of the same height, so the three cards line up).
            var ribbonRow = UIKit.HStack(card, 0, null, "Ribbon", TextAnchor.MiddleCenter, expandWidth: false);
            UIKit.Size(ribbonRow, height: 40);
            if (pack.Ribbon != null)
            {
                // Flat, evenly padded capsule (the raised pill's lip and lopsided padding looked crooked here).
                var ribbon = UIKit.Panel(ribbonRow, i == CoinPacks.All.Count - 1 ? "danger" : "accent", "Ribbon", Look.Flat, 0.5f, 0);
                var h = ribbon.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(16, 16, 5, 5);
                h.childAlignment = TextAnchor.MiddleCenter;
                h.childControlWidth = h.childControlHeight = true;
                h.childForceExpandWidth = h.childForceExpandHeight = false;
                var rt = UIKit.Label(ribbon, L.Get(pack.Ribbon), 22, "accentText", TextAlignmentOptions.Center, FontStyles.Bold);
                rt.textWrappingMode = TextWrappingModes.NoWrap;
            }

            // A pile of 1, 2 or 3 coins, bigger packs bigger piles.
            var pile = UIKit.Rect(card, "Pile");
            UIKit.Size(pile, height: 110);
            for (int c = 0; c <= i; c++)
            {
                var coin = UIKit.Coin(pile, 78).rectTransform;
                coin.GetComponent<LayoutElement>().ignoreLayout = true;
                coin.anchorMin = coin.anchorMax = new Vector2(0.5f, 0.5f);
                coin.sizeDelta = new Vector2(78, 78);
                coin.anchoredPosition = new Vector2((c - i * 0.5f) * 30f, (c % 2) * 14f - 6f);
            }

            var amount = UIKit.FitLabel(card, pack.Coins.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")), 44, "coin");
            UIKit.Size(amount, height: 56);

            string price = PriceText.Display(Services.Store.PriceOf(pack.ProductId));
            bool awaiting = Services.Store.IsAwaitingApproval(pack.ProductId);
            bool available = price != null && !awaiting;
            var buy = UIKit.Button(card, awaiting ? L.Get("purchase_pending_short") : price ?? L.NoPriceLabel,
                () => Buy(pack.ProductId), available ? "accent" : "surfaceAlt",
                available ? "accentText" : "textSecondary", BtnSize.Small);
            buy.interactable = !busy;
        }
    }

    private void Buy(string productId)
    {
        if (Services.Store.IsAwaitingApproval(productId))
        {
            Effects.Toast(L.Get("purchase_pending"));
            return;
        }
        if (Services.Store.PriceOf(productId) == null)
        {
            Effects.Toast(L.StoreUnavailableMessage);
            return;
        }
        busy = true;
        Rebuild();
        Services.Store.Buy(productId, result =>
        {
            busy = false;
            Effects.Toast(L.PurchaseMessage(result));
            if (result == PurchaseResult.Completed)
            {
                SfxPlayer.Instance?.Play(Sfx.Chest);
                // Coins: fly from the pack's place in the list to the counter.
                var source = stack != null ? stack.Find("CoinPacks/" + productId) as RectTransform : null;
                if (CoinPacks.IsPack(productId) && source != null && AppUI.Instance.TopBar != null)
                    Effects.CoinFly(source, AppUI.Instance.TopBar.CoinIcon, 10);
            }
            Rebuild();
        });
    }

    private void Restore()
    {
        if (!Services.Store.Ready)
        {
            Effects.Toast(L.StoreUnavailableMessage);
            return;
        }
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
