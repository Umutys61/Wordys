using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Standard button sizes: every button in the game uses one of these.</summary>
public enum BtnSize
{
    /// <summary>Main call to action (PLAY).</summary>
    Hero,
    /// <summary>Primary action in a card or popup.</summary>
    Large,
    /// <summary>Secondary actions, list rows.</summary>
    Medium,
    /// <summary>Compact (hints, toggles, chips).</summary>
    Small
}

/// <summary>
/// Builds themed uGUI objects from code in the "Kabarık 3D" style. Every coloured part gets a
/// ThemedGraphic, so a theme change recolours the whole UI without rebuilding it.
/// Sizes, gaps and radii come from the constants below so screens stay consistent.
/// </summary>
public static class UIKit
{
    // ---- design tokens ---------------------------------------------------
    public const float Margin = 40;       // screen side margin
    public const float Gap = 24;          // between stacked elements
    public const int CardPadding = 32;
    public const float CardRadius = 0.2f;
    public const int CardEdge = 8;
    public const float ButtonRadius = 0.3f;

    public const float TitleSize = 60;
    public const float HeadingSize = 44;
    public const float BodySize = 34;
    public const float CaptionSize = 28;

    private static (float height, float font, int edge, float icon) Metrics(BtnSize s)
    {
        switch (s)
        {
            case BtnSize.Hero: return (176, 62, 16, 64);
            case BtnSize.Large: return (132, 48, 14, 52);
            case BtnSize.Small: return (96, 34, 10, 40);
            default: return (112, 40, 12, 44);
        }
    }

    // ---- layout helpers ----------------------------------------------------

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
    public static ScrollRect ScrollList(Transform parent, out RectTransform content, float spacing = Gap, RectOffset padding = null)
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

        content = VStack(viewport, spacing, padding ?? new RectOffset((int)Margin, (int)Margin, 20, 60), "Content");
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

    // ---- surfaces ------------------------------------------------------------

