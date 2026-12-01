using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DailyLeaderboardEntry
{
    public int rank;
    public string playerName;
    public int score;
    public bool isPlayer;
}

/// <summary>
/// Manages the Daily Seeded Challenge mode:
/// - Deterministic UTC-day seed (yyyyMMdd) producing identical ball drop sequence and obstacle layout.
/// - Single daily attempt with fixed drop budget (25 drops) to post the highest score.
/// - Deterministic Daily Seed Leaderboard comparing player's run against global daily challengers.
/// </summary>
public class DailyChallengeManager : Singleton<DailyChallengeManager>
{
    public const int DAILY_MAX_DROPS = 25;

    private const string PREF_ATTEMPTED_DATE = "DailyChallenge_AttemptedDate";
    private const string PREF_TODAY_SCORE = "DailyChallenge_TodayScore";
    private const string PREF_TODAY_DROPS = "DailyChallenge_TodayDrops";
    private const string PREF_TOTAL_COMPLETED = "DailyChallenge_TotalCompleted";

    private static readonly string[] SEED_RIVAL_NAMES = new string[]
    {
        "Aarav_M", "RiyaCraft", "KabirPro", "ZoyaMerge", "DevSlime", "NehaStar",
        "VihanGG", "AnanyaX", "KaranAce", "MeeraPop", "IshaanPlay", "SanaOrbit",
        "RohanBlitz", "TanyaZen", "ArjunWave", "KavyaDrop", "SiddharthV", "TaraSpark"
    };

    private LevelDataSO cachedRuntimeDailyLevel;

    public bool CanAttemptToday => PlayerPrefs.GetString(PREF_ATTEMPTED_DATE, string.Empty) != GetTodaysDateKey();
    public bool HasAttemptedToday => !CanAttemptToday;
    public int TotalDailyAttemptsCompleted => PlayerPrefs.GetInt(PREF_TOTAL_COMPLETED, 0);

    public static DailyChallengeManager EnsureInstance()
    {
        if (HasInstance) return Instance;
        DailyChallengeManager existing = FindAnyObjectByType<DailyChallengeManager>();
        if (existing != null) return existing;

        GameObject go = new GameObject("DailyChallengeManager");
        return go.AddComponent<DailyChallengeManager>();
    }

    protected override void Awake()
    {
        base.Awake();
        if (DependencyManager.HasInstance)
        {
            DependencyManager.Instance.Register(this);
        }
    }

    public string GetTodaysDateKey()
    {
        return DateTime.UtcNow.ToString("yyyyMMdd");
    }

    public string GetTodaysDisplayDate()
    {
        return DateTime.UtcNow.ToString("dd MMM yyyy") + " (UTC)";
    }

    public int GetTodaysSeed()
    {
        string key = GetTodaysDateKey();
        if (int.TryParse(key, out int parsed))
        {
            return parsed;
        }
        return 20261201;
    }

    public int GetTodaysBestScore()
    {
        if (CanAttemptToday) return 0;
        return PlayerPrefs.GetInt(PREF_TODAY_SCORE, 0);
    }

    public int GetTodaysDropsUsed()
    {
        if (CanAttemptToday) return 0;
        return PlayerPrefs.GetInt(PREF_TODAY_DROPS, 0);
    }

    public string GetTimeUntilNextChallengeFormatted()
    {
        DateTime now = DateTime.UtcNow;
        DateTime nextUtcDay = now.Date.AddDays(1);
        TimeSpan rem = nextUtcDay - now;
        if (rem.TotalSeconds < 0) rem = TimeSpan.Zero;
        return $"{rem.Hours:D2}h {rem.Minutes:D2}m {rem.Seconds:D2}s";
    }

