using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Production-grade Level Victory Panel.
/// Displays level completion victory banner, animated coin/unused-drop bonus breakdown,
/// milestone chest trigger, and options to play Next Level or Replay.
/// </summary>
public class LevelWinPanel : UIBasePanel
{
    [Header("Displays")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text starsText;
    [SerializeField] private Image[] starIcons;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text dropsUsedText;
    [SerializeField] private TMP_Text coinBonusText;

    [Header("Buttons")]
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private Button replayButton;
    [SerializeField] private Button mainMenuButton;

    private int currentLevelNumber = 1;
    private int currentWinRewardCoins = 0;
    private bool coinsDoubledThisWin = false;
    private Coroutine chestRoutine;
    private Button doubleCoinsButton;
    private TMP_Text doubleCoinsLabel;

    public override void Init(UIManager manager)
    {
        base.Init(manager);

        if (nextLevelButton != null)
        {
            nextLevelButton.onClick.AddListener(OnNextLevelClicked);
        }

        if (replayButton != null)
        {
            replayButton.onClick.AddListener(OnReplayClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }
    }

    public void SetupLevelWin(int levelNum, int finalScore, int dropsUsed, int stars)
    {
        currentLevelNumber = levelNum;

        if (titleText != null) titleText.text = $"LEVEL {levelNum} PASSED!";

        if (starsText != null)
        {
            starsText.text = $"{stars} / 3 STARS";
        }

        if (starIcons != null)
        {
            for (int i = 0; i < starIcons.Length; i++)
            {
                if (starIcons[i] != null)
                {
                    starIcons[i].color = i < stars
                        ? new Color(1f, 0.9f, 0.22f, 1f)
                        : new Color(0.22f, 0.26f, 0.35f, 0.65f);
                }
            }
        }

        if (scoreText != null) scoreText.text = $"FINAL SCORE: {finalScore}";
        if (dropsUsedText != null) dropsUsedText.text = $"DROPS USED: {dropsUsed}";
    }

    public override void OnShow()
    {
        base.OnShow();
        StopChestRoutine();
        coinsDoubledThisWin = false;
        currentWinRewardCoins = 0;

        GameplayController gc = FindAnyObjectByType<GameplayController>();
        if (gc != null && gc.ActiveLevelData != null)
        {
            currentLevelNumber = gc.ActiveLevelData.levelNumber;
            if (titleText != null) titleText.text = $"LEVEL {currentLevelNumber} PASSED!";
            if (scoreText != null) scoreText.text = $"FINAL SCORE: {gc.CurrentScore}";
            if (dropsUsedText != null) dropsUsedText.text = $"DROPS USED: {gc.TotalDropsUsed}";

            currentWinRewardCoins = gc.LastRewardSummary.totalCoinsEarned;
            ShowCoinBreakdown(gc.LastRewardSummary);
        }

        EnsureDoubleCoinsButton();
        RefreshDoubleCoinsButtonLayout();

        Transform windowBox = transform.Find("WindowBox");
        if (windowBox != null)
        {
            windowBox.DOKill();
            windowBox.localScale = Vector3.one * 0.72f;
            windowBox.DOScale(1f, 0.34f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        if (starsText != null)
        {
            starsText.transform.DOKill();
            starsText.transform.localScale = Vector3.zero;
            starsText.transform.DOScale(1f, 0.38f).SetDelay(0.14f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }

        if (starIcons != null)
        {
            for (int i = 0; i < starIcons.Length; i++)
            {
                if (starIcons[i] != null)
                {
                    starIcons[i].transform.DOKill();
                    starIcons[i].transform.localScale = Vector3.zero;
                    starIcons[i].transform.DOScale(1f, 0.34f).SetDelay(0.14f + i * 0.11f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
                }
            }
        }
    }

    public override void OnHide()
    {
        StopChestRoutine();
        base.OnHide();
    }

    private void ShowCoinBreakdown(LevelRewardSummary reward)
    {
        EnsureCoinBonusText();
        if (coinBonusText == null || reward.totalCoinsEarned <= 0) return;

        string detail = reward.unusedDrops > 0
            ? $"Base +{reward.baseLevelCoins}  |  {reward.unusedDrops} Drops x 20 = +{reward.unusedDropsBonusCoins}"
            : $"Level Reward";

        if (!reward.hasUnclaimedMilestoneChest &&
            PlayerDataManager.HasInstance &&
            PlayerDataManager.Instance.IsMilestoneLevel(reward.levelNumber) &&
            !PlayerDataManager.Instance.IsMilestoneChestClaimed(reward.levelNumber))
        {
            int earnedStars = PlayerDataManager.Instance.GetTotalStarsEarned(Mathf.Max(50, PlayerDataManager.Instance.HighestUnlockedLevel));
            int reqStars = PlayerDataManager.Instance.GetRequiredStarsForMilestone(reward.levelNumber);
            detail += $"  •  Chest Needs {earnedStars}/{reqStars}★";
        }

        int displayed = 0;
        int lastTick = -1;
        coinBonusText.text = $"{detail}\n+0 COINS";
        DOTween.To(() => displayed, v =>
        {
            displayed = v;
            coinBonusText.text = $"{detail}\n+{displayed:N0} COINS EARNED!";
            int step = displayed / 25;
            if (step > lastTick)
            {
                lastTick = step;
                GameEvents.OnPlaySFX?.Invoke("CoinTick");
            }
        }, reward.totalCoinsEarned, 0.75f).SetDelay(0.2f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);

        if (reward.hasUnclaimedMilestoneChest)
        {
            chestRoutine = StartCoroutine(DelayedMilestoneChestRoutine(reward.levelNumber));
        }
    }

    private IEnumerator DelayedMilestoneChestRoutine(int levelNum)
    {
        yield return new WaitForSecondsRealtime(0.85f);
        chestRoutine = null;
        MilestoneChestModal.Show(transform.root, levelNum);
    }

    private void StopChestRoutine()
    {
        if (chestRoutine != null)
        {
            StopCoroutine(chestRoutine);
            chestRoutine = null;
        }
    }

    private void EnsureCoinBonusText()
    {
        if (coinBonusText != null) return;
        Transform windowBox = transform.Find("WindowBox");
        if (windowBox == null) return;

        Transform existing = windowBox.Find("CoinBonusText");
        if (existing != null)
        {
            coinBonusText = existing.GetComponent<TMP_Text>();
            return;
        }

        GameObject obj = new GameObject("CoinBonusText");
        obj.transform.SetParent(windowBox, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, 22f);
        rt.sizeDelta = new Vector2(760f, 64f);

        coinBonusText = obj.AddComponent<TextMeshProUGUI>();
        if (scoreText != null && scoreText.font != null)
        {
            coinBonusText.font = scoreText.font;
        }
        else
        {
            BallMergeUITheme.ApplyFont(coinBonusText);
        }
        coinBonusText.fontSize = 23f;
        coinBonusText.fontStyle = FontStyles.Bold;
        coinBonusText.color = new Color(1f, 0.88f, 0.28f);
        coinBonusText.alignment = TextAlignmentOptions.Center;
    }

    private void EnsureDoubleCoinsButton()
    {
        if (doubleCoinsButton != null) return;

        Transform windowBox = transform.Find("WindowBox");
        if (windowBox == null) return;

        Transform existing = windowBox.Find("DoubleCoinsAdButton");
        if (existing != null)
        {
            doubleCoinsButton = existing.GetComponent<Button>();
            doubleCoinsLabel = existing.GetComponentInChildren<TMP_Text>(true);
            return;
        }

        GameObject btnObj;
        if (replayButton != null)
        {
            btnObj = Instantiate(replayButton.gameObject, windowBox, false);
            btnObj.name = "DoubleCoinsAdButton";
            doubleCoinsButton = btnObj.GetComponent<Button>();
            doubleCoinsButton.onClick.RemoveAllListeners();
            doubleCoinsLabel = btnObj.GetComponentInChildren<TMP_Text>(true);

            Image img = btnObj.GetComponent<Image>();
            Sprite goldCapsule = Resources.Load<Sprite>("BallMerge/UI/Btn_Capsule_Gold");
            if (img != null)
            {
                if (goldCapsule != null)
                {
                    img.sprite = goldCapsule;
                    img.color = Color.white;
                }
                else
                {
                    img.color = new Color(0.96f, 0.66f, 0.14f, 1f);
                }
            }
        }
        else
        {
            btnObj = new GameObject("DoubleCoinsAdButton");
            btnObj.transform.SetParent(windowBox, false);
            btnObj.AddComponent<RectTransform>();
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.96f, 0.66f, 0.14f, 1f);
            doubleCoinsButton = btnObj.AddComponent<Button>();
            doubleCoinsButton.targetGraphic = img;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform trt = txtObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            doubleCoinsLabel = txtObj.AddComponent<TextMeshProUGUI>();
            BallMergeUITheme.ApplyFont(doubleCoinsLabel);
            doubleCoinsLabel.fontSize = 28f;
            doubleCoinsLabel.fontStyle = FontStyles.Bold;
            doubleCoinsLabel.color = Color.white;
            doubleCoinsLabel.alignment = TextAlignmentOptions.Center;
        }

        doubleCoinsButton.onClick.AddListener(OnDoubleCoinsClicked);
    }

    private void RefreshDoubleCoinsButtonLayout()
    {
        bool showDouble = !coinsDoubledThisWin && currentWinRewardCoins > 0;
        if (doubleCoinsButton != null)
        {
            doubleCoinsButton.gameObject.SetActive(showDouble);
            doubleCoinsButton.transform.DOKill();
            doubleCoinsButton.transform.localScale = Vector3.one;
            if (showDouble)
            {
                if (doubleCoinsButton.transform is RectTransform drt)
                {
                    drt.anchoredPosition = new Vector2(0f, -72f);
                    drt.sizeDelta = new Vector2(520f, 84f);
                }
                if (doubleCoinsLabel != null)
                {
                    doubleCoinsLabel.text = $"2X COINS (+{currentWinRewardCoins:N0}) • AD";
                }
                doubleCoinsButton.transform.DOScale(1.04f, 0.52f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(doubleCoinsButton.gameObject);
            }
        }

        if (nextLevelButton != null && nextLevelButton.transform is RectTransform nrt)
        {
            nrt.anchoredPosition = showDouble ? new Vector2(0f, -172f) : new Vector2(0f, -125f);
            nrt.sizeDelta = showDouble ? new Vector2(520f, 90f) : new Vector2(520f, 102f);
        }
        if (replayButton != null && replayButton.transform is RectTransform rrt)
        {
            rrt.anchoredPosition = showDouble ? new Vector2(0f, -274f) : new Vector2(0f, -242f);
            rrt.sizeDelta = showDouble ? new Vector2(520f, 90f) : new Vector2(520f, 102f);
        }
        if (mainMenuButton != null && mainMenuButton.transform is RectTransform mrt)
        {
            mrt.anchoredPosition = showDouble ? new Vector2(0f, -376f) : new Vector2(0f, -359f);
            mrt.sizeDelta = showDouble ? new Vector2(520f, 90f) : new Vector2(520f, 102f);
        }
    }

    private void OnDoubleCoinsClicked()
    {
        if (coinsDoubledThisWin || currentWinRewardCoins <= 0) return;

        GameEvents.OnPlaySFX?.Invoke("Click");
        AdsManager.EnsureInstance().ShowRewarded(AdPlacement.LevelWinDoubleCoins, () =>
        {
            coinsDoubledThisWin = true;
            if (PlayerDataManager.HasInstance)
            {
                PlayerDataManager.Instance.AddCoins(currentWinRewardCoins);
            }
            if (coinBonusText != null)
            {
                coinBonusText.text = $"2X AD BONUS!\n+{(currentWinRewardCoins * 2):N0} TOTAL COINS!";
                coinBonusText.transform.DOKill();
                coinBonusText.transform.DOPunchScale(Vector3.one * 0.16f, 0.28f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
            }
            GameEvents.OnPlaySFX?.Invoke("MissionDone");
            GameEvents.OnShowToast?.Invoke($"2X BONUS! +{currentWinRewardCoins:N0} EXTRA COINS!");
            RefreshDoubleCoinsButtonLayout();
        });
    }

    private void OnNextLevelClicked()
    {
        StopChestRoutine();
        AdsManager.EnsureInstance().TryShowInterstitial(AdPlacement.LevelCompleteInterstitial, ExecuteNextLevel);
    }

    private void ExecuteNextLevel()
    {
        Debug.Log("[LevelWinPanel] Next level clicked.");
        currentLevelNumber++;

        if (uiManager != null)
        {
            uiManager.HidePanel<LevelWinPanel>();
        }

        if (GameplayController.HasInstance)
        {
            GameplayController.Instance.StartLevelMode(currentLevelNumber);
        }

        if (GameManager.HasInstance)
        {
            GameManager.Instance.RestartGame();
        }
        else if (uiManager != null)
        {
            uiManager.ShowPanel<GameplayHUDPanel>();
        }
    }

    private void OnReplayClicked()
    {
        StopChestRoutine();
        AdsManager.EnsureInstance().TryShowInterstitial(AdPlacement.ReplayInterstitial, ExecuteReplay);
    }

    private void ExecuteReplay()
    {
        if (uiManager != null)
        {
            uiManager.HidePanel<LevelWinPanel>();
        }

        if (GameManager.HasInstance)
        {
            GameManager.Instance.RestartGame();
        }
        else if (uiManager != null)
        {
            uiManager.ShowPanel<GameplayHUDPanel>();
        }
    }

    private void OnMainMenuClicked()
    {
        StopChestRoutine();
        if (uiManager != null)
        {
            uiManager.HidePanel<LevelWinPanel>();
        }

        if (GameManager.HasInstance)
        {
            GameManager.Instance.ReturnToMainMenu();
        }
        else if (uiManager != null)
        {
            uiManager.ShowPanel<MainMenuPanel>();
        }
    }
}