    /// <summary>Coloured rectangle (theme role) in the given look.</summary>
    public static RectTransform Panel(Transform parent, string role, string name = "Panel", Look look = Look.Flat,
        float radius = CardRadius, int edge = CardEdge, float alpha = 1f)
    {
        var rt = Rect(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        ThemedGraphic.Attach(rt.gameObject, role, look, radius, edge, alpha);
        if (look == Look.Flat || look == Look.Inset)
            rt.gameObject.AddComponent<RoundFit>().Pill = radius >= 0.5f;
        return rt;
    }

    /// <summary>
    /// Card "A · Düz": a flat surface in the theme's card colour with a faint hairline, laid out
    /// vertically. Every card, list group and popup uses it, so they all read as one family.
    /// </summary>
    public static RectTransform Card(Transform parent, string name = "Card", string role = "surface", float spacing = 16,
        int padding = CardPadding, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var rt = FlatCard(parent, role, name);
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = new RectOffset(padding, padding, padding, padding);
        v.childAlignment = align;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return rt;
    }

    /// <summary>The bare card surface (no layout): flat fill plus hairline.</summary>
    public static RectTransform FlatCard(Transform parent, string role = "surface", string name = "Card",
        float radius = CardRadius, float alpha = 1f)
    {
        var rt = Panel(parent, role, name, Look.Flat, radius, 0, alpha);
        Hairline(rt, radius);
        return rt;
    }

    /// <summary>
    /// Thin light line just inside a rounded rect's outline, so flat cards separate from the
    /// background without a heavy shadow. Ignores layout and draws above the fill.
    /// </summary>
    // The project blends in linear colour space: a faint white over a dark card shows about three times
    // stronger than the same alpha in a web draft, so this stays very low (≈ #ffffff10 on screen).
    public static Image Hairline(RectTransform target, float radius = CardRadius, float alpha = 0.016f)
    {
        var rt = Rect(target, "Hairline");
        rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        Stretch(rt);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SkinSprites.Ring("rounded", radius, 2.5f);
        img.type = Image.Type.Sliced;
        img.raycastTarget = false;
        // Text colour at low strength: a light line on dark themes, a dark one on light themes.
        ThemedGraphic.Attach(rt.gameObject, "textPrimary", Look.Plain, alpha: alpha);
        rt.gameObject.AddComponent<RoundFit>();
        return img;
    }

    /// <summary>
    /// Shortcut tile "B · Köşeden renk sızan": the colour seeps in from the top-left corner and fades
    /// out across the tile. The tile's own image masks the glow, so the rounded corners stay clean.
    /// </summary>
    public static Image CornerGlow(RectTransform tile, Color color, float alpha = 0.34f)
    {
        var mask = tile.gameObject.GetComponent<Mask>() ?? tile.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;
        var rt = Rect(tile, "CornerGlow");
        rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        rt.SetAsFirstSibling();
        // A large soft disc centred on the corner: strongest there, gone by about two thirds across.
        rt.anchorMin = new Vector2(-1.15f, -0.5f);
        rt.anchorMax = new Vector2(1.15f, 2.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpriteFactory.Glow();
        img.raycastTarget = false;
        img.color = new Color(color.r, color.g, color.b, alpha);
        return img;
    }

    /// <summary>
    /// Washes a card's face with a colour (theme previews, highlighted rows). The wash sits behind the
    /// content (skipping a raised bottom edge when given); recolour it via the returned FixedColor.
    /// </summary>
    public static ThemedGraphic Tint(RectTransform card, Color color, float alpha = 0.16f, int edge = 0,
        float radius = CardRadius)
    {
        var wash = Panel(card, "surface", "Tint", Look.Flat, radius);
        wash.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        wash.SetAsFirstSibling();
        Stretch(wash, 0, 0, 0, edge);
        var g = wash.GetComponent<ThemedGraphic>();
        g.FixedColor = new Color(color.r, color.g, color.b, alpha);
        return g;
    }

    /// <summary>Small spaced capitals above a group of cards ("KELİMELER", "ALTIN PAKETLERİ").</summary>
    public static TMP_Text SectionLabel(Transform parent, string text)
    {
        var label = Label(parent, Wordys.Core.LanguageInfo.ToUpper(text, GameSettings.Language), CaptionSize, "textSecondary", TextAlignmentOptions.Left, FontStyles.Bold);
        label.characterSpacing = 8;
        label.margin = new Vector4(10, 18, 0, 0);
        return label;
    }

    /// <summary>Gives an icon badge a fixed colour with a white icon (category colours).</summary>
    public static void TintBadge(RectTransform badge, Color color)
    {
        foreach (var g in badge.GetComponentsInChildren<ThemedGraphic>(true))
            g.FixedColor = g.transform == badge ? color : Color.white;
    }

    /// <summary>
    /// Soft drop shadow behind a rect that is positioned by anchors (popup cards, bars):
    /// a sibling drawn just before the target that follows its size.
    /// </summary>
    public static void Shadow(RectTransform target, float radius = CardRadius, float offsetY = -14, float alpha = 0.45f)
    {
        var rt = Rect(target.parent, target.name + "Shadow");
        rt.SetSiblingIndex(target.GetSiblingIndex());
        rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = PuffySprites.Shadow(radius);
        img.type = Image.Type.Sliced;
        img.color = new Color(0, 0, 0, alpha);
        img.raycastTarget = false;
        var follow = rt.gameObject.AddComponent<FollowRect>();
        follow.Target = target;
        follow.Offset = new Vector2(0, offsetY);
        follow.Grow = 40;
    }

    // ---- text & icons -----------------------------------------------------------

    public static TMP_Text Label(Transform parent, string text, float size, string role = "textPrimary",
        TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
    {
        var rt = Rect(parent, "Label");
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        GameFonts.Apply(t);
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        // Baloo 2 has tall line metrics: with Ellipsis a big letter in a small box would vanish.
        // Width is handled by wrapping or FitLabel's auto-size, so let the height overflow.
        t.overflowMode = TextOverflowModes.Overflow;
        t.lineSpacing = -16;
        ThemedGraphic.Attach(rt.gameObject, role);
        return t;
    }

    /// <summary>One-line label that shrinks to fit instead of wrapping.</summary>
    public static TMP_Text FitLabel(Transform parent, string text, float size, string role = "textPrimary",
        TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Bold)
    {
        var t = Label(parent, text, size, role, align, style);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMin = size * 0.55f;
        t.fontSizeMax = size;
        return t;
    }

    public static Image IconImage(Transform parent, Icon icon, string role, float size)
    {
        var rt = Rect(parent, icon.ToString());
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = Icons.Get(icon);
        img.preserveAspect = true;
        img.raycastTarget = false;
        ThemedGraphic.Attach(rt.gameObject, role);
        Size(img, height: size, width: size);
        return img;
    }

    /// <summary>Icon on a flat round badge (home cards, result rows).</summary>
    public static RectTransform IconBadge(Transform parent, Icon icon, string role, string iconRole, float size)
    {
        var badge = Panel(parent, role, "Badge", Look.Flat, 0.5f, 0);
        Size(badge, height: size, width: size);
        var img = IconImage(badge, icon, iconRole, size * 0.52f);
        var irt = img.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = new Vector2(size * 0.52f, size * 0.52f);
        irt.anchoredPosition = Vector2.zero;
        return badge;
    }

    /// <summary>Flat capsule that lays its children out in a row (coin counter, streak, chips); same look as Tag.</summary>
    public static RectTransform Pill(Transform parent, string role = "surface", string name = "Pill")
    {
        var pill = Panel(parent, role, name, Look.Flat, 0.5f, 0);
        var h = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 12;
        h.padding = new RectOffset(18, 26, 8, 8);
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;
        return pill;
    }

    /// <summary>
    /// Small flat capsule label ("Hard", "Most popular"): even padding, content centred, no raised lip
    /// (the raised Pill's lip and lopsided padding looked crooked at this size).
    /// </summary>
    public static RectTransform Tag(Transform parent, string role, string name = "Tag", int padX = 16, int padY = 5, float spacing = 8)
    {
        var tag = Panel(parent, role, name, Look.Flat, 0.5f, 0);
        var h = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.padding = new RectOffset(padX, padX, padY, padY);
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        return tag;
    }

    /// <summary>Coin icon (used in counters and flying coins).</summary>
    public static Image Coin(Transform parent, float size) => IconImage(parent, global::Icon.Coin, "coin", size);

    /// <summary>Dark ink on the gold claim button: readable on gold in light and dark themes alike.</summary>
    public static readonly Color ClaimInk = new Color32(0x2B, 0x1E, 0x00, 255);

    /// <summary>
    /// A reward ready to take: solid gold capsule (not the theme's button style, so it always reads as gold),
    /// dark coin + text, gently pulsing. onClick null: just the look (the whole card is the button).
    /// </summary>
    public static RectTransform ClaimButton(Transform parent, string text, float fontSize, float coinSize, Action onClick)
    {
        // Flat rounded rectangle like the other buttons (no capsule, no raised lip), content centred.
        var pill = Panel(parent, "coin", "Claim", Look.Flat, ButtonRadius);
        var h = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 6;
        h.childAlignment = TextAnchor.MiddleCenter;
        h.padding = new RectOffset(16, 16, 4, 4);
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        var coin = IconImage(pill, global::Icon.Coin, "coin", coinSize);
        Fixed(coin, new Color32(0x9A, 0x62, 0x00, 255)); // deep amber: an embossed coin, not a black dot
        var label = Label(pill, text, fontSize, "coin", style: FontStyles.Bold);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        Fixed(label, ClaimInk);
        pill.gameObject.AddComponent<ClaimPulse>();

        if (onClick != null)
        {
            var button = pill.gameObject.AddComponent<Button>();
            var face = pill.GetComponent<Image>();
            face.raycastTarget = true; // panels ignore touches by default
            button.targetGraphic = face;
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Instance?.Play(Sfx.Button);
                onClick();
            });
            // Pressed: darkens. No PressSink: its squeeze is a scale, which the pulse already drives.
        }
        return pill;
    }

    // ---- buttons -------------------------------------------------------------------

    /// <summary>
    /// Raised button in one of the standard sizes, optional icon before the text.
    /// Sinks while pressed; onClick also plays the button sound.
    /// </summary>
    public static Button Button(Transform parent, string text, Action onClick, string role = "accent",
        string textRole = "accentText", BtnSize size = BtnSize.Medium, Icon? icon = null, string iconRole = null)
    {
        var m = Metrics(size);
        var rt = Rect(parent, "Button");
        var img = rt.gameObject.AddComponent<Image>();
        ThemedGraphic.Attach(rt.gameObject, role, Look.Raised, ButtonRadius, m.edge);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        var colors = button.colors;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.7f);
        colors.pressedColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        button.colors = colors;
        if (onClick != null)
            button.onClick.AddListener(() =>
            {
                SfxPlayer.Instance?.Play(Sfx.Button);
                onClick();
            });

        // Content sits on the face (above the bottom edge) and moves down when pressed.
        var content = HStack(rt, 14, new RectOffset(20, 20, 0, 0), "Content");
        content.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
        UnityEngine.Object.Destroy(content.GetComponent<LayoutElement>());
        Stretch(content, 0, 0, 0, m.edge);


        Image iconImg = null;
        if (icon.HasValue)
            iconImg = IconImage(content, icon.Value, iconRole ?? textRole, m.icon);
        // text == null means an icon-only button; "" still gets a label to fill in later.
        TMP_Text label = null;
        if (text != null)
        {
            label = FitLabel(content, text, m.font, textRole);
            Size(label, flexibleWidth: icon.HasValue ? -1 : 1);
        }

        // The theme's own button style (rim, candy, wood, glass...) draws the face, overlays and label effect.
        var skin = ButtonSkin.Get(img, SkinKind.Button, ButtonRadius, m.edge, label);
        skin.Face = content;
        skin.Icon = iconImg;
        skin.Big = size == BtnSize.Hero || size == BtnSize.Large;
        skin.Hero = size == BtnSize.Hero;
        rt.GetComponent<ThemedGraphic>().Refresh();

        PressSink.Add(rt.gameObject, content);
        Size(button, height: m.height);
        if (size == BtnSize.Hero)
            HeroShine.Add(rt);
        return button;
    }

