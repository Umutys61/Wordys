using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Greyscale / white sprites for themed buttons (ButtonSkin), all 9-sliced and cached.
/// Every sprite takes the same shape (rounded / pill / chamfer), so a rim or glow always fits its face.
/// Tint with Image.color.
/// </summary>
public static class SkinSprites
{
    private const int Size = 128;
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    /// <summary>Corner size in pixels for a shape (pill = half the sprite).</summary>
    private static float Corner(string shape, float radius01) =>
        shape == "pill" ? Size * 0.5f : Mathf.Clamp(radius01, 0.04f, 0.5f) * Size;

    /// <summary>Signed distance to the shape filling [x0,x1]×[y0,y1] (negative inside).</summary>
    private static float Dist(float x, float y, float x0, float y0, float x1, float y1, string shape, float r)
    {
        if (shape != "chamfer")
            return PuffySprites.SdRoundBox(x, y, x0, y0, x1, y1, Mathf.Min(r, (y1 - y0) / 2f, (x1 - x0) / 2f));

        // Box with 45° cut corners: max of the box distance and the four diagonal planes.
        float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f, hx = (x1 - x0) / 2f, hy = (y1 - y0) / 2f;
        float px = Mathf.Abs(x - cx), py = Mathf.Abs(y - cy);
        float box = Mathf.Max(px - hx, py - hy);
        float cut = (px + py - (hx + hy - r)) * 0.70710678f;
        return Mathf.Max(box, cut);
    }

    /// <summary>
    /// Button body: face (flat or gradient) above a darker bottom edge; pressed = the face sinks into the edge.
    /// </summary>
    public static Sprite Body(string shape, float radius01, int edge, bool pressed, bool gradient, float edgeShade)
    {
        int sink = pressed ? Mathf.RoundToInt(edge * 0.7f) : 0;
        int visibleEdge = edge - sink;
        float r = Mathf.Min(Corner(shape, radius01), (Size - edge - 2) / 2f);
        string key = $"body_{shape}_{Mathf.RoundToInt(r)}_{edge}_{pressed}_{gradient}_{Mathf.RoundToInt(edgeShade * 100)}";
        return Cached(key, () => Make((x, y) =>
        {
            float top = Size - sink;
            float shape01 = PuffySprites.Coverage(Dist(x, y, 0, 0, Size, top, shape, r));
            if (shape01 <= 0)
                return (0f, 0f);
            float face = PuffySprites.Coverage(Dist(x, y, 0, visibleEdge, Size, top, shape, r));
            float t = Mathf.InverseLerp(visibleEdge, top, y);
            float faceShade = gradient ? Mathf.Lerp(0.8f, 1f, Mathf.SmoothStep(0f, 0.85f, t)) : 1f;
            return (Mathf.Lerp(edgeShade, faceShade, face), shape01);
        }, r, visibleEdge, sink));
    }

    /// <summary>A line of the given width just inside the shape's outline (white).</summary>
    public static Sprite Ring(string shape, float radius01, float width, float inset = 0f)
    {
        float r = Corner(shape, radius01);
        string key = $"ring_{shape}_{Mathf.RoundToInt(r)}_{Mathf.RoundToInt(width * 10)}_{Mathf.RoundToInt(inset * 10)}";
        return Cached(key, () => Make((x, y) =>
        {
            float d = Dist(x, y, 0, 0, Size, Size, shape, r) + inset;
            // Inside band (-width..0) with anti-aliased edges.
            float a = Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + width + 0.5f);
            return (1f, a);
        }, r, 0, 0));
    }

    /// <summary>Soft glow fading inwards from the outline (white).</summary>
    public static Sprite InnerGlow(string shape, float radius01, float width = 18f)
    {
        float r = Corner(shape, radius01);
        string key = $"inglow_{shape}_{Mathf.RoundToInt(r)}_{Mathf.RoundToInt(width)}";
        return Cached(key, () => Make((x, y) =>
        {
            float d = Dist(x, y, 0, 0, Size, Size, shape, r);
            if (d > 0.5f)
                return (1f, 0f);
            float k = Mathf.Clamp01(1f + d / width);
            return (1f, k * k * Mathf.Clamp01(0.5f - d));
        }, r, 0, 0));
    }

    /// <summary>Shape-filled white with alpha rising left → right (sideways gradient overlay).</summary>
    public static Sprite SideGradient(string shape, float radius01)
    {
        float r = Corner(shape, radius01);
        return Cached($"sidegrad_{shape}_{Mathf.RoundToInt(r)}", () => Make((x, y) =>
            (1f, PuffySprites.Coverage(Dist(x, y, 0, 0, Size, Size, shape, r)) * Mathf.SmoothStep(0f, 1f, x / Size)), r, 0, 0));
    }

    /// <summary>Wood grain: wavy horizontal stripes inside the shape (white, tint dark with low alpha).</summary>
    public static Sprite Wood(string shape, float radius01)
    {
        float r = Corner(shape, radius01);
        return Cached($"wood_{shape}_{Mathf.RoundToInt(r)}", () => Make((x, y) =>
        {
            float inside = PuffySprites.Coverage(Dist(x, y, 0, 0, Size, Size, shape, r));
            float wave = y + 4f * Mathf.Sin(x * 0.09f) + 2f * Mathf.Sin(x * 0.23f + 1.3f);
            float stripe = Mathf.Pow(Mathf.Abs(Mathf.Sin(wave * 0.21f)), 6f);
            return (1f, inside * stripe);
        }, r, 0, 0));
    }

    /// <summary>The body shape itself, flat (hard sticker shadow, halo base).</summary>
    public static Sprite Solid(string shape, float radius01)
    {
        float r = Corner(shape, radius01);
        return Cached($"solid_{shape}_{Mathf.RoundToInt(r)}", () => Make((x, y) =>
            (1f, PuffySprites.Coverage(Dist(x, y, 0, 0, Size, Size, shape, r))), r, 0, 0));
    }

    // ---- helpers ------------------------------------------------------------------

    private static Sprite Cached(string key, Func<Sprite> create)
    {
        if (!Cache.TryGetValue(key, out var s) || s == null)
            Cache[key] = s = create();
        return s;
    }

    /// <summary>Draws (shade, alpha) per pixel and makes a 9-sliced sprite with corner border r.</summary>
    private static Sprite Make(Func<float, float, (float shade, float alpha)> pixel, float r, int bottomExtra, int topExtra)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var (shade, alpha) = pixel(x + 0.5f, y + 0.5f);
                byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(shade) * 255);
                px[y * Size + x] = new Color32(v, v, v, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        // Borders must leave a centre: limit them for pill shapes and deep bottom edges.
        float side = Mathf.Max(2, Mathf.Ceil(r) + 1);
        float sideH = Mathf.Min(side, Size / 2f - 1f);
        float sideV = Mathf.Min(side, (Size - bottomExtra - topExtra) / 2f - 1f);
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(sideH, sideV + bottomExtra, sideH, sideV + topExtra));
    }
}
