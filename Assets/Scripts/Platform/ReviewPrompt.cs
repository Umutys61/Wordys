using System;
using UnityEngine;

/// <summary>
/// Google Play's in-app review sheet (stars without leaving the game). Asked at most twice, at
/// moments the player is clearly enjoying the game: after level 12, and once more after level 60.
/// Google decides whether the sheet really shows (it has its own quota), so a request may do
/// nothing; that is expected. Android only.
/// </summary>
public static class ReviewPrompt
{
    private const string StageKey = "review_stage";
    private static readonly int[] AfterLevel = { 12, 60 };

    /// <summary>Call on the home screen (no popup over it). Returns true if a request was made.</summary>
    public static bool MaybeAsk(int highestLevel)
    {
        int stage = PlayerPrefs.GetInt(StageKey, 0);
        if (stage >= AfterLevel.Length || highestLevel <= AfterLevel[stage])
            return false;
        PlayerPrefs.SetInt(StageKey, stage + 1);
        PlayerPrefs.Save();
        Request();
        return true;
    }

    /// <summary>
    /// The "Rate us" row in Settings: opens the game's Play Store page. The in-app sheet is not used here,
    /// because Google may silently skip it (quota) and a tapped button must always do something.
    /// </summary>
    public static void OpenStorePage()
    {
        string id = Application.identifier;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            Application.OpenURL("market://details?id=" + id);
            return;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Play Store app not reachable: {e.Message}");
        }
#endif
        Application.OpenURL("https://play.google.com/store/apps/details?id=" + id);
    }

    private static void Request()
    {
#if UNITY_ANDROID
        if (Application.platform != RuntimePlatform.Android)
            return;
        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var factory = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory");
            var manager = factory.CallStatic<AndroidJavaObject>("create", activity);
            var request = manager.Call<AndroidJavaObject>("requestReviewFlow");
            request.Call<AndroidJavaObject>("addOnCompleteListener", new OnComplete(task =>
            {
                if (!task.Call<bool>("isSuccessful"))
                    return;
                var info = task.Call<AndroidJavaObject>("getResult");
                manager.Call<AndroidJavaObject>("launchReviewFlow", activity, info);
            }));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"In-app review failed: {e.Message}");
        }
#endif
    }

#if UNITY_ANDROID
    /// <summary>com.google.android.gms.tasks.OnCompleteListener in C#.</summary>
    private class OnComplete : AndroidJavaProxy
    {
        private readonly Action<AndroidJavaObject> done;

        public OnComplete(Action<AndroidJavaObject> done) : base("com.google.android.gms.tasks.OnCompleteListener") =>
            this.done = done;

        // Called by Java with the finished Task (only by name, so it must survive code stripping).
        [UnityEngine.Scripting.Preserve]
        public void onComplete(AndroidJavaObject task)
        {
            try
            {
                done(task);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"In-app review failed: {e.Message}");
            }
        }
    }
#endif
}
