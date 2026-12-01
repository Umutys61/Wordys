using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sprites drawn in code (no image files): tile shapes, gradients and small decor/particle shapes.
/// Everything is cached, so asking twice returns the same sprite.
/// </summary>
public static class SpriteFactory
{
    private const int Size = 128;
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    /// <summary>White rounded rectangle, 9-sliced so it stretches without blurring the corners.</summary>
    public static Sprite RoundedRect(float radius01)
    {
        float r = Mathf.Clamp(radius01, 0f, 0.5f) * Size;
        return Cached($"rr{Mathf.RoundToInt(r)}", () =>
        {
            var tex = Draw((x, y) => RoundedRectAlpha(x, y, Size, Size, r));
            float border = Mathf.Max(1f, Mathf.Ceil(r));
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        });
    }

    /// <summary>White square (sharp corners).</summary>
    public static Sprite Square() => RoundedRect(0f);

    public static Sprite Circle() =>
        Cached("circle", () => Make(Draw((x, y) => Disc(x, y, Size / 2f - 1f))));

    /// <summary>Two-colour vertical gradient for screen backgrounds.</summary>
    /// <summary>Three-stop vertical gradient (sunset sky): top → middle at half height → bottom.</summary>
    public static Sprite VerticalGradient(Color top, Color middle, Color bottom)
    {
        string key = $"grad3{ColorUtility.ToHtmlStringRGBA(top)}{ColorUtility.ToHtmlStringRGBA(middle)}{ColorUtility.ToHtmlStringRGBA(bottom)}";
        return Cached(key, () =>
        {
            const int h = 128;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                float t = y / (h - 1f); // 0 bottom, 1 top
                var c = t < 0.5f ? Color.Lerp(bottom, middle, t * 2f) : Color.Lerp(middle, top, (t - 0.5f) * 2f);
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
        });
    }

