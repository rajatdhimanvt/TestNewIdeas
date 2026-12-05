using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Standalone Option B Soft-Body Stabilizer for testing a Ball jelly sample in the preview scene.
/// Leaves the main game's Ball.cs, EyesControl.cs, and Ball jelly.prefab completely untouched.
///
/// Option B Stabilizations:
/// 1. Increased SpringJoint2D dampingRatio + Rigidbody2D linear/angular damping + Center rotation lock.
/// 2. Decouples BallFace from Center's raw physics vibration onto a SmoothDamp centroid anchor.
/// 3. Tunes EyesControl speed & intensity so eye tracking is cute, smooth, and jitter-free.
/// </summary>
public class OptionBSampleBall : MonoBehaviour
{
    [Header("Option B Physics Stabilization")]
    [SerializeField, Range(0.20f, 0.90f)] private float springDampingRatio = 0.62f;
    [SerializeField, Range(3.0f, 9.0f)] private float springFrequency = 5.6f;
    [SerializeField, Range(0f, 2.0f)] private float centerLinearDamping = 0.85f;
    [SerializeField, Range(0f, 2.0f)] private float ringLinearDamping = 0.45f;
    [SerializeField] private bool freezeCenterRotation = true;
    [SerializeField, Range(0.65f, 1.0f)] private float centerColliderShrinkFactor = 0.82f;

    [Header("Option B Smoothed Face Anchor")]
    [SerializeField, Range(0.0f, 0.14f)] private float faceSmoothTime = 0.055f;
    [SerializeField, Range(0f, 18f)] private float maxFaceTiltDeg = 9f;
    [SerializeField] private float faceTiltLerpSpeed = 10f;

    [Header("Option B Eye Tracking Tuning")]
    [SerializeField, Range(2f, 20f)] private float eyeFollowSpeed = 9.0f;
    [SerializeField, Range(0.05f, 0.85f)] private float eyeIntensity = 0.22f;

    [Header("Visual Scale")]
    [SerializeField, Range(0.4f, 1.8f)] private float targetWorldRadius = 0.92f;
    [SerializeField] private Color slimeTint = new Color(0.38f, 0.94f, 0.56f, 1f);

    private Rigidbody2D centerRb;
    private readonly List<Transform> ringBones = new List<Transform>(8);
    private readonly List<Rigidbody2D> allRbs = new List<Rigidbody2D>(9);
    private readonly List<SpringJoint2D> allSprings = new List<SpringJoint2D>(24);
    private readonly List<float> unscaledSpringDistances = new List<float>(24);

    private Transform ballFaceTf;
    private Transform smoothedFaceAnchor;
    private Vector3 faceLocalOffset;
    private Quaternion faceLocalRotation = Quaternion.identity;
    private Vector3 faceVelocity;
    private float baseVisualRadius = 2.65f;
    private EyesControl eyesControl;
    private Transform leftBoneTf;
    private Transform rightBoneTf;
    private bool initialized;

    public Rigidbody2D CenterRigidbody => centerRb;

    private void Awake()
    {
        InitializeOptionB();
    }

    public void ConfigureVisual(float worldRadius, Color tint)
    {
        targetWorldRadius = Mathf.Clamp(worldRadius, 0.4f, 1.8f);
        slimeTint = tint;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = slimeTint;
            sr.sortingOrder = 10;
        }

