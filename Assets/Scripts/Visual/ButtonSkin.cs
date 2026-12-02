using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

public enum SkinKind
{
    Button,
    Key,
    Tile
}

/// <summary>
/// Draws a button, keyboard key or letter tile in the current theme's own button style (ButtonLook):
/// body shape and face, rim line, inner glow, gloss, wood grain, sideways gradient, ornaments,
/// a coloured halo or a sticker shadow behind it, and the label effect.
/// Colours come from the element's role colour, so one style fits any palette.
/// Overlays live in a "face" rect above the bottom edge, so they sink with the press.
/// </summary>
[RequireComponent(typeof(Image))]
public class ButtonSkin : MonoBehaviour
{
    public SkinKind Kind;
    /// <summary>Hero / large buttons: halo, ornaments.</summary>
    public bool Big;
    /// <summary>The PLAY button (sticker tilt).</summary>
    public bool Hero;
    public float Radius01 = 0.3f;
    public int BaseEdge = 12;
    /// <summary>Area above the bottom edge. Buttons pass their Content; keys and tiles get one made here.</summary>
    public RectTransform Face;
    public TMP_Text Label;
    /// <summary>Icon next to the label (tinted like the label on dark / neon faces).</summary>
    public Graphic Icon;
    public ThemeDefinition PreviewTheme;

    /// <summary>Bottom edge depth used for the current theme, and how far the face is sunk right now.</summary>
    public int EffectiveEdge { get; private set; }
    public int Sink { get; private set; }

    private Image body;
    private Image rim, rim2, inner, gloss, wood, side;
    private Image starLeft, starRight;
    private Image halo, shadow;
    private bool ownsFace;
    private bool haloOn, shadowOn, orderDirty;

    public static ButtonSkin Get(Image image, SkinKind kind, float radius01, int edge, TMP_Text label = null)
    {
        var skin = image.GetComponent<ButtonSkin>() ?? image.gameObject.AddComponent<ButtonSkin>();
        skin.Kind = kind;
        skin.Radius01 = radius01;
        skin.BaseEdge = edge;
        if (label != null)
            skin.Label = label;
        return skin;
    }

    /// <summary>Overlays off (an empty tile slot drawn some other way).</summary>
    public static void Hide(Image image)
    {
        var skin = image != null ? image.GetComponent<ButtonSkin>() : null;
        if (skin != null)
            skin.SetOverlays(false);
    }

    /// <summary>Theme roles that are surfaces, not accents: neutral rims, no glow, no gradient.</summary>
    public static bool IsNeutralRole(string role) =>
        role == "surface" || role == "surfaceAlt" || role == "background" || role == "keyDefault" ||
        role == "keyDisabled" || role == "tileEmpty" || role == "tileAbsent";

