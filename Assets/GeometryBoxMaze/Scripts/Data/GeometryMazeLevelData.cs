using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    [Serializable]
    public struct MazeWallDefinition
    {
        public Vector2 position;
        public Vector2 size;
        public float rotationDeg;

        public MazeWallDefinition(Vector2 position, Vector2 size, float rotationDeg = 0f)
        {
            this.position = position;
            this.size = size;
            this.rotationDeg = rotationDeg;
        }
    }

    [Serializable]
    public struct MazeHoleDefinition
    {
        public Vector2 position;
        public float radius;

        public MazeHoleDefinition(Vector2 position, float radius = 0.42f)
        {
            this.position = position;
            this.radius = radius;
        }
    }

    [Serializable]
    public struct MazeObstacleDefinition
    {
        public bool isSpinner;
        public Vector2 startPosition;
        public Vector2 endPosition;
        public Vector2 size;
        public float speed;

        public static MazeObstacleDefinition CreateSlider(Vector2 start, Vector2 end, Vector2 size, float speed = 1.6f)
        {
            return new MazeObstacleDefinition
            {
                isSpinner = false,
                startPosition = start,
                endPosition = end,
                size = size,
                speed = speed
            };
        }

        public static MazeObstacleDefinition CreateSpinner(Vector2 center, Vector2 barSize, float angularSpeedDeg = 75f)
        {
            return new MazeObstacleDefinition
            {
                isSpinner = true,
                startPosition = center,
                endPosition = center,
                size = barSize,
                speed = angularSpeedDeg
            };
        }
    }

    [Serializable]
    public struct MazeBumperDefinition
    {
        public Vector2 position;
        public Vector2 size;
        public float rotationDeg;
        public float bounceForce;

        public MazeBumperDefinition(Vector2 position, Vector2 size, float rotationDeg = 0f, float bounceForce = 8.5f)
        {
            this.position = position;
            this.size = size;
            this.rotationDeg = rotationDeg;
            this.bounceForce = bounceForce;
        }
    }

    [Serializable]
    public struct MazeSwitchGateDefinition
    {
        public Vector2 switchPosition;
        public Vector2 gatePosition;
        public Vector2 gateSize;
        public float gateRotationDeg;

        public MazeSwitchGateDefinition(Vector2 switchPosition, Vector2 gatePosition, Vector2 gateSize, float gateRotationDeg = 0f)
        {
            this.switchPosition = switchPosition;
            this.gatePosition = gatePosition;
            this.gateSize = gateSize;
            this.gateRotationDeg = gateRotationDeg;
        }
    }

    [Serializable]
    public struct MazeMagnetDefinition
    {
        public Vector2 position;
        public float radius;
        public float pullStrength;

        public MazeMagnetDefinition(Vector2 position, float radius = 2.1f, float pullStrength = 16.5f)
        {
            this.position = position;
            this.radius = radius;
            this.pullStrength = pullStrength;
        }
    }

    [Serializable]
    public struct MazePendulumDefinition
    {
        public Vector2 pivotPosition;
        public float armLength;
        public float maxAngleDeg;
        public float swingSpeed;
        public float phaseOffsetDeg;
        public float baseRotationDeg;

        public MazePendulumDefinition(
            Vector2 pivotPosition,
            float armLength = 1.65f,
            float maxAngleDeg = 48f,
            float swingSpeed = 2.2f,
            float phaseOffsetDeg = 0f,
            float baseRotationDeg = 0f)
        {
            this.pivotPosition = pivotPosition;
            this.armLength = armLength;
            this.maxAngleDeg = maxAngleDeg;
            this.swingSpeed = swingSpeed;
            this.phaseOffsetDeg = phaseOffsetDeg;
            this.baseRotationDeg = baseRotationDeg;
        }
    }

    public enum MazeSurfaceZoneType
    {
        SpeedScale = 0,
        StickyGlue = 1
    }

    [Serializable]
    public struct MazeSurfaceZoneDefinition
    {
        public MazeSurfaceZoneType zoneType;
        public Vector2 position;
        public Vector2 size;
        public float rotationDeg;
        public float strength;

        public MazeSurfaceZoneDefinition(MazeSurfaceZoneType zoneType, Vector2 position, Vector2 size, float rotationDeg = 0f, float strength = 0f)
        {
            this.zoneType = zoneType;
            this.position = position;
            this.size = size;
            this.rotationDeg = rotationDeg;
            this.strength = strength > 0.01f
                ? strength
                : (zoneType == MazeSurfaceZoneType.SpeedScale ? 32f : 4.8f);
        }
    }

    [Serializable]
    public struct MazePortalPairDefinition
    {
        public Vector2 positionA;
        public Vector2 positionB;
        public float radius;
        public Color portalColor;

        public MazePortalPairDefinition(Vector2 a, Vector2 b, float radius = 0.34f, Color? tint = null)
        {
            this.positionA = a;
            this.positionB = b;
            this.radius = radius;
            this.portalColor = tint ?? new Color(0.24f, 0.86f, 1f, 1f);
        }
    }

    [Serializable]
    public struct MazeBreakableWallDefinition
    {
        public Vector2 position;
        public Vector2 size;
        public float rotationDeg;
        public float breakSpeed;

        public MazeBreakableWallDefinition(Vector2 position, Vector2 size, float rotationDeg = 0f, float breakSpeed = 5.2f)
        {
            this.position = position;
            this.size = size;
            this.rotationDeg = rotationDeg;
            this.breakSpeed = breakSpeed;
        }
    }

    [Serializable]
    public struct MazeRotatingBridgeDefinition
    {
        public Vector2 pivotPosition;
        public Vector2 armSize;
        public float stepAngleDeg;
        public float intervalSec;
        public float baseRotationDeg;

        public MazeRotatingBridgeDefinition(Vector2 pivot, Vector2 size, float stepAngle = 90f, float interval = 2.4f, float baseRot = 0f)
        {
            this.pivotPosition = pivot;
            this.armSize = size;
            this.stepAngleDeg = stepAngle;
            this.intervalSec = interval;
            this.baseRotationDeg = baseRot;
        }
    }

    [Serializable]
    public struct MazeOneWayGateDefinition
    {
        public Vector2 position;
        public Vector2 size;
        public float rotationDeg;

        public MazeOneWayGateDefinition(Vector2 position, Vector2 size, float rotationDeg = 0f)
        {
            this.position = position;
            this.size = size;
            this.rotationDeg = rotationDeg;
        }
    }

    [Serializable]
    public struct MazeSlingshotDefinition
    {
        public Vector2 anchorA;
        public Vector2 anchorB;
        public float launchForce;
        public bool isPitJumpCatapult;

        public MazeSlingshotDefinition(Vector2 a, Vector2 b, float launchForce = 11.5f, bool isPitJumpCatapult = false)
        {
            this.anchorA = a;
            this.anchorB = b;
            this.launchForce = launchForce;
            this.isPitJumpCatapult = isPitJumpCatapult;
        }
    }

    /// <summary>
    /// Data-driven definition for a single Geometry Box Tilt Maze level.
    /// Stores board dimensions, nostalgic plastic tray colors, walls, pit holes,
    /// moving/rotating obstacles, start/goal spots, twin-ball targets, magnets,
    /// swinging compasses, surface strips, and star time targets.
    /// </summary>
    [CreateAssetMenu(fileName = "GeometryMazeLevel_01", menuName = "Geometry Box Maze/Level Data")]
    public class GeometryMazeLevelData : ScriptableObject
    {
        [Header("Level Identity")]
        public int levelNumber = 1;
        public string levelName = "First Roll";
        public string difficultyLabel = "EASY";
        public string modeLabel = "CLASSIC";

        [Header("Geometry Box Board Styling")]
        public Vector2 trayInnerSize = new Vector2(7.6f, 11.6f);
        public Color trayColor = new Color(0.79f, 0.91f, 0.98f, 1f);
        public Color outerFrameColor = new Color(0.18f, 0.47f, 0.76f, 1f);
        public Color wallColor = new Color(0.95f, 0.98f, 1.0f, 1f);

        [Header("Progression & Star Targets")]
        public float threeStarTime = 16f;
        public float twoStarTime = 30f;
        [Tooltip("If > 0, player must finish within this many seconds or fail (Time Trial). 0 = Unlimited.")]
        public float timeTrialLimit = 0f;

        [Header("Gameplay Layout")]
        public Vector2 startPosition = new Vector2(-2.4f, -4.6f);
        public Vector2 goalPosition = new Vector2(2.4f, 4.6f);
        public float ballRadius = 0.29f;

        [Header("Twin-Ball Mode (Optional 2-Ball Puzzle)")]
        public bool hasSecondBall = false;
        [Tooltip("When true in 2-Ball mode, Blue Marble (Ball 1) must enter Pocket 1 and Gold Marble (Ball 2) must enter Pocket 2.")]
        public bool requireColorMatchedGoals = false;
        public Vector2 secondStartPosition = new Vector2(2.4f, -4.6f);
        public Vector2 secondGoalPosition = new Vector2(-2.4f, 4.6f);

        public List<MazeWallDefinition> walls = new List<MazeWallDefinition>();
        public List<MazeHoleDefinition> holes = new List<MazeHoleDefinition>();
        public List<MazeObstacleDefinition> obstacles = new List<MazeObstacleDefinition>();
        public List<Vector2> bonusPins = new List<Vector2>();
        public List<MazeBumperDefinition> eraserBumpers = new List<MazeBumperDefinition>();
        public List<MazeSwitchGateDefinition> switchGates = new List<MazeSwitchGateDefinition>();
        public List<MazeMagnetDefinition> magnets = new List<MazeMagnetDefinition>();
        public List<MazePendulumDefinition> pendulums = new List<MazePendulumDefinition>();
        public List<MazeSurfaceZoneDefinition> surfaceZones = new List<MazeSurfaceZoneDefinition>();
        public List<MazePortalPairDefinition> portalPairs = new List<MazePortalPairDefinition>();
        public List<MazeBreakableWallDefinition> breakableWalls = new List<MazeBreakableWallDefinition>();
        public List<MazeRotatingBridgeDefinition> rotatingBridges = new List<MazeRotatingBridgeDefinition>();
        public List<MazeOneWayGateDefinition> oneWayGates = new List<MazeOneWayGateDefinition>();
        public List<MazeSlingshotDefinition> slingshots = new List<MazeSlingshotDefinition>();
    }
}
