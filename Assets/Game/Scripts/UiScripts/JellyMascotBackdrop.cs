using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum CatAccessoryType
{
    None = 0,
    GoldCrown = 1,
    CosmicBellCollar = 2,
    SleepyNightcap = 3
}

public enum MascotContextMode
{
    MainMenu = 0,
    Gameplay = 1
}

public enum CatIdleAction
{
    BounceLookAround = 0,
    HappyTailGroove = 1,
    SleepyStretchYawn = 2,
    PurrKneadHearts = 3,
    PeekabooShyPop = 4,
    EarWiggleDance = 5
}

public enum CatMergeAction
{
    None = 0,
    JoyHopCheer = 1,
    TwirlJellyWave = 2,
    SuperPowerPounce = 3,
    ComboPartyDance = 4,
    MegaFeverBurst = 5
}

[Serializable]
public class CatIdleActionConfig
{
    public CatIdleAction action;
    public string displayName;
    public bool enabled = true;
    [Range(1.2f, 6.0f)] public float duration = 2.8f;
    [Range(0.2f, 3.0f)] public float weight = 1.0f;
}

/// <summary>
/// Interactive Cosmic Jelly Cat mascot powered by a subdivided UI mesh soft-body shader,
/// grounded paw pivot motion rig, 5 saved randomized Idle Actions (playable automatically and on menu click),
/// and dedicated Gameplay Merge/Combo celebration actions.
/// </summary>
public class JellyMascotBackdrop : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerMoveHandler
{
    private const string PREF_SAVED_IDLE_ACTION = "CatMascot_SavedMenuIdleAction";
    private const string PREF_LOVE_POINTS = "CatMascot_LovePoints";
    private const string PREF_LOVE_STREAK = "CatMascot_LoveStreakDays";
    private const string PREF_LAST_LOVE_DATE = "CatMascot_LastLoveDate";
    private const string PREF_EQUIPPED_ACCESSORY = "CatMascot_EquippedAccessory";

