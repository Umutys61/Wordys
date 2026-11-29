using UnityEngine;
using UnityEngine.UI;
using Wordys.Core;

/// <summary>
/// A slow background layer under the decor (theme "backdrop"): sunlight (a warm glow in the corner),
/// neonGrid (a faint grid drifting down over a pink horizon), sunset (a big sun sinking behind drifting
/// clouds), caustics (rippling light under water), rosette (an Iznik rosette turning very slowly) and
/// warp (stars streaming past). Rebuilt when the theme changes; "none" draws nothing.
/// </summary>
public class ThemeBackdrop : MonoBehaviour
{
    private struct Drifter
    {
        public RectTransform Rt;
        public Image Img;
        public Vector2 Pos01;
        public Vector2 Speed01;
        public float Phase;
        public float BaseAlpha;
    }

    private string kind = "none";
    private RectTransform area;
    private Drifter[] drifters = new Drifter[0];
    private RectTransform sun, rosette, grid;
    private Image sunImg;

    public static ThemeBackdrop Create(Transform parent)
    {
        var rt = UIKit.Rect(parent, "Backdrop");
        UIKit.Stretch(rt);
        return rt.gameObject.AddComponent<ThemeBackdrop>();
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
        drifters = new Drifter[0];
        sun = rosette = grid = null;
        sunImg = null;
        kind = theme.Backdrop ?? "none";
        switch (kind)
        {
            case "sunlight": BuildSunlight(); break;
            case "neonGrid": BuildNeonGrid(theme); break;
            case "sunset": BuildSunset(); break;
            case "caustics": BuildCaustics(); break;
            case "rosette": BuildRosette(theme); break;
            case "warp": BuildWarp(); break;
        }
    }

