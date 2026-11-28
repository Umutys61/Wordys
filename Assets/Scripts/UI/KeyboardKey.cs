using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wordys.Core;

public class KeyboardKey : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private KeyboardManager keyboardManager;
    [SerializeField] private Button button;

    private char keyChar;
    private LetterState currentState = LetterState.None;
    private bool disabled;
    private bool pressed;

    public char KeyChar => keyChar;
    public LetterState State => currentState;
    public bool IsDisabled => disabled;

    private void Awake()
    {
        GameFonts.Apply(keyText);
        // Disabled (eliminated) keys are painted in Repaint, so no extra fade from the button.
        ThemeColors.NeutralTint(button, 1f);
        keyChar = keyText.text[0];
        ResetState();
    }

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
        keyboardManager.PressLetter(keyChar);
    }

    public void SetState(LetterState newState)
    {
        if (newState < currentState)
            return;

        currentState = newState;
        Repaint();
    }

    public void ResetState()
    {
        currentState = LetterState.None;
        disabled = false;
        button.interactable = true;
        Repaint();
    }

    public void DisableKey()
    {
        disabled = true;
        button.interactable = false;
        Repaint();
    }

    /// <summary>Paints the key for its current state with the current theme's colours.</summary>
    private const int KeyEdge = 8;

    public void OnPointerDown(PointerEventData e) => SetPressed(!disabled);
    public void OnPointerUp(PointerEventData e) => SetPressed(false);
    public void OnPointerExit(PointerEventData e) => SetPressed(false);

    private void SetPressed(bool value)
    {
        if (pressed == value)
            return;
        pressed = value;
        Repaint();
    }

    private void Repaint()
    {
        if (button == null || button.image == null)
            return;

        // Kabarık 3D key; its label sits on the face, above the bottom edge, and sinks while pressed.
        ThemeColors.ApplyRaised(button.image, 0.24f, KeyEdge, pressed);
        int sink = pressed ? Mathf.RoundToInt(KeyEdge * 0.7f) : 0;
        keyText.margin = new Vector4(0, sink, 0, KeyEdge - sink);

        // Letters known to be absent (guessed or eliminated) sink into the dark key colour, so the
        // keys still in play stand out; eliminated ones are fainter still.
        if (disabled || currentState == LetterState.NotInWord)
        {
            button.image.color = ThemeColors.Get("keyDisabled");
            var text = ThemeColors.Get("keyText");
            text.a *= disabled ? 0.35f : 0.6f;
            keyText.color = text;
            return;
        }

        button.image.color = ThemeColors.ForState(currentState, "keyDefault");
        // Scored keys sit on tile colours, so they use the tile text colour for contrast.
        keyText.color = ThemeColors.Get(currentState == LetterState.None ? "keyText" : "tileText");
    }
}
