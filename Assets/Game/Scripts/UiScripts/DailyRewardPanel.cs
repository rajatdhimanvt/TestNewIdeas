using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel managing Daily Login Streak Rewards (7-Day Visual Strip) and physics-animated Lucky Spin Wheel.
/// Aligns winning prize slices with the 6-slice wheel artwork and awards coin payouts.
/// </summary>
public class DailyRewardPanel : UIBasePanel
{
    private struct SpinSegment
    {
        public string label;
        public int coinReward;
        public float wheelCenterCW; // Clockwise angle from top (12 o'clock) on SpinWheel_6Slice

        public SpinSegment(string lbl, int coins, float cwAngle)
        {
            label = lbl;
            coinReward = coins;
            wheelCenterCW = cwAngle;
        }
    }

    [Header("Spin Wheel Visuals")]
    [SerializeField] private Transform wheelTransform;
    [SerializeField] private Button spinButton;
    [SerializeField] private TMP_Text spinButtonText;
    [SerializeField] private TMP_Text statusText;

    [Header("Daily Streak Header & 7-Day Cards")]
    [SerializeField] private TMP_Text streakDayText;
    [SerializeField] private Button claimStreakButton;
    [SerializeField] private TMP_Text claimStreakText;
    [SerializeField] private Image[] dayCardBackgrounds;
    [SerializeField] private GameObject[] dayClaimedChecks;
    [SerializeField] private GameObject[] dayActiveHighlights;
    [SerializeField] private TMP_Text[] dayRewardTexts;

    [Header("Navigation")]
    [SerializeField] private Button closeButton;

    private bool isSpinning = false;
    private Button adSpinButton;
    private TMP_Text adSpinButtonText;

    // Matches SpinWheel_6Slice.png clockwise from top:
    // 0: Purple (100), 60: Cyan (150), 120: Green (200), 180: Coral (50), 240: Orange (500), 300: Gold Stars (1,000!)
    private readonly SpinSegment[] segments = new SpinSegment[]
    {
        new SpinSegment("100 COINS", 100, 0f),
        new SpinSegment("150 COINS", 150, 60f),
        new SpinSegment("200 COINS", 200, 120f),
        new SpinSegment("50 COINS", 50, 180f),
        new SpinSegment("500 COINS", 500, 240f),
        new SpinSegment("1,000 JACKPOT!", 1000, 300f)
    };

    private readonly int[] dailyStreakCoins = new int[] { 50, 50, 50, 200, 300, 600, 1000 };

    private static readonly Color[] dayCardPalette = new Color[]
    {
        new Color(0.24f, 0.54f, 0.88f, 1f),
        new Color(0.32f, 0.44f, 0.80f, 1f),
        new Color(0.18f, 0.64f, 0.56f, 1f),
        new Color(1.00f, 0.72f, 0.16f, 1f),
        new Color(0.92f, 0.34f, 0.36f, 1f),
        new Color(0.68f, 0.28f, 0.90f, 1f),
        new Color(1.00f, 0.78f, 0.14f, 1f)
    };

    public override void Init(UIManager manager)
    {
        base.Init(manager);

        if (spinButton != null)
        {
            spinButton.onClick.AddListener(OnSpinClicked);
        }

        if (claimStreakButton != null)
        {
            claimStreakButton.onClick.AddListener(OnClaimStreakClicked);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(OnCloseClicked);
        }
    }

