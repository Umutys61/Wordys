using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// The game's typeface: Baloo 2 (SIL OFL 1.1, subset to Latin + Turkish), Medium for normal text and
/// ExtraBold for bold. Both TMP font assets are made at runtime from the .ttf files in
/// Resources/Fonts (dynamic atlas, so every Turkish letter just works). Bold text uses the real
/// ExtraBold face through TMP's font weight table instead of TMP's fake bold.
/// </summary>
public static class GameFonts
{
    private static TMP_FontAsset regular;
    private static bool tried;

    public static TMP_FontAsset Regular
    {
        get
        {
            if (!tried)
                Load();
            return regular;
        }
    }

    private static void Load()
    {
        tried = true;
        var medium = Create("Fonts/Baloo2-Medium");
        var bold = Create("Fonts/Baloo2-ExtraBold");
        if (medium == null)
            return;

        // Keep the old default font as a fallback for any glyph the subset lacks.
        AddFallback(medium);
        AddFallback(bold);

        if (bold != null)
        {
            // The table is an array of structs: set the element in place. Index 7 = FontWeight.Bold (700).
            medium.fontWeightTable[7].regularTypeface = bold;
        }
        regular = medium;
    }

    private static void AddFallback(TMP_FontAsset asset)
    {
        var fallback = TMP_Settings.defaultFontAsset;
        if (asset == null || fallback == null)
            return;
        if (asset.fallbackFontAssetTable == null)
            asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
        asset.fallbackFontAssetTable.Add(fallback);
    }

    private static TMP_FontAsset Create(string path)
    {
        var font = Resources.Load<Font>(path);
        if (font == null)
        {
            Debug.LogError($"Font missing: Resources/{path}");
            return null;
        }
        var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);
        if (asset != null)
            asset.name = font.name;
        return asset;
    }

    /// <summary>Gives one text the game font (labels made in code, scene prefabs).</summary>
    public static void Apply(TMP_Text text)
    {
        var f = Regular;
        if (text != null && f != null && text.font != f)
            text.font = f;
    }

    /// <summary>Every text in the loaded scenes, including inactive ones (the old scene UI).</summary>
    public static void ApplyAll()
    {
        foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Apply(t);
    }
}
