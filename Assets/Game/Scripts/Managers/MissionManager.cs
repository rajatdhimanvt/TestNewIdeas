using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ActiveMissionSlot
{
    public int slotIndex;
    public string missionId;
    public int progress;
    public bool rewardClaimed;
    public MissionDefinitionSO definition;

    public bool IsValid => definition != null;
    public int Target => definition != null ? Mathf.Max(1, definition.targetCount) : 1;
    public bool IsCompleted => IsValid && progress >= Target;
    public bool IsClaimable => IsCompleted && !rewardClaimed;
    public float NormalizedProgress => IsValid ? Mathf.Clamp01((float)progress / Target) : 0f;
}

/// <summary>
/// Scalable Mini-Missions Manager maintaining 3 active persistent quests.
/// Listens to decoupled GameEvents and advances matching ScriptableObject MissionDefinitions.
/// Adding new quests requires only adding MissionDefinitionSO assets to Resources/BallMerge/Missions.
/// </summary>
public class MissionManager : Singleton<MissionManager>
{
    public const int ACTIVE_SLOT_COUNT = 3;

    private const string PREF_SLOT_ID = "Mission_Slot{0}_Id";
    private const string PREF_SLOT_PROG = "Mission_Slot{0}_Prog";
    private const string PREF_SLOT_CLAIMED = "Mission_Slot{0}_Claimed";
    private const string PREF_SLOT_ANNOUNCED = "Mission_Slot{0}_Announced";
    private const string PREF_ROTATION_CURSOR = "Mission_RotationCursor";

    private MissionDatabaseSO database;
    private readonly List<ActiveMissionSlot> activeSlots = new List<ActiveMissionSlot>(ACTIVE_SLOT_COUNT);
    private bool initialized = false;

    public IReadOnlyList<ActiveMissionSlot> ActiveSlots
    {
        get
        {
            EnsureInitialized();
            return activeSlots;
        }
    }

    public static MissionManager EnsureInstance()
    {
        if (HasInstance) return Instance;
        MissionManager existing = FindAnyObjectByType<MissionManager>();
        if (existing != null) return existing;

        GameObject go = new GameObject("MissionManager");
        return go.AddComponent<MissionManager>();
    }

    protected override void Awake()
    {
        base.Awake();
        if (DependencyManager.HasInstance)
        {
            DependencyManager.Instance.Register(this);
        }
        EnsureInitialized();
    }

    private void OnEnable()
    {
        GameEvents.OnComboAchieved += HandleComboAchieved;
        GameEvents.OnBlockDestroyed += HandleBlockDestroyed;
        GameEvents.OnBallCrafted += HandleBallCrafted;
        GameEvents.OnBallsMerged += HandleBallsMerged;
        GameEvents.OnBallDropped += HandleBallDropped;
        GameEvents.OnLevelCompleted += HandleLevelCompleted;
    }

    private void OnDisable()
    {
        GameEvents.OnComboAchieved -= HandleComboAchieved;
        GameEvents.OnBlockDestroyed -= HandleBlockDestroyed;
        GameEvents.OnBallCrafted -= HandleBallCrafted;
        GameEvents.OnBallsMerged -= HandleBallsMerged;
        GameEvents.OnBallDropped -= HandleBallDropped;
        GameEvents.OnLevelCompleted -= HandleLevelCompleted;
    }

    public void EnsureInitialized()
    {
        if (initialized && activeSlots.Count == ACTIVE_SLOT_COUNT) return;

        database = MissionDatabaseSO.LoadDefault();
        activeSlots.Clear();

        for (int i = 0; i < ACTIVE_SLOT_COUNT; i++)
        {
            string savedId = PlayerPrefs.GetString(string.Format(PREF_SLOT_ID, i), string.Empty);
            MissionDefinitionSO def = !string.IsNullOrEmpty(savedId) ? database.GetById(savedId) : null;

            if (def == null)
            {
                def = PickNextAvailableMissionDefinition(excludeCurrentSlots: true);
                if (def != null)
                {
                    PlayerPrefs.SetString(string.Format(PREF_SLOT_ID, i), def.missionId);
                    PlayerPrefs.SetInt(string.Format(PREF_SLOT_PROG, i), 0);
                    PlayerPrefs.SetInt(string.Format(PREF_SLOT_CLAIMED, i), 0);
                    PlayerPrefs.SetInt(string.Format(PREF_SLOT_ANNOUNCED, i), 0);
                }
            }

            ActiveMissionSlot slot = new ActiveMissionSlot
            {
                slotIndex = i,
                missionId = def != null ? def.missionId : string.Empty,
                definition = def,
                progress = PlayerPrefs.GetInt(string.Format(PREF_SLOT_PROG, i), 0),
                rewardClaimed = PlayerPrefs.GetInt(string.Format(PREF_SLOT_CLAIMED, i), 0) == 1
            };
            activeSlots.Add(slot);
        }

        PlayerPrefs.Save();
        initialized = true;
    }

