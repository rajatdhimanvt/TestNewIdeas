using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Production-grade Game Over / Defeat Panel.
/// Displays final score, best score, and provides options to Restart or return to Main Menu.
/// </summary>
public class GameOverPanel : UIBasePanel
{
    [Header("Header & Displays")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private TMP_Text highScoreText;

    [Header("Buttons")]
    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;

    private Button reviveButton;
    private TMP_Text reviveLabel;

    public override void Init(UIManager manager)
    {
        base.Init(manager);

        if (restartButton != null)
        {
            restartButton.onClick.AddListener(OnRestartClicked);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        EnsureReviveButton();
    }

    public override void OnShow()
    {
        base.OnShow();
        EnsureReviveButton();

        GameplayController gc = FindAnyObjectByType<GameplayController>();
        bool canRevive = false;
        if (gc != null)
        {
            bool wasDaily = gc.LastRunWasDailyChallenge;
            if (finalScoreText != null) finalScoreText.text = $"SCORE: {gc.CurrentScore}";

            if (wasDaily)
            {
                int rank = DailyChallengeManager.HasInstance ? DailyChallengeManager.Instance.GetPlayerRank() : 1;
                if (highScoreText != null) highScoreText.text = $"DAILY RANK #{rank}  •  +{gc.LastDailyCoinsEarned} COINS";
                if (titleText != null) titleText.text = "DAILY SEED DONE!";
                if (restartButton != null) restartButton.gameObject.SetActive(false);
            }
            else
            {
                canRevive = gc.CanReviveThisRun;
                if (highScoreText != null) highScoreText.text = $"BEST: {gc.HighScore}";
                if (restartButton != null) restartButton.gameObject.SetActive(true);
                if (titleText != null)
                {
                    if (gc.ActiveLevelData != null && gc.ActiveLevelData.gameMode == GameMode.Level)
                    {
                        titleText.text = "LEVEL FAILED";
                    }
                    else
                    {
                        titleText.text = "GAME OVER";
                    }
                }
            }
        }

        ApplyReviveButtonLayout(canRevive, gc);

        Transform windowBox = transform.Find("WindowBox");
        if (windowBox != null)
        {
            windowBox.DOKill();
            windowBox.localScale = Vector3.one * 0.72f;
            windowBox.DOScale(1f, 0.34f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
    }

    private void EnsureReviveButton()
    {
        if (reviveButton != null) return;

        Transform windowBox = transform.Find("WindowBox");
        if (windowBox == null) return;

        Transform existing = windowBox.Find("ReviveAdButton");
        if (existing != null)
        {
            reviveButton = existing.GetComponent<Button>();
            reviveLabel = existing.GetComponentInChildren<TMP_Text>(true);
            return;
        }

        GameObject btnObj;
        if (restartButton != null)
        {
            btnObj = Instantiate(restartButton.gameObject, windowBox, false);
            btnObj.name = "ReviveAdButton";
            reviveButton = btnObj.GetComponent<Button>();
            reviveButton.onClick.RemoveAllListeners();
            reviveLabel = btnObj.GetComponentInChildren<TMP_Text>(true);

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
                    img.color = new Color(0.96f, 0.64f, 0.12f, 1f);
                }
            }
        }
        else
        {
            btnObj = new GameObject("ReviveAdButton");
            btnObj.transform.SetParent(windowBox, false);
            btnObj.AddComponent<RectTransform>();
            Image img = btnObj.AddComponent<Image>();
            img.color = new Color(0.96f, 0.64f, 0.12f, 1f);
            reviveButton = btnObj.AddComponent<Button>();
            reviveButton.targetGraphic = img;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform trt = txtObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            reviveLabel = txtObj.AddComponent<TextMeshProUGUI>();
            BallMergeUITheme.ApplyFont(reviveLabel);
            reviveLabel.fontSize = 32f;
            reviveLabel.fontStyle = FontStyles.Bold;
            reviveLabel.color = Color.white;
            reviveLabel.alignment = TextAlignmentOptions.Center;
        }

        reviveButton.onClick.AddListener(OnReviveClicked);
        btnObj.SetActive(false);
    }

    private void ApplyReviveButtonLayout(bool showRevive, GameplayController gc)
    {
        if (reviveButton != null)
        {
            reviveButton.gameObject.SetActive(showRevive);
            reviveButton.transform.DOKill();
            reviveButton.transform.localScale = Vector3.one;

            if (showRevive)
            {
                if (reviveButton.transform is RectTransform rrt)
                {
                    rrt.anchoredPosition = new Vector2(0f, -74f);
                    rrt.sizeDelta = new Vector2(520f, 96f);
                }
                if (reviveLabel != null)
                {
                    bool isLevel = gc != null && gc.ActiveLevelData != null && gc.ActiveLevelData.gameMode == GameMode.Level;
                    reviveLabel.text = isLevel ? "REVIVE +5 DROPS (AD)" : "REVIVE & CONTINUE (AD)";
                }
                reviveButton.transform.DOScale(1.04f, 0.55f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(reviveButton.gameObject);
            }
        }

        if (restartButton != null && restartButton.transform is RectTransform resRt)
        {
            resRt.anchoredPosition = showRevive ? new Vector2(0f, -190f) : new Vector2(0f, -110f);
            resRt.sizeDelta = showRevive ? new Vector2(520f, 94f) : new Vector2(520f, 108f);
        }

        if (mainMenuButton != null && mainMenuButton.transform is RectTransform mmRt)
        {
            mmRt.anchoredPosition = showRevive ? new Vector2(0f, -302f) : new Vector2(0f, -246f);
            mmRt.sizeDelta = showRevive ? new Vector2(520f, 94f) : new Vector2(520f, 108f);
        }
    }

    private void OnReviveClicked()
    {
        GameEvents.OnPlaySFX?.Invoke("Click");
        AdsManager.EnsureInstance().ShowRewarded(AdPlacement.GameOverRevive, () =>
        {
            if (GameplayController.HasInstance && GameplayController.Instance.ReviveAfterAd())
            {
                if (uiManager != null)
                {
                    uiManager.ShowPanel<GameplayHUDPanel>();
                }
            }
        });
    }

    private void OnRestartClicked()
    {
        AdsManager.EnsureInstance().TryShowInterstitial(AdPlacement.ReplayInterstitial, ExecuteRestart);
    }

    private void ExecuteRestart()
    {
        if (uiManager != null)
        {
            uiManager.ShowPanel<GameplayHUDPanel>();
        }

        if (GameManager.HasInstance)
        {
            GameManager.Instance.RestartGame();
        }
    }

    private void OnMainMenuClicked()
    {
        if (uiManager != null)
        {
            uiManager.ShowPanel<MainMenuPanel>();
        }

        if (GameManager.HasInstance)
        {
            GameManager.Instance.ReturnToMainMenu();
        }
    }
}
