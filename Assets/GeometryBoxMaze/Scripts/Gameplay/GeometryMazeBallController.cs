using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Controls the metallic steel ball rolling inside the Geometry Box Maze.
    /// Applies smooth tilt acceleration, realistic plastic-wall bounce SFX,
    /// dynamic shadow offset, hole-falling sink animation, and goal pocket settle.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class GeometryMazeBallController : MonoBehaviour
    {
        [Header("Physics Tuning")]
        [SerializeField] private float accelerationStrength = 48f;
        [SerializeField] private float maxSpeed = 18.5f;
        [SerializeField] private float linearDrag = 1.05f;
        [SerializeField] private float rollingResistance = 0.22f;

        [Header("Visuals")]
        [SerializeField] private Transform shadowTransform;
        [SerializeField] private Transform glintTransform;
        [SerializeField] private Sprite rippleSprite;
        [SerializeField] private Vector2 baseShadowOffset = new Vector2(0.055f, -0.07f);

        private Rigidbody2D rb;
        private CircleCollider2D circleCol;
        private SpriteRenderer ballRenderer;
        private SpriteRenderer shadowRenderer;
        private SpriteRenderer glintRenderer;
        private GeometryMazeTiltInput tiltInput;
        private PhysicsMaterial2D steelPhysicsMat;

        private bool isControlledActive;
        private bool isTransitioning;
        private bool isCapturedInGoal;
        private int ballIndex;
        private Color ballTint = Color.white;
        private float lastTapSoundTime;
        private float trailSpawnTimer;
        private float ballRadius = 0.29f;
        private float baseBallRadius = 0.29f;
        private Vector3 initialLocalScale = Vector3.one;
        private Vector3 lastSafePosition;
        private float safeSampleTimer;
        private float holeImmunityTimer;
        private Vector3 camRestPos;
        private bool hasCamRestPos;
        private Coroutine activeTransition;
        private Coroutine camKickRoutine;

        private const int FX_POOL_SIZE = 14;

        private struct PooledRippleFx
        {
            public GameObject go;
            public Transform transform;
            public SpriteRenderer renderer;
            public bool active;
            public float elapsed;
            public float duration;
            public float startScale;
            public float endScale;
            public float startAlpha;
        }

        public struct ColliderBallCache
        {
            private Collider2D c0;
            private GeometryMazeBallController b0;
            private Collider2D c1;
            private GeometryMazeBallController b1;

            public GeometryMazeBallController Resolve(Collider2D other)
            {
                if (other == null) return null;
                if (other == c0) return b0;
                if (other == c1) return b1;

                GeometryMazeBallController ball = other.GetComponent<GeometryMazeBallController>();
                if (c0 == null)
                {
                    c0 = other;
                    b0 = ball;
                }
                else
                {
                    c1 = other;
                    b1 = ball;
                }
                return ball;
            }
        }

        private PooledRippleFx[] fxPool;
        private GameObject fxPoolRoot;
        private int nextFxSlot;
        private IReadOnlyList<GeometryMazeHole> cachedHoles;
        private Camera cachedMainCam;
        private static readonly List<Collider2D> overlapFallbackHits = new List<Collider2D>(4);
        private static readonly ContactFilter2D noContactFilter = new ContactFilter2D().NoFilter();

        // Per-physics-step accumulators reset after each FixedUpdate
        private Vector2 frameExternalForce;
        private float frameDragMult = 1f;
        private float frameMaxSpeedMult = 1f;

        public int BallIndex => ballIndex;
        public Rigidbody2D AttachedRigidbody => rb;
        public bool IsFrozenOrTransitioning => !isControlledActive || isTransitioning || isCapturedInGoal;
        public bool HasHoleImmunity => holeImmunityTimer > 0f;
        public float CurrentSpeed => rb != null ? rb.linearVelocity.magnitude : 0f;
        public float CurrentSpeedNormalized => (!isControlledActive || isTransitioning || isCapturedInGoal || rb == null)
            ? 0f
            : Mathf.Clamp01(rb.linearVelocity.magnitude / Mathf.Max(0.1f, maxSpeed));

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            circleCol = GetComponent<CircleCollider2D>();
            ballRenderer = GetComponent<SpriteRenderer>();
            initialLocalScale = transform.localScale;

            rb.gravityScale = 0f;
            rb.linearDamping = linearDrag;
            rb.angularDamping = 0.8f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            steelPhysicsMat = new PhysicsMaterial2D("GeometryBoxSteelBallMat")
            {
                bounciness = 0.24f,
                friction = 0.002f
            };
            circleCol.sharedMaterial = steelPhysicsMat;

            if (shadowTransform == null)
            {
                Transform found = transform.Find("BallShadow");
                if (found != null) shadowTransform = found;
            }
            if (shadowTransform != null)
            {
                shadowRenderer = shadowTransform.GetComponent<SpriteRenderer>();
            }

            if (glintTransform == null)
            {
                Transform foundGlint = transform.Find("BallGlint");
                if (foundGlint != null) glintTransform = foundGlint;
            }
            if (glintTransform != null)
            {
                glintRenderer = glintTransform.GetComponent<SpriteRenderer>();
            }

            cachedMainCam = Camera.main;
            if (cachedMainCam != null)
            {
                camRestPos = cachedMainCam.transform.position;
                hasCamRestPos = true;
            }
        }

        public void SetActiveHoles(IReadOnlyList<GeometryMazeHole> holes)
        {
            cachedHoles = holes;
        }

        private void OnEnable()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged += ApplyLiveTuning;
            ApplyLiveTuning();
        }

        private void OnDisable()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged -= ApplyLiveTuning;
        }

        private void OnDestroy()
        {
            if (steelPhysicsMat != null)
            {
                Destroy(steelPhysicsMat);
            }
            if (fxPoolRoot != null)
            {
                Destroy(fxPoolRoot);
                fxPoolRoot = null;
            }
        }

        public void ApplyLiveTuning()
        {
            accelerationStrength = GeometryMazeRuntimeTuning.Acceleration;
            maxSpeed = GeometryMazeRuntimeTuning.MaxSpeed;
            linearDrag = GeometryMazeRuntimeTuning.LinearDrag;

            if (rb != null)
            {
                rb.mass = GeometryMazeRuntimeTuning.Mass;
                rb.linearDamping = linearDrag * frameDragMult;
            }

            if (steelPhysicsMat != null)
            {
                bool matChanged = !Mathf.Approximately(steelPhysicsMat.bounciness, GeometryMazeRuntimeTuning.Bounciness)
                               || !Mathf.Approximately(steelPhysicsMat.friction, GeometryMazeRuntimeTuning.WallFriction);
                steelPhysicsMat.bounciness = GeometryMazeRuntimeTuning.Bounciness;
                steelPhysicsMat.friction = GeometryMazeRuntimeTuning.WallFriction;
                if (matChanged && circleCol != null)
                {
                    circleCol.sharedMaterial = null;
                    circleCol.sharedMaterial = steelPhysicsMat;
                }
            }

            if (!isTransitioning && !isCapturedInGoal)
            {
                ApplySizeScale(baseBallRadius * GeometryMazeRuntimeTuning.BallSizeMult);
            }
        }

        private void ApplySizeScale(float effectiveRadius)
        {
            ballRadius = Mathf.Clamp(effectiveRadius, 0.14f, 0.45f);
            float diameterScale = (ballRadius * 2f) / 1.24f; // Chrome_Steel_Ball.png is 128px @ 100 PPU (~1.24 visual sphere units)
            initialLocalScale = new Vector3(diameterScale, diameterScale, 1f);
            transform.localScale = initialLocalScale;

            if (circleCol != null)
            {
                circleCol.radius = diameterScale > 0.01f ? (ballRadius / diameterScale) : ballRadius;
            }
        }

        public void SetBallIdentity(int index, Color? tintOverride = null)
        {
            ballIndex = index;
            ballTint = tintOverride ?? Color.white;
            if (ballRenderer != null)
            {
                Color c = ballTint;
                c.a = ballRenderer.color.a;
                ballRenderer.color = c;
            }
        }

        public void AddExternalForce(Vector2 force)
        {
            frameExternalForce += force;
        }

        public void ApplySurfaceModifiers(float speedMultiplier, float dragMultiplier, Vector2 boostForce)
        {
            frameMaxSpeedMult = Mathf.Max(frameMaxSpeedMult, speedMultiplier);
            if (speedMultiplier < 1f)
            {
                // Slow zones cap speed rather than being overridden by default 1.0f
                frameMaxSpeedMult = Mathf.Min(frameMaxSpeedMult, speedMultiplier);
            }
            frameDragMult = Mathf.Max(frameDragMult, dragMultiplier);
            if (dragMultiplier < 1f)
            {
                frameDragMult = Mathf.Min(frameDragMult, dragMultiplier);
            }
            frameExternalForce += boostForce;
        }

        public void Initialize(GeometryMazeTiltInput inputSource, float radius, Vector3 spawnPosition)
        {
            tiltInput = inputSource;
            baseBallRadius = Mathf.Max(0.16f, radius);

            if (activeTransition != null)
            {
                StopCoroutine(activeTransition);
                activeTransition = null;
            }

            isTransitioning = false;
            isCapturedInGoal = false;
            isControlledActive = true;
            holeImmunityTimer = 0f;
            safeSampleTimer = 0f;
            lastSafePosition = spawnPosition;
            frameExternalForce = Vector2.zero;
            frameDragMult = 1f;
            frameMaxSpeedMult = 1f;

            ApplyLiveTuning();
            ApplySizeScale(baseBallRadius * GeometryMazeRuntimeTuning.BallSizeMult);
            transform.position = spawnPosition;
            transform.rotation = Quaternion.identity;

            if (circleCol != null)
            {
                circleCol.enabled = true;
            }

            if (rb != null)
            {
                rb.simulated = true;
                rb.linearDamping = linearDrag;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            if (ballRenderer != null)
            {
                Color c = ballTint;
                c.a = 1f;
                ballRenderer.color = c;
            }

            if (shadowTransform != null)
            {
                shadowTransform.localPosition = baseShadowOffset;
                shadowTransform.gameObject.SetActive(true);
            }
            if (shadowRenderer != null)
            {
                Color sc = shadowRenderer.color;
                sc.a = 1f;
                shadowRenderer.color = sc;
            }

            if (glintTransform != null)
            {
                glintTransform.localPosition = Vector3.zero;
                glintTransform.gameObject.SetActive(true);
            }
            if (glintRenderer != null)
            {
                Color gc = glintRenderer.color;
                gc.a = 1f;
                glintRenderer.color = gc;
            }
            DeactivatePooledRipples();
        }

        public void SetSimulationActive(bool active)
        {
            isControlledActive = active;
            if (!active && rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
        }

        public void ReviveAtSafeSpot()
        {
            if (activeTransition != null)
            {
                StopCoroutine(activeTransition);
                activeTransition = null;
            }

            isTransitioning = false;
            isCapturedInGoal = false;
            isControlledActive = true;
            holeImmunityTimer = 1.65f;
            frameExternalForce = Vector2.zero;
            frameDragMult = 1f;
            frameMaxSpeedMult = 1f;

            ApplySizeScale(baseBallRadius * GeometryMazeRuntimeTuning.BallSizeMult);
            transform.position = lastSafePosition;
            transform.rotation = Quaternion.identity;

            if (circleCol != null) circleCol.enabled = true;
            if (rb != null)
            {
                rb.simulated = true;
                rb.linearDamping = linearDrag;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            if (ballRenderer != null)
            {
                Color c = ballTint;
                c.a = 1f;
                ballRenderer.color = c;
            }
            if (shadowTransform != null)
            {
                shadowTransform.localPosition = baseShadowOffset;
                shadowTransform.gameObject.SetActive(true);
            }
            if (glintRenderer != null)
            {
                Color gc = glintRenderer.color;
                gc.a = 1f;
                glintRenderer.color = gc;
            }
            DeactivatePooledRipples();
        }

        private void FixedUpdate()
        {
            if (!isControlledActive || isTransitioning || isCapturedInGoal || rb == null)
            {
                frameExternalForce = Vector2.zero;
                frameDragMult = 1f;
                frameMaxSpeedMult = 1f;
                return;
            }

            rb.linearDamping = linearDrag * frameDragMult;

            Vector2 tilt = tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero;
            Vector2 totalForce = tilt * accelerationStrength + frameExternalForce;
            if (totalForce.sqrMagnitude > 0.0001f)
            {
                rb.AddForce(totalForce, ForceMode2D.Force);
            }

            // Gentle surface rolling friction that yields during slight tilts while letting centered rests settle cleanly
            Vector2 vel = rb.linearVelocity;
            float speed = vel.magnitude;
            if (speed > 0.05f)
            {
                float activeResistance = rollingResistance * frameDragMult;
                if (tilt.sqrMagnitude > 0.002f)
                {
                    activeResistance *= 0.45f;
                }
                rb.AddForce(-(vel / speed) * activeResistance, ForceMode2D.Force);
            }
            else if (totalForce.sqrMagnitude < 0.015f)
            {
                rb.linearVelocity = Vector2.zero;
            }

            float capSpeed = maxSpeed * frameMaxSpeedMult;
            if (rb.linearVelocity.magnitude > capSpeed)
            {
                rb.linearVelocity = rb.linearVelocity.normalized * capSpeed;
            }

            frameExternalForce = Vector2.zero;
            frameDragMult = 1f;
            frameMaxSpeedMult = 1f;
        }

        private void LateUpdate()
        {
            UpdatePooledRipples(Time.deltaTime);

            if (isTransitioning) return;

            if (holeImmunityTimer > 0f)
            {
                holeImmunityTimer = Mathf.Max(0f, holeImmunityTimer - Time.deltaTime);
                if (ballRenderer != null)
                {
                    Color c = ballTint;
                    c.a = holeImmunityTimer > 0f ? (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 12f))) : 1f;
                    ballRenderer.color = c;
                }
            }

            if (isControlledActive && !isCapturedInGoal && rb != null && holeImmunityTimer <= 0f)
            {
                safeSampleTimer += Time.deltaTime;
                if (safeSampleTimer >= 0.25f)
                {
                    safeSampleTimer = 0f;
                    if (rb.linearVelocity.sqrMagnitude < 81f && !IsNearHole(transform.position, 0.85f))
                    {
                        lastSafePosition = transform.position;
                    }
                }
            }

            Vector2 visTilt = Vector2.ClampMagnitude(tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero, 1.15f);
            Vector2 velNudge = rb != null ? Vector2.ClampMagnitude(rb.linearVelocity * 0.003f, 0.03f) : Vector2.zero;
            if (shadowTransform != null)
            {
                shadowTransform.localPosition = baseShadowOffset - visTilt * 0.06f;
            }

            if (glintTransform != null)
            {
                // Shift overhead specular highlight with tilt & velocity so the marble feels light and agile
                glintTransform.localPosition = visTilt * 0.06f + velNudge;
            }

            if (isControlledActive && rb != null)
            {
                float sqrSpeed = rb.linearVelocity.sqrMagnitude;
                if (sqrSpeed > 2.89f) // > 1.7f
                {
                    trailSpawnTimer += Time.deltaTime;
                    if (trailSpawnTimer >= 0.045f)
                    {
                        trailSpawnTimer = 0f;
                        SpawnRollSheenDot(Mathf.Sqrt(sqrSpeed));
                    }
                }
            }
        }

        private bool IsNearHole(Vector2 pos, float checkRadius)
        {
            if (cachedHoles != null)
            {
                for (int i = 0; i < cachedHoles.Count; i++)
                {
                    GeometryMazeHole hole = cachedHoles[i];
                    if (hole == null) continue;
                    float combined = checkRadius + hole.HoleWorldRadius;
                    Vector2 diff = (Vector2)hole.transform.position - pos;
                    if (diff.sqrMagnitude <= combined * combined)
                    {
                        return true;
                    }
                }
                return false;
            }

            overlapFallbackHits.Clear();
            int hitCount = Physics2D.OverlapCircle(pos, checkRadius, noContactFilter, overlapFallbackHits);
            for (int i = 0; i < hitCount; i++)
            {
                if (overlapFallbackHits[i] != null && overlapFallbackHits[i].GetComponent<GeometryMazeHole>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isTransitioning || !isControlledActive) return;

            float impact = collision.relativeVelocity.magnitude;
            if (impact > 0.85f && Time.unscaledTime - lastTapSoundTime > 0.055f)
            {
                lastTapSoundTime = Time.unscaledTime;
                float vol = Mathf.Clamp01((impact - 0.8f) / 6.0f);
                GeometryMazeAudio.PlayWallTap(vol);

                if (impact > 2.6f)
                    GeometryMazeHaptics.TriggerMediumImpact();
                else
                    GeometryMazeHaptics.TriggerLightImpact();

                if (impact > 1.75f && collision.contactCount > 0)
                {
                    SpawnImpactRipple(collision.GetContact(0).point, vol);
                }
            }
        }

        private void SpawnImpactRipple(Vector2 worldPoint, float intensity)
        {
            SpawnPooledRipple(
                new Vector3(worldPoint.x, worldPoint.y, 0f),
                sortingOrder: 7,
                duration: 0.24f,
                startScale: 0.14f,
                endScale: 0.55f + intensity * 0.25f,
                startAlpha: Mathf.Lerp(0.32f, 0.7f, intensity));
        }

        private void SpawnRollSheenDot(float speed)
        {
            SpawnPooledRipple(
                transform.position,
                sortingOrder: 2,
                duration: 0.22f,
                startScale: 0.28f,
                endScale: 0.06f,
                startAlpha: Mathf.Clamp(speed / maxSpeed, 0.2f, 1f) * 0.22f);
        }

        private void EnsureFxPool(Sprite spr)
        {
            if ((fxPool != null && fxPoolRoot != null) || spr == null) return;

            fxPool = new PooledRippleFx[FX_POOL_SIZE];
            fxPoolRoot = new GameObject($"BallFxPool_{GetInstanceID()}");
            if (transform.parent != null)
            {
                fxPoolRoot.transform.SetParent(transform.parent, false);
            }

            for (int i = 0; i < FX_POOL_SIZE; i++)
            {
                GameObject obj = new GameObject("PooledRippleFx");
                obj.transform.SetParent(fxPoolRoot.transform, false);
                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.color = Color.white;
                obj.SetActive(false);

                fxPool[i] = new PooledRippleFx
                {
                    go = obj,
                    transform = obj.transform,
                    renderer = sr,
                    active = false
                };
            }
        }

        private void DeactivatePooledRipples()
        {
            if (fxPool == null) return;
            for (int i = 0; i < fxPool.Length; i++)
            {
                fxPool[i].active = false;
                if (fxPool[i].go != null) fxPool[i].go.SetActive(false);
            }
        }

        private void SpawnPooledRipple(Vector3 worldPos, int sortingOrder, float duration, float startScale, float endScale, float startAlpha)
        {
            Sprite spr = rippleSprite != null ? rippleSprite : (ballRenderer != null ? ballRenderer.sprite : null);
            if (spr == null) return;

            EnsureFxPool(spr);
            if (fxPool == null) return;

            ref PooledRippleFx slot = ref fxPool[nextFxSlot];
            nextFxSlot = (nextFxSlot + 1) % FX_POOL_SIZE;

            if (slot.go == null) return;
            slot.active = true;
            slot.elapsed = 0f;
            slot.duration = duration;
            slot.startScale = startScale;
            slot.endScale = endScale;
            slot.startAlpha = startAlpha;

            slot.transform.position = worldPos;
            slot.transform.localScale = new Vector3(startScale, startScale, 1f);
            slot.renderer.sortingOrder = sortingOrder;
            slot.renderer.color = new Color(1f, 1f, 1f, startAlpha);
            slot.go.SetActive(true);
        }

        private void UpdatePooledRipples(float dt)
        {
            if (fxPool == null || dt <= 0f) return;

            for (int i = 0; i < fxPool.Length; i++)
            {
                ref PooledRippleFx slot = ref fxPool[i];
                if (!slot.active || slot.go == null) continue;

                slot.elapsed += dt;
                float u = slot.duration > 0.001f ? Mathf.Clamp01(slot.elapsed / slot.duration) : 1f;
                if (u >= 1f)
                {
                    slot.active = false;
                    slot.go.SetActive(false);
                    continue;
                }

                float s = Mathf.Lerp(slot.startScale, slot.endScale, u);
                slot.transform.localScale = new Vector3(s, s, 1f);
                Color c = slot.renderer.color;
                c.a = Mathf.Lerp(slot.startAlpha, 0f, u);
                slot.renderer.color = c;
            }
        }

        private void TriggerMicroCameraKick(Vector2 normal, float amplitude)
        {
            if (!hasCamRestPos || cachedMainCam == null || amplitude < 0.005f) return;
            if (camKickRoutine != null) StopCoroutine(camKickRoutine);
            camKickRoutine = StartCoroutine(CameraKickRoutine(-normal.normalized * amplitude));
        }

        private IEnumerator CameraKickRoutine(Vector2 offset)
        {
            Transform camTf = cachedMainCam != null ? cachedMainCam.transform : null;
            if (camTf == null) yield break;

            float elapsed = 0f;
            const float dur = 0.10f;
            while (elapsed < dur && camTf != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float kick = Mathf.Sin(u * Mathf.PI);
                camTf.position = camRestPos + new Vector3(offset.x * kick, offset.y * kick, 0f);
                yield return null;
            }
            if (camTf != null) camTf.position = camRestPos;
            camKickRoutine = null;
        }

        public void FallIntoHole(Vector3 holeCenter, Action onCompleted)
        {
            if (isTransitioning || isCapturedInGoal) return;
            isTransitioning = true;
            isControlledActive = false;

            GeometryMazeAudio.PlayHoleFall();
            GeometryMazeHaptics.TriggerFailure();
            activeTransition = StartCoroutine(HoleFallRoutine(holeCenter, onCompleted));
        }

        public void CaptureInGoal(Vector3 goalCenter, Action onCompleted, bool keepSeatedInPocket = false)
        {
            if (isTransitioning || isCapturedInGoal) return;
            isTransitioning = true;
            isControlledActive = false;

            GeometryMazeAudio.PlayGoalWin();
            GeometryMazeHaptics.TriggerSuccess();
            activeTransition = StartCoroutine(GoalCaptureRoutine(goalCenter, keepSeatedInPocket, onCompleted));
        }

        private IEnumerator HoleFallRoutine(Vector3 holeCenter, Action onCompleted)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }
            if (circleCol != null) circleCol.enabled = false;
            if (shadowTransform != null) shadowTransform.gameObject.SetActive(false);

            Vector3 startPos = transform.position;
            float duration = 0.42f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = t * t;

                transform.position = Vector3.Lerp(startPos, holeCenter, Mathf.SmoothStep(0f, 1f, t));
                transform.localScale = Vector3.Lerp(initialLocalScale, initialLocalScale * 0.14f, smooth);

                if (ballRenderer != null)
                {
                    Color c = ballRenderer.color;
                    c.a = Mathf.Lerp(1f, 0f, t * t);
                    ballRenderer.color = c;
                }
                if (glintRenderer != null)
                {
                    Color gc = glintRenderer.color;
                    gc.a = Mathf.Lerp(1f, 0f, t * t);
                    glintRenderer.color = gc;
                }
                yield return null;
            }

            activeTransition = null;
            onCompleted?.Invoke();
        }

        private IEnumerator GoalCaptureRoutine(Vector3 goalCenter, bool keepSeatedInPocket, Action onCompleted)
        {
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }
            if (circleCol != null) circleCol.enabled = false;

            Vector3 startPos = transform.position;
            float settleDuration = 0.28f;
            float elapsed = 0f;
            Vector3 targetScale = keepSeatedInPocket ? initialLocalScale * 0.84f : initialLocalScale;

            while (elapsed < settleDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / settleDuration);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                transform.position = Vector3.Lerp(startPos, goalCenter, easeOut);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI) * 0.22f;
                transform.localScale = Vector3.Lerp(initialLocalScale, targetScale, easeOut) * pulse;
                yield return null;
            }

            transform.position = goalCenter;
            transform.localScale = targetScale;
            if (!keepSeatedInPocket)
            {
                yield return new WaitForSecondsRealtime(0.18f);
            }

            isTransitioning = false;
            isCapturedInGoal = true;
            activeTransition = null;
            onCompleted?.Invoke();
        }
    }
}