    /// <summary>
    /// Builds a fresh deterministic LevelDataSO for today's UTC seed.
    /// Every player on the same day receives the exact same drop sequence & block setup.
    /// </summary>
    public LevelDataSO BuildTodaysLevelData(LevelDataSO template = null)
    {
        if (template == null)
        {
            LevelDatabaseSO db = LevelDatabaseSO.LoadDefault();
            if (db != null)
            {
                template = db.GetLevel(1);
            }
        }

        if (cachedRuntimeDailyLevel == null)
        {
            cachedRuntimeDailyLevel = ScriptableObject.CreateInstance<LevelDataSO>();
        }

        int seed = GetTodaysSeed();
        cachedRuntimeDailyLevel.name = $"DailyChallenge_{GetTodaysDateKey()}";
        cachedRuntimeDailyLevel.gameMode = GameMode.Level;
        cachedRuntimeDailyLevel.levelNumber = 0;
        cachedRuntimeDailyLevel.winCondition = LevelWinCondition.DailyScoreAttack;
        cachedRuntimeDailyLevel.targetScore = 350;
        cachedRuntimeDailyLevel.maxDrops = DAILY_MAX_DROPS;
        cachedRuntimeDailyLevel.isDailyChallenge = true;
        cachedRuntimeDailyLevel.dailyChallengeSeed = seed;
        cachedRuntimeDailyLevel.levelName = $"Daily Seed #{seed}";

        cachedRuntimeDailyLevel.dropCooldown = template != null ? template.dropCooldown : 0.45f;
        cachedRuntimeDailyLevel.dropHeight = template != null ? template.dropHeight : 3.8f;
        cachedRuntimeDailyLevel.containerWidth = template != null ? template.containerWidth : 5.5f;
        cachedRuntimeDailyLevel.containerHeight = template != null ? template.containerHeight : 8.5f;
        cachedRuntimeDailyLevel.wallThickness = template != null ? template.wallThickness : 0.5f;
        cachedRuntimeDailyLevel.dangerLineY = template != null ? template.dangerLineY : 2.5f;
        cachedRuntimeDailyLevel.dangerTimeLimit = template != null ? template.dangerTimeLimit : 3.0f;

        cachedRuntimeDailyLevel.defaultKit = template != null ? template.defaultKit : null;
        cachedRuntimeDailyLevel.allTiers = template != null && template.allTiers != null
            ? new List<BallDataSO>(template.allTiers)
            : new List<BallDataSO>();
        cachedRuntimeDailyLevel.droppableTiers = template != null && template.droppableTiers != null
            ? new List<BallDataSO>(template.droppableTiers)
            : new List<BallDataSO>();
        cachedRuntimeDailyLevel.recipeGoals = new List<BallRecipeRequirement>();

        cachedRuntimeDailyLevel.mergeBlastRadius = 1.25f;
        cachedRuntimeDailyLevel.mergeBaseDamage = 1;
        cachedRuntimeDailyLevel.scaleDamageWithTier = true;

        cachedRuntimeDailyLevel.blocks = BuildDeterministicBlocksForSeed(seed);
        return cachedRuntimeDailyLevel;
    }

    private static List<LevelBlockPlacement> BuildDeterministicBlocksForSeed(int seed)
    {
        List<LevelBlockPlacement> list = new List<LevelBlockPlacement>();
        System.Random rng = new System.Random(seed ^ 0x4C11DB7);
        BlockLibrarySO lib = BlockLibrarySO.LoadDefault();

        string[] poolIds = new string[]
        {
            "crate_weak",
            "crate_normal",
            "ice_frozen",
            "bomb_barrel",
            "bonus_drop_crate",
            "bumper_pad"
        };

        // 7 deterministic slots arranged on symmetric tiers so drops remain tactical
        Vector2[] candidateSlots = new Vector2[]
        {
            new Vector2(-1.55f, -3.1f),
            new Vector2(0.00f, -3.1f),
            new Vector2(1.55f, -3.1f),
            new Vector2(-0.95f, -1.85f),
            new Vector2(0.95f, -1.85f),
            new Vector2(-1.75f, -0.75f),
            new Vector2(1.75f, -0.75f)
        };

        int slotCount = rng.Next(5, 8);
        bool placedSpecial = false;

        for (int i = 0; i < slotCount && i < candidateSlots.Length; i++)
        {
            string blockId;
            if (!placedSpecial && i == slotCount - 1)
            {
                blockId = rng.Next(0, 2) == 0 ? "bomb_barrel" : "bonus_drop_crate";
                placedSpecial = true;
            }
            else
            {
                blockId = poolIds[rng.Next(0, poolIds.Length)];
                if (blockId == "bomb_barrel" || blockId == "bonus_drop_crate")
                {
                    placedSpecial = true;
                }
            }

            BlockDefinitionSO def = lib != null ? lib.GetById(blockId) : null;
            float jitterX = ((float)rng.NextDouble() - 0.5f) * 0.24f;
            float jitterY = ((float)rng.NextDouble() - 0.5f) * 0.16f;

            LevelBlockPlacement placement = new LevelBlockPlacement
            {
                instanceGuid = $"daily_{seed}_{i}",
                blockId = blockId,
                blockDefinition = def,
                position = new Vector2(candidateSlots[i].x + jitterX, candidateSlots[i].y + jitterY),
                size = blockId == "bumper_pad" ? new Vector2(0.82f, 0.45f) : new Vector2(0.82f, 0.82f),
                overrideRequiredToClear = true,
                requiredToClear = false
            };

            list.Add(placement);
        }

        return list;
    }

