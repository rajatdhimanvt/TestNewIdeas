using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central registry of MissionDefinitionSO quests.
/// Loads from Resources/BallMerge/MissionDatabase and merges any missions placed in
/// Resources/BallMerge/Missions/, with built-in defaults if assets are not yet generated.
/// </summary>
[CreateAssetMenu(fileName = "MissionDatabase", menuName = "BallMerge/Mission Database")]
public class MissionDatabaseSO : ScriptableObject
{
    private const string RESOURCE_PATH = "BallMerge/MissionDatabase";
    private const string MISSIONS_FOLDER_PATH = "BallMerge/Missions";

    public List<MissionDefinitionSO> missions = new List<MissionDefinitionSO>();

    private static MissionDatabaseSO cachedDefault;

    public static MissionDatabaseSO LoadDefault()
    {
        if (cachedDefault == null)
        {
            cachedDefault = Resources.Load<MissionDatabaseSO>(RESOURCE_PATH);
        }

        if (cachedDefault == null)
        {
            cachedDefault = CreateInstance<MissionDatabaseSO>();
            cachedDefault.name = "RuntimeMissionDatabase";
            cachedDefault.EnsureBuiltInDefaults();
        }
        else if (cachedDefault.missions == null || cachedDefault.missions.Count == 0)
        {
            cachedDefault.EnsureBuiltInDefaults();
        }

        // Also auto-discover standalone MissionDefinitionSO assets placed in Resources/BallMerge/Missions/
        MissionDefinitionSO[] folderMissions = Resources.LoadAll<MissionDefinitionSO>(MISSIONS_FOLDER_PATH);
        if (folderMissions != null && folderMissions.Length > 0)
        {
            for (int i = 0; i < folderMissions.Length; i++)
            {
                MissionDefinitionSO m = folderMissions[i];
                if (m != null && cachedDefault.GetById(m.missionId) == null)
                {
                    cachedDefault.missions.Add(m);
                }
            }
        }

        cachedDefault.missions.Sort((a, b) =>
        {
            int oa = a != null ? a.sortOrder : 999;
            int ob = b != null ? b.sortOrder : 999;
            return oa.CompareTo(ob);
        });

        return cachedDefault;
    }

    public static void ClearCache()
    {
        cachedDefault = null;
    }

    public MissionDefinitionSO GetById(string missionId)
    {
        if (string.IsNullOrEmpty(missionId) || missions == null) return null;
        for (int i = 0; i < missions.Count; i++)
        {
            if (missions[i] != null && string.Equals(missions[i].missionId, missionId, System.StringComparison.OrdinalIgnoreCase))
            {
                return missions[i];
            }
        }
        return null;
    }

    public void EnsureBuiltInDefaults()
    {
        if (missions == null) missions = new List<MissionDefinitionSO>();
        if (missions.Count > 0) return;

        missions.AddRange(BuildDefaultDefinitions());
    }

    public static List<MissionDefinitionSO> BuildDefaultDefinitions()
    {
        return new List<MissionDefinitionSO>
        {
            MissionDefinitionSO.CreateRuntime(
                "combo_3x_drop",
                "Combo Striker",
                "Trigger a 3x combo in a single drop",
                MissionEventType.AchieveCombo,
                target: 1,
                numParam: 3,
                strParam: string.Empty,
                kitId: string.Empty,
                reward: 120,
                color: new Color(1f, 0.68f, 0.18f, 1f),
                order: 1),

            MissionDefinitionSO.CreateRuntime(
                "break_ice_3",
                "Ice Breaker",
                "Break 3 Ice blocks with merge shockwaves",
                MissionEventType.DestroyBlock,
                target: 3,
                numParam: 0,
                strParam: "ice_frozen",
                kitId: string.Empty,
                reward: 140,
                color: new Color(0.35f, 0.88f, 1f, 1f),
                order: 2),

            MissionDefinitionSO.CreateRuntime(
                "craft_whale_tier5",
                "Whale Crafter",
                "Craft a Tier-5 Giant / Whale ball",
                MissionEventType.CraftBallTier,
                target: 1,
                numParam: 5,
                strParam: string.Empty,
                kitId: string.Empty,
                reward: 180,
                color: new Color(0.45f, 0.92f, 0.45f, 1f),
                order: 3),

            MissionDefinitionSO.CreateRuntime(
                "merge_frenzy_15",
                "Merge Frenzy",
                "Complete 15 ball merges across any levels",
                MissionEventType.MergeCount,
                target: 15,
                numParam: 0,
                strParam: string.Empty,
                kitId: string.Empty,
                reward: 100,
                color: new Color(0.95f, 0.52f, 0.86f, 1f),
                order: 4),

            MissionDefinitionSO.CreateRuntime(
                "crate_smasher_10",
                "Block Buster",
                "Smash 10 obstacle blocks with merges",
                MissionEventType.DestroyBlock,
                target: 10,
                numParam: 0,
                strParam: string.Empty,
                kitId: string.Empty,
                reward: 130,
                color: new Color(1f, 0.55f, 0.25f, 1f),
                order: 5),

            MissionDefinitionSO.CreateRuntime(
                "boss_slayer_1",
                "Boss Slayer",
                "Defeat a Jelly Boss Monster in a Boss stage",
                MissionEventType.DefeatBoss,
                target: 1,
                numParam: 0,
                strParam: string.Empty,
                kitId: string.Empty,
                reward: 220,
                color: new Color(0.82f, 0.36f, 1f, 1f),
                order: 6),

            MissionDefinitionSO.CreateRuntime(
                "recipe_chef_1",
                "Master Chef",
                "Win a Craft Recipe challenge level",
                MissionEventType.CompleteRecipeLevel,
                target: 1,
                numParam: 0,
                strParam: string.Empty,
                kitId: string.Empty,
                reward: 160,
                color: new Color(0.32f, 0.96f, 0.62f, 1f),
                order: 7),

            MissionDefinitionSO.CreateRuntime(
                "three_star_pro",
                "Star Collector",
                "Earn 3 Stars by finishing a level efficiently",
                MissionEventType.EarnThreeStars,
                target: 1,
                numParam: 0,
                strParam: string.Empty,
                kitId: string.Empty,
                reward: 150,
                color: new Color(1f, 0.84f, 0.18f, 1f),
                order: 8),

            MissionDefinitionSO.CreateRuntime(
                "booster_tactician",
                "Power Tactician",
                "Activate any 2 Strategic Power-Ups",
                MissionEventType.UsePowerUp,
                target: 2,
                numParam: 0,
                strParam: string.Empty,
                kitId: string.Empty,
                reward: 110,
                color: new Color(0.38f, 0.78f, 1f, 1f),
                order: 9)
        };
    }
}
