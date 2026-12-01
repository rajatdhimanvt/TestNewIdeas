using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages dynamic container environment modifiers:
/// - Temporary 5-second Gravity Flip / Tilt shifts (Left, Right, Up) triggered by GravitySwitch blocks
/// - Protective Force-Field Ceiling during Upward Gravity Flip so balls stay inside the container
/// - Active Wind Zone tracking and DangerLine grace pause during gravity shifts
/// </summary>
public class ContainerEnvironmentController : Singleton<ContainerEnvironmentController>
{
    public static readonly Vector2 DefaultGravity = new Vector2(0f, -9.81f);

    [Header("Gravity Shift Settings")]
    [SerializeField] private float sideTiltX = 8.2f;
    [SerializeField] private float sideTiltY = -3.2f;
    [SerializeField] private float upwardGravityY = 7.4f;
    [SerializeField] private float heavyDownGravityY = -18.5f;
    [SerializeField] private float dangerRecoveryGraceSeconds = 1.25f;

    private GravityShiftDirection activeDirection = GravityShiftDirection.Normal;
    private float shiftRemainingSeconds = 0f;
    private float shiftTotalSeconds = 5f;
    private int cycleIndex = 0;
    private float dangerGraceUntil = -10f;

    private readonly HashSet<DestructibleBlock> activeWindZones = new HashSet<DestructibleBlock>();
    private GameObject forceFieldCeilingObj;
    private BoxCollider2D forceFieldCollider;
    private SpriteRenderer forceFieldRenderer;

    public GravityShiftDirection ActiveDirection => activeDirection;
    public float ShiftRemainingSeconds => shiftRemainingSeconds;
    public float ShiftTotalSeconds => shiftTotalSeconds;
    public bool IsGravityShifted => activeDirection != GravityShiftDirection.Normal && shiftRemainingSeconds > 0f;
    public bool ShouldPauseDangerLine => IsGravityShifted || Time.time < dangerGraceUntil;
    public int ActiveWindZoneCount => activeWindZones.Count;

    protected override void Awake()
    {
        base.Awake();
        Physics2D.gravity = DefaultGravity;
        if (DependencyManager.HasInstance)
        {
            DependencyManager.Instance.Register(this);
        }
    }

    private void OnDisable()
    {
        RestoreNormalGravityImmediate();
    }

    protected override void OnDestroy()
    {
        RestoreNormalGravityImmediate();
        base.OnDestroy();
    }

    public void ResetEnvironment()
    {
        cycleIndex = 0;
        dangerGraceUntil = -10f;
        activeWindZones.Clear();
        RestoreNormalGravityImmediate();
        GameEvents.OnWindZonesCountChanged?.Invoke(0);
    }

    public void RegisterWindZone(DestructibleBlock fanBlock)
    {
        if (fanBlock == null) return;
        if (activeWindZones.Add(fanBlock))
        {
            GameEvents.OnWindZonesCountChanged?.Invoke(activeWindZones.Count);
        }
    }

    public void UnregisterWindZone(DestructibleBlock fanBlock)
    {
        if (fanBlock == null) return;
        if (activeWindZones.Remove(fanBlock))
        {
            GameEvents.OnWindZonesCountChanged?.Invoke(activeWindZones.Count);
        }
    }

    public GravityShiftDirection TriggerGravitySwitch(GravityShiftMode mode, float durationSeconds = 5f)
    {
        GravityShiftDirection targetDir;
        switch (mode)
        {
            case GravityShiftMode.TiltLeft:
                targetDir = GravityShiftDirection.Left;
                break;
            case GravityShiftMode.TiltRight:
                targetDir = GravityShiftDirection.Right;
                break;
            case GravityShiftMode.FlipUp:
                targetDir = GravityShiftDirection.Up;
                break;
            case GravityShiftMode.HeavyDown:
                targetDir = GravityShiftDirection.Down;
                break;
            case GravityShiftMode.CycleLeftRightUp:
            default:
                int step = cycleIndex % 4;
                cycleIndex++;
                switch (step)
                {
                    case 0: targetDir = GravityShiftDirection.Left; break;
                    case 1: targetDir = GravityShiftDirection.Right; break;
                    case 2: targetDir = GravityShiftDirection.Up; break;
                    default: targetDir = GravityShiftDirection.Down; break;
                }
                break;
        }

        ActivateGravityShift(targetDir, Mathf.Max(1f, durationSeconds));
        return targetDir;
    }

