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
    private Image stateMarker;

    private bool locked;
    public bool IsLocked => locked;

    private bool scored;
    private LetterState scoredState;

    /// <summary>Letter size follows the cell size (GridManager).</summary>
    public void SetTextSize(float size)
    {
        if (letterText != null)
            letterText.fontSize = size;
    }

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        outline = GetComponent<Outline>();
        GameFonts.Apply(letterText);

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

    private const int TileEdge = 8;

    /// <summary>
    /// Paints the cell in the Kabarık 3D style: an empty slot is sunk into the board, a typed letter
    /// pops up as a raised tile, a scored tile is raised in its state colour (glowing on neon themes).
    /// </summary>
    private void Repaint()
    {
        if (backgroundImage == null)
            return;

        var theme = ThemeColors.Theme;
        letterText.color = ThemeColors.Get("tileText");

        if (scored)
        {
            // Scored tile in the theme's button style (rim, candy, ceramic...).
            var skin = ButtonSkin.Get(backgroundImage, SkinKind.Tile, theme.Tile.Radius, TileEdge, letterText);
            skin.Apply(ThemeColors.ForState(scoredState, "tileEmpty"), false,
                scoredState == LetterState.None || scoredState == LetterState.NotInWord);
            letterText.color = ThemeColors.ScoredInk(backgroundImage.color);
            SetLetterLift(skin.EffectiveEdge);
            SetOutline(theme.Tile.Glow && theme.Buttons.Style == "raised" && scoredState != LetterState.None,
                backgroundImage.color, new Vector2(3, 3));
        }
        else if (!IsEmpty())
        {
            var skin = ButtonSkin.Get(backgroundImage, SkinKind.Tile, theme.Tile.Radius, TileEdge, letterText);
            skin.Apply(ThemeColors.Get("surfaceAlt"), false, true);
            SetLetterLift(skin.EffectiveEdge);
            SetOutline(theme.Buttons.Style == "raised", ThemeColors.Get("tileFilledBorder"), new Vector2(2, -2));
        }
        else
        {
            ButtonSkin.Hide(backgroundImage);
            ThemeColors.ApplyTileInset(backgroundImage, theme);
            backgroundImage.color = ThemeColors.Get("tileEmpty");
            SetLetterLift(0);
            SetOutline(true, ThemeColors.Get("tileBorder"), new Vector2(2, -2));
        }

        if (scored && scoredState != LetterState.None)
            ShowStateMarker(rectTransform, ref stateMarker, scoredState, letterText.color);
        else if (stateMarker != null)
            stateMarker.enabled = false;
    }

    public static void ShowStateMarker(RectTransform tile, ref Image marker, LetterState state, Color ink)
    {
        if (marker == null)
        {
            var rect = UIKit.Rect(tile, "LetterState");
            rect.anchorMin = new Vector2(0.71f, 0.73f);
            rect.anchorMax = new Vector2(0.88f, 0.90f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            marker = rect.gameObject.AddComponent<Image>();
            marker.raycastTarget = false;
            marker.preserveAspect = true;
        }
        marker.sprite = Icons.Get(state switch
        {
            LetterState.Correct => Icon.Check,
            LetterState.WrongPlace => Icon.Swap,
            _ => Icon.Cross
        });
        marker.color = ink;
        marker.enabled = true;
    }

    /// <summary>Keeps the letter centred on the tile face (above the raised bottom edge).</summary>
    private void SetLetterLift(int edge)
    {
        if (letterText != null)
            letterText.margin = new Vector4(0, 0, 0, edge);
    }

    private void SetOutline(bool on, Color color, Vector2 distance)
    {
        if (outline == null)
            return;
        outline.enabled = on;
        outline.effectColor = color;
        outline.effectDistance = distance;
    }

    public const float FlipDuration = 0.3f;

    /// <summary>Small grow-and-back when a letter is typed.</summary>
    public void Pop() => Tween.Punch(transform, 0.12f, 0.1f);

    /// <summary>
    /// Flips the tile on its horizontal axis and shows the state colour at the halfway point.
    /// Returns the time (from now) when the flip ends.
    /// </summary>
    /// <param name="order">Position in the row being revealed (each tile sounds a step higher).</param>
    public float Flip(LetterState state, float delay, int order = 0)
    {
        StartCoroutine(FlipRoutine(state, delay, order));
        return delay + FlipDuration;
    }

    private IEnumerator FlipRoutine(LetterState state, float delay, int order)
    {
        if (delay > 0)
            yield return new WaitForSeconds(delay);

        float half = FlipDuration / 2f;
        for (float t = 0; t < half; t += Time.deltaTime)
        {
            transform.localScale = new Vector3(1, 1 - t / half, 1);
            yield return null;
        }

        SetState(state);
        SfxPlayer.Instance?.PlayReveal(state, order);
        if (state == LetterState.Correct)
            Haptics.Click();

        for (float t = 0; t < half; t += Time.deltaTime)
        {
            transform.localScale = new Vector3(1, t / half, 1);
            yield return null;
        }
        transform.localScale = Vector3.one;
    }

    /// <summary>Hop up and back (winning row).</summary>
    public void Bounce(float delay) => StartCoroutine(BounceRoutine(delay));

    private IEnumerator BounceRoutine(float delay)
    {
        if (delay > 0)
            yield return new WaitForSeconds(delay);

        Vector2 start = rectTransform.anchoredPosition;
        const float duration = 0.32f;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            rectTransform.anchoredPosition = start + Vector2.up * (Mathf.Sin(t / duration * Mathf.PI) * 40f);
            yield return null;
        }
        rectTransform.anchoredPosition = start;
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
