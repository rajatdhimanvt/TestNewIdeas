using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Spawns and manages all destructible blocks and static ledges for a level,
/// listens for ball merge events to apply proximity shockwave damage,
/// and tracks remaining clear targets.
/// </summary>
public class LevelBlockManager : Singleton<LevelBlockManager>
{
    private const float REFERENCE_FLOOR_Y = -4f;

    [Header("Configuration")]
    [SerializeField] private BlockLibrarySO blockLibrary;
    [SerializeField] private Transform blocksParent;

    [Header("Live Level State")]
    [SerializeField] private int totalRequiredBlocks = 0;
    [SerializeField] private int remainingRequiredBlocks = 0;

    private readonly List<DestructibleBlock> activeBlocks = new List<DestructibleBlock>();
    private LevelDataSO activeLevelData;

    public int TotalRequiredBlocks => totalRequiredBlocks;
    public int RemainingRequiredBlocks => remainingRequiredBlocks;
    public IReadOnlyList<DestructibleBlock> ActiveBlocks => activeBlocks;

    protected override void Awake()
    {
        base.Awake();
        if (DependencyManager.HasInstance)
        {
            DependencyManager.Instance.Register(this);
        }
        if (blockLibrary == null)
        {
            blockLibrary = BlockLibrarySO.LoadDefault();
        }
    }

    private void OnEnable()
    {
        GameEvents.OnBallsMerged += HandleBallsMerged;
    }

    private void OnDisable()
    {
        GameEvents.OnBallsMerged -= HandleBallsMerged;
    }

    public void LoadLevelBlocks(LevelDataSO levelData, ContainerBoundary container = null)
    {
        ClearLevelBlocks();
        activeLevelData = levelData;

        bool shouldSpawnAutoBoss = levelData != null &&
                                   levelData.levelNumber > 0 &&
                                   levelData.levelNumber % 5 == 0 &&
                                   !levelData.isDailyChallenge;

        bool hasPlacedBlocks = levelData != null && levelData.blocks != null && levelData.blocks.Count > 0;
        if (levelData == null || (!hasPlacedBlocks && !shouldSpawnAutoBoss))
        {
            totalRequiredBlocks = 0;
            remainingRequiredBlocks = 0;
            GameEvents.OnBlocksRemainingChanged?.Invoke(0, 0);
            return;
        }

        if (blockLibrary == null)
        {
            blockLibrary = BlockLibrarySO.LoadDefault();
        }

        Transform parentTransform = EnsureBlocksParent(container);
        Vector3 containerOrigin = container != null ? container.transform.position : Vector3.zero;
        float floorDeltaY = container != null ? (container.FloorY - REFERENCE_FLOOR_Y) : 0f;

        bool hasBossMonster = false;
        if (hasPlacedBlocks)
        {
            for (int i = 0; i < levelData.blocks.Count; i++)
            {
                LevelBlockPlacement placement = levelData.blocks[i];
                if (placement == null) continue;

                BlockDefinitionSO def = placement.ResolveDefinition(blockLibrary);
                Vector3 worldPos = containerOrigin + new Vector3(placement.position.x, placement.position.y + floorDeltaY, 0f);
                Quaternion rot = Quaternion.Euler(0f, 0f, placement.rotation);

                DestructibleBlock block = CreateBlockInstance(def, placement, worldPos, rot, parentTransform);
                if (block != null)
                {
                    block.Initialize(placement, def, levelData);
                    activeBlocks.Add(block);

                    if (block.BehaviorType == BlockBehaviorType.BossMonster)
                    {
                        hasBossMonster = true;
                    }

                    if (block.RequiredToClear)
                    {
                        totalRequiredBlocks++;
                    }
                }
            }
        }

        if (shouldSpawnAutoBoss && !hasBossMonster)
        {
            SpawnAutoBossMonster(levelData, containerOrigin, floorDeltaY, parentTransform);
        }

        remainingRequiredBlocks = totalRequiredBlocks;
        GameEvents.OnBlocksRemainingChanged?.Invoke(remainingRequiredBlocks, totalRequiredBlocks);
    }

