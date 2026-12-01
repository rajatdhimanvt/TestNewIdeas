using System;
using UnityEngine;

public enum MissionEventType
{
    AchieveCombo = 0,
    DestroyBlock = 1,
    CraftBallTier = 2,
    MergeCount = 3,
    DropBalls = 4,
    UsePowerUp = 5,
    DefeatBoss = 6,
    EarnThreeStars = 7,
    CompleteRecipeLevel = 8
}

/// <summary>
/// Scalable ScriptableObject template defining one Mini Mission / Quest.
/// Designers can create new mission assets via Create -> BallMerge -> Mission Definition
/// without modifying any mission tracking code.
/// </summary>
[CreateAssetMenu(fileName = "Mission_", menuName = "BallMerge/Mission Definition")]
public class MissionDefinitionSO : ScriptableObject
{
    [Header("Identity")]
    public string missionId = "quest_default";
    public string title = "New Quest";
    [TextArea(1, 2)]
    public string description = "Complete the objective to earn coins.";
    public Color accentColor = new Color(0.24f, 0.72f, 1f, 1f);

    [Header("Rule & Filtering")]
    public MissionEventType eventType = MissionEventType.MergeCount;

    [Min(1)]
    public int targetCount = 1;

    [Tooltip("Numeric threshold (e.g. minimum combo count for AchieveCombo, minimum tier for CraftBallTier).")]
    public int intParam = 0;

    [Tooltip("Optional string filter (e.g. blockId/tag like 'ice_frozen', or power-up name like 'Rainbow').")]
    public string stringParam = string.Empty;

    [Tooltip("Optional Ball Kit ID filter (e.g. 'ocean_kit' or 'classic_kit'). Leave empty to allow any kit.")]
    public string optionalKitId = string.Empty;

    [Header("Reward")]
    [Min(10)]
    public int coinReward = 120;

    public int sortOrder = 0;

    public bool MatchesBlockFilter(DestructibleBlock block)
    {
        if (block == null) return false;
        if (string.IsNullOrEmpty(stringParam)) return true;

        string filter = stringParam.Trim().ToLowerInvariant();
        string blockId = block.Definition != null && !string.IsNullOrEmpty(block.Definition.blockId)
            ? block.Definition.blockId.ToLowerInvariant()
            : string.Empty;

        if (!string.IsNullOrEmpty(blockId) && blockId.Contains(filter)) return true;

        if (filter.Contains("ice") && block.BehaviorType == BlockBehaviorType.IceFrozen) return true;
        if (filter.Contains("boss") && block.BehaviorType == BlockBehaviorType.BossMonster) return true;
        if (filter.Contains("bomb") && block.BehaviorType == BlockBehaviorType.ExplosiveBomb) return true;
        if (filter.Contains("bonus") && block.BehaviorType == BlockBehaviorType.BonusDrops) return true;
        if (filter.Contains("crate") && block.BehaviorType == BlockBehaviorType.Standard) return true;

        return false;
    }

    public bool MatchesKitFilter(string activeKitId)
    {
        if (string.IsNullOrEmpty(optionalKitId)) return true;
        if (string.IsNullOrEmpty(activeKitId)) return false;
        return string.Equals(optionalKitId.Trim(), activeKitId.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static MissionDefinitionSO CreateRuntime(
        string id,
        string questTitle,
        string questDesc,
        MissionEventType type,
        int target,
        int numParam,
        string strParam,
        string kitId,
        int reward,
        Color color,
        int order)
    {
        MissionDefinitionSO so = CreateInstance<MissionDefinitionSO>();
        so.name = $"Mission_{id}";
        so.missionId = id;
        so.title = questTitle;
        so.description = questDesc;
        so.eventType = type;
        so.targetCount = Mathf.Max(1, target);
        so.intParam = numParam;
        so.stringParam = strParam ?? string.Empty;
        so.optionalKitId = kitId ?? string.Empty;
        so.coinReward = Mathf.Max(10, reward);
        so.accentColor = color;
        so.sortOrder = order;
        return so;
    }
}
