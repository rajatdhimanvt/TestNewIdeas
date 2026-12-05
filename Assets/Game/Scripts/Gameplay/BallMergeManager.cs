using DG.Tweening;
using UnityEngine;

/// <summary>
/// Manages ball merge resolution, next tier spawning at collision midpoint,
/// pop animations, and score dispatching.
/// </summary>
public class BallMergeManager : Singleton<BallMergeManager>
{
    [Header("Level Configuration")]
    [SerializeField] private LevelDataSO currentLevelData;

    [Header("Ball Prefab")]
    [Tooltip("Optional prefab for Ball. If null, a Ball is created procedurally with all components.")]
    [SerializeField] private GameObject ballPrefab;

    [Header("Merge Feedback")]
    [SerializeField] private float mergeAnimationDuration = 0.12f;
    [SerializeField] private string mergeSoundKey = "Merge";
    [SerializeField] private float comboWindowSeconds = 1.35f;

    private static readonly float[] MusicalComboScale = { 1.0f, 1.122f, 1.260f, 1.335f, 1.498f, 1.682f, 1.888f, 2.0f };

    private int activeMergeCount = 0;
    private int mergeSessionToken = 0;
    private int currentComboCount = 0;
    private float lastMergeTime = -99f;

    public LevelDataSO CurrentLevelData => currentLevelData;
    public int ActiveMergeCount => activeMergeCount;
    public int CurrentComboCount => currentComboCount;

    public Sprite GetBallDisplaySprite()
    {
        if (ballPrefab == null) return null;
        SpriteRenderer sr = ballPrefab.GetComponent<SpriteRenderer>();
        if (sr == null) sr = ballPrefab.GetComponentInChildren<SpriteRenderer>();
        return sr != null ? sr.sprite : null;
    }

    protected override void Awake()
    {
        base.Awake();
#if UNITY_EDITOR
        if (ballPrefab == null)
        {
            ballPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefab/Slime ball Prefabs/Ball jelly.prefab");
        }
#endif
        if (DependencyManager.HasInstance)
        {
            DependencyManager.Instance.Register(this);
        }
    }

    public void SetLevelData(LevelDataSO levelData)
    {
        currentLevelData = levelData;
    }

    public void ResetMergeState()
    {
        mergeSessionToken++;
        activeMergeCount = 0;
        currentComboCount = 0;
        lastMergeTime = -99f;
    }

    /// <summary>
    /// Executes merge between two identical tier balls.
    /// Spawns the next tier ball at their midpoint with an animated pop.
    /// </summary>
    public void MergeBalls(Ball ballA, Ball ballB)
    {
        if (ballA == null || ballB == null) return;

        Vector3 midpoint = (ballA.GetWorldCenter() + ballB.GetWorldCenter()) * 0.5f;
        ExecuteMergePair(ballA, ballB, ballA.Data, midpoint, isWildcardUpgrade: false);
    }

    /// <summary>
    /// Merges a Rainbow/Wildcard ball with any target ball, upgrading the target ball +1 tier.
    /// </summary>
    public void MergeWildcardWithBall(Ball wildcardBall, Ball targetBall)
    {
        if (wildcardBall == null || targetBall == null) return;

        Vector3 midpoint = Vector3.Lerp(targetBall.GetWorldCenter(), wildcardBall.GetWorldCenter(), 0.25f);
        BallDataSO targetTier = targetBall.Data != null ? targetBall.Data : wildcardBall.Data;
        ExecuteMergePair(wildcardBall, targetBall, targetTier, midpoint, isWildcardUpgrade: true);
    }

    private void ExecuteMergePair(Ball ballA, Ball ballB, BallDataSO baseTier, Vector3 midpoint, bool isWildcardUpgrade)
    {
        int tokenAtStart = mergeSessionToken;
        bool handled = false;
        activeMergeCount++;

        // Animate balls shrinking into midpoint
        ballA.AnimateMergeInto(midpoint, mergeAnimationDuration);
        ballB.AnimateMergeInto(midpoint, mergeAnimationDuration)
            .OnComplete(() =>
            {
                if (handled) return;
                handled = true;
                activeMergeCount = Mathf.Max(0, activeMergeCount - 1);
                if (tokenAtStart != mergeSessionToken) return;

                if (ballA != null) Destroy(ballA.gameObject);
                if (ballB != null) Destroy(ballB.gameObject);
                SpawnMergedTierBall(baseTier, midpoint);
                if (isWildcardUpgrade)
                {
                    BlockRuntimeVisuals.SpawnFloatingTag("+1 UPGRADE!", midpoint + Vector3.up * 0.45f, new Color(1f, 0.88f, 0.25f), 4.6f);
                    BlockRuntimeVisuals.SpawnDebrisBurst(midpoint, new Color(1f, 0.55f, 0.95f), count: 16, speed: 3.8f, scale: 0.13f);
                }
            })
            .OnKill(() =>
            {
                if (!handled)
                {
                    handled = true;
                    activeMergeCount = Mathf.Max(0, activeMergeCount - 1);
                }
            });
    }

