using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Top-level controller for the Geometry Box Tilt Maze game.
    /// Coordinates Campaign, Daily Seeded Challenge, and Endless Streak modes,
    /// 2.5D perspective CameraRig, Best-Time Ghost Runner, Brake/Hop powers,
    /// Clean Run Crowns, Shield/Ad revives, and UI state transitions.
    /// </summary>
    public class GeometryMazeManager : MonoBehaviour
    {
        public enum GameState
        {
            LevelMap,
            Playing,
            Paused,
            LevelComplete,
            GameOver
        }

        public enum PlayMode
        {
            Campaign = 0,
            DailyChallenge = 1,
            EndlessStreak = 2,
            TutorialPractice = 3
        }

        [Header("Scene References")]
        [SerializeField] private GeometryMazeLevelCatalog levelCatalog;
        [SerializeField] private GeometryMazeBoardBuilder boardBuilder;
        [SerializeField] private GeometryMazeTiltInput tiltInput;
        [SerializeField] private GeometryMazeUI mazeUI;

        private GameState currentState = GameState.LevelMap;
        private PlayMode currentPlayMode = PlayMode.Campaign;
        private int activeLevelIndex;
        private int endlessStreak = 1;
        private GeometryMazeLevelData activeLevelData;
        private GeometryMazeLevelData runtimeGeneratedLevel;
        private float levelElapsedTime;
        private int pinsCollected;
        private int totalPinsInLevel;
        private int requiredGoals = 1;
        private int capturedGoalsCount;
        private int wallHitsInRun;
        private int closeCallBonusCoins;
        private int pinBonusCoinsEarned;
        private int lastCoinsEarned;
        private bool lastFailWasTimeOut;
        private bool openedSettingsFromMap;
        private bool isPausedForTutorial;
        private bool rollingLoopStopped = true;
        private bool trialUsedInCurrentLevel;
        private bool trialCompletedInCurrentLevel;
        private int lastUrgentSecondTicked = -1;
        private readonly HashSet<GeometryMazeBallController> capturedBalls = new HashSet<GeometryMazeBallController>();

        private GeometryMazeCameraRig cameraRig;
        private GeometryMazeGhostRunner ghostRunner;

        public GameState CurrentState => currentState;
        public PlayMode ActivePlayMode => currentPlayMode;
        public int EndlessStreak => endlessStreak;
        public int ActiveLevelIndex => activeLevelIndex;
        public bool OpenedSettingsFromMap => openedSettingsFromMap;
        public int LastCoinsEarned => lastCoinsEarned;
        public int LevelCount => levelCatalog != null ? levelCatalog.LevelCount : 0;
        public int UnlockedLevelCount => GeometryMazeProgress.GetUnlockedCount(LevelCount);
        public GeometryMazeBallController ActivePrimaryBall => boardBuilder != null ? boardBuilder.ActiveBall : null;
        public IReadOnlyList<GeometryMazeBallController> ActiveBalls => boardBuilder != null ? boardBuilder.ActiveBalls : null;
        public IReadOnlyList<GeometryMazeGoal> ActiveGoals => boardBuilder != null ? boardBuilder.ActiveGoals : null;

        private void Awake()
        {
            EnsureLevelCatalogLoaded();
            ghostRunner = GetComponent<GeometryMazeGhostRunner>();
            if (ghostRunner == null) ghostRunner = gameObject.AddComponent<GeometryMazeGhostRunner>();
        }

        private void EnsureLevelCatalogLoaded()
        {
            if (levelCatalog != null && levelCatalog.LevelCount > 0) return;

            levelCatalog = Resources.Load<GeometryMazeLevelCatalog>("GeometryMazeLevelCatalog");
#if UNITY_EDITOR
            if (levelCatalog == null || levelCatalog.LevelCount == 0)
            {
                levelCatalog = UnityEditor.AssetDatabase.LoadAssetAtPath<GeometryMazeLevelCatalog>(
                    "Assets/GeometryBoxMaze/Data/GeometryMazeLevelCatalog.asset");
            }
#endif
        }

        private void Start()
        {
            EnsureLevelCatalogLoaded();
            Time.timeScale = 1f;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (Application.isMobilePlatform)
            {
                try
                {
                    Screen.orientation = ScreenOrientation.Portrait;
                    Screen.sleepTimeout = SleepTimeout.NeverSleep;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GeometryMazeManager] Mobile display config skipped: {ex.Message}");
                }
            }

            try
            {
                AdsManager.EnsureInstance();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GeometryMazeManager] AdsManager init skipped: {ex.Message}");
            }
            GeometryMazeProgress.EnsureStarterCoinsGranted();

            cameraRig = GeometryMazeCameraRig.EnsureOnMainCamera();
            if (cameraRig != null)
            {
                cameraRig.BindTiltSource(tiltInput);
                cameraRig.SetGameplayBoardTiltActive(false);
            }

            if (mazeUI != null)
            {
                mazeUI.SetBoardPreviewSource(boardBuilder);
                mazeUI.Bind(this, tiltInput);
            }

