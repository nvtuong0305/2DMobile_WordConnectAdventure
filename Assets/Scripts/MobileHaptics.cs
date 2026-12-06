using UnityEngine;

/// <summary>
/// Cross-platform lightweight tactile feedback for mobile word-connect controls.
/// Honors user preference stored in PlayerPrefs ("HapticsEnabled", default 1).
/// </summary>
public static class MobileHaptics
{
    public const string KeyHapticsEnabled = "HapticsEnabled";

    public static bool IsEnabled => PlayerPrefs.GetInt(KeyHapticsEnabled, 1) == 1;

    public static void SetEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(KeyHapticsEnabled, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static bool Toggle()
    {
        bool next = !IsEnabled;
        SetEnabled(next);
        if (next) LightTick();
        return next;
    }

    public static void LightTick()
    {
        if (!IsEnabled) return;
        VibrateMs(14L);
    }

    public static void SuccessPulse()
    {
        if (!IsEnabled) return;
        VibrateMs(32L);
    }

    public static void ErrorBuzz()
    {
        if (!IsEnabled) return;
        VibrateMs(48L);
    }

    private static void VibrateMs(long milliseconds)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (activity == null) return;
                using (AndroidJavaObject vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
                    using (AndroidJavaClass buildVersion = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdk = buildVersion.GetStatic<int>("SDK_INT");
                        if (sdk >= 26)
                        {
                            using (AndroidJavaClass effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                            using (AndroidJavaObject effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1))
                            {
                                vibrator.Call("vibrate", effect);
                            }
                        }
                        else
                        {
                            vibrator.Call("vibrate", milliseconds);
                        }
                    }
                }
            }
        }
        catch
        {
            // Safe no-op on emulators or devices without VIBRATE permission
        }
#endif
    }
}
