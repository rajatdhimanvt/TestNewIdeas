using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Production-grade Main Menu UI Panel.
/// Provides entry points for Endless Play, Campaign Levels, Ball Kits, Themes, Settings, and Quit dialog
/// with playful hyper-casual DOTween idle animations.
/// </summary>
public class MainMenuPanel : UIBasePanel
{
    [Header("Mode Buttons")]
    [SerializeField] private Button playEndlessButton;
    [SerializeField] private Transform playButtonTransform;
    [SerializeField] private Button playLevel1Button;
    [SerializeField] private TMP_Text playLevelButtonText;
    [SerializeField] private Button levelMapButton;
    [SerializeField] private Button dailyRewardButton;

    [Header("Daily & Campaign Badges")]
    [SerializeField] private GameObject dailyNotificationBadge;
    [SerializeField] private TMP_Text dailyBadgeText;
    [SerializeField] private TMP_Text campaignLevelText;
    [SerializeField] private TMP_Text campaignStarsText;

    [Header("Shop & Customization Buttons")]
    [SerializeField] private Button ballKitsButton;
    [SerializeField] private Button themesButton;

    [Header("Secondary Buttons")]
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button switchGameButton;

    [Header("Score & Info Display")]
    [SerializeField] private TMP_Text highScoreText;
    [SerializeField] private TMP_Text coinBalanceText;
    [SerializeField] private Button coinPlusButton;
    [SerializeField] private bool compactCoinNumberOnly = false;

    [Header("Hero Mascots & Idle Animation")]
    [SerializeField] private Transform logoContainer;
    [SerializeField] private List<Transform> decorativeBalls = new List<Transform>();

    [Header("Daily Seed & Mini Missions")]
    [SerializeField] private Button dailySeedButton;
    [SerializeField] private TMP_Text dailySeedSubText;
    [SerializeField] private GameObject dailySeedBadge;
    [SerializeField] private Button missionsButton;
    [SerializeField] private TMP_Text missionsSubText;
    [SerializeField] private GameObject missionsBadge;
    [SerializeField] private TMP_Text missionsBadgeText;

    [Header("Menu Cosmic Cat Mascot")]
    [SerializeField] private Vector2 menuMascotPosition = new Vector2(0f, 268f);
    [SerializeField, Range(0.35f, 2.0f)] private float menuMascotScale = 0.98f;
    [SerializeField, Range(0.10f, 1.0f)] private float menuMascotOpacity = 0.72f;
    [SerializeField] private bool menuMascotShowIsland = false;

    private Vector2 logoRestAnchoredPos;
    private bool hasCachedRestPos = false;
    private bool extraHomeButtonsHooked = false;
    private JellyMascotBackdrop jellyBackdrop;
    private readonly List<Vector2> ballRestPos = new List<Vector2>();

    public override void Init(UIManager manager)
    {
        base.Init(manager);

        if (playEndlessButton != null) playEndlessButton.onClick.AddListener(OnPlayEndlessClicked);
        if (playLevel1Button != null) playLevel1Button.onClick.AddListener(OnPlayLevel1Clicked);
        if (levelMapButton != null) levelMapButton.onClick.AddListener(OnLevelMapClicked);
        if (dailyRewardButton != null) dailyRewardButton.onClick.AddListener(OnDailyRewardClicked);
        if (ballKitsButton != null) ballKitsButton.onClick.AddListener(OnBallKitsClicked);
        if (themesButton != null) themesButton.onClick.AddListener(OnThemesClicked);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        if (switchGameButton != null) switchGameButton.onClick.AddListener(OnSwitchGameClicked);
        if (coinPlusButton != null) coinPlusButton.onClick.AddListener(OnDailyRewardClicked);

        ApplyRuntimeLayoutFixIfNeeded();
        EnsureJellyBackdrop();
        CacheRestPositions();
        EnsureExtraHomeButtons();
        AdsManager.EnsureInstance();
        PlayerDataManager.OnCoinsChanged += UpdateCoinDisplay;
        GameEvents.OnMissionsChanged += HandleMissionsChangedCelebrate;
        GameEvents.OnDailyChallengeCompleted += HandleDailySeedCompleted;
    }

