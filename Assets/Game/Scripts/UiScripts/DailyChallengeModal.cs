using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactive Daily Seeded Challenge modal accessible from MainMenuPanel.
/// Displays today's UTC seed, countdown timer, fixed 25-drop rules,
/// Today's Daily Leaderboard (highlighting player score/rank), and PLAY button.
/// </summary>
public class DailyChallengeModal : MonoBehaviour
{
    private static DailyChallengeModal activeModal;

    private GameObject overlayObj;
    private Transform cardTransform;
    private TMP_Text dateSeedText;
    private TMP_Text timerText;
    private TMP_Text statusBannerText;
    private Transform leaderboardContainer;
    private Button playButton;
    private TMP_Text playButtonLabel;
    private Image playButtonImage;

    private float nextTimerRefresh = 0f;

    public static void Show(Transform canvasRoot)
    {
        if (canvasRoot == null)
        {
            Canvas anyCanvas = FindAnyObjectByType<Canvas>();
            if (anyCanvas == null) return;
            canvasRoot = anyCanvas.transform;
        }

        if (activeModal == null)
        {
            GameObject host = new GameObject("DailyChallengeModal");
            host.transform.SetParent(canvasRoot, false);
            RectTransform rt = host.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            activeModal = host.AddComponent<DailyChallengeModal>();
            activeModal.BuildUI(host);
        }
        else if (activeModal.transform.parent != canvasRoot)
        {
            activeModal.transform.SetParent(canvasRoot, false);
        }

        activeModal.transform.SetAsLastSibling();
        activeModal.Open();
    }

    private void Update()
    {
        if (overlayObj == null || !overlayObj.activeSelf) return;
        if (Time.unscaledTime >= nextTimerRefresh)
        {
            nextTimerRefresh = Time.unscaledTime + 1f;
            if (timerText != null)
            {
                DailyChallengeManager dm = DailyChallengeManager.EnsureInstance();
                timerText.text = $"RESETS IN: {dm.GetTimeUntilNextChallengeFormatted()}";
            }
        }
    }

    private void BuildUI(GameObject root)
    {
        overlayObj = new GameObject("DimOverlay");
        overlayObj.transform.SetParent(root.transform, false);
        RectTransform dimRt = overlayObj.AddComponent<RectTransform>();
        dimRt.anchorMin = Vector2.zero;
        dimRt.anchorMax = Vector2.one;
        dimRt.offsetMin = Vector2.zero;
        dimRt.offsetMax = Vector2.zero;
        Image dimImg = overlayObj.AddComponent<Image>();
        dimImg.color = new Color(0.03f, 0.05f, 0.11f, 0.84f);

        GameObject card = new GameObject("ModalCard");
        card.transform.SetParent(overlayObj.transform, false);
        cardTransform = card.transform;
        RectTransform crt = card.AddComponent<RectTransform>();
        crt.anchoredPosition = Vector2.zero;
        crt.sizeDelta = new Vector2(920f, 1340f);
        Image cardImg = card.AddComponent<Image>();
        cardImg.sprite = BallMergeUITheme.GetCircleSprite();
        cardImg.sprite = null;
        cardImg.color = new Color(0.09f, 0.12f, 0.21f, 0.98f);

        Outline cardOutline = card.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.28f, 0.72f, 1f, 0.9f);
        cardOutline.effectDistance = new Vector2(4f, -4f);

        // Header Strip
        GameObject headerObj = new GameObject("HeaderStrip");
        headerObj.transform.SetParent(card.transform, false);
        RectTransform hrt = headerObj.AddComponent<RectTransform>();
        hrt.anchoredPosition = new Vector2(0f, 605f);
        hrt.sizeDelta = new Vector2(880f, 100f);
        Image headerImg = headerObj.AddComponent<Image>();
        headerImg.color = new Color(0.14f, 0.24f, 0.44f, 1f);

        TMP_Text titleTxt = CreateText(headerObj.transform, "Title", "DAILY SEEDED CHALLENGE", 42f, Color.white, new Vector2(0f, 0f), new Vector2(760f, 70f));
        titleTxt.fontStyle = FontStyles.Bold;

        // Close X Button
        Button closeBtn = CreateButton(headerObj.transform, "CloseBtn", "X", new Color(0.82f, 0.22f, 0.28f, 1f), new Vector2(390f, 0f), new Vector2(74f, 74f), out _);
        closeBtn.onClick.AddListener(Close);