    /// <summary>neutral: a surface-type element (grey key, secondary button) rather than a coloured one.</summary>
    public void Apply(Color role, bool pressed, bool neutral)
    {
        body = body != null ? body : GetComponent<Image>();
        var theme = PreviewTheme ?? ThemeColors.Theme;
        var look = Kind == SkinKind.Key ? theme.Keys : Kind == SkinKind.Tile ? theme.Tiles : theme.Buttons;

        // ---- shape and edge
        string shape = look.Shape;
        float radius = look.Radius;
        if (Kind == SkinKind.Tile)
        {
            // Tiles keep the theme's tile shape (circles in Orman); only cut corners carry over.
            shape = look.Shape == "chamfer" ? "chamfer" : "rounded";
            radius = theme.Tile.Shape == "circle" ? 0.5f : theme.Tile.Shape == "square" ? 0.08f : Mathf.Max(theme.Tile.Radius, 0.1f);
        }
        else if (Kind == SkinKind.Key && look.Shape == "rounded")
        {
            radius = Mathf.Min(radius, 0.26f);
        }

        EffectiveEdge = Mathf.RoundToInt(BaseEdge * look.EdgeScale);
        Sink = pressed ? Mathf.RoundToInt(EffectiveEdge * 0.7f) : 0;

        // ---- face colour and body sprite
        Color fill = role;
        Color woodTone = new Color(0.69f, 0.48f, 0.27f);
        switch (look.Face)
        {
            case "dark":
                if (!neutral)
                    fill = Color.Lerp(role, Color.black, Kind == SkinKind.Tile ? look.Darken * 0.5f : look.Darken);
                fill.a = look.FaceAlpha;
                break;
            case "translucent":
                fill = neutral ? new Color(1f, 1f, 1f, 0.1f) : new Color(role.r, role.g, role.b, look.FaceAlpha);
                break;
        }
        if (look.Wood && neutral && Kind != SkinKind.Tile)
            fill = Color.Lerp(role, woodTone, 0.32f);

        if (look.Face == "raised")
        {
            body.sprite = PuffySprites.Raised(radius, EffectiveEdge, pressed);
        }
        else
        {
            float edgeShade = look.Face == "dark" ? 0.35f : look.Face == "flat" ? 0.66f : 0.55f;
            body.sprite = SkinSprites.Body(shape, radius, EffectiveEdge, pressed, look.Face == "gradient", edgeShade);
        }
        body.type = Image.Type.Sliced;
        body.color = fill;

        // ---- face area (above the edge, sunk while pressed)
        EnsureFace();
        Face.offsetMin = new Vector2(Face.offsetMin.x, EffectiveEdge - Sink);
        Face.offsetMax = new Vector2(Face.offsetMax.x, -Sink);
        if (Hero)
            transform.localEulerAngles = new Vector3(0, 0, look.Tilt);

        // ---- rim colour
        Color rimColor = RimColor(look, role, fill, neutral, theme);

        // ---- overlays
        SetOverlays(true);
        bool accentGradient = Kind != SkinKind.Button || role == theme.Color("accent").ToColor();
        Overlay(ref side, "Side", look.GradientTo.HasValue && !neutral && accentGradient, SkinSprites.SideGradient(shape, radius),
            look.GradientTo.HasValue ? look.GradientTo.Value.ToColor() : Color.clear);
        Overlay(ref wood, "Wood", look.Wood && neutral && Kind != SkinKind.Tile, SkinSprites.Wood(shape, radius),
            new Color(0.23f, 0.14f, 0.06f, 0.22f));
        Overlay(ref inner, "InnerGlow", look.InnerGlow > 0 && !neutral, SkinSprites.InnerGlow(shape, radius),
            WithAlpha(rimColor, look.InnerGlow * (Kind == SkinKind.Tile ? 0.5f : 1f)));
        Overlay(ref rim, "Rim", look.RimWidth > 0, SkinSprites.Ring(shape, radius, look.RimWidth), rimColor);
        Overlay(ref rim2, "Rim2", look.InsetRim > 0, SkinSprites.Ring(shape, radius, 1.5f, look.InsetRim), new Color(1, 1, 1, 0.8f));
        GlossOverlay(look, shape, radius);
        orderDirty = true; // re-ordered in LateUpdate (Unity forbids it while a parent is being enabled)
        Ornaments(look, Big && look.Ornaments);

        // ---- behind: coloured halo or sticker / soft shadow
        bool glow = look.Glow > 0 && !neutral && ((Kind == SkinKind.Button && Big) || Kind == SkinKind.Tile);
        haloOn = glow;
        Behind(ref halo, "Halo", glow, PuffySprites.Shadow(0.5f, 40), WithAlpha(rimColor, look.Glow * 0.8f),
            Kind == SkinKind.Tile ? 34 : 70, new Vector2(0, -4));
        bool hard = look.Shadow == "hard";
        shadowOn = hard;
        Behind(ref shadow, "Shadow", hard, SkinSprites.Solid(shape, radius), InkColor(theme), 0, new Vector2(4, -4));

        // ---- label
        StyleLabel(look, role, rimColor, neutral, fill, theme);
    }

    private Color RimColor(ButtonLook look, Color role, Color fill, bool neutral, ThemeDefinition theme)
    {
        if (neutral)
        {
            if (look.NeutralRim.HasValue)
                return look.NeutralRim.Value.ToColor();
            if (look.RimColor == "ink")
                return InkColor(theme);
            if (look.RimColor == "light")
                return new Color(1, 1, 1, 0.3f);
            return Color.Lerp(fill, look.RimColor == "dark" ? Color.black : Color.white, look.RimColor == "dark" ? 0.55f : 0.22f);
        }
        switch (look.RimColor)
        {
            case "light": return new Color(1, 1, 1, 0.45f);
            case "dark": return Color.Lerp(role, Color.black, 0.6f);
            case "ink": return InkColor(theme);
            case "role": return Color.Lerp(role, Color.white, 0.12f);
            default:
                return ColorUtility.TryParseHtmlString(look.RimColor, out var c) ? c : role;
        }
    }

    private static Color InkColor(ThemeDefinition theme) => theme.Color("textPrimary").ToColor();