    public int GetClaimableCount()
    {
        EnsureInitialized();
        int count = 0;
        for (int i = 0; i < activeSlots.Count; i++)
        {
            if (activeSlots[i].IsClaimable) count++;
        }
        return count;
    }

    public bool ClaimMission(int slotIndex)
    {
        EnsureInitialized();
        if (slotIndex < 0 || slotIndex >= activeSlots.Count) return false;

        ActiveMissionSlot slot = activeSlots[slotIndex];
        if (!slot.IsValid || !slot.IsClaimable) return false;

        int reward = slot.definition.coinReward;
        if (PlayerDataManager.HasInstance)
        {
            PlayerDataManager.Instance.AddCoins(reward);
        }

        GameEvents.OnPlaySFX?.Invoke("MissionDone");
        GameEvents.OnShowToast?.Invoke($"CLAIMED +{reward} COINS!");

        // Immediately rotate in a fresh mission so there are always 3 engaging quests
        MissionDefinitionSO nextDef = PickNextAvailableMissionDefinition(excludeCurrentSlots: true, exceptId: slot.missionId);
        if (nextDef != null)
        {
            slot.definition = nextDef;
            slot.missionId = nextDef.missionId;
            slot.progress = 0;
            slot.rewardClaimed = false;
            SaveSlot(slot, announced: false);
        }
        else
        {
            slot.rewardClaimed = true;
            SaveSlot(slot, announced: true);
        }

        GameEvents.OnMissionsChanged?.Invoke();
        return true;
    }

    public void ReportPowerUpUsed(string powerUpName)
    {
        EnsureInitialized();
        AdvanceMatchingSlots(MissionEventType.UsePowerUp, slot =>
            string.IsNullOrEmpty(slot.definition.stringParam) ||
            (!string.IsNullOrEmpty(powerUpName) && powerUpName.IndexOf(slot.definition.stringParam, StringComparison.OrdinalIgnoreCase) >= 0)
        );
    }

    public void ReportThreeStarsEarned()
    {
        EnsureInitialized();
        AdvanceMatchingSlots(MissionEventType.EarnThreeStars, _ => true);
    }

    public void ReportRecipeLevelCompleted()
    {
        EnsureInitialized();
        AdvanceMatchingSlots(MissionEventType.CompleteRecipeLevel, _ => true);
    }

    private void HandleComboAchieved(int comboCount, Vector3 _)
    {
        if (comboCount <= 1) return;
        EnsureInitialized();

        AdvanceMatchingSlots(MissionEventType.AchieveCombo, slot =>
        {
            int requiredCombo = Mathf.Max(2, slot.definition.intParam);
            return comboCount >= requiredCombo;
        });
    }

    private void HandleBlockDestroyed(DestructibleBlock block)
    {
        if (block == null) return;
        EnsureInitialized();

        if (block.BehaviorType == BlockBehaviorType.BossMonster)
        {
            AdvanceMatchingSlots(MissionEventType.DefeatBoss, _ => true);
        }

        AdvanceMatchingSlots(MissionEventType.DestroyBlock, slot => slot.definition.MatchesBlockFilter(block));
    }

    private void HandleBallCrafted(BallDataSO craftedBall)
    {
        if (craftedBall == null) return;
        EnsureInitialized();

        string activeKitId = GetActiveKitId();
        AdvanceMatchingSlots(MissionEventType.CraftBallTier, slot =>
        {
            int minTier = Mathf.Max(1, slot.definition.intParam);
            return craftedBall.tier >= minTier && slot.definition.MatchesKitFilter(activeKitId);
        });
    }

    private void HandleBallsMerged(Vector3 _, float __, int ___)
    {
        EnsureInitialized();
        AdvanceMatchingSlots(MissionEventType.MergeCount, _ => true);
    }

    private void HandleBallDropped()
    {
        EnsureInitialized();
        AdvanceMatchingSlots(MissionEventType.DropBalls, _ => true);
    }

