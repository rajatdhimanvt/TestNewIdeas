using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Represents a physics-driven ball (single-body or bone-rigged softbody slime) in the merge game.
/// Handles visual setup, physical properties, drop state, wildcard mode, highlights, and collision merge triggers.
/// </summary>
public class Ball : MonoBehaviour
{
    private static readonly List<Ball> activeBalls = new List<Ball>();
    public static IReadOnlyList<Ball> ActiveBalls => activeBalls;

    [Header("State")]
    [SerializeField] private BallDataSO ballData;
    [SerializeField] private bool isDropped = false;
    [SerializeField] private bool isMerging = false;
    [SerializeField] private bool isWildcard = false;
    [SerializeField] private bool isFrozen = false;

    private static int nextBallId = 1;
    private int ballId;

    private CircleCollider2D circleCollider;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private float portalCooldownUntil = -10f;

    // Softbody / bone-rigged slime support
    [Header("Softbody Physics")]
    [SerializeField, Range(0f, 1f)] private float springDampingRatio = 0.8f;
    private bool isSoftBodyRig = false;
    private float baseVisualRadius = 0.5f;
    private Rigidbody2D[] allRigidbodies;
    private Collider2D[] allColliders;
    private SpringJoint2D[] allSpringJoints;
    private float[] unscaledSpringDistances;
    private float[] baseSpringFrequencies;
    private Transform simpleFace;
    private Transform matchFace;

    private static Sprite defaultCircleSprite;

    // Highlight, Frozen & Wildcard overlay visuals
    private SpriteRenderer highlightRingRenderer;
    private SpriteRenderer frozenOverlayRenderer;
    private GameObject wildcardBadgeObj;
    private EyesControl eyesControl;
    private float nextExpressionCheckTime = 0f;
    private bool isMergeHighlighted = false;
    private bool isHammerHighlighted = false;
    private Tween spawnGrowTween;
    private float mergeReadyTime = -1f;

    private TrailRenderer trailRenderer;
    private static Material s_trailMaterial;

    public int BallId => ballId;
    public BallDataSO Data => ballData;
    public bool IsDropped => isDropped;
    public bool IsMerging => isMerging;
    public bool IsWildcard => isWildcard;
    public bool IsFrozen => isFrozen;
    public bool IsSoftBodyRig => isSoftBodyRig;
    public Rigidbody2D Rigidbody => rb;

    private void OnEnable()
    {
        if (!activeBalls.Contains(this))
        {
            activeBalls.Add(this);
        }
    }

    private void OnDisable()
    {
        spawnGrowTween?.Kill();
        spawnGrowTween = null;
        activeBalls.Remove(this);
    }

    public bool CanUsePortal() => isDropped && !isMerging && Time.time >= portalCooldownUntil;

    public void NotifyTeleported(float cooldownSeconds = 0.45f)
    {
        portalCooldownUntil = Time.time + cooldownSeconds;
    }

    private void Awake()
    {
        ballId = nextBallId++;
        eyesControl = GetComponent<EyesControl>();
        circleCollider = GetComponent<CircleCollider2D>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        allRigidbodies = GetComponentsInChildren<Rigidbody2D>(true);
        allColliders = GetComponentsInChildren<Collider2D>(true);

        // If root has no Rigidbody2D but children do, this is a bone-rigged softbody slime
        if (rb == null && allRigidbodies != null && allRigidbodies.Length > 0)
        {
            isSoftBodyRig = true;
            Transform centerTf = transform.Find("Center");
            rb = centerTf != null ? centerTf.GetComponent<Rigidbody2D>() : null;
            if (rb == null) rb = allRigidbodies[0];

            // Compute unscaled radius from sprite bounds (e.g. BlackSlime ~2.65 units)
            if (spriteRenderer != null && spriteRenderer.sprite != null)
            {
                Vector3 ext = spriteRenderer.sprite.bounds.extents;
                baseVisualRadius = Mathf.Max(0.5f, Mathf.Min(ext.x, ext.y));
            }
            else
            {
                baseVisualRadius = 2.65f;
            }

            // Ensure Default layer (0) so bones collide with container walls and blocks
            if (gameObject.layer == 6)
            {
                SetLayerRecursively(gameObject, 0);
            }

            // Attach collision relay to every bone/center collider and keep on Default layer
            for (int i = 0; i < allColliders.Length; i++)
            {
                Collider2D col = allColliders[i];
                if (col == null || col.gameObject == gameObject) continue;
                if (col.gameObject.layer == 6)
                {
                    col.gameObject.layer = 0;
                }
                SlimeBoneRelay relay = col.GetComponent<SlimeBoneRelay>();
                if (relay == null) relay = col.gameObject.AddComponent<SlimeBoneRelay>();
                relay.Init(this);
            }

            simpleFace = FindChildRecursive(transform, "Simple");
            matchFace = FindChildRecursive(transform, "Match");

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = 10;
            }
            Transform faceRoot = FindChildRecursive(transform, "BallFace");
            if (faceRoot != null)
            {
                SpriteRenderer[] faceRenderers = faceRoot.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < faceRenderers.Length; i++)
                {
                    if (faceRenderers[i] != null) faceRenderers[i].sortingOrder = 11;
                }
            }