    private void SpawnAutoBossMonster(LevelDataSO levelData, Vector3 containerOrigin, float floorDeltaY, Transform parentTransform)
    {
        BlockDefinitionSO bossDef = blockLibrary != null ? blockLibrary.GetById("boss_jelly_monster") : null;
        int bossTierScale = Mathf.Max(1, levelData.levelNumber / 5);
        int bossHP = 5 + bossTierScale * 3;

        if (bossDef == null)
        {
            bossDef = ScriptableObject.CreateInstance<BlockDefinitionSO>();
            bossDef.blockId = "boss_jelly_monster";
            bossDef.displayName = $"Jelly Boss Lv.{levelData.levelNumber}";
            bossDef.category = BlockCategory.Special;
            bossDef.behaviorType = BlockBehaviorType.BossMonster;
            bossDef.isDestructible = true;
            bossDef.requiredToClear = true;
            bossDef.defaultHP = bossHP;
            bossDef.bossMinMergeTierToDamage = 3;
            bossDef.bossFreezeIntervalDrops = 3;
            bossDef.scoreReward = 250 + bossTierScale * 100;
            bossDef.baseColor = new Color(0.76f, 0.24f, 0.92f, 1f);
            bossDef.accentColor = new Color(1f, 0.45f, 0.82f, 1f);
            bossDef.hitParticleColor = new Color(0.86f, 0.42f, 1f, 1f);
            bossDef.destroyParticleColor = new Color(1f, 0.72f, 0.25f, 1f);
            bossDef.hitSoundKey = "BossHit";
            bossDef.destroySoundKey = "BossDefeat";
            bossDef.showHPBadge = true;
        }

        Vector2 bossSize = new Vector2(1.45f, 1.35f);
        Vector2[] candidateSpots = new Vector2[]
        {
            new Vector2(0f, -2.55f),
            new Vector2(0f, -1.65f),
            new Vector2(-1.05f, -2.25f),
            new Vector2(1.05f, -2.25f),
            new Vector2(0f, -0.75f),
            new Vector2(0f, -3.1f)
        };

        Vector2 chosenContainerPos = candidateSpots[0];
        float bestClearance = float.NegativeInfinity;

        for (int c = 0; c < candidateSpots.Length; c++)
        {
            Vector3 candidateWorld = containerOrigin + new Vector3(candidateSpots[c].x, candidateSpots[c].y + floorDeltaY, 0f);
            float minClearance = float.PositiveInfinity;

            for (int b = 0; b < activeBlocks.Count; b++)
            {
                DestructibleBlock other = activeBlocks[b];
                if (other == null || other.IsDestroyed) continue;

                Bounds otherBounds = other.Collider != null
                    ? other.Collider.bounds
                    : new Bounds(other.transform.position, new Vector3(0.9f, 0.9f, 1f));

                float dx = Mathf.Abs(candidateWorld.x - otherBounds.center.x) - (bossSize.x * 0.5f + otherBounds.extents.x);
                float dy = Mathf.Abs(candidateWorld.y - otherBounds.center.y) - (bossSize.y * 0.5f + otherBounds.extents.y);
                float clearance = Mathf.Max(dx, dy);
                if (clearance < minClearance)
                {
                    minClearance = clearance;
                }
            }

            if (minClearance >= 0.12f)
            {
                chosenContainerPos = candidateSpots[c];
                break;
            }

            if (minClearance > bestClearance)
            {
                bestClearance = minClearance;
                chosenContainerPos = candidateSpots[c];
            }
        }

        LevelBlockPlacement placement = new LevelBlockPlacement
        {
            instanceGuid = $"auto_boss_{levelData.levelNumber}",
            blockId = "boss_jelly_monster",
            blockDefinition = bossDef,
            position = chosenContainerPos,
            size = bossSize,
            hpOverride = bossHP,
            overrideRequiredToClear = true,
            requiredToClear = true
        };

        Vector3 bossWorldPos = containerOrigin + new Vector3(chosenContainerPos.x, chosenContainerPos.y + floorDeltaY, 0f);
        DestructibleBlock bossBlock = CreateBlockInstance(bossDef, placement, bossWorldPos, Quaternion.identity, parentTransform);
        if (bossBlock != null)
        {
            bossBlock.Initialize(placement, bossDef, levelData);
            activeBlocks.Add(bossBlock);
            if (bossBlock.RequiredToClear)
            {
                totalRequiredBlocks++;
            }
        }
    }

    public void ClearLevelBlocks()
    {
        for (int i = 0; i < activeBlocks.Count; i++)
        {
            if (activeBlocks[i] != null)
            {
                DestroySafe(activeBlocks[i].gameObject);
            }
        }
        activeBlocks.Clear();

        if (blocksParent != null)
        {
            for (int i = blocksParent.childCount - 1; i >= 0; i--)
            {
                DestroySafe(blocksParent.GetChild(i).gameObject);
            }
        }

        totalRequiredBlocks = 0;
        remainingRequiredBlocks = 0;
        GameEvents.OnBossUpdated?.Invoke(string.Empty, 0, 0, 0);
        if (Application.isPlaying && ContainerEnvironmentController.HasInstance)
        {
            ContainerEnvironmentController.Instance.ResetEnvironment();
        }
    }

