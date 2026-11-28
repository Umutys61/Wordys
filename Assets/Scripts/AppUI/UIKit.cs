using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds themed uGUI objects from code. Every coloured part gets a ThemedGraphic,
/// so a theme change recolours the whole UI without rebuilding it.
/// </summary>
public static class UIKit
{
    public static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    /// <summary>Fills the parent, with optional margins.</summary>
    public static void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    /// <summary>Anchors to the top edge with a fixed height.</summary>
    public static void Top(RectTransform rt, float height, float y = 0, float left = 0, float right = 0)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.offsetMin = new Vector2(left, -y - height);
        rt.offsetMax = new Vector2(-right, -y);
    }

    /// <summary>Anchors to the bottom edge with a fixed height.</summary>
    public static void Bottom(RectTransform rt, float height, float y = 0, float left = 0, float right = 0)
    {
        rt.anchorMin = new Vector2(0, 0);
        rt.anchorMax = new Vector2(1, 0);
        rt.pivot = new Vector2(0.5f, 0);
        rt.offsetMin = new Vector2(left, y);
        rt.offsetMax = new Vector2(-right, y + height);
    }

    public static LayoutElement Size(Component c, float height = -1, float width = -1, float flexibleWidth = -1, float flexibleHeight = -1)
    {
        var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
        if (height >= 0) le.preferredHeight = le.minHeight = height;
        if (width >= 0) le.preferredWidth = le.minWidth = width;
        // A fixed size means "do not grow" unless flexibility is asked for explicitly.
        le.flexibleWidth = flexibleWidth >= 0 ? flexibleWidth : width >= 0 ? 0 : -1;
        le.flexibleHeight = flexibleHeight >= 0 ? flexibleHeight : height >= 0 ? 0 : -1;
        return le;
    }

    /// <summary>Makes siblings in a horizontal stack share the width equally, whatever their content.</summary>
    public static void EqualWidth(Component c) => Size(c, width: 0, flexibleWidth: 1);

    /// <summary>Plain coloured rectangle (theme role).</summary>
    public static RectTransform Panel(Transform parent, string role, string name = "Panel", bool rounded = false, float alpha = 1f)
    {
        var rt = Rect(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        ThemedGraphic.Attach(rt.gameObject, role, panelSprite: rounded, alpha: alpha);
        img.raycastTarget = false;
        return rt;
    }

    /// <summary>Rounded card in the theme's surface colour, laid out vertically.</summary>
    public static RectTransform Card(Transform parent, string name = "Card", string role = "surface", float spacing = 12, int padding = 28)
    {
        var rt = Panel(parent, role, name, rounded: true);
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = new RectOffset(padding, padding, padding, padding);
        v.childAlignment = TextAnchor.MiddleCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return rt;
    }

    public static TMP_Text Label(Transform parent, string text, float size, string role = "textPrimary",
        TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
    {
        var rt = Rect(parent, "Label");
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Ellipsis;
        ThemedGraphic.Attach(rt.gameObject, role);
        return t;
    }

    /// <summary>Rounded themed button with a centred label. onClick also plays the button sound.</summary>
    public static Button Button(Transform parent, string text, Action onClick, string role = "accent",
        string textRole = "accentText", float height = 120, float fontSize = 46)
    {
        var rt = Rect(parent, "Button");
        var img = rt.gameObject.AddComponent<Image>();
        ThemedGraphic.Attach(rt.gameObject, role, panelSprite: true);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        var colors = button.colors;
        colors.disabledColor = new Color(1, 1, 1, 0.45f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        button.colors = colors;
        if (onClick != null)
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Instance?.Play(Sfx.Button);
                onClick();
            });

        var label = Label(rt, text, fontSize, textRole, style: FontStyles.Bold);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = fontSize * 0.5f;
        label.fontSizeMax = fontSize;
        Stretch((RectTransform)label.transform, 16, 0, 16, 0);

        Size(button, height: height);
        return button;
    }

    public static TMP_Text ButtonLabel(Button b) => b.GetComponentInChildren<TMP_Text>(true);

    /// <summary>Horizontal bar; move it with SetProgress(fill, 0..1).</summary>
    public static Image ProgressBar(Transform parent, out RectTransform fill, float height = 28)
    {
        var back = Panel(parent, "surfaceAlt", "ProgressBar", rounded: true);
        Size(back, height: height);
        fill = Panel(back, "accent", "Fill", rounded: true);
        Stretch(fill);
        SetProgress(fill, 0);
        return back.GetComponent<Image>();
    }

    public static void SetProgress(RectTransform fill, float value01)
    {
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(Mathf.Clamp01(value01), 1);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        fill.gameObject.SetActive(value01 > 0.001f);
    }

    public static RectTransform VStack(Transform parent, float spacing, RectOffset padding, string name = "VStack",
        TextAnchor align = TextAnchor.UpperCenter)
    {
        var rt = Rect(parent, name);
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = padding ?? new RectOffset();
        v.childAlignment = align;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return rt;
    }

    public static RectTransform HStack(Transform parent, float spacing, RectOffset padding = null, string name = "HStack",
        TextAnchor align = TextAnchor.MiddleCenter, bool expandWidth = true)
    {
        var rt = Rect(parent, name);
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.padding = padding ?? new RectOffset();
        h.childAlignment = align;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = expandWidth;
        h.childForceExpandHeight = true;
        // Inside a vertical stack a row is as tall as its content, not stretched to fill.
        rt.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0;
        return rt;
    }

    /// <summary>Vertical scroll list; add children to content (it grows with them).</summary>
    public static ScrollRect ScrollList(Transform parent, out RectTransform content, float spacing = 24, RectOffset padding = null)
    {
        var rt = Rect(parent, "Scroll");
        var scroll = rt.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.scrollSensitivity = 40;

        var viewport = Rect(rt, "Viewport");
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0); // catches drags between cards

        content = VStack(viewport, spacing, padding ?? new RectOffset(40, 40, 30, 60), "Content");
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = content.offsetMax = Vector2.zero;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        return scroll;
    }

    /// <summary>Removes every child (used when a list is rebuilt).</summary>
    public static void Clear(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
            UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
    }

    /// <summary>Small coloured circle (coin icon, dots).</summary>
    public static Image Dot(Transform parent, string role, float size)
    {
        var rt = Rect(parent, "Dot");
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpriteFactory.Circle();
        img.preserveAspect = true;
        img.raycastTarget = false;
        ThemedGraphic.Attach(rt.gameObject, role);
        Size(img, height: size, width: size);
        return img;
    }

    /// <summary>Gives a graphic a fixed colour that no longer follows the current theme (theme previews).</summary>
    public static void Fixed(Graphic g, Color color)
    {
        var themed = g.GetComponent<ThemedGraphic>();
        if (themed != null)
            UnityEngine.Object.DestroyImmediate(themed);
        g.color = color;
    }

    /// <summary>Toggle-style button: shows on/off text and colours.</summary>
    public static void SetToggle(Button b, bool on, string onText, string offText)
    {
        b.GetComponent<ThemedGraphic>().Role = on ? "accent" : "surfaceAlt";
        var label = ButtonLabel(b);
        label.text = on ? onText : offText;
        label.GetComponent<ThemedGraphic>().Role = on ? "accentText" : "textSecondary";
    }
}
