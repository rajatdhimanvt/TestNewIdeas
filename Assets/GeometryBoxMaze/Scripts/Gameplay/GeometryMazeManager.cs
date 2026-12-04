using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Top-level controller for the Geometry Box Tilt Maze game.
    /// Launches directly onto the Spiral-Notebook Zigzag Levels Map, coordinates level loading,
    /// tilt calibration, Shield/Ad pit-hole revives, rewarded coin boosts, and clean UI states.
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

        [Header("Scene References")]
        [SerializeField] private GeometryMazeLevelCatalog levelCatalog;
        [SerializeField] private GeometryMazeBoardBuilder boardBuilder;
        [SerializeField] private GeometryMazeTiltInput tiltInput;
        [SerializeField] private GeometryMazeUI mazeUI;

        private GameState currentState = GameState.LevelMap;
        private int activeLevelIndex;
        private GeometryMazeLevelData activeLevelData;
        private float levelElapsedTime;
        private int pinsCollected;
        private int totalPinsInLevel;
        private int requiredGoals = 1;
        private int capturedGoalsCount;
        private int lastCoinsEarned;
        private bool lastFailWasTimeOut;
        private bool openedSettingsFromMap;
        private bool rollingLoopStopped = true;
        private readonly HashSet<GeometryMazeBallController> capturedBalls = new HashSet<GeometryMazeBallController>();

        public GameState CurrentState => currentState;
        public int ActiveLevelIndex => activeLevelIndex;
        public bool OpenedSettingsFromMap => openedSettingsFromMap;
        public int LastCoinsEarned => lastCoinsEarned;
        public int LevelCount => levelCatalog != null ? levelCatalog.LevelCount : 0;

        public int UnlockedLevelCount => GeometryMazeProgress.GetUnlockedCount(LevelCount);

        private void Awake()
        {
            EnsureLevelCatalogLoaded();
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
            QualitySettings.antiAliasing = 0;
            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.Portrait;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }

            AdsManager.EnsureInstance();

            if (mazeUI != null)
            {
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

            OpenLevelMap();
        }

        private void OnDisable()
        {
            GeometryMazeAudio.StopRollingLoop();
        }

        private void Update()
        {
            if (currentState != GameState.Playing)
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
            }

            if (activeLevelData != null && activeLevelData.timeTrialLimit > 0f && levelElapsedTime >= activeLevelData.timeTrialLimit)
            {
                HandleTimeExpired();
                return;
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.rKey.wasPressedThisFrame)
                {
                    RetryLevel(skipInterstitial: true);
                }
                else if (Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    PauseGame();
                }
            }
        }

        public void PlayContinueOrLevel1()
        {
            GeometryMazeAudio.PlayClick();
            int targetIdx = Mathf.Clamp(UnlockedLevelCount - 1, 0, Mathf.Max(0, LevelCount - 1));
            StartLevel(targetIdx);
        }

        public void OpenLevelMap()
        {
            GeometryMazeAudio.StopRollingLoop();
            Time.timeScale = 1f;
            openedSettingsFromMap = false;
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
            activeLevelIndex = Mathf.Clamp(levelIndex, 0, levelCatalog.LevelCount - 1);
            activeLevelData = levelCatalog.GetLevelByIndex(activeLevelIndex);
            LaunchLevelData(activeLevelData);
        }

        private void LaunchLevelData(GeometryMazeLevelData levelData)
        {
            Time.timeScale = 1f;
            levelElapsedTime = 0f;
            pinsCollected = 0;
            capturedGoalsCount = 0;
            lastCoinsEarned = 0;
            lastFailWasTimeOut = false;
            capturedBalls.Clear();
            requiredGoals = (levelData != null && levelData.hasSecondBall) ? 2 : 1;
            totalPinsInLevel = levelData != null && levelData.bonusPins != null ? levelData.bonusPins.Count : 0;

            if (tiltInput != null)
            {
                tiltInput.ResetInputState();
                tiltInput.BeginAutoCenterCalibration();
            }

            if (boardBuilder != null)
            {
                boardBuilder.BuildLevel(levelData, HandleHoleCaptured, HandleGoalCaptured, HandlePinCollected);
            }

            SetState(GameState.Playing);
            if (mazeUI != null)
            {
                mazeUI.UpdateGameplayHUD(levelData, 0f, pinsCollected, totalPinsInLevel, Vector2.zero, 0, requiredGoals);
            }
        }

        public void RetryLevel(bool skipInterstitial = false)
        {
            GeometryMazeAudio.PlayClick();
            if (!skipInterstitial && (currentState == GameState.GameOver || currentState == GameState.LevelComplete))
            {
                AdsManager.EnsureInstance().TryShowInterstitial(AdPlacement.ReplayInterstitial, () => StartLevel(activeLevelIndex));
                return;
            }
            StartLevel(activeLevelIndex);
        }

        public void LoadNextLevel()
        {
            GeometryMazeAudio.PlayClick();
            AdsManager.EnsureInstance().TryShowInterstitial(AdPlacement.LevelCompleteInterstitial, () =>
            {
                if (activeLevelIndex + 1 < LevelCount)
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
            GeometryMazeAudio.PlayClick();
            if (GeometryMazeProgress.TryConsumeShield())
            {
                ExecuteRevive();
            }
            else
            {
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

            if (boardBuilder != null)
            {
                boardBuilder.ReviveBallsFromFail();
            }
            if (tiltInput != null)
            {
                tiltInput.ResetInputState();
                tiltInput.BeginAutoCenterCalibration();
            }

            GeometryMazeAudio.PlayCalibrate();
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

        public void WatchAdForFreeCoins()
        {
            GeometryMazeAudio.PlayClick();
            AdsManager.EnsureInstance().ShowRewarded(AdPlacement.HudFreeCoins, () =>
            {
                GeometryMazeProgress.AddCoins(100);
                GeometryMazeAudio.PlayPinPickup();
                NotifyBannerToast("REWARDED +100 COINS!");
            });
        }

        public void SwitchToOtherGame()
        {
            GeometryMazeAudio.PlayClick();
            GeometryMazeAudio.StopRollingLoop();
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
            Debug.LogWarning($"[GeometryMazeManager] Scene '{targetSceneName}' could not be loaded. Add '{targetScenePath}' to Build Settings.");
        }

        public void PauseGame()
        {
            if (currentState != GameState.Playing) return;
            GeometryMazeAudio.PlayClick();
            GeometryMazeAudio.StopRollingLoop();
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
                tiltInput.BeginAutoCenterCalibration();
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
                if (mazeUI != null)
                {
                    bool twin = activeLevelData != null && activeLevelData.hasSecondBall;
                    mazeUI.ShowGameOver(
                        twin ? "A MARBLE FELL IN A PIT!" : "FELL INTO PIT HOLE!",
                        twin ? "Guide BOTH marbles carefully around pit rims!" : "Use a Shield or Watch Ad to respawn right here!");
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
            GeometryMazeAudio.PlayHoleFall();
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
                ball.CaptureInGoal(goalPos, null, keepSeatedInPocket: true);
                if (mazeUI != null)
                {
                    mazeUI.UpdateGameplayHUD(activeLevelData, levelElapsedTime, pinsCollected, totalPinsInLevel, tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero, capturedGoalsCount, requiredGoals);
                }
                return;
            }

            currentState = GameState.LevelComplete;
            GeometryMazeAudio.StopRollingLoop();
            if (boardBuilder != null)
            {
                boardBuilder.SetAllBallsSimulationActive(false, exceptBall: ball);
            }

            int stars = ComputeEarnedStars(activeLevelData, levelElapsedTime);
            if (activeLevelData != null && activeLevelData.levelNumber > 0)
            {
                lastCoinsEarned = GeometryMazeProgress.SaveLevelCompletion(activeLevelIndex, LevelCount, activeLevelData.levelNumber, stars, levelElapsedTime);
            }

            ball.CaptureInGoal(goalPos, () =>
            {
                bool hasNext = activeLevelIndex + 1 < LevelCount;
                if (mazeUI != null)
                {
                    mazeUI.ShowLevelComplete(activeLevelData, levelElapsedTime, stars, pinsCollected, totalPinsInLevel, lastCoinsEarned, hasNext);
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
            if (mazeUI != null)
            {
                mazeUI.ApplyStateVisibility(newState, levelCatalog, UnlockedLevelCount);
            }
        }
    }
}
