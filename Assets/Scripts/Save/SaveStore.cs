using System;
using System.IO;
using UnityEngine;
using Wordys.Core;

/// <summary>
/// Owns the single save file (persistentDataPath/save.json).
/// Load once in Awake; call MarkDirty() after changing Data — the write
/// happens once at the end of the frame, and always on pause/quit.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class SaveStore : MonoBehaviour
{
    public static SaveStore Instance { get; private set; }

    public SaveData Data { get; private set; }

    /// <summary>Raised after every MarkDirty (before the write).</summary>
    public event Action OnChanged;

    private bool dirty;

    private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        Data = Load();
    }

    public void MarkDirty()
    {
        dirty = true;
        OnChanged?.Invoke();
    }

    private void LateUpdate()
    {
        if (dirty)
            Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            Save();
    }

    private void OnApplicationQuit() => Save();

    public void Save()
    {
        dirty = false;
        if (Data == null)
            return;

        try
        {
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, SaveSerializer.Serialize(Data));
            if (File.Exists(FilePath))
                File.Replace(tmp, FilePath, null);
            else
                File.Move(tmp, FilePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"Save failed: {e}");
        }
    }

    private static SaveData Load()
    {
        if (!File.Exists(FilePath))
        {
            var migrated = LegacyMigration.FromPlayerPrefs();
            Debug.Log("No save file; starting " + (migrated.Coins > 0 ? "from old PlayerPrefs data" : "fresh"));
            return migrated;
        }

        string text = null;
        try
        {
            text = File.ReadAllText(FilePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"Could not read save: {e.Message}");
        }

        var data = SaveSerializer.Deserialize(text);
        if (data != null)
            return data;

        // Keep the broken file for inspection and start over rather than crash.
        try
        {
            File.Copy(FilePath, FilePath + ".bak", true);
        }
        catch (Exception e)
        {
            Debug.LogError($"Could not back up broken save: {e.Message}");
        }
        Debug.LogWarning("Save file was unreadable; backed up to save.json.bak and started a new save.");
        return new SaveData();
    }
}
