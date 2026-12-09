using System;
using System.Collections;
using GameAdsBridge;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum AdPlacement
{
    GameOverRevive = 0,
    LevelWinDoubleCoins = 1,
    DailyExtraSpin = 2,
    HudFreeCoins = 3,
    LevelCompleteInterstitial = 4,
    ReplayInterstitial = 5,
    MenuBanner = 6,
    ShopCosmeticTrial = 7
}

public enum AdEnvironmentMode
{
    TestAds = 0,
    LiveAds = 1
}

public enum AdLoadStatus
{
    NotLoaded = 0,
    Loading = 1,
    Loaded = 2,
    Failed = 3
}

/// <summary>
/// Plug-and-play SDK adapter interface (implement for AdMob, Unity Ads, LevelPlay, or AppLovin MAX
/// and pass to AdsManager.Instance.RegisterProvider(...) at startup).
/// </summary>
public interface IAdProvider
{
    bool IsInitialized { get; }
    void Initialize(string appId, bool isLiveMode, Action<bool> onInitialized);
    void LoadRewarded(string unitId, Action<bool> onLoaded);
    void LoadInterstitial(string unitId, Action<bool> onLoaded);
    void LoadBanner(string unitId, Action<bool> onLoaded);
    bool IsRewardedReady(AdPlacement placement);
    bool IsInterstitialReady(AdPlacement placement);
    void ShowRewarded(AdPlacement placement, Action onRewarded, Action onClosedOrFailed);
    void ShowInterstitial(AdPlacement placement, Action onClosed);
    void SetBannerVisible(bool visible);
}

/// <summary>
/// Centralized Ads Manager placed in the scene under [Managers].
/// Supports Live vs Test Ad Mode switching, serialized Live & Test Ad Unit IDs (Android & iOS),
/// explicit Load / Loaded / Failed state tracking, frequency-capped Interstitials, and simulated test UI.
/// </summary>
public class AdsManager : Singleton<AdsManager>
{
    private const string PREF_ADS_REMOVED = "Ads_Removed";
    private const string PREF_ADS_LIVE_MODE = "Ads_LiveMode";

    public static event Action OnAdsStateChanged;

    [Header("Ad Mode Switch (Live vs Test)")]
    [SerializeField] private AdEnvironmentMode adMode = AdEnvironmentMode.TestAds;
    [Tooltip("If true, persists runtime mode toggles from SettingsPanel across sessions.")]
    [SerializeField] private bool syncModeWithPlayerPrefs = true;

    [Header("Master & Playback Controls")]
    [SerializeField] private bool adsEnabled = true;
    [SerializeField] private bool autoPreloadOnStart = true;
    [SerializeField] private bool useSimulatedOverlayWhenNoSdk = true;
    [SerializeField] private float simulatedLoadDelay = 0.65f;
    [SerializeField] private float simulatedRewardedDuration = 2.5f;
    [SerializeField] private float simulatedInterstitialDuration = 1.5f;

    [Header("Live Ad IDs (Enter Your Real Production IDs Here)")]
    [SerializeField] private string androidLiveAppId = "";
    [SerializeField] private string androidLiveBannerId = "";
    [SerializeField] private string androidLiveInterstitialId = "";
    [SerializeField] private string androidLiveRewardedId = "";
    [Space(6)]
    [SerializeField] private string iosLiveAppId = "";
    [SerializeField] private string iosLiveBannerId = "";
    [SerializeField] private string iosLiveInterstitialId = "";
    [SerializeField] private string iosLiveRewardedId = "";

    [Header("Test Ad IDs (Official Safe Test Unit IDs)")]
    [SerializeField] private string androidTestAppId = "ca-app-pub-3940256099942544~3347511713";
    [SerializeField] private string androidTestBannerId = "ca-app-pub-3940256099942544/6300978111";
    [SerializeField] private string androidTestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
    [SerializeField] private string androidTestRewardedId = "ca-app-pub-3940256099942544/5224354917";
    [Space(6)]
    [SerializeField] private string iosTestAppId = "ca-app-pub-3940256099942544~1458002511";
    [SerializeField] private string iosTestBannerId = "ca-app-pub-3940256099942544/2934735716";
    [SerializeField] private string iosTestInterstitialId = "ca-app-pub-3940256099942544/4411468910";
    [SerializeField] private string iosTestRewardedId = "ca-app-pub-3940256099942544/1712485313";

    [Header("Interstitial Capping (Fair Player UX)")]
    [Tooltip("Show interstitial after every N transitions (replay or next level).")]
    [SerializeField] private int interstitialEveryNTransitions = 2;
    [Tooltip("Minimum real-time seconds between two interstitial ads.")]
    [SerializeField] private float interstitialCooldownSeconds = 60f;
    [Tooltip("Never show interstitial ads before reaching this level number.")]
    [SerializeField] private int minLevelForInterstitial = 2;

