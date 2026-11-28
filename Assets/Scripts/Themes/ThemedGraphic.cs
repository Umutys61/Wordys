using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>How a themed Image is drawn.</summary>
public enum Look
{
    /// <summary>Keep the sprite (or none): colour only.</summary>
    Plain,
    /// <summary>Flat rounded rectangle.</summary>
    Flat,
    /// <summary>"Kabarık 3D": glossy face over a darker bottom edge.</summary>
    Raised,
    /// <summary>Sunken slot (progress bar tracks, empty fields).</summary>
    Inset,
    /// <summary>The theme's letter-tile shape (rounded / circle / square), raised.</summary>
    Tile
}

/// <summary>
/// Colours an Image or text from a theme role (e.g. "surface", "accent") and gives Images the
/// chosen Look; refreshes when the theme changes. Add from code with ThemedGraphic.Attach.
/// </summary>
[RequireComponent(typeof(Graphic))]
public class ThemedGraphic : MonoBehaviour
{
    [SerializeField] private string role = "surface";
    [SerializeField] private Look look = Look.Plain;
    [SerializeField, Range(0f, 0.5f)] private float radius = 0.25f;
    [SerializeField] private int edge = 12;
    [SerializeField, Range(0f, 1f)] private float alpha = 1f;

    private Graphic graphic;
    private ButtonSkin skin;
    private bool pressed;
    private Color? fixedColor;

    /// <summary>
    /// A colour that wins over the theme role (chapter colours). The look (raised, pressed) still applies.
    /// Set null to follow the role again.
    /// </summary>
    public Color? FixedColor
    {
        get => fixedColor;
        set
        {
            fixedColor = value;
            Refresh();
        }
    }

    public string Role
    {
        get => role;
        set
        {
            role = value;
            Refresh();
        }
    }

    public int Edge => look == Look.Raised || look == Look.Tile ? edge : 0;

    /// <summary>Raised looks swap to their sunk sprite while pressed (see PressSink).</summary>
    public bool Pressed
    {
        get => pressed;
        set
        {
            if (pressed == value)
                return;
            pressed = value;
            Refresh();
        }
    }

    public static ThemedGraphic Attach(GameObject go, string role, Look look = Look.Plain, float radius = 0.25f,
        int edge = 12, float alpha = 1f)
    {
        var themed = go.GetComponent<ThemedGraphic>() ?? go.AddComponent<ThemedGraphic>();
        themed.role = role;
        themed.look = look;
        themed.radius = radius;
        themed.edge = edge;
        themed.alpha = alpha;
        themed.Refresh();
        return themed;
    }

    private void OnEnable()
    {
        ThemeManager.Instance.OnThemeChanged += HandleThemeChanged;
        Refresh();
    }

    private void OnDisable()
    {
        if (ThemeManager.Exists)
            ThemeManager.Instance.OnThemeChanged -= HandleThemeChanged;
    }

    private void HandleThemeChanged(ThemeDefinition _) => Refresh();

    public void Refresh()
    {
        if (graphic == null)
            graphic = GetComponent<Graphic>();
        if (graphic == null || (string.IsNullOrEmpty(role) && !fixedColor.HasValue))
            return;

        var c = fixedColor ?? ThemeColors.Get(role);
        c.a *= alpha;
        graphic.color = c;

        if (!(graphic is Image image))
            return;

        // Buttons and letter tiles are drawn in the theme's own button style.
        if (skin == null && look == Look.Tile)
            skin = ButtonSkin.Get(image, SkinKind.Tile, 0.2f, edge);
        if (skin == null)
            skin = GetComponent<ButtonSkin>();
        if (skin != null && (look == Look.Raised || look == Look.Tile))
        {
            skin.Apply(c, pressed, ButtonSkin.IsNeutralRole(role));
            return;
        }

        switch (look)
        {
            case Look.Flat:
                ThemeColors.ApplyPanelShape(image, radius);
                break;
            case Look.Raised:
                ThemeColors.ApplyRaised(image, radius, edge, pressed);
                break;
            case Look.Inset:
                image.sprite = PuffySprites.Inset(radius);
                image.type = Image.Type.Sliced;
                break;
            case Look.Tile:
                ThemeColors.ApplyTileShape(image, ThemeColors.Theme, raised: true, edge: edge, pressed: pressed);
                break;
        }
    }
}