    private DestructibleBlock CreateBlockInstance(BlockDefinitionSO def, LevelBlockPlacement placement, Vector3 worldPos, Quaternion rot, Transform parent)
    {
        GameObject obj;
        if (def != null && def.customPrefab != null)
        {
            obj = Instantiate(def.customPrefab, worldPos, rot, parent);
        }
        else
        {
            string label = def != null ? def.displayName : (!string.IsNullOrEmpty(placement.blockId) ? placement.blockId : "Block");
            obj = new GameObject($"Block_{label}");
            obj.transform.SetParent(parent, false);
            obj.transform.position = worldPos;
            obj.transform.rotation = rot;
        }

        DestructibleBlock block = obj.GetComponent<DestructibleBlock>();
        if (block == null)
        {
            block = obj.AddComponent<DestructibleBlock>();
        }
        return block;
    }

    private Transform EnsureBlocksParent(ContainerBoundary container)
    {
        if (blocksParent != null) return blocksParent;

        string parentName = "[LevelBlocks]";
        GameObject existing = GameObject.Find(parentName);
        if (existing != null)
        {
            blocksParent = existing.transform;
            return blocksParent;
        }

        GameObject holder = new GameObject(parentName);
        if (container != null)
        {
            holder.transform.SetParent(container.transform, false);
        }
        else
        {
            holder.transform.SetParent(transform, false);
        }
        blocksParent = holder.transform;
        return blocksParent;
    }

    private void HandleBallsMerged(Vector3 midpoint, float mergedBallRadius, int mergedTier)
    {
        float baseRadius = activeLevelData != null && activeLevelData.mergeBlastRadius > 0.1f
            ? activeLevelData.mergeBlastRadius
            : 1.15f;
        float effectiveRadius = Mathf.Max(baseRadius, mergedBallRadius * 1.55f + 0.35f);

        // Thaw any Boss-frozen balls caught within the merge shockwave
        ThawFrozenBallsInRadius(midpoint, effectiveRadius);

        if (activeLevelData == null || activeBlocks.Count == 0) return;

        int damage = Mathf.Max(1, activeLevelData.mergeBaseDamage);
        if (activeLevelData.scaleDamageWithTier)
        {
            damage += mergedTier / 2;
        }

        // Visual shockwave ring showing merge blast reach
        BlockRuntimeVisuals.SpawnShockwaveRing(midpoint, effectiveRadius, new Color(1f, 0.85f, 0.25f, 0.78f), 0.28f);

        // Snapshot active blocks so chain explosions can safely modify activeBlocks
        List<DestructibleBlock> snapshot = new List<DestructibleBlock>(activeBlocks);
        for (int i = 0; i < snapshot.Count; i++)
        {
            DestructibleBlock block = snapshot[i];
            if (block != null && !block.IsDestroyed && block.CanTakeDamageFromMerge(midpoint, effectiveRadius, mergedTier))
            {
                block.TakeDamage(damage, midpoint);
            }
        }
    }

    private static void ThawFrozenBallsInRadius(Vector3 center, float shockwaveRadius)
    {
        bool thawedAny = false;
        for (int i = 0; i < Ball.ActiveBalls.Count; i++)
        {
            Ball ball = Ball.ActiveBalls[i];
            if (ball == null || !ball.IsFrozen || ball.IsMerging) continue;

            float ballRadius = ball.Data != null ? ball.Data.radius : 0.4f;
            if (Vector2.Distance(ball.transform.position, center) <= shockwaveRadius + ballRadius + 0.35f)
            {
                ball.SetFrozen(false);
                BlockRuntimeVisuals.SpawnDebrisBurst(ball.transform.position, new Color(0.62f, 0.94f, 1f), count: 8, speed: 2.6f, scale: 0.1f);
                BlockRuntimeVisuals.SpawnFloatingTag("THAWED!", ball.transform.position + Vector3.up * 0.38f, new Color(0.65f, 0.96f, 1f), 3.6f);
                thawedAny = true;
            }
        }

        if (thawedAny)
        {
            GameEvents.OnPlaySFX?.Invoke("IceCrack");
        }
    }