    private struct FloatingSparkle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float lifetime;
        public float maxLifetime;
        public float spinSpeed;
        public float swayAmp;
        public float swayFreq;
        public float swayPhase;
        public float tiltAmp;
        public bool isHeart;
        public Color baseColor;
    }

    private struct HomeInteractiveBubble
    {
        public RectTransform rect;
        public Image image;
        public Button button;
        public Vector2 basePos;
        public float baseSize;
        public float phaseOffset;
        public float orbitAmpX;
        public float orbitAmpY;
        public float respawnTimer;
        public bool isPopped;
        public Color tint;
    }

    private struct SpeechBubbleInstance
    {
        public RectTransform rect;
        public CanvasGroup group;
        public float lifetime;
        public float duration;
        public Vector2 basePos;
    }

    private struct OrbitStar
    {
        public RectTransform rect;
        public Image image;
        public Vector2 basePos;
        public float phaseOffset;
        public float bobAmp;
    }

    private struct EvaluatedPose
    {
        public Vector2 posOffset;
        public float rotZ;
        public Vector2 scale;
        public float squish;
        public float swayLean;
        public float waveAmp;
        public float waveFreq;
        public float earL;
        public float earR;
        public float earTiltL;
        public float earTiltR;
        public float earTwitchAmp;
        public float blinkL;
        public float blinkR;
        public float happySmile;
        public float mouthOpen;
        public float sleepyDroop;
        public float eyeSparkle;
        public bool hasGazeOverride;
        public Vector2 gazeOverride;
        public float tailSpeed;
        public float tailAmp;
    }

    private static readonly Vector2 BodyRectSize = new Vector2(696f, 730f);
    private static readonly Vector2 PawPivotBasePos = new Vector2(0f, -280f);
    private static readonly Vector2 BodyOffsetFromPivot = new Vector2(0f, 290f);
    private static readonly Vector2 TailOffsetFromPivot = new Vector2(325f, 302f);
    private static readonly Vector2 ShadowBasePos = new Vector2(0f, -312f);

    private static readonly Color StarGold = new Color(1.0f, 0.87f, 0.38f, 1.0f);
    private static readonly Color StarCoral = new Color(1.0f, 0.62f, 0.48f, 0.96f);

    private static Sprite s_softGlowSprite;
    private static Sprite s_fourPointStarSprite;
    private static Sprite s_heartSprite;
    private static Sprite s_bubbleOrbSprite;
    private static Sprite s_collarBellSprite;
    private static Sprite s_nightcapSprite;

    // Shader property IDs cached cleanly
    private static readonly int PropCustomTime = Shader.PropertyToID("_CustomTime");
    private static readonly int PropRectSize = Shader.PropertyToID("_RectSize");
    private static readonly int PropSquishAmount = Shader.PropertyToID("_SquishAmount");
    private static readonly int PropSwayLean = Shader.PropertyToID("_SwayLean");
    private static readonly int PropEarPerkL = Shader.PropertyToID("_EarPerkL");
    private static readonly int PropEarPerkR = Shader.PropertyToID("_EarPerkR");
    private static readonly int PropEarTiltL = Shader.PropertyToID("_EarTiltL");
    private static readonly int PropEarTiltR = Shader.PropertyToID("_EarTiltR");
    private static readonly int PropEarTwitchAmp = Shader.PropertyToID("_EarTwitchAmp");

    private static readonly int PropPokeUV = Shader.PropertyToID("_PokeUV");
    private static readonly int PropPokeForce = Shader.PropertyToID("_PokeForce");
    private static readonly int PropPokeRipple = Shader.PropertyToID("_PokeRipple");
    private static readonly int PropPokePhase = Shader.PropertyToID("_PokePhase");
    private static readonly int PropPokeGlow = Shader.PropertyToID("_PokeGlow");

    private static readonly int PropIsTailMode = Shader.PropertyToID("_IsTailMode");
    private static readonly int PropTailSpeed = Shader.PropertyToID("_TailSpeed");
    private static readonly int PropTailAmp = Shader.PropertyToID("_TailAmp");

    private static readonly int PropAuroraColor = Shader.PropertyToID("_AuroraColor");
    private static readonly int PropRimGlowColor = Shader.PropertyToID("_RimGlowColor");
    private static readonly int PropParallaxOffset = Shader.PropertyToID("_ParallaxOffset");
    private static readonly int PropInteriorAlpha = Shader.PropertyToID("_InteriorAlpha");
    private static readonly int PropOutlineAlpha = Shader.PropertyToID("_OutlineAlpha");

    private static readonly int PropShowFace = Shader.PropertyToID("_ShowFace");
    private static readonly int PropGazeOffset = Shader.PropertyToID("_GazeOffset");
    private static readonly int PropBlinkL = Shader.PropertyToID("_BlinkL");
    private static readonly int PropBlinkR = Shader.PropertyToID("_BlinkR");
    private static readonly int PropHappySmile = Shader.PropertyToID("_HappySmile");
    private static readonly int PropWhiskerFlex = Shader.PropertyToID("_WhiskerFlex");

    private static readonly int PropJellyWaveAmp = Shader.PropertyToID("_JellyWaveAmp");
    private static readonly int PropJellyWaveFreq = Shader.PropertyToID("_JellyWaveFreq");
    private static readonly int PropMouthOpen = Shader.PropertyToID("_MouthOpen");
    private static readonly int PropSleepyDroop = Shader.PropertyToID("_SleepyDroop");
    private static readonly int PropEyeSparkle = Shader.PropertyToID("_EyeSparkle");
    private static readonly int PropPanicAmount = Shader.PropertyToID("_PanicAmount");
    private static readonly int PropAlertAngry = Shader.PropertyToID("_AlertAngry");
    private static readonly int PropFeverAmount = Shader.PropertyToID("_FeverAmount");

    [Header("Mascot Mode & Saved Idle Actions (Home Screen)")]
    [SerializeField] private MascotContextMode contextMode = MascotContextMode.MainMenu;
    [SerializeField] private bool autoPlayRandomIdleActions = true;
    [SerializeField] private bool playIdleActionOnMenuClick = false;
    [SerializeField] private bool persistLastIdleAction = true;
    [SerializeField] private Vector2 menuIdleCooldownRange = new Vector2(1.1f, 2.0f);
    [SerializeField] private Vector2 gameplayIdleCooldownRange = new Vector2(1.8f, 3.0f);
    [SerializeField] private CatIdleActionConfig[] savedIdleActions;

    [Header("Live Runtime State (Read-Only)")]
    [SerializeField] private CatIdleAction savedPreferredIdleAction = CatIdleAction.BounceLookAround;
    [SerializeField] private CatIdleAction activeIdleAction = CatIdleAction.BounceLookAround;
    [SerializeField] private CatMergeAction activeMergeAction = CatMergeAction.None;

    private CanvasGroup backdropCanvasGroup;
    private RectTransform rootRect;
    private RectTransform stageRect;
    private RectTransform fxOverlayRect;
    private RectTransform externalSpeechParent;
    private Vector2 externalSpeechOffset = new Vector2(340f, 615f);
    private RectTransform motionPivotRect;
    private RectTransform bodyRect;
    private RectTransform tailRect;
    private RectTransform auraRect;
    private RectTransform shadowRect;
    private RectTransform islandRect;
    private RectTransform pedestalGlowRect;
    private RectTransform cloudLeftRect;
    private RectTransform cloudRightRect;
    private RectTransform cloudTopLeftRect;
    private RectTransform cloudTopRightRect;
    private RectTransform curiousFireflyRect;

    private CosmicJellyMeshGraphic bodyMesh;
    private CosmicJellyMeshGraphic tailMesh;
    private Image auraImage;
    private Image shadowImage;
    private Image islandImage;
    private Image pedestalGlowImage;
    private Image curiousFireflyImage;

    private Material bodyJellyMat;
    private Material tailJellyMat;

    private bool isInitialized;
    private bool interactiveTap = true;
    private bool showPedestalAndClouds = false;
    private float targetOpacity = 0.72f;
    private float visualScale = 1.0f;

    // Unified Action State Machine
    private bool isPlayingIdleAction;
    private bool hasPlayedInitialMenuIdle;
    private float idleActionTimer;
    private float idleActionDuration = 2.8f;
    private float nextIdleActionCountdown = 0.45f;
    private CatIdleAction lastPlayedIdleAction = CatIdleAction.PeekabooShyPop;

    private bool isPlayingMergeAction;
    private float mergeActionTimer;
    private float mergeActionDuration = 1.2f;
    private float mergeDirectionSign = 1f;
    private int lastMergeTriggerFrame = -1;
    private bool mergeImpulseFired;

    // One-shot particle milestones inside current idle/merge sequence
    private int actionFxStage;

    // Smoothed rig & shader parameters
    private float phaseTime;
    private Vector2 rigPosCurrent;
    private float rigRotCurrent;
    private Vector2 rigScaleCurrent = Vector2.one;

    private float squishDisp;
    private float squishVel;
    private float swayDisp;
    private float swayVel;
    private float targetSwayLean;

    private float pokeForceDisp;
    private float pokeForceVel;
    private Vector2 pokeUV = new Vector2(0.491f, 0.50f);
    private float pokeRipple;
    private float pokePhase;
    private float pokeGlow;

    private float earPerkL;
    private float earPerkR;
    private float earTargetL;
    private float earTargetR;
    private float earTiltCurrentL;
    private float earTiltCurrentR;
    private float earTiltTargetL;
    private float earTiltTargetR;
    private float earTwitchAmpCurrent = 1f;
    private float earTwitchBoost;

    private float tapLoveTimer;
    private float dragHeartCooldown;

    // Gameplay Danger Panic, Boss Alert, Relief, & Cosmic Fever States
    private bool isDangerActive;
    private float dangerUrgency;
    private float panicAmount;
    private float reliefSmileTimer;
    private bool isBossActive;
    private bool isBossFreezeImminent;
    private float alertAngry;
    private bool isFeverActive;
    private float feverAmount;
    private float nextDangerBubbleTime;

    // Home Screen Affection / Love Meter, Accessories & Interactive Bubbles
    private int catLovePoints;
    private int catLoveStreakDays = 1;
    private CatAccessoryType equippedAccessory = CatAccessoryType.None;
    private RectTransform accessoryCrownRect;
    private RectTransform accessoryCollarRect;
    private RectTransform accessoryNightcapRect;
    private RectTransform loveMeterPillRect;
    private Image loveMeterFillImage;
    private TMP_Text loveMeterText;
    private TMP_Text accessoryBadgeText;
    private readonly List<HomeInteractiveBubble> homeBubbles = new List<HomeInteractiveBubble>(3);
    private readonly List<SpeechBubbleInstance> activeSpeechBubbles = new List<SpeechBubbleInstance>(4);
    private float homeBubbleGazeCooldown = 2.8f;
    private float speechBubbleCooldown = 0f;

    private Vector2 gazeCurrent;
    private Vector2 gazeTarget;
    private Vector2 gazeVel;
    private float idleGazeTimer = 2.4f;
    private float pointerActiveTimer;
    private float externalFocusTimer;

    private float blinkTimer = 2.4f;
    private float blinkAnim = -1f;
    private float blinkL;
    private float blinkR;
    private float happySmile;
    private float mouthOpen;
    private float sleepyDroop;
    private float eyeSparkle;

    private float jellyWaveAmp;
    private float jellyWaveFreq = 7.5f;
    private float tailSpeedCurrent = 1.85f;
    private float tailAmpCurrent = 14.5f;

    private Color currentAuroraColor = new Color(0.28f, 0.88f, 1.0f, 1f);
    private Color currentRimColor = new Color(0.86f, 0.52f, 1.0f, 1f);
    private float pedestalDipDisp = 0f;
    private float pedestalDipVel = 0f;

    private readonly List<OrbitStar> orbitStars = new List<OrbitStar>(4);
    private readonly List<FloatingSparkle> activeParticles = new List<FloatingSparkle>(18);
    private readonly List<int> candidateIndices = new List<int>(6);

    public CatIdleAction SavedIdleAction => savedPreferredIdleAction;
    public CatIdleAction ActiveIdleAction => activeIdleAction;
    public CatMergeAction ActiveMergeAction => activeMergeAction;
    public bool IsPlayingIdleAction => isPlayingIdleAction;
    public bool IsPlayingMergeAction => isPlayingMergeAction;

    public static JellyMascotBackdrop AttachTo(
        Transform parent,
        Vector2 anchoredPosition,
        Vector2 size,
        float visualScale = 1f,
        float opacity = 0.72f,
        bool interactiveTap = true,
        int insertSiblingIndex = 1,
        bool showPedestalAndClouds = false,
        MascotContextMode mode = MascotContextMode.MainMenu)
    {
        if (parent == null) return null;

        JellyMascotBackdrop existing = parent.GetComponentInChildren<JellyMascotBackdrop>(true);
        if (existing != null)
        {
            existing.Configure(anchoredPosition, size, visualScale, opacity, interactiveTap, showPedestalAndClouds, mode);
            if (insertSiblingIndex >= 0 && insertSiblingIndex < parent.childCount)
            {
                existing.transform.SetSiblingIndex(insertSiblingIndex);
            }
            return existing;
        }

        GameObject host = new GameObject("JellyMascotBackdrop");
        host.transform.SetParent(parent, false);
        RectTransform rt = host.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        if (insertSiblingIndex >= 0 && insertSiblingIndex <= parent.childCount)
        {
            host.transform.SetSiblingIndex(insertSiblingIndex);
        }

        JellyMascotBackdrop mascot = host.AddComponent<JellyMascotBackdrop>();
        mascot.EnsureDefaultSavedIdleActions();
        mascot.BuildHierarchy();
        mascot.Configure(anchoredPosition, size, visualScale, opacity, interactiveTap, showPedestalAndClouds, mode);
        return mascot;
    }

    public void Configure(
        Vector2 anchoredPosition,
        Vector2 size,
        float newVisualScale = 1f,
        float newOpacity = 0.72f,
        bool allowInteractiveTap = true,
        bool enablePedestalAndClouds = false,
        MascotContextMode mode = MascotContextMode.MainMenu)
    {
        EnsureDefaultSavedIdleActions();

        if (rootRect == null) rootRect = GetComponent<RectTransform>();
        if (rootRect != null)
        {
            rootRect.anchoredPosition = anchoredPosition;
            rootRect.sizeDelta = size;
        }

        contextMode = mode;
        visualScale = Mathf.Clamp(newVisualScale, 0.35f, 2.2f);
        targetOpacity = Mathf.Clamp01(newOpacity);
        interactiveTap = allowInteractiveTap;
        showPedestalAndClouds = enablePedestalAndClouds;

        if (!isInitialized)
        {
            BuildHierarchy();
        }

        ApplySceneryVisibility();

        if (stageRect != null)
        {
            stageRect.localScale = Vector3.one * visualScale;
        }

        if (backdropCanvasGroup != null)
        {
            backdropCanvasGroup.alpha = targetOpacity;
            backdropCanvasGroup.interactable = false;
            backdropCanvasGroup.blocksRaycasts = interactiveTap;
        }

        if (bodyMesh != null)
        {
            bodyMesh.raycastTarget = interactiveTap;
        }
        if (tailMesh != null)
        {
            tailMesh.raycastTarget = interactiveTap;
        }

        if (contextMode == MascotContextMode.MainMenu)
        {
            LoadSavedMenuIdleAction();
        }
        else
        {
            // Random idle actions are strictly for the Home Screen only
            isPlayingIdleAction = false;
        }

        EnsureFxOverlayLayer();
    }

    public void SetDynamicStagePlacement(Vector2 anchoredPos, float newVisualScale)
    {
        if (rootRect != null)
        {
            rootRect.anchoredPosition = anchoredPos;
        }
        visualScale = Mathf.Clamp(newVisualScale, 0.35f, 2.2f);
        if (stageRect != null)
        {
            stageRect.localScale = Vector3.one * visualScale;
        }
    }

    private void EnsureDefaultSavedIdleActions()
    {
        if (savedIdleActions != null && savedIdleActions.Length >= 6) return;

        savedIdleActions = new[]
        {
            new CatIdleActionConfig { action = CatIdleAction.BounceLookAround, displayName = "Curious Firefly Gaze",   enabled = true, duration = 3.2f, weight = 1.1f },
            new CatIdleActionConfig { action = CatIdleAction.HappyTailGroove,  displayName = "Soft Bounce & Wink",     enabled = true, duration = 2.6f, weight = 1.1f },
            new CatIdleActionConfig { action = CatIdleAction.SleepyStretchYawn,displayName = "Cozy Stretch & Yawn",    enabled = true, duration = 3.4f, weight = 0.9f },
            new CatIdleActionConfig { action = CatIdleAction.PurrKneadHearts,  displayName = "Cozy Purr & Hearts",     enabled = true, duration = 3.2f, weight = 1.1f },
            new CatIdleActionConfig { action = CatIdleAction.PeekabooShyPop,   displayName = "Shy Crouch & Pop",       enabled = true, duration = 2.6f, weight = 1.0f },
            new CatIdleActionConfig { action = CatIdleAction.EarWiggleDance,   displayName = "Playful Ear Wiggle",     enabled = true, duration = 2.8f, weight = 1.2f },
        };
    }

    private void LoadSavedMenuIdleAction()
    {
        if (persistLastIdleAction && PlayerPrefs.HasKey(PREF_SAVED_IDLE_ACTION))
        {
            int raw = PlayerPrefs.GetInt(PREF_SAVED_IDLE_ACTION, (int)CatIdleAction.BounceLookAround);
            if (Enum.IsDefined(typeof(CatIdleAction), raw))
            {
                savedPreferredIdleAction = (CatIdleAction)raw;
                return;
            }
        }
        savedPreferredIdleAction = CatIdleAction.BounceLookAround;
    }

    public void SaveIdleAction(CatIdleAction action)
    {
        savedPreferredIdleAction = action;
        if (persistLastIdleAction)
        {
            PlayerPrefs.SetInt(PREF_SAVED_IDLE_ACTION, (int)action);
            PlayerPrefs.Save();
        }
    }

    public void PlaySavedIdleAction()
    {
        LoadSavedMenuIdleAction();
        PlayIdleAction(savedPreferredIdleAction, saveAsPreferred: false);
    }

    public void PlayRandomIdleAction(bool avoidRepeat = true, bool saveAsPreferred = false)
    {
        EnsureDefaultSavedIdleActions();

        candidateIndices.Clear();
        float totalWeight = 0f;

        for (int i = 0; i < savedIdleActions.Length; i++)
        {
            CatIdleActionConfig cfg = savedIdleActions[i];
            if (cfg == null || !cfg.enabled) continue;
            if (avoidRepeat && cfg.action == lastPlayedIdleAction) continue;
            candidateIndices.Add(i);
            totalWeight += Mathf.Max(0.1f, cfg.weight);
        }

        if (candidateIndices.Count == 0)
        {
            for (int i = 0; i < savedIdleActions.Length; i++)
            {
                if (savedIdleActions[i] != null && savedIdleActions[i].enabled)
                {
                    candidateIndices.Add(i);
                    totalWeight += Mathf.Max(0.1f, savedIdleActions[i].weight);
                }
            }
        }

        if (candidateIndices.Count == 0)
        {
            PlayIdleAction(CatIdleAction.BounceLookAround, saveAsPreferred);
            return;
        }

        float roll = UnityEngine.Random.Range(0f, totalWeight);
        float acc = 0f;
        CatIdleActionConfig picked = savedIdleActions[candidateIndices[0]];
        for (int i = 0; i < candidateIndices.Count; i++)
        {
            CatIdleActionConfig cfg = savedIdleActions[candidateIndices[i]];
            acc += Mathf.Max(0.1f, cfg.weight);
            if (roll <= acc)
            {
                picked = cfg;
                break;
            }
        }

        PlayIdleAction(picked.action, saveAsPreferred, picked.duration);
    }

    public void PlayIdleAction(CatIdleAction action, bool saveAsPreferred = false, float customDuration = -1f)
    {
        EnsureDefaultSavedIdleActions();

        float duration = customDuration > 0f ? customDuration : GetIdleActionDuration(action);
        isPlayingMergeAction = false;
        activeMergeAction = CatMergeAction.None;

        isPlayingIdleAction = true;
        activeIdleAction = action;
        lastPlayedIdleAction = action;
        idleActionTimer = 0f;
        idleActionDuration = Mathf.Max(1.0f, duration);
        actionFxStage = 0;

        if (saveAsPreferred)
        {
            SaveIdleAction(action);
        }
    }

    private float GetIdleActionDuration(CatIdleAction action)
    {
        if (savedIdleActions != null)
        {
            for (int i = 0; i < savedIdleActions.Length; i++)
            {
                if (savedIdleActions[i] != null && savedIdleActions[i].action == action)
                {
                    return Mathf.Max(1.2f, savedIdleActions[i].duration);
                }
            }
        }
        return 2.8f;
    }

    private void OnEnable()
    {
        EnsureDefaultSavedIdleActions();
        ThemeManager.OnThemeChanged += HandleThemeChanged;
        ApplyThemePalette(instant: true);

        if (contextMode == MascotContextMode.MainMenu)
        {
            LoadSavedMenuIdleAction();
            LoadLoveAndAccessories();
            hasPlayedInitialMenuIdle = false;
            nextIdleActionCountdown = 0.25f;
        }
        else
        {
            LoadLoveAndAccessories();
            isPlayingIdleAction = false;
            isDangerActive = false;
            dangerUrgency = 0f;
            panicAmount = 0f;
            reliefSmileTimer = 0f;
            isBossActive = false;
            isBossFreezeImminent = false;
            alertAngry = 0f;
            isFeverActive = false;
            feverAmount = 0f;
        }

        if (fxOverlayRect != null)
        {
            fxOverlayRect.gameObject.SetActive(true);
        }
        RefreshAccessoryVisuals();
        RefreshHomeInteractiveWidgetsVisibility();
    }

    private void OnDisable()
    {
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
        ClearActiveParticles();
        ClearSpeechBubbles();
        if (fxOverlayRect != null)
        {
            fxOverlayRect.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        ClearActiveParticles();
        ClearSpeechBubbles();
        if (fxOverlayRect != null)
        {
            Destroy(fxOverlayRect.gameObject);
            fxOverlayRect = null;
        }

        if (bodyJellyMat != null)
        {
            Destroy(bodyJellyMat);
            bodyJellyMat = null;
        }

        if (tailJellyMat != null)
        {
            Destroy(tailJellyMat);
            tailJellyMat = null;
        }
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (!interactiveTap || eventData == null) return;
        if (TryGetBodyUV(eventData, out Vector2 uv))
        {
            pointerActiveTimer = 1.6f;
            gazeTarget = new Vector2(
                Mathf.Clamp((uv.x - 0.491f) * 2.2f, -1f, 1f),
                Mathf.Clamp((uv.y - 0.60f) * 2.2f, -0.75f, 0.75f));

            earTargetL = uv.x < 0.491f ? 12.5f : -2.5f;
            earTargetR = uv.x >= 0.491f ? 12.5f : -2.5f;
            earTiltTargetL = uv.x < 0.491f ? -0.14f : 0.08f;
            earTiltTargetR = uv.x >= 0.491f ? 0.14f : -0.08f;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!interactiveTap) return;

        Vector2 hitUV = new Vector2(0.491f, 0.46f);
        if (eventData != null && TryGetBodyUV(eventData, out Vector2 uv))
        {
            hitUV = uv;
        }

        ApplyPokeImpulse(hitUV, strength: 1.0f);
        TriggerMenuClickReaction(hitUV, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!interactiveTap || eventData == null) return;
        if (TryGetBodyUV(eventData, out Vector2 uv))
        {
            pointerActiveTimer = 1.6f;
            pokeUV = uv;
            pokeForceVel += 120f * Mathf.Min(Time.unscaledDeltaTime, 0.04f);
            pokeGlow = Mathf.Max(pokeGlow, 0.75f);

            swayVel += Mathf.Clamp(eventData.delta.x * 1.4f, -45f, 45f);
            gazeTarget = new Vector2(
                Mathf.Clamp((uv.x - 0.491f) * 2.4f, -1f, 1f),
                Mathf.Clamp((uv.y - 0.60f) * 2.4f, -0.75f, 0.75f));

            earTargetL = uv.x < 0.491f ? 12f : 4f;
            earTargetR = uv.x >= 0.491f ? 12f : 4f;
            earTiltTargetL = Mathf.Clamp((0.491f - uv.x) * -0.45f, -0.24f, 0.24f);
            earTiltTargetR = Mathf.Clamp((uv.x - 0.491f) * 0.45f, -0.24f, 0.24f);

            if (contextMode == MascotContextMode.MainMenu)
            {
                tapLoveTimer = Mathf.Max(tapLoveTimer, 0.45f);
                if (dragHeartCooldown <= 0f)
                {
                    dragHeartCooldown = 0.18f;
                    Vector2 fxPos = TryGetFxLocalPosition(eventData, out Vector2 localPos)
                        ? localPos
                        : BodyUVToFxLocal(uv);
                    SpawnHeartTapBurst(fxPos, heartCount: 2, includeSparkles: false);
                    AddLovePoint(1, showBubble: false);
                    GameEvents.OnPlaySFX?.Invoke("CatPurr");
                }
            }
        }
    }

    private void TriggerMenuClickReaction(Vector2 hitUV, PointerEventData eventData)
    {
        swayVel += (hitUV.x - 0.491f) * -28f;
        squishVel -= 0.42f;
        tapLoveTimer = 0.95f;
        earTwitchBoost = 1.15f;
        earTargetL = 16f;
        earTargetR = 16f;
        earTiltTargetL = 0.22f;
        earTiltTargetR = -0.22f;

        // If the cat was yawning sleepily, wake it up happily!
        if (isPlayingIdleAction && activeIdleAction == CatIdleAction.SleepyStretchYawn)
        {
            isPlayingIdleAction = false;
            nextIdleActionCountdown = 1.1f;
        }

        if (playIdleActionOnMenuClick && contextMode == MascotContextMode.MainMenu)
        {
            PlayRandomIdleAction(avoidRepeat: true, saveAsPreferred: true);
        }

        Vector2 fxOrigin = TryGetFxLocalPosition(eventData, out Vector2 localPos)
            ? localPos
            : BodyUVToFxLocal(hitUV);
        SpawnHeartTapBurst(fxOrigin, heartCount: 9, includeSparkles: true);

        if (contextMode == MascotContextMode.MainMenu)
        {
            AddLovePoint(1, showBubble: true);
        }

        GameEvents.OnPlaySFXPitched?.Invoke("CatLove", UnityEngine.Random.Range(0.96f, 1.08f));
        HapticManager.Play(HapticType.Light);
    }

    public void SetExternalSpeechContainer(RectTransform parent, Vector2 anchoredPos)
    {
        externalSpeechParent = parent;
        externalSpeechOffset = anchoredPos;
    }

    public void SetDangerState(bool active, float urgency01)
    {
        bool wasActive = isDangerActive;
        isDangerActive = active;
        dangerUrgency = active ? Mathf.Clamp01(urgency01) : 0f;

        if (active && !wasActive)
        {
            nextDangerBubbleTime = Time.unscaledTime + 2.5f;
            ShowSpeechBubble("Uh oh!!", 1.35f, new Color(1f, 0.45f, 0.48f), isPriority: true);
        }
        else if (active && Time.unscaledTime >= nextDangerBubbleTime && urgency01 > 0.72f)
        {
            nextDangerBubbleTime = Time.unscaledTime + 3.2f;
            ShowSpeechBubble("Careful!!", 1.15f, new Color(1f, 0.36f, 0.42f), isPriority: true);
        }
        else if (!active && wasActive)
        {
            reliefSmileTimer = 1.45f;
            ShowSpeechBubble("Phew~! ♥", 1.45f, new Color(0.42f, 0.96f, 0.72f), isPriority: true);
        }
    }

    public void SetBossActiveState(bool active, bool freezeImminent)
    {
        bool wasBoss = isBossActive;
        isBossActive = active;
        isBossFreezeImminent = active && freezeImminent;

        if (active && !wasBoss)
        {
            ShowSpeechBubble("Grr! Boss!", 1.50f, new Color(1f, 0.44f, 0.85f), isPriority: true);
        }
        else if (active && freezeImminent && speechBubbleCooldown <= 0f)
        {
            ShowSpeechBubble("Watch out!", 1.30f, new Color(0.55f, 0.92f, 1f), isPriority: false);
        }
    }

    public void SetFeverState(bool active, bool announceBubble = true)
    {
        bool wasFever = isFeverActive;
        isFeverActive = active;
        if (active && !wasFever)
        {
            SpawnBurstParticles(6, includeHearts: true);
            if (announceBubble)
            {
                ShowSpeechBubble("PURR FEVER! ★", 1.75f, new Color(1f, 0.85f, 0.32f), isPriority: true);
            }
        }
    }

    public void ShowSpeechBubble(string text, float duration = 1.65f, Color? accentColor = null, bool isPriority = false)
    {
        if (string.IsNullOrEmpty(text)) return;

        // Prevent speech bubbles from piling up or spamming during rapid merges
        if (!isPriority && (speechBubbleCooldown > 0f || activeSpeechBubbles.Count > 0))
        {
            return;
        }

        EnsureFxOverlayLayer();
        RectTransform parent = externalSpeechParent != null
            ? externalSpeechParent
            : ((contextMode == MascotContextMode.MainMenu && fxOverlayRect != null) ? fxOverlayRect : stageRect);
        if (parent == null) return;

        // Strictly allow at most 1 active speech bubble at a time so text never overlaps
        ClearSpeechBubbles();

        speechBubbleCooldown = isPriority ? 1.25f : 2.60f;
        Color accent = accentColor ?? new Color(0.95f, 0.58f, 0.92f);

        GameObject go = new GameObject("CatSpeechBubble");
        go.transform.SetParent(parent, false);
        go.transform.SetAsLastSibling();

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        Vector2 startPos = externalSpeechParent != null
            ? externalSpeechOffset
            : new Vector2(UnityEngine.Random.Range(165f, 205f), UnityEngine.Random.Range(255f, 285f));
        rt.anchoredPosition = startPos;
        rt.sizeDelta = new Vector2(Mathf.Clamp(text.Length * 16f + 62f, 156f, 286f), 58f);

        CanvasGroup cg = go.AddComponent<CanvasGroup>();
        cg.interactable = false;
        cg.blocksRaycasts = false;
        cg.alpha = 0f;

        Image bg = go.AddComponent<Image>();
        bg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.12f, 0.10f, 0.24f, 0.96f);
        bg.raycastTarget = false;

        Outline ol = go.AddComponent<Outline>();
        ol.effectColor = accent;
        ol.effectDistance = new Vector2(2.5f, -2.5f);

        // Cute little bubble pointer dot toward the cat's ear
        RectTransform dotRt = CreateRect("BubbleTailDot", go.transform, new Vector2(-rt.sizeDelta.x * 0.34f, -34f), new Vector2(14f, 14f));
        Image dotImg = dotRt.gameObject.AddComponent<Image>();
        dotImg.sprite = GetBubbleOrbSprite();
        dotImg.color = accent;
        dotImg.raycastTarget = false;

        GameObject txtGo = new GameObject("Label");
        txtGo.transform.SetParent(go.transform, false);
        RectTransform trt = txtGo.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(14f, 6f);
        trt.offsetMax = new Vector2(-14f, -6f);

        TMP_Text tmp = txtGo.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(tmp);
        tmp.text = text;
        tmp.fontSize = 23f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        activeSpeechBubbles.Add(new SpeechBubbleInstance
        {
            rect = rt,
            group = cg,
            lifetime = 0f,
            duration = Mathf.Max(0.8f, duration),
            basePos = startPos
        });
    }

    public void TriggerCelebrateReaction()
    {
        StartMergeAction(CatMergeAction.ComboPartyDance, 1.55f, new Vector2(0.491f, 0.45f), spawnBurst: true, burstCount: 6, includeHearts: true);
    }

    public void SetExternalLookHint(Vector2 normalizedGaze, bool snappyFocus = false)
    {
        if (pointerActiveTimer > 0f) return;
        gazeTarget = new Vector2(
            Mathf.Clamp(normalizedGaze.x, -1.0f, 1.0f),
            Mathf.Clamp(normalizedGaze.y, -0.95f, 0.95f));
        idleGazeTimer = 1.4f;
        if (snappyFocus)
        {
            externalFocusTimer = 0.25f;
        }
    }

    public void LookAtWorldPosition(Vector3 worldPos, bool curiousFocus = true)
    {
        if (pointerActiveTimer > 0f) return;

        Vector2 gaze = new Vector2(
            Mathf.Clamp(worldPos.x / 2.6f, -1.0f, 1.0f),
            Mathf.Clamp((worldPos.y - 0.1f) / 3.9f, -0.95f, 0.95f));

        Camera cam = Camera.main;
        if (cam != null && bodyRect != null)
        {
            Vector3 screenPt = cam.WorldToScreenPoint(worldPos);
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? parentCanvas.worldCamera
                : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(bodyRect, screenPt, uiCam, out Vector2 localPt))
            {
                Rect r = bodyRect.rect;
                if (r.width > 1f && r.height > 1f)
                {
                    float ux = (localPt.x - r.xMin) / r.width;
                    float uy = (localPt.y - r.yMin) / r.height;
                    gaze = new Vector2(
                        Mathf.Clamp((ux - 0.491f) * 2.15f, -1.0f, 1.0f),
                        Mathf.Clamp((uy - 0.42f) * 1.15f, -0.95f, 0.95f));
                }
            }
        }

        gazeTarget = gaze;
        idleGazeTimer = 0.9f;
        externalFocusTimer = curiousFocus ? 0.30f : 0.12f;

        if (curiousFocus && !isPlayingMergeAction)
        {
            earTargetL = Mathf.Max(earTargetL, gaze.x < 0f ? 8.5f : 4.5f);
            earTargetR = Mathf.Max(earTargetR, gaze.x >= 0f ? 8.5f : 4.5f);
        }
    }

    public void ReleaseExternalLookHint(float nextWanderDelay = 0.8f)
    {
        externalFocusTimer = 0f;
        idleGazeTimer = Mathf.Clamp(nextWanderDelay, 0.25f, 2.5f);
    }

    /// <summary>
    /// Gameplay-exclusive Merge & Combo celebration actions (completely distinct from Idle Actions).
    /// When no merge is playing, Gameplay smoothly falls back to the 5 Saved Idle Actions.
    /// </summary>
    public void TriggerGameplayMergeReaction(Vector3 worldPos, int tier, int comboCount)
    {
        Vector2 hitUV = WorldPosToBodyUV(worldPos);
        bool sameFrameUpgrade = (Time.frameCount == lastMergeTriggerFrame);
        lastMergeTriggerFrame = Time.frameCount;

        CatMergeAction chosenAction;
        float duration;
        int burstCount;

        if (comboCount >= 4)
        {
            chosenAction = CatMergeAction.MegaFeverBurst;
            duration = 1.65f;
            burstCount = 8;
        }
        else if (comboCount >= 2)
        {
            chosenAction = CatMergeAction.ComboPartyDance;
            duration = 1.50f;
            burstCount = 6;
        }
        else if (tier >= 6)
        {
            chosenAction = CatMergeAction.SuperPowerPounce;
            duration = 1.42f;
            burstCount = 7;
        }
        else if (tier >= 3)
        {
            chosenAction = CatMergeAction.TwirlJellyWave;
            duration = 1.25f;
            burstCount = 5;
        }
        else
        {
            // Alternate briskly between JoyHopCheer & TwirlJellyWave even on early merges so consecutive merges look varied!
            chosenAction = activeMergeAction == CatMergeAction.JoyHopCheer
                ? CatMergeAction.TwirlJellyWave
                : CatMergeAction.JoyHopCheer;
            duration = 1.15f;
            burstCount = 4;
        }

        StartMergeAction(
            chosenAction,
            duration,
            hitUV,
            spawnBurst: !sameFrameUpgrade,
            burstCount: burstCount,
            includeHearts: true);
    }

    private void StartMergeAction(
        CatMergeAction action,
        float duration,
        Vector2 hitUV,
        bool spawnBurst,
        int burstCount,
        bool includeHearts)
    {
        isPlayingIdleAction = false;
        isPlayingMergeAction = true;
        activeMergeAction = action;
        mergeActionTimer = 0f;
        mergeActionDuration = Mathf.Max(0.8f, duration);
        mergeDirectionSign = hitUV.x < 0.491f ? -1f : 1f;
        mergeImpulseFired = false;
        actionFxStage = 0;

        pokeUV = hitUV;
        pokeGlow = Mathf.Max(pokeGlow, 0.85f);
        pokePhase = 0f;

        gazeTarget = new Vector2(
            Mathf.Clamp((hitUV.x - 0.491f) * 2.0f, -0.85f, 0.85f),
            Mathf.Clamp((hitUV.y - 0.60f) * 1.6f, -0.5f, 0.5f));
        idleGazeTimer = 1.6f;

        nextIdleActionCountdown = UnityEngine.Random.Range(gameplayIdleCooldownRange.x, gameplayIdleCooldownRange.y);

        if (spawnBurst)
        {
            SpawnBurstParticles(burstCount, includeHearts);
        }
    }

    private Vector2 WorldPosToBodyUV(Vector3 worldPos)
    {
        Vector2 hitUV = new Vector2(0.491f, 0.44f);
        Camera cam = Camera.main;
        if (cam != null && bodyRect != null)
        {
            Vector3 screenPt = cam.WorldToScreenPoint(worldPos);
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? parentCanvas.worldCamera
                : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(bodyRect, screenPt, uiCam, out Vector2 localPt))
            {
                Rect r = bodyRect.rect;
                if (r.width > 1f && r.height > 1f)
                {
                    hitUV = new Vector2(
                        Mathf.Clamp01((localPt.x - r.xMin) / r.width),
                        Mathf.Clamp01((localPt.y - r.yMin) / r.height));
                }
            }
        }
        return hitUV;
    }

    private void ApplyPokeImpulse(Vector2 hitUV, float strength)
    {
        pokeUV = new Vector2(Mathf.Clamp01(hitUV.x), Mathf.Clamp01(hitUV.y));
        pokeForceVel = -190f * strength;
        pokeRipple = 0.022f * strength;
        pokePhase = 0f;
        pokeGlow = Mathf.Min(1.0f, 0.92f * strength);
    }

    private bool TryGetBodyUV(PointerEventData eventData, out Vector2 uv)
    {
        uv = new Vector2(0.491f, 0.5f);
        if (bodyRect == null) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(bodyRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
        {
            return false;
        }

        Rect r = bodyRect.rect;
        if (r.width <= 1f || r.height <= 1f) return false;

        uv = new Vector2(
            Mathf.Clamp01((localPt.x - r.xMin) / r.width),
            Mathf.Clamp01((localPt.y - r.yMin) / r.height));
        return true;
    }

    private void BuildHierarchy()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (rootRect == null) rootRect = GetComponent<RectTransform>();
        backdropCanvasGroup = GetComponent<CanvasGroup>();
        if (backdropCanvasGroup == null)
        {
            backdropCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        backdropCanvasGroup.alpha = targetOpacity;
        backdropCanvasGroup.interactable = false;
        backdropCanvasGroup.blocksRaycasts = interactiveTap;

        Sprite bodySprite = Resources.Load<Sprite>("BallMerge/UI/JellyCat_Body");
        if (bodySprite == null) bodySprite = Resources.Load<Sprite>("BallMerge/UI/Jelly_GlassBody");
        Sprite tailSprite = Resources.Load<Sprite>("BallMerge/UI/JellyCat_Tail");
        Sprite islandSprite = Resources.Load<Sprite>("BallMerge/UI/JellyCat_IslandBase");
        Sprite cloudSprite = Resources.Load<Sprite>("BallMerge/UI/Jelly_DreamCloud");

        Shader softBodyShader = Resources.Load<Shader>("BallMerge/Shaders/UI_CosmicJellyWobble");
        if (softBodyShader == null) softBodyShader = Shader.Find("BallMerge/UI/CosmicJellyWobble");

        if (softBodyShader != null)
        {
            bodyJellyMat = new Material(softBodyShader) { hideFlags = HideFlags.DontSave };
            bodyJellyMat.SetFloat(PropIsTailMode, 0f);
            bodyJellyMat.SetFloat(PropShowFace, bodySprite != null && bodySprite.name.Contains("JellyCat") ? 1f : 0f);
            bodyJellyMat.SetVector(PropRectSize, new Vector4(BodyRectSize.x, BodyRectSize.y, 0f, 0f));
            bodyJellyMat.SetFloat(PropInteriorAlpha, 0.78f);
            bodyJellyMat.SetFloat(PropOutlineAlpha, 0.96f);

            tailJellyMat = new Material(softBodyShader) { hideFlags = HideFlags.DontSave };
            tailJellyMat.SetFloat(PropIsTailMode, 1f);
            tailJellyMat.SetFloat(PropShowFace, 0f);
            tailJellyMat.SetVector(PropRectSize, new Vector4(204f, 288f, 0f, 0f));
            tailJellyMat.SetFloat(PropInteriorAlpha, 0.80f);
            tailJellyMat.SetFloat(PropOutlineAlpha, 0.96f);
        }

        stageRect = CreateRect("CosmicCatStage", transform, Vector2.zero, new Vector2(860f, 780f));

        // 0. Horizon Dream Clouds & Floating Fantasy Island Pedestal
        if (cloudSprite != null)
        {
            cloudTopLeftRect = BuildCloud("DreamCloud_TopL", cloudSprite, new Vector2(-365f, 355f), new Vector2(310f, 190f), flipX: false, new Color(0.84f, 0.74f, 1.0f, 0.56f));
            cloudTopRightRect = BuildCloud("DreamCloud_TopR", cloudSprite, new Vector2(375f, 330f), new Vector2(330f, 202f), flipX: true, new Color(0.88f, 0.74f, 1.0f, 0.52f));
            cloudLeftRect = BuildCloud("DreamCloud_BotL", cloudSprite, new Vector2(-395f, -325f), new Vector2(390f, 238f), flipX: false, new Color(0.80f, 0.68f, 1.0f, 0.68f));
            cloudRightRect = BuildCloud("DreamCloud_BotR", cloudSprite, new Vector2(405f, -310f), new Vector2(375f, 228f), flipX: true, new Color(0.84f, 0.72f, 1.0f, 0.66f));
        }

        if (islandSprite != null)
        {
            islandRect = CreateRect("FloatingIslandPedestal", stageRect, new Vector2(0f, -468f), new Vector2(860f, 678f));
            islandImage = islandRect.gameObject.AddComponent<Image>();
            islandImage.sprite = islandSprite;
            islandImage.preserveAspect = true;
            islandImage.color = Color.white;
            islandImage.raycastTarget = false;
        }

        pedestalGlowRect = CreateRect("PedestalMagicGlow", stageRect, new Vector2(0f, -305f), new Vector2(520f, 145f));
        pedestalGlowImage = pedestalGlowRect.gameObject.AddComponent<Image>();
        pedestalGlowImage.sprite = GetSoftGlowSprite();
        pedestalGlowImage.color = new Color(0.35f, 0.88f, 1.0f, 0.42f);
        pedestalGlowImage.raycastTarget = false;

        // 1. Subtle soft ambient nebula glow behind silhouette
        auraRect = CreateRect("CosmicAuraGlow", stageRect, new Vector2(0f, -20f), new Vector2(780f, 620f));
        auraImage = auraRect.gameObject.AddComponent<Image>();
        auraImage.sprite = GetSoftGlowSprite();
        auraImage.color = new Color(0.30f, 0.78f, 1.0f, 0.14f);
        auraImage.raycastTarget = false;

        // 2. Grounded floor contact shadow (remains fixed to island/floor as cat hops!)
        shadowRect = CreateRect("GroundShadow", stageRect, ShadowBasePos, new Vector2(540f, 84f));
        shadowImage = shadowRect.gameObject.AddComponent<Image>();
        shadowImage.sprite = GetSoftGlowSprite();
        shadowImage.color = new Color(0.08f, 0.04f, 0.14f, 0.24f);
        shadowImage.raycastTarget = false;

        // 3. Paw-grounded full-body motion pivot so tilts, stretches, & hops articulate body + tail together
        motionPivotRect = CreateRect("CatMotionPivot", stageRect, PawPivotBasePos, Vector2.zero);

        // 4. Subdivided Fluid S-Wave Striped Cat Tail
        if (tailSprite != null)
        {
            tailRect = CreateRect("JellyCatTail", motionPivotRect, TailOffsetFromPivot, new Vector2(204f, 288f));
            tailMesh = tailRect.gameObject.AddComponent<CosmicJellyMeshGraphic>();
            tailMesh.Configure(tailSprite, tailJellyMat, 16, 24);
            tailMesh.raycastTarget = interactiveTap;
        }

        // 5. Subdivided 32x32 Vertex Soft-Body Cat Mesh (extra smooth ear pivot bends & jelly curves)
        bodyRect = CreateRect("JellyCatBodyMesh", motionPivotRect, BodyOffsetFromPivot, BodyRectSize);
        bodyMesh = bodyRect.gameObject.AddComponent<CosmicJellyMeshGraphic>();
        bodyMesh.Configure(bodySprite, bodyJellyMat, 32, 32);
        bodyMesh.raycastTarget = interactiveTap;

        // 5b. Unlockable Cat Accessories (attached to motionPivotRect so they ride head/body organically)
        BuildAccessoryObjects();

        // 6. Three orbiting cosmic sparkle stars attached to motion pivot
        AddOrbitStar(new Vector2(-232f, 504f), 42f, StarGold, 0.0f, 9f);
        AddOrbitStar(new Vector2(-282f, 448f), 24f, StarCoral, 1.7f, 7f);
        AddOrbitStar(new Vector2(246f, 478f), 30f, StarGold, 3.1f, 8f);

        // 7. Gentle floating golden star orb tracked during Curious Firefly Gaze
        curiousFireflyRect = CreateRect("CuriousFireflyOrb", stageRect, new Vector2(0f, 290f), new Vector2(36f, 36f));
        curiousFireflyImage = curiousFireflyRect.gameObject.AddComponent<Image>();
        curiousFireflyImage.sprite = GetFourPointStarSprite();
        curiousFireflyImage.color = new Color(1f, 0.90f, 0.45f, 0f);
        curiousFireflyImage.raycastTarget = false;
        curiousFireflyRect.gameObject.SetActive(false);

        ApplyThemePalette(instant: true);
        LoadLoveAndAccessories();
        EnsureFxOverlayLayer();
        RefreshAccessoryVisuals();
        RefreshHomeInteractiveWidgetsVisibility();
    }

    private void EnsureFxOverlayLayer()
    {
        if (fxOverlayRect != null || rootRect == null) return;

        Transform fxParent = rootRect.parent != null ? rootRect.parent : transform;
        GameObject fxGo = new GameObject("JellyCatHeartFXLayer");
        fxGo.transform.SetParent(fxParent, false);
        fxGo.transform.SetAsLastSibling();

        fxOverlayRect = fxGo.AddComponent<RectTransform>();
        fxOverlayRect.anchorMin = new Vector2(0.5f, 0.5f);
        fxOverlayRect.anchorMax = new Vector2(0.5f, 0.5f);
        fxOverlayRect.pivot = new Vector2(0.5f, 0.5f);
        fxOverlayRect.sizeDelta = new Vector2(860f, 780f);
        fxOverlayRect.anchoredPosition = rootRect.anchoredPosition;
        fxOverlayRect.localScale = Vector3.one * visualScale;

        // blocksRaycasts = true lets ONLY interactive children (Love Pill & 3 Floating Bubbles) receive taps;
        // fxOverlayRect has no Image, so all empty space passes through cleanly to buttons and cat!
        CanvasGroup cg = fxGo.AddComponent<CanvasGroup>();
        cg.interactable = true;
        cg.blocksRaycasts = true;
        cg.ignoreParentGroups = true;

        BuildHomeLovePillAndBubbles();
    }

    private void ClearSpeechBubbles()
    {
        for (int i = activeSpeechBubbles.Count - 1; i >= 0; i--)
        {
            if (activeSpeechBubbles[i].rect != null)
            {
                Destroy(activeSpeechBubbles[i].rect.gameObject);
            }
        }
        activeSpeechBubbles.Clear();
    }

    private void ClearActiveParticles()
    {
        for (int i = activeParticles.Count - 1; i >= 0; i--)
        {
            if (activeParticles[i].rect != null)
            {
                Destroy(activeParticles[i].rect.gameObject);
            }
        }
        activeParticles.Clear();
    }

    private void AddOrbitStar(Vector2 basePosFromPivot, float size, Color tint, float phaseOffset, float bobAmp)
    {
        Transform parentTf = motionPivotRect != null ? motionPivotRect : stageRect;
        RectTransform rt = CreateRect("OrbitStar_" + orbitStars.Count, parentTf, basePosFromPivot, new Vector2(size, size));
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = GetFourPointStarSprite();
        img.color = tint;
        img.raycastTarget = false;

        orbitStars.Add(new OrbitStar
        {
            rect = rt,
            image = img,
            basePos = basePosFromPivot,
            phaseOffset = phaseOffset,
            bobAmp = bobAmp
        });
    }

    private void Update()
    {
        if (!isInitialized) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        phaseTime += dt;

        AdvanceActionTimeline(dt);
        EvaluatedPose targetPose = EvaluateCurrentActionPose();
        UpdateRigAndSoftBodySprings(dt, targetPose);
        UpdateFacialExpressions(dt, targetPose);
        PushShaderUniforms();
        UpdateOrbitAndBurstParticles(dt);
    }

    private void AdvanceActionTimeline(float dt)
    {
        if (pointerActiveTimer > 0f)
        {
            pointerActiveTimer -= dt;
        }
        if (tapLoveTimer > 0f)
        {
            tapLoveTimer = Mathf.Max(0f, tapLoveTimer - dt);
        }
        if (dragHeartCooldown > 0f)
        {
            dragHeartCooldown = Mathf.Max(0f, dragHeartCooldown - dt);
        }
        if (reliefSmileTimer > 0f)
        {
            reliefSmileTimer = Mathf.Max(0f, reliefSmileTimer - dt);
        }
        if (speechBubbleCooldown > 0f)
        {
            speechBubbleCooldown = Mathf.Max(0f, speechBubbleCooldown - dt);
        }

        if (isPlayingMergeAction)
        {
            mergeActionTimer += dt;
            if (mergeActionTimer >= mergeActionDuration)
            {
                isPlayingMergeAction = false;
                activeMergeAction = CatMergeAction.None;
                nextIdleActionCountdown = UnityEngine.Random.Range(menuIdleCooldownRange.x, menuIdleCooldownRange.y);
            }
            return;
        }

        // Random idle actions ONLY run on the Home Screen (MainMenu)
        if (contextMode != MascotContextMode.MainMenu)
        {
            isPlayingIdleAction = false;
            return;
        }

        if (isPlayingIdleAction)
        {
            idleActionTimer += dt;
            if (idleActionTimer >= idleActionDuration)
            {
                isPlayingIdleAction = false;
                nextIdleActionCountdown = UnityEngine.Random.Range(menuIdleCooldownRange.x, menuIdleCooldownRange.y);
            }
            return;
        }

        // Between actions on Home Screen: count down and trigger next random Idle Action
        if (autoPlayRandomIdleActions)
        {
            nextIdleActionCountdown -= dt;
            if (nextIdleActionCountdown <= 0f)
            {
                if (!hasPlayedInitialMenuIdle)
                {
                    hasPlayedInitialMenuIdle = true;
                    LoadSavedMenuIdleAction();
                    PlayIdleAction(savedPreferredIdleAction, saveAsPreferred: false);
                }
                else
                {
                    PlayRandomIdleAction(avoidRepeat: true, saveAsPreferred: true);
                }
            }
        }
    }

    private EvaluatedPose EvaluateCurrentActionPose()
    {
        EvaluatedPose pose = new EvaluatedPose
        {
            posOffset = Vector2.zero,
            rotZ = 0f,
            scale = Vector2.one,
            squish = Mathf.Sin(phaseTime * 1.45f) * 0.032f,
            swayLean = Mathf.Sin(phaseTime * 0.92f) * 6.5f + gazeCurrent.x * 6.5f,
            waveAmp = 0f,
            waveFreq = 7.0f,
            earL = Mathf.Sin(phaseTime * 1.8f) * 3.5f,
            earR = Mathf.Sin(phaseTime * 1.8f + 0.9f) * 3.5f,
            earTiltL = Mathf.Sin(phaseTime * 1.4f) * 0.05f,
            earTiltR = Mathf.Sin(phaseTime * 1.4f + 1.0f) * 0.05f,
            earTwitchAmp = 1.0f,
            blinkL = -1f,
            blinkR = -1f,
            happySmile = 0f,
            mouthOpen = 0f,
            sleepyDroop = 0f,
            eyeSparkle = 0f,
            hasGazeOverride = false,
            gazeOverride = Vector2.zero,
            tailSpeed = 1.85f,
            tailAmp = 14.5f
        };

        if (isPlayingMergeAction)
        {
            float u = Mathf.Clamp01(mergeActionTimer / Mathf.Max(0.1f, mergeActionDuration));
            EvaluateMergeActionPose(u, ref pose);
        }
        else if (isPlayingIdleAction && contextMode == MascotContextMode.MainMenu)
        {
            float u = Mathf.Clamp01(idleActionTimer / Mathf.Max(0.1f, idleActionDuration));
            EvaluateIdleActionPose(u, ref pose);
        }

        if (tapLoveTimer > 0f && contextMode == MascotContextMode.MainMenu)
        {
            float loveEnv = Mathf.Clamp01(tapLoveTimer / 0.35f);
            float wiggle = Mathf.Sin(phaseTime * 16f);
            pose.happySmile = Mathf.Max(pose.happySmile, loveEnv);
            pose.eyeSparkle = Mathf.Max(pose.eyeSparkle, loveEnv);
            pose.sleepyDroop = 0f;
            pose.mouthOpen = 0f;
            if (tapLoveTimer > 0.42f)
            {
                pose.blinkL = Mathf.Max(pose.blinkL, 0.95f);
                pose.blinkR = Mathf.Max(pose.blinkR, 0.95f);
            }
            pose.earL = Mathf.Max(pose.earL, 14f * loveEnv);
            pose.earR = Mathf.Max(pose.earR, 14f * loveEnv);
            pose.earTiltL += wiggle * 0.16f * loveEnv;
            pose.earTiltR -= wiggle * 0.16f * loveEnv;
            pose.earTwitchAmp = Mathf.Max(pose.earTwitchAmp, 1.45f);
            pose.tailSpeed = Mathf.Max(pose.tailSpeed, 4.2f);
            pose.tailAmp = Mathf.Max(pose.tailAmp, 24f);
        }

        if (contextMode == MascotContextMode.Gameplay)
        {
            if (isDangerActive)
            {
                float urg = Mathf.Lerp(0.55f, 1.0f, dangerUrgency);
                float nervousBreath = Mathf.Sin(phaseTime * 9.5f);
                pose.squish = nervousBreath * 0.045f * urg;
                pose.earL = -16f * urg;
                pose.earR = -16f * urg;
                pose.earTiltL = 0.40f * urg;
                pose.earTiltR = -0.40f * urg;
                pose.earTwitchAmp = 0.35f;
                pose.blinkL = 0f;
                pose.blinkR = 0f;
                pose.happySmile = 0f;
                pose.sleepyDroop = 0f;
                pose.tailSpeed = 4.6f;
                pose.tailAmp = 9f;
            }
            else if (reliefSmileTimer > 0f && !isPlayingMergeAction)
            {
                float rel = Mathf.Clamp01(reliefSmileTimer / 0.45f);
                pose.happySmile = Mathf.Max(pose.happySmile, 0.95f * rel);
                pose.blinkL = Mathf.Max(pose.blinkL, 0.92f * rel);
                pose.blinkR = Mathf.Max(pose.blinkR, 0.92f * rel);
                pose.earL = 10f * rel;
                pose.earR = 10f * rel;
            }
            else if (isBossActive && !isPlayingMergeAction)
            {
                float fierce = isBossFreezeImminent ? 1.0f : 0.72f;
                pose.earL = Mathf.Max(pose.earL, 14f * fierce);
                pose.earR = Mathf.Max(pose.earR, 14f * fierce);
                pose.earTiltL = -0.14f * fierce;
                pose.earTiltR = 0.14f * fierce;
                pose.earTwitchAmp = 1.4f;
                pose.tailSpeed = 3.2f;
                pose.tailAmp = 21f;
            }

            if (isFeverActive)
            {
                pose.eyeSparkle = 1.0f;
                pose.happySmile = Mathf.Max(pose.happySmile, 0.75f);
                pose.tailSpeed = Mathf.Max(pose.tailSpeed, 4.4f);
                pose.tailAmp = Mathf.Max(pose.tailAmp, 25f);
                pose.earTwitchAmp = Mathf.Max(pose.earTwitchAmp, 1.5f);
                if (!isPlayingMergeAction && !isDangerActive)
                {
                    pose.waveAmp = Mathf.Max(pose.waveAmp, 3.2f);
                    pose.waveFreq = 5.4f;
                }
            }
        }

        return pose;
    }

    private void EvaluateIdleActionPose(float u, ref EvaluatedPose p)
    {
        float env = SmoothEnvelope(u, 0.14f, 0.84f);

        switch (activeIdleAction)
        {
            case CatIdleAction.BounceLookAround:
            {
                // Curious Firefly Gaze: eyes + ears follow a gentle floating star arc with subtle +/-2.2 deg head tilt & one soft micro-hop
                float lookWave = Mathf.Sin(u * Mathf.PI * 2f) * env;
                float hop = HopPulse(u, 0.62f, 0.84f);
                float land = LandPulse(u, 0.84f, 0.12f);

                p.posOffset = new Vector2(0f, hop * 13f);
                p.rotZ = lookWave * 2.2f;
                p.scale = new Vector2(1f - hop * 0.03f + land * 0.04f, 1f + hop * 0.04f - land * 0.04f);
                p.squish = (hop * 0.05f - land * 0.05f);
                p.swayLean = -lookWave * 9f;
                p.earL = Mathf.Lerp(15f, -5f, 0.5f - 0.5f * lookWave) * env;
                p.earR = Mathf.Lerp(-5f, 15f, 0.5f - 0.5f * lookWave) * env;
                p.earTiltL = -0.18f * lookWave * env;
                p.earTiltR = -0.18f * lookWave * env;
                p.earTwitchAmp = 1.35f;
                p.hasGazeOverride = true;
                p.gazeOverride = new Vector2(-lookWave * 0.90f, 0.28f + 0.14f * Mathf.Cos(u * Mathf.PI * 4f));
                p.eyeSparkle = 0.88f * env;
                p.tailSpeed = 2.6f;
                p.tailAmp = 18f;

                if (actionFxStage == 0 && u >= 0.72f)
                {
                    actionFxStage = 1;
                    SpawnBurstParticles(2, includeHearts: false);
                }
                break;
            }

            case CatIdleAction.HappyTailGroove:
            {
                // Soft Marshmallow Cushion Bounce & Playful Single-Eye Wink + Tongue Blep (very subtle +/-1.8 deg tilt!)
                float dip = SmoothTriangle(u, 0.00f, 0.14f, 0.26f);
                float bounce = HopPulse(u, 0.22f, 0.54f);
                float land = LandPulse(u, 0.54f, 0.16f);
                float winkHold = SmoothTriangle(u, 0.26f, 0.58f, 0.88f);

                p.posOffset = new Vector2(0f, -3f * dip + 15f * bounce);
                p.rotZ = 1.8f * winkHold;
                p.scale = new Vector2(
                    1f + 0.05f * dip - 0.04f * bounce + 0.055f * land,
                    1f - 0.06f * dip + 0.055f * bounce - 0.055f * land);
                p.squish = -0.07f * dip + 0.08f * bounce - 0.06f * land;
                p.swayLean = -6f * winkHold;
                p.waveAmp = 3.5f * bounce;
                p.waveFreq = 4.2f;

                p.earL = 14f * winkHold;
                p.earR = 4f * winkHold;
                p.earTiltL = 0.22f * winkHold;
                p.earTiltR = -0.06f * winkHold;
                p.earTwitchAmp = 1.25f;
                p.happySmile = 0.95f * env;
                p.eyeSparkle = 0.75f * env;
                p.blinkL = winkHold > 0.12f ? Mathf.Min(0.95f, winkHold * 1.15f) : -1f;
                p.blinkR = 0f;
                p.tailSpeed = 3.4f;
                p.tailAmp = 22f;

                if (actionFxStage == 0 && u >= 0.36f)
                {
                    actionFxStage = 1;
                    SpawnBurstParticles(2, includeHearts: true);
                }
                break;
            }

            case CatIdleAction.SleepyStretchYawn:
            {
                // Slow cozy crouch -> tall marshmallow spine stretch + sweet round "O" yawn (0 deg Z tilt!)
                float crouch = SmoothTriangle(u, 0.00f, 0.20f, 0.34f);
                float stretchYawn = SmoothTriangle(u, 0.30f, 0.54f, 0.78f);
                float settleSmile = SmoothTriangle(u, 0.72f, 0.86f, 1.00f);

                p.posOffset = new Vector2(0f, -3f * crouch + 7f * stretchYawn);
                p.rotZ = Mathf.Sin(u * Mathf.PI * 2f) * 0.8f * stretchYawn;
                p.scale = new Vector2(
                    1f + 0.065f * crouch - 0.05f * stretchYawn + 0.025f * settleSmile,
                    1f - 0.075f * crouch + 0.085f * stretchYawn - 0.025f * settleSmile);
                p.squish = -0.09f * crouch + 0.11f * stretchYawn;
                p.earL = -10f * crouch + 16f * stretchYawn;
                p.earR = -10f * crouch + 16f * stretchYawn;
                p.earTiltL = 0.28f * crouch - 0.10f * stretchYawn;
                p.earTiltR = -0.28f * crouch + 0.10f * stretchYawn;
                p.earTwitchAmp = 0.45f;

                p.mouthOpen = Mathf.Pow(stretchYawn, 0.70f) * 0.92f;
                p.sleepyDroop = Mathf.Clamp01(crouch * 0.92f + (1f - stretchYawn) * 0.50f * SmoothStep01(u, 0.22f, 0.85f));
                if (stretchYawn > 0.15f)
                {
                    p.blinkL = Mathf.Lerp(0.15f, 0.84f, stretchYawn);
                    p.blinkR = p.blinkL;
                }
                p.happySmile = 0.55f * settleSmile;
                p.tailSpeed = 1.05f;
                p.tailAmp = 8.5f;
                break;
            }

            case CatIdleAction.PurrKneadHearts:
            {
                // Soothing grounded purr breathing with closed ^ ^ happy eyes & floating pink hearts (tiny +/-1.4 deg rock)
                float sway = Mathf.Sin(u * Mathf.PI * 4f);
                float breath = Mathf.Sin(u * Mathf.PI * 6f);

                p.posOffset = new Vector2(sway * 4f * env, Mathf.Abs(breath) * 4.5f * env);
                p.rotZ = -sway * 1.4f * env;
                p.scale = Vector2.Lerp(Vector2.one, new Vector2(1.035f - Mathf.Abs(breath) * 0.025f, 0.965f + Mathf.Abs(breath) * 0.03f), env);
                p.squish = (0.04f + breath * 0.03f) * env;
                p.swayLean = sway * 6f * env;
                p.earL = (7f + sway * 5f) * env;
                p.earR = (7f - sway * 5f) * env;
                p.earTiltL = (0.12f + sway * 0.14f) * env;
                p.earTiltR = (-0.12f + sway * 0.14f) * env;
                p.earTwitchAmp = 1.20f;
                p.blinkL = 0.95f * env;
                p.blinkR = 0.95f * env;
                p.happySmile = 0.92f * env;
                p.tailSpeed = 2.4f;
                p.tailAmp = 17f;

                if (actionFxStage == 0 && u >= 0.22f)
                {
                    actionFxStage = 1;
                    SpawnBurstParticles(2, includeHearts: true);
                }
                else if (actionFxStage == 1 && u >= 0.58f)
                {
                    actionFxStage = 2;
                    SpawnBurstParticles(2, includeHearts: true);
                }
                break;
            }

            case CatIdleAction.PeekabooShyPop:
            {
                // Gentle cozy duck -> bright cheer pop upright with starry eyes & sparkled "O" smile (max +/-2.0 deg tilt)
                float hide = SmoothTriangle(u, 0.00f, 0.24f, 0.42f);
                float pop = HopPulse(u, 0.40f, 0.72f);
                float land = LandPulse(u, 0.72f, 0.16f);

                p.posOffset = new Vector2(-8f * hide + 4f * pop, -4f * hide + 18f * pop);
                p.rotZ = 2.0f * hide - 1.5f * pop;
                p.swayLean = -11f * hide + 6f * pop;
                p.scale = new Vector2(
                    1f + 0.065f * hide - 0.045f * pop + 0.05f * land,
                    1f - 0.085f * hide + 0.065f * pop - 0.05f * land);
                p.squish = -0.09f * hide + 0.09f * pop - 0.06f * land;
                p.earL = -12f * hide + 19f * pop;
                p.earR = -12f * hide + 19f * pop;
                p.earTiltL = 0.30f * hide - 0.12f * pop;
                p.earTiltR = -0.30f * hide + 0.12f * pop;
                p.earTwitchAmp = 1.35f;

                if (hide > 0.18f)
                {
                    p.blinkL = 0.88f * hide;
                    p.blinkR = 0.88f * hide;
                }

                p.eyeSparkle = pop * 0.95f;
                p.mouthOpen = pop * 0.55f;
                p.happySmile = 0.75f * land;
                p.tailSpeed = 1.9f + pop * 2.4f;
                p.tailAmp = 13f + pop * 12f;

                if (actionFxStage == 0 && u >= 0.43f)
                {
                    actionFxStage = 1;
                    pokeGlow = 0.75f;
                    SpawnBurstParticles(3, includeHearts: true);
                }
                break;
            }

            case CatIdleAction.EarWiggleDance:
            {
                // Playful Ear-Wiggle & Jelly Groove: alternating lively shader ear-flips, happy :3 smile & sparkle hearts
                float groove = Mathf.Sin(u * Mathf.PI * 4f);
                float bounce = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f));
                float doubleBeat = Mathf.Sin(u * Mathf.PI * 6f);

                p.posOffset = new Vector2(groove * 6f * env, bounce * 12f * env);
                p.rotZ = -groove * 2.2f * env;
                p.scale = Vector2.Lerp(Vector2.one, new Vector2(1.04f - bounce * 0.045f, 0.96f + bounce * 0.055f), env);
                p.squish = (0.04f - bounce * 0.06f) * env;
                p.swayLean = groove * 8f * env;
                p.waveAmp = 4.2f * env;
                p.waveFreq = 4.8f;

                p.earL = (10f + doubleBeat * 10f) * env;
                p.earR = (10f - doubleBeat * 10f) * env;
                p.earTiltL = (0.08f + doubleBeat * 0.28f) * env;
                p.earTiltR = (-0.08f + doubleBeat * 0.28f) * env;
                p.earTwitchAmp = 1.65f;

                p.happySmile = 0.95f * env;
                p.eyeSparkle = 0.92f * env;
                p.tailSpeed = 3.9f;
                p.tailAmp = 24f;

                if (actionFxStage == 0 && u >= 0.45f)
                {
                    actionFxStage = 1;
                    SpawnBurstParticles(3, includeHearts: true);
                }
                break;
            }
        }
    }

    private void EvaluateMergeActionPose(float u, ref EvaluatedPose p)
    {
        float env = SmoothEnvelope(u, 0.10f, 0.82f);

        switch (activeMergeAction)
        {
            case CatMergeAction.JoyHopCheer:
            {
                // Crisp light marshmallow hop (+18px) & plush landing cushion
                float hop = HopPulse(u, 0.06f, 0.56f);
                float land = LandPulse(u, 0.56f, 0.18f);

                p.posOffset = new Vector2(mergeDirectionSign * 5f * hop, hop * 18f);
                p.rotZ = -mergeDirectionSign * 1.8f * hop;
                p.scale = new Vector2(1f - hop * 0.04f + land * 0.06f, 1f + hop * 0.06f - land * 0.06f);
                p.squish = hop * 0.08f - land * 0.08f;
                p.earL = (12f * env) + (hop * 8f);
                p.earR = (12f * env) + (hop * 8f);
                p.earTiltL = -0.14f * hop;
                p.earTiltR = 0.14f * hop;
                p.earTwitchAmp = 1.4f;
                p.blinkL = 0.95f * env;
                p.blinkR = 0.95f * env;
                p.happySmile = 0.95f * env;
                p.tailSpeed = 4.0f;
                p.tailAmp = 23f;

                if (!mergeImpulseFired && u >= 0.54f && showPedestalAndClouds)
                {
                    mergeImpulseFired = true;
                    pedestalDipVel -= 48f;
                }
                break;
            }

            case CatMergeAction.TwirlJellyWave:
            {
                // Smooth soft jelly shimmy + subtle +/-2.6 deg curious head bob & starry eyes
                float wave = Mathf.Sin(u * Mathf.PI * 2.5f);
                float bounce = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f));

                p.posOffset = new Vector2(wave * 6f * env, bounce * 13f * env);
                p.rotZ = -wave * 2.6f * env;
                p.scale = Vector2.Lerp(Vector2.one, new Vector2(1.035f - bounce * 0.045f, 0.965f + bounce * 0.055f), env);
                p.waveAmp = 5.5f * env;
                p.waveFreq = 4.6f;
                p.swayLean = wave * 9f * env;
                p.earL = (8f + wave * 12f) * env;
                p.earR = (8f - wave * 12f) * env;
                p.earTiltL = wave * 0.24f * env;
                p.earTiltR = wave * 0.24f * env;
                p.earTwitchAmp = 1.5f;
                p.eyeSparkle = 0.92f * env;
                p.happySmile = 0.80f * env;
                p.tailSpeed = 4.5f;
                p.tailAmp = 26f;
                break;
            }

            case CatMergeAction.SuperPowerPounce:
            {
                // Soft anticipation dip -> clean +26px joyful leap & soft island bounce
                float squat = SmoothTriangle(u, 0.00f, 0.14f, 0.25f);
                float leap = HopPulse(u, 0.22f, 0.66f);
                float land = LandPulse(u, 0.66f, 0.18f);

                p.posOffset = new Vector2(mergeDirectionSign * 6f * leap, -4f * squat + 26f * leap);
                p.rotZ = -mergeDirectionSign * 2.5f * leap;
                p.scale = new Vector2(
                    1f + 0.07f * squat - 0.05f * leap + 0.08f * land,
                    1f - 0.085f * squat + 0.075f * leap - 0.08f * land);
                p.squish = -0.10f * squat + 0.10f * leap - 0.10f * land;
                p.earL = -10f * squat + 20f * leap;
                p.earR = -10f * squat + 20f * leap;
                p.earTiltL = 0.24f * squat - 0.16f * leap;
                p.earTiltR = -0.24f * squat + 0.16f * leap;
                p.earTwitchAmp = 1.5f;
                p.eyeSparkle = (1f - squat) * env;
                p.mouthOpen = leap * 0.58f;
                p.happySmile = (1f - leap) * env;
                if (land > 0.15f)
                {
                    p.blinkL = 0.95f;
                    p.blinkR = 0.95f;
                }
                p.tailSpeed = 4.8f;
                p.tailAmp = 27f;

                if (!mergeImpulseFired && u >= 0.64f)
                {
                    mergeImpulseFired = true;
                    pokeGlow = 0.90f;
                    if (showPedestalAndClouds)
                    {
                        pedestalDipVel -= 75f;
                    }
                    SpawnBurstParticles(3, includeHearts: true);
                }
                break;
            }

            case CatMergeAction.ComboPartyDance:
            {
                // Smooth 2-beat celebratory sway (capped at +/-3.0 deg!) + cheerful winks & hearts
                float partyBeat = Mathf.Sin(u * Mathf.PI * 3f);
                float hop = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f));

                p.posOffset = new Vector2(partyBeat * 9f * env, hop * 20f * env);
                p.rotZ = -partyBeat * 3.0f * env;
                p.scale = Vector2.Lerp(Vector2.one, new Vector2(1.04f - hop * 0.05f, 0.96f + hop * 0.06f), env);
                p.waveAmp = 5.5f * env;
                p.waveFreq = 5.0f;
                p.earL = (10f + partyBeat * 10f) * env;
                p.earR = (10f - partyBeat * 10f) * env;
                p.earTiltL = partyBeat * 0.26f * env;
                p.earTiltR = partyBeat * 0.26f * env;
                p.earTwitchAmp = 1.6f;
                p.blinkL = partyBeat > 0.15f ? 0.94f * env : 0f;
                p.blinkR = partyBeat < -0.15f ? 0.94f * env : 0f;
                p.happySmile = 0.95f * env;
                p.eyeSparkle = 0.90f * env;
                p.tailSpeed = 5.0f;
                p.tailAmp = 28f;

                if (!mergeImpulseFired && u >= 0.50f && showPedestalAndClouds)
                {
                    mergeImpulseFired = true;
                    pedestalDipVel -= 65f;
                    SpawnBurstParticles(3, includeHearts: true);
                }
                break;
            }

            case CatMergeAction.MegaFeverBurst:
            {
                // Smooth grand combo glow + double buoyant bounce (capped at +/-3.4 deg!) + confetti
                float rave = Mathf.Sin(u * Mathf.PI * 3f);
                float doubleHop = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f));

                p.posOffset = new Vector2(rave * 10f * env, doubleHop * 28f * env);
                p.rotZ = -rave * 3.4f * env;
                p.scale = Vector2.Lerp(Vector2.one, new Vector2(1.05f - doubleHop * 0.06f, 0.95f + doubleHop * 0.075f), env);
                p.waveAmp = 6.5f * env;
                p.waveFreq = 5.2f;
                p.earL = 18f * env;
                p.earR = 18f * env;
                p.earTiltL = rave * 0.22f * env;
                p.earTiltR = -rave * 0.22f * env;
                p.earTwitchAmp = 1.75f;
                p.mouthOpen = doubleHop * 0.55f * env;
                p.happySmile = 0.95f * env;
                p.eyeSparkle = 1.0f * env;
                p.blinkL = doubleHop < 0.25f ? 0.95f * env : 0f;
                p.blinkR = doubleHop < 0.25f ? 0.95f * env : 0f;
                p.tailSpeed = 5.4f;
                p.tailAmp = 30f;
                pokeGlow = Mathf.Max(pokeGlow, 0.80f * env);

                if (!mergeImpulseFired && u >= 0.45f)
                {
                    mergeImpulseFired = true;
                    if (showPedestalAndClouds)
                    {
                        pedestalDipVel -= 85f;
                    }
                    SpawnBurstParticles(5, includeHearts: true);
                }
                break;
            }
        }
    }

    private void UpdateRigAndSoftBodySprings(float dt, in EvaluatedPose targetPose)
    {
        // Silky, weighted plush interpolation (zero jitter)
        rigPosCurrent = Vector2.Lerp(rigPosCurrent, targetPose.posOffset, dt * 8.5f);
        rigRotCurrent = Mathf.LerpAngle(rigRotCurrent, targetPose.rotZ, dt * 8.0f);
        rigScaleCurrent = Vector2.Lerp(rigScaleCurrent, targetPose.scale, dt * 9.5f);

        if (externalFocusTimer > 0f)
        {
            externalFocusTimer = Mathf.Max(0f, externalFocusTimer - dt);
        }

        // Gaze update (explicit action override vs cursor/ball tracking vs gentle random wander)
        if (targetPose.hasGazeOverride)
        {
            gazeTarget = targetPose.gazeOverride;
        }
        else if (pointerActiveTimer <= 0f && externalFocusTimer <= 0f)
        {
            idleGazeTimer -= dt;
            if (idleGazeTimer <= 0f)
            {
                idleGazeTimer = UnityEngine.Random.Range(1.5f, 3.3f);
                gazeTarget = new Vector2(UnityEngine.Random.Range(-0.72f, 0.72f), UnityEngine.Random.Range(-0.45f, 0.45f));
            }
        }
        float gazeSmooth = externalFocusTimer > 0f ? 0.11f : 0.24f;
        gazeCurrent = Vector2.SmoothDamp(gazeCurrent, gazeTarget, ref gazeVel, gazeSmooth, 6.5f, dt);

        // 1. Damped gelatin belly squish spring
        float squishAcc = 92f * (targetPose.squish - squishDisp) - 7.6f * squishVel;
        squishVel += squishAcc * dt;
        squishDisp = Mathf.Clamp(squishDisp + squishVel * dt, -0.26f, 0.26f);

        // 2. Smooth fluid spine sway spring
        float desiredSway = targetSwayLean + targetPose.swayLean;
        float swayAcc = 48f * (desiredSway - swayDisp) - 7.0f * swayVel;
        swayVel += swayAcc * dt;
        swayDisp = Mathf.Clamp(swayDisp + swayVel * dt, -44f, 44f);

        // 3. Soft finger-poke spring recovery & bioluminescent glow decay
        float pokeAcc = 125f * (0f - pokeForceDisp) - 8.2f * pokeForceVel;
        pokeForceVel += pokeAcc * dt;
        pokeForceDisp = Mathf.Clamp(pokeForceDisp + pokeForceVel * dt, -38f, 38f);

        pokeRipple = Mathf.MoveTowards(pokeRipple, 0f, dt * 0.022f);
        pokePhase += dt * 15f;
        pokeGlow = Mathf.MoveTowards(pokeGlow, 0f, dt * 0.85f);

        // 4. Independent smooth shader ear perks, pivot tilts & twitch intensity
        earPerkL = Mathf.Lerp(earPerkL, earTargetL + targetPose.earL, dt * 11f);
        earPerkR = Mathf.Lerp(earPerkR, earTargetR + targetPose.earR, dt * 11f);
        earTargetL = Mathf.MoveTowards(earTargetL, 0f, dt * 15f);
        earTargetR = Mathf.MoveTowards(earTargetR, 0f, dt * 15f);

        earTiltCurrentL = Mathf.Lerp(earTiltCurrentL, earTiltTargetL + targetPose.earTiltL, dt * 12f);
        earTiltCurrentR = Mathf.Lerp(earTiltCurrentR, earTiltTargetR + targetPose.earTiltR, dt * 12f);
        earTiltTargetL = Mathf.MoveTowards(earTiltTargetL, 0f, dt * 0.45f);
        earTiltTargetR = Mathf.MoveTowards(earTiltTargetR, 0f, dt * 0.45f);

        earTwitchBoost = Mathf.MoveTowards(earTwitchBoost, 0f, dt * 0.9f);
        earTwitchAmpCurrent = Mathf.Lerp(earTwitchAmpCurrent, targetPose.earTwitchAmp + earTwitchBoost, dt * 10f);

        // 5. Dance wave + Tail velocity
        jellyWaveAmp = Mathf.Lerp(jellyWaveAmp, targetPose.waveAmp, dt * 10f);
        jellyWaveFreq = Mathf.Lerp(jellyWaveFreq, targetPose.waveFreq, dt * 8f);
        tailSpeedCurrent = Mathf.Lerp(tailSpeedCurrent, targetPose.tailSpeed, dt * 6.5f);
        tailAmpCurrent = Mathf.Lerp(tailAmpCurrent, targetPose.tailAmp, dt * 6.5f);

        // 6. Island sanctuary cushion recoil on merges/celebrations
        float dipAcc = 95f * (0f - pedestalDipDisp) - 7.5f * pedestalDipVel;
        pedestalDipVel += dipAcc * dt;
        pedestalDipDisp = Mathf.Clamp(pedestalDipDisp + pedestalDipVel * dt, -28f, 20f);
    }

    private void UpdateFacialExpressions(float dt, in EvaluatedPose targetPose)
    {
        if (blinkAnim >= 0f)
        {
            blinkAnim += dt * 4.5f;
            if (blinkAnim >= 1f)
            {
                blinkAnim = -1f;
                blinkTimer = UnityEngine.Random.Range(2.2f, 4.4f);
            }
        }
        else
        {
            blinkTimer -= dt;
            if (blinkTimer <= 0f) blinkAnim = 0f;
        }

        float blinkEnvelope = blinkAnim >= 0f ? Mathf.Sin(blinkAnim * Mathf.PI) : 0f;

        float targetBlinkL = targetPose.blinkL >= 0f ? targetPose.blinkL : blinkEnvelope;
        float targetBlinkR = targetPose.blinkR >= 0f ? targetPose.blinkR : blinkEnvelope;

        blinkL = Mathf.Lerp(blinkL, targetBlinkL, dt * 13f);
        blinkR = Mathf.Lerp(blinkR, targetBlinkR, dt * 13f);
        happySmile = Mathf.Lerp(happySmile, targetPose.happySmile, dt * 9f);
        mouthOpen = Mathf.Lerp(mouthOpen, targetPose.mouthOpen, dt * 11f);
        sleepyDroop = Mathf.Lerp(sleepyDroop, targetPose.sleepyDroop, dt * 9f);
        eyeSparkle = Mathf.Lerp(eyeSparkle, targetPose.eyeSparkle, dt * 10f);

        float targetPanic = (contextMode == MascotContextMode.Gameplay && isDangerActive)
            ? Mathf.Lerp(0.55f, 1.0f, dangerUrgency)
            : 0f;
        float targetAlert = (contextMode == MascotContextMode.Gameplay && isBossActive && !isDangerActive)
            ? (isBossFreezeImminent ? 1.0f : 0.78f)
            : 0f;
        float targetFever = (contextMode == MascotContextMode.Gameplay && isFeverActive) ? 1.0f : 0f;

        panicAmount = Mathf.Lerp(panicAmount, targetPanic, dt * 10f);
        alertAngry = Mathf.Lerp(alertAngry, targetAlert, dt * 8f);
        feverAmount = Mathf.Lerp(feverAmount, targetFever, dt * 7f);
    }

    private void PushShaderUniforms()
    {
        Vector4 parallax = new Vector4(
            gazeCurrent.x + Mathf.Sin(phaseTime * 0.45f) * 0.25f,
            gazeCurrent.y + Mathf.Cos(phaseTime * 0.38f) * 0.18f,
            0f, 0f);

        float whiskerFlex = Mathf.Sin(phaseTime * 1.9f) * 0.002f + Mathf.Abs(pokeForceDisp) * 0.00045f + happySmile * 0.004f;

        if (bodyJellyMat != null)
        {
            bodyJellyMat.SetFloat(PropCustomTime, phaseTime);
            bodyJellyMat.SetFloat(PropSquishAmount, squishDisp);
            bodyJellyMat.SetFloat(PropSwayLean, swayDisp);
            bodyJellyMat.SetFloat(PropEarPerkL, earPerkL);
            bodyJellyMat.SetFloat(PropEarPerkR, earPerkR);
            bodyJellyMat.SetFloat(PropEarTiltL, earTiltCurrentL);
            bodyJellyMat.SetFloat(PropEarTiltR, earTiltCurrentR);
            bodyJellyMat.SetFloat(PropEarTwitchAmp, earTwitchAmpCurrent);

            bodyJellyMat.SetVector(PropPokeUV, new Vector4(pokeUV.x, pokeUV.y, 0f, 0f));
            bodyJellyMat.SetFloat(PropPokeForce, pokeForceDisp);
            bodyJellyMat.SetFloat(PropPokeRipple, pokeRipple);
            bodyJellyMat.SetFloat(PropPokePhase, pokePhase);
            bodyJellyMat.SetFloat(PropPokeGlow, pokeGlow);

            bodyJellyMat.SetColor(PropAuroraColor, currentAuroraColor);
            bodyJellyMat.SetColor(PropRimGlowColor, currentRimColor);
            bodyJellyMat.SetVector(PropParallaxOffset, parallax);

            bodyJellyMat.SetVector(PropGazeOffset, new Vector4(gazeCurrent.x, gazeCurrent.y, 0f, 0f));
            bodyJellyMat.SetFloat(PropBlinkL, blinkL);
            bodyJellyMat.SetFloat(PropBlinkR, blinkR);
            bodyJellyMat.SetFloat(PropHappySmile, happySmile);
            bodyJellyMat.SetFloat(PropWhiskerFlex, whiskerFlex);

            bodyJellyMat.SetFloat(PropJellyWaveAmp, jellyWaveAmp);
            bodyJellyMat.SetFloat(PropJellyWaveFreq, jellyWaveFreq);
            bodyJellyMat.SetFloat(PropMouthOpen, mouthOpen);
            bodyJellyMat.SetFloat(PropSleepyDroop, sleepyDroop);
            bodyJellyMat.SetFloat(PropEyeSparkle, eyeSparkle);
            bodyJellyMat.SetFloat(PropPanicAmount, panicAmount);
            bodyJellyMat.SetFloat(PropAlertAngry, alertAngry);
            bodyJellyMat.SetFloat(PropFeverAmount, feverAmount);
        }

        if (tailJellyMat != null)
        {
            tailJellyMat.SetFloat(PropCustomTime, phaseTime);
            tailJellyMat.SetFloat(PropTailSpeed, tailSpeedCurrent);
            tailJellyMat.SetFloat(PropTailAmp, tailAmpCurrent);
            tailJellyMat.SetColor(PropAuroraColor, currentAuroraColor);
            tailJellyMat.SetColor(PropRimGlowColor, currentRimColor);
        }

        float sanctuaryBob = showPedestalAndClouds ? (Mathf.Sin(phaseTime * 0.9f) * 4.5f + pedestalDipDisp) : 0f;

        if (motionPivotRect != null)
        {
            motionPivotRect.anchoredPosition = new Vector2(rigPosCurrent.x, PawPivotBasePos.y + rigPosCurrent.y + sanctuaryBob);
            motionPivotRect.localRotation = Quaternion.Euler(0f, 0f, rigRotCurrent);
            motionPivotRect.localScale = new Vector3(rigScaleCurrent.x, rigScaleCurrent.y, 1f);
        }

        if (shadowRect != null)
        {
            float hopHeight = Mathf.Max(0f, rigPosCurrent.y);
            float hopShrink = 1f - Mathf.Clamp01(hopHeight / 95f) * 0.34f;
            shadowRect.anchoredPosition = new Vector2(rigPosCurrent.x * 0.45f, ShadowBasePos.y + sanctuaryBob);
            shadowRect.localScale = new Vector3(rigScaleCurrent.x * hopShrink, hopShrink, 1f);
            if (shadowImage != null)
            {
                Color sc = shadowImage.color;
                sc.a = 0.24f * hopShrink;
                shadowImage.color = sc;
            }
        }

        if (islandRect != null && showPedestalAndClouds)
        {
            islandRect.anchoredPosition = new Vector2(0f, -468f + sanctuaryBob);
        }
        if (pedestalGlowRect != null && pedestalGlowImage != null && showPedestalAndClouds)
        {
            pedestalGlowRect.anchoredPosition = new Vector2(0f, -305f + sanctuaryBob);
            float pScale = 1f + Mathf.Sin(phaseTime * 1.8f) * 0.04f + pokeGlow * 0.08f;
            pedestalGlowRect.localScale = new Vector3(pScale, pScale, 1f);
            Color padCol = Color.Lerp(currentAuroraColor, currentRimColor, 0.5f + 0.5f * Mathf.Sin(phaseTime * 1.1f));
            padCol.a = 0.36f + pokeGlow * 0.16f;
            pedestalGlowImage.color = padCol;
        }

        if (cloudLeftRect != null && showPedestalAndClouds)
        {
            cloudLeftRect.anchoredPosition = new Vector2(-395f + Mathf.Sin(phaseTime * 0.32f) * 14f, -325f + Mathf.Cos(phaseTime * 0.45f) * 4f);
        }
        if (cloudRightRect != null && showPedestalAndClouds)
        {
            cloudRightRect.anchoredPosition = new Vector2(405f + Mathf.Cos(phaseTime * 0.28f) * 14f, -310f + Mathf.Sin(phaseTime * 0.42f) * 4f);
        }
        if (cloudTopLeftRect != null && showPedestalAndClouds)
        {
            cloudTopLeftRect.anchoredPosition = new Vector2(-365f + Mathf.Cos(phaseTime * 0.24f) * 12f, 355f + Mathf.Sin(phaseTime * 0.38f) * 3f);
        }
        if (cloudTopRightRect != null && showPedestalAndClouds)
        {
            cloudTopRightRect.anchoredPosition = new Vector2(375f + Mathf.Sin(phaseTime * 0.26f) * 12f, 330f + Mathf.Cos(phaseTime * 0.35f) * 3f);
        }

        if (auraRect != null && auraImage != null)
        {
            float auraScale = 1f + Mathf.Sin(phaseTime * 1.2f) * 0.025f + pokeGlow * 0.06f;
            auraRect.localScale = new Vector3(auraScale, auraScale, 1f);
            Color ac = Color.Lerp(currentAuroraColor, currentRimColor, 0.5f + 0.5f * Mathf.Sin(phaseTime * 0.8f));
            ac.a = 0.14f + pokeGlow * 0.15f;
            auraImage.color = ac;
        }

        if (fxOverlayRect != null && rootRect != null)
        {
            fxOverlayRect.anchoredPosition = rootRect.anchoredPosition;
            fxOverlayRect.localScale = Vector3.one * visualScale;
        }

        if (curiousFireflyRect != null && curiousFireflyImage != null)
        {
            bool showFirefly = contextMode == MascotContextMode.MainMenu && !isPlayingMergeAction && isPlayingIdleAction && activeIdleAction == CatIdleAction.BounceLookAround;
            if (curiousFireflyRect.gameObject.activeSelf != showFirefly)
            {
                curiousFireflyRect.gameObject.SetActive(showFirefly);
            }
            if (showFirefly)
            {
                float u = Mathf.Clamp01(idleActionTimer / Mathf.Max(0.1f, idleActionDuration));
                float fade = SmoothEnvelope(u, 0.15f, 0.82f);
                float fx = -Mathf.Sin(u * Mathf.PI * 2f) * 235f;
                float fy = 265f + Mathf.Cos(u * Mathf.PI * 4f) * 42f + sanctuaryBob;
                curiousFireflyRect.anchoredPosition = new Vector2(fx, fy);
                curiousFireflyRect.localRotation = Quaternion.Euler(0f, 0f, phaseTime * 75f);
                curiousFireflyRect.localScale = Vector3.one * (0.85f + 0.22f * Mathf.Sin(phaseTime * 7f)) * fade;
                Color fc = StarGold;
                fc.a = fade;
                curiousFireflyImage.color = fc;
            }
        }
    }

    private RectTransform BuildCloud(string name, Sprite sprite, Vector2 pos, Vector2 size, bool flipX, Color tint)
    {
        RectTransform rt = CreateRect(name, stageRect, pos, size);
        rt.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = tint;
        img.raycastTarget = false;
        return rt;
    }

    private void ApplySceneryVisibility()
    {
        if (islandRect != null) islandRect.gameObject.SetActive(showPedestalAndClouds);
        if (pedestalGlowRect != null) pedestalGlowRect.gameObject.SetActive(showPedestalAndClouds);
        if (cloudLeftRect != null) cloudLeftRect.gameObject.SetActive(showPedestalAndClouds);
        if (cloudRightRect != null) cloudRightRect.gameObject.SetActive(showPedestalAndClouds);
        if (cloudTopLeftRect != null) cloudTopLeftRect.gameObject.SetActive(showPedestalAndClouds);
        if (cloudTopRightRect != null) cloudTopRightRect.gameObject.SetActive(showPedestalAndClouds);
    }

    private void UpdateOrbitAndBurstParticles(float dt)
    {
        for (int i = 0; i < orbitStars.Count; i++)
        {
            OrbitStar st = orbitStars[i];
            if (st.rect == null) continue;

            float t = phaseTime + st.phaseOffset;
            st.rect.anchoredPosition = st.basePos + new Vector2(
                Mathf.Cos(t * 0.7f) * 4f + swayDisp * 0.35f,
                Mathf.Sin(t * 1.2f) * st.bobAmp);
            st.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 10f);
            float twinkle = 0.86f + 0.16f * Mathf.Sin(t * 2.1f) + pokeGlow * 0.25f;
            st.rect.localScale = Vector3.one * twinkle;
        }

        for (int i = activeParticles.Count - 1; i >= 0; i--)
        {
            FloatingSparkle p = activeParticles[i];
            p.lifetime += dt;
            if (p.lifetime >= p.maxLifetime || p.rect == null || p.image == null)
            {
                if (p.rect != null) Destroy(p.rect.gameObject);
                activeParticles.RemoveAt(i);
                continue;
            }

            float norm = p.lifetime / p.maxLifetime;
            float swayVelX = p.isHeart
                ? Mathf.Cos(p.lifetime * p.swayFreq + p.swayPhase) * p.swayAmp
                : 0f;
            p.rect.anchoredPosition += new Vector2(p.velocity.x + swayVelX, p.velocity.y) * dt;

            if (p.isHeart)
            {
                p.velocity.x *= Mathf.Clamp01(1f - dt * 2.2f);
                p.velocity.y += 38f * dt;
                float tilt = Mathf.Sin(p.lifetime * p.swayFreq + p.swayPhase) * p.tiltAmp;
                p.rect.localRotation = Quaternion.Euler(0f, 0f, tilt);

                float popScale = norm < 0.16f
                    ? Mathf.Lerp(0.18f, 1.26f, Smooth01(norm / 0.16f))
                    : (norm < 0.30f
                        ? Mathf.Lerp(1.26f, 1.0f, Smooth01((norm - 0.16f) / 0.14f))
                        : Mathf.Lerp(1.0f, 0.72f, (norm - 0.30f) / 0.70f));
                p.rect.localScale = Vector3.one * popScale;
            }
            else
            {
                p.velocity.y += 24f * dt;
                p.rect.Rotate(0f, 0f, p.spinSpeed * dt);

                float popScale = norm < 0.2f ? Mathf.Lerp(0.3f, 1.1f, norm / 0.2f) : Mathf.Lerp(1.1f, 0.45f, (norm - 0.2f) / 0.8f);
                p.rect.localScale = Vector3.one * popScale;
            }

            Color c = p.baseColor;
            float fadeIn = norm < 0.10f ? norm / 0.10f : 1f;
            float fadeOut = norm > 0.58f ? Mathf.Clamp01(1f - (norm - 0.58f) / 0.42f) : 1f;
            c.a = p.baseColor.a * fadeIn * fadeOut;
            p.image.color = c;
            activeParticles[i] = p;
        }

        UpdateHomeBubblesAndSpeech(dt);
        UpdateAccessoryMotion();
    }

    private bool TryGetFxLocalPosition(PointerEventData eventData, out Vector2 localPos)
    {
        localPos = Vector2.zero;
        RectTransform targetRect = fxOverlayRect != null ? fxOverlayRect : stageRect;
        if (eventData == null || targetRect == null) return false;
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            targetRect, eventData.position, eventData.pressEventCamera, out localPos);
    }

    private Vector2 BodyUVToFxLocal(Vector2 uv)
    {
        return BodyOffsetFromPivot + PawPivotBasePos + new Vector2(
            (uv.x - 0.5f) * BodyRectSize.x,
            (uv.y - 0.5f) * BodyRectSize.y);
    }

    private void SpawnHeartTapBurst(Vector2 originLocal, int heartCount, bool includeSparkles)
    {
        EnsureFxOverlayLayer();
        RectTransform fxParent = fxOverlayRect != null ? fxOverlayRect : stageRect;
        if (fxParent == null) return;
        fxParent.SetAsLastSibling();

        Color[] heartPalette =
        {
            new Color(1.00f, 0.34f, 0.58f, 1.0f), // Hot Rose
            new Color(1.00f, 0.48f, 0.62f, 1.0f), // Coral Pink
            new Color(1.00f, 0.60f, 0.80f, 1.0f), // Cotton Candy
            new Color(1.00f, 0.56f, 0.48f, 1.0f), // Warm Peach Love
            new Color(0.96f, 0.38f, 0.84f, 1.0f), // Berry Magenta
        };

        for (int i = 0; i < heartCount; i++)
        {
            if (activeParticles.Count >= 32) break;

            float angle = Mathf.Lerp(-1.15f, 1.15f, heartCount <= 1 ? 0.5f : i / (float)(heartCount - 1))
                        + UnityEngine.Random.Range(-0.22f, 0.22f);
            float speed = UnityEngine.Random.Range(85f, 185f);

            bool isHero = (i == 0 || i == heartCount / 2);
            float sz = isHero
                ? UnityEngine.Random.Range(54f, 68f)
                : (i % 3 == 0 ? UnityEngine.Random.Range(26f, 34f) : UnityEngine.Random.Range(38f, 48f));

            Vector2 spawnOffset = new Vector2(
                UnityEngine.Random.Range(-38f, 38f),
                UnityEngine.Random.Range(-16f, 34f));

            GameObject go = new GameObject("JellyTapHeartFX");
            go.transform.SetParent(fxParent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = originLocal + spawnOffset;
            rt.sizeDelta = new Vector2(sz, sz);
            rt.localScale = Vector3.one * 0.2f;

            Image img = go.AddComponent<Image>();
            img.sprite = GetHeartSprite();
            img.raycastTarget = false;
            Color col = heartPalette[(i + UnityEngine.Random.Range(0, heartPalette.Length)) % heartPalette.Length];
            img.color = col;

            activeParticles.Add(new FloatingSparkle
            {
                rect = rt,
                image = img,
                velocity = new Vector2(Mathf.Sin(angle) * speed * 1.15f, Mathf.Cos(angle) * speed * 0.85f + 95f),
                lifetime = 0f,
                maxLifetime = UnityEngine.Random.Range(1.10f, 1.65f),
                spinSpeed = 0f,
                swayAmp = UnityEngine.Random.Range(28f, 56f),
                swayFreq = UnityEngine.Random.Range(4.0f, 6.2f),
                swayPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                tiltAmp = UnityEngine.Random.Range(12f, 22f),
                isHeart = true,
                baseColor = col
            });
        }

        if (includeSparkles)
        {
            for (int s = 0; s < 3; s++)
            {
                if (activeParticles.Count >= 34) break;

                GameObject go = new GameObject("JellyTapSparkleFX");
                go.transform.SetParent(fxParent, false);
                RectTransform rt = go.AddComponent<RectTransform>();
                rt.anchoredPosition = originLocal + new Vector2(UnityEngine.Random.Range(-75f, 75f), UnityEngine.Random.Range(-25f, 55f));
                float sz = UnityEngine.Random.Range(20f, 30f);
                rt.sizeDelta = new Vector2(sz, sz);

                Image img = go.AddComponent<Image>();
                img.sprite = GetFourPointStarSprite();
                img.raycastTarget = false;
                Color col = s == 1 ? new Color(1f, 0.78f, 0.92f, 0.95f) : StarGold;
                img.color = col;

                activeParticles.Add(new FloatingSparkle
                {
                    rect = rt,
                    image = img,
                    velocity = new Vector2(UnityEngine.Random.Range(-90f, 90f), UnityEngine.Random.Range(75f, 150f)),
                    lifetime = 0f,
                    maxLifetime = UnityEngine.Random.Range(0.75f, 1.10f),
                    spinSpeed = UnityEngine.Random.Range(-160f, 160f),
                    isHeart = false,
                    baseColor = col
                });
            }
        }
    }

    private void SpawnBurstParticles(int count, bool includeHearts)
    {
        RectTransform fxParent = (contextMode == MascotContextMode.MainMenu && fxOverlayRect != null)
            ? fxOverlayRect
            : stageRect;
        if (fxParent == null) return;

        for (int i = 0; i < count; i++)
        {
            if (activeParticles.Count >= 26) break;

            bool isHeart = includeHearts && (i % 2 == 0);
            GameObject go = new GameObject(isHeart ? "JellyHeartFX" : "JellyStarFX");
            go.transform.SetParent(fxParent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(UnityEngine.Random.Range(-210f, 210f), UnityEngine.Random.Range(40f, 240f) + rigPosCurrent.y);
            float sz = isHeart ? UnityEngine.Random.Range(34f, 48f) : UnityEngine.Random.Range(22f, 34f);
            rt.sizeDelta = new Vector2(sz, sz);

            Image img = go.AddComponent<Image>();
            img.sprite = isHeart ? GetHeartSprite() : GetFourPointStarSprite();
            img.raycastTarget = false;
            Color col = isHeart
                ? new Color(1.0f, 0.46f, 0.66f, 0.98f)
                : (i % 3 == 0 ? StarGold : currentAuroraColor);
            img.color = col;

            activeParticles.Add(new FloatingSparkle
            {
                rect = rt,
                image = img,
                velocity = new Vector2(UnityEngine.Random.Range(-55f, 55f), UnityEngine.Random.Range(85f, 145f)),
                lifetime = 0f,
                maxLifetime = UnityEngine.Random.Range(1.05f, 1.45f),
                spinSpeed = isHeart ? 0f : UnityEngine.Random.Range(-95f, 95f),
                swayAmp = isHeart ? UnityEngine.Random.Range(22f, 40f) : 0f,
                swayFreq = isHeart ? UnityEngine.Random.Range(3.5f, 5.2f) : 0f,
                swayPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                tiltAmp = isHeart ? 14f : 0f,
                isHeart = isHeart,
                baseColor = col
            });
        }
    }

    private void HandleThemeChanged(ThemeDataSO _)
    {
        ApplyThemePalette(instant: false);
    }

    private void ApplyThemePalette(bool instant)
    {
        ThemeDataSO theme = ThemeManager.HasInstance ? ThemeManager.Instance.CurrentTheme : null;
        if (theme != null)
        {
            currentAuroraColor = Color.Lerp(theme.wallColor, new Color(0.28f, 0.90f, 1.0f, 1f), 0.50f);
            currentAuroraColor.a = 1f;
            currentRimColor = Color.Lerp(theme.dangerLineColor, new Color(0.86f, 0.54f, 1.0f, 1f), 0.55f);
            currentRimColor.a = 1f;
        }
        else
        {
            currentAuroraColor = new Color(0.28f, 0.90f, 1.0f, 1f);
            currentRimColor = new Color(0.86f, 0.54f, 1.0f, 1f);
        }

        // Subtle Time-of-Day Belly Aura tint (Morning Sunrise / Day Sky / Evening Coral / Midnight Aurora)
        int hour = DateTime.Now.Hour;
        Color todAurora;
        Color todRim;
        if (hour >= 5 && hour < 11)
        {
            todAurora = new Color(0.98f, 0.78f, 0.48f, 1f);
            todRim = new Color(1.0f, 0.58f, 0.72f, 1f);
        }
        else if (hour >= 11 && hour < 17)
        {
            todAurora = new Color(0.32f, 0.94f, 1.0f, 1f);
            todRim = new Color(0.55f, 0.74f, 1.0f, 1f);
        }
        else if (hour >= 17 && hour < 21)
        {
            todAurora = new Color(1.0f, 0.54f, 0.68f, 1f);
            todRim = new Color(0.84f, 0.48f, 1.0f, 1f);
        }
        else
        {
            todAurora = new Color(0.24f, 0.86f, 1.0f, 1f);
            todRim = new Color(0.76f, 0.46f, 1.0f, 1f);
        }
        currentAuroraColor = Color.Lerp(currentAuroraColor, todAurora, 0.24f);
        currentAuroraColor.a = 1f;
        currentRimColor = Color.Lerp(currentRimColor, todRim, 0.24f);
        currentRimColor.a = 1f;

        if (instant && bodyJellyMat != null)
        {
            bodyJellyMat.SetColor(PropAuroraColor, currentAuroraColor);
            bodyJellyMat.SetColor(PropRimGlowColor, currentRimColor);
        }
    }

    #region Affection Meter, Accessories, Speech Bubbles & Home Interactive Bubbles

    private void LoadLoveAndAccessories()
    {
        catLovePoints = Mathf.Max(0, PlayerPrefs.GetInt(PREF_LOVE_POINTS, 0));
        catLoveStreakDays = Mathf.Max(1, PlayerPrefs.GetInt(PREF_LOVE_STREAK, 1));
        int rawAcc = PlayerPrefs.GetInt(PREF_EQUIPPED_ACCESSORY, (int)CatAccessoryType.None);
        equippedAccessory = Enum.IsDefined(typeof(CatAccessoryType), rawAcc)
            ? (CatAccessoryType)rawAcc
            : CatAccessoryType.None;

        if (!IsAccessoryUnlocked(equippedAccessory))
        {
            equippedAccessory = CatAccessoryType.None;
        }
        RefreshLoveMeterUI();
    }

    private static int GetUnlockCostForAccessory(CatAccessoryType acc)
    {
        switch (acc)
        {
            case CatAccessoryType.GoldCrown: return 5;
            case CatAccessoryType.CosmicBellCollar: return 15;
            case CatAccessoryType.SleepyNightcap: return 30;
            default: return 0;
        }
    }

    private bool IsAccessoryUnlocked(CatAccessoryType acc)
    {
        return catLovePoints >= GetUnlockCostForAccessory(acc);
    }

    private void AddLovePoint(int delta, bool showBubble)
    {
        if (delta <= 0) return;

        int oldLove = catLovePoints;
        catLovePoints += delta;
        PlayerPrefs.SetInt(PREF_LOVE_POINTS, catLovePoints);

        // Track daily affection streak
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        string lastDate = PlayerPrefs.GetString(PREF_LAST_LOVE_DATE, string.Empty);
        if (lastDate != today)
        {
            if (DateTime.TryParse(lastDate, out DateTime prevDt) &&
                (DateTime.Now.Date - prevDt.Date).TotalDays == 1)
            {
                catLoveStreakDays++;
            }
            else if (!string.IsNullOrEmpty(lastDate))
            {
                catLoveStreakDays = 1;
            }
            PlayerPrefs.SetString(PREF_LAST_LOVE_DATE, today);
            PlayerPrefs.SetInt(PREF_LOVE_STREAK, catLoveStreakDays);
        }

        // Auto-equip newly unlocked accessories with celebration!
        CatAccessoryType unlockedNow = CatAccessoryType.None;
        if (oldLove < 5 && catLovePoints >= 5) unlockedNow = CatAccessoryType.GoldCrown;
        else if (oldLove < 15 && catLovePoints >= 15) unlockedNow = CatAccessoryType.CosmicBellCollar;
        else if (oldLove < 30 && catLovePoints >= 30) unlockedNow = CatAccessoryType.SleepyNightcap;

        if (unlockedNow != CatAccessoryType.None)
        {
            equippedAccessory = unlockedNow;
            PlayerPrefs.SetInt(PREF_EQUIPPED_ACCESSORY, (int)equippedAccessory);
            RefreshAccessoryVisuals();
            SpawnBurstParticles(6, includeHearts: true);
            GameEvents.OnPlaySFX?.Invoke("MissionDone");
            ShowSpeechBubble($"Unlocked {GetAccessoryShortName(unlockedNow)}! ★", 2.1f, StarGold, isPriority: true);
        }
        else if (showBubble && speechBubbleCooldown <= 0f && UnityEngine.Random.value < 0.45f)
        {
            string[] lines = { "Purr~ ♥", "Meow!", "Hehe~", "So cozy!", "Love u! ♥", "Cosmic Kitty!" };
            ShowSpeechBubble(lines[UnityEngine.Random.Range(0, lines.Length)], 1.45f, new Color(1f, 0.56f, 0.78f), isPriority: false);
        }

        PlayerPrefs.Save();
        RefreshLoveMeterUI();
    }

    private void CycleEquippedAccessory()
    {
        CatAccessoryType[] order =
        {
            CatAccessoryType.None,
            CatAccessoryType.GoldCrown,
            CatAccessoryType.CosmicBellCollar,
            CatAccessoryType.SleepyNightcap
        };

        int curIdx = Array.IndexOf(order, equippedAccessory);
        for (int step = 1; step <= order.Length; step++)
        {
            CatAccessoryType next = order[(curIdx + step) % order.Length];
            if (IsAccessoryUnlocked(next))
            {
                equippedAccessory = next;
                PlayerPrefs.SetInt(PREF_EQUIPPED_ACCESSORY, (int)equippedAccessory);
                PlayerPrefs.Save();
                RefreshAccessoryVisuals();
                RefreshLoveMeterUI();
                squishVel -= 0.25f;
                GameEvents.OnPlaySFX?.Invoke("CatLove");
                ShowSpeechBubble(next == CatAccessoryType.None ? "Natural Look~" : $"{GetAccessoryShortName(next)} On! ★", 1.35f, StarGold, isPriority: true);
                return;
            }
        }
    }

    private static string GetAccessoryShortName(CatAccessoryType acc)
    {
        switch (acc)
        {
            case CatAccessoryType.GoldCrown: return "Crown";
            case CatAccessoryType.CosmicBellCollar: return "Bell";
            case CatAccessoryType.SleepyNightcap: return "Cap";
            default: return "None";
        }
    }

    private void BuildAccessoryObjects()
    {
        if (motionPivotRect == null) return;

        // 1. Golden Crown (uses existing project asset Jelly_GoldCrown.png!)
        Sprite crownSprite = Resources.Load<Sprite>("BallMerge/UI/Jelly_GoldCrown");
        if (crownSprite != null)
        {
            accessoryCrownRect = CreateRect("Acc_GoldCrown", motionPivotRect, new Vector2(-6f, 578f), new Vector2(148f, 98f));
            Image crownImg = accessoryCrownRect.gameObject.AddComponent<Image>();
            crownImg.sprite = crownSprite;
            crownImg.preserveAspect = true;
            crownImg.raycastTarget = false;
            accessoryCrownRect.gameObject.SetActive(false);
        }

        // 2. Cosmic Collar & Golden Bell below chin
        accessoryCollarRect = CreateRect("Acc_CosmicBellCollar", motionPivotRect, new Vector2(-6f, 294f), new Vector2(265f, 118f));
        Image collarImg = accessoryCollarRect.gameObject.AddComponent<Image>();
        collarImg.sprite = GetCollarBellSprite();
        collarImg.preserveAspect = true;
        collarImg.raycastTarget = false;
        accessoryCollarRect.gameObject.SetActive(false);

        // 3. Cozy Sleepy Nightcap perched jauntily on left ear
        accessoryNightcapRect = CreateRect("Acc_SleepyNightcap", motionPivotRect, new Vector2(-148f, 594f), new Vector2(188f, 168f));
        accessoryNightcapRect.localRotation = Quaternion.Euler(0f, 0f, 14f);
        Image capImg = accessoryNightcapRect.gameObject.AddComponent<Image>();
        capImg.sprite = GetNightcapSprite();
        capImg.preserveAspect = true;
        capImg.raycastTarget = false;
        accessoryNightcapRect.gameObject.SetActive(false);
    }

    private void RefreshAccessoryVisuals()
    {
        if (accessoryCrownRect != null) accessoryCrownRect.gameObject.SetActive(equippedAccessory == CatAccessoryType.GoldCrown);
        if (accessoryCollarRect != null) accessoryCollarRect.gameObject.SetActive(equippedAccessory == CatAccessoryType.CosmicBellCollar);
        if (accessoryNightcapRect != null) accessoryNightcapRect.gameObject.SetActive(equippedAccessory == CatAccessoryType.SleepyNightcap);
    }

    private void UpdateAccessoryMotion()
    {
        float headOffsetX = swayDisp * 0.72f;
        float headSquishY = squishDisp * 120f;

        if (accessoryCrownRect != null && accessoryCrownRect.gameObject.activeSelf)
        {
            accessoryCrownRect.anchoredPosition = new Vector2(-6f + headOffsetX, 578f + headSquishY + Mathf.Sin(phaseTime * 2.2f) * 3f);
            accessoryCrownRect.localRotation = Quaternion.Euler(0f, 0f, -swayDisp * 0.14f + Mathf.Sin(phaseTime * 1.6f) * 2.5f);
        }
        if (accessoryCollarRect != null && accessoryCollarRect.gameObject.activeSelf)
        {
            accessoryCollarRect.anchoredPosition = new Vector2(-6f + headOffsetX * 0.55f, 294f + headSquishY * 0.45f);
            accessoryCollarRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phaseTime * 3.1f) * 3.0f);
        }
        if (accessoryNightcapRect != null && accessoryNightcapRect.gameObject.activeSelf)
        {
            accessoryNightcapRect.anchoredPosition = new Vector2(-148f + headOffsetX, 594f + headSquishY + earPerkL * 0.5f);
            accessoryNightcapRect.localRotation = Quaternion.Euler(0f, 0f, 14f - swayDisp * 0.18f + Mathf.Sin(phaseTime * 1.9f) * 3f);
        }
    }

    private void BuildHomeLovePillAndBubbles()
    {
        if (fxOverlayRect == null) return;

        // Compact Cat Affection & Accessory Pill (left side of cat paws, unobtrusive)
        loveMeterPillRect = CreateRect("CatLoveMeterPill", fxOverlayRect, new Vector2(-345f, -135f), new Vector2(210f, 74f));
        Image pillBg = loveMeterPillRect.gameObject.AddComponent<Image>();
        pillBg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        pillBg.type = Image.Type.Sliced;
        pillBg.color = new Color(0.14f, 0.10f, 0.28f, 0.88f);
        pillBg.raycastTarget = true;

        Outline pillOutline = loveMeterPillRect.gameObject.AddComponent<Outline>();
        pillOutline.effectColor = new Color(1.0f, 0.48f, 0.78f, 0.85f);
        pillOutline.effectDistance = new Vector2(2f, -2f);

        Button pillBtn = loveMeterPillRect.gameObject.AddComponent<Button>();
        pillBtn.targetGraphic = pillBg;
        pillBtn.onClick.AddListener(CycleEquippedAccessory);

        // Progress bar track
        RectTransform trackRt = CreateRect("LoveTrack", loveMeterPillRect, new Vector2(0f, -18f), new Vector2(182f, 14f));
        Image trackImg = trackRt.gameObject.AddComponent<Image>();
        trackImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        trackImg.type = Image.Type.Sliced;
        trackImg.color = new Color(0.06f, 0.04f, 0.12f, 0.95f);
        trackImg.raycastTarget = false;

        RectTransform fillRt = CreateRect("LoveFill", trackRt, Vector2.zero, new Vector2(176f, 8f));
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(3f, 3f);
        fillRt.offsetMax = new Vector2(-3f, -3f);
        loveMeterFillImage = fillRt.gameObject.AddComponent<Image>();
        loveMeterFillImage.sprite = BallMergeUITheme.GetWhiteSprite();
        loveMeterFillImage.type = Image.Type.Filled;
        loveMeterFillImage.fillMethod = Image.FillMethod.Horizontal;
        loveMeterFillImage.color = new Color(1.0f, 0.42f, 0.72f, 1f);
        loveMeterFillImage.raycastTarget = false;

        GameObject loveTxtGo = new GameObject("LoveText");
        loveTxtGo.transform.SetParent(loveMeterPillRect, false);
        RectTransform ltrt = loveTxtGo.AddComponent<RectTransform>();
        ltrt.anchoredPosition = new Vector2(0f, 14f);
        ltrt.sizeDelta = new Vector2(190f, 26f);
        loveMeterText = loveTxtGo.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(loveMeterText);
        loveMeterText.fontSize = 18f;
        loveMeterText.fontStyle = FontStyles.Bold;
        loveMeterText.color = new Color(1f, 0.84f, 0.94f);
        loveMeterText.alignment = TextAlignmentOptions.Center;
        loveMeterText.raycastTarget = false;

        GameObject accTxtGo = new GameObject("AccessoryBadge");
        accTxtGo.transform.SetParent(loveMeterPillRect, false);
        RectTransform atrt = accTxtGo.AddComponent<RectTransform>();
        atrt.anchoredPosition = new Vector2(0f, -2f);
        atrt.sizeDelta = new Vector2(190f, 20f);
        accessoryBadgeText = accTxtGo.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(accessoryBadgeText);
        accessoryBadgeText.fontSize = 14f;
        accessoryBadgeText.fontStyle = FontStyles.Bold;
        accessoryBadgeText.color = new Color(1f, 0.90f, 0.45f);
        accessoryBadgeText.alignment = TextAlignmentOptions.Center;
        accessoryBadgeText.raycastTarget = false;

        // Three Floating Interactive Cosmic Bubbles on Home Screen
        homeBubbles.Clear();
        Vector2[] bubblePositions =
        {
            new Vector2(-345f, 155f),
            new Vector2(355f, 175f),
            new Vector2(342f, -45f)
        };
        float[] bubbleSizes = { 74f, 66f, 60f };
        Color[] bubbleTints =
        {
            new Color(0.55f, 0.94f, 1.00f, 0.88f),
            new Color(0.95f, 0.65f, 1.00f, 0.88f),
            new Color(1.00f, 0.78f, 0.56f, 0.88f)
        };

        for (int i = 0; i < bubblePositions.Length; i++)
        {
            int idx = i;
            RectTransform brt = CreateRect($"HomeCosmicBubble_{i}", fxOverlayRect, bubblePositions[i], new Vector2(bubbleSizes[i], bubbleSizes[i]));
            Image bImg = brt.gameObject.AddComponent<Image>();
            bImg.sprite = GetBubbleOrbSprite();
            bImg.color = bubbleTints[i];
            bImg.raycastTarget = true;

            Button bBtn = brt.gameObject.AddComponent<Button>();
            bBtn.targetGraphic = bImg;
            bBtn.transition = Selectable.Transition.None;
            bBtn.onClick.AddListener(() => OnHomeBubbleClicked(idx));

            homeBubbles.Add(new HomeInteractiveBubble
            {
                rect = brt,
                image = bImg,
                button = bBtn,
                basePos = bubblePositions[i],
                baseSize = bubbleSizes[i],
                phaseOffset = i * 2.1f,
                orbitAmpX = 14f + i * 3f,
                orbitAmpY = 18f + i * 2f,
                respawnTimer = 0f,
                isPopped = false,
                tint = bubbleTints[i]
            });
        }

        RefreshLoveMeterUI();
        RefreshHomeInteractiveWidgetsVisibility();
    }

    private void RefreshHomeInteractiveWidgetsVisibility()
    {
        bool isHome = contextMode == MascotContextMode.MainMenu;
        if (loveMeterPillRect != null)
        {
            loveMeterPillRect.gameObject.SetActive(isHome);
        }
        for (int i = 0; i < homeBubbles.Count; i++)
        {
            if (homeBubbles[i].rect != null)
            {
                homeBubbles[i].rect.gameObject.SetActive(isHome && !homeBubbles[i].isPopped);
            }
        }
    }

    private void RefreshLoveMeterUI()
    {
        if (loveMeterText == null || loveMeterFillImage == null) return;

        int nextGoal = catLovePoints < 5 ? 5 : (catLovePoints < 15 ? 15 : 30);
        int prevGoal = catLovePoints < 5 ? 0 : (catLovePoints < 15 ? 5 : 15);
        float fill = catLovePoints >= 30
            ? 1f
            : Mathf.Clamp01((catLovePoints - prevGoal) / (float)Mathf.Max(1, nextGoal - prevGoal));

        loveMeterFillImage.fillAmount = fill;
        loveMeterText.text = $"♥ {catLovePoints}  •  {catLoveStreakDays}D";

        if (accessoryBadgeText != null)
        {
            if (catLovePoints < 5) accessoryBadgeText.text = $"CROWN AT 5 ♥";
            else if (catLovePoints < 15) accessoryBadgeText.text = $"{GetAccessoryShortName(equippedAccessory).ToUpperInvariant()} • BELL @15";
            else if (catLovePoints < 30) accessoryBadgeText.text = $"{GetAccessoryShortName(equippedAccessory).ToUpperInvariant()} • CAP @30";
            else accessoryBadgeText.text = $"STYLE: {GetAccessoryShortName(equippedAccessory).ToUpperInvariant()} (TAP)";
        }
    }

    private void OnHomeBubbleClicked(int index)
    {
        if (index < 0 || index >= homeBubbles.Count) return;
        HomeInteractiveBubble b = homeBubbles[index];
        if (b.isPopped || b.rect == null) return;

        Vector2 popPos = b.rect.anchoredPosition;
        b.isPopped = true;
        b.respawnTimer = 1.65f;
        b.rect.gameObject.SetActive(false);
        homeBubbles[index] = b;

        SpawnHeartTapBurst(popPos, heartCount: 4, includeSparkles: true);
        AddLovePoint(1, showBubble: false);

        // Cat playfully glances at the popped bubble and perks ears!
        SetExternalLookHint(new Vector2(popPos.x / 360f, popPos.y / 360f), snappyFocus: true);
        earTargetL = popPos.x < 0f ? 15f : 6f;
        earTargetR = popPos.x >= 0f ? 15f : 6f;
        tapLoveTimer = Mathf.Max(tapLoveTimer, 0.45f);

        GameEvents.OnPlaySFXPitched?.Invoke("BubblePop", UnityEngine.Random.Range(0.92f, 1.15f));
        HapticManager.Play(HapticType.Light);
    }

    private void UpdateHomeBubblesAndSpeech(float dt)
    {
        // Update speech bubbles
        for (int i = activeSpeechBubbles.Count - 1; i >= 0; i--)
        {
            SpeechBubbleInstance sb = activeSpeechBubbles[i];
            sb.lifetime += dt;
            if (sb.lifetime >= sb.duration || sb.rect == null || sb.group == null)
            {
                if (sb.rect != null) Destroy(sb.rect.gameObject);
                activeSpeechBubbles.RemoveAt(i);
                continue;
            }

            float norm = sb.lifetime / sb.duration;
            float pop = norm < 0.14f
                ? Mathf.Lerp(0.45f, 1.08f, Smooth01(norm / 0.14f))
                : (norm < 0.24f ? Mathf.Lerp(1.08f, 1.0f, Smooth01((norm - 0.14f) / 0.10f)) : 1.0f);
            sb.rect.localScale = Vector3.one * pop;
            sb.rect.anchoredPosition = sb.basePos + new Vector2(0f, norm * 22f);
            sb.group.alpha = norm < 0.12f
                ? norm / 0.12f
                : (norm > 0.72f ? Mathf.Clamp01(1f - (norm - 0.72f) / 0.28f) : 1f);
            activeSpeechBubbles[i] = sb;
        }

        if (contextMode != MascotContextMode.MainMenu) return;

        // Animate home interactive bubbles
        int activeIdx = -1;
        for (int i = 0; i < homeBubbles.Count; i++)
        {
            HomeInteractiveBubble b = homeBubbles[i];
            if (b.rect == null) continue;

            if (b.isPopped)
            {
                b.respawnTimer -= dt;
                if (b.respawnTimer <= 0f)
                {
                    b.isPopped = false;
                    b.rect.gameObject.SetActive(true);
                    b.rect.localScale = Vector3.one * 0.2f;
                }
                homeBubbles[i] = b;
                continue;
            }

            activeIdx = i;
            float t = phaseTime + b.phaseOffset;
            Vector2 pos = b.basePos + new Vector2(Mathf.Sin(t * 0.95f) * b.orbitAmpX, Mathf.Cos(t * 1.25f) * b.orbitAmpY);
            b.rect.anchoredPosition = pos;
            float s = Mathf.Lerp(b.rect.localScale.x, 1.0f + 0.06f * Mathf.Sin(t * 2.1f), dt * 9f);
            b.rect.localScale = Vector3.one * s;
            homeBubbles[i] = b;
        }

        // Cat occasionally notices & follows one of the floating bubbles on Home Screen
        if (pointerActiveTimer <= 0f && externalFocusTimer <= 0f && !isPlayingIdleAction && activeIdx >= 0)
        {
            homeBubbleGazeCooldown -= dt;
            if (homeBubbleGazeCooldown <= 0f)
            {
                homeBubbleGazeCooldown = UnityEngine.Random.Range(3.2f, 5.5f);
                HomeInteractiveBubble pick = homeBubbles[UnityEngine.Random.Range(0, homeBubbles.Count)];
                if (!pick.isPopped && pick.rect != null)
                {
                    Vector2 bp = pick.rect.anchoredPosition;
                    SetExternalLookHint(new Vector2(bp.x / 360f, bp.y / 360f), snappyFocus: false);
                }
            }
        }
    }

    private static Sprite GetBubbleOrbSprite()
    {
        if (s_bubbleOrbSprite != null) return s_bubbleOrbSprite;
        const int sz = 128;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x + 0.5f) / sz * 2f - 1f;
                float ny = (y + 0.5f) / sz * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r > 1f)
                {
                    px[y * sz + x] = Color.clear;
                    continue;
                }

                float edge = Mathf.SmoothStep(1f, 0.88f, r);
                float rim = Mathf.Pow(Mathf.Clamp01(r), 2.4f) * 0.72f + 0.16f;
                Vector2 specPt = new Vector2((nx + 0.38f) * 1.4f, (ny - 0.38f) * 1.6f);
                float spec = Mathf.Exp(-Vector2.Dot(specPt, specPt) * 10f) * 0.88f;
                Vector2 dotPt = new Vector2((nx - 0.36f) * 2.1f, (ny + 0.36f) * 2.1f);
                float dot = Mathf.Exp(-Vector2.Dot(dotPt, dotPt) * 16f) * 0.42f;
                float a = Mathf.Clamp01((rim + spec + dot) * edge);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_bubbleOrbSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_bubbleOrbSprite;
    }

    private static Sprite GetCollarBellSprite()
    {
        if (s_collarBellSprite != null) return s_collarBellSprite;
        const int w = 256, h = 128;
        Texture2D tex = CreateTex(w, h);
        Color[] px = new Color[w * h];
        Color brownInk = new Color(48f / 255f, 22f / 255f, 14f / 255f, 1f);
        Color collarCol = new Color(0.28f, 0.76f, 1.0f, 1f);
        Color bellGold = new Color(1.0f, 0.84f, 0.24f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w * 2f - 1f; // -1..1
                float ny = (y + 0.5f) / h * 2f - 1f; // -1..1

                // Curved collar band across top
                float arcY = 0.45f + (nx * nx) * 0.42f;
                float bandDist = Mathf.Abs(ny - arcY);
                bool inX = Mathf.Abs(nx) < 0.82f;
                float bandFill = inX ? Mathf.Clamp01((0.15f - bandDist) * 28f) : 0f;
                float bandOutline = inX ? Mathf.Clamp01((0.22f - bandDist) * 28f) : 0f;

                // Golden round bell hanging at center (0, -0.10)
                Vector2 bPt = new Vector2(nx * 1.95f, (ny + 0.08f) * 1.15f);
                float bDist = bPt.magnitude;
                float bellFill = Mathf.Clamp01((0.40f - bDist) * 18f);
                float bellOutline = Mathf.Clamp01((0.50f - bDist) * 18f);
                float bellShine = Mathf.Exp(-Vector2.Dot(bPt - new Vector2(-0.14f, 0.14f), bPt - new Vector2(-0.14f, 0.14f)) * 45f) * bellFill;

                Color c = Color.clear;
                if (bandOutline > 0.01f)
                {
                    c = Color.Lerp(brownInk, collarCol, bandFill);
                    c.a = bandOutline;
                }
                if (bellOutline > 0.01f)
                {
                    Color bc = Color.Lerp(brownInk, Color.Lerp(bellGold, Color.white, bellShine * 0.75f), bellFill);
                    bc.a = bellOutline;
                    c = Color.Lerp(c, bc, bellOutline);
                }
                px[y * w + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_collarBellSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return s_collarBellSprite;
    }

    private static Sprite GetNightcapSprite()
    {
        if (s_nightcapSprite != null) return s_nightcapSprite;
        const int sz = 160;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        Color brownInk = new Color(48f / 255f, 22f / 255f, 14f / 255f, 1f);
        Color capCol = new Color(0.52f, 0.44f, 0.96f, 1f);
        Color trimCol = new Color(0.96f, 0.94f, 1.0f, 1f);

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x + 0.5f) / sz * 2f - 1f;
                float ny = (y + 0.5f) / sz * 2f - 1f;

                // Cone body curving slightly left
                float coneCenterX = (ny + 0.45f) * -0.42f;
                float halfW = Mathf.Lerp(0.62f, 0.06f, Mathf.Clamp01((ny + 0.48f) / 1.15f));
                float dCone = (ny > -0.52f && ny < 0.68f) ? (Mathf.Abs(nx - coneCenterX) - halfW) : 1f;
                float coneFill = Mathf.Clamp01((-dCone) * 18f);
                float coneOutline = Mathf.Clamp01((0.08f - dCone) * 18f);

                // Fluffy white cuff along bottom (-0.52)
                Vector2 cuffPt = new Vector2(nx / 0.72f, (ny + 0.55f) / 0.18f);
                float dCuff = cuffPt.magnitude - 1f;
                float cuffFill = Mathf.Clamp01((-dCuff) * 16f);
                float cuffOutline = Mathf.Clamp01((0.16f - dCuff) * 16f);

                // Fluffy pom-pom at tip (-0.52, 0.64)
                float dPom = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.50f, 0.64f)) - 0.18f;
                float pomFill = Mathf.Clamp01((-dPom) * 20f);
                float pomOutline = Mathf.Clamp01((0.08f - dPom) * 20f);

                Color c = Color.clear;
                if (coneOutline > 0.01f)
                {
                    c = Color.Lerp(brownInk, capCol, coneFill);
                    c.a = coneOutline;
                }
                if (cuffOutline > 0.01f)
                {
                    Color cc = Color.Lerp(brownInk, trimCol, cuffFill);
                    cc.a = cuffOutline;
                    c = Color.Lerp(c, cc, cuffOutline);
                }
                if (pomOutline > 0.01f)
                {
                    Color pc = Color.Lerp(brownInk, trimCol, pomFill);
                    pc.a = pomOutline;
                    c = Color.Lerp(c, pc, pomOutline);
                }
                px[y * sz + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_nightcapSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_nightcapSprite;
    }

    #endregion

    // Smooth procedural curve helpers
    private static float Smooth01(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private static float SmoothStep01(float x, float a, float b)
    {
        if (Mathf.Abs(b - a) < 1e-4f) return x >= b ? 1f : 0f;
        return Smooth01((x - a) / (b - a));
    }

    private static float SmoothEnvelope(float u, float fadeInEnd, float fadeOutStart)
    {
        return SmoothStep01(u, 0f, fadeInEnd) * (1f - SmoothStep01(u, fadeOutStart, 1f));
    }

    private static float SmoothTriangle(float u, float start, float peak, float end)
    {
        if (u <= start || u >= end) return 0f;
        return u <= peak
            ? SmoothStep01(u, start, peak)
            : 1f - SmoothStep01(u, peak, end);
    }

    private static float HopPulse(float u, float start, float end)
    {
        if (u <= start || u >= end) return 0f;
        float t = (u - start) / Mathf.Max(0.001f, end - start);
        return Mathf.Sin(t * Mathf.PI);
    }

    private static float LandPulse(float u, float landTime, float width)
    {
        if (u < landTime || u > landTime + width) return 0f;
        float t = (u - landTime) / Mathf.Max(0.001f, width);
        return Mathf.Sin(t * Mathf.PI);
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static Sprite GetSoftGlowSprite()
    {
        if (s_softGlowSprite != null) return s_softGlowSprite;
        const int sz = 128;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x + 0.5f) / sz * 2f - 1f;
                float ny = (y + 0.5f) / sz * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_softGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_softGlowSprite;
    }

    private static Sprite GetFourPointStarSprite()
    {
        if (s_fourPointStarSprite != null) return s_fourPointStarSprite;
        const int sz = 128;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = Mathf.Abs((x + 0.5f) / sz * 2f - 1f);
                float ny = Mathf.Abs((y + 0.5f) / sz * 2f - 1f);
                float d = Mathf.Pow(nx, 0.55f) + Mathf.Pow(ny, 0.55f);
                float a = Mathf.Clamp01((0.92f - d) * 16f);
                float core = Mathf.Clamp01((0.55f - d) * 3f);
                px[y * sz + x] = Color.Lerp(new Color(1f, 0.85f, 0.42f, a), new Color(1f, 0.99f, 0.88f, a), core);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_fourPointStarSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_fourPointStarSprite;
    }

    private static Sprite GetHeartSprite()
    {
        if (s_heartSprite != null) return s_heartSprite;
        const int sz = 128;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = ((x + 0.5f) / sz * 2f - 1f) * 1.28f;
                float ny = ((y + 0.5f) / sz * 2f - 1f) * 1.28f + 0.14f;
                float aTerm = nx * nx + ny * ny - 1f;
                float implicitVal = aTerm * aTerm * aTerm - nx * nx * ny * ny * ny;

                // Crisp plump heart body + soft outer luminous halo
                float fill = Mathf.Clamp01((-implicitVal) * 10f);
                float halo = implicitVal > 0f ? Mathf.Exp(-implicitVal * 5.5f) * 0.34f : 0f;
                float alpha = Mathf.Clamp01(Mathf.Max(fill, halo));

                // Soft shading + cute glossy specular highlight on upper-left lobe
                float shade = Mathf.Lerp(0.84f, 1.0f, Mathf.Clamp01((ny + 0.8f) * 0.55f));
                Vector2 shinePt = new Vector2((nx + 0.44f) * 1.3f, (ny - 0.36f) * 1.6f);
                float shine = Mathf.Exp(-Vector2.Dot(shinePt, shinePt) * 9.5f) * fill * 0.72f;
                Vector2 dotPt = new Vector2((nx + 0.19f) * 1.8f, (ny - 0.52f) * 1.8f);
                shine = Mathf.Max(shine, Mathf.Exp(-Vector2.Dot(dotPt, dotPt) * 22.0f) * fill * 0.55f);

                Color baseCol = new Color(shade, shade * 0.94f, shade * 0.96f, alpha);
                px[y * sz + x] = Color.Lerp(baseCol, new Color(1f, 1f, 1f, alpha), shine);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_heartSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_heartSprite;
    }

    private static Texture2D CreateTex(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };
    }
}
