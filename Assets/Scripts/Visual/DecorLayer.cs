using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Slow floating shapes behind everything (theme "decor"): falling leaves, twinkling stars,
/// rising bubbles; "none" shows nothing. Rebuilt when the theme changes.
/// </summary>
public class DecorLayer : MonoBehaviour
{
    private struct Particle
    {
        public RectTransform Rt;
        public Image Img;
        public Vector2 Pos01;
        public Vector2 Speed01;
        public float Phase;
        public float Spin;
        public float BaseAlpha;
    }

    private Particle[] particles = new Particle[0];
    private string decor = "none";
    private RectTransform area;

    public static DecorLayer Create(Transform parent)
    {
        var rt = UIKit.Rect(parent, "Decor");
        UIKit.Stretch(rt);
        return rt.gameObject.AddComponent<DecorLayer>();
    }

    private void OnEnable()
    {
        area = (RectTransform)transform;
        ThemeManager.Instance.OnThemeChanged += Rebuild;
        Rebuild(ThemeManager.Instance.Current);
    }

    private void OnDisable()
    {
        if (ThemeManager.Exists)
            ThemeManager.Instance.OnThemeChanged -= Rebuild;
    }

    private void Rebuild(ThemeDefinition theme)
    {
        UIKit.Clear(transform);
        decor = theme.Decor ?? "none";

        Sprite sprite;
        Color color;
        switch (decor)
        {
            case "leaves":
                sprite = SpriteFactory.Leaf();
                color = theme.Color("tileCorrect").ToColor();
                break;
            case "stars":
                sprite = SpriteFactory.Star();
                color = theme.Color("textPrimary").ToColor();
                break;
            case "bubbles":
                sprite = SpriteFactory.Bubble();
                color = theme.Color("accent").ToColor();
                break;
            default:
                particles = new Particle[0];
                return;
        }

        int count = Random.Range(8, 13);
        particles = new Particle[count];
        for (int i = 0; i < count; i++)
        {
            var rt = UIKit.Rect(transform, "P");
            float size = Random.Range(40f, decor == "stars" ? 70f : 110f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;

            float alpha = decor == "stars" ? Random.Range(0.25f, 0.6f) : Random.Range(0.12f, 0.25f);
            img.color = new Color(color.r, color.g, color.b, alpha);

            Vector2 speed = decor == "leaves" ? new Vector2(Random.Range(-0.01f, 0.01f), -Random.Range(0.02f, 0.04f))
                : decor == "bubbles" ? new Vector2(0, Random.Range(0.015f, 0.035f))
                : new Vector2(Random.Range(-0.004f, 0.004f), Random.Range(-0.004f, 0.004f));

            particles[i] = new Particle
            {
                Rt = rt,
                Img = img,
                Pos01 = new Vector2(Random.value, Random.value),
                Speed01 = speed,
                Phase = Random.Range(0f, Mathf.PI * 2f),
                Spin = decor == "leaves" ? Random.Range(-40f, 40f) : 0f,
                BaseAlpha = alpha
            };
            rt.localEulerAngles = new Vector3(0, 0, Random.Range(0f, 360f));
        }
    }

    private void Update()
    {
        if (particles.Length == 0)
            return;

        Vector2 size = area.rect.size;
        float dt = Time.unscaledDeltaTime;
        float time = Time.unscaledTime;

        for (int i = 0; i < particles.Length; i++)
        {
            ref var p = ref particles[i];
            if (p.Rt == null)
                continue;

            p.Pos01 += p.Speed01 * dt;
            // Wrap around with a margin so shapes re-enter from off screen.
            if (p.Pos01.y < -0.1f) p.Pos01.y = 1.1f;
            if (p.Pos01.y > 1.1f) p.Pos01.y = -0.1f;
            if (p.Pos01.x < -0.1f) p.Pos01.x = 1.1f;
            if (p.Pos01.x > 1.1f) p.Pos01.x = -0.1f;

            float sway = decor == "leaves" ? Mathf.Sin(time * 0.8f + p.Phase) * 30f
                : decor == "bubbles" ? Mathf.Sin(time * 1.2f + p.Phase) * 15f
                : 0f;
            p.Rt.anchoredPosition = new Vector2(p.Pos01.x * size.x + sway, p.Pos01.y * size.y);

            if (p.Spin != 0)
                p.Rt.localEulerAngles += new Vector3(0, 0, p.Spin * dt);

            if (decor == "stars")
            {
                var c = p.Img.color;
                c.a = p.BaseAlpha * (0.55f + 0.45f * Mathf.Sin(time * 1.5f + p.Phase));
                p.Img.color = c;
            }
        }
    }
}
