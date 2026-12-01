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

    /// <summary>Theme win effect over an area: confetti, leaves or sparks; 40 pieces for 1.2 s.</summary>
    public static void WinBurst(RectTransform area, ThemeDefinition theme)
    {
        var layer = Layer;
        if (layer == null || area == null || theme == null)
            return;

        const int count = 40;
        const float life = 1.2f;
        const float gravity = -2200f;

        Sprite sprite;
        string[] roles;
        switch (theme.WinEffect)
        {
            case "ciniStars":
                sprite = SpriteFactory.CiniStar();
                roles = new[] { "accent", "tileCorrect", "coin" };
                break;
            case "neonStreaks":
                sprite = SpriteFactory.Streak();
                roles = new[] { "accent", "tileFilledBorder" };
                break;
            case "leaves":
                sprite = SpriteFactory.Leaf();
                roles = new[] { "tileCorrect", "accent", "tileWrongPlace" };
                break;
            case "sparks":
                sprite = SpriteFactory.Star();
                roles = new[] { "accent", "coin", "tileCorrect" };
                break;
            case "bubbles":
                sprite = SpriteFactory.Bubble();
                roles = new[] { "accent", "textPrimary", "tileCorrect" };
                break;
            case "hearts":
                sprite = Icons.Get(Icon.Heart);
                roles = new[] { "accent", "tileCorrect", "danger" };
                break;
            case "petals":
                sprite = SpriteFactory.Leaf();
                roles = new[] { "accent", "danger", "tileCorrect", "coin" };
                break;
            default:
                sprite = SpriteFactory.Confetti();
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
            if (theme.WinEffect == "hearts" || theme.WinEffect == "ciniStars")
            {
                start[i] = origin + new Vector2(Random.Range(-360f, 360f), Random.Range(210f, 530f));
                velocity[i] = new Vector2(Random.Range(-80f, 80f), Random.Range(-140f, -40f));
                spin[i] = Random.Range(-70f, 70f);
                pieces[i].localRotation = Quaternion.Euler(0, 0, Random.Range(-25f, 25f));
            }
            if (theme.WinEffect == "neonStreaks")
            {
                pieces[i].sizeDelta = new Vector2(Random.Range(65f, 100f), 12f);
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
                if (theme.WinEffect == "neonStreaks")
                {
                    Vector2 direction = velocity[i] + Vector2.up * (gravity * t);
                    pieces[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                }
                else
                    pieces[i].localEulerAngles += new Vector3(0, 0, spin[i] * dt);
            }
            canvasGroup.alpha = k < 0.65f ? 1f : 1f - (k - 0.65f) / 0.35f;
        }, () => group != null, () => Object.Destroy(group.gameObject));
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
