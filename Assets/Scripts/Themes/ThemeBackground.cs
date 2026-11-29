using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Full-screen background in the theme's style: solid colour or vertical gradient, plus background
/// "B · Hafif ışıma": the accent glows softly from the top-left corner and the theme's glow colour
/// from the bottom-right one (strength per theme, light themes use less).
/// </summary>
[RequireComponent(typeof(Image))]
public class ThemeBackground : MonoBehaviour
{
    // Peak strength of each light at full glowStrength (the reference draft used about 20% and 13%).
    private const float TopGlowAlpha = 0.24f, BottomGlowAlpha = 0.16f;

    private Image image;
    private Image topGlow, bottomGlow;

    private void OnEnable()
    {
        image = GetComponent<Image>();
        if (topGlow == null)
        {
            // Soft discs centred near the corners, much larger than the screen so only their faint
            // falloff shows: a wash of light rather than a visible spot.
            topGlow = Glow("TopGlow", new Vector2(-0.6f, 0.3f), new Vector2(1.0f, 1.7f));
            bottomGlow = Glow("BottomGlow", new Vector2(0.4f, -0.6f), new Vector2(1.6f, 0.6f));
        }
        ThemeManager.Instance.OnThemeChanged += Apply;
        Apply(ThemeManager.Instance.Current);
    }

    private void OnDisable()
    {
        if (ThemeManager.Exists)
            ThemeManager.Instance.OnThemeChanged -= Apply;
    }

    private Image Glow(string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        var rt = UIKit.Rect(transform, name);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpriteFactory.Glow();
        img.raycastTarget = false;
        return img;
    }

    private void Apply(ThemeDefinition theme)
    {
        if (theme.Background.Type == "gradient")
        {
            image.sprite = SpriteFactory.VerticalGradient(theme.Background.Top.ToColor(), theme.Background.Bottom.ToColor());
            image.type = Image.Type.Simple;
            image.color = Color.white;
        }
        else
        {
            image.sprite = null;
            image.color = theme.Color("background").ToColor();
        }

        float strength = theme.Background.GlowStrength;
        Tint(topGlow, theme.Color("accent").ToColor(), TopGlowAlpha * strength);
        Tint(bottomGlow, theme.Background.Glow.ToColor(), BottomGlowAlpha * strength);
    }

    private static void Tint(Image glow, Color color, float alpha)
    {
        glow.color = new Color(color.r, color.g, color.b, alpha);
        glow.enabled = alpha > 0.001f;
    }
}