    [Header("Banner Ads")]
    [SerializeField] private bool enableBannerOnMenus = false;

    [Header("Runtime Ad Load Status (Live Readout)")]
    [SerializeField] private AdLoadStatus rewardedLoadStatus = AdLoadStatus.NotLoaded;
    [SerializeField] private AdLoadStatus interstitialLoadStatus = AdLoadStatus.NotLoaded;
    [SerializeField] private AdLoadStatus bannerLoadStatus = AdLoadStatus.NotLoaded;
    [SerializeField] private string lastLoadStatusMessage = "Not Loaded Yet";

    private IAdProvider externalProvider;
    private AdMobAdProvider adMobProvider;
    private int transitionsSinceInterstitial = 0;
    private float lastInterstitialRealtime = -999f;
    private bool isShowingAd = false;

    private Coroutine rewardedLoadRoutine;
    private Coroutine interstitialLoadRoutine;
    private Coroutine bannerLoadRoutine;
    private Coroutine activeSimRoutine;

    // Built-in Simulated Ad Overlay UI
    private Canvas simCanvas;
    private GameObject simModalRoot;
    private GameObject simBannerBar;
    private TMP_Text simTypeLabel;
    private TMP_Text simPlacementLabel;
    private TMP_Text simHintLabel;
    private TMP_Text simTimerLabel;
    private Image simProgressFill;
    private Button simClaimButton;
    private TMP_Text simClaimBtnText;
    private Button simSkipButton;

    public bool AdsEnabled => adsEnabled;
    public AdEnvironmentMode CurrentAdMode => adMode;
    public bool IsLiveAdsMode => adMode == AdEnvironmentMode.LiveAds;
    public bool HasRemovedAds => PlayerPrefs.GetInt(PREF_ADS_REMOVED, 0) == 1;
    public bool IsShowingAd => isShowingAd;

    public AdLoadStatus RewardedLoadStatus => rewardedLoadStatus;
    public AdLoadStatus InterstitialLoadStatus => interstitialLoadStatus;
    public AdLoadStatus BannerLoadStatus => bannerLoadStatus;
    public string LastLoadStatusMessage => lastLoadStatusMessage;
    public int InterstitialsRemainingUntilReady => Mathf.Max(0, interstitialEveryNTransitions - transitionsSinceInterstitial);

    public string ActiveAppId => IsIOS()
        ? (IsLiveAdsMode ? iosLiveAppId : iosTestAppId)
        : (IsLiveAdsMode ? androidLiveAppId : androidTestAppId);

    public string ActiveBannerUnitId => IsIOS()
        ? (IsLiveAdsMode ? iosLiveBannerId : iosTestBannerId)
        : (IsLiveAdsMode ? androidLiveBannerId : androidTestBannerId);

    public string ActiveInterstitialUnitId => IsIOS()
        ? (IsLiveAdsMode ? iosLiveInterstitialId : iosTestInterstitialId)
        : (IsLiveAdsMode ? androidLiveInterstitialId : androidTestInterstitialId);

    public string ActiveRewardedUnitId => IsIOS()
        ? (IsLiveAdsMode ? iosLiveRewardedId : iosTestRewardedId)
        : (IsLiveAdsMode ? androidLiveRewardedId : androidTestRewardedId);

    private bool isHandedOffDuplicate;
    private static bool spawningPersistentHost;

    public static AdsManager EnsureInstance()
    {
        if (HasInstance) return Instance;

        AdsManager existing = FindAnyObjectByType<AdsManager>();
        if (existing != null)
        {
            if (existing.GetComponents<MonoBehaviour>().Length == 1 && existing.transform.parent == null)
            {
                return existing;
            }
        }

        GameObject go = new GameObject("AdsManager");
        DontDestroyOnLoad(go);
        spawningPersistentHost = true;
        AdsManager host = go.AddComponent<AdsManager>();
        spawningPersistentHost = false;
        if (existing != null)
        {
            host.CopyConfigurationFrom(existing);
            host.ApplyPlayerPrefsAdMode();
        }
        return host;
    }

