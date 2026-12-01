using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Manages the 4 strategic player power-ups during gameplay:
/// 1. Swap: Swaps held ball and Next ball
/// 2. Rainbow / Wildcard: Turns held ball into a universal +1 tier upgrader
/// 3. Hammer / Pop: Tap any ball in the container to pop/destroy it
/// 4. Earthquake / Shake: Shakes the container & hops balls to trigger stuck merges
/// </summary>
public class PowerUpManager : Singleton<PowerUpManager>
{
    [Header("Booster Coin Costs")]
    [SerializeField] private int swapCost = 25;
    [SerializeField] private int rainbowCost = 60;
    [SerializeField] private int hammerCost = 45;
    [SerializeField] private int shakeCost = 35;

    [Header("Earthquake Tuning")]
    [SerializeField] private float shakeCooldownSeconds = 1.0f;

    private float lastShakeTime = -10f;
    private bool isHammerMode = false;
    private BallDropper cachedDropper;
    private Camera cachedCamera;

    public int SwapCost => swapCost;
    public int RainbowCost => rainbowCost;
    public int HammerCost => hammerCost;
    public int ShakeCost => shakeCost;
    public bool IsHammerMode => isHammerMode;

    protected override void Awake()
    {
        base.Awake();
        if (DependencyManager.HasInstance)
        {
            DependencyManager.Instance.Register(this);
        }
    }

    private void OnEnable()
    {
        GameEvents.OnGamePaused += HandleGamePaused;
    }

    private void OnDisable()
    {
        GameEvents.OnGamePaused -= HandleGamePaused;
    }

    private void HandleGamePaused(bool isPaused)
    {
        if (isPaused && isHammerMode)
        {
            CancelHammerMode();
        }
    }

    public void ResetState()
    {
        isHammerMode = false;
        lastShakeTime = -10f;
        BallDropper dropper = GetDropper();
        if (dropper != null)
        {
            dropper.SetHammerMode(false);
        }
        GameEvents.OnHammerModeChanged?.Invoke(false);
        GameEvents.OnPowerUpsStateChanged?.Invoke();
    }

    private BallDropper GetDropper()
    {
        if (cachedDropper == null) cachedDropper = FindAnyObjectByType<BallDropper>();
        return cachedDropper;
    }

    private Camera GetCamera()
    {
        if (cachedCamera == null) cachedCamera = Camera.main;
        return cachedCamera;
    }

    public bool CanAfford(int cost)
    {
        return !PlayerDataManager.HasInstance || PlayerDataManager.Instance.Coins >= cost;
    }

    public bool TryUseSwap()
    {
        if (!IsGameplayInteractive()) return false;

        BallDropper dropper = GetDropper();
        if (dropper == null) return false;

        if (!dropper.CanSwapCurrentAndNext(out string reason))
        {
            ShowFeedback(reason ?? "Cannot swap right now!");
            return false;
        }

        if (!TrySpendCoins(swapCost)) return false;

        if (dropper.SwapCurrentAndNextBall())
        {
            if (dropper.CurrentBall != null)
            {
                Vector3 baseScale = dropper.CurrentBall.transform.localScale;
                dropper.CurrentBall.transform.DOKill();
                dropper.CurrentBall.transform.DOPunchScale(baseScale * 0.22f, 0.22f, 6, 0.5f).SetLink(dropper.CurrentBall.gameObject);
            }
            GameEvents.OnPlaySFX?.Invoke("PowerUp");
            BlockRuntimeVisuals.SpawnFloatingTag("SWAPPED!", dropper.transform.position + Vector3.down * 0.55f, new Color(0.35f, 0.92f, 1f), 3.8f);
            MissionManager.EnsureInstance().ReportPowerUpUsed("Swap");
            return true;
        }

        return false;
    }

