using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Shop (spec §9, §7.5): Remove Ads and the Neon theme at the store's localised price, plus restore.
/// </summary>
public class ShopScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Shop;

    private const string NeonProduct = "theme_neon";

    private RectTransform stack;
    private bool busy;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        stack = UIKit.VStack(content, 30, new RectOffset(40, 40, 0, 40), "Stack");
        UIKit.Stretch(stack);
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
        var neon = catalog.ThemeForProduct(NeonProduct);

        Title(stack, L.Get("shop"));
        Product(Icon.Video, "danger", L.Get("remove_ads"), L.Get("remove_ads_desc"), Entitlements.RemoveAds, data.AdsRemoved);
        Product(Icon.Palette, "tileWrongPlace", L.Get("neon_theme"), L.Get("neon_theme_desc"), NeonProduct, neon != null && catalog.IsOwned(data, neon.Id));

        var restore = UIKit.Button(stack, L.Get("restore"), Restore, "surfaceAlt", "textPrimary");
        restore.interactable = Services.Store.Ready && !busy;
    }

    private void Product(Icon icon, string badgeRole, string title, string description, string productId, bool owned)
    {
        var card = UIKit.Card(stack, title, spacing: 16, padding: 30);
        var head = UIKit.HStack(card, 18, null, "Head", TextAnchor.MiddleLeft, expandWidth: false);
        UIKit.Size(head, height: 84);
        head.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        UIKit.IconBadge(head, icon, badgeRole, "textPrimary", 80);
        var titleLabel = UIKit.FitLabel(head, title, UIKit.HeadingSize, "textPrimary", TextAlignmentOptions.Left);
        UIKit.Size(titleLabel, flexibleWidth: 1);
        UIKit.Label(card, description, 32, "textSecondary", TextAlignmentOptions.Left);

        string price = PriceText.Display(Services.Store.PriceOf(productId));
        string text = owned ? L.Get("owned") : price ?? L.Get("store_unavailable");
        var buy = UIKit.Button(card, text, () => Buy(productId), size: BtnSize.Large, icon: owned ? Icon.Check : (Icon?)null);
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