        // Info & Seed Box
        GameObject infoBox = new GameObject("SeedInfoBox");
        infoBox.transform.SetParent(card.transform, false);
        RectTransform irt = infoBox.AddComponent<RectTransform>();
        irt.anchoredPosition = new Vector2(0f, 465f);
        irt.sizeDelta = new Vector2(860f, 145f);
        Image infoImg = infoBox.AddComponent<Image>();
        infoImg.color = new Color(0.13f, 0.17f, 0.29f, 1f);

        dateSeedText = CreateText(infoBox.transform, "DateSeedText", "SEED #20261201", 30f, new Color(1f, 0.85f, 0.24f), new Vector2(0f, 38f), new Vector2(820f, 42f));
        CreateText(infoBox.transform, "RulesText", "SAME BALL SEQUENCE  •  SAME BLOCKS  •  25 DROPS  •  1 ATTEMPT/DAY", 22f, new Color(0.78f, 0.88f, 1f), new Vector2(0f, -2f), new Vector2(820f, 36f));
        timerText = CreateText(infoBox.transform, "TimerText", "RESETS IN: 12h 00m 00s", 24f, new Color(0.45f, 0.95f, 0.65f), new Vector2(0f, -42f), new Vector2(820f, 36f));

        // Player Status Pill
        GameObject statusObj = new GameObject("StatusBanner");
        statusObj.transform.SetParent(card.transform, false);
        RectTransform srt = statusObj.AddComponent<RectTransform>();
        srt.anchoredPosition = new Vector2(0f, 355f);
        srt.sizeDelta = new Vector2(860f, 54f);
        Image statusImg = statusObj.AddComponent<Image>();
        statusImg.color = new Color(0.16f, 0.28f, 0.22f, 0.95f);
        statusBannerText = CreateText(statusObj.transform, "StatusText", "YOUR ATTEMPT IS READY!", 26f, new Color(0.55f, 1f, 0.62f), Vector2.zero, new Vector2(820f, 44f));

        // Leaderboard Title
        CreateText(card.transform, "LbTitle", "TODAY'S DAILY SEED LEADERBOARD", 28f, new Color(0.92f, 0.96f, 1f), new Vector2(0f, 292f), new Vector2(840f, 40f));

        // Leaderboard Container
        GameObject lbObj = new GameObject("LeaderboardContainer");
        lbObj.transform.SetParent(card.transform, false);
        RectTransform lrt = lbObj.AddComponent<RectTransform>();
        lrt.anchoredPosition = new Vector2(0f, -68f);
        lrt.sizeDelta = new Vector2(860f, 650f);
        Image lbBg = lbObj.AddComponent<Image>();
        lbBg.color = new Color(0.06f, 0.08f, 0.15f, 0.95f);

        VerticalLayoutGroup vlg = lbObj.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(18, 18, 14, 14);
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        leaderboardContainer = lbObj.transform;

        // Play & Close Buttons Footer
        playButton = CreateButton(card.transform, "PlayDailyBtn", "PLAY DAILY CHALLENGE", new Color(0.16f, 0.78f, 0.36f, 1f), new Vector2(0f, -490f), new Vector2(560f, 102f), out playButtonLabel);
        playButtonImage = playButton.GetComponent<Image>();
        playButton.onClick.AddListener(OnPlayDailyClicked);