    private Image Add(string name, Sprite sprite, Color color, Vector2 size)
    {
        var rt = UIKit.Rect(transform, name);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.sizeDelta = size;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // ---- builders -------------------------------------------------------------------------------

    private void BuildSunlight()
    {
        sunImg = Add("Sun", SpriteFactory.Glow(), new Color(1f, 0.85f, 0.54f, 0.55f), new Vector2(1100, 1100));
        sun = sunImg.rectTransform;
    }

    private void BuildNeonGrid(ThemeDefinition theme)
    {
        var horizon = Add("Horizon", SpriteFactory.Glow(), WithAlpha(theme.Color("accent").ToColor(), 0.22f), new Vector2(1800, 900));
        horizon.rectTransform.anchorMin = horizon.rectTransform.anchorMax = new Vector2(0.5f, 0f);

        var rt = UIKit.Rect(transform, "Grid");
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(0, -GridCell);
        rt.offsetMax = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = GridSprite();
        img.type = Image.Type.Tiled;
        img.color = new Color(1f, 1f, 1f, 0.035f);
        img.raycastTarget = false;
        grid = rt;
    }

    private void BuildSunset()
    {
        sunImg = Add("Sun", SpriteFactory.Glow(), new Color(1f, 0.72f, 0.38f, 0.75f), new Vector2(900, 900));
        sun = sunImg.rectTransform;
        sun.anchorMin = sun.anchorMax = new Vector2(0.5f, 0f);

        drifters = new Drifter[5];
        for (int i = 0; i < drifters.Length; i++)
        {
            float alpha = Random.Range(0.10f, 0.18f);
            var img = Add("Cloud", SpriteFactory.SoftDot(), new Color(1f, 0.83f, 0.89f, alpha),
                new Vector2(Random.Range(260f, 460f), Random.Range(50f, 80f)));
            drifters[i] = new Drifter
            {
                Rt = img.rectTransform, Img = img,
                Pos01 = new Vector2(Random.value, Random.Range(0.12f, 0.42f)),
                Speed01 = new Vector2(Random.Range(0.006f, 0.012f), 0),
                Phase = Random.value * 6f, BaseAlpha = alpha
            };
        }
    }

    private void BuildCaustics()
    {
        drifters = new Drifter[7];
        for (int i = 0; i < drifters.Length; i++)
        {
            float alpha = Random.Range(0.05f, 0.09f);
            var img = Add("Light", SpriteFactory.SoftDot(), new Color(1f, 1f, 1f, alpha),
                new Vector2(Random.Range(320f, 560f), Random.Range(110f, 180f)));
            drifters[i] = new Drifter
            {
                Rt = img.rectTransform, Img = img,
                Pos01 = new Vector2(Random.value, Random.Range(0.35f, 1f)),
                Speed01 = Vector2.zero,
                Phase = Random.value * 6f, BaseAlpha = alpha
            };
        }
    }

    private void BuildRosette(ThemeDefinition theme)
    {
        var img = Add("Rosette", RosetteSprite(), WithAlpha(theme.Color("accent").ToColor(), 0.13f), new Vector2(1500, 1500));
        rosette = img.rectTransform;
        rosette.anchorMin = rosette.anchorMax = new Vector2(0.5f, 0.55f);
        rosette.anchoredPosition = Vector2.zero;
    }

    private void BuildWarp()
    {
        drifters = new Drifter[30];
        for (int i = 0; i < drifters.Length; i++)
        {
            float alpha = Random.Range(0.25f, 0.75f);
            float size = Random.Range(4f, 9f);
            var img = Add("Star", SpriteFactory.SoftDot(), new Color(0.85f, 0.95f, 1f, alpha), new Vector2(size, size * 3.5f));
            drifters[i] = new Drifter
            {
                Rt = img.rectTransform, Img = img,
                Pos01 = new Vector2(Random.value, Random.value),
                Speed01 = new Vector2(0, -Random.Range(0.03f, 0.09f)),
                Phase = 0, BaseAlpha = alpha
            };
        }
    }

    // ---- sprites --------------------------------------------------------------------------------

    private const int GridCell = 72;
    private static Sprite gridSprite, rosetteSprite;

    /// <summary>One grid cell: a 2 px line along its top and left edge.</summary>
    private static Sprite GridSprite()
    {
        if (gridSprite != null)
            return gridSprite;
        var tex = new Texture2D(GridCell, GridCell, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
        var px = new Color32[GridCell * GridCell];
        for (int y = 0; y < GridCell; y++)
            for (int x = 0; x < GridCell; x++)
                px[y * GridCell + x] = x < 2 || y >= GridCell - 2 ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        tex.SetPixels32(px);
        tex.Apply();
        return gridSprite = Sprite.Create(tex, new Rect(0, 0, GridCell, GridCell), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>A ring of twelve pointed petals with an inner ring, like the middle of an Iznik plate.</summary>
    private static Sprite RosetteSprite()
    {
        if (rosetteSprite != null)
            return rosetteSprite;
        const int size = 512;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[size * size];
        float c = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - c) / c, dy = (y + 0.5f - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                // Petals: radius between 0.42 and an outer edge that swells twelve times round the circle.
                float petalEdge = 0.62f + 0.3f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 6f)), 3f);
                float petal = Mathf.Clamp01((petalEdge - r) * size * 0.5f) * Mathf.Clamp01((r - 0.42f) * size * 0.5f);
                // Thin rings inside and around.
                float ring1 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.34f) * size * 0.25f);
                float ring2 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.97f) * size * 0.25f);
                float alpha = Mathf.Max(petal * 0.8f, Mathf.Max(ring1, ring2));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return rosetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    // ---- motion ---------------------------------------------------------------------------------

    private void Update()
    {
        if (kind == "none")
            return;
        Vector2 size = area.rect.size;
        float time = Time.unscaledTime;
        float dt = Time.unscaledDeltaTime;

        switch (kind)
        {
            case "sunlight":
                sun.anchoredPosition = new Vector2(size.x * 0.95f, size.y * 0.97f);
                sunImg.color = new Color(1f, 0.85f, 0.54f, 0.5f + 0.06f * Mathf.Sin(time * 0.5f));
                break;
            case "neonGrid":
                // Slides down one cell, then jumps back: an endless floor moving towards the player.
                grid.anchoredPosition = new Vector2(0, -(time * 14f % GridCell));
                break;
            case "sunset":
                sun.anchoredPosition = new Vector2(0, size.y * 0.02f - 30f * (0.5f + 0.5f * Mathf.Sin(time * 0.12f)));
                break;
            case "rosette":
                rosette.localEulerAngles = new Vector3(0, 0, -time * 6f % 360f);
                break;
        }

        for (int i = 0; i < drifters.Length; i++)
        {
            ref var d = ref drifters[i];
            if (d.Rt == null)
                continue;
            d.Pos01 += d.Speed01 * dt;
            if (d.Pos01.x > 1.25f) d.Pos01.x = -0.25f;
            if (d.Pos01.y < -0.05f) d.Pos01 = new Vector2(Random.value, 1.05f);
            Vector2 pos = new Vector2(d.Pos01.x * size.x, d.Pos01.y * size.y);
            if (kind == "caustics")
            {
                // Light on the sea floor: each patch sways and breathes on its own rhythm.
                pos += new Vector2(Mathf.Sin(time * 0.35f + d.Phase) * 60f, Mathf.Cos(time * 0.27f + d.Phase) * 24f);
                d.Rt.localEulerAngles = new Vector3(0, 0, Mathf.Sin(time * 0.2f + d.Phase) * 12f);
                d.Img.color = new Color(1f, 1f, 1f, d.BaseAlpha * (0.6f + 0.4f * Mathf.Sin(time * 0.8f + d.Phase)));
            }
            d.Rt.anchoredPosition = pos;
        }
    }
}
