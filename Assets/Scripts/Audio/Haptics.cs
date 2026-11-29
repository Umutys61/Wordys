using System;
using UnityEngine;

/// <summary>
/// Vibration feedback; does nothing when haptics are turned off in settings. On Android it uses the
/// system's short predefined effects (tick, click, double click) so taps feel crisp instead of the
/// long buzz of Handheld.Vibrate, which stays only as the last fallback.
/// </summary>
public static class Haptics
{
    // android.os.VibrationEffect predefined ids
    private const int EffectClick = 0;
    private const int EffectDoubleClick = 1;
    private const int EffectTick = 2;

    /// <summary>Barely-there tick: typing a letter, deleting.</summary>
    public static void Tick() => Predefined(EffectTick, 8, 40);

    /// <summary>Firm click: a letter turns out to be in the right place.</summary>
    public static void Click() => Predefined(EffectClick, 15, 90);

    /// <summary>Double tap: invalid or repeated word.</summary>
    public static void Light() => Predefined(EffectDoubleClick, 30, 80);

    /// <summary>Short celebratory pattern for a solved word or an opened chest.</summary>
    public static void Success() =>
        Waveform(new long[] { 0, 35, 70, 35, 70, 80 }, new[] { 0, 120, 0, 160, 0, 255 });

#if UNITY_ANDROID
    private static AndroidJavaObject vibrator;
    private static int sdk;
    private static bool unavailable;

    private static AndroidJavaObject Vibrator
    {
        get
        {
            if (vibrator != null || unavailable)
                return vibrator;
            try
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                sdk = version.GetStatic<int>("SDK_INT");
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                unavailable = vibrator == null || !vibrator.Call<bool>("hasVibrator");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Vibrator unavailable: {e.Message}");
                unavailable = true;
            }
            return unavailable ? null : vibrator;
        }
    }
#endif

    private static bool Enabled => GameSettings.Haptics && Application.platform == RuntimePlatform.Android;

    private static void Predefined(int effect, long fallbackMs, int amplitude)
    {
        if (!Enabled)
            return;
#if UNITY_ANDROID
        var v = Vibrator;
        if (v == null)
            return;
        try
        {
            using var effects = new AndroidJavaClass("android.os.VibrationEffect");
            if (sdk >= 29)
            {
                using var e = effects.CallStatic<AndroidJavaObject>("createPredefined", effect);
                v.Call("vibrate", e);
            }
            else if (sdk >= 26)
            {
                using var e = effects.CallStatic<AndroidJavaObject>("createOneShot", fallbackMs, amplitude);
                v.Call("vibrate", e);
            }
            else
            {
                v.Call("vibrate", fallbackMs);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Haptic failed: {e.Message}");
        }
#endif
    }

    private static void Waveform(long[] timings, int[] amplitudes)
    {
        if (!Enabled)
            return;
#if UNITY_ANDROID
        var v = Vibrator;
        if (v == null)
            return;
        try
        {
            if (sdk >= 26)
            {
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                bool amplitudeControl = v.Call<bool>("hasAmplitudeControl");
                using var e = amplitudeControl
                    ? effects.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1)
                    : effects.CallStatic<AndroidJavaObject>("createWaveform", timings, -1);
                v.Call("vibrate", e);
            }
            else
            {
                v.Call("vibrate", timings, -1);
            }
        }
        catch (Exception)
        {
            // Older or unusual devices: the plain buzz (also keeps the VIBRATE permission in the manifest).
            Handheld.Vibrate();
        }
#endif
    }
}