        Button footerClose = CreateButton(card.transform, "BackBtn", "BACK", new Color(0.28f, 0.34f, 0.48f, 1f), new Vector2(0f, -600f), new Vector2(280f, 68f), out _);
        footerClose.onClick.AddListener(Close);
    }

    private void Open()
    {
        overlayObj.SetActive(true);
        RefreshData();

        if (cardTransform != null)
        {
            cardTransform.DOKill();
            cardTransform.localScale = Vector3.one * 0.76f;
            cardTransform.DOScale(1f, 0.28f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
    }

    private void RefreshData()
    {
        DailyChallengeManager dm = DailyChallengeManager.EnsureInstance();
        dateSeedText.text = $"{dm.GetTodaysDisplayDate()}   •   SEED #{dm.GetTodaysSeed()}";
        timerText.text = $"RESETS IN: {dm.GetTimeUntilNextChallengeFormatted()}";

        bool canAttempt = dm.CanAttemptToday;
        int bestScore = dm.GetTodaysBestScore();
        int rank = dm.GetPlayerRank();

        if (canAttempt)
        {
            statusBannerText.text = "DAILY ATTEMPT AVAILABLE (1 / 1 TODAY)";
            statusBannerText.color = new Color(0.45f, 1f, 0.62f);
            playButton.interactable = true;
            playButtonImage.color = new Color(0.16f, 0.78f, 0.36f, 1f);
            playButtonLabel.text = "PLAY DAILY CHALLENGE";
        }
        else
        {
            statusBannerText.text = $"TODAY'S SCORE: {bestScore:N0}   •   CURRENT RANK #{rank}";
            statusBannerText.color = new Color(1f, 0.85f, 0.25f);
            playButton.interactable = false;
            playButtonImage.color = new Color(0.28f, 0.32f, 0.40f, 0.9f);
            playButtonLabel.text = "ATTEMPT USED TODAY";
        }

        // Clear & populate leaderboard rows
        for (int i = leaderboardContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(leaderboardContainer.GetChild(i).gameObject);
        }

        List<DailyLeaderboardEntry> entries = dm.GetTodaysLeaderboard();
        int maxRows = Mathf.Min(10, entries.Count);
        for (int i = 0; i < maxRows; i++)
        {
            DailyLeaderboardEntry e = entries[i];
            CreateLeaderboardRow(leaderboardContainer, e);
        }
    }

    private static void CreateLeaderboardRow(Transform parent, DailyLeaderboardEntry entry)
    {
        GameObject row = new GameObject($"Row_{entry.rank}");
        row.transform.SetParent(parent, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(820f, 54f);

        Image bg = row.AddComponent<Image>();
        if (entry.isPlayer)
        {
            bg.color = new Color(0.16f, 0.46f, 0.28f, 0.98f);
        }
        else if (entry.rank <= 3)
        {
            bg.color = new Color(0.18f, 0.20f, 0.34f, 0.95f);
        }
        else
        {
            bg.color = new Color(0.11f, 0.14f, 0.23f, 0.9f);
        }

        Color rowColor = entry.isPlayer
            ? new Color(1f, 0.92f, 0.3f)
            : (entry.rank == 1 ? new Color(1f, 0.84f, 0.22f)
                : (entry.rank == 2 ? new Color(0.84f, 0.9f, 1f)
                    : (entry.rank == 3 ? new Color(1f, 0.65f, 0.38f) : Color.white)));

        TMP_Text rankTmp = CreateText(row.transform, "Rank", $"#{entry.rank}", 26f, rowColor, new Vector2(-335f, 0f), new Vector2(110f, 44f));
        rankTmp.alignment = TextAlignmentOptions.Left;

        TMP_Text nameTmp = CreateText(row.transform, "Name", entry.playerName, 26f, rowColor, new Vector2(-30f, 0f), new Vector2(420f, 44f));
        nameTmp.alignment = TextAlignmentOptions.Left;

        TMP_Text scoreTmp = CreateText(row.transform, "Score", entry.score.ToString("N0"), 26f, rowColor, new Vector2(280f, 0f), new Vector2(210f, 44f));
        scoreTmp.alignment = TextAlignmentOptions.Right;
    }

    private void OnPlayDailyClicked()
    {
        GameEvents.OnPlaySFX?.Invoke("Click");
        DailyChallengeManager dm = DailyChallengeManager.EnsureInstance();
        if (!dm.CanAttemptToday)
        {
            GameEvents.OnShowToast?.Invoke("Already attempted today! Come back tomorrow.");
            return;
        }

        Close();

        GameplayController gc = FindAnyObjectByType<GameplayController>();
        if (gc != null)
        {
            gc.StartDailyChallenge();
        }
        if (GameManager.HasInstance)
        {
            GameManager.Instance.StartGame();
        }
    }

    public void Close()
    {
        GameEvents.OnPlaySFX?.Invoke("Click");
        if (overlayObj != null)
        {
            overlayObj.SetActive(false);
        }
    }

    private static TMP_Text CreateText(Transform parent, string name, string text, float fontSize, Color color, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(tmp);
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateButton(Transform parent, string name, string label, Color bgColor, Vector2 pos, Vector2 size, out TMP_Text labelTmp)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.color = bgColor;
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        labelTmp = CreateText(go.transform, "Label", label, Mathf.Clamp(size.y * 0.36f, 22f, 34f), Color.white, Vector2.zero, size - new Vector2(18f, 10f));
        return btn;
    }
}