    private void SpawnMergedTierBall(BallDataSO currentTier, Vector3 spawnPosition)
    {
        if (currentLevelData == null)
        {
            Debug.LogWarning("[BallMergeManager] No LevelDataSO assigned! Cannot resolve next tier.");
            return;
        }

        if (Time.time - lastMergeTime <= comboWindowSeconds)
        {
            currentComboCount++;
        }
        else
        {
            currentComboCount = 1;
        }
        lastMergeTime = Time.time;

        float comboPitch = MusicalComboScale[Mathf.Clamp(currentComboCount - 1, 0, MusicalComboScale.Length - 1)];

        BallDataSO nextTier = currentLevelData.GetNextTier(currentTier);
        Color pulseColor = nextTier != null ? nextTier.ballColor : (currentTier != null ? currentTier.ballColor : new Color(0.42f, 0.92f, 1f));
        if (nextTier != null)
        {
            Ball newBall = InstantiateBall(nextTier, spawnPosition);
            newBall.Drop();

            // Smoothly bloom newly merged ball from small seed size to full tier size
            newBall.PlayMergeSpawnGrow(startFactor: 0.24f, duration: 0.28f);

            // Trigger score, recipe/mission craft, block merge-shockwave, & musical pitched audio events
            GameEvents.OnBallCrafted?.Invoke(nextTier);
            GameEvents.OnScoreAdded?.Invoke(nextTier.scoreValue);
            GameEvents.OnScoreAddedAtPosition?.Invoke(nextTier.scoreValue, spawnPosition);
            GameEvents.OnBallsMerged?.Invoke(spawnPosition, nextTier.radius, nextTier.tier);
            GameEvents.OnContainerAuroraPulse?.Invoke(spawnPosition, currentComboCount, pulseColor);
            GameEvents.OnPlaySFXPitched?.Invoke(mergeSoundKey, comboPitch);
        }
        else
        {
            // Max tier merged! Award jackpot score & blast nearby blocks
            int jackpotScore = currentTier != null ? currentTier.scoreValue * 2 : 100;
            float blastRadius = currentTier != null ? currentTier.radius * 1.25f : 1.5f;
            int tierVal = currentTier != null ? currentTier.tier + 1 : 6;

            Debug.Log("[BallMergeManager] Max tier merged!");
            GameEvents.OnScoreAdded?.Invoke(jackpotScore);
            GameEvents.OnScoreAddedAtPosition?.Invoke(jackpotScore, spawnPosition);
            GameEvents.OnBallsMerged?.Invoke(spawnPosition, blastRadius, tierVal);
            GameEvents.OnContainerAuroraPulse?.Invoke(spawnPosition, Mathf.Max(currentComboCount, 3), pulseColor);
            GameEvents.OnPlaySFXPitched?.Invoke(mergeSoundKey, comboPitch);
        }

        if (currentComboCount >= 2)
        {
            GameEvents.OnComboAchieved?.Invoke(currentComboCount, spawnPosition);
            if (!GameplayHUDPanel.HasActiveComboPopup)
            {
                string comboText = currentComboCount >= 4 ? $"MEGA x{currentComboCount}!" : $"COMBO x{currentComboCount}!";
                Color comboCol = currentComboCount >= 4 ? new Color(1f, 0.45f, 0.95f) : new Color(0.35f, 0.95f, 1f);
                BlockRuntimeVisuals.SpawnFloatingTag(comboText, spawnPosition + Vector3.up * 0.92f, comboCol, 4.8f);
            }
            CameraShake2D.TriggerShake(0.06f, 0.12f);
        }
    }

    /// <summary>
    /// Instantiates and initializes a Ball entity.
    /// </summary>
    public Ball InstantiateBall(BallDataSO data, Vector3 position)
    {
        GameObject obj;
        if (ballPrefab != null)
        {
            obj = Instantiate(ballPrefab, position, Quaternion.identity);
        }
        else
        {
            obj = new GameObject(data != null ? data.ballName : "Ball");
            obj.transform.position = position;
            obj.AddComponent<SpriteRenderer>();
            obj.AddComponent<CircleCollider2D>();
            obj.AddComponent<Rigidbody2D>();
            obj.AddComponent<Ball>();
        }

        Ball ballComponent = obj.GetComponent<Ball>();
        if (ballComponent == null)
        {
            ballComponent = obj.AddComponent<Ball>();
        }
        ballComponent.Initialize(data);
        return ballComponent;
    }

    /// <summary>
    /// Directly upgrades a single dropped ball +1 tier (used by Cosmic Cat Paw Assist).
    /// </summary>
    public bool UpgradeSingleBall(Ball targetBall)
    {
        if (targetBall == null || targetBall.IsMerging || !targetBall.IsDropped || targetBall.Data == null || currentLevelData == null)
        {
            return false;
        }

        BallDataSO nextTier = currentLevelData.GetNextTier(targetBall.Data);
        if (nextTier == null) return false;

        Vector3 pos = targetBall.GetWorldCenter();
        Destroy(targetBall.gameObject);

        Ball upgraded = InstantiateBall(nextTier, pos);
        upgraded.Drop();
        upgraded.PlayMergeSpawnGrow(startFactor: 0.35f, duration: 0.24f);

        BlockRuntimeVisuals.SpawnDebrisBurst(pos, new Color(0.45f, 0.94f, 1f), count: 14, speed: 3.4f, scale: 0.12f);
        BlockRuntimeVisuals.SpawnFloatingTag("+1 PAW!", pos + Vector3.up * 0.4f, new Color(1f, 0.86f, 0.30f), 4.4f);

        GameEvents.OnBallCrafted?.Invoke(nextTier);
        GameEvents.OnScoreAdded?.Invoke(nextTier.scoreValue);
        GameEvents.OnScoreAddedAtPosition?.Invoke(nextTier.scoreValue, pos);
        GameEvents.OnBallsMerged?.Invoke(pos, nextTier.radius, nextTier.tier);
        GameEvents.OnContainerAuroraPulse?.Invoke(pos, 2, nextTier.ballColor);
        return true;
    }
}
