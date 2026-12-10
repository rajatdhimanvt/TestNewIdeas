using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Top-level UI Coordinator for Geometry Box Tilt Maze on `[GeometryMaze_Canvas]`.
    /// Delegates all panel layout, styling, button wiring, and Inspector references to each
    /// dedicated per-panel MonoBehaviour script attached directly to its own UI panel &amp; prefab.
    /// </summary>
    public class GeometryMazeUI : MonoBehaviour
    {
        [Header("Per-Panel Scripts")]
        [SerializeField] private GeometryMazeGameplayHudPanel gameplayHudPanel;
        [SerializeField] private GeometryMazePausePanel pausePanel;
        [SerializeField] private GeometryMazeWinPanel winPanel;
        [SerializeField] private GeometryMazeGameOverPanel gameOverPanel;
        [SerializeField] private GeometryMazeToastPanel toastPanel;
        [SerializeField] private GeometryMazeZigzagMapView zigzagMapView;
        [SerializeField] private GeometryMazeSpinnerPanel spinnerPanel;
        [SerializeField] private GeometryMazeShieldPanel shieldPanel;
        [SerializeField] private GeometryMazeWorkshopShopPanel workshopShopPanel;
        [SerializeField] private GeometryMazeTutorialGuidePanel tutorialGuidePanel;
        [SerializeField] private GeometryMazeHintBannerPanel hintBannerPanel;
        [SerializeField] private GeometryMazeTutorial tutorial;
        [SerializeField] private GeometryMazeFpsCounter fpsCounter;

        [Header("Legacy / Disabled Root Panels")]
        [HideInInspector, SerializeField] private GameObject mainMenuPanel;
        [HideInInspector, SerializeField] private GameObject levelSelectPanel;

        [Header("Shared Sprites & Typography")]
        [SerializeField] private TMP_FontAsset uiFont;
        [SerializeField] private Sprite circleSprite;
        [SerializeField] private Sprite uiCardSprite;
        [SerializeField] private Sprite uiButtonSprite;
        [SerializeField] private Sprite starSprite;
        [SerializeField] private Sprite deskWoodSprite;
        [SerializeField] private Sprite graphPaperSprite;
        [SerializeField] private Sprite cyberGraphPaperSprite;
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
        [SerializeField] private Sprite goalSprite;
        [SerializeField] private Sprite holeSprite;
        [SerializeField] private Sprite pinSprite;
        [SerializeField] private Sprite breakableChalkSprite;
        [SerializeField] private Sprite oneWayGateSprite;
        [SerializeField] private Sprite phoneTiltSprite;
        [SerializeField] private Sprite handPointerSprite;
        [SerializeField] private Sprite trayBaseSprite;
        [SerializeField] private Sprite wallSprite;
        [SerializeField] private Sprite hingeSprite;
        [SerializeField] private Sprite claspSprite;
        [SerializeField] private Sprite rulerSprite;
        [SerializeField] private Sprite acrylicLidSprite;
        [SerializeField] private Sprite pitShieldIconSprite;
        [SerializeField] private Sprite schoolPencilSprite;
        [SerializeField] private Sprite schoolSharpenerSprite;

        private GeometryMazeManager manager;
        private GeometryMazeTiltInput tiltInput;
        private GeometryMazeBoardBuilder boardPreviewSource;

        private bool hooksBound;
        private Vector2Int lastResponsiveScreenSize;
        private Rect lastResponsiveSafeArea;

        public GeometryMazeGameplayHudPanel GameplayHudPanel => gameplayHudPanel;
        public GeometryMazePausePanel PausePanel => pausePanel;
        public GeometryMazeWinPanel WinPanel => winPanel;
        public GeometryMazeGameOverPanel GameOverPanel => gameOverPanel;
        public GeometryMazeToastPanel ToastPanel => toastPanel;
        public GeometryMazeZigzagMapView ZigzagMapView => zigzagMapView;
        public GeometryMazeSpinnerPanel SpinnerPanel => spinnerPanel;
        public GeometryMazeShieldPanel ShieldPanel => shieldPanel;
        public GeometryMazeWorkshopShopPanel WorkshopShopPanel => workshopShopPanel;
        public GeometryMazeTutorialGuidePanel TutorialGuidePanel => tutorialGuidePanel;
        public GeometryMazeHintBannerPanel HintBannerPanel => hintBannerPanel;
        public GeometryMazeTutorial Tutorial => tutorial;
        public GeometryMazeFpsCounter FpsCounter => fpsCounter;

        public void SetBoardPreviewSource(GeometryMazeBoardBuilder source)
        {
            boardPreviewSource = source;
        }

#if UNITY_EDITOR
        public void SetExtraTutorialSprites(Sprite goal, Sprite hole, Sprite pin, Sprite chalkWall, Sprite oneWay, Sprite phoneTilt, Sprite handPointer = null)
        {
            goalSprite = goal;
            holeSprite = hole;
            pinSprite = pin;
            breakableChalkSprite = chalkWall;
            oneWayGateSprite = oneWay;
            phoneTiltSprite = phoneTilt;
            if (handPointer != null) handPointerSprite = handPointer;
        }

        public void SetExtraBoardPreviewSprites(
            Sprite tray,
            Sprite wall,
            Sprite hinge,
            Sprite clasp,
            Sprite ruler,
            Sprite acrylic,
            Sprite pitShield = null,
            Sprite pencil = null,
            Sprite sharpener = null,
            Sprite cyberGraph = null)
        {
            trayBaseSprite = tray;
            wallSprite = wall;
            hingeSprite = hinge;
            claspSprite = clasp;
            rulerSprite = ruler;
            acrylicLidSprite = acrylic;
            if (pitShield != null) pitShieldIconSprite = pitShield;
            if (pencil != null) schoolPencilSprite = pencil;
            if (sharpener != null) schoolSharpenerSprite = sharpener;
            if (cyberGraph != null) cyberGraphPaperSprite = cyberGraph;
        }

        public void BuildSceneUIPreBaked(
            GeometryMazeLevelCatalog catalog,
            TMP_FontAsset sharedFont,
            Sprite circleSpr,
            GeometryMazeMapConfig mapConfig = null,
            GeometryMazeShopCatalog shopCatalog = null,
            Shader spotlightMaskShader = null,
            bool preserveExistingLayout = false)
        {
            EnsureFallbackSprites();
            EnsureResponsiveCanvasScaler();
            EnsureAllPerPanelComponents(uiFont);
            gameplayHudPanel?.CacheMissingRefsFromHierarchy();

            if (sharedFont == null)
            {
                sharedFont = uiFont != null ? uiFont : (gameplayHudPanel != null && gameplayHudPanel.PrimaryFont != null ? gameplayHudPanel.PrimaryFont : TMP_Settings.defaultFontAsset);
            }
            uiFont = sharedFont;

            if (circleSpr == null)
            {
                circleSpr = circleSprite != null ? circleSprite : (gameplayHudPanel != null && gameplayHudPanel.SpiritCircleSprite != null ? gameplayHudPanel.SpiritCircleSprite : GeometryMazeRuntimeSprites.GetCircleSprite());
            }
            circleSprite = circleSpr;

            spinnerPanel?.BuildInTarget(uiCardSprite, pillSprite, spinWheelSprite, wheelPointerSprite, sharedFont);
            shieldPanel?.BuildInTarget(uiCardSprite, pillSprite, sharedFont, pitShieldIconSprite, holeSprite, chromeBallSprite);
            workshopShopPanel?.BuildInTarget(uiCardSprite, pillSprite, sharedFont, chromeBallSprite, CreateShopPreviewSprites(circleSpr), shopCatalog);

            if (zigzagMapView != null)
            {
                zigzagMapView.BuildForEditorScene(zigzagMapView.transform, null, catalog, CreateSpriteBundle(circleSpr), sharedFont, mapConfig);
            }

            if (tutorial == null) tutorial = GeometryMazeUIKit.GetOrAddComponent<GeometryMazeTutorial>(gameObject);
            tutorial.SetPanelReferences(tutorialGuidePanel, hintBannerPanel);
            tutorial.BuildForEditorScene(transform, sharedFont, CreateTutorialSprites(circleSpr));
            if (spotlightMaskShader != null)
            {
                UnityEditor.SerializedObject tSo = new UnityEditor.SerializedObject(tutorial);
                UnityEditor.SerializedProperty shProp = tSo.FindProperty("spotlightMaskShader");
                if (shProp != null) shProp.objectReferenceValue = spotlightMaskShader;
                tSo.ApplyModifiedPropertiesWithoutUndo();
            }

            gameplayHudPanel?.RestyleAndBind(sharedFont, pillSprite, uiCardSprite, circleSpr, null, null, null, null, null, preserveExistingLayout);
            pausePanel?.RestyleAndBind(sharedFont, pillSprite, null, null, null, null, null, null, null, null, null, null, null, preserveExistingLayout);
            winPanel?.RestyleAndBind(sharedFont, pillSprite, null, null, null, null, preserveExistingLayout);
            gameOverPanel?.RestyleAndBind(sharedFont, pillSprite, null, null, null, null, preserveExistingLayout);
            toastPanel?.RestyleAndBind(sharedFont, preserveExistingLayout);

            fpsCounter = GeometryMazeFpsCounter.BindOrCreate(transform, pillSprite, circleSpr, sharedFont);

            ApplyEditorDefaultPanelOrderAndVisibility();
            MarkAllPanelsDirty();
        }

        private void ApplyEditorDefaultPanelOrderAndVisibility()
        {
            if (zigzagMapView != null && zigzagMapView.PanelRoot != null)
            {
                zigzagMapView.PanelRoot.transform.SetAsFirstSibling();
                zigzagMapView.PanelRoot.SetActive(true);
            }
            if (gameplayHudPanel != null) gameplayHudPanel.gameObject.SetActive(false);
            if (pausePanel != null)
            {
                pausePanel.transform.SetSiblingIndex(Mathf.Min(2, transform.childCount - 1));
                pausePanel.gameObject.SetActive(false);
            }
            if (winPanel != null) winPanel.gameObject.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false);
            spinnerPanel?.Close(force: true);
            shieldPanel?.Close();
            workshopShopPanel?.Close();
            tutorialGuidePanel?.HideImmediate();
            hintBannerPanel?.HideImmediate();
            toastPanel?.HideImmediate();
            if (fpsCounter != null)
            {
                fpsCounter.transform.SetAsLastSibling();
                fpsCounter.gameObject.SetActive(true);
                fpsCounter.SetHeaderPlacement(true);
            }
        }

        private void MarkAllPanelsDirty()
        {
            UnityEditor.EditorUtility.SetDirty(this);
            if (gameplayHudPanel != null) UnityEditor.EditorUtility.SetDirty(gameplayHudPanel);
            if (gameplayHudPanel?.LiveTuningPanel != null) UnityEditor.EditorUtility.SetDirty(gameplayHudPanel.LiveTuningPanel);
            if (pausePanel != null) UnityEditor.EditorUtility.SetDirty(pausePanel);
            if (winPanel != null) UnityEditor.EditorUtility.SetDirty(winPanel);
            if (gameOverPanel != null) UnityEditor.EditorUtility.SetDirty(gameOverPanel);
            if (toastPanel != null) UnityEditor.EditorUtility.SetDirty(toastPanel);
            if (zigzagMapView != null) UnityEditor.EditorUtility.SetDirty(zigzagMapView);
            if (spinnerPanel != null) UnityEditor.EditorUtility.SetDirty(spinnerPanel);
            if (shieldPanel != null) UnityEditor.EditorUtility.SetDirty(shieldPanel);
            if (workshopShopPanel != null) UnityEditor.EditorUtility.SetDirty(workshopShopPanel);
            if (tutorialGuidePanel != null) UnityEditor.EditorUtility.SetDirty(tutorialGuidePanel);
            if (hintBannerPanel != null) UnityEditor.EditorUtility.SetDirty(hintBannerPanel);
            if (tutorial != null) UnityEditor.EditorUtility.SetDirty(tutorial);
            if (fpsCounter != null) UnityEditor.EditorUtility.SetDirty(fpsCounter);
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
                GeometryMazeRuntimeTuning.OnTuningChanged += OnRuntimeTuningChanged;
                GameEvents.OnShowToast += ShowBannerToast;
            }

            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);

            EnsureResponsiveCanvasScaler();
            EnsureAllPerPanelComponents(uiFont);
            gameplayHudPanel?.CacheMissingRefsFromHierarchy();

            TMP_FontAsset sharedFont = uiFont != null
                ? uiFont
                : (gameplayHudPanel != null && gameplayHudPanel.PrimaryFont != null ? gameplayHudPanel.PrimaryFont : TMP_Settings.defaultFontAsset);
            Sprite circleSpr = circleSprite != null
                ? circleSprite
                : (gameplayHudPanel != null && gameplayHudPanel.SpiritCircleSprite != null ? gameplayHudPanel.SpiritCircleSprite : GeometryMazeRuntimeSprites.GetCircleSprite());

            GeometryMazeWorldPopup.SetFont(sharedFont);

            InitializeFeaturePanels(sharedFont, circleSpr);
            BindCoreGamePanels(sharedFont, circleSpr);

            if (fpsCounter == null)
            {
                fpsCounter = GeometryMazeFpsCounter.BindOrCreate(transform, pillSprite, circleSpr, sharedFont);
            }

            ApplyResponsiveLayout();
            pausePanel?.SyncSensitivityWidgets();
            pausePanel?.UpdateMuteLabel();
            pausePanel?.UpdateMusicLabel();
            gameplayHudPanel?.UpdateControlsHint(tiltInput);
        }

        private void OnDestroy()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged -= OnRuntimeTuningChanged;
            GameEvents.OnShowToast -= ShowBannerToast;
        }

        private void Update()
        {
            if (Screen.width != lastResponsiveScreenSize.x || Screen.height != lastResponsiveScreenSize.y || Screen.safeArea != lastResponsiveSafeArea)
            {
                ApplyResponsiveLayout();
            }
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

            if (state != GeometryMazeManager.GameState.Playing && state != GeometryMazeManager.GameState.Paused)
            {
                tutorial?.HideAllForMenu();
            }

            if (state != GeometryMazeManager.GameState.LevelMap)
            {
                spinnerPanel?.Close(force: true);
                shieldPanel?.Close();
                workshopShopPanel?.Close();
            }

            if (gameplayHudPanel != null) gameplayHudPanel.gameObject.SetActive(state == GeometryMazeManager.GameState.Playing);
            if (pausePanel != null) pausePanel.gameObject.SetActive(state == GeometryMazeManager.GameState.Paused);
            if (winPanel != null) winPanel.gameObject.SetActive(state == GeometryMazeManager.GameState.LevelComplete);
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(state == GeometryMazeManager.GameState.GameOver);

            fpsCounter?.SetHeaderPlacement(showMap);

            if (state == GeometryMazeManager.GameState.Playing)
            {
                gameplayHudPanel?.ApplySafeArea();
                gameplayHudPanel?.ResetCachedState();
            }

            if (state != GeometryMazeManager.GameState.Playing)
            {
                gameplayHudPanel?.LiveTuningPanel?.SetOpen(false);
            }

            if (state == GeometryMazeManager.GameState.Paused && pausePanel != null)
            {
                pausePanel.ConfigureForMode(manager != null && manager.OpenedSettingsFromMap);
                pausePanel.SyncSensitivityWidgets();
                pausePanel.SyncTiltModeLabel();
                pausePanel.UpdateMuteLabel();
                pausePanel.UpdateMusicLabel();
                pausePanel.UpdateHapticsLabel();
                pausePanel.UpdateCameraMotionLabel();
                pausePanel.UpdateHandSwapLabel();
            }
            else if (state == GeometryMazeManager.GameState.LevelComplete)
            {
                winPanel?.PopOpen();
            }
            else if (state == GeometryMazeManager.GameState.GameOver)
            {
                gameOverPanel?.RefreshReviveButtonsAndPopOpen();
            }
        }

        public void OnLevelGameplayStarted(GeometryMazeLevelData levelData)
        {
            tutorial?.OnLevelStarted(levelData);
        }

        public void UpdateGameplayHUD(GeometryMazeLevelData level, float elapsedSeconds, int pinsCollected, int totalPins, Vector2 tilt, int goalsCaptured = 0, int requiredGoals = 1)
        {
            gameplayHudPanel?.UpdateHUD(level, elapsedSeconds, pinsCollected, totalPins, tilt, tiltInput, goalsCaptured, requiredGoals);
        }

        public void UpdatePowerGauges(GeometryMazeBallController ball, bool pathGuideActive = false)
        {
            gameplayHudPanel?.UpdatePowerGauges(ball, pathGuideActive);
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
            GeometryMazeManager.PlayMode playMode = GeometryMazeManager.PlayMode.Campaign,
            bool allPinsCollected = false)
        {
            winPanel?.Show(level, timeTaken, stars, pinsCollected, totalPins, coinsEarned, hasNextLevel, isCleanRun, playMode, allPinsCollected);
        }

        public void ShowGameOver(string title, string hint)
        {
            gameOverPanel?.Show(title, hint);
        }

        public void ShowCalibrationToast()
        {
            ShowBannerToast("CENTER SET! HOLD STEADY");
        }

        public void ShowBannerToast(string message)
        {
            toastPanel?.ShowMessage(message);
        }

        private void EnsureResponsiveCanvasScaler()
        {
            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        private void EnsureAllPerPanelComponents(TMP_FontAsset sharedFont)
        {
            gameplayHudPanel = EnsurePanelComponent(gameplayHudPanel, "GameplayHUDPanel");
            pausePanel = EnsurePanelComponent(pausePanel, "PausePanel");
            winPanel = EnsurePanelComponent(winPanel, "LevelCompletePanel");
            gameOverPanel = EnsurePanelComponent(gameOverPanel, "GameOverPanel");

            if (toastPanel == null)
            {
                Transform existingToast = transform.Find("GlobalToastPill");
                if (existingToast == null)
                {
                    GameObject pillGo = GeometryMazeUIKit.CreateCard(transform, "GlobalToastPill", new Vector2(0f, -248f), new Vector2(780f, 74f), pillSprite, new Color(0.10f, 0.16f, 0.26f, 0.94f), raycastTarget: false);
                    GeometryMazeUIKit.EnsureSubCanvas(pillGo, needsRaycaster: false, overrideSorting: true, sortingOrder: 55);
                    GeometryMazeUIKit.CreateText(pillGo.transform, "Text", "", Vector2.zero, new Vector2(740f, 62f), 28f, new Color(0.42f, 0.98f, 0.64f), TextAlignmentOptions.Center, sharedFont);
                    pillGo.SetActive(false);
                    toastPanel = pillGo.AddComponent<GeometryMazeToastPanel>();
                }
                else
                {
                    toastPanel = GeometryMazeUIKit.GetOrAddComponent<GeometryMazeToastPanel>(existingToast.gameObject);
                }
            }

            GeometryMazeZigzagMapView legacyRootMap = GetComponent<GeometryMazeZigzagMapView>();
            if (legacyRootMap != null)
            {
                zigzagMapView = EnsurePanelComponent(zigzagMapView == legacyRootMap ? null : zigzagMapView, "LevelsMapPanel");
                zigzagMapView?.CopyConfigFrom(legacyRootMap);
                if (Application.isPlaying) Destroy(legacyRootMap);
                else DestroyImmediate(legacyRootMap);
            }
            else
            {
                zigzagMapView = EnsurePanelComponent(zigzagMapView, "LevelsMapPanel");
            }

            GeometryMazeLiveTuningPanel legacyRootTuning = GetComponent<GeometryMazeLiveTuningPanel>();
            if (legacyRootTuning != null)
            {
                if (Application.isPlaying) Destroy(legacyRootTuning);
                else DestroyImmediate(legacyRootTuning);
            }

            GeometryMazeModals legacyModals = GetComponent<GeometryMazeModals>();
            if (legacyModals != null)
            {
                if (Application.isPlaying) Destroy(legacyModals);
                else DestroyImmediate(legacyModals);
            }

            spinnerPanel = EnsurePanelComponent(spinnerPanel, "SpinnerModalOverlay");
            shieldPanel = EnsurePanelComponent(shieldPanel, "ShieldModalOverlay");
            workshopShopPanel = EnsurePanelComponent(workshopShopPanel, "CosmeticsShopOverlay");
            tutorialGuidePanel = EnsurePanelComponent(tutorialGuidePanel, "TutorialGuideOverlay");
            hintBannerPanel = EnsurePanelComponent(hintBannerPanel, "MechanicHintBanner");

            if (tutorial == null) tutorial = GeometryMazeUIKit.GetOrAddComponent<GeometryMazeTutorial>(gameObject);
            tutorial.SetPanelReferences(tutorialGuidePanel, hintBannerPanel);
        }

        private T EnsurePanelComponent<T>(T current, string childName) where T : Component
        {
            if (current != null && current.gameObject != gameObject) return current;
            Transform child = transform.Find(childName);
            GameObject target = child != null ? child.gameObject : GeometryMazeUIKit.CreateFullScreenPanel(transform, childName);
            return GeometryMazeUIKit.GetOrAddComponent<T>(target);
        }

        private void InitializeFeaturePanels(TMP_FontAsset sharedFont, Sprite circleSpr)
        {
            spinnerPanel?.Initialize(
                uiCardSprite,
                pillSprite,
                spinWheelSprite,
                wheelPointerSprite,
                sharedFont,
                () => zigzagMapView?.RefreshStatsLabels());

            shieldPanel?.Initialize(
                uiCardSprite,
                pillSprite,
                sharedFont,
                () => zigzagMapView?.RefreshStatsLabels(),
                () => workshopShopPanel?.RefreshShopModal(),
                pitShieldIconSprite,
                holeSprite,
                chromeBallSprite);

            workshopShopPanel?.Initialize(
                uiCardSprite,
                pillSprite,
                sharedFont,
                () => zigzagMapView?.RefreshStatsLabels(),
                ShowBannerToast,
                chromeBallSprite,
                CreateShopPreviewSprites(circleSpr),
                () => manager?.WatchAdForFreeCoins(() =>
                {
                    zigzagMapView?.RefreshStatsLabels();
                    workshopShopPanel?.RefreshShopModal();
                }),
                playWithTrialCallback: () => manager?.PlayContinueOrLevel1());

            zigzagMapView?.Initialize(
                zigzagMapView.transform,
                manager,
                CreateSpriteBundle(circleSpr),
                sharedFont,
                onOpenSpinner: () => spinnerPanel?.Open(),
                onOpenShields: () => shieldPanel?.Open(),
                onOpenSettings: () => manager?.OpenSettingsFromMap(),
                onWatchAdCoins: () => manager?.WatchAdForFreeCoins(() =>
                {
                    zigzagMapView?.RefreshStatsLabels();
                    workshopShopPanel?.RefreshShopModal();
                }),
                onShowToast: ShowBannerToast,
                onOpenShop: () => workshopShopPanel?.Open(),
                onStartDaily: () => manager?.StartDailyChallenge(),
                onStartEndless: () => manager?.StartEndlessStreak(1),
                onOpenGuide: () => tutorial?.OpenFullOnboardingGuide(openedFromMap: true));

            tutorial?.Initialize(
                transform,
                manager,
                tiltInput,
                sharedFont,
                CreateTutorialSprites(circleSpr),
                tutorialGuidePanel,
                hintBannerPanel);
        }

        private void BindCoreGamePanels(TMP_FontAsset sharedFont, Sprite circleSpr)
        {
            gameplayHudPanel?.RestyleAndBind(
                sharedFont,
                pillSprite,
                uiCardSprite,
                circleSpr,
                onCalibrate: () => manager?.CalibrateTilt(),
                onRestart: () => manager?.RetryLevel(skipInterstitial: true),
                onPause: () => manager?.PauseGame(),
                onBrakeHeld: held => manager?.SetBrakeHeld(held),
                onHop: () => manager?.TriggerHop(),
                preserveExistingLayout: false,
                onPathGuide: () => manager?.TriggerPathGuideBooster());

            pausePanel?.RestyleAndBind(
                sharedFont,
                pillSprite,
                onCalibrate: () => manager?.CalibrateTilt(),
                onResume: () => manager?.ResumeGame(),
                onRestart: () => manager?.RetryLevel(skipInterstitial: true),
                onSwitchGame: () => manager?.SwitchToOtherGame(),
                onOpenMap: () => manager?.OpenLevelMap(),
                onCycleTiltMode: () =>
                {
                    manager?.CycleTiltControlMode();
                    pausePanel?.SyncTiltModeLabel();
                },
                onToggleAutoCenter: ToggleAutoCenterOnStart,
                onToggleMute: ToggleAudioMute,
                onToggleHaptics: ToggleHaptics,
                onOpenHowToPlay: () =>
                {
                    bool openedFromMap = manager != null && manager.OpenedSettingsFromMap;
                    manager?.ResumeGame();
                    tutorial?.OpenFullOnboardingGuide(openedFromMap);
                },
                onSensitivityChanged: OnSensitivityChanged,
                onToggleMusic: ToggleMusicMute,
                onCycleCameraMotion: CycleCameraMotion,
                onToggleHandSwap: ToggleHandSwap);

            winPanel?.RestyleAndBind(
                sharedFont,
                pillSprite,
                onDoubleCoinsAd: () =>
                {
                    manager?.DoubleLastWinCoinsWithAd(() =>
                    {
                        winPanel?.SetCoinsDoubled(manager != null ? manager.LastCoinsEarned : 0);
                        zigzagMapView?.RefreshStatsLabels();
                    });
                },
                onNextLevel: () => manager?.LoadNextLevel(),
                onReplay: () => manager?.RetryLevel(),
                onOpenLevelsMap: () => manager?.OpenLevelMap(),
                preserveExistingLayout: false,
                onShareCopied: msg => ShowBannerToast(msg));

            gameOverPanel?.RestyleAndBind(
                sharedFont,
                pillSprite,
                onReviveShield: () => manager?.ReviveWithShield(),
                onReviveAd: () => manager?.ReviveWithAd(),
                onRetry: () => manager?.RetryLevel(),
                onOpenMap: () => manager?.OpenLevelMap());

            toastPanel?.RestyleAndBind(sharedFont);
        }

        private void ApplyResponsiveLayout()
        {
            lastResponsiveScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastResponsiveSafeArea = Screen.safeArea;

            gameplayHudPanel?.ApplySafeArea();
            toastPanel?.ApplySafeArea();
            zigzagMapView?.ApplyResponsiveLayout();
            spinnerPanel?.ApplyResponsiveLayout();
            shieldPanel?.ApplyResponsiveLayout();
            workshopShopPanel?.ApplyResponsiveLayout();
            tutorial?.ApplyResponsiveLayout();
            gameplayHudPanel?.LiveTuningPanel?.ApplyResponsiveLayout();
            pausePanel?.ApplyResponsiveLayout();
            winPanel?.ApplyResponsiveLayout();
            gameOverPanel?.ApplyResponsiveLayout();

            bool showMap = zigzagMapView != null && zigzagMapView.PanelRoot != null && zigzagMapView.PanelRoot.activeSelf;
            fpsCounter?.SetHeaderPlacement(showMap);
        }

        private void OnRuntimeTuningChanged()
        {
            pausePanel?.SyncSensitivityWidgets();
        }

        private void OnSensitivityChanged(float value)
        {
            GeometryMazeRuntimeTuning.TiltSensitivity = value;
            if (tiltInput != null)
            {
                tiltInput.Sensitivity = value;
            }
            pausePanel?.SyncSensitivityWidgets();
        }

        private void ToggleAutoCenterOnStart()
        {
            GeometryMazeCosmetics.AutoCenterOnLevelStart = !GeometryMazeCosmetics.AutoCenterOnLevelStart;
            pausePanel?.UpdateAutoCenterLabel();
            GeometryMazeAudio.PlayClick();
            if (GeometryMazeCosmetics.AutoCenterOnLevelStart)
            {
                tiltInput?.BeginAutoCenterCalibration();
            }
        }

        private void ToggleAudioMute()
        {
            GeometryMazeAudio.IsMuted = !GeometryMazeAudio.IsMuted;
            pausePanel?.UpdateMuteLabel();
            GeometryMazeAudio.PlayClick();
        }

        private void ToggleMusicMute()
        {
            GeometryMazeAudio.IsMusicMuted = !GeometryMazeAudio.IsMusicMuted;
            pausePanel?.UpdateMusicLabel();
            GeometryMazeAudio.PlayClick();
        }

        private void ToggleHaptics()
        {
            GeometryMazeHaptics.CycleStrength();
            pausePanel?.UpdateHapticsLabel();
            GeometryMazeAudio.PlayClick();
            if (GeometryMazeHaptics.IsEnabled)
            {
                GeometryMazeHaptics.TriggerMediumImpact();
            }
        }

        private void CycleCameraMotion()
        {
            int next = ((int)GeometryMazeCosmetics.CameraMotion + 1) % 3;
            GeometryMazeCosmetics.CameraMotion = (CameraMotionMode)next;
            pausePanel?.UpdateCameraMotionLabel();
            GeometryMazeAudio.PlayClick();
        }

        private void ToggleHandSwap()
        {
            GeometryMazeCosmetics.LeftHandedHud = !GeometryMazeCosmetics.LeftHandedHud;
            pausePanel?.UpdateHandSwapLabel();
            gameplayHudPanel?.ApplyHandednessLayout();
            GeometryMazeAudio.PlayClick();
            ShowBannerToast(GeometryMazeCosmetics.LeftHandedHud ? "LEFT-HANDED HUD ACTIVE" : "RIGHT-HANDED HUD ACTIVE");
        }

        private void EnsureFallbackSprites()
        {
            if (graphPaperSprite == null) graphPaperSprite = GeometryMazeRuntimeSprites.GetGraphPaperSprite();
            if (cyberGraphPaperSprite == null) cyberGraphPaperSprite = GeometryMazeRuntimeSprites.GetCyberGraphPaperSprite();
            if (pillSprite == null) pillSprite = GeometryMazeRuntimeSprites.GetPillSprite();
            if (dottedRingSprite == null) dottedRingSprite = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            if (rulerDockSprite == null) rulerDockSprite = GeometryMazeRuntimeSprites.GetRulerDockSprite();
            if (setSquareSprite == null) setSquareSprite = GeometryMazeRuntimeSprites.GetSetSquareSprite();
            if (spinWheelSprite == null) spinWheelSprite = GeometryMazeRuntimeSprites.GetSpinWheelSprite();
            if (wheelPointerSprite == null) wheelPointerSprite = GeometryMazeRuntimeSprites.GetWheelPointerSprite();
            if (phoneTiltSprite == null) phoneTiltSprite = GeometryMazeRuntimeSprites.GetPhoneTiltSprite();
            if (handPointerSprite == null) handPointerSprite = GeometryMazeRuntimeSprites.GetHandPointerSprite();
            if (breakableChalkSprite == null) breakableChalkSprite = GeometryMazeRuntimeSprites.GetBreakableChalkSprite();
            if (oneWayGateSprite == null) oneWayGateSprite = GeometryMazeRuntimeSprites.GetOneWayGateSprite();
            if (pitShieldIconSprite == null) pitShieldIconSprite = GeometryMazeRuntimeSprites.GetPitShieldIconSprite();
            if (schoolPencilSprite == null) schoolPencilSprite = GeometryMazeRuntimeSprites.GetSchoolPencilSprite();
            if (schoolSharpenerSprite == null) schoolSharpenerSprite = GeometryMazeRuntimeSprites.GetSchoolSharpenerSprite();
        }

        private GeometryMazeShopPreviewSprites CreateShopPreviewSprites(Sprite circleSpr)
        {
            GeometryMazeShopPreviewSprites ps = boardPreviewSource != null
                ? boardPreviewSource.GetShopPreviewSprites()
                : default;

            if (ps.deskWood == null) ps.deskWood = deskWoodSprite;
            if (ps.graphPaper == null) ps.graphPaper = graphPaperSprite;
            if (ps.trayBase == null) ps.trayBase = trayBaseSprite;
            if (ps.wall == null) ps.wall = wallSprite;
            if (ps.hinge == null) ps.hinge = hingeSprite;
            if (ps.clasp == null) ps.clasp = claspSprite;
            if (ps.protractor == null) ps.protractor = protractorSprite;
            if (ps.ruler == null) ps.ruler = rulerSprite != null ? rulerSprite : rulerDockSprite;
            if (ps.hole == null) ps.hole = holeSprite;
            if (ps.goal == null) ps.goal = goalSprite;
            if (ps.goldPin == null) ps.goldPin = pinSprite;
            if (ps.eraser == null) ps.eraser = eraserSprite;
            if (ps.acrylicLid == null) ps.acrylicLid = acrylicLidSprite;
            if (ps.circle == null) ps.circle = circleSpr;
            if (ps.chromeBall == null) ps.chromeBall = chromeBallSprite;
            return ps;
        }

        private GeometryMazeZigzagMapView.SpriteBundle CreateSpriteBundle(Sprite circleSpr)
        {
            return new GeometryMazeZigzagMapView.SpriteBundle
            {
                deskWood = deskWoodSprite,
                graphPaper = graphPaperSprite,
                cyberGraphPaper = cyberGraphPaperSprite,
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
                spinWheel = spinWheelSprite,
                ruler = rulerSprite != null ? rulerSprite : rulerDockSprite,
                pitShieldIcon = pitShieldIconSprite,
                schoolPencil = schoolPencilSprite,
                schoolSharpener = schoolSharpenerSprite,
                goldPin = pinSprite
            };
        }

        private GeometryMazeTutorial.TutorialSprites CreateTutorialSprites(Sprite circleSpr)
        {
            return new GeometryMazeTutorial.TutorialSprites
            {
                card9Slice = uiCardSprite,
                pill9Slice = pillSprite,
                circleSoft = circleSpr,
                dottedRing = dottedRingSprite,
                chromeBall = chromeBallSprite,
                star = starSprite,
                eraser = eraserSprite,
                magnet = magnetSprite,
                protractor = protractorSprite,
                setSquare = setSquareSprite,
                phoneTilt = phoneTiltSprite,
                handPointer = handPointerSprite,
                breakableChalk = breakableChalkSprite,
                oneWayGate = oneWayGateSprite,
                goalPocket = goalSprite,
                holePit = holeSprite,
                goldPin = pinSprite
            };
        }
    }
}