    private void EnsureJellyBackdrop()
    {
        if (!Application.isPlaying) return;
        jellyBackdrop = JellyMascotBackdrop.AttachTo(
            transform,
            menuMascotPosition,
            new Vector2(1060f, 960f),
            visualScale: menuMascotScale,
            opacity: menuMascotOpacity,
            interactiveTap: true,
            insertSiblingIndex: 1,
            showPedestalAndClouds: menuMascotShowIsland,
            mode: MascotContextMode.MainMenu
        );
    }

    private void OnValidate()
    {
        menuMascotScale = Mathf.Clamp(menuMascotScale, 0.35f, 2.0f);
        menuMascotOpacity = Mathf.Clamp(menuMascotOpacity, 0.10f, 1.0f);
        if (Application.isPlaying && jellyBackdrop != null)
        {
            jellyBackdrop.Configure(
                menuMascotPosition,
                new Vector2(1060f, 960f),
                menuMascotScale,
                menuMascotOpacity,
                allowInteractiveTap: true,
                enablePedestalAndClouds: menuMascotShowIsland,
                mode: MascotContextMode.MainMenu
            );
        }
    }

    private void HandleMissionsChangedCelebrate()
    {
        RefreshExtraHomeBadges();
        if (MissionManager.HasInstance && MissionManager.Instance.GetClaimableCount() > 0)
        {
            jellyBackdrop?.TriggerCelebrateReaction();
        }
    }

    private void ApplyRuntimeLayoutFixIfNeeded()
    {
        // Always ensure Quit button is hidden & bottom dock cleanly centered across 2 cards
        Transform dockTf = transform.Find("BottomDock");
        if (dockTf != null)
        {
            SetRect(dockTf, new Vector2(0f, -636f), new Vector2(930f, 158f));
            Transform quitChild = dockTf.Find("QuitButton");
            if (quitChild != null) quitChild.gameObject.SetActive(false);
            if (quitButton != null) quitButton.gameObject.SetActive(false);

            SetRect(dockTf.Find("BallKitsButton"), new Vector2(-234f, 0f), new Vector2(454f, 154f));
            SetRect(dockTf.Find("ThemesButton"), new Vector2(234f, 0f), new Vector2(454f, 154f));
        }
        else if (quitButton != null)
        {
            quitButton.gameObject.SetActive(false);
        }

        SetRect(transform.Find("SwitchGameButton"), new Vector2(0f, -784f), new Vector2(580f, 74f));

        // Ensure open unobstructed Cosmic Jelly Cat stage [+154 .. +608] whenever Hero/Logo still occupy old Y coords
        Transform heroCheck = transform.Find("HeroPlayContainer");
        bool needsJellyStageLayout =
            (heroCheck is RectTransform hRt && hRt.anchoredPosition.y > 96f) ||
            (logoContainer is RectTransform lRtCheck && lRtCheck.anchoredPosition.y < 700f) ||
            transform.Find("FeatureModesRow") == null;
        if (!needsJellyStageLayout) return;

        Transform bgTf = transform.Find("Background");
        if (bgTf is RectTransform bgRt)
        {
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(-90f, -140f);
            bgRt.offsetMax = new Vector2(90f, 140f);
        }

        SetRect(transform.Find("TopStatusBar"), new Vector2(0f, 856f), new Vector2(980f, 102f));
        if (logoContainer is RectTransform logoRt)
        {
            logoRt.anchoredPosition = new Vector2(0f, 712f);
            logoRt.sizeDelta = new Vector2(940f, 196f);
            SetRect(logoRt.Find("MainLogo"), new Vector2(0f, 16f), new Vector2(380f, 178f));
            SetRect(logoRt.Find("SubtitlePill"), new Vector2(0f, -86f), new Vector2(310f, 36f));
            SetRect(logoRt.Find("DecorBall_Cherry"), new Vector2(-348f, 10f), new Vector2(110f, 110f));
            SetRect(logoRt.Find("DecorBall_Watermelon"), new Vector2(348f, 10f), new Vector2(116f, 116f));
            Transform orange = logoRt.Find("DecorBall_Orange");
            if (orange != null) orange.gameObject.SetActive(false);
            Transform plum = logoRt.Find("DecorBall_Plum");
            if (plum != null) plum.gameObject.SetActive(false);
        }

        SetRect(heroCheck, new Vector2(0f, 88f), new Vector2(840f, 132f));
        if (heroCheck != null)
        {
            SetRect(heroCheck.Find("PlayEndlessButton"), Vector2.zero, new Vector2(840f, 132f));
        }

        SetRect(transform.Find("CampaignCard"), new Vector2(0f, -118f), new Vector2(930f, 226f));
        SetRect(transform.Find("DailyCard"), new Vector2(0f, -318f), new Vector2(930f, 132f));
        SetRect(transform.Find("FeatureModesRow"), new Vector2(0f, -470f), new Vector2(930f, 130f));
    }

