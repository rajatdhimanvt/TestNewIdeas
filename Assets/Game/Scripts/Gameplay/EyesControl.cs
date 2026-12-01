using UnityEngine;

public enum BallExpressionState
{
    Normal = 0,
    Excited = 1,
    Panic = 2
}

public class EyesControl : MonoBehaviour
{
    public Transform eyes;   // BallFace transform
    public Transform target;

    public float speed = 10f;
    public float intensity = 0.08f;
    public Vector2 idleDirection = Vector2.down;
    public float idleIntensity = -1f;

    private Vector3 defaultLocalPos;
    private Vector3 defaultLocalScale = Vector3.one;
    private static Transform sharedTarget;
    private bool forceLookDown = false;

    private BallExpressionState expressionState = BallExpressionState.Normal;
    private float nextBlinkTime = 2.5f;
    private float blinkUntil = -1f;

    private Transform leftEyeTf;
    private Transform rightEyeTf;
    private Vector3 leftEyeBaseScale = Vector3.one;
    private Vector3 rightEyeBaseScale = Vector3.one;

    private GameObject sweatDropObj;
    private SpriteRenderer sweatRenderer;
    private GameObject happySparkleObj;
    private SpriteRenderer happySparkleRenderer;

    private static Sprite cachedSweatSprite;
    private static Sprite cachedSparkleSprite;

    public BallExpressionState ExpressionState => expressionState;

    void Start()
    {
        if (eyes == null)
        {
            return;
        }

        defaultLocalPos = eyes.localPosition;
        defaultLocalScale = eyes.localScale;
        nextBlinkTime = Time.time + Random.Range(1.8f, 4.5f);

        Transform simple = eyes.Find("Simple");
        if (simple != null)
        {
            for (int i = 0; i < simple.childCount; i++)
            {
                Transform c = simple.GetChild(i);
                if (c.name == "Eye")
                {
                    leftEyeTf = c;
                    leftEyeBaseScale = c.localScale;
                }
                else if (c.name == "Eye (1)")
                {
                    rightEyeTf = c;
                    rightEyeBaseScale = c.localScale;
                }
            }
        }
    }

    public void SetExpressionState(BallExpressionState state)
    {
        if (expressionState == state) return;
        expressionState = state;

        if (state == BallExpressionState.Panic)
        {
            EnsureSweatDrop();
        }
        else if (state == BallExpressionState.Excited)
        {
            EnsureHappySparkle();
        }

        if (sweatDropObj != null) sweatDropObj.SetActive(state == BallExpressionState.Panic);
        if (happySparkleObj != null) happySparkleObj.SetActive(state == BallExpressionState.Excited);
    }

    void LateUpdate()
    {
        if (eyes == null || eyes.parent == null)
        {
            return;
        }

        Transform currentTarget = ResolveTarget();
        Vector3 desiredLocalPosition;

        if (forceLookDown)
        {
            desiredLocalPosition = defaultLocalPos + new Vector3(-1.7f, -0.7f, 0f) * intensity;
        }
        else
        {
            desiredLocalPosition = defaultLocalPos + GetIdleOffset();
        }

        // Excited balls enthusiastically track the dropper ball (sharedTarget); Normal tracks target ?? sharedTarget
        Transform lookTarget = (expressionState == BallExpressionState.Excited && sharedTarget != null)
            ? sharedTarget
            : currentTarget;

        if (!forceLookDown && lookTarget != null)
        {
            Vector3 localTargetPos = eyes.parent.InverseTransformPoint(lookTarget.position);
            Vector3 direction = localTargetPos - defaultLocalPos;

            if (direction.sqrMagnitude > 0.0001f)
            {
                direction.Normalize();
                float mult = expressionState == BallExpressionState.Excited ? 1.25f : 1f;
                desiredLocalPosition = defaultLocalPos + new Vector3(direction.x, direction.y, 0f) * (intensity * mult);
            }
        }

        if (expressionState == BallExpressionState.Panic)
        {
            float jitterX = Mathf.Sin(Time.time * 47f) * (intensity * 0.28f);
            float jitterY = Mathf.Cos(Time.time * 53f) * (intensity * 0.24f);
            desiredLocalPosition += new Vector3(jitterX, jitterY, 0f);
        }

        eyes.localPosition = Vector3.Lerp(
            eyes.localPosition,
            desiredLocalPosition,
            speed * Time.deltaTime
        );

        UpdateEyeScaleAndBlink();
        UpdateExpressionOverlays();
    }

    private void UpdateEyeScaleAndBlink()
    {
        float eyeWidthMult = 1f;
        float eyeHeightMult = 1f;

        if (expressionState == BallExpressionState.Panic)
        {
            float pulse = 1.24f + 0.08f * Mathf.Sin(Time.time * 16f);
            eyeWidthMult = pulse;
            eyeHeightMult = pulse * 1.08f;
        }
        else if (expressionState == BallExpressionState.Excited)
        {
            float bounce = 1.14f + 0.08f * Mathf.Sin(Time.time * 10f);
            eyeWidthMult = bounce;
            eyeHeightMult = bounce;
        }
        else
        {
            if (Time.time >= nextBlinkTime)
            {
                blinkUntil = Time.time + 0.11f;
                nextBlinkTime = Time.time + Random.Range(2.8f, 5.2f);
            }
            if (Time.time < blinkUntil)
            {
                eyeHeightMult = 0.14f;
            }
        }

        if (leftEyeTf != null && rightEyeTf != null)
        {
            leftEyeTf.localScale = new Vector3(leftEyeBaseScale.x * eyeWidthMult, leftEyeBaseScale.y * eyeHeightMult, leftEyeBaseScale.z);
            rightEyeTf.localScale = new Vector3(rightEyeBaseScale.x * eyeWidthMult, rightEyeBaseScale.y * eyeHeightMult, rightEyeBaseScale.z);
        }
        else
        {
            eyes.localScale = new Vector3(defaultLocalScale.x * eyeWidthMult, defaultLocalScale.y * eyeHeightMult, defaultLocalScale.z);
        }
    }