    public override void OnShow()
    {
        base.OnShow();
        RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        if (!PlayerDataManager.HasInstance) return;

        int currentStreak = PlayerDataManager.Instance.GetDailyStreak();
        int nextStreakDay = (currentStreak % 7) + 1;
        int dayCoins = dailyStreakCoins[nextStreakDay - 1];
        bool canClaimStreak = PlayerDataManager.Instance.CanClaimDailyReward();

        if (streakDayText != null)
        {
            streakDayText.text = canClaimStreak
                ? $"DAY {nextStreakDay} REWARD: +{dayCoins:N0} COINS"
                : $"STREAK DAY {currentStreak} CLAIMED!";
        }

        if (claimStreakButton != null)
        {
            claimStreakButton.interactable = canClaimStreak;
        }

        if (claimStreakText != null)
        {
            claimStreakText.text = canClaimStreak ? "CLAIM REWARD" : "CLAIMED TODAY";
        }

        RefreshSevenDayCards(currentStreak, nextStreakDay, canClaimStreak);

        bool canFreeSpin = PlayerDataManager.Instance.CanFreeSpin();
        EnsureAdSpinButton();

        if (spinButtonText != null)
        {
            spinButtonText.text = canFreeSpin ? "FREE SPIN!" : "SPIN (100)";
        }

        if (spinButton != null && spinButton.transform is RectTransform srt)
        {
            srt.anchoredPosition = canFreeSpin ? new Vector2(0f, -295f) : new Vector2(-145f, -295f);
            srt.sizeDelta = canFreeSpin ? new Vector2(490f, 114f) : new Vector2(255f, 102f);
        }

        if (adSpinButton != null)
        {
            adSpinButton.gameObject.SetActive(!canFreeSpin);
            adSpinButton.interactable = !isSpinning;
        }

        if (statusText != null)
        {
            statusText.text = canFreeSpin
                ? "Daily Free Spin & Login Reward Ready!"
                : "Watch Ad for a Free Spin or use 100 Coins!";
        }
    }

    private void EnsureAdSpinButton()
    {
        if (adSpinButton != null || spinButton == null) return;

        Transform parent = spinButton.transform.parent;
        Transform existing = parent.Find("FreeAdSpinButton");
        if (existing != null)
        {
            adSpinButton = existing.GetComponent<Button>();
            adSpinButtonText = existing.GetComponentInChildren<TMP_Text>(true);
            return;
        }

        GameObject go = Instantiate(spinButton.gameObject, parent, false);
        go.name = "FreeAdSpinButton";
        if (go.transform is RectTransform rt)
        {
            rt.anchoredPosition = new Vector2(145f, -295f);
            rt.sizeDelta = new Vector2(275f, 102f);
        }

        adSpinButton = go.GetComponent<Button>();
        adSpinButton.onClick.RemoveAllListeners();
        adSpinButton.onClick.AddListener(OnFreeAdSpinClicked);

        Image img = go.GetComponent<Image>();
        Sprite greenCapsule = Resources.Load<Sprite>("BallMerge/UI/Btn_Capsule_Green");
        if (img != null)
        {
            if (greenCapsule != null)
            {
                img.sprite = greenCapsule;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.18f, 0.78f, 0.38f, 1f);
            }
        }

