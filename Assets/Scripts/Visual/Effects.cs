using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>One-shot visual effects drawn on AppUI's effects layer (above popups).</summary>
public static class Effects
{
    private static RectTransform Layer => AppUI.Instance != null ? AppUI.Instance.EffectsLayer : null;

    public static void Toast(string text) => AppUI.Instance?.Toast(text);

    /// <summary>Centre of a RectTransform (any overlay canvas) in effects-layer coordinates.</summary>
    private static Vector2 ToLayer(RectTransform rt)
    {
        Vector3 world = rt.TransformPoint(rt.rect.center);
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Layer, screen, null, out var local);
        return local;
    }

    private static Image Piece(Transform parent, Sprite sprite, Color color, float size)
    {
        var rt = UIKit.Rect(parent, "Piece");
        rt.sizeDelta = new Vector2(size, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Sprite Motif(string effect) => effect switch
    {
        "hearts" => Icons.Get(Icon.Heart),
        "ciniStars" => SpriteFactory.CiniStar(),
        "neonStreaks" => SpriteFactory.Streak(),
        "leaves" or "petals" => SpriteFactory.Leaf(),
        "sparks" => SpriteFactory.Star(),
        "bubbles" => SpriteFactory.Bubble(),
        "moonlight" => SpriteFactory.Crescent(),
        "pages" => Icons.Get(Icon.Document),
        "letters" => SpriteFactory.LetterA(),
        "embers" => Icons.Get(Icon.Flame),
        "daylight" => SpriteFactory.Sparkle(),
        _ => SpriteFactory.Confetti()
    };

    public static void LetterTrail(RectTransform source, ThemeDefinition theme)
    {
        if (source == null || theme == null || Layer == null) return;
        string effect = theme.WinEffect;
        var tint = theme.Color(effect == "pages" ? "tileFilledBorder" : "accent").ToColor();
        var image = Piece(Layer, Motif(effect), tint, effect == "hearts" ? 54 : 44);
        var rt = image.rectTransform;
        Vector2 start = ToLayer(source) + new Vector2(22, 20);
        bool streak = effect == "neonStreaks";
        // The streak texture already contains a narrow luminous core.
        if (streak) rt.sizeDelta = new Vector2(90, 68);
        Tween.Run(0.48f, Ease.Linear, () => k =>
        {
            float wave = Mathf.Sin(Mathf.PI * k);
            rt.anchoredPosition = start + new Vector2(streak ? 100 * k : 20 * wave, (streak ? 32 : 98) * k);
            rt.localRotation = Quaternion.Euler(0, 0, streak ? 18 : 14 * wave);
            rt.localScale = Vector3.one * (0.78f + (effect == "hearts" ? 0.65f : 0.3f) * wave);
            image.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01((1 - k) * 2));
        }, () => rt != null, () => Object.Destroy(image.gameObject));
    }

    /// <summary>Plays the current theme's celebration on the overlay canvas.</summary>
    public static RectTransform WinBurst(RectTransform area, ThemeDefinition theme)
    {
        var layer = Layer;
        if (layer == null || area == null || theme == null)
            return null;

        const int count = 40;
        const float life = 1.2f;
        const float gravity = -2200f;

        Sprite sprite = Motif(theme.WinEffect);
        string[] roles;
        switch (theme.WinEffect)
        {
            case "ciniStars":
                roles = new[] { "accent", "tileCorrect", "coin" };
                break;
            case "neonStreaks":
                roles = new[] { "accent", "tileFilledBorder" };
                break;
            case "leaves":
                roles = new[] { "tileCorrect", "accent", "tileWrongPlace" };
                break;
            case "sparks":
                roles = new[] { "accent", "coin", "tileCorrect" };
                break;
            case "bubbles":
                roles = new[] { "accent", "textPrimary", "tileCorrect" };
                break;
            case "hearts":
                roles = new[] { "accent", "tileCorrect", "danger" };
                break;
            case "petals":
                roles = new[] { "accent", "danger", "tileCorrect", "coin" };
                break;
            default:
                roles = new[] { "accent", "coin", "tileCorrect", "tileWrongPlace", "danger" };
                break;
        }

        var group = UIKit.Rect(layer, "WinBurst");
        UIKit.Stretch(group);
        Vector2 origin = ToLayer(area);

        var pieces = new RectTransform[count];
        var start = new Vector2[count];
        var velocity = new Vector2[count];
        var spin = new float[count];
        for (int i = 0; i < count; i++)
        {
            var color = theme.Color(roles[i % roles.Length]).ToColor();
            var img = Piece(group, sprite, color, Random.Range(34f, 58f));
            pieces[i] = img.rectTransform;
            start[i] = origin + new Vector2(Random.Range(-260f, 260f), Random.Range(-80f, 80f));
            velocity[i] = new Vector2(Random.Range(-700f, 700f), Random.Range(700f, 1500f));
            spin[i] = Random.Range(-540f, 540f);
            pieces[i].localEulerAngles = new Vector3(0, 0, Random.Range(0f, 360f));
            if (theme.WinEffect == "ciniStars")
            {
                start[i] = origin + new Vector2(Random.Range(-360f, 360f), Random.Range(210f, 530f));
                velocity[i] = new Vector2(Random.Range(-80f, 80f), Random.Range(-140f, -40f));
                spin[i] = Random.Range(-70f, 70f);
                pieces[i].localRotation = Quaternion.Euler(0, 0, Random.Range(-25f, 25f));
            }
            if (theme.WinEffect == "neonStreaks")
            {
                pieces[i].sizeDelta = new Vector2(Random.Range(80f, 120f), 78f);
                spin[i] = 0;
            }
            pieces[i].anchoredPosition = start[i];
        }

        var canvasGroup = group.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;

        float lastT = 0;
        Tween.Run(life, Ease.Linear, () => k =>
        {
            float t = k * life;
            float dt = t - lastT;
            lastT = t;
            for (int i = 0; i < count; i++)
            {
                pieces[i].anchoredPosition = start[i] + velocity[i] * t + 0.5f * gravity * t * t * Vector2.up;
                float phase = i * 2.39996f;
                if (theme.WinEffect == "hearts")
                {
                    // Trace a heart around the winning word, hold the outline, then fade.
                    float s = Mathf.Sin(phase);
                    Vector2 outline = new Vector2(16 * s * s * s, 13 * Mathf.Cos(phase)
                        - 5 * Mathf.Cos(2 * phase) - 2 * Mathf.Cos(3 * phase) - Mathf.Cos(4 * phase));
                    float spread = Tween.Evaluate(Ease.OutBack, Mathf.Clamp01(k * 2.5f));
                    float beat = 1 + 0.07f * Mathf.Sin(k * Mathf.PI * 4);
                    pieces[i].anchoredPosition = origin + outline * (18 * spread * beat);
                    pieces[i].localScale = Vector3.one * beat;
                    pieces[i].localRotation = Quaternion.identity;
                }
                else if (theme.WinEffect == "bubbles" || theme.WinEffect == "embers")
                {
                    float drift = Mathf.Sin(phase + k * 5) * 46;
                    pieces[i].anchoredPosition = start[i] + new Vector2(drift, k * (340 + i * 8));
                }
                else if (theme.WinEffect == "leaves" || theme.WinEffect == "pages")
                {
                    pieces[i].anchoredPosition = start[i] + new Vector2(Mathf.Sin(phase + k * 6) * 85, 240 - k * 510);
                    pieces[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase + k * 7) * 44);
                }
                else if (theme.WinEffect == "neonStreaks")
                {
                    Vector2 direction = velocity[i] + Vector2.up * (gravity * t);
                    pieces[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                }
                else
                    pieces[i].localEulerAngles += new Vector3(0, 0, spin[i] * dt);
            }
            canvasGroup.alpha = k < 0.65f ? 1f : 1f - (k - 0.65f) / 0.35f;
        }, () => group != null, () => Object.Destroy(group.gameObject));
        return group;
    }

    /// <summary>Coin icons fly from one place to another (the coin counter); each landing clinks.</summary>
    public static void CoinFly(RectTransform from, RectTransform to, int count)
    {
        var layer = Layer;
        if (layer == null || from == null || to == null || count <= 0)
            return;

        Vector2 a = ToLayer(from);
        Vector2 b = ToLayer(to);
        var color = ThemeColors.Get("coin");
        int n = Mathf.Clamp(count, 1, 10);

        for (int i = 0; i < n; i++)
        {
            var img = Piece(layer, Icons.Get(Icon.Coin), color, 60);
            var rt = img.rectTransform;
            rt.anchoredPosition = a + Random.insideUnitCircle * 90f;
            rt.localScale = Vector3.zero;
            float delay = i * 0.07f;
            Tween.Scale(rt, Vector3.one, 0.15f, Ease.OutBack, delay);
            // Spins like a tossed coin (squashes sideways) while it flies.
            float flips = Random.Range(2f, 3.5f);
            Tween.Run(0.7f, Ease.Linear, () => k =>
            {
                float sx = Mathf.Abs(Mathf.Cos(k * Mathf.PI * flips));
                rt.localScale = new Vector3(Mathf.Max(0.25f, sx) * rt.localScale.y, rt.localScale.y, 1);
            }, () => rt != null, null, delay + 0.15f);
            Tween.Move(rt, b, 0.55f, Ease.InOutSine, delay + 0.15f, () =>
            {
                SfxPlayer.Instance?.Play(Sfx.Coin);
                Tween.Punch(to, 0.18f, 0.12f);
                Object.Destroy(rt.gameObject);
            });
        }
    }
}