    private void UpdateExpressionOverlays()
    {
        if (expressionState == BallExpressionState.Panic && sweatDropObj != null)
        {
            float t = Mathf.Repeat(Time.time * 1.45f, 1f);
            sweatDropObj.transform.localPosition = new Vector3(1.15f, 1.45f - t * 1.35f, -0.05f);
            if (sweatRenderer != null)
            {
                float alpha = Mathf.Sin(t * Mathf.PI);
                sweatRenderer.color = new Color(0.45f, 0.88f, 1f, alpha);
            }
        }

        if (expressionState == BallExpressionState.Excited && happySparkleObj != null)
        {
            float pulse = 0.85f + 0.25f * Mathf.Sin(Time.time * 9f);
            happySparkleObj.transform.localScale = Vector3.one * (0.45f * pulse);
            happySparkleObj.transform.Rotate(0f, 0f, 80f * Time.deltaTime);
            if (happySparkleRenderer != null)
            {
                happySparkleRenderer.color = new Color(1f, 0.90f, 0.28f, 0.95f);
            }
        }
    }

    private void EnsureSweatDrop()
    {
        if (sweatDropObj != null || eyes == null) return;
        Transform parentTf = eyes.parent != null ? eyes.parent : eyes;
        sweatDropObj = new GameObject("PanicSweatDrop");
        sweatDropObj.transform.SetParent(parentTf, false);
        sweatDropObj.transform.localPosition = new Vector3(1.15f, 1.45f, -0.05f);
        sweatDropObj.transform.localScale = Vector3.one * 0.65f;

        sweatRenderer = sweatDropObj.AddComponent<SpriteRenderer>();
        sweatRenderer.sprite = GetSweatDropSprite();
        sweatRenderer.sortingOrder = 16;
    }

    private void EnsureHappySparkle()
    {
        if (happySparkleObj != null || eyes == null) return;
        Transform parentTf = eyes.parent != null ? eyes.parent : eyes;
        happySparkleObj = new GameObject("ExcitedSparkle");
        happySparkleObj.transform.SetParent(parentTf, false);
        happySparkleObj.transform.localPosition = new Vector3(1.20f, 1.55f, -0.05f);
        happySparkleObj.transform.localScale = Vector3.one * 0.45f;

        happySparkleRenderer = happySparkleObj.AddComponent<SpriteRenderer>();
        happySparkleRenderer.sprite = GetSparkleSprite();
        happySparkleRenderer.sortingOrder = 16;
    }

    private static Sprite GetSweatDropSprite()
    {
        if (cachedSweatSprite != null) return cachedSweatSprite;
        const int s = 48;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float ny = (float)y / (s - 1); // 0 bottom -> 1 top tip
                float nx = (x - s * 0.5f) / (s * 0.5f);
                float maxHalfW = ny < 0.38f
                    ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((ny - 0.35f) / 0.35f, 2f))) * 0.58f
                    : (1f - ny) / 0.62f * 0.56f;
                float alpha = ny >= 0.03f && ny <= 0.96f ? Mathf.Clamp01((maxHalfW - Mathf.Abs(nx)) * 6f) : 0f;
                Color col = Color.Lerp(new Color(0.35f, 0.85f, 1f, alpha), new Color(0.85f, 0.98f, 1f, alpha), Mathf.Clamp01(ny * 0.5f - nx * 0.4f));
                col.a = alpha;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        cachedSweatSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return cachedSweatSprite;
    }

    private static Sprite GetSparkleSprite()
    {
        if (cachedSparkleSprite != null) return cachedSparkleSprite;
        cachedSparkleSprite = BallMergeUITheme.GetStarSprite();
        return cachedSparkleSprite;
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    public Transform GetTrackingAnchor()
    {
        if (eyes != null && eyes.parent != null)
        {
            return eyes.parent;
        }

        return transform;
    }

    public static void SetSharedTarget(Transform newTarget)
    {
        sharedTarget = newTarget;
    }

    private Transform ResolveTarget()
    {
        Transform resolvedTarget = target != null ? target : sharedTarget;

        if (resolvedTarget == null)
        {
            return null;
        }

        if (resolvedTarget == transform || resolvedTarget.IsChildOf(transform))
        {
            return null;
        }

        return resolvedTarget;
    }


    public void SetForceLookDown(bool state)
    {
        forceLookDown = state;
    }
    private Vector3 GetIdleOffset()
    {
        Vector2 resolvedIdleDirection = idleDirection == Vector2.zero ? Vector2.down : idleDirection.normalized;
        float resolvedIdleIntensity = idleIntensity > 0f ? idleIntensity : intensity * 0.35f;

        return new Vector3(resolvedIdleDirection.x, resolvedIdleDirection.y, 0f) * resolvedIdleIntensity;
    }
}