        adSpinButtonText = go.GetComponentInChildren<TMP_Text>(true);
        if (adSpinButtonText != null)
        {
            adSpinButtonText.fontSize = 30f;
            adSpinButtonText.text = "FREE (AD)";
        }
    }

    private void OnFreeAdSpinClicked()
    {
        if (isSpinning) return;
        GameEvents.OnPlaySFX?.Invoke("Click");
        AdsManager.EnsureInstance().ShowRewarded(AdPlacement.DailyExtraSpin, () =>
        {
            if (!isSpinning)
            {
                StartCoroutine(SpinWheelRoutine());
            }
        });
    }

    private void RefreshSevenDayCards(int currentStreak, int nextStreakDay, bool canClaimToday)
    {
        int completedCount = canClaimToday ? (nextStreakDay - 1) : ((currentStreak - 1) % 7 + 1);
        if (currentStreak <= 0 && canClaimToday) completedCount = 0;

        for (int i = 0; i < 7; i++)
        {
            bool isClaimed = i < completedCount;
            bool isActiveToday = canClaimToday && (i == nextStreakDay - 1);

            if (dayRewardTexts != null && i < dayRewardTexts.Length && dayRewardTexts[i] != null)
            {
                dayRewardTexts[i].text = dailyStreakCoins[i].ToString("N0");
            }

            if (dayClaimedChecks != null && i < dayClaimedChecks.Length && dayClaimedChecks[i] != null)
            {
                dayClaimedChecks[i].SetActive(isClaimed);
            }

            if (dayActiveHighlights != null && i < dayActiveHighlights.Length && dayActiveHighlights[i] != null)
            {
                dayActiveHighlights[i].SetActive(isActiveToday);
                dayActiveHighlights[i].transform.DOKill();
                if (isActiveToday)
                {
                    dayActiveHighlights[i].transform.localScale = Vector3.one;
                    dayActiveHighlights[i].transform.DOScale(1.04f, 0.55f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject);
                }
            }

            if (dayCardBackgrounds != null && i < dayCardBackgrounds.Length && dayCardBackgrounds[i] != null)
            {
                Color baseCol = dayCardPalette[i];
                dayCardBackgrounds[i].color = isClaimed
                    ? new Color(baseCol.r * 0.62f, baseCol.g * 0.68f, baseCol.b * 0.72f, 0.92f)
                    : baseCol;
            }
        }
    }

    private void OnClaimStreakClicked()
    {
        if (!PlayerDataManager.HasInstance) return;

        if (PlayerDataManager.Instance.CanClaimDailyReward())
        {
            int currentStreak = PlayerDataManager.Instance.GetDailyStreak();
            int nextStreakDay = (currentStreak % 7) + 1;
            int coins = dailyStreakCoins[nextStreakDay - 1];

            PlayerDataManager.Instance.ClaimDailyReward(nextStreakDay, coins);
            RefreshDisplay();

            if (uiManager != null)
            {
                uiManager.ShowPopup("Streak Claimed!", $"Claimed Day {nextStreakDay} login reward: +{coins:N0} Coins!");
            }
        }
    }

    private void OnSpinClicked()
    {
        if (isSpinning || !PlayerDataManager.HasInstance) return;

        bool canFreeSpin = PlayerDataManager.Instance.CanFreeSpin();

        if (!canFreeSpin)
        {
            if (!PlayerDataManager.Instance.DeductCoins(100))
            {
                if (uiManager != null)
                {
                    uiManager.ShowPopup("Insufficient Coins", "You need 100 Coins to spin again!");
                }
                return;
            }
        }
        else
        {
            PlayerDataManager.Instance.RecordFreeSpin();
        }

        StartCoroutine(SpinWheelRoutine());
    }

    private IEnumerator SpinWheelRoutine()
    {
        isSpinning = true;
        if (spinButton != null) spinButton.interactable = false;
        if (adSpinButton != null) adSpinButton.interactable = false;

        int selectedIndex = Random.Range(0, segments.Length);
        SpinSegment winningSegment = segments[selectedIndex];

        float startAngle = wheelTransform != null ? wheelTransform.eulerAngles.z : 0f;
        float startMod = Mathf.Repeat(startAngle, 360f);
        float targetMod = Mathf.Repeat(winningSegment.wheelCenterCW, 360f);
        float deltaMod = Mathf.Repeat(targetMod - startMod, 360f);
        float jitter = Random.Range(-14f, 14f);
        float totalRotation = (360f * 5f) + deltaMod + jitter;

        float duration = 4.0f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easeOut = 1.0f - Mathf.Pow(1.0f - t, 3);
            float currentAngle = startAngle + (totalRotation * easeOut);

            if (wheelTransform != null)
            {
                wheelTransform.rotation = Quaternion.Euler(0, 0, currentAngle);
            }

            yield return null;
        }

        if (wheelTransform != null)
        {
            wheelTransform.rotation = Quaternion.Euler(0, 0, startAngle + totalRotation);
        }

        PlayerDataManager.Instance.AddCoins(winningSegment.coinReward);
        GameEvents.OnPlaySFX?.Invoke("ChestOpen");

        yield return new WaitForSeconds(0.3f);

        isSpinning = false;
        if (spinButton != null) spinButton.interactable = true;

        RefreshDisplay();

        if (uiManager != null)
        {
            uiManager.ShowPopup("JACKPOT WINNER!", $"You won {winningSegment.label} from the Lucky Wheel!");
        }
    }

    private void OnCloseClicked()
    {
        if (isSpinning) return;

        if (uiManager != null)
        {
            uiManager.HidePanel<DailyRewardPanel>();
        }
    }
}