    private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

    // ---- face rect and overlay plumbing ----------------------------------------------------------

    private void EnsureFace()
    {
        if (Face != null)
            return;
        ownsFace = true;
        Face = UIKit.Rect(transform, "SkinFace");
        Face.SetSiblingIndex(0); // behind the letter
        Face.anchorMin = Vector2.zero;
        Face.anchorMax = Vector2.one;
        Face.offsetMin = Face.offsetMax = Vector2.zero;
        var le = Face.gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
    }

    /// <summary>Overlay inside the face rect, stretched over it, behind the label and icon.</summary>
    private void Overlay(ref Image img, string name, bool on, Sprite sprite, Color color)
    {
        if (!on)
        {
            if (img != null)
                img.gameObject.SetActive(false);
            return;
        }
        if (img == null)
        {
            var rt = UIKit.Rect(Face, name);
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UIKit.Stretch(rt);
            img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.type = Image.Type.Sliced;
        }
        img.gameObject.SetActive(true);
        img.sprite = sprite;
        img.color = color;
    }

    /// <summary>Drawing order inside the face: side, wood, inner glow, rim, inner rim, gloss — then label and icon.</summary>
    private void OrderOverlays()
    {
        foreach (var img in new[] { gloss, rim2, rim, inner, wood, side })
            if (img != null)
                img.transform.SetAsFirstSibling();
    }

    private void GlossOverlay(ButtonLook look, string shape, float radius)
    {
        bool on = look.Gloss > 0;
        if (!on)
        {
            if (gloss != null)
                gloss.gameObject.SetActive(false);
            return;
        }
        if (gloss == null)
        {
            var rt = UIKit.Rect(Face, "Gloss");
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            gloss = rt.gameObject.AddComponent<Image>();
            gloss.raycastTarget = false;
        }
        gloss.gameObject.SetActive(true);
        var g = (RectTransform)gloss.transform;
        float a = look.Gloss * (Hero ? 1.3f : 1f) * (Kind == SkinKind.Button ? 1f : 0.7f);
        if (look.GlossShape == "spot")
        {
            gloss.sprite = SpriteFactory.SoftDot();
            gloss.type = Image.Type.Simple;
            g.anchorMin = new Vector2(0.05f, 0.5f);
            g.anchorMax = new Vector2(Kind == SkinKind.Button ? 0.28f : 0.5f, 0.95f);
            g.offsetMin = g.offsetMax = Vector2.zero;
        }
        else
        {
            gloss.sprite = PuffySprites.Gloss(shape == "pill" ? 0.5f : radius);
            gloss.type = Image.Type.Sliced;
            g.anchorMin = new Vector2(0, 0.48f);
            g.anchorMax = new Vector2(1, 1);
            g.offsetMin = new Vector2(6, 0);
            g.offsetMax = new Vector2(-6, -4);
        }
        gloss.color = new Color(1, 1, 1, a);
    }

    private void Ornaments(ButtonLook look, bool on)
    {
        StarImage(ref starLeft, "StarL", on, new Vector2(0, 0.5f), new Vector2(26, 0));
        StarImage(ref starRight, "StarR", on, new Vector2(1, 0.5f), new Vector2(-26, 0));
    }

    private void StarImage(ref Image img, string name, bool on, Vector2 anchor, Vector2 pos)
    {
        if (!on)
        {
            if (img != null)
                img.gameObject.SetActive(false);
            return;
        }
        if (img == null)
        {
            var rt = UIKit.Rect(Face, name);
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            img = rt.gameObject.AddComponent<Image>();
            img.sprite = SpriteFactory.Sparkle();
            img.raycastTarget = false;
        }
        img.gameObject.SetActive(true);
        var r = (RectTransform)img.transform;
        r.anchorMin = r.anchorMax = anchor;
        r.sizeDelta = new Vector2(26, 26);
        r.anchoredPosition = pos;
        img.color = Label != null ? WithAlpha(Label.color, 0.85f) : new Color(1, 1, 1, 0.85f);
    }

    /// <summary>A sibling drawn just before this element that follows its rect (halo, shadow).</summary>
    private void Behind(ref Image img, string name, bool on, Sprite sprite, Color color, float grow, Vector2 offset)
    {
        if (!on)
        {
            if (img != null)
                img.gameObject.SetActive(false);
            return;
        }
        if (img == null)
        {
            var rt = UIKit.Rect(transform.parent, gameObject.name + name);
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.type = Image.Type.Sliced;
            rt.gameObject.AddComponent<FollowRect>().Target = (RectTransform)transform;
        }
        img.gameObject.SetActive(gameObject.activeInHierarchy);
        orderDirty = true;
        img.sprite = sprite;
        img.color = color;
        var follow = img.GetComponent<FollowRect>();
        follow.Grow = grow;
        follow.Offset = offset;
    }