    public void ActivateGravityShift(GravityShiftDirection direction, float durationSeconds = 5f)
    {
        if (direction == GravityShiftDirection.Normal)
        {
            RestoreNormalGravityImmediate();
            return;
        }

        activeDirection = direction;
        shiftTotalSeconds = Mathf.Max(1f, durationSeconds);
        shiftRemainingSeconds = shiftTotalSeconds;

        switch (direction)
        {
            case GravityShiftDirection.Left:
                Physics2D.gravity = new Vector2(-sideTiltX, sideTiltY);
                SetForceFieldCeilingActive(false);
                break;
            case GravityShiftDirection.Right:
                Physics2D.gravity = new Vector2(sideTiltX, sideTiltY);
                SetForceFieldCeilingActive(false);
                break;
            case GravityShiftDirection.Up:
                Physics2D.gravity = new Vector2(0f, upwardGravityY);
                SetForceFieldCeilingActive(true);
                break;
            case GravityShiftDirection.Down:
                Physics2D.gravity = new Vector2(0f, heavyDownGravityY);
                SetForceFieldCeilingActive(false);
                break;
        }

        WakeAllBalls();
        GameEvents.OnGravityShiftUpdated?.Invoke(activeDirection, shiftRemainingSeconds, shiftTotalSeconds);
    }

    private void Update()
    {
        if (activeDirection == GravityShiftDirection.Normal) return;

        if (GameManager.HasInstance && GameManager.Instance.CurrentState != GameState.InGame)
        {
            return;
        }

        shiftRemainingSeconds -= Time.deltaTime;
        if (shiftRemainingSeconds <= 0f)
        {
            dangerGraceUntil = Time.time + dangerRecoveryGraceSeconds;
            RestoreNormalGravityImmediate();
            BlockRuntimeVisuals.SpawnFloatingTag("GRAVITY NORMAL", new Vector3(0f, 1.8f, 0f), new Color(0.55f, 0.92f, 1f), 4.2f);
            GameEvents.OnPlaySFX?.Invoke("GravityFlip");
        }
        else
        {
            if (forceFieldRenderer != null && forceFieldCeilingObj != null && forceFieldCeilingObj.activeSelf)
            {
                float alpha = 0.55f + 0.3f * Mathf.Sin(Time.time * 8f);
                forceFieldRenderer.color = new Color(0.32f, 0.88f, 1f, alpha);
            }
            GameEvents.OnGravityShiftUpdated?.Invoke(activeDirection, shiftRemainingSeconds, shiftTotalSeconds);
        }
    }

    private void RestoreNormalGravityImmediate()
    {
        bool wasShifted = activeDirection != GravityShiftDirection.Normal;
        activeDirection = GravityShiftDirection.Normal;
        shiftRemainingSeconds = 0f;
        Physics2D.gravity = DefaultGravity;
        SetForceFieldCeilingActive(false);

        if (wasShifted)
        {
            WakeAllBalls();
            GameEvents.OnGravityShiftUpdated?.Invoke(GravityShiftDirection.Normal, 0f, shiftTotalSeconds);
        }
    }

    private static void WakeAllBalls()
    {
        var balls = Ball.ActiveBalls;
        for (int i = 0; i < balls.Count; i++)
        {
            Ball b = balls[i];
            if (b != null && b.IsDropped && !b.IsMerging && b.Rigidbody != null)
            {
                b.Rigidbody.WakeUp();
            }
        }
    }

    private void SetForceFieldCeilingActive(bool active)
    {
        if (!active)
        {
            if (forceFieldCeilingObj != null && forceFieldCeilingObj.activeSelf)
            {
                forceFieldCeilingObj.SetActive(false);
            }
            return;
        }

        EnsureForceFieldCeiling();
        if (forceFieldCeilingObj == null) return;

        ContainerBoundary container = FindAnyObjectByType<ContainerBoundary>();
        GameplayController gc = GameplayController.HasInstance ? GameplayController.Instance : null;
        LevelDataSO lvl = gc != null ? gc.ActiveLevelData : null;

        float width = container != null ? container.ContainerWidth : (lvl != null ? lvl.containerWidth : 5.5f);
        float topWallY = container != null ? (container.FloorY + container.ContainerHeight) : 4.5f;
        float dropY = lvl != null ? lvl.dropHeight : 3.8f;
        float ceilingY = Mathf.Max(topWallY, dropY + 0.95f);

        forceFieldCeilingObj.transform.position = new Vector3(container != null ? container.transform.position.x : 0f, ceilingY, 0f);
        forceFieldCeilingObj.transform.localScale = new Vector3(width + 0.5f, 0.22f, 1f);
        forceFieldCeilingObj.SetActive(true);
    }

    private void EnsureForceFieldCeiling()
    {
        if (forceFieldCeilingObj != null) return;

        forceFieldCeilingObj = new GameObject("ForceFieldCeiling");
        forceFieldCeilingObj.transform.SetParent(transform, false);

        forceFieldCollider = forceFieldCeilingObj.AddComponent<BoxCollider2D>();
        forceFieldCollider.size = Vector2.one;

        forceFieldRenderer = forceFieldCeilingObj.AddComponent<SpriteRenderer>();
        forceFieldRenderer.sprite = BlockRuntimeVisuals.GetChipSprite();
        forceFieldRenderer.color = new Color(0.32f, 0.88f, 1f, 0.72f);
        forceFieldRenderer.sortingOrder = 18;

        forceFieldCeilingObj.SetActive(false);
    }
}
