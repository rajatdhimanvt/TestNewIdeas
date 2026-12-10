using UnityEngine;

namespace GeometryBoxMaze
{
    public enum HapticStrengthMode
    {
        Off = 0,
        Light = 1,
        Strong = 2
    }

    /// <summary>
    /// Crisp, throttled mobile tactile haptics for Android & iOS without external plugins.
    /// Uses Android's native Vibrator / VibrationEffect (12-55ms micro pulses) with a safe
    /// Handheld.Vibrate fallback reference so Unity merges android.permission.VIBRATE cleanly.
    /// </summary>
    public static class GeometryMazeHaptics
    {
        private const string PREF_HAPTICS_ENABLED = "GeometryMaze_HapticsEnabled";
        private const string PREF_HAPTIC_STRENGTH = "GeometryMaze_HapticStrength";
        private static float lastHapticTime = -10f;

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool androidInitTried;
        private static bool androidHasVibrator;
        private static int androidSdkInt;
        private static AndroidJavaObject androidVibrator;
        private static AndroidJavaClass vibrationEffectClass;
#endif

        public static HapticStrengthMode Strength
        {
            get
            {
                if (!PlayerPrefs.HasKey(PREF_HAPTIC_STRENGTH))
                {
                    bool legacyOn = PlayerPrefs.GetInt(PREF_HAPTICS_ENABLED, 1) == 1;
                    return legacyOn ? HapticStrengthMode.Strong : HapticStrengthMode.Off;
                }
                return (HapticStrengthMode)Mathf.Clamp(PlayerPrefs.GetInt(PREF_HAPTIC_STRENGTH, (int)HapticStrengthMode.Strong), 0, 2);
            }
            set
            {
                int clamped = Mathf.Clamp((int)value, 0, 2);
                PlayerPrefs.SetInt(PREF_HAPTIC_STRENGTH, clamped);
                PlayerPrefs.SetInt(PREF_HAPTICS_ENABLED, clamped > 0 ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool IsEnabled
        {
            get => Strength != HapticStrengthMode.Off;
            set => Strength = value ? HapticStrengthMode.Strong : HapticStrengthMode.Off;
        }

        public static void CycleStrength()
        {
            switch (Strength)
            {
                case HapticStrengthMode.Strong: Strength = HapticStrengthMode.Light; break;
                case HapticStrengthMode.Light: Strength = HapticStrengthMode.Off; break;
                default: Strength = HapticStrengthMode.Strong; break;
            }
        }

        public static string GetStrengthLabel()
        {
            switch (Strength)
            {
                case HapticStrengthMode.Light: return "LIGHT";
                case HapticStrengthMode.Off: return "OFF";
                default: return "STRONG";
            }
        }

        public static void TriggerLightImpact()
        {
            TriggerPulse(12, 75, 0.065f, allowFallback: false);
        }

        public static void TriggerMediumImpact()
        {
            TriggerPulse(22, 145, 0.085f, allowFallback: true);
        }

        public static void TriggerSuccess()
        {
            TriggerPulse(34, 185, 0.05f, allowFallback: true);
        }

        public static void TriggerFailure()
        {
            TriggerPulse(52, 220, 0.10f, allowFallback: true);
        }

        private static void TriggerPulse(long durationMs, int amplitude, float minCooldownSec, bool allowFallback)
        {
            HapticStrengthMode mode = Strength;
            if (mode == HapticStrengthMode.Off || !Application.isMobilePlatform) return;

            float scale = mode == HapticStrengthMode.Light ? 0.55f : 1.0f;
            long scaledMs = (long)Mathf.Max(8, Mathf.RoundToInt(durationMs * scale));
            int scaledAmp = Mathf.Clamp(Mathf.RoundToInt(amplitude * scale), 15, 255);

            float now = Time.unscaledTime;
            if (now - lastHapticTime < minCooldownSec) return;
            lastHapticTime = now;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (TryAndroidVibrate(scaledMs, scaledAmp)) return;
            if (allowFallback)
            {
                Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            if (allowFallback)
            {
                Handheld.Vibrate();
            }
#else
            if (allowFallback && false)
            {
                // Intentionally retained so Unity AndroidManifest merger preserves VIBRATE permission.
                Handheld.Vibrate();
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool TryAndroidVibrate(long durationMs, int amplitude)
        {
            try
            {
                if (!androidInitTried)
                {
                    androidInitTried = true;
                    using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        androidSdkInt = version.GetStatic<int>("SDK_INT");
                    }
                    using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        if (activity != null)
                        {
                            androidVibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                            if (androidVibrator != null)
                            {
                                androidHasVibrator = androidVibrator.Call<bool>("hasVibrator");
                            }
                        }
                    }
                    if (androidSdkInt >= 26)
                    {
                        vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                    }
                }

                if (!androidHasVibrator || androidVibrator == null) return false;

                if (androidSdkInt >= 26 && vibrationEffectClass != null)
                {
                    int clampedAmp = Mathf.Clamp(amplitude, 1, 255);
                    using (AndroidJavaObject effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", durationMs, clampedAmp))
                    {
                        androidVibrator.Call("vibrate", effect);
                    }
                    return true;
                }

                androidVibrator.Call("vibrate", durationMs);
                return true;
            }
            catch
            {
                return false;
            }
        }
#endif
    }
}
