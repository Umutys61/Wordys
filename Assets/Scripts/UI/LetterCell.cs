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
        // Round shapes (Orman's circles) must stay round on a cell smaller than the sprite's corners.
        var fit = backgroundImage.GetComponent<RoundFit>() ?? backgroundImage.gameObject.AddComponent<RoundFit>();
        fit.Pill = theme.Tile.Shape == "circle";

        bool outlined = theme.Tile.Empty == "outline";
        if (scored)
        {
            // Scored tile in the theme's tile style (rim, candy, ceramic...).
            var skin = ButtonSkin.Get(backgroundImage, SkinKind.Tile, theme.Tile.Radius, TileEdge, letterText);
            skin.Apply(ThemeColors.ForState(scoredState, "tileEmpty"), false,
                scoredState == LetterState.None || scoredState == LetterState.NotInWord);
            letterText.color = ThemeColors.ScoredInk(backgroundImage.color);
            SetLetterLift(skin.EffectiveEdge);
            SetOutline(theme.Tile.Glow && theme.Tiles.Style == "raised" && scoredState != LetterState.None,
                backgroundImage.color, new Vector2(3, 3));
            SetFrame(false, default);
        }
        else if (outlined)
        {
            // Outline look (notebook, tiles, cockpit, neon): a flat cell with a line round it; the line
            // takes the "filled" colour once a letter is typed.
            ButtonSkin.Hide(backgroundImage);
            ThemeColors.ApplyPanelShape(backgroundImage, CellRadius(theme));
            backgroundImage.color = ThemeColors.Get("tileEmpty");
            letterText.color = IsEmpty() ? ThemeColors.Get("tileText") : ThemeColors.Get("tileFilledBorder");
            SetLetterLift(0);
            SetOutline(false, default, default);
            SetFrame(true, ThemeColors.Get(IsEmpty() ? "tileBorder" : "tileFilledBorder"));
        }
        else if (!IsEmpty())
        {
            var skin = ButtonSkin.Get(backgroundImage, SkinKind.Tile, theme.Tile.Radius, TileEdge, letterText);
            skin.Apply(ThemeColors.Get("surfaceAlt"), false, true);
            SetLetterLift(skin.EffectiveEdge);
            SetOutline(theme.Tiles.Style == "raised", ThemeColors.Get("tileFilledBorder"), new Vector2(2, -2));
            SetFrame(false, default);
        }
        else
        {
            ButtonSkin.Hide(backgroundImage);
            ThemeColors.ApplyTileInset(backgroundImage, theme);
            backgroundImage.color = ThemeColors.Get("tileEmpty");
            SetLetterLift(0);
            SetOutline(true, ThemeColors.Get("tileBorder"), new Vector2(2, -2));
            SetFrame(false, default);
        }

        fit.Fit(); // the sprite may have changed above

        // Hand-drawn look: each cell at its own slight angle (fixed per position, so it never jumps).
        transform.localEulerAngles = new Vector3(0, 0, theme.Tile.Wobble ? WobbleAngle() : 0f);
        SetStrike(scored && scoredState == LetterState.NotInWord && theme.Tile.Strike, letterText.color);

        if (scored && scoredState != LetterState.None)
            ShowStateMarker(rectTransform, ref stateMarker, scoredState, letterText.color);
        else if (stateMarker != null)
            stateMarker.enabled = false;
    }

    private static float CellRadius(ThemeDefinition theme) =>
        theme.Tile.Shape == "circle" ? 0.5f : theme.Tile.Shape == "square" ? 0.06f : Mathf.Max(theme.Tile.Radius, 0.1f);

    private float WobbleAngle()
    {
        int seed = transform.GetSiblingIndex() * 7 + (transform.parent != null ? transform.parent.GetSiblingIndex() * 13 : 0);
        return Mathf.Sin(seed * 12.9898f) * 1.3f;
    }

    private Image frame, strike;

    /// <summary>The line round an outlined cell (drawn above the fill, below the letter).</summary>
    private void SetFrame(bool on, Color color)
    {
        if (!on)
        {
            if (frame != null)
                frame.enabled = false;
            return;
        }
        if (frame == null)
        {
            var rt = UIKit.Rect(transform, "Frame");
            UIKit.Stretch(rt);
            rt.SetSiblingIndex(0);
            frame = rt.gameObject.AddComponent<Image>();
            frame.raycastTarget = false;
            frame.type = Image.Type.Sliced;
            rt.gameObject.AddComponent<RoundFit>();
        }
        var theme = ThemeColors.Theme;
        string shape = theme.Tiles.Shape == "chamfer" ? "chamfer" : "rounded";
        frame.sprite = SkinSprites.Ring(shape, CellRadius(theme), 4f);
        frame.color = color;
        frame.enabled = true;
        var fit = frame.GetComponent<RoundFit>();
        fit.Pill = theme.Tile.Shape == "circle";
        fit.Fit();
    }

    /// <summary>A pen line through a letter that is not in the word.</summary>
    private void SetStrike(bool on, Color ink)
    {
        if (!on)
        {
            if (strike != null)
                strike.enabled = false;
            return;
        }
        if (strike == null)
        {
            var rt = UIKit.Rect(transform, "Strike");
            rt.anchorMin = new Vector2(0.16f, 0.5f);
            rt.anchorMax = new Vector2(0.84f, 0.5f);
            rt.sizeDelta = new Vector2(0, 6);
            rt.localEulerAngles = new Vector3(0, 0, -14f);
            strike = rt.gameObject.AddComponent<Image>();
            strike.sprite = SpriteFactory.RoundedRect(0.5f);
            strike.type = Image.Type.Sliced;
            strike.raycastTarget = false;
        }
        strike.color = new Color(ink.r, ink.g, ink.b, 0.85f);
        strike.enabled = true;
        strike.transform.SetAsLastSibling();
    }

    public static void ShowStateMarker(RectTransform tile, ref Image marker, LetterState state, Color ink)
    {
        if (!GameSettings.ShowTileMarkers || state == LetterState.None)
        {
            if (marker != null)
                marker.enabled = false;
            return;
        }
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
        marker.sprite = state == LetterState.WrongPlace
            ? SpriteFactory.Circle()
            : Icons.Get(state == LetterState.Correct ? Icon.Check : Icon.Cross);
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
        string reveal = ThemeColors.Theme.Tile.Reveal;
        if (state == LetterState.Correct || (state == LetterState.WrongPlace && reveal == "highlighter"))
            StartCoroutine(RevealEffect(reveal));

        for (float t = 0; t < half; t += Time.deltaTime)
        {
            transform.localScale = new Vector3(1, t / half, 1);
            yield return null;
        }
        transform.localScale = Vector3.one;
    }

    /// <summary>
    /// The theme's reveal touch, played once on a freshly scored tile (theme "tile.reveal"):
    /// highlighter — a marker stroke sweeps the colour in from the left; flicker — the tile switches on
    /// like a neon sign; shine — a glint runs over the glaze; scan — a bright line runs down the panel.
    /// </summary>
    private IEnumerator RevealEffect(string kind)
    {
        switch (kind)
        {
            case "highlighter":
            {
                var stroke = EffectImage("Highlighter", SpriteFactory.Square(), backgroundImage.color);
                stroke.type = Image.Type.Filled;
                stroke.fillMethod = Image.FillMethod.Horizontal;
                stroke.fillOrigin = (int)Image.OriginHorizontal.Left;
                stroke.fillAmount = 0;
                Color marker = backgroundImage.color;
                backgroundImage.color = ThemeColors.Get("tileEmpty");
                for (float t = 0; t < 0.32f; t += Time.deltaTime)
                {
                    stroke.fillAmount = Tween.Evaluate(Ease.OutQuad, t / 0.32f);
                    yield return null;
                }
                backgroundImage.color = marker;
                Destroy(stroke.gameObject);
                Repaint();
                break;
            }
            case "flicker":
            {
                var group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
                float[] steps = { 0.25f, 1f, 0.35f, 1f, 0.55f, 1f };
                float[] waits = { 0.05f, 0.07f, 0.05f, 0.12f, 0.04f, 0f };
                for (int i = 0; i < steps.Length; i++)
                {
                    group.alpha = steps[i];
                    yield return new WaitForSeconds(waits[i]);
                }
                group.alpha = 1f;
                break;
            }
            case "shine":
            {
                var mask = gameObject.AddComponent<RectMask2D>();
                var glint = EffectImage("Glint", SpriteFactory.SoftDot(), new Color(1, 1, 1, 0.75f));
                var rt = glint.rectTransform;
                float w = rectTransform.rect.width;
                rt.anchorMin = new Vector2(0.5f, -0.4f);
                rt.anchorMax = new Vector2(0.5f, 1.4f);
                rt.sizeDelta = new Vector2(w * 0.35f, 0);
                rt.localEulerAngles = new Vector3(0, 0, -25f);
                for (float t = 0; t < 0.55f; t += Time.deltaTime)
                {
                    rt.anchoredPosition = new Vector2(Mathf.Lerp(-w, w, t / 0.55f), 0);
                    yield return null;
                }
                Destroy(glint.gameObject);
                Destroy(mask);
                break;
            }
            case "scan":
            {
                var line = EffectImage("Scan", SpriteFactory.Square(), Color.Lerp(backgroundImage.color, Color.white, 0.6f));
                var rt = line.rectTransform;
                rt.anchorMin = new Vector2(0.06f, 1f);
                rt.anchorMax = new Vector2(0.94f, 1f);
                rt.sizeDelta = new Vector2(0, 4);
                float h = rectTransform.rect.height;
                for (float t = 0; t < 0.45f; t += Time.deltaTime)
                {
                    rt.anchoredPosition = new Vector2(0, -h * (t / 0.45f));
                    line.color = new Color(line.color.r, line.color.g, line.color.b, Mathf.Sin(t / 0.45f * Mathf.PI) * 0.9f);
                    yield return null;
                }
                Destroy(line.gameObject);
                break;
            }
        }
    }

    /// <summary>A temporary image over the tile face, just behind the letter.</summary>
    private Image EffectImage(string name, Sprite sprite, Color color)
    {
        var rt = UIKit.Rect(transform, name);
        UIKit.Stretch(rt);
        rt.SetSiblingIndex(letterText.transform.GetSiblingIndex());
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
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
