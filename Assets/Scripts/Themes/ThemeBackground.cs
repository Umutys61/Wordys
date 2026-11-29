using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>Full-screen background in the theme's style: solid colour or vertical gradient.</summary>
[RequireComponent(typeof(Image))]
public class ThemeBackground : MonoBehaviour
{
    private Image image;

    private void OnEnable()
    {
        image = GetComponent<Image>();
        ThemeManager.Instance.OnThemeChanged += Apply;
        Apply(ThemeManager.Instance.Current);
    }

    private void OnDisable()
    {
        if (ThemeManager.Exists)
            ThemeManager.Instance.OnThemeChanged -= Apply;
    }

    private void Apply(ThemeDefinition theme)
    {
        if (theme.Background.Type == "gradient")
        {
            var bg = theme.Background;
            image.sprite = bg.Middle.HasValue
                ? SpriteFactory.VerticalGradient(bg.Top.ToColor(), bg.Middle.Value.ToColor(), bg.Bottom.ToColor())
                : SpriteFactory.VerticalGradient(bg.Top.ToColor(), bg.Bottom.ToColor());
            image.type = Image.Type.Simple;
            image.color = Color.white;
        }
        else
        {
            image.sprite = null;
            image.color = theme.Color("background").ToColor();
        }
    }
}
