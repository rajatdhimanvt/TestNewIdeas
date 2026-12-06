using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Coordinates all UI views for Geometry Box Tilt Maze:
    /// - Launches directly into the Spiral-Bound Notebook Zigzag Map (no separate Home Screen)
    /// - Integrated Protractor Lucky Spinner & Shield/Ad Rewards modals
    /// - Minimalist floating translucent Gameplay HUD pills
    /// - Warm Ivory Notebook overlays for Settings/Pause, Level Complete (w/ 2x Ad), and Game Over (w/ Shield & Ad Revive)
    /// </summary>
    public class GeometryMazeUI : MonoBehaviour
    {
        [Header("Legacy / Scene Root Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject gameplayHudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Shared Sprites")]
        [SerializeField] private Sprite uiCardSprite;
        [SerializeField] private Sprite uiButtonSprite;
        [SerializeField] private Sprite starSprite;
        [SerializeField] private Sprite deskWoodSprite;
        [SerializeField] private Sprite graphPaperSprite;
        [SerializeField] private Sprite pillSprite;
        [SerializeField] private Sprite dottedRingSprite;
        [SerializeField] private Sprite rulerDockSprite;
        [SerializeField] private Sprite setSquareSprite;
        [SerializeField] private Sprite chromeBallSprite;
        [SerializeField] private Sprite eraserSprite;
        [SerializeField] private Sprite magnetSprite;
        [SerializeField] private Sprite protractorSprite;
        [SerializeField] private Sprite spinWheelSprite;
        [SerializeField] private Sprite wheelPointerSprite;

        [Header("Gameplay HUD Elements")]
        [SerializeField] private TMP_Text hudLevelTitleText;
        [SerializeField] private TMP_Text hudModeBadgeText;
        [SerializeField] private TMP_Text hudTimerText;
        [SerializeField] private TMP_Text hudPinsText;
        [SerializeField] private TMP_Text hudControlsHintText;
        [SerializeField] private TMP_Text hudCalibrationToastText;
        [SerializeField] private RectTransform spiritLevelBubble;
        [SerializeField] private Button hudCalibrateButton;
        [SerializeField] private Button hudRestartButton;
        [SerializeField] private Button hudPauseButton;

        [Header("Pause / Settings Elements")]
        [SerializeField] private Slider pauseSensitivitySlider;
        [SerializeField] private TMP_Text pauseSensitivityText;
        [SerializeField] private Button pauseMuteButton;
        [SerializeField] private TMP_Text pauseMuteText;
        [SerializeField] private Button pauseCalibrateButton;
        [SerializeField] private Button pauseResumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseSwitchGameButton;
        [SerializeField] private Button pauseHomeButton;

        [Header("Level Complete Elements")]
        [SerializeField] private TMP_Text winTitleText;
        [SerializeField] private TMP_Text winTimeText;
        [SerializeField] private Image[] winStarIcons;
        [SerializeField] private Button winNextButton;
        [SerializeField] private Button winReplayButton;
        [SerializeField] private Button winLevelsButton;

        [Header("Game Over Elements")]
        [SerializeField] private TMP_Text gameOverTitleText;
        [SerializeField] private TMP_Text gameOverHintText;
        [SerializeField] private Button gameOverRetryButton;
        [SerializeField] private Button gameOverMenuButton;

        // Unused serialized fields kept harmlessly so legacy Unity scene serialization throws zero warnings
        [HideInInspector, SerializeField] private TMP_Text mainMenuStarsText;
        [HideInInspector, SerializeField] private Button mainPlayButton;
        [HideInInspector, SerializeField] private Button mainLevelsButton;
        [HideInInspector, SerializeField] private Button mainRandomMazeButton;
        [HideInInspector, SerializeField] private Button mainSwitchGameButton;
        [HideInInspector, SerializeField] private Slider menuSensitivitySlider;
        [HideInInspector, SerializeField] private TMP_Text menuSensitivityText;
        [HideInInspector, SerializeField] private Transform levelGridContainer;
        [HideInInspector, SerializeField] private Button levelSelectBackButton;

        private GeometryMazeManager manager;
        private GeometryMazeTiltInput tiltInput;
        [SerializeField] private GeometryMazeLiveTuningPanel liveTuningPanel;
        [SerializeField] private GeometryMazeZigzagMapView zigzagMapView;
        [SerializeField] private GeometryMazeModals modals;
        [SerializeField] private GeometryMazeFpsCounter fpsCounter;

        [SerializeField] private TMP_Text globalToastText;
        [SerializeField] private GameObject globalToastPill;
        private Coroutine toastRoutine;
        private bool hooksBound;

        // Cached HUD values so unchanged TMP texts never allocate or trigger Canvas rebuilds
        private int lastHudLevelNumber = -1;
        private int lastHudGoalsCaptured = -1;
        private int lastHudRequiredGoals = -1;
        private int lastHudPinsCollected = -1;
        private int lastHudTotalPins = -1;
        private int lastHudDeciseconds = -1;
        private bool lastHudTimedMode;
        private bool lastHudUrgentTimer;
        private int lastHudSensorHint = -1;
        private Vector2 lastSpiritTilt = new Vector2(999f, 999f);

        // Dynamically upgraded card widgets
        [SerializeField] private TMP_Text pauseTitleText;
        [SerializeField] private TMP_Text pauseResumeLabel;
        [SerializeField] private TMP_Text pauseHomeLabel;
        [SerializeField] private Button winDoubleAdBtn;
        [SerializeField] private TMP_Text winCoinsBadgeText;
        [SerializeField] private Button goReviveShieldBtn;
        [SerializeField] private TMP_Text goReviveShieldLabel;
        [SerializeField] private Button goReviveAdBtn;
        [SerializeField] private TMP_Text goMenuLabel;

        // Interactive Power & Control Mode UI widgets
        private Button hudBrakeButton;
        private Image hudBrakeBg;
        private TMP_Text hudBrakeLabel;
        private Button hudHopButton;
        private Image hudHopBg;
        private TMP_Text hudHopLabel;
        private Button pauseTiltModeButton;
        private TMP_Text pauseTiltModeLabel;
        private bool hudPowerHooksWired;

#if UNITY_EDITOR
        public void BuildSceneUIPreBaked(GeometryMazeLevelCatalog catalog, TMP_FontAsset sharedFont, Sprite circleSpr, GeometryMazeMapConfig mapConfig = null)
        {
            EnsureFallbackSprites();
            if (sharedFont == null)
            {
                sharedFont = hudLevelTitleText != null ? hudLevelTitleText.font : TMP_Settings.defaultFontAsset;
            }
            if (circleSpr == null && spiritLevelBubble != null)
            {
                circleSpr = spiritLevelBubble.GetComponent<Image>()?.sprite;
            }

            if (modals == null)
            {
                modals = gameObject.GetComponent<GeometryMazeModals>() ?? gameObject.AddComponent<GeometryMazeModals>();
            }
            modals.BuildForEditorScene(transform, uiCardSprite, pillSprite, spinWheelSprite, wheelPointerSprite, sharedFont);

            if (zigzagMapView == null)
            {
                zigzagMapView = gameObject.GetComponent<GeometryMazeZigzagMapView>() ?? gameObject.AddComponent<GeometryMazeZigzagMapView>();
            }
            zigzagMapView.BuildForEditorScene(transform, null, catalog, CreateSpriteBundle(circleSpr), sharedFont, mapConfig);

            RestyleGameplayHud(sharedFont, circleSpr);
            RestyleOverlays(sharedFont);
            BuildGlobalToastPill(sharedFont);
            fpsCounter = GeometryMazeFpsCounter.Create(transform, pillSprite, circleSpr, sharedFont);

            if (gameplayHudPanel != null)
            {
                liveTuningPanel = GetComponent<GeometryMazeLiveTuningPanel>() ?? gameObject.AddComponent<GeometryMazeLiveTuningPanel>();
                liveTuningPanel.InitializeAndAttach(gameplayHudPanel, uiCardSprite, pillSprite, circleSpr, sharedFont);
            }

            if (zigzagMapView != null && zigzagMapView.PanelRoot != null)
            {
                zigzagMapView.PanelRoot.transform.SetAsFirstSibling();
                zigzagMapView.PanelRoot.SetActive(true);
            }
            if (gameplayHudPanel != null) gameplayHudPanel.SetActive(false);
            if (pausePanel != null)
            {
                pausePanel.transform.SetSiblingIndex(Mathf.Min(2, transform.childCount - 1));
                pausePanel.SetActive(false);
            }
            if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            modals?.CloseAll();
            if (globalToastPill != null) globalToastPill.SetActive(false);
            if (fpsCounter != null)
            {
                fpsCounter.transform.SetAsLastSibling();
                fpsCounter.gameObject.SetActive(true);
                fpsCounter.SetHeaderPlacement(true);
            }

            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.EditorUtility.SetDirty(zigzagMapView);
            UnityEditor.EditorUtility.SetDirty(modals);
            if (fpsCounter != null) UnityEditor.EditorUtility.SetDirty(fpsCounter);
            if (liveTuningPanel != null) UnityEditor.EditorUtility.SetDirty(liveTuningPanel);
        }
#endif

        public void Bind(GeometryMazeManager mgr, GeometryMazeTiltInput tilt)
        {
            manager = mgr;
            tiltInput = tilt;

            EnsureFallbackSprites();

            if (!hooksBound)
            {
                hooksBound = true;
                WireButtonAndSliderCallbacks();
                GeometryMazeRuntimeTuning.OnTuningChanged += SyncSensitivityWidgets;
                GameEvents.OnShowToast += ShowBannerToast;
            }

            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);

            TMP_FontAsset sharedFont = hudLevelTitleText != null ? hudLevelTitleText.font : TMP_Settings.defaultFontAsset;
            Sprite circleSpr = spiritLevelBubble != null ? spiritLevelBubble.GetComponent<Image>()?.sprite : null;
            GeometryMazeWorldPopup.SetFont(sharedFont);

            BuildZigzagMapAndModals(sharedFont, circleSpr);
            RestyleGameplayHud(sharedFont, circleSpr);
            RestyleOverlays(sharedFont);
            BuildGlobalToastPill(sharedFont);
            if (fpsCounter == null)
            {
                fpsCounter = GeometryMazeFpsCounter.BindOrCreate(transform, pillSprite, circleSpr, sharedFont);
            }

            if (gameplayHudPanel != null)
            {
                liveTuningPanel = GetComponent<GeometryMazeLiveTuningPanel>();
                if (liveTuningPanel == null)
                {
                    liveTuningPanel = gameObject.AddComponent<GeometryMazeLiveTuningPanel>();
                }
                liveTuningPanel.InitializeAndAttach(gameplayHudPanel, uiCardSprite, pillSprite, circleSpr, sharedFont);
            }

            SyncSensitivityWidgets();
            UpdateMuteLabel();
            UpdateControlsHint();
            if (hudCalibrationToastText != null) hudCalibrationToastText.gameObject.SetActive(false);
        }

        private GeometryMazeZigzagMapView.SpriteBundle CreateSpriteBundle(Sprite circleSpr)
        {
            return new GeometryMazeZigzagMapView.SpriteBundle
            {
                deskWood = deskWoodSprite,
                graphPaper = graphPaperSprite,
                card9Slice = uiCardSprite,
                btn9Slice = uiButtonSprite,
                pill9Slice = pillSprite,
                circleSoft = circleSpr,
                star = starSprite,
                dottedRing = dottedRingSprite,
                rulerDock = rulerDockSprite,
                setSquare = setSquareSprite,
                chromeBall = chromeBallSprite,
                eraser = eraserSprite,
                magnet = magnetSprite,
                protractor = protractorSprite,
                spinWheel = spinWheelSprite
            };
        }

        private void OnDestroy()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged -= SyncSensitivityWidgets;
            GameEvents.OnShowToast -= ShowBannerToast;
        }

        private void EnsureFallbackSprites()
        {
            if (graphPaperSprite == null) graphPaperSprite = GeometryMazeRuntimeSprites.GetGraphPaperSprite();
            if (pillSprite == null) pillSprite = GeometryMazeRuntimeSprites.GetPillSprite();
            if (dottedRingSprite == null) dottedRingSprite = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            if (rulerDockSprite == null) rulerDockSprite = GeometryMazeRuntimeSprites.GetRulerDockSprite();
            if (setSquareSprite == null) setSquareSprite = GeometryMazeRuntimeSprites.GetSetSquareSprite();
            if (spinWheelSprite == null) spinWheelSprite = GeometryMazeRuntimeSprites.GetSpinWheelSprite();
            if (wheelPointerSprite == null) wheelPointerSprite = GeometryMazeRuntimeSprites.GetWheelPointerSprite();
        }

        private void BuildZigzagMapAndModals(TMP_FontAsset sharedFont, Sprite circleSpr)
        {
            if (modals == null)
            {
                modals = gameObject.GetComponent<GeometryMazeModals>() ?? gameObject.AddComponent<GeometryMazeModals>();
            }
            modals.Initialize(
                transform,
                uiCardSprite,
                pillSprite,
                spinWheelSprite,
                wheelPointerSprite,
                sharedFont,
                () => zigzagMapView?.RefreshStatsLabels(),
                ShowBannerToast);

            if (zigzagMapView == null)
            {
                zigzagMapView = gameObject.GetComponent<GeometryMazeZigzagMapView>() ?? gameObject.AddComponent<GeometryMazeZigzagMapView>();
            }
            zigzagMapView.Initialize(
                transform,
                manager,
                CreateSpriteBundle(circleSpr),
                sharedFont,
                onOpenSpinner: () => modals?.OpenSpinner(),
                onOpenShields: () => modals?.OpenShieldShop(),
                onOpenSettings: () => manager?.OpenSettingsFromMap(),
                onWatchAdCoins: () => manager?.WatchAdForFreeCoins(),
                onShowToast: ShowBannerToast,
                onOpenShop: () => modals?.OpenCosmeticsShop(),
                onStartDaily: () => manager?.StartDailyChallenge(),
                onStartEndless: () => manager?.StartEndlessStreak(1));
        }

        private void BuildGlobalToastPill(TMP_FontAsset sharedFont)
        {
            if (globalToastPill == null)
            {
                Transform existing = transform.Find("GlobalToastPill");
                if (existing != null)
                {
                    globalToastPill = existing.gameObject;
                    globalToastText = existing.GetComponentInChildren<TMP_Text>(true);
                }
            }
            if (globalToastPill != null) return;

            globalToastPill = GeometryMazeUIKit.CreateCard(transform, "GlobalToastPill", new Vector2(0f, 680f), new Vector2(740f, 64f), pillSprite, new Color(0.10f, 0.16f, 0.26f, 0.94f), raycastTarget: false);
            GeometryMazeUIKit.EnsureSubCanvas(globalToastPill, needsRaycaster: false, overrideSorting: true, sortingOrder: 55);
            globalToastText = GeometryMazeUIKit.CreateText(globalToastPill.transform, "Text", "", Vector2.zero, new Vector2(700f, 54f), 25f, new Color(0.42f, 0.98f, 0.64f), TextAlignmentOptions.Center, sharedFont);
            globalToastPill.SetActive(false);
        }

        private void RestyleGameplayHud(TMP_FontAsset font, Sprite circleSpr)
        {
            if (gameplayHudPanel == null) return;

            Transform topBar = gameplayHudPanel.transform.Find("TopHUDBar");
            if (topBar != null)
            {
                SetAnchorPos(topBar, new Vector2(0f, 826f));
                GeometryMazeUIKit.EnsureSubCanvas(topBar.gameObject, needsRaycaster: true);

                Image topBg = topBar.GetComponent<Image>();
                if (topBg != null)
                {
                    topBg.enabled = false;
                    topBg.raycastTarget = false;
                }

                // Clean floating translucent pills instead of heavy full-width dark bar
                GameObject leftPill = topBar.Find("FloatingLeftPill")?.gameObject;
                if (leftPill == null)
                {
                    leftPill = GeometryMazeUIKit.CreateCard(topBar, "FloatingLeftPill", new Vector2(-218f, 0f), new Vector2(544f, 108f), pillSprite, GeometryMazeUIKit.FloatHudDark, raycastTarget: false);
                    leftPill.transform.SetAsFirstSibling();
                }

                GameObject timerPill = topBar.Find("FloatingTimerPill")?.gameObject;
                if (timerPill == null)
                {
                    timerPill = GeometryMazeUIKit.CreateCard(topBar, "FloatingTimerPill", new Vector2(210f, 0f), new Vector2(248f, 92f), pillSprite, GeometryMazeUIKit.FloatHudDark, raycastTarget: false);
                    timerPill.transform.SetSiblingIndex(1);
                }
                GeometryMazeUIKit.EnsureSubCanvas(timerPill, needsRaycaster: false);

                if (hudLevelTitleText != null)
                {
                    RectTransform rt = hudLevelTitleText.rectTransform;
                    rt.anchoredPosition = new Vector2(-218f, 20f);
                    rt.sizeDelta = new Vector2(490f, 44f);
                    hudLevelTitleText.fontSize = 27f;
                    hudLevelTitleText.raycastTarget = false;
                }
                if (hudModeBadgeText != null)
                {
                    RectTransform rt = hudModeBadgeText.rectTransform;
                    rt.anchoredPosition = new Vector2(-288f, -20f);
                    rt.sizeDelta = new Vector2(330f, 32f);
                    hudModeBadgeText.fontSize = 20f;
                    hudModeBadgeText.raycastTarget = false;
                }
                if (hudPinsText != null)
                {
                    RectTransform rt = hudPinsText.rectTransform;
                    rt.anchoredPosition = new Vector2(-36f, -20f);
                    rt.sizeDelta = new Vector2(150f, 34f);
                    hudPinsText.alignment = TextAlignmentOptions.Right;
                    hudPinsText.fontSize = 22f;
                    hudPinsText.raycastTarget = false;
                }
                if (hudTimerText != null)
                {
                    // Place TimerText inside FloatingTimerPill's isolated Sub-Canvas so 10Hz ticks don't dirty TopHUDBar!
                    hudTimerText.transform.SetParent(timerPill.transform, false);
                    RectTransform rt = hudTimerText.rectTransform;
                    rt.anchoredPosition = Vector2.zero;
                    rt.sizeDelta = new Vector2(224f, 48f);
                    hudTimerText.alignment = TextAlignmentOptions.Center;
                    hudTimerText.fontSize = 27f;
                    hudTimerText.raycastTarget = false;
                }
                if (hudPauseButton != null)
                {
                    RectTransform rt = hudPauseButton.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(414f, 0f);
                    rt.sizeDelta = new Vector2(96f, 96f);
                    Image pImg = hudPauseButton.GetComponent<Image>();
                    if (pImg != null)
                    {
                        if (circleSpr != null) pImg.sprite = circleSpr;
                        pImg.color = GeometryMazeUIKit.FloatHudDark;
                    }
                }
            }

            Transform botBar = gameplayHudPanel.transform.Find("BottomHUDBar");
            if (botBar != null)
            {
                GeometryMazeUIKit.EnsureSubCanvas(botBar.gameObject, needsRaycaster: true);
                Image botBg = botBar.GetComponent<Image>();
                if (botBg != null)
                {
                    botBg.enabled = false;
                    botBg.raycastTarget = false;
                }

                Transform ringTf = botBar.Find("SpiritLevelRing");
                if (ringTf != null)
                {
                    GeometryMazeUIKit.EnsureSubCanvas(ringTf.gameObject, needsRaycaster: false);
                    Image ringImg = ringTf.GetComponent<Image>();
                    if (ringImg != null)
                    {
                        ringImg.color = GeometryMazeUIKit.FloatHudDark;
                        ringImg.raycastTarget = false;
                    }
                    if (spiritLevelBubble != null)
                    {
                        Image bImg = spiritLevelBubble.GetComponent<Image>();
                        if (bImg != null) bImg.raycastTarget = false;
                    }
                }

                // One-Thumb Active Powers Row cleanly floating above BottomHUDBar buttons (keeps TuneButton row intact!)
                hudBrakeButton = botBar.Find("HudBrakeBtn")?.GetComponent<Button>();
                if (hudBrakeButton == null)
                {
                    hudBrakeButton = GeometryMazeUIKit.CreateButton(botBar, "HudBrakeBtn", "HOLD BRAKE (100%)", new Vector2(-232f, 82f), new Vector2(404f, 60f), pillSprite, new Color(0.14f, 0.56f, 0.88f, 0.96f), Color.white, 21f, font, out hudBrakeLabel);
                }
                else
                {
                    SetAnchorPos(hudBrakeButton.transform, new Vector2(-232f, 82f), new Vector2(404f, 60f));
                    hudBrakeLabel = hudBrakeButton.GetComponentInChildren<TMP_Text>(true);
                }
                hudBrakeBg = hudBrakeButton.GetComponent<Image>();

                hudHopButton = botBar.Find("HudHopBtn")?.GetComponent<Button>();
                if (hudHopButton == null)
                {
                    hudHopButton = GeometryMazeUIKit.CreateButton(botBar, "HudHopBtn", "HOP READY", new Vector2(232f, 82f), new Vector2(404f, 60f), pillSprite, new Color(0.56f, 0.34f, 0.92f, 0.96f), Color.white, 21f, font, out hudHopLabel);
                }
                else
                {
                    SetAnchorPos(hudHopButton.transform, new Vector2(232f, 82f), new Vector2(404f, 60f));
                    hudHopLabel = hudHopButton.GetComponentInChildren<TMP_Text>(true);
                }
                hudHopBg = hudHopButton.GetComponent<Image>();

                if (!hudPowerHooksWired)
                {
                    hudPowerHooksWired = true;
                    WireBrakeHoldTrigger(hudBrakeButton);
                    hudHopButton.onClick.RemoveAllListeners();
                    hudHopButton.onClick.AddListener(() => manager?.TriggerHop());
                }

                if (hudControlsHintText != null)
                {
                    hudControlsHintText.color = new Color(1f, 0.98f, 0.92f, 0.85f);
                    hudControlsHintText.fontSize = 18f;
                    hudControlsHintText.raycastTarget = false;
                }
                if (hudCalibrateButton != null)
                {
                    Image cImg = hudCalibrateButton.GetComponent<Image>();
                    if (cImg != null)
                    {
                        cImg.sprite = pillSprite;
                        GeometryMazeUIKit.ConfigureSlicedImage(cImg, pillSprite, ((RectTransform)hudCalibrateButton.transform).sizeDelta);
                        cImg.color = GeometryMazeUIKit.EmeraldPlay;
                    }
                    TMP_Text cLbl = hudCalibrateButton.GetComponentInChildren<TMP_Text>(true);
                    if (cLbl != null) cLbl.text = "RE-CENTER";
                }
                if (hudRestartButton != null)
                {
                    Image rImg = hudRestartButton.GetComponent<Image>();
                    if (rImg != null)
                    {
                        rImg.sprite = pillSprite;
                        GeometryMazeUIKit.ConfigureSlicedImage(rImg, pillSprite, ((RectTransform)hudRestartButton.transform).sizeDelta);
                        rImg.color = GeometryMazeUIKit.AmberSwitch;
                    }
                }
            }
        }

        private void RestyleOverlays(TMP_FontAsset font)
        {
            // 1. Bright Paper Pause / Settings Card
            if (pausePanel != null)
            {
                GeometryMazeUIKit.EnsureSubCanvas(pausePanel, needsRaycaster: true);
                Transform win = pausePanel.transform.Find("PauseWindow");
                if (win != null)
                {
                    RectTransform pwRt = win.GetComponent<RectTransform>();
                    pwRt.sizeDelta = new Vector2(840f, 1180f);
                    Image bg = win.GetComponent<Image>();
                    if (bg != null) bg.color = GeometryMazeUIKit.PaperIvory;

                    Transform titleTf = win.Find("Title");
                    if (titleTf != null)
                    {
                        SetAnchorPos(titleTf, new Vector2(0f, 478f));
                        pauseTitleText = titleTf.GetComponent<TMP_Text>();
                        if (pauseTitleText != null) pauseTitleText.color = GeometryMazeUIKit.InkDark;
                    }
                    if (pauseSensitivityText != null) pauseSensitivityText.color = GeometryMazeUIKit.InkDark;
                    Transform sensBox = win.Find("PauseSensitivityRow");
                    if (sensBox != null)
                    {
                        SetAnchorPos(sensBox, new Vector2(0f, 344f));
                        Image sBg = sensBox.GetComponent<Image>();
                        if (sBg != null) sBg.color = GeometryMazeUIKit.PaperChip;
                    }

                    pauseTiltModeButton = win.Find("TiltModeBtn")?.GetComponent<Button>();
                    if (pauseTiltModeButton == null)
                    {
                        pauseTiltModeButton = GeometryMazeUIKit.CreateButton(win, "TiltModeBtn", "CONTROL: GYRO 3D ROTATE", new Vector2(0f, 224f), new Vector2(680f, 72f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 22f, font, out pauseTiltModeLabel);
                    }
                    else
                    {
                        pauseTiltModeLabel = pauseTiltModeButton.GetComponentInChildren<TMP_Text>(true);
                    }
                    pauseTiltModeButton.onClick.RemoveAllListeners();
                    pauseTiltModeButton.onClick.AddListener(() =>
                    {
                        manager?.CycleTiltControlMode();
                        SyncTiltModeLabel();
                    });

                    if (pauseMuteButton != null) SetAnchorPos(pauseMuteButton.transform, new Vector2(-175f, 126f), new Vector2(320f, 78f));
                    if (pauseCalibrateButton != null) SetAnchorPos(pauseCalibrateButton.transform, new Vector2(175f, 126f), new Vector2(320f, 78f));
                    if (pauseResumeButton != null)
                    {
                        SetAnchorPos(pauseResumeButton.transform, new Vector2(0f, 18f), new Vector2(490f, 88f));
                        pauseResumeLabel = pauseResumeButton.GetComponentInChildren<TMP_Text>(true);
                    }
                    if (pauseRestartButton != null) SetAnchorPos(pauseRestartButton.transform, new Vector2(0f, -88f), new Vector2(490f, 84f));
                    if (pauseSwitchGameButton != null) SetAnchorPos(pauseSwitchGameButton.transform, new Vector2(0f, -194f), new Vector2(490f, 82f));
                    if (pauseHomeButton != null)
                    {
                        SetAnchorPos(pauseHomeButton.transform, new Vector2(0f, -300f), new Vector2(490f, 86f));
                        pauseHomeLabel = pauseHomeButton.GetComponentInChildren<TMP_Text>(true);
                        if (pauseHomeLabel != null) pauseHomeLabel.text = "LEVELS MAP";
                    }
                }
            }

            // 2. Bright Paper Level Complete Card + Coins & 2X Rewarded Ad Button
            if (levelCompletePanel != null)
            {
                GeometryMazeUIKit.EnsureSubCanvas(levelCompletePanel, needsRaycaster: true);
                Transform win = levelCompletePanel.transform.Find("WinWindow");
                if (win != null)
                {
                    RectTransform wrt = win.GetComponent<RectTransform>();
                    wrt.sizeDelta = new Vector2(860f, 1020f);
                    Image bg = win.GetComponent<Image>();
                    if (bg != null) bg.color = GeometryMazeUIKit.PaperIvory;

                    if (winTitleText != null) winTitleText.color = new Color(0.08f, 0.56f, 0.30f, 1f);
                    if (winTimeText != null) winTimeText.color = GeometryMazeUIKit.InkMuted;

                    Transform existingCoins = win.Find("WinCoinsBadge");
                    if (existingCoins == null)
                    {
                        GameObject badge = GeometryMazeUIKit.CreateCard(win, "WinCoinsBadge", new Vector2(0f, -12f), new Vector2(460f, 58f), pillSprite, new Color(0.98f, 0.92f, 0.72f, 1f));
                        winCoinsBadgeText = GeometryMazeUIKit.CreateText(badge.transform, "Txt", "+35 COINS EARNED", Vector2.zero, new Vector2(430f, 48f), 26f, new Color(0.62f, 0.38f, 0.04f, 1f), TextAlignmentOptions.Center, font);
                    }
                    else
                    {
                        winCoinsBadgeText = existingCoins.GetComponentInChildren<TMP_Text>(true);
                    }

                    winDoubleAdBtn = win.Find("DoubleCoinsAdBtn")?.GetComponent<Button>();
                    if (winDoubleAdBtn == null)
                    {
                        winDoubleAdBtn = GeometryMazeUIKit.CreateButton(win, "DoubleCoinsAdBtn", "2X COINS  •  WATCH AD", new Vector2(0f, -96f), new Vector2(480f, 84f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 26f, font, out _);
                    }
                    winDoubleAdBtn.onClick.RemoveAllListeners();
                    winDoubleAdBtn.onClick.AddListener(() =>
                    {
                        manager?.DoubleLastWinCoinsWithAd(() =>
                        {
                            if (winCoinsBadgeText != null && manager != null)
                                winCoinsBadgeText.text = $"DOUBLED! +{manager.LastCoinsEarned} COINS";
                            if (winDoubleAdBtn != null) winDoubleAdBtn.gameObject.SetActive(false);
                        });
                    });

                    if (winNextButton != null) SetAnchorPos(winNextButton.transform, new Vector2(0f, -206f));
                    if (winReplayButton != null) SetAnchorPos(winReplayButton.transform, new Vector2(-130f, -320f), new Vector2(230f, 84f));
                    if (winLevelsButton != null)
                    {
                        SetAnchorPos(winLevelsButton.transform, new Vector2(130f, -320f), new Vector2(230f, 84f));
                        TMP_Text lbl = winLevelsButton.GetComponentInChildren<TMP_Text>(true);
                        if (lbl != null) lbl.text = "LEVELS";
                    }
                }
            }

            // 3. Bright Paper Game Over Card + Shield & Watch Ad Revive
            if (gameOverPanel != null)
            {
                GeometryMazeUIKit.EnsureSubCanvas(gameOverPanel, needsRaycaster: true);
                Transform win = gameOverPanel.transform.Find("GameOverWindow");
                if (win != null)
                {
                    RectTransform wrt = win.GetComponent<RectTransform>();
                    wrt.sizeDelta = new Vector2(840f, 860f);
                    Image bg = win.GetComponent<Image>();
                    if (bg != null) bg.color = GeometryMazeUIKit.PaperIvory;

                    if (gameOverTitleText != null)
                    {
                        SetAnchorPos(gameOverTitleText.transform, new Vector2(0f, 290f));
                        gameOverTitleText.color = GeometryMazeUIKit.CoralSpin;
                    }
                    if (gameOverHintText != null)
                    {
                        SetAnchorPos(gameOverHintText.transform, new Vector2(0f, 186f));
                        gameOverHintText.color = GeometryMazeUIKit.InkMuted;
                    }

                    goReviveShieldBtn = win.Find("ReviveShieldBtn")?.GetComponent<Button>();
                    if (goReviveShieldBtn == null)
                    {
                        goReviveShieldBtn = GeometryMazeUIKit.CreateButton(win, "ReviveShieldBtn", "USE SHIELD REVIVE (1)", new Vector2(0f, 44f), new Vector2(540f, 94f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 26f, font, out goReviveShieldLabel);
                    }
                    else
                    {
                        goReviveShieldLabel = goReviveShieldBtn.GetComponentInChildren<TMP_Text>(true);
                    }
                    goReviveShieldBtn.onClick.RemoveAllListeners();
                    goReviveShieldBtn.onClick.AddListener(() => manager?.ReviveWithShield());

                    goReviveAdBtn = win.Find("ReviveAdBtn")?.GetComponent<Button>();
                    if (goReviveAdBtn == null)
                    {
                        goReviveAdBtn = GeometryMazeUIKit.CreateButton(win, "ReviveAdBtn", "WATCH AD  •  CONTINUE", new Vector2(0f, -68f), new Vector2(540f, 94f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 26f, font, out _);
                    }
                    goReviveAdBtn.onClick.RemoveAllListeners();
                    goReviveAdBtn.onClick.AddListener(() => manager?.ReviveWithAd());

                    if (gameOverRetryButton != null) SetAnchorPos(gameOverRetryButton.transform, new Vector2(-142f, -210f), new Vector2(260f, 88f));
                    if (gameOverMenuButton != null)
                    {
                        SetAnchorPos(gameOverMenuButton.transform, new Vector2(142f, -210f), new Vector2(260f, 88f));
                        goMenuLabel = gameOverMenuButton.GetComponentInChildren<TMP_Text>(true);
                        if (goMenuLabel != null) goMenuLabel.text = "LEVELS";
                    }
                }
            }
        }

        private void WireButtonAndSliderCallbacks()
        {
            if (hudCalibrateButton != null) hudCalibrateButton.onClick.AddListener(() => manager?.CalibrateTilt());
            if (hudRestartButton != null) hudRestartButton.onClick.AddListener(() => manager?.RetryLevel(skipInterstitial: true));
            if (hudPauseButton != null) hudPauseButton.onClick.AddListener(() => manager?.PauseGame());

            if (pauseCalibrateButton != null) pauseCalibrateButton.onClick.AddListener(() => manager?.CalibrateTilt());
            if (pauseResumeButton != null) pauseResumeButton.onClick.AddListener(() => manager?.ResumeGame());
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => manager?.RetryLevel(skipInterstitial: true));
            if (pauseSwitchGameButton != null) pauseSwitchGameButton.onClick.AddListener(() => manager?.SwitchToOtherGame());
            if (pauseHomeButton != null) pauseHomeButton.onClick.AddListener(() => manager?.OpenLevelMap());
            if (pauseMuteButton != null) pauseMuteButton.onClick.AddListener(ToggleAudioMute);

            if (winNextButton != null) winNextButton.onClick.AddListener(() => manager?.LoadNextLevel());
            if (winReplayButton != null) winReplayButton.onClick.AddListener(() => manager?.RetryLevel());
            if (winLevelsButton != null) winLevelsButton.onClick.AddListener(() => manager?.OpenLevelMap());

            if (gameOverRetryButton != null) gameOverRetryButton.onClick.AddListener(() => manager?.RetryLevel());
            if (gameOverMenuButton != null) gameOverMenuButton.onClick.AddListener(() => manager?.OpenLevelMap());

            if (pauseSensitivitySlider != null) pauseSensitivitySlider.onValueChanged.AddListener(OnSensitivityChanged);
        }

        public void ApplyStateVisibility(GeometryMazeManager.GameState state, GeometryMazeLevelCatalog catalog, int unlockedCount)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);

            bool showMap = state == GeometryMazeManager.GameState.LevelMap
                        || (state == GeometryMazeManager.GameState.Paused && manager != null && manager.OpenedSettingsFromMap);

            if (zigzagMapView != null && zigzagMapView.PanelRoot != null)
            {
                zigzagMapView.PanelRoot.SetActive(showMap);
                if (state == GeometryMazeManager.GameState.LevelMap)
                {
                    zigzagMapView.ShowAndRefresh(catalog, unlockedCount, autoFocusUnlocked: true);
                }
            }

            if (state != GeometryMazeManager.GameState.LevelMap && modals != null)
            {
                modals.CloseAll();
            }

            if (gameplayHudPanel != null) gameplayHudPanel.SetActive(state == GeometryMazeManager.GameState.Playing);
            if (pausePanel != null) pausePanel.SetActive(state == GeometryMazeManager.GameState.Paused);
            if (levelCompletePanel != null) levelCompletePanel.SetActive(state == GeometryMazeManager.GameState.LevelComplete);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GeometryMazeManager.GameState.GameOver);

            fpsCounter?.SetHeaderPlacement(showMap);
            if (state == GeometryMazeManager.GameState.Playing)
            {
                // Force a fresh HUD sync when entering or retrying a level
                lastHudLevelNumber = -1;
                lastHudDeciseconds = -1;
                lastHudPinsCollected = -1;
                lastHudGoalsCaptured = -1;
            }

            if (state != GeometryMazeManager.GameState.Playing && liveTuningPanel != null)
            {
                liveTuningPanel.SetOpen(false);
            }

            if (state == GeometryMazeManager.GameState.Paused)
            {
                ConfigurePauseOrSettingsCard();
                SyncSensitivityWidgets();
                SyncTiltModeLabel();
                UpdateMuteLabel();
            }
            else if (state == GeometryMazeManager.GameState.LevelComplete && levelCompletePanel != null)
            {
                GeometryMazeUIKit.PopOpenCard(levelCompletePanel.transform.Find("WinWindow"));
            }
            else if (state == GeometryMazeManager.GameState.GameOver && gameOverPanel != null)
            {
                RefreshGameOverReviveButtons();
                GeometryMazeUIKit.PopOpenCard(gameOverPanel.transform.Find("GameOverWindow"));
            }
        }

        private void ConfigurePauseOrSettingsCard()
        {
            bool fromMap = manager != null && manager.OpenedSettingsFromMap;
            if (pauseTitleText != null) pauseTitleText.text = fromMap ? "TILT & SETTINGS" : "PAUSED";
            if (pauseResumeLabel != null) pauseResumeLabel.text = fromMap ? "CLOSE" : "RESUME";
            if (pauseRestartButton != null) pauseRestartButton.gameObject.SetActive(!fromMap);
            if (pauseHomeButton != null) pauseHomeButton.gameObject.SetActive(!fromMap);
            if (pauseCalibrateButton != null) pauseCalibrateButton.gameObject.SetActive(!fromMap);

            if (pausePanel != null)
            {
                GeometryMazeUIKit.PopOpenCard(pausePanel.transform.Find("PauseWindow"));
            }
        }

        private void RefreshGameOverReviveButtons()
        {
            int shields = GeometryMazeProgress.Shields;
            bool hasShield = shields > 0;
            if (goReviveShieldBtn != null)
            {
                goReviveShieldBtn.gameObject.SetActive(hasShield);
                if (goReviveShieldLabel != null) goReviveShieldLabel.text = $"USE SHIELD REVIVE ({shields})";
            }
            if (goReviveAdBtn != null)
            {
                goReviveAdBtn.gameObject.SetActive(true);
                SetAnchorPos(goReviveAdBtn.transform, new Vector2(0f, hasShield ? -68f : -12f));
            }
        }

        public void UpdateGameplayHUD(GeometryMazeLevelData level, float elapsedSeconds, int pinsCollected, int totalPins, Vector2 tilt, int goalsCaptured = 0, int requiredGoals = 1)
        {
            if (level != null)
            {
                bool levelChanged = level.levelNumber != lastHudLevelNumber;
                if (levelChanged)
                {
                    lastHudLevelNumber = level.levelNumber;
                    if (hudLevelTitleText != null)
                    {
                        hudLevelTitleText.text = $"LVL {level.levelNumber}: {level.levelName.ToUpper()}";
                    }
                }

                if (hudModeBadgeText != null && (levelChanged || goalsCaptured != lastHudGoalsCaptured || requiredGoals != lastHudRequiredGoals))
                {
                    lastHudGoalsCaptured = goalsCaptured;
                    lastHudRequiredGoals = requiredGoals;
                    if (requiredGoals > 1)
                    {
                        hudModeBadgeText.text = $"{level.difficultyLabel} • BALLS {goalsCaptured}/{requiredGoals}";
                        hudModeBadgeText.color = goalsCaptured > 0 ? new Color(0.45f, 1f, 0.65f) : new Color(1f, 0.86f, 0.35f);
                    }
                    else
                    {
                        hudModeBadgeText.text = $"{level.difficultyLabel} • {level.modeLabel}";
                        hudModeBadgeText.color = new Color(0.45f, 0.88f, 1f);
                    }
                }

                if (hudPinsText != null && (levelChanged || pinsCollected != lastHudPinsCollected || totalPins != lastHudTotalPins))
                {
                    lastHudPinsCollected = pinsCollected;
                    lastHudTotalPins = totalPins;
                    hudPinsText.SetText("PINS: {0}/{1}", pinsCollected, totalPins);
                    hudPinsText.color = (totalPins > 0 && pinsCollected >= totalPins)
                        ? new Color(1f, 0.90f, 0.25f)
                        : new Color(0.95f, 0.85f, 0.45f);
                }

                if (hudTimerText != null)
                {
                    bool timed = level.timeTrialLimit > 0f;
                    float displaySec = timed ? Mathf.Max(0f, level.timeTrialLimit - elapsedSeconds) : Mathf.Max(0f, elapsedSeconds);
                    int deciseconds = Mathf.Max(0, Mathf.FloorToInt(displaySec * 10f));
                    bool urgent = timed && displaySec <= 7f;

                    if (levelChanged || timed != lastHudTimedMode || deciseconds != lastHudDeciseconds || urgent != lastHudUrgentTimer)
                    {
                        lastHudTimedMode = timed;
                        lastHudDeciseconds = deciseconds;
                        lastHudUrgentTimer = urgent;

                        int whole = deciseconds / 10;
                        int tenths = deciseconds % 10;
                        hudTimerText.SetText(timed ? "LEFT {0:0}.{1:0}s" : "{0:0}.{1:0}s", whole, tenths);
                        hudTimerText.color = urgent ? new Color(1f, 0.38f, 0.38f) : Color.white;
                    }
                }
            }

            if (spiritLevelBubble != null && (tilt - lastSpiritTilt).sqrMagnitude > 0.000025f)
            {
                lastSpiritTilt = tilt;
                Vector2 clamped = Vector2.ClampMagnitude(tilt, 1.15f);
                spiritLevelBubble.anchoredPosition = clamped * 28f;
            }

            UpdateControlsHint();
        }

        public void UpdatePowerGauges(GeometryMazeBallController ball)
        {
            if (ball == null) return;

            if (hudBrakeLabel != null && hudBrakeBg != null)
            {
                float energy = ball.BrakeEnergy01;
                int pct = Mathf.RoundToInt(energy * 100f);
                hudBrakeLabel.text = ball.IsBrakeActive ? $"BRAKING {pct}%" : $"HOLD BRAKE ({pct}%)";
                hudBrakeBg.color = ball.IsBrakeActive
                    ? new Color(0.18f, 0.88f, 1f, 1f)
                    : (energy > 0.15f ? new Color(0.14f, 0.56f, 0.88f, 0.96f) : new Color(0.38f, 0.42f, 0.52f, 0.85f));
            }

            if (hudHopLabel != null && hudHopBg != null)
            {
                float ready = ball.HopReady01;
                bool isReady = ready >= 0.99f && !ball.IsHopping;
                hudHopLabel.text = ball.IsHopping ? "AIRBORNE!" : (isReady ? "HOP READY" : $"HOP {Mathf.RoundToInt(ready * 100f)}%");
                hudHopBg.color = isReady
                    ? new Color(0.56f, 0.34f, 0.92f, 0.96f)
                    : new Color(0.36f, 0.32f, 0.48f, 0.85f);
            }
        }

        private void WireBrakeHoldTrigger(Button btn)
        {
            if (btn == null) return;
            EventTrigger trig = btn.GetComponent<EventTrigger>() ?? btn.gameObject.AddComponent<EventTrigger>();
            trig.triggers.Clear();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => manager?.SetBrakeHeld(true));
            trig.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => manager?.SetBrakeHeld(false));
            trig.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => manager?.SetBrakeHeld(false));
            trig.triggers.Add(exit);
        }

        private void SyncTiltModeLabel()
        {
            if (pauseTiltModeLabel != null)
            {
                pauseTiltModeLabel.text = $"CONTROL: {GeometryMazeCosmetics.GetTiltModeLabel(GeometryMazeCosmetics.TiltMode)}  (TAP)";
            }
        }

        public void ShowLevelComplete(
            GeometryMazeLevelData level,
            float timeTaken,
            int stars,
            int pinsCollected,
            int totalPins,
            int coinsEarned,
            bool hasNextLevel,
            bool isCleanRun = false,
            GeometryMazeManager.PlayMode playMode = GeometryMazeManager.PlayMode.Campaign)
        {
            if (winTitleText != null && level != null)
            {
                if (playMode == GeometryMazeManager.PlayMode.DailyChallenge)
                {
                    winTitleText.text = "DAILY MAZE COMPLETE!";
                }
                else if (playMode == GeometryMazeManager.PlayMode.EndlessStreak)
                {
                    winTitleText.text = $"{level.levelName} CLEARED!";
                }
                else
                {
                    winTitleText.text = hasNextLevel ? $"LEVEL {level.levelNumber} CLEARED!" : "ALL TRAYS MASTERED!";
                }
            }
            if (winTimeText != null)
            {
                string cleanTag = isCleanRun ? "  •  CLEAN RUN!" : string.Empty;
                winTimeText.text = totalPins > 0
                    ? $"TIME: {timeTaken:0.0}s  •  PINS: {pinsCollected}/{totalPins}  •  {stars}/3 STARS{cleanTag}"
                    : $"TIME: {timeTaken:0.0}s  •  {stars} / 3 STARS{cleanTag}";
            }
            if (winCoinsBadgeText != null)
            {
                winCoinsBadgeText.text = $"+{coinsEarned} COINS EARNED";
            }
            if (winDoubleAdBtn != null)
            {
                winDoubleAdBtn.gameObject.SetActive(coinsEarned > 0);
            }

            if (winNextButton != null)
            {
                TMP_Text nextLbl = winNextButton.GetComponentInChildren<TMP_Text>(true);
                if (nextLbl != null)
                {
                    nextLbl.text = playMode == GeometryMazeManager.PlayMode.EndlessStreak ? "NEXT STREAK" : "NEXT LEVEL";
                }
                winNextButton.gameObject.SetActive(hasNextLevel);
            }

            if (winStarIcons != null)
            {
                for (int i = 0; i < winStarIcons.Length; i++)
                {
                    if (winStarIcons[i] != null)
                    {
                        winStarIcons[i].color = i < stars
                            ? GeometryMazeUIKit.GoldStar
                            : new Color(0.55f, 0.60f, 0.68f, 0.45f);
                    }
                }
            }
        }

        public void ShowGameOver(string title, string hint)
        {
            if (gameOverTitleText != null) gameOverTitleText.text = title;
            if (gameOverHintText != null) gameOverHintText.text = hint;
        }

        public void ShowCalibrationToast()
        {
            ShowBannerToast("CENTER SET! HOLD STEADY");
        }

        public void ShowBannerToast(string message)
        {
            if (globalToastPill == null || globalToastText == null || string.IsNullOrEmpty(message)) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            globalToastPill.SetActive(true);
            globalToastPill.transform.SetAsLastSibling();
            globalToastText.text = message;
            GeometryMazeUIKit.PopOpenCard(globalToastPill.transform);
            yield return new WaitForSecondsRealtime(1.55f);
            globalToastPill.SetActive(false);
            toastRoutine = null;
        }

        private void OnSensitivityChanged(float value)
        {
            GeometryMazeRuntimeTuning.TiltSensitivity = value;
            if (tiltInput != null)
            {
                tiltInput.Sensitivity = value;
            }
            SyncSensitivityWidgets();
        }

        private void SyncSensitivityWidgets()
        {
            float sens = GeometryMazeRuntimeTuning.TiltSensitivity;
            if (pauseSensitivitySlider != null) pauseSensitivitySlider.SetValueWithoutNotify(sens);
            if (pauseSensitivityText != null) pauseSensitivityText.text = $"TILT SENSITIVITY: {sens:0.0}x";
        }

        private void ToggleAudioMute()
        {
            GeometryMazeAudio.IsMuted = !GeometryMazeAudio.IsMuted;
            UpdateMuteLabel();
            GeometryMazeAudio.PlayClick();
        }

        private void UpdateMuteLabel()
        {
            if (pauseMuteText != null)
            {
                pauseMuteText.text = GeometryMazeAudio.IsMuted ? "SOUND: OFF" : "SOUND: ON";
            }
        }

        private void UpdateControlsHint()
        {
            if (hudControlsHintText == null) return;
            int usingSensor = (tiltInput != null && tiltInput.IsUsingMobileSensor) ? 1 : 0;
            if (usingSensor == lastHudSensorHint) return;
            lastHudSensorHint = usingSensor;
            hudControlsHintText.text = usingSensor == 1
                ? "TILT / ROTATE PHONE  •  HOLD BRAKE OR TAP HOP  •  DRAG WORKS"
                : "DRAG / WASD TO TILT  •  SPACE = BRAKE  •  SHIFT = HOP";
        }

        private static void SetAnchorPos(Transform tf, Vector2 pos, Vector2? size = null)
        {
            RectTransform rt = tf as RectTransform;
            if (rt == null) return;
            rt.anchoredPosition = pos;
            if (size.HasValue) rt.sizeDelta = size.Value;
        }
    }
}
