using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

public class KeyboardSpecialKey : MonoBehaviour
{
    public enum KeyType { Enter, Backspace }

    [SerializeField] private KeyType keyType;
    [SerializeField] private KeyboardManager keyboardManager;
    [SerializeField] private Button button;

    private void Awake() => ThemeColors.NeutralTint(button);

    private void OnEnable()
    {
        ThemeManager.Instance.OnThemeChanged += HandleThemeChanged;
        Repaint();
    }

    private void OnDisable()
    {
        if (ThemeManager.Exists)
            ThemeManager.Instance.OnThemeChanged -= HandleThemeChanged;
    }

    private void HandleThemeChanged(ThemeDefinition _) => Repaint();

    public void OnClick()
    {
        if (keyType == KeyType.Enter)
            keyboardManager.PressEnter();
        else
            keyboardManager.PressBackspace();
    }

    public void SetInteractable(bool value)
    {
        button.interactable = value;
    }

    /// <summary>Key background in the theme's key colour; its label or icon in the key text colour.</summary>
    private const int KeyEdge = 8;

    private void Repaint()
    {
        if (button == null || button.image == null)
            return;

        // Kabarık 3D key; its label sits on the face, above the bottom edge.
        ThemeColors.ApplyRaised(button.image, 0.24f, KeyEdge);
        button.image.color = ThemeColors.Get("keyDefault");

        var textColor = ThemeColors.Get("keyText");
        foreach (var graphic in GetComponentsInChildren<Graphic>(true))
        {
            if (graphic == button.image)
                continue;
            graphic.color = textColor;
            if (keyType == KeyType.Backspace && graphic is Image icon)
            {
                icon.sprite = Icons.Get(Icon.Backspace);
                icon.preserveAspect = true;
            }
        }
    }
}
