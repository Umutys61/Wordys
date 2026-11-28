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
    private float nextSaveAttempt;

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
        NotifyChanged();
    }

    public void NotifyChanged() => OnChanged?.Invoke();

    private void LateUpdate()
    {
        if (dirty && Time.unscaledTime >= nextSaveAttempt)
            Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            Save();
    }

    private void OnApplicationQuit() => Save();

    public bool Save(bool flushToDisk = false)
    {
        if (Data == null)
            return false;

        try
        {
            string tmp = FilePath + ".tmp";
            using (var file = File.Create(tmp))
            {
                using var writer = new StreamWriter(file);
                writer.Write(SaveSerializer.Serialize(Data));
                writer.Flush();
                if (flushToDisk)
                    file.Flush(true);
            }
            if (File.Exists(FilePath))
                File.Replace(tmp, FilePath, null);
            else
                File.Move(tmp, FilePath);
            dirty = false;
            return true;
        }
        catch (Exception e)
        {
            nextSaveAttempt = Time.unscaledTime + 1f;
            Debug.LogError($"Save failed: {e}");
            return false;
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

        // A read error (file locked, storage hiccup) is not corruption: try again before giving up.
        string text = null;
        for (int attempt = 0; attempt < 3 && text == null; attempt++)
        {
            try
            {
                text = File.ReadAllText(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not read save (attempt {attempt + 1}): {e.Message}");
                System.Threading.Thread.Sleep(50);
            }
        }

        var data = SaveSerializer.Deserialize(text);
        if (data != null)
            return data;

        // Keep the broken file for inspection; recover what the old PlayerPrefs still hold rather than crash.
        try
        {
            File.Copy(FilePath, FilePath + ".bak", true);
        }
        catch (Exception e)
        {
            Debug.LogError($"Could not back up broken save: {e.Message}");
        }
        Debug.LogWarning("Save file was unreadable; backed up to save.json.bak and rebuilt from old PlayerPrefs data.");
        return LegacyMigration.FromPlayerPrefs();
    }
}