    private void HandleLevelCompleted(int _, bool isSuccess)
    {
        if (!isSuccess) return;
        EnsureInitialized();

        if (GameplayController.HasInstance && GameplayController.Instance.ActiveLevelData != null &&
            GameplayController.Instance.ActiveLevelData.winCondition == LevelWinCondition.CraftRecipe)
        {
            ReportRecipeLevelCompleted();
        }
    }

    private void AdvanceMatchingSlots(MissionEventType eventType, Func<ActiveMissionSlot, bool> predicate, int delta = 1)
    {
        bool anyChanged = false;

        for (int i = 0; i < activeSlots.Count; i++)
        {
            ActiveMissionSlot slot = activeSlots[i];
            if (!slot.IsValid || slot.rewardClaimed || slot.IsCompleted) continue;
            if (slot.definition.eventType != eventType) continue;
            if (predicate != null && !predicate(slot)) continue;

            int before = slot.progress;
            slot.progress = Mathf.Min(slot.Target, slot.progress + delta);

            if (slot.progress != before)
            {
                anyChanged = true;
                bool justCompleted = slot.IsCompleted;
                bool alreadyAnnounced = PlayerPrefs.GetInt(string.Format(PREF_SLOT_ANNOUNCED, slot.slotIndex), 0) == 1;

                SaveSlot(slot, announced: alreadyAnnounced || justCompleted);

                if (justCompleted && !alreadyAnnounced)
                {
                    GameEvents.OnPlaySFX?.Invoke("MissionDone");
                    GameEvents.OnMissionCompleted?.Invoke(slot.definition.title);
                    GameEvents.OnShowToast?.Invoke($"QUEST DONE: {slot.definition.title.ToUpperInvariant()}!");
                }
            }
        }

        if (anyChanged)
        {
            PlayerPrefs.Save();
            GameEvents.OnMissionsChanged?.Invoke();
        }
    }

    private void SaveSlot(ActiveMissionSlot slot, bool announced)
    {
        PlayerPrefs.SetString(string.Format(PREF_SLOT_ID, slot.slotIndex), slot.missionId ?? string.Empty);
        PlayerPrefs.SetInt(string.Format(PREF_SLOT_PROG, slot.slotIndex), slot.progress);
        PlayerPrefs.SetInt(string.Format(PREF_SLOT_CLAIMED, slot.slotIndex), slot.rewardClaimed ? 1 : 0);
        PlayerPrefs.SetInt(string.Format(PREF_SLOT_ANNOUNCED, slot.slotIndex), announced ? 1 : 0);
    }

    private MissionDefinitionSO PickNextAvailableMissionDefinition(bool excludeCurrentSlots, string exceptId = null)
    {
        if (database == null || database.missions == null || database.missions.Count == 0) return null;

        int total = database.missions.Count;
        int cursor = PlayerPrefs.GetInt(PREF_ROTATION_CURSOR, 0);

        for (int offset = 0; offset < total; offset++)
        {
            int idx = (cursor + offset) % total;
            MissionDefinitionSO candidate = database.missions[idx];
            if (candidate == null) continue;
            if (!string.IsNullOrEmpty(exceptId) && string.Equals(candidate.missionId, exceptId, StringComparison.OrdinalIgnoreCase)) continue;

            if (excludeCurrentSlots)
            {
                bool alreadyActive = false;
                for (int s = 0; s < activeSlots.Count; s++)
                {
                    if (activeSlots[s] != null && string.Equals(activeSlots[s].missionId, candidate.missionId, StringComparison.OrdinalIgnoreCase))
                    {
                        alreadyActive = true;
                        break;
                    }
                }
                if (alreadyActive) continue;
            }

            PlayerPrefs.SetInt(PREF_ROTATION_CURSOR, (idx + 1) % total);
            return candidate;
        }

        return database.missions[cursor % total];
    }

    private static string GetActiveKitId()
    {
        if (BallKitManager.HasInstance && BallKitManager.Instance.CurrentEquippedKit != null)
        {
            return BallKitManager.Instance.CurrentEquippedKit.kitId;
        }
        if (GameplayController.HasInstance && GameplayController.Instance.ActiveLevelData != null &&
            GameplayController.Instance.ActiveLevelData.defaultKit != null)
        {
            return GameplayController.Instance.ActiveLevelData.defaultKit.kitId;
        }
        return string.Empty;
    }
}
