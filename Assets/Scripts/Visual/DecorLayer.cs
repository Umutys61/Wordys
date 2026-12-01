using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// Slow floating shapes behind everything (theme "decor"): falling leaves, twinkling stars,
/// rising bubbles, a night sky (moon, twinkling stars, shooting stars), outer space (planets, stars, comets),
/// lined notebook paper, an Iznik tile pattern, drifting letter tiles, soft bokeh lights; "none" shows nothing.
/// Rebuilt when the theme changes.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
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
    private RectTransform nearHorizon;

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
        fade = GetComponent<CanvasGroup>();
        fade.blocksRaycasts = false;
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
        moon = shooter = smallPlanet = null;
        nearHorizon = null;
        if (decor == "leaves" || decor == "bubbles" || decor == "morning" || decor == "sunset")
            BuildHorizon(theme);
        if (decor == "night" || decor == "space")
        {
            BuildNight(decor == "space");
            return;
        }
        if (decor == "hearts")
        {
            var tint = theme.Color("accent").ToColor();
            var heart = Icons.Get(Icon.Heart);
            particles = new Particle[14];
            for (int i = 0; i < particles.Length; i++)
            {
                float size = i % 3 == 0 ? 94 : Random.Range(34f, 62f);
                tint.a = i % 3 == 0 ? 0.19f : 0.31f;
                var img = AddImage(transform, "Heart", heart, Vector2.one * size, tint);
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(-18f, 18f));
                particles[i] = new Particle
                {
                    Rt = img.rectTransform, Img = img,
                    Pos01 = new Vector2(i % 2 == 0 ? Random.Range(0.02f, 0.19f) : Random.Range(0.81f, 0.98f),
                        (i + 0.5f) / particles.Length),
                    Phase = i * 2.4f, Speed01 = new Vector2(0, Random.Range(0.012f, 0.027f))
                };
            }
            return;
        }
        if (decor == "paper")
        {
            BuildPaper(theme);
            return;
        }
        if (decor == "cini")
        {
            BuildCini(theme);
        }
        if (decor == "letters")
        {
            BuildLetters(theme);
            return;
        }
        if (decor == "bokeh" || decor == "glow")
        {
            BuildBokeh(theme, subtle: decor == "glow");
            return;
        }

        Sprite sprite;
        Color color;
        switch (decor)
        {
            case "cini":
            case "morning":
                sprite = SpriteFactory.Sparkle();
                color = theme.Color(decor == "cini" ? "tileCorrect" : "coin").ToColor();
                break;
            case "sunset":
                sprite = SpriteFactory.SoftDot();
                color = theme.Color("coin").ToColor();
                break;
            case "neon":
                sprite = SpriteFactory.Streak();
                color = theme.Color("accent").ToColor();
                break;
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
                // Light bubbles (the text colour): the accent can be a warm gold that looks muddy on blue.
                color = theme.Color("textPrimary").ToColor();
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
            if (decor == "neon")
                rt.sizeDelta = new Vector2(size * 3, size);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;

            float alpha = decor == "stars" ? Random.Range(0.25f, 0.6f) : Random.Range(0.12f, 0.25f);
            if (decor == "neon")
            {
                color = theme.Color(i % 2 == 0 ? "accent" : "tileFilledBorder").ToColor();
                alpha = 0.62f;
            }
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
            if (decor == "neon")
                particles[i].Speed01 = new Vector2(0.055f, 0.018f);
            rt.localEulerAngles = new Vector3(0, 0, decor == "neon" ? 28 : Random.Range(0f, 360f));
        }
    }

    private void BuildHorizon(ThemeDefinition theme)
    {
        bool sunny = decor == "morning" || decor == "sunset";
        if (decor == "morning")
        {
            var sun = theme.Color("coin").ToColor();
            sun.a = 0.22f;
            var halo = AddImage(transform, "SunGlow", SpriteFactory.Glow(), new Vector2(480, 480), sun);
            halo.rectTransform.anchorMin = halo.rectTransform.anchorMax = new Vector2(0.85f, 0.82f);
            sun.a = 0.55f;
            var disc = AddImage(halo.transform, "Sun", SpriteFactory.Circle(), new Vector2(108, 108), sun);
            Center(disc.rectTransform);
        }
        for (int i = 0; i < 2; i++)
        {
            bool near = i == 1;
            var tint = theme.Color(sunny ? "accent" : "tileCorrect").ToColor();
            tint.a = near ? 0.24f : 0.13f;
            var ridge = AddImage(transform, "Horizon", SpriteFactory.Horizon(decor, near), Vector2.zero, tint).rectTransform;
            ridge.anchorMin = Vector2.zero;
            ridge.anchorMax = new Vector2(1, near ? 0.22f : 0.32f);
            ridge.offsetMin = new Vector2(-50, -4);
            ridge.offsetMax = new Vector2(50, 0);
            if (near) nearHorizon = ridge;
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

    /// <summary>
    /// Wordys' own decor: translucent letter tiles in the theme's tile colours drift slowly upwards,
    /// turning a little, like letters floating out of the game.
    /// </summary>
    private void BuildLetters(ThemeDefinition theme)
    {
        string[] roles = { "tileCorrect", "tileWrongPlace", "tileAbsent", "tileCorrect", "tileWrongPlace" };
        const string letters = "WORDYSAKLEMTİŞĞ";
        int count = 14;
        particles = new Particle[count];
        for (int i = 0; i < count; i++)
        {
            float size = Random.Range(70f, 135f);
            var c = theme.Color(roles[i % roles.Length]).ToColor();
            float alpha = Random.Range(0.10f, 0.2f);
            var img = AddImage(transform, "Tile", PuffySprites.Raised(0.22f, 8), new Vector2(size, size), new Color(c.r, c.g, c.b, alpha));
            img.type = Image.Type.Sliced;
            var label = UIKit.Label(img.rectTransform, letters[i % letters.Length].ToString(), size * 0.55f, "tileText", style: TMPro.FontStyles.Bold);
            UIKit.Stretch((RectTransform)label.transform, 0, 0, 0, 8);
            var themed = label.GetComponent<ThemedGraphic>();
            if (themed != null)
                Destroy(themed);
            var tc = theme.Color("tileText").ToColor();
            label.color = new Color(tc.r, tc.g, tc.b, alpha * 2.2f);

            particles[i] = new Particle
            {
                Rt = img.rectTransform,
                Img = img,
                Pos01 = new Vector2(Random.value, Random.value),
                Speed01 = new Vector2(Random.Range(-0.004f, 0.004f), Random.Range(0.008f, 0.018f)),
                Phase = Random.Range(0f, Mathf.PI * 2f),
                Spin = Random.Range(-8f, 8f),
                BaseAlpha = alpha
            };
            img.rectTransform.localEulerAngles = new Vector3(0, 0, Random.Range(-25f, 25f));
        }
    }

    /// <summary>Big soft lights in the theme's accent colours, drifting and breathing slowly.</summary>
    private void BuildBokeh(ThemeDefinition theme, bool subtle = false)
    {
        // subtle ("glow", Klasik): a few very faint, very large lights on the dark background.
        string[] roles = subtle ? new[] { "accent", "coin", "accent", "tileWrongPlace" }
            : new[] { "accent", "coin", "tileWrongPlace", "tileCorrect", "danger" };
        int count = subtle ? 4 : 11;
        particles = new Particle[count];
        for (int i = 0; i < count; i++)
        {
            float size = subtle ? Random.Range(520f, 820f) : Random.Range(160f, 420f);
            var c = theme.Color(roles[i % roles.Length]).ToColor();
            float alpha = subtle ? Random.Range(0.07f, 0.11f) : Random.Range(0.10f, 0.2f);
            var img = AddImage(transform, "Light", SpriteFactory.SoftDot(), new Vector2(size, size), new Color(c.r, c.g, c.b, alpha));
            particles[i] = new Particle
            {
                Rt = img.rectTransform,
                Img = img,
                Pos01 = new Vector2(Random.value, Random.value),
                Speed01 = new Vector2(Random.Range(-0.006f, 0.006f), Random.Range(-0.006f, 0.006f)),
                Phase = Random.Range(0f, Mathf.PI * 2f),
                Spin = 0f,
                BaseAlpha = alpha
            };
        }
    }

    /// <summary>Notebook page: faint blue ruled lines and a red margin line (static).</summary>
    private void BuildPaper(ThemeDefinition theme)
    {
        particles = new Particle[0];
        // Binder holes along the outer margin, clear of text and keys.
        var ink = theme.Color("textPrimary").ToColor();
        ink.a = 0.19f;
        for (int i = 0; i < 5; i++)
        {
            var hole = AddImage(transform, "Binding", SpriteFactory.Bubble(), Vector2.one * 25, ink);
            hole.rectTransform.anchorMin = hole.rectTransform.anchorMax = new Vector2(0.032f, 0.12f + i * 0.19f);
        }
        // Ruled lines in the ink colour (the cells' line), not the accent (a highlighter yellow).
        var line = theme.Color("tileBorder").ToColor();
        line.a = 0.14f;
        const int lines = 40;
        for (int i = 1; i <= lines; i++)
        {
            var rt = UIKit.Rect(transform, "Line");
            float y = i / (float)(lines + 1);
            rt.anchorMin = new Vector2(0, y);
            rt.anchorMax = new Vector2(1, y);
            rt.sizeDelta = new Vector2(0, 3);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = line;
            img.raycastTarget = false;
        }
        var margin = UIKit.Rect(transform, "Margin");
        margin.anchorMin = new Vector2(0, 0);
        margin.anchorMax = new Vector2(0, 1);
        margin.pivot = new Vector2(0, 0.5f);
        margin.sizeDelta = new Vector2(4, 0);
        margin.anchoredPosition = new Vector2(70, 0);
        var m = margin.gameObject.AddComponent<Image>();
        var red = theme.Color("danger").ToColor();
        m.color = new Color(red.r, red.g, red.b, 0.3f);
        m.raycastTarget = false;
    }

    /// <summary>Iznik tiles: a faint grid of cobalt eight-point stars, alternate rows turquoise (static).</summary>
    private void BuildCini(ThemeDefinition theme)
    {
        particles = new Particle[0];
        var cobalt = theme.Color("accent").ToColor();
        var turquoise = theme.Color("tileCorrect").ToColor();
        const int cols = 5, rows = 10;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                bool offset = r % 2 == 1;
                float x = (c + (offset ? 1f : 0.5f)) / cols;
                if (x > 1.05f)
                    continue;
                var rt = UIKit.Rect(transform, "Star");
                rt.anchorMin = rt.anchorMax = new Vector2(x, (r + 0.5f) / rows);
                rt.sizeDelta = new Vector2(150, 150);
                rt.localEulerAngles = new Vector3(0, 0, offset ? 22.5f : 0f);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = SpriteFactory.CiniStar();
                var col = offset ? turquoise : cobalt;
                img.color = new Color(col.r, col.g, col.b, 0.14f);
                img.raycastTarget = false;
            }
    }

    private void BuildNight(bool space = false)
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

        if (space)
        {
            BuildPlanets();
            return;
        }

        // Crescent moon with a warm halo, upper right.
        var moonColor = new Color(1f, 0.94f, 0.78f);
        var halo = AddImage(transform, "MoonGlow", SpriteFactory.Glow(), new Vector2(520, 520), new Color(moonColor.r, moonColor.g, moonColor.b, 0.16f));
        moon = halo.rectTransform;
        var body = AddImage(moon, "Moon", SpriteFactory.Crescent(), new Vector2(170, 170), new Color(moonColor.r, moonColor.g, moonColor.b, 0.92f));
        body.rectTransform.anchorMin = body.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        body.rectTransform.anchoredPosition = Vector2.zero;
        body.rectTransform.localEulerAngles = new Vector3(0, 0, -20f);

        shooterImg = AddImage(transform, "ShootingStar", SpriteFactory.Streak(), new Vector2(260, 68), new Color(1, 1, 1, 0));
        shooter = shooterImg.rectTransform;
        shooter.pivot = new Vector2(1f, 0.5f);
        nextShot = Time.unscaledTime + Random.Range(2f, 5f);
    }

    private RectTransform smallPlanet;

    /// <summary>Space: a ringed planet upper right (in the moon's slot), a small blue planet lower left, comets.</summary>
    private void BuildPlanets()
    {
        var glowColor = new Color(0.62f, 0.45f, 1f);
        var halo = AddImage(transform, "PlanetGlow", SpriteFactory.Glow(), new Vector2(560, 560), new Color(glowColor.r, glowColor.g, glowColor.b, 0.14f));
        moon = halo.rectTransform;
        var body = AddImage(moon, "Planet", SpriteFactory.Planet(), new Vector2(160, 160), new Color(1f, 0.62f, 0.42f, 0.95f));
        Center(body.rectTransform);
        var shade = AddImage(body.rectTransform, "Shade", SpriteFactory.Planet(), new Vector2(160, 160), new Color(0.15f, 0.05f, 0.25f, 0.35f));
        Center(shade.rectTransform);
        shade.rectTransform.anchoredPosition = new Vector2(22, -18);
        var ring = AddImage(moon, "Ring", SpriteFactory.PlanetRing(), new Vector2(280, 100), new Color(1f, 0.86f, 0.62f, 0.85f));
        Center(ring.rectTransform);
        ring.rectTransform.localEulerAngles = new Vector3(0, 0, -18f);

        var small = AddImage(transform, "SmallPlanet", SpriteFactory.Planet(), new Vector2(84, 84), new Color(0.42f, 0.77f, 1f, 0.85f));
        smallPlanet = small.rectTransform;
        var smallShade = AddImage(smallPlanet, "Shade", SpriteFactory.Planet(), new Vector2(84, 84), new Color(0.1f, 0.05f, 0.25f, 0.35f));
        Center(smallShade.rectTransform);
        smallShade.rectTransform.anchoredPosition = new Vector2(12, -10);

        shooterImg = AddImage(transform, "Comet", SpriteFactory.Streak(), new Vector2(300, 84), new Color(1, 1, 1, 0));
        shooter = shooterImg.rectTransform;
        shooter.pivot = new Vector2(1f, 0.5f);
        nextShot = Time.unscaledTime + Random.Range(2f, 5f);
    }

    private static void Center(RectTransform rt)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
    }

    private void UpdateNight(Vector2 size, float time)
    {
        // The ringed planet sits higher and further right than the moon, clear of the logo.
        moon.anchoredPosition = smallPlanet != null
            ? new Vector2(size.x * 0.88f, size.y * 0.93f + Mathf.Sin(time * 0.4f) * 6f)
            : new Vector2(size.x * 0.82f, size.y * 0.86f + Mathf.Sin(time * 0.4f) * 6f);
        if (smallPlanet != null)
            smallPlanet.anchoredPosition = new Vector2(size.x * 0.14f + Mathf.Sin(time * 0.25f) * 10f, size.y * 0.2f + Mathf.Cos(time * 0.3f) * 8f);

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

    private CanvasGroup fade;

    /// <summary>Busy decors (floating letters, lights) step back during a round so the grid stays easy to read.</summary>
    private void UpdateFade()
    {
        bool inGame = AppUI.Instance != null && (AppUI.Instance.Current == AppScreen.Game || AppUI.Instance.Current == AppScreen.WordChain);
        bool busy = decor == "letters" || decor == "bokeh";
        float target = inGame && busy ? 0.35f : 1f;
        fade.alpha = Mathf.MoveTowards(fade.alpha, target, Time.unscaledDeltaTime * 2f);
    }

    private void Update()
    {
        UpdateFade();
        if (particles.Length == 0)
            return;

        Vector2 size = area.rect.size;
        float dt = Time.unscaledDeltaTime;
        float time = Time.unscaledTime;
        if (nearHorizon != null)
            nearHorizon.anchoredPosition = new Vector2(Mathf.Sin(time * 0.24f) * 24, nearHorizon.anchoredPosition.y);

        if ((decor == "night" || decor == "space") && moon != null)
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
                : decor == "hearts" ? Mathf.Sin(time * 0.7f + p.Phase) * 22f
                : 0f;
            if (decor == "hearts")
                p.Rt.localScale = Vector3.one * (1 + 0.11f * Mathf.Sin(time * 2 + p.Phase));
            p.Rt.anchoredPosition = new Vector2(p.Pos01.x * size.x + sway, p.Pos01.y * size.y);

            if (p.Spin != 0)
                p.Rt.localEulerAngles += new Vector3(0, 0, p.Spin * dt);

            if (decor == "stars" || decor == "bokeh" || decor == "glow" || decor == "cini" || decor == "morning")
            {
                var c = p.Img.color;
                c.a = p.BaseAlpha * (0.55f + 0.45f * Mathf.Sin(time * 1.5f + p.Phase));
                p.Img.color = c;
            }
        }
    }
}
