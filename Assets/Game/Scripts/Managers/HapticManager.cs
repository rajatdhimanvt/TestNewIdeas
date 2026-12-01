using UnityEngine;

public enum HapticType
{
    Light = 0,
    Medium = 1,
    Heavy = 2
}

/// <summary>
/// Cross-platform Haptic Vibration Manager supporting distinct Light, Medium, and Heavy feedback
/// for ball drops, small merges, big merges, boss hits, and UI interactions.
/// </summary>
public class HapticManager : Singleton<HapticManager>
{
    private const string PREF_HAPTICS_ENABLED = "Settings_HapticsEnabled";

    [SerializeField] private bool hapticsEnabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;
    private static AndroidJavaClass vibrationEffectClass;
    private static int androidSdkInt = -1;
#endif

    public bool IsEnabled => hapticsEnabled;

    protected override void Awake()
    {
        base.Awake();
        hapticsEnabled = PlayerPrefs.GetInt(PREF_HAPTICS_ENABLED, 1) == 1;
        if (DependencyManager.HasInstance)
        {
            DependencyManager.Instance.Register(this);
        }
    }

    private void OnEnable()
    {
        GameEvents.OnBallDropped += HandleBallDropped;
        GameEvents.OnBallsMerged += HandleBallsMerged;
        GameEvents.OnBlockDestroyed += HandleBlockDestroyed;
        GameEvents.OnLevelCompleted += HandleLevelCompleted;
    }

    private void OnDisable()
    {
        GameEvents.OnBallDropped -= HandleBallDropped;
        GameEvents.OnBallsMerged -= HandleBallsMerged;
        GameEvents.OnBlockDestroyed -= HandleBlockDestroyed;
        GameEvents.OnLevelCompleted -= HandleLevelCompleted;
    }

    public static HapticManager EnsureInstance()
    {
        if (HasInstance) return Instance;
        HapticManager existing = FindAnyObjectByType<HapticManager>();
        if (existing != null) return existing;
        GameObject obj = new GameObject("HapticManager");
        DontDestroyOnLoad(obj);
        return obj.AddComponent<HapticManager>();
    }

    public void SetEnabled(bool enabled)
    {
        hapticsEnabled = enabled;
        PlayerPrefs.SetInt(PREF_HAPTICS_ENABLED, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (enabled)
        {
            TriggerHaptic(HapticType.Light);
        }
    }

    public void TriggerHaptic(HapticType type)
    {
        if (!hapticsEnabled) return;

#if UNITY_ANDROID && !UNITY_EDITOR
        TriggerAndroidHaptic(type);
#elif UNITY_IOS && !UNITY_EDITOR
        if (type != HapticType.Light)
        {
            Handheld.Vibrate();
        }
#endif
    }

    public static void Play(HapticType type)
    {
        EnsureInstance().TriggerHaptic(type);
    }

    private void HandleBallDropped() => TriggerHaptic(HapticType.Light);

    private void HandleBallsMerged(Vector3 _, float __, int mergedTier)
    {
        TriggerHaptic(mergedTier >= 3 ? HapticType.Heavy : HapticType.Medium);
    }

    private void HandleBlockDestroyed(DestructibleBlock block)
    {
        bool isBig = block != null && (block.BehaviorType == BlockBehaviorType.BossMonster ||
                                      block.BehaviorType == BlockBehaviorType.ExplosiveBomb);
        TriggerHaptic(isBig ? HapticType.Heavy : HapticType.Medium);
    }

    private void HandleLevelCompleted(int _, bool isSuccess)
    {
        TriggerHaptic(isSuccess ? HapticType.Heavy : HapticType.Medium);
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static void EnsureAndroidVibrator()
    {
        if (vibrator != null) return;
        try
        {
            using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                androidSdkInt = version.GetStatic<int>("SDK_INT");
            }
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity != null)
                {
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
            }
            if (androidSdkInt >= 26)
            {
                vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
            }
        }
        catch
        {
            vibrator = null;
        }
    }

    private static void TriggerAndroidHaptic(HapticType type)
    {
        EnsureAndroidVibrator();
        if (vibrator == null) return;

        long ms;
        int amp;
        switch (type)
        {
            case HapticType.Heavy:
                ms = 56;
                amp = 235;
                break;
            case HapticType.Medium:
                ms = 32;
                amp = 150;
                break;
            case HapticType.Light:
            default:
                ms = 16;
                amp = 75;
                break;
        }

        try
        {
            if (androidSdkInt >= 26 && vibrationEffectClass != null)
            {
                AndroidJavaObject effect = vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amp);
                vibrator.Call("vibrate", effect);
            }
            else
            {
                vibrator.Call("vibrate", ms);
            }
        }
        catch
        {
            // Ignore devices without vibrator hardware or permission
        }
    }
#endif
}
