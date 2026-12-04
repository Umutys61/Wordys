using System;
using System.Collections.Generic;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Loads every theme from Resources/Themes/*.json and holds the one on screen.
/// Created on first use, lives for the whole session.
/// </summary>
public class ThemeManager : MonoBehaviour
{
    private static ThemeManager instance;

    public static ThemeManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("ThemeManager");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<ThemeManager>();
                instance.Load();
            }
            return instance;
        }
    }

    /// <summary>True while a manager is alive; use in OnDisable so quitting does not create a new one.</summary>
    public static bool Exists => instance != null;

    public ThemeCatalog Catalog { get; private set; }
    public ThemeDefinition Current { get; private set; }
    public event Action<ThemeDefinition> OnThemeChanged;

    private bool previewing;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        if (Catalog == null)
            Load();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Load()
    {
        var themes = new List<ThemeDefinition>();
        foreach (var file in Resources.LoadAll<TextAsset>("Themes"))
        {
            try
            {
                themes.Add(ThemeParser.Parse(file.text));
            }
            catch (ThemeFormatException e)
            {
                Debug.LogError($"Theme file '{file.name}' skipped: {e.Message}");
            }
        }

        if (themes.Count == 0)
        {
            Debug.LogError("No theme could be loaded; using the built-in classic colours.");
            themes.Add(ThemeParser.Parse(FallbackKlasikJson));
        }

        Catalog = new ThemeCatalog(themes);
        if (SaveStore.Instance != null && StartTheme.Apply(SaveStore.Instance.Data, DeviceTheme.IsLight))
            SaveStore.Instance.MarkDirty();
        Current = SaveStore.Instance != null ? Catalog.Selected(SaveStore.Instance.Data) : Catalog.Get(ThemeCatalog.DefaultId);
        SfxPlayer.Instance?.SetPreset(Current.SoundPreset);
        MusicPlayer.Instance?.SetPreset(Current.SoundPreset);
    }

    /// <summary>Select and save an owned theme.</summary>
    public void Apply(string id)
    {
        var data = SaveStore.Instance.Data;
        if (!Catalog.Select(data, id))
            return;
        SaveStore.Instance.MarkDirty();
        previewing = false;
        Show(Catalog.Selected(data));
    }

    /// <summary>Show a theme without saving it (theme shop preview).</summary>
    public void Preview(string id)
    {
        previewing = true;
        Show(Catalog.Get(id));
    }

    public void EndPreview()
    {
        if (!previewing)
            return;
        previewing = false;
        Show(Catalog.Selected(SaveStore.Instance.Data));
    }

    /// <summary>Re-read the saved choice (e.g. after a chest unlocked a theme the player had selected before).</summary>
    public void Refresh()
    {
        if (!previewing && SaveStore.Instance != null)
            Show(Catalog.Selected(SaveStore.Instance.Data));
    }

    private void Show(ThemeDefinition theme)
    {
        if (theme == null || theme == Current)
            return;
        Current = theme;
        SfxPlayer.Instance?.SetPreset(theme.SoundPreset);
        MusicPlayer.Instance?.SetPreset(theme.SoundPreset);
        OnThemeChanged?.Invoke(theme);
    }

    private const string FallbackKlasikJson = @"{
      ""id"": ""klasik"", ""names"": { ""tr"": ""Klasik"", ""en"": ""Classic"" },
      ""colors"": {
        ""background"": ""#141824"", ""surface"": ""#222A3D"", ""surfaceAlt"": ""#323C55"",
        ""textPrimary"": ""#FFFFFF"", ""textSecondary"": ""#A7B0C8"", ""accent"": ""#1FB57F"",
        ""accentText"": ""#FFFFFF"", ""coin"": ""#FFC93C"", ""danger"": ""#F2555A"",
        ""tileEmpty"": ""#1A2030"", ""tileBorder"": ""#3A4560"", ""tileFilledBorder"": ""#64718F"",
        ""tileText"": ""#FFFFFF"", ""tileCorrect"": ""#1FB57F"", ""tileWrongPlace"": ""#F5A524"",
        ""tileAbsent"": ""#4B5570"", ""keyDefault"": ""#56627F"", ""keyText"": ""#FFFFFF"", ""keyDisabled"": ""#1F2535""
      },
      ""tile"": { ""shape"": ""rounded"", ""radius"": 0.2 }
    }";
}
