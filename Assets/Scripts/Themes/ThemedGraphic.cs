using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Colours an Image or text from a theme role (e.g. "surface", "accent") and keeps it
/// in sync when the theme changes. Add from code with ThemedGraphic.Attach.
/// </summary>
[RequireComponent(typeof(Graphic))]
public class ThemedGraphic : MonoBehaviour
{
    [SerializeField] private string role = "surface";
    [SerializeField] private bool tileSprite;
    [SerializeField] private bool panelSprite;
    [SerializeField, Range(0f, 1f)] private float alpha = 1f;

    private Graphic graphic;

    public string Role
    {
        get => role;
        set
        {
            role = value;
            Refresh();
        }
    }

    public static ThemedGraphic Attach(GameObject go, string role, bool tileSprite = false, bool panelSprite = false, float alpha = 1f)
    {
        var themed = go.GetComponent<ThemedGraphic>() ?? go.AddComponent<ThemedGraphic>();
        themed.role = role;
        themed.tileSprite = tileSprite;
        themed.panelSprite = panelSprite;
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
        if (graphic == null || string.IsNullOrEmpty(role))
            return;

        var c = ThemeColors.Get(role);
        c.a *= alpha;
        graphic.color = c;

        if (graphic is Image image)
        {
            if (tileSprite)
                ThemeColors.ApplyTileShape(image, ThemeColors.Theme);
            else if (panelSprite)
                ThemeColors.ApplyPanelShape(image);
        }
    }
}