    public void SetOverlays(bool on)
    {
        if (Face != null && ownsFace)
            Face.gameObject.SetActive(on);
        if (!on)
        {
            foreach (var img in new[] { rim, rim2, inner, gloss, wood, side, starLeft, starRight })
                if (img != null)
                    img.gameObject.SetActive(false);
            if (halo != null) halo.gameObject.SetActive(false);
            if (shadow != null) shadow.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Drawing order fixes, done here and not in Apply: halo and shadow must stay just behind this element
    /// (a repaint must never move them in front), overlays in their layer order.
    /// </summary>
    private void LateUpdate()
    {
        if (!orderDirty)
            return;
        orderDirty = false;
        OrderOverlays();
        foreach (var behind in new[] { shadow, halo })
            if (behind != null && behind.transform.parent == transform.parent &&
                behind.transform.GetSiblingIndex() > transform.GetSiblingIndex())
                behind.transform.SetSiblingIndex(transform.GetSiblingIndex());
    }

    private void OnEnable()
    {
        if (halo != null) halo.gameObject.SetActive(haloOn);
        if (shadow != null) shadow.gameObject.SetActive(shadowOn);
    }

    private void OnDisable()
    {
        if (halo != null) halo.gameObject.SetActive(false);
        if (shadow != null) shadow.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (halo != null) Destroy(halo.gameObject);
        if (shadow != null) Destroy(shadow.gameObject);
    }

    // ---- label ---------------------------------------------------------------------------------------

    private void StyleLabel(ButtonLook look, Color role, Color rimColor, bool neutral, Color fill, ThemeDefinition theme)
    {
        if (Label == null)
            return;

        // Text colour: tinted towards the element colour on dark / neon faces, light on wood.
        Color? tint = null;
        if (look.TintText && !neutral)
            tint = Color.Lerp(role, Color.white, 0.78f);
        else if (look.Face == "translucent")
            tint = Color.white;

        var themed = Label.GetComponent<ThemedGraphic>();
        if (Kind == SkinKind.Button && themed != null)
            tint = ThemeColors.ReadableInk(fill, tint ?? theme.Color(themed.Role).ToColor(), theme);
        if (themed != null)
            themed.FixedColor = tint;
        else if (tint.HasValue)
            Label.color = tint.Value;
        // Only an icon drawn in the label's colour follows it; an icon with its own role (gold coin) keeps it.
        var iconThemed = Icon != null ? Icon.GetComponent<ThemedGraphic>() : null;
        if (iconThemed != null && (themed == null || iconThemed.Role == themed.Role))
            iconThemed.FixedColor = tint;
        else if (iconThemed != null && Kind == SkinKind.Button)
        {
            // Gold coin where it stands out by brightness or by hue (gold on green); on a gold / orange
            // face it takes the label's colour. Never a lone black disc.
            Color own = theme.Color(iconThemed.Role).ToColor();
            Color.RGBToHSV(fill, out float faceHue, out float faceSat, out _);
            Color.RGBToHSV(own, out float ownHue, out _, out _);
            float hueGap = Mathf.Abs(faceHue - ownHue);
            hueGap = Mathf.Min(hueGap, 1f - hueGap) * 360f;
            bool standsOut = ThemeColors.ReadableInk(fill, own, theme) == own || faceSat >= 0.25f && hueGap >= 45f;
            iconThemed.FixedColor = standsOut ? own : tint ?? Label.color;
        }

        var mat = Label.fontMaterial; // per-label material instance
        bool underlay = look.Text != "none";
        if (underlay)
        {
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            if (look.Text == "glow" && !neutral)
            {
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, WithAlpha(rimColor, 0.85f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.25f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.6f);
            }
            else
            {
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, look.Text == "outline" ? 0.55f : 0.4f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
            }
        }
        else
        {
            mat.DisableKeyword(ShaderUtilities.Keyword_Underlay);
        }
        Label.outlineWidth = look.Text == "outline" ? 0.16f : 0f;
        if (look.Text == "outline")
            Label.outlineColor = new Color32(0, 0, 0, 140);
    }
}
