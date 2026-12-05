using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Master controller for active Ball Merge gameplay session.
/// Coordinates LevelData, BallDropper, ContainerBoundary, LevelBlockManager, and win/loss rules.
/// </summary>
public class GameplayController : Singleton<GameplayController>
{
    [Header("Level Configuration")]
    [SerializeField] private LevelDataSO levelData;

    [Header("Component References")]
    [SerializeField] private BallDropper dropper;
    [SerializeField] private ContainerBoundary container;
    [SerializeField] private DangerLine dangerLine;
    [SerializeField] private LevelBlockManager blockManager;
    [SerializeField] private ThemeAnimatedBackground animatedBackground;

    [Header("Session State")]
    [SerializeField] private int currentScore = 0;
    [SerializeField] private int highScore = 0;
    [SerializeField] private bool isSessionActive = false;

    [Header("Game Mode & Drops State")]
    [SerializeField] private int remainingDrops = 0;
    [SerializeField] private int totalDropsUsed = 0;
    [SerializeField] private bool levelCompleted = false;

    private struct ReviveBallRecord
    {
        public BallDataSO data;
        public Vector3 position;
        public bool isFrozen;
        public bool isWildcard;
    }

    private Coroutine outOfMovesCoroutine;
    private LevelDataSO runtimeFallbackLevel;
    private readonly Dictionary<int, int> craftedTierCounts = new Dictionary<int, int>();
    private readonly Dictionary<int, int> reviveCraftedSnapshot = new Dictionary<int, int>();
    private readonly List<ReviveBallRecord> reviveBallsSnapshot = new List<ReviveBallRecord>();
    private bool dailyRecordedThisRun = false;
    private bool hasReviveSnapshot = false;
    private int revivesUsedThisRun = 0;
    private int reviveSavedScore = 0;
    private int reviveSavedDropsUsed = 0;

    [Header("Purr Fever & Cat Paw Assist")]
    [SerializeField] private int feverTriggerMerges = 15;
    [SerializeField] private float feverDurationSeconds = 10f;
    private int feverMeterUnits = 0;
    private bool isFeverActive = false;
    private float feverRemainingSec = 0f;
    private int lastComboForFever = 1;
    private static Sprite s_catPawSprite;

    public bool IsFeverActive => isFeverActive;
    public float FeverProgress01 => feverTriggerMerges > 0 ? Mathf.Clamp01(feverMeterUnits / (float)feverTriggerMerges) : 0f;

    public int CurrentScore => currentScore;
    public int HighScore => highScore;
    public bool IsSessionActive => isSessionActive;
    public int RemainingDrops => remainingDrops;
    public int TotalDropsUsed => totalDropsUsed;
    public bool LevelCompleted => levelCompleted;
    public LevelDataSO ActiveLevelData => levelData;
    public LevelBlockManager BlockManager => blockManager;
    public LevelRewardSummary LastRewardSummary { get; private set; }
    public bool LastRunWasDailyChallenge { get; private set; }
    public int LastDailyCoinsEarned { get; private set; }
    public bool CanReviveThisRun => hasReviveSnapshot && revivesUsedThisRun == 0 && !LastRunWasDailyChallenge && levelData != null;

    public int GetCraftedCount(int tier)
    {
        return craftedTierCounts.TryGetValue(tier, out int count) ? count : 0;
    }

    public bool IsRecipeComplete()
    {
        if (levelData == null || levelData.recipeGoals == null || levelData.recipeGoals.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < levelData.recipeGoals.Count; i++)
        {
            BallRecipeRequirement goal = levelData.recipeGoals[i];
            if (goal == null) continue;
            if (GetCraftedCount(goal.targetTier) < Mathf.Max(1, goal.requiredCount))
            {
                return false;
            }
        }
        return true;
    }

    protected override void Awake()
    {
        base.Awake();
        if (dropper == null) dropper = FindAnyObjectByType<BallDropper>();
        if (container == null) container = FindAnyObjectByType<ContainerBoundary>();
        if (dangerLine == null) dangerLine = FindAnyObjectByType<DangerLine>();
        EnsureGameplaySupportComponents();
    }

    private void Start()
    {
        highScore = PlayerPrefs.GetInt("BallMerge_HighScore", 0);
        if (levelData != null)
        {
            InitializeLevel(levelData);
        }

        if (GameManager.HasInstance && GameManager.Instance.CurrentState != GameState.InGame)
        {
            SetGameplayVisible(false);
        }
    }

    private void EnsureGameplaySupportComponents()
    {
        if (blockManager == null)
        {
            blockManager = FindAnyObjectByType<LevelBlockManager>();
            if (blockManager == null)
            {
                GameObject bmObj = new GameObject("LevelBlockManager");
                bmObj.transform.SetParent(transform, false);
                blockManager = bmObj.AddComponent<LevelBlockManager>();
            }
        }

        if (animatedBackground == null)
        {
            animatedBackground = FindAnyObjectByType<ThemeAnimatedBackground>();
            if (animatedBackground == null)
            {
                GameObject bgObj = new GameObject("ThemeAnimatedBackground");
                bgObj.transform.SetParent(transform, false);
                animatedBackground = bgObj.AddComponent<ThemeAnimatedBackground>();
            }
        }

        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.GetComponent<CameraShake2D>() == null)
        {
            mainCam.gameObject.AddComponent<CameraShake2D>();
        }

