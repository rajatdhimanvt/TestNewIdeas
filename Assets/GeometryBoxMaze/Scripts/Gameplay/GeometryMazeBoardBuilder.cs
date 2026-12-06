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

        [Header("Prefabs & Tilt Source")]
        [SerializeField] private GeometryMazeBallController ballPrefab;
        [SerializeField] private GeometryMazeTiltInput tiltInput;

        private GameObject deskBackdropObj;
        private SpriteRenderer deskBackdropRenderer;
        private GameObject spawnedBoardRoot;
        private SpriteRenderer acrylicLidRenderer;
        private Material acrylicMaterial;
        private MaterialPropertyBlock acrylicPropBlock;
        private Transform tiltCompassDot;
        private SpriteRenderer tiltCompassDotSr;
        private SpriteRenderer innerTrayFloorSr;
        private SpriteRenderer outerPlasticFrameSr;

        private readonly List<GeometryMazeBallController> activeBalls = new List<GeometryMazeBallController>();
        private readonly List<GeometryMazeHole> activeHoles = new List<GeometryMazeHole>();
        private readonly List<TiltShadowEntry> tiltReactiveShadows = new List<TiltShadowEntry>();
        private readonly List<SpriteRenderer> mazeWallTopRenderers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> mazeWallExtrudeRenderers = new List<SpriteRenderer>();
        private GeometryMazeLevelData currentLevel;

        private static readonly int PropTiltXY = Shader.PropertyToID("_TiltXY");

        public GeometryMazeBallController ActiveBall => activeBalls.Count > 0 ? activeBalls[0] : null;
        public IReadOnlyList<GeometryMazeBallController> ActiveBalls => activeBalls;
        public Transform BoardRoot => spawnedBoardRoot != null ? spawnedBoardRoot.transform : null;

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
            Sprite stickyStrip = null)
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
            tiltReactiveShadows.Clear();
            mazeWallTopRenderers.Clear();
            mazeWallExtrudeRenderers.Clear();
            acrylicLidRenderer = null;
            tiltCompassDot = null;
            tiltCompassDotSr = null;
            innerTrayFloorSr = null;
            outerPlasticFrameSr = null;
        }

        public void ReviveBallsFromFail()
        {
            for (int i = 0; i < activeHoles.Count; i++)
            {
                if (activeHoles[i] != null) activeHoles[i].ResetTrigger();
            }

            for (int i = 0; i < activeBalls.Count; i++)
            {
                if (activeBalls[i] != null) activeBalls[i].ReviveAtSafeSpot();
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

            Vector2 tilt = tiltInput != null ? Vector2.ClampMagnitude(tiltInput.CurrentTilt, 1.35f) : Vector2.zero;

            // 1. Dynamic tilt-driven drop shadows on tray walls
            Vector3 shadowShift = new Vector3(-tilt.x * 0.055f, -tilt.y * 0.055f, 0f);
            for (int i = 0; i < tiltReactiveShadows.Count; i++)
            {
                if (tiltReactiveShadows[i].tf != null)
                {
                    tiltReactiveShadows[i].tf.localPosition = tiltReactiveShadows[i].baseLocalPos + shadowShift;
                }
            }

            // 2. Live board-center gravity indicator dot
            if (tiltCompassDot != null)
            {
                tiltCompassDot.localPosition = new Vector3(tilt.x * 0.34f, tilt.y * 0.34f, 0f);
                if (tiltCompassDotSr != null)
                {
                    float mag = Mathf.Clamp01(tilt.magnitude);
                    tiltCompassDotSr.color = Color.Lerp(new Color(0.24f, 0.78f, 1f, 0.25f), new Color(0.18f, 0.96f, 0.56f, 0.55f), mag);
                }
            }

            // 3. Acrylic glass glare shader sweep
            if (acrylicLidRenderer != null && acrylicMaterial != null)
            {
                if (acrylicPropBlock == null) acrylicPropBlock = new MaterialPropertyBlock();
                acrylicLidRenderer.GetPropertyBlock(acrylicPropBlock);
                acrylicPropBlock.SetVector(PropTiltXY, new Vector4(tilt.x, tilt.y, 0f, 0f));
                acrylicLidRenderer.SetPropertyBlock(acrylicPropBlock);
            }
        }

        private void EnsureDeskBackdrop()
        {
            if (deskBackdropObj != null)
            {
                deskBackdropObj.SetActive(true);
                return;
            }
            if (deskWoodSprite == null) return;

            deskBackdropObj = new GameObject("ClassroomDeskBackdrop");
            deskBackdropObj.transform.SetParent(transform, false);
            deskBackdropObj.transform.localPosition = new Vector3(0f, 0.25f, 0.95f);
            float scale = 25.5f / Mathf.Max(1f, deskWoodSprite.bounds.size.y);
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

            CreateSlicedSprite("BoxDeskShadow", visualHolder.transform, new Vector3(0.26f, -0.30f, 0.22f), inner + new Vector2(1.24f, 1.24f), trayBaseSprite, new Color(0.02f, 0.01f, 0.01f, 0.65f), -4);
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
            for (int i = 0; i < levelData.walls.Count; i++)
            {
                MazeWallDefinition w = levelData.walls[i];
                CreateWallObject($"MazeWall_{i + 1}", spawnedBoardRoot.transform, w.position, w.size, w.rotationDeg, levelData.wallColor, true);
            }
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
            for (int i = 0; i < levelData.breakableWalls.Count; i++)
            {
                GameObject bObj = new GameObject($"ChalkWall_{i + 1}");
                bObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazeBreakableWall bw = bObj.AddComponent<GeometryMazeBreakableWall>();
                bw.Initialize(levelData.breakableWalls[i], wallSprite);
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
            for (int i = 0; i < levelData.oneWayGates.Count; i++)
            {
                GameObject oObj = new GameObject($"OneWayValve_{i + 1}");
                oObj.transform.SetParent(spawnedBoardRoot.transform, false);
                GeometryMazeOneWayGate gate = oObj.AddComponent<GeometryMazeOneWayGate>();
                gate.Initialize(levelData.oneWayGates[i], speedStripSprite != null ? speedStripSprite : wallSprite);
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

            SpawnStartPad("StartPad_1", levelData.startPosition, pocketRadius, new Color(0.18f, 0.52f, 0.92f, 0.34f));
            SpawnGoalCup("GoalPocket_1", levelData.goalPosition, pocketRadius, Color.white, onGoalReached);

            if (levelData.hasSecondBall)
            {
                SpawnStartPad("StartPad_2", levelData.secondStartPosition, pocketRadius, new Color(0.95f, 0.68f, 0.16f, 0.36f));
                SpawnGoalCup("GoalPocket_2", levelData.secondGoalPosition, pocketRadius, new Color(1f, 0.92f, 0.72f, 1f), onGoalReached);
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

        private void SpawnGoalCup(string goalName, Vector2 pos, float pocketRadius, Color tint, Action<GeometryMazeBallController, Vector3> onGoalReached)
        {
            GameObject goalObj = new GameObject(goalName);
            goalObj.transform.SetParent(spawnedBoardRoot.transform, false);
            goalObj.transform.localPosition = new Vector3(pos.x, pos.y, 0.005f);
            SpriteRenderer goalSr = goalObj.AddComponent<SpriteRenderer>();
            goalSr.sprite = goalSprite;
            goalSr.color = tint;
            goalSr.sortingOrder = 4;

            GeometryMazeGoal goalComp = goalObj.AddComponent<GeometryMazeGoal>();
            goalComp.Initialize(pocketRadius, circleSprite, onGoalReached);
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

            GeometryMazeBallController ball1 = Instantiate(ballPrefab, spawnedBoardRoot.transform);
            ball1.name = "SteelBall_1";
            ball1.SetBallIdentity(0, Color.white);
            ball1.SetActiveHoles(activeHoles);
            ball1.Initialize(tiltInput, levelData.ballRadius, new Vector3(levelData.startPosition.x, levelData.startPosition.y, 0f));
            if (onWallHit != null) ball1.OnWallHit += onWallHit;
            if (onCloseCallSaved != null) ball1.OnCloseCallSaved += onCloseCallSaved;
            activeBalls.Add(ball1);

            if (levelData.hasSecondBall)
            {
                GeometryMazeBallController ball2 = Instantiate(ballPrefab, spawnedBoardRoot.transform);
                ball2.name = "SteelBall_2";
                ball2.SetBallIdentity(1, new Color(1.0f, 0.84f, 0.48f, 1f));
                ball2.SetActiveHoles(activeHoles);
                ball2.Initialize(tiltInput, levelData.ballRadius, new Vector3(levelData.secondStartPosition.x, levelData.secondStartPosition.y, 0f));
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
            lidObj.transform.localPosition = new Vector3(0f, 0f, -0.26f);

            Vector2 size = levelData.trayInnerSize + new Vector2(0.55f, 0.55f);
            float sx = size.x / Mathf.Max(0.1f, acrylicLidSprite.bounds.size.x);
            float sy = size.y / Mathf.Max(0.1f, acrylicLidSprite.bounds.size.y);
            lidObj.transform.localScale = new Vector3(sx, sy, 1f);

            acrylicLidRenderer = lidObj.AddComponent<SpriteRenderer>();
            acrylicLidRenderer.sprite = acrylicLidSprite;
            acrylicLidRenderer.color = new Color(1f, 1f, 1f, 0.72f);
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
        }

        public void ApplyEquippedThemeTints()
        {
            BoxThemeDefinition theme = GeometryMazeCosmetics.GetEquippedTheme();
            bool isClassic = theme.id == "classic_camlin" || currentLevel == null;

            if (deskBackdropRenderer != null)
            {
                deskBackdropRenderer.color = theme.deskTint;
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
    }
}
