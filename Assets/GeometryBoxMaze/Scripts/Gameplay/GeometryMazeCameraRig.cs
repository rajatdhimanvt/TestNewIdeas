using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Drives the 2.5D perspective camera rig for Geometry Box Tilt Maze.
    /// Keeps Physics2D strictly planar at z = 0 while tilting the camera around the tray
    /// with phone tilt so elevated walls, shadows, and acrylic glare show realistic 3D depth.
    /// Also handles impact camera kicks and victory goal zoom without overwriting base pose.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class GeometryMazeCameraRig : MonoBehaviour
    {
        [Header("2.5D Perspective Framing")]
        [SerializeField] private float perspectiveFov = 26f;
        [SerializeField] private float baseOrthoHalfHeight = 8.4f;
        [SerializeField] private float baseTrayHalfWidth = 4.72f;
        [SerializeField] private float maxOrbitDeg = 6.8f;
        [SerializeField] private float maxRollDeg = 2.4f;
        [SerializeField] private float orbitFollowSpeed = 12f;

        private static GeometryMazeCameraRig instance;

        private Camera cam;
        private GeometryMazeTiltInput tiltInput;
        private readonly Vector3 trayFocusOrigin = new Vector3(0f, 0.25f, 0f);

        private Vector2 smoothedTilt;
        private Vector2 impactKickOffset;
        private Vector2 impactKickVel;
        private bool boardTiltEnabled = true;

        private bool goalZoomActive;
        private Vector3 goalZoomTarget;
        private float goalZoomBlend;

        private Vector3 teeterZoomTarget;
        private float teeterZoomBlend;
        private float teeterTimeoutTimer;
        private float fovPunchOffset;

        private float CurrentHalfHeight
        {
            get
            {
                if (cam == null) return baseOrthoHalfHeight;
                float aspect = Mathf.Max(0.32f, cam.aspect);
                float safeFrac = 0f;
                if (Screen.height > 0)
                {
                    Rect safe = Screen.safeArea;
                    float hiddenY = Mathf.Max(0f, Screen.height - safe.height);
                    safeFrac = Mathf.Clamp01(hiddenY / Screen.height);
                }
                float minHeightForHud = baseOrthoHalfHeight * (1f + safeFrac * 0.85f);
                return Mathf.Max(minHeightForHud, baseTrayHalfWidth / aspect);
            }
        }

        public static GeometryMazeCameraRig EnsureOnMainCamera()
        {
            if (instance != null) return instance;

            Camera main = Camera.main;
            if (main == null) return null;

            instance = main.GetComponent<GeometryMazeCameraRig>();
            if (instance == null)
            {
                instance = main.gameObject.AddComponent<GeometryMazeCameraRig>();
            }
            return instance;
        }

        public static void AddImpactKick(Vector2 normal, float amplitude)
        {
            if (instance == null || amplitude < 0.004f) return;
            Vector2 dir = normal.sqrMagnitude > 0.0001f ? -normal.normalized : Vector2.down;
            instance.impactKickOffset = Vector2.ClampMagnitude(instance.impactKickOffset + dir * amplitude, 0.22f);
        }

        public void BindTiltSource(GeometryMazeTiltInput input)
        {
            tiltInput = input;
        }

        public void SetGameplayBoardTiltActive(bool active)
        {
            boardTiltEnabled = active;
            if (!active)
            {
                goalZoomActive = false;
                goalZoomBlend = 0f;
            }
        }

        public void TriggerGoalZoom(Vector3 worldGoalPos)
        {
            goalZoomActive = true;
            goalZoomTarget = worldGoalPos;
        }

        public void TriggerTeeterFocus(Vector3 worldHolePos)
        {
            teeterZoomTarget = worldHolePos;
            teeterTimeoutTimer = 0.20f;
        }

        public void TriggerSpeedFovPunch(float amount = 2.2f)
        {
            float scale = GeometryMazeCosmetics.CameraTiltMultiplier;
            if (scale <= 0.01f) return;
            fovPunchOffset = Mathf.Max(fovPunchOffset, amount * scale);
        }

        public void ResetGoalZoom()
        {
            goalZoomActive = false;
            goalZoomBlend = 0f;
            teeterZoomBlend = 0f;
            teeterTimeoutTimer = 0f;
            fovPunchOffset = 0f;
        }

        private void Awake()
        {
            instance = this;
            cam = GetComponent<Camera>();
            ConfigurePerspectiveCamera();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void ConfigurePerspectiveCamera()
        {
            if (cam == null) return;
            cam.orthographic = false;
            cam.fieldOfView = perspectiveFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 120f;
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            if (cam.orthographic) ConfigurePerspectiveCamera();

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);

            Vector2 targetTilt = (boardTiltEnabled && tiltInput != null)
                ? Vector2.ClampMagnitude(tiltInput.CurrentTilt, 1.35f)
                : Vector2.zero;

            float followAlpha = 1f - Mathf.Exp(-orbitFollowSpeed * dt);
            smoothedTilt = Vector2.Lerp(smoothedTilt, targetTilt, followAlpha);

            impactKickOffset = Vector2.SmoothDamp(impactKickOffset, Vector2.zero, ref impactKickVel, 0.065f, 10f, dt);

            float halfRad = Mathf.Max(5f, perspectiveFov * 0.5f) * Mathf.Deg2Rad;
            float baseDist = CurrentHalfHeight / Mathf.Tan(halfRad);

            goalZoomBlend = Mathf.MoveTowards(goalZoomBlend, goalZoomActive ? 1f : 0f, dt * 2.4f);

            if (teeterTimeoutTimer > 0f)
            {
                teeterTimeoutTimer = Mathf.Max(0f, teeterTimeoutTimer - dt);
                teeterZoomBlend = Mathf.MoveTowards(teeterZoomBlend, 1f, dt * 4.5f);
            }
            else
            {
                teeterZoomBlend = Mathf.MoveTowards(teeterZoomBlend, 0f, dt * 3.2f);
            }

            float motionScale = GeometryMazeCosmetics.CameraTiltMultiplier;
            fovPunchOffset = Mathf.Lerp(fovPunchOffset, 0f, 1f - Mathf.Exp(-6.5f * dt));
            if (cam != null)
            {
                cam.fieldOfView = perspectiveFov + fovPunchOffset * motionScale;
            }

            float dist = Mathf.Lerp(baseDist, baseDist * 0.89f, teeterZoomBlend * (0.45f + 0.55f * motionScale));
            dist = Mathf.Lerp(dist, baseDist * 0.78f, goalZoomBlend);

            Vector3 pivot = Vector3.Lerp(trayFocusOrigin, new Vector3(teeterZoomTarget.x, teeterZoomTarget.y, 0f), teeterZoomBlend * 0.22f * motionScale);
            pivot = Vector3.Lerp(pivot, new Vector3(goalZoomTarget.x, goalZoomTarget.y, 0f), goalZoomBlend * 0.36f);

            // Negative camera offset places the tilted-down edge further away for authentic 3D tray depth
            float tiltGain = motionScale * (1f - goalZoomBlend * 0.7f);
            float yawDeg = -smoothedTilt.x * maxOrbitDeg * tiltGain;
            float pitchDeg = smoothedTilt.y * maxOrbitDeg * tiltGain;
            float rollDeg = -smoothedTilt.x * maxRollDeg * motionScale * (1f - goalZoomBlend * 0.8f);

            Quaternion orbitRot = Quaternion.Euler(pitchDeg, yawDeg, rollDeg);
            Vector3 desiredPos = pivot + orbitRot * new Vector3(0f, 0f, -dist);
            desiredPos.x += impactKickOffset.x;
            desiredPos.y += impactKickOffset.y;

            transform.position = desiredPos;
            transform.rotation = orbitRot;
        }
    }
}
