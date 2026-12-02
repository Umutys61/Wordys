using System;
using System.Collections.Generic;
using UnityEngine;

public enum Icon
{
    Home,
    Shop,
    Palette,
    Stats,
    Gear,
    Back,
    Bulb,
    Eraser,
    Video,
    Coin,
    Gift,
    Calendar,
    Grid,
    Trophy,
    Lock,
    Flame,
    Check,
    Play,
    Backspace,
    Help,
    Swap,
    Cross,
    Chevron,
    Globe,
    Speaker,
    Music,
    Vibrate,
    Bolt,
    Mail,
    Document,
    Star,
    Bell,
    Shield,
    Target,
    Clock,
    NoAds,
    Heart,
    Chest
}

/// <summary>
/// Simple filled icons drawn in code from signed-distance shapes (white, tint with Image.color).
/// 128×128, anti-aliased, cached. Shapes use y-up coordinates in a 0..128 box.
/// </summary>
public static class Icons
{
    private const int Size = 128;
    private static readonly Dictionary<Icon, Sprite> Cache = new Dictionary<Icon, Sprite>();

    public static Sprite Get(Icon icon)
    {
        if (Cache.TryGetValue(icon, out var s) && s != null)
            return s;

        Func<float, float, float> sd = Shape(icon);
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float a = icon == Icon.Coin ? CoinAlpha(x + 0.5f, y + 0.5f) : Mathf.Clamp01(0.5f - sd(x + 0.5f, y + 0.5f));
                px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Cache[icon] = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
    }

    // ---- shapes ---------------------------------------------------------