    /// <summary>Square raised button showing only an icon (back, settings).</summary>
    public static Button IconButton(Transform parent, Icon icon, Action onClick, string role = "surfaceAlt",
        string iconRole = "textPrimary", BtnSize size = BtnSize.Small)
    {
        var b = Button(parent, null, onClick, role, iconRole, size, icon);
        Size(b, height: Metrics(size).height, width: Metrics(size).height);
        return b;
    }

    public static TMP_Text ButtonLabel(Button b) => b.GetComponentInChildren<TMP_Text>(true);

    /// <summary>
    /// Adds "[coin] price" after a button's label (hint costs). Returns the price text; hide the
    /// whole tag with its parent (the returned label's parent) when the price does not apply.
    /// </summary>
    public static TMP_Text PriceTag(Button b, BtnSize size, string textRole)
    {
        var m = Metrics(size);
        var content = b.transform.Find("Content");
        var tag = HStack(content, 6, null, "Price", TextAnchor.MiddleCenter, expandWidth: false);
        tag.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = false;
        Coin(tag, m.icon * 0.85f);
        var price = Label(tag, "", m.font, textRole, style: FontStyles.Bold);
        price.textWrappingMode = TextWrappingModes.NoWrap;
        return price;
    }

    /// <summary>Toggle-style button: shows on/off text and colours.</summary>
    public static void SetToggle(Button b, bool on, string onText, string offText)
    {
        b.GetComponent<ThemedGraphic>().Role = on ? "accent" : "surfaceAlt";
        var label = ButtonLabel(b);
        label.text = on ? onText : offText;
        label.GetComponent<ThemedGraphic>().Role = on ? "accentText" : "textSecondary";
    }