    public int RecordAttempt(int finalScore, int dropsUsed)
    {
        string dateKey = GetTodaysDateKey();
        int clampedScore = Mathf.Max(0, finalScore);
        int clampedDrops = Mathf.Max(0, dropsUsed);

        int previousScore = GetTodaysBestScore();
        bool isNewBest = CanAttemptToday || clampedScore > previousScore;
        int bestScore = Mathf.Max(previousScore, clampedScore);

        PlayerPrefs.SetString(PREF_ATTEMPTED_DATE, dateKey);
        PlayerPrefs.SetInt(PREF_TODAY_SCORE, bestScore);
        PlayerPrefs.SetInt(PREF_TODAY_DROPS, clampedDrops);
        PlayerPrefs.SetInt(PREF_TOTAL_COMPLETED, TotalDailyAttemptsCompleted + 1);
        PlayerPrefs.Save();

        int rank = GetPlayerRank();
        int coinReward = 40 + (rank <= 3 ? 60 : (rank <= 5 ? 35 : 15));
        if (PlayerDataManager.HasInstance)
        {
            PlayerDataManager.Instance.AddCoins(coinReward);
        }

        GameEvents.OnDailyChallengeCompleted?.Invoke(bestScore, isNewBest);
        return coinReward;
    }

    public int GetPlayerRank()
    {
        List<DailyLeaderboardEntry> board = GetTodaysLeaderboard();
        for (int i = 0; i < board.Count; i++)
        {
            if (board[i].isPlayer) return board[i].rank;
        }
        return board.Count + 1;
    }

    public List<DailyLeaderboardEntry> GetTodaysLeaderboard()
    {
        int seed = GetTodaysSeed();
        System.Random rng = new System.Random(seed ^ 0x1A2B3C4D);

        List<string> namePool = new List<string>(SEED_RIVAL_NAMES);
        // Shuffle pool deterministically for today's leaderboard rivals
        for (int i = namePool.Count - 1; i > 0; i--)
        {
            int swapIdx = rng.Next(0, i + 1);
            string tmp = namePool[i];
            namePool[i] = namePool[swapIdx];
            namePool[swapIdx] = tmp;
        }

        List<DailyLeaderboardEntry> entries = new List<DailyLeaderboardEntry>(10);
        int baseTop = 440 + rng.Next(0, 130);
        for (int i = 0; i < 9; i++)
        {
            int score = Mathf.Max(95, baseTop - (i * rng.Next(26, 48)) - rng.Next(0, 22));
            entries.Add(new DailyLeaderboardEntry
            {
                playerName = namePool[i],
                score = score,
                isPlayer = false
            });
        }

        if (HasAttemptedToday)
        {
            entries.Add(new DailyLeaderboardEntry
            {
                playerName = "YOU",
                score = GetTodaysBestScore(),
                isPlayer = true
            });
        }

        entries.Sort((a, b) =>
        {
            int cmp = b.score.CompareTo(a.score);
            if (cmp != 0) return cmp;
            return b.isPlayer.CompareTo(a.isPlayer);
        });

        for (int i = 0; i < entries.Count; i++)
        {
            entries[i].rank = i + 1;
        }

        return entries;
    }
}
