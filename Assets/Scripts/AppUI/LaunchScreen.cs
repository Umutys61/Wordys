using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// The opening: the W mark, then WORDYS flipping in tile by tile like a solved guess, then a fade into
/// the home screen built underneath. Brand colours on the app icon's ground, whatever the theme.
/// Shown once per start; a tap skips it.
/// </summary>
public class LaunchScreen : MonoBehaviour, IPointerClickHandler
{
    private const float Hold = 1.7f;
    private const float FadeOut = 0.35f;

    private static readonly Color Ground = new Color32(0x0C, 0x1E, 0x1A, 255); // AppIcon.png background
    private static readonly Color Green = new Color32(0x19, 0xB3, 0x7A, 255);
    private static readonly Color Orange = new Color32(0xF0, 0x9A, 0x11, 255);
    private static readonly Color Slate = new Color32(0x34, 0x4A, 0x44, 255);
    private static readonly Color Mint = new Color32(0x7A, 0xCE, 0xAA, 255);

    private static LaunchScreen instance;
    private static Action gone;

    public static bool IsShowing => instance != null;

    /// <summary>Runs now, or once the opening has left the screen (messages it would cover).</summary>
    public static void WhenGone(Action action)
    {
        if (instance == null)
            action();
        else
            gone += action;
    }

    private CanvasGroup group;
    private CanvasGroup tagline;
    private RectTransform mark;
    private CanvasGroup markGroup;
    private readonly RectTransform[] tiles = new RectTransform[6];
    private float time;
    private float leaveAt = Hold;

    public static void Show(Transform parent)
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        // The automated tours press buttons from the first second.
        foreach (var arg in Environment.GetCommandLineArgs())
            if (arg.StartsWith("-wordys", StringComparison.Ordinal) && arg != "-wordysLaunch")
                return;
#endif
        var go = new GameObject("LaunchScreen", typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        instance = go.AddComponent<LaunchScreen>();
        instance.Build((RectTransform)go.transform);
    }

    private void Build(RectTransform root)
    {
        group = gameObject.AddComponent<CanvasGroup>();

        var ground = UIKit.Rect(root, "Ground");
        UIKit.Stretch(ground);
        ground.gameObject.AddComponent<Image>().color = Ground; // takes the skip tap

        mark = Centered(root, "Mark", new Vector2(620, 620), 190);
        var image = mark.gameObject.AddComponent<RawImage>();
        image.texture = Resources.Load<Texture2D>("Brand/logo_w");
        image.raycastTarget = false;
        image.enabled = image.texture != null;
        markGroup = mark.gameObject.AddComponent<CanvasGroup>();
        markGroup.alpha = 0;

        const string word = "WORDYS";
        const float size = 126, space = 14;
        Color[] colors = { Green, Orange, Green, Slate, Green, Orange };
        for (int i = 0; i < word.Length; i++)
        {
            var tile = Centered(root, word[i].ToString(), new Vector2(size, size), -200);
            tile.anchoredPosition += new Vector2((i - (word.Length - 1) / 2f) * (size + space), 0);
            var face = tile.gameObject.AddComponent<Image>();
            face.sprite = SpriteFactory.RoundedRect(0.22f);
            face.type = Image.Type.Sliced;
            face.color = colors[i];
            face.raycastTarget = false;
            tile.gameObject.AddComponent<RoundFit>();
            var letter = UIKit.Label(tile, word[i].ToString(), 78, "tileText", style: FontStyles.Bold);
            UIKit.Fixed(letter, Color.white);
            UIKit.Stretch(letter.rectTransform);
            tile.localScale = new Vector3(1, 0, 1);
            tiles[i] = tile;
        }

        var line = Centered(root, "Tagline", new Vector2(900, 70), -330);
        var text = UIKit.Label(line, GameSettings.Language == GameLanguage.Turkish ? "KELİME BULMACA" : "WORD PUZZLE",
            38, "textSecondary", style: FontStyles.Bold);
        UIKit.Fixed(text, Mint);
        text.characterSpacing = 14;
        UIKit.Stretch(text.rectTransform);
        tagline = line.gameObject.AddComponent<CanvasGroup>();
        tagline.alpha = 0;
    }

    private static RectTransform Centered(Transform parent, string name, Vector2 size, float y)
    {
        var rt = UIKit.Rect(parent, name);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = new Vector2(0, y);
        return rt;
    }

    private IEnumerator Start()
    {
        yield return null; // the first frame carries the whole start-up; do not animate through it
        while (time < leaveAt + FadeOut)
        {
            // Capped, so a slow frame while the game loads does not skip the animation.
            time += Mathf.Min(Time.unscaledDeltaTime, 1f / 30);
            Pose();
            yield return null;
        }
        Destroy(gameObject);
    }

    private void Pose()
    {
        float k = Part(0, 0.45f);
        markGroup.alpha = k;
        mark.localScale = Vector3.one * Mathf.LerpUnclamped(0.82f, 1f, Tween.Evaluate(Ease.OutBack, k));
        for (int i = 0; i < tiles.Length; i++)
            tiles[i].localScale = new Vector3(1, Tween.Evaluate(Ease.OutBack, Part(0.3f + i * 0.09f, 0.28f)), 1);
        tagline.alpha = Part(0.95f, 0.35f);
        group.alpha = 1 - Mathf.Clamp01((time - leaveAt) / FadeOut);
    }

    private float Part(float from, float length) => Mathf.Clamp01((time - from) / length);

    public void OnPointerClick(PointerEventData eventData) => leaveAt = Mathf.Min(leaveAt, time);

    private void OnDestroy()
    {
        instance = null;
        var run = gone;
        gone = null;
        if (AppUI.Instance != null)
            run?.Invoke();
    }
}