    // ---- switch & segmented control ---------------------------------------------------

    private const float SwitchW = 116, SwitchH = 66, KnobSize = 52;
    // Radii are fractions of the 128 px source sprite: 0.18 ≈ 23 units, 0.14 ≈ 18 units on screen.
    private const float SegmentSlotRadius = 0.18f, SegmentFillRadius = 0.14f;

    /// <summary>On/off switch (settings rows); show its state with SetSwitch.</summary>
    public static Button Switch(Transform parent, Action onClick)
    {
        var track = Panel(parent, "surfaceAlt", "Switch", Look.Inset, 0.5f);
        Size(track, height: SwitchH, width: SwitchW);
        var img = track.GetComponent<Image>();
        img.raycastTarget = true;
        var button = track.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() =>
        {
            SfxPlayer.Instance?.Play(Sfx.Button);
            onClick();
        });

        var knob = Panel(track, "textSecondary", "Knob", Look.Raised, 0.5f, 4);
        knob.anchorMin = knob.anchorMax = new Vector2(0, 0.5f);
        knob.sizeDelta = new Vector2(KnobSize, KnobSize);
        knob.anchoredPosition = new Vector2(SwitchH / 2, 0);
        return button;
    }

    /// <summary>Colours the switch and slides its knob (instantly the first time).</summary>
    public static void SetSwitch(Button sw, bool on)
    {
        sw.GetComponent<ThemedGraphic>().Role = on ? "accent" : "surfaceAlt";
        var knob = (RectTransform)sw.transform.Find("Knob");
        knob.GetComponent<ThemedGraphic>().Role = on ? "accentText" : "textSecondary";
        var target = new Vector2(on ? SwitchW - SwitchH / 2 : SwitchH / 2, 0);
        Vector2 from = knob.anchoredPosition;
        if (!sw.gameObject.activeInHierarchy || from == target)
        {
            knob.anchoredPosition = target;
            return;
        }
        Tween.Run(0.16f, Ease.OutQuad, () => k => knob.anchoredPosition = Vector2.LerpUnclamped(from, target, k), () => knob != null);
    }

    /// <summary>Segmented control: options side by side in a sunken slot; the chosen one is lit (SetSegment).</summary>
    public static Button[] Segmented(Transform parent, string[] labels, Action<int> onPick, float height = 80)
    {
        // Rounded rectangles like the cards (not pills): corners of about 23 and 18 units.
        var slot = Panel(parent, "surfaceAlt", "Segmented", Look.Inset, SegmentSlotRadius);
        Size(slot, height: height);
        var h = slot.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 6;
        h.padding = new RectOffset(6, 6, 6, 6);
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = true;

        var chips = new Button[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            int index = i;
            // Transparent hit area; the lit "Fill" underneath the label shows the chosen option.
            var chip = Rect(slot, "Option");
            EqualWidth(chip);
            var img = chip.gameObject.AddComponent<Image>();
            img.color = Color.clear;
            var fill = Panel(chip, "accent", "Fill", Look.Flat, SegmentFillRadius);
            Stretch(fill);
            var b = chip.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                SfxPlayer.Instance?.Play(Sfx.Button);
                onPick(index);
            });
            var label = FitLabel(chip, labels[i], 32, "textSecondary");
            Stretch((RectTransform)label.transform, 8, 0, 8, 4);
            chips[i] = b;
        }
        return chips;
    }

    /// <summary>One-line text box in a sunken slot (like Segmented), with a faded placeholder.</summary>
    public static TMP_InputField SearchField(Transform parent, string placeholder, Action<string> onChange, float height = 96)
    {
        var box = Panel(parent, "surfaceAlt", "Search", Look.Inset, SegmentSlotRadius);
        Size(box, height: height);
        var bg = box.GetComponent<Image>();
        bg.raycastTarget = true;

        var area = Rect(box, "TextArea");
        Stretch(area, 30, 6, 30, 10);
        area.gameObject.AddComponent<RectMask2D>();

        var hint = Label(area, placeholder, 34, "textSecondary", TextAlignmentOptions.Left);
        hint.textWrappingMode = TextWrappingModes.NoWrap;
        hint.lineSpacing = 0;
        Stretch((RectTransform)hint.transform);
        var text = Label(area, "", 34, "textPrimary", TextAlignmentOptions.Left);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.lineSpacing = 0;
        Stretch((RectTransform)text.transform);

        // Wire everything up before the field wakes so it never sees a missing text component.
        box.gameObject.SetActive(false);
        var input = box.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = hint;
        input.targetGraphic = bg;
        input.transition = Selectable.Transition.None;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.characterLimit = 20;
        // Android: type straight into this box; no extra native text field above the keyboard.
        input.shouldHideMobileInput = true;
        input.keyboardType = TouchScreenKeyboardType.Default;
        input.customCaretColor = true;
        input.caretColor = ThemeColors.Get("accent");
        input.caretWidth = 4;
        var sel = ThemeColors.Get("accent");
        sel.a = 0.35f;
        input.selectionColor = sel;
        input.onValueChanged.AddListener(v => onChange(v));
        box.gameObject.SetActive(true);
        return input;
    }

    /// <summary>Lights the chosen option of a Segmented control.</summary>
    public static void SetSegment(Button[] chips, int chosen)
    {
        for (int i = 0; i < chips.Length; i++)
        {
            bool on = i == chosen;
            chips[i].transform.Find("Fill").gameObject.SetActive(on);
            ButtonLabel(chips[i]).GetComponent<ThemedGraphic>().Role = on ? "accentText" : "textSecondary";
        }
    }

    // ---- progress -------------------------------------------------------------------

    /// <summary>
    /// Bar style "A · Kanal": a sunken track with the fill sitting inside it and a light streak along
    /// the top of the fill. Move it with SetProgress(fill, 0..1); recolour with the fill's ThemedGraphic.
    /// </summary>
    public static Image ProgressBar(Transform parent, out RectTransform fill, float height = 30, string role = "accent")
    {
        var track = Panel(parent, "background", "ProgressBar", Look.Inset, 0.5f);
        Size(track, height: height);

        fill = Panel(track, role, "Fill", Look.Flat, 0.5f);
        var gloss = Panel(fill, role, "Gloss", Look.Flat, 0.5f);
        gloss.GetComponent<ThemedGraphic>().FixedColor = new Color(1, 1, 1, 0.32f);
        float inner = height - 2 * BarPadding(height);
        gloss.anchorMin = new Vector2(0, 0.58f);
        gloss.anchorMax = new Vector2(1, 0.86f);
        gloss.offsetMin = new Vector2(inner * 0.35f, 0);
        gloss.offsetMax = new Vector2(-inner * 0.35f, 0);

        var bar = track.gameObject.AddComponent<BarFill>();
        bar.Padding = BarPadding(height);
        bar.Fill = fill;
        bar.Value = 0;
        return track.GetComponent<Image>();
    }

    private static float BarPadding(float height) => Mathf.Clamp(Mathf.Round(height * 0.16f), 3, 6);

    public static void SetProgress(RectTransform fill, float value01)
    {
        var bar = fill.parent.GetComponent<BarFill>();
        if (bar != null)
            bar.Value = value01;
    }

    /// <summary>Gives a graphic a fixed colour that no longer follows the current theme (theme previews).</summary>
    public static void Fixed(Graphic g, Color color)
    {
        var themed = g.GetComponent<ThemedGraphic>();
        if (themed != null)
        {
            // Keep the sprite the look already set; just stop following the theme.
            UnityEngine.Object.DestroyImmediate(themed);
        }
        g.color = color;
    }
}