        if (initialized)
        {
            ApplyTargetRadiusScale();
        }
    }

    public void ApplyLiveTuning(float dampingRatio, float faceSmooth, float eyeInt)
    {
        springDampingRatio = Mathf.Clamp(dampingRatio, 0.20f, 0.90f);
        faceSmoothTime = Mathf.Clamp(faceSmooth, 0.0f, 0.14f);
        eyeIntensity = Mathf.Clamp(eyeInt, 0.05f, 0.85f);

        for (int i = 0; i < allSprings.Count; i++)
        {
            if (allSprings[i] != null)
            {
                allSprings[i].dampingRatio = springDampingRatio;
                allSprings[i].frequency = springFrequency;
            }
        }

        if (eyesControl != null)
        {
            eyesControl.speed = eyeFollowSpeed;
            eyesControl.intensity = eyeIntensity;
        }
    }

    public void ApplySquishImpulse(Vector2 impulse)
    {
        for (int i = 0; i < allRbs.Count; i++)
        {
            if (allRbs[i] != null)
            {
                allRbs[i].AddForce(impulse, ForceMode2D.Impulse);
            }
        }
    }

    public Vector3 GetWorldCenter()
    {
        return centerRb != null ? centerRb.transform.position : transform.position;
    }

    private void InitializeOptionB()
    {
        if (initialized) return;
        initialized = true;

        // Remove main-game Ball & SlimeBoneRelay components if present from Ball jelly.prefab so preview stays isolated
        Ball legacyBall = GetComponent<Ball>();
        if (legacyBall != null)
        {
            legacyBall.enabled = false;
            Destroy(legacyBall);
        }
        SlimeBoneRelay[] relays = GetComponentsInChildren<SlimeBoneRelay>(true);
        for (int i = 0; i < relays.Length; i++)
        {
            if (relays[i] != null) Destroy(relays[i]);
        }

        SetLayerRecursively(gameObject, 0);

        SpriteRenderer bodySr = GetComponent<SpriteRenderer>();
        if (bodySr == null) bodySr = GetComponentInChildren<SpriteRenderer>();
        if (bodySr != null)
        {
            bodySr.color = slimeTint;
            bodySr.sortingOrder = 10;
            if (bodySr.sprite != null)
            {
                Vector3 ext = bodySr.sprite.bounds.extents;
                baseVisualRadius = Mathf.Max(0.5f, Mathf.Min(ext.x, ext.y));
            }
        }

        // Gather Rigidbodies & bones
        allRbs.Clear();
        ringBones.Clear();
        Rigidbody2D[] rbs = GetComponentsInChildren<Rigidbody2D>(true);
        for (int i = 0; i < rbs.Length; i++)
        {
            Rigidbody2D rb = rbs[i];
            if (rb == null) continue;
            allRbs.Add(rb);
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (rb.gameObject.name == "Center")
            {
                centerRb = rb;
                rb.linearDamping = centerLinearDamping;
                rb.angularDamping = 0.5f;
                if (freezeCenterRotation)
                {
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                }

                // Slightly trim Center collider radius so it cushions without colliding harshly with outer ring bones
                CircleCollider2D cc = rb.GetComponent<CircleCollider2D>();
                if (cc != null)
                {
                    cc.radius *= centerColliderShrinkFactor;
                }
            }
            else
            {
                ringBones.Add(rb.transform);
                rb.linearDamping = ringLinearDamping;
                rb.angularDamping = 0.35f;
                if (rb.gameObject.name == "Left") leftBoneTf = rb.transform;
                else if (rb.gameObject.name == "Right") rightBoneTf = rb.transform;
            }
        }

        // Cache unscaled spring rest distances BEFORE scaling to target radius
        allSprings.Clear();
        unscaledSpringDistances.Clear();
        SpringJoint2D[] springs = GetComponentsInChildren<SpringJoint2D>(true);
        for (int i = 0; i < springs.Length; i++)
        {
            SpringJoint2D sj = springs[i];
            if (sj == null) continue;
            allSprings.Add(sj);

            float dist = 0.5f;
            if (sj.connectedBody != null)
            {
                Vector3 worldA = sj.transform.TransformPoint(sj.anchor);
                Vector3 worldB = sj.connectedBody.transform.TransformPoint(sj.connectedAnchor);
                Vector3 pA = transform.InverseTransformPoint(worldA);
                Vector3 pB = transform.InverseTransformPoint(worldB);
                dist = Vector2.Distance(pA, pB);
            }
            unscaledSpringDistances.Add(dist);

            sj.autoConfigureConnectedAnchor = false;
            sj.autoConfigureDistance = false;
            sj.dampingRatio = springDampingRatio;
            sj.frequency = springFrequency;
        }

        ApplyTargetRadiusScale();
        SetupDecoupledSmoothedFace();
        SetupTunedEyesControl();
    }

    private void ApplyTargetRadiusScale()
    {
        float targetScale = Mathf.Clamp(targetWorldRadius / Mathf.Max(0.25f, baseVisualRadius), 0.12f, 2.5f);
        transform.localScale = Vector3.one * targetScale;

        for (int i = 0; i < allSprings.Count && i < unscaledSpringDistances.Count; i++)
        {
            if (allSprings[i] != null)
            {
                allSprings[i].distance = Mathf.Max(0.005f, unscaledSpringDistances[i] * targetScale);
            }
        }
    }

    private void SetupDecoupledSmoothedFace()
    {
        ballFaceTf = FindChildRecursive(transform, "BallFace");
        if (ballFaceTf == null) return;

        // Ensure face sprites render cleanly above body
        SpriteRenderer[] faceRenderers = ballFaceTf.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < faceRenderers.Length; i++)
        {
            if (faceRenderers[i] != null)
            {
                faceRenderers[i].sortingOrder = 12;
            }
        }

        Transform simpleFace = ballFaceTf.Find("Simple");
        Transform matchFace = ballFaceTf.Find("Match");
        if (simpleFace != null) simpleFace.gameObject.SetActive(true);
        if (matchFace != null) matchFace.gameObject.SetActive(false);

        // Preserve exact visual world offset from Center before reparenting away from Center's raw RB!
        Vector3 worldCenter = GetWorldCenter();
        faceLocalOffset = ballFaceTf.position - worldCenter;
        faceLocalRotation = Quaternion.identity;

        GameObject anchorGo = new GameObject("SmoothedFaceAnchor_OptionB");
        anchorGo.transform.SetParent(transform, false);
        smoothedFaceAnchor = anchorGo.transform;
        smoothedFaceAnchor.position = worldCenter;
        smoothedFaceAnchor.rotation = Quaternion.identity;

        ballFaceTf.SetParent(smoothedFaceAnchor, true);
    }

    private void SetupTunedEyesControl()
    {
        eyesControl = GetComponent<EyesControl>();
        if (eyesControl != null)
        {
            eyesControl.speed = eyeFollowSpeed;
            eyesControl.intensity = eyeIntensity;
            eyesControl.SetExpressionState(BallExpressionState.Normal);
        }
    }

    private void LateUpdate()
    {
        if (!initialized || smoothedFaceAnchor == null) return;

        // Compute smoothed geometric centroid across Center + 8 outer bones
        Vector3 sum = centerRb != null ? centerRb.transform.position * 2f : transform.position;
        int weight = centerRb != null ? 2 : 1;
        for (int i = 0; i < ringBones.Count; i++)
        {
            if (ringBones[i] != null)
            {
                sum += ringBones[i].position;
                weight++;
            }
        }
        Vector3 centroid = sum / Mathf.Max(1, weight);

        if (faceSmoothTime <= 0.001f)
        {
            smoothedFaceAnchor.position = centroid;
        }
        else
        {
            smoothedFaceAnchor.position = Vector3.SmoothDamp(
                smoothedFaceAnchor.position,
                centroid,
                ref faceVelocity,
                faceSmoothTime,
                50f,
                Time.deltaTime);
        }

        // Gentle upright-stabilized tilt based on Left/Right bone height difference (no wild spinning!)
        float targetTilt = 0f;
        if (leftBoneTf != null && rightBoneTf != null)
        {
            float dy = rightBoneTf.position.y - leftBoneTf.position.y;
            float dx = Mathf.Max(0.25f, Mathf.Abs(rightBoneTf.position.x - leftBoneTf.position.x));
            float rawAngle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg * 0.45f;
            targetTilt = Mathf.Clamp(rawAngle, -maxFaceTiltDeg, maxFaceTiltDeg);
        }
        Quaternion desiredRot = Quaternion.Euler(0f, 0f, targetTilt) * faceLocalRotation;
        smoothedFaceAnchor.rotation = Quaternion.Slerp(smoothedFaceAnchor.rotation, desiredRot, Time.deltaTime * faceTiltLerpSpeed);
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
            Transform ch = root.GetChild(i);
            if (ch.name == targetName) return ch;
            Transform found = FindChildRecursive(ch, targetName);
            if (found != null) return found;
        }
        return null;
    }
}