    protected override void Awake()
    {
        if (HasInstance && Instance != this)
        {
            isHandedOffDuplicate = true;
            enabled = false;
            if (DependencyManager.HasInstance)
            {
                DependencyManager.Instance.Register(Instance);
            }
            Destroy(this);
            return;
        }

        // Keep AdsManager alive on its own root GameObject so shared containers like [Managers]
        // stay scene-scoped while AdMob/ads state survives scene transitions cleanly.
        if (!spawningPersistentHost && (transform.parent != null || GetComponents<MonoBehaviour>().Length > 1))
        {
            GameObject persistentGo = new GameObject("AdsManager");
            DontDestroyOnLoad(persistentGo);
            spawningPersistentHost = true;
            AdsManager persistent = persistentGo.AddComponent<AdsManager>();
            spawningPersistentHost = false;
            persistent.CopyConfigurationFrom(this);
            persistent.ApplyPlayerPrefsAdMode();
            if (DependencyManager.HasInstance)
            {
                DependencyManager.Instance.Register(persistent);
            }
            isHandedOffDuplicate = true;
            enabled = false;
            Destroy(this);
            return;
        }

        base.Awake();
        DontDestroyOnLoad(gameObject);

        if (DependencyManager.HasInstance)
        {
            DependencyManager.Instance.Register(this);
        }

        ApplyPlayerPrefsAdMode();
    }

    private void ApplyPlayerPrefsAdMode()
    {
        if (syncModeWithPlayerPrefs && PlayerPrefs.HasKey(PREF_ADS_LIVE_MODE))
        {
            adMode = PlayerPrefs.GetInt(PREF_ADS_LIVE_MODE, 0) == 1
                ? AdEnvironmentMode.LiveAds
                : AdEnvironmentMode.TestAds;
        }
    }

    private void CopyConfigurationFrom(AdsManager source)
    {
        if (source == null || source == this) return;
        adMode = source.adMode;
        syncModeWithPlayerPrefs = source.syncModeWithPlayerPrefs;
        adsEnabled = source.adsEnabled;
        autoPreloadOnStart = source.autoPreloadOnStart;
        useSimulatedOverlayWhenNoSdk = source.useSimulatedOverlayWhenNoSdk;
        simulatedLoadDelay = source.simulatedLoadDelay;
        simulatedRewardedDuration = source.simulatedRewardedDuration;
        simulatedInterstitialDuration = source.simulatedInterstitialDuration;
        androidLiveAppId = source.androidLiveAppId;
        androidLiveBannerId = source.androidLiveBannerId;
        androidLiveInterstitialId = source.androidLiveInterstitialId;
        androidLiveRewardedId = source.androidLiveRewardedId;
        iosLiveAppId = source.iosLiveAppId;
        iosLiveBannerId = source.iosLiveBannerId;
        iosLiveInterstitialId = source.iosLiveInterstitialId;
        iosLiveRewardedId = source.iosLiveRewardedId;
        androidTestAppId = source.androidTestAppId;
        androidTestBannerId = source.androidTestBannerId;
        androidTestInterstitialId = source.androidTestInterstitialId;
        androidTestRewardedId = source.androidTestRewardedId;
        iosTestAppId = source.iosTestAppId;
        iosTestBannerId = source.iosTestBannerId;
        iosTestInterstitialId = source.iosTestInterstitialId;
        iosTestRewardedId = source.iosTestRewardedId;
        interstitialEveryNTransitions = source.interstitialEveryNTransitions;
        interstitialCooldownSeconds = source.interstitialCooldownSeconds;
        minLevelForInterstitial = source.minLevelForInterstitial;
        enableBannerOnMenus = source.enableBannerOnMenus;
    }

    private void Start()
    {
        if (isHandedOffDuplicate) return;

        if (externalProvider == null && AdMobSdkBridge.IsSdkInstalled)
        {
            adMobProvider = new AdMobAdProvider();
            RegisterProvider(adMobProvider);
            return;
        }

        if (autoPreloadOnStart && adsEnabled)
        {
            PreloadAllAds();
        }
    }