    private static void SetRect(Transform tf, Vector2 pos, Vector2 size)
    {
        if (tf is RectTransform rt)
        {
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        StopIdleAnimations();
        PlayerDataManager.OnCoinsChanged -= UpdateCoinDisplay;
        GameEvents.OnMissionsChanged -= HandleMissionsChangedCelebrate;
        GameEvents.OnDailyChallengeCompleted -= HandleDailySeedCompleted;
    }

    public override void OnShow()
    {
        base.OnShow();
        EnsureJellyBackdrop();
        EnsureExtraHomeButtons();
        UpdateDisplayInfo();
        StartIdleAnimations();
        if (Application.isPlaying)
        {
            AdsManager.EnsureInstance().SetBannerVisible(true);
        }
    }

    public override void OnHide()
    {
        StopIdleAnimations();
        if (Application.isPlaying && AdsManager.HasInstance)
        {
            AdsManager.Instance.SetBannerVisible(false);
        }
        base.OnHide();
    }

    private void CacheRestPositions()
    {
        if (hasCachedRestPos) return;
        hasCachedRestPos = true;

        if (logoContainer is RectTransform logoRt)
        {
            logoRestAnchoredPos = logoRt.anchoredPosition;
        }

        ballRestPos.Clear();
        for (int i = 0; i < decorativeBalls.Count; i++)
        {
            if (decorativeBalls[i] is RectTransform brt)
            {
                ballRestPos.Add(brt.anchoredPosition);
            }
            else
            {
                ballRestPos.Add(Vector2.zero);
            }
        }
    }

    private void StartIdleAnimations()
    {
        CacheRestPositions();
        StopIdleAnimations();

        if (playButtonTransform != null)
        {
            playButtonTransform.localScale = Vector3.one;
            playButtonTransform.DOScale(1.045f, 0.85f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        if (logoContainer is RectTransform logoRt)
        {
            logoRt.anchoredPosition = logoRestAnchoredPos;
            logoRt.DOAnchorPosY(logoRestAnchoredPos.y + 8f, 1.5f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        for (int i = 0; i < decorativeBalls.Count; i++)
        {
            Transform ballTf = decorativeBalls[i];
            if (ballTf == null) continue;

            if (ballTf is RectTransform brt && i < ballRestPos.Count)
            {
                brt.anchoredPosition = ballRestPos[i];
                brt.DOAnchorPosY(ballRestPos[i].y + 11f, 1.15f + (i * 0.22f))
                    .SetDelay(i * 0.18f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetUpdate(true)
                    .SetLink(gameObject);
            }

            ballTf.localScale = Vector3.one;
            ballTf.DOScale(new Vector3(1.06f, 0.95f, 1f), 0.9f + (i * 0.15f))
                .SetDelay(i * 0.12f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        if (dailyNotificationBadge != null && dailyNotificationBadge.activeSelf)
        {
            dailyNotificationBadge.transform.localScale = Vector3.one;
            dailyNotificationBadge.transform.DOScale(1.12f, 0.55f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        if (dailySeedBadge != null && dailySeedBadge.activeSelf)
        {
            dailySeedBadge.transform.localScale = Vector3.one;
            dailySeedBadge.transform.DOScale(1.09f, 0.58f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        if (missionsBadge != null && missionsBadge.activeSelf)
        {
            missionsBadge.transform.localScale = Vector3.one;
            missionsBadge.transform.DOScale(1.09f, 0.58f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }
    }

    private void StopIdleAnimations()
    {
        if (playButtonTransform != null)
        {
            playButtonTransform.DOKill();
            playButtonTransform.localScale = Vector3.one;
        }
        if (logoContainer != null)
        {
            logoContainer.DOKill();
            if (hasCachedRestPos && logoContainer is RectTransform logoRt)
            {
                logoRt.anchoredPosition = logoRestAnchoredPos;
            }
        }
        for (int i = 0; i < decorativeBalls.Count; i++)
        {
            if (decorativeBalls[i] != null)
            {
                decorativeBalls[i].DOKill();
                decorativeBalls[i].localScale = Vector3.one;
                if (hasCachedRestPos && decorativeBalls[i] is RectTransform brt && i < ballRestPos.Count)
                {
                    brt.anchoredPosition = ballRestPos[i];
                }
            }
        }
        if (dailyNotificationBadge != null)
        {
            dailyNotificationBadge.transform.DOKill();
            dailyNotificationBadge.transform.localScale = Vector3.one;
        }
        if (dailySeedBadge != null)
        {
            dailySeedBadge.transform.DOKill();
            dailySeedBadge.transform.localScale = Vector3.one;
        }
        if (missionsBadge != null)
        {
            missionsBadge.transform.DOKill();
            missionsBadge.transform.localScale = Vector3.one;
        }
    }

    public void UpdateDisplayInfo()
    {
        if (highScoreText != null)
        {
            int hs = PlayerPrefs.GetInt("BallMerge_HighScore", 0);
            highScoreText.text = $"BEST: {hs:N0}";
        }

        UpdateCoinDisplay(PlayerDataManager.HasInstance ? PlayerDataManager.Instance.Coins : 0);

        if (PlayerDataManager.HasInstance)
        {
            int highest = Mathf.Max(1, PlayerDataManager.Instance.HighestUnlockedLevel);
            int stars = PlayerDataManager.Instance.GetTotalStarsEarned(50);

            if (campaignLevelText != null) campaignLevelText.text = compactCoinNumberOnly ? $"{highest}" : $"LEVEL {highest}";
            if (campaignStarsText != null) campaignStarsText.text = $"{stars} / 150";
            if (playLevelButtonText != null) playLevelButtonText.text = $"PLAY LVL {highest}";

            bool dailyReady = PlayerDataManager.Instance.CanClaimDailyReward() || PlayerDataManager.Instance.CanFreeSpin();
            if (dailyNotificationBadge != null) dailyNotificationBadge.SetActive(dailyReady);
            if (dailyBadgeText != null) dailyBadgeText.text = "FREE!";
        }

        RefreshExtraHomeBadges();
    }

    private void HandleDailySeedCompleted(int _, bool __)
    {
        RefreshExtraHomeBadges();
    }

    private void EnsureExtraHomeButtons()
    {
        if (dailySeedButton == null)
        {
            Transform existingDaily = transform.Find("FeatureModesRow/DailySeedCardButton") ?? transform.Find("DailySeedCardButton");
            if (existingDaily != null)
            {
                dailySeedButton = existingDaily.GetComponent<Button>();
                dailySeedSubText = existingDaily.Find("Subtitle")?.GetComponent<TMP_Text>();
                dailySeedBadge = existingDaily.Find("NotificationPill")?.gameObject;
            }
        }

        if (missionsButton == null)
        {
            Transform existingMissions = transform.Find("FeatureModesRow/MissionsCardButton") ?? transform.Find("MissionsCardButton");
            if (existingMissions != null)
            {
                missionsButton = existingMissions.GetComponent<Button>();
                missionsSubText = existingMissions.Find("Subtitle")?.GetComponent<TMP_Text>();
                missionsBadge = existingMissions.Find("NotificationPill")?.gameObject;
                missionsBadgeText = existingMissions.Find("NotificationPill/BadgeText")?.GetComponent<TMP_Text>();
            }
        }

        TMP_FontAsset fontRef = playLevelButtonText != null && playLevelButtonText.font != null ? playLevelButtonText.font : BallMergeUITheme.GetFont();

        if (dailySeedButton == null)
        {
            dailySeedButton = CreateHomeActionCard(
                transform,
                "DailySeedCardButton",
                new Vector2(-234f, -470f),
                new Vector2(454f, 126f),
                new Color(0.11f, 0.36f, 0.72f, 0.96f),
                new Color(0.32f, 0.78f, 1f, 0.9f),
                "DAILY SEED",
                "1 TRY TODAY",
                fontRef,
                out dailySeedSubText,
                out dailySeedBadge,
                out _);
        }

        if (missionsButton == null)
        {
            missionsButton = CreateHomeActionCard(
                transform,
                "MissionsCardButton",
                new Vector2(234f, -470f),
                new Vector2(454f, 126f),
                new Color(0.34f, 0.16f, 0.58f, 0.96f),
                new Color(1f, 0.74f, 0.24f, 0.92f),
                "MINI MISSIONS",
                "3 ACTIVE QUESTS",
                fontRef,
                out missionsSubText,
                out missionsBadge,
                out missionsBadgeText);
        }

        if (!extraHomeButtonsHooked)
        {
            extraHomeButtonsHooked = true;
            if (dailySeedButton != null)
            {
                dailySeedButton.onClick.RemoveListener(OnDailySeedClicked);
                dailySeedButton.onClick.AddListener(OnDailySeedClicked);
            }
            if (missionsButton != null)
            {
                missionsButton.onClick.RemoveListener(OnMissionsClicked);
                missionsButton.onClick.AddListener(OnMissionsClicked);
            }
        }
    }

    private static Button CreateHomeActionCard(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color outlineColor,
        string title,
        string subtitle,
        TMP_FontAsset font,
        out TMP_Text subTmp,
        out GameObject badgeObj,
        out TMP_Text badgeTmp)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.color = bgColor;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(3f, -3f);

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;

        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(obj.transform, false);
        RectTransform trt = titleObj.AddComponent<RectTransform>();
        trt.anchoredPosition = new Vector2(0f, 16f);
        trt.sizeDelta = new Vector2(size.x - 30f, 38f);
        TMP_Text titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        if (font != null) titleTmp.font = font;
        titleTmp.text = title;
        titleTmp.fontSize = 28f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.color = Color.white;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.raycastTarget = false;

        GameObject subObj = new GameObject("Subtitle");
        subObj.transform.SetParent(obj.transform, false);
        RectTransform srt = subObj.AddComponent<RectTransform>();
        srt.anchoredPosition = new Vector2(0f, -20f);
        srt.sizeDelta = new Vector2(size.x - 30f, 28f);
        subTmp = subObj.AddComponent<TextMeshProUGUI>();
        if (font != null) subTmp.font = font;
        subTmp.text = subtitle;
        subTmp.fontSize = 20f;
        subTmp.fontStyle = FontStyles.Bold;
        subTmp.color = new Color(1f, 0.88f, 0.34f);
        subTmp.alignment = TextAlignmentOptions.Center;
        subTmp.raycastTarget = false;

        badgeObj = new GameObject("NotificationPill");
        badgeObj.transform.SetParent(obj.transform, false);
        RectTransform brt = badgeObj.AddComponent<RectTransform>();
        brt.anchoredPosition = new Vector2(size.x * 0.5f - 46f, size.y * 0.5f - 8f);
        brt.sizeDelta = new Vector2(88f, 30f);
        Image bImg = badgeObj.AddComponent<Image>();
        bImg.color = new Color(0.18f, 0.84f, 0.36f, 1f);
        bImg.raycastTarget = false;

        GameObject bTxtObj = new GameObject("BadgeText");
        bTxtObj.transform.SetParent(badgeObj.transform, false);
        RectTransform btrt = bTxtObj.AddComponent<RectTransform>();
        btrt.anchorMin = Vector2.zero;
        btrt.anchorMax = Vector2.one;
        btrt.offsetMin = Vector2.zero;
        btrt.offsetMax = Vector2.zero;
        badgeTmp = bTxtObj.AddComponent<TextMeshProUGUI>();
        if (font != null) badgeTmp.font = font;
        badgeTmp.text = "NEW!";
        badgeTmp.fontSize = 18f;
        badgeTmp.fontStyle = FontStyles.Bold;
        badgeTmp.color = Color.white;
        badgeTmp.alignment = TextAlignmentOptions.Center;
        badgeTmp.raycastTarget = false;

        return btn;
    }

    private void RefreshExtraHomeBadges()
    {
        if (dailySeedButton != null)
        {
            DailyChallengeManager dm = DailyChallengeManager.EnsureInstance();
            bool canTry = dm.CanAttemptToday;
            if (dailySeedSubText != null)
            {
                dailySeedSubText.text = canTry
                    ? $"SEED #{dm.GetTodaysSeed()}"
                    : $"RANK #{dm.GetPlayerRank()}  •  {dm.GetTodaysBestScore()} PTS";
                dailySeedSubText.color = canTry ? new Color(0.55f, 1f, 0.65f) : new Color(1f, 0.86f, 0.32f);
            }
            if (dailySeedBadge != null) dailySeedBadge.SetActive(canTry);
        }

        if (missionsButton != null)
        {
            MissionManager mm = MissionManager.EnsureInstance();
            int claimable = mm.GetClaimableCount();
            if (missionsSubText != null)
            {
                missionsSubText.text = claimable > 0
                    ? $"{claimable} REWARD READY!"
                    : "3 ACTIVE QUESTS";
                missionsSubText.color = claimable > 0 ? new Color(0.45f, 1f, 0.58f) : new Color(0.84f, 0.90f, 1f);
            }
            if (missionsBadge != null)
            {
                missionsBadge.SetActive(claimable > 0);
                if (missionsBadgeText != null) missionsBadgeText.text = claimable > 0 ? $"{claimable} CLAIM" : "";
            }
        }
    }

    private void OnDailySeedClicked()
    {
        GameEvents.OnPlaySFX?.Invoke("Click");
        jellyBackdrop?.TriggerCelebrateReaction();
        DailyChallengeModal.Show(transform.root);
    }

    private void OnMissionsClicked()
    {
        GameEvents.OnPlaySFX?.Invoke("Click");
        jellyBackdrop?.TriggerCelebrateReaction();
        MissionsModal.Show(transform.root, RefreshExtraHomeBadges);
    }

    private void UpdateCoinDisplay(int coins)
    {
        if (coinBalanceText != null)
        {
            coinBalanceText.text = compactCoinNumberOnly ? $"{coins:N0}" : $"{coins:N0} COINS";
        }
    }

    private void OnLevelMapClicked()
    {
        if (uiManager != null)
        {
            uiManager.ShowPanel<LevelSelectionPanel>(true);
        }
    }

    private void OnDailyRewardClicked()
    {
        if (uiManager != null)
        {
            uiManager.ShowPanel<DailyRewardPanel>(false);
        }
    }

    private void OnPlayEndlessClicked()
    {
        Debug.Log("[MainMenuPanel] Play Endless clicked.");
        LoadLevelDataAndStart("LevelData_Endless.asset", isEndless: true);
    }

    private void OnPlayLevel1Clicked()
    {
        int targetLvl = PlayerDataManager.HasInstance ? Mathf.Max(1, PlayerDataManager.Instance.HighestUnlockedLevel) : 1;
        Debug.Log($"[MainMenuPanel] Play Level {targetLvl} clicked.");
        LevelDatabaseSO db = LevelDatabaseSO.LoadDefault();
        LevelDataSO lvlData = db != null ? db.GetLevel(targetLvl) : null;
        if (lvlData == null && db != null)
        {
            targetLvl = 1;
            lvlData = db.GetLevel(1);
        }
        if (lvlData != null)
        {
            GameplayController gc = FindAnyObjectByType<GameplayController>();
            if (gc != null) gc.StartLevelMode(targetLvl);
            if (GameManager.HasInstance)
            {
                GameManager.Instance.StartGame();
            }
            else if (uiManager != null)
            {
                uiManager.ShowPanel<GameplayHUDPanel>();
            }
            return;
        }
        LoadLevelDataAndStart("LevelData_Level1.asset", isEndless: false);
    }

    private void LoadLevelDataAndStart(string assetFileName, bool isEndless)
    {
        LevelDataSO data = null;
#if UNITY_EDITOR
        data = UnityEditor.AssetDatabase.LoadAssetAtPath<LevelDataSO>($"Assets/Game/Data/{assetFileName}");
#endif
        GameplayController gc = FindAnyObjectByType<GameplayController>();
        if (gc != null)
        {
            if (data != null)
            {
                gc.InitializeLevel(data);
            }
            else if (isEndless)
            {
                gc.StartEndlessMode();
            }
            else if (gc.ActiveLevelData != null)
            {
                gc.InitializeLevel(gc.ActiveLevelData);
            }
        }

        if (GameManager.HasInstance)
        {
            GameManager.Instance.StartGame();
        }
        else if (uiManager != null)
        {
            uiManager.ShowPanel<GameplayHUDPanel>();
        }
    }

    private void OnBallKitsClicked()
    {
        if (uiManager != null)
        {
            uiManager.ShowPanel<BallKitShopPanel>(true);
        }
    }

    private void OnThemesClicked()
    {
        if (uiManager != null)
        {
            uiManager.ShowPanel<ThemeShopPanel>(true);
        }
    }

    private void OnSettingsClicked()
    {
        if (uiManager != null)
        {
            uiManager.ShowPanel<SettingsPanel>(true);
        }
    }

    private bool isSwitchingScene;

    private void OnSwitchGameClicked()
    {
        if (isSwitchingScene) return;
        isSwitchingScene = true;
        if (switchGameButton != null) switchGameButton.interactable = false;

        if (AdsManager.HasInstance)
        {
            AdsManager.Instance.SetBannerVisible(false);
        }

        StopAllCoroutines();
        StopIdleAnimations();
        DOTween.KillAll();
        Time.timeScale = 1f;

        const string targetScene = "GeometryBoxMaze";
        const string targetPath = "Assets/GeometryBoxMaze/Scenes/GeometryBoxMaze.unity";
        if (Application.CanStreamedLevelBeLoaded(targetScene))
        {
            SceneManager.LoadScene(targetScene, LoadSceneMode.Single);
            return;
        }

#if UNITY_EDITOR
        if (System.IO.File.Exists(targetPath))
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                targetPath, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        isSwitchingScene = false;
        if (switchGameButton != null) switchGameButton.interactable = true;
        Debug.LogWarning($"[MainMenuPanel] Scene '{targetScene}' not found in Build Settings.");
    }

    private void OnQuitClicked()
    {
        if (uiManager != null)
        {
            uiManager.ShowPopup(
                title: "Quit Game",
                message: "Are you sure you want to exit the game?",
                onConfirm: () =>
                {
                    if (GameManager.HasInstance)
                    {
                        GameManager.Instance.QuitGame();
                    }
                },
                onCancel: null,
                confirmText: "Yes",
                cancelText: "No"
            );
        }
    }
}