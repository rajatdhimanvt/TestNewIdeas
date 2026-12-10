using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Reads mobile Gyroscope-fused gravity + unbiased rotation-rate lead (with automatic
    /// accelerometer fallback), supports 3 control modes (Gyro3DFull, HandHeld45, TabletopFlat),
    /// tap-settled auto-centering, and Editor Keyboard / Drag fallback.
    /// </summary>
    public class GeometryMazeTiltInput : MonoBehaviour
    {
        private enum CalibrationState
        {
            Idle,
            WaitTapSettle,
            SamplingSteady,
            Calibrated
        }

        [Header("Tilt Tuning")]
        [SerializeField] private float maxTiltDegrees = 20f;
        [SerializeField] private float deadZone = 0.03f;
        [SerializeField] private float smoothingSpeed = 24f;
        [SerializeField] private float responseExponent = 0.92f;
        [SerializeField] private float keyboardRampSpeed = 7.5f;

        private Vector3 neutralGravity = new Vector3(0f, -0.45f, -0.89f).normalized;
        private Vector3 neutralRight = Vector3.right;
        private Vector3 neutralUp = new Vector3(0f, 0.89f, -0.45f).normalized;

        private CalibrationState calibrationState = CalibrationState.Idle;
        private float calibTimer;
        private float waitSettleDuration = 0.08f;
        private float maxCalibDuration = 0.42f;
        private Vector3 calibSum;
        private int calibSampleCount;
        private Vector3 lastCalibSample;
        private bool hasLastCalibSample;

        private Vector3 smoothedAccelFallback;
        private bool hasSmoothedAccelFallback;
        private bool hasLostFocus;

        private Vector2 filteredTilt;
        private Vector2 keyboardTilt;
        private Vector2 dragTilt;
        private Vector2 dragStartScreenPos;
        private Vector2 dragCurrentScreenPos;
        private bool isDraggingTilt;
        private float gyroTwistAccumX;
        private float sensitivity = GeometryMazeRuntimeTuning.DEFAULT_SENSITIVITY;

        private PointerEventData cachedPointerData;
        private readonly List<RaycastResult> uiRaycastHits = new List<RaycastResult>(8);

        public Vector2 CurrentTilt => filteredTilt;
        public bool IsDraggingTilt => isDraggingTilt;
        public Vector2 DragStartScreenPosition => dragStartScreenPos;
        public Vector2 DragCurrentScreenPosition => dragCurrentScreenPos;
        public Vector2 DragTiltVector => dragTilt;
        public Vector3 LastRawAcceleration { get; private set; }
        public Vector3 LastGyroRate { get; private set; }
        public Vector2 TiltAngleDegrees { get; private set; }
        public bool IsCalibrating => calibrationState == CalibrationState.WaitTapSettle || calibrationState == CalibrationState.SamplingSteady;
        public GeometryMazeTiltControlMode ControlMode => GeometryMazeCosmetics.TiltMode;

        public float Sensitivity
        {
            get => GeometryMazeRuntimeTuning.TiltSensitivity;
            set
            {
                GeometryMazeRuntimeTuning.TiltSensitivity = value;
                sensitivity = GeometryMazeRuntimeTuning.TiltSensitivity;
            }
        }

        public bool IsUsingMobileSensor { get; private set; }

        private void Awake()
        {
            ApplyLiveTuning();
            ApplyPresetNeutralForMode();
        }

        private void OnEnable()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged += ApplyLiveTuning;
            GeometryMazeCosmetics.OnCosmeticsChanged += HandleCosmeticsOrModeChanged;
            ApplyLiveTuning();
            EnsureMobileSensorsEnabled(forceToggleGyro: false);
        }

        private void OnDisable()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged -= ApplyLiveTuning;
            GeometryMazeCosmetics.OnCosmeticsChanged -= HandleCosmeticsOrModeChanged;
        }

        private void HandleCosmeticsOrModeChanged()
        {
            ApplyPresetNeutralForMode();
            BeginAutoCenterCalibration();
        }

        private void ApplyPresetNeutralForMode()
        {
            if (ControlMode == GeometryMazeTiltControlMode.TabletopFlat)
            {
                neutralGravity = new Vector3(0f, 0f, -1f);
            }
            else if (ControlMode == GeometryMazeTiltControlMode.HandHeld45)
            {
                neutralGravity = new Vector3(0f, -0.7071f, -0.7071f).normalized;
            }
            else
            {
                neutralGravity = new Vector3(0f, -0.45f, -0.89f).normalized;
            }
            RebuildNeutralBasis();
        }

        public void ApplyLiveTuning()
        {
            sensitivity = GeometryMazeRuntimeTuning.TiltSensitivity;
            maxTiltDegrees = GeometryMazeRuntimeTuning.MaxTiltDegrees;
            deadZone = GeometryMazeRuntimeTuning.DeadZone;
            smoothingSpeed = GeometryMazeRuntimeTuning.SmoothingSpeed;
            responseExponent = GeometryMazeRuntimeTuning.ResponseExponent;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                hasLostFocus = true;
                return;
            }

            if (hasLostFocus)
            {
                hasLostFocus = false;
                EnsureMobileSensorsEnabled(forceToggleGyro: true);
                BeginAutoCenterCalibration();
            }
            else
            {
                EnsureMobileSensorsEnabled(forceToggleGyro: false);
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                hasLostFocus = true;
                return;
            }

            if (hasLostFocus)
            {
                hasLostFocus = false;
                EnsureMobileSensorsEnabled(forceToggleGyro: true);
                BeginAutoCenterCalibration();
            }
        }

        private float nextSensorRetryTime = -10f;

        private void EnsureMobileSensorsEnabled(bool forceToggleGyro)
        {
            nextSensorRetryTime = Time.unscaledTime + 1.0f;

            try
            {
                if (SystemInfo.supportsGyroscope && Input.gyro != null)
                {
                    if (forceToggleGyro)
                    {
                        Input.gyro.enabled = false;
                    }
                    if (!Input.gyro.enabled)
                    {
                        Input.gyro.enabled = true;
                    }
                    Input.gyro.updateInterval = 1f / 60f;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GeometryMazeTiltInput] Legacy gyro enable skipped: {ex.Message}");
            }

            try
            {
                if (GravitySensor.current != null)
                {
                    if (!GravitySensor.current.enabled)
                    {
                        InputSystem.EnableDevice(GravitySensor.current);
                    }
                    GravitySensor.current.samplingFrequency = 60f;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GeometryMazeTiltInput] GravitySensor config skipped: {ex.Message}");
            }

            try
            {
                if (Accelerometer.current != null)
                {
                    if (!Accelerometer.current.enabled)
                    {
                        InputSystem.EnableDevice(Accelerometer.current);
                    }
                    Accelerometer.current.samplingFrequency = 60f;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GeometryMazeTiltInput] Accelerometer config skipped: {ex.Message}");
            }

            try
            {
                if (UnityEngine.InputSystem.Gyroscope.current != null)
                {
                    if (!UnityEngine.InputSystem.Gyroscope.current.enabled)
                    {
                        InputSystem.EnableDevice(UnityEngine.InputSystem.Gyroscope.current);
                    }
                    UnityEngine.InputSystem.Gyroscope.current.samplingFrequency = 60f;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[GeometryMazeTiltInput] InputSystem Gyroscope config skipped: {ex.Message}");
            }
        }

        /// <summary>
        /// Captures the player's current steady phone holding pose as exact (0, 0) center
        /// after a brief tap-vibration settle window.
        /// </summary>
        public void CalibrateNeutral()
        {
            StartCalibrationWindow(tapSettleDelay: 0.06f, maxDuration: 0.32f);
        }

        /// <summary>
        /// Starts a clean post-tap auto-center calibration window whenever gameplay starts, retries, or resumes.
        /// </summary>
        public void BeginAutoCenterCalibration()
        {
            StartCalibrationWindow(tapSettleDelay: 0.10f, maxDuration: 0.36f);
        }

        public void PrepareGameplayAutoCalibrationOnce()
        {
            BeginAutoCenterCalibration();
        }

        private void StartCalibrationWindow(float tapSettleDelay, float maxDuration)
        {
            filteredTilt = Vector2.zero;
            keyboardTilt = Vector2.zero;
            dragTilt = Vector2.zero;
            isDraggingTilt = false;
            gyroTwistAccumX = 0f;

            if (ControlMode == GeometryMazeTiltControlMode.TabletopFlat)
            {
                neutralGravity = new Vector3(0f, 0f, -1f);
                RebuildNeutralBasis();
                calibrationState = CalibrationState.Calibrated;
                return;
            }

            calibrationState = CalibrationState.WaitTapSettle;
            calibTimer = 0f;
            waitSettleDuration = tapSettleDelay;
            maxCalibDuration = maxDuration;
            calibSum = Vector3.zero;
            calibSampleCount = 0;
            hasLastCalibSample = false;
        }

        public void ResetInputState()
        {
            filteredTilt = Vector2.zero;
            keyboardTilt = Vector2.zero;
            dragTilt = Vector2.zero;
            isDraggingTilt = false;
            gyroTwistAccumX = 0f;
            TiltAngleDegrees = Vector2.zero;
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextSensorRetryTime && ShouldReEnableSensors())
            {
                EnsureMobileSensorsEnabled(forceToggleGyro: false);
            }

            Vector2 sensorTilt = Vector2.zero;
            IsUsingMobileSensor = false;

            if (TryReadGravityDirection(out Vector3 gravityDir, out bool isGyroFused))
            {
                LastRawAcceleration = gravityDir;
                IsUsingMobileSensor = true;
                sensorTilt = ProcessCalibrationAndComputeTilt(gravityDir, isGyroFused);
            }
            else
            {
                LastGyroRate = Vector3.zero;
            }

            Vector2 simKeyboard = ReadKeyboardSimulation();
            Vector2 simDrag = ReadPointerOrTouchDrag();
            Vector2 rawTilt = sensorTilt;

            if (simKeyboard.sqrMagnitude > 0.001f || simDrag.sqrMagnitude > 0.001f)
            {
                Vector2 combinedSim = simKeyboard + simDrag;
                if (combinedSim.sqrMagnitude > 1f) combinedSim.Normalize();
                rawTilt = IsUsingMobileSensor
                    ? Vector2.ClampMagnitude(sensorTilt + combinedSim, 1.75f)
                    : combinedSim;
            }

            float mag = rawTilt.magnitude;
            if (mag <= deadZone)
            {
                rawTilt = Vector2.zero;
            }
            else
            {
                float remapped = Mathf.Pow(
                    Mathf.Max(0f, mag - deadZone) / Mathf.Max(0.1f, 1f - deadZone),
                    Mathf.Clamp(responseExponent, 0.5f, 1.85f));
                rawTilt = (rawTilt / mag) * remapped;
            }

            Vector2 targetTilt = Vector2.ClampMagnitude(rawTilt * sensitivity, 1.85f);
            float alpha = 1f - Mathf.Exp(-smoothingSpeed * Time.unscaledDeltaTime);
            filteredTilt = Vector2.Lerp(filteredTilt, targetTilt, alpha);
            if (targetTilt == Vector2.zero && filteredTilt.sqrMagnitude < 0.00001f)
            {
                filteredTilt = Vector2.zero;
            }

            TiltAngleDegrees = filteredTilt * Mathf.Clamp(maxTiltDegrees, 8f, 55f);
        }

        private Vector2 ProcessCalibrationAndComputeTilt(Vector3 gravityDir, bool isGyroFused)
        {
            if (calibrationState == CalibrationState.Idle)
            {
                BeginAutoCenterCalibration();
            }

            if (calibrationState == CalibrationState.WaitTapSettle)
            {
                calibTimer += Time.unscaledDeltaTime;
                if (calibTimer >= waitSettleDuration)
                {
                    calibrationState = CalibrationState.SamplingSteady;
                    calibTimer = 0f;
                    calibSum = Vector3.zero;
                    calibSampleCount = 0;
                    hasLastCalibSample = false;
                }
                return Vector2.zero;
            }

            if (calibrationState == CalibrationState.SamplingSteady)
            {
                calibTimer += Time.unscaledDeltaTime;
                bool waitingForGyroWarmup = SafeIsLegacyGyroEnabled() && !isGyroFused && calibTimer < 0.18f;
                if (!waitingForGyroWarmup)
                {
                    bool steady = IsDeviceSteadyForCalibration(gravityDir);
                    if (steady || calibTimer >= maxCalibDuration * 0.65f)
                    {
                        calibSum += gravityDir;
                        calibSampleCount++;
                    }
                    else if (calibSampleCount > 0)
                    {
                        calibSum = gravityDir;
                        calibSampleCount = 1;
                    }
                }

                if (calibSampleCount >= 6 || calibTimer >= maxCalibDuration)
                {
                    Vector3 captured = calibSampleCount > 0 ? (calibSum / calibSampleCount) : gravityDir;
                    if (captured.sqrMagnitude > 0.001f)
                    {
                        neutralGravity = captured.normalized;
                        RebuildNeutralBasis();
                    }
                    calibrationState = CalibrationState.Calibrated;
                }
                return Vector2.zero;
            }

            return ComputeRelativeTilt(gravityDir);
        }

        private bool SafeIsLegacyGyroEnabled()
        {
            try
            {
                return SystemInfo.supportsGyroscope && Input.gyro != null && Input.gyro.enabled;
            }
            catch
            {
                return false;
            }
        }

        private bool ShouldReEnableSensors()
        {
            try
            {
                return (GravitySensor.current != null && !GravitySensor.current.enabled) ||
                       (Accelerometer.current != null && !Accelerometer.current.enabled) ||
                       (SystemInfo.supportsGyroscope && Input.gyro != null && !Input.gyro.enabled);
            }
            catch
            {
                return false;
            }
        }

        private bool IsDeviceSteadyForCalibration(Vector3 gravityDir)
        {
            bool steady = true;
            try
            {
                if (SystemInfo.supportsGyroscope && Input.gyro != null && Input.gyro.enabled)
                {
                    if (Input.gyro.rotationRateUnbiased.sqrMagnitude > 0.16f)
                    {
                        steady = false;
                    }
                }
            }
            catch
            {
                // Ignore transient gyro read failures on restricted devices.
            }

            if (hasLastCalibSample && Vector3.Angle(lastCalibSample, gravityDir) > 1.8f)
            {
                steady = false;
            }

            lastCalibSample = gravityDir;
            hasLastCalibSample = true;
            return steady;
        }

        private bool TryReadGravityDirection(out Vector3 gravityDir, out bool isGyroFused)
        {
            try
            {
                if (SystemInfo.supportsGyroscope && Input.gyro != null && Input.gyro.enabled)
                {
                    LastGyroRate = Input.gyro.rotationRateUnbiased;
                    Vector3 gyroGrav = Input.gyro.gravity;
                    if (gyroGrav.sqrMagnitude > 0.25f)
                    {
                        gravityDir = gyroGrav.normalized;
                        isGyroFused = true;
                        return true;
                    }
                }
                else if (UnityEngine.InputSystem.Gyroscope.current != null && UnityEngine.InputSystem.Gyroscope.current.enabled)
                {
                    LastGyroRate = UnityEngine.InputSystem.Gyroscope.current.angularVelocity.ReadValue();
                }
                else
                {
                    LastGyroRate = Vector3.zero;
                }
            }
            catch
            {
                LastGyroRate = Vector3.zero;
            }

            try
            {
                if (GravitySensor.current != null && GravitySensor.current.enabled)
                {
                    Vector3 g = GravitySensor.current.gravity.ReadValue();
                    if (g.sqrMagnitude > 0.25f)
                    {
                        gravityDir = g.normalized;
                        isGyroFused = true;
                        return true;
                    }
                }
            }
            catch
            {
                // Fall back to accelerometer/drag.
            }

            try
            {
                if (SystemInfo.supportsAccelerometer || Application.isMobilePlatform)
                {
                    Vector3 legacy = Input.acceleration;
                    if (legacy.sqrMagnitude > 0.25f)
                    {
                        gravityDir = SmoothRawAccelerometerFallback(legacy.normalized);
                        isGyroFused = false;
                        return true;
                    }
                }

                if (Accelerometer.current != null && Accelerometer.current.enabled)
                {
                    Vector3 a = Accelerometer.current.acceleration.ReadValue();
                    if (a.sqrMagnitude > 0.25f)
                    {
                        gravityDir = SmoothRawAccelerometerFallback(a.normalized);
                        isGyroFused = false;
                        return true;
                    }
                }
            }
            catch
            {
                // Fall back to drag/keyboard.
            }

            hasSmoothedAccelFallback = false;
            gravityDir = Vector3.zero;
            isGyroFused = false;
            return false;
        }

        private Vector3 SmoothRawAccelerometerFallback(Vector3 rawDir)
        {
            if (!hasSmoothedAccelFallback)
            {
                smoothedAccelFallback = rawDir;
                hasSmoothedAccelFallback = true;
                return rawDir;
            }

            float alpha = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            smoothedAccelFallback = Vector3.Slerp(smoothedAccelFallback, rawDir, alpha).normalized;
            return smoothedAccelFallback;
        }

        private void RebuildNeutralBasis()
        {
            Vector3 n = neutralGravity.sqrMagnitude > 0.001f
                ? neutralGravity.normalized
                : new Vector3(0f, -0.45f, -0.89f).normalized;
            neutralGravity = n;

            Vector3 rightProj = Vector3.right - Vector3.Dot(Vector3.right, n) * n;
            if (rightProj.sqrMagnitude < 0.04f)
            {
                rightProj = Vector3.Cross(Vector3.up, n);
            }
            neutralRight = rightProj.normalized;
            neutralUp = Vector3.Cross(neutralRight, n).normalized;
        }

        private Vector2 ComputeRelativeTilt(Vector3 gravityDir)
        {
            float gRight = Vector3.Dot(gravityDir, neutralRight);
            float gUp = Vector3.Dot(gravityDir, neutralUp);
            float gNeutral = Vector3.Dot(gravityDir, neutralGravity);

            float angleXDeg = Mathf.Atan2(gRight, gNeutral) * Mathf.Rad2Deg;
            float angleYDeg = Mathf.Atan2(gUp, gNeutral) * Mathf.Rad2Deg;

            // In Gyro3DFull mode, add steering-wheel twist + gyro rotation-rate predictive lead
            // so turning the phone around Z OR quick wrist tilts rotate the ball immediately without gravity lag.
            if (ControlMode == GeometryMazeTiltControlMode.Gyro3DFull && LastGyroRate.sqrMagnitude > 0.0001f)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

                // When holding phone upright or semi-upright, Z twist feels like steering wheel;
                // when flat, gravity X already shrinks near steep pitch, so Z twist seamlessly boosts steering X!
                float zSpinDegPerSec = -LastGyroRate.z * Mathf.Rad2Deg;
                float flatWeight = Mathf.Abs(neutralGravity.z); // higher when flat, still active when angled
                if (Mathf.Abs(zSpinDegPerSec) > 3.5f)
                {
                    gyroTwistAccumX = Mathf.Clamp(gyroTwistAccumX + zSpinDegPerSec * dt * Mathf.Lerp(0.45f, 0.90f, flatWeight), -18f, 18f);
                }
                else
                {
                    gyroTwistAccumX = Mathf.MoveTowards(gyroTwistAccumX, 0f, dt * 16f);
                }

                // Short predictive angular velocity lead (makes micro wrist turns snappy)
                float leadX = -LastGyroRate.y * Mathf.Rad2Deg * 0.028f;
                float leadY = -LastGyroRate.x * Mathf.Rad2Deg * 0.028f;
                angleXDeg += gyroTwistAccumX + leadX;
                angleYDeg += leadY;
            }
            else
            {
                gyroTwistAccumX = 0f;
            }

            float maxDeg = Mathf.Clamp(maxTiltDegrees, 8f, 65f);
            return Vector2.ClampMagnitude(new Vector2(angleXDeg / maxDeg, angleYDeg / maxDeg), 1.65f);
        }

        private Vector2 ReadKeyboardSimulation()
        {
            Vector2 dir = Vector2.zero;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) dir.x -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) dir.x += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) dir.y -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) dir.y += 1f;
            }
            else
            {
                dir.x = Input.GetAxisRaw("Horizontal");
                dir.y = Input.GetAxisRaw("Vertical");
            }

            if (dir.sqrMagnitude > 1f) dir.Normalize();
            keyboardTilt = Vector2.MoveTowards(keyboardTilt, dir, keyboardRampSpeed * Time.unscaledDeltaTime);
            return keyboardTilt;
        }

        private Vector2 ReadPointerOrTouchDrag()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                var touch = Touchscreen.current.primaryTouch;
                Vector2 touchPos = touch.position.ReadValue();
                if (touch.press.wasPressedThisFrame)
                {
                    int touchId = touch.touchId.ReadValue();
                    if (!IsScreenPointOverUI(touchPos, touchId))
                    {
                        isDraggingTilt = true;
                        dragStartScreenPos = touchPos;
                        dragCurrentScreenPos = touchPos;
                    }
                    else
                    {
                        isDraggingTilt = false;
                    }
                }
                else if (isDraggingTilt)
                {
                    dragCurrentScreenPos = touchPos;
                    dragTilt = Vector2.ClampMagnitude((touchPos - dragStartScreenPos) / 140f, 1f);
                }
                return dragTilt;
            }

            if (Mouse.current == null)
            {
                isDraggingTilt = false;
                dragTilt = Vector2.MoveTowards(dragTilt, Vector2.zero, keyboardRampSpeed * 2f * Time.unscaledDeltaTime);
                return dragTilt;
            }

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                if (IsScreenPointOverUI(mousePos, -1))
                {
                    isDraggingTilt = false;
                }
                else
                {
                    isDraggingTilt = true;
                    dragStartScreenPos = mousePos;
                    dragCurrentScreenPos = mousePos;
                }
            }
            else if (Mouse.current.leftButton.isPressed && isDraggingTilt)
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                dragCurrentScreenPos = mousePos;
                Vector2 delta = mousePos - dragStartScreenPos;
                dragTilt = Vector2.ClampMagnitude(delta / 140f, 1f);
            }
            else if (Mouse.current.leftButton.wasReleasedThisFrame || !Mouse.current.leftButton.isPressed)
            {
                isDraggingTilt = false;
                dragTilt = Vector2.MoveTowards(dragTilt, Vector2.zero, keyboardRampSpeed * 2f * Time.unscaledDeltaTime);
            }

            return dragTilt;
        }

        private bool IsScreenPointOverUI(Vector2 screenPos, int pointerId)
        {
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject() || EventSystem.current.IsPointerOverGameObject(pointerId))
            {
                return true;
            }

            if (cachedPointerData == null)
            {
                cachedPointerData = new PointerEventData(EventSystem.current);
            }
            cachedPointerData.Reset();
            cachedPointerData.position = screenPos;
            uiRaycastHits.Clear();
            EventSystem.current.RaycastAll(cachedPointerData, uiRaycastHits);
            return uiRaycastHits.Count > 0;
        }
    }
}