    protected override void OnDestroy()
    {
        if (isHandedOffDuplicate) return;

        base.OnDestroy();
        try
        {
            adMobProvider?.Dispose();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AdsManager] AdProvider dispose skipped: {ex.Message}");
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            NotifyStateChanged();
        }
    }

    public void RegisterProvider(IAdProvider provider)
    {
        externalProvider = provider;
        if (externalProvider != null)
        {
            externalProvider.Initialize(ActiveAppId, IsLiveAdsMode, ok =>
            {
                Debug.Log($"[AdsManager] External Ad Provider initialized ({adMode}): {ok}");
                if (ok)
                {
                    PreloadAllAds();
                }
                else
                {
                    lastLoadStatusMessage = "SDK Init Failed";
                    NotifyStateChanged();
                }
            });
        }
    }

    /// <summary>
    /// Switches between Test Ads and Live Production Ads, persists choice, and reloads ad units.
    /// </summary>
    public void SetLiveAdMode(bool liveMode)
    {
        adMode = liveMode ? AdEnvironmentMode.LiveAds : AdEnvironmentMode.TestAds;
        if (syncModeWithPlayerPrefs)
        {
            PlayerPrefs.SetInt(PREF_ADS_LIVE_MODE, liveMode ? 1 : 0);
            PlayerPrefs.Save();
        }

        rewardedLoadStatus = AdLoadStatus.NotLoaded;
        interstitialLoadStatus = AdLoadStatus.NotLoaded;
        bannerLoadStatus = AdLoadStatus.NotLoaded;
        lastLoadStatusMessage = liveMode ? "Switched to LIVE Ads — Loading..." : "Switched to TEST Ads — Loading...";
        NotifyStateChanged();

        if (externalProvider != null)
        {
            externalProvider.Initialize(ActiveAppId, liveMode, ok =>
            {
                if (ok) PreloadAllAds();
            });
        }
        else if (adsEnabled)
        {
            PreloadAllAds();
        }
    }

    public void SetAdsRemoved(bool removed)
    {
        PlayerPrefs.SetInt(PREF_ADS_REMOVED, removed ? 1 : 0);
        PlayerPrefs.Save();
        if (removed)
        {
            SetBannerVisible(false);
        }
        NotifyStateChanged();
    }

    public void PreloadAllAds()
    {
        if (!adsEnabled) return;
        LoadRewardedAd();
        if (!HasRemovedAds)
        {
            LoadInterstitialAd();
            if (enableBannerOnMenus)
            {
                LoadBannerAd();
            }
        }
    }

    public void LoadRewardedAd()
    {
        if (!adsEnabled) return;
        if (rewardedLoadStatus == AdLoadStatus.Loading) return;

        string unitId = ActiveRewardedUnitId;
        if (IsLiveAdsMode && string.IsNullOrWhiteSpace(unitId))
        {
            rewardedLoadStatus = AdLoadStatus.Failed;
            lastLoadStatusMessage = "Rewarded Failed: Live Unit ID missing";
            NotifyStateChanged();
            return;
        }

        rewardedLoadStatus = AdLoadStatus.Loading;
        lastLoadStatusMessage = $"Loading Rewarded ({adMode})...";
        NotifyStateChanged();

        if (externalProvider != null)
        {
            externalProvider.LoadRewarded(unitId, ok =>
            {
                rewardedLoadStatus = ok ? AdLoadStatus.Loaded : AdLoadStatus.Failed;
                lastLoadStatusMessage = ok ? $"Rewarded Loaded ({adMode})" : $"Rewarded Load Failed ({adMode})";
                NotifyStateChanged();
            });
            return;
        }

        if (rewardedLoadRoutine != null) StopCoroutine(rewardedLoadRoutine);
        rewardedLoadRoutine = StartCoroutine(SimulateLoadRoutine(ok =>
        {
            rewardedLoadRoutine = null;
            rewardedLoadStatus = ok ? AdLoadStatus.Loaded : AdLoadStatus.Failed;
            lastLoadStatusMessage = ok ? $"Rewarded Loaded ({adMode})" : "Simulated Load Disabled";
            NotifyStateChanged();
        }));
    }

    public void LoadInterstitialAd()
    {
        if (!adsEnabled || HasRemovedAds) return;
        if (interstitialLoadStatus == AdLoadStatus.Loading) return;

        string unitId = ActiveInterstitialUnitId;
        if (IsLiveAdsMode && string.IsNullOrWhiteSpace(unitId))
        {
            interstitialLoadStatus = AdLoadStatus.Failed;
            lastLoadStatusMessage = "Interstitial Failed: Live Unit ID missing";
            NotifyStateChanged();
            return;
        }

        interstitialLoadStatus = AdLoadStatus.Loading;
        NotifyStateChanged();

        if (externalProvider != null)
        {
            externalProvider.LoadInterstitial(unitId, ok =>
            {
                interstitialLoadStatus = ok ? AdLoadStatus.Loaded : AdLoadStatus.Failed;
                lastLoadStatusMessage = ok ? $"Interstitial Loaded ({adMode})" : $"Interstitial Failed ({adMode})";
                NotifyStateChanged();
            });
            return;
        }

        if (interstitialLoadRoutine != null) StopCoroutine(interstitialLoadRoutine);
        interstitialLoadRoutine = StartCoroutine(SimulateLoadRoutine(ok =>
        {
            interstitialLoadRoutine = null;
            interstitialLoadStatus = ok ? AdLoadStatus.Loaded : AdLoadStatus.Failed;
            lastLoadStatusMessage = ok ? $"All Ads Loaded ({adMode})" : "Simulated Load Disabled";
            NotifyStateChanged();
        }));
    }

    public void LoadBannerAd()
    {
        if (!adsEnabled || HasRemovedAds) return;
        if (bannerLoadStatus == AdLoadStatus.Loading) return;

        string unitId = ActiveBannerUnitId;
        if (IsLiveAdsMode && string.IsNullOrWhiteSpace(unitId))
        {
            bannerLoadStatus = AdLoadStatus.Failed;
            NotifyStateChanged();
            return;
        }

        bannerLoadStatus = AdLoadStatus.Loading;
        NotifyStateChanged();

        if (externalProvider != null)
        {
            externalProvider.LoadBanner(unitId, ok =>
            {
                bannerLoadStatus = ok ? AdLoadStatus.Loaded : AdLoadStatus.Failed;
                NotifyStateChanged();
            });
            return;
        }

        if (bannerLoadRoutine != null) StopCoroutine(bannerLoadRoutine);
        bannerLoadRoutine = StartCoroutine(SimulateLoadRoutine(ok =>
        {
            bannerLoadRoutine = null;
            bannerLoadStatus = ok ? AdLoadStatus.Loaded : AdLoadStatus.Failed;
            NotifyStateChanged();
        }));
    }

    private IEnumerator SimulateLoadRoutine(Action<bool> callback)
    {
        yield return new WaitForSecondsRealtime(Mathf.Clamp(simulatedLoadDelay, 0.1f, 3f));
        callback?.Invoke(useSimulatedOverlayWhenNoSdk);
    }

    public bool IsRewardedReady(AdPlacement placement)
    {
        if (!adsEnabled) return false;
        if (externalProvider != null)
        {
            return rewardedLoadStatus == AdLoadStatus.Loaded && externalProvider.IsRewardedReady(placement);
        }
        return useSimulatedOverlayWhenNoSdk && rewardedLoadStatus == AdLoadStatus.Loaded;
    }

    public bool IsInterstitialReady(AdPlacement placement)
    {
        if (!adsEnabled || HasRemovedAds) return false;
        if (externalProvider != null)
        {
            return interstitialLoadStatus == AdLoadStatus.Loaded && externalProvider.IsInterstitialReady(placement);
        }
        return useSimulatedOverlayWhenNoSdk && interstitialLoadStatus == AdLoadStatus.Loaded;
    }

    /// <summary>
    /// Displays an optional Rewarded Ad if loaded. If not loaded yet, starts loading and notifies cleanly.
    /// </summary>
    public void ShowRewarded(AdPlacement placement, Action onRewarded, Action onClosedOrSkipped = null)
    {
        if (!adsEnabled || isShowingAd)
        {
            onClosedOrSkipped?.Invoke();
            return;
        }

        if (!IsRewardedReady(placement))
        {
            string msg = IsLiveAdsMode && string.IsNullOrWhiteSpace(ActiveRewardedUnitId)
                ? "Live Rewarded Ad ID is empty in AdsManager!"
                : "Rewarded Ad is loading, please try again in a second!";
            GameEvents.OnShowToast?.Invoke(msg);
            if (rewardedLoadStatus != AdLoadStatus.Loading)
            {
                LoadRewardedAd();
            }
            onClosedOrSkipped?.Invoke();
            return;
        }

        if (externalProvider != null)
        {
            isShowingAd = true;
            float prevScale = Time.timeScale;
            Time.timeScale = 0f;

            externalProvider.ShowRewarded(
                placement,
                onRewarded: () =>
                {
                    Time.timeScale = prevScale;
                    isShowingAd = false;
                    rewardedLoadStatus = AdLoadStatus.NotLoaded;
                    LoadRewardedAd();
                    onRewarded?.Invoke();
                },
                onClosedOrFailed: () =>
                {
                    Time.timeScale = prevScale;
                    isShowingAd = false;
                    rewardedLoadStatus = AdLoadStatus.NotLoaded;
                    LoadRewardedAd();
                    onClosedOrSkipped?.Invoke();
                });
            return;
        }

        if (useSimulatedOverlayWhenNoSdk)
        {
            StartSimulatedAd(isRewarded: true, placement, onRewarded, onClosedOrSkipped);
        }
        else
        {
            GameEvents.OnShowToast?.Invoke("Ad SDK not connected yet.");
            onClosedOrSkipped?.Invoke();
        }
    }

    /// <summary>
    /// Attempts to show a loaded Interstitial Ad at natural transitions, honoring capping & Remove-Ads.
    /// </summary>
    public void TryShowInterstitial(AdPlacement placement, Action onComplete)
    {
        if (!adsEnabled || HasRemovedAds || isShowingAd)
        {
            onComplete?.Invoke();
            return;
        }

        int currentLvl = PlayerPrefs.GetInt("GeometryMaze_UnlockedCount", 1);
        if (GameplayController.HasInstance && GameplayController.Instance.ActiveLevelData != null)
        {
            currentLvl = Mathf.Max(currentLvl, GameplayController.Instance.ActiveLevelData.levelNumber);
        }
        if (currentLvl < minLevelForInterstitial)
        {
            onComplete?.Invoke();
            return;
        }

        transitionsSinceInterstitial++;
        float elapsedSinceLast = Time.realtimeSinceStartup - lastInterstitialRealtime;
        if (transitionsSinceInterstitial < Mathf.Max(1, interstitialEveryNTransitions) || elapsedSinceLast < interstitialCooldownSeconds)
        {
            onComplete?.Invoke();
            return;
        }

        if (!IsInterstitialReady(placement))
        {
            if (interstitialLoadStatus != AdLoadStatus.Loading)
            {
                LoadInterstitialAd();
            }
            onComplete?.Invoke();
            return;
        }

        transitionsSinceInterstitial = 0;
        lastInterstitialRealtime = Time.realtimeSinceStartup;

        if (externalProvider != null)
        {
            isShowingAd = true;
            float prevScale = Time.timeScale;
            Time.timeScale = 0f;

            externalProvider.ShowInterstitial(placement, () =>
            {
                Time.timeScale = prevScale;
                isShowingAd = false;
                interstitialLoadStatus = AdLoadStatus.NotLoaded;
                LoadInterstitialAd();
                onComplete?.Invoke();
            });
            return;
        }

        if (useSimulatedOverlayWhenNoSdk)
        {
            StartSimulatedAd(isRewarded: false, placement, onComplete, onComplete);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    public void SetBannerVisible(bool visible)
    {
        bool shouldShow = visible && adsEnabled && enableBannerOnMenus && !HasRemovedAds;

        if (shouldShow && bannerLoadStatus == AdLoadStatus.NotLoaded)
        {
            LoadBannerAd();
        }

        if (externalProvider != null)
        {
            externalProvider.SetBannerVisible(shouldShow);
            return;
        }

        if (simBannerBar != null || shouldShow)
        {
            EnsureSimulatedOverlayUI();
            if (simBannerBar != null)
            {
                simBannerBar.SetActive(shouldShow);
            }
        }
    }

    private void StartSimulatedAd(bool isRewarded, AdPlacement placement, Action onSuccess, Action onCancel)
    {
        EnsureSimulatedOverlayUI();
        if (activeSimRoutine != null)
        {
            StopCoroutine(activeSimRoutine);
        }
        activeSimRoutine = StartCoroutine(SimulatedAdRoutine(isRewarded, placement, onSuccess, onCancel));
    }

    private IEnumerator SimulatedAdRoutine(bool isRewarded, AdPlacement placement, Action onSuccess, Action onCancel)
    {
        isShowingAd = true;
        float prevTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        simModalRoot.SetActive(true);
        simCanvas.transform.SetAsLastSibling();

        if (simTypeLabel != null)
        {
            string modeTag = IsLiveAdsMode ? "[LIVE ID]" : "[TEST ID]";
            simTypeLabel.text = isRewarded ? $"REWARDED AD {modeTag}" : $"INTERSTITIAL AD {modeTag}";
            simTypeLabel.color = isRewarded ? new Color(1f, 0.86f, 0.25f) : new Color(0.45f, 0.88f, 1f);
        }

        if (simPlacementLabel != null)
        {
            simPlacementLabel.text = $"Placement: {FormatPlacementName(placement)}";
        }

        if (simHintLabel != null)
        {
            string activeUnit = isRewarded ? ActiveRewardedUnitId : ActiveInterstitialUnitId;
            simHintLabel.text = $"Mode: {adMode}  •  Unit ID: {(string.IsNullOrEmpty(activeUnit) ? "(Empty)" : activeUnit)}";
        }

        bool userClickedAction = false;
        bool userGrantedReward = false;

        if (simClaimButton != null)
        {
            simClaimButton.onClick.RemoveAllListeners();
            simClaimButton.interactable = false;
            simClaimButton.onClick.AddListener(() =>
            {
                userClickedAction = true;
                userGrantedReward = true;
            });
        }

        if (simSkipButton != null)
        {
            simSkipButton.onClick.RemoveAllListeners();
            simSkipButton.gameObject.SetActive(isRewarded);
            simSkipButton.onClick.AddListener(() =>
            {
                userClickedAction = true;
                userGrantedReward = false;
            });
        }

        float totalDuration = isRewarded ? Mathf.Max(0.8f, simulatedRewardedDuration) : Mathf.Max(0.5f, simulatedInterstitialDuration);
        float elapsed = 0f;

        while (elapsed < totalDuration && !userClickedAction)
        {
            elapsed += Time.unscaledDeltaTime;
            float frac = Mathf.Clamp01(elapsed / totalDuration);
            float remaining = Mathf.Max(0f, totalDuration - elapsed);

            if (simProgressFill != null) simProgressFill.fillAmount = frac;
            if (simTimerLabel != null) simTimerLabel.text = $"Please wait {remaining:0.0}s...";
            if (simClaimBtnText != null) simClaimBtnText.text = isRewarded ? $"WAIT {remaining:0.0}s" : $"CLOSING {remaining:0.0}s";

            yield return null;
        }

        if (!userClickedAction)
        {
            if (simProgressFill != null) simProgressFill.fillAmount = 1f;
            if (simTimerLabel != null) simTimerLabel.text = isRewarded ? "Reward Unlocked!" : "Ad Finished";
            if (simClaimButton != null) simClaimButton.interactable = true;
            if (simClaimBtnText != null) simClaimBtnText.text = isRewarded ? "CLAIM REWARD" : "CONTINUE";

            if (!isRewarded)
            {
                float grace = 0.45f;
                while (grace > 0f && !userClickedAction)
                {
                    grace -= Time.unscaledDeltaTime;
                    yield return null;
                }
                userGrantedReward = true;
                userClickedAction = true;
            }
            else
            {
                while (!userClickedAction)
                {
                    yield return null;
                }
            }
        }

        simModalRoot.SetActive(false);
        Time.timeScale = prevTimeScale;
        isShowingAd = false;
        activeSimRoutine = null;

        // Mark shown unit consumed and auto-preload next one
        if (isRewarded)
        {
            rewardedLoadStatus = AdLoadStatus.NotLoaded;
            LoadRewardedAd();
        }
        else
        {
            interstitialLoadStatus = AdLoadStatus.NotLoaded;
            LoadInterstitialAd();
        }

        GameEvents.OnPlaySFX?.Invoke("Click");

        if (userGrantedReward)
        {
            onSuccess?.Invoke();
        }
        else
        {
            GameEvents.OnShowToast?.Invoke("Ad skipped — reward not granted.");
            onCancel?.Invoke();
        }
    }

    private void EnsureSimulatedOverlayUI()
    {
        if (simCanvas != null) return;

        GameObject canvasObj = new GameObject("AdsSimulatedOverlayCanvas");
        canvasObj.transform.SetParent(transform, false);
        simCanvas = canvasObj.AddComponent<Canvas>();
        simCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        simCanvas.sortingOrder = 500;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        simModalRoot = new GameObject("SimulatedAdModal");
        simModalRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform rootRt = simModalRoot.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        Image dim = simModalRoot.AddComponent<Image>();
        dim.color = new Color(0.02f, 0.03f, 0.07f, 0.94f);

        GameObject card = new GameObject("AdCard");
        card.transform.SetParent(simModalRoot.transform, false);
        RectTransform crt = card.AddComponent<RectTransform>();
        crt.anchoredPosition = Vector2.zero;
        crt.sizeDelta = new Vector2(840f, 640f);
        Image cardImg = card.AddComponent<Image>();
        cardImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        cardImg.type = Image.Type.Sliced;
        cardImg.color = new Color(0.10f, 0.13f, 0.24f, 1f);
        Outline cOut = card.AddComponent<Outline>();
        cOut.effectColor = new Color(1f, 0.78f, 0.22f, 0.85f);
        cOut.effectDistance = new Vector2(3f, -3f);

        simTypeLabel = CreateSimText(card.transform, "AdType", "REWARDED AD PREVIEW", 38f, new Color(1f, 0.86f, 0.25f), new Vector2(0f, 220f), new Vector2(780f, 64f));
        simPlacementLabel = CreateSimText(card.transform, "Placement", "Placement", 26f, new Color(0.80f, 0.90f, 1f), new Vector2(0f, 148f), new Vector2(760f, 44f));
        simHintLabel = CreateSimText(card.transform, "Hint", "Mode: TestAds", 20f, new Color(0.65f, 0.76f, 0.92f), new Vector2(0f, 76f), new Vector2(760f, 68f));

        GameObject track = new GameObject("ProgressTrack");
        track.transform.SetParent(card.transform, false);
        RectTransform trt = track.AddComponent<RectTransform>();
        trt.anchoredPosition = new Vector2(0f, -12f);
        trt.sizeDelta = new Vector2(660f, 32f);
        Image trackImg = track.AddComponent<Image>();
        trackImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        trackImg.type = Image.Type.Sliced;
        trackImg.color = new Color(0.04f, 0.06f, 0.12f, 1f);

        GameObject fill = new GameObject("ProgressFill");
        fill.transform.SetParent(track.transform, false);
        RectTransform frt = fill.AddComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(3f, 3f);
        frt.offsetMax = new Vector2(-3f, -3f);
        simProgressFill = fill.AddComponent<Image>();
        simProgressFill.sprite = BallMergeUITheme.GetWhiteSprite();
        simProgressFill.type = Image.Type.Filled;
        simProgressFill.fillMethod = Image.FillMethod.Horizontal;
        simProgressFill.color = new Color(0.24f, 0.88f, 0.46f, 1f);

        simTimerLabel = CreateSimText(card.transform, "Timer", "Please wait...", 24f, Color.white, new Vector2(0f, -66f), new Vector2(660f, 40f));
        simClaimButton = CreateSimButton(card.transform, "ClaimBtn", "WAIT...", new Color(0.18f, 0.78f, 0.42f, 1f), new Vector2(0f, -154f), new Vector2(420f, 88f), out simClaimBtnText);
        simSkipButton = CreateSimButton(card.transform, "SkipBtn", "SKIP (NO REWARD)", new Color(0.45f, 0.22f, 0.28f, 1f), new Vector2(0f, -248f), new Vector2(340f, 60f), out _);

        simModalRoot.SetActive(false);

        simBannerBar = new GameObject("SimulatedBannerBar");
        simBannerBar.transform.SetParent(canvasObj.transform, false);
        RectTransform brt = simBannerBar.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 0f);
        brt.anchorMax = new Vector2(1f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.anchoredPosition = Vector2.zero;
        brt.sizeDelta = new Vector2(0f, 92f);
        Image bImg = simBannerBar.AddComponent<Image>();
        bImg.color = new Color(0.08f, 0.10f, 0.18f, 0.94f);
        CreateSimText(simBannerBar.transform, "BannerTxt", "BANNER AD SLOT (320x50)", 22f, new Color(0.76f, 0.86f, 1f), Vector2.zero, new Vector2(880f, 50f));
        simBannerBar.SetActive(false);
    }

    private static bool IsIOS()
    {
        return Application.platform == RuntimePlatform.IPhonePlayer;
    }

    private static void NotifyStateChanged()
    {
        OnAdsStateChanged?.Invoke();
    }

    private static string FormatPlacementName(AdPlacement p)
    {
        switch (p)
        {
            case AdPlacement.GameOverRevive: return "Game Over Revive (+5 Drops & Clear Top)";
            case AdPlacement.LevelWinDoubleCoins: return "Level Win 2x Coins Bonus";
            case AdPlacement.DailyExtraSpin: return "Lucky Wheel Free Extra Spin";
            case AdPlacement.HudFreeCoins: return "Gameplay Free +150 Coins";
            case AdPlacement.ShopCosmeticTrial: return "Workshop Free 1-Level Trial";
            case AdPlacement.LevelCompleteInterstitial: return "Post-Level Transition";
            case AdPlacement.ReplayInterstitial: return "Replay Transition";
            default: return p.ToString();
        }
    }

    private static TMP_Text CreateSimText(Transform parent, string name, string text, float fontSize, Color col, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(tmp);
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = col;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateSimButton(Transform parent, string name, string label, Color bgCol, Vector2 pos, Vector2 size, out TMP_Text labelTxt)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.sprite = BallMergeUITheme.GetRoundedRectSprite();
        img.type = Image.Type.Sliced;
        img.color = bgCol;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        labelTxt = CreateSimText(go.transform, "Label", label, Mathf.Clamp(size.y * 0.34f, 20f, 32f), Color.white, Vector2.zero, size - new Vector2(18f, 8f));
        return btn;
    }

    private sealed class AdMobAdProvider : IAdProvider
    {
        private readonly AdMobSdkBridge bridge = new AdMobSdkBridge();

        public bool IsInitialized => bridge.IsInitialized;

        public void Initialize(string appId, bool isLiveMode, Action<bool> onInitialized)
            => bridge.Initialize(appId, isLiveMode, onInitialized);

        public void LoadRewarded(string unitId, Action<bool> onLoaded)
            => bridge.LoadRewarded(unitId, onLoaded);

        public void LoadInterstitial(string unitId, Action<bool> onLoaded)
            => bridge.LoadInterstitial(unitId, onLoaded);

        public void LoadBanner(string unitId, Action<bool> onLoaded)
            => bridge.LoadBanner(unitId, onLoaded);

        public bool IsRewardedReady(AdPlacement placement)
            => bridge.IsRewardedReady();

        public bool IsInterstitialReady(AdPlacement placement)
            => bridge.IsInterstitialReady();

        public void ShowRewarded(AdPlacement placement, Action onRewarded, Action onClosedOrFailed)
            => bridge.ShowRewarded(onRewarded, onClosedOrFailed);

        public void ShowInterstitial(AdPlacement placement, Action onClosed)
            => bridge.ShowInterstitial(onClosed);

        public void SetBannerVisible(bool visible)
            => bridge.SetBannerVisible(visible);

        public void Dispose()
            => bridge.Dispose();
    }
}
