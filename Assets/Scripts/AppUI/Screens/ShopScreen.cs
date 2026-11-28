using TMPro;
using UnityEngine;

/// <summary>Shop (spec §9). Purchases arrive with Plan 3; until then every button says "coming soon".</summary>
public class ShopScreen : ScreenBase
{
    public override AppScreen Id => AppScreen.Shop;

    protected override void Build(RectTransform root)
    {
        var content = ContentArea(root);
        var stack = UIKit.VStack(content, 30, new RectOffset(40, 40, 0, 40), "Stack");
        UIKit.Stretch(stack);

        Title(stack, L.Get("shop"));
        Product(stack, L.Get("remove_ads"), L.Get("remove_ads_desc"));
        Product(stack, L.Get("neon_theme"), L.Get("neon_theme_desc"));

        var restore = UIKit.Button(stack, L.Get("restore"), null, "surfaceAlt", "textSecondary", height: 110, fontSize: 38);
        restore.interactable = false;
    }

    private static void Product(Transform parent, string title, string description)
    {
        var card = UIKit.Card(parent, title, spacing: 16, padding: 34);
        UIKit.Label(card, title, 48, "textPrimary", TextAlignmentOptions.Left, FontStyles.Bold);
        UIKit.Label(card, description, 32, "textSecondary", TextAlignmentOptions.Left);
        var buy = UIKit.Button(card, L.Get("coming_soon"), null, height: 110, fontSize: 40);
        buy.interactable = false;
    }
}