    public void TriggerBlockExplosion(Vector3 center, float radius, int damage, DestructibleBlock sourceBlock)
    {
        BlockRuntimeVisuals.SpawnShockwaveRing(center, radius, new Color(1f, 0.35f, 0.15f, 0.9f), 0.35f);

        List<DestructibleBlock> snapshot = new List<DestructibleBlock>(activeBlocks);
        for (int i = 0; i < snapshot.Count; i++)
        {
            DestructibleBlock block = snapshot[i];
            if (block == null || block == sourceBlock || block.IsDestroyed || !block.IsDestructible) continue;
            if (block.Collider == null) continue;

            Vector2 closest = block.Collider.ClosestPoint(center);
            if (Vector2.Distance(closest, center) <= radius)
            {
                block.TakeDamage(damage, center, isExplosion: true);
            }
        }
    }

    public void TriggerKeyUnlock(Vector3 keyWorldPos, int channel)
    {
        bool unlockedAny = false;
        List<DestructibleBlock> snapshot = new List<DestructibleBlock>(activeBlocks);
        for (int i = 0; i < snapshot.Count; i++)
        {
            DestructibleBlock block = snapshot[i];
            if (block == null || block.IsDestroyed || !block.IsLocked) continue;

            if (channel == 0 || block.LockChannel == 0 || block.LockChannel == channel)
            {
                unlockedAny = true;
                DestructibleBlock targetBlock = block;
                BlockRuntimeVisuals.SpawnFlyingKeyOrb(
                    keyWorldPos,
                    targetBlock.transform.position,
                    new Color(1f, 0.88f, 0.25f, 1f),
                    () =>
                    {
                        if (targetBlock != null && !targetBlock.IsDestroyed)
                        {
                            targetBlock.Unlock();
                        }
                    }
                );
            }
        }

        if (unlockedAny)
        {
            GameEvents.OnPlaySFX?.Invoke("KeyUnlock");
        }
    }

    public void TryTeleportBall(Ball ball, DestructibleBlock entryPortal)
    {
        if (ball == null || entryPortal == null) return;

        int channel = entryPortal.LockChannel;
        List<DestructibleBlock> matchingExits = new List<DestructibleBlock>();
        for (int i = 0; i < activeBlocks.Count; i++)
        {
            DestructibleBlock b = activeBlocks[i];
            if (b == null || b.IsDestroyed || b.BehaviorType != BlockBehaviorType.PortalExit) continue;
            if (channel == 0 || b.LockChannel == 0 || b.LockChannel == channel)
            {
                matchingExits.Add(b);
            }
        }

        if (matchingExits.Count == 0) return;

        DestructibleBlock exitPortal = matchingExits[Random.Range(0, matchingExits.Count)];
        ball.NotifyTeleported(0.45f);

        entryPortal.PlayPortalPulse(new Color(0.2f, 0.85f, 1f, 0.9f));
        BlockRuntimeVisuals.SpawnDebrisBurst(entryPortal.transform.position, new Color(0.2f, 0.85f, 1f), count: 8, speed: 2.5f, scale: 0.1f);

        Vector3 destPos = exitPortal.transform.position;
        ball.TeleportTo(destPos);

        float targetScale = ball.Data != null ? ball.GetTargetScale(ball.Data) : ball.transform.localScale.x;
        if (ball.IsSoftBodyRig)
        {
            ball.transform.localScale = Vector3.one * targetScale;
            ball.TriggerJellyPopImpulse(0.85f);
        }
        else
        {
            ball.transform.localScale = Vector3.one * (targetScale * 0.45f);
            ball.transform.DOScale(targetScale, 0.22f).SetEase(Ease.OutBack).SetLink(ball.gameObject);
        }

        exitPortal.PlayPortalPulse(new Color(1f, 0.45f, 0.92f, 0.9f));
        BlockRuntimeVisuals.SpawnDebrisBurst(destPos, new Color(1f, 0.45f, 0.92f), count: 10, speed: 3.0f, scale: 0.11f);
        GameEvents.OnPlaySFX?.Invoke("Teleport");
    }

    public void NotifyBlockDestroyed(DestructibleBlock block)
    {
        activeBlocks.Remove(block);

        if (block != null && block.RequiredToClear)
        {
            remainingRequiredBlocks = Mathf.Max(0, remainingRequiredBlocks - 1);
            GameEvents.OnBlocksRemainingChanged?.Invoke(remainingRequiredBlocks, totalRequiredBlocks);

            if (GameplayController.HasInstance)
            {
                GameplayController.Instance.NotifyBlockProgressChanged();
            }
        }
    }

    private static void DestroySafe(GameObject obj)
    {
        if (obj == null) return;
        if (Application.isPlaying)
        {
            Destroy(obj);
        }
        else
        {
            DestroyImmediate(obj);
        }
    }
}
