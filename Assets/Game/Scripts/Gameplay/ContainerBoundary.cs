using UnityEngine;

/// <summary>
/// Generates and manages the 3 boundary colliders (Left Wall, Right Wall, Bottom Floor)
/// forming the physical container for falling and settling balls.
/// </summary>
public class ContainerBoundary : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private LevelDataSO levelData;
    [SerializeField] private float floorY = -4f;
    [SerializeField] private Color wallColor = new Color(0.2f, 0.6f, 1f, 0.8f);

    [Header("Collider References")]
    [SerializeField] private BoxCollider2D leftWallCollider;
    [SerializeField] private BoxCollider2D rightWallCollider;
    [SerializeField] private BoxCollider2D floorCollider;

    private SpriteRenderer leftAuroraStrip;
    private SpriteRenderer rightAuroraStrip;
    private SpriteRenderer floorAuroraStrip;
    private SpriteRenderer leftRippleWave;
    private SpriteRenderer rightRippleWave;

    private float auroraPulseStrength;
    private float rippleProgress = 1f;
    private Color auroraPulseColor = new Color(0.32f, 0.92f, 1f, 1f);
    private bool isFeverShimmerActive;

    public float FloorY => floorY;
    public float ContainerWidth => levelData != null ? levelData.containerWidth : 5.5f;
    public float ContainerHeight => levelData != null ? levelData.containerHeight : 8.5f;
    public float WallThickness => levelData != null ? levelData.wallThickness : 0.5f;

    private void Awake()
    {
        BuildContainer();
    }

    private void OnEnable()
    {
        ThemeManager.OnThemeChanged += HandleThemeChanged;
        GameEvents.OnContainerAuroraPulse += HandleContainerAuroraPulse;
        GameEvents.OnFeverStateUpdated += HandleFeverStateUpdated;
    }

    private void OnDisable()
    {
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
        GameEvents.OnContainerAuroraPulse -= HandleContainerAuroraPulse;
        GameEvents.OnFeverStateUpdated -= HandleFeverStateUpdated;
    }

    private void HandleContainerAuroraPulse(Vector3 worldPos, int comboCount, Color tint)
    {
        float boost = Mathf.Clamp(0.45f + comboCount * 0.18f, 0.45f, 1.25f);
        auroraPulseStrength = Mathf.Max(auroraPulseStrength, boost);
        auroraPulseColor = Color.Lerp(wallColor, tint, 0.55f);
        auroraPulseColor.a = 1f;
        rippleProgress = 0f;
    }

    private void HandleFeverStateUpdated(float _, bool active, float __, float ___)
    {
        isFeverShimmerActive = active;
    }

    private void Update()
    {
        if (auroraPulseStrength > 0.001f)
        {
            auroraPulseStrength = Mathf.MoveTowards(auroraPulseStrength, 0f, Time.deltaTime * 2.1f);
        }
        if (rippleProgress < 1f)
        {
            rippleProgress = Mathf.Min(1f, rippleProgress + Time.deltaTime * 2.4f);
        }

        float feverWave = isFeverShimmerActive ? (0.45f + 0.35f * Mathf.Sin(Time.time * 7.5f)) : 0f;
        Color activeNeon = isFeverShimmerActive
            ? Color.Lerp(new Color(0.28f, 0.92f, 1f), new Color(1f, 0.48f, 0.88f), 0.5f + 0.5f * Mathf.Sin(Time.time * 4.5f))
            : auroraPulseColor;

        float stripAlpha = Mathf.Clamp01(Mathf.Max(auroraPulseStrength * 0.78f, feverWave));
        UpdateAuroraStrip(leftAuroraStrip, activeNeon, stripAlpha);
        UpdateAuroraStrip(rightAuroraStrip, activeNeon, stripAlpha);
        UpdateAuroraStrip(floorAuroraStrip, activeNeon, stripAlpha * 0.85f);

        float rippleAlpha = rippleProgress < 1f ? Mathf.Sin(rippleProgress * Mathf.PI) * Mathf.Max(0.45f, auroraPulseStrength) : 0f;
        UpdateRippleWave(leftRippleWave, activeNeon, rippleAlpha, rippleProgress);
        UpdateRippleWave(rightRippleWave, activeNeon, rippleAlpha, rippleProgress);
    }

    private static void UpdateAuroraStrip(SpriteRenderer sr, Color col, float alpha)
    {
        if (sr == null) return;
        col.a = alpha;
        sr.color = col;
    }

    private static void UpdateRippleWave(SpriteRenderer sr, Color col, float alpha, float progress)
    {
        if (sr == null) return;
        sr.transform.localPosition = new Vector3(0f, Mathf.Lerp(-0.42f, 0.44f, progress), -0.05f);
        col.a = alpha;
        sr.color = col;
    }

    private void HandleThemeChanged(ThemeDataSO newTheme)
    {
        if (newTheme != null)
        {
            SetWallColor(newTheme.wallColor);
        }
    }

    public void SetWallColor(Color color)
    {
        wallColor = color;
        ApplyWallColor(floorCollider);
        ApplyWallColor(leftWallCollider);
        ApplyWallColor(rightWallCollider);
    }

    private void ApplyWallColor(BoxCollider2D col)
    {
        if (col != null)
        {
            SpriteRenderer sr = col.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = wallColor;
            }
        }
    }

    public void Setup(LevelDataSO data)
    {
        levelData = data;
        BuildContainer();

        if (ThemeManager.HasInstance && ThemeManager.Instance.CurrentEquippedTheme != null)
        {
            SetWallColor(ThemeManager.Instance.CurrentEquippedTheme.wallColor);
        }
    }

    /// <summary>
    /// Constructs or resizes the 3 colliders to match level data dimensions.
    /// </summary>
    [ContextMenu("Rebuild Container")]
    public void BuildContainer()
    {
        float width = levelData != null ? levelData.containerWidth : 5.5f;
        float height = levelData != null ? levelData.containerHeight : 8.5f;
        float thickness = levelData != null ? levelData.wallThickness : 0.5f;

        float halfWidth = width * 0.5f;
        float wallCenterY = floorY + (height * 0.5f);

        // 1. Bottom Floor
        if (floorCollider == null)
        {
            floorCollider = CreateWallSegment("Floor_Collider");
        }
        ConfigureSegment(floorCollider, new Vector2(width + (thickness * 2f), thickness), new Vector3(0f, floorY - (thickness * 0.5f), 0f));

        // 2. Left Wall
        if (leftWallCollider == null)
        {
            leftWallCollider = CreateWallSegment("LeftWall_Collider");
        }
        ConfigureSegment(leftWallCollider, new Vector2(thickness, height), new Vector3(-halfWidth - (thickness * 0.5f), wallCenterY, 0f));

        // 3. Right Wall
        if (rightWallCollider == null)
        {
            rightWallCollider = CreateWallSegment("RightWall_Collider");
        }
        ConfigureSegment(rightWallCollider, new Vector2(thickness, height), new Vector3(halfWidth + (thickness * 0.5f), wallCenterY, 0f));

        EnsureAuroraOverlays();
    }

    private void EnsureAuroraOverlays()
    {
        leftAuroraStrip = EnsureChildStrip(leftWallCollider, "AuroraNeonStrip", new Vector3(0f, 0f, -0.02f), new Vector3(1.45f, 1f, 1f), 4);
        rightAuroraStrip = EnsureChildStrip(rightWallCollider, "AuroraNeonStrip", new Vector3(0f, 0f, -0.02f), new Vector3(1.45f, 1f, 1f), 4);
        floorAuroraStrip = EnsureChildStrip(floorCollider, "AuroraNeonStrip", new Vector3(0f, 0f, -0.02f), new Vector3(1f, 1.45f, 1f), 4);

        leftRippleWave = EnsureChildStrip(leftWallCollider, "AuroraRippleWave", new Vector3(0f, -0.4f, -0.05f), new Vector3(1.9f, 0.16f, 1f), 5);
        rightRippleWave = EnsureChildStrip(rightWallCollider, "AuroraRippleWave", new Vector3(0f, -0.4f, -0.05f), new Vector3(1.9f, 0.16f, 1f), 5);
    }

    private static SpriteRenderer EnsureChildStrip(BoxCollider2D parentCol, string childName, Vector3 localPos, Vector3 localScale, int sortingOrder)
    {
        if (parentCol == null) return null;
        Transform existing = parentCol.transform.Find(childName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
        go.transform.SetParent(parentCol.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;

        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr == null) sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetOrCreateBoxSprite();
        sr.sortingOrder = sortingOrder;
        sr.color = new Color(1f, 1f, 1f, 0f);
        return sr;
    }

    private void ConfigureSegment(BoxCollider2D col, Vector2 worldSize, Vector3 localPos)
    {
        if (col == null) return;
        // Keep BoxCollider2D size at (1,1) so localScale controls both collider and 1x1 sprite uniformly
        col.size = Vector2.one;
        col.transform.localPosition = localPos;
        col.transform.localScale = new Vector3(worldSize.x, worldSize.y, 1f);

        SpriteRenderer sr = col.GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite == null)
        {
            sr.sprite = GetOrCreateBoxSprite();
        }
    }

    private BoxCollider2D CreateWallSegment(string segmentName)
    {
        Transform existing = transform.Find(segmentName);
        GameObject obj = existing != null ? existing.gameObject : new GameObject(segmentName);
        obj.transform.SetParent(transform);

        BoxCollider2D col = obj.GetComponent<BoxCollider2D>();
        if (col == null)
        {
            col = obj.AddComponent<BoxCollider2D>();
        }

        // Add visual representation using a simple white sprite
        SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateBoxSprite();
            sr.color = wallColor;
        }

        return col;
    }

    private static Sprite boxSprite;
    private static Sprite GetOrCreateBoxSprite()
    {
        if (boxSprite != null) return boxSprite;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        boxSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return boxSprite;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        float width = ContainerWidth;
        float height = ContainerHeight;
        Vector3 center = transform.position + new Vector3(0f, floorY + height * 0.5f, 0f);
        Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.45f);
        Gizmos.DrawWireCube(center, new Vector3(width, height, 0f));
    }
#endif
}
