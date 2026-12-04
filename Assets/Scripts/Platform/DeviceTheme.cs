using UnityEngine;

/// <summary>Whether the phone is in light mode; null where that cannot be asked (editor, desktop).</summary>
public static class DeviceTheme
{
    public static bool? IsLight
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var resources = activity.Call<AndroidJavaObject>("getResources");
                using var configuration = resources.Call<AndroidJavaObject>("getConfiguration");
                // Configuration.UI_MODE_NIGHT_MASK = 0x30, NIGHT_NO = 0x10, NIGHT_YES = 0x20.
                int night = configuration.Get<int>("uiMode") & 0x30;
                return night == 0x10 ? true : night == 0x20 ? false : (bool?)null;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Could not read the phone's light/dark mode: " + e.Message);
            }
#endif
            return null;
        }
    }
}