    public bool TryUseRainbow()
    {
        if (!IsGameplayInteractive()) return false;

        BallDropper dropper = GetDropper();
        if (dropper == null || !dropper.CanDrop || dropper.CurrentBall == null)
        {
            ShowFeedback("Wait for next ball!");
            return false;
        }

        if (isHammerMode)
        {
            CancelHammerMode();
        }

        if (dropper.CurrentBall.IsWildcard)
        {
            ShowFeedback("Rainbow ball is already active!");
            return false;
        }

        if (!TrySpendCoins(rainbowCost)) return false;

        if (dropper.ActivateWildcardOnHeldBall())
        {
            Vector3 baseScale = dropper.CurrentBall.transform.localScale;
            dropper.CurrentBall.transform.DOKill();
            dropper.CurrentBall.transform.DOPunchScale(baseScale * 0.26f, 0.26f, 6, 0.5f).SetLink(dropper.CurrentBall.gameObject);
            GameEvents.OnPlaySFX?.Invoke("Rainbow");
            BlockRuntimeVisuals.SpawnFloatingTag("RAINBOW BALL!", dropper.transform.position + Vector3.down * 0.6f, new Color(1f, 0.72f, 0.96f), 4.2f);
            MissionManager.EnsureInstance().ReportPowerUpUsed("Rainbow");
            return true;
        }

        return false;
    }

    public bool ToggleHammerMode()
    {
        if (!IsGameplayInteractive()) return false;

        if (isHammerMode)
        {
            CancelHammerMode();
            GameEvents.OnPlaySFX?.Invoke("Click");
            return false;
        }

        if (!HasAnyDroppedBalls())
        {
            ShowFeedback("No balls in container to pop!");
            return false;
        }

        if (!CanAfford(hammerCost))
        {
            ShowFeedback($"Need {hammerCost} Coins for Hammer!");
            return false;
        }

        isHammerMode = true;
        BallDropper dropper = GetDropper();
        if (dropper != null)
        {
            dropper.SetHammerMode(true);
        }

        GameEvents.OnPlaySFX?.Invoke("Click");
        GameEvents.OnHammerModeChanged?.Invoke(true);
        GameEvents.OnPowerUpsStateChanged?.Invoke();
        return true;
    }

    public void CancelHammerMode()
    {
        if (!isHammerMode) return;
        isHammerMode = false;
        BallDropper dropper = GetDropper();
        if (dropper != null)
        {
            dropper.SetHammerMode(false);
        }
        GameEvents.OnHammerModeChanged?.Invoke(false);
        GameEvents.OnPowerUpsStateChanged?.Invoke();
    }

    public bool TryUseEarthquake()
    {
        if (!IsGameplayInteractive()) return false;

        if (Time.time - lastShakeTime < shakeCooldownSeconds)
        {
            ShowFeedback("Shake cooling down...");
            return false;
        }

        if (!HasAnyDroppedBalls())
        {
            ShowFeedback("Drop some balls first!");
            return false;
        }

        if (isHammerMode)
        {
            CancelHammerMode();
        }

        if (!TrySpendCoins(shakeCost)) return false;

        lastShakeTime = Time.time;

        var balls = Ball.ActiveBalls;
        for (int i = 0; i < balls.Count; i++)
        {
            Ball b = balls[i];
            if (b == null || !b.IsDropped || b.IsMerging) continue;

            Vector2 impulse = new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(2.4f, 4.4f));
            b.TriggerEarthquakeImpulse(impulse);
        }

