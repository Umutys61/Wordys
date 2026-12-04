using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>Shortcuts from the current theme to Unity colours and sprites.</summary>
public static class ThemeColors
{
    public static Color ScoredInk(Color face) => ScoredInk(face, Theme);

    public static Color ScoredInk(Color face, ThemeDefinition theme)
        => ReadableInk(face, theme.Color("tileText").ToColor(), theme);

    public static Color ReadableInk(Color face, Color preferred, ThemeDefinition theme)
    {
        Color background = Color.Lerp(theme.Color("background").ToColor(), face, face.a);
        float surface = Luminance(background) + 0.05f;
        float ink = Luminance(preferred) + 0.05f;
        if (Mathf.Max(surface, ink) / Mathf.Min(surface, ink) >= 4.5f)
            return preferred;
        return surface / 0.05f >= 1.05f / surface ? Color.black : Color.white;
    }

    /// <summary>
    /// The preferred colour, darkened (light face) or lightened (dark face) just enough to reach minContrast,
    /// so a highlight keeps its hue instead of turning plain black or white. 3:1 suits large bold text (WCAG).
    /// </summary>
    public static Color TintedInk(Color face, Color preferred, ThemeDefinition theme, float minContrast = 3f)
    {
        Color background = Color.Lerp(theme.Color("background").ToColor(), face, face.a);
        float surface = Luminance(background) + 0.05f;
        Color target = surface / 0.05f >= 1.05f / surface ? Color.black : Color.white;
        for (float t = 0f; t < 1f; t += 0.05f)
        {
            Color ink = Color.Lerp(preferred, target, t);
            float l = Luminance(ink) + 0.05f;
            if (Mathf.Max(surface, l) / Mathf.Min(surface, l) >= minContrast)
                return ink;
        }
        return target;
    }

    private static float Luminance(Color color) =>
        0.2126f * Mathf.GammaToLinearSpace(color.r) +
        0.7152f * Mathf.GammaToLinearSpace(color.g) +
        0.0722f * Mathf.GammaToLinearSpace(color.b);

    public static ThemeDefinition Theme => ThemeManager.Instance.Current;

    public static Color Get(string role) => Theme.Color(role).ToColor();

    public static Color ToColor(this Rgba c) => new Color32(c.R, c.G, c.B, c.A);

    /// <summary>A chapter's own accent colour (the same on every theme).</summary>
    public static Color Chapter(int chapter) =>
        ColorUtility.TryParseHtmlString(Chapters.Get(chapter).Color, out var c) ? c : Get("accent");

    public static Color ForState(LetterState state, string noneRole) => Get(StateRole(state, noneRole));

    public static string StateRole(LetterState state, string noneRole) => state switch
    {
        LetterState.Correct => "tileCorrect",
        LetterState.WrongPlace => "tileWrongPlace",
        LetterState.NotInWord => "tileAbsent",
        _ => noneRole
    };

    /// <summary>
    /// Puts the theme's tile shape on an Image: raised (Kabarık 3D) or flat; circle themes get round tiles.
    /// </summary>
    public static void ApplyTileShape(Image image, ThemeDefinition theme, bool raised = false, int edge = 10, bool pressed = false)
    {
        if (image == null)
            return;

        bool circle = theme.Tile.Shape == "circle";
        float radius = circle ? 0.5f : theme.Tile.Shape == "square" ? 0.06f : Mathf.Max(theme.Tile.Radius, 0.1f);
        if (raised)
            ApplyRaised(image, radius, edge, pressed);
        else
            ApplyPanelShape(image, radius);
        image.preserveAspect = false;
    }

    /// <summary>Sunken slot in the theme's tile shape (empty letter cell).</summary>
    public static void ApplyTileInset(Image image, ThemeDefinition theme)
    {
        if (image == null)
            return;
        float radius = theme.Tile.Shape == "circle" ? 0.5f : theme.Tile.Shape == "square" ? 0.06f : Mathf.Max(theme.Tile.Radius, 0.1f);
        image.sprite = PuffySprites.Inset(radius);
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
    }

    /// <summary>Raised "Kabarık 3D" sprite (sliced) with the given bottom edge thickness.</summary>
    public static void ApplyRaised(Image image, float radius01, int edge, bool pressed = false)
    {
        if (image == null)
            return;
        image.sprite = PuffySprites.Raised(radius01, edge, pressed);
        image.type = Image.Type.Sliced;
    }

    /// <summary>
    /// Stops a Button from tinting its image (the old key prefab darkened keys to about half),
    /// so the theme colour is what the player sees. Disabled keeps a little fade.
    /// </summary>
    public static void NeutralTint(Button button, float disabledAlpha = 0.5f)
    {
        if (button == null)
            return;
        var c = button.colors;
        c.normalColor = c.highlightedColor = c.pressedColor = c.selectedColor = Color.white;
        c.disabledColor = new Color(1f, 1f, 1f, disabledAlpha);
        button.colors = c;
    }

    /// <summary>Flat rounded rectangle.</summary>
    public static void ApplyPanelShape(Image image, float radius01 = 0.25f)
    {
        if (image == null)
            return;
        image.sprite = SpriteFactory.RoundedRect(radius01);
        image.type = Image.Type.Sliced;
    }
}