        if (!ContainerEnvironmentController.HasInstance && FindAnyObjectByType<ContainerEnvironmentController>() == null)
        {
            GameObject envObj = new GameObject("ContainerEnvironmentController");
            envObj.transform.SetParent(transform, false);
            envObj.AddComponent<ContainerEnvironmentController>();
        }

        if (!PowerUpManager.HasInstance && FindAnyObjectByType<PowerUpManager>() == null)
        {
            GameObject puObj = new GameObject("PowerUpManager");
            puObj.transform.SetParent(transform, false);
            puObj.AddComponent<PowerUpManager>();
        }

        HapticManager.EnsureInstance();
        DailyChallengeManager.EnsureInstance();
        MissionManager.EnsureInstance();
        AdsManager.EnsureInstance();
    }

    public void SetGameplayVisible(bool visible)
    {
        if (container != null)
        {
            if (container.gameObject != gameObject)
            {
                container.gameObject.SetActive(visible);
            }
            else
            {
                for (int i = 0; i < container.transform.childCount; i++)
                {
                    container.transform.GetChild(i).gameObject.SetActive(visible);
                }
            }
        }
        if (dangerLine != null) dangerLine.gameObject.SetActive(visible);
        if (dropper != null) dropper.gameObject.SetActive(visible);
        if (animatedBackground != null)
        {
            animatedBackground.gameObject.SetActive(visible);
            if (visible) animatedBackground.SyncWithCurrentTheme();
        }
    }

    public void InitializeLevel(LevelDataSO data)
    {
        levelData = data;
        EnsureGameplaySupportComponents();
        if (BallMergeManager.HasInstance)
        {
            BallMergeManager.Instance.SetLevelData(levelData);
        }

        if (container != null)
        {
            container.Setup(levelData);
        }

        if (dropper != null && dropper.gameObject.activeInHierarchy && isSessionActive)
        {
            dropper.Setup(levelData);
        }

        if (dangerLine != null)
        {
            dangerLine.Setup(levelData);
        }
    }

    private void OnEnable()
    {
        GameEvents.OnGameStateChanged += HandleGameStateChanged;
        GameEvents.OnGamePaused += HandleGamePaused;
        GameEvents.OnScoreAdded += HandleScoreAdded;
        GameEvents.OnBallDropped += HandleBallDropped;
        GameEvents.OnBonusDropsEarned += HandleBonusDropsEarned;
        GameEvents.OnBallCrafted += HandleBallCrafted;
        GameEvents.OnBallsMerged += HandleBallsMergedFever;
        GameEvents.OnComboAchieved += HandleComboAchievedFever;
    }

    private void OnDisable()
    {
        GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        GameEvents.OnGamePaused -= HandleGamePaused;
        GameEvents.OnScoreAdded -= HandleScoreAdded;
        GameEvents.OnBallDropped -= HandleBallDropped;
        GameEvents.OnBonusDropsEarned -= HandleBonusDropsEarned;
        GameEvents.OnBallCrafted -= HandleBallCrafted;
        GameEvents.OnBallsMerged -= HandleBallsMergedFever;
        GameEvents.OnComboAchieved -= HandleComboAchievedFever;
    }

    private void Update()
    {
        if (!isSessionActive || levelCompleted || !isFeverActive) return;

        feverRemainingSec -= Time.deltaTime;
        if (feverRemainingSec <= 0f)
        {
            EndCosmicFever();
        }
        else
        {
            GameEvents.OnFeverStateUpdated?.Invoke(1f, true, feverRemainingSec, feverDurationSeconds);
        }
    }

    private void HandleGameStateChanged(GameState newState, GameState oldState)
    {
        if (newState == GameState.InGame)
        {
            SetGameplayVisible(true);
            if (oldState != GameState.Paused)
            {
                StartSession();
            }
        }
        else if (newState == GameState.MainMenu || newState == GameState.Boot)
        {
            SetGameplayVisible(false);
            if (isSessionActive)
            {
                EndSession();
            }
        }
    }

    private void HandleGamePaused(bool isPaused)
    {
        if (dropper != null && isSessionActive)
        {
            dropper.SetInputActive(!isPaused);
        }
    }

    private void HandleBallDropped()
    {
        if (!isSessionActive) return;

        totalDropsUsed++;

        if (levelData != null && levelData.gameMode == GameMode.Level)
        {
            if (levelData.maxDrops > 0 && remainingDrops > 0)
            {
                remainingDrops--;
                GameEvents.OnRemainingDropsChanged?.Invoke(remainingDrops);
            }

            CheckLevelCompletionCriteria();
        }
    }

    private void HandleBonusDropsEarned(int bonusDrops)
    {
        if (!isSessionActive || bonusDrops <= 0) return;

        if (levelData != null && levelData.gameMode == GameMode.Level && levelData.maxDrops > 0)
        {
            remainingDrops += bonusDrops;
            GameEvents.OnRemainingDropsChanged?.Invoke(remainingDrops);

            if (outOfMovesCoroutine != null)
            {
                StopCoroutine(outOfMovesCoroutine);
                outOfMovesCoroutine = null;
            }
        }
    }

    private void HandleScoreAdded(int points)
    {
        int finalPoints = points;
        if (isFeverActive && points > 0)
        {
            finalPoints = points * 2;
            if (PlayerDataManager.HasInstance)
            {
                PlayerDataManager.Instance.AddCoins(2);
            }
        }
        AddScore(finalPoints);
    }

    private void HandleComboAchievedFever(int comboCount, Vector3 _)
    {
        lastComboForFever = comboCount;
    }

    private void HandleBallsMergedFever(Vector3 worldPos, float _, int __)
    {
        if (!isSessionActive || levelCompleted || isFeverActive) return;

        int gain = lastComboForFever >= 2 ? 2 : 1;
        lastComboForFever = 1;
        feverMeterUnits = Mathf.Min(feverTriggerMerges, feverMeterUnits + gain);
        GameEvents.OnFeverStateUpdated?.Invoke(FeverProgress01, false, 0f, feverDurationSeconds);

        if (feverMeterUnits >= feverTriggerMerges)
        {
            StartCosmicFeverAndCatPaw();
        }
    }

    private Coroutine catPawCoroutine;

    private void StartCosmicFeverAndCatPaw()
    {
        feverMeterUnits = 0;
        isFeverActive = true;
        feverRemainingSec = feverDurationSeconds;

        if (animatedBackground != null)
        {
            animatedBackground.SetFeverMode(true);
        }

        GameEvents.OnPlaySFX?.Invoke("FeverStart");
        GameEvents.OnFeverStateUpdated?.Invoke(1f, true, feverRemainingSec, feverDurationSeconds);
        if (catPawCoroutine != null) StopCoroutine(catPawCoroutine);
        catPawCoroutine = StartCoroutine(CatPawAssistRoutine());
    }

    private void EndCosmicFever()
    {
        isFeverActive = false;
        feverRemainingSec = 0f;
        feverMeterUnits = 0;
        if (animatedBackground != null)
        {
            animatedBackground.SetFeverMode(false);
        }
        GameEvents.OnFeverStateUpdated?.Invoke(0f, false, 0f, feverDurationSeconds);
    }

    private void ResetCosmicFeverState()
    {
        if (catPawCoroutine != null)
        {
            StopCoroutine(catPawCoroutine);
            catPawCoroutine = null;
        }
        isFeverActive = false;
        feverRemainingSec = 0f;
        feverMeterUnits = 0;
        lastComboForFever = 1;
        if (animatedBackground != null)
        {
            animatedBackground.SetFeverMode(false);
        }
        GameEvents.OnFeverStateUpdated?.Invoke(0f, false, 0f, feverDurationSeconds);
    }

    private IEnumerator CatPawAssistRoutine()
    {
        List<Ball> pickedBalls = new List<Ball>(2);
        if (BallMergeManager.HasInstance)
        {
            var allBalls = Ball.ActiveBalls;
            List<Ball> smallCandidates = new List<Ball>(8);
            for (int i = 0; i < allBalls.Count; i++)
            {
                Ball b = allBalls[i];
                if (b == null || !b.IsDropped || b.IsMerging || b.IsFrozen || b.Data == null) continue;
                if (b.Data.tier <= 2 && levelData != null && levelData.GetNextTier(b.Data) != null)
                {
                    smallCandidates.Add(b);
                }
            }

            int upgrades = Mathf.Min(2, smallCandidates.Count);
            for (int u = 0; u < upgrades; u++)
            {
                int pickIdx = UnityEngine.Random.Range(0, smallCandidates.Count);
                pickedBalls.Add(smallCandidates[pickIdx]);
                smallCandidates.RemoveAt(pickIdx);
            }
        }

        List<DestructibleBlock> pickedBlocks = new List<DestructibleBlock>(2);
        if (blockManager != null && blockManager.ActiveBlocks != null)
        {
            for (int i = blockManager.ActiveBlocks.Count - 1; i >= 0 && pickedBlocks.Count < 2; i--)
            {
                DestructibleBlock blk = blockManager.ActiveBlocks[i];
                if (blk == null || !blk.IsDestructible) continue;
                if (blk.BehaviorType == BlockBehaviorType.IceFrozen ||
                    blk.BehaviorType == BlockBehaviorType.Standard)
                {
                    pickedBlocks.Add(blk);
                }
            }
        }

        Vector3 swipeTarget = pickedBalls.Count > 0 && pickedBalls[0] != null
            ? pickedBalls[0].GetWorldCenter()
            : (pickedBlocks.Count > 0 && pickedBlocks[0] != null ? pickedBlocks[0].transform.position : Vector3.zero);

        bool hasAssistTarget = pickedBalls.Count > 0 || pickedBlocks.Count > 0;
        GameEvents.OnCatPawAssistTriggered?.Invoke(swipeTarget, hasAssistTarget ? "FEVER PAW! ★" : "PURR FEVER! ★");

        SpawnCosmicPawSwipeVisual(swipeTarget);
        yield return new WaitForSeconds(0.18f);
        if (!isSessionActive || levelCompleted) { catPawCoroutine = null; yield break; }

        GameEvents.OnPlaySFX?.Invoke("CatPaw");
        CameraShake2D.TriggerShake(0.08f, 0.14f);

        if (pickedBalls.Count > 0 && pickedBalls[0] != null && BallMergeManager.HasInstance)
        {
            BallMergeManager.Instance.UpgradeSingleBall(pickedBalls[0]);
        }
        if (pickedBlocks.Count > 0 && pickedBlocks[0] != null && !pickedBlocks[0].IsDestroyed)
        {
            pickedBlocks[0].TakeDamage(1, pickedBlocks[0].transform.position, isExplosion: false);
        }

        if (pickedBalls.Count > 1 || pickedBlocks.Count > 1)
        {
            yield return new WaitForSeconds(0.18f);
            if (!isSessionActive || levelCompleted) { catPawCoroutine = null; yield break; }

            if (pickedBalls.Count > 1 && pickedBalls[1] != null && BallMergeManager.HasInstance)
            {
                BallMergeManager.Instance.UpgradeSingleBall(pickedBalls[1]);
            }
            if (pickedBlocks.Count > 1 && pickedBlocks[1] != null && !pickedBlocks[1].IsDestroyed)
            {
                pickedBlocks[1].TakeDamage(1, pickedBlocks[1].transform.position, isExplosion: false);
            }
        }

        catPawCoroutine = null;
    }

    private void SpawnCosmicPawSwipeVisual(Vector3 targetPos)
    {
        GameObject pawObj = new GameObject("CosmicCatPawSwipe");
        float startX = targetPos.x >= 0f ? -3.8f : 3.8f;
        float endX = -startX;
        Vector3 startPos = new Vector3(startX, targetPos.y + 0.9f, -1f);
        Vector3 midPos = new Vector3(targetPos.x, targetPos.y, -1f);
        Vector3 endPos = new Vector3(endX, targetPos.y - 0.5f, -1f);

        pawObj.transform.position = startPos;
        pawObj.transform.localScale = Vector3.one * 0.75f;
        pawObj.transform.rotation = Quaternion.Euler(0f, 0f, startX < 0f ? -28f : 28f);

        SpriteRenderer sr = pawObj.AddComponent<SpriteRenderer>();
        sr.sprite = GetCatPawSprite();
        sr.sortingOrder = 25;
        sr.color = new Color(1f, 0.92f, 1f, 0f);

        Sequence seq = DOTween.Sequence();
        seq.Append(sr.DOFade(0.96f, 0.10f));
        seq.Join(pawObj.transform.DOMove(midPos, 0.22f).SetEase(Ease.OutQuad));
        seq.Join(pawObj.transform.DOScale(1.12f, 0.22f).SetEase(Ease.OutBack));
        seq.AppendCallback(() =>
        {
            BlockRuntimeVisuals.SpawnDebrisBurst(midPos, new Color(1f, 0.58f, 0.88f), count: 14, speed: 3.6f, scale: 0.13f);
        });
        seq.Append(pawObj.transform.DOMove(endPos, 0.24f).SetEase(Ease.InQuad));
        seq.Join(sr.DOFade(0f, 0.22f));
        seq.OnComplete(() => { if (pawObj != null) Destroy(pawObj); });
        seq.SetLink(pawObj);
    }

    private static Sprite GetCatPawSprite()
    {
        if (s_catPawSprite != null) return s_catPawSprite;
        const int sz = 128;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        Color furCol = new Color(1f, 0.88f, 0.76f, 1f);
        Color padCol = new Color(1f, 0.52f, 0.74f, 1f);
        Color glowCol = new Color(0.45f, 0.92f, 1f, 0.55f);

        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x + 0.5f) / sz * 2f - 1f;
                float ny = (y + 0.5f) / sz * 2f - 1f;

                float dPalm = Vector2.Distance(new Vector2(nx / 0.52f, (ny + 0.16f) / 0.44f), Vector2.zero) - 1f;
                float dToe1 = Vector2.Distance(new Vector2((nx + 0.44f) / 0.16f, (ny - 0.34f) / 0.18f), Vector2.zero) - 1f;
                float dToe2 = Vector2.Distance(new Vector2((nx + 0.16f) / 0.16f, (ny - 0.50f) / 0.19f), Vector2.zero) - 1f;
                float dToe3 = Vector2.Distance(new Vector2((nx - 0.16f) / 0.16f, (ny - 0.50f) / 0.19f), Vector2.zero) - 1f;
                float dToe4 = Vector2.Distance(new Vector2((nx - 0.44f) / 0.16f, (ny - 0.34f) / 0.18f), Vector2.zero) - 1f;
                float dArm = (ny < -0.15f && Mathf.Abs(nx) < 0.46f) ? (Mathf.Abs(nx) - 0.44f) : 1f;

                float dShape = Mathf.Min(Mathf.Min(dPalm, dArm), Mathf.Min(Mathf.Min(dToe1, dToe2), Mathf.Min(dToe3, dToe4)));
                float bodyFill = Mathf.Clamp01((-dShape) * 14f);
                float halo = dShape > 0f ? Mathf.Exp(-dShape * 7.5f) * 0.55f : 0f;

                float dMainPad = Vector2.Distance(new Vector2(nx / 0.25f, (ny + 0.18f) / 0.20f), Vector2.zero) - 1f;
                float dPadMin = Mathf.Min(dMainPad, Mathf.Min(Mathf.Min(dToe1 + 0.35f, dToe2 + 0.35f), Mathf.Min(dToe3 + 0.35f, dToe4 + 0.35f)));
                float padMask = Mathf.Clamp01((-dPadMin) * 14f) * bodyFill;

                Color c = Color.Lerp(glowCol, Color.Lerp(furCol, padCol, padMask), bodyFill);
                c.a = Mathf.Clamp01(Mathf.Max(bodyFill, halo));
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        s_catPawSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
        return s_catPawSprite;
    }

    public void NotifyBlockProgressChanged()
    {
        if (levelData != null && levelData.gameMode == GameMode.Level)
        {
            CheckLevelCompletionCriteria();
        }
    }

    private void HandleBallCrafted(BallDataSO craftedBall)
    {
        if (!isSessionActive || levelCompleted || craftedBall == null) return;

        int tier = craftedBall.tier;
        craftedTierCounts[tier] = GetCraftedCount(tier) + 1;

        if (levelData != null && levelData.gameMode == GameMode.Level && levelData.winCondition == LevelWinCondition.CraftRecipe)
        {
            GameEvents.OnRecipeProgressChanged?.Invoke();
            CheckLevelCompletionCriteria();
        }
    }

    private LevelDataSO GetOrCreateRuntimeFallbackLevel(LevelDataSO template)
    {
        if (runtimeFallbackLevel == null)
        {
            runtimeFallbackLevel = ScriptableObject.CreateInstance<LevelDataSO>();
            runtimeFallbackLevel.name = "RuntimeFallbackLevel";
        }

        if (template != null && template != runtimeFallbackLevel)
        {
            runtimeFallbackLevel.dropCooldown = template.dropCooldown;
            runtimeFallbackLevel.dropHeight = template.dropHeight;
            runtimeFallbackLevel.containerWidth = template.containerWidth;
            runtimeFallbackLevel.containerHeight = template.containerHeight;
            runtimeFallbackLevel.wallThickness = template.wallThickness;
            runtimeFallbackLevel.defaultKit = template.defaultKit;
            runtimeFallbackLevel.allTiers = template.allTiers != null ? new System.Collections.Generic.List<BallDataSO>(template.allTiers) : new System.Collections.Generic.List<BallDataSO>();
            runtimeFallbackLevel.droppableTiers = template.droppableTiers != null ? new System.Collections.Generic.List<BallDataSO>(template.droppableTiers) : new System.Collections.Generic.List<BallDataSO>();
            runtimeFallbackLevel.dangerLineY = template.dangerLineY;
            runtimeFallbackLevel.dangerTimeLimit = template.dangerTimeLimit;
        }

        return runtimeFallbackLevel;
    }

    public void StartLevelMode(int levelNum)
    {
        LevelDatabaseSO db = LevelDatabaseSO.LoadDefault();
        LevelDataSO dbLevel = db != null ? db.GetLevel(levelNum) : null;

        if (dbLevel != null)
        {
            levelData = dbLevel;
        }
        else
        {
            LevelDataSO fallback = GetOrCreateRuntimeFallbackLevel(levelData);
            fallback.gameMode = GameMode.Level;
            fallback.levelNumber = levelNum;
            fallback.levelName = $"Level {levelNum}";
            fallback.winCondition = LevelWinCondition.TargetScore;
            // Balanced for classic ball tier scores (2, 4, 8, 16, 32, 64) within drop budget
            fallback.targetScore = Mathf.Min(420, 80 + (levelNum * 15));
            fallback.maxDrops = Mathf.Max(22, 34 - (levelNum / 10));
            fallback.isDailyChallenge = false;
            fallback.dailyChallengeSeed = 0;
            fallback.recipeGoals?.Clear();
            fallback.blocks?.Clear();
            levelData = fallback;
        }

        InitializeLevel(levelData);
    }

    public void StartDailyChallenge()
    {
        DailyChallengeManager dailyMgr = DailyChallengeManager.EnsureInstance();
        levelData = dailyMgr.BuildTodaysLevelData(levelData);
        InitializeLevel(levelData);
    }

    public void StartEndlessMode()
    {
        LevelDataSO fallback = GetOrCreateRuntimeFallbackLevel(levelData);
        fallback.gameMode = GameMode.Endless;
        fallback.levelNumber = 0;
        fallback.maxDrops = 0;
        fallback.isDailyChallenge = false;
        fallback.dailyChallengeSeed = 0;
        fallback.recipeGoals?.Clear();
        fallback.blocks?.Clear();
        levelData = fallback;
        InitializeLevel(levelData);
    }

    public void AddScore(int points)
    {
        if (!isSessionActive) return;

        currentScore += points;
        GameEvents.OnScoreChanged?.Invoke(currentScore);

        if (PlayerDataManager.HasInstance)
        {
            PlayerDataManager.Instance.AddCoins(points);
        }

        if (currentScore > highScore)
        {
            highScore = currentScore;
            PlayerPrefs.SetInt("BallMerge_HighScore", highScore);
            PlayerPrefs.Save();
            GameEvents.OnHighScoreChanged?.Invoke(highScore);
        }

        if (levelData != null && levelData.gameMode == GameMode.Level)
        {
            CheckLevelCompletionCriteria();
        }
    }

    private void CheckLevelCompletionCriteria()
    {
        if (levelData == null || levelData.gameMode != GameMode.Level || levelCompleted || !isSessionActive) return;

        bool hasRequiredBlocks = blockManager != null && blockManager.TotalRequiredBlocks > 0;
        bool blocksCleared = hasRequiredBlocks && blockManager.RemainingRequiredBlocks <= 0;
        bool scoreReached = currentScore >= levelData.targetScore;

        bool isWin = false;
        switch (levelData.winCondition)
        {
            case LevelWinCondition.DestroyAllBlocks:
                isWin = hasRequiredBlocks ? blocksCleared : scoreReached;
                break;
            case LevelWinCondition.BlocksAndScore:
                isWin = (hasRequiredBlocks ? blocksCleared : true) && scoreReached;
                break;
            case LevelWinCondition.CraftRecipe:
                isWin = IsRecipeComplete();
                break;
            case LevelWinCondition.DailyScoreAttack:
                isWin = false; // Uses full drop budget for max score
                break;
            case LevelWinCondition.TargetScore:
            default:
                isWin = scoreReached;
                break;
        }

        if (isWin)
        {
            CompleteLevel();
            return;
        }

        // Check Lose Condition when limited drops run out (wait for final balls & merges to settle)
        if (levelData.maxDrops > 0 && remainingDrops <= 0 && outOfMovesCoroutine == null)
        {
            outOfMovesCoroutine = StartCoroutine(WaitAndCheckOutOfMovesRoutine());
        }
    }

    private void CompleteLevel()
    {
        levelCompleted = true;
        if (outOfMovesCoroutine != null)
        {
            StopCoroutine(outOfMovesCoroutine);
            outOfMovesCoroutine = null;
        }

        if (dropper != null)
        {
            dropper.SetInputActive(false);
        }

        if (dangerLine != null)
        {
            dangerLine.SetSessionActive(false);
        }

        if (ContainerEnvironmentController.HasInstance)
        {
            ContainerEnvironmentController.Instance.ResetEnvironment();
        }
        if (PowerUpManager.HasInstance)
        {
            PowerUpManager.Instance.ResetState();
        }
        ResetCosmicFeverState();

        Debug.Log($"[GameplayController] Level {levelData.levelNumber} COMPLETED! Score: {currentScore}, Drops Used: {totalDropsUsed}");

        int targetForStars = Mathf.Max(100, levelData.targetScore);
        LevelRewardSummary reward;
        if (PlayerDataManager.HasInstance)
        {
            reward = PlayerDataManager.Instance.SaveLevelCompletionWithBreakdown(
                levelData.levelNumber,
                currentScore,
                remainingDrops,
                levelData.maxDrops,
                targetForStars
            );
        }
        else
        {
            int unused = levelData.maxDrops > 0 ? Mathf.Max(0, remainingDrops) : 0;
            int baseCoins = 50 + (levelData.levelNumber * 10) + 45;
            reward = new LevelRewardSummary
            {
                levelNumber = levelData.levelNumber,
                stars = 3,
                baseLevelCoins = baseCoins,
                unusedDrops = unused,
                unusedDropsBonusCoins = unused * 20,
                totalCoinsEarned = baseCoins + (unused * 20),
                hasUnclaimedMilestoneChest = levelData.levelNumber > 0 && (levelData.levelNumber % 5) == 0
            };
        }

        LastRewardSummary = reward;
        if (reward.stars >= 3)
        {
            MissionManager.EnsureInstance().ReportThreeStarsEarned();
        }

        if (UIManager.HasInstance)
        {
            LevelWinPanel winPanel = UIManager.Instance.GetPanel<LevelWinPanel>();
            if (winPanel != null)
            {
                winPanel.SetupLevelWin(levelData.levelNumber, currentScore, totalDropsUsed, reward.stars);
                UIManager.Instance.ShowPanel<LevelWinPanel>(false);
            }
        }

        GameEvents.OnLevelCompleted?.Invoke(levelData.levelNumber, true);
        GameEvents.OnPlaySFX?.Invoke("LevelWin");
    }

    private IEnumerator WaitAndCheckOutOfMovesRoutine()
    {
        float initialWait = levelData != null ? Mathf.Max(0.55f, levelData.dropCooldown + 0.35f) : 0.85f;
        yield return new WaitForSeconds(initialWait);

        float settleTimer = 0f;
        const float maxSettleWait = 3.5f;

        while (settleTimer < maxSettleWait)
        {
            if (!isSessionActive || levelCompleted || remainingDrops > 0)
            {
                outOfMovesCoroutine = null;
                yield break;
            }

            bool mergesActive = BallMergeManager.HasInstance && BallMergeManager.Instance.ActiveMergeCount > 0;
            bool ballsMoving = false;
            if (!mergesActive)
            {
                Ball[] balls = FindObjectsByType<Ball>(FindObjectsSortMode.None);
                for (int i = 0; i < balls.Length; i++)
                {
                    if (balls[i] != null && balls[i].IsDropped && balls[i].Rigidbody != null)
                    {
                        if (balls[i].Rigidbody.linearVelocity.sqrMagnitude > 0.09f)
                        {
                            ballsMoving = true;
                            break;
                        }
                    }
                }
            }

            if (!mergesActive && !ballsMoving)
            {
                break;
            }

            settleTimer += 0.15f;
            yield return new WaitForSeconds(0.15f);
        }

        outOfMovesCoroutine = null;

        if (!isSessionActive || levelCompleted || remainingDrops > 0) yield break;

        if (levelData != null && levelData.isDailyChallenge)
        {
            FinalizeDailyChallengeRun();
            Debug.Log($"[GameplayController] Daily Challenge FINISHED! Score: {currentScore}");
            GameEvents.OnPlaySFX?.Invoke("LevelWin");
            TriggerGameOver();
            yield break;
        }

        Debug.Log($"[GameplayController] Level {levelData.levelNumber} FAILED! Out of drops ({levelData.maxDrops}).");
        GameEvents.OnLevelCompleted?.Invoke(levelData.levelNumber, false);
        GameEvents.OnPlaySFX?.Invoke("LevelLose");
        TriggerGameOver();
    }

    private void FinalizeDailyChallengeRun()
    {
        if (dailyRecordedThisRun) return;
        dailyRecordedThisRun = true;
        LastRunWasDailyChallenge = true;
        LastDailyCoinsEarned = DailyChallengeManager.EnsureInstance().RecordAttempt(currentScore, totalDropsUsed);
    }

    /// <summary>
    /// Destroys all active balls in the scene.
    /// </summary>
    public void ClearAllBalls()
    {
        Ball[] activeBalls = FindObjectsByType<Ball>(FindObjectsSortMode.None);
        for (int i = 0; i < activeBalls.Length; i++)
        {
            if (activeBalls[i] != null)
            {
                Destroy(activeBalls[i].gameObject);
            }
        }
    }

    /// <summary>
    /// Starts an active gameplay session.
    /// </summary>
    public virtual void StartSession()
    {
        if (outOfMovesCoroutine != null)
        {
            StopCoroutine(outOfMovesCoroutine);
            outOfMovesCoroutine = null;
        }

        ClearAllBalls();
        if (BallMergeManager.HasInstance)
        {
            BallMergeManager.Instance.ResetMergeState();
        }
        if (ContainerEnvironmentController.HasInstance)
        {
            ContainerEnvironmentController.Instance.ResetEnvironment();
        }
        if (PowerUpManager.HasInstance)
        {
            PowerUpManager.Instance.ResetState();
        }
        ResetCosmicFeverState();

        currentScore = 0;
        totalDropsUsed = 0;
        levelCompleted = false;
        isSessionActive = true;
        craftedTierCounts.Clear();
        dailyRecordedThisRun = false;
        LastRunWasDailyChallenge = false;
        LastDailyCoinsEarned = 0;
        hasReviveSnapshot = false;
        revivesUsedThisRun = 0;
        reviveBallsSnapshot.Clear();
        if (blockManager != null)
        {
            blockManager.gameObject.SetActive(true);
        }

        if (blockManager == null)
        {
            blockManager = FindAnyObjectByType<LevelBlockManager>();
            bool needsBossManager = levelData != null && levelData.levelNumber > 0 && levelData.levelNumber % 5 == 0 && !levelData.isDailyChallenge;
            if (blockManager == null && levelData != null && (levelData.HasBlocks || needsBossManager))
            {
                GameObject bmObj = new GameObject("LevelBlockManager");
                bmObj.transform.SetParent(transform, false);
                blockManager = bmObj.AddComponent<LevelBlockManager>();
            }
        }

        if (blockManager != null)
        {
            blockManager.LoadLevelBlocks(levelData, container);
        }

        if (levelData != null && levelData.gameMode == GameMode.Level)
        {
            remainingDrops = levelData.maxDrops;
            GameEvents.OnLevelStarted?.Invoke(levelData.levelNumber);
            GameEvents.OnRemainingDropsChanged?.Invoke(remainingDrops);
            Debug.Log($"[GameplayController] Started LEVEL Mode: Level {levelData.levelNumber} (Win: {levelData.winCondition}, Max Drops: {levelData.maxDrops})");
        }
        else
        {
            remainingDrops = -1; // Unlimited
            Debug.Log("[GameplayController] Started ENDLESS Mode: Unlimited drops.");
        }

        if (dropper != null && levelData != null)
        {
            dropper.SetInputActive(true);
            dropper.Setup(levelData);
        }

        if (dangerLine != null && levelData != null)
        {
            dangerLine.Setup(levelData);
            dangerLine.SetSessionActive(true);
        }

        GameEvents.OnScoreChanged?.Invoke(0);
        GameEvents.OnHighScoreChanged?.Invoke(highScore);
        if (levelData != null && levelData.winCondition == LevelWinCondition.CraftRecipe)
        {
            GameEvents.OnRecipeProgressChanged?.Invoke();
        }
    }

    /// <summary>
    /// Ends active gameplay session and clears container.
    /// </summary>
    public virtual void EndSession()
    {
        hasReviveSnapshot = false;
        reviveBallsSnapshot.Clear();
        EndSessionInternal(resetScore: true, preserveBlocks: false);
    }

    private void EndSessionInternal(bool resetScore, bool preserveBlocks = false)
    {
        if (outOfMovesCoroutine != null)
        {
            StopCoroutine(outOfMovesCoroutine);
            outOfMovesCoroutine = null;
        }

        ClearAllBalls();
        if (BallMergeManager.HasInstance)
        {
            BallMergeManager.Instance.ResetMergeState();
        }
        if (ContainerEnvironmentController.HasInstance)
        {
            ContainerEnvironmentController.Instance.ResetEnvironment();
        }
        if (PowerUpManager.HasInstance)
        {
            PowerUpManager.Instance.ResetState();
        }
        ResetCosmicFeverState();

        if (blockManager != null)
        {
            if (preserveBlocks)
            {
                blockManager.gameObject.SetActive(false);
            }
            else
            {
                blockManager.gameObject.SetActive(true);
                blockManager.ClearLevelBlocks();
            }
        }

        isSessionActive = false;
        if (resetScore)
        {
            currentScore = 0;
        }
        totalDropsUsed = 0;
        levelCompleted = false;

        Debug.Log("[GameplayController] Ball Merge session ended and container cleared.");

        if (dropper != null)
        {
            dropper.ClearHeldBall();
            dropper.SetInputActive(false);
        }

        if (dangerLine != null)
        {
            dangerLine.ResetTimer();
            dangerLine.SetSessionActive(false);
        }
    }

    /// <summary>
    /// Helper to trigger GameOver from gameplay rules (e.g. overflow or out of moves).
    /// </summary>
    public void TriggerGameOver()
    {
        if (levelData != null && levelData.isDailyChallenge && isSessionActive)
        {
            FinalizeDailyChallengeRun();
        }
        else if (levelData == null || !levelData.isDailyChallenge)
        {
            LastRunWasDailyChallenge = false;
            LastDailyCoinsEarned = 0;
        }

        CaptureReviveSnapshot();
        int finalScore = currentScore;
        EndSessionInternal(resetScore: false, preserveBlocks: hasReviveSnapshot);
        if (GameManager.HasInstance)
        {
            GameManager.Instance.TriggerGameOver(finalScore);
        }
    }

    private void CaptureReviveSnapshot()
    {
        reviveBallsSnapshot.Clear();
        reviveCraftedSnapshot.Clear();
        hasReviveSnapshot = false;

        if (LastRunWasDailyChallenge || revivesUsedThisRun > 0 || levelData == null) return;

        reviveSavedScore = currentScore;
        reviveSavedDropsUsed = totalDropsUsed;
        foreach (var kv in craftedTierCounts)
        {
            reviveCraftedSnapshot[kv.Key] = kv.Value;
        }

        float cutoffY = (levelData.dangerLineY) - 0.65f;
        var active = Ball.ActiveBalls;
        for (int i = 0; i < active.Count; i++)
        {
            Ball b = active[i];
            if (b == null || !b.IsDropped || b.IsMerging || b.Data == null) continue;
            Vector3 center = b.GetWorldCenter();
            if (center.y <= cutoffY)
            {
                reviveBallsSnapshot.Add(new ReviveBallRecord
                {
                    data = b.Data,
                    position = center,
                    isFrozen = b.IsFrozen,
                    isWildcard = b.IsWildcard
                });
            }
        }

        hasReviveSnapshot = true;
    }

    /// <summary>
    /// Restores the game session after watching a Rewarded Ad on Game Over,
    /// keeping settled lower balls, score, and blocks while clearing overflow and granting +5 drops.
    /// </summary>
    public bool ReviveAfterAd()
    {
        if (!CanReviveThisRun) return false;

        revivesUsedThisRun++;
        hasReviveSnapshot = false;
        isSessionActive = true;
        levelCompleted = false;
        currentScore = reviveSavedScore;
        totalDropsUsed = reviveSavedDropsUsed;

        craftedTierCounts.Clear();
        foreach (var kv in reviveCraftedSnapshot)
        {
            craftedTierCounts[kv.Key] = kv.Value;
        }

        SetGameplayVisible(true);
        if (blockManager != null)
        {
            blockManager.gameObject.SetActive(true);
        }

        if (levelData != null && levelData.gameMode == GameMode.Level)
        {
            remainingDrops = Mathf.Max(remainingDrops, 0) + 5;
            GameEvents.OnRemainingDropsChanged?.Invoke(remainingDrops);
        }

        if (BallMergeManager.HasInstance)
        {
            for (int i = 0; i < reviveBallsSnapshot.Count; i++)
            {
                ReviveBallRecord rec = reviveBallsSnapshot[i];
                if (rec.data == null) continue;
                Ball restored = BallMergeManager.Instance.InstantiateBall(rec.data, rec.position);
                if (restored != null)
                {
                    restored.Drop();
                    if (rec.isFrozen) restored.SetFrozen(true);
                    if (rec.isWildcard) restored.SetWildcard(true);
                }
            }
        }
        reviveBallsSnapshot.Clear();

        if (dangerLine != null)
        {
            dangerLine.ResetTimer();
            dangerLine.SetSessionActive(true);
        }

        if (dropper != null && levelData != null)
        {
            dropper.SetInputActive(true);
            dropper.Setup(levelData);
        }

        GameEvents.OnScoreChanged?.Invoke(currentScore);
        if (levelData != null && levelData.winCondition == LevelWinCondition.CraftRecipe)
        {
            GameEvents.OnRecipeProgressChanged?.Invoke();
        }

        if (GameManager.HasInstance)
        {
            GameManager.Instance.ChangeState(GameState.InGame);
        }

        GameEvents.OnPlaySFX?.Invoke("PowerUp");
        GameEvents.OnShowToast?.Invoke("REVIVED! KEEP MERGING!");
        return true;
    }
}
