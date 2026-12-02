using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Production-grade Gameplay HUD Panel.
/// Displays active score, high score, game mode title, remaining drops (for Level mode),
/// next ball preview, and provides a pause button.
/// </summary>
public class GameplayHUDPanel : UIBasePanel
{
    [Header("Score Displays")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text highScoreText;

    [Header("Mode & Goals")]
    [SerializeField] private TMP_Text modeTitleText;
    [SerializeField] private GameObject dropsContainer;
    [SerializeField] private TMP_Text dropsText;
    [SerializeField] private GameObject blocksContainer;
    [SerializeField] private TMP_Text blocksText;

    [Header("Next Ball Preview")]
    [SerializeField] private TMP_Text nextBallNameText;
    [SerializeField] private Image nextBallImage;

    [Header("Combo Burst Popup")]
    [SerializeField] private GameObject comboBurstObj;
    [SerializeField] private TMP_Text comboBurstText;

    [Header("Controls")]
    [SerializeField] private Button pauseButton;

    [Header("Gameplay Cosmic Cat Mascot")]
    [SerializeField] private Vector2 mascotPosition = new Vector2(0f, 300f);
    [SerializeField, Range(0.35f, 2.0f)] private float mascotScale = 0.88f;
    [SerializeField, Range(0.10f, 1.0f)] private float mascotOpacity = 0.68f;
    [SerializeField] private int mascotSortingOrder = -20;
    [SerializeField] private bool showMascotIslandAndClouds = true;

    public static bool HasActiveComboPopup =>
        activeInstance != null &&
        activeInstance.isActiveAndEnabled &&
        activeInstance.comboBurstObj != null;

    private static GameplayHUDPanel activeInstance;

    private BallDropper ballDropper;
    private GameplayController gameplayController;
    private PowerUpHUDWidget powerUpWidget;
    private Canvas gameplayMascotCanvas;
    private JellyMascotBackdrop gameplayJellyBackdrop;
    private Tween comboTween;

    public override void Init(UIManager manager)
    {
        base.Init(manager);
        EnsureBlocksCounter();
        EnsurePowerUpHUD();
        EnsureGameplayJellyBackdrop();

        if (pauseButton != null)
        {
            pauseButton.onClick.AddListener(OnPauseClicked);
        }
    }

    private void EnsurePowerUpHUD()
    {
        if (powerUpWidget == null)
        {
            powerUpWidget = PowerUpHUDWidget.AttachTo(transform, includeCoinsBadge: true);
        }
        else
        {
            powerUpWidget.RefreshAll();
        }

        GameplayFeatureHUD.AttachTo(transform);
    }

    private void EnsureGameplayJellyBackdrop()
    {
        if (!Application.isPlaying) return;

        if (gameplayMascotCanvas == null)
        {
            GameObject host = new GameObject("GameplayMascotCanvas");
            gameplayMascotCanvas = host.AddComponent<Canvas>();
            gameplayMascotCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            gameplayMascotCanvas.worldCamera = Camera.main;
            gameplayMascotCanvas.planeDistance = 12f;
            gameplayMascotCanvas.sortingOrder = -20; // In front of ThemeAnimatedBackground (-40), strictly behind Container & Balls (0..10)

            CanvasScaler scaler = host.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }
        else if (gameplayMascotCanvas.worldCamera == null)
        {
            gameplayMascotCanvas.worldCamera = Camera.main;
        }

        gameplayMascotCanvas.gameObject.SetActive(gameObject.activeInHierarchy);
        ApplyMascotSettings();
    }

    private void ApplyMascotSettings()
    {
        if (!Application.isPlaying) return;

        if (gameplayMascotCanvas != null)
        {
            gameplayMascotCanvas.sortingOrder = mascotSortingOrder;
        }

        if (gameplayMascotCanvas == null) return;

        gameplayJellyBackdrop = JellyMascotBackdrop.AttachTo(
            gameplayMascotCanvas.transform,
            mascotPosition,
            new Vector2(1080f, 1280f),
            visualScale: mascotScale,
            opacity: mascotOpacity,
            interactiveTap: false,
            insertSiblingIndex: 0,
            showPedestalAndClouds: showMascotIslandAndClouds,
            mode: MascotContextMode.Gameplay
        );
    }

    private void OnValidate()
    {
        mascotScale = Mathf.Clamp(mascotScale, 0.35f, 2.0f);
        mascotOpacity = Mathf.Clamp(mascotOpacity, 0.10f, 1.0f);
        if (Application.isPlaying && gameplayMascotCanvas != null)
        {
            ApplyMascotSettings();
        }
    }

    private void EnsureBlocksCounter()
    {
        if (blocksContainer != null && blocksText != null) return;

        Transform existing = transform.Find("BlocksContainer");
        if (existing != null)
        {
            blocksContainer = existing.gameObject;
            blocksText = existing.GetComponentInChildren<TMP_Text>(true);
            return;
        }

        GameObject obj = new GameObject("BlocksContainer");
        obj.transform.SetParent(transform, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        if (dropsContainer != null)
        {
            RectTransform dropsRt = dropsContainer.GetComponent<RectTransform>();
            rt.anchorMin = dropsRt.anchorMin;
            rt.anchorMax = dropsRt.anchorMax;
            rt.pivot = dropsRt.pivot;
            rt.anchoredPosition = dropsRt.anchoredPosition + new Vector2(0f, -55f);
            rt.sizeDelta = new Vector2(dropsRt.sizeDelta.x, 50f);
        }
        else
        {
            rt.anchoredPosition = new Vector2(360f, 785f);
            rt.sizeDelta = new Vector2(300f, 50f);
        }

        GameObject txtObj = new GameObject("BlocksText");
        txtObj.transform.SetParent(obj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        TMP_Text tmp = txtObj.AddComponent<TextMeshProUGUI>();
        if (dropsText != null && dropsText.font != null) tmp.font = dropsText.font;
        else if (scoreText != null && scoreText.font != null) tmp.font = scoreText.font;
        else BallMergeUITheme.ApplyFont(tmp);
        tmp.text = "BLOCKS: 0 / 0";
        tmp.fontSize = 26f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = new Color(1f, 0.72f, 0.25f);
        tmp.alignment = TextAlignmentOptions.Right;

        blocksContainer = obj;
        blocksText = tmp;
        blocksContainer.SetActive(false);
    }

    private void OnEnable()
    {
        activeInstance = this;
        GameEvents.OnScoreChanged += UpdateScore;
        GameEvents.OnHighScoreChanged += UpdateHighScore;
        GameEvents.OnRemainingDropsChanged += UpdateRemainingDrops;
        GameEvents.OnBlocksRemainingChanged += UpdateBlocksRemaining;
        GameEvents.OnBallDropped += UpdateNextBallPreview;
        GameEvents.OnNextBallUpdated += UpdateNextBallPreview;
        GameEvents.OnComboAchieved += ShowComboBurst;
        GameEvents.OnBallsMerged += HandleMergeMascotPulse;

        if (gameplayMascotCanvas != null)
        {
            if (gameplayMascotCanvas.worldCamera == null) gameplayMascotCanvas.worldCamera = Camera.main;
            gameplayMascotCanvas.gameObject.SetActive(true);
        }
    }

    private void OnDisable()
    {
        if (activeInstance == this) activeInstance = null;
        GameEvents.OnScoreChanged -= UpdateScore;
        GameEvents.OnHighScoreChanged -= UpdateHighScore;
        GameEvents.OnRemainingDropsChanged -= UpdateRemainingDrops;
        GameEvents.OnBlocksRemainingChanged -= UpdateBlocksRemaining;
        GameEvents.OnBallDropped -= UpdateNextBallPreview;
        GameEvents.OnNextBallUpdated -= UpdateNextBallPreview;
        GameEvents.OnComboAchieved -= ShowComboBurst;
        GameEvents.OnBallsMerged -= HandleMergeMascotPulse;

        if (gameplayMascotCanvas != null)
        {
            gameplayMascotCanvas.gameObject.SetActive(false);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (gameplayMascotCanvas != null)
        {
            Destroy(gameplayMascotCanvas.gameObject);
            gameplayMascotCanvas = null;
            gameplayJellyBackdrop = null;
        }
    }

    private void Update()
    {
        if (gameplayJellyBackdrop == null || ballDropper == null) return;

        // Subtle gaze curiosity tracking dropper aim X
        float normX = Mathf.Clamp(ballDropper.transform.position.x / 2.8f, -0.75f, 0.75f);
        gameplayJellyBackdrop.SetExternalLookHint(new Vector2(normX, 0.25f));
    }

    private void HandleMergeMascotPulse(Vector3 worldPos, float radius, int tier)
    {
        gameplayJellyBackdrop?.TriggerGameplayMergeReaction(worldPos, tier, comboCount: 1);
    }

    private void ShowComboBurst(int comboCount, Vector3 worldPos)
    {
        if (comboCount < 2) return;

        gameplayJellyBackdrop?.TriggerGameplayMergeReaction(worldPos, comboCount + 2, comboCount);

        if (comboBurstObj == null) return;

        // Place the combo burst popup directly at the exact merge world location
        RectTransform comboRt = comboBurstObj.GetComponent<RectTransform>();
        RectTransform parentRt = comboRt != null ? comboRt.parent as RectTransform : null;
        Camera worldCam = Camera.main;
        if (comboRt != null && parentRt != null && worldCam != null)
        {
            comboRt.anchorMin = new Vector2(0.5f, 0.5f);
            comboRt.anchorMax = new Vector2(0.5f, 0.5f);
            comboRt.pivot = new Vector2(0.5f, 0.5f);

            Vector3 screenPos = worldCam.WorldToScreenPoint(worldPos + new Vector3(0f, 0.35f, 0f));
            Canvas rootCanvas = GetComponentInParent<Canvas>();
            Camera uiCam = (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? rootCanvas.worldCamera
                : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRt, screenPos, uiCam, out Vector2 localPos))
            {
                Rect pRect = parentRt.rect;
                localPos.x = Mathf.Clamp(localPos.x, pRect.xMin + 150f, pRect.xMax - 150f);
                localPos.y = Mathf.Clamp(localPos.y, pRect.yMin + 280f, pRect.yMax - 360f);
                comboRt.anchoredPosition = localPos;
            }

            comboRt.SetAsLastSibling();
        }

        comboBurstObj.SetActive(true);
        if (comboBurstText != null)
        {
            comboBurstText.text = comboCount >= 4 ? $"MEGA\nx{comboCount}!" : $"COMBO\nx{comboCount}!";
        }

        comboTween?.Kill();
        comboBurstObj.transform.localScale = Vector3.one * 0.35f;
        comboBurstObj.transform.localRotation = Quaternion.Euler(0, 0, -6f);
        comboTween = DOTween.Sequence()
            .Append(comboBurstObj.transform.DOScale(1.12f, 0.2f).SetEase(Ease.OutBack))
            .Append(comboBurstObj.transform.DOScale(1f, 0.1f))
            .AppendInterval(0.65f)
            .Append(comboBurstObj.transform.DOScale(0f, 0.16f).SetEase(Ease.InBack))
            .OnComplete(() => { if (comboBurstObj != null) comboBurstObj.SetActive(false); })
            .SetUpdate(true)
            .SetLink(comboBurstObj);
    }

    public override void OnShow()
    {
        base.OnShow();
        if (comboBurstObj != null) comboBurstObj.SetActive(false);

        if (gameplayController == null) gameplayController = FindAnyObjectByType<GameplayController>();
        if (ballDropper == null) ballDropper = FindAnyObjectByType<BallDropper>();

        EnsurePowerUpHUD();
        EnsureGameplayJellyBackdrop();
        RefreshAllHUD();
    }

    public override void OnHide()
    {
        base.OnHide();
        if (gameplayMascotCanvas != null)
        {
            gameplayMascotCanvas.gameObject.SetActive(false);
        }
    }

    public void RefreshAllHUD()
    {
        EnsureBlocksCounter();
        if (gameplayController != null)
        {
            UpdateScore(gameplayController.CurrentScore);
            UpdateHighScore(gameplayController.HighScore);

            LevelDataSO levelData = gameplayController.ActiveLevelData;
            if (levelData != null)
            {
                if (levelData.gameMode == GameMode.Level)
                {
                    if (modeTitleText != null)
                    {
                        modeTitleText.text = levelData.isDailyChallenge
                            ? "DAILY SEED"
                            : (levelData.winCondition == LevelWinCondition.CraftRecipe ? $"LVL {levelData.levelNumber} RECIPE" : $"LEVEL {levelData.levelNumber}");
                    }
                    if (dropsContainer != null) dropsContainer.SetActive(levelData.maxDrops > 0);
                    UpdateRemainingDrops(gameplayController.RemainingDrops);

                    if (LevelBlockManager.HasInstance && LevelBlockManager.Instance.TotalRequiredBlocks > 0)
                    {
                        UpdateBlocksRemaining(LevelBlockManager.Instance.RemainingRequiredBlocks, LevelBlockManager.Instance.TotalRequiredBlocks);
                    }
                    else
                    {
                        UpdateBlocksRemaining(0, 0);
                    }
                }
                else
                {
                    if (modeTitleText != null) modeTitleText.text = "ENDLESS MODE";
                    if (dropsContainer != null) dropsContainer.SetActive(false);
                    if (blocksContainer != null) blocksContainer.SetActive(false);
                }
            }
        }

        UpdateNextBallPreview();
    }

    private void UpdateBlocksRemaining(int remaining, int total)
    {
        EnsureBlocksCounter();
        if (blocksContainer != null)
        {
            blocksContainer.SetActive(total > 0);
        }
        if (blocksText != null && total > 0)
        {
            blocksText.text = $"BLOCKS: {remaining} / {total}";
            blocksText.transform.DOKill();
            blocksText.transform.localScale = Vector3.one;
            if (remaining < total)
            {
                blocksText.transform.DOPunchScale(Vector3.one * 0.14f, 0.18f, 6, 0.5f).SetLink(blocksText.gameObject);
            }
        }
    }

    private int lastDisplayedScore = -1;

    private void UpdateScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = score.ToString("N0");
            if (score > lastDisplayedScore && lastDisplayedScore >= 0)
            {
                scoreText.transform.DOKill();
                scoreText.transform.localScale = Vector3.one;
                scoreText.transform.DOPunchScale(Vector3.one * 0.14f, 0.16f, 6, 0.5f).SetLink(scoreText.gameObject);
            }
            lastDisplayedScore = score;
        }
    }

    private void UpdateHighScore(int highScore)
    {
        if (highScoreText != null)
        {
            highScoreText.text = $"BEST: {highScore}";
        }
    }

    private void UpdateRemainingDrops(int remainingDrops)
    {
        if (dropsText != null)
        {
            if (gameplayController != null && gameplayController.ActiveLevelData != null)
            {
                int maxDrops = gameplayController.ActiveLevelData.maxDrops;
                dropsText.text = $"DROPS: {remainingDrops} / {maxDrops}";
                dropsText.transform.DOKill();
                dropsText.transform.localScale = Vector3.one;
                if (maxDrops > 0 && remainingDrops > 0 && remainingDrops <= 3)
                {
                    dropsText.color = new Color(1f, 0.25f, 0.25f);
                    dropsText.transform.DOScale(1.12f, 0.36f).SetLoops(-1, LoopType.Yoyo).SetLink(dropsText.gameObject);
                }
                else
                {
                    dropsText.color = new Color(1f, 0.45f, 0.45f);
                }
            }
            else
            {
                dropsText.text = $"DROPS: {remainingDrops}";
            }
        }
    }

    private void UpdateNextBallPreview()
    {
        if (ballDropper == null) ballDropper = FindAnyObjectByType<BallDropper>();

        if (ballDropper != null && ballDropper.NextBallData != null)
        {
            BallDataSO nextData = ballDropper.NextBallData;
            if (nextBallNameText != null)
            {
                nextBallNameText.text = nextData.ballName;
            }

            if (nextBallImage != null)
            {
                Sprite previewSprite = nextData.ballSprite;
                bool hasCustomSprite = previewSprite != null;
                if (!hasCustomSprite && BallMergeManager.HasInstance)
                {
                    previewSprite = BallMergeManager.Instance.GetBallDisplaySprite();
                }
                if (previewSprite != null)
                {
                    nextBallImage.sprite = previewSprite;
                }
                nextBallImage.color = hasCustomSprite ? Color.white : nextData.ballColor;
                nextBallImage.transform.DOKill();
                nextBallImage.transform.localScale = Vector3.one * 0.65f;
                nextBallImage.transform.DOScale(1f, 0.22f).SetEase(Ease.OutBack).SetLink(nextBallImage.gameObject);
            }
        }
    }

    private void OnPauseClicked()
    {
        if (GameManager.HasInstance)
        {
            GameManager.Instance.SetPause(true);
        }
        if (uiManager != null)
        {
            uiManager.ShowPanel<PausePanel>(true);
        }
    }
}
