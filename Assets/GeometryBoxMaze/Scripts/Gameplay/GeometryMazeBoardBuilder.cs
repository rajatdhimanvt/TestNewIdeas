using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Constructs the visual and physical Geometry Box Maze tray at runtime from LevelData,
    /// with 2.5D layered depth (extruded wall bevels, tilt-reactive shadows, animated acrylic glare,
    /// tray center live gravity compass), plus all interactive obstacles & Theme Cosmetics.
    /// Physics colliders remain strictly planar at z = 0 for rock-solid Box2D behavior.
    /// </summary>
    public class GeometryMazeBoardBuilder : MonoBehaviour
    {
        private struct TiltShadowEntry
        {
            public Transform tf;
            public Vector3 baseLocalPos;
        }

        [Header("Sprites")]
        [SerializeField] private Sprite deskWoodSprite;
        [SerializeField] private Sprite trayBaseSprite;
        [SerializeField] private Sprite wallSprite;
        [SerializeField] private Sprite holeSprite;
        [SerializeField] private Sprite goalSprite;
        [SerializeField] private Sprite obstacleSprite;
        [SerializeField] private Sprite eraserSprite;
        [SerializeField] private Sprite goldPinSprite;
        [SerializeField] private Sprite switchSprite;
        [SerializeField] private Sprite lockedGateSprite;
        [SerializeField] private Sprite hingeSprite;
        [SerializeField] private Sprite claspSprite;
        [SerializeField] private Sprite protractorSprite;
        [SerializeField] private Sprite rulerSprite;
        [SerializeField] private Sprite circleSprite;
        [SerializeField] private Sprite acrylicLidSprite;
        [SerializeField] private Sprite magnetSprite;
        [SerializeField] private Sprite pendulumSprite;
        [SerializeField] private Sprite speedStripSprite;
        [SerializeField] private Sprite stickyStripSprite;
        [SerializeField] private Sprite breakableChalkSprite;
        [SerializeField] private Sprite oneWayGateSprite;

        [Header("Prefabs & Tilt Source")]
        [SerializeField] private GeometryMazeBallController ballPrefab;
        [SerializeField] private GeometryMazeTiltInput tiltInput;

        private GameObject deskBackdropObj;
        private SpriteRenderer deskBackdropRenderer;
        private Vector3 deskBackdropBasePos = new Vector3(0f, 0.25f, 1.05f);
        private Transform boxDeskShadowTf;
        private Transform boxDeskSoftShadowTf;
        private Vector3 boxDeskShadowBasePos;
        private Vector3 boxDeskSoftShadowBasePos;
        private Vector2 smoothedParallaxTilt;
        private GameObject spawnedBoardRoot;
        private SpriteRenderer acrylicLidRenderer;
        private SpriteRenderer trayStickerBackingSr;
        private SpriteRenderer trayStickerCoreSr;
        private Material acrylicMaterial;
        private MaterialPropertyBlock acrylicPropBlock;
        private Transform tiltCompassDot;
        private SpriteRenderer tiltCompassDotSr;
        private SpriteRenderer innerTrayFloorSr;
        private SpriteRenderer outerPlasticFrameSr;

        private readonly List<GeometryMazeBallController> activeBalls = new List<GeometryMazeBallController>();
        private readonly List<GeometryMazeHole> activeHoles = new List<GeometryMazeHole>();
        private readonly List<GeometryMazeGoal> activeGoals = new List<GeometryMazeGoal>();
        private readonly List<GeometryMazeSwitchGate> activeSwitches = new List<GeometryMazeSwitchGate>();
        private readonly List<TiltShadowEntry> tiltReactiveShadows = new List<TiltShadowEntry>();
        private readonly List<SpriteRenderer> mazeWallTopRenderers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> mazeWallExtrudeRenderers = new List<SpriteRenderer>();
        private readonly List<Vector2> cornerCapScratch = new List<Vector2>();
        private readonly List<LineRenderer> pathGuideLines = new List<LineRenderer>();
        private readonly List<List<Vector2>> solvedSegmentsScratch = new List<List<Vector2>>();
        private readonly Material[] pathGuideMaterials = new Material[2];
        private GameObject pathGuideRoot;
        private Transform pathSwitchBeacon;
        private Vector3 lidBaseScale = Vector3.one;
        private float lidIntroTimer;
        private bool pathGuideActive;
        private float pathGuideRefreshTimer;
        private float pathGuideScrollPhase;
        private GeometryMazeLevelData currentLevel;

        private static readonly int PropTiltXY = Shader.PropertyToID("_TiltXY");

        public GeometryMazeBallController ActiveBall => activeBalls.Count > 0 ? activeBalls[0] : null;
        public IReadOnlyList<GeometryMazeBallController> ActiveBalls => activeBalls;
        public IReadOnlyList<GeometryMazeGoal> ActiveGoals => activeGoals;
        public Transform BoardRoot => spawnedBoardRoot != null ? spawnedBoardRoot.transform : null;
        public bool IsPathGuideActive => pathGuideActive;

        public GeometryMazeShopPreviewSprites GetShopPreviewSprites()
        {
            return new GeometryMazeShopPreviewSprites
            {
                deskWood = deskWoodSprite,
                trayBase = trayBaseSprite,
                wall = wallSprite,
                hinge = hingeSprite,
                clasp = claspSprite,
                protractor = protractorSprite,
                ruler = rulerSprite,
                hole = holeSprite,
                goal = goalSprite,
                goldPin = goldPinSprite,
                eraser = eraserSprite,
                acrylicLid = acrylicLidSprite,
                circle = circleSprite
            };
        }

        private void OnEnable()
        {
            GeometryMazeCosmetics.OnCosmeticsChanged += ApplyEquippedThemeTints;
        }

        private void OnDisable()
        {
            GeometryMazeCosmetics.OnCosmeticsChanged -= ApplyEquippedThemeTints;
        }

        private void OnDestroy()
        {
            if (acrylicMaterial != null) Destroy(acrylicMaterial);
            for (int i = 0; i < pathGuideMaterials.Length; i++)
            {
                if (pathGuideMaterials[i] != null)
                {
                    Destroy(pathGuideMaterials[i]);
                    pathGuideMaterials[i] = null;
                }
            }
        }

        public void SetSprites(
            Sprite deskWood,
            Sprite tray,
            Sprite wall,
            Sprite hole,
            Sprite goal,
            Sprite obstacle,
            Sprite eraser,
            Sprite goldPin,
            Sprite switchPlate,
            Sprite lockedGate,
            Sprite hinge,
            Sprite clasp,
            Sprite protractor,
            Sprite ruler,
            Sprite circle,
            Sprite acrylicLid = null,
            Sprite magnet = null,
            Sprite pendulum = null,
            Sprite speedStrip = null,
            Sprite stickyStrip = null,
            Sprite breakableChalk = null,
            Sprite oneWayGate = null)
        {
            deskWoodSprite = deskWood;
            trayBaseSprite = tray;
            wallSprite = wall;
            holeSprite = hole;
            goalSprite = goal;
            obstacleSprite = obstacle;
            eraserSprite = eraser;
            goldPinSprite = goldPin;
            switchSprite = switchPlate;
            lockedGateSprite = lockedGate;
            hingeSprite = hinge;
            claspSprite = clasp;
            protractorSprite = protractor;
            rulerSprite = ruler;
            circleSprite = circle;
            acrylicLidSprite = acrylicLid;
            magnetSprite = magnet;
            pendulumSprite = pendulum;
            speedStripSprite = speedStrip;
            stickyStripSprite = stickyStrip;
            breakableChalkSprite = breakableChalk;
            oneWayGateSprite = oneWayGate;
        }

        public void SetBallPrefab(GeometryMazeBallController prefab)
        {
            ballPrefab = prefab;
        }

        public void BuildLevel(
            GeometryMazeLevelData levelData,
            Action<GeometryMazeBallController, Vector3> onHoleFall,
            Action<GeometryMazeBallController, Vector3> onGoalReached,
            Action onPinCollected,
            Action<GeometryMazeBallController> onBallWallHit = null,
            Action<Vector3> onCloseCallSaved = null)
        {
            currentLevel = levelData;
            GeometryMazeCoin.ResetCombo();
            ClearCurrentBoard();
            EnsureDeskBackdrop();
            if (levelData == null) return;

            spawnedBoardRoot = new GameObject("ActiveMazeBoard");
            spawnedBoardRoot.transform.SetParent(transform, false);

            BuildTrayVisuals(levelData);
            BuildTiltCompassCenter();
            BuildOuterBoundaryWalls(levelData);
            BuildMazeWalls(levelData);
            BuildSurfaceZones(levelData);
            BuildMagnets(levelData);
            BuildHoles(levelData, onHoleFall);
            BuildEraserBumpers(levelData);
            BuildSwitchGates(levelData);
            BuildPortalPairs(levelData);
            BuildBreakableWalls(levelData);
            BuildRotatingBridges(levelData);
            BuildOneWayGates(levelData);
            BuildSlingshots(levelData);
            BuildBonusPins(levelData, onPinCollected);
            BuildStartAndGoal(levelData, onGoalReached);
            BuildObstacles(levelData);
            BuildPendulums(levelData);
            SpawnBall(levelData, onBallWallHit, onCloseCallSaved);
            BuildAcrylicLidOverlay(levelData);
            ApplyEquippedThemeTints();
        }

        public void ClearCurrentBoard()
        {
            ClearPathGuide();
            if (spawnedBoardRoot != null)
            {
                Destroy(spawnedBoardRoot);
                spawnedBoardRoot = null;
            }
            if (deskBackdropObj != null)
            {
                deskBackdropObj.SetActive(false);
            }
            activeBalls.Clear();
            activeHoles.Clear();
            activeGoals.Clear();
            activeSwitches.Clear();
            tiltReactiveShadows.Clear();
            mazeWallTopRenderers.Clear();
            mazeWallExtrudeRenderers.Clear();
            acrylicLidRenderer = null;
            lidIntroTimer = 0f;
            tiltCompassDot = null;
            tiltCompassDotSr = null;
            innerTrayFloorSr = null;
            outerPlasticFrameSr = null;
            boxDeskShadowTf = null;
            boxDeskSoftShadowTf = null;
            smoothedParallaxTilt = Vector2.zero;
        }

        public void ReviveBallsFromFail()
        {
            for (int i = 0; i < activeHoles.Count; i++)
            {
                if (activeHoles[i] != null) activeHoles[i].ResetTrigger();
            }

            for (int i = 0; i < activeBalls.Count; i++)
            {
                if (activeBalls[i] != null && !activeBalls[i].IsCapturedInGoal)
                {
                    activeBalls[i].ReviveAtSafeSpot();
                }
            }
        }

        public void ResetBallToStart()
        {
            if (currentLevel == null || activeBalls.Count == 0) return;
            activeBalls[0].Initialize(tiltInput, currentLevel.ballRadius, new Vector3(currentLevel.startPosition.x, currentLevel.startPosition.y, 0f));
            if (currentLevel.hasSecondBall && activeBalls.Count > 1)
            {
                activeBalls[1].Initialize(tiltInput, currentLevel.ballRadius, new Vector3(currentLevel.secondStartPosition.x, currentLevel.secondStartPosition.y, 0f));
            }
        }

        public void SetAllBallsSimulationActive(bool active, GeometryMazeBallController exceptBall = null)
        {
            for (int i = 0; i < activeBalls.Count; i++)
            {
                GeometryMazeBallController b = activeBalls[i];
                if (b != null && b != exceptBall)
                {
                    b.SetSimulationActive(active);
                }
            }
        }

        private void LateUpdate()
        {
            if (spawnedBoardRoot == null) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            Vector2 tilt = tiltInput != null ? Vector2.ClampMagnitude(tiltInput.CurrentTilt, 1.35f) : Vector2.zero;
            smoothedParallaxTilt = Vector2.Lerp(smoothedParallaxTilt, tilt, 1f - Mathf.Exp(-12f * dt));

            // 1. Dynamic tilt-driven drop shadows on tray walls
            Vector3 shadowShift = new Vector3(-smoothedParallaxTilt.x * 0.058f, -smoothedParallaxTilt.y * 0.058f, 0f);
            for (int i = 0; i < tiltReactiveShadows.Count; i++)
            {
                if (tiltReactiveShadows[i].tf != null)
                {
                    tiltReactiveShadows[i].tf.localPosition = tiltReactiveShadows[i].baseLocalPos + shadowShift;
                }
            }

            // 2. Real physical handheld box depth: desk wood backdrop & box drop shadows shift with tilt
            if (deskBackdropObj != null)
            {
                Vector3 deskOffset = new Vector3(smoothedParallaxTilt.x * 0.46f, smoothedParallaxTilt.y * 0.46f, 0f);
                deskBackdropObj.transform.localPosition = deskBackdropBasePos + deskOffset;
                deskBackdropObj.transform.localRotation = Quaternion.Euler(0f, 0f, -smoothedParallaxTilt.x * 0.35f);
            }
            if (boxDeskShadowTf != null)
            {
                boxDeskShadowTf.localPosition = boxDeskShadowBasePos + new Vector3(-smoothedParallaxTilt.x * 0.28f, -smoothedParallaxTilt.y * 0.28f, 0f);
                float tiltScale = 1f + Mathf.Clamp01(smoothedParallaxTilt.magnitude) * 0.022f;
                boxDeskShadowTf.localScale = new Vector3(tiltScale, tiltScale, 1f);
            }
            if (boxDeskSoftShadowTf != null)
            {
                boxDeskSoftShadowTf.localPosition = boxDeskSoftShadowBasePos + new Vector3(-smoothedParallaxTilt.x * 0.40f, -smoothedParallaxTilt.y * 0.40f, 0f);
                float softScale = 1f + Mathf.Clamp01(smoothedParallaxTilt.magnitude) * 0.036f;
                boxDeskSoftShadowTf.localScale = new Vector3(softScale, softScale, 1f);
            }

            // 3. Live board-center gravity indicator dot
            if (tiltCompassDot != null)
            {
                tiltCompassDot.localPosition = new Vector3(tilt.x * 0.34f, tilt.y * 0.34f, 0f);
                if (tiltCompassDotSr != null)
                {
                    float mag = Mathf.Clamp01(tilt.magnitude);
                    tiltCompassDotSr.color = Color.Lerp(new Color(0.24f, 0.78f, 1f, 0.25f), new Color(0.18f, 0.96f, 0.56f, 0.55f), mag);
                }
            }

            // 4. Box-Opening acrylic lid intro + glass glare shader sweep
            if (acrylicLidRenderer != null)
            {
                if (lidIntroTimer > 0f)
                {
                    lidIntroTimer = Mathf.Max(0f, lidIntroTimer - dt);
                    float u = 1f - (lidIntroTimer / 0.42f);
                    float eased = 1f - Mathf.Pow(1f - u, 3f);
                    acrylicLidRenderer.transform.localPosition = Vector3.Lerp(new Vector3(-0.34f, 0.58f, -0.44f), new Vector3(0f, 0f, -0.26f), eased);
                    acrylicLidRenderer.transform.localScale = Vector3.Lerp(lidBaseScale * 1.05f, lidBaseScale, eased);
                    acrylicLidRenderer.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.95f, 0.72f, eased));

                    if (acrylicMaterial != null)
                    {
                        if (acrylicPropBlock == null) acrylicPropBlock = new MaterialPropertyBlock();
                        acrylicLidRenderer.GetPropertyBlock(acrylicPropBlock);
                        acrylicPropBlock.SetVector(PropTiltXY, new Vector4(Mathf.Lerp(-0.9f, smoothedParallaxTilt.x, eased), Mathf.Lerp(0.9f, smoothedParallaxTilt.y, eased), 0f, 0f));
                        acrylicLidRenderer.SetPropertyBlock(acrylicPropBlock);
                    }
                }
                else if (acrylicMaterial != null)
                {
                    if (acrylicPropBlock == null) acrylicPropBlock = new MaterialPropertyBlock();
                    acrylicLidRenderer.GetPropertyBlock(acrylicPropBlock);
                    acrylicPropBlock.SetVector(PropTiltXY, new Vector4(smoothedParallaxTilt.x, smoothedParallaxTilt.y, 0f, 0f));
                    acrylicLidRenderer.SetPropertyBlock(acrylicPropBlock);
                }
            }

            // 5. Flowing animated imaginary line for active Path Guide Booster
            if (pathGuideActive)
            {
                pathGuideScrollPhase = Mathf.Repeat(pathGuideScrollPhase + dt * 1.45f, 100f);
                float pulseAlpha = 0.78f + 0.20f * Mathf.Sin(Time.unscaledTime * 5.2f);
                for (int i = 0; i < pathGuideMaterials.Length; i++)
                {
                    if (pathGuideMaterials[i] != null)
                    {
                        pathGuideMaterials[i].mainTextureOffset = new Vector2(-pathGuideScrollPhase, 0f);
                    }
                }
                for (int i = 0; i < pathGuideLines.Count; i++)
                {
                    LineRenderer lr = pathGuideLines[i];
                    if (lr != null && lr.gameObject.activeSelf)
                    {
                        Color sc = lr.startColor;
                        sc.a = pulseAlpha;
                        lr.startColor = sc;
                    }
                }
                if (pathSwitchBeacon != null && pathSwitchBeacon.gameObject.activeSelf)
                {
                    pathSwitchBeacon.Rotate(0f, 0f, -52f * dt);
                    float s = 0.92f + 0.14f * Mathf.Sin(Time.unscaledTime * 6.0f);
                    pathSwitchBeacon.localScale = new Vector3(s, s, 1f);
                }

                pathGuideRefreshTimer -= dt;
                if (pathGuideRefreshTimer <= 0f)
                {
                    pathGuideRefreshTimer = 0.24f;
                    RefreshPathGuideVisuals();
                }
            }
        }

        private void EnsureDeskBackdrop()
        {
            if (deskBackdropObj != null)
            {
                deskBackdropObj.SetActive(true);
                deskBackdropObj.transform.localPosition = deskBackdropBasePos;
                deskBackdropObj.transform.localRotation = Quaternion.identity;
                return;
            }
            if (deskWoodSprite == null) return;

            deskBackdropBasePos = new Vector3(0f, 0.25f, 1.05f);
            deskBackdropObj = new GameObject("ClassroomDeskBackdrop");
            deskBackdropObj.transform.SetParent(transform, false);
            deskBackdropObj.transform.localPosition = deskBackdropBasePos;
            float scale = 29.0f / Mathf.Max(1f, deskWoodSprite.bounds.size.y);
            deskBackdropObj.transform.localScale = new Vector3(scale, scale, 1f);

            deskBackdropRenderer = deskBackdropObj.AddComponent<SpriteRenderer>();
            deskBackdropRenderer.sprite = deskWoodSprite;
            deskBackdropRenderer.sortingOrder = -10;
        }

        private void BuildTrayVisuals(GeometryMazeLevelData levelData)
        {
            GameObject visualHolder = new GameObject("TrayVisuals");
            visualHolder.transform.SetParent(spawnedBoardRoot.transform, false);

            Vector2 inner = levelData.trayInnerSize;

            boxDeskSoftShadowBasePos = new Vector3(0.32f, -0.36f, 0.42f);
            boxDeskShadowBasePos = new Vector3(0.24f, -0.28f, 0.30f);
            boxDeskSoftShadowTf = CreateSlicedSprite("BoxDeskSoftShadow", visualHolder.transform, boxDeskSoftShadowBasePos, inner + new Vector2(1.70f, 1.70f), trayBaseSprite, new Color(0.02f, 0.01f, 0.01f, 0.26f), -5).transform;
            boxDeskShadowTf = CreateSlicedSprite("BoxDeskShadow", visualHolder.transform, boxDeskShadowBasePos, inner + new Vector2(1.24f, 1.24f), trayBaseSprite, new Color(0.02f, 0.01f, 0.01f, 0.58f), -4).transform;
            CreateSlicedSprite("ChromeBoxRim", visualHolder.transform, new Vector3(0f, 0f, -0.02f), inner + new Vector2(1.06f, 1.06f), trayBaseSprite, new Color(0.76f, 0.81f, 0.87f, 1f), -1);
            outerPlasticFrameSr = CreateSlicedSprite("OuterPlasticFrame", visualHolder.transform, new Vector3(0f, 0f, -0.05f), inner + new Vector2(0.84f, 0.84f), trayBaseSprite, levelData.outerFrameColor, 0).GetComponent<SpriteRenderer>();
            innerTrayFloorSr = CreateSlicedSprite("InnerTrayFloor", visualHolder.transform, new Vector3(0f, 0f, 0.03f), inner + new Vector2(0.08f, 0.08f), trayBaseSprite, levelData.trayColor, 1).GetComponent<SpriteRenderer>();

            if (hingeSprite != null)
            {
                float leftX = -(inner.x * 0.5f + 0.56f);
                CreateSimpleSprite("Hinge_Top", visualHolder.transform, new Vector3(leftX, inner.y * 0.30f, -0.10f), new Vector2(0.38f, 0.55f), hingeSprite, Color.white, 7);
                CreateSimpleSprite("Hinge_Bottom", visualHolder.transform, new Vector3(leftX, -inner.y * 0.30f, -0.10f), new Vector2(0.38f, 0.55f), hingeSprite, Color.white, 7);
            }
            if (claspSprite != null)
            {
                float rightX = inner.x * 0.5f + 0.54f;
                CreateSimpleSprite("FrontClaspLatch", visualHolder.transform, new Vector3(rightX, 0f, -0.10f), new Vector2(0.55f, 0.55f), claspSprite, Color.white, 7);
            }

            if (protractorSprite != null)
            {
                GameObject prot = new GameObject("ProtractorWatermark");
                prot.transform.SetParent(visualHolder.transform, false);
                prot.transform.localPosition = new Vector3(0f, -0.45f, 0.02f);
                float scale = (inner.x * 0.62f) / Mathf.Max(0.1f, protractorSprite.bounds.size.x);
                prot.transform.localScale = new Vector3(scale, scale, 1f);
                SpriteRenderer sr = prot.AddComponent<SpriteRenderer>();
                sr.sprite = protractorSprite;
                sr.color = new Color(1f, 1f, 1f, 0.65f);
                sr.sortingOrder = 2;
            }

            if (rulerSprite != null)
            {
                GameObject topRuler = new GameObject("TopRulerStrip");
                topRuler.transform.SetParent(visualHolder.transform, false);
                topRuler.transform.localPosition = new Vector3(0f, inner.y * 0.5f + 0.22f, -0.06f);
                float rulerWidthWorld = rulerSprite.bounds.size.x;
                topRuler.transform.localScale = new Vector3((inner.x * 0.88f) / Mathf.Max(0.1f, rulerWidthWorld), 0.34f, 1f);
                SpriteRenderer srTop = topRuler.AddComponent<SpriteRenderer>();
                srTop.sprite = rulerSprite;
                srTop.color = new Color(1f, 1f, 1f, 0.78f);
                srTop.sortingOrder = 2;

                GameObject leftRuler = new GameObject("LeftRulerStrip");
                leftRuler.transform.SetParent(visualHolder.transform, false);
                leftRuler.transform.localPosition = new Vector3(-inner.x * 0.5f - 0.22f, 0f, -0.06f);
                leftRuler.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                leftRuler.transform.localScale = new Vector3((inner.y * 0.88f) / Mathf.Max(0.1f, rulerWidthWorld), 0.34f, 1f);
                SpriteRenderer srLeft = leftRuler.AddComponent<SpriteRenderer>();
                srLeft.sprite = rulerSprite;
                srLeft.color = new Color(1f, 1f, 1f, 0.72f);
                srLeft.sortingOrder = 2;
            }
        }

        private void BuildTiltCompassCenter()
        {
            Sprite dotted = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            if (dotted == null || circleSprite == null) return;

            GameObject compass = new GameObject("BoardTiltCompass");
            compass.transform.SetParent(spawnedBoardRoot.transform, false);
            compass.transform.localPosition = new Vector3(0f, 0f, 0.01f);

            GameObject ring = new GameObject("CompassRing");
            ring.transform.SetParent(compass.transform, false);
            ring.transform.localScale = new Vector3(0.78f, 0.78f, 1f);
            SpriteRenderer rSr = ring.AddComponent<SpriteRenderer>();
            rSr.sprite = dotted;
            rSr.color = new Color(0.16f, 0.52f, 0.86f, 0.16f);
            rSr.sortingOrder = 2;

            GameObject dot = new GameObject("CompassGravityDot");
            dot.transform.SetParent(compass.transform, false);
            dot.transform.localScale = new Vector3(0.22f, 0.22f, 1f);
            tiltCompassDot = dot.transform;
            tiltCompassDotSr = dot.AddComponent<SpriteRenderer>();
            tiltCompassDotSr.sprite = circleSprite;
            tiltCompassDotSr.color = new Color(0.24f, 0.78f, 1f, 0.28f);
            tiltCompassDotSr.sortingOrder = 2;
        }

        private void BuildOuterBoundaryWalls(GeometryMazeLevelData levelData)
        {
            Transform parent = spawnedBoardRoot.transform;
            Vector2 inner = levelData.trayInnerSize;
            float t = 0.34f;
            Color rimColor = Color.Lerp(levelData.outerFrameColor, Color.white, 0.35f);

            CreateWallObject("Boundary_Top", parent, new Vector2(0f, inner.y * 0.5f + t * 0.5f), new Vector2(inner.x + t * 2f, t), 0f, rimColor, false);
            CreateWallObject("Boundary_Bottom", parent, new Vector2(0f, -inner.y * 0.5f - t * 0.5f), new Vector2(inner.x + t * 2f, t), 0f, rimColor, false);
            CreateWallObject("Boundary_Left", parent, new Vector2(-inner.x * 0.5f - t * 0.5f, 0f), new Vector2(t, inner.y), 0f, rimColor, false);
            CreateWallObject("Boundary_Right", parent, new Vector2(inner.x * 0.5f + t * 0.5f, 0f), new Vector2(t, inner.y), 0f, rimColor, false);
        }

        private void BuildMazeWalls(GeometryMazeLevelData levelData)
        {
            if (levelData.walls == null) return;
            cornerCapScratch.Clear();
            float capThick = levelData.trayInnerSize.x > 0f && levelData.walls.Count > 0
                ? Mathf.Max(0.14f, Mathf.Min(levelData.walls[0].size.x, levelData.walls[0].size.y))
                : 0.18f;

            for (int i = 0; i < levelData.walls.Count; i++)
            {
                MazeWallDefinition w = levelData.walls[i];
                CreateWallObject($"MazeWall_{i + 1}", spawnedBoardRoot.transform, w.position, w.size, w.rotationDeg, levelData.wallColor, true);

                float thick = Mathf.Min(w.size.x, w.size.y);
                float major = Mathf.Max(w.size.x, w.size.y);
                if (thick > 0.05f && major > thick * 1.15f)
                {
                    capThick = thick;
                    Vector2 localAxis = w.size.x >= w.size.y ? Vector2.right : Vector2.up;
                    float rad = w.rotationDeg * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(rad);
                    float sn = Mathf.Sin(rad);
                    Vector2 worldAxis = new Vector2(localAxis.x * cs - localAxis.y * sn, localAxis.x * sn + localAxis.y * cs);
                    float half = major * 0.5f - thick * 0.48f;
                    AddUniqueCornerCap(w.position - worldAxis * half, thick);
                    AddUniqueCornerCap(w.position + worldAxis * half, thick);
                }
            }

            if (circleSprite != null)
            {
                for (int i = 0; i < cornerCapScratch.Count; i++)
                {
                    SpawnMoldedWallCap($"WallCap_{i + 1}", cornerCapScratch[i], capThick, levelData.wallColor);
                }
            }
        }

        private void AddUniqueCornerCap(Vector2 pos, float wallThickness)
        {
            float mergeSq = (wallThickness * 0.44f) * (wallThickness * 0.44f);
            for (int i = 0; i < cornerCapScratch.Count; i++)
            {
                if ((cornerCapScratch[i] - pos).sqrMagnitude <= mergeSq)
                {
                    return;
                }
            }
            cornerCapScratch.Add(pos);
        }

        private void SpawnMoldedWallCap(string capName, Vector2 pos, float wallThickness, Color tint)
        {
            Transform parent = spawnedBoardRoot.transform;
            Vector3 baseShPos = new Vector3(pos.x + 0.09f, pos.y - 0.10f, 0.005f);
            float capDiameter = wallThickness * 1.06f;

            GameObject sh = new GameObject($"{capName}_Shadow");
            sh.transform.SetParent(parent, false);
            sh.transform.localPosition = baseShPos;
            sh.transform.localScale = new Vector3(capDiameter, capDiameter, 1f);
            SpriteRenderer shSr = sh.AddComponent<SpriteRenderer>();
            shSr.sprite = circleSprite;
            shSr.color = new Color(0.04f, 0.08f, 0.16f, 0.28f);
            shSr.sortingOrder = 4;
            tiltReactiveShadows.Add(new TiltShadowEntry { tf = sh.transform, baseLocalPos = baseShPos });

            GameObject ext = new GameObject($"{capName}_Extrude");
            ext.transform.SetParent(parent, false);
            ext.transform.localPosition = new Vector3(pos.x, pos.y, -0.05f);
            ext.transform.localScale = new Vector3(capDiameter * 1.03f, capDiameter * 1.03f, 1f);
            SpriteRenderer extSr = ext.AddComponent<SpriteRenderer>();
            extSr.sprite = circleSprite;
            extSr.color = Color.Lerp(tint, new Color(0.18f, 0.28f, 0.42f, 1f), 0.38f);
            extSr.sortingOrder = 5;
            mazeWallExtrudeRenderers.Add(extSr);

            GameObject top = new GameObject(capName);
            top.transform.SetParent(parent, false);
            top.transform.localPosition = new Vector3(pos.x, pos.y, -0.142f);
            top.transform.localScale = new Vector3(capDiameter, capDiameter, 1f);
            SpriteRenderer topSr = top.AddComponent<SpriteRenderer>();
            topSr.sprite = circleSprite;
            topSr.color = tint;
            topSr.sortingOrder = 6;
            mazeWallTopRenderers.Add(topSr);

            GameObject moldPin = new GameObject($"{capName}_MoldDot");
            moldPin.transform.SetParent(top.transform, false);
            moldPin.transform.localPosition = new Vector3(0f, 0f, -0.004f);
            moldPin.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
            SpriteRenderer pinSr = moldPin.AddComponent<SpriteRenderer>();
            pinSr.sprite = circleSprite;
            pinSr.color = new Color(1f, 1f, 1f, 0.26f);
            pinSr.sortingOrder = 7;
        }

        private void CreateWallObject(string name, Transform parent, Vector2 pos, Vector2 size, float rotDeg, Color tint, bool isInnerMazeWall)
        {
            if (isInnerMazeWall)
            {
                Vector3 baseShPos = new Vector3(pos.x + 0.09f, pos.y - 0.10f, 0.005f);
                GameObject shadow = CreateSlicedSprite($"{name}_Shadow", parent, baseShPos, size, wallSprite, new Color(0.04f, 0.08f, 0.16f, 0.32f), 4);
                shadow.transform.localRotation = Quaternion.Euler(0f, 0f, rotDeg);
                tiltReactiveShadows.Add(new TiltShadowEntry { tf = shadow.transform, baseLocalPos = baseShPos });

                // Side 2.5D bevel base extrusion so walls show physical thickness during phone tilt
                GameObject bevelBase = CreateSlicedSprite($"{name}_Extrude", parent, new Vector3(pos.x, pos.y, -0.05f), size, wallSprite, Color.Lerp(tint, new Color(0.18f, 0.28f, 0.42f, 1f), 0.38f), 5);
                bevelBase.transform.localRotation = Quaternion.Euler(0f, 0f, rotDeg);
                mazeWallExtrudeRenderers.Add(bevelBase.GetComponent<SpriteRenderer>());
            }

            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(pos.x, pos.y, isInnerMazeWall ? -0.14f : -0.11f);
            obj.transform.localRotation = Quaternion.Euler(0f, 0f, rotDeg);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            if (wallSprite != null)
            {
                sr.sprite = wallSprite;
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = size;
            }
            sr.color = tint;
            sr.sortingOrder = 6;
            if (isInnerMazeWall) mazeWallTopRenderers.Add(sr);

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private void BuildHoles(GeometryMazeLevelData levelData, Action<GeometryMazeBallController, Vector3> onHoleFall)
        {
            if (levelData.holes == null) return;
            for (int i = 0; i < levelData.holes.Count; i++)
            {
                MazeHoleDefinition h = levelData.holes[i];
                GameObject holeObj = new GameObject($"Hole_{i + 1}");
                holeObj.transform.SetParent(spawnedBoardRoot.transform, false);
                holeObj.transform.localPosition = new Vector3(h.position.x, h.position.y, 0.01f);

                SpriteRenderer sr = holeObj.AddComponent<SpriteRenderer>();
                sr.sprite = holeSprite;
                sr.sortingOrder = 3;

                GeometryMazeHole holeComp = holeObj.AddComponent<GeometryMazeHole>();
                holeComp.Initialize(h.radius, onHoleFall);
                activeHoles.Add(holeComp);
            }
        }

        private void BuildEraserBumpers(GeometryMazeLevelData levelData)
        {
            if (levelData.eraserBumpers == null) return;
            for (int i = 0; i < levelData.eraserBumpers.Count; i++)
            {
                MazeBumperDefinition b = levelData.eraserBumpers[i];
                Vector3 baseShPos = new Vector3(b.position.x + 0.08f, b.position.y - 0.09f, 0.005f);
                GameObject sh = CreateSlicedSprite($"Eraser_{i + 1}_Shadow", spawnedBoardRoot.transform, baseShPos, b.size, wallSprite, new Color(0.05f, 0.05f, 0.12f, 0.28f), 4);
                sh.transform.localRotation = Quaternion.Euler(0f, 0f, b.rotationDeg);
                tiltReactiveShadows.Add(new TiltShadowEntry { tf = sh.transform, baseLocalPos = baseShPos });

                GameObject obj = new GameObject($"EraserBumper_{i + 1}");
                obj.transform.SetParent(spawnedBoardRoot.transform, false);
                obj.transform.localPosition = new Vector3(b.position.x, b.position.y, -0.09f);
                GeometryMazeBumper bumper = obj.AddComponent<GeometryMazeBumper>();
                bumper.Initialize(b.size, b.rotationDeg, b.bounceForce, eraserSprite != null ? eraserSprite : obstacleSprite);
            }
        }

        private void BuildSurfaceZones(GeometryMazeLevelData levelData)
        {
            if (levelData.surfaceZones == null) return;
            for (int i = 0; i < levelData.surfaceZones.Count; i++)
            {
                MazeSurfaceZoneDefinition z = levelData.surfaceZones[i];
                GameObject zoneObj = new GameObject($"SurfaceZone_{i + 1}_{z.zoneType}");
                zoneObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazeSurfaceZone comp = zoneObj.AddComponent<GeometryMazeSurfaceZone>();
                comp.Initialize(z, speedStripSprite != null ? speedStripSprite : wallSprite, stickyStripSprite != null ? stickyStripSprite : wallSprite);
            }
        }

        private void BuildMagnets(GeometryMazeLevelData levelData)
        {
            if (levelData.magnets == null) return;
            for (int i = 0; i < levelData.magnets.Count; i++)
            {
                MazeMagnetDefinition m = levelData.magnets[i];
                GameObject magObj = new GameObject($"MagnetTile_{i + 1}");
                magObj.transform.SetParent(spawnedBoardRoot.transform, false);
                magObj.transform.localPosition = new Vector3(m.position.x, m.position.y, -0.04f);
                GeometryMazeMagnet comp = magObj.AddComponent<GeometryMazeMagnet>();
                comp.Initialize(m, magnetSprite != null ? magnetSprite : circleSprite, circleSprite);
            }
        }

        private void BuildSwitchGates(GeometryMazeLevelData levelData)
        {
            if (levelData.switchGates == null) return;
            for (int i = 0; i < levelData.switchGates.Count; i++)
            {
                MazeSwitchGateDefinition sg = levelData.switchGates[i];

                GameObject gateObj = new GameObject($"LockedGate_{i + 1}");
                gateObj.transform.SetParent(spawnedBoardRoot.transform, false);
                gateObj.transform.localPosition = new Vector3(sg.gatePosition.x, sg.gatePosition.y, -0.10f);
                gateObj.transform.localRotation = Quaternion.Euler(0f, 0f, sg.gateRotationDeg);

                SpriteRenderer gSr = gateObj.AddComponent<SpriteRenderer>();
                if (lockedGateSprite != null)
                {
                    gSr.sprite = lockedGateSprite;
                    gSr.drawMode = SpriteDrawMode.Sliced;
                    gSr.size = sg.gateSize;
                }
                gSr.sortingOrder = 6;

                BoxCollider2D gCol = gateObj.AddComponent<BoxCollider2D>();
                gCol.size = sg.gateSize;

                GameObject swObj = new GameObject($"SwitchPlate_{i + 1}");
                swObj.transform.SetParent(spawnedBoardRoot.transform, false);
                swObj.transform.localPosition = new Vector3(sg.switchPosition.x, sg.switchPosition.y, -0.01f);
                swObj.AddComponent<SpriteRenderer>();
                swObj.AddComponent<CircleCollider2D>();
                GeometryMazeSwitchGate sw = swObj.AddComponent<GeometryMazeSwitchGate>();
                sw.Initialize(gateObj, switchSprite != null ? switchSprite : circleSprite);
                activeSwitches.Add(sw);
            }
        }

        private void BuildPortalPairs(GeometryMazeLevelData levelData)
        {
            if (levelData.portalPairs == null) return;
            Sprite dotted = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            for (int i = 0; i < levelData.portalPairs.Count; i++)
            {
                GameObject pObj = new GameObject($"PortalPair_{i + 1}");
                pObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazePortalPair pair = pObj.AddComponent<GeometryMazePortalPair>();
                pair.Initialize(levelData.portalPairs[i], dotted, circleSprite);
            }
        }

        private void BuildBreakableWalls(GeometryMazeLevelData levelData)
        {
            if (levelData.breakableWalls == null) return;
            Sprite chalkSpr = breakableChalkSprite != null ? breakableChalkSprite : GeometryMazeRuntimeSprites.GetBreakableChalkSprite();
            for (int i = 0; i < levelData.breakableWalls.Count; i++)
            {
                GameObject bObj = new GameObject($"ChalkWall_{i + 1}");
                bObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazeBreakableWall bw = bObj.AddComponent<GeometryMazeBreakableWall>();
                bw.Initialize(levelData.breakableWalls[i], chalkSpr);
            }
        }

        private void BuildRotatingBridges(GeometryMazeLevelData levelData)
        {
            if (levelData.rotatingBridges == null) return;
            for (int i = 0; i < levelData.rotatingBridges.Count; i++)
            {
                GameObject rObj = new GameObject($"RotatingDivider_{i + 1}");
                rObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazeRotatingBridge rb = rObj.AddComponent<GeometryMazeRotatingBridge>();
                rb.Initialize(levelData.rotatingBridges[i], obstacleSprite != null ? obstacleSprite : wallSprite);
            }
        }

        private void BuildOneWayGates(GeometryMazeLevelData levelData)
        {
            if (levelData.oneWayGates == null) return;
            Sprite gateSpr = oneWayGateSprite != null ? oneWayGateSprite : GeometryMazeRuntimeSprites.GetOneWayGateSprite();
            for (int i = 0; i < levelData.oneWayGates.Count; i++)
            {
                GameObject oObj = new GameObject($"OneWayValve_{i + 1}");
                oObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazeOneWayGate gate = oObj.AddComponent<GeometryMazeOneWayGate>();
                gate.Initialize(levelData.oneWayGates[i], gateSpr);
            }
        }

        private void BuildSlingshots(GeometryMazeLevelData levelData)
        {
            if (levelData.slingshots == null) return;
            for (int i = 0; i < levelData.slingshots.Count; i++)
            {
                GameObject sObj = new GameObject($"RubberSlingshot_{i + 1}");
                sObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazeSlingshot sling = sObj.AddComponent<GeometryMazeSlingshot>();
                sling.Initialize(levelData.slingshots[i], goldPinSprite != null ? goldPinSprite : circleSprite);
            }
        }

        private void BuildBonusPins(GeometryMazeLevelData levelData, Action onPinCollected)
        {
            if (levelData.bonusPins == null) return;
            for (int i = 0; i < levelData.bonusPins.Count; i++)
            {
                Vector2 pos = levelData.bonusPins[i];
                GameObject pinObj = new GameObject($"BonusPin_{i + 1}");
                pinObj.transform.SetParent(spawnedBoardRoot.transform, false);
                pinObj.transform.localPosition = new Vector3(pos.x, pos.y, -0.05f);

                SpriteRenderer sr = pinObj.AddComponent<SpriteRenderer>();
                sr.sprite = goldPinSprite != null ? goldPinSprite : circleSprite;
                sr.sortingOrder = 5;

                GeometryMazeCoin coin = pinObj.AddComponent<GeometryMazeCoin>();
                coin.Initialize(circleSprite, onPinCollected);
            }
        }

        private void BuildStartAndGoal(GeometryMazeLevelData levelData, Action<GeometryMazeBallController, Vector3> onGoalReached)
        {
            float pocketRadius = Mathf.Clamp(levelData.ballRadius * 1.48f, 0.34f, 0.48f);
            bool colorMatched = levelData.hasSecondBall && levelData.requireColorMatchedGoals;

            SpawnStartPad("StartPad_1", levelData.startPosition, pocketRadius,
                colorMatched ? new Color(0.18f, 0.62f, 1f, 0.46f) : new Color(0.18f, 0.52f, 0.92f, 0.34f));
            SpawnGoalCup("GoalPocket_1", levelData.goalPosition, pocketRadius,
                colorMatched ? new Color(0.66f, 0.90f, 1f, 1f) : Color.white, onGoalReached,
                colorMatched ? 0 : -1);

            if (levelData.hasSecondBall)
            {
                SpawnStartPad("StartPad_2", levelData.secondStartPosition, pocketRadius,
                    colorMatched ? new Color(1f, 0.70f, 0.14f, 0.48f) : new Color(0.95f, 0.68f, 0.16f, 0.36f));
                SpawnGoalCup("GoalPocket_2", levelData.secondGoalPosition, pocketRadius,
                    new Color(1f, 0.88f, 0.56f, 1f), onGoalReached,
                    colorMatched ? 1 : -1);
            }
        }

        private void SpawnStartPad(string padName, Vector2 pos, float pocketRadius, Color tint)
        {
            if (circleSprite == null) return;
            GameObject startPad = new GameObject(padName);
            startPad.transform.SetParent(spawnedBoardRoot.transform, false);
            startPad.transform.localPosition = new Vector3(pos.x, pos.y, 0.01f);
            float padScale = pocketRadius * 1.9f;
            startPad.transform.localScale = new Vector3(padScale, padScale, 1f);
            SpriteRenderer sr = startPad.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.color = tint;
            sr.sortingOrder = 2;
        }

        private void SpawnGoalCup(string goalName, Vector2 pos, float pocketRadius, Color tint, Action<GeometryMazeBallController, Vector3> onGoalReached, int requiredBallIndex = -1)
        {
            GameObject goalObj = new GameObject(goalName);
            goalObj.transform.SetParent(spawnedBoardRoot.transform, false);
            goalObj.transform.localPosition = new Vector3(pos.x, pos.y, 0.005f);
            SpriteRenderer goalSr = goalObj.AddComponent<SpriteRenderer>();
            goalSr.sprite = goalSprite;
            goalSr.color = tint;
            goalSr.sortingOrder = 4;

            GeometryMazeGoal goalComp = goalObj.AddComponent<GeometryMazeGoal>();
            goalComp.Initialize(pocketRadius, circleSprite, onGoalReached, requiredBallIndex);
            activeGoals.Add(goalComp);
        }

        private void BuildObstacles(GeometryMazeLevelData levelData)
        {
            if (levelData.obstacles == null) return;
            for (int i = 0; i < levelData.obstacles.Count; i++)
            {
                MazeObstacleDefinition obsDef = levelData.obstacles[i];
                GameObject obsObj = new GameObject($"Obstacle_{i + 1}");
                obsObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazeObstacle obsComp = obsObj.AddComponent<GeometryMazeObstacle>();
                obsComp.Initialize(obsDef, obstacleSprite != null ? obstacleSprite : wallSprite);
                Vector3 p = obsObj.transform.localPosition;
                p.z = -0.10f;
                obsObj.transform.localPosition = p;
            }
        }

        private void BuildPendulums(GeometryMazeLevelData levelData)
        {
            if (levelData.pendulums == null) return;
            for (int i = 0; i < levelData.pendulums.Count; i++)
            {
                MazePendulumDefinition pendDef = levelData.pendulums[i];
                GameObject pendObj = new GameObject($"CompassPendulum_{i + 1}");
                pendObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazePendulum comp = pendObj.AddComponent<GeometryMazePendulum>();
                comp.Initialize(pendDef, pendulumSprite != null ? pendulumSprite : obstacleSprite);
                Vector3 p = pendObj.transform.localPosition;
                p.z = -0.12f;
                pendObj.transform.localPosition = p;
            }
        }

        private void SpawnBall(
            GeometryMazeLevelData levelData,
            Action<GeometryMazeBallController> onWallHit,
            Action<Vector3> onCloseCallSaved)
        {
            if (ballPrefab == null)
            {
                Debug.LogError("[GeometryMazeBoardBuilder] Ball Prefab is not assigned!");
                return;
            }

            bool colorMatch = levelData.hasSecondBall && levelData.requireColorMatchedGoals;
            GeometryMazeBallController ball1 = Instantiate(ballPrefab, spawnedBoardRoot.transform);
            ball1.name = "SteelBall_1";
            ball1.SetBallIdentity(0, Color.white, colorMatch);
            ball1.SetActiveHoles(activeHoles);
            ball1.Initialize(tiltInput, levelData.ballRadius, new Vector3(levelData.startPosition.x, levelData.startPosition.y, 0f));
            ball1.PlayDropIntro(0.05f);
            if (onWallHit != null) ball1.OnWallHit += onWallHit;
            if (onCloseCallSaved != null) ball1.OnCloseCallSaved += onCloseCallSaved;
            activeBalls.Add(ball1);

            if (levelData.hasSecondBall)
            {
                GeometryMazeBallController ball2 = Instantiate(ballPrefab, spawnedBoardRoot.transform);
                ball2.name = "SteelBall_2";
                ball2.SetBallIdentity(1, new Color(1.0f, 0.84f, 0.48f, 1f), colorMatch);
                ball2.SetActiveHoles(activeHoles);
                ball2.Initialize(tiltInput, levelData.ballRadius, new Vector3(levelData.secondStartPosition.x, levelData.secondStartPosition.y, 0f));
                ball2.PlayDropIntro(0.11f);
                if (onWallHit != null) ball2.OnWallHit += onWallHit;
                if (onCloseCallSaved != null) ball2.OnCloseCallSaved += onCloseCallSaved;
                activeBalls.Add(ball2);
            }
        }

        private void BuildAcrylicLidOverlay(GeometryMazeLevelData levelData)
        {
            if (acrylicLidSprite == null || spawnedBoardRoot == null) return;

            GameObject lidObj = new GameObject("AcrylicLidGlare");
            lidObj.transform.SetParent(spawnedBoardRoot.transform, false);
            lidObj.transform.localPosition = new Vector3(-0.34f, 0.58f, -0.44f);

            Vector2 size = levelData.trayInnerSize + new Vector2(0.55f, 0.55f);
            float sx = size.x / Mathf.Max(0.1f, acrylicLidSprite.bounds.size.x);
            float sy = size.y / Mathf.Max(0.1f, acrylicLidSprite.bounds.size.y);
            lidBaseScale = new Vector3(sx, sy, 1f);
            lidObj.transform.localScale = lidBaseScale * 1.05f;
            lidIntroTimer = 0.42f;

            acrylicLidRenderer = lidObj.AddComponent<SpriteRenderer>();
            acrylicLidRenderer.sprite = acrylicLidSprite;
            acrylicLidRenderer.color = new Color(1f, 1f, 1f, 0.95f);
            acrylicLidRenderer.sortingOrder = 12;

            Shader sweepShader = GeometryMazeCosmetics.LoadShader("GeometryBoxMaze/Shaders/GeometryMaze_AcrylicSweep", "GeometryBoxMaze/AcrylicLidSweep");
            if (sweepShader != null)
            {
                if (acrylicMaterial == null)
                {
                    acrylicMaterial = new Material(sweepShader);
                    acrylicMaterial.name = "GeometryMaze_AcrylicSweep_Inst";
                }
                acrylicLidRenderer.sharedMaterial = acrylicMaterial;
            }

            BuildTrayCornerSticker(levelData);
        }

        private void BuildTrayCornerSticker(GeometryMazeLevelData levelData)
        {
            if (spawnedBoardRoot == null || levelData == null) return;

            GameObject stickerRoot = new GameObject("TrayCornerSticker");
            stickerRoot.transform.SetParent(spawnedBoardRoot.transform, false);
            stickerRoot.transform.localPosition = new Vector3(
                levelData.trayInnerSize.x * 0.5f - 0.34f,
                levelData.trayInnerSize.y * 0.5f + 0.32f,
                -0.48f);
            stickerRoot.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);

            GameObject backObj = new GameObject("BadgeRim");
            backObj.transform.SetParent(stickerRoot.transform, false);
            backObj.transform.localScale = Vector3.one * 0.44f;
            trayStickerBackingSr = backObj.AddComponent<SpriteRenderer>();
            trayStickerBackingSr.sprite = circleSprite != null ? circleSprite : GeometryMazeRuntimeSprites.GetCircleSprite();
            trayStickerBackingSr.sortingOrder = 14;

            GameObject coreObj = new GameObject("BadgeStar");
            coreObj.transform.SetParent(stickerRoot.transform, false);
            coreObj.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            coreObj.transform.localScale = Vector3.one * 0.32f;
            trayStickerCoreSr = coreObj.AddComponent<SpriteRenderer>();
            trayStickerCoreSr.sprite = goldPinSprite != null ? goldPinSprite : GeometryMazeRuntimeSprites.GetSparkStarSprite();
            trayStickerCoreSr.sortingOrder = 15;

            RefreshTrayStickerVisual();
        }

        private void RefreshTrayStickerVisual()
        {
            if (trayStickerBackingSr == null || trayStickerCoreSr == null) return;
            bool hasSticker = GeometryMazeCosmetics.TryGetEquippedSticker(GeometryMazeProgress.TotalStarsEarnedQuick, out StickerBadgeDefinition st);
            trayStickerBackingSr.enabled = hasSticker;
            trayStickerCoreSr.enabled = hasSticker;
            if (hasSticker)
            {
                trayStickerBackingSr.color = new Color(st.secondaryColor.r, st.secondaryColor.g, st.secondaryColor.b, 0.94f);
                trayStickerCoreSr.color = st.accentColor;
            }
        }

        public void ApplyEquippedThemeTints()
        {
            BoxThemeDefinition theme = GeometryMazeCosmetics.GetEquippedTheme();
            bool isClassic = theme.id == "classic_camlin" || currentLevel == null;

            if (deskBackdropRenderer != null)
            {
                deskBackdropRenderer.color = (isClassic && currentLevel != null)
                    ? Color.Lerp(theme.deskTint, Color.Lerp(currentLevel.outerFrameColor, Color.white, 0.52f), 0.14f)
                    : theme.deskTint;
            }

            if (innerTrayFloorSr != null && currentLevel != null)
            {
                innerTrayFloorSr.color = isClassic ? currentLevel.trayColor : theme.trayTint;
            }
            if (outerPlasticFrameSr != null && currentLevel != null)
            {
                outerPlasticFrameSr.color = isClassic ? currentLevel.outerFrameColor : theme.frameTint;
            }

            Color wallCol = (currentLevel != null && isClassic) ? currentLevel.wallColor : theme.wallTint;
            for (int i = 0; i < mazeWallTopRenderers.Count; i++)
            {
                if (mazeWallTopRenderers[i] != null) mazeWallTopRenderers[i].color = wallCol;
            }
            Color extrudeCol = Color.Lerp(wallCol, new Color(0.18f, 0.28f, 0.42f, 1f), 0.38f);
            for (int i = 0; i < mazeWallExtrudeRenderers.Count; i++)
            {
                if (mazeWallExtrudeRenderers[i] != null) mazeWallExtrudeRenderers[i].color = extrudeCol;
            }
            RefreshTrayStickerVisual();
        }

        private static GameObject CreateSlicedSprite(string name, Transform parent, Vector3 pos, Vector2 size, Sprite sprite, Color color, int order)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            if (sprite != null)
            {
                sr.sprite = sprite;
                sr.drawMode = SpriteDrawMode.Sliced;
                sr.size = size;
            }
            sr.color = color;
            sr.sortingOrder = order;
            return obj;
        }

        private static void CreateSimpleSprite(string name, Transform parent, Vector3 pos, Vector2 scale, Sprite sprite, Color color, int order)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
        }

        public bool ActivatePathGuide()
        {
            if (spawnedBoardRoot == null || currentLevel == null) return false;
            if (pathGuideActive) return false;

            pathGuideActive = true;
            pathGuideRefreshTimer = 0f;
            RefreshPathGuideVisuals();
            return true;
        }

        public void ClearPathGuide()
        {
            pathGuideActive = false;
            pathGuideRefreshTimer = 0f;
            pathGuideLines.Clear();
            pathSwitchBeacon = null;
            if (pathGuideRoot != null)
            {
                Destroy(pathGuideRoot);
                pathGuideRoot = null;
            }
        }

        private void RefreshPathGuideVisuals()
        {
            if (!pathGuideActive || spawnedBoardRoot == null || currentLevel == null) return;

            if (pathGuideRoot == null)
            {
                pathGuideRoot = new GameObject("PathGuideBoosterRoot");
                pathGuideRoot.transform.SetParent(spawnedBoardRoot.transform, false);
            }

            int usedLines = 0;
            bool showSwitchBeacon = false;
            Vector2 switchBeaconPos = Vector2.zero;
            HashSet<GeometryMazeGoal> assignedGoals = new HashSet<GeometryMazeGoal>();

            for (int i = 0; i < activeBalls.Count; i++)
            {
                GeometryMazeBallController ball = activeBalls[i];
                if (ball == null || ball.IsCapturedInGoal) continue;

                GeometryMazeGoal targetGoal = FindTargetGoalForBall(ball, assignedGoals);
                if (targetGoal == null) continue;
                assignedGoals.Add(targetGoal);

                Vector2 ballPos = ball.transform.localPosition;
                Vector2 goalPos = targetGoal.transform.localPosition;

                bool solved = GeometryMazePathSolver.TryComputeGuideSegments(
                    currentLevel,
                    ballPos,
                    goalPos,
                    activeSwitches,
                    solvedSegmentsScratch,
                    out Vector2 swPos,
                    out bool hasSw);

                if (!solved || solvedSegmentsScratch.Count == 0)
                {
                    solvedSegmentsScratch.Clear();
                    solvedSegmentsScratch.Add(new List<Vector2> { ballPos, goalPos });
                }
                else if (hasSw && !showSwitchBeacon)
                {
                    showSwitchBeacon = true;
                    switchBeaconPos = swPos;
                }

                Material mat = EnsureGuideMaterial(ball.BallIndex == 1 ? 1 : 0);
                Color pathCol = ball.BallIndex == 1
                    ? new Color(1.0f, 0.84f, 0.24f, 0.92f)
                    : new Color(0.18f, 0.92f, 1.0f, 0.92f);

                for (int s = 0; s < solvedSegmentsScratch.Count; s++)
                {
                    List<Vector2> pts = solvedSegmentsScratch[s];
                    if (pts == null || pts.Count < 2) continue;

                    LineRenderer lr = GetOrCreateGuideLine(usedLines++);
                    lr.gameObject.SetActive(true);
                    lr.sharedMaterial = mat;
                    lr.startColor = pathCol;
                    lr.endColor = new Color(pathCol.r, pathCol.g, pathCol.b, 1f);
                    lr.positionCount = pts.Count;
                    for (int p = 0; p < pts.Count; p++)
                    {
                        lr.SetPosition(p, new Vector3(pts[p].x, pts[p].y, -0.02f));
                    }
                }
            }

            for (int k = usedLines; k < pathGuideLines.Count; k++)
            {
                if (pathGuideLines[k] != null) pathGuideLines[k].gameObject.SetActive(false);
            }

            UpdateSwitchBeacon(showSwitchBeacon, switchBeaconPos);
        }

        private GeometryMazeGoal FindTargetGoalForBall(GeometryMazeBallController ball, HashSet<GeometryMazeGoal> assignedGoals)
        {
            GeometryMazeGoal bestFallback = null;
            float bestDistSq = float.MaxValue;
            Vector2 bPos = ball.transform.localPosition;

            for (int i = 0; i < activeGoals.Count; i++)
            {
                GeometryMazeGoal g = activeGoals[i];
                if (g == null || g.IsCompleted) continue;

                if (g.ExpectedBallIndex >= 0 && g.ExpectedBallIndex == ball.BallIndex)
                {
                    return g;
                }
                if (g.ExpectedBallIndex >= 0 && g.ExpectedBallIndex != ball.BallIndex)
                {
                    continue;
                }

                if (assignedGoals.Contains(g)) continue;
                float dSq = ((Vector2)g.transform.localPosition - bPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestFallback = g;
                }
            }
            return bestFallback;
        }

        private LineRenderer GetOrCreateGuideLine(int index)
        {
            while (pathGuideLines.Count <= index)
            {
                GameObject go = new GameObject($"GuidePathLine_{pathGuideLines.Count + 1}");
                go.transform.SetParent(pathGuideRoot.transform, false);
                LineRenderer lr = go.AddComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.textureMode = LineTextureMode.Tile;
                lr.alignment = LineAlignment.TransformZ;
                lr.sortingOrder = 5;
                lr.startWidth = 0.145f;
                lr.endWidth = 0.145f;
                lr.numCornerVertices = 4;
                lr.numCapVertices = 4;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                pathGuideLines.Add(lr);
            }
            return pathGuideLines[index];
        }

        private Material EnsureGuideMaterial(int slot)
        {
            int idx = Mathf.Clamp(slot, 0, pathGuideMaterials.Length - 1);
            if (pathGuideMaterials[idx] == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                Material m = new Material(sh);
                m.mainTexture = GeometryMazeRuntimeSprites.GetDashedGuideTexture();
                m.mainTextureScale = new Vector2(1.55f, 1f);
                pathGuideMaterials[idx] = m;
            }
            return pathGuideMaterials[idx];
        }

        private void UpdateSwitchBeacon(bool visible, Vector2 worldPos)
        {
            if (!visible)
            {
                if (pathSwitchBeacon != null) pathSwitchBeacon.gameObject.SetActive(false);
                return;
            }

            if (pathSwitchBeacon == null)
            {
                GameObject ringGo = new GameObject("GuideSwitchBeacon");
                ringGo.transform.SetParent(pathGuideRoot.transform, false);
                SpriteRenderer sr = ringGo.AddComponent<SpriteRenderer>();
                sr.sprite = GeometryMazeRuntimeSprites.GetDottedRingSprite();
                sr.color = new Color(0.24f, 0.96f, 1f, 0.92f);
                sr.sortingOrder = 5;
                pathSwitchBeacon = ringGo.transform;
            }

            pathSwitchBeacon.gameObject.SetActive(true);
            pathSwitchBeacon.localPosition = new Vector3(worldPos.x, worldPos.y, -0.025f);
        }
    }
}
