using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

public class LetterCell : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text letterText;
    [SerializeField] private Image backgroundImage;

    public char Letter { get; private set; }

    private RectTransform rectTransform;
    private Outline outline;
    private Coroutine shakeRoutine;

    private bool locked;
    public bool IsLocked => locked;

    private bool scored;
    private LetterState scoredState;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        outline = GetComponent<Outline>();

        if (outline == null)
        {
            outline = gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(2, -2);
        }

        Clear();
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

    public void SetLetter(char letter)
    {
        if (locked) return;

        Letter = LanguageInfo.ToUpper(letter, GameSettings.Language);

        letterText.text = Letter.ToString();

        scored = false;
        Repaint();
    }

    public void SetLetterForced(char letter)
    {
        Letter = LanguageInfo.ToUpper(letter, GameSettings.Language);

        letterText.text = Letter.ToString();
    }

    public void LockCell()
    {
        locked = true;
    }

    public bool IsEmpty()
    {
        return Letter == '\0';
    }

    public void Clear()
    {
        Letter = '\0';
        letterText.text = string.Empty;

        locked = false;
        scored = false;
        Repaint();
    }

    public void SetState(LetterState state)
    {
        scored = true;
        scoredState = state;
        Repaint();
    }

    /// <summary>Paints the cell for its current state with the colours and tile shape of the current theme.</summary>
    private void Repaint()
    {
        if (backgroundImage == null)
            return;

        var theme = ThemeColors.Theme;
        ThemeColors.ApplyTileShape(backgroundImage, theme);
        letterText.color = ThemeColors.Get("tileText");

        if (scored)
        {
            backgroundImage.color = ThemeColors.ForState(scoredState, "tileEmpty");
            SetOutline(theme.Tile.Glow && scoredState != LetterState.None, backgroundImage.color, new Vector2(3, 3));
        }
        else
        {
            backgroundImage.color = ThemeColors.Get("tileEmpty");
            SetOutline(true, ThemeColors.Get(IsEmpty() ? "tileBorder" : "tileFilledBorder"), new Vector2(2, -2));
        }
    }

    private void SetOutline(bool on, Color color, Vector2 distance)
    {
        if (outline == null)
            return;
        outline.enabled = on;
        outline.effectColor = color;
        outline.effectDistance = distance;
    }

    public void Shake(float strength = 10f, float duration = 0.15f)
    {
        if (shakeRoutine != null)
            StopCoroutine(shakeRoutine);

        shakeRoutine = StartCoroutine(ShakeRoutine(strength, duration));
    }

    private IEnumerator ShakeRoutine(float strength, float duration)
    {
        Vector2 startPos = rectTransform.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float offset = Random.Range(-1f, 1f) * strength;
            rectTransform.anchoredPosition = startPos + Vector2.right * offset;

            elapsed += Time.deltaTime;
            yield return null;
        }

        rectTransform.anchoredPosition = startPos;
    }
}
