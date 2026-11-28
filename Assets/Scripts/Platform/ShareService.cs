using UnityEngine;

/// <summary>Share text with other apps: Android share sheet; elsewhere copy to the clipboard.</summary>
public static class ShareService
{
    public static void ShareText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return;

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var intentClass = new AndroidJavaClass("android.content.Intent"))
            using (var intent = new AndroidJavaObject("android.content.Intent"))
            {
                intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
                intent.Call<AndroidJavaObject>("setType", "text/plain");
                intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text);

                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Wordys"))
                {
                    activity.Call("startActivity", chooser);
                }
            }
            return;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Share sheet failed, copying instead: {e.Message}");
        }
#endif
        GUIUtility.systemCopyBuffer = text;
        Effects.Toast(L.Get("copied"));
    }
}
