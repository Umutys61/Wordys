using UnityEngine;
using Wordys.Core;

/// <summary>Tells the player about achievements unlocked since the last check (one toast, each achievement once).</summary>
public static class AchievementToast
{
    public static void Check(float delay)
    {
        if (SaveStore.Instance == null)
            return;
        var fresh = Achievements.TakeNewlyUnlocked(SaveStore.Instance.Data);
        if (fresh.Count == 0)
            return;
        SaveStore.Instance.MarkDirty();

        string text = fresh.Count == 1
            ? L.Get("ach_new_one", fresh[0].Name(GameSettings.Language))
            : L.Get("ach_new_many", fresh.Count);
        Tween.Run(0.01f, Ease.Linear, () => _ => { }, () => AppUI.Instance != null, () =>
        {
            Effects.Toast(text);
            SfxPlayer.Instance?.Play(Sfx.Coin);
        }, delay);
    }
}