#if UNITY_EDITOR
            int testLevelNum = UnityEditor.EditorPrefs.GetInt("GeometryMaze_EditorPlayTestLevel", -1);
            if (testLevelNum >= 0 && levelCatalog != null)
            {
                UnityEditor.EditorPrefs.DeleteKey("GeometryMaze_EditorPlayTestLevel");
                int matchIdx = levelCatalog.FindLevelIndexByNumber(testLevelNum);
                if (matchIdx >= 0)
                {
                    StartLevel(matchIdx);
                    return;
                }
            }
#endif

            if (!GeometryMazeTutorial.HasCompletedOnboarding())
            {
                StartTutorialPracticeLevel();
                return;
            }

            OpenLevelMap();
        }

        private void OnDisable()
        {
            GeometryMazeAudio.StopRollingLoop();
            if (runtimeGeneratedLevel != null)
            {
                Destroy(runtimeGeneratedLevel);
                runtimeGeneratedLevel = null;
            }
        }

        private void Update()
        {
            if (currentState != GameState.Playing || isPausedForTutorial)
            {
                if (!rollingLoopStopped)
                {
                    GeometryMazeAudio.UpdateRollingLoop(0f);
                    rollingLoopStopped = true;
                }
                return;
            }

            rollingLoopStopped = false;
            levelElapsedTime += Time.deltaTime;
            ghostRunner?.Tick(levelElapsedTime);

            float maxSpeedNorm = 0f;
            if (boardBuilder != null && boardBuilder.ActiveBalls != null)
            {
                var balls = boardBuilder.ActiveBalls;
                for (int i = 0; i < balls.Count; i++)
                {
                    if (balls[i] != null)
                    {
                        maxSpeedNorm = Mathf.Max(maxSpeedNorm, balls[i].CurrentSpeedNormalized);
                    }
                }
            }
            GeometryMazeAudio.UpdateRollingLoop(maxSpeedNorm);

            if (Keyboard.current != null)
            {
                SetBrakeHeld(Keyboard.current.spaceKey.isPressed);
                if (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame)
                {
                    TriggerHop();
                }

                if (Keyboard.current.rKey.wasPressedThisFrame)
                {
                    RetryLevel(skipInterstitial: true);
                }
                else if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    PauseGame();
                }
            }

            if (mazeUI != null)
            {
                mazeUI.UpdateGameplayHUD(
                    activeLevelData,
                    levelElapsedTime,
                    pinsCollected,
                    totalPinsInLevel,
                    tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero,
                    capturedGoalsCount,
                    requiredGoals);
                mazeUI.UpdatePowerGauges(ActivePrimaryBall, boardBuilder != null && boardBuilder.IsPathGuideActive);
            }

            if (activeLevelData != null && activeLevelData.timeTrialLimit > 0f)
            {
                float remaining = activeLevelData.timeTrialLimit - levelElapsedTime;
                int ceilRemaining = Mathf.CeilToInt(remaining);
                if (remaining > 0f && ceilRemaining >= 1 && ceilRemaining <= 5 && ceilRemaining != lastUrgentSecondTicked)
                {
                    lastUrgentSecondTicked = ceilRemaining;
                    GeometryMazeAudio.PlayTimerUrgentTick(ceilRemaining);
                }

                if (levelElapsedTime >= activeLevelData.timeTrialLimit)
                {
                    HandleTimeExpired();
                    return;
                }
            }
        }

        public void SetGameplayPausedForTutorial(bool paused, bool recenterOnResume = true)
        {
            isPausedForTutorial = paused;
            if (currentState != GameState.Playing) return;

            if (paused)
            {
                GeometryMazeAudio.StopRollingLoop();
                SetBrakeHeld(false);
                boardBuilder?.SetAllBallsSimulationActive(false);
            }
            else
            {
                boardBuilder?.SetAllBallsSimulationActive(true);
                if (recenterOnResume && tiltInput != null)
                {
                    tiltInput.ResetInputState();
                    if (GeometryMazeCosmetics.AutoCenterOnLevelStart)
                    {
                        tiltInput.BeginAutoCenterCalibration();
                    }
                }
            }
        }

        public void SetBrakeHeld(bool held)
        {
            if (currentState != GameState.Playing || boardBuilder == null || boardBuilder.ActiveBalls == null) return;
            var balls = boardBuilder.ActiveBalls;
            for (int i = 0; i < balls.Count; i++)
            {
                if (balls[i] != null) balls[i].SetBrakeHeld(held);
            }
        }

        public void TriggerHop()
        {
            if (currentState != GameState.Playing || boardBuilder == null || boardBuilder.ActiveBalls == null) return;
            var balls = boardBuilder.ActiveBalls;
            for (int i = 0; i < balls.Count; i++)
            {
                if (balls[i] != null) balls[i].TryTriggerHop();
            }
        }

        public void TriggerPathGuideBooster()
        {
            if (currentState != GameState.Playing || boardBuilder == null) return;
            GeometryMazeAudio.PlayClick();

            if (boardBuilder.IsPathGuideActive)
            {
                NotifyBannerToast("IMAGINARY PATH ALREADY ACTIVE!");
                return;
            }

            if (GeometryMazeProgress.TryConsumePathGuide())
            {
                boardBuilder.ActivatePathGuide();
                GeometryMazeAudio.PlayBoosterActivate();
                GeometryMazeHaptics.TriggerLightImpact();
                mazeUI?.UpdatePowerGauges(ActivePrimaryBall, true);
                NotifyBannerToast("FOLLOW THE IMAGINARY PATH!");
                return;
            }

            AdsManager.EnsureInstance().ShowRewarded(AdPlacement.HudFreeCoins, () =>
            {
                if (boardBuilder != null && currentState == GameState.Playing)
                {
                    boardBuilder.ActivatePathGuide();
                    GeometryMazeAudio.PlayBoosterActivate();
                    GeometryMazeHaptics.TriggerLightImpact();
                    mazeUI?.UpdatePowerGauges(ActivePrimaryBall, true);
                    NotifyBannerToast("FREE AD PATH GUIDE ACTIVE!");
                }
            });
        }

        public void PlayContinueOrLevel1()
        {
            GeometryMazeAudio.PlayClick();
            int targetIdx = Mathf.Clamp(UnlockedLevelCount - 1, 0, Mathf.Max(0, LevelCount - 1));
            StartLevel(targetIdx);
        }

        private void ExpireWorkshopTrialIfActive(bool showEndedToast)
        {
            bool hadTrial = GeometryMazeCosmetics.ConsumeActiveTrialsIfAny();
            trialUsedInCurrentLevel = false;
            trialCompletedInCurrentLevel = false;
            if (hadTrial && showEndedToast)
            {
                NotifyBannerToast("FREE TRIAL ENDED — UNLOCK IN WORKSHOP!");
            }
        }

        public void OpenLevelMap()
        {
            GeometryMazeAudio.StopRollingLoop();
            Time.timeScale = 1f;
            openedSettingsFromMap = false;
            isPausedForTutorial = false;
            currentPlayMode = PlayMode.Campaign;
            ghostRunner?.StopAndClear();
            cameraRig?.SetGameplayBoardTiltActive(false);

            if (trialUsedInCurrentLevel)
            {
                ExpireWorkshopTrialIfActive(showEndedToast: trialCompletedInCurrentLevel);
            }

            if (boardBuilder != null)
            {
                boardBuilder.SetAllBallsSimulationActive(false);
                boardBuilder.ClearCurrentBoard();
            }
            SetState(GameState.LevelMap);
        }

        public void OpenSettingsFromMap()
        {
            GeometryMazeAudio.PlayClick();
            openedSettingsFromMap = true;
            SetState(GameState.Paused);
        }

        public void StartTutorialPracticeLevel()
        {
            Time.timeScale = 1f;
            openedSettingsFromMap = false;
            currentPlayMode = PlayMode.TutorialPractice;

            if (runtimeGeneratedLevel != null) Destroy(runtimeGeneratedLevel);
            runtimeGeneratedLevel = ScriptableObject.CreateInstance<GeometryMazeLevelData>();
            GeometryMazeLevelData lvl = runtimeGeneratedLevel;
            lvl.levelNumber = 0;
            lvl.levelName = "Practice Tray";
            lvl.difficultyLabel = "PRACTICE";
            lvl.modeLabel = "TRAINING";
            lvl.trayInnerSize = new Vector2(7.6f, 11.6f);
            lvl.ballRadius = 0.28f;
            lvl.startPosition = new Vector2(-2.2f, -3.9f);
            lvl.goalPosition = new Vector2(2.2f, 3.9f);
            lvl.threeStarTime = 18f;
            lvl.twoStarTime = 35f;
            lvl.timeTrialLimit = 0f;
            lvl.trayColor = new Color(0.79f, 0.91f, 0.98f, 1f);
            lvl.outerFrameColor = new Color(0.18f, 0.47f, 0.76f, 1f);
            lvl.wallColor = new Color(0.95f, 0.98f, 1.0f, 1f);
            lvl.walls = new List<MazeWallDefinition>
            {
                new MazeWallDefinition(new Vector2(-1.05f, -1.65f), new Vector2(5.5f, 0.24f)),
                new MazeWallDefinition(new Vector2(1.05f, 1.35f), new Vector2(5.5f, 0.24f))
            };
            lvl.holes = new List<MazeHoleDefinition>();
            lvl.obstacles = new List<MazeObstacleDefinition>();
            lvl.eraserBumpers = new List<MazeBumperDefinition>();
            lvl.switchGates = new List<MazeSwitchGateDefinition>();
            lvl.magnets = new List<MazeMagnetDefinition>();
            lvl.pendulums = new List<MazePendulumDefinition>();
            lvl.surfaceZones = new List<MazeSurfaceZoneDefinition>();
            lvl.portalPairs = new List<MazePortalPairDefinition>();
            lvl.breakableWalls = new List<MazeBreakableWallDefinition>();
            lvl.rotatingBridges = new List<MazeRotatingBridgeDefinition>();
            lvl.oneWayGates = new List<MazeOneWayGateDefinition>();
            lvl.slingshots = new List<MazeSlingshotDefinition>();
            lvl.bonusPins = new List<Vector2>
            {
                new Vector2(2.45f, -0.15f),
                new Vector2(-2.35f, 2.55f)
            };

            activeLevelData = lvl;
            LaunchLevelData(activeLevelData);
        }

        public void StartLevel(int levelIndex)
        {
            EnsureLevelCatalogLoaded();
            if (levelCatalog == null || levelCatalog.LevelCount == 0)
            {
                Debug.LogError("[GeometryMazeManager] LevelCatalog is empty or unassigned!");
                return;
            }

            Time.timeScale = 1f;
            openedSettingsFromMap = false;
            currentPlayMode = PlayMode.Campaign;
            activeLevelIndex = Mathf.Clamp(levelIndex, 0, levelCatalog.LevelCount - 1);
            activeLevelData = levelCatalog.GetLevelByIndex(activeLevelIndex);
            LaunchLevelData(activeLevelData);
        }

        public void StartDailyChallenge()
        {
            GeometryMazeAudio.PlayClick();
            Time.timeScale = 1f;
            openedSettingsFromMap = false;
            currentPlayMode = PlayMode.DailyChallenge;

            int seed = GeometryMazeProgress.GetDailySeed();
            var cfg = new GeometryMazeGenerator.GenerationConfig
            {
                levelNumber = 0,
                levelName = $"DAILY {DateTime.UtcNow:MMM dd}",
                difficultyLabel = "DAILY",
                modeLabel = "CHALLENGE",
                cols = 6,
                rows = 9,
                seed = seed,
                holeCount = 4,
                pinCount = 4,
                includeEraserBumper = true,
                includeSwitchGate = true,
                includeMovingSlider = true,
                includeSpinner = true,
                includeMagnet = true,
                includePendulum = true,
                includeSpeedStrip = true,
                includeStickyStrip = true,
                includeSecondBall = false,
                includePortalPair = true,
                includeBreakableWall = true,
                includeRotatingBridge = true,
                includeOneWayGate = true,
                includeSlingshot = true,
                threeStarTime = 26f,
                twoStarTime = 45f,
                timeTrialLimit = 0f,
                trayColor = new Color(0.84f, 0.93f, 0.99f, 1f),
                outerFrameColor = new Color(0.14f, 0.44f, 0.78f, 1f),
                wallColor = new Color(0.95f, 0.98f, 1f, 1f)
            };

            if (runtimeGeneratedLevel != null) Destroy(runtimeGeneratedLevel);
            runtimeGeneratedLevel = GeometryMazeGenerator.CreateRuntimeLevel(cfg);
            activeLevelData = runtimeGeneratedLevel;
            LaunchLevelData(activeLevelData);
            NotifyBannerToast($"DAILY MAZE • STREAK {GeometryMazeProgress.DailyStreak} DAYS");
        }

        public void StartEndlessStreak(int streak = 1)
        {
            GeometryMazeAudio.PlayClick();
            Time.timeScale = 1f;
            openedSettingsFromMap = false;
            currentPlayMode = PlayMode.EndlessStreak;
            endlessStreak = Mathf.Max(1, streak);

            int cols = Mathf.Clamp(4 + (endlessStreak - 1) / 3, 4, 7);
            int rows = Mathf.Clamp(6 + (endlessStreak - 1) / 2, 6, 10);
            int seed = Environment.TickCount ^ (endlessStreak * 7919);

            bool isTwinWave = (endlessStreak % 5) == 0;
            bool isColorMatchWave = isTwinWave && endlessStreak >= 10;
            bool isBlitzWave = !isTwinWave && (endlessStreak % 3) == 0;
            string diffTag = isTwinWave
                ? (isColorMatchWave ? $"STREAK {endlessStreak} • 2-BALL" : $"STREAK {endlessStreak} • TWIN")
                : (isBlitzWave ? $"STREAK {endlessStreak} • BLITZ" : $"STREAK {endlessStreak}");
            string modeTag = isTwinWave ? "TWIN WAVE" : (isBlitzWave ? "45s TRIAL" : "INFINITE");

            var cfg = new GeometryMazeGenerator.GenerationConfig
            {
                levelNumber = 0,
                levelName = $"ENDLESS #{endlessStreak}",
                difficultyLabel = diffTag,
                modeLabel = modeTag,
                cols = cols,
                rows = rows,
                seed = seed,
                holeCount = Mathf.Clamp(1 + endlessStreak / 2, 1, 5),
                pinCount = 3,
                includeEraserBumper = endlessStreak >= 1,
                includeSwitchGate = endlessStreak >= 2 && !isTwinWave,
                includeMovingSlider = endlessStreak >= 2,
                includeSpinner = endlessStreak >= 3,
                includeMagnet = endlessStreak >= 3,
                includePendulum = endlessStreak >= 4,
                includeSpeedStrip = true,
                includeStickyStrip = endlessStreak >= 2,
                includeSecondBall = isTwinWave,
                requireColorMatchedGoals = isColorMatchWave,
                includePortalPair = (endlessStreak % 2) == 1,
                includeBreakableWall = (endlessStreak % 2) == 0,
                includeRotatingBridge = endlessStreak >= 2,
                includeOneWayGate = endlessStreak >= 3 && !isTwinWave,
                includeSlingshot = endlessStreak >= 1,
                threeStarTime = 24f + endlessStreak * 1.5f,
                twoStarTime = 42f + endlessStreak * 2f,
                timeTrialLimit = isBlitzWave ? 45f : 0f,
                trayColor = Color.HSVToRGB((endlessStreak * 0.13f) % 1f, 0.14f, 0.96f),
                outerFrameColor = Color.HSVToRGB((endlessStreak * 0.13f) % 1f, 0.68f, 0.72f),
                wallColor = new Color(0.95f, 0.98f, 1f, 1f)
            };

            if (runtimeGeneratedLevel != null) Destroy(runtimeGeneratedLevel);
            runtimeGeneratedLevel = GeometryMazeGenerator.CreateRuntimeLevel(cfg);
            activeLevelData = runtimeGeneratedLevel;
            LaunchLevelData(activeLevelData);
            if (isTwinWave) NotifyBannerToast(isColorMatchWave ? "TWIN COLOR-MATCH WAVE!" : "BONUS TWIN-BALL WAVE!");
            else if (isBlitzWave) NotifyBannerToast("SPEED BLITZ! BEAT THE 45s CLOCK!");
        }

        private void LaunchLevelData(GeometryMazeLevelData levelData)
        {
            if (trialCompletedInCurrentLevel)
            {
                ExpireWorkshopTrialIfActive(showEndedToast: false);
            }

            Time.timeScale = 1f;
            isPausedForTutorial = false;
            levelElapsedTime = 0f;
            pinsCollected = 0;
            capturedGoalsCount = 0;
            wallHitsInRun = 0;
            closeCallBonusCoins = 0;
            pinBonusCoinsEarned = 0;
            lastCoinsEarned = 0;
            lastFailWasTimeOut = false;
            lastUrgentSecondTicked = -1;
            trialUsedInCurrentLevel = GeometryMazeCosmetics.HasActiveTrial;
            trialCompletedInCurrentLevel = false;
            capturedBalls.Clear();
            requiredGoals = (levelData != null && levelData.hasSecondBall) ? 2 : 1;
            totalPinsInLevel = levelData != null && levelData.bonusPins != null ? levelData.bonusPins.Count : 0;

            cameraRig?.ResetGoalZoom();
            cameraRig?.SetGameplayBoardTiltActive(true);

            if (tiltInput != null)
            {
                tiltInput.ResetInputState();
                if (GeometryMazeCosmetics.AutoCenterOnLevelStart)
                {
                    tiltInput.BeginAutoCenterCalibration();
                }
            }

            if (boardBuilder != null)
            {
                boardBuilder.BuildLevel(
                    levelData,
                    HandleHoleCaptured,
                    HandleGoalCaptured,
                    HandlePinCollected,
                    HandleBallWallHit,
                    HandleCloseCallSaved);
            }

            if (ghostRunner != null && ActivePrimaryBall != null)
            {
                Sprite ballSpr = ActivePrimaryBall.GetComponent<SpriteRenderer>()?.sprite;
                if (currentPlayMode == PlayMode.Campaign && levelData != null && levelData.levelNumber > 0)
                {
                    ghostRunner.BeginRun(levelData.levelNumber, ActivePrimaryBall.transform, boardBuilder.BoardRoot, ballSpr, levelData.ballRadius);
                }
                else if (currentPlayMode == PlayMode.DailyChallenge)
                {
                    ghostRunner.BeginDailyRun(GeometryMazeProgress.TodayUtcKey, ActivePrimaryBall.transform, boardBuilder.BoardRoot, ballSpr, levelData.ballRadius);
                }
                else
                {
                    ghostRunner.StopAndClear();
                }
            }
            else
            {
                ghostRunner?.StopAndClear();
            }

            SetState(GameState.Playing);
            if (mazeUI != null)
            {
                mazeUI.UpdateGameplayHUD(levelData, 0f, pinsCollected, totalPinsInLevel, Vector2.zero, 0, requiredGoals);
                mazeUI.UpdatePowerGauges(ActivePrimaryBall, false);
                mazeUI.OnLevelGameplayStarted(levelData);
            }
            if (trialUsedInCurrentLevel && currentPlayMode != PlayMode.TutorialPractice)
            {
                NotifyBannerToast("FREE 1-LEVEL WORKSHOP TRIAL ACTIVE!");
            }
        }

        public void RetryLevel(bool skipInterstitial = false)
        {
            GeometryMazeAudio.PlayClick();
            if (currentState == GameState.LevelComplete || trialCompletedInCurrentLevel)
            {
                ExpireWorkshopTrialIfActive(showEndedToast: true);
            }

            Action reloadAction = () =>
            {
                if (currentPlayMode == PlayMode.TutorialPractice) StartTutorialPracticeLevel();
                else if (currentPlayMode == PlayMode.DailyChallenge) StartDailyChallenge();
                else if (currentPlayMode == PlayMode.EndlessStreak) StartEndlessStreak(endlessStreak);
                else StartLevel(activeLevelIndex);
            };

            if (!skipInterstitial && (currentState == GameState.GameOver || currentState == GameState.LevelComplete))
            {
                AdsManager.EnsureInstance().TryShowInterstitial(AdPlacement.ReplayInterstitial, reloadAction);
                return;
            }
            reloadAction();
        }

        public void LoadNextLevel()
        {
            GeometryMazeAudio.PlayClick();
            if (trialUsedInCurrentLevel)
            {
                ExpireWorkshopTrialIfActive(showEndedToast: true);
            }
            AdsManager.EnsureInstance().TryShowInterstitial(AdPlacement.LevelCompleteInterstitial, () =>
            {
                if (currentPlayMode == PlayMode.TutorialPractice)
                {
                    if (LevelCount > 0) StartLevel(0);
                    else OpenLevelMap();
                }
                else if (currentPlayMode == PlayMode.EndlessStreak)
                {
                    StartEndlessStreak(endlessStreak + 1);
                }
                else if (currentPlayMode == PlayMode.DailyChallenge)
                {
                    OpenLevelMap();
                }
                else if (activeLevelIndex + 1 < LevelCount)
                {
                    StartLevel(activeLevelIndex + 1);
                }
                else
                {
                    OpenLevelMap();
                }
            });
        }

        public void ReviveWithShield()
        {
            if (currentState != GameState.GameOver) return;
            if (GeometryMazeProgress.TryConsumeShield())
            {
                ExecuteRevive();
            }
            else
            {
                GeometryMazeAudio.PlayErrorBuzz();
                NotifyBannerToast("NO SHIELDS LEFT - TRY WATCH AD!");
            }
        }

        public void ReviveWithAd()
        {
            if (currentState != GameState.GameOver) return;
            GeometryMazeAudio.PlayClick();
            AdsManager.EnsureInstance().ShowRewarded(AdPlacement.GameOverRevive, ExecuteRevive);
        }

        private void ExecuteRevive()
        {
            Time.timeScale = 1f;
            if (lastFailWasTimeOut && activeLevelData != null && activeLevelData.timeTrialLimit > 0f)
            {
                levelElapsedTime = Mathf.Max(0f, activeLevelData.timeTrialLimit - 20f);
                lastFailWasTimeOut = false;
            }
            lastUrgentSecondTicked = -1;

            if (boardBuilder != null)
            {
                boardBuilder.ReviveBallsFromFail();
            }
            if (tiltInput != null)
            {
                tiltInput.ResetInputState();
                if (GeometryMazeCosmetics.AutoCenterOnLevelStart)
                {
                    tiltInput.BeginAutoCenterCalibration();
                }
            }

            cameraRig?.ResetGoalZoom();
            cameraRig?.SetGameplayBoardTiltActive(true);

            GeometryMazeAudio.PlayReviveShield();
            GeometryMazeHaptics.TriggerSuccess();
            SetState(GameState.Playing);
            NotifyBannerToast("REVIVED! TILT CAREFULLY");
        }

        public void DoubleLastWinCoinsWithAd(Action onDoubled)
        {
            if (lastCoinsEarned <= 0) return;
            GeometryMazeAudio.PlayClick();
            AdsManager.EnsureInstance().ShowRewarded(AdPlacement.LevelWinDoubleCoins, () =>
            {
                GeometryMazeProgress.AddCoins(lastCoinsEarned);
                lastCoinsEarned *= 2;
                GeometryMazeAudio.PlayPinPickup();
                onDoubled?.Invoke();
                NotifyBannerToast($"DOUBLED! TOTAL +{lastCoinsEarned} COINS");
            });
        }

        public void WatchAdForFreeCoins(Action onCoinsEarned = null)
        {
            GeometryMazeAudio.PlayClick();
            AdsManager.EnsureInstance().ShowRewarded(AdPlacement.HudFreeCoins, () =>
            {
                GeometryMazeProgress.AddCoins(100);
                GeometryMazeAudio.PlayPinPickup();
                onCoinsEarned?.Invoke();
                NotifyBannerToast("REWARDED +100 COINS!");
            });
        }

        private bool isSwitchingScene;

        public void SwitchToOtherGame()
        {
            if (isSwitchingScene) return;
            isSwitchingScene = true;

            GeometryMazeAudio.PlayClick();
            GeometryMazeAudio.StopRollingLoop();
            StopAllCoroutines();
            DG.Tweening.DOTween.KillAll();
            Time.timeScale = 1f;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            const string targetSceneName = "GameTest";
            const string targetScenePath = "Assets/Game/Scene/GameTest.unity";

            if (Application.CanStreamedLevelBeLoaded(targetSceneName))
            {
                SceneManager.LoadScene(targetSceneName, LoadSceneMode.Single);
                return;
            }

#if UNITY_EDITOR
            if (System.IO.File.Exists(targetScenePath))
            {
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    targetScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            isSwitchingScene = false;
            Debug.LogWarning($"[GeometryMazeManager] Scene '{targetSceneName}' could not be loaded. Add '{targetScenePath}' to Build Settings.");
        }

        public void PauseGame()
        {
            if (currentState != GameState.Playing || isPausedForTutorial) return;
            GeometryMazeAudio.PlayClick();
            GeometryMazeAudio.StopRollingLoop();
            SetBrakeHeld(false);
            Time.timeScale = 0f;
            openedSettingsFromMap = false;
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (currentState != GameState.Paused) return;
            GeometryMazeAudio.PlayClick();
            Time.timeScale = 1f;

            if (openedSettingsFromMap)
            {
                openedSettingsFromMap = false;
                SetState(GameState.LevelMap);
                return;
            }

            if (tiltInput != null)
            {
                tiltInput.ResetInputState();
                if (GeometryMazeCosmetics.AutoCenterOnLevelStart)
                {
                    tiltInput.BeginAutoCenterCalibration();
                }
            }
            SetState(GameState.Playing);
        }

        public void CalibrateTilt()
        {
            if (tiltInput != null)
            {
                tiltInput.CalibrateNeutral();
            }
            GeometryMazeAudio.PlayCalibrate();
            GeometryMazeHaptics.TriggerLightImpact();
            NotifyBannerToast("CENTER SET! HOLD STEADY");
        }

        public void CycleTiltControlMode()
        {
            int next = ((int)GeometryMazeCosmetics.TiltMode + 1) % 3;
            GeometryMazeCosmetics.TiltMode = (GeometryMazeTiltControlMode)next;
            GeometryMazeAudio.PlayCalibrate();
            NotifyBannerToast($"MODE: {GeometryMazeCosmetics.GetTiltModeLabel(GeometryMazeCosmetics.TiltMode)}");
        }

        public void NotifyBannerToast(string message)
        {
            if (mazeUI != null && !string.IsNullOrEmpty(message))
            {
                mazeUI.ShowBannerToast(message);
            }
        }

        public int GetSavedStars(int levelNumber) => GeometryMazeProgress.GetSavedStars(levelNumber);
        public float GetBestTime(int levelNumber) => GeometryMazeProgress.GetBestTime(levelNumber);
        public int GetTotalStarsEarned() => GeometryMazeProgress.GetTotalStarsEarned(levelCatalog);

        private void HandleBallWallHit(GeometryMazeBallController ball)
        {
            wallHitsInRun++;
        }

        private void HandleCloseCallSaved(Vector3 worldPos)
        {
            GeometryMazeProgress.AddCoins(15);
            closeCallBonusCoins += 15;
        }

        private void HandleHoleCaptured(GeometryMazeBallController ball, Vector3 holePos)
        {
            if (currentState != GameState.Playing) return;
            currentState = GameState.GameOver;
            lastFailWasTimeOut = false;
            GeometryMazeAudio.StopRollingLoop();
            if (boardBuilder != null)
            {
                boardBuilder.SetAllBallsSimulationActive(false, exceptBall: ball);
            }

            ball.FallIntoHole(holePos, () =>
            {
                GeometryMazeAudio.PlayGameOver();
                if (mazeUI != null)
                {
                    bool twin = activeLevelData != null && activeLevelData.hasSecondBall;
                    string title = twin ? "A MARBLE FELL IN A PIT!" : "FELL INTO PIT HOLE!";
                    string hint = currentPlayMode == PlayMode.EndlessStreak
                        ? $"Streak reached: {endlessStreak}  •  Use Shield or Watch Ad to Continue!"
                        : (twin ? "Guide BOTH marbles carefully around pit rims!" : "Use a Shield or Watch Ad to respawn right here!");
                    mazeUI.ShowGameOver(title, hint);
                }
                SetState(GameState.GameOver);
            });
        }

        private void HandleTimeExpired()
        {
            if (currentState != GameState.Playing) return;
            currentState = GameState.GameOver;
            lastFailWasTimeOut = true;
            GeometryMazeAudio.StopRollingLoop();
            if (boardBuilder != null)
            {
                boardBuilder.SetAllBallsSimulationActive(false);
            }
            GeometryMazeAudio.PlayGameOver();
            GeometryMazeHaptics.TriggerFailure();
            if (mazeUI != null)
            {
                mazeUI.ShowGameOver("TIME'S UP!", "Use a Shield or Watch Ad for +20 extra seconds!");
            }
            SetState(GameState.GameOver);
        }

        private void HandlePinCollected()
        {
            if (currentState != GameState.Playing) return;
            pinsCollected++;
            GeometryMazeProgress.AddCoins(GeometryMazeProgress.COINS_PER_PIN);
            pinBonusCoinsEarned += GeometryMazeProgress.COINS_PER_PIN;
            if (mazeUI != null)
            {
                mazeUI.UpdateGameplayHUD(activeLevelData, levelElapsedTime, pinsCollected, totalPinsInLevel, tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero, capturedGoalsCount, requiredGoals);
            }
        }

        private void HandleGoalCaptured(GeometryMazeBallController ball, Vector3 goalPos)
        {
            if (currentState != GameState.Playing || ball == null || capturedBalls.Contains(ball)) return;

            capturedBalls.Add(ball);
            capturedGoalsCount++;

            if (capturedGoalsCount < requiredGoals)
            {
                cameraRig?.ResetGoalZoom();
                GeometryMazeWorldPopup.Show(goalPos + Vector3.up * 0.50f, $"{capturedGoalsCount}/{requiredGoals} POCKETED! ROLL THE OTHER!", new Color(0.28f, 0.96f, 0.62f, 1f), 0.95f, 1.0f);
                ball.CaptureInGoal(goalPos, null, keepSeatedInPocket: true);
                if (mazeUI != null)
                {
                    mazeUI.UpdateGameplayHUD(activeLevelData, levelElapsedTime, pinsCollected, totalPinsInLevel, tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero, capturedGoalsCount, requiredGoals);
                }
                return;
            }

            currentState = GameState.LevelComplete;
            if (trialUsedInCurrentLevel) trialCompletedInCurrentLevel = true;
            GeometryMazeAudio.StopRollingLoop();
            if (boardBuilder != null)
            {
                boardBuilder.SetAllBallsSimulationActive(false, exceptBall: ball);
            }

            int stars = ComputeEarnedStars(activeLevelData, levelElapsedTime);
            bool isCleanRun = wallHitsInRun == 0;
            bool gotAllPins = totalPinsInLevel > 0 && pinsCollected >= totalPinsInLevel;
            int extraBonus = closeCallBonusCoins + pinBonusCoinsEarned;

            if (currentPlayMode == PlayMode.TutorialPractice)
            {
                lastCoinsEarned = GeometryMazeProgress.CompletePracticeLevel0();
            }
            else if (currentPlayMode == PlayMode.Campaign && activeLevelData != null && activeLevelData.levelNumber > 0)
            {
                ghostRunner?.CompleteRunAndSaveIfBest(levelElapsedTime);
                lastCoinsEarned = GeometryMazeProgress.SaveLevelCompletion(activeLevelIndex, LevelCount, activeLevelData.levelNumber, stars, levelElapsedTime);
                if (isCleanRun && GeometryMazeProgress.TryAwardCleanRunCrown(activeLevelData.levelNumber, out int crownCoins))
                {
                    extraBonus += crownCoins;
                }
                if (gotAllPins)
                {
                    GeometryMazeProgress.TryAwardAllPinsBadge(activeLevelData.levelNumber, out int allPinCoins);
                    extraBonus += allPinCoins;
                }
            }
            else if (currentPlayMode == PlayMode.DailyChallenge)
            {
                ghostRunner?.CompleteRunAndSaveIfBest(levelElapsedTime);
                GeometryMazeProgress.GetDailyTargetTimes(activeLevelData, out float dGold, out float dSilver);
                lastCoinsEarned = GeometryMazeProgress.CompleteDailyChallenge(levelElapsedTime, dGold, dSilver);
                if (gotAllPins)
                {
                    GeometryMazeProgress.TryAwardAllPinsBadge(0, out int allPinCoins);
                    extraBonus += allPinCoins;
                }
            }
            else if (currentPlayMode == PlayMode.EndlessStreak)
            {
                GeometryMazeProgress.RecordEndlessStreak(endlessStreak);
                lastCoinsEarned = 35 + endlessStreak * 8 + (activeLevelData != null && activeLevelData.timeTrialLimit > 0f ? 25 : 0);
                GeometryMazeProgress.AddCoins(lastCoinsEarned);
                if (gotAllPins)
                {
                    GeometryMazeProgress.TryAwardAllPinsBadge(0, out int allPinCoins);
                    extraBonus += allPinCoins;
                }
            }

            lastCoinsEarned += extraBonus;

            if (isCleanRun && currentPlayMode != PlayMode.TutorialPractice)
            {
                GeometryMazeWorldPopup.Show(goalPos + Vector3.up * 0.55f, "CLEAN RUN!", new Color(1f, 0.88f, 0.25f, 1f), 1.15f, 1.15f);
            }
            else if (gotAllPins && currentPlayMode != PlayMode.TutorialPractice)
            {
                GeometryMazeWorldPopup.Show(goalPos + Vector3.up * 0.55f, "ALL PINS!", new Color(1f, 0.84f, 0.20f, 1f), 1.15f, 1.1f);
            }

            ball.CaptureInGoal(goalPos, () =>
            {
                bool hasNext = currentPlayMode == PlayMode.TutorialPractice
                            || currentPlayMode == PlayMode.EndlessStreak
                            || (currentPlayMode == PlayMode.Campaign && activeLevelIndex + 1 < LevelCount);
                if (mazeUI != null)
                {
                    mazeUI.ShowLevelComplete(activeLevelData, levelElapsedTime, stars, pinsCollected, totalPinsInLevel, lastCoinsEarned, hasNext, isCleanRun, currentPlayMode, gotAllPins);
                }
                SetState(GameState.LevelComplete);
            });
        }

        private static int ComputeEarnedStars(GeometryMazeLevelData level, float timeTaken)
        {
            if (level == null) return 3;
            if (timeTaken <= level.threeStarTime) return 3;
            if (timeTaken <= level.twoStarTime) return 2;
            return 1;
        }

        private void SetState(GameState newState)
        {
            currentState = newState;
            GeometryMazeAudio.SetMusicState(
                inGameplay: newState == GameState.Playing,
                isPausedOrModal: newState == GameState.Paused || newState == GameState.LevelComplete || newState == GameState.GameOver);
            if (mazeUI != null)
            {
                mazeUI.ApplyStateVisibility(newState, levelCatalog, UnlockedLevelCount);
            }
        }
    }
}
