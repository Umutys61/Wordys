using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>Shortcuts from the current theme to Unity colours and sprites.</summary>
public static class ThemeColors
{
    public static ThemeDefinition Theme => ThemeManager.Instance.Current;

    public static Color Get(string role) => Theme.Color(role).ToColor();

    public static Color ToColor(this Rgba c) => new Color32(c.R, c.G, c.B, c.A);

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

    /// <summary>Puts the theme's tile shape on an Image (circle, rounded or square).</summary>
    public static void ApplyTileShape(Image image, ThemeDefinition theme)
    {
        if (image == null)
            return;

        if (theme.Tile.Shape == "circle")
        {
            image.sprite = SpriteFactory.Circle();
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
        }
        else
        {
            image.sprite = SpriteFactory.RoundedRect(theme.Tile.Shape == "square" ? 0f : theme.Tile.Radius);
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
        }
    }

    /// <summary>Rounded rectangle used by buttons, cards and keys.</summary>
    public static void ApplyPanelShape(Image image, float radius01 = 0.25f)
    {
        if (image == null)
            return;
        image.sprite = SpriteFactory.RoundedRect(radius01);
        image.type = Image.Type.Sliced;
    }
}