            // Cache unscaled distance between each joint's actual anchors and authored spring frequencies before tier scaling
            allSpringJoints = GetComponentsInChildren<SpringJoint2D>(true);
            if (allSpringJoints != null && allSpringJoints.Length > 0)
            {
                unscaledSpringDistances = new float[allSpringJoints.Length];
                baseSpringFrequencies = new float[allSpringJoints.Length];
                for (int i = 0; i < allSpringJoints.Length; i++)
                {
                    SpringJoint2D sj = allSpringJoints[i];
                    if (sj == null) continue;
                    baseSpringFrequencies[i] = sj.frequency > 0f ? sj.frequency : 6.5f;
                    if (sj.connectedBody != null)
                    {
                        Vector3 worldAnchorA = sj.transform.TransformPoint(sj.anchor);
                        Vector3 worldAnchorB = sj.connectedBody.transform.TransformPoint(sj.connectedAnchor);
                        Vector3 pA = transform.InverseTransformPoint(worldAnchorA);
                        Vector3 pB = transform.InverseTransformPoint(worldAnchorB);
                        unscaledSpringDistances[i] = Vector2.Distance(pA, pB);
                    }
                }
            }
        }

        // High precision collision detection prevents balls slipping through walls
        if (allRigidbodies != null)
        {
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                if (allRigidbodies[i] == null) continue;
                allRigidbodies[i].collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                allRigidbodies[i].interpolation = RigidbodyInterpolation2D.Interpolate;
            }
        }
    }

    private static void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        for (int i = 0; i < obj.transform.childCount; i++)
        {
            SetLayerRecursively(obj.transform.GetChild(i).gameObject, layer);
        }
    }

    private static Transform FindChildRecursive(Transform root, string targetName)
    {
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == targetName) return child;
            Transform found = FindChildRecursive(child, targetName);
            if (found != null) return found;
        }
        return null;
    }

    public float GetTargetScale(BallDataSO data)
    {
        if (data == null) return 1f;
        return isSoftBodyRig ? (data.radius / baseVisualRadius) : (data.radius * 2f);
    }

    public Vector3 GetWorldCenter()
    {
        if (isSoftBodyRig && rb != null)
        {
            return rb.transform.position;
        }
        return transform.position;
    }

    /// <summary>
    /// Initializes this ball instance with configuration from BallDataSO.
    /// </summary>
    public void Initialize(BallDataSO data)
    {
        ballData = data;
        spawnGrowTween?.Kill();
        spawnGrowTween = null;
        mergeReadyTime = -1f;
        isMerging = false;
        isDropped = false;
        isWildcard = false;
        isFrozen = false;
        isMergeHighlighted = false;
        isHammerHighlighted = false;
        if (wildcardBadgeObj != null) wildcardBadgeObj.SetActive(false);
        if (frozenOverlayRenderer != null) frozenOverlayRenderer.enabled = false;
        if (highlightRingRenderer != null) highlightRingRenderer.enabled = false;
        if (eyesControl != null) eyesControl.SetExpressionState(BallExpressionState.Normal);

        if (data == null) return;

        // Visual setup (preserve rigged slime sprite; apply tier color tint)
        if (!isSoftBodyRig && spriteRenderer != null)
        {
            spriteRenderer.sprite = data.ballSprite != null ? data.ballSprite : GetOrCreateCircleSprite();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = data.ballColor;
        }

        if (simpleFace != null) simpleFace.gameObject.SetActive(true);
        if (matchFace != null) matchFace.gameObject.SetActive(false);

        // Scale transform uniformly based on radius
        float targetScale = GetTargetScale(data);
        transform.localScale = Vector3.one * targetScale;

        // Lock SpringJoint2D anchors/rest distances and tune frequency for radius so small and large balls squish cleanly
        if (isSoftBodyRig && allSpringJoints != null)
        {
            float freqMultiplier = Mathf.Clamp(Mathf.Sqrt(0.65f / Mathf.Max(0.2f, data.radius)), 0.85f, 1.45f);
            for (int i = 0; i < allSpringJoints.Length; i++)
            {
                SpringJoint2D sj = allSpringJoints[i];
                if (sj == null) continue;
                sj.autoConfigureConnectedAnchor = false;
                sj.autoConfigureDistance = false;
                if (unscaledSpringDistances != null && i < unscaledSpringDistances.Length)
                {
                    sj.distance = Mathf.Max(0.005f, unscaledSpringDistances[i] * targetScale);
                }
                if (baseSpringFrequencies != null && i < baseSpringFrequencies.Length && baseSpringFrequencies[i] > 0f)
                {
                    sj.frequency = baseSpringFrequencies[i] * freqMultiplier;
                }
                sj.dampingRatio = springDampingRatio;
            }
        }

        // Preserve bouncy softbody outer material (Fruit-Merge style) while using BallDataSO material for rigid balls
        if (isSoftBodyRig && allColliders != null)
        {
            PhysicsMaterial2D fallbackSoftMat = null;
            for (int i = 0; i < allColliders.Length; i++)
            {
                Collider2D col = allColliders[i];
                if (col == null) continue;
                if (col.attachedRigidbody == rb) continue; // Keep Center non-bouncy like Fruit-Merge
                if (col.sharedMaterial == null)
                {
                    if (fallbackSoftMat == null)
                    {
                        fallbackSoftMat = new PhysicsMaterial2D($"{data.ballName}_SoftMat")
                        {
                            bounciness = 1.0f,
                            friction = 0.5f
                        };
                    }
                    col.sharedMaterial = fallbackSoftMat;
                }
            }
        }
        else if (circleCollider != null)
        {
            circleCollider.sharedMaterial = new PhysicsMaterial2D($"{data.ballName}_Mat")
            {
                bounciness = data.bounciness,
                friction = data.friction
            };
        }

        // Uniform per-bone mass on softbody rigs keeps outer ring & Center balanced without crushing
        if (isSoftBodyRig && allRigidbodies != null && allRigidbodies.Length > 0)
        {
            float uniformBoneMass = Mathf.Lerp(0.95f, 1.5f, Mathf.Clamp01(data.tier / 5f));
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                if (allRigidbodies[i] != null)
                {
                    allRigidbodies[i].mass = uniformBoneMass;
                }
            }
        }
        else if (rb != null)
        {
            rb.mass = data.mass;
        }

        HoldInDropper(transform.position);
        EnsureTrailRenderer();
        ConfigureTrailAppearance();
    }

    /// <summary>
    /// Holds the ball in place while player is aiming (kinematic, no gravity).
    /// </summary>
    public void HoldInDropper(Vector2 position)
    {
        isDropped = false;
        transform.position = position;
        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
            trailRenderer.Clear();
        }

        if (allRigidbodies != null && allRigidbodies.Length > 0)
        {
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                Rigidbody2D body = allRigidbodies[i];
                if (body == null) continue;
                body.bodyType = RigidbodyType2D.Kinematic;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }
        }
        else if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }
        Physics2D.SyncTransforms();
    }

    /// <summary>
    /// Releases the ball into active physics simulation.
    /// </summary>
    public void Drop()
    {
        isDropped = true;

        if (allRigidbodies != null && allRigidbodies.Length > 0)
        {
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                Rigidbody2D body = allRigidbodies[i];
                if (body == null) continue;
                body.bodyType = RigidbodyType2D.Dynamic;
                body.gravityScale = isSoftBodyRig ? 1f : 2f;
            }
        }
        else if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 2f;
        }

        EnsureTrailRenderer();
        ConfigureTrailAppearance();
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
            trailRenderer.emitting = true;
        }
    }

    public void TriggerJellyPopImpulse(float strength = 1f)
    {
        if (!isSoftBodyRig || allRigidbodies == null) return;

        Vector3 centerPos = GetWorldCenter();
        for (int i = 0; i < allRigidbodies.Length; i++)
        {
            Rigidbody2D body = allRigidbodies[i];
            if (body == null || !body.simulated) continue;

            if (body != rb)
            {
                Vector2 radial = (Vector2)(body.transform.position - centerPos);
                if (radial.sqrMagnitude > 0.0001f)
                {
                    body.AddForce(radial.normalized * (0.75f * strength), ForceMode2D.Impulse);
                }
            }
            body.AddForce(Vector2.up * (0.35f * strength), ForceMode2D.Impulse);
        }
    }

    /// <summary>
    /// Smoothly grows a newly merged ball from a small seed scale up to its full tier scale
    /// while keeping soft-body SpringJoint2D distances in sync so physics stay stable.
    /// </summary>
    public void PlayMergeSpawnGrow(float startFactor = 0.24f, float duration = 0.28f)
    {
        spawnGrowTween?.Kill();
        float targetScale = GetTargetScale(ballData);
        if (targetScale <= 0f) return;

        startFactor = Mathf.Clamp(startFactor, 0.15f, 0.8f);
        mergeReadyTime = Time.time + Mathf.Min(0.14f, duration * 0.45f);

        ApplyUniformSpawnScale(targetScale * startFactor);

        float factor = startFactor;
        spawnGrowTween = DOTween.To(() => factor, v =>
            {
                factor = v;
                if (!isMerging)
                {
                    ApplyUniformSpawnScale(targetScale * factor);
                }
            }, 1f, Mathf.Max(0.12f, duration))
            .SetEase(Ease.OutBack, 1.45f)
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                spawnGrowTween = null;
                if (!isMerging)
                {
                    ApplyUniformSpawnScale(targetScale);
                    if (isSoftBodyRig)
                    {
                        TriggerJellyPopImpulse(0.45f);
                    }
                }
            });
    }

    private void ApplyUniformSpawnScale(float worldScale)
    {
        float safeScale = Mathf.Max(0.01f, worldScale);
        transform.localScale = Vector3.one * safeScale;

        if (isSoftBodyRig && allSpringJoints != null && unscaledSpringDistances != null)
        {
            for (int i = 0; i < allSpringJoints.Length && i < unscaledSpringDistances.Length; i++)
            {
                SpringJoint2D sj = allSpringJoints[i];
                if (sj == null) continue;
                sj.distance = Mathf.Max(0.004f, unscaledSpringDistances[i] * safeScale);
            }
        }
    }

    public void MarkAsMerging()
    {
        isMerging = true;
        spawnGrowTween?.Kill();
        spawnGrowTween = null;
        if (trailRenderer != null)
        {
            trailRenderer.emitting = false;
        }

        if (simpleFace != null) simpleFace.gameObject.SetActive(false);
        if (matchFace != null) matchFace.gameObject.SetActive(true);

        if (allRigidbodies != null && allRigidbodies.Length > 0)
        {
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                if (allRigidbodies[i] != null)
                {
                    allRigidbodies[i].simulated = false;
                }
            }
        }
        else if (rb != null)
        {
            rb.simulated = false; // Disable physics interaction immediately to prevent double collision
        }
    }

    private void RecenterRootToWorldCenter()
    {
        if (!isSoftBodyRig) return;

        Vector3 worldCenter = GetWorldCenter();
        if ((worldCenter - transform.position).sqrMagnitude <= 0.000001f) return;

        int childCount = transform.childCount;
        Vector3[] childPositions = new Vector3[childCount];
        for (int i = 0; i < childCount; i++)
        {
            childPositions[i] = transform.GetChild(i).position;
        }

        transform.position = worldCenter;

        for (int i = 0; i < childCount; i++)
        {
            transform.GetChild(i).position = childPositions[i];
        }
    }

    public Tween AnimateMergeInto(Vector3 midpoint, float duration)
    {
        // Re-align root pivot onto the physics center because child bones fall while root stays at drop height
        RecenterRootToWorldCenter();
        Vector3 offset = midpoint - GetWorldCenter();
        transform.DOMove(transform.position + offset, duration).SetLink(gameObject);
        return transform.DOScale(Vector3.zero, duration).SetLink(gameObject);
    }

    public void TeleportTo(Vector3 destinationWorldPos)
    {
        RecenterRootToWorldCenter();
        Vector3 delta = destinationWorldPos - GetWorldCenter();
        delta.z = 0f;
        transform.position += delta;
        Physics2D.SyncTransforms();

        if (allRigidbodies != null && allRigidbodies.Length > 0)
        {
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                Rigidbody2D body = allRigidbodies[i];
                if (body == null) continue;
                Vector2 vel = body.linearVelocity;
                vel.y = Mathf.Min(vel.y, -2.2f);
                body.linearVelocity = vel;
            }
        }
        else if (rb != null)
        {
            Vector2 vel = rb.linearVelocity;
            vel.y = Mathf.Min(vel.y, -2.2f);
            rb.linearVelocity = vel;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleCollision2D(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        HandleCollision2D(collision);
    }

    public void SetFrozen(bool frozen)
    {
        if (isFrozen == frozen) return;
        isFrozen = frozen;

        if (frozen)
        {
            EnsureFrozenOverlay();
            if (frozenOverlayRenderer != null)
            {
                frozenOverlayRenderer.enabled = true;
                Transform parentTf = GetCenterAttachmentTransform();
                float parentScale = Mathf.Max(0.01f, parentTf.lossyScale.x);
                float worldDiameter = (ballData != null ? ballData.radius : 0.4f) * 2.15f;
                frozenOverlayRenderer.transform.localScale = Vector3.one * (worldDiameter / parentScale);
            }
            if (spriteRenderer != null && ballData != null && !isWildcard)
            {
                spriteRenderer.color = Color.Lerp(ballData.ballColor, new Color(0.55f, 0.92f, 1f, 1f), 0.58f);
            }
            if (eyesControl != null)
            {
                eyesControl.SetExpressionState(BallExpressionState.Panic);
            }
        }
        else
        {
            if (frozenOverlayRenderer != null)
            {
                frozenOverlayRenderer.enabled = false;
            }
            if (spriteRenderer != null && ballData != null && !isWildcard)
            {
                spriteRenderer.color = ballData.ballColor;
            }
            if (eyesControl != null)
            {
                eyesControl.SetExpressionState(BallExpressionState.Normal);
            }
        }
    }

    private void EnsureFrozenOverlay()
    {
        if (frozenOverlayRenderer != null) return;
        Transform parentTf = GetCenterAttachmentTransform();
        GameObject iceObj = new GameObject("FrozenIceOverlay");
        iceObj.transform.SetParent(parentTf, false);
        iceObj.transform.localPosition = new Vector3(0f, 0f, -0.03f);
        frozenOverlayRenderer = iceObj.AddComponent<SpriteRenderer>();
        frozenOverlayRenderer.sprite = BlockRuntimeVisuals.GetRingSprite();
        frozenOverlayRenderer.color = new Color(0.58f, 0.94f, 1f, 0.82f);
        frozenOverlayRenderer.sortingOrder = 15;
    }

    private void UpdateReactiveExpression()
    {
        if (eyesControl == null) return;
        if (!isDropped || isMerging)
        {
            eyesControl.SetExpressionState(BallExpressionState.Normal);
            return;
        }
        if (isFrozen)
        {
            eyesControl.SetExpressionState(BallExpressionState.Panic);
            return;
        }

        float dangerY = 2.5f;
        if (GameplayController.HasInstance && GameplayController.Instance.ActiveLevelData != null)
        {
            dangerY = GameplayController.Instance.ActiveLevelData.dangerLineY;
        }

        float myRadius = ballData != null ? ballData.radius : 0.4f;
        Vector3 myCenter = GetWorldCenter();

        // Panic when near/above DangerLine
        if (myCenter.y + myRadius >= dangerY - 0.55f)
        {
            eyesControl.SetExpressionState(BallExpressionState.Panic);
            return;
        }

        // Excited when a same-tier ball is nearby (looking toward dropper!)
        if (ballData != null)
        {
            for (int i = 0; i < activeBalls.Count; i++)
            {
                Ball other = activeBalls[i];
                if (other == null || other == this || !other.IsDropped || other.IsMerging || other.IsFrozen) continue;
                if (other.Data == null || other.Data.tier != ballData.tier) continue;

                float combinedReach = myRadius + other.Data.radius + 0.85f;
                if ((other.GetWorldCenter() - myCenter).sqrMagnitude <= combinedReach * combinedReach)
                {
                    eyesControl.SetExpressionState(BallExpressionState.Excited);
                    return;
                }
            }
        }

        eyesControl.SetExpressionState(BallExpressionState.Normal);
    }

    public void SetWildcard(bool active)
    {
        isWildcard = active;
        if (active)
        {
            EnsureHighlightRing();
            EnsureWildcardBadge();
        }
        if (wildcardBadgeObj != null)
        {
            wildcardBadgeObj.SetActive(active);
        }
        UpdateOverlayVisualState();

        if (!active && spriteRenderer != null && ballData != null)
        {
            spriteRenderer.color = ballData.ballColor;
        }
    }

    public void SetMergeHighlight(bool active)
    {
        // Outer same-tier blinker ring disabled so balls stay crisp without visual noise
        if (!isMergeHighlighted) return;
        isMergeHighlighted = false;
        UpdateOverlayVisualState();
    }

    public void SetHammerTargetHighlight(bool active)
    {
        if (isHammerHighlighted == active) return;
        isHammerHighlighted = active;
        if (active) EnsureHighlightRing();
        UpdateOverlayVisualState();
    }

    public Sprite GetVisualSprite()
    {
        if (spriteRenderer != null && spriteRenderer.sprite != null)
        {
            return spriteRenderer.sprite;
        }
        if (ballData != null && ballData.ballSprite != null)
        {
            return ballData.ballSprite;
        }
        return GetOrCreateCircleSprite();
    }

    public void ApplyExternalForce(Vector2 totalForce, ForceMode2D mode)
    {
        if (!isDropped || isMerging) return;

        if (isSoftBodyRig && allRigidbodies != null && allRigidbodies.Length > 0)
        {
            int validCount = 0;
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                if (allRigidbodies[i] != null && allRigidbodies[i].simulated) validCount++;
            }
            if (validCount <= 0) return;

            Vector2 perBodyForce = totalForce / validCount;
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                Rigidbody2D body = allRigidbodies[i];
                if (body != null && body.simulated)
                {
                    body.AddForce(perBodyForce, mode);
                }
            }
        }
        else if (rb != null && rb.simulated)
        {
            rb.AddForce(totalForce, mode);
        }
    }

    public void TriggerEarthquakeImpulse(Vector2 velocityDelta)
    {
        if (!isDropped || isMerging) return;

        if (isSoftBodyRig && allRigidbodies != null && allRigidbodies.Length > 0)
        {
            for (int i = 0; i < allRigidbodies.Length; i++)
            {
                Rigidbody2D body = allRigidbodies[i];
                if (body != null && body.simulated)
                {
                    body.linearVelocity += velocityDelta;
                }
            }
        }
        else if (rb != null && rb.simulated)
        {
            rb.linearVelocity += velocityDelta;
        }
    }

    private Transform GetCenterAttachmentTransform()
    {
        return (isSoftBodyRig && rb != null) ? rb.transform : transform;
    }

    private void EnsureTrailRenderer()
    {
        if (trailRenderer != null) return;

        Transform parentTf = GetCenterAttachmentTransform();
        GameObject trailObj = new GameObject("BallMotionTrail");
        trailObj.transform.SetParent(parentTf, false);
        trailObj.transform.localPosition = new Vector3(0f, 0f, 0.05f);

        trailRenderer = trailObj.AddComponent<TrailRenderer>();
        trailRenderer.sharedMaterial = GetOrCreateTrailMaterial();
        trailRenderer.sortingOrder = 6;
        trailRenderer.time = 0.30f;
        trailRenderer.minVertexDistance = 0.03f;
        trailRenderer.numCornerVertices = 6;
        trailRenderer.numCapVertices = 6;
        trailRenderer.autodestruct = false;
        trailRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trailRenderer.receiveShadows = false;
        trailRenderer.widthCurve = new AnimationCurve(
            new Keyframe(0f, 1.0f),
            new Keyframe(0.35f, 0.62f),
            new Keyframe(0.75f, 0.22f),
            new Keyframe(1f, 0f)
        );
        trailRenderer.emitting = false;
    }

    private void ConfigureTrailAppearance()
    {
        if (trailRenderer == null) return;

        float radius = ballData != null ? ballData.radius : 0.4f;
        trailRenderer.widthMultiplier = Mathf.Clamp(radius * 1.15f, 0.24f, 1.48f);

        Color baseCol = isWildcard
            ? Color.HSVToRGB(Mathf.Repeat(Time.time * 0.75f, 1f), 0.9f, 1f)
            : (ballData != null ? ballData.ballColor : new Color(0.35f, 0.9f, 1f));

        Color headCol = Color.Lerp(baseCol, Color.white, 0.32f);

        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(headCol, 0.0f),
                new GradientColorKey(baseCol, 0.35f),
                new GradientColorKey(baseCol, 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.68f, 0.0f),
                new GradientAlphaKey(0.42f, 0.35f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        trailRenderer.colorGradient = grad;
    }

    private static Material GetOrCreateTrailMaterial()
    {
        if (s_trailMaterial != null) return s_trailMaterial;

        const int w = 32;
        const int h = 32;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };

        for (int y = 0; y < h; y++)
        {
            float v = (y + 0.5f) / h;
            float edgeFade = Mathf.Sin(v * Mathf.PI);
            edgeFade = edgeFade * edgeFade * edgeFade;
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float uFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 2.5f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, edgeFade * uFade));
            }
        }
        tex.Apply();

        Shader trailShader = Resources.Load<Shader>("BallMerge/Shaders/Particle_SoftAdditiveGlow");
        if (trailShader == null) trailShader = Shader.Find("BallMerge/Particles/SoftAdditiveGlow");
        if (trailShader == null) trailShader = Shader.Find("Sprites/Default");
        s_trailMaterial = new Material(trailShader)
        {
            mainTexture = tex,
            hideFlags = HideFlags.DontSave
        };
        if (s_trailMaterial.HasProperty("_GlowBoost"))
        {
            s_trailMaterial.SetFloat("_GlowBoost", 1.25f);
        }
        return s_trailMaterial;
    }

    private void EnsureHighlightRing()
    {
        if (highlightRingRenderer != null) return;

        Transform parentTf = GetCenterAttachmentTransform();
        GameObject ringObj = new GameObject("BallOverlayRing");
        ringObj.transform.SetParent(parentTf, false);
        ringObj.transform.localPosition = new Vector3(0f, 0f, -0.02f);

        highlightRingRenderer = ringObj.AddComponent<SpriteRenderer>();
        highlightRingRenderer.sprite = BlockRuntimeVisuals.GetRingSprite();
        highlightRingRenderer.sortingOrder = 14;
        highlightRingRenderer.enabled = false;
    }

    private void EnsureWildcardBadge()
    {
        if (wildcardBadgeObj != null) return;

        Transform parentTf = GetCenterAttachmentTransform();
        wildcardBadgeObj = new GameObject("WildcardStarBadge");
        wildcardBadgeObj.transform.SetParent(parentTf, false);
        wildcardBadgeObj.transform.localPosition = new Vector3(0f, 0f, -0.04f);

        SpriteRenderer starSr = wildcardBadgeObj.AddComponent<SpriteRenderer>();
        starSr.sprite = BallMergeUITheme.GetStarSprite();
        starSr.color = new Color(1f, 0.98f, 0.85f, 0.96f);
        starSr.sortingOrder = 16;

        float parentScale = Mathf.Max(0.01f, parentTf.lossyScale.x);
        float worldSize = (ballData != null ? ballData.radius : 0.4f) * 0.92f;
        wildcardBadgeObj.transform.localScale = Vector3.one * (worldSize / parentScale);
        wildcardBadgeObj.SetActive(false);
    }

    private void UpdateOverlayVisualState()
    {
        if (highlightRingRenderer == null) return;
        bool shouldShow = !isMerging && (isHammerHighlighted || isWildcard);
        highlightRingRenderer.enabled = shouldShow;
    }

    private void Update()
    {
        if (isMerging)
        {
            if (highlightRingRenderer != null && highlightRingRenderer.enabled) highlightRingRenderer.enabled = false;
            if (frozenOverlayRenderer != null && frozenOverlayRenderer.enabled) frozenOverlayRenderer.enabled = false;
            if (wildcardBadgeObj != null && wildcardBadgeObj.activeSelf) wildcardBadgeObj.SetActive(false);
            return;
        }

        if (eyesControl != null && Time.time >= nextExpressionCheckTime)
        {
            nextExpressionCheckTime = Time.time + 0.12f + ((ballId % 5) * 0.015f);
            UpdateReactiveExpression();
        }

        if (isWildcard && spriteRenderer != null)
        {
            float hue = Mathf.Repeat(Time.time * 0.75f, 1f);
            Color rainbow = Color.HSVToRGB(hue, 0.82f, 1f);
            spriteRenderer.color = rainbow;
            if (trailRenderer != null) ConfigureTrailAppearance();
            if (wildcardBadgeObj != null)
            {
                wildcardBadgeObj.transform.Rotate(0f, 0f, 95f * Time.deltaTime);
            }
        }

        bool showRing = isHammerHighlighted || isWildcard;
        if (highlightRingRenderer != null)
        {
            highlightRingRenderer.enabled = showRing;
            if (showRing)
            {
                Transform parentTf = GetCenterAttachmentTransform();
                float parentScale = Mathf.Max(0.01f, parentTf.lossyScale.x);
                float baseRadius = ballData != null ? ballData.radius : 0.4f;
                float pulse = 1f + 0.08f * Mathf.Sin(Time.time * (isHammerHighlighted ? 9f : 6f));
                float worldDiameter = baseRadius * (isHammerHighlighted ? 2.42f : 2.30f) * pulse;
                highlightRingRenderer.transform.localScale = Vector3.one * (worldDiameter / parentScale);

                if (isHammerHighlighted)
                {
                    float alpha = 0.65f + 0.30f * Mathf.Sin(Time.time * 9f);
                    highlightRingRenderer.color = new Color(1f, 0.28f, 0.18f, alpha);
                }
                else if (isWildcard)
                {
                    float hue = Mathf.Repeat(Time.time * 0.75f + 0.2f, 1f);
                    Color rCol = Color.HSVToRGB(hue, 0.9f, 1f);
                    rCol.a = 0.9f;
                    highlightRingRenderer.color = rCol;
                }
            }
        }
    }

    public void HandleCollision2D(Collision2D collision)
    {
        if (!isDropped || isMerging || Time.time < mergeReadyTime) return;

        Ball otherBall = collision.gameObject.GetComponentInParent<Ball>();
        if (otherBall == null || otherBall == this || !otherBall.IsDropped || otherBall.IsMerging || Time.time < otherBall.mergeReadyTime) return;

        // Wildcard / Rainbow ball merges with ANY tier ball and upgrades it +1 tier
        if (this.isWildcard || otherBall.IsWildcard)
        {
            if (this.ballId < otherBall.BallId)
            {
                Ball wildcardBall = this.isWildcard ? this : otherBall;
                Ball targetBall = (wildcardBall == this) ? otherBall : this;

                this.MarkAsMerging();
                otherBall.MarkAsMerging();

                if (BallMergeManager.HasInstance)
                {
                    BallMergeManager.Instance.MergeWildcardWithBall(wildcardBall, targetBall);
                }
            }
            return;
        }

        // Check if both balls are of the same tier (frozen balls cannot merge until thawed)
        if (!isFrozen && !otherBall.IsFrozen && this.ballData != null && otherBall.Data != null && this.ballData.tier == otherBall.Data.tier)
        {
            // Atomic lock using unique ballId to prevent both balls triggering merge simultaneously
            if (this.ballId < otherBall.BallId)
            {
                this.MarkAsMerging();
                otherBall.MarkAsMerging();

                if (BallMergeManager.HasInstance)
                {
                    BallMergeManager.Instance.MergeBalls(this, otherBall);
                }
            }
        }
    }

    /// <summary>
    /// Generates a simple circular sprite if no custom art is assigned yet.
    /// </summary>
    private static Sprite GetOrCreateCircleSprite()
    {
        if (defaultCircleSprite != null) return defaultCircleSprite;

        int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        float radius = size * 0.5f;
        Vector2 center = new Vector2(radius, radius);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                if (dist <= radius - 1.5f)
                {
                    texture.SetPixel(x, y, Color.white);
                }
                else if (dist <= radius)
                {
                    float alpha = Mathf.Clamp01((radius - dist) / 1.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                else
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }
        }

        texture.Apply();
        defaultCircleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return defaultCircleSprite;
    }
}
