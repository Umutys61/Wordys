using UnityEngine;

/// <summary>Vibration feedback; does nothing when haptics are turned off in settings.</summary>
public static class Haptics
{
    /// <summary>Tiny tick (invalid word). Unity's built-in API has no light vibration, so this is a no-op for now.</summary>
    public static void Light()
    {
    }

    /// <summary>Short vibration for a solved word.</summary>
    public static void Success()
    {
        if (!GameSettings.Haptics)
            return;
#if UNITY_ANDROID || UNITY_IOS
        Handheld.Vibrate();
#endif
    }
}
