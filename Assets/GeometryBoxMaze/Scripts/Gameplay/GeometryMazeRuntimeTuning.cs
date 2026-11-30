using System;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Persistent runtime physics and tilt configuration store for Geometry Box Tilt Maze.
    /// Allows tuning every ball physics and mobile tilt parameter live during gameplay
    /// and persists edits across restarts via PlayerPrefs.
    /// </summary>
    public static class GeometryMazeRuntimeTuning
    {
        private const string PREF_SENSITIVITY = "GeometryMaze_TiltSensitivity";
        private const string PREF_ACCEL = "GeometryMaze_TuneAccel";
        private const string PREF_MAX_SPEED = "GeometryMaze_TuneMaxSpeed";
        private const string PREF_DRAG = "GeometryMaze_TuneDrag";
        private const string PREF_MASS = "GeometryMaze_TuneMass";
        private const string PREF_BOUNCE = "GeometryMaze_TuneBounce";
        private const string PREF_WALL_FRICTION = "GeometryMaze_TuneWallFriction";
        private const string PREF_BALL_SIZE = "GeometryMaze_TuneBallSize";
        private const string PREF_MAX_TILT_DEG = "GeometryMaze_TuneMaxTiltDeg";
        private const string PREF_DEAD_ZONE = "GeometryMaze_TuneDeadZone";
        private const string PREF_SMOOTHING = "GeometryMaze_TuneSmoothing";
        private const string PREF_RESPONSE_EXP = "GeometryMaze_TuneResponseExp";

        public const float DEFAULT_ACCEL = 46f;
        public const float DEFAULT_MAX_SPEED = 12.5f;
        public const float DEFAULT_DRAG = 0.52f;
        public const float DEFAULT_MASS = 1.0f;
        public const float DEFAULT_BOUNCE = 0.44f;
        public const float DEFAULT_WALL_FRICTION = 0.004f;
        public const float DEFAULT_BALL_SIZE = 1.0f;

        public const float DEFAULT_SENSITIVITY = 1.35f;
        public const float DEFAULT_MAX_TILT_DEG = 15f;
        public const float DEFAULT_DEAD_ZONE = 0.015f;
        public const float DEFAULT_SMOOTHING = 24f;
        public const float DEFAULT_RESPONSE_EXP = 0.78f;

        private static bool loaded;
        private static float acceleration = DEFAULT_ACCEL;
        private static float maxSpeed = DEFAULT_MAX_SPEED;
        private static float linearDrag = DEFAULT_DRAG;
        private static float mass = DEFAULT_MASS;
        private static float bounciness = DEFAULT_BOUNCE;
        private static float wallFriction = DEFAULT_WALL_FRICTION;
        private static float ballSizeMult = DEFAULT_BALL_SIZE;

        private static float tiltSensitivity = DEFAULT_SENSITIVITY;
        private static float maxTiltDegrees = DEFAULT_MAX_TILT_DEG;
        private static float deadZone = DEFAULT_DEAD_ZONE;
        private static float smoothingSpeed = DEFAULT_SMOOTHING;
        private static float responseExponent = DEFAULT_RESPONSE_EXP;

        public static event Action OnTuningChanged;

        public static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;

            acceleration = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_ACCEL, DEFAULT_ACCEL), 15f, 95f);
            maxSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_MAX_SPEED, DEFAULT_MAX_SPEED), 4f, 24f);
            linearDrag = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_DRAG, DEFAULT_DRAG), 0f, 3.5f);
            mass = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_MASS, DEFAULT_MASS), 0.25f, 3.5f);
            bounciness = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_BOUNCE, DEFAULT_BOUNCE), 0f, 0.95f);
            wallFriction = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_WALL_FRICTION, DEFAULT_WALL_FRICTION), 0f, 0.4f);
            ballSizeMult = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_BALL_SIZE, DEFAULT_BALL_SIZE), 0.7f, 1.35f);

            tiltSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_SENSITIVITY, DEFAULT_SENSITIVITY), 0.5f, 2.5f);
            maxTiltDegrees = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_MAX_TILT_DEG, DEFAULT_MAX_TILT_DEG), 6f, 35f);
            deadZone = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_DEAD_ZONE, DEFAULT_DEAD_ZONE), 0f, 0.08f);
            smoothingSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_SMOOTHING, DEFAULT_SMOOTHING), 6f, 45f);
            responseExponent = Mathf.Clamp(PlayerPrefs.GetFloat(PREF_RESPONSE_EXP, DEFAULT_RESPONSE_EXP), 0.5f, 1.4f);
        }

        public static float Acceleration
        {
            get { EnsureLoaded(); return acceleration; }
            set => SetValue(ref acceleration, Mathf.Clamp(value, 15f, 95f), PREF_ACCEL);
        }

        public static float MaxSpeed
        {
            get { EnsureLoaded(); return maxSpeed; }
            set => SetValue(ref maxSpeed, Mathf.Clamp(value, 4f, 24f), PREF_MAX_SPEED);
        }

        public static float LinearDrag
        {
            get { EnsureLoaded(); return linearDrag; }
            set => SetValue(ref linearDrag, Mathf.Clamp(value, 0f, 3.5f), PREF_DRAG);
        }

        public static float Mass
        {
            get { EnsureLoaded(); return mass; }
            set => SetValue(ref mass, Mathf.Clamp(value, 0.25f, 3.5f), PREF_MASS);
        }

        public static float Bounciness
        {
            get { EnsureLoaded(); return bounciness; }
            set => SetValue(ref bounciness, Mathf.Clamp(value, 0f, 0.95f), PREF_BOUNCE);
        }

        public static float WallFriction
        {
            get { EnsureLoaded(); return wallFriction; }
            set => SetValue(ref wallFriction, Mathf.Clamp(value, 0f, 0.4f), PREF_WALL_FRICTION);
        }

        public static float BallSizeMult
        {
            get { EnsureLoaded(); return ballSizeMult; }
            set => SetValue(ref ballSizeMult, Mathf.Clamp(value, 0.7f, 1.35f), PREF_BALL_SIZE);
        }

        public static float TiltSensitivity
        {
            get { EnsureLoaded(); return tiltSensitivity; }
            set => SetValue(ref tiltSensitivity, Mathf.Clamp(value, 0.5f, 2.5f), PREF_SENSITIVITY);
        }

        public static float MaxTiltDegrees
        {
            get { EnsureLoaded(); return maxTiltDegrees; }
            set => SetValue(ref maxTiltDegrees, Mathf.Clamp(value, 6f, 35f), PREF_MAX_TILT_DEG);
        }

        public static float DeadZone
        {
            get { EnsureLoaded(); return deadZone; }
            set => SetValue(ref deadZone, Mathf.Clamp(value, 0f, 0.08f), PREF_DEAD_ZONE);
        }

        public static float SmoothingSpeed
        {
            get { EnsureLoaded(); return smoothingSpeed; }
            set => SetValue(ref smoothingSpeed, Mathf.Clamp(value, 6f, 45f), PREF_SMOOTHING);
        }

        public static float ResponseExponent
        {
            get { EnsureLoaded(); return responseExponent; }
            set => SetValue(ref responseExponent, Mathf.Clamp(value, 0.5f, 1.4f), PREF_RESPONSE_EXP);
        }

        public static void ApplyLightSteelPreset()
        {
            ApplyBatch(
                accel: DEFAULT_ACCEL,
                maxSpd: DEFAULT_MAX_SPEED,
                drag: DEFAULT_DRAG,
                ballMass: DEFAULT_MASS,
                bounce: DEFAULT_BOUNCE,
                friction: DEFAULT_WALL_FRICTION,
                sizeMult: DEFAULT_BALL_SIZE,
                sens: DEFAULT_SENSITIVITY,
                maxTilt: DEFAULT_MAX_TILT_DEG,
                dz: DEFAULT_DEAD_ZONE,
                smooth: DEFAULT_SMOOTHING,
                exp: DEFAULT_RESPONSE_EXP);
        }

        public static void ApplyFeatherFastPreset()
        {
            ApplyBatch(
                accel: 62f,
                maxSpd: 16.5f,
                drag: 0.30f,
                ballMass: 0.70f,
                bounce: 0.56f,
                friction: 0.002f,
                sizeMult: 1.0f,
                sens: 1.55f,
                maxTilt: 12f,
                dz: 0.012f,
                smooth: 28f,
                exp: 0.70f);
        }

        public static void ApplyHeavyClassicPreset()
        {
            ApplyBatch(
                accel: 38f,
                maxSpd: 10.5f,
                drag: 0.85f,
                ballMass: 1.65f,
                bounce: 0.32f,
                friction: 0.008f,
                sizeMult: 1.0f,
                sens: 1.20f,
                maxTilt: 19f,
                dz: 0.018f,
                smooth: 20f,
                exp: 0.92f);
        }

        public static void ResetToDefaults()
        {
            ApplyLightSteelPreset();
        }

        private static void ApplyBatch(
            float accel, float maxSpd, float drag, float ballMass, float bounce, float friction, float sizeMult,
            float sens, float maxTilt, float dz, float smooth, float exp)
        {
            loaded = true;
            acceleration = accel;
            maxSpeed = maxSpd;
            linearDrag = drag;
            mass = ballMass;
            bounciness = bounce;
            wallFriction = friction;
            ballSizeMult = sizeMult;
            tiltSensitivity = sens;
            maxTiltDegrees = maxTilt;
            deadZone = dz;
            smoothingSpeed = smooth;
            responseExponent = exp;

            PlayerPrefs.SetFloat(PREF_ACCEL, acceleration);
            PlayerPrefs.SetFloat(PREF_MAX_SPEED, maxSpeed);
            PlayerPrefs.SetFloat(PREF_DRAG, linearDrag);
            PlayerPrefs.SetFloat(PREF_MASS, mass);
            PlayerPrefs.SetFloat(PREF_BOUNCE, bounciness);
            PlayerPrefs.SetFloat(PREF_WALL_FRICTION, wallFriction);
            PlayerPrefs.SetFloat(PREF_BALL_SIZE, ballSizeMult);
            PlayerPrefs.SetFloat(PREF_SENSITIVITY, tiltSensitivity);
            PlayerPrefs.SetFloat(PREF_MAX_TILT_DEG, maxTiltDegrees);
            PlayerPrefs.SetFloat(PREF_DEAD_ZONE, deadZone);
            PlayerPrefs.SetFloat(PREF_SMOOTHING, smoothingSpeed);
            PlayerPrefs.SetFloat(PREF_RESPONSE_EXP, responseExponent);
            PlayerPrefs.Save();

            OnTuningChanged?.Invoke();
        }

        private static void SetValue(ref float field, float clamped, string prefKey)
        {
            EnsureLoaded();
            if (Mathf.Approximately(field, clamped)) return;
            field = clamped;
            PlayerPrefs.SetFloat(prefKey, clamped);
            OnTuningChanged?.Invoke();
        }
    }
}
