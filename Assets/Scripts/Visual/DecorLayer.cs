using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Slow floating shapes behind everything (theme "decor"): falling leaves, twinkling stars,
/// rising bubbles, a night sky (moon, twinkling stars, shooting stars); "none" shows nothing.
/// Rebuilt when the theme changes.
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

    // Night sky extras.
    private RectTransform moon;
    private RectTransform shooter;
    private Image shooterImg;
    private float nextShot, shotStart = -10f;
    private Vector2 shotFrom, shotDir;
    private const float ShotDuration = 0.9f;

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
        moon = shooter = null;
        if (decor == "night")
        {
            BuildNight();
            return;
        }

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

    private Image AddImage(Transform parent, string name, Sprite sprite, Vector2 size, Color color)
    {
        var rt = UIKit.Rect(parent, name);
        rt.sizeDelta = size;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private void BuildNight()
    {
        var starColor = new Color(0.86f, 0.9f, 1f);

        // Many tiny stars, denser towards the top of the sky, plus a few bright sparkles.
        const int dots = 46, sparkles = 6;
        particles = new Particle[dots + sparkles];
        for (int i = 0; i < particles.Length; i++)
        {
            bool sparkle = i >= dots;
            float size = sparkle ? Random.Range(22f, 34f) : Random.Range(5f, 13f);
            float alpha = sparkle ? Random.Range(0.55f, 0.85f) : Random.Range(0.25f, 0.8f);
            var img = AddImage(transform, sparkle ? "Sparkle" : "Star", sparkle ? SpriteFactory.Sparkle() : SpriteFactory.SoftDot(),
                new Vector2(size, size), new Color(starColor.r, starColor.g, starColor.b, alpha));
            particles[i] = new Particle
            {
                Rt = img.rectTransform,
                Img = img,
                Pos01 = new Vector2(Random.value, 1f - Random.value * Random.value),
                Speed01 = Vector2.zero,
                Phase = Random.Range(0f, Mathf.PI * 2f),
                Spin = sparkle ? 1f : 0f, // marks sparkles: they also pulse in size
                BaseAlpha = alpha
            };
        }

        // Crescent moon with a warm halo, upper right.
        var moonColor = new Color(1f, 0.94f, 0.78f);
        var halo = AddImage(transform, "MoonGlow", SpriteFactory.Glow(), new Vector2(520, 520), new Color(moonColor.r, moonColor.g, moonColor.b, 0.16f));
        moon = halo.rectTransform;
        var body = AddImage(moon, "Moon", SpriteFactory.Crescent(), new Vector2(170, 170), new Color(moonColor.r, moonColor.g, moonColor.b, 0.92f));
        body.rectTransform.anchorMin = body.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        body.rectTransform.anchoredPosition = Vector2.zero;
        body.rectTransform.localEulerAngles = new Vector3(0, 0, -20f);

        shooterImg = AddImage(transform, "ShootingStar", SpriteFactory.Streak(), new Vector2(260, 18), new Color(1, 1, 1, 0));
        shooter = shooterImg.rectTransform;
        shooter.pivot = new Vector2(1f, 0.5f);
        nextShot = Time.unscaledTime + Random.Range(2f, 5f);
    }

    private void UpdateNight(Vector2 size, float time)
    {
        moon.anchoredPosition = new Vector2(size.x * 0.82f, size.y * 0.86f + Mathf.Sin(time * 0.4f) * 6f);

        if (time >= nextShot)
        {
            shotStart = time;
            nextShot = time + Random.Range(7f, 13f);
            shotFrom = new Vector2(Random.Range(0.35f, 0.95f) * size.x, Random.Range(0.6f, 0.95f) * size.y);
            shotDir = new Vector2(-Random.Range(0.75f, 1f), -Random.Range(0.35f, 0.55f)).normalized;
            // The streak's bright head is on its right, so point +x along the travel direction.
            shooter.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(shotDir.y, shotDir.x) * Mathf.Rad2Deg);
        }
        float t = (time - shotStart) / ShotDuration;
        if (t >= 0f && t <= 1f)
        {
            shooter.anchoredPosition = shotFrom + shotDir * (t * size.x * 0.55f);
            shooterImg.color = new Color(1, 1, 1, Mathf.Sin(t * Mathf.PI) * 0.9f);
        }
        else if (shooterImg.color.a != 0f)
            shooterImg.color = new Color(1, 1, 1, 0);
    }

    private void Update()
    {
        if (particles.Length == 0)
            return;

        Vector2 size = area.rect.size;
        float dt = Time.unscaledDeltaTime;
        float time = Time.unscaledTime;

        if (decor == "night" && moon != null)
        {
            UpdateNight(size, time);
            for (int i = 0; i < particles.Length; i++)
            {
                ref var s = ref particles[i];
                if (s.Rt == null)
                    continue;
                s.Rt.anchoredPosition = new Vector2(s.Pos01.x * size.x, s.Pos01.y * size.y);
                float tw = 0.5f + 0.5f * Mathf.Sin(time * (s.Spin > 0 ? 1.1f : 1.8f) + s.Phase);
                var c = s.Img.color;
                c.a = s.BaseAlpha * (0.35f + 0.65f * tw);
                s.Img.color = c;
                if (s.Spin > 0)
                    s.Rt.localScale = Vector3.one * (0.75f + 0.35f * tw);
            }
            return;
        }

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
