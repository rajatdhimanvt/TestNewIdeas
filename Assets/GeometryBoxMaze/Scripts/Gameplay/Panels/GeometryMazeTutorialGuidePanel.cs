using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the 4-slide Interactive Onboarding Guide modal (`TutorialGuideOverlay`)
    /// with its own Inspector references, live compass roll sandbox, and Brake/Hop test playgrounds.
    /// </summary>
    public class GeometryMazeTutorialGuidePanel : MonoBehaviour
    {
        private const int SLIDE_COUNT = 4;

        [Header("Guide Card & Navigation")]
        [SerializeField] private Transform guideCard;
        [SerializeField] private TMP_Text stepCounterText;
        [SerializeField] private TMP_Text slideTitleText;
        [SerializeField] private Button skipBtn;
        [SerializeField] private Button prevBtn;
        [SerializeField] private Button nextBtn;
        [SerializeField] private TMP_Text nextBtnLabel;
        [SerializeField] private GameObject[] slideContainers = new GameObject[SLIDE_COUNT];
        [SerializeField] private Image[] stepDots = new Image[SLIDE_COUNT];

        [Header("Slide 1 Interactive Compass Refs")]
        [SerializeField] private RectTransform animatedPhoneIcon;
        [SerializeField] private RectTransform animatedOrbitMarble;
        [SerializeField] private RectTransform compassStageDragArea;
        [SerializeField] private RectTransform liveCompassBubble;
        [SerializeField] private RectTransform practiceTargetRing;
        [SerializeField] private Image practiceTargetImg;
        [SerializeField] private Image[] compassDirTicks = new Image[4];
        [SerializeField] private TMP_Text liveTiltReadoutText;
        [SerializeField] private Button slideTiltModeBtn;
        [SerializeField] private TMP_Text slideTiltModeLabel;
        [SerializeField] private Button slideRecenterBtn;

        [Header("Slide 2 Interactive Powers Refs")]
        [SerializeField] private RectTransform demoBrakeBall;
        [SerializeField] private RectTransform demoBrakeAura;
        [SerializeField] private Button testBrakeBtn;
        [SerializeField] private TMP_Text testBrakeStatusText;
        [SerializeField] private RectTransform demoHopBall;
        [SerializeField] private RectTransform demoHopRing;
        [SerializeField] private RectTransform demoChalkWall;
        [SerializeField] private Button testHopBtn;
        [SerializeField] private TMP_Text testHopStatusText;

        [Header("Slide 3 Animated Icons")]
        [SerializeField] private RectTransform slide3GoalIcon;
        [SerializeField] private RectTransform slide3PinIcon;

        private static readonly Vector2[] PracticeTargetOffsets =
        {
            new Vector2(44f, 28f),
            new Vector2(-46f, -26f),
            new Vector2(-38f, 38f),
            new Vector2(44f, -32f)
        };

        private GeometryMazeManager manager;
        private GeometryMazeTiltInput tiltInput;
        private TMP_FontAsset font;
        private GeometryMazeTutorial.TutorialSprites sprites;
        private Action onClosed;

        private int currentSlideIndex;
        private Vector2 practiceBallPos;
        private Vector2 practiceBallVel;
        private int practiceTargetIndex;
        private int practiceHitsCount;
        private bool isStageDragging;
        private Vector2 stageDragOrigin;
        private Vector2 stageManualTilt;

        private float slide2BrakeCycleX = -96f;
        private bool isTestingBrake;
        private bool isTestingHop;
        private float testHopProgress;
        private float chalkSmashFlashTimer;

        public bool IsOpen => gameObject.activeSelf;

        public void BuildInTarget(TMP_FontAsset sharedFont, GeometryMazeTutorial.TutorialSprites iconSprites)
        {
            sprites = GeometryMazeTutorial.EnsureFallbacks(iconSprites);
            font = sharedFont != null ? sharedFont : TMP_Settings.defaultFontAsset;

            ClearRuntimeRefs();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GeometryMazeUIKit.DestroyObjectCompat(transform.GetChild(i).gameObject);
            }

            RectTransform rootRt = GeometryMazeUIKit.GetOrAddComponent<RectTransform>(gameObject);
            GeometryMazeUIKit.StretchRect(rootRt, 0f, 0f, 0f, 0f);
            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: true);

            Image dim = GeometryMazeUIKit.GetOrAddComponent<Image>(gameObject);
            dim.sprite = null;
            dim.type = Image.Type.Simple;
            dim.color = new Color(0.05f, 0.08f, 0.15f, 0.74f);
            dim.raycastTarget = true;

            GameObject card = GeometryMazeUIKit.CreateCard(transform, "GuideCard", Vector2.zero, new Vector2(940f, 1390f), sprites.card9Slice, GeometryMazeUIKit.PaperIvory, raycastTarget: true);
            guideCard = card.transform;

            GeometryMazeUIKit.CreateText(card.transform, "BrandHeader", "GEOMETRY BOX  •  INTERACTIVE GUIDE", new Vector2(-115f, 632f), new Vector2(600f, 44f), 25f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Left, font);
            stepCounterText = GeometryMazeUIKit.CreateText(card.transform, "StepCounter", "STEP 1 / 4", new Vector2(212f, 632f), new Vector2(168f, 44f), 25f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Right, font);
            skipBtn = GeometryMazeUIKit.CreateButton(card.transform, "SkipBtn", "SKIP", new Vector2(374f, 630f), new Vector2(134f, 56f), sprites.pill9Slice, new Color(0.89f, 0.91f, 0.95f, 1f), GeometryMazeUIKit.InkDark, 24f, font, out _);

            slideTitleText = GeometryMazeUIKit.CreateText(card.transform, "SlideTitle", "1. COMPASS TILT & STEERING", new Vector2(0f, 566f), new Vector2(860f, 60f), 38f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);

            Image divTop = GeometryMazeUIKit.CreateImage(card.transform, "TopDiv", new Vector2(0f, 526f), new Vector2(850f, 3f), null, new Color(0.14f, 0.22f, 0.36f, 0.14f), false, false);
            divTop.preserveAspect = false;

            BuildSlide0CompassTilt(card.transform);
            BuildSlide1ActivePowers(card.transform);
            BuildSlide2GoalsAndPins(card.transform);
            BuildSlide3BoxGadgets(card.transform);

            for (int i = 0; i < SLIDE_COUNT; i++)
            {
                float dx = (i - 1.5f) * 68f;
                Image dot = GeometryMazeUIKit.CreateImage(card.transform, $"StepDot_{i}", new Vector2(dx, -526f), new Vector2(26f, 20f), sprites.pill9Slice, GeometryMazeUIKit.InkMuted, false, true);
                Button dotBtn = dot.gameObject.AddComponent<Button>();
                dotBtn.targetGraphic = dot;
                stepDots[i] = dot;
            }

            prevBtn = GeometryMazeUIKit.CreateButton(card.transform, "PrevBtn", "<  BACK", new Vector2(-250f, -606f), new Vector2(304f, 92f), sprites.pill9Slice, new Color(0.75f, 0.79f, 0.86f, 1f), GeometryMazeUIKit.InkDark, 29f, font, out _);
            nextBtn = GeometryMazeUIKit.CreateButton(card.transform, "NextBtn", "NEXT  >", new Vector2(174f, -606f), new Vector2(480f, 92f), sprites.pill9Slice, GeometryMazeUIKit.SkyAccent, Color.white, 32f, font, out nextBtnLabel);

            gameObject.SetActive(false);
        }

        public void Initialize(
            GeometryMazeManager mgr,
            GeometryMazeTiltInput input,
            TMP_FontAsset sharedFont,
            GeometryMazeTutorial.TutorialSprites iconSprites,
            Action onClosedCallback)
        {
            manager = mgr;
            tiltInput = input;
            sprites = GeometryMazeTutorial.EnsureFallbacks(iconSprites);
            font = sharedFont != null ? sharedFont : TMP_Settings.defaultFontAsset;
            onClosed = onClosedCallback;

            if (NeedsV2Upgrade())
            {
                BuildInTarget(font, sprites);
            }
            else
            {
                CacheMissingRefsFromHierarchy();
            }

            BindCallbacks();
            ApplyResponsiveLayout();
            gameObject.SetActive(false);
        }

        public void Open(bool openedFromMap)
        {
            ResetPracticeStates();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ShowSlide(0);
            GeometryMazeUIKit.PopOpenCard(guideCard);
        }

        public void Close()
        {
            HideImmediate();
            onClosed?.Invoke();
        }

        public void HideImmediate()
        {
            isStageDragging = false;
            isTestingBrake = false;
            gameObject.SetActive(false);
        }

        public void ApplyResponsiveLayout()
        {
            if (guideCard == null) guideCard = transform.Find("GuideCard");
            if (guideCard != null)
            {
                GeometryMazeUIKit.FitCardToViewport(guideCard, new Vector2(940f, 1390f), 1f);
            }
        }

        private void ClearRuntimeRefs()
        {
            guideCard = null;
            stepCounterText = null;
            slideTitleText = null;
            skipBtn = null;
            prevBtn = null;
            nextBtn = null;
            nextBtnLabel = null;
            slideContainers = new GameObject[SLIDE_COUNT];
            stepDots = new Image[SLIDE_COUNT];
            animatedPhoneIcon = null;
            animatedOrbitMarble = null;
            compassStageDragArea = null;
            liveCompassBubble = null;
            practiceTargetRing = null;
            practiceTargetImg = null;
            compassDirTicks = new Image[4];
            liveTiltReadoutText = null;
            slideTiltModeBtn = null;
            slideTiltModeLabel = null;
            slideRecenterBtn = null;
            demoBrakeBall = null;
            demoBrakeAura = null;
            testBrakeBtn = null;
            testBrakeStatusText = null;
            demoHopBall = null;
            demoHopRing = null;
            demoChalkWall = null;
            testHopBtn = null;
            testHopStatusText = null;
            slide3GoalIcon = null;
            slide3PinIcon = null;
        }

        private bool NeedsV2Upgrade()
        {
            if (transform.Find("GuideCard/Slide_0/CompassStage/BubbleAnchor/PracticeTargetRing") == null) return true;
            if (transform.Find("GuideCard/Slide_1/BrakeCard/TestBrakeBtn") == null) return true;
            return transform.Find("GuideCard") is RectTransform existingCardRt && existingCardRt.sizeDelta.x < 920f;
        }

        private void ResetPracticeStates()
        {
            practiceBallPos = Vector2.zero;
            practiceBallVel = Vector2.zero;
            practiceTargetIndex = 0;
            practiceHitsCount = 0;
            isStageDragging = false;
            stageManualTilt = Vector2.zero;

            if (practiceTargetRing != null) practiceTargetRing.anchoredPosition = PracticeTargetOffsets[0];
            if (liveCompassBubble != null) liveCompassBubble.anchoredPosition = Vector2.zero;

            slide2BrakeCycleX = -96f;
            isTestingBrake = false;
            isTestingHop = false;
            testHopProgress = 0f;
            chalkSmashFlashTimer = 0f;
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float t = Time.unscaledTime;

            if (currentSlideIndex == 0)
            {
                TickSlide0CompassDemo(t, dt);
            }
            else if (currentSlideIndex == 1)
            {
                TickSlide1PowersDemo(t, dt);
            }
            else if (currentSlideIndex == 2)
            {
                TickSlide2Pulse(t);
            }
        }

        private void TickSlide0CompassDemo(float t, float dt)
        {
            Vector2 sensorOrKey = tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero;
            Vector2 combinedTilt = isStageDragging && stageManualTilt.sqrMagnitude > 0.002f
                ? stageManualTilt
                : Vector2.ClampMagnitude(sensorOrKey, 1.15f);

            float baseRock = Mathf.Sin(t * 2.0f) * 16f;
            float liveLean = -combinedTilt.x * 20f;
            float phoneAngle = combinedTilt.sqrMagnitude > 0.02f ? liveLean : baseRock;

            if (animatedPhoneIcon != null)
            {
                animatedPhoneIcon.localRotation = Quaternion.Euler(0f, 0f, phoneAngle);
            }
            if (animatedOrbitMarble != null)
            {
                float orbitX = -Mathf.Sin(phoneAngle * Mathf.Deg2Rad) * 195f;
                orbitX = Mathf.Clamp(orbitX, -76f, 76f);
                animatedOrbitMarble.anchoredPosition = new Vector2(orbitX, -112f);
            }

            Color dimTick = new Color(0.42f, 0.65f, 0.88f, 0.35f);
            Color hotTick = GeometryMazeUIKit.GoldStar;
            if (compassDirTicks[0] != null) compassDirTicks[0].color = combinedTilt.x > 0.14f ? hotTick : dimTick;
            if (compassDirTicks[1] != null) compassDirTicks[1].color = combinedTilt.x < -0.14f ? hotTick : dimTick;
            if (compassDirTicks[2] != null) compassDirTicks[2].color = combinedTilt.y > 0.14f ? hotTick : dimTick;
            if (compassDirTicks[3] != null) compassDirTicks[3].color = combinedTilt.y < -0.14f ? hotTick : dimTick;

            practiceBallVel += combinedTilt * (420f * dt);
            practiceBallVel *= Mathf.Exp(-3.4f * dt);
            practiceBallPos += practiceBallVel * dt;

            const float rimRadius = 64f;
            if (practiceBallPos.magnitude > rimRadius)
            {
                Vector2 n = practiceBallPos.normalized;
                practiceBallPos = n * rimRadius;
                float vn = Vector2.Dot(practiceBallVel, n);
                if (vn > 0f) practiceBallVel -= 1.45f * vn * n;
            }

            if (liveCompassBubble != null) liveCompassBubble.anchoredPosition = practiceBallPos;

            if (practiceTargetRing != null)
            {
                float pulse = 1f + Mathf.Sin(t * 5.2f) * 0.10f;
                practiceTargetRing.localScale = Vector3.one * pulse;

                Vector2 targetPos = PracticeTargetOffsets[practiceTargetIndex % PracticeTargetOffsets.Length];
                if (Vector2.Distance(practiceBallPos, targetPos) <= 27f)
                {
                    practiceHitsCount++;
                    practiceTargetIndex = (practiceTargetIndex + 1) % PracticeTargetOffsets.Length;
                    practiceTargetRing.anchoredPosition = PracticeTargetOffsets[practiceTargetIndex];
                    GeometryMazeAudio.PlayPinPickup();
                    GeometryMazeHaptics.TriggerMediumImpact();
                }
            }

            if (liveTiltReadoutText != null)
            {
                if (practiceHitsCount > 0)
                {
                    liveTiltReadoutText.text = $"TARGET HIT x{practiceHitsCount}!  COMPASS READY  (TAP NEXT >)";
                    liveTiltReadoutText.color = GeometryMazeUIKit.EmeraldPlay;
                }
                else if (combinedTilt.sqrMagnitude > 0.03f)
                {
                    int pct = Mathf.Clamp(Mathf.RoundToInt(combinedTilt.magnitude * 100f), 1, 100);
                    liveTiltReadoutText.text = $"STEERING ({pct}%)  —  ROLL INTO THE GREEN TARGET!";
                    liveTiltReadoutText.color = GeometryMazeUIKit.GoldStar;
                }
                else
                {
                    liveTiltReadoutText.text = "DRAG STAGE, TILT PHONE, OR WASD  ->  HIT GREEN TARGET!";
                    liveTiltReadoutText.color = GeometryMazeUIKit.SkyAccent;
                }
            }
            RefreshSlideTiltModeLabel();
        }

        private void TickSlide1PowersDemo(float t, float dt)
        {
            bool spaceHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            bool braking = isTestingBrake || spaceHeld;

            if (demoBrakeBall != null)
            {
                if (!braking)
                {
                    slide2BrakeCycleX += 118f * dt;
                    if (slide2BrakeCycleX > 85f) slide2BrakeCycleX = -110f;
                }
                demoBrakeBall.anchoredPosition = new Vector2(slide2BrakeCycleX, -10f);
                if (demoBrakeAura != null)
                {
                    demoBrakeAura.gameObject.SetActive(braking || slide2BrakeCycleX > 15f);
                    demoBrakeAura.anchoredPosition = demoBrakeBall.anchoredPosition;
                    demoBrakeAura.localScale = Vector3.one * (1f + Mathf.Sin(t * 10f) * 0.09f);
                }
            }
            if (testBrakeStatusText != null)
            {
                testBrakeStatusText.text = braking ? "BRAKE LOCKED!" : "HOLD TO TEST BRAKE";
            }

            if ((Keyboard.current != null && (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame)) && !isTestingHop)
            {
                TriggerTestHop();
            }

            if (demoHopBall != null)
            {
                if (isTestingHop)
                {
                    testHopProgress += dt * 1.45f;
                    if (testHopProgress >= 1f)
                    {
                        isTestingHop = false;
                        testHopProgress = 0f;
                    }
                }
                float cycle = isTestingHop ? testHopProgress : Mathf.Repeat(t * 0.62f, 1f);
                float arc = Mathf.Sin(cycle * Mathf.PI);
                float x = Mathf.Lerp(-120f, 120f, cycle);
                float y = -10f + arc * 44f;
                demoHopBall.anchoredPosition = new Vector2(x, y);
                demoHopBall.localScale = Vector3.one * (1f + arc * 0.52f);

                if (demoHopRing != null)
                {
                    demoHopRing.anchoredPosition = new Vector2(x, -18f);
                    demoHopRing.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.35f, arc);
                }

                if (demoChalkWall != null)
                {
                    bool smashMoment = cycle > 0.60f && cycle < 0.88f;
                    if (smashMoment && chalkSmashFlashTimer <= 0f) chalkSmashFlashTimer = 0.25f;
                    chalkSmashFlashTimer = Mathf.Max(0f, chalkSmashFlashTimer - dt);
                    demoChalkWall.gameObject.SetActive(!smashMoment);
                }
            }
        }

        private void TickSlide2Pulse(float t)
        {
            if (slide3GoalIcon != null)
            {
                slide3GoalIcon.localScale = Vector3.one * (1f + Mathf.Sin(t * 3.4f) * 0.07f);
            }
            if (slide3PinIcon != null)
            {
                slide3PinIcon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.8f) * 10f);
            }
        }

        private void TriggerTestHop()
        {
            isTestingHop = true;
            testHopProgress = 0.02f;
            GeometryMazeAudio.PlayClick();
            GeometryMazeHaptics.TriggerLightImpact();
            if (testHopStatusText != null) testHopStatusText.text = "HOPPED & SMASHED!";
        }

        private void ShowSlide(int index)
        {
            currentSlideIndex = Mathf.Clamp(index, 0, SLIDE_COUNT - 1);

            for (int i = 0; i < SLIDE_COUNT; i++)
            {
                if (slideContainers[i] != null) slideContainers[i].SetActive(i == currentSlideIndex);
                if (stepDots[i] != null)
                {
                    RectTransform drt = stepDots[i].rectTransform;
                    drt.sizeDelta = i == currentSlideIndex ? new Vector2(72f, 20f) : new Vector2(26f, 20f);
                    stepDots[i].color = i == currentSlideIndex
                        ? GeometryMazeUIKit.EmeraldPlay
                        : (i < currentSlideIndex ? GeometryMazeUIKit.SkyAccent : new Color(0.75f, 0.78f, 0.84f, 1f));
                }
            }

            if (stepCounterText != null) stepCounterText.text = $"STEP {currentSlideIndex + 1} / {SLIDE_COUNT}";

            if (slideTitleText != null)
            {
                switch (currentSlideIndex)
                {
                    case 0: slideTitleText.text = "1. COMPASS TILT & STEERING"; break;
                    case 1: slideTitleText.text = "2. TEST HOLD BRAKE & HOP"; break;
                    case 2: slideTitleText.text = "3. GOALS, PINS & REVIVES"; break;
                    default: slideTitleText.text = "4. GEOMETRY BOX GADGETS"; break;
                }
            }

            if (prevBtn != null) prevBtn.gameObject.SetActive(currentSlideIndex > 0);

            if (nextBtn != null && nextBtnLabel != null)
            {
                bool last = currentSlideIndex >= SLIDE_COUNT - 1;
                nextBtnLabel.text = last ? "LET'S ROLL!" : "NEXT  >";
                Image nbg = nextBtn.GetComponent<Image>();
                if (nbg != null) nbg.color = last ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.SkyAccent;
            }

            ApplyResponsiveLayout();
            RefreshSlideTiltModeLabel();
        }

        private void RefreshSlideTiltModeLabel()
        {
            if (slideTiltModeLabel != null)
            {
                slideTiltModeLabel.text = $"MODE: {GeometryMazeCosmetics.GetTiltModeLabel(GeometryMazeCosmetics.TiltMode)}";
            }
        }

        private void BuildSlide0CompassTilt(Transform parent)
        {
            GameObject s0 = new GameObject("Slide_0");
            s0.transform.SetParent(parent, false);
            RectTransform rt = s0.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(860f, 1000f);
            slideContainers[0] = s0;

            GameObject stage = GeometryMazeUIKit.CreateCard(s0.transform, "CompassStage", new Vector2(0f, 260f), new Vector2(850f, 448f), sprites.card9Slice, new Color(0.08f, 0.14f, 0.24f, 1f), raycastTarget: true);
            compassStageDragArea = stage.GetComponent<RectTransform>();

            GeometryMazeUIKit.CreateText(stage.transform, "DemoTag", "TILT DEVICE", new Vector2(-205f, 178f), new Vector2(320f, 38f), 23f, new Color(0.56f, 0.80f, 0.98f, 1f), TextAlignmentOptions.Center, font);
            Image phoneImg = GeometryMazeUIKit.CreateImage(stage.transform, "AnimPhone", new Vector2(-205f, 40f), new Vector2(180f, 180f), sprites.phoneTilt, Color.white, true, false);
            animatedPhoneIcon = phoneImg.rectTransform;

            GeometryMazeUIKit.CreateImage(stage.transform, "OrbitTrack", new Vector2(-205f, -118f), new Vector2(226f, 56f), sprites.pill9Slice, new Color(0.16f, 0.28f, 0.42f, 0.9f), false, false);
            Image orbitBall = GeometryMazeUIKit.CreateImage(stage.transform, "AnimOrbitMarble", new Vector2(-205f, -118f), new Vector2(44f, 44f), sprites.chromeBall, Color.white, true, false);
            animatedOrbitMarble = orbitBall.rectTransform;

            GeometryMazeUIKit.CreateText(stage.transform, "LiveTag", "TRY IT LIVE (DRAG HERE)", new Vector2(205f, 178f), new Vector2(370f, 38f), 23f, GeometryMazeUIKit.GoldStar, TextAlignmentOptions.Center, font);
            GeometryMazeUIKit.CreateImage(stage.transform, "CompassRingBg", new Vector2(205f, 16f), new Vector2(234f, 234f), sprites.circleSoft, new Color(0.12f, 0.21f, 0.34f, 0.98f), true, false);
            GeometryMazeUIKit.CreateImage(stage.transform, "CompassRing", new Vector2(205f, 16f), new Vector2(214f, 214f), sprites.dottedRing, new Color(0.46f, 0.78f, 0.98f, 0.85f), true, false);

            compassDirTicks[0] = GeometryMazeUIKit.CreateImage(stage.transform, "TickR", new Vector2(336f, 16f), new Vector2(18f, 18f), sprites.circleSoft, Color.white, true, false);
            compassDirTicks[1] = GeometryMazeUIKit.CreateImage(stage.transform, "TickL", new Vector2(74f, 16f), new Vector2(18f, 18f), sprites.circleSoft, Color.white, true, false);
            compassDirTicks[2] = GeometryMazeUIKit.CreateImage(stage.transform, "TickU", new Vector2(205f, 144f), new Vector2(18f, 18f), sprites.circleSoft, Color.white, true, false);
            compassDirTicks[3] = GeometryMazeUIKit.CreateImage(stage.transform, "TickD", new Vector2(205f, -112f), new Vector2(18f, 18f), sprites.circleSoft, Color.white, true, false);

            GameObject bubbleAnchor = new GameObject("BubbleAnchor");
            bubbleAnchor.transform.SetParent(stage.transform, false);
            RectTransform baRt = bubbleAnchor.AddComponent<RectTransform>();
            baRt.anchoredPosition = new Vector2(205f, 16f);

            practiceTargetImg = GeometryMazeUIKit.CreateImage(bubbleAnchor.transform, "PracticeTargetRing", PracticeTargetOffsets[0], new Vector2(58f, 58f), sprites.dottedRing, GeometryMazeUIKit.EmeraldPlay, true, false);
            practiceTargetRing = practiceTargetImg.rectTransform;

            Image liveBub = GeometryMazeUIKit.CreateImage(bubbleAnchor.transform, "LiveCompassBubble", Vector2.zero, new Vector2(46f, 46f), sprites.chromeBall, new Color(0.32f, 0.96f, 0.76f, 1f), true, false);
            liveCompassBubble = liveBub.rectTransform;

            liveTiltReadoutText = GeometryMazeUIKit.CreateText(s0.transform, "LiveTiltReadout", "DRAG STAGE, TILT PHONE, OR WASD  ->  HIT GREEN TARGET!", new Vector2(0f, -8f), new Vector2(850f, 48f), 25f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Center, font);

            GameObject tip1 = GeometryMazeUIKit.CreateCard(s0.transform, "TipCard1", new Vector2(0f, -94f), new Vector2(850f, 96f), sprites.pill9Slice, GeometryMazeUIKit.PaperChip, false);
            GeometryMazeUIKit.CreateText(tip1.transform, "Txt", "MOBILE GYRO: Tilt phone like a real wooden maze box! Switch between\nGyro 3D, Hand-Held 45°, or Tabletop Flat anytime using the button below.", Vector2.zero, new Vector2(796f, 82f), 22f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);

            GameObject tip2 = GeometryMazeUIKit.CreateCard(s0.transform, "TipCard2", new Vector2(0f, -204f), new Vector2(850f, 90f), sprites.pill9Slice, new Color(0.88f, 0.94f, 0.99f, 1f), false);
            GeometryMazeUIKit.CreateText(tip2.transform, "Txt", "DRAG & KEYBOARD: Drag anywhere on screen (or use WASD / Arrow Keys)\nas an instant precision joystick — try rolling into the green target above!", Vector2.zero, new Vector2(796f, 76f), 22f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);

            slideTiltModeBtn = GeometryMazeUIKit.CreateButton(s0.transform, "SlideTiltModeBtn", "MODE: GYRO 3D ROTATE", new Vector2(-146f, -320f), new Vector2(528f, 86f), sprites.pill9Slice, GeometryMazeUIKit.SkyAccent, Color.white, 24f, font, out slideTiltModeLabel);
            slideRecenterBtn = GeometryMazeUIKit.CreateButton(s0.transform, "SlideRecenterBtn", "RE-CENTER", new Vector2(274f, -320f), new Vector2(282f, 86f), sprites.pill9Slice, GeometryMazeUIKit.EmeraldPlay, Color.white, 24f, font, out _);
        }

        private void BuildSlide1ActivePowers(Transform parent)
        {
            GameObject s1 = new GameObject("Slide_1");
            s1.transform.SetParent(parent, false);
            RectTransform rt = s1.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(860f, 1000f);
            slideContainers[1] = s1;

            GameObject brakeCard = GeometryMazeUIKit.CreateCard(s1.transform, "BrakeCard", new Vector2(0f, 236f), new Vector2(850f, 398f), sprites.card9Slice, GeometryMazeUIKit.PaperChip, false);
            GeometryMazeUIKit.CreateText(brakeCard.transform, "Title", "HOLD BRAKE   [ MAGNETIC LOCK • SPACE ]", new Vector2(0f, 154f), new Vector2(780f, 48f), 28f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Left, font);

            GameObject brakeDemoBox = GeometryMazeUIKit.CreateCard(brakeCard.transform, "DemoBox", new Vector2(0f, 46f), new Vector2(770f, 134f), sprites.pill9Slice, new Color(0.10f, 0.16f, 0.27f, 1f), false);
            GeometryMazeUIKit.CreateImage(brakeDemoBox.transform, "PitAhead", new Vector2(220f, -10f), new Vector2(78f, 78f), sprites.holePit, Color.white, true, false);
            Image auraImg = GeometryMazeUIKit.CreateImage(brakeDemoBox.transform, "BrakeAura", new Vector2(22f, -10f), new Vector2(82f, 82f), sprites.dottedRing, new Color(0.32f, 0.88f, 1f, 0.95f), true, false);
            demoBrakeAura = auraImg.rectTransform;
            Image bBall = GeometryMazeUIKit.CreateImage(brakeDemoBox.transform, "DemoBrakeBall", new Vector2(-40f, -10f), new Vector2(48f, 48f), sprites.chromeBall, Color.white, true, false);
            demoBrakeBall = bBall.rectTransform;

            GeometryMazeUIKit.CreateText(brakeCard.transform, "Desc", "Hold BRAKE before Pit Holes & sharp corners to freeze speed cleanly!", new Vector2(0f, -54f), new Vector2(780f, 52f), 23f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            testBrakeBtn = GeometryMazeUIKit.CreateButton(brakeCard.transform, "TestBrakeBtn", "HOLD TO TEST BRAKE", new Vector2(0f, -130f), new Vector2(500f, 74f), sprites.pill9Slice, new Color(0.14f, 0.56f, 0.88f, 1f), Color.white, 25f, font, out testBrakeStatusText);

            GameObject hopCard = GeometryMazeUIKit.CreateCard(s1.transform, "HopCard", new Vector2(0f, -190f), new Vector2(850f, 404f), sprites.card9Slice, new Color(0.92f, 0.91f, 0.99f, 1f), false);
            GeometryMazeUIKit.CreateText(hopCard.transform, "Title", "PRECISION HOP   [ LEAP & SMASH • SHIFT / E ]", new Vector2(0f, 158f), new Vector2(780f, 48f), 28f, new Color(0.42f, 0.26f, 0.84f, 1f), TextAlignmentOptions.Left, font);

            GameObject hopDemoBox = GeometryMazeUIKit.CreateCard(hopCard.transform, "DemoBox", new Vector2(0f, 48f), new Vector2(770f, 138f), sprites.pill9Slice, new Color(0.10f, 0.16f, 0.27f, 1f), false);
            GeometryMazeUIKit.CreateImage(hopDemoBox.transform, "PitMid", new Vector2(-30f, -16f), new Vector2(72f, 72f), sprites.holePit, Color.white, true, false);
            Image chalkImg = GeometryMazeUIKit.CreateImage(hopDemoBox.transform, "DemoChalkWall", new Vector2(125f, -6f), new Vector2(30f, 92f), sprites.breakableChalk, Color.white, false, false);
            demoChalkWall = chalkImg.rectTransform;
            Image hRing = GeometryMazeUIKit.CreateImage(hopDemoBox.transform, "HopShadowRing", new Vector2(-40f, -18f), new Vector2(46f, 46f), sprites.circleSoft, new Color(0f, 0f, 0f, 0.42f), true, false);
            demoHopRing = hRing.rectTransform;
            Image hBall = GeometryMazeUIKit.CreateImage(hopDemoBox.transform, "DemoHopBall", new Vector2(-40f, -10f), new Vector2(48f, 48f), sprites.chromeBall, Color.white, true, false);
            demoHopBall = hBall.rectTransform;

            GeometryMazeUIKit.CreateText(hopCard.transform, "Desc", "Tap HOP to leap cleanly over Pit Holes & Sticky Glue and smash Chalk Walls!", new Vector2(0f, -54f), new Vector2(780f, 52f), 23f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            testHopBtn = GeometryMazeUIKit.CreateButton(hopCard.transform, "TestHopBtn", "TAP TO TEST HOP", new Vector2(0f, -130f), new Vector2(500f, 74f), sprites.pill9Slice, new Color(0.54f, 0.34f, 0.90f, 1f), Color.white, 25f, font, out testHopStatusText);
        }

        private void BuildSlide2GoalsAndPins(Transform parent)
        {
            GameObject s2 = new GameObject("Slide_2");
            s2.transform.SetParent(parent, false);
            RectTransform rt = s2.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(860f, 1000f);
            slideContainers[2] = s2;

            Image goalIcon = CreateObjectiveRow(s2.transform, "RowGoal", 328f, sprites.goalPocket, new Color(0.86f, 0.96f, 0.89f, 1f),
                "CHECKERED POCKET  (COLOR-MATCH IN CH. III+)",
                "Roll gently into the pocket! Twin-Ball trays require both marbles (match BLUE->BLUE & GOLD->GOLD on Color-Match levels).");
            slide3GoalIcon = goalIcon != null ? goalIcon.rectTransform : null;

            Image pinIcon = CreateObjectiveRow(s2.transform, "RowPins", 122f, sprites.goldPin, new Color(0.99f, 0.95f, 0.82f, 1f),
                "GOLD PINS  (+10 COINS + 'ALL PINS!' BADGE)",
                "Every Gold Pin pays +10 Coins instantly! Grab EVERY pin in a tray for +25 Bonus Coins and the gold map Pin Badge.");
            slide3PinIcon = pinIcon != null ? pinIcon.rectTransform : null;

            CreateObjectiveRow(s2.transform, "RowHoles", -84f, sprites.holePit, new Color(0.99f, 0.90f, 0.90f, 1f),
                "PIT HOLES, CLOSE CALL (+15) & REVIVE SHIELDS",
                "Skimming Pit rims awards +15 CLOSE CALL coins! Carry Pit-Hole Shields to auto-rewind cleanly if you fall in.");

            CreateObjectiveRow(s2.transform, "RowStars", -290f, sprites.star, new Color(0.88f, 0.94f, 0.99f, 1f),
                "3-STAR MASTERY, CLEAN RUN & GHOSTS",
                "Finish quickly for 3 Stars to open Chapter Gift Chests, and avoid wall slams for CLEAN RUN coins!");
        }

        private Image CreateObjectiveRow(Transform parent, string name, float py, Sprite iconSpr, Color bgTint, string title, string desc)
        {
            GameObject card = GeometryMazeUIKit.CreateCard(parent, name, new Vector2(0f, py), new Vector2(850f, 184f), sprites.card9Slice, bgTint, false);
            GeometryMazeUIKit.CreateImage(card.transform, "IconBg", new Vector2(-334f, 0f), new Vector2(118f, 118f), sprites.circleSoft, new Color(0.11f, 0.17f, 0.28f, 0.92f), true, false);
            Image icon = GeometryMazeUIKit.CreateImage(card.transform, "Icon", new Vector2(-334f, 0f), new Vector2(86f, 86f), iconSpr, Color.white, true, false);
            GeometryMazeUIKit.CreateText(card.transform, "Title", title, new Vector2(68f, 48f), new Vector2(616f, 44f), 26f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            GeometryMazeUIKit.CreateText(card.transform, "Desc", desc, new Vector2(68f, -26f), new Vector2(616f, 100f), 22f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Left, font);
            return icon;
        }

        private void BuildSlide3BoxGadgets(Transform parent)
        {
            GameObject s3 = new GameObject("Slide_3");
            s3.transform.SetParent(parent, false);
            RectTransform rt = s3.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(860f, 1000f);
            slideContainers[3] = s3;

            GeometryMazeUIKit.CreateText(s3.transform, "Sub", "Every gadget across Chapters I – IV, Daily Maze & Endless Streak:", new Vector2(0f, 428f), new Vector2(840f, 46f), 25f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font);

            CreateGadgetMiniCard(s3.transform, -216f, 306f, sprites.setSquare, new Color(0.95f, 0.65f, 0.14f, 1f), "SWITCH & GATE", "Touch glowing pad -> slides open barrier.");
            CreateGadgetMiniCard(s3.transform, 216f, 306f, sprites.eraser, GeometryMazeUIKit.CoralSpin, "ERASER BUMPER", "Rubber pad launches marble at rebound speed.");

            CreateGadgetMiniCard(s3.transform, -216f, 134f, sprites.pill9Slice, GeometryMazeUIKit.EmeraldPlay, "NITRO & GLUE", "Green strip = boost | Amber Glue = slows roll.");
            CreateGadgetMiniCard(s3.transform, 216f, 134f, sprites.magnet, GeometryMazeUIKit.CoralSpin, "MAGNET & PENDULUM", "Compass swings & magnets deflect marbles.");

            CreateGadgetMiniCard(s3.transform, -216f, -38f, sprites.dottedRing, new Color(0.56f, 0.30f, 0.94f, 1f), "INK PORTALS", "Spiral warps your marble straight to its twin.");
            CreateGadgetMiniCard(s3.transform, 216f, -38f, sprites.breakableChalk, Color.white, "CHALK WALLS", "Hit fast or HOP through to shatter chalk!");

            CreateGadgetMiniCard(s3.transform, -216f, -210f, sprites.protractor, GeometryMazeUIKit.GoldStar, "SPINNING DIVIDERS", "Rotating arms — brake & slip past gaps.");
            CreateGadgetMiniCard(s3.transform, 216f, -210f, sprites.oneWayGate, Color.white, "ONE-WAY VALVES", "Pass WITH the chevrons — blocks reverse entry!");

            GameObject bottomTip = GeometryMazeUIKit.CreateCard(s3.transform, "BottomComboTip", new Vector2(0f, -356f), new Vector2(850f, 102f), sprites.pill9Slice, new Color(0.86f, 0.96f, 0.89f, 1f), false);
            GeometryMazeUIKit.CreateText(bottomTip.transform, "Txt", "ELASTIC SLINGSHOTS  •  DAILY GHOST REPLAY  •  WORKSHOP 3D SKINS\nReopen this manual anytime via '?' on the Map or Pause -> HOW TO PLAY!", Vector2.zero, new Vector2(806f, 84f), 22f, new Color(0.08f, 0.34f, 0.20f, 1f), TextAlignmentOptions.Center, font);
        }

        private void CreateGadgetMiniCard(Transform parent, float px, float py, Sprite iconSpr, Color iconTint, string title, string desc)
        {
            GameObject tile = GeometryMazeUIKit.CreateCard(parent, "Gadget_" + title, new Vector2(px, py), new Vector2(418f, 154f), sprites.pill9Slice, GeometryMazeUIKit.PaperChip, false);
            GeometryMazeUIKit.CreateImage(tile.transform, "BadgeBg", new Vector2(-142f, 0f), new Vector2(86f, 86f), sprites.circleSoft, new Color(0.11f, 0.18f, 0.30f, 0.92f), true, false);
            GeometryMazeUIKit.CreateImage(tile.transform, "Icon", new Vector2(-142f, 0f), new Vector2(66f, 66f), iconSpr, iconTint, true, false);
            GeometryMazeUIKit.CreateText(tile.transform, "Title", title, new Vector2(48f, 38f), new Vector2(272f, 40f), 22f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            GeometryMazeUIKit.CreateText(tile.transform, "Desc", desc, new Vector2(48f, -22f), new Vector2(272f, 76f), 19f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Left, font);
        }

        private void CacheMissingRefsFromHierarchy()
        {
            Transform card = transform.Find("GuideCard");
            guideCard = card;
            if (card == null) return;

            if (stepCounterText == null) stepCounterText = card.Find("StepCounter")?.GetComponent<TMP_Text>();
            if (slideTitleText == null) slideTitleText = card.Find("SlideTitle")?.GetComponent<TMP_Text>();
            if (skipBtn == null) skipBtn = card.Find("SkipBtn")?.GetComponent<Button>();
            if (prevBtn == null) prevBtn = card.Find("PrevBtn")?.GetComponent<Button>();
            if (nextBtn == null) nextBtn = card.Find("NextBtn")?.GetComponent<Button>();
            if (nextBtnLabel == null && nextBtn != null) nextBtnLabel = nextBtn.GetComponentInChildren<TMP_Text>(true);

            for (int i = 0; i < SLIDE_COUNT; i++)
            {
                if (slideContainers[i] == null) slideContainers[i] = card.Find($"Slide_{i}")?.gameObject;
                if (stepDots[i] == null) stepDots[i] = card.Find($"StepDot_{i}")?.GetComponent<Image>();
            }

            Transform s0 = slideContainers[0] != null ? slideContainers[0].transform : null;
            if (s0 != null)
            {
                if (compassStageDragArea == null) compassStageDragArea = s0.Find("CompassStage") as RectTransform;
                if (animatedPhoneIcon == null) animatedPhoneIcon = s0.Find("CompassStage/AnimPhone") as RectTransform;
                if (animatedOrbitMarble == null) animatedOrbitMarble = s0.Find("CompassStage/AnimOrbitMarble") as RectTransform;
                if (liveCompassBubble == null) liveCompassBubble = s0.Find("CompassStage/BubbleAnchor/LiveCompassBubble") as RectTransform;
                if (practiceTargetRing == null) practiceTargetRing = s0.Find("CompassStage/BubbleAnchor/PracticeTargetRing") as RectTransform;
                if (practiceTargetImg == null && practiceTargetRing != null) practiceTargetImg = practiceTargetRing.GetComponent<Image>();
                if (compassDirTicks[0] == null) compassDirTicks[0] = s0.Find("CompassStage/TickR")?.GetComponent<Image>();
                if (compassDirTicks[1] == null) compassDirTicks[1] = s0.Find("CompassStage/TickL")?.GetComponent<Image>();
                if (compassDirTicks[2] == null) compassDirTicks[2] = s0.Find("CompassStage/TickU")?.GetComponent<Image>();
                if (compassDirTicks[3] == null) compassDirTicks[3] = s0.Find("CompassStage/TickD")?.GetComponent<Image>();
                if (liveTiltReadoutText == null) liveTiltReadoutText = s0.Find("LiveTiltReadout")?.GetComponent<TMP_Text>();
                if (slideTiltModeBtn == null) slideTiltModeBtn = s0.Find("SlideTiltModeBtn")?.GetComponent<Button>();
                if (slideTiltModeLabel == null && slideTiltModeBtn != null) slideTiltModeLabel = slideTiltModeBtn.GetComponentInChildren<TMP_Text>(true);
                if (slideRecenterBtn == null) slideRecenterBtn = s0.Find("SlideRecenterBtn")?.GetComponent<Button>();
            }

            Transform s1 = slideContainers[1] != null ? slideContainers[1].transform : null;
            if (s1 != null)
            {
                if (demoBrakeBall == null) demoBrakeBall = s1.Find("BrakeCard/DemoBox/DemoBrakeBall") as RectTransform;
                if (demoBrakeAura == null) demoBrakeAura = s1.Find("BrakeCard/DemoBox/BrakeAura") as RectTransform;
                if (testBrakeBtn == null) testBrakeBtn = s1.Find("BrakeCard/TestBrakeBtn")?.GetComponent<Button>();
                if (testBrakeStatusText == null && testBrakeBtn != null) testBrakeStatusText = testBrakeBtn.GetComponentInChildren<TMP_Text>(true);

                if (demoHopBall == null) demoHopBall = s1.Find("HopCard/DemoBox/DemoHopBall") as RectTransform;
                if (demoHopRing == null) demoHopRing = s1.Find("HopCard/DemoBox/HopShadowRing") as RectTransform;
                if (demoChalkWall == null) demoChalkWall = s1.Find("HopCard/DemoBox/DemoChalkWall") as RectTransform;
                if (testHopBtn == null) testHopBtn = s1.Find("HopCard/TestHopBtn")?.GetComponent<Button>();
                if (testHopStatusText == null && testHopBtn != null) testHopStatusText = testHopBtn.GetComponentInChildren<TMP_Text>(true);
            }

            Transform s2 = slideContainers[2] != null ? slideContainers[2].transform : null;
            if (s2 != null)
            {
                if (slide3GoalIcon == null) slide3GoalIcon = s2.Find("RowGoal/Icon") as RectTransform;
                if (slide3PinIcon == null) slide3PinIcon = s2.Find("RowPins/Icon") as RectTransform;
            }
        }

        private void BindCallbacks()
        {
            if (skipBtn != null)
            {
                skipBtn.onClick.RemoveAllListeners();
                skipBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); Close(); });
            }
            if (prevBtn != null)
            {
                prevBtn.onClick.RemoveAllListeners();
                prevBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); ShowSlide(currentSlideIndex - 1); });
            }
            if (nextBtn != null)
            {
                nextBtn.onClick.RemoveAllListeners();
                nextBtn.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    if (currentSlideIndex >= SLIDE_COUNT - 1)
                    {
                        GeometryMazeAudio.PlayGoalWin();
                        Close();
                    }
                    else
                    {
                        ShowSlide(currentSlideIndex + 1);
                    }
                });
            }

            for (int i = 0; i < SLIDE_COUNT; i++)
            {
                if (stepDots[i] == null) continue;
                Button dotBtn = GeometryMazeUIKit.GetOrAddComponent<Button>(stepDots[i].gameObject);
                int slideIdx = i;
                dotBtn.onClick.RemoveAllListeners();
                dotBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); ShowSlide(slideIdx); });
            }

            if (slideTiltModeBtn != null)
            {
                slideTiltModeBtn.onClick.RemoveAllListeners();
                slideTiltModeBtn.onClick.AddListener(() =>
                {
                    manager?.CycleTiltControlMode();
                    if (manager == null)
                    {
                        int next = ((int)GeometryMazeCosmetics.TiltMode + 1) % 3;
                        GeometryMazeCosmetics.TiltMode = (GeometryMazeTiltControlMode)next;
                        GeometryMazeAudio.PlayCalibrate();
                    }
                    RefreshSlideTiltModeLabel();
                });
            }

            if (slideRecenterBtn != null)
            {
                slideRecenterBtn.onClick.RemoveAllListeners();
                slideRecenterBtn.onClick.AddListener(() =>
                {
                    if (manager != null) manager.CalibrateTilt();
                    else if (tiltInput != null)
                    {
                        tiltInput.CalibrateNeutral();
                        GeometryMazeAudio.PlayCalibrate();
                    }
                    practiceBallPos = Vector2.zero;
                    practiceBallVel = Vector2.zero;
                    GeometryMazeHaptics.TriggerLightImpact();
                });
            }

            if (compassStageDragArea != null && Application.isPlaying)
            {
                EventTrigger stageTrig = GeometryMazeUIKit.GetOrAddComponent<EventTrigger>(compassStageDragArea.gameObject);
                stageTrig.triggers.Clear();

                var pDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                pDown.callback.AddListener(data =>
                {
                    if (data is PointerEventData ped)
                    {
                        isStageDragging = true;
                        stageDragOrigin = ped.position;
                        stageManualTilt = Vector2.zero;
                    }
                });
                stageTrig.triggers.Add(pDown);

                var pDrag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
                pDrag.callback.AddListener(data =>
                {
                    if (data is PointerEventData ped && isStageDragging)
                    {
                        stageManualTilt = Vector2.ClampMagnitude((ped.position - stageDragOrigin) / 95f, 1.15f);
                    }
                });
                stageTrig.triggers.Add(pDrag);

                var pUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                pUp.callback.AddListener(_ => { isStageDragging = false; stageManualTilt = Vector2.zero; });
                stageTrig.triggers.Add(pUp);
            }

            if (testBrakeBtn != null && Application.isPlaying)
            {
                EventTrigger brakeTrig = GeometryMazeUIKit.GetOrAddComponent<EventTrigger>(testBrakeBtn.gameObject);
                brakeTrig.triggers.Clear();

                var bDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                bDown.callback.AddListener(_ =>
                {
                    isTestingBrake = true;
                    GeometryMazeAudio.PlayClick();
                    GeometryMazeHaptics.TriggerLightImpact();
                });
                brakeTrig.triggers.Add(bDown);

                var bUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                bUp.callback.AddListener(_ => isTestingBrake = false);
                brakeTrig.triggers.Add(bUp);

                var bExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                bExit.callback.AddListener(_ => isTestingBrake = false);
                brakeTrig.triggers.Add(bExit);
            }

            if (testHopBtn != null)
            {
                testHopBtn.onClick.RemoveAllListeners();
                testHopBtn.onClick.AddListener(TriggerTestHop);
            }
        }
    }
}
