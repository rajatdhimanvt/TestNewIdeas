using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Procedural Recursive-Backtracker labyrinth generator for Geometry Box Tilt Maze.
    /// Produces genuine multi-path winding childhood geometry-box puzzles with merged plastic
    /// walls, BFS-verified solvable Switch Gates, fair corner/dead-end pit holes, collectible
    /// Gold Pins, Eraser Bumpers, and optional dynamic obstacles.
    /// </summary>
    public static class GeometryMazeGenerator
    {
        public struct GenerationConfig
        {
            public int levelNumber;
            public string levelName;
            public string difficultyLabel;
            public string modeLabel;
            public int cols;
            public int rows;
            public int seed;
            public int holeCount;
            public int pinCount;
            public bool includeEraserBumper;
            public bool includeSwitchGate;
            public bool includeMovingSlider;
            public bool includeSpinner;
            public bool includeMagnet;
            public bool includePendulum;
            public bool includeSpeedStrip;
            public bool includeStickyStrip;
            public bool includeSecondBall;
            public bool requireColorMatchedGoals;
            public bool includePortalPair;
            public bool includeBreakableWall;
            public bool includeRotatingBridge;
            public bool includeOneWayGate;
            public bool includeSlingshot;
            public float threeStarTime;
            public float twoStarTime;
            public float timeTrialLimit;
            public Color trayColor;
            public Color outerFrameColor;
            public Color wallColor;
        }

        public static GeometryMazeLevelData CreateRuntimeLevel(GenerationConfig cfg)
        {
            GeometryMazeLevelData data = ScriptableObject.CreateInstance<GeometryMazeLevelData>();
            PopulateLevelData(data, cfg);
            return data;
        }

        public static void PopulateLevelData(GeometryMazeLevelData asset, GenerationConfig cfg)
        {
            if (asset == null) return;

            int cols = Mathf.Clamp(cfg.cols, 4, 8);
            int rows = Mathf.Clamp(cfg.rows, 5, 12);
            Vector2 traySize = new Vector2(7.6f, 11.6f);
            float cellW = traySize.x / cols;
            float cellH = traySize.y / rows;
            float wallThick = cols >= 7 ? 0.16f : 0.19f;
            float ballRadius = cols >= 7 ? 0.21f : (cols >= 6 ? 0.23f : 0.25f);

            asset.levelNumber = cfg.levelNumber;
            asset.levelName = string.IsNullOrEmpty(cfg.levelName) ? $"Labyrinth #{cfg.seed % 1000}" : cfg.levelName;
            asset.difficultyLabel = cfg.difficultyLabel;
            asset.modeLabel = cfg.modeLabel;
            asset.trayInnerSize = traySize;
            asset.trayColor = cfg.trayColor;
            asset.outerFrameColor = cfg.outerFrameColor;
            asset.wallColor = cfg.wallColor;
            asset.threeStarTime = cfg.threeStarTime;
            asset.twoStarTime = cfg.twoStarTime;
            asset.timeTrialLimit = cfg.timeTrialLimit;
            asset.ballRadius = ballRadius;
            asset.walls = new List<MazeWallDefinition>();
            asset.holes = new List<MazeHoleDefinition>();
            asset.obstacles = new List<MazeObstacleDefinition>();
            asset.bonusPins = new List<Vector2>();
            asset.eraserBumpers = new List<MazeBumperDefinition>();
            asset.switchGates = new List<MazeSwitchGateDefinition>();
            asset.magnets = new List<MazeMagnetDefinition>();
            asset.pendulums = new List<MazePendulumDefinition>();
            asset.surfaceZones = new List<MazeSurfaceZoneDefinition>();
            asset.portalPairs = new List<MazePortalPairDefinition>();
            asset.breakableWalls = new List<MazeBreakableWallDefinition>();
            asset.rotatingBridges = new List<MazeRotatingBridgeDefinition>();
            asset.oneWayGates = new List<MazeOneWayGateDefinition>();
            asset.slingshots = new List<MazeSlingshotDefinition>();
            asset.hasSecondBall = cfg.includeSecondBall;
            asset.requireColorMatchedGoals = cfg.includeSecondBall && cfg.requireColorMatchedGoals;

            System.Random rng = new System.Random(cfg.seed);

            bool[,] vWalls = new bool[Mathf.Max(1, cols - 1), rows];
            bool[,] hWalls = new bool[cols, Mathf.Max(1, rows - 1)];
            for (int c = 0; c < cols - 1; c++)
                for (int r = 0; r < rows; r++)
                    vWalls[c, r] = true;
            for (int c = 0; c < cols; c++)
                for (int r = 0; r < rows - 1; r++)
                    hWalls[c, r] = true;

            // 1. Recursive Backtracker DFS carving from bottom-left cell
            Vector2Int startCell = new Vector2Int(0, 0);
            CarvePerfectMaze(startCell, cols, rows, vWalls, hWalls, rng);

            // Optional 2x2 central pocket for spinner obstacle (before BFS so connectivity remains valid)
            Vector2Int spinnerCorner = new Vector2Int(-1, -1);
            if (cfg.includeSpinner && cols >= 6 && rows >= 8)
            {
                int sc = cols / 2 - 1;
                int sr = rows / 2 - 1;
                vWalls[sc, sr] = false;
                vWalls[sc, sr + 1] = false;
                hWalls[sc, sr] = false;
                hWalls[sc + 1, sr] = false;
                spinnerCorner = new Vector2Int(sc, sr);
            }

            // Optional 2x2 upper-mid pocket for swinging Compass Pendulum
            Vector2Int pendulumCorner = new Vector2Int(-1, -1);
            if (cfg.includePendulum && cols >= 5 && rows >= 7)
            {
                int pc = Mathf.Clamp(cols / 2 - 1, 0, cols - 2);
                int pr = cfg.includeSpinner ? Mathf.Clamp(rows - 3, 1, rows - 2) : Mathf.Clamp(rows / 2, 1, rows - 2);
                if (pc != spinnerCorner.x || Mathf.Abs(pr - spinnerCorner.y) >= 2)
                {
                    vWalls[pc, pr] = false;
                    vWalls[pc, pr + 1] = false;
                    hWalls[pc, pr] = false;
                    hWalls[pc + 1, pr] = false;
                    pendulumCorner = new Vector2Int(pc, pr);
                }
            }

            // 2. Compute BFS distances & choose deep Goal cell in upper rows
            Dictionary<Vector2Int, int> distMap = ComputeBfsDistances(startCell, cols, rows, vWalls, hWalls, out Dictionary<Vector2Int, Vector2Int> parents);
            Vector2Int goalCell = ChooseFarGoalCell(startCell, cols, rows, distMap);

            asset.startPosition = CellCenter(startCell, cols, rows, traySize);
            asset.goalPosition = CellCenter(goalCell, cols, rows, traySize);

            // Track reserved cells so pins/holes/bumpers never collide unfairly
            HashSet<Vector2Int> reservedCells = new HashSet<Vector2Int> { startCell, goalCell };
            if (spinnerCorner.x >= 0)
            {
                reservedCells.Add(spinnerCorner);
                reservedCells.Add(spinnerCorner + Vector2Int.right);
                reservedCells.Add(spinnerCorner + Vector2Int.up);
                reservedCells.Add(spinnerCorner + Vector2Int.one);
            }
            if (pendulumCorner.x >= 0)
            {
                reservedCells.Add(pendulumCorner);
                reservedCells.Add(pendulumCorner + Vector2Int.right);
                reservedCells.Add(pendulumCorner + Vector2Int.up);
                reservedCells.Add(pendulumCorner + Vector2Int.one);
            }

            if (cfg.includeSecondBall)
            {
                Vector2Int start2Cell = new Vector2Int(cols - 1, 0);
                if (reservedCells.Contains(start2Cell)) start2Cell = new Vector2Int(Mathf.Max(1, cols - 2), 0);

                Vector2Int goal2Cell = new Vector2Int(0, rows - 1);
                if (goal2Cell == goalCell || Vector2Int.Distance(goal2Cell, goalCell) < 2f || reservedCells.Contains(goal2Cell))
                {
                    goal2Cell = new Vector2Int(cols - 1, rows - 2);
                    if (goal2Cell == goalCell) goal2Cell = new Vector2Int(0, Mathf.Max(2, rows - 2));
                }

                asset.secondStartPosition = CellCenter(start2Cell, cols, rows, traySize);
                asset.secondGoalPosition = CellCenter(goal2Cell, cols, rows, traySize);
                reservedCells.Add(start2Cell);
                reservedCells.Add(goal2Cell);
            }
            else
            {
                asset.secondStartPosition = new Vector2(2.4f, -4.6f);
                asset.secondGoalPosition = new Vector2(-2.4f, 4.6f);
            }

            // 3. Optional Switch Gate on the final edge entering goalCell
            if (cfg.includeSwitchGate && parents.TryGetValue(goalCell, out Vector2Int gatePrev))
            {
                // Find all cells still reachable from startCell if edge (gatePrev <-> goalCell) is blocked
                Dictionary<Vector2Int, int> distWithoutGoalEdge = ComputeBfsDistances(
                    startCell, cols, rows, vWalls, hWalls, out _, blockedA: gatePrev, blockedB: goalCell);

                Vector2Int bestSwitchCell = new Vector2Int(-1, -1);
                int bestSwitchDist = -1;
                foreach (var kv in distWithoutGoalEdge)
                {
                    if (reservedCells.Contains(kv.Key)) continue;
                    int deg = CountOpenNeighbors(kv.Key, cols, rows, vWalls, hWalls);
                    int score = kv.Value + (deg == 1 ? 4 : 0); // Prefer rewarding dead ends
                    if (score > bestSwitchDist)
                    {
                        bestSwitchDist = score;
                        bestSwitchCell = kv.Key;
                    }
                }

                if (bestSwitchCell.x >= 0)
                {
                    reservedCells.Add(bestSwitchCell);
                    Vector2 gateMid = (CellCenter(gatePrev, cols, rows, traySize) + CellCenter(goalCell, cols, rows, traySize)) * 0.5f;
                    bool verticalPassage = Mathf.Abs(goalCell.y - gatePrev.y) > 0;
                    Vector2 gateSize = verticalPassage
                        ? new Vector2(Mathf.Max(0.45f, cellW - wallThick * 0.5f), wallThick * 1.15f)
                        : new Vector2(wallThick * 1.15f, Mathf.Max(0.45f, cellH - wallThick * 0.5f));
                    float gateRot = verticalPassage ? 0f : 90f;

                    asset.switchGates.Add(new MazeSwitchGateDefinition(
                        CellCenter(bestSwitchCell, cols, rows, traySize),
                        gateMid,
                        gateSize,
                        gateRot));
                }
            }

            // 4. Optional Rotating Spinner inside 2x2 pocket
            if (spinnerCorner.x >= 0)
            {
                Vector2 arenaCenter = (CellCenter(spinnerCorner, cols, rows, traySize) + CellCenter(spinnerCorner + Vector2Int.one, cols, rows, traySize)) * 0.5f;
                float barLen = Mathf.Min(cellW, cellH) * 1.55f;
                asset.obstacles.Add(MazeObstacleDefinition.CreateSpinner(arenaCenter, new Vector2(barLen, wallThick * 1.15f), 62f));
            }

            // 5. Optional Moving Slider Obstacle across an unused straight open neighbor edge
            if (cfg.includeMovingSlider)
            {
                List<Vector2Int> candidates = new List<Vector2Int>();
                for (int c = 1; c < cols - 1; c++)
                {
                    for (int r = 1; r < rows - 1; r++)
                    {
                        Vector2Int cell = new Vector2Int(c, r);
                        if (reservedCells.Contains(cell)) continue;
                        if (c < cols - 1 && !vWalls[c, r])
                        {
                            candidates.Add(cell);
                        }
                    }
                }

                if (candidates.Count > 0)
                {
                    Vector2Int chosen = candidates[rng.Next(candidates.Count)];
                    reservedCells.Add(chosen);
                    reservedCells.Add(chosen + Vector2Int.right);
                    Vector2 leftPos = CellCenter(chosen, cols, rows, traySize) + new Vector2(-cellW * 0.12f, 0f);
                    Vector2 rightPos = CellCenter(chosen + Vector2Int.right, cols, rows, traySize) + new Vector2(cellW * 0.12f, 0f);
                    Vector2 mid = (leftPos + rightPos) * 0.5f;
                    asset.obstacles.Add(MazeObstacleDefinition.CreateSlider(
                        new Vector2(leftPos.x, mid.y),
                        new Vector2(rightPos.x, mid.y),
                        new Vector2(cellW * 0.58f, wallThick * 1.05f),
                        1.55f));
                }
            }

            // 6. Optional Eraser Bumper tucked gently in open dead-end pocket edges
            if (cfg.includeEraserBumper)
            {
                List<Vector2Int> deadEnds = CollectDeadEnds(cols, rows, vWalls, hWalls, reservedCells);
                if (deadEnds.Count > 0)
                {
                    Vector2Int eCell = deadEnds[rng.Next(deadEnds.Count)];
                    reservedCells.Add(eCell);
                    Vector2 openDir = FindSingleOpenExitDirection(eCell, cols, rows, vWalls, hWalls);
                    Vector2 cPos = CellCenter(eCell, cols, rows, traySize) - openDir * (Mathf.Min(cellW, cellH) * 0.14f);
                    asset.eraserBumpers.Add(new MazeBumperDefinition(
                        cPos,
                        new Vector2(Mathf.Min(cellW, cellH) * 0.62f, wallThick * 1.45f),
                        rng.Next(2) == 0 ? 28f : -28f,
                        8.2f));
                }
            }

            // 7. Merge & Emit Continuous Molded Plastic Walls
            EmitMergedWalls(cols, rows, traySize, wallThick, vWalls, hWalls, asset.walls);

            // 8. Place Fair, Well-Spaced Pit Holes (mostly tucked into dead-ends / off-center side bends)
            int maxHoles = Mathf.Clamp(cfg.holeCount, 0, 5);
            if (maxHoles > 0)
            {
                float holeR = Mathf.Clamp(Mathf.Min(cellW, cellH) * 0.22f, 0.22f, 0.29f);
                List<Vector2Int> holePool = BuildOrderedHoleCandidates(cols, rows, vWalls, hWalls, distMap, reservedCells);
                for (int i = 0; i < holePool.Count && asset.holes.Count < maxHoles; i++)
                {
                    Vector2Int hCell = holePool[i];
                    if (HasNeighborHole(hCell, asset.holes, traySize, cols, rows)) continue;

                    reservedCells.Add(hCell);
                    Vector2 openDir = FindSingleOpenExitDirection(hCell, cols, rows, vWalls, hWalls);
                    // Tuck slightly away from exit when in a dead-end so ball only drops if steered in
                    Vector2 holeCenter = CellCenter(hCell, cols, rows, traySize) - openDir * (Mathf.Min(cellW, cellH) * 0.16f);
                    asset.holes.Add(new MazeHoleDefinition(holeCenter, holeR));
                }
            }

            // 9. Place Collectible Brass Pins (reward exploring off-branch corridors)
            int targetPins = Mathf.Clamp(cfg.pinCount, 0, 5);
            if (targetPins > 0)
            {
                List<Vector2Int> pinPool = new List<Vector2Int>();
                foreach (var kv in distMap)
                {
                    if (!reservedCells.Contains(kv.Key) && kv.Value >= 2)
                    {
                        pinPool.Add(kv.Key);
                    }
                }
                pinPool.Sort((a, b) =>
                {
                    int da = CountOpenNeighbors(a, cols, rows, vWalls, hWalls);
                    int db = CountOpenNeighbors(b, cols, rows, vWalls, hWalls);
                    int cmp = da.CompareTo(db);
                    return cmp != 0 ? cmp : distMap[b].CompareTo(distMap[a]);
                });

                for (int i = 0; i < pinPool.Count && asset.bonusPins.Count < targetPins; i++)
                {
                    Vector2 pos = CellCenter(pinPool[i], cols, rows, traySize);
                    bool tooClose = false;
                    for (int p = 0; p < asset.bonusPins.Count; p++)
                    {
                        if (Vector2.Distance(pos, asset.bonusPins[p]) < 2.2f)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;
                    reservedCells.Add(pinPool[i]);
                    asset.bonusPins.Add(pos);
                }
            }

            // 10. Optional Swinging Compass Pendulum inside dedicated 2x2 pocket
            if (pendulumCorner.x >= 0)
            {
                Vector2 topCenter = (CellCenter(pendulumCorner + Vector2Int.up, cols, rows, traySize)
                                   + CellCenter(pendulumCorner + Vector2Int.one, cols, rows, traySize)) * 0.5f;
                Vector2 pivot = topCenter + new Vector2(0f, cellH * 0.28f);
                float armLen = Mathf.Clamp(cellH * 1.15f, 1.15f, 1.75f);
                asset.pendulums.Add(new MazePendulumDefinition(pivot, armLen, 44f, 2.2f, 0f, 0f));
            }

            // 11. Optional Speed Ruler Strip along an open corridor advancing away from Start
            if (cfg.includeSpeedStrip)
            {
                for (int c = 0; c < cols; c++)
                {
                    bool placed = false;
                    for (int r = 1; r < rows - 1; r++)
                    {
                        Vector2Int a = new Vector2Int(c, r);
                        if (reservedCells.Contains(a)) continue;

                        Vector2Int[] checkDirs = { Vector2Int.up, Vector2Int.right };
                        foreach (Vector2Int d in checkDirs)
                        {
                            Vector2Int b = a + d;
                            if (!IsPassageOpen(a, b, cols, rows, vWalls, hWalls) || reservedCells.Contains(b)) continue;

                            bool forwardB = distMap.TryGetValue(a, out int da) && distMap.TryGetValue(b, out int db) && db > da;
                            Vector2 dirVec = forwardB ? (Vector2)d : -(Vector2)d;
                            float angleDeg = Mathf.Atan2(dirVec.y, dirVec.x) * Mathf.Rad2Deg;
                            Vector2 mid = (CellCenter(a, cols, rows, traySize) + CellCenter(b, cols, rows, traySize)) * 0.5f;
                            float stripLen = (d == Vector2Int.right ? cellW : cellH) * 1.15f;
                            float stripWid = (d == Vector2Int.right ? cellH : cellW) * 0.52f;

                            asset.surfaceZones.Add(new MazeSurfaceZoneDefinition(MazeSurfaceZoneType.SpeedScale, mid, new Vector2(stripLen, stripWid), angleDeg, 32f));
                            reservedCells.Add(a);
                            reservedCells.Add(b);
                            placed = true;
                            break;
                        }
                        if (placed) break;
                    }
                    if (placed) break;
                }
            }

            // 12. Optional Sticky Glue Patch in a corridor junction
            if (cfg.includeStickyStrip)
            {
                foreach (var kv in distMap)
                {
                    if (reservedCells.Contains(kv.Key) || kv.Value < 3) continue;
                    int deg = CountOpenNeighbors(kv.Key, cols, rows, vWalls, hWalls);
                    if (deg >= 2)
                    {
                        reservedCells.Add(kv.Key);
                        asset.surfaceZones.Add(new MazeSurfaceZoneDefinition(
                            MazeSurfaceZoneType.StickyGlue,
                            CellCenter(kv.Key, cols, rows, traySize),
                            new Vector2(cellW * 0.72f, cellH * 0.72f),
                            0f,
                            4.8f));
                        break;
                    }
                }
            }

            // 13. Optional Horseshoe Magnet near a mid-board corridor bend
            if (cfg.includeMagnet)
            {
                foreach (var kv in distMap)
                {
                    if (reservedCells.Contains(kv.Key) || kv.Value < 4) continue;
                    Vector2 pos = CellCenter(kv.Key, cols, rows, traySize);
                    if (Vector2.Distance(pos, asset.goalPosition) < 1.8f) continue;

                    reservedCells.Add(kv.Key);
                    asset.magnets.Add(new MazeMagnetDefinition(pos, radius: Mathf.Clamp(cellW * 1.65f, 1.75f, 2.25f), pullStrength: 15.5f));
                    break;
                }
            }

            // 14. Optional Ink-Drop Portal Pair (bonus fast-travel shortcut between early and upper maze)
            if (cfg.includePortalPair)
            {
                Vector2Int earlyCell = new Vector2Int(-1, -1);
                Vector2Int lateCell = new Vector2Int(-1, -1);
                foreach (var kv in distMap)
                {
                    if (reservedCells.Contains(kv.Key)) continue;
                    if (earlyCell.x < 0 && kv.Value >= 2 && kv.Value <= 5) earlyCell = kv.Key;
                    else if (kv.Value >= 7) lateCell = kv.Key;
                }
                if (earlyCell.x >= 0 && lateCell.x >= 0 && earlyCell != lateCell)
                {
                    reservedCells.Add(earlyCell);
                    reservedCells.Add(lateCell);
                    asset.portalPairs.Add(new MazePortalPairDefinition(
                        CellCenter(earlyCell, cols, rows, traySize),
                        CellCenter(lateCell, cols, rows, traySize),
                        radius: Mathf.Clamp(Mathf.Min(cellW, cellH) * 0.28f, 0.25f, 0.36f)));
                }
            }

            // 15. Optional Breakable Chalk Wall guarding a bonus dead-end pin entrance
            if (cfg.includeBreakableWall)
            {
                List<Vector2Int> deadEnds = CollectDeadEnds(cols, rows, vWalls, hWalls, reservedCells);
                if (deadEnds.Count > 0)
                {
                    Vector2Int bCell = deadEnds[rng.Next(deadEnds.Count)];
                    Vector2 openDir = FindSingleOpenExitDirection(bCell, cols, rows, vWalls, hWalls);
                    if (openDir.sqrMagnitude > 0.5f)
                    {
                        reservedCells.Add(bCell);
                        Vector2 bCenter = CellCenter(bCell, cols, rows, traySize);
                        Vector2 wallPos = bCenter + openDir * ((Mathf.Abs(openDir.x) > 0.5f ? cellW : cellH) * 0.5f);
                        bool verticalSeam = Mathf.Abs(openDir.x) > 0.5f;
                        Vector2 wallSize = verticalSeam
                            ? new Vector2(wallThick * 1.15f, cellH * 0.86f)
                            : new Vector2(cellW * 0.86f, wallThick * 1.15f);
                        asset.breakableWalls.Add(new MazeBreakableWallDefinition(wallPos, wallSize, 0f, 4.6f));
                        asset.bonusPins.Add(bCenter);
                    }
                }
            }

            // 16. Optional One-Way Set-Square Valve aligned cleanly along BFS parent->child direction toward goal
            if (cfg.includeOneWayGate && parents.TryGetValue(goalCell, out Vector2Int gParent) && parents.TryGetValue(gParent, out Vector2Int gGrandParent))
            {
                Vector2 dir = (CellCenter(gParent, cols, rows, traySize) - CellCenter(gGrandParent, cols, rows, traySize));
                if (dir.sqrMagnitude > 0.01f)
                {
                    float angDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    Vector2 mid = (CellCenter(gGrandParent, cols, rows, traySize) + CellCenter(gParent, cols, rows, traySize)) * 0.5f;
                    float span = Mathf.Min(cellW, cellH) * 0.72f;
                    asset.oneWayGates.Add(new MazeOneWayGateDefinition(mid, new Vector2(span * 0.65f, span * 0.82f), angDeg));
                }
            }

            // 17. Optional Rotating Protractor Bridge in a spacious junction
            if (cfg.includeRotatingBridge)
            {
                foreach (var kv in distMap)
                {
                    if (reservedCells.Contains(kv.Key) || kv.Value < 3) continue;
                    if (CountOpenNeighbors(kv.Key, cols, rows, vWalls, hWalls) >= 3)
                    {
                        reservedCells.Add(kv.Key);
                        asset.rotatingBridges.Add(new MazeRotatingBridgeDefinition(
                            CellCenter(kv.Key, cols, rows, traySize),
                            new Vector2(Mathf.Min(cellW, cellH) * 1.12f, wallThick * 1.15f),
                            90f,
                            2.5f,
                            0f));
                        break;
                    }
                }
            }

            // 18. Optional Slingshot: either 45° Corner Bank-Shot OR Forward Pit-Jump Catapult in open 3-cell lane
            if (cfg.includeSlingshot)
            {
                bool placedSlingshot = false;

                // Prefer outer wall of an L-turn so a 45° angled band redirects cleanly into the perpendicular corridor
                foreach (var kv in distMap)
                {
                    Vector2Int cell = kv.Key;
                    if (reservedCells.Contains(cell) || kv.Value < 2) continue;

                    bool up = IsPassageOpen(cell, cell + Vector2Int.up, cols, rows, vWalls, hWalls);
                    bool right = IsPassageOpen(cell, cell + Vector2Int.right, cols, rows, vWalls, hWalls);
                    bool down = IsPassageOpen(cell, cell + Vector2Int.down, cols, rows, vWalls, hWalls);
                    bool left = IsPassageOpen(cell, cell + Vector2Int.left, cols, rows, vWalls, hWalls);

                    int deg = (up ? 1 : 0) + (right ? 1 : 0) + (down ? 1 : 0) + (left ? 1 : 0);
                    if (deg != 2 || (up && down) || (left && right)) continue;

                    Vector2 exitBisect = new Vector2((right ? 1f : (left ? -1f : 0f)), (up ? 1f : (down ? -1f : 0f))).normalized;
                    Vector2 chordTangent = new Vector2(-exitBisect.y, exitBisect.x);
                    Vector2 c = CellCenter(cell, cols, rows, traySize);
                    float cornerPush = Mathf.Min(cellW, cellH) * 0.22f;
                    float bandHalf = Mathf.Min(cellW, cellH) * 0.27f;
                    Vector2 bandMid = c - exitBisect * cornerPush;

                    reservedCells.Add(cell);
                    asset.slingshots.Add(new MazeSlingshotDefinition(
                        bandMid - chordTangent * bandHalf,
                        bandMid + chordTangent * bandHalf,
                        10.6f,
                        isPitJumpCatapult: false));
                    placedSlingshot = true;
                    break;
                }

                // Fallback: place a unidirectional Pit-Jump Catapult across the middle of an open 3-cell straight corridor
                if (!placedSlingshot)
                {
                    foreach (var kv in distMap)
                    {
                        Vector2Int cell = kv.Key;
                        if (reservedCells.Contains(cell) || kv.Value < 2) continue;

                        bool horizCorridor = IsPassageOpen(cell, cell + Vector2Int.left, cols, rows, vWalls, hWalls)
                                             && IsPassageOpen(cell, cell + Vector2Int.right, cols, rows, vWalls, hWalls);
                        bool vertCorridor = IsPassageOpen(cell, cell + Vector2Int.up, cols, rows, vWalls, hWalls)
                                            && IsPassageOpen(cell, cell + Vector2Int.down, cols, rows, vWalls, hWalls);
                        if (!horizCorridor && !vertCorridor) continue;

                        Vector2 c = CellCenter(cell, cols, rows, traySize);
                        float half = Mathf.Min(cellW, cellH) * 0.34f;
                        Vector2 spanAxis = horizCorridor ? Vector2.up : Vector2.right;
                        reservedCells.Add(cell);
                        asset.slingshots.Add(new MazeSlingshotDefinition(
                            c - spanAxis * half,
                            c + spanAxis * half,
                            11.5f,
                            isPitJumpCatapult: true));
                        break;
                    }
                }
            }

            if (cfg.levelNumber > 0 && cfg.levelNumber % 5 == 0)
            {
                ApplySignatureBossLayout(cfg.levelNumber, asset);
            }
        }

        private static void CarvePerfectMaze(Vector2Int start, int cols, int rows, bool[,] vWalls, bool[,] hWalls, System.Random rng)
        {
            bool[,] visited = new bool[cols, rows];
            Stack<Vector2Int> stack = new Stack<Vector2Int>();
            visited[start.x, start.y] = true;
            stack.Push(start);

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            List<int> order = new List<int> { 0, 1, 2, 3 };

            while (stack.Count > 0)
            {
                Vector2Int cur = stack.Peek();
                // Fisher-Yates shuffle
                for (int i = order.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }

                bool carved = false;
                for (int i = 0; i < order.Count; i++)
                {
                    Vector2Int next = cur + dirs[order[i]];
                    if (next.x < 0 || next.x >= cols || next.y < 0 || next.y >= rows || visited[next.x, next.y]) continue;

                    RemoveWallBetween(cur, next, vWalls, hWalls);
                    visited[next.x, next.y] = true;
                    stack.Push(next);
                    carved = true;
                    break;
                }

                if (!carved) stack.Pop();
            }
        }

        private static void RemoveWallBetween(Vector2Int a, Vector2Int b, bool[,] vWalls, bool[,] hWalls)
        {
            if (b.x == a.x + 1) vWalls[a.x, a.y] = false;
            else if (b.x == a.x - 1) vWalls[b.x, b.y] = false;
            else if (b.y == a.y + 1) hWalls[a.x, a.y] = false;
            else if (b.y == a.y - 1) hWalls[b.x, b.y] = false;
        }

        private static bool IsPassageOpen(Vector2Int a, Vector2Int b, int cols, int rows, bool[,] vWalls, bool[,] hWalls)
        {
            if (b.x < 0 || b.x >= cols || b.y < 0 || b.y >= rows) return false;
            if (b.x == a.x + 1) return !vWalls[a.x, a.y];
            if (b.x == a.x - 1) return !vWalls[b.x, b.y];
            if (b.y == a.y + 1) return !hWalls[a.x, a.y];
            if (b.y == a.y - 1) return !hWalls[b.x, b.y];
            return false;
        }

        private static Dictionary<Vector2Int, int> ComputeBfsDistances(
            Vector2Int start,
            int cols,
            int rows,
            bool[,] vWalls,
            bool[,] hWalls,
            out Dictionary<Vector2Int, Vector2Int> parents,
            Vector2Int? blockedA = null,
            Vector2Int? blockedB = null)
        {
            Dictionary<Vector2Int, int> dist = new Dictionary<Vector2Int, int>();
            parents = new Dictionary<Vector2Int, Vector2Int>();
            Queue<Vector2Int> q = new Queue<Vector2Int>();

            dist[start] = 0;
            q.Enqueue(start);
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                int curDist = dist[cur];

                for (int i = 0; i < dirs.Length; i++)
                {
                    Vector2Int nxt = cur + dirs[i];
                    if (!IsPassageOpen(cur, nxt, cols, rows, vWalls, hWalls)) continue;
                    if (blockedA.HasValue && blockedB.HasValue &&
                        ((cur == blockedA.Value && nxt == blockedB.Value) || (cur == blockedB.Value && nxt == blockedA.Value)))
                    {
                        continue;
                    }
                    if (dist.ContainsKey(nxt)) continue;

                    dist[nxt] = curDist + 1;
                    parents[nxt] = cur;
                    q.Enqueue(nxt);
                }
            }
            return dist;
        }

        private static Vector2Int ChooseFarGoalCell(Vector2Int start, int cols, int rows, Dictionary<Vector2Int, int> distMap)
        {
            Vector2Int bestUpper = new Vector2Int(cols - 1, rows - 1);
            int bestUpperDist = -1;
            Vector2Int bestAny = bestUpper;
            int bestAnyDist = -1;

            foreach (var kv in distMap)
            {
                if (kv.Key == start) continue;
                if (kv.Value > bestAnyDist)
                {
                    bestAnyDist = kv.Value;
                    bestAny = kv.Key;
                }
                if (kv.Key.y >= rows - 2 && kv.Value > bestUpperDist)
                {
                    bestUpperDist = kv.Value;
                    bestUpper = kv.Key;
                }
            }
            return bestUpperDist > 0 ? bestUpper : bestAny;
        }

        private static int CountOpenNeighbors(Vector2Int c, int cols, int rows, bool[,] vWalls, bool[,] hWalls)
        {
            int count = 0;
            if (IsPassageOpen(c, c + Vector2Int.up, cols, rows, vWalls, hWalls)) count++;
            if (IsPassageOpen(c, c + Vector2Int.right, cols, rows, vWalls, hWalls)) count++;
            if (IsPassageOpen(c, c + Vector2Int.down, cols, rows, vWalls, hWalls)) count++;
            if (IsPassageOpen(c, c + Vector2Int.left, cols, rows, vWalls, hWalls)) count++;
            return count;
        }

        private static Vector2 FindSingleOpenExitDirection(Vector2Int c, int cols, int rows, bool[,] vWalls, bool[,] hWalls)
        {
            if (IsPassageOpen(c, c + Vector2Int.up, cols, rows, vWalls, hWalls)) return Vector2.up;
            if (IsPassageOpen(c, c + Vector2Int.right, cols, rows, vWalls, hWalls)) return Vector2.right;
            if (IsPassageOpen(c, c + Vector2Int.down, cols, rows, vWalls, hWalls)) return Vector2.down;
            if (IsPassageOpen(c, c + Vector2Int.left, cols, rows, vWalls, hWalls)) return Vector2.left;
            return Vector2.zero;
        }

        private static List<Vector2Int> CollectDeadEnds(int cols, int rows, bool[,] vWalls, bool[,] hWalls, HashSet<Vector2Int> reserved)
        {
            List<Vector2Int> result = new List<Vector2Int>();
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    Vector2Int cell = new Vector2Int(c, r);
                    if (reserved.Contains(cell)) continue;
                    if (CountOpenNeighbors(cell, cols, rows, vWalls, hWalls) == 1)
                    {
                        result.Add(cell);
                    }
                }
            }
            return result;
        }

        private static List<Vector2Int> BuildOrderedHoleCandidates(
            int cols, int rows, bool[,] vWalls, bool[,] hWalls,
            Dictionary<Vector2Int, int> distMap, HashSet<Vector2Int> reserved)
        {
            List<Vector2Int> list = CollectDeadEnds(cols, rows, vWalls, hWalls, reserved);
            // Fallback to T-junctions if fewer dead ends than desired holes
            if (list.Count < 5)
            {
                for (int c = 0; c < cols; c++)
                {
                    for (int r = 0; r < rows; r++)
                    {
                        Vector2Int cell = new Vector2Int(c, r);
                        if (reserved.Contains(cell) || list.Contains(cell)) continue;
                        if (CountOpenNeighbors(cell, cols, rows, vWalls, hWalls) == 3 && distMap.TryGetValue(cell, out int d) && d >= 3)
                        {
                            list.Add(cell);
                        }
                    }
                }
            }
            return list;
        }

        private static bool HasNeighborHole(Vector2Int candidate, List<MazeHoleDefinition> existing, Vector2 traySize, int cols, int rows)
        {
            Vector2 pos = CellCenter(candidate, cols, rows, traySize);
            float minGap = Mathf.Max(traySize.x / cols, traySize.y / rows) * 1.35f;
            for (int i = 0; i < existing.Count; i++)
            {
                if (Vector2.Distance(pos, existing[i].position) < minGap) return true;
            }
            return false;
        }

        private static Vector2 CellCenter(Vector2Int cell, int cols, int rows, Vector2 traySize)
        {
            float cellW = traySize.x / cols;
            float cellH = traySize.y / rows;
            float x = -traySize.x * 0.5f + (cell.x + 0.5f) * cellW;
            float y = -traySize.y * 0.5f + (cell.y + 0.5f) * cellH;
            return new Vector2(x, y);
        }

        private static void EmitMergedWalls(int cols, int rows, Vector2 traySize, float thick, bool[,] vWalls, bool[,] hWalls, List<MazeWallDefinition> outWalls)
        {
            float cellW = traySize.x / cols;
            float cellH = traySize.y / rows;
            float left = -traySize.x * 0.5f;
            float bottom = -traySize.y * 0.5f;

            // Merge consecutive vertical internal segments along each column seam
            for (int c = 0; c < cols - 1; c++)
            {
                float x = left + (c + 1) * cellW;
                int runStart = -1;
                for (int r = 0; r <= rows; r++)
                {
                    bool active = r < rows && vWalls[c, r];
                    if (active && runStart < 0)
                    {
                        runStart = r;
                    }
                    else if (!active && runStart >= 0)
                    {
                        int span = r - runStart;
                        float centerY = bottom + (runStart + span * 0.5f) * cellH;
                        float height = span * cellH + thick;
                        outWalls.Add(new MazeWallDefinition(new Vector2(x, centerY), new Vector2(thick, height)));
                        runStart = -1;
                    }
                }
            }

            // Merge consecutive horizontal internal segments along each row seam
            for (int r = 0; r < rows - 1; r++)
            {
                float y = bottom + (r + 1) * cellH;
                int runStart = -1;
                for (int c = 0; c <= cols; c++)
                {
                    bool active = c < cols && hWalls[c, r];
                    if (active && runStart < 0)
                    {
                        runStart = c;
                    }
                    else if (!active && runStart >= 0)
                    {
                        int span = c - runStart;
                        float centerX = left + (runStart + span * 0.5f) * cellW;
                        float width = span * cellW + thick;
                        outWalls.Add(new MazeWallDefinition(new Vector2(centerX, y), new Vector2(width, thick)));
                        runStart = -1;
                    }
                }
            }
        }

        /// <summary>
        /// Validates that every start position on a level has an unobstructed route to its goal
        /// (accounting for Switch Gates and Portals). Used by Editor tools & setup pipelines.
        /// </summary>
        public static bool VerifyLevelSolvable(GeometryMazeLevelData level)
        {
            if (level == null) return false;
            List<List<Vector2>> segs = new List<List<Vector2>>();
            if (!GeometryMazePathSolver.TryComputeGuideSegments(level, level.startPosition, level.goalPosition, null, segs, out _, out _))
            {
                return false;
            }
            if (level.hasSecondBall)
            {
                segs.Clear();
                if (!GeometryMazePathSolver.TryComputeGuideSegments(level, level.secondStartPosition, level.secondGoalPosition, null, segs, out _, out _))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Builds the complete 50-level curated Campaign progression across 5 visually distinct Chapters:
        /// Ch. I (1-10 Classic Basics), Ch. II (11-20 Woodshop & Compass), Ch. III (21-30 Blueprint Drafting),
        /// Ch. IV (31-40 Optics & Catapult Lab), Ch. V (41-50 Sovereign Masterwork).
        /// </summary>
        public static List<GenerationConfig> Build50CampaignConfigs()
        {
            List<GenerationConfig> list = new List<GenerationConfig>(50);

            string[] names =
            {
                // Ch. I (1-10): Classroom Basics
                "Classic Box I", "Speed Ruler", "Switch & Glue", "Eraser Bounce", "Boss: Diamond Funnel",
                "Magnet Alley", "Switch Vault", "Compass Dodge", "Spinner Arena", "Boss: Twin Ruler Trial",
                // Ch. II (11-20): Compass & Woodshop
                "Maple Glide", "Timber Switch", "Oak Gauntlet", "Set-Square Turn", "Boss: Pendulum Pinball",
                "Woodshop Twins", "Protractor Drift", "Twin Magnet Box", "Valves & Glue", "Boss: Compass Vault",
                // Ch. III (21-30): Architect Blueprint
                "Drafting Grid", "Blueprint Boost", "Cyan Corridor", "Angle Corridor", "Boss: Chalk Fortress",
                "Ink Portal I", "Chalk Shortcuts", "Drafting Switch", "Compass Blueprint", "Boss: Mirror Blueprint",
                // Ch. IV (31-40): Prism Optics & Catapult Lab
                "Prism Entry", "Catapult Step", "Rotating Glass", "Bank-Shot Lane", "Boss: Catapult Arena",
                "Optic Twins", "Chalk & Valve", "Prism Maze Blitz", "Gravity Relay", "Boss: Quantum Relay",
                // Ch. V (41-50): Sovereign Masterwork
                "Obsidian Gate", "Brass Pendulum", "Sovereign Switch", "Chalk Diagonal", "Boss: Mirror Sanctuary",
                "Catapult Duo", "Royal Compass", "Twin Relay Blitz", "Master Gauntlet", "Boss: Sovereign Vault"
            };

            for (int lvl = 1; lvl <= 50; lvl++)
            {
                int ch = (lvl - 1) / 10;       // 0..4
                int local = (lvl - 1) % 10;    // 0..9
                bool isBoss = (lvl % 5 == 0);

                ResolveChapterPalette(ch, local, out Color trayCol, out Color frameCol, out Color wallCol);

                int cols = lvl <= 2 ? 5 : (lvl <= 6 ? 6 : 7);
                int rows = lvl <= 2 ? 7 : (lvl <= 6 ? 9 : (lvl <= 18 ? 10 : 11));
                if (isBoss)
                {
                    cols = 7;
                    rows = ch == 0 ? 10 : 11;
                }

                bool hasTwin = lvl == 16 || lvl == 18 || lvl == 30 || lvl == 36 || lvl == 45 || lvl == 48 || lvl == 50;
                bool colorMatch = lvl == 36 || lvl == 45 || lvl == 48 || lvl == 50;
                bool timed = lvl == 10 || lvl == 28 || lvl == 38 || lvl == 48 || lvl == 50;

                float t3 = 18f + ch * 4f + local * 1.4f + (hasTwin ? 8f : 0f);
                float t2 = t3 * 1.72f;
                float limit = timed ? Mathf.Round(t2 + 16f) : 0f;

                string diff = isBoss
                    ? "BOSS TRAY"
                    : (ch == 0 ? "EASY" : (ch == 1 ? "MEDIUM" : (ch == 2 ? "HARD" : (ch == 3 ? "EXPERT" : "MASTER"))));

                string mode = colorMatch ? $"{cols}x{rows} MATCH"
                    : (hasTwin ? $"{cols}x{rows} 2-BALL"
                    : (timed ? $"{cols}x{rows} TRIAL" : $"{cols}x{rows} MAZE"));

                int holes = Mathf.Clamp(1 + ch + (local >= 5 ? 1 : 0), 1, 5);
                int pins = ch == 0 ? 3 : (ch <= 2 ? 4 : 5);

                list.Add(new GenerationConfig
                {
                    levelNumber = lvl,
                    levelName = names[lvl - 1],
                    difficultyLabel = diff,
                    modeLabel = mode,
                    cols = cols,
                    rows = rows,
                    seed = 1009 + lvl * 317 + ch * 71,
                    holeCount = holes,
                    pinCount = pins,
                    includeEraserBumper = lvl >= 2 && (isBoss || local % 2 == 1),
                    includeSwitchGate = (lvl == 3 || lvl == 7 || lvl == 10 || lvl == 12 || lvl == 20 || lvl == 28 || lvl == 40 || lvl == 43) && !hasTwin,
                    includeMovingSlider = lvl == 5 || lvl == 10 || lvl == 13 || lvl == 23 || lvl == 31 || lvl == 41 || lvl == 49,
                    includeSpinner = lvl == 9 || lvl == 15 || lvl == 22 || lvl == 33 || lvl == 44 || lvl == 49,
                    includeMagnet = lvl >= 6 && (local == 5 || local == 7 || lvl == 18 || lvl == 29 || lvl == 42),
                    includePendulum = lvl >= 8 && (local == 7 || lvl == 11 || lvl == 15 || lvl == 20 || lvl == 29 || lvl == 42 || lvl == 47 || lvl == 50),
                    includeSpeedStrip = lvl >= 2 && (local % 2 == 0 || isBoss),
                    includeStickyStrip = lvl >= 3 && (local == 2 || local == 8 || lvl == 19 || lvl == 39 || lvl == 45),
                    includeSecondBall = hasTwin,
                    requireColorMatchedGoals = colorMatch,
                    includePortalPair = lvl >= 26 && (lvl == 26 || lvl == 36 || lvl == 39 || lvl == 40 || lvl == 46 || lvl == 50),
                    includeBreakableWall = lvl >= 25 && (lvl == 25 || lvl == 27 || lvl == 37 || lvl == 40 || lvl == 44 || lvl == 49),
                    includeRotatingBridge = lvl >= 17 && (lvl == 17 || lvl == 20 || lvl == 33 || lvl == 39 || lvl == 47),
                    includeOneWayGate = lvl >= 19 && (lvl == 19 || lvl == 37 || lvl == 40 || lvl == 48),
                    includeSlingshot = lvl >= 14 && (lvl == 15 || lvl == 19 || lvl == 32 || lvl == 34 || lvl == 35 || lvl == 46 || lvl == 50),
                    threeStarTime = Mathf.Round(t3),
                    twoStarTime = Mathf.Round(t2),
                    timeTrialLimit = limit,
                    trayColor = trayCol,
                    outerFrameColor = frameCol,
                    wallColor = wallCol
                });
            }

            return list;
        }

        private static void ResolveChapterPalette(int ch, int local, out Color trayCol, out Color frameCol, out Color wallCol)
        {
            switch (ch)
            {
                case 0: // Ch. I: Classic Camlin Steel Sky & Crisp Ivory
                    trayCol = local % 2 == 0 ? new Color(0.82f, 0.92f, 0.98f, 1f) : new Color(0.86f, 0.95f, 0.92f, 1f);
                    frameCol = new Color(0.16f, 0.45f, 0.78f, 1f);
                    wallCol = new Color(0.96f, 0.98f, 1.0f, 1f);
                    break;
                case 1: // Ch. II: Warm Classroom Woodshop & Amber Brass
                    trayCol = local % 2 == 0 ? new Color(0.96f, 0.91f, 0.80f, 1f) : new Color(0.94f, 0.88f, 0.74f, 1f);
                    frameCol = new Color(0.58f, 0.34f, 0.14f, 1f);
                    wallCol = new Color(0.99f, 0.96f, 0.90f, 1f);
                    break;
                case 2: // Ch. III: Architect Technical Blueprint Slate
                    trayCol = local % 2 == 0 ? new Color(0.16f, 0.25f, 0.40f, 1f) : new Color(0.14f, 0.22f, 0.36f, 1f);
                    frameCol = new Color(0.14f, 0.56f, 0.86f, 1f);
                    wallCol = new Color(0.76f, 0.94f, 1.0f, 1f);
                    break;
                case 3: // Ch. IV: Optical Prism Mint / Acrylic Lab
                    trayCol = local % 2 == 0 ? new Color(0.82f, 0.96f, 0.92f, 1f) : new Color(0.90f, 0.88f, 0.98f, 1f);
                    frameCol = new Color(0.10f, 0.54f, 0.50f, 1f);
                    wallCol = new Color(0.96f, 1.0f, 0.99f, 1f);
                    break;
                default: // Ch. V: Grand Sovereign Obsidian & Brass
                    trayCol = local % 2 == 0 ? new Color(0.16f, 0.17f, 0.23f, 1f) : new Color(0.20f, 0.15f, 0.22f, 1f);
                    frameCol = new Color(0.84f, 0.64f, 0.20f, 1f);
                    wallCol = new Color(0.96f, 0.88f, 0.62f, 1f);
                    break;
            }
        }

        private static void ClearAllMechanics(GeometryMazeLevelData a)
        {
            a.walls.Clear();
            a.holes.Clear();
            a.obstacles.Clear();
            a.bonusPins.Clear();
            a.eraserBumpers.Clear();
            a.switchGates.Clear();
            a.magnets.Clear();
            a.pendulums.Clear();
            a.surfaceZones.Clear();
            a.portalPairs.Clear();
            a.breakableWalls.Clear();
            a.rotatingBridges.Clear();
            a.oneWayGates.Clear();
            a.slingshots.Clear();
            a.hasSecondBall = false;
            a.requireColorMatchedGoals = false;
        }

        private static void ApplySignatureBossLayout(int lvl, GeometryMazeLevelData a)
        {
            if (a == null) return;
            const float T = 0.20f;
            a.trayInnerSize = new Vector2(7.6f, 11.6f);
            a.ballRadius = 0.22f;

            switch (lvl)
            {
                case 5: // Ch.I Boss: 45-degree Diamond Funnel
                    ClearAllMechanics(a);
                    a.startPosition = new Vector2(-2.5f, -4.6f);
                    a.goalPosition = new Vector2(0.0f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(-1.4f, -3.2f), new Vector2(3.6f, T), 0f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.1f, -1.6f), new Vector2(2.4f, T), -35f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.1f, -1.6f), new Vector2(2.4f, T), 35f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-1.85f, 2.25f), new Vector2(2.6f, T), -45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.85f, 2.25f), new Vector2(2.6f, T), 45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(0f, 0.1f), new Vector2(1.05f, 1.05f), 45f));
                    a.eraserBumpers.Add(new MazeBumperDefinition(new Vector2(-2.75f, 0.3f), new Vector2(1.1f, 0.28f), 38f, 8.8f));
                    a.eraserBumpers.Add(new MazeBumperDefinition(new Vector2(2.75f, 0.3f), new Vector2(1.1f, 0.28f), -38f, 8.8f));
                    a.surfaceZones.Add(new MazeSurfaceZoneDefinition(MazeSurfaceZoneType.SpeedScale, new Vector2(0f, 2.5f), new Vector2(1.5f, 0.65f), 90f, 30f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-3.0f, 4.1f), 0.27f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(3.0f, 4.1f), 0.27f));
                    a.bonusPins.AddRange(new[] { new Vector2(2.5f, -4.4f), new Vector2(-2.2f, 1.4f), new Vector2(2.2f, 1.4f) });
                    break;

                case 10: // Ch.I Finale Boss: Twin Ruler Diagonal Switch Trial
                    ClearAllMechanics(a);
                    a.timeTrialLimit = 72f;
                    a.startPosition = new Vector2(-2.7f, -4.7f);
                    a.goalPosition = new Vector2(2.7f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(-0.9f, -2.7f), new Vector2(4.4f, T), 20f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(0.9f, -0.1f), new Vector2(4.4f, T), -20f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-0.9f, 2.4f), new Vector2(4.2f, T), 20f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.4f, 4.8f), new Vector2(T, 2.0f), 0f));
                    a.switchGates.Add(new MazeSwitchGateDefinition(new Vector2(-2.7f, 4.1f), new Vector2(2.6f, 3.85f), new Vector2(2.3f, T), 0f));
                    a.obstacles.Add(MazeObstacleDefinition.CreateSlider(new Vector2(-1.6f, 1.2f), new Vector2(1.6f, 1.2f), new Vector2(0.85f, T * 1.1f), 1.6f));
                    a.surfaceZones.Add(new MazeSurfaceZoneDefinition(MazeSurfaceZoneType.SpeedScale, new Vector2(0f, -1.4f), new Vector2(1.8f, 0.6f), 160f, 30f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(2.9f, -4.4f), 0.27f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-3.0f, 0.8f), 0.27f));
                    a.bonusPins.AddRange(new[] { new Vector2(2.7f, -2.8f), new Vector2(-2.6f, 2.0f), new Vector2(0f, 4.6f) });
                    break;

                case 15: // Ch.II Boss: Open Pendulum Pinball Arena with 45° Bank-Shot Slingshots
                    ClearAllMechanics(a);
                    a.startPosition = new Vector2(0f, -4.7f);
                    a.goalPosition = new Vector2(0f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.65f, -4.55f), new Vector2(2.3f, T), -45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.65f, -4.55f), new Vector2(2.3f, T), 45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.65f, 4.55f), new Vector2(2.3f, T), 45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.65f, 4.55f), new Vector2(2.3f, T), -45f));
                    a.slingshots.Add(new MazeSlingshotDefinition(new Vector2(-2.7f, -3.5f), new Vector2(-1.7f, -4.5f), 10.6f, isPitJumpCatapult: false));
                    a.slingshots.Add(new MazeSlingshotDefinition(new Vector2(1.7f, -4.5f), new Vector2(2.7f, -3.5f), 10.6f, isPitJumpCatapult: false));
                    a.slingshots.Add(new MazeSlingshotDefinition(new Vector2(-2.7f, 3.5f), new Vector2(-1.7f, 4.5f), 10.6f, isPitJumpCatapult: false));
                    a.slingshots.Add(new MazeSlingshotDefinition(new Vector2(1.7f, 4.5f), new Vector2(2.7f, 3.5f), 10.6f, isPitJumpCatapult: false));
                    a.pendulums.Add(new MazePendulumDefinition(new Vector2(0f, 2.5f), 1.65f, 48f, 2.3f));
                    a.obstacles.Add(MazeObstacleDefinition.CreateSpinner(new Vector2(0f, -1.6f), new Vector2(1.85f, T * 1.15f), 68f));
                    a.eraserBumpers.Add(new MazeBumperDefinition(new Vector2(-1.8f, 0.2f), new Vector2(1.0f, 0.26f), 45f, 9f));
                    a.eraserBumpers.Add(new MazeBumperDefinition(new Vector2(1.8f, 0.2f), new Vector2(1.0f, 0.26f), -45f, 9f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-3.0f, 0f), 0.27f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(3.0f, 0f), 0.27f));
                    a.bonusPins.AddRange(new[] { new Vector2(-2.2f, -2.0f), new Vector2(2.2f, -2.0f), new Vector2(-2.2f, 2.2f), new Vector2(2.2f, 2.2f) });
                    break;

                case 20: // Ch.II Finale Boss: Clockwork Compass Vault
                    ClearAllMechanics(a);
                    a.startPosition = new Vector2(-2.7f, -4.7f);
                    a.goalPosition = new Vector2(2.7f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.55f, -0.4f), new Vector2(2.5f, T), 0f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.55f, -0.4f), new Vector2(2.5f, T), 0f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-1.3f, -2.8f), new Vector2(3.2f, T), 24f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.4f, 4.8f), new Vector2(T, 2.0f), 0f));
                    a.rotatingBridges.Add(new MazeRotatingBridgeDefinition(new Vector2(0f, -0.4f), new Vector2(2.3f, T * 1.1f), 90f, 2.4f, 0f));
                    a.switchGates.Add(new MazeSwitchGateDefinition(new Vector2(-2.7f, 3.8f), new Vector2(2.6f, 3.85f), new Vector2(2.3f, T), 0f));
                    a.pendulums.Add(new MazePendulumDefinition(new Vector2(0f, 3.2f), 1.55f, 44f, 2.4f));
                    a.magnets.Add(new MazeMagnetDefinition(new Vector2(2.2f, -2.2f), 1.9f, 14.5f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(2.9f, -4.5f), 0.27f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-2.9f, 1.4f), 0.27f));
                    a.bonusPins.AddRange(new[] { new Vector2(2.7f, -2.7f), new Vector2(-2.4f, -1.8f), new Vector2(0f, 1.4f), new Vector2(2.5f, 1.4f) });
                    break;

                case 25: // Ch.III Boss: Diagonal Chalk Funnel Fortress
                    ClearAllMechanics(a);
                    a.startPosition = new Vector2(0f, -4.7f);
                    a.goalPosition = new Vector2(0f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(-1.75f, -1.85f), new Vector2(2.6f, T), -40f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.75f, -1.85f), new Vector2(2.6f, T), 40f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-1.75f, 1.95f), new Vector2(2.6f, T), 40f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.75f, 1.95f), new Vector2(2.6f, T), -40f));
                    a.breakableWalls.Add(new MazeBreakableWallDefinition(new Vector2(0f, -0.95f), new Vector2(1.7f, T * 1.25f), 0f, 4.2f));
                    a.breakableWalls.Add(new MazeBreakableWallDefinition(new Vector2(0f, 1.10f), new Vector2(1.7f, T * 1.25f), 0f, 4.2f));
                    a.surfaceZones.Add(new MazeSurfaceZoneDefinition(MazeSurfaceZoneType.SpeedScale, new Vector2(0f, -2.5f), new Vector2(1.6f, 0.7f), 90f, 34f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-2.9f, 0f), 0.27f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(2.9f, 0f), 0.27f));
                    a.bonusPins.AddRange(new[] { new Vector2(0f, 0.1f), new Vector2(-2.8f, -3.4f), new Vector2(2.8f, -3.4f), new Vector2(-2.6f, 3.6f) });
                    break;

                case 30: // Ch.III Finale Boss: Twin-Ball Mirror Blueprint
                    ClearAllMechanics(a);
                    a.hasSecondBall = true;
                    a.requireColorMatchedGoals = false;
                    a.startPosition = new Vector2(-2.4f, -4.7f);
                    a.goalPosition = new Vector2(-2.4f, 4.7f);
                    a.secondStartPosition = new Vector2(2.4f, -4.7f);
                    a.secondGoalPosition = new Vector2(2.4f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(0f, 0f), new Vector2(T * 1.15f, 8.6f), 0f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.45f, -2.3f), new Vector2(2.4f, T), -28f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-1.25f, 0.1f), new Vector2(2.4f, T), 28f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.45f, 2.5f), new Vector2(2.4f, T), -28f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.45f, -2.3f), new Vector2(2.4f, T), 28f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.25f, 0.1f), new Vector2(2.4f, T), -28f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.45f, 2.5f), new Vector2(2.4f, T), 28f));
                    a.eraserBumpers.Add(new MazeBumperDefinition(new Vector2(-3.0f, 0f), new Vector2(0.85f, 0.26f), 45f, 8.2f));
                    a.eraserBumpers.Add(new MazeBumperDefinition(new Vector2(3.0f, 0f), new Vector2(0.85f, 0.26f), -45f, 8.2f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-0.95f, -3.5f), 0.25f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(0.95f, -3.5f), 0.25f));
                    a.bonusPins.AddRange(new[] { new Vector2(-2.5f, -0.9f), new Vector2(2.5f, -0.9f), new Vector2(-1.2f, 3.6f), new Vector2(1.2f, 3.6f) });
                    break;

                case 35: // Ch.IV Boss: Slingshot Pit-Jump Catapult Reactor
                    ClearAllMechanics(a);
                    a.startPosition = new Vector2(-2.4f, -4.7f);
                    a.goalPosition = new Vector2(2.5f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(-1.05f, -0.4f), new Vector2(T, 7.6f), 0f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.65f, 4.45f), new Vector2(2.3f, T), 45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.3f, -1.8f), new Vector2(3.4f, T), -22f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.5f, 1.4f), new Vector2(3.2f, T), 22f));
                    a.slingshots.Add(new MazeSlingshotDefinition(new Vector2(-3.1f, -1.7f), new Vector2(-1.7f, -1.7f), 12.6f, isPitJumpCatapult: true));
                    a.slingshots.Add(new MazeSlingshotDefinition(new Vector2(-2.7f, 3.4f), new Vector2(-1.7f, 4.4f), 10.8f, isPitJumpCatapult: false));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-2.4f, 0.3f), 0.28f)); // Pit jumped cleanly by Catapult!
                    a.holes.Add(new MazeHoleDefinition(new Vector2(2.9f, -4.2f), 0.27f));
                    a.surfaceZones.Add(new MazeSurfaceZoneDefinition(MazeSurfaceZoneType.SpeedScale, new Vector2(0.5f, 3.4f), new Vector2(1.6f, 0.65f), 0f, 32f));
                    a.bonusPins.AddRange(new[] { new Vector2(-2.4f, 2.1f), new Vector2(2.6f, -0.2f), new Vector2(0.2f, -3.5f), new Vector2(0.6f, 4.6f) });
                    break;

                case 40: // Ch.IV Finale Boss: Quantum Prism Relay (Portals + OneWay Valve + Chalk)
                    ClearAllMechanics(a);
                    a.startPosition = new Vector2(-2.7f, -4.7f);
                    a.goalPosition = new Vector2(2.7f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(0f, -0.2f), new Vector2(1.8f, T), 45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(0f, -0.2f), new Vector2(1.8f, T), -45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.2f, 2.2f), new Vector2(3.0f, T), 0f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(0.6f, 3.6f), new Vector2(T, 2.8f), 0f));
                    a.portalPairs.Add(new MazePortalPairDefinition(new Vector2(-2.6f, 3.8f), new Vector2(2.5f, 3.2f), 0.34f));
                    a.oneWayGates.Add(new MazeOneWayGateDefinition(new Vector2(1.5f, 2.2f), new Vector2(0.85f, 1.15f), 90f));
                    a.breakableWalls.Add(new MazeBreakableWallDefinition(new Vector2(-1.6f, 2.4f), new Vector2(1.8f, T * 1.25f), 0f, 4.2f));
                    a.rotatingBridges.Add(new MazeRotatingBridgeDefinition(new Vector2(2.0f, -2.5f), new Vector2(2.1f, T * 1.1f), 90f, 2.2f, 0f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-2.9f, -1.2f), 0.27f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(2.9f, -1.0f), 0.27f));
                    a.bonusPins.AddRange(new[] { new Vector2(-2.6f, 0.8f), new Vector2(2.5f, -3.8f), new Vector2(0f, 4.5f), new Vector2(-1.2f, 3.6f), new Vector2(1.4f, 0.9f) });
                    break;

                case 45: // Ch.V Boss: Mirror Twin Sanctuary (Color-Matched X Crossover)
                    ClearAllMechanics(a);
                    a.hasSecondBall = true;
                    a.requireColorMatchedGoals = true;
                    a.startPosition = new Vector2(-2.5f, -4.7f);
                    a.goalPosition = new Vector2(2.5f, 4.7f);
                    a.secondStartPosition = new Vector2(2.5f, -4.7f);
                    a.secondGoalPosition = new Vector2(-2.5f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.0f, -1.8f), new Vector2(2.2f, T), 45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.0f, -1.8f), new Vector2(2.2f, T), -45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.0f, 1.8f), new Vector2(2.2f, T), -45f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.0f, 1.8f), new Vector2(2.2f, T), 45f));
                    a.eraserBumpers.Add(new MazeBumperDefinition(new Vector2(-2.85f, 0f), new Vector2(0.95f, 0.26f), 0f, 8.8f));
                    a.eraserBumpers.Add(new MazeBumperDefinition(new Vector2(2.85f, 0f), new Vector2(0.95f, 0.26f), 0f, 8.8f));
                    a.surfaceZones.Add(new MazeSurfaceZoneDefinition(MazeSurfaceZoneType.SpeedScale, new Vector2(0f, 0f), new Vector2(1.45f, 1.45f), 45f, 30f));
                    a.surfaceZones.Add(new MazeSurfaceZoneDefinition(MazeSurfaceZoneType.StickyGlue, new Vector2(-2.4f, 3.4f), new Vector2(1.1f, 0.7f), 0f, 4.2f));
                    a.surfaceZones.Add(new MazeSurfaceZoneDefinition(MazeSurfaceZoneType.StickyGlue, new Vector2(2.4f, 3.4f), new Vector2(1.1f, 0.7f), 0f, 4.2f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(0f, -3.2f), 0.27f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(0f, 3.2f), 0.27f));
                    a.bonusPins.AddRange(new[] { new Vector2(-2.6f, -1.2f), new Vector2(2.6f, -1.2f), new Vector2(-1.4f, 0f), new Vector2(1.4f, 0f), new Vector2(0f, 4.8f) });
                    break;

                case 50: // Ch.V Grand Finale Boss: The Sovereign Vault
                    ClearAllMechanics(a);
                    a.timeTrialLimit = 95f;
                    a.hasSecondBall = true;
                    a.requireColorMatchedGoals = true;
                    a.startPosition = new Vector2(-2.5f, -4.7f);
                    a.goalPosition = new Vector2(2.5f, 4.7f);
                    a.secondStartPosition = new Vector2(2.5f, -4.7f);
                    a.secondGoalPosition = new Vector2(-2.5f, 4.7f);
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.2f, -3.1f), new Vector2(2.2f, T), 32f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.2f, -3.1f), new Vector2(2.2f, T), -32f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-1.35f, 0.0f), new Vector2(T, 3.8f), 0f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(1.35f, 0.0f), new Vector2(T, 3.8f), 0f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(-2.2f, 3.1f), new Vector2(2.2f, T), -32f));
                    a.walls.Add(new MazeWallDefinition(new Vector2(2.2f, 3.1f), new Vector2(2.2f, T), 32f));
                    a.slingshots.Add(new MazeSlingshotDefinition(new Vector2(-3.1f, -1.5f), new Vector2(-1.7f, -1.5f), 12.6f, isPitJumpCatapult: true));
                    a.slingshots.Add(new MazeSlingshotDefinition(new Vector2(1.7f, -1.5f), new Vector2(3.1f, -1.5f), 12.6f, isPitJumpCatapult: true));
                    a.portalPairs.Add(new MazePortalPairDefinition(new Vector2(-2.5f, 2.2f), new Vector2(2.5f, 2.2f), 0.32f));
                    a.pendulums.Add(new MazePendulumDefinition(new Vector2(0f, 1.9f), 1.65f, 46f, 2.4f));
                    a.breakableWalls.Add(new MazeBreakableWallDefinition(new Vector2(0f, -1.2f), new Vector2(1.8f, T * 1.25f), 0f, 4.4f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(-2.5f, 0.2f), 0.27f));
                    a.holes.Add(new MazeHoleDefinition(new Vector2(2.5f, 0.2f), 0.27f));
                    a.bonusPins.AddRange(new[] { new Vector2(0f, -4.4f), new Vector2(0f, 0.1f), new Vector2(-2.6f, 1.4f), new Vector2(2.6f, 1.4f), new Vector2(0f, 4.6f) });
                    break;
            }
        }
    }

    /// <summary>
    /// Runtime BFS + Line-of-Sight path solver for the Gameplay Path Guide Booster.
    /// Computes smooth obstacle-, wall-, hole-, and locked-gate-aware trajectory segments
    /// from any live marble position to its remaining Goal pocket (routing via unpressed Switch Plates or Portals when needed).
    /// </summary>
    public static class GeometryMazePathSolver
    {
        public static bool TryComputeGuideSegments(
            GeometryMazeLevelData level,
            Vector2 fromWorld,
            Vector2 goalWorld,
            IReadOnlyList<GeometryMazeSwitchGate> liveSwitches,
            List<List<Vector2>> outSegments,
            out Vector2 activeSwitchWaypoint,
            out bool hasSwitchWaypoint)
        {
            outSegments.Clear();
            activeSwitchWaypoint = Vector2.zero;
            hasSwitchWaypoint = false;

            if (level == null) return false;
            Vector2 size = level.trayInnerSize;
            if (size.x <= 0.5f || size.y <= 0.5f) return false;

            float step = Mathf.Clamp(level.ballRadius * 0.72f, 0.14f, 0.28f);
            int gCols = Mathf.Clamp(Mathf.FloorToInt(size.x / step), 10, 56);
            int gRows = Mathf.Clamp(Mathf.FloorToInt(size.y / step), 10, 72);
            float cellW = size.x / gCols;
            float cellH = size.y / gRows;

            List<int> lockedIndices = new List<int>();
            if (level.switchGates != null)
            {
                for (int i = 0; i < level.switchGates.Count; i++)
                {
                    bool triggered = liveSwitches != null && i < liveSwitches.Count && liveSwitches[i] != null && liveSwitches[i].IsTriggered;
                    if (!triggered)
                    {
                        lockedIndices.Add(i);
                    }
                }
            }

            float[] scales = { 1.0f, 0.72f, 0.50f };
            for (int s = 0; s < scales.Length; s++)
            {
                if (TrySolveWithScale(level, fromWorld, goalWorld, lockedIndices, size, gCols, gRows, cellW, cellH, scales[s], outSegments, ref activeSwitchWaypoint, ref hasSwitchWaypoint))
                {
                    return true;
                }
            }

            return TrySolveIgnoringHoles(level, fromWorld, goalWorld, size, gCols, gRows, cellW, cellH, outSegments);
        }

        private static bool TrySolveWithScale(
            GeometryMazeLevelData level,
            Vector2 fromWorld,
            Vector2 goalWorld,
            List<int> lockedIndices,
            Vector2 size,
            int gCols,
            int gRows,
            float cellW,
            float cellH,
            float marginScale,
            List<List<Vector2>> outSegments,
            ref Vector2 activeSwitchWaypoint,
            ref bool hasSwitchWaypoint)
        {
            Vector2Int startCell = WorldToCell(fromWorld, size, gCols, gRows);
            Vector2Int goalCell = WorldToCell(goalWorld, size, gCols, gRows);

            bool[,] blockedLocked = BuildBlockedGrid(level, size, gCols, gRows, cellW, cellH, lockedIndices, includeHoles: true, marginScale: marginScale);
            blockedLocked[startCell.x, startCell.y] = false;
            blockedLocked[goalCell.x, goalCell.y] = false;

            List<List<Vector2>> rawSegs = new List<List<Vector2>>();

            if (TryRunBfs(startCell, goalCell, gCols, gRows, blockedLocked, size, cellW, cellH, level.portalPairs, rawSegs))
            {
                FinalizeSegments(rawSegs, fromWorld, goalWorld, blockedLocked, size, cellW, cellH, outSegments);
                return true;
            }

            if (lockedIndices != null && lockedIndices.Count > 0 && level.switchGates != null)
            {
                for (int i = 0; i < lockedIndices.Count; i++)
                {
                    int gateIdx = lockedIndices[i];
                    Vector2 swPos = level.switchGates[gateIdx].switchPosition;
                    Vector2Int swCell = WorldToCell(swPos, size, gCols, gRows);
                    blockedLocked[swCell.x, swCell.y] = false;

                    List<List<Vector2>> seg1 = new List<List<Vector2>>();
                    if (!TryRunBfs(startCell, swCell, gCols, gRows, blockedLocked, size, cellW, cellH, level.portalPairs, seg1))
                    {
                        continue;
                    }

                    List<int> remainingLocked = new List<int>(lockedIndices);
                    remainingLocked.Remove(gateIdx);
                    bool[,] blockedOpen = BuildBlockedGrid(level, size, gCols, gRows, cellW, cellH, remainingLocked, includeHoles: true, marginScale: marginScale);
                    blockedOpen[swCell.x, swCell.y] = false;
                    blockedOpen[goalCell.x, goalCell.y] = false;

                    List<List<Vector2>> seg2 = new List<List<Vector2>>();
                    if (TryRunBfs(swCell, goalCell, gCols, gRows, blockedOpen, size, cellW, cellH, level.portalPairs, seg2))
                    {
                        hasSwitchWaypoint = true;
                        activeSwitchWaypoint = swPos;

                        List<List<Vector2>> outPhase1 = new List<List<Vector2>>();
                        List<List<Vector2>> outPhase2 = new List<List<Vector2>>();
                        FinalizeSegments(seg1, fromWorld, swPos, blockedLocked, size, cellW, cellH, outPhase1);
                        FinalizeSegments(seg2, swPos, goalWorld, blockedOpen, size, cellW, cellH, outPhase2);

                        outSegments.AddRange(outPhase1);
                        if (outSegments.Count > 0 && outPhase2.Count > 0)
                        {
                            outSegments[outSegments.Count - 1].AddRange(outPhase2[0]);
                            for (int k = 1; k < outPhase2.Count; k++) outSegments.Add(outPhase2[k]);
                        }
                        else
                        {
                            outSegments.AddRange(outPhase2);
                        }
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TrySolveIgnoringHoles(
            GeometryMazeLevelData level,
            Vector2 fromWorld,
            Vector2 goalWorld,
            Vector2 size,
            int gCols,
            int gRows,
            float cellW,
            float cellH,
            List<List<Vector2>> outSegments)
        {
            Vector2Int startCell = WorldToCell(fromWorld, size, gCols, gRows);
            Vector2Int goalCell = WorldToCell(goalWorld, size, gCols, gRows);
            bool[,] blocked = BuildBlockedGrid(level, size, gCols, gRows, cellW, cellH, null, includeHoles: false, marginScale: 0.65f);
            blocked[startCell.x, startCell.y] = false;
            blocked[goalCell.x, goalCell.y] = false;

            List<List<Vector2>> rawSegs = new List<List<Vector2>>();
            if (TryRunBfs(startCell, goalCell, gCols, gRows, blocked, size, cellW, cellH, level.portalPairs, rawSegs))
            {
                FinalizeSegments(rawSegs, fromWorld, goalWorld, blocked, size, cellW, cellH, outSegments);
                return true;
            }
            return false;
        }

        private static bool[,] BuildBlockedGrid(
            GeometryMazeLevelData level,
            Vector2 traySize,
            int gCols,
            int gRows,
            float cellW,
            float cellH,
            List<int> lockedGateIndices,
            bool includeHoles,
            float marginScale)
        {
            bool[,] blocked = new bool[gCols, gRows];
            float wallMargin = level.ballRadius * 0.84f * marginScale;
            float holeFactor = 0.78f * marginScale;

            for (int c = 0; c < gCols; c++)
            {
                for (int r = 0; r < gRows; r++)
                {
                    Vector2 wp = CellToWorld(c, r, traySize, cellW, cellH);

                    if (Mathf.Abs(wp.x) > traySize.x * 0.5f - wallMargin * 0.72f ||
                        Mathf.Abs(wp.y) > traySize.y * 0.5f - wallMargin * 0.72f)
                    {
                        blocked[c, r] = true;
                        continue;
                    }

                    bool hit = false;
                    if (level.walls != null)
                    {
                        for (int i = 0; i < level.walls.Count; i++)
                        {
                            MazeWallDefinition w = level.walls[i];
                            if (PointToObbDistance(wp, w.position, w.size, w.rotationDeg) < wallMargin)
                            {
                                hit = true;
                                break;
                            }
                        }
                    }

                    if (!hit && lockedGateIndices != null && level.switchGates != null)
                    {
                        for (int i = 0; i < lockedGateIndices.Count; i++)
                        {
                            MazeSwitchGateDefinition sg = level.switchGates[lockedGateIndices[i]];
                            if (PointToObbDistance(wp, sg.gatePosition, sg.gateSize, sg.gateRotationDeg) < wallMargin)
                            {
                                hit = true;
                                break;
                            }
                        }
                    }

                    if (!hit && level.eraserBumpers != null)
                    {
                        for (int i = 0; i < level.eraserBumpers.Count; i++)
                        {
                            MazeBumperDefinition b = level.eraserBumpers[i];
                            if (PointToObbDistance(wp, b.position, b.size, b.rotationDeg) < wallMargin)
                            {
                                hit = true;
                                break;
                            }
                        }
                    }

                    if (!hit && includeHoles && level.holes != null)
                    {
                        for (int i = 0; i < level.holes.Count; i++)
                        {
                            if (Vector2.Distance(wp, level.holes[i].position) < level.holes[i].radius * holeFactor)
                            {
                                hit = true;
                                break;
                            }
                        }
                    }

                    blocked[c, r] = hit;
                }
            }

            return blocked;
        }

        private static bool TryRunBfs(
            Vector2Int start,
            Vector2Int target,
            int gCols,
            int gRows,
            bool[,] blocked,
            Vector2 traySize,
            float cellW,
            float cellH,
            List<MazePortalPairDefinition> portals,
            List<List<Vector2>> outSegments)
        {
            outSegments.Clear();
            bool[,] visited = new bool[gCols, gRows];
            Vector2Int[,] parent = new Vector2Int[gCols, gRows];
            Queue<Vector2Int> q = new Queue<Vector2Int>();

            visited[start.x, start.y] = true;
            parent[start.x, start.y] = new Vector2Int(-1, -1);
            q.Enqueue(start);

            int[] dx = { 0, 1, 0, -1 };
            int[] dy = { 1, 0, -1, 0 };
            bool found = false;

            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                if (cur == target)
                {
                    found = true;
                    break;
                }

                for (int i = 0; i < 4; i++)
                {
                    int nx = cur.x + dx[i];
                    int ny = cur.y + dy[i];
                    if (nx < 0 || nx >= gCols || ny < 0 || ny >= gRows) continue;
                    if (visited[nx, ny] || blocked[nx, ny]) continue;

                    visited[nx, ny] = true;
                    parent[nx, ny] = cur;
                    q.Enqueue(new Vector2Int(nx, ny));
                }

                if (portals != null && portals.Count > 0)
                {
                    for (int p = 0; p < portals.Count; p++)
                    {
                        Vector2Int cA = WorldToCell(portals[p].positionA, traySize, gCols, gRows);
                        Vector2Int cB = WorldToCell(portals[p].positionB, traySize, gCols, gRows);
                        if (Mathf.Abs(cur.x - cA.x) <= 1 && Mathf.Abs(cur.y - cA.y) <= 1 && !visited[cB.x, cB.y] && !blocked[cB.x, cB.y])
                        {
                            visited[cB.x, cB.y] = true;
                            parent[cB.x, cB.y] = cur;
                            q.Enqueue(cB);
                        }
                        if (Mathf.Abs(cur.x - cB.x) <= 1 && Mathf.Abs(cur.y - cB.y) <= 1 && !visited[cA.x, cA.y] && !blocked[cA.x, cA.y])
                        {
                            visited[cA.x, cA.y] = true;
                            parent[cA.x, cA.y] = cur;
                            q.Enqueue(cA);
                        }
                    }
                }
            }

            if (!found) return false;

            List<Vector2Int> tracedCells = new List<Vector2Int>();
            Vector2Int trace = target;
            while (trace.x >= 0)
            {
                tracedCells.Add(trace);
                trace = parent[trace.x, trace.y];
            }
            tracedCells.Reverse();

            List<Vector2> currentSeg = new List<Vector2>();
            for (int i = 0; i < tracedCells.Count; i++)
            {
                Vector2Int c = tracedCells[i];
                if (i > 0)
                {
                    Vector2Int prev = tracedCells[i - 1];
                    if (Mathf.Abs(c.x - prev.x) + Mathf.Abs(c.y - prev.y) > 2)
                    {
                        if (currentSeg.Count > 0)
                        {
                            outSegments.Add(currentSeg);
                            currentSeg = new List<Vector2>();
                        }
                    }
                }
                currentSeg.Add(CellToWorld(c.x, c.y, traySize, cellW, cellH));
            }
            if (currentSeg.Count > 0) outSegments.Add(currentSeg);
            return outSegments.Count > 0;
        }

        private static void FinalizeSegments(
            List<List<Vector2>> rawSegs,
            Vector2 exactStartWorld,
            Vector2 exactEndWorld,
            bool[,] blocked,
            Vector2 traySize,
            float cellW,
            float cellH,
            List<List<Vector2>> outSegments)
        {
            for (int s = 0; s < rawSegs.Count; s++)
            {
                List<Vector2> raw = rawSegs[s];
                if (raw == null || raw.Count == 0) continue;

                if (s == 0) raw[0] = exactStartWorld;
                if (s == rawSegs.Count - 1) raw[raw.Count - 1] = exactEndWorld;

                List<Vector2> pulled = StringPull(raw, blocked, traySize, cellW, cellH);
                List<Vector2> smoothed = BevelCorners(pulled);
                if (smoothed.Count >= 2)
                {
                    outSegments.Add(smoothed);
                }
            }
        }

        private static List<Vector2> StringPull(List<Vector2> pts, bool[,] blocked, Vector2 traySize, float cellW, float cellH)
        {
            List<Vector2> result = new List<Vector2>();
            if (pts.Count <= 2)
            {
                result.AddRange(pts);
                return result;
            }

            int anchor = 0;
            result.Add(pts[0]);
            while (anchor < pts.Count - 1)
            {
                int farthest = pts.Count - 1;
                while (farthest > anchor + 1)
                {
                    if (HasLineOfSight(pts[anchor], pts[farthest], blocked, traySize, cellW, cellH))
                    {
                        break;
                    }
                    farthest--;
                }
                result.Add(pts[farthest]);
                anchor = farthest;
            }
            return result;
        }

        private static bool HasLineOfSight(Vector2 a, Vector2 b, bool[,] blocked, Vector2 traySize, float cellW, float cellH)
        {
            int gCols = blocked.GetLength(0);
            int gRows = blocked.GetLength(1);
            float dist = Vector2.Distance(a, b);
            float step = Mathf.Min(cellW, cellH) * 0.45f;
            int samples = Mathf.Max(2, Mathf.CeilToInt(dist / Mathf.Max(0.02f, step)));

            for (int i = 1; i < samples; i++)
            {
                float t = i / (float)samples;
                Vector2 p = Vector2.Lerp(a, b, t);
                Vector2Int cell = WorldToCell(p, traySize, gCols, gRows);
                if (blocked[cell.x, cell.y]) return false;
            }
            return true;
        }

        private static List<Vector2> BevelCorners(List<Vector2> pts)
        {
            if (pts.Count <= 2) return new List<Vector2>(pts);

            List<Vector2> outPts = new List<Vector2>(pts.Count * 2);
            outPts.Add(pts[0]);
            for (int i = 1; i < pts.Count - 1; i++)
            {
                Vector2 prev = pts[i - 1];
                Vector2 curr = pts[i];
                Vector2 next = pts[i + 1];

                Vector2 dIn = curr - prev;
                Vector2 dOut = next - curr;
                float lenIn = dIn.magnitude;
                float lenOut = dOut.magnitude;
                float bevel = Mathf.Min(0.26f, Mathf.Min(lenIn, lenOut) * 0.30f);

                if (bevel > 0.04f)
                {
                    Vector2 p1 = curr - (dIn / lenIn) * bevel;
                    Vector2 p2 = curr + (dOut / lenOut) * bevel;
                    Vector2 mid = Vector2.Lerp(Vector2.Lerp(p1, curr, 0.5f), Vector2.Lerp(curr, p2, 0.5f), 0.5f);
                    outPts.Add(p1);
                    outPts.Add(mid);
                    outPts.Add(p2);
                }
                else
                {
                    outPts.Add(curr);
                }
            }
            outPts.Add(pts[pts.Count - 1]);
            return outPts;
        }

        private static Vector2Int WorldToCell(Vector2 wp, Vector2 traySize, int gCols, int gRows)
        {
            float nx = (wp.x + traySize.x * 0.5f) / Mathf.Max(0.01f, traySize.x);
            float ny = (wp.y + traySize.y * 0.5f) / Mathf.Max(0.01f, traySize.y);
            int c = Mathf.Clamp(Mathf.FloorToInt(nx * gCols), 0, gCols - 1);
            int r = Mathf.Clamp(Mathf.FloorToInt(ny * gRows), 0, gRows - 1);
            return new Vector2Int(c, r);
        }

        private static Vector2 CellToWorld(int c, int r, Vector2 traySize, float cellW, float cellH)
        {
            return new Vector2(
                -traySize.x * 0.5f + (c + 0.5f) * cellW,
                -traySize.y * 0.5f + (r + 0.5f) * cellH);
        }

        private static float PointToObbDistance(Vector2 p, Vector2 center, Vector2 size, float rotationDeg)
        {
            float rad = -rotationDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            Vector2 rel = p - center;
            Vector2 local = new Vector2(rel.x * cos - rel.y * sin, rel.x * sin + rel.y * cos);
            Vector2 half = size * 0.5f;
            float dx = Mathf.Max(0f, Mathf.Abs(local.x) - half.x);
            float dy = Mathf.Max(0f, Mathf.Abs(local.y) - half.y);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
