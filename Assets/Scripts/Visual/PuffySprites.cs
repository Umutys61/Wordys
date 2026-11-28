using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// "Kabarık 3D" look drawn in code: chunky rounded shapes with a lighter glossy face and a darker
/// bottom edge, a pressed variant, soft drop shadows. Sprites are greyscale and tinted by Image.color,
/// so every theme colour gets the same shading. All are 9-sliced and cached.
/// </summary>
public static class PuffySprites
{
    private const int Size = 128;
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    /// <summary>Brightness of the bottom edge relative to the face colour.</summary>
    private const float EdgeShade = 0.55f;
    /// <summary>Brightness of the thin outline around the whole shape (gives every raised shape a crisp rim).</summary>
    private const float OutlineShade = 0.62f;
    private const float OutlineWidth = 2.2f;

    /// <summary>
    /// Raised shape. radius01 = corner radius / size (0.5 = pill/circle ends), edge = bottom edge thickness
    /// in pixels (also in canvas units at the default pixelsPerUnit), pressed = sunk version (edge mostly gone).
    /// </summary>
    public static Sprite Raised(float radius01, int edge = 12, bool pressed = false)
    {
        int sink = pressed ? Mathf.RoundToInt(edge * 0.7f) : 0;
        int visibleEdge = edge - sink;
        // 9-slice borders (2r + edge) must fit inside the sprite.
        float r = Mathf.Min(Mathf.Clamp(radius01, 0f, 0.5f) * Size, (Size - edge - 2) / 2f);
        string key = $"raised2_{Mathf.RoundToInt(r)}_{edge}_{pressed}";
        return Cached(key, () =>
        {
            var tex = NewTexture();
            var px = new Color32[Size * Size];
            float top = Size - sink;           // pressed: the whole shape sits lower
            float faceBottom = visibleEdge;    // the face starts above the edge band

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float outer = SdRoundBox(fx, fy, 0, 0, Size, top, r);
                    float shape = Coverage(outer);
                    if (shape <= 0)
                    {
                        px[y * Size + x] = new Color32(255, 255, 255, 0);
                        continue;
                    }

                    float face = Coverage(SdRoundBox(fx, fy, 0, faceBottom, Size, top, r));
                    // Face: glossy upper part, gently darker towards the bottom.
                    float t = Mathf.InverseLerp(faceBottom, top, fy);
                    float faceShade = Mathf.Lerp(0.8f, 1f, Mathf.SmoothStep(0.05f, 0.8f, t));
                    float shade = Mathf.Lerp(EdgeShade, faceShade, face);
                    // Darker rim just inside the outer border.
                    shade = Mathf.Lerp(shade * OutlineShade, shade, Coverage(outer + OutlineWidth));
                    byte v = (byte)Mathf.RoundToInt(shade * 255);
                    px[y * Size + x] = new Color32(v, v, v, (byte)Mathf.RoundToInt(shape * 255));
                }

            tex.SetPixels32(px);
            tex.Apply();
            float side = Mathf.Max(1, Mathf.Ceil(r));
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(side, side + visibleEdge, side, side + sink));
        });
    }

    /// <summary>
    /// White glossy highlight for the upper half of a raised face (tint white with low alpha):
    /// strongest at the top, fading out towards the middle. 9-sliced.
    /// </summary>
    public static Sprite Gloss(float radius01)
    {
        float r = Mathf.Clamp(radius01, 0f, 0.5f) * Size * 0.8f;
        return Cached($"gloss{Mathf.RoundToInt(r)}", () =>
        {
            var tex = NewTexture();
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float shape = Coverage(SdRoundBox(fx, fy, 0, 0, Size, Size, r));
                    float fade = Mathf.Pow(Mathf.Clamp01(fy / Size), 1.6f);
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(shape * fade * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            float side = Mathf.Max(1, Mathf.Ceil(r));
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(side, side, side, side));
        });
    }

    /// <summary>Flat sunken slot (empty letter tile): darker rim at the top, like a hole in the board.</summary>
    public static Sprite Inset(float radius01, int rim = 6)
    {
        float r = Mathf.Clamp(radius01, 0f, 0.5f) * Size;
        return Cached($"inset{Mathf.RoundToInt(r)}_{rim}", () =>
        {
            var tex = NewTexture();
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float fx = x + 0.5f, fy = y + 0.5f;
                    float shape = Coverage(SdRoundBox(fx, fy, 0, 0, Size, Size, r));
                    float inner = Coverage(SdRoundBox(fx, fy, 0, 0, Size, Size - rim, r));
                    float shade = Mathf.Lerp(0.55f, 1f, inner);
                    byte v = (byte)Mathf.RoundToInt(shade * 255);
                    px[y * Size + x] = new Color32(v, v, v, (byte)Mathf.RoundToInt(shape * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            float side = Mathf.Max(1, Mathf.Ceil(r));
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(side, side, side, side + rim));
        });
    }

    /// <summary>Soft blurred rounded rectangle for drop shadows (tint black with low alpha).</summary>
    public static Sprite Shadow(float radius01, int blur = 18)
    {
        float r = Mathf.Clamp(radius01, 0f, 0.5f) * (Size - 2 * blur);
        return Cached($"shadow{Mathf.RoundToInt(r)}_{blur}", () =>
        {
            var tex = NewTexture();
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = SdRoundBox(x + 0.5f, y + 0.5f, blur, blur, Size - blur, Size - blur, r);
                    float a = 1f - Mathf.SmoothStep(-blur * 0.5f, blur, d);
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            float b = blur + Mathf.Ceil(r);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        });
    }

    // ---- helpers --------------------------------------------------------

    private static Sprite Cached(string key, Func<Sprite> create)
    {
        if (!Cache.TryGetValue(key, out var s) || s == null)
            Cache[key] = s = create();
        return s;
    }

    private static Texture2D NewTexture() => new Texture2D(Size, Size, TextureFormat.RGBA32, false)
    {
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear
    };

    /// <summary>Anti-aliased coverage from a signed distance in pixels (negative = inside).</summary>
    public static float Coverage(float d) => Mathf.Clamp01(0.5f - d);

    /// <summary>Signed distance to a rounded box spanning [x0,x1]×[y0,y1] with corner radius r.</summary>
    public static float SdRoundBox(float px, float py, float x0, float y0, float x1, float y1, float r)
    {
        float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
        float hx = (x1 - x0) * 0.5f - r, hy = (y1 - y0) * 0.5f - r;
        float qx = Mathf.Abs(px - cx) - hx, qy = Mathf.Abs(py - cy) - hy;
        float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
        return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }
}