    public static Sprite VerticalGradient(Color top, Color bottom)
    {
        string key = $"grad{ColorUtility.ToHtmlStringRGBA(top)}{ColorUtility.ToHtmlStringRGBA(bottom)}";
        return Cached(key, () =>
        {
            const int h = 64;
            var tex = new Texture2D(4, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < h; y++)
            {
                var c = Color.Lerp(bottom, top, y / (h - 1f));
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
        });
    }

    /// <summary>Leaf: the lens where two circles overlap.</summary>
    public static Sprite Leaf() => Cached("leaf", () => Make(Draw((x, y) =>
    {
        float c = Size / 2f, off = Size * 0.28f, rad = Size * 0.46f;
        return Mathf.Min(Disc(x - off, y, rad, c), Disc(x + off, y, rad, c));
    })));

    public static Sprite Star() => Cached("star", () => Make(Draw((x, y) => StarAlpha(x, y))));

    // A transparent silhouette for the bottom of the canvas. Sample the contour once per
    // column so the large landscape can scroll as a single UI image.
    public static Sprite Horizon(string decor, bool near) => Cached("horizon-" + decor + near, () =>
    {
        const int width = 512, height = 128;
        var pixels = new Color32[width * height];
        for (int x = 0; x < width; x++)
        {
            float t = x / (float)width;
            float phase = near ? 1.7f : 0;
            float ridge = 0.46f + 0.15f * Mathf.Sin(t * 7 + phase) + 0.08f * Mathf.Cos(t * 13 - phase);
            if (decor == "leaves")
            {
                float pine = 1 - Mathf.Abs(Mathf.Repeat(t * (near ? 23 : 31) + phase, 1) * 2 - 1);
                ridge += pine * (0.13f + 0.08f * Mathf.Cos(t * 19));
            }
            else if (decor == "bubbles")
                ridge += 0.07f * Mathf.Sin(t * 18 + phase);
            for (int y = 0; y < height; y++)
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(ridge * height - y)));
        }
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Make(tex);
    });

    public static Sprite LetterA() => Cached("letter-a", () => Make(Draw((x, y) =>
    {
        float height = y / Size;
        if (height < 0.12f || height > 0.88f) return 0f;
        float offset = Mathf.Abs(x - Size * 0.5f);
        float leg = (0.88f - height) * Size * 0.43f;
        float stroke = Mathf.Clamp01(6f - Mathf.Abs(offset - leg));
        float bar = Mathf.Clamp01(5f - Mathf.Abs(y - Size * 0.4f)) * Mathf.Clamp01(leg - offset);
        return Mathf.Max(stroke, bar);
    })));

    /// <summary>Bubble: a ring with a soft inside.</summary>
    public static Sprite Bubble() => Cached("bubble", () => Make(Draw((x, y) =>
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(Size / 2f, Size / 2f));
        float outer = Mathf.Clamp01(Size / 2f - 1f - d);
        float ring = Mathf.Clamp01(1f - Mathf.Abs(d - (Size / 2f - 8f)) / 6f);
        return Mathf.Max(ring, outer * 0.25f);
    })));

    /// <summary>Confetti piece: a small rectangle.</summary>
    public static Sprite Confetti() => Cached("confetti", () => Make(Draw((x, y) =>
        RoundedRectAlpha(x - Size * 0.3f, y - Size * 0.4f, Size * 0.4f, Size * 0.2f, 2f))));

    /// <summary>Round dot with a soft edge (small stars).</summary>
    public static Sprite SoftDot() => Cached("softdot", () => Make(Draw((x, y) =>
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(Size / 2f, Size / 2f)) / (Size / 2f);
        return Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * 1.6f;
    })));

    /// <summary>Wide radial glow that fades to nothing (moon halo).</summary>
    public static Sprite Glow() => Cached("glow", () => Make(Draw((x, y) =>
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(Size / 2f, Size / 2f)) / (Size / 2f);
        float t = Mathf.Clamp01(1f - d);
        return t * t * t;
    })));

    /// <summary>Crescent moon: a disc with an offset disc cut out.</summary>
    public static Sprite Crescent() => Cached("crescent", () => Make(Draw((x, y) =>
    {
        float r = Size * 0.44f;
        float outer = Disc(x, y, r);
        float cut = Mathf.Clamp01(r * 0.92f - Vector2.Distance(new Vector2(x, y), new Vector2(Size / 2f - r * 0.48f, Size / 2f + r * 0.30f)) + 0.5f);
        return outer * (1f - cut);
    })));

    /// <summary>Four-point sparkle (bright stars).</summary>
    public static Sprite Sparkle() => Cached("sparkle", () => Make(Draw((x, y) =>
    {
        float dx = Mathf.Abs(x - Size / 2f) / (Size / 2f), dy = Mathf.Abs(y - Size / 2f) / (Size / 2f);
        // Thin rays along both axes plus a soft core.
        float ray = Mathf.Sqrt(dx) + Mathf.Sqrt(dy);
        float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 3f);
        return Mathf.Max(Mathf.Clamp01((1f - ray) * 6f), core);
    })));

    /// <summary>Planet body: a plain disc (shading is a second, offset disc drawn over it).</summary>
    public static Sprite Planet() => Cached("planet", () => Make(Draw((x, y) => Disc(x, y, Size * 0.46f))));

    /// <summary>Thin ring; stretch the image wide and tilt it for a planet's ring.</summary>
    public static Sprite PlanetRing() => Cached("planetring", () => Make(Draw((x, y) =>
    {
        float dx = (x - Size / 2f) / (Size * 0.48f), dy = (y - Size / 2f) / (Size * 0.48f);
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        return Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.07f);
    })));

    /// <summary>Iznik-style eight-point star with a ring and a dot inside (Çini pattern).</summary>
    public static Sprite CiniStar() => Cached("cinistar", () => Make(Draw((x, y) =>
    {
        var p = new Vector2(x - Size / 2f, y - Size / 2f);
        float h = Size * 0.34f;
        // Two squares, one turned 45 degrees, make the star.
        float sq1 = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y));
        var q = new Vector2((p.x + p.y) * 0.70710678f, (p.y - p.x) * 0.70710678f);
        float sq2 = Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.y));
        float star = Mathf.Clamp01(h - Mathf.Min(sq1, sq2) + 0.5f);
        float d = p.magnitude;
        float ring = Mathf.Clamp01(h * 0.62f - d + 0.5f) * (1f - Mathf.Clamp01(h * 0.42f - d + 0.5f));
        float dot = Mathf.Clamp01(h * 0.22f - d + 0.5f);
        return Mathf.Max(star * (1f - ring), dot);
    })));

    /// <summary>Sunburst: 12 soft rays fading outward (behind an opening chest).</summary>
    public static Sprite Rays() => Cached("rays", () => Make(Draw((x, y) =>
    {
        var p = new Vector2(x - Size / 2f, y - Size / 2f);
        float r = p.magnitude / (Size / 2f);
        if (r > 1f)
            return 0f;
        float a = Mathf.Atan2(p.y, p.x);
        float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 6f)), 6f);
        float fade = 1f - r;
        return ray * fade * Mathf.Clamp01(r * 6f) + Mathf.Clamp01(1f - r * 2.5f) * 0.6f;
    })));

    /// <summary>Shooting-star streak: bright head on the right, tail fading to the left.</summary>
    public static Sprite Streak() => Cached("streak", () => Make(Draw((x, y) =>
    {
        float t = x / Size;
        float half = Mathf.Lerp(0.5f, 7f, t);
        float v = Mathf.Clamp01(half - Mathf.Abs(y - Size / 2f) + 0.5f);
        return v * t * t;
    })));

    // ---- drawing helpers -------------------------------------------------

    private static Sprite Cached(string key, Func<Sprite> create)
    {
        if (!Cache.TryGetValue(key, out var sprite) || sprite == null)
            Cache[key] = sprite = create();
        return sprite;
    }

    private static Sprite Make(Texture2D tex) =>
        Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);

    private static Texture2D Draw(Func<float, float, float> alphaAt)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var pixels = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alphaAt(x + 0.5f, y + 0.5f)) * 255f);
                pixels[y * Size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        return tex;
    }

    /// <summary>Anti-aliased coverage of a rounded rect at the origin of size w×h.</summary>
    private static float RoundedRectAlpha(float x, float y, float w, float h, float r)
    {
        if (x < 0 || y < 0 || x > w || y > h)
            return 0f;
        float cx = Mathf.Clamp(x, r, w - r), cy = Mathf.Clamp(y, r, h - r);
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
        float edge = Mathf.Min(Mathf.Min(x, w - x), Mathf.Min(y, h - y));
        return r > 0.5f ? Mathf.Clamp01(r - d + 0.5f) * Mathf.Clamp01(edge) : Mathf.Clamp01(edge);
    }

    private static float Disc(float x, float y, float radius, float centre = Size / 2f)
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(centre, centre));
        return Mathf.Clamp01(radius - d + 0.5f);
    }

    private static float StarAlpha(float x, float y)
    {
        var p = new Vector2(x - Size / 2f, y - Size / 2f);
        float angle = Mathf.Atan2(p.y, p.x) + Mathf.PI / 2f;
        float sector = Mathf.PI * 2f / 5f;
        float a = Mathf.Repeat(angle, sector) - sector / 2f;
        float outer = Size * 0.48f, inner = Size * 0.2f;
        // Radius of the star edge at this angle: blend between outer tip and inner notch.
        float t = Mathf.Abs(a) / (sector / 2f);
        float edgeRadius = Mathf.Lerp(outer, inner, t);
        return Mathf.Clamp01(edgeRadius - p.magnitude + 0.5f);
    }
}
