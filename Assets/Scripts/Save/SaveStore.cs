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
    private SaveFile saveFile;

    public bool WritesBlocked => saveFile.WritesBlocked;
    public bool RecoveredBackup => saveFile.RecoveredBackup;
    public bool DiscardedCorrupt => saveFile.DiscardedCorrupt;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        saveFile = new SaveFile(Path.Combine(Application.persistentDataPath, "save.json"));
        Data = saveFile.Load() ?? LegacyMigration.FromPlayerPrefs();
        if (saveFile.LastError != null)
            Debug.LogError($"Save could not be read: {saveFile.LastError}");
        if (WritesBlocked)
            Debug.LogWarning("Save recovery is required. This session cannot overwrite the existing save.");
        else if (RecoveredBackup)
            Debug.LogWarning("Loaded the previous valid save.");
        else if (DiscardedCorrupt)
            Debug.LogWarning("Save was corrupt with no backup; kept it as save.json.corrupt and started over.");
    }

    /// <param name="saveDelay">Seconds to wait before writing, so a write does not land in the middle of an animation.</param>
    public void MarkDirty(float saveDelay = 0f)
    {
        dirty = true;
        if (saveDelay > 0f)
            nextSaveAttempt = Mathf.Max(nextSaveAttempt, Time.unscaledTime + saveDelay);
        NotifyChanged();
    }

    public void NotifyChanged() => OnChanged?.Invoke();

    private void LateUpdate()
    {
        if (dirty && !WritesBlocked && Time.unscaledTime >= nextSaveAttempt)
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
        if (Data == null || WritesBlocked)
            return false;

        try
        {
            saveFile.Write(Data, flushToDisk);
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

}
