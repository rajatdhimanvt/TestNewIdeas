using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the streamlined Gameplay HUD panel:
    /// - Top capsule row: Level info + Live 3-Star Cutoff Timer Bar + Mini Restart + Tune + Pause
    /// - Bottom 1-row ergonomic controls: Circular Brake Pad (radial energy ring), Tap-to-Zero Spirit Level,
    ///   Path Guide pill, and Circular Hop Pad (radial cooldown ring)
    /// - Subtle translucent Virtual Joystick Ring overlay whenever dragging with touch or mouse.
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

        [Header("Timer Live Star Cutoffs")]
        [SerializeField] private TMP_Text timerStarCutoffText;
        [SerializeField] private Image timerStarBarFill;
        [SerializeField] private Image[] timerStarPips;

        [Header("Drag Virtual Joystick Overlay")]
        [SerializeField] private RectTransform dragJoystickRing;
        [SerializeField] private RectTransform dragJoystickKnob;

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
        [SerializeField] private Image brakeRadialRing;
        [SerializeField] private Button hopButton;
        [SerializeField] private TMP_Text hopLabel;
        [SerializeField] private Image hopBg;
        [SerializeField] private Image hopRadialRing;
        [SerializeField] private Button guideButton;
        [SerializeField] private TMP_Text guideLabel;
        [SerializeField] private Image guideBg;

        [Header("Child Live Tuning Panel")]
        [SerializeField] private GeometryMazeLiveTuningPanel liveTuningPanel;

        private Canvas cachedRootCanvas;
        private int lastHudLevelNumber = -1;
        private int lastHudGoalsCaptured = -1;
        private int lastHudRequiredGoals = -1;
        private int lastHudPinsCollected = -1;
        private int lastHudTotalPins = -1;
        private int lastHudDeciseconds = -1;
        private int lastHudStarCutoffTier = -1;
        private bool lastHudTimedMode;
        private bool lastHudUrgentTimer;
        private int lastHudSensorHint = -1;
        private Vector2 lastSpiritTilt = new Vector2(999f, 999f);
        private int lastGuideCount = -999;
        private int lastGuideActiveState = -1;
        private int lastBrakePct = -1;
        private int lastBrakeActiveState = -1;
        private int lastHopPct = -1;
        private int lastHopAirState = -1;

        public GeometryMazeLiveTuningPanel LiveTuningPanel => liveTuningPanel;
        public TMP_FontAsset PrimaryFont => levelTitleText != null ? levelTitleText.font : null;
        public Sprite SpiritCircleSprite => spiritLevelBubble != null && spiritLevelBubble.GetComponent<Image>() != null
            ? spiritLevelBubble.GetComponent<Image>().sprite
            : null;

        public void CacheMissingRefsFromHierarchy()
        {
            if (topHudBar == null) topHudBar = transform.Find("TopHUDBar") as RectTransform;
            if (bottomHudBar == null) bottomHudBar = transform.Find("BottomHUDBar") as RectTransform;
            if (calibrationToastText == null) calibrationToastText = transform.Find("CalibrationToastText")?.GetComponent<TMP_Text>();
            if (dragJoystickRing == null) dragJoystickRing = transform.Find("DragJoystickRing") as RectTransform;
            if (dragJoystickKnob == null && dragJoystickRing != null) dragJoystickKnob = dragJoystickRing.Find("JoystickKnob") as RectTransform;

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
                if (floatingTimerPill != null)
                {
                    if (timerStarCutoffText == null) timerStarCutoffText = floatingTimerPill.Find("StarCutoffText")?.GetComponent<TMP_Text>();
                    if (timerStarBarFill == null) timerStarBarFill = floatingTimerPill.Find("StarBarBg/StarBarFill")?.GetComponent<Image>();
                    if (timerStarPips == null || timerStarPips.Length < 3) timerStarPips = new Image[3];
                    for (int i = 0; i < 3; i++)
                    {
                        if (timerStarPips[i] == null) timerStarPips[i] = floatingTimerPill.Find($"StarPip_{i}")?.GetComponent<Image>();
                    }
                }
                if (restartButton == null) restartButton = topHudBar.Find("RestartButton")?.GetComponent<Button>();
                if (pauseButton == null) pauseButton = topHudBar.Find("PauseButton")?.GetComponent<Button>();
            }

            if (bottomHudBar != null)
            {
                if (spiritLevelRing == null) spiritLevelRing = bottomHudBar.Find("SpiritLevelRing") as RectTransform;
                if (spiritLevelBubble == null && spiritLevelRing != null) spiritLevelBubble = spiritLevelRing.Find("BubbleDot") as RectTransform;
                if (controlsHintText == null) controlsHintText = bottomHudBar.Find("ControlsHintText")?.GetComponent<TMP_Text>();
                if (calibrateButton == null && spiritLevelRing != null) calibrateButton = spiritLevelRing.GetComponent<Button>();
                if (restartButton == null) restartButton = bottomHudBar.Find("RestartButton")?.GetComponent<Button>();
                if (brakeButton == null) brakeButton = bottomHudBar.Find("HudBrakeBtn")?.GetComponent<Button>();
                if (brakeLabel == null && brakeButton != null) brakeLabel = brakeButton.GetComponentInChildren<TMP_Text>(true);
                if (brakeBg == null && brakeButton != null) brakeBg = brakeButton.GetComponent<Image>();
                if (brakeRadialRing == null && brakeButton != null) brakeRadialRing = brakeButton.transform.Find("BrakeRadialRing")?.GetComponent<Image>();
                if (hopButton == null) hopButton = bottomHudBar.Find("HudHopBtn")?.GetComponent<Button>();
                if (hopLabel == null && hopButton != null) hopLabel = hopButton.GetComponentInChildren<TMP_Text>(true);
                if (hopBg == null && hopButton != null) hopBg = hopButton.GetComponent<Image>();
                if (hopRadialRing == null && hopButton != null) hopRadialRing = hopButton.transform.Find("HopRadialRing")?.GetComponent<Image>();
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
            Sprite safeCircle = circleSpr != null ? circleSpr : GeometryMazeRuntimeSprites.GetCircleSprite();
            bool needsStreamlineUpgrade = guideButton == null
                                          || brakeRadialRing == null
                                          || hopRadialRing == null
                                          || dragJoystickRing == null
                                          || timerStarBarFill == null
                                          || (restartButton != null && topHudBar != null && restartButton.transform.parent != topHudBar);
            bool applyStyling = (!Application.isPlaying && !preserveExistingLayout) || needsStreamlineUpgrade;

            EnsureDragJoystickOverlay(safeCircle);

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
                        GameObject lp = GeometryMazeUIKit.CreateCard(topHudBar, "FloatingLeftPill", new Vector2(-272f, 0f), new Vector2(432f, 100f), pillSprite, GeometryMazeUIKit.FloatHudDark, raycastTarget: false);
                        lp.transform.SetAsFirstSibling();
                        floatingLeftPill = lp.GetComponent<RectTransform>();
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(floatingLeftPill, new Vector2(-272f, 0f), new Vector2(432f, 100f));
                        Image lpImg = floatingLeftPill.GetComponent<Image>();
                        if (lpImg != null)
                        {
                            lpImg.sprite = pillSprite;
                            GeometryMazeUIKit.ConfigureSlicedImage(lpImg, pillSprite, new Vector2(432f, 100f));
                        }
                    }

                    if (floatingTimerPill == null)
                    {
                        GameObject tp = GeometryMazeUIKit.CreateCard(topHudBar, "FloatingTimerPill", new Vector2(66f, 0f), new Vector2(220f, 100f), pillSprite, GeometryMazeUIKit.FloatHudDark, raycastTarget: false);
                        tp.transform.SetSiblingIndex(1);
                        floatingTimerPill = tp.GetComponent<RectTransform>();
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(floatingTimerPill, new Vector2(66f, 0f), new Vector2(220f, 100f));
                        Image tpImg = floatingTimerPill.GetComponent<Image>();
                        if (tpImg != null)
                        {
                            tpImg.sprite = pillSprite;
                            GeometryMazeUIKit.ConfigureSlicedImage(tpImg, pillSprite, new Vector2(220f, 100f));
                        }
                    }
                    GeometryMazeUIKit.EnsureSubCanvas(floatingTimerPill.gameObject, needsRaycaster: false);
                    EnsureTimerStarCutoffsUi(font, safeCircle);

                    if (levelTitleText != null)
                    {
                        RectTransform rt = levelTitleText.rectTransform;
                        rt.anchoredPosition = new Vector2(-272f, 20f);
                        rt.sizeDelta = new Vector2(396f, 42f);
                        levelTitleText.fontSize = 27f;
                        levelTitleText.enableAutoSizing = true;
                        levelTitleText.fontSizeMin = 18f;
                        levelTitleText.fontSizeMax = 27f;
                        levelTitleText.raycastTarget = false;
                    }
                    if (modeBadgeText != null)
                    {
                        RectTransform rt = modeBadgeText.rectTransform;
                        rt.anchoredPosition = new Vector2(-334f, -20f);
                        rt.sizeDelta = new Vector2(268f, 34f);
                        modeBadgeText.fontSize = 20f;
                        modeBadgeText.enableAutoSizing = true;
                        modeBadgeText.fontSizeMin = 14f;
                        modeBadgeText.fontSizeMax = 20f;
                        modeBadgeText.raycastTarget = false;
                    }
                    if (pinsText != null)
                    {
                        RectTransform rt = pinsText.rectTransform;
                        rt.anchoredPosition = new Vector2(-130f, -20f);
                        rt.sizeDelta = new Vector2(138f, 34f);
                        pinsText.alignment = TextAlignmentOptions.Right;
                        pinsText.fontSize = 21f;
                        pinsText.raycastTarget = false;
                    }
                    if (timerText != null)
                    {
                        timerText.transform.SetParent(floatingTimerPill, false);
                        RectTransform rt = timerText.rectTransform;
                        rt.anchoredPosition = new Vector2(0f, 20f);
                        rt.sizeDelta = new Vector2(204f, 40f);
                        timerText.alignment = TextAlignmentOptions.Center;
                        timerText.fontSize = 29f;
                        timerText.raycastTarget = false;
                    }
                    if (restartButton != null)
                    {
                        restartButton.transform.SetParent(topHudBar, false);
                        GeometryMazeUIKit.SetAnchorPos(restartButton.transform, new Vector2(240f, 0f), new Vector2(84f, 84f));
                        Image rImg = restartButton.GetComponent<Image>();
                        if (rImg != null)
                        {
                            rImg.sprite = safeCircle;
                            rImg.type = Image.Type.Simple;
                            rImg.preserveAspect = true;
                            rImg.color = GeometryMazeUIKit.AmberSwitch;
                        }
                        TMP_Text rLbl = restartButton.GetComponentInChildren<TMP_Text>(true);
                        if (rLbl != null)
                        {
                            rLbl.text = "RETRY";
                            rLbl.fontSize = 18f;
                            rLbl.rectTransform.sizeDelta = new Vector2(74f, 64f);
                        }
                    }
                    if (pauseButton != null)
                    {
                        GeometryMazeUIKit.SetAnchorPos(pauseButton.transform, new Vector2(436f, 0f), new Vector2(92f, 92f));
                        Image pImg = pauseButton.GetComponent<Image>();
                        if (pImg != null)
                        {
                            pImg.sprite = safeCircle;
                            pImg.type = Image.Type.Simple;
                            pImg.preserveAspect = true;
                            pImg.color = GeometryMazeUIKit.FloatHudDark;
                        }
                        TMP_Text pLbl = pauseButton.GetComponentInChildren<TMP_Text>(true);
                        if (pLbl != null) pLbl.fontSize = 38f;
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

                    // Remove legacy bulky bottom CalibrateButton now that SpiritLevelRing itself taps to Re-Center
                    Transform legacyCalBtn = bottomHudBar.Find("CalibrateButton");
                    if (legacyCalBtn != null && legacyCalBtn.gameObject != (spiritLevelRing != null ? spiritLevelRing.gameObject : null))
                    {
                        GeometryMazeUIKit.DestroyObjectCompat(legacyCalBtn.gameObject);
                    }

                    if (spiritLevelRing != null)
                    {
                        GeometryMazeUIKit.SetAnchorPos(spiritLevelRing, new Vector2(-114f, 4f), new Vector2(104f, 104f));
                        GeometryMazeUIKit.EnsureSubCanvas(spiritLevelRing.gameObject, needsRaycaster: true);
                        Image ringImg = spiritLevelRing.GetComponent<Image>();
                        if (ringImg != null)
                        {
                            ringImg.sprite = safeCircle;
                            ringImg.type = Image.Type.Simple;
                            ringImg.color = GeometryMazeUIKit.FloatHudDark;
                            ringImg.raycastTarget = true;
                        }
                        calibrateButton = GeometryMazeUIKit.GetOrAddComponent<Button>(spiritLevelRing.gameObject);
                        calibrateButton.targetGraphic = ringImg;

                        EnsureSpiritCrosshairAndCaption(font, safeCircle);
                        if (spiritLevelBubble != null)
                        {
                            spiritLevelBubble.sizeDelta = new Vector2(28f, 28f);
                            Image bImg = spiritLevelBubble.GetComponent<Image>();
                            if (bImg != null) bImg.raycastTarget = false;
                        }
                    }

                    Vector2 circlePadSize = new Vector2(128f, 128f);
                    if (brakeButton == null)
                    {
                        brakeButton = GeometryMazeUIKit.CreateButton(bottomHudBar, "HudBrakeBtn", "BRAKE\n100%", new Vector2(-346f, 4f), circlePadSize, safeCircle, new Color(0.10f, 0.24f, 0.38f, 0.94f), Color.white, 21f, font, out brakeLabel);
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(brakeButton.transform, new Vector2(-346f, 4f), circlePadSize);
                        if (brakeLabel != null)
                        {
                            brakeLabel.fontSize = 21f;
                            brakeLabel.rectTransform.sizeDelta = new Vector2(114f, 88f);
                        }
                    }
                    brakeBg = brakeButton.GetComponent<Image>();
                    if (brakeBg != null)
                    {
                        brakeBg.sprite = safeCircle;
                        brakeBg.type = Image.Type.Simple;
                        brakeBg.preserveAspect = true;
                        brakeBg.color = new Color(0.10f, 0.24f, 0.38f, 0.94f);
                    }
                    brakeRadialRing = EnsureRadialRing(brakeButton.transform, "BrakeRadialRing", safeCircle, new Color(0.24f, 0.88f, 1f, 0.95f), 144f);

                    Vector2 guideBtnSize = new Vector2(204f, 76f);
                    if (guideButton == null)
                    {
                        guideButton = GeometryMazeUIKit.CreateButton(bottomHudBar, "HudGuideBtn", $"GUIDE ({GeometryMazeProgress.PathGuides})", new Vector2(114f, 4f), guideBtnSize, pillSprite, new Color(0.08f, 0.64f, 0.56f, 0.96f), Color.white, 21f, font, out guideLabel);
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(guideButton.transform, new Vector2(114f, 4f), guideBtnSize);
                        if (guideLabel != null)
                        {
                            guideLabel.fontSize = 21f;
                            guideLabel.enableAutoSizing = true;
                            guideLabel.fontSizeMin = 15f;
                            guideLabel.fontSizeMax = 21f;
                            guideLabel.rectTransform.sizeDelta = guideBtnSize - new Vector2(18f, 8f);
                        }
                    }
                    guideBg = guideButton.GetComponent<Image>();
                    if (guideBg != null) GeometryMazeUIKit.ConfigureSlicedImage(guideBg, pillSprite, guideBtnSize);

                    if (hopButton == null)
                    {
                        hopButton = GeometryMazeUIKit.CreateButton(bottomHudBar, "HudHopBtn", "HOP\nREADY", new Vector2(346f, 4f), circlePadSize, safeCircle, new Color(0.24f, 0.16f, 0.44f, 0.94f), Color.white, 21f, font, out hopLabel);
                    }
                    else
                    {
                        GeometryMazeUIKit.SetAnchorPos(hopButton.transform, new Vector2(346f, 4f), circlePadSize);
                        if (hopLabel != null)
                        {
                            hopLabel.fontSize = 21f;
                            hopLabel.rectTransform.sizeDelta = new Vector2(114f, 88f);
                        }
                    }
                    hopBg = hopButton.GetComponent<Image>();
                    if (hopBg != null)
                    {
                        hopBg.sprite = safeCircle;
                        hopBg.type = Image.Type.Simple;
                        hopBg.preserveAspect = true;
                        hopBg.color = new Color(0.24f, 0.16f, 0.44f, 0.94f);
                    }
                    hopRadialRing = EnsureRadialRing(hopButton.transform, "HopRadialRing", safeCircle, new Color(0.68f, 0.44f, 1f, 0.95f), 144f);

                    if (controlsHintText != null)
                    {
                        GeometryMazeUIKit.SetAnchorPos(controlsHintText.transform, new Vector2(0f, -78f), new Vector2(880f, 28f));
                        controlsHintText.color = new Color(1f, 0.98f, 0.92f, 0.68f);
                        controlsHintText.fontSize = 17f;
                        controlsHintText.raycastTarget = false;
                    }
                }
                else
                {
                    if (spiritLevelRing != null) GeometryMazeUIKit.EnsureSubCanvas(spiritLevelRing.gameObject, needsRaycaster: true);
                }
            }

            BindButton(calibrateButton, onCalibrate);
            BindButton(restartButton, onRestart);
            BindButton(pauseButton, onPause);
            BindButton(hopButton, onHop);
            BindButton(guideButton, onPathGuide);
            WireBrakeHoldTrigger(brakeButton, onBrakeHeld);

            if (calibrationToastText != null) calibrationToastText.gameObject.SetActive(false);

            ApplyHandednessLayout();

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
            liveTuningPanel.InitializeAndAttach(gameObject, cardSprite, pillSprite, safeCircle, font);
        }

        private void EnsureDragJoystickOverlay(Sprite circleSpr)
        {
            if (dragJoystickRing == null)
            {
                GameObject joyGo = new GameObject("DragJoystickRing");
                joyGo.transform.SetParent(transform, false);
                joyGo.transform.SetAsFirstSibling();
                dragJoystickRing = joyGo.AddComponent<RectTransform>();
                dragJoystickRing.sizeDelta = new Vector2(176f, 176f);

                Sprite dotted = GeometryMazeRuntimeSprites.GetDottedRingSprite();
                Image outer = joyGo.AddComponent<Image>();
                outer.sprite = dotted != null ? dotted : circleSpr;
                outer.color = new Color(0.32f, 0.88f, 1f, 0.42f);
                outer.preserveAspect = true;
                outer.raycastTarget = false;

                Image originDot = GeometryMazeUIKit.CreateImage(joyGo.transform, "OriginDot", Vector2.zero, new Vector2(16f, 16f), circleSpr, new Color(1f, 1f, 1f, 0.55f), true, raycastTarget: false);
                originDot.rectTransform.SetAsFirstSibling();

                Image knob = GeometryMazeUIKit.CreateImage(joyGo.transform, "JoystickKnob", Vector2.zero, new Vector2(62f, 62f), circleSpr, new Color(0.32f, 0.90f, 1f, 0.72f), true, raycastTarget: false);
                dragJoystickKnob = knob.rectTransform;
            }
            if (Application.isPlaying && dragJoystickRing != null)
            {
                dragJoystickRing.gameObject.SetActive(false);
            }
        }

        private void EnsureTimerStarCutoffsUi(TMP_FontAsset font, Sprite circleSpr)
        {
            if (floatingTimerPill == null) return;

            if (timerStarCutoffText == null)
            {
                timerStarCutoffText = GeometryMazeUIKit.CreateText(floatingTimerPill, "StarCutoffText", "3* <18s", new Vector2(0f, -12f), new Vector2(196f, 22f), 16f, GeometryMazeUIKit.GoldStar, TextAlignmentOptions.Center, font);
                timerStarCutoffText.raycastTarget = false;
            }
            else
            {
                GeometryMazeUIKit.SetAnchorPos(timerStarCutoffText.transform, new Vector2(0f, -12f), new Vector2(196f, 22f));
                timerStarCutoffText.fontSize = 16f;
                timerStarCutoffText.raycastTarget = false;
            }

            Transform existingBar = floatingTimerPill.Find("StarBarBg");
            GameObject barBgGo;
            if (existingBar == null)
            {
                barBgGo = new GameObject("StarBarBg");
                barBgGo.transform.SetParent(floatingTimerPill, false);
                RectTransform bgRt = barBgGo.AddComponent<RectTransform>();
                bgRt.anchoredPosition = new Vector2(0f, -31f);
                bgRt.sizeDelta = new Vector2(174f, 7f);
                Image bgImg = barBgGo.AddComponent<Image>();
                bgImg.color = new Color(1f, 1f, 1f, 0.16f);
                bgImg.raycastTarget = false;

                GameObject fillGo = new GameObject("StarBarFill");
                fillGo.transform.SetParent(barBgGo.transform, false);
                RectTransform fRt = fillGo.AddComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero;
                fRt.anchorMax = Vector2.one;
                fRt.offsetMin = Vector2.zero;
                fRt.offsetMax = Vector2.zero;
                timerStarBarFill = fillGo.AddComponent<Image>();
                timerStarBarFill.sprite = Texture2D.whiteTexture != null ? Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f)) : null;
                timerStarBarFill.type = Image.Type.Filled;
                timerStarBarFill.fillMethod = Image.FillMethod.Horizontal;
                timerStarBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                timerStarBarFill.color = GeometryMazeUIKit.GoldStar;
                timerStarBarFill.raycastTarget = false;
            }
            else
            {
                GeometryMazeUIKit.SetAnchorPos(existingBar, new Vector2(0f, -31f), new Vector2(174f, 7f));
                if (timerStarBarFill == null) timerStarBarFill = existingBar.Find("StarBarFill")?.GetComponent<Image>();
            }

            if (timerStarPips == null || timerStarPips.Length < 3) timerStarPips = new Image[3];
            float[] pipXs = { -74f, 0f, 74f };
            for (int i = 0; i < 3; i++)
            {
                Transform existingPip = floatingTimerPill.Find($"StarPip_{i}");
                if (existingPip == null)
                {
                    timerStarPips[i] = GeometryMazeUIKit.CreateImage(floatingTimerPill, $"StarPip_{i}", new Vector2(pipXs[i], -31f), new Vector2(11f, 11f), circleSpr, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
                }
                else
                {
                    timerStarPips[i] = existingPip.GetComponent<Image>();
                    GeometryMazeUIKit.SetAnchorPos(existingPip, new Vector2(pipXs[i], -31f), new Vector2(11f, 11f));
                }
            }
        }

        private void EnsureSpiritCrosshairAndCaption(TMP_FontAsset font, Sprite circleSpr)
        {
            if (spiritLevelRing == null) return;

            Transform oldTarget = spiritLevelRing.Find("CenterTarget");
            if (oldTarget != null) oldTarget.gameObject.SetActive(false);

            if (spiritLevelRing.Find("CrosshairH") == null)
            {
                Image h = GeometryMazeUIKit.CreateImage(spiritLevelRing, "CrosshairH", Vector2.zero, new Vector2(54f, 2f), null, new Color(1f, 1f, 1f, 0.34f), false, raycastTarget: false);
                h.rectTransform.SetAsFirstSibling();
            }
            if (spiritLevelRing.Find("CrosshairV") == null)
            {
                Image v = GeometryMazeUIKit.CreateImage(spiritLevelRing, "CrosshairV", Vector2.zero, new Vector2(2f, 54f), null, new Color(1f, 1f, 1f, 0.34f), false, raycastTarget: false);
                v.rectTransform.SetAsFirstSibling();
            }
            if (spiritLevelRing.Find("ZeroLabel") == null)
            {
                TMP_Text z = GeometryMazeUIKit.CreateText(spiritLevelRing, "ZeroLabel", "ZERO", new Vector2(0f, -34f), new Vector2(82f, 20f), 14f, new Color(0.84f, 0.94f, 1f, 0.85f), TextAlignmentOptions.Center, font);
                z.raycastTarget = false;
            }
            if (spiritLevelRing.Find("ZeroTargetCircle") == null && circleSpr != null)
            {
                Image tc = GeometryMazeUIKit.CreateImage(spiritLevelRing, "ZeroTargetCircle", Vector2.zero, new Vector2(22f, 22f), circleSpr, new Color(1f, 1f, 1f, 0.22f), true, raycastTarget: false);
                tc.rectTransform.SetAsFirstSibling();
            }
        }

        private static Image EnsureRadialRing(Transform parent, string name, Sprite circleSpr, Color tint, float size)
        {
            Transform existing = parent.Find(name);
            Image img;
            if (existing == null)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.SetAsFirstSibling();
                RectTransform rt = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(size, size);
                img = go.AddComponent<Image>();
            }
            else
            {
                img = existing.GetComponent<Image>();
                GeometryMazeUIKit.SetAnchorPos(existing, Vector2.zero, new Vector2(size, size));
            }
            img.sprite = circleSpr;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillClockwise = false;
            img.fillAmount = 1f;
            img.color = tint;
            img.raycastTarget = false;
            return img;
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
                topHudBar.anchoredPosition = new Vector2(0f, -94f * hudScale - topInset);
            }

            if (bottomHudBar != null)
            {
                bottomHudBar.anchorMin = new Vector2(0.5f, 0f);
                bottomHudBar.anchorMax = new Vector2(0.5f, 0f);
                bottomHudBar.pivot = new Vector2(0.5f, 0.5f);
                bottomHudBar.localScale = Vector3.one * hudScale;
                bottomHudBar.anchoredPosition = new Vector2(0f, 96f * hudScale + bottomInset);
            }

            liveTuningPanel?.ApplyResponsiveLayout();
        }

        public void ResetCachedState()
        {
            lastHudLevelNumber = -1;
            lastHudDeciseconds = -1;
            lastHudPinsCollected = -1;
            lastHudGoalsCaptured = -1;
            lastHudStarCutoffTier = -1;
            lastGuideCount = -999;
            lastGuideActiveState = -1;
            lastBrakePct = -1;
            lastBrakeActiveState = -1;
            lastHopPct = -1;
            lastHopAirState = -1;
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
                        modeBadgeText.text = $"{level.difficultyLabel} • {goalsCaptured}/{requiredGoals}";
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
                    pinsText.SetText("PINS {0}/{1}", pinsCollected, totalPins);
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

                UpdateLiveStarCutoffs(level, elapsedSeconds, levelChanged);
            }

            if (spiritLevelBubble != null && (tilt - lastSpiritTilt).sqrMagnitude > 0.000025f)
            {
                lastSpiritTilt = tilt;
                Vector2 clamped = Vector2.ClampMagnitude(tilt, 1.15f);
                spiritLevelBubble.anchoredPosition = clamped * 26f;
            }

            UpdateDragJoystickVisual(tiltInput);
            UpdateControlsHint(tiltInput);
        }

        private void UpdateLiveStarCutoffs(GeometryMazeLevelData level, float elapsed, bool levelChanged)
        {
            if (level == null || timerStarBarFill == null) return;

            float t3 = Mathf.Max(1f, level.threeStarTime);
            float t2 = Mathf.Max(t3 + 2f, level.twoStarTime);
            int tier = elapsed <= t3 ? 3 : (elapsed <= t2 ? 2 : 1);

            float fillRatio;
            if (tier == 3)
            {
                fillRatio = 1f - Mathf.Clamp01(elapsed / t3) * 0.33f;
            }
            else if (tier == 2)
            {
                fillRatio = 0.67f - Mathf.Clamp01((elapsed - t3) / Mathf.Max(1f, t2 - t3)) * 0.34f;
            }
            else if (level.timeTrialLimit > 0f)
            {
                fillRatio = Mathf.Clamp01((level.timeTrialLimit - elapsed) / Mathf.Max(1f, level.timeTrialLimit - t2)) * 0.33f;
            }
            else
            {
                fillRatio = 0.33f;
            }
            timerStarBarFill.fillAmount = Mathf.Clamp01(fillRatio);

            if (levelChanged || tier != lastHudStarCutoffTier)
            {
                lastHudStarCutoffTier = tier;
                Color tierCol = tier == 3
                    ? GeometryMazeUIKit.GoldStar
                    : (tier == 2 ? GeometryMazeUIKit.SkyAccent : new Color(1f, 0.46f, 0.36f, 1f));
                timerStarBarFill.color = tierCol;

                if (timerStarCutoffText != null)
                {
                    if (tier == 3) timerStarCutoffText.SetText("3* <{0:0}s", t3);
                    else if (tier == 2) timerStarCutoffText.SetText("2* <{0:0}s", t2);
                    else timerStarCutoffText.text = level.timeTrialLimit > 0f ? "1* HURRY!" : "1* CLEAR";
                    timerStarCutoffText.color = tierCol;
                }

                if (timerStarPips != null)
                {
                    Color offCol = new Color(0.42f, 0.48f, 0.58f, 0.45f);
                    for (int i = 0; i < timerStarPips.Length && i < 3; i++)
                    {
                        if (timerStarPips[i] != null)
                        {
                            timerStarPips[i].color = i < tier ? tierCol : offCol;
                        }
                    }
                }
            }
        }

        private void UpdateDragJoystickVisual(GeometryMazeTiltInput tiltInput)
        {
            if (dragJoystickRing == null) return;

            bool dragging = tiltInput != null && tiltInput.IsDraggingTilt;
            if (!dragging)
            {
                if (dragJoystickRing.gameObject.activeSelf) dragJoystickRing.gameObject.SetActive(false);
                return;
            }

            if (!dragJoystickRing.gameObject.activeSelf) dragJoystickRing.gameObject.SetActive(true);
            if (cachedRootCanvas == null) cachedRootCanvas = GetComponentInParent<Canvas>();

            RectTransform hudRt = transform as RectTransform;
            if (hudRt != null)
            {
                Camera uiCam = (cachedRootCanvas != null && cachedRootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    ? cachedRootCanvas.worldCamera
                    : null;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRt, tiltInput.DragStartScreenPosition, uiCam, out Vector2 localAnchor))
                {
                    dragJoystickRing.anchoredPosition = localAnchor;
                }
            }

            if (dragJoystickKnob != null)
            {
                dragJoystickKnob.anchoredPosition = Vector2.ClampMagnitude(tiltInput.DragTiltVector, 1f) * 56f;
            }
        }

        public void UpdatePowerGauges(GeometryMazeBallController ball, bool pathGuideActive = false)
        {
            if (guideLabel != null && guideBg != null)
            {
                int guides = GeometryMazeProgress.PathGuides;
                int stateCode = pathGuideActive ? 2 : (guides > 0 ? 1 : 0);
                if (stateCode != lastGuideActiveState || guides != lastGuideCount)
                {
                    lastGuideActiveState = stateCode;
                    lastGuideCount = guides;
                    if (pathGuideActive)
                    {
                        guideLabel.text = "PATH ON ✓";
                        guideBg.color = new Color(0.14f, 0.84f, 0.96f, 1f);
                    }
                    else if (guides > 0)
                    {
                        guideLabel.SetText("GUIDE ({0})", guides);
                        guideBg.color = new Color(0.08f, 0.64f, 0.56f, 0.96f);
                    }
                    else
                    {
                        guideLabel.text = "AD: GUIDE";
                        guideBg.color = new Color(0.86f, 0.52f, 0.12f, 0.96f);
                    }
                }
            }

            if (ball == null) return;

            float energy = ball.BrakeEnergy01;
            int bPct = Mathf.RoundToInt(energy * 100f);
            int bState = ball.IsBrakeActive ? 2 : (energy > 0.15f ? 1 : 0);
            if (brakeRadialRing != null)
            {
                brakeRadialRing.fillAmount = energy;
                brakeRadialRing.color = ball.IsBrakeActive
                    ? new Color(0.24f, 0.96f, 1f, 1f)
                    : (energy > 0.15f ? new Color(0.20f, 0.72f, 0.98f, 0.92f) : new Color(0.55f, 0.58f, 0.65f, 0.55f));
            }
            if (brakeLabel != null && brakeBg != null && (bPct != lastBrakePct || bState != lastBrakeActiveState))
            {
                lastBrakePct = bPct;
                lastBrakeActiveState = bState;
                brakeLabel.SetText(ball.IsBrakeActive ? "BRAKING\n{0}%" : "BRAKE\n{0}%", bPct);
                brakeBg.color = ball.IsBrakeActive
                    ? new Color(0.10f, 0.42f, 0.62f, 0.96f)
                    : (energy > 0.15f ? new Color(0.10f, 0.24f, 0.38f, 0.94f) : new Color(0.24f, 0.26f, 0.32f, 0.85f));
            }

            float ready = ball.HopReady01;
            bool isReady = ready >= 0.99f && !ball.IsHopping;
            int hPct = Mathf.RoundToInt(ready * 100f);
            int hState = ball.IsHopping ? 2 : (isReady ? 1 : 0);
            if (hopRadialRing != null)
            {
                hopRadialRing.fillAmount = ball.IsHopping ? 1f : ready;
                hopRadialRing.color = ball.IsHopping
                    ? new Color(0.24f, 0.96f, 0.62f, 1f)
                    : (isReady ? new Color(0.68f, 0.44f, 1f, 0.96f) : new Color(0.50f, 0.42f, 0.68f, 0.72f));
            }
            if (hopLabel != null && hopBg != null && (hPct != lastHopPct || hState != lastHopAirState))
            {
                lastHopPct = hPct;
                lastHopAirState = hState;
                if (ball.IsHopping) hopLabel.text = "AIR!";
                else if (isReady) hopLabel.text = "HOP\nREADY";
                else hopLabel.SetText("HOP\n{0}%", hPct);

                hopBg.color = isReady
                    ? new Color(0.32f, 0.18f, 0.56f, 0.96f)
                    : new Color(0.22f, 0.18f, 0.34f, 0.88f);
            }
        }

        public void UpdateControlsHint(GeometryMazeTiltInput tilt)
        {
            if (controlsHintText == null) return;
            int usingSensor = (tilt != null && tilt.IsUsingMobileSensor) ? 1 : 0;
            if (usingSensor == lastHudSensorHint) return;
            lastHudSensorHint = usingSensor;
            if (usingSensor == 1)
            {
                controlsHintText.gameObject.SetActive(false);
            }
            else
            {
                controlsHintText.gameObject.SetActive(true);
                controlsHintText.text = "DRAG OR WASD TO TILT  •  SPACE = BRAKE  •  SHIFT = HOP";
            }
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

        private void OnEnable()
        {
            GeometryMazeCosmetics.OnCosmeticsChanged -= ApplyHandednessLayout;
            GeometryMazeCosmetics.OnCosmeticsChanged += ApplyHandednessLayout;
            ApplyHandednessLayout();
        }

        private void OnDisable()
        {
            GeometryMazeCosmetics.OnCosmeticsChanged -= ApplyHandednessLayout;
        }

        public void ApplyHandednessLayout()
        {
            float flip = GeometryMazeCosmetics.LeftHandedHud ? -1f : 1f;
            if (brakeButton != null)
            {
                GeometryMazeUIKit.SetAnchorPos(brakeButton.transform, new Vector2(-346f * flip, 4f));
            }
            if (spiritLevelRing != null)
            {
                GeometryMazeUIKit.SetAnchorPos(spiritLevelRing, new Vector2(-126f * flip, 4f));
            }
            if (guideButton != null)
            {
                GeometryMazeUIKit.SetAnchorPos(guideButton.transform, new Vector2(114f * flip, 4f));
            }
            if (hopButton != null)
            {
                GeometryMazeUIKit.SetAnchorPos(hopButton.transform, new Vector2(346f * flip, 4f));
            }
        }

        private static void BindButton(Button btn, Action callback)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            if (callback != null) btn.onClick.AddListener(() => callback());
        }
    }
}
