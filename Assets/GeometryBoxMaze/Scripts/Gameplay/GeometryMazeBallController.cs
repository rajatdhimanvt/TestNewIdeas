using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Controls the metallic/custom marble rolling inside the Geometry Box Maze.
    /// Drives true 3D sphere roll rotation via BallRoll3D shader, smooth glowing speed ribbon,
    /// impact spark bursts, Magnet Brake & Micro-Hop active powers, hole proximity danger/Close Call rewards,
    /// portal cooldowns, hole-falling sink animation, and goal pocket settle.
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
        private TrailRenderer speedTrail;
        private Material rollMaterial;
        private MaterialPropertyBlock propBlock;
        private GeometryMazeTiltInput tiltInput;
        private PhysicsMaterial2D steelPhysicsMat;

        private bool isControlledActive;
        private bool isTransitioning;
        private bool isCapturedInGoal;
        private int ballIndex;
        private bool isColorMatchMode;
        private Color ballTint = Color.white;
        private float lastTapSoundTime;
        private float trailSpawnTimer;
        private float ballRadius = 0.29f;
        private float baseBallRadius = 0.29f;
        private Vector3 initialLocalScale = Vector3.one;
        private Vector3 lastSafePosition;
        private float safeSampleTimer;
        private float holeImmunityTimer;
        private float portalCooldownUntil = -10f;
        private Coroutine activeTransition;

        // 3D rolling orientation + active powers + close-call tracking
        private Quaternion rollOrientation = Quaternion.identity;
        private float spinDriftZ;
        private float brakeEnergy = 1f;
        private bool isBrakeHeld;
        private bool isBrakeEngaged;
        private float hopTimer;
        private float hopCooldownTimer;
        private float dropIntroTimer;
        private bool wasNearAnyHole;
        private float lastDangerTickTime = -10f;
        private float lastCloseCallTime = -10f;
        private float slowMoRecoveryTimer;
        private float equippedTrailWidthMult = 1f;
        private TrailDefinition activeTrailDef;
        private int wallHitCount;

        private Transform brakeRingTf;
        private SpriteRenderer brakeRingSr;

        private const float BRAKE_DRAIN_RATE = 0.45f;
        private const float BRAKE_REGEN_RATE = 0.34f;
        private const float HOP_DURATION = 0.42f;
        private const float HOP_COOLDOWN = 2.4f;
        private const float DROP_INTRO_DURATION = 0.34f;
        private const int FX_POOL_SIZE = 72;

        private static int s_nextFxPoolId;

        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropAccentColor = Shader.PropertyToID("_AccentColor");
        private static readonly int PropSkinMode = Shader.PropertyToID("_SkinMode");
        private static readonly int PropHighlightDir = Shader.PropertyToID("_HighlightDir");
        private static readonly int PropRollRow0 = Shader.PropertyToID("_RollRow0");
        private static readonly int PropRollRow1 = Shader.PropertyToID("_RollRow1");
        private static readonly int PropRollRow2 = Shader.PropertyToID("_RollRow2");
        private static readonly int PropSpeedNorm = Shader.PropertyToID("_SpeedNorm");
        private static readonly int PropBrakeGlow = Shader.PropertyToID("_BrakeGlow");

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
            public Vector2 velocity;
            public Color baseColor;
            public float angularVelDeg;
            public float gravityY;
            public float drag;
            public float aspectY;
            public bool isConfetti;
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
        private static readonly List<Collider2D> overlapFallbackHits = new List<Collider2D>(4);
        private static readonly ContactFilter2D noContactFilter = new ContactFilter2D().NoFilter();

        private Vector2 frameExternalForce;
        private float frameDragMult = 1f;
        private float frameMaxSpeedMult = 1f;

        public event Action<GeometryMazeBallController> OnWallHit;
        public event Action<Vector3> OnCloseCallSaved;

        public int BallIndex => ballIndex;
        public Rigidbody2D AttachedRigidbody => rb;
        public bool IsCapturedInGoal => isCapturedInGoal;
        public bool IsFrozenOrTransitioning => !isControlledActive || isTransitioning || isCapturedInGoal;
        public bool IsHopping => hopTimer > 0f;
        public bool HasHoleImmunity => holeImmunityTimer > 0f || hopTimer > 0f;
        public bool IsBrakeActive => isBrakeEngaged;
        public float BrakeEnergy01 => brakeEnergy;
        public float HopReady01 => 1f - Mathf.Clamp01(hopCooldownTimer / HOP_COOLDOWN);
        public int WallHitCount => wallHitCount;
        public Vector2 Velocity => rb != null ? rb.linearVelocity : Vector2.zero;
        public float CurrentSpeed => rb != null ? rb.linearVelocity.magnitude : 0f;
        public float CurrentSpeedNormalized => (!isControlledActive || isTransitioning || isCapturedInGoal || rb == null)
            ? 0f
            : Mathf.Clamp01(rb.linearVelocity.magnitude / Mathf.Max(0.1f, maxSpeed));

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            circleCol = GetComponent<CircleCollider2D>();
            ballRenderer = GetComponent<SpriteRenderer>();
            propBlock = new MaterialPropertyBlock();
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

            SetupRollShaderMaterial();
            EnsureSpeedTrail();
            EnsureBrakeRing();
        }

        private void SetupRollShaderMaterial()
        {
            if (ballRenderer == null) return;
            Shader rollShader = GeometryMazeCosmetics.LoadShader("GeometryBoxMaze/Shaders/GeometryMaze_BallRoll3D", "GeometryBoxMaze/BallRoll3D");
            if (rollShader != null)
            {
                rollMaterial = new Material(rollShader);
                rollMaterial.name = "GeometryMaze_BallRoll3D_Inst";
                ballRenderer.sharedMaterial = rollMaterial;
            }
        }

        private void EnsureSpeedTrail()
        {
            if (speedTrail != null) return;
            speedTrail = GetComponent<TrailRenderer>();
            if (speedTrail == null)
            {
                speedTrail = gameObject.AddComponent<TrailRenderer>();
            }
            speedTrail.time = 0.26f;
            speedTrail.minVertexDistance = 0.08f;
            speedTrail.numCapVertices = 4;
            speedTrail.numCornerVertices = 2;
            speedTrail.sortingOrder = 4;

            Shader trailShader = Shader.Find("Sprites/Default");
            if (trailShader != null)
            {
                speedTrail.material = new Material(trailShader);
            }

            AnimationCurve widthCurve = new AnimationCurve(
                new Keyframe(0f, 0.38f),
                new Keyframe(0.55f, 0.18f),
                new Keyframe(1f, 0.01f));
            speedTrail.widthCurve = widthCurve;
            speedTrail.emitting = false;
        }

        private void EnsureBrakeRing()
        {
            if (brakeRingTf != null) return;
            GameObject ring = new GameObject("MagnetBrakeRing");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = Vector3.zero;
            brakeRingTf = ring.transform;
            brakeRingSr = ring.AddComponent<SpriteRenderer>();
            brakeRingSr.sprite = rippleSprite != null ? rippleSprite : GeometryMazeRuntimeSprites.GetDottedRingSprite();
            brakeRingSr.color = new Color(0.24f, 0.88f, 1f, 0f);
            brakeRingSr.sortingOrder = 8;
            ring.SetActive(false);
        }

        public void ApplyEquippedCosmetics()
        {
            MarbleSkinDefinition skin = GeometryMazeCosmetics.GetEquippedSkin();
            Color baseCol = ballIndex > 0
                ? Color.Lerp(skin.baseColor, new Color(1f, 0.86f, 0.42f, 1f), isColorMatchMode ? 0.65f : 0.42f)
                : (isColorMatchMode ? Color.Lerp(skin.baseColor, new Color(0.68f, 0.90f, 1f, 1f), 0.50f) : skin.baseColor);
            Color accCol = ballIndex > 0
                ? new Color(1f, 0.72f, 0.14f, 1f)
                : (isColorMatchMode ? new Color(0.14f, 0.68f, 1f, 1f) : skin.accentColor);

            if (ballRenderer != null && rollMaterial != null)
            {
                ballRenderer.GetPropertyBlock(propBlock);
                propBlock.SetColor(PropBaseColor, baseCol);
                propBlock.SetColor(PropAccentColor, accCol);
                propBlock.SetFloat(PropSkinMode, skin.shaderMode);
                ballRenderer.SetPropertyBlock(propBlock);
            }

            if (speedTrail != null)
            {
                activeTrailDef = GeometryMazeCosmetics.GetEquippedTrail();
                bool useSkinColors = string.IsNullOrEmpty(activeTrailDef.id) || activeTrailDef.id == "default_glow";
                equippedTrailWidthMult = useSkinColors ? 1f : Mathf.Max(0.5f, activeTrailDef.widthMultiplier);

                Gradient g = new Gradient();
                if (!useSkinColors && activeTrailDef.particleStyle == 4)
                {
                    g.SetKeys(
                        new[]
                        {
                            new GradientColorKey(new Color(1f, 0.28f, 0.56f, 1f), 0f),
                            new GradientColorKey(new Color(1f, 0.85f, 0.18f, 1f), 0.35f),
                            new GradientColorKey(new Color(0.18f, 0.94f, 0.56f, 1f), 0.68f),
                            new GradientColorKey(new Color(0.16f, 0.78f, 1f, 1f), 1f)
                        },
                        new[] { new GradientAlphaKey(0.88f, 0f), new GradientAlphaKey(0.60f, 0.5f), new GradientAlphaKey(0f, 1f) });
                }
                else
                {
                    Color startCol = useSkinColors ? skin.trailStartColor : activeTrailDef.startColor;
                    Color endCol = useSkinColors ? skin.trailEndColor : activeTrailDef.endColor;
                    g.SetKeys(
                        new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 1f) },
                        new[] { new GradientAlphaKey(startCol.a, 0f), new GradientAlphaKey(0f, 1f) });
                }
                speedTrail.colorGradient = g;
            }
        }

        public void SetActiveHoles(IReadOnlyList<GeometryMazeHole> holes)
        {
            cachedHoles = holes;
        }

        private void OnEnable()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged += ApplyLiveTuning;
            GeometryMazeCosmetics.OnCosmeticsChanged += ApplyEquippedCosmetics;
            ApplyLiveTuning();
            ApplyEquippedCosmetics();
        }

        private void OnDisable()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged -= ApplyLiveTuning;
            GeometryMazeCosmetics.OnCosmeticsChanged -= ApplyEquippedCosmetics;
            RestoreTimeScaleIfSlowMo();
        }

        private void Update()
        {
            if (slowMoRecoveryTimer > 0f)
            {
                slowMoRecoveryTimer -= Time.unscaledDeltaTime;
                if (slowMoRecoveryTimer <= 0f)
                {
                    RestoreTimeScaleIfSlowMo();
                }
            }
        }

        private void RestoreTimeScaleIfSlowMo()
        {
            slowMoRecoveryTimer = 0f;
            if (Time.timeScale < 0.99f && Time.timeScale > 0.05f)
            {
                Time.timeScale = 1f;
            }
        }

        private void OnDestroy()
        {
            RestoreTimeScaleIfSlowMo();
            if (steelPhysicsMat != null) Destroy(steelPhysicsMat);
            if (rollMaterial != null) Destroy(rollMaterial);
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
            float diameterScale = (ballRadius * 2f) / 1.24f;
            initialLocalScale = new Vector3(diameterScale, diameterScale, 1f);
            transform.localScale = initialLocalScale;

            if (circleCol != null)
            {
                circleCol.radius = diameterScale > 0.01f ? (ballRadius / diameterScale) : ballRadius;
            }
        }

        public void SetBallIdentity(int index, Color? tintOverride = null, bool colorMatchMode = false)
        {
            ballIndex = index;
            isColorMatchMode = colorMatchMode;
            ballTint = tintOverride ?? Color.white;
            if (ballRenderer != null)
            {
                Color c = ballTint;
                c.a = ballRenderer.color.a;
                ballRenderer.color = c;
            }
            ApplyEquippedCosmetics();
        }

        public void AddExternalForce(Vector2 force)
        {
            frameExternalForce += force;
        }

        public void ApplySurfaceModifiers(float speedMultiplier, float dragMultiplier, Vector2 boostForce)
        {
            if (IsHopping && dragMultiplier > 1f)
            {
                // Airborne hops cleanly clear sticky glue patches!
                return;
            }

            frameMaxSpeedMult = Mathf.Max(frameMaxSpeedMult, speedMultiplier);
            if (speedMultiplier < 1f)
            {
                frameMaxSpeedMult = Mathf.Min(frameMaxSpeedMult, speedMultiplier);
            }
            frameDragMult = Mathf.Max(frameDragMult, dragMultiplier);
            if (dragMultiplier < 1f)
            {
                frameDragMult = Mathf.Min(frameDragMult, dragMultiplier);
            }
            frameExternalForce += boostForce;
        }

        public void SetBrakeHeld(bool held)
        {
            if (held && !isBrakeHeld && brakeEnergy > 0.12f && isControlledActive && !isTransitioning)
            {
                GeometryMazeAudio.PlayBrakeEngage();
                GeometryMazeHaptics.TriggerLightImpact();
            }
            isBrakeHeld = held;
        }

        public bool TryTriggerHop()
        {
            if (!isControlledActive || isTransitioning || isCapturedInGoal) return false;
            if (hopCooldownTimer > 0f || hopTimer > 0f) return false;

            hopTimer = HOP_DURATION;
            hopCooldownTimer = HOP_COOLDOWN;
            GeometryMazeAudio.PlayHop();
            GeometryMazeHaptics.TriggerLightImpact();
            SpawnImpactRipple(transform.position, 0.55f);
            if (rb != null)
            {
                Vector2 boostDir = tiltInput != null && tiltInput.CurrentTilt.sqrMagnitude > 0.02f
                    ? tiltInput.CurrentTilt.normalized
                    : (rb.linearVelocity.sqrMagnitude > 0.25f ? rb.linearVelocity.normalized : Vector2.zero);
                if (boostDir.sqrMagnitude > 0.01f)
                {
                    rb.AddForce(boostDir * 2.4f, ForceMode2D.Impulse);
                }
            }
            return true;
        }

        public bool CanUsePortal() => Time.unscaledTime >= portalCooldownUntil && isControlledActive && !isTransitioning && !isCapturedInGoal;

        public void GrantHoleImmunity(float duration)
        {
            holeImmunityTimer = Mathf.Max(holeImmunityTimer, duration);
        }

        public void TeleportThroughPortal(Vector3 destinationWorldPos, float cooldownSec = 0.85f)
        {
            portalCooldownUntil = Time.unscaledTime + cooldownSec;
            Vector2 prevVel = rb != null ? rb.linearVelocity : Vector2.zero;
            if (speedTrail != null) speedTrail.Clear();
            transform.position = new Vector3(destinationWorldPos.x, destinationWorldPos.y, transform.position.z);
            if (rb != null) rb.linearVelocity = prevVel * 1.08f;
            SpawnSparksBurst(destinationWorldPos, new Color(0.32f, 0.92f, 1f, 1f), 7);
            GeometryMazeAudio.PlayPortalWarp();
            GeometryMazeHaptics.TriggerMediumImpact();
            GeometryMazeWorldPopup.Show(destinationWorldPos + Vector3.up * 0.45f, "WARP!", new Color(0.28f, 0.94f, 1f, 1f), 0.65f, 0.95f);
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
            RestoreTimeScaleIfSlowMo();
            holeImmunityTimer = 0f;
            hopTimer = 0f;
            hopCooldownTimer = 0f;
            dropIntroTimer = 0f;
            brakeEnergy = 1f;
            isBrakeHeld = false;
            isBrakeEngaged = false;
            wasNearAnyHole = false;
            wallHitCount = 0;
            portalCooldownUntil = -10f;
            safeSampleTimer = 0f;
            lastSafePosition = spawnPosition;
            frameExternalForce = Vector2.zero;
            frameDragMult = 1f;
            frameMaxSpeedMult = 1f;
            rollOrientation = Quaternion.identity;
            spinDriftZ = 0f;

            ApplyLiveTuning();
            ApplyEquippedCosmetics();
            ApplySizeScale(baseBallRadius * GeometryMazeRuntimeTuning.BallSizeMult);
            transform.position = new Vector3(spawnPosition.x, spawnPosition.y, -0.08f);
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
                shadowTransform.localScale = new Vector3(1.12f, 1.12f, 1f);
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
                glintTransform.gameObject.SetActive(false); // BallRoll3D shader renders true 3D tilt-aware specular
            }

            if (speedTrail != null)
            {
                speedTrail.Clear();
                speedTrail.emitting = true;
            }
            if (brakeRingTf != null)
            {
                brakeRingTf.gameObject.SetActive(false);
            }

            DeactivatePooledRipples();
            PushRollShaderUniforms(Vector2.zero);
        }

        public void SetSimulationActive(bool active)
        {
            isControlledActive = active;
            if (!active)
            {
                isBrakeHeld = false;
                isBrakeEngaged = false;
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.angularVelocity = 0f;
                }
                if (speedTrail != null) speedTrail.emitting = false;
            }
            else if (speedTrail != null && !isTransitioning && !isCapturedInGoal)
            {
                speedTrail.emitting = true;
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
            hopTimer = 0f;
            isBrakeHeld = false;
            isBrakeEngaged = false;
            brakeEnergy = Mathf.Max(brakeEnergy, 0.5f);
            wasNearAnyHole = false;
            frameExternalForce = Vector2.zero;
            frameDragMult = 1f;
            frameMaxSpeedMult = 1f;

            ApplySizeScale(baseBallRadius * GeometryMazeRuntimeTuning.BallSizeMult);
            transform.position = new Vector3(lastSafePosition.x, lastSafePosition.y, -0.08f);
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
                shadowTransform.localScale = new Vector3(1.12f, 1.12f, 1f);
                shadowTransform.gameObject.SetActive(true);
            }
            if (shadowRenderer != null)
            {
                Color sc = shadowRenderer.color;
                sc.a = 1f;
                shadowRenderer.color = sc;
            }
            if (speedTrail != null)
            {
                speedTrail.Clear();
                speedTrail.emitting = true;
            }
            DeactivatePooledRipples();
        }

        public void PlayDropIntro(float delaySec = 0.04f)
        {
            dropIntroTimer = DROP_INTRO_DURATION + Mathf.Max(0f, delaySec);
            if (rb != null) rb.linearVelocity = Vector2.zero;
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
            if (dropIntroTimer > 0f)
            {
                rb.linearVelocity = Vector2.zero;
                frameExternalForce = Vector2.zero;
                return;
            }

            if (isBrakeHeld && brakeEnergy > 0.02f)
            {
                isBrakeEngaged = true;
                brakeEnergy = Mathf.Max(0f, brakeEnergy - BRAKE_DRAIN_RATE * Time.fixedDeltaTime);
                frameDragMult *= 4.8f;
                frameMaxSpeedMult *= 0.36f;
            }
            else
            {
                isBrakeEngaged = false;
                if (!isBrakeHeld)
                {
                    brakeEnergy = Mathf.Min(1f, brakeEnergy + BRAKE_REGEN_RATE * Time.fixedDeltaTime);
                }
            }

            rb.linearDamping = linearDrag * frameDragMult;

            Vector2 tilt = tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero;
            Vector2 totalForce = tilt * accelerationStrength + frameExternalForce;
            if (totalForce.sqrMagnitude > 0.0001f)
            {
                rb.AddForce(totalForce, ForceMode2D.Force);
            }

            Vector2 vel = rb.linearVelocity;
            float speed = vel.magnitude;
            if (speed > 0.05f)
            {
                float activeResistance = rollingResistance * frameDragMult;
                if (tilt.sqrMagnitude > 0.002f && !isBrakeEngaged)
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

            // Integrate true 3D ball rolling rotation quaternion from displacement over radius
            if (speed > 0.02f)
            {
                float arcRad = (speed * Time.fixedDeltaTime) / Mathf.Max(0.14f, ballRadius);
                Vector3 rollAxis = new Vector3(-vel.y, vel.x, 0f).normalized;
                rollOrientation = Quaternion.AngleAxis(arcRad * Mathf.Rad2Deg, rollAxis) * rollOrientation;
                rollOrientation.Normalize();
            }

            if (Mathf.Abs(spinDriftZ) > 0.2f)
            {
                float spinDelta = spinDriftZ * Time.fixedDeltaTime;
                rollOrientation = Quaternion.AngleAxis(spinDelta, Vector3.forward) * rollOrientation;
                rollOrientation.Normalize();
                spinDriftZ = Mathf.MoveTowards(spinDriftZ, 0f, Time.fixedDeltaTime * 220f);
            }

            frameExternalForce = Vector2.zero;
            frameDragMult = 1f;
            frameMaxSpeedMult = 1f;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            UpdatePooledRipples(dt);

            if (isTransitioning) return;

            if (hopCooldownTimer > 0f)
            {
                hopCooldownTimer = Mathf.Max(0f, hopCooldownTimer - dt);
            }

            float hopArc = 0f;
            if (dropIntroTimer > 0f)
            {
                dropIntroTimer -= Time.unscaledDeltaTime;
                if (dropIntroTimer <= 0f)
                {
                    dropIntroTimer = 0f;
                    transform.localScale = initialLocalScale;
                    Vector3 p = transform.position;
                    p.z = -0.08f;
                    transform.position = p;
                    SpawnImpactRipple(transform.position, 0.42f);
                    GeometryMazeAudio.PlayWallTap(0.28f);
                    GeometryMazeHaptics.TriggerLightImpact();
                }
                else
                {
                    float u = 1f - Mathf.Clamp01(dropIntroTimer / DROP_INTRO_DURATION);
                    float heightCurve = (1f - u) * (1f - u);
                    transform.localScale = initialLocalScale * (1f + heightCurve * 0.42f);
                    Vector3 p = transform.position;
                    p.z = -0.08f - heightCurve * 0.65f;
                    transform.position = p;
                    hopArc = heightCurve * 0.85f;
                }
            }
            else if (hopTimer > 0f)
            {
                hopTimer = Mathf.Max(0f, hopTimer - dt);
                float u = 1f - (hopTimer / HOP_DURATION);
                hopArc = Mathf.Sin(u * Mathf.PI);
                transform.localScale = initialLocalScale * (1f + hopArc * 0.34f);
                Vector3 p = transform.position;
                p.z = -0.08f - hopArc * 0.42f;
                transform.position = p;
            }
            else if (!isCapturedInGoal)
            {
                transform.localScale = initialLocalScale;
                Vector3 p = transform.position;
                if (!Mathf.Approximately(p.z, -0.08f))
                {
                    p.z = -0.08f;
                    transform.position = p;
                }
            }

            if (holeImmunityTimer > 0f)
            {
                holeImmunityTimer = Mathf.Max(0f, holeImmunityTimer - dt);
                if (ballRenderer != null)
                {
                    Color c = ballTint;
                    c.a = holeImmunityTimer > 0f ? (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 12f))) : 1f;
                    ballRenderer.color = c;
                }
            }

            if (isControlledActive && !isCapturedInGoal && rb != null && holeImmunityTimer <= 0f)
            {
                safeSampleTimer += dt;
                if (safeSampleTimer >= 0.25f)
                {
                    safeSampleTimer = 0f;
                    if (rb.linearVelocity.sqrMagnitude < 81f && !IsNearHole(transform.position, 0.85f))
                    {
                        lastSafePosition = transform.position;
                    }
                }
                EvaluateHoleProximity(transform.position);
            }

            Vector2 visTilt = Vector2.ClampMagnitude(tiltInput != null ? tiltInput.CurrentTilt : Vector2.zero, 1.15f);
            if (shadowTransform != null)
            {
                shadowTransform.localPosition = baseShadowOffset - visTilt * 0.06f + new Vector2(0.11f, -0.14f) * hopArc;
                float shScale = Mathf.Lerp(1.12f, 0.72f, hopArc);
                shadowTransform.localScale = new Vector3(shScale, shScale, 1f);
            }

            if (brakeRingTf != null)
            {
                if (isBrakeEngaged)
                {
                    if (!brakeRingTf.gameObject.activeSelf) brakeRingTf.gameObject.SetActive(true);
                    float pulse = 1.48f + Mathf.Sin(Time.unscaledTime * 14f) * 0.12f;
                    brakeRingTf.localScale = new Vector3(pulse, pulse, 1f);
                    brakeRingTf.Rotate(0f, 0f, 180f * dt);
                    if (brakeRingSr != null) brakeRingSr.color = new Color(0.28f, 0.90f, 1f, 0.78f);
                }
                else if (brakeRingTf.gameObject.activeSelf)
                {
                    brakeRingTf.gameObject.SetActive(false);
                }
            }

            if (speedTrail != null)
            {
                float speedScale = CurrentSpeedNormalized;
                speedTrail.widthMultiplier = Mathf.Lerp(0.10f, ballRadius * 1.45f, speedScale) * equippedTrailWidthMult;
            }

            if (isControlledActive && rb != null)
            {
                float sqrSpeed = rb.linearVelocity.sqrMagnitude;
                float interval = activeTrailDef.emitsParticles ? 0.055f : 0.075f;
                float minSqr = activeTrailDef.emitsParticles ? 3.2f : 6.25f;
                if (sqrSpeed > minSqr)
                {
                    trailSpawnTimer += dt;
                    if (trailSpawnTimer >= interval)
                    {
                        trailSpawnTimer = 0f;
                        if (activeTrailDef.emitsParticles)
                        {
                            SpawnEquippedTrailParticle(rb.linearVelocity);
                        }
                        else
                        {
                            SpawnRollSheenDot(Mathf.Sqrt(sqrSpeed));
                        }
                    }
                }
            }

            PushRollShaderUniforms(visTilt);
        }

        private void PushRollShaderUniforms(Vector2 visTilt)
        {
            if (ballRenderer == null || rollMaterial == null) return;

            Matrix4x4 rotMat = Matrix4x4.Rotate(Quaternion.Inverse(rollOrientation));
            ballRenderer.GetPropertyBlock(propBlock);
            propBlock.SetVector(PropRollRow0, rotMat.GetRow(0));
            propBlock.SetVector(PropRollRow1, rotMat.GetRow(1));
            propBlock.SetVector(PropRollRow2, rotMat.GetRow(2));
            propBlock.SetVector(PropHighlightDir, new Vector4(visTilt.x * 0.32f, visTilt.y * 0.32f, 0f, 0f));
            propBlock.SetFloat(PropSpeedNorm, CurrentSpeedNormalized);
            propBlock.SetFloat(PropBrakeGlow, isBrakeEngaged ? 1f : 0f);
            ballRenderer.SetPropertyBlock(propBlock);
        }

        private void EvaluateHoleProximity(Vector2 pos)
        {
            if (cachedHoles == null || cachedHoles.Count == 0) return;

            bool nearHoleNow = false;
            bool clearOfHolesNow = true;
            Vector3 nearestHolePos = Vector3.zero;

            for (int i = 0; i < cachedHoles.Count; i++)
            {
                GeometryMazeHole hole = cachedHoles[i];
                if (hole == null) continue;
                float distSq = ((Vector2)hole.transform.position - pos).sqrMagnitude;
                float warnRadius = hole.HoleWorldRadius * 1.52f;
                float safeClearRadius = hole.HoleWorldRadius * 1.88f;

                if (distSq <= warnRadius * warnRadius)
                {
                    nearHoleNow = true;
                    clearOfHolesNow = false;
                    nearestHolePos = hole.transform.position;
                    hole.NotifyBallDangerProximity();
                    break;
                }
                if (distSq <= safeClearRadius * safeClearRadius)
                {
                    clearOfHolesNow = false;
                }
            }

            if (nearHoleNow)
            {
                wasNearAnyHole = true;
                GeometryMazeCameraRig.EnsureOnMainCamera()?.TriggerTeeterFocus(nearestHolePos);
                if (Time.unscaledTime - lastDangerTickTime > 0.26f)
                {
                    lastDangerTickTime = Time.unscaledTime;
                    GeometryMazeAudio.PlayHoleDangerTick();
                    GeometryMazeHaptics.TriggerLightImpact();
                }
            }
            else if (wasNearAnyHole && clearOfHolesNow)
            {
                wasNearAnyHole = false;
                if (Time.unscaledTime - lastCloseCallTime > 2.8f && rb != null && rb.linearVelocity.sqrMagnitude > 2.0f)
                {
                    lastCloseCallTime = Time.unscaledTime;
                    slowMoRecoveryTimer = 0.06f;
                    Time.timeScale = 0.42f;
                    GeometryMazeAudio.PlayCloseCall();
                    GeometryMazeHaptics.TriggerSuccess();
                    GeometryMazeWorldPopup.Show(transform.position + Vector3.up * 0.42f, "CLOSE CALL! +15", new Color(1f, 0.86f, 0.24f, 1f), 0.90f, 1.05f);
                    OnCloseCallSaved?.Invoke(transform.position);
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

            Collider2D otherCol = collision.collider;
            bool countsAsWallHit = otherCol != null
                && otherCol.GetComponent<GeometryMazeBumper>() == null
                && otherCol.GetComponent<GeometryMazeBreakableWall>() == null
                && otherCol.GetComponent<GeometryMazeBallController>() == null;

            if (countsAsWallHit)
            {
                wallHitCount++;
                OnWallHit?.Invoke(this);
            }

            float impact = collision.relativeVelocity.magnitude;
            if (collision.contactCount > 0)
            {
                ContactPoint2D cp = collision.GetContact(0);
                Vector2 tangent = new Vector2(-cp.normal.y, cp.normal.x);
                float tangentialSpeed = Vector2.Dot(collision.relativeVelocity, tangent);
                spinDriftZ = Mathf.Clamp(spinDriftZ + tangentialSpeed * 32f, -340f, 340f);
            }

            if (impact > 0.85f && Time.unscaledTime - lastTapSoundTime > 0.055f)
            {
                lastTapSoundTime = Time.unscaledTime;
                float vol = Mathf.Clamp01((impact - 0.8f) / 6.0f);
                GeometryMazeAudio.PlayWallTap(vol);

                if (impact > 2.6f)
                {
                    GeometryMazeHaptics.TriggerMediumImpact();
                    if (collision.contactCount > 0)
                    {
                        GeometryMazeCameraRig.AddImpactKick(collision.GetContact(0).normal, Mathf.Clamp(impact * 0.011f, 0.02f, 0.09f));
                    }
                }
                else
                {
                    GeometryMazeHaptics.TriggerLightImpact();
                }

                if (impact > 1.75f && collision.contactCount > 0)
                {
                    Vector2 hitPt = collision.GetContact(0).point;
                    SpawnImpactRipple(hitPt, vol);
                    if (impact > 2.4f)
                    {
                        SpawnSparksBurst(hitPt, new Color(1f, 0.84f, 0.42f, 1f), impact > 5f ? 7 : 4);
                    }
                }
            }
        }

        private void SpawnImpactRipple(Vector2 worldPoint, float intensity)
        {
            SpawnPooledRipple(
                new Vector3(worldPoint.x, worldPoint.y, -0.05f),
                sortingOrder: 7,
                duration: 0.24f,
                startScale: 0.14f,
                endScale: 0.55f + intensity * 0.25f,
                startAlpha: Mathf.Lerp(0.32f, 0.7f, intensity),
                velocity: Vector2.zero,
                tint: Color.white);
        }

        private void SpawnRollSheenDot(float speed)
        {
            MarbleSkinDefinition skin = GeometryMazeCosmetics.GetEquippedSkin();
            SpawnPooledRipple(
                new Vector3(transform.position.x, transform.position.y, -0.04f),
                sortingOrder: 3,
                duration: 0.20f,
                startScale: 0.24f,
                endScale: 0.05f,
                startAlpha: Mathf.Clamp(speed / maxSpeed, 0.2f, 1f) * 0.22f,
                velocity: Vector2.zero,
                tint: skin.accentColor);
        }

        private static readonly Color[] VictoryConfettiPalette =
        {
            new Color(1.00f, 0.84f, 0.26f, 1f), // Compass Gold
            new Color(0.22f, 0.72f, 1.00f, 1f), // Blueprint Sky
            new Color(0.18f, 0.90f, 0.62f, 1f), // Protractor Mint
            new Color(1.00f, 0.40f, 0.48f, 1f), // Pink Eraser Coral
            new Color(1.00f, 0.96f, 0.86f, 1f), // Notebook Chalk Ivory
        };

        public void SpawnSparksBurst(Vector2 worldPoint, Color sparkColor, int count = 5)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.45f, 0.45f);
                float spd = UnityEngine.Random.Range(1.8f, 4.4f);
                Vector2 v = new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd);
                SpawnPooledRipple(
                    new Vector3(worldPoint.x, worldPoint.y, -0.16f),
                    sortingOrder: 10,
                    duration: UnityEngine.Random.Range(0.18f, 0.30f),
                    startScale: 0.11f,
                    endScale: 0.02f,
                    startAlpha: 0.92f,
                    velocity: v,
                    tint: sparkColor);
            }
        }

        public void SpawnChalkDebrisBurst(Vector3 centerPos)
        {
            Sprite chunkSprite = GeometryMazeRuntimeSprites.GetConfettiSlipSprite();
            int chunkCount = 7;
            for (int i = 0; i < chunkCount; i++)
            {
                float angle = (i / (float)chunkCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.32f, 0.32f);
                float spd = UnityEngine.Random.Range(1.9f, 4.4f);
                Vector2 vel = new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd + 0.9f);
                Color chalkCol = Color.Lerp(new Color(0.99f, 0.94f, 0.84f, 1f), new Color(0.92f, 0.82f, 0.66f, 1f), (i % 3) * 0.4f);

                SpawnPooledParticle(
                    new Vector3(centerPos.x + UnityEngine.Random.Range(-0.18f, 0.18f), centerPos.y + UnityEngine.Random.Range(-0.12f, 0.12f), -0.18f),
                    spriteOverride: chunkSprite,
                    sortingOrder: 11,
                    duration: UnityEngine.Random.Range(0.42f, 0.64f),
                    startScale: UnityEngine.Random.Range(0.19f, 0.30f),
                    endScale: 0.06f,
                    startAlpha: 0.96f,
                    velocity: vel,
                    tint: chalkCol,
                    angularVelDeg: UnityEngine.Random.Range(-440f, 440f),
                    gravityY: -7.2f,
                    drag: 2.2f,
                    aspectY: UnityEngine.Random.Range(0.60f, 0.95f),
                    isConfetti: true);
            }

            // Soft chalk dust puff cloud around impact
            for (int i = 0; i < 4; i++)
            {
                Vector2 drift = UnityEngine.Random.insideUnitCircle * 1.1f;
                SpawnPooledRipple(
                    new Vector3(centerPos.x + drift.x * 0.15f, centerPos.y + drift.y * 0.15f, -0.15f),
                    sortingOrder: 8,
                    duration: 0.36f,
                    startScale: 0.22f,
                    endScale: 0.68f,
                    startAlpha: 0.34f,
                    velocity: drift,
                    tint: new Color(0.98f, 0.95f, 0.88f, 0.7f));
            }
        }

        public void SpawnSpeedWindStreak(Vector2 velocityDir)
        {
            Vector2 dir = velocityDir.sqrMagnitude > 0.001f ? velocityDir.normalized : Vector2.right;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            float lateral = UnityEngine.Random.Range(-ballRadius * 0.65f, ballRadius * 0.65f);
            Vector3 pos = new Vector3(
                transform.position.x - dir.x * ballRadius * 0.95f + perp.x * lateral,
                transform.position.y - dir.y * ballRadius * 0.95f + perp.y * lateral,
                -0.13f);

            float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Sprite slip = GeometryMazeRuntimeSprites.GetConfettiSlipSprite();
            SpawnPooledParticle(
                pos,
                spriteOverride: slip,
                sortingOrder: 9,
                duration: 0.24f,
                startScale: 0.42f,
                endScale: 0.12f,
                startAlpha: 0.72f,
                velocity: -dir * 2.1f,
                tint: new Color(0.72f, 0.97f, 1f, 1f),
                angularVelDeg: 0f,
                gravityY: 0f,
                drag: 2.0f,
                aspectY: 0.16f,
                isConfetti: false,
                initialRotationDeg: angleDeg);
        }

        public void SpawnStickyGlueRing(Vector3 centerPos)
        {
            SpawnPooledRipple(
                new Vector3(centerPos.x, centerPos.y, -0.05f),
                sortingOrder: 4,
                duration: 0.38f,
                startScale: ballRadius * 1.15f,
                endScale: ballRadius * 2.55f,
                startAlpha: 0.56f,
                velocity: Vector2.zero,
                tint: new Color(0.96f, 0.66f, 0.14f, 0.85f));
        }

        private void SpawnEquippedTrailParticle(Vector2 velocity)
        {
            Vector2 backward = velocity.sqrMagnitude > 0.01f ? -velocity.normalized : Vector2.zero;
            Vector3 spawnPos = new Vector3(
                transform.position.x + backward.x * (ballRadius * 0.45f) + UnityEngine.Random.Range(-0.07f, 0.07f),
                transform.position.y + backward.y * (ballRadius * 0.45f) + UnityEngine.Random.Range(-0.07f, 0.07f),
                -0.06f);

            if (activeTrailDef.particleStyle == 2)
            {
                SpawnPooledParticle(
                    spawnPos,
                    spriteOverride: GeometryMazeRuntimeSprites.GetSparkStarSprite(),
                    sortingOrder: 8,
                    duration: 0.24f,
                    startScale: 0.19f,
                    endScale: 0.02f,
                    startAlpha: 0.90f,
                    velocity: backward * 0.6f + UnityEngine.Random.insideUnitCircle * 0.55f,
                    tint: activeTrailDef.sparkTint,
                    angularVelDeg: UnityEngine.Random.Range(-320f, 320f),
                    gravityY: 0f,
                    drag: 3f,
                    aspectY: 1f,
                    isConfetti: false);
            }
            else if (activeTrailDef.particleStyle == 3)
            {
                SpawnPooledRipple(
                    spawnPos,
                    sortingOrder: 5,
                    duration: 0.42f,
                    startScale: 0.16f,
                    endScale: 0.38f,
                    startAlpha: 0.44f,
                    velocity: UnityEngine.Random.insideUnitCircle * 0.32f,
                    tint: activeTrailDef.sparkTint);
            }
            else if (activeTrailDef.particleStyle == 4)
            {
                Color rainbow = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.9f, 1f), 0.88f, 1f);
                SpawnPooledParticle(
                    spawnPos,
                    spriteOverride: GeometryMazeRuntimeSprites.GetSparkStarSprite(),
                    sortingOrder: 8,
                    duration: 0.30f,
                    startScale: 0.18f,
                    endScale: 0.03f,
                    startAlpha: 0.88f,
                    velocity: backward * 0.45f,
                    tint: rainbow,
                    angularVelDeg: 180f,
                    gravityY: 0f,
                    drag: 2f,
                    aspectY: 1f,
                    isConfetti: false);
            }
            else
            {
                SpawnPooledRipple(
                    spawnPos,
                    sortingOrder: 5,
                    duration: 0.32f,
                    startScale: 0.13f,
                    endScale: 0.04f,
                    startAlpha: 0.62f,
                    velocity: backward * 0.35f,
                    tint: activeTrailDef.sparkTint);
            }
        }

        public void SpawnGoalVictoryFx(Vector2 goalCenter, Color pocketAccent, bool isFinalVictory)
        {
            SpawnImpactRipple(goalCenter, isFinalVictory ? 1.45f : 1.05f);

            Sprite sparkSprite = GeometryMazeRuntimeSprites.GetSparkStarSprite();
            int sparkCount = isFinalVictory ? 14 : 9;
            for (int i = 0; i < sparkCount; i++)
            {
                float angle = (i / (float)sparkCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.28f, 0.28f);
                float spd = UnityEngine.Random.Range(2.1f, isFinalVictory ? 5.6f : 4.3f);
                Vector2 vel = new Vector2(Mathf.Cos(angle) * spd, Mathf.Sin(angle) * spd);
                Color tint = (i % 3 == 0)
                    ? pocketAccent
                    : Color.Lerp(new Color(1f, 0.92f, 0.36f, 1f), pocketAccent, 0.35f);

                SpawnPooledParticle(
                    new Vector3(goalCenter.x, goalCenter.y, -0.19f),
                    spriteOverride: sparkSprite,
                    sortingOrder: 14,
                    duration: UnityEngine.Random.Range(0.32f, 0.56f),
                    startScale: UnityEngine.Random.Range(0.24f, 0.36f),
                    endScale: 0.02f,
                    startAlpha: 0.98f,
                    velocity: vel,
                    tint: tint,
                    angularVelDeg: UnityEngine.Random.Range(-240f, 240f),
                    gravityY: -1.4f,
                    drag: 3.1f,
                    aspectY: 1f,
                    isConfetti: false);
            }

            Sprite confettiSprite = GeometryMazeRuntimeSprites.GetConfettiSlipSprite();
            int confettiCount = isFinalVictory ? 24 : 12;
            for (int i = 0; i < confettiCount; i++)
            {
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                float spd = UnityEngine.Random.Range(1.7f, isFinalVictory ? 4.8f : 3.6f);
                Vector2 vel = new Vector2(
                    Mathf.Cos(angle) * spd,
                    Mathf.Sin(angle) * spd * 0.85f + UnityEngine.Random.Range(1.3f, isFinalVictory ? 3.1f : 2.2f));
                Color c = VictoryConfettiPalette[i % VictoryConfettiPalette.Length];

                SpawnPooledParticle(
                    new Vector3(goalCenter.x, goalCenter.y, -0.20f),
                    spriteOverride: confettiSprite,
                    sortingOrder: 15,
                    duration: UnityEngine.Random.Range(0.58f, isFinalVictory ? 0.96f : 0.74f),
                    startScale: UnityEngine.Random.Range(0.24f, 0.38f),
                    endScale: 0.14f,
                    startAlpha: 0.95f,
                    velocity: vel,
                    tint: c,
                    angularVelDeg: UnityEngine.Random.Range(-420f, 420f),
                    gravityY: -4.4f,
                    drag: 2.35f,
                    aspectY: UnityEngine.Random.Range(0.65f, 1.05f),
                    isConfetti: true);
            }
        }

        private void EnsureFxPool(Sprite spr)
        {
            if ((fxPool != null && fxPoolRoot != null) || spr == null) return;

            fxPool = new PooledRippleFx[FX_POOL_SIZE];
            fxPoolRoot = new GameObject($"BallFxPool_{System.Threading.Interlocked.Increment(ref s_nextFxPoolId)}");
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

        private void SpawnPooledRipple(Vector3 worldPos, int sortingOrder, float duration, float startScale, float endScale, float startAlpha, Vector2 velocity, Color tint)
        {
            SpawnPooledParticle(
                worldPos,
                spriteOverride: null,
                sortingOrder: sortingOrder,
                duration: duration,
                startScale: startScale,
                endScale: endScale,
                startAlpha: startAlpha,
                velocity: velocity,
                tint: tint,
                angularVelDeg: 0f,
                gravityY: 0f,
                drag: 0f,
                aspectY: 1f,
                isConfetti: false);
        }

        private void SpawnPooledParticle(
            Vector3 worldPos,
            Sprite spriteOverride,
            int sortingOrder,
            float duration,
            float startScale,
            float endScale,
            float startAlpha,
            Vector2 velocity,
            Color tint,
            float angularVelDeg,
            float gravityY,
            float drag,
            float aspectY,
            bool isConfetti,
            float? initialRotationDeg = null)
        {
            Sprite defaultSpr = rippleSprite != null ? rippleSprite : (ballRenderer != null ? ballRenderer.sprite : null);
            Sprite chosenSpr = spriteOverride != null ? spriteOverride : defaultSpr;
            if (chosenSpr == null) return;

            EnsureFxPool(defaultSpr != null ? defaultSpr : chosenSpr);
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
            slot.velocity = velocity;
            slot.baseColor = tint;
            slot.angularVelDeg = angularVelDeg;
            slot.gravityY = gravityY;
            slot.drag = drag;
            slot.aspectY = aspectY;
            slot.isConfetti = isConfetti;

            slot.renderer.sprite = chosenSpr;
            slot.transform.position = worldPos;
            slot.transform.localRotation = initialRotationDeg.HasValue
                ? Quaternion.Euler(0f, 0f, initialRotationDeg.Value)
                : (isConfetti ? Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f)) : Quaternion.identity);
            slot.transform.localScale = new Vector3(startScale, startScale * aspectY, 1f);
            slot.renderer.sortingOrder = sortingOrder;
            slot.renderer.color = new Color(tint.r, tint.g, tint.b, startAlpha);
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

                if (slot.drag > 0.001f)
                {
                    slot.velocity *= Mathf.Exp(-slot.drag * dt);
                }
                if (Mathf.Abs(slot.gravityY) > 0.001f)
                {
                    slot.velocity.y += slot.gravityY * dt;
                }
                if (slot.velocity.sqrMagnitude > 0.0001f)
                {
                    float speedMul = (slot.drag > 0.001f || Mathf.Abs(slot.gravityY) > 0.001f) ? 1f : (1f - u * 0.5f);
                    slot.transform.position += (Vector3)(slot.velocity * (dt * speedMul));
                }
                if (Mathf.Abs(slot.angularVelDeg) > 0.01f)
                {
                    slot.transform.Rotate(0f, 0f, slot.angularVelDeg * dt);
                }

                float s = Mathf.Lerp(slot.startScale, slot.endScale, u);
                float yScale = slot.aspectY;
                if (slot.isConfetti)
                {
                    yScale *= Mathf.Lerp(0.28f, 1.0f, Mathf.Abs(Mathf.Cos(slot.elapsed * 14f + i)));
                }
                slot.transform.localScale = new Vector3(s, s * yScale, 1f);

                Color c = slot.baseColor;
                float alphaCurve = slot.isConfetti ? (1f - u * u) : (1f - u);
                c.a = slot.startAlpha * alphaCurve;
                slot.renderer.color = c;
            }
        }

        public void FallIntoHole(Vector3 holeCenter, Action onCompleted)
        {
            if (isTransitioning || isCapturedInGoal) return;
            isTransitioning = true;
            isControlledActive = false;
            isBrakeHeld = false;
            isBrakeEngaged = false;

            GeometryMazeAudio.PlayHoleFall();
            GeometryMazeHaptics.TriggerFailure();
            activeTransition = StartCoroutine(HoleFallRoutine(holeCenter, onCompleted));
        }

        public void CaptureInGoal(Vector3 goalCenter, Action onCompleted, bool keepSeatedInPocket = false)
        {
            if (isTransitioning || isCapturedInGoal) return;
            isTransitioning = true;
            isControlledActive = false;
            isBrakeHeld = false;
            isBrakeEngaged = false;

            GeometryMazeAudio.PlayGoalWin();
            GeometryMazeHaptics.TriggerSuccess();
            GeometryMazeCameraRig camRig = GeometryMazeCameraRig.EnsureOnMainCamera();
            if (keepSeatedInPocket)
            {
                camRig?.ResetGoalZoom();
            }
            else
            {
                camRig?.TriggerGoalZoom(goalCenter);
            }

            Color pocketAccent = ballIndex == 0
                ? new Color(0.28f, 1f, 0.58f, 1f)
                : new Color(1f, 0.80f, 0.24f, 1f);
            SpawnGoalVictoryFx(goalCenter, pocketAccent, isFinalVictory: !keepSeatedInPocket);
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
            if (speedTrail != null) speedTrail.emitting = false;

            Vector3 startPos = transform.position;
            float duration = 0.42f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = t * t;

                Vector3 nextPos = Vector3.Lerp(startPos, holeCenter, Mathf.SmoothStep(0f, 1f, t));
                nextPos.z = Mathf.Lerp(-0.08f, 0.14f, smooth);
                transform.position = nextPos;
                transform.localScale = Vector3.Lerp(initialLocalScale, initialLocalScale * 0.14f, smooth);

                if (ballRenderer != null)
                {
                    Color c = ballRenderer.color;
                    c.a = Mathf.Lerp(1f, 0f, t * t);
                    ballRenderer.color = c;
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
            if (speedTrail != null) speedTrail.emitting = false;

            Vector3 startPos = transform.position;
            float settleDuration = keepSeatedInPocket ? 0.40f : 0.48f;
            float elapsed = 0f;
            float finalScaleRatio = keepSeatedInPocket ? 0.68f : 0.56f;
            float finalDepthZ = keepSeatedInPocket ? 0.01f : 0.045f;
            Vector3 shadowBasePos = shadowTransform != null ? shadowTransform.localPosition : baseShadowOffset;
            bool emittedSettlePop = false;

            while (elapsed < settleDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / settleDuration);

                // Phase 1 (0 -> 0.30): snap swiftly over the pocket lip with a tactile rim-pop
                float pullU = Mathf.Clamp01(t / 0.30f);
                float pullEase = 1f - Mathf.Pow(1f - pullU, 3f);
                Vector3 pos = Vector3.Lerp(startPos, goalCenter, pullEase);

                float scaleFactor;
                if (t < 0.30f)
                {
                    float rimArc = Mathf.Sin(pullU * Mathf.PI);
                    pos.z = -0.08f - rimArc * 0.07f;
                    scaleFactor = 1f + rimArc * 0.22f;
                }
                else
                {
                    // Phase 2 (0.30 -> 1.0): drop & shrink into the cup with a damped bottom micro-bounce
                    float dropU = Mathf.Clamp01((t - 0.30f) / 0.70f);
                    if (!emittedSettlePop)
                    {
                        emittedSettlePop = true;
                        SpawnSparksBurst(goalCenter, new Color(1f, 0.90f, 0.34f, 1f), keepSeatedInPocket ? 6 : 10);
                    }

                    float dropEase = 1f - Mathf.Pow(1f - dropU, 2.4f);
                    float microBounce = Mathf.Abs(Mathf.Sin(dropU * Mathf.PI * 1.45f)) * (1f - dropU) * 0.16f;
                    scaleFactor = Mathf.Lerp(1.02f, finalScaleRatio, dropEase) + microBounce;
                    pos.z = Mathf.Lerp(-0.08f, finalDepthZ, dropEase) - microBounce * 0.22f;
                }

                transform.position = pos;
                transform.localScale = initialLocalScale * scaleFactor;

                if (shadowTransform != null)
                {
                    shadowTransform.localPosition = Vector3.Lerp(shadowBasePos, Vector3.zero, t);
                    float shScale = Mathf.Lerp(1.12f, 0.56f, t);
                    shadowTransform.localScale = new Vector3(shScale, shScale, 1f);
                }
                if (shadowRenderer != null)
                {
                    Color sc = shadowRenderer.color;
                    sc.a = Mathf.Lerp(1f, 0.28f, t);
                    shadowRenderer.color = sc;
                }

                yield return null;
            }

            transform.position = new Vector3(goalCenter.x, goalCenter.y, finalDepthZ);
            transform.localScale = initialLocalScale * finalScaleRatio;
            if (!keepSeatedInPocket)
            {
                yield return new WaitForSecondsRealtime(0.16f);
            }

            isTransitioning = false;
            isCapturedInGoal = true;
            activeTransition = null;
            onCompleted?.Invoke();
        }
    }
}