        CameraShake2D.TriggerShake(0.42f, 0.22f);
        GameEvents.OnPlaySFX?.Invoke("Earthquake");
        BlockRuntimeVisuals.SpawnShockwaveRing(new Vector3(0f, -1.5f, 0f), 2.8f, new Color(1f, 0.78f, 0.25f, 0.75f), 0.35f);
        BlockRuntimeVisuals.SpawnFloatingTag("EARTHQUAKE!", new Vector3(0f, 0.4f, 0f), new Color(1f, 0.78f, 0.25f), 4.6f);
        MissionManager.EnsureInstance().ReportPowerUpUsed("Shake");
        GameEvents.OnPowerUpsStateChanged?.Invoke();
        return true;
    }

    private void Update()
    {
        if (!isHammerMode) return;
        if (!IsGameplayInteractive())
        {
            CancelHammerMode();
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (IsPointerOverUI()) return;
            TrySmashBallAtPointer();
        }
    }

    private void TrySmashBallAtPointer()
    {
        Camera cam = GetCamera();
        if (cam == null) return;

        Vector3 worldPoint = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 point2D = new Vector2(worldPoint.x, worldPoint.y);

        Ball target = FindBestBallAtPoint(point2D);
        if (target == null)
        {
            ShowFeedback("Tap directly on a ball (or tap Hammer to cancel)");
            return;
        }

        if (!TrySpendCoins(hammerCost))
        {
            CancelHammerMode();
            return;
        }

        Vector3 popPos = target.GetWorldCenter();
        Color popCol = target.Data != null ? target.Data.ballColor : new Color(1f, 0.45f, 0.25f);
        float radius = target.Data != null ? target.Data.radius : 0.45f;

        target.MarkAsMerging();
        Destroy(target.gameObject);

        BlockRuntimeVisuals.SpawnDebrisBurst(popPos, popCol, count: 18, speed: 4.2f, scale: 0.14f);
        BlockRuntimeVisuals.SpawnShockwaveRing(popPos, Mathf.Max(0.75f, radius * 1.9f), new Color(1f, 0.42f, 0.22f, 0.88f), 0.26f);
        BlockRuntimeVisuals.SpawnFloatingTag("SMASH!", popPos + Vector3.up * 0.3f, new Color(1f, 0.42f, 0.25f), 4.4f);
        CameraShake2D.TriggerShake(0.14f, 0.16f);
        GameEvents.OnPlaySFX?.Invoke("Hammer");
        MissionManager.EnsureInstance().ReportPowerUpUsed("Hammer");

        CancelHammerMode();
    }

    private static Ball FindBestBallAtPoint(Vector2 point2D)
    {
        Ball best = null;
        float bestDist = float.MaxValue;

        var balls = Ball.ActiveBalls;
        for (int i = 0; i < balls.Count; i++)
        {
            Ball b = balls[i];
            if (b == null || !b.IsDropped || b.IsMerging) continue;

            float radius = b.Data != null ? b.Data.radius : 0.4f;
            float dist = Vector2.Distance(point2D, b.GetWorldCenter());
            if (dist <= radius + 0.22f && dist < bestDist)
            {
                bestDist = dist;
                best = b;
            }
        }

        if (best != null) return best;

        Collider2D hit = Physics2D.OverlapPoint(point2D);
        if (hit != null)
        {
            Ball colBall = hit.GetComponentInParent<Ball>();
            if (colBall != null && colBall.IsDropped && !colBall.IsMerging)
            {
                return colBall;
            }
        }

        return null;
    }

    private static bool HasAnyDroppedBalls()
    {
        var balls = Ball.ActiveBalls;
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] != null && balls[i].IsDropped && !balls[i].IsMerging)
            {
                return true;
            }
        }
        return false;
    }

    private bool TrySpendCoins(int cost)
    {
        if (!PlayerDataManager.HasInstance) return true;
        if (PlayerDataManager.Instance.DeductCoins(cost))
        {
            GameEvents.OnPowerUpsStateChanged?.Invoke();
            return true;
        }
        ShowFeedback($"Need {cost} Coins!");
        return false;
    }

    private static bool IsGameplayInteractive()
    {
        if (GameManager.HasInstance && GameManager.Instance.CurrentState != GameState.InGame) return false;
        if (GameplayController.HasInstance && (!GameplayController.Instance.IsSessionActive || GameplayController.Instance.LevelCompleted)) return false;
        return true;
    }

    private static bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;
        if (EventSystem.current.IsPointerOverGameObject()) return true;
        if (Input.touchCount > 0 && EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)) return true;
        return false;
    }

    private static void ShowFeedback(string msg)
    {
        if (string.IsNullOrEmpty(msg)) return;
        GameEvents.OnShowToast?.Invoke(msg);
        BlockRuntimeVisuals.SpawnFloatingTag(msg, new Vector3(0f, -2.5f, 0f), new Color(1f, 0.78f, 0.3f), 3.2f);
    }
}
