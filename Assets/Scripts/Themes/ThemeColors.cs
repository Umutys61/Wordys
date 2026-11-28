using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>Shortcuts from the current theme to Unity colours and sprites.</summary>
public static class ThemeColors
{
    public static ThemeDefinition Theme => ThemeManager.Instance.Current;

    public static Color Get(string role) => Theme.Color(role).ToColor();

    public static Color ToColor(this Rgba c) => new Color32(c.R, c.G, c.B, c.A);

    /// <summary>A chapter's own accent colour (the same on every theme).</summary>
    public static Color Chapter(int chapter) =>
        ColorUtility.TryParseHtmlString(Chapters.Get(chapter).Color, out var c) ? c : Get("accent");

    public static Color ForState(LetterState state, string noneRole)
    {
        switch (state)
        {
            case LetterState.Correct: return Get("tileCorrect");
            case LetterState.WrongPlace: return Get("tileWrongPlace");
            case LetterState.NotInWord: return Get("tileAbsent");
            default: return Get(noneRole);
        }
    }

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
