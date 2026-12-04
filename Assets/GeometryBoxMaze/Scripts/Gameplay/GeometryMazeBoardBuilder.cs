using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Constructs the visual and physical Geometry Box Maze tray at runtime from LevelData,
    /// complete with classroom wooden desk parallax, metallic hinges & clasp latch,
    /// embossed protractor & ruler markings, acrylic lid glare, 2.5D shifting shadows, pit holes,
    /// collectible Gold Pins, Rubber Eraser bounce pads, Switch Gates, Horseshoe Magnets,
    /// Compass Pendulums, Speed/Sticky Strips, and single or Twin chrome steel marbles.
    /// </summary>
    public class GeometryMazeBoardBuilder : MonoBehaviour
    {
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
        private GameObject spawnedBoardRoot;
        private readonly List<GeometryMazeBallController> activeBalls = new List<GeometryMazeBallController>();
        private readonly List<GeometryMazeHole> activeHoles = new List<GeometryMazeHole>();
        private GeometryMazeLevelData currentLevel;

        public GeometryMazeBallController ActiveBall => activeBalls.Count > 0 ? activeBalls[0] : null;
        public IReadOnlyList<GeometryMazeBallController> ActiveBalls => activeBalls;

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
            Action onPinCollected)
        {
            currentLevel = levelData;
            ClearCurrentBoard();
            EnsureDeskBackdrop();
            if (levelData == null) return;

            spawnedBoardRoot = new GameObject("ActiveMazeBoard");
            spawnedBoardRoot.transform.SetParent(transform, false);

            BuildTrayVisuals(levelData);
            BuildOuterBoundaryWalls(levelData);
            BuildMazeWalls(levelData);
            BuildSurfaceZones(levelData);
            BuildMagnets(levelData);
            BuildHoles(levelData, onHoleFall);
            BuildEraserBumpers(levelData);
            BuildSwitchGates(levelData);
            BuildBonusPins(levelData, onPinCollected);
            BuildStartAndGoal(levelData, onGoalReached);
            BuildObstacles(levelData);
            BuildPendulums(levelData);
            SpawnBall(levelData);
            BuildAcrylicLidOverlay(levelData);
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
            deskBackdropObj.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            float scale = 19.8f / Mathf.Max(1f, deskWoodSprite.bounds.size.y);
            deskBackdropObj.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = deskBackdropObj.AddComponent<SpriteRenderer>();
            sr.sprite = deskWoodSprite;
            sr.sortingOrder = -10;
        }

        private void BuildTrayVisuals(GeometryMazeLevelData levelData)
        {
            GameObject visualHolder = new GameObject("TrayVisuals");
            visualHolder.transform.SetParent(spawnedBoardRoot.transform, false);

            Vector2 inner = levelData.trayInnerSize;

            // Fixed desk shadow beneath Geometry Box + Metallic outer rim + Molded plastic bed
            CreateSlicedSprite("BoxDeskShadow", visualHolder.transform, new Vector2(0.22f, -0.26f), inner + new Vector2(1.20f, 1.20f), trayBaseSprite, new Color(0.02f, 0.01f, 0.01f, 0.62f), -4);
            CreateSlicedSprite("ChromeBoxRim", visualHolder.transform, Vector2.zero, inner + new Vector2(1.04f, 1.04f), trayBaseSprite, new Color(0.76f, 0.81f, 0.87f, 1f), -1);
            CreateSlicedSprite("OuterPlasticFrame", visualHolder.transform, Vector2.zero, inner + new Vector2(0.84f, 0.84f), trayBaseSprite, levelData.outerFrameColor, 0);
            CreateSlicedSprite("InnerTrayFloor", visualHolder.transform, Vector2.zero, inner + new Vector2(0.08f, 0.08f), trayBaseSprite, levelData.trayColor, 1);

            // Silver Geometry Box Hinges (left spine) & Clasp Latch (right edge)
            if (hingeSprite != null)
            {
                float leftX = -(inner.x * 0.5f + 0.56f);
                CreateSimpleSprite("Hinge_Top", visualHolder.transform, new Vector2(leftX, inner.y * 0.30f), new Vector2(0.38f, 0.55f), hingeSprite, Color.white, 7);
                CreateSimpleSprite("Hinge_Bottom", visualHolder.transform, new Vector2(leftX, -inner.y * 0.30f), new Vector2(0.38f, 0.55f), hingeSprite, Color.white, 7);
            }
            if (claspSprite != null)
            {
                float rightX = inner.x * 0.5f + 0.54f;
                CreateSimpleSprite("FrontClaspLatch", visualHolder.transform, new Vector2(rightX, 0f), new Vector2(0.55f, 0.55f), claspSprite, Color.white, 7);
            }

            // Delicate embossed Protractor watermark inside tray floor
            if (protractorSprite != null)
            {
                GameObject prot = new GameObject("ProtractorWatermark");
                prot.transform.SetParent(visualHolder.transform, false);
                prot.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                float scale = (inner.x * 0.62f) / Mathf.Max(0.1f, protractorSprite.bounds.size.x);
                prot.transform.localScale = new Vector3(scale, scale, 1f);
                SpriteRenderer sr = prot.AddComponent<SpriteRenderer>();
                sr.sprite = protractorSprite;
                sr.color = new Color(1f, 1f, 1f, 0.65f);
                sr.sortingOrder = 2;
            }

            // Geometry Box cm-ruler engraving along top & left rim
            if (rulerSprite != null)
            {
                GameObject topRuler = new GameObject("TopRulerStrip");
                topRuler.transform.SetParent(visualHolder.transform, false);
                topRuler.transform.localPosition = new Vector3(0f, inner.y * 0.5f + 0.22f, 0f);
                float rulerWidthWorld = rulerSprite.bounds.size.x;
                topRuler.transform.localScale = new Vector3((inner.x * 0.88f) / Mathf.Max(0.1f, rulerWidthWorld), 0.34f, 1f);
                SpriteRenderer srTop = topRuler.AddComponent<SpriteRenderer>();
                srTop.sprite = rulerSprite;
                srTop.color = new Color(1f, 1f, 1f, 0.78f);
                srTop.sortingOrder = 2;

                GameObject leftRuler = new GameObject("LeftRulerStrip");
                leftRuler.transform.SetParent(visualHolder.transform, false);
                leftRuler.transform.localPosition = new Vector3(-inner.x * 0.5f - 0.22f, 0f, 0f);
                leftRuler.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                leftRuler.transform.localScale = new Vector3((inner.y * 0.88f) / Mathf.Max(0.1f, rulerWidthWorld), 0.34f, 1f);
                SpriteRenderer srLeft = leftRuler.AddComponent<SpriteRenderer>();
                srLeft.sprite = rulerSprite;
                srLeft.color = new Color(1f, 1f, 1f, 0.72f);
                srLeft.sortingOrder = 2;
            }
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

        private void CreateWallObject(string name, Transform parent, Vector2 pos, Vector2 size, float rotDeg, Color tint, bool addDropShadow)
        {
            if (addDropShadow)
            {
                GameObject shadow = CreateSlicedSprite($"{name}_Shadow", parent, pos + new Vector2(0.08f, -0.09f), size, wallSprite, new Color(0.04f, 0.08f, 0.16f, 0.30f), 4);
                shadow.transform.localRotation = Quaternion.Euler(0f, 0f, rotDeg);
            }

            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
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
                holeObj.transform.localPosition = new Vector3(h.position.x, h.position.y, 0f);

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
                GameObject sh = CreateSlicedSprite($"Eraser_{i + 1}_Shadow", spawnedBoardRoot.transform, b.position + new Vector2(0.08f, -0.09f), b.size, wallSprite, new Color(0.05f, 0.05f, 0.12f, 0.28f), 4);
                sh.transform.localRotation = Quaternion.Euler(0f, 0f, b.rotationDeg);

                GameObject obj = new GameObject($"EraserBumper_{i + 1}");
                obj.transform.SetParent(spawnedBoardRoot.transform, false);
                obj.transform.localPosition = new Vector3(b.position.x, b.position.y, 0f);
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
                magObj.transform.localPosition = new Vector3(m.position.x, m.position.y, 0f);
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

                // Create Sliding Gate Barrier
                GameObject gateObj = new GameObject($"LockedGate_{i + 1}");
                gateObj.transform.SetParent(spawnedBoardRoot.transform, false);
                gateObj.transform.localPosition = new Vector3(sg.gatePosition.x, sg.gatePosition.y, 0f);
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

                // Create Pressure Switch Plate
                GameObject swObj = new GameObject($"SwitchPlate_{i + 1}");
                swObj.transform.SetParent(spawnedBoardRoot.transform, false);
                swObj.transform.localPosition = new Vector3(sg.switchPosition.x, sg.switchPosition.y, 0f);
                swObj.AddComponent<SpriteRenderer>();
                swObj.AddComponent<CircleCollider2D>();
                GeometryMazeSwitchGate sw = swObj.AddComponent<GeometryMazeSwitchGate>();
                sw.Initialize(gateObj, switchSprite != null ? switchSprite : circleSprite);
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
                pinObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);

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
            startPad.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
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
            goalObj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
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
            }
        }

        private void SpawnBall(GeometryMazeLevelData levelData)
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
            activeBalls.Add(ball1);

            if (levelData.hasSecondBall)
            {
                GeometryMazeBallController ball2 = Instantiate(ballPrefab, spawnedBoardRoot.transform);
                ball2.name = "SteelBall_2";
                ball2.SetBallIdentity(1, new Color(1.0f, 0.84f, 0.48f, 1f));
                ball2.SetActiveHoles(activeHoles);
                ball2.Initialize(tiltInput, levelData.ballRadius, new Vector3(levelData.secondStartPosition.x, levelData.secondStartPosition.y, 0f));
                activeBalls.Add(ball2);
            }
        }

        private void BuildAcrylicLidOverlay(GeometryMazeLevelData levelData)
        {
            if (acrylicLidSprite == null || spawnedBoardRoot == null) return;

            GameObject lidObj = new GameObject("AcrylicLidGlare");
            lidObj.transform.SetParent(spawnedBoardRoot.transform, false);
            lidObj.transform.localPosition = Vector3.zero;

            Vector2 size = levelData.trayInnerSize + new Vector2(0.55f, 0.55f);
            float sx = size.x / Mathf.Max(0.1f, acrylicLidSprite.bounds.size.x);
            float sy = size.y / Mathf.Max(0.1f, acrylicLidSprite.bounds.size.y);
            lidObj.transform.localScale = new Vector3(sx, sy, 1f);

            SpriteRenderer sr = lidObj.AddComponent<SpriteRenderer>();
            sr.sprite = acrylicLidSprite;
            sr.color = new Color(1f, 1f, 1f, 0.72f);
            sr.sortingOrder = 12;
        }

        private static GameObject CreateSlicedSprite(string name, Transform parent, Vector2 pos, Vector2 size, Sprite sprite, Color color, int order)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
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

        private static void CreateSimpleSprite(string name, Transform parent, Vector2 pos, Vector2 scale, Sprite sprite, Color color, int order)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            obj.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
        }
    }
}
