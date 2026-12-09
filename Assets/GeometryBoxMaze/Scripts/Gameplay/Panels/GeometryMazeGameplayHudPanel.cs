using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the Gameplay HUD panel (top/bottom floating pills, spirit-level bubble,
    /// active Brake/Hop buttons, and live timer/pin readouts) with its own Inspector references.
    /// </summary>
    public class GeometryMazeGameplayHudPanel : MonoBehaviour
    {
        [Header("Floating Bars & Spirit Level")]
        [SerializeField] private RectTransform topHudBar;
        [SerializeField] private RectTransform bottomHudBar;
        [SerializeField] private RectTransform floatingLeftPill;
        [SerializeField] private RectTransform floatingTimerPill;
        [SerializeField] private RectTransform spiritLevelRing;
        [SerializeField] private RectTransform spiritLevelBubble;

        [Header("HUD Text Readouts")]
        [SerializeField] private TMP_Text levelTitleText;
        [SerializeField] private TMP_Text modeBadgeText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text pinsText;
        [SerializeField] private TMP_Text controlsHintText;
        [SerializeField] private TMP_Text calibrationToastText;

        [Header("HUD Action & Power Buttons")]
        [SerializeField] private Button calibrateButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button brakeButton;
        [SerializeField] private TMP_Text brakeLabel;
        [SerializeField] private Image brakeBg;
        [SerializeField] private Button hopButton;
        [SerializeField] private TMP_Text hopLabel;
        [SerializeField] private Image hopBg;
        [SerializeField] private Button guideButton;
        [SerializeField] private TMP_Text guideLabel;
        [SerializeField] private Image guideBg;

        [Header("Child Live Tuning Panel")]
        [SerializeField] private GeometryMazeLiveTuningPanel liveTuningPanel;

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

        public GeometryMazeLiveTuningPanel LiveTuningPanel => liveTuningPanel;
        public TMP_FontAsset PrimaryFont => levelTitleText != null ? levelTitleText.font : null;
        public Sprite SpiritCircleSprite => spiritLevelBubble != null ? spiritLevelBubble.GetComponent<Image>()?.sprite : null;

        public void CacheMissingRefsFromHierarchy()
        {
            if (topHudBar == null) topHudBar = transform.Find("TopHUDBar") as RectTransform;
            if (bottomHudBar == null) bottomHudBar = transform.Find("BottomHUDBar") as RectTransform;
            if (calibrationToastText == null) calibrationToastText = transform.Find("CalibrationToastText")?.GetComponent<TMP_Text>();

            if (topHudBar != null)
            {
                if (floatingLeftPill == null) floatingLeftPill = topHudBar.Find("FloatingLeftPill") as RectTransform;
                if (floatingTimerPill == null) floatingTimerPill = topHudBar.Find("FloatingTimerPill") as RectTransform;
                if (levelTitleText == null) levelTitleText = topHudBar.Find("LevelTitleText")?.GetComponent<TMP_Text>();
                if (modeBadgeText == null) modeBadgeText = topHudBar.Find("ModeBadgeText")?.GetComponent<TMP_Text>();
                if (pinsText == null) pinsText = topHudBar.Find("PinsText")?.GetComponent<TMP_Text>();
                if (timerText == null)
                {
                    Transform tTf = topHudBar.Find("TimerText");
                    if (tTf == null) tTf = topHudBar.Find("FloatingTimerPill/TimerText");
                    if (tTf != null) timerText = tTf.GetComponent<TMP_Text>();
                }
                if (pauseButton == null) pauseButton = topHudBar.Find("PauseButton")?.GetComponent<Button>();
            }

            if (bottomHudBar != null)
            {
                if (spiritLevelRing == null) spiritLevelRing = bottomHudBar.Find("SpiritLevelRing") as RectTransform;
                if (spiritLevelBubble == null && spiritLevelRing != null) spiritLevelBubble = spiritLevelRing.Find("BubbleDot") as RectTransform;
                if (controlsHintText == null) controlsHintText = bottomHudBar.Find("ControlsHintText")?.GetComponent<TMP_Text>();
                if (calibrateButton == null) calibrateButton = bottomHudBar.Find("CalibrateButton")?.GetComponent<Button>();
                if (restartButton == null) restartButton = bottomHudBar.Find("RestartButton")?.GetComponent<Button>();
                if (brakeButton == null) brakeButton = bottomHudBar.Find("HudBrakeBtn")?.GetComponent<Button>();
                if (brakeLabel == null && brakeButton != null) brakeLabel = brakeButton.GetComponentInChildren<TMP_Text>(true);
                if (brakeBg == null && brakeButton != null) brakeBg = brakeButton.GetComponent<Image>();
                if (hopButton == null) hopButton = bottomHudBar.Find("HudHopBtn")?.GetComponent<Button>();
                if (hopLabel == null && hopButton != null) hopLabel = hopButton.GetComponentInChildren<TMP_Text>(true);
                if (hopBg == null && hopButton != null) hopBg = hopButton.GetComponent<Image>();
                if (guideButton == null) guideButton = bottomHudBar.Find("HudGuideBtn")?.GetComponent<Button>();
                if (guideLabel == null && guideButton != null) guideLabel = guideButton.GetComponentInChildren<TMP_Text>(true);
                if (guideBg == null && guideButton != null) guideBg = guideButton.GetComponent<Image>();
            }

            if (liveTuningPanel == null)
            {
                Transform dTf = transform.Find("BallTuningDrawer");
                if (dTf != null) liveTuningPanel = dTf.GetComponent<GeometryMazeLiveTuningPanel>();
                if (liveTuningPanel == null) liveTuningPanel = GetComponent<GeometryMazeLiveTuningPanel>();
            }
        }

        public void RestyleAndBind(
            TMP_FontAsset font,
            Sprite pillSprite,
            Sprite cardSprite,
            Sprite circleSpr,
            Action onCalibrate,
            Action onRestart,
            Action onPause,
            Action<bool> onBrakeHeld,
            Action onHop,
            bool preserveExistingLayout = false,
            Action onPathGuide = null)
        {
            CacheMissingRefsFromHierarchy();
            bool needsGuideUpgrade = guideButton == null;
            bool applyStyling = (!Application.isPlaying && !preserveExistingLayout)
                                || floatingLeftPill == null
                                || floatingTimerPill == null
                                || brakeButton == null
                                || hopButton == null
                                || needsGuideUpgrade;

            if (topHudBar != null)
            {
                ApplySafeArea();
                GeometryMazeUIKit.EnsureSubCanvas(topHudBar.gameObject, needsRaycaster: true);

                if (applyStyling)
                {
                    Image topBg = topHudBar.GetComponent<Image>();
                    if (topBg != null)
                    {
                        topBg.enabled = false;
                        topBg.raycastTarget = false;
                    }

                    if (floatingLeftPill == null)
                    {
                        GameObject lp = GeometryMazeUIKit.CreateCard(topHudBar, "FloatingLeftPill", new Vector2(-212f, 0f), new Vector2(564f, 122f), pillSprite, GeometryMazeUIKit.FloatHudDark, raycastTarget: false);
                        lp.transform.SetAsFirstSibling();
                        floatingLeftPill = lp.GetComponent<RectTransform>();
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(floatingLeftPill, new Vector2(-212f, 0f), new Vector2(564f, 122f));
                        Image lpImg = floatingLeftPill.GetComponent<Image>();
                        if (lpImg != null)
                        {
                            lpImg.sprite = pillSprite;
                            GeometryMazeUIKit.ConfigureSlicedImage(lpImg, pillSprite, new Vector2(564f, 122f));
                        }
                    }

                    if (floatingTimerPill == null)
                    {
                        GameObject tp = GeometryMazeUIKit.CreateCard(topHudBar, "FloatingTimerPill", new Vector2(216f, 0f), new Vector2(254f, 110f), pillSprite, GeometryMazeUIKit.FloatHudDark, raycastTarget: false);
                        tp.transform.SetSiblingIndex(1);
                        floatingTimerPill = tp.GetComponent<RectTransform>();
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(floatingTimerPill, new Vector2(216f, 0f), new Vector2(254f, 110f));
                        Image tpImg = floatingTimerPill.GetComponent<Image>();
                        if (tpImg != null)
                        {
                            tpImg.sprite = pillSprite;
                            GeometryMazeUIKit.ConfigureSlicedImage(tpImg, pillSprite, new Vector2(254f, 110f));
                        }
                    }
                    GeometryMazeUIKit.EnsureSubCanvas(floatingTimerPill.gameObject, needsRaycaster: false);

                    if (levelTitleText != null)
                    {
                        RectTransform rt = levelTitleText.rectTransform;
                        rt.anchoredPosition = new Vector2(-212f, 24f);
                        rt.sizeDelta = new Vector2(520f, 48f);
                        levelTitleText.fontSize = 32f;
                        levelTitleText.raycastTarget = false;
                    }
                    if (modeBadgeText != null)
                    {
                        RectTransform rt = modeBadgeText.rectTransform;
                        rt.anchoredPosition = new Vector2(-288f, -24f);
                        rt.sizeDelta = new Vector2(348f, 38f);
                        modeBadgeText.fontSize = 23f;
                        modeBadgeText.raycastTarget = false;
                    }
                    if (pinsText != null)
                    {
                        RectTransform rt = pinsText.rectTransform;
                        rt.anchoredPosition = new Vector2(-20f, -24f);
                        rt.sizeDelta = new Vector2(168f, 38f);
                        pinsText.alignment = TextAlignmentOptions.Right;
                        pinsText.fontSize = 25f;
                        pinsText.raycastTarget = false;
                    }
                    if (timerText != null)
                    {
                        timerText.transform.SetParent(floatingTimerPill, false);
                        RectTransform rt = timerText.rectTransform;
                        rt.anchoredPosition = Vector2.zero;
                        rt.sizeDelta = new Vector2(232f, 54f);
                        timerText.alignment = TextAlignmentOptions.Center;
                        timerText.fontSize = 33f;
                        timerText.raycastTarget = false;
                    }
                    if (pauseButton != null)
                    {
                        RectTransform rt = pauseButton.GetComponent<RectTransform>();
                        rt.anchoredPosition = new Vector2(422f, 0f);
                        rt.sizeDelta = new Vector2(108f, 108f);
                        Image pImg = pauseButton.GetComponent<Image>();
                        if (pImg != null)
                        {
                            if (circleSpr != null) pImg.sprite = circleSpr;
                            pImg.color = GeometryMazeUIKit.FloatHudDark;
                        }
                        TMP_Text pLbl = pauseButton.GetComponentInChildren<TMP_Text>(true);
                        if (pLbl != null) pLbl.fontSize = 40f;
                    }
                }
                else
                {
                    if (floatingTimerPill != null) GeometryMazeUIKit.EnsureSubCanvas(floatingTimerPill.gameObject, needsRaycaster: false);
                }
            }

            if (bottomHudBar != null)
            {
                GeometryMazeUIKit.EnsureSubCanvas(bottomHudBar.gameObject, needsRaycaster: true);
                if (applyStyling)
                {
                    Image botBg = bottomHudBar.GetComponent<Image>();
                    if (botBg != null)
                    {
                        botBg.enabled = false;
                        botBg.raycastTarget = false;
                    }

                    if (spiritLevelRing != null)
                    {
                        GeometryMazeUIKit.SetAnchorPos(spiritLevelRing, new Vector2(-414f, 6f), new Vector2(100f, 100f));
                        GeometryMazeUIKit.EnsureSubCanvas(spiritLevelRing.gameObject, needsRaycaster: false);
                        Image ringImg = spiritLevelRing.GetComponent<Image>();
                        if (ringImg != null)
                        {
                            ringImg.color = GeometryMazeUIKit.FloatHudDark;
                            ringImg.raycastTarget = false;
                        }
                        if (spiritLevelBubble != null)
                        {
                            spiritLevelBubble.sizeDelta = new Vector2(32f, 32f);
                            Image bImg = spiritLevelBubble.GetComponent<Image>();
                            if (bImg != null) bImg.raycastTarget = false;
                        }
                    }

                    Vector2 sidePowerBtnSize = new Vector2(296f, 70f);
                    Vector2 guideBtnSize = new Vector2(280f, 70f);
                    if (brakeButton == null)
                    {
                        brakeButton = GeometryMazeUIKit.CreateButton(bottomHudBar, "HudBrakeBtn", "HOLD BRAKE (100%)", new Vector2(-304f, 96f), sidePowerBtnSize, pillSprite, new Color(0.14f, 0.56f, 0.88f, 0.96f), Color.white, 23f, font, out brakeLabel);
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(brakeButton.transform, new Vector2(-304f, 96f), sidePowerBtnSize);
                        if (brakeLabel != null)
                        {
                            brakeLabel.fontSize = 23f;
                            brakeLabel.rectTransform.sizeDelta = sidePowerBtnSize - new Vector2(20f, 8f);
                        }
                    }
                    brakeBg = brakeButton.GetComponent<Image>();
                    if (brakeBg != null) GeometryMazeUIKit.ConfigureSlicedImage(brakeBg, pillSprite, sidePowerBtnSize);

                    if (guideButton == null)
                    {
                        guideButton = GeometryMazeUIKit.CreateButton(bottomHudBar, "HudGuideBtn", $"PATH GUIDE ({GeometryMazeProgress.PathGuides})", new Vector2(0f, 96f), guideBtnSize, pillSprite, new Color(0.08f, 0.64f, 0.56f, 0.96f), Color.white, 23f, font, out guideLabel);
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(guideButton.transform, new Vector2(0f, 96f), guideBtnSize);
                        if (guideLabel != null)
                        {
                            guideLabel.fontSize = 23f;
                            guideLabel.rectTransform.sizeDelta = guideBtnSize - new Vector2(18f, 8f);
                        }
                    }
                    guideBg = guideButton.GetComponent<Image>();
                    if (guideBg != null) GeometryMazeUIKit.ConfigureSlicedImage(guideBg, pillSprite, guideBtnSize);

                    if (hopButton == null)
                    {
                        hopButton = GeometryMazeUIKit.CreateButton(bottomHudBar, "HudHopBtn", "HOP READY", new Vector2(304f, 96f), sidePowerBtnSize, pillSprite, new Color(0.56f, 0.34f, 0.92f, 0.96f), Color.white, 23f, font, out hopLabel);
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(hopButton.transform, new Vector2(304f, 96f), sidePowerBtnSize);
                        if (hopLabel != null)
                        {
                            hopLabel.fontSize = 23f;
                            hopLabel.rectTransform.sizeDelta = sidePowerBtnSize - new Vector2(20f, 8f);
                        }
                    }
                    hopBg = hopButton.GetComponent<Image>();
                    if (hopBg != null) GeometryMazeUIKit.ConfigureSlicedImage(hopBg, pillSprite, sidePowerBtnSize);

                    if (controlsHintText != null)
                    {
                        GeometryMazeUIKit.SetAnchorPos(controlsHintText.transform, new Vector2(0f, -62f), new Vector2(940f, 36f));
                        controlsHintText.color = new Color(1f, 0.98f, 0.92f, 0.88f);
                        controlsHintText.fontSize = 21f;
                        controlsHintText.raycastTarget = false;
                    }
                    if (calibrateButton != null)
                    {
                        GeometryMazeUIKit.SetAnchorPos(calibrateButton.transform, new Vector2(-168f, 6f), new Vector2(348f, 88f));
                        Image cImg = calibrateButton.GetComponent<Image>();
                        if (cImg != null)
                        {
                            cImg.sprite = pillSprite;
                            GeometryMazeUIKit.ConfigureSlicedImage(cImg, pillSprite, new Vector2(348f, 88f));
                            cImg.color = GeometryMazeUIKit.EmeraldPlay;
                        }
                        TMP_Text cLbl = calibrateButton.GetComponentInChildren<TMP_Text>(true);
                        if (cLbl != null)
                        {
                            cLbl.text = "RE-CENTER";
                            cLbl.fontSize = 27f;
                            cLbl.rectTransform.sizeDelta = new Vector2(320f, 70f);
                        }
                    }
                    if (restartButton != null)
                    {
                        GeometryMazeUIKit.SetAnchorPos(restartButton.transform, new Vector2(124f, 6f), new Vector2(204f, 88f));
                        Image rImg = restartButton.GetComponent<Image>();
                        if (rImg != null)
                        {
                            rImg.sprite = pillSprite;
                            GeometryMazeUIKit.ConfigureSlicedImage(rImg, pillSprite, new Vector2(204f, 88f));
                            rImg.color = GeometryMazeUIKit.AmberSwitch;
                        }
                        TMP_Text rLbl = restartButton.GetComponentInChildren<TMP_Text>(true);
                        if (rLbl != null)
                        {
                            rLbl.fontSize = 27f;
                            rLbl.rectTransform.sizeDelta = new Vector2(180f, 70f);
                        }
                    }
                }
                else
                {
                    if (spiritLevelRing != null) GeometryMazeUIKit.EnsureSubCanvas(spiritLevelRing.gameObject, needsRaycaster: false);
                }
            }

            BindButton(calibrateButton, onCalibrate);
            BindButton(restartButton, onRestart);
            BindButton(pauseButton, onPause);
            BindButton(hopButton, onHop);
            BindButton(guideButton, onPathGuide);
            WireBrakeHoldTrigger(brakeButton, onBrakeHeld);

            if (calibrationToastText != null) calibrationToastText.gameObject.SetActive(false);

            Transform existingDrawer = transform.Find("BallTuningDrawer");
            if (liveTuningPanel == null && existingDrawer != null)
            {
                liveTuningPanel = existingDrawer.GetComponent<GeometryMazeLiveTuningPanel>();
            }
            if (liveTuningPanel == null)
            {
                GameObject drawerGo = existingDrawer != null
                    ? existingDrawer.gameObject
                    : new GameObject("BallTuningDrawer", typeof(RectTransform));
                if (existingDrawer == null) drawerGo.transform.SetParent(transform, false);
                liveTuningPanel = GeometryMazeUIKit.GetOrAddComponent<GeometryMazeLiveTuningPanel>(drawerGo);
            }
            liveTuningPanel.InitializeAndAttach(gameObject, cardSprite, pillSprite, circleSpr, font);
        }

        public void ApplySafeArea()
        {
            GeometryMazeUIKit.GetRootCanvasSize(transform, out Vector2 canvasSize);
            GeometryMazeUIKit.GetSafeAreaInsets(transform, out float leftInset, out float bottomInset, out float rightInset, out float topInset);

            float usableW = Mathf.Max(360f, canvasSize.x - leftInset - rightInset - 24f);
            float hudScale = Mathf.Clamp(usableW / 930f, 0.50f, 1.07f);

            if (topHudBar != null)
            {
                topHudBar.anchorMin = new Vector2(0.5f, 1f);
                topHudBar.anchorMax = new Vector2(0.5f, 1f);
                topHudBar.pivot = new Vector2(0.5f, 0.5f);
                topHudBar.localScale = Vector3.one * hudScale;
                topHudBar.anchoredPosition = new Vector2(0f, -118f * hudScale - topInset);
            }

            if (bottomHudBar != null)
            {
                bottomHudBar.anchorMin = new Vector2(0.5f, 0f);
                bottomHudBar.anchorMax = new Vector2(0.5f, 0f);
                bottomHudBar.pivot = new Vector2(0.5f, 0.5f);
                bottomHudBar.localScale = Vector3.one * hudScale;
                bottomHudBar.anchoredPosition = new Vector2(0f, 144f * hudScale + bottomInset);
            }

            liveTuningPanel?.ApplyResponsiveLayout();
        }

        public void ResetCachedState()
        {
            lastHudLevelNumber = -1;
            lastHudDeciseconds = -1;
            lastHudPinsCollected = -1;
            lastHudGoalsCaptured = -1;
        }

        public void UpdateHUD(
            GeometryMazeLevelData level,
            float elapsedSeconds,
            int pinsCollected,
            int totalPins,
            Vector2 tilt,
            GeometryMazeTiltInput tiltInput,
            int goalsCaptured = 0,
            int requiredGoals = 1)
        {
            if (level != null)
            {
                bool levelChanged = level.levelNumber != lastHudLevelNumber;
                if (levelChanged)
                {
                    lastHudLevelNumber = level.levelNumber;
                    if (levelTitleText != null)
                    {
                        levelTitleText.text = level.levelNumber == 0
                            ? $"PRACTICE: {level.levelName.ToUpper()}"
                            : $"LVL {level.levelNumber}: {level.levelName.ToUpper()}";
                    }
                }

                if (modeBadgeText != null && (levelChanged || goalsCaptured != lastHudGoalsCaptured || requiredGoals != lastHudRequiredGoals))
                {
                    lastHudGoalsCaptured = goalsCaptured;
                    lastHudRequiredGoals = requiredGoals;
                    if (requiredGoals > 1)
                    {
                        modeBadgeText.text = $"{level.difficultyLabel} • BALLS {goalsCaptured}/{requiredGoals}";
                        modeBadgeText.color = goalsCaptured > 0 ? new Color(0.45f, 1f, 0.65f) : new Color(1f, 0.86f, 0.35f);
                    }
                    else
                    {
                        modeBadgeText.text = $"{level.difficultyLabel} • {level.modeLabel}";
                        modeBadgeText.color = new Color(0.45f, 0.88f, 1f);
                    }
                }

                if (pinsText != null && (levelChanged || pinsCollected != lastHudPinsCollected || totalPins != lastHudTotalPins))
                {
                    lastHudPinsCollected = pinsCollected;
                    lastHudTotalPins = totalPins;
                    pinsText.SetText("PINS: {0}/{1}", pinsCollected, totalPins);
                    pinsText.color = (totalPins > 0 && pinsCollected >= totalPins)
                        ? new Color(1f, 0.90f, 0.25f)
                        : new Color(0.95f, 0.85f, 0.45f);
                }

                if (timerText != null)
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
                        timerText.SetText(timed ? "LEFT {0:0}.{1:0}s" : "{0:0}.{1:0}s", whole, tenths);
                        timerText.color = urgent ? new Color(1f, 0.38f, 0.38f) : Color.white;
                    }
                }
            }

            if (spiritLevelBubble != null && (tilt - lastSpiritTilt).sqrMagnitude > 0.000025f)
            {
                lastSpiritTilt = tilt;
                Vector2 clamped = Vector2.ClampMagnitude(tilt, 1.15f);
                spiritLevelBubble.anchoredPosition = clamped * 28f;
            }

            UpdateControlsHint(tiltInput);
        }

        public void UpdatePowerGauges(GeometryMazeBallController ball, bool pathGuideActive = false)
        {
            if (guideLabel != null && guideBg != null)
            {
                int guides = GeometryMazeProgress.PathGuides;
                if (pathGuideActive)
                {
                    guideLabel.text = "PATH ON ✓";
                    guideBg.color = new Color(0.14f, 0.84f, 0.96f, 1f);
                }
                else if (guides > 0)
                {
                    guideLabel.SetText("PATH GUIDE ({0})", guides);
                    guideBg.color = new Color(0.08f, 0.64f, 0.56f, 0.96f);
                }
                else
                {
                    guideLabel.text = "AD: PATH GUIDE";
                    guideBg.color = new Color(0.86f, 0.52f, 0.12f, 0.96f);
                }
            }

            if (ball == null) return;

            if (brakeLabel != null && brakeBg != null)
            {
                float energy = ball.BrakeEnergy01;
                int pct = Mathf.RoundToInt(energy * 100f);
                brakeLabel.text = ball.IsBrakeActive ? $"BRAKING {pct}%" : $"HOLD BRAKE ({pct}%)";
                brakeBg.color = ball.IsBrakeActive
                    ? new Color(0.18f, 0.88f, 1f, 1f)
                    : (energy > 0.15f ? new Color(0.14f, 0.56f, 0.88f, 0.96f) : new Color(0.38f, 0.42f, 0.52f, 0.85f));
            }

            if (hopLabel != null && hopBg != null)
            {
                float ready = ball.HopReady01;
                bool isReady = ready >= 0.99f && !ball.IsHopping;
                hopLabel.text = ball.IsHopping ? "AIRBORNE!" : (isReady ? "HOP READY" : $"HOP {Mathf.RoundToInt(ready * 100f)}%");
                hopBg.color = isReady
                    ? new Color(0.56f, 0.34f, 0.92f, 0.96f)
                    : new Color(0.36f, 0.32f, 0.48f, 0.85f);
            }
        }

        public void UpdateControlsHint(GeometryMazeTiltInput tilt)
        {
            if (controlsHintText == null) return;
            int usingSensor = (tilt != null && tilt.IsUsingMobileSensor) ? 1 : 0;
            if (usingSensor == lastHudSensorHint) return;
            lastHudSensorHint = usingSensor;
            controlsHintText.text = usingSensor == 1
                ? "TILT / ROTATE PHONE  •  HOLD BRAKE OR TAP HOP  •  DRAG WORKS"
                : "DRAG / WASD TO TILT  •  SPACE = BRAKE  •  SHIFT = HOP";
        }

        private static void WireBrakeHoldTrigger(Button btn, Action<bool> onBrakeHeld)
        {
            if (btn == null) return;
            EventTrigger trig = GeometryMazeUIKit.GetOrAddComponent<EventTrigger>(btn.gameObject);
            trig.triggers.Clear();
            if (onBrakeHeld == null) return;

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => onBrakeHeld(true));
            trig.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onBrakeHeld(false));
            trig.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => onBrakeHeld(false));
            trig.triggers.Add(exit);
        }

        private static void BindButton(Button btn, Action callback)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            if (callback != null) btn.onClick.AddListener(() => callback());
        }
    }
}