    private static Func<float, float, float> Shape(Icon icon)
    {
        switch (icon)
        {
            case Icon.Heart:
                return (x, y) => Min(Min(Circle(x, y, 46, 81, 25.46f), Circle(x, y, 82, 81, 25.46f)),
                    (Mathf.Abs(x - 64) + Mathf.Abs(y - 63) - 36) * 0.7071f);
            case Icon.Home:
                return (x, y) => Min(
                    Tri(x, y, 64, 112, 14, 62, 114, 62),
                    Sub(Box(x, y, 28, 18, 100, 66, 6), Box(x, y, 54, 10, 74, 44, 4)));
            case Icon.Shop:
                return (x, y) => Min(
                    Box(x, y, 20, 14, 108, 82, 12),
                    Ring(x, y, 64, 82, 22, 8, upperOnly: true));
            case Icon.Palette:
                return (x, y) => Sub(Sub(Sub(Sub(Circle(x, y, 64, 64, 52),
                    Circle(x, y, 86, 44, 12)),
                    Circle(x, y, 44, 86, 10)), Circle(x, y, 74, 92, 10)), Circle(x, y, 38, 54, 10));
            case Icon.Stats:
                return (x, y) => Min(Min(
                    Box(x, y, 16, 16, 40, 64, 5),
                    Box(x, y, 52, 16, 76, 104, 5)),
                    Box(x, y, 88, 16, 112, 84, 5));
            case Icon.Gear:
                return (x, y) =>
                {
                    float dx = x - 64, dy = y - 64;
                    float ang = Mathf.Atan2(dy, dx);
                    float teeth = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Cos(ang * 8) * 3 + 0.5f));
                    float outer = Mathf.Sqrt(dx * dx + dy * dy) - (42 + teeth * 12);
                    return Sub(outer, Circle(x, y, 64, 64, 18));
                };
            case Icon.Back:
                return (x, y) => Min(Segment(x, y, 80, 108, 40, 64, 11), Segment(x, y, 40, 64, 80, 20, 11));
            case Icon.Bulb:
                return (x, y) => Min(Min(Circle(x, y, 64, 76, 38), Box(x, y, 46, 22, 82, 50, 6)), Box(x, y, 52, 6, 76, 18, 5));
            case Icon.Eraser:
            case Icon.Cross:
                return (x, y) => Min(Segment(x, y, 30, 30, 98, 98, 12), Segment(x, y, 30, 98, 98, 30, 12));
            case Icon.Swap:
                return (x, y) => Min(
                    Min(Segment(x, y, 26, 85, 97, 85, 9), Tri(x, y, 79, 108, 79, 62, 111, 85)),
                    Min(Segment(x, y, 31, 43, 102, 43, 9), Tri(x, y, 49, 66, 49, 20, 17, 43)));
            case Icon.Video:
                return (x, y) => Sub(Box(x, y, 10, 24, 118, 104, 18), Tri(x, y, 52, 86, 52, 42, 88, 64));
            case Icon.NoAds:
                // The video sign with a gap cut around a diagonal bar: reads as "no ads" at badge size.
                return (x, y) => Min(
                    Sub(Sub(Box(x, y, 10, 24, 118, 104, 18), Tri(x, y, 52, 86, 52, 42, 88, 64)),
                        Segment(x, y, 18, 10, 110, 118, 15)),
                    Segment(x, y, 18, 10, 110, 118, 7));
            case Icon.Gift:
                return (x, y) =>
                {
                    // Box and lid with a ribbon gap, plus a bow on top.
                    float body = Sub(Min(Box(x, y, 18, 12, 110, 70, 8), Box(x, y, 10, 72, 118, 94, 6)), Box(x, y, 58, 4, 70, 98, 0));
                    return Min(body, Min(Circle(x, y, 48, 104, 14), Circle(x, y, 80, 104, 14)));
                };
            case Icon.Chest:
                return (x, y) =>
                {
                    float lid = Box(x, y, 10, 65, 118, 105, 15);
                    float body = Box(x, y, 16, 21, 112, 59, 10);
                    float clasp = Box(x, y, 53, 49, 75, 76, 5);
                    return Sub(Min(Min(lid, body), clasp), Circle(x, y, 64, 63, 4));
                };
            case Icon.Calendar:
                return (x, y) => Min(Min(
                    Sub(Box(x, y, 14, 12, 114, 104, 14), Box(x, y, 28, 26, 100, 76, 6)),
                    Box(x, y, 34, 96, 46, 120, 5)), Box(x, y, 82, 96, 94, 120, 5));
            case Icon.Grid:
                return (x, y) => Min(Min(Box(x, y, 14, 66, 60, 112, 10), Box(x, y, 68, 66, 114, 112, 10)),
                    Min(Box(x, y, 14, 14, 60, 60, 10), Box(x, y, 68, 14, 114, 60, 10)));
            case Icon.Trophy:
                return (x, y) => Min(Min(Min(
                    Box(x, y, 34, 56, 94, 112, 16),
                    Ring(x, y, 64, 84, 44, 8, upperOnly: false)),
                    Box(x, y, 58, 30, 70, 58, 0)), Box(x, y, 36, 12, 92, 30, 6));
            case Icon.Lock:
                return (x, y) => Min(Box(x, y, 24, 12, 104, 70, 12), Ring(x, y, 64, 72, 26, 10, upperOnly: true));
            case Icon.Flame:
                return (x, y) => Sub(Min(Min(Circle(x, y, 64, 44, 36), Tri(x, y, 74, 124, 30, 50, 98, 56)),
                    Tri(x, y, 34, 96, 24, 44, 56, 44)), Circle(x, y, 62, 36, 13));
            case Icon.Check:
                return (x, y) => Min(Segment(x, y, 22, 66, 52, 34, 12), Segment(x, y, 52, 34, 106, 96, 12));
            case Icon.Play:
                return (x, y) => Tri(x, y, 36, 110, 36, 18, 108, 64);
            case Icon.Backspace:
                return (x, y) =>
                {
                    // Key-shaped outline pointing left, with an X inside.
                    float shape = Min(Box(x, y, 40, 28, 118, 100, 12), Tri(x, y, 8, 64, 46, 100, 46, 28));
                    float hole = Min(Box(x, y, 50, 40, 106, 88, 6), Tri(x, y, 24, 64, 52, 90, 52, 38));
                    float cross = Min(Segment(x, y, 64, 50, 92, 78, 6), Segment(x, y, 64, 78, 92, 50, 6));
                    return Min(Sub(shape, hole), cross);
                };
            case Icon.Help:
                // Question mark: hooked arc, stem and dot.
                return (x, y) => Min(Min(Min(
                    Ring(x, y, 64, 84, 26, 15, upperOnly: true),
                    Segment(x, y, 90, 84, 64, 58, 7.5f)),
                    Segment(x, y, 64, 58, 64, 46, 7.5f)),
                    Circle(x, y, 64, 20, 10));
            case Icon.Chevron:
                return (x, y) => Min(Segment(x, y, 48, 108, 88, 64, 11), Segment(x, y, 88, 64, 48, 20, 11));
            case Icon.Globe:
                return (x, y) =>
                {
                    // Outline, a narrow meridian ellipse and the equator.
                    float outer = Mathf.Abs(Circle(x, y, 64, 64, 50)) - 6;
                    float ex = (x - 64) / 0.42f, ey = y - 64;
                    float meridian = Mathf.Abs(Mathf.Sqrt(ex * ex + ey * ey) - 50) * 0.42f - 5;
                    return Min(Min(outer, meridian), Segment(x, y, 16, 64, 112, 64, 5));
                };
            case Icon.Speaker:
                return (x, y) =>
                {
                    float body = Min(Box(x, y, 14, 46, 46, 82, 5), Tri(x, y, 26, 64, 70, 108, 70, 20));
                    float wave1 = Mathf.Max(Mathf.Abs(Circle(x, y, 70, 64, 24)) - 5, 84 - x);
                    float wave2 = Mathf.Max(Mathf.Abs(Circle(x, y, 70, 64, 44)) - 5, 92 - x);
                    return Min(body, Min(wave1, wave2));
                };
            case Icon.Music:
                // Two beamed eighth notes.
                return (x, y) => Min(Min(Min(Circle(x, y, 38, 32, 17), Circle(x, y, 92, 42, 17)),
                    Min(Box(x, y, 47, 32, 55, 104, 0), Box(x, y, 101, 42, 109, 114, 0))),
                    Segment(x, y, 51, 104, 105, 114, 9));
            case Icon.Vibrate:
                return (x, y) => Min(Min(
                    Sub(Box(x, y, 40, 12, 88, 116, 12), Box(x, y, 50, 24, 78, 104, 4)),
                    Min(Segment(x, y, 24, 44, 24, 84, 5), Segment(x, y, 104, 44, 104, 84, 5))),
                    Min(Segment(x, y, 9, 54, 9, 74, 5), Segment(x, y, 119, 54, 119, 74, 5)));
            case Icon.Bolt:
                return (x, y) => Min(Min(Segment(x, y, 80, 116, 40, 64, 10), Segment(x, y, 40, 64, 88, 64, 10)),
                    Segment(x, y, 88, 64, 48, 12, 10));
            case Icon.Mail:
                return (x, y) => Min(Sub(Box(x, y, 12, 26, 116, 102, 12), Box(x, y, 23, 37, 105, 91, 5)),
                    Min(Segment(x, y, 24, 88, 64, 58, 6), Segment(x, y, 64, 58, 104, 88, 6)));
            case Icon.Document:
                return (x, y) => Min(Sub(Box(x, y, 24, 8, 104, 120, 12), Box(x, y, 35, 19, 93, 109, 4)),
                    Min(Min(Box(x, y, 46, 80, 82, 89, 3), Box(x, y, 46, 61, 82, 70, 3)), Box(x, y, 46, 42, 70, 51, 3)));
            case Icon.Star:
                return (x, y) =>
                {
                    // Five triangles from the inner pentagon out to the tips, plus the pentagon itself.
                    float d = Circle(x, y, 64, 62, 24);
                    for (int k = 0; k < 5; k++)
                    {
                        float a = Mathf.PI / 2 + k * Mathf.PI * 2 / 5, step = Mathf.PI / 5;
                        d = Min(d, Tri(x, y,
                            64 + 58 * Mathf.Cos(a), 62 + 58 * Mathf.Sin(a),
                            64 + 25 * Mathf.Cos(a + step), 62 + 25 * Mathf.Sin(a + step),
                            64 + 25 * Mathf.Cos(a - step), 62 + 25 * Mathf.Sin(a - step)));
                    }
                    return d;
                };
            case Icon.Bell:
                // Dome, body, rim, clapper and the little knob on top.
                return (x, y) => Min(Min(Min(
                    Mathf.Max(Circle(x, y, 64, 72, 34), 72 - y),
                    Box(x, y, 30, 36, 98, 76, 2)),
                    Box(x, y, 16, 26, 112, 42, 8)),
                    Min(Circle(x, y, 64, 16, 11), Circle(x, y, 64, 108, 8)));
            case Icon.Shield:
                // Streak shield: a crest with a flat top and a point at the bottom, a check cut out of it.
                return (x, y) => Sub(
                    Min(Box(x, y, 22, 58, 106, 114, 12), Tri(x, y, 22, 66, 106, 66, 64, 8)),
                    Min(Segment(x, y, 44, 66, 58, 52, 7), Segment(x, y, 58, 52, 86, 82, 7)));
            case Icon.Target:
                // Weekly quests: two rings and a centre dot.
                return (x, y) => Min(Min(
                    Mathf.Abs(Circle(x, y, 64, 64, 50)) - 8,
                    Mathf.Abs(Circle(x, y, 64, 64, 27)) - 8),
                    Circle(x, y, 64, 64, 9));
            case Icon.Clock:
                // Ring with the hands at three o'clock.
                return (x, y) => Min(Min(
                    Mathf.Abs(Circle(x, y, 64, 64, 50)) - 8,
                    Segment(x, y, 64, 64, 64, 96, 8)),
                    Segment(x, y, 64, 64, 88, 64, 8));
            default:
                return (x, y) => Circle(x, y, 64, 64, 50);
        }
    }

    /// <summary>Coin: full disc with an engraved inner ring (shows through as a thinner alpha line).</summary>
    private static float CoinAlpha(float x, float y)
    {
        float disc = Mathf.Clamp01(0.5f - Circle(x, y, 64, 64, 58));
        float ring = Mathf.Clamp01(0.5f - Math.Abs(Circle(x, y, 64, 64, 42)) + 3f);
        return disc * (1f - 0.45f * ring);
    }

    // ---- signed distance helpers (pixels, negative inside) ---------------

    private static float Min(float a, float b) => Mathf.Min(a, b);
    private static float Sub(float a, float b) => Mathf.Max(a, -b);

    private static float Circle(float x, float y, float cx, float cy, float r) =>
        Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

    private static float Box(float x, float y, float x0, float y0, float x1, float y1, float r) =>
        PuffySprites.SdRoundBox(x, y, x0, y0, x1, y1, r);

    /// <summary>Ring of thickness t around radius r; upperOnly keeps the top half (handles, shackles).</summary>
    private static float Ring(float x, float y, float cx, float cy, float r, float t, bool upperOnly)
    {
        float d = Mathf.Abs(Circle(x, y, cx, cy, r)) - t * 0.5f;
        return upperOnly && y < cy ? Mathf.Max(d, cy - y) : d;
    }

    private static float Segment(float x, float y, float ax, float ay, float bx, float by, float r)
    {
        var p = new Vector2(x - ax, y - ay);
        var ba = new Vector2(bx - ax, by - ay);
        float h = Mathf.Clamp01(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba));
        return (p - ba * h).magnitude - r;
    }

    private static float Tri(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
    {
        // Distance to edges, sign from barycentric inside test.
        float d = Mathf.Min(Mathf.Min(Segment(x, y, ax, ay, bx, by, 0), Segment(x, y, bx, by, cx, cy, 0)), Segment(x, y, cx, cy, ax, ay, 0));
        float s1 = Cross(bx - ax, by - ay, x - ax, y - ay);
        float s2 = Cross(cx - bx, cy - by, x - bx, y - by);
        float s3 = Cross(ax - cx, ay - cy, x - cx, y - cy);
        bool inside = (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
        return inside ? -d : d;
    }

    private static float Cross(float ax, float ay, float bx, float by) => ax * by - ay * bx;
}
