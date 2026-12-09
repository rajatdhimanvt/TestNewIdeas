using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Coordinates onboarding &amp; tutorial overlays:
    /// - Delegates the 4-slide interactive guide to <see cref="GeometryMazeTutorialGuidePanel"/>
    /// - Delegates non-blocking contextual mechanic banners to <see cref="GeometryMazeHintBannerPanel"/>
    /// - Runs runtime dark spotlight cutout overlays for Level 0 Tilt Check and Twin-Ball intro.
    /// </summary>
    public class GeometryMazeTutorial : MonoBehaviour
    {
        public struct TutorialSprites
        {
            public Sprite card9Slice;
            public Sprite pill9Slice;
            public Sprite circleSoft;
            public Sprite dottedRing;
            public Sprite chromeBall;
            public Sprite star;
            public Sprite eraser;
            public Sprite magnet;
            public Sprite protractor;
            public Sprite setSquare;
            public Sprite phoneTilt;
            public Sprite handPointer;
            public Sprite breakableChalk;
            public Sprite oneWayGate;
            public Sprite goalPocket;
            public Sprite holePit;
            public Sprite goldPin;
        }

        private const string PREF_ONBOARDING_DONE = "GeometryMaze_OnboardingDone_v2";
        private const string PREF_TILT_CHECK_DONE = "GeometryMaze_TiltCheckDone_v1";
        private const string PREF_TWIN_SPOTLIGHT_DONE = "GeometryMaze_TwinSpotlightDone_v1";
        private const string PREF_HINT_PREFIX = "GeometryMaze_HintSeen_";

        [Header("Dedicated Panel Scripts")]
        [SerializeField] private GeometryMazeTutorialGuidePanel guidePanel;
        [SerializeField] private GeometryMazeHintBannerPanel hintBannerPanel;

        [Header("Spotlight Cutout Shader")]
        [SerializeField] private Shader spotlightMaskShader;

        // Black-Screen Live Tilt Detection Overlay (Level 0 New-User Flow)
        private GameObject tiltCheckOverlayRoot;
        private CanvasGroup tiltCheckCanvasGroup;
        private Image tiltCheckDimImg;
        private Material tiltCheckDimMat;
        private RectTransform tiltCheckCardRt;
        private RectTransform tiltCheckBallRingRt;
        private RectTransform tiltCheckPhoneRt;
        private RectTransform tiltCheckRadarBubble;
        private readonly Image[] tiltCheckDirTicks = new Image[4];
        private RectTransform tiltCheckProgressFill;
        private TMP_Text tiltCheckStatusText;
        private float tiltCheckProgress;
        private bool isTiltCheckCompleting;
        private bool isTiltCheckDragging;
        private Vector2 tiltCheckDragOrigin;
        private Vector2 tiltCheckManualDrag;

        // Black-Screen Twin-Ball Spotlight Cutout Overlay (with Hand Pointer)
        private GameObject twinSpotlightRoot;
        private CanvasGroup twinSpotlightCanvasGroup;
        private Image twinDimImg;
        private Material twinDimMat;
        private RectTransform twinCardRt;
        private TMP_Text twinTitleText;
        private TMP_Text twinBodyText;
        private Button twinGotItBtn;
        private Button twinBackdropBtn;
        private readonly RectTransform[] twinHoleRings = new RectTransform[4];
        private readonly Image[] twinHoleRingImgs = new Image[4];
        private RectTransform twinHandRt;
        private TMP_Text twinHandBadgeText;
        private float twinSpotlightOpenTime;
        private bool isTwinDismissing;

        private static readonly int PropScreenAspect = Shader.PropertyToID("_ScreenAspect");
        private static readonly int PropHole0 = Shader.PropertyToID("_Hole0");
        private static readonly int PropHole1 = Shader.PropertyToID("_Hole1");
        private static readonly int PropHole2 = Shader.PropertyToID("_Hole2");
        private static readonly int PropHole3 = Shader.PropertyToID("_Hole3");

        private GeometryMazeManager manager;
        private GeometryMazeTiltInput tiltInput;
        private TMP_FontAsset font;
        private TutorialSprites sprites;

        private bool openedFromMapContext;
        private bool guidePausedGameplay;
        private GeometryMazeLevelData pendingLevelForHint;
        private Coroutine tiltFadeCoroutine;

        public GeometryMazeTutorialGuidePanel GuidePanel => guidePanel;
        public GeometryMazeHintBannerPanel HintBannerPanel => hintBannerPanel;

        public bool IsGuideOpen => (guidePanel != null && guidePanel.IsOpen)
                                   || (tiltCheckOverlayRoot != null && tiltCheckOverlayRoot.activeSelf)
                                   || (twinSpotlightRoot != null && twinSpotlightRoot.activeSelf);

        public static bool HasCompletedOnboarding() => PlayerPrefs.GetInt(PREF_ONBOARDING_DONE, 0) == 1;

        public static void MarkOnboardingCompleted()
        {
            PlayerPrefs.SetInt(PREF_ONBOARDING_DONE, 1);
            PlayerPrefs.Save();
        }

        public static bool HasCompletedTiltCheck() => PlayerPrefs.GetInt(PREF_TILT_CHECK_DONE, 0) == 1;

        public static void MarkTiltCheckCompleted()
        {
            PlayerPrefs.SetInt(PREF_TILT_CHECK_DONE, 1);
            PlayerPrefs.Save();
        }

        public static bool HasCompletedTwinBallSpotlight() => PlayerPrefs.GetInt(PREF_TWIN_SPOTLIGHT_DONE, 0) == 1;

        public static void MarkTwinBallSpotlightCompleted()
        {
            PlayerPrefs.SetInt(PREF_TWIN_SPOTLIGHT_DONE, 1);
            PlayerPrefs.Save();
        }

        public static TutorialSprites EnsureFallbacks(TutorialSprites s)
        {
            if (s.pill9Slice == null) s.pill9Slice = GeometryMazeRuntimeSprites.GetPillSprite();
            if (s.card9Slice == null) s.card9Slice = s.pill9Slice;
            if (s.circleSoft == null) s.circleSoft = GeometryMazeRuntimeSprites.GetCircleSprite();
            if (s.dottedRing == null) s.dottedRing = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            if (s.chromeBall == null) s.chromeBall = s.circleSoft;
            if (s.star == null) s.star = s.circleSoft;
            if (s.eraser == null) s.eraser = s.pill9Slice;
            if (s.magnet == null) s.magnet = s.circleSoft;
            if (s.protractor == null) s.protractor = GeometryMazeRuntimeSprites.GetSetSquareSprite();
            if (s.setSquare == null) s.setSquare = GeometryMazeRuntimeSprites.GetSetSquareSprite();
            if (s.phoneTilt == null) s.phoneTilt = GeometryMazeRuntimeSprites.GetPhoneTiltSprite();
            if (s.handPointer == null) s.handPointer = GeometryMazeRuntimeSprites.GetHandPointerSprite();
            if (s.breakableChalk == null) s.breakableChalk = GeometryMazeRuntimeSprites.GetBreakableChalkSprite();
            if (s.oneWayGate == null) s.oneWayGate = GeometryMazeRuntimeSprites.GetOneWayGateSprite();
            if (s.goalPocket == null) s.goalPocket = s.dottedRing;
            if (s.holePit == null) s.holePit = s.circleSoft;
            if (s.goldPin == null) s.goldPin = s.circleSoft;
            return s;
        }

        public void SetPanelReferences(GeometryMazeTutorialGuidePanel guide, GeometryMazeHintBannerPanel hint)
        {
            if (guide != null) guidePanel = guide;
            if (hint != null) hintBannerPanel = hint;
        }

        public void BuildForEditorScene(Transform canvasRoot, TMP_FontAsset sharedFont, TutorialSprites iconSprites)
        {
            if (canvasRoot == null) return;
            sprites = EnsureFallbacks(iconSprites);
            font = sharedFont != null ? sharedFont : TMP_Settings.defaultFontAsset;

            guidePanel = EnsureOrCreatePanel<GeometryMazeTutorialGuidePanel>(canvasRoot, "TutorialGuideOverlay", guidePanel);
            guidePanel.BuildInTarget(font, sprites);

            hintBannerPanel = EnsureOrCreatePanel<GeometryMazeHintBannerPanel>(canvasRoot, "MechanicHintBanner", hintBannerPanel);
            hintBannerPanel.BuildInTarget(font, sprites);
        }

        public void Initialize(
            Transform canvasRoot,
            GeometryMazeManager mgr,
            GeometryMazeTiltInput input,
            TMP_FontAsset sharedFont,
            TutorialSprites iconSprites,
            GeometryMazeTutorialGuidePanel guide = null,
            GeometryMazeHintBannerPanel hint = null)
        {
            manager = mgr;
            tiltInput = input;
            sprites = EnsureFallbacks(iconSprites);
            font = sharedFont != null ? sharedFont : TMP_Settings.defaultFontAsset;

            if (guide != null) guidePanel = guide;
            if (hint != null) hintBannerPanel = hint;

            Transform searchRoot = canvasRoot != null ? canvasRoot : transform;
            guidePanel = EnsureOrCreatePanel(searchRoot, "TutorialGuideOverlay", guidePanel);
            hintBannerPanel = EnsureOrCreatePanel(searchRoot, "MechanicHintBanner", hintBannerPanel);

            guidePanel.Initialize(mgr, input, font, sprites, HandleGuideClosed);
            hintBannerPanel.Initialize(font, sprites, () => IsGuideOpen);

            ApplyResponsiveLayout();
            if (tiltCheckOverlayRoot != null) tiltCheckOverlayRoot.SetActive(false);
            if (twinSpotlightRoot != null) twinSpotlightRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (tiltCheckDimMat != null)
            {
                Destroy(tiltCheckDimMat);
                tiltCheckDimMat = null;
            }
            if (twinDimMat != null)
            {
                Destroy(twinDimMat);
                twinDimMat = null;
            }
        }

        public void ApplyResponsiveLayout()
        {
            guidePanel?.ApplyResponsiveLayout();
            if (tiltCheckCardRt != null)
            {
                GeometryMazeUIKit.FitCardToViewport(tiltCheckCardRt, new Vector2(890f, 570f), 1f);
            }
            if (twinCardRt != null)
            {
                GeometryMazeUIKit.FitCardToViewport(twinCardRt, new Vector2(910f, 340f), 1f);
            }
            hintBannerPanel?.PositionBanner();
        }

        public void OpenFullOnboardingGuide(bool openedFromMap)
        {
            if (guidePanel == null) return;
            openedFromMapContext = openedFromMap;

            if (!openedFromMap && manager != null)
            {
                manager.SetGameplayPausedForTutorial(true);
                guidePausedGameplay = true;
            }
            else
            {
                guidePausedGameplay = false;
            }

            hintBannerPanel?.HideImmediate();
            guidePanel.Open(openedFromMap);
        }

        public void CloseGuide()
        {
            if (guidePanel != null && guidePanel.IsOpen)
            {
                guidePanel.Close();
            }
            else
            {
                HandleGuideClosed();
            }
        }

        public void OnLevelStarted(GeometryMazeLevelData levelData)
        {
            hintBannerPanel?.HideImmediate();
            HideTiltCheckImmediate();
            HideTwinSpotlightImmediate();
            if (levelData == null) return;

            if (!HasCompletedOnboarding())
            {
                pendingLevelForHint = levelData;
                OpenFullOnboardingGuide(openedFromMap: false);
                return;
            }

            if (levelData.levelNumber == 0 && !HasCompletedTiltCheck())
            {
                OpenTiltCheckOverlay();
                return;
            }

            if (levelData.hasSecondBall && !HasCompletedTwinBallSpotlight())
            {
                OpenTwinBallSpotlightOverlay(levelData);
                return;
            }

            TryShowContextualHint(levelData);
        }

        public void HideAllForMenu()
        {
            hintBannerPanel?.HideImmediate();
            HideTiltCheckImmediate();
            HideTwinSpotlightImmediate();
            guidePanel?.HideImmediate();

            if (guidePausedGameplay && manager != null)
            {
                guidePausedGameplay = false;
                manager.SetGameplayPausedForTutorial(false);
            }
        }

        public void DismissContextualHint()
        {
            hintBannerPanel?.Dismiss();
        }

        private void HandleGuideClosed()
        {
            MarkOnboardingCompleted();

            GeometryMazeLevelData nextLvl = !openedFromMapContext ? pendingLevelForHint : null;
            pendingLevelForHint = null;

            bool handsOffToSpotlight = nextLvl != null
                && ((nextLvl.levelNumber == 0 && !HasCompletedTiltCheck())
                    || (nextLvl.hasSecondBall && !HasCompletedTwinBallSpotlight()));

            if (guidePausedGameplay && manager != null && !handsOffToSpotlight)
            {
                guidePausedGameplay = false;
                manager.SetGameplayPausedForTutorial(false);
            }
            else if (handsOffToSpotlight)
            {
                guidePausedGameplay = false;
            }

            if (nextLvl == null) return;

            if (nextLvl.levelNumber == 0 && !HasCompletedTiltCheck())
            {
                OpenTiltCheckOverlay();
                return;
            }

            if (nextLvl.hasSecondBall && !HasCompletedTwinBallSpotlight())
            {
                OpenTwinBallSpotlightOverlay(nextLvl);
                return;
            }

            if (nextLvl.levelNumber == 0)
            {
                ShowDirectBanner(
                    "PRACTICE TRAY — WARM UP!",
                    "Collect the 2 Gold Pins and roll gently into the Checkered Pocket!",
                    GeometryMazeUIKit.EmeraldPlay,
                    5.2f);
            }
            else if (nextLvl.levelNumber == 1)
            {
                ShowDirectBanner(
                    "LEVEL 1 READY — ROLL TO FINISH!",
                    "Tilt gently to reach the Checkered Pocket & collect Gold Pins (+10 Coins each)!",
                    GeometryMazeUIKit.EmeraldPlay,
                    5.5f);
            }
            else
            {
                TryShowContextualHint(nextLvl);
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float t = Time.unscaledTime;

            if (tiltCheckOverlayRoot != null && tiltCheckOverlayRoot.activeInHierarchy)
            {
                TickTiltCheckOverlay(t, dt);
            }

            if (twinSpotlightRoot != null && twinSpotlightRoot.activeInHierarchy)
            {
                TickTwinSpotlightOverlay(t);
            }
        }

        private void TryShowContextualHint(GeometryMazeLevelData lvl)
        {
            if (hintBannerPanel == null || lvl == null) return;
            if (!ResolveFirstUnseenMechanicHint(lvl, out string prefKey, out string title, out string body, out Color accent))
            {
                return;
            }

            PlayerPrefs.SetInt(PREF_HINT_PREFIX + prefKey, 1);
            PlayerPrefs.Save();
            ShowDirectBanner(title, body, accent, 6.8f);
        }

        private void ShowDirectBanner(string title, string body, Color accent, float autoHideSeconds)
        {
            hintBannerPanel?.ShowHint(title, body, accent, autoHideSeconds, () => IsGuideOpen);
        }

        private static T EnsureOrCreatePanel<T>(Transform parent, string childName, T current) where T : Component
        {
            if (current != null) return current;
            Transform existing = parent != null ? parent.Find(childName) : null;
            GameObject go = existing != null ? existing.gameObject : GeometryMazeUIKit.CreateFullScreenPanel(parent, childName);
            return GeometryMazeUIKit.GetOrAddComponent<T>(go);
        }

        private static bool ResolveFirstUnseenMechanicHint(
            GeometryMazeLevelData lvl,
            out string key,
            out string title,
            out string body,
            out Color accent)
        {
            if (lvl.hasSecondBall && lvl.requireColorMatchedGoals && NotSeen("color_match"))
            {
                key = "color_match";
                title = "TIP: COLOR-MATCHED POCKETS";
                body = "Roll the BLUE marble into the BLUE pocket, and the GOLD marble into GOLD!";
                accent = GeometryMazeUIKit.SkyAccent;
                return true;
            }
            if (lvl.portalPairs != null && lvl.portalPairs.Count > 0 && NotSeen("portal"))
            {
                key = "portal";
                title = "NEW GADGET: INK PORTALS";
                body = "Roll into a spiral portal to warp instantly to its matching ink twin!";
                accent = new Color(0.56f, 0.30f, 0.94f, 1f);
                return true;
            }
            if (lvl.breakableWalls != null && lvl.breakableWalls.Count > 0 && NotSeen("chalk_wall"))
            {
                key = "chalk_wall";
                title = "NEW GADGET: CHALK BREAKABLE WALL";
                body = "Build speed or press HOP right as you hit the cracked chalk barrier to smash through!";
                accent = GeometryMazeUIKit.AmberSwitch;
                return true;
            }
            if (lvl.rotatingBridges != null && lvl.rotatingBridges.Count > 0 && NotSeen("rot_bridge"))
            {
                key = "rot_bridge";
                title = "NEW GADGET: ROTATING DIVIDER";
                body = "Time your roll through the spinning protractor arms or Hold Brake while waiting!";
                accent = GeometryMazeUIKit.CoralSpin;
                return true;
            }
            if (lvl.oneWayGates != null && lvl.oneWayGates.Count > 0 && NotSeen("oneway"))
            {
                key = "oneway";
                title = "NEW GADGET: ONE-WAY VALVE GATE";
                body = "You can roll cleanly WITH the chevrons, but reverse entry stays locked!";
                accent = GeometryMazeUIKit.EmeraldPlay;
                return true;
            }
            if (lvl.slingshots != null && lvl.slingshots.Count > 0 && NotSeen("slingshot"))
            {
                key = "slingshot";
                title = "NEW GADGET: ELASTIC SLINGSHOT";
                body = "Hit the glowing launch band to rocket across gaps and clear Pit Holes!";
                accent = GeometryMazeUIKit.CoralSpin;
                return true;
            }
            if (lvl.hasSecondBall && NotSeen("twin_ball"))
            {
                key = "twin_ball";
                title = "NEW CHALLENGE: TWIN MARBLES";
                body = "Both marbles tilt together — pocket one gently, then steer the second to finish!";
                accent = GeometryMazeUIKit.GoldStar;
                return true;
            }
            if (lvl.switchGates != null && lvl.switchGates.Count > 0 && NotSeen("switch_gate"))
            {
                key = "switch_gate";
                title = "NEW GADGET: SWITCH & BARRIER GATE";
                body = "Roll over the glowing Switch Pad to slide open the matching Gate!";
                accent = GeometryMazeUIKit.AmberSwitch;
                return true;
            }
            if (lvl.magnets != null && lvl.magnets.Count > 0 && NotSeen("magnet"))
            {
                key = "magnet";
                title = "HAZARD: HORSESHOE MAGNET";
                body = "Watch the magnetic pull! Hold Brake or counteract with steady opposite tilt.";
                accent = GeometryMazeUIKit.CoralSpin;
                return true;
            }
            if (lvl.pendulums != null && lvl.pendulums.Count > 0 && NotSeen("pendulum"))
            {
                key = "pendulum";
                title = "HAZARD: SWINGING COMPASS ARM";
                body = "Wait with HOLD BRAKE, then zip cleanly past the compass pendulum!";
                accent = GeometryMazeUIKit.SkyAccent;
                return true;
            }
            if (lvl.surfaceZones != null && lvl.surfaceZones.Count > 0 && NotSeen("surface"))
            {
                key = "surface";
                title = "SURFACE ZONES: NITRO & GLUE";
                body = "Green Nitro arrows boost speed; Sticky Glue slows your roll — HOP over Glue!";
                accent = GeometryMazeUIKit.EmeraldPlay;
                return true;
            }
            if (lvl.eraserBumpers != null && lvl.eraserBumpers.Count > 0 && NotSeen("eraser"))
            {
                key = "eraser";
                title = "GADGET: PINK ERASER BUMPER";
                body = "Rubber erasers bounce your marble sharply — bank off them like pinball pads!";
                accent = GeometryMazeUIKit.CoralSpin;
                return true;
            }
            if (lvl.timeTrialLimit > 0.1f && NotSeen("time_trial"))
            {
                key = "time_trial";
                title = "TIME TRIAL RUSH";
                body = "Beat the countdown clock! Grab Speed Strips and Hop over obstacles for faster lines.";
                accent = GeometryMazeUIKit.CoralSpin;
                return true;
            }
            if (lvl.bonusPins != null && lvl.bonusPins.Count > 0 && NotSeen("gold_pins"))
            {
                key = "gold_pins";
                title = "GOLD PINS = +10 COINS EACH";
                body = "Collect ALL Gold Pins in a tray for +25 bonus coins & a Map Pin Badge!";
                accent = GeometryMazeUIKit.GoldStar;
                return true;
            }

            key = string.Empty;
            title = string.Empty;
            body = string.Empty;
            accent = Color.white;
            return false;
        }

        private static bool NotSeen(string key)
        {
            return PlayerPrefs.GetInt(PREF_HINT_PREFIX + key, 0) == 0;
        }

        private Shader ResolveSpotlightShader()
        {
            if (spotlightMaskShader != null) return spotlightMaskShader;
            spotlightMaskShader = GeometryMazeCosmetics.LoadShader("GeometryBoxMaze/Shaders/GeometryMaze_SpotlightMask", "GeometryBoxMaze/SpotlightMask");
            return spotlightMaskShader;
        }

        private static Vector4 ProjectWorldHole(Camera cam, Vector3 worldPos, float worldRadius, float feather)
        {
            if (cam == null) return new Vector4(0.5f, 0.5f, 0.08f, feather);
            Vector3 vp = cam.WorldToViewportPoint(worldPos);
            Vector3 vpEdge = cam.WorldToViewportPoint(worldPos + Vector3.up * worldRadius);
            float radV = Mathf.Clamp(Mathf.Abs(vpEdge.y - vp.y), 0.038f, 0.14f);
            return new Vector4(vp.x, vp.y, radV, feather);
        }

        private static void PlaceUiAtWorldPoint(Camera cam, RectTransform overlayRt, RectTransform targetRt, Vector3 worldPos)
        {
            if (cam == null || overlayRt == null || targetRt == null) return;
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayRt, screenPos, null, out Vector2 localPt))
            {
                targetRt.anchoredPosition = localPt;
            }
        }

        // =========================================================================
        // 1. NEW USER LEVEL-0 BLACK-SCREEN "TILT YOUR MOBILE!" LIVE CHECK OVERLAY
        // =========================================================================

        private void EnsureTiltCheckOverlayBuilt()
        {
            if (tiltCheckOverlayRoot != null) return;
            Transform parent = transform;

            tiltCheckOverlayRoot = GeometryMazeUIKit.CreateFullScreenPanel(parent, "TiltCheckSpotlightOverlay");
            GeometryMazeUIKit.EnsureSubCanvas(tiltCheckOverlayRoot, needsRaycaster: true, overrideSorting: true, sortingOrder: 70);
            tiltCheckCanvasGroup = tiltCheckOverlayRoot.AddComponent<CanvasGroup>();

            tiltCheckDimImg = tiltCheckOverlayRoot.AddComponent<Image>();
            tiltCheckDimImg.sprite = null;
            tiltCheckDimImg.raycastTarget = true;
            Shader sh = ResolveSpotlightShader();
            if (sh != null)
            {
                tiltCheckDimMat = new Material(sh) { name = "TiltCheckSpotlightMat" };
                tiltCheckDimMat.SetColor("_Color", new Color(0.02f, 0.04f, 0.08f, 0.74f));
                tiltCheckDimMat.SetVector(PropHole1, Vector4.zero);
                tiltCheckDimMat.SetVector(PropHole2, Vector4.zero);
                tiltCheckDimMat.SetVector(PropHole3, Vector4.zero);
                tiltCheckDimImg.material = tiltCheckDimMat;
                tiltCheckDimImg.color = Color.white;
            }
            else
            {
                tiltCheckDimImg.color = new Color(0.02f, 0.04f, 0.08f, 0.74f);
            }

            EventTrigger dimTrig = tiltCheckOverlayRoot.AddComponent<EventTrigger>();
            var pDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pDown.callback.AddListener(d =>
            {
                if (d is PointerEventData ped)
                {
                    isTiltCheckDragging = true;
                    tiltCheckDragOrigin = ped.position;
                    tiltCheckManualDrag = Vector2.zero;
                }
            });
            dimTrig.triggers.Add(pDown);

            var pDrag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
            pDrag.callback.AddListener(d =>
            {
                if (d is PointerEventData ped && isTiltCheckDragging)
                {
                    tiltCheckManualDrag = Vector2.ClampMagnitude((ped.position - tiltCheckDragOrigin) / 90f, 1.15f);
                }
            });
            dimTrig.triggers.Add(pDrag);

            var pUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            pUp.callback.AddListener(_ =>
            {
                isTiltCheckDragging = false;
                tiltCheckManualDrag = Vector2.zero;
            });
            dimTrig.triggers.Add(pUp);

            Image ringImg = GeometryMazeUIKit.CreateImage(tiltCheckOverlayRoot.transform, "MarbleSpotlightRing", Vector2.zero, new Vector2(146f, 146f), sprites.dottedRing, GeometryMazeUIKit.SkyAccent, true, false);
            tiltCheckBallRingRt = ringImg.rectTransform;

            GameObject card = GeometryMazeUIKit.CreateCard(tiltCheckOverlayRoot.transform, "TiltCheckCard", new Vector2(0f, 180f), new Vector2(890f, 570f), sprites.card9Slice, GeometryMazeUIKit.PaperIvory, raycastTarget: true);
            tiltCheckCardRt = card.GetComponent<RectTransform>();

            GameObject pill = GeometryMazeUIKit.CreateCard(card.transform, "StepTag", new Vector2(0f, 236f), new Vector2(390f, 44f), sprites.pill9Slice, GeometryMazeUIKit.SkyAccent, false);
            GeometryMazeUIKit.CreateText(pill.transform, "Txt", "QUICK MOTION CHECK", Vector2.zero, new Vector2(366f, 36f), 22f, Color.white, TextAlignmentOptions.Center, font);

            GeometryMazeUIKit.CreateText(card.transform, "Title", "TILT YOUR MOBILE!", new Vector2(0f, 168f), new Vector2(820f, 62f), 45f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);
            GeometryMazeUIKit.CreateText(card.transform, "Sub", "Gently tilt phone in any direction to move the marble\n(or Drag / WASD on desktop)", new Vector2(0f, 102f), new Vector2(800f, 62f), 23f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font);

            GameObject stage = GeometryMazeUIKit.CreateCard(card.transform, "TiltRadarBox", new Vector2(0f, -40f), new Vector2(810f, 198f), sprites.pill9Slice, new Color(0.08f, 0.14f, 0.24f, 1f), false);

            Image phoneIcon = GeometryMazeUIKit.CreateImage(stage.transform, "TiltPhone", new Vector2(-225f, 12f), new Vector2(124f, 124f), sprites.phoneTilt, Color.white, true, false);
            tiltCheckPhoneRt = phoneIcon.rectTransform;
            GeometryMazeUIKit.CreateText(stage.transform, "MovePrompt", "TILT LEFT / RIGHT\nOR UP / DOWN", new Vector2(-225f, -68f), new Vector2(250f, 46f), 17f, new Color(0.65f, 0.86f, 1f), TextAlignmentOptions.Center, font);

            GeometryMazeUIKit.CreateImage(stage.transform, "RadarRingBg", new Vector2(130f, 0f), new Vector2(152f, 152f), sprites.circleSoft, new Color(0.14f, 0.24f, 0.38f, 1f), true, false);
            GeometryMazeUIKit.CreateImage(stage.transform, "RadarRing", new Vector2(130f, 0f), new Vector2(140f, 140f), sprites.dottedRing, new Color(0.45f, 0.80f, 1f, 0.85f), true, false);
            GeometryMazeUIKit.CreateImage(stage.transform, "RadarCenter", new Vector2(130f, 0f), new Vector2(18f, 18f), sprites.circleSoft, new Color(1f, 1f, 1f, 0.35f), true, false);

            tiltCheckDirTicks[0] = GeometryMazeUIKit.CreateImage(stage.transform, "DirR", new Vector2(218f, 0f), new Vector2(18f, 18f), sprites.circleSoft, Color.white, true, false);
            tiltCheckDirTicks[1] = GeometryMazeUIKit.CreateImage(stage.transform, "DirL", new Vector2(42f, 0f), new Vector2(18f, 18f), sprites.circleSoft, Color.white, true, false);
            tiltCheckDirTicks[2] = GeometryMazeUIKit.CreateImage(stage.transform, "DirU", new Vector2(130f, 84f), new Vector2(18f, 18f), sprites.circleSoft, Color.white, true, false);
            tiltCheckDirTicks[3] = GeometryMazeUIKit.CreateImage(stage.transform, "DirD", new Vector2(130f, -84f), new Vector2(18f, 18f), sprites.circleSoft, Color.white, true, false);

            Image bubble = GeometryMazeUIKit.CreateImage(stage.transform, "RadarBubble", new Vector2(130f, 0f), new Vector2(38f, 38f), sprites.chromeBall, new Color(0.32f, 0.96f, 0.76f, 1f), true, false);
            tiltCheckRadarBubble = bubble.rectTransform;

            GameObject pBg = GeometryMazeUIKit.CreateCard(card.transform, "ProgressTrack", new Vector2(0f, -172f), new Vector2(720f, 28f), sprites.pill9Slice, new Color(0.84f, 0.87f, 0.92f, 1f), false);
            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(pBg.transform, false);
            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.sprite = sprites.pill9Slice;
            GeometryMazeUIKit.ConfigureSlicedImage(fillImg, sprites.pill9Slice, new Vector2(720f, 28f));
            fillImg.color = GeometryMazeUIKit.EmeraldPlay;
            fillImg.raycastTarget = false;
            tiltCheckProgressFill = fillImg.rectTransform;
            tiltCheckProgressFill.anchorMin = new Vector2(0f, 0f);
            tiltCheckProgressFill.anchorMax = new Vector2(0f, 1f);
            tiltCheckProgressFill.pivot = new Vector2(0f, 0.5f);
            tiltCheckProgressFill.offsetMin = Vector2.zero;
            tiltCheckProgressFill.offsetMax = Vector2.zero;

            tiltCheckStatusText = GeometryMazeUIKit.CreateText(card.transform, "StatusTxt", "WAITING FOR TILT MOVEMENT... (0%)", new Vector2(0f, -226f), new Vector2(810f, 48f), 25f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Center, font);

            tiltCheckOverlayRoot.SetActive(false);
        }

        private void OpenTiltCheckOverlay()
        {
            EnsureTiltCheckOverlayBuilt();
            if (tiltCheckOverlayRoot == null) return;

            hintBannerPanel?.HideImmediate();
            manager?.SetGameplayPausedForTutorial(true);

            tiltCheckProgress = 0f;
            isTiltCheckCompleting = false;
            isTiltCheckDragging = false;
            tiltCheckManualDrag = Vector2.zero;

            if (tiltCheckCanvasGroup != null)
            {
                tiltCheckCanvasGroup.DOKill();
                tiltCheckCanvasGroup.alpha = 1f;
            }
            if (tiltCheckProgressFill != null) tiltCheckProgressFill.anchorMax = new Vector2(0f, 1f);
            if (tiltCheckStatusText != null)
            {
                tiltCheckStatusText.text = "WAITING FOR TILT MOVEMENT... (0%)";
                tiltCheckStatusText.color = GeometryMazeUIKit.SkyAccent;
            }

            Vector3 ballPos = manager != null && manager.ActivePrimaryBall != null
                ? manager.ActivePrimaryBall.transform.position
                : new Vector3(-2.2f, -3.9f, 0f);
            Camera cam = Camera.main;
            Vector3 vp = cam != null ? cam.WorldToViewportPoint(ballPos) : new Vector3(0.35f, 0.28f, 10f);
            if (tiltCheckCardRt != null)
            {
                GeometryMazeUIKit.GetRootCanvasSize(tiltCheckOverlayRoot.transform, out Vector2 cSize);
                GeometryMazeUIKit.GetSafeAreaInsets(tiltCheckOverlayRoot.transform, out _, out float botIn, out _, out float topIn);
                float halfH = cSize.y * 0.5f;
                float fit = GeometryMazeUIKit.ComputeFitScale(tiltCheckCardRt, new Vector2(890f, 570f), 1f);
                float cardHalfH = 285f * fit;
                float topPos = Mathf.Min(halfH - topIn - cardHalfH - 28f, cSize.y * 0.16f);
                float botPos = -Mathf.Min(halfH - botIn - cardHalfH - 28f, cSize.y * 0.16f);
                tiltCheckCardRt.anchoredPosition = vp.y < 0.48f ? new Vector2(0f, topPos) : new Vector2(0f, botPos);
            }

            ApplyResponsiveLayout();
            tiltCheckOverlayRoot.SetActive(true);
            tiltCheckOverlayRoot.transform.SetAsLastSibling();
            TickTiltCheckOverlay(Time.unscaledTime, 0f);
            if (tiltCheckCardRt != null) GeometryMazeUIKit.PopOpenCard(tiltCheckCardRt);
        }

        private void TickTiltCheckOverlay(float t, float dt)
        {
            Camera cam = Camera.main;
            Vector3 ballWorld = manager != null && manager.ActivePrimaryBall != null
                ? manager.ActivePrimaryBall.transform.position
                : new Vector3(-2.2f, -3.9f, 0f);

            if (tiltCheckDimMat != null)
            {
                float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 0.5625f;
                tiltCheckDimMat.SetFloat(PropScreenAspect, aspect);
                tiltCheckDimMat.SetVector(PropHole0, ProjectWorldHole(cam, ballWorld, 0.72f, 0.022f));
            }
            if (tiltCheckOverlayRoot.transform is RectTransform rootRt && tiltCheckBallRingRt != null)
            {
                PlaceUiAtWorldPoint(cam, rootRt, tiltCheckBallRingRt, ballWorld);
                float pulse = 1f + Mathf.Sin(t * 4.5f) * 0.09f;
                tiltCheckBallRingRt.localScale = Vector3.one * pulse;
                tiltCheckBallRingRt.Rotate(0f, 0f, -40f * dt);
            }

            Vector2 sensorOrKey = tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero;
            Vector2 combined = isTiltCheckDragging && tiltCheckManualDrag.sqrMagnitude > 0.002f
                ? tiltCheckManualDrag
                : Vector2.ClampMagnitude(sensorOrKey, 1.15f);

            if (tiltCheckPhoneRt != null)
            {
                float rock = combined.sqrMagnitude > 0.02f ? (-combined.x * 22f) : Mathf.Sin(t * 2.4f) * 16f;
                tiltCheckPhoneRt.localRotation = Quaternion.Euler(0f, 0f, rock);
            }
            if (tiltCheckRadarBubble != null)
            {
                Vector2 targetRadarPos = new Vector2(130f, 0f) + Vector2.ClampMagnitude(combined, 1f) * 52f;
                tiltCheckRadarBubble.anchoredPosition = Vector2.Lerp(tiltCheckRadarBubble.anchoredPosition, targetRadarPos, 1f - Mathf.Exp(-14f * Mathf.Max(0.001f, dt)));
            }

            Color dimTick = new Color(0.42f, 0.65f, 0.88f, 0.35f);
            Color hotTick = GeometryMazeUIKit.GoldStar;
            if (tiltCheckDirTicks[0] != null) tiltCheckDirTicks[0].color = combined.x > 0.12f ? hotTick : dimTick;
            if (tiltCheckDirTicks[1] != null) tiltCheckDirTicks[1].color = combined.x < -0.12f ? hotTick : dimTick;
            if (tiltCheckDirTicks[2] != null) tiltCheckDirTicks[2].color = combined.y > 0.12f ? hotTick : dimTick;
            if (tiltCheckDirTicks[3] != null) tiltCheckDirTicks[3].color = combined.y < -0.12f ? hotTick : dimTick;

            if (isTiltCheckCompleting) return;

            bool isMoving = combined.magnitude > 0.10f || (tiltInput != null && tiltInput.LastGyroRate.magnitude > 0.38f);
            if (isMoving)
            {
                tiltCheckProgress = Mathf.Clamp01(tiltCheckProgress + dt * 1.45f);
            }
            else if (tiltCheckProgress > 0f)
            {
                tiltCheckProgress = Mathf.Max(0f, tiltCheckProgress - dt * 0.25f);
            }

            if (tiltCheckProgressFill != null) tiltCheckProgressFill.anchorMax = new Vector2(tiltCheckProgress, 1f);

            int pct = Mathf.Clamp(Mathf.RoundToInt(tiltCheckProgress * 100f), 0, 100);
            if (tiltCheckProgress >= 1f)
            {
                isTiltCheckCompleting = true;
                MarkTiltCheckCompleted();
                GeometryMazeAudio.PlayGoalWin();
                GeometryMazeHaptics.TriggerSuccess();
                if (tiltCheckStatusText != null)
                {
                    tiltCheckStatusText.text = "MOVEMENT DETECTED! ROLL TO POCKET!";
                    tiltCheckStatusText.color = GeometryMazeUIKit.EmeraldPlay;
                }
                if (tiltFadeCoroutine != null) StopCoroutine(tiltFadeCoroutine);
                tiltFadeCoroutine = StartCoroutine(AutoFadeOutTiltCheckRoutine());
            }
            else if (isMoving && tiltCheckStatusText != null)
            {
                tiltCheckStatusText.text = $"MOVING DETECTED! KEEP TILTING... ({pct}%)";
                tiltCheckStatusText.color = GeometryMazeUIKit.GoldStar;
            }
            else if (tiltCheckStatusText != null)
            {
                tiltCheckStatusText.text = pct > 0
                    ? $"KEEP STEERING TO UNLOCK... ({pct}%)"
                    : "WAITING FOR TILT MOVEMENT... (0%)";
                tiltCheckStatusText.color = GeometryMazeUIKit.SkyAccent;
            }
        }

        private IEnumerator AutoFadeOutTiltCheckRoutine()
        {
            yield return new WaitForSecondsRealtime(0.42f);
            if (tiltCheckCanvasGroup != null)
            {
                tiltCheckCanvasGroup.DOKill();
                tiltCheckCanvasGroup.DOFade(0f, 0.36f).SetUpdate(true);
            }
            yield return new WaitForSecondsRealtime(0.36f);
            if (tiltCheckOverlayRoot != null) tiltCheckOverlayRoot.SetActive(false);
            tiltFadeCoroutine = null;
            isTiltCheckCompleting = false;
            isTiltCheckDragging = false;
            manager?.SetGameplayPausedForTutorial(false, recenterOnResume: false);
            ShowDirectBanner(
                "PRACTICE TRAY — ROLL TO FINISH!",
                "Grab the 2 Gold Pins and roll smoothly into the Checkered Pocket!",
                GeometryMazeUIKit.EmeraldPlay,
                5.0f);
        }

        private void HideTiltCheckImmediate()
        {
            if (tiltFadeCoroutine != null)
            {
                StopCoroutine(tiltFadeCoroutine);
                tiltFadeCoroutine = null;
            }
            isTiltCheckCompleting = false;
            isTiltCheckDragging = false;
            if (tiltCheckCanvasGroup != null) tiltCheckCanvasGroup.DOKill();
            if (tiltCheckOverlayRoot != null) tiltCheckOverlayRoot.SetActive(false);
        }

        // =========================================================================
        // 2. TWIN-BALL BLACK-SCREEN SPOTLIGHT OVERLAY WITH HOLES & ANIMATED HAND
        // =========================================================================

        private void EnsureTwinSpotlightBuilt()
        {
            if (twinSpotlightRoot != null) return;
            Transform parent = transform;

            twinSpotlightRoot = GeometryMazeUIKit.CreateFullScreenPanel(parent, "TwinBallSpotlightOverlay");
            GeometryMazeUIKit.EnsureSubCanvas(twinSpotlightRoot, needsRaycaster: true, overrideSorting: true, sortingOrder: 70);
            twinSpotlightCanvasGroup = twinSpotlightRoot.AddComponent<CanvasGroup>();

            twinDimImg = twinSpotlightRoot.AddComponent<Image>();
            twinDimImg.sprite = null;
            twinDimImg.raycastTarget = true;
            Shader sh = ResolveSpotlightShader();
            if (sh != null)
            {
                twinDimMat = new Material(sh) { name = "TwinSpotlightMat" };
                twinDimMat.SetColor("_Color", new Color(0.02f, 0.04f, 0.08f, 0.78f));
                twinDimImg.material = twinDimMat;
                twinDimImg.color = Color.white;
            }
            else
            {
                twinDimImg.color = new Color(0.02f, 0.04f, 0.08f, 0.78f);
            }

            twinBackdropBtn = twinSpotlightRoot.AddComponent<Button>();
            twinBackdropBtn.transition = Selectable.Transition.None;
            twinBackdropBtn.onClick.AddListener(() =>
            {
                if (Time.unscaledTime - twinSpotlightOpenTime > 0.55f)
                {
                    DismissTwinBallSpotlight();
                }
            });

            Color[] ringColors =
            {
                GeometryMazeUIKit.SkyAccent,
                GeometryMazeUIKit.GoldStar,
                GeometryMazeUIKit.EmeraldPlay,
                GeometryMazeUIKit.AmberSwitch
            };

            for (int i = 0; i < 4; i++)
            {
                float sz = i < 2 ? 128f : 148f;
                Image r = GeometryMazeUIKit.CreateImage(twinSpotlightRoot.transform, $"SpotlightRing_{i}", Vector2.zero, new Vector2(sz, sz), sprites.dottedRing, ringColors[i], true, false);
                twinHoleRings[i] = r.rectTransform;
                twinHoleRingImgs[i] = r;
            }

            GameObject handObj = new GameObject("SpotlightHandPointer");
            handObj.transform.SetParent(twinSpotlightRoot.transform, false);
            Image handImg = handObj.AddComponent<Image>();
            handImg.sprite = sprites.handPointer;
            handImg.preserveAspect = true;
            handImg.raycastTarget = false;
            twinHandRt = handImg.rectTransform;
            twinHandRt.sizeDelta = new Vector2(124f, 124f);

            GameObject handBadge = GeometryMazeUIKit.CreateCard(handObj.transform, "Badge", new Vector2(24f, -72f), new Vector2(236f, 42f), sprites.pill9Slice, GeometryMazeUIKit.FloatHudDark, false);
            twinHandBadgeText = GeometryMazeUIKit.CreateText(handBadge.transform, "Txt", "GUIDE TO HOLE", Vector2.zero, new Vector2(216f, 34f), 18f, Color.white, TextAlignmentOptions.Center, font);

            GameObject card = GeometryMazeUIKit.CreateCard(twinSpotlightRoot.transform, "TwinCalloutCard", new Vector2(0f, -520f), new Vector2(910f, 340f), sprites.card9Slice, GeometryMazeUIKit.PaperIvory, raycastTarget: true);
            twinCardRt = card.GetComponent<RectTransform>();

            twinTitleText = GeometryMazeUIKit.CreateText(card.transform, "Title", "TWIN MARBLES — ROLL BOTH!", new Vector2(0f, 108f), new Vector2(840f, 54f), 37f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);
            twinBodyText = GeometryMazeUIKit.CreateText(card.transform, "Body", "Both marbles roll at once! Pocket one marble safely, then steer the second marble into the remaining hole.", new Vector2(0f, 20f), new Vector2(820f, 94f), 25f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font);
            twinGotItBtn = GeometryMazeUIKit.CreateButton(card.transform, "GotItBtn", "GOT IT! LET'S ROLL", new Vector2(0f, -98f), new Vector2(480f, 86f), sprites.pill9Slice, GeometryMazeUIKit.EmeraldPlay, Color.white, 30f, font, out _);
            twinGotItBtn.onClick.AddListener(DismissTwinBallSpotlight);

            twinSpotlightRoot.SetActive(false);
        }

        private void OpenTwinBallSpotlightOverlay(GeometryMazeLevelData levelData)
        {
            EnsureTwinSpotlightBuilt();
            if (twinSpotlightRoot == null) return;

            hintBannerPanel?.HideImmediate();
            manager?.SetGameplayPausedForTutorial(true);
            isTwinDismissing = false;
            twinSpotlightOpenTime = Time.unscaledTime;

            if (twinSpotlightCanvasGroup != null)
            {
                twinSpotlightCanvasGroup.DOKill();
                twinSpotlightCanvasGroup.alpha = 1f;
            }

            bool colorMatch = levelData != null && levelData.requireColorMatchedGoals;
            if (twinTitleText != null)
            {
                twinTitleText.text = colorMatch ? "COLOR-MATCH TWIN MARBLES!" : "TWIN MARBLES — ROLL BOTH!";
            }
            if (twinBodyText != null)
            {
                twinBodyText.text = colorMatch
                    ? "Both balls move together!\nRoll BLUE Marble -> Blue Hole & GOLD Marble -> Gold Hole!"
                    : "Both marbles roll together!\nPocket one ball safely, then roll the second ball into the other hole.";
            }

            float avgVpY = ComputeTwinSpotlightAverageViewportY();
            if (twinCardRt != null)
            {
                GeometryMazeUIKit.GetRootCanvasSize(twinSpotlightRoot.transform, out Vector2 cSize);
                GeometryMazeUIKit.GetSafeAreaInsets(twinSpotlightRoot.transform, out _, out float botIn, out _, out float topIn);
                float halfH = cSize.y * 0.5f;
                float fit = GeometryMazeUIKit.ComputeFitScale(twinCardRt, new Vector2(910f, 340f), 1f);
                float cardHalfH = 170f * fit;
                float topPos = Mathf.Min(halfH - topIn - cardHalfH - 36f, cSize.y * 0.26f);
                float botPos = -Mathf.Min(halfH - botIn - cardHalfH - 36f, cSize.y * 0.27f);
                twinCardRt.anchoredPosition = avgVpY < 0.50f ? new Vector2(0f, topPos) : new Vector2(0f, botPos);
            }

            ApplyResponsiveLayout();
            twinSpotlightRoot.SetActive(true);
            twinSpotlightRoot.transform.SetAsLastSibling();
            TickTwinSpotlightOverlay(Time.unscaledTime);
            if (twinCardRt != null) GeometryMazeUIKit.PopOpenCard(twinCardRt);
        }

        private float ComputeTwinSpotlightAverageViewportY()
        {
            Camera cam = Camera.main;
            if (cam == null || manager == null) return 0.55f;
            float sum = 0f;
            int cnt = 0;
            var balls = manager.ActiveBalls;
            if (balls != null)
            {
                for (int i = 0; i < balls.Count && i < 2; i++)
                {
                    if (balls[i] != null) { sum += cam.WorldToViewportPoint(balls[i].transform.position).y; cnt++; }
                }
            }
            var goals = manager.ActiveGoals;
            if (goals != null)
            {
                for (int i = 0; i < goals.Count && i < 2; i++)
                {
                    if (goals[i] != null) { sum += cam.WorldToViewportPoint(goals[i].transform.position).y; cnt++; }
                }
            }
            return cnt > 0 ? sum / cnt : 0.55f;
        }

        private void TickTwinSpotlightOverlay(float t)
        {
            Camera cam = Camera.main;
            var balls = manager != null ? manager.ActiveBalls : null;
            var goals = manager != null ? manager.ActiveGoals : null;

            Vector3 b0 = (balls != null && balls.Count > 0 && balls[0] != null) ? balls[0].transform.position : new Vector3(-2f, -3f, 0f);
            Vector3 b1 = (balls != null && balls.Count > 1 && balls[1] != null) ? balls[1].transform.position : new Vector3(2f, -3f, 0f);
            Vector3 g0 = (goals != null && goals.Count > 0 && goals[0] != null) ? goals[0].transform.position : new Vector3(-2f, 3f, 0f);
            Vector3 g1 = (goals != null && goals.Count > 1 && goals[1] != null) ? goals[1].transform.position : new Vector3(2f, 3f, 0f);

            if (twinDimMat != null)
            {
                float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 0.5625f;
                twinDimMat.SetFloat(PropScreenAspect, aspect);
                twinDimMat.SetVector(PropHole0, ProjectWorldHole(cam, b0, 0.72f, 0.022f));
                twinDimMat.SetVector(PropHole1, ProjectWorldHole(cam, b1, 0.72f, 0.022f));
                twinDimMat.SetVector(PropHole2, ProjectWorldHole(cam, g0, 0.80f, 0.024f));
                twinDimMat.SetVector(PropHole3, ProjectWorldHole(cam, g1, 0.80f, 0.024f));
            }

            if (twinSpotlightRoot.transform is RectTransform rootRt)
            {
                Vector3[] worldTargets = { b0, b1, g0, g1 };
                for (int i = 0; i < 4; i++)
                {
                    if (twinHoleRings[i] == null) continue;
                    PlaceUiAtWorldPoint(cam, rootRt, twinHoleRings[i], worldTargets[i]);
                    float pulse = 1f + Mathf.Sin(t * 4.2f + i * 0.9f) * 0.09f;
                    twinHoleRings[i].localScale = Vector3.one * pulse;
                    twinHoleRings[i].localRotation = Quaternion.Euler(0f, 0f, t * (i % 2 == 0 ? 36f : -36f));
                }

                if (twinHandRt != null)
                {
                    float cycle = Mathf.Repeat((t - twinSpotlightOpenTime) * 0.55f, 2f);
                    bool secondPair = cycle >= 1f;
                    float u = secondPair ? (cycle - 1f) : cycle;
                    float easedU = Mathf.SmoothStep(0f, 1f, u);
                    Vector3 fromW = secondPair ? b1 : b0;
                    Vector3 toW = secondPair ? g1 : g0;
                    Vector3 handW = Vector3.Lerp(fromW, toW, easedU);
                    PlaceUiAtWorldPoint(cam, rootRt, twinHandRt, handW);
                    float bob = Mathf.Sin(u * Mathf.PI) * 18f;
                    twinHandRt.anchoredPosition += new Vector2(18f, -18f + bob);
                    float handScale = 1f - Mathf.Sin(u * Mathf.PI) * 0.10f;
                    twinHandRt.localScale = Vector3.one * handScale;

                    if (twinHandBadgeText != null)
                    {
                        twinHandBadgeText.text = secondPair ? "BALL 2 -> HOLE!" : "BALL 1 -> HOLE!";
                    }
                }
            }
        }

        private void DismissTwinBallSpotlight()
        {
            if (isTwinDismissing || twinSpotlightRoot == null || !twinSpotlightRoot.activeSelf) return;
            isTwinDismissing = true;
            GeometryMazeAudio.PlayClick();
            MarkTwinBallSpotlightCompleted();

            if (twinSpotlightCanvasGroup != null && Application.isPlaying)
            {
                twinSpotlightCanvasGroup.DOKill();
                twinSpotlightCanvasGroup.DOFade(0f, 0.25f).SetUpdate(true).OnComplete(() =>
                {
                    if (twinSpotlightRoot != null) twinSpotlightRoot.SetActive(false);
                    isTwinDismissing = false;
                    manager?.SetGameplayPausedForTutorial(false, recenterOnResume: true);
                });
            }
            else
            {
                twinSpotlightRoot.SetActive(false);
                isTwinDismissing = false;
                manager?.SetGameplayPausedForTutorial(false, recenterOnResume: true);
            }
        }

        private void HideTwinSpotlightImmediate()
        {
            isTwinDismissing = false;
            if (twinSpotlightCanvasGroup != null) twinSpotlightCanvasGroup.DOKill();
            if (twinSpotlightRoot != null) twinSpotlightRoot.SetActive(false);
        }
    }
}
