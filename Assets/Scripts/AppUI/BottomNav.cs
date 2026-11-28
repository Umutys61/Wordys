using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bottom tabs: Home · Shop · Themes · Stats. Hidden in the game screen.</summary>
public class BottomNav : MonoBehaviour
{
    public const float Height = 170;

    private static readonly (AppScreen screen, string key)[] Tabs =
    {
        (AppScreen.Home, "nav_home"),
        (AppScreen.Shop, "nav_shop"),
        (AppScreen.Themes, "nav_themes"),
        (AppScreen.Stats, "nav_stats"),
    };

    private readonly Dictionary<AppScreen, (ThemedGraphic label, GameObject marker)> tabs =
        new Dictionary<AppScreen, (ThemedGraphic, GameObject)>();

    public static BottomNav Create(Transform parent)
    {
        var rt = UIKit.Panel(parent, "surface", "BottomNav");
        UIKit.Bottom(rt, Height);
        rt.GetComponent<Image>().raycastTarget = true;
        var nav = rt.gameObject.AddComponent<BottomNav>();
        nav.Build(rt);
        return nav;
    }

    private void Build(RectTransform rt)
    {
        var row = UIKit.HStack(rt, 0, new RectOffset(10, 10, 0, 10), "Tabs");
        UIKit.Stretch(row);

        foreach (var (screen, key) in Tabs)
        {
            var tab = UIKit.Rect(row, key);
            var hit = tab.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = tab.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var target = screen;
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Instance?.Play(Sfx.Button);
                AppUI.Instance.Show(target);
            });

            var marker = UIKit.Panel(tab, "accent", "Marker", rounded: true);
            marker.anchorMin = new Vector2(0.3f, 1);
            marker.anchorMax = new Vector2(0.7f, 1);
            marker.pivot = new Vector2(0.5f, 1);
            marker.offsetMin = new Vector2(0, -10);
            marker.offsetMax = Vector2.zero;

            var label = UIKit.Label(tab, L.Get(key), 36, "textSecondary", style: FontStyles.Bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 24;
            label.fontSizeMax = 36;
            UIKit.Stretch((RectTransform)label.transform, 6, 10, 6, 0);

            tabs[screen] = (label.GetComponent<ThemedGraphic>(), marker.gameObject);
        }
    }

    public void Select(AppScreen screen)
    {
        foreach (var pair in tabs)
        {
            bool on = pair.Key == screen;
            pair.Value.label.Role = on ? "accent" : "textSecondary";
            pair.Value.marker.SetActive(on);
        }
    }
}
