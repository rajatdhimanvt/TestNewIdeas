using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Production-grade Pause UI Panel.
/// Provides options to Resume gameplay, Restart level, open Settings, or return to Main Menu.
/// </summary>
public class PausePanel : UIBasePanel
{
    [Header("Header")]
    [SerializeField] private TMP_Text titleText;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button mainMenuButton;

    private Button missionsButton;
    private TMP_Text missionsButtonLabel;

    public override void Init(UIManager manager)
    {
        base.Init(manager);
        showBackgroundDim = true;
        animateScale = true;

        if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
        if (restartButton != null) restartButton.onClick.AddListener(OnRestartClicked);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        EnsureMissionsButton();
    }

    public override void OnShow()
    {
        base.OnShow();
        EnsureMissionsButton();

        GameplayController gc = FindAnyObjectByType<GameplayController>();
        if (gc != null && titleText != null)
        {
            if (gc.ActiveLevelData != null && gc.ActiveLevelData.isDailyChallenge)
            {
                titleText.text = "DAILY CHALLENGE PAUSED";
            }
            else if (gc.ActiveLevelData != null && gc.ActiveLevelData.gameMode == GameMode.Level)
            {
                titleText.text = $"LEVEL {gc.ActiveLevelData.levelNumber} PAUSED";
            }
            else
            {
                titleText.text = "GAME PAUSED";
            }
        }

        if (missionsButtonLabel != null)
        {
            int claimable = MissionManager.EnsureInstance().GetClaimableCount();
            missionsButtonLabel.text = claimable > 0 ? $"MISSIONS ({claimable} CLAIM!)" : "MINI MISSIONS";
        }
    }

    private void EnsureMissionsButton()
    {
        if (missionsButton != null) return;
        Transform windowBox = transform.Find("WindowBox");
        Transform parentTf = windowBox != null ? windowBox : transform;

        Transform existing = parentTf.Find("MissionsButton");
        if (existing != null)
        {
            missionsButton = existing.GetComponent<Button>();
            missionsButtonLabel = existing.GetComponentInChildren<TMP_Text>(true);
            return;
        }

        GameObject template = settingsButton != null ? settingsButton.gameObject : (mainMenuButton != null ? mainMenuButton.gameObject : null);
        GameObject btnObj;
        if (template != null)
        {
            btnObj = Instantiate(template, parentTf, false);
            btnObj.name = "MissionsButton";
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = new Vector2(0f, -347f);
                rt.sizeDelta = new Vector2(540f, 100f);
            }
            Image bg = btnObj.GetComponent<Image>();
            if (bg != null) bg.color = new Color(0.44f, 0.24f, 0.78f, 1f);

            Transform iconTf = btnObj.transform.Find("Icon");
            if (iconTf != null) iconTf.gameObject.SetActive(false);

            missionsButton = btnObj.GetComponent<Button>();
            missionsButton.onClick.RemoveAllListeners();

            missionsButtonLabel = btnObj.GetComponentInChildren<TMP_Text>(true);
            if (missionsButtonLabel != null)
            {
                if (missionsButtonLabel.transform is RectTransform lrt)
                {
                    lrt.anchoredPosition = Vector2.zero;
                }
                missionsButtonLabel.alignment = TextAlignmentOptions.Center;
                missionsButtonLabel.text = "MINI MISSIONS";
            }
        }
        else
        {
            btnObj = new GameObject("MissionsButton");
            btnObj.transform.SetParent(parentTf, false);
            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, -347f);
            rt.sizeDelta = new Vector2(540f, 100f);
            Image bg = btnObj.AddComponent<Image>();
            bg.color = new Color(0.44f, 0.24f, 0.78f, 1f);
            missionsButton = btnObj.AddComponent<Button>();
            missionsButton.targetGraphic = bg;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            RectTransform trt = txtObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            missionsButtonLabel = txtObj.AddComponent<TextMeshProUGUI>();
            BallMergeUITheme.ApplyFont(missionsButtonLabel);
            missionsButtonLabel.text = "MINI MISSIONS";
            missionsButtonLabel.fontSize = 32f;
            missionsButtonLabel.fontStyle = FontStyles.Bold;
            missionsButtonLabel.color = Color.white;
            missionsButtonLabel.alignment = TextAlignmentOptions.Center;
        }

        missionsButton.onClick.AddListener(() =>
        {
            GameEvents.OnPlaySFX?.Invoke("Click");
            MissionsModal.Show(transform.root, () =>
            {
                if (missionsButtonLabel != null)
                {
                    int claimable = MissionManager.EnsureInstance().GetClaimableCount();
                    missionsButtonLabel.text = claimable > 0 ? $"MISSIONS ({claimable} CLAIM!)" : "MINI MISSIONS";
                }
            });
        });
    }

    private void OnResumeClicked()
    {
        if (GameManager.HasInstance)
        {
            GameManager.Instance.SetPause(false);
        }

        if (uiManager != null)
        {
            uiManager.ShowPanel<GameplayHUDPanel>();
        }
    }

    private void OnRestartClicked()
    {
        if (GameManager.HasInstance)
        {
            GameManager.Instance.RestartGame();
        }
    }

    private void OnSettingsClicked()
    {
        if (uiManager != null)
        {
            uiManager.ShowPanel<SettingsPanel>(true);
        }
    }

    private void OnMainMenuClicked()
    {
        if (GameManager.HasInstance)
        {
            GameManager.Instance.SetPause(false);
            GameManager.Instance.ReturnToMainMenu();
        }
    }
}
