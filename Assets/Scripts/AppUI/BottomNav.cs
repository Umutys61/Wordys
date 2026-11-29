using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bottom tabs with icons: Home · Shop · Themes · Stats. Hidden in the game screen.</summary>
public class BottomNav : MonoBehaviour
{
    public const float Height = 170;

    private static readonly (AppScreen screen, string key, Icon icon)[] Tabs =
    {
        (AppScreen.Home, "nav_home", Icon.Home),
        (AppScreen.Shop, "nav_shop", Icon.Shop),
        (AppScreen.Themes, "nav_themes", Icon.Palette),
        (AppScreen.Stats, "nav_stats", Icon.Stats),
    };

    private class Tab
    {
        public ThemedGraphic Label, Icon;
        public GameObject Pill;
    }

    private readonly Dictionary<AppScreen, Tab> tabs = new Dictionary<AppScreen, Tab>();

    public static BottomNav Create(Transform parent)
    {
        var rt = UIKit.Panel(parent, "surface", "BottomNav", Look.Plain);
        UIKit.Bottom(rt, Height);
        rt.GetComponent<Image>().raycastTarget = true;
        UIKit.Shadow(rt, 0.05f, offsetY: 6, alpha: 0.22f);
        var nav = rt.gameObject.AddComponent<BottomNav>();
        nav.Build(rt);
        return nav;
    }

    private void Build(RectTransform rt)
    {
        var row = UIKit.HStack(rt, 0, new RectOffset(16, 16, 10, 16), "Tabs");
        UIKit.Stretch(row);

        foreach (var (screen, key, icon) in Tabs)
        {
            var tabRt = UIKit.Rect(row, key);
            var hit = tabRt.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = tabRt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var target = screen;
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Instance?.Play(Sfx.Button);
                AppUI.Instance.Show(target);
            });

            // Selected tab: a soft accent wash behind the icon, a rounded rectangle like the cards
            // (corner ≈ 20 units, never a pill) — the icon itself turns accent.
            var pill = UIKit.Panel(tabRt, "accent", "Pill", Look.Flat, 0.16f, alpha: 0.16f);
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 1);
            pill.pivot = new Vector2(0.5f, 1);
            pill.sizeDelta = new Vector2(116, 68);
            pill.anchoredPosition = new Vector2(0, -8);

            var img = UIKit.IconImage(tabRt, icon, "textSecondary", 52);
            var irt = img.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1);
            irt.pivot = new Vector2(0.5f, 1);
            irt.sizeDelta = new Vector2(52, 52);
            irt.anchoredPosition = new Vector2(0, -16);

            var label = UIKit.FitLabel(tabRt, L.Get(key), 28, "textSecondary");
            var lrt = (RectTransform)label.transform;
            UIKit.Bottom(lrt, 40, 6, 4, 4);

            tabs[screen] = new Tab
            {
                Label = label.GetComponent<ThemedGraphic>(),
                Icon = img.GetComponent<ThemedGraphic>(),
                Pill = pill.gameObject
            };
        }
    }

    public void Select(AppScreen screen)
    {
        foreach (var pair in tabs)
        {
            bool on = pair.Key == screen;
            pair.Value.Label.Role = on ? "textPrimary" : "textSecondary";
            pair.Value.Icon.Role = on ? "accent" : "textSecondary";
            pair.Value.Pill.SetActive(on);
        }
    }
}
