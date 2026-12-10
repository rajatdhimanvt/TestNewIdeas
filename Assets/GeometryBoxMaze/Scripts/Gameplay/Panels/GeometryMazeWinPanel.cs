using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the Level Complete win card panel with its own Inspector references.
    /// </summary>
    public class GeometryMazeWinPanel : MonoBehaviour
    {
        [Header("Card & Rewards Display")]
        [SerializeField] private RectTransform winWindow;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private Image[] starIcons;
        [SerializeField] private TMP_Text coinsBadgeText;

        [Header("Action Buttons")]
        [SerializeField] private Button doubleAdButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextLabel;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button levelsButton;
        [SerializeField] private Button shareResultButton;
        [SerializeField] private TMP_Text shareResultLabel;

        private int lastEarnedStars = 3;
        private string currentSharePayload = string.Empty;
        private Coroutine starRevealRoutine;

        private void OnDisable()
        {
            if (starRevealRoutine != null)
            {
                StopCoroutine(starRevealRoutine);
                starRevealRoutine = null;
            }
        }

        public void CacheMissingRefsFromHierarchy()
        {
            if (winWindow == null) winWindow = transform.Find("WinWindow") as RectTransform;
            if (winWindow == null) return;

            if (titleText == null) titleText = winWindow.Find("WinTitleText")?.GetComponent<TMP_Text>();
            if (timeText == null) timeText = winWindow.Find("WinTimeText")?.GetComponent<TMP_Text>();
            if (coinsBadgeText == null) coinsBadgeText = winWindow.Find("WinCoinsBadge/Txt")?.GetComponent<TMP_Text>();
            if (doubleAdButton == null) doubleAdButton = winWindow.Find("DoubleCoinsAdBtn")?.GetComponent<Button>();
            if (nextButton == null) nextButton = winWindow.Find("NextButton")?.GetComponent<Button>();
            if (nextLabel == null && nextButton != null) nextLabel = nextButton.GetComponentInChildren<TMP_Text>(true);
            if (replayButton == null) replayButton = winWindow.Find("ReplayButton")?.GetComponent<Button>();
            if (levelsButton == null) levelsButton = winWindow.Find("LevelsButton")?.GetComponent<Button>();
            if (shareResultButton == null) shareResultButton = winWindow.Find("ShareResultBtn")?.GetComponent<Button>();
            if (shareResultLabel == null && shareResultButton != null) shareResultLabel = shareResultButton.GetComponentInChildren<TMP_Text>(true);

            if (starIcons == null || starIcons.Length < 3)
            {
                starIcons = new Image[3];
            }
            for (int i = 0; i < 3; i++)
            {
                if (starIcons[i] == null)
                {
                    starIcons[i] = winWindow.Find($"WinStar_{i + 1}")?.GetComponent<Image>();
                }
            }
        }

        public void RestyleAndBind(
            TMP_FontAsset font,
            Sprite pillSprite,
            Action onDoubleCoinsAd,
            Action onNextLevel,
            Action onReplay,
            Action onOpenLevelsMap,
            bool preserveExistingLayout = false,
            Action<string> onShareCopied = null)
        {
            CacheMissingRefsFromHierarchy();
            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: true);
            if (winWindow == null) return;

            Transform existingCoins = winWindow.Find("WinCoinsBadge");
            bool applyStyling = (!Application.isPlaying && !preserveExistingLayout) || existingCoins == null || doubleAdButton == null || shareResultButton == null;
            if (applyStyling)
            {
                winWindow.sizeDelta = new Vector2(900f, 1080f);
                Image bg = winWindow.GetComponent<Image>();
                if (bg != null) bg.color = GeometryMazeUIKit.PaperIvory;

                if (titleText != null)
                {
                    titleText.color = new Color(0.08f, 0.56f, 0.30f, 1f);
                    titleText.fontSize = 54f;
                }
                if (timeText != null)
                {
                    timeText.color = GeometryMazeUIKit.InkMuted;
                    timeText.fontSize = 30f;
                    timeText.rectTransform.sizeDelta = new Vector2(820f, 64f);
                }

                if (existingCoins == null)
                {
                    GameObject badge = GeometryMazeUIKit.CreateCard(winWindow, "WinCoinsBadge", new Vector2(0f, -12f), new Vector2(540f, 68f), pillSprite, new Color(0.98f, 0.92f, 0.72f, 1f));
                    coinsBadgeText = GeometryMazeUIKit.CreateText(badge.transform, "Txt", "+35 COINS EARNED", Vector2.zero, new Vector2(510f, 54f), 29f, new Color(0.62f, 0.38f, 0.04f, 1f), TextAlignmentOptions.Center, font);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(existingCoins, new Vector2(0f, -12f), new Vector2(540f, 68f));
                    if (coinsBadgeText != null)
                    {
                        coinsBadgeText.fontSize = 29f;
                        coinsBadgeText.rectTransform.sizeDelta = new Vector2(510f, 54f);
                    }
                }

                if (doubleAdButton == null)
                {
                    doubleAdButton = GeometryMazeUIKit.CreateButton(winWindow, "DoubleCoinsAdBtn", "2X COINS  •  WATCH AD", new Vector2(0f, -104f), new Vector2(540f, 92f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 29f, font, out _);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(doubleAdButton.transform, new Vector2(0f, -104f), new Vector2(540f, 92f));
                    TMP_Text adLbl = doubleAdButton.GetComponentInChildren<TMP_Text>(true);
                    if (adLbl != null) adLbl.fontSize = 29f;
                }

                if (nextButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(nextButton.transform, new Vector2(0f, -220f), new Vector2(540f, 104f));
                    if (nextLabel != null) nextLabel.fontSize = 33f;
                }
                if (replayButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(replayButton.transform, new Vector2(-144f, -342f), new Vector2(268f, 92f));
                    TMP_Text rLbl = replayButton.GetComponentInChildren<TMP_Text>(true);
                    if (rLbl != null) rLbl.fontSize = 29f;
                }
                if (levelsButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(levelsButton.transform, new Vector2(144f, -342f), new Vector2(268f, 92f));
                    TMP_Text lbl = levelsButton.GetComponentInChildren<TMP_Text>(true);
                    if (lbl != null)
                    {
                        lbl.text = "LEVELS";
                        lbl.fontSize = 29f;
                    }
                }

                if (shareResultButton == null)
                {
                    shareResultButton = GeometryMazeUIKit.CreateButton(
                        winWindow,
                        "ShareResultBtn",
                        "SHARE BEST TIME CARD",
                        new Vector2(0f, -220f),
                        new Vector2(540f, 94f),
                        pillSprite,
                        new Color(0.14f, 0.56f, 0.88f, 1f),
                        Color.white,
                        28f,
                        font,
                        out shareResultLabel);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(shareResultButton.transform, new Vector2(0f, -220f), new Vector2(540f, 94f));
                    if (shareResultLabel != null) shareResultLabel.fontSize = 28f;
                }
            }

            BindButton(doubleAdButton, onDoubleCoinsAd);
            BindButton(nextButton, onNextLevel);
            BindButton(replayButton, onReplay);
            BindButton(levelsButton, onOpenLevelsMap);
            if (shareResultButton != null)
            {
                shareResultButton.onClick.RemoveAllListeners();
                shareResultButton.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    if (!string.IsNullOrEmpty(currentSharePayload))
                    {
                        GUIUtility.systemCopyBuffer = currentSharePayload;
                    }
                    if (shareResultLabel != null) shareResultLabel.text = "COPIED TO CLIPBOARD!";
                    onShareCopied?.Invoke("DAILY RESULT COPIED!");
                });
            }
        }

        public void Show(
            GeometryMazeLevelData level,
            float timeTaken,
            int stars,
            int pinsCollected,
            int totalPins,
            int coinsEarned,
            bool hasNextLevel,
            bool isCleanRun = false,
            GeometryMazeManager.PlayMode playMode = GeometryMazeManager.PlayMode.Campaign,
            bool allPinsCollected = false)
        {
            if (titleText != null && level != null)
            {
                if (playMode == GeometryMazeManager.PlayMode.TutorialPractice)
                {
                    titleText.text = "TRAINING COMPLETE!";
                    titleText.color = new Color(0.08f, 0.56f, 0.30f, 1f);
                }
                else if (playMode == GeometryMazeManager.PlayMode.DailyChallenge)
                {
                    GeometryMazeProgress.GetDailyTargetTimes(level, out float goldSec, out float silverSec);
                    GeometryMazeProgress.DailyMedalRank medal = GeometryMazeProgress.GetDailyRankForTime(timeTaken, goldSec, silverSec);
                    string rankTag = GeometryMazeProgress.GetDailyRankLabel(medal);
                    titleText.text = $"DAILY MAZE • {rankTag}!";
                    titleText.color = medal == GeometryMazeProgress.DailyMedalRank.Gold
                        ? new Color(0.84f, 0.54f, 0.04f, 1f)
                        : (medal == GeometryMazeProgress.DailyMedalRank.Silver
                            ? new Color(0.30f, 0.42f, 0.56f, 1f)
                            : new Color(0.68f, 0.38f, 0.14f, 1f));
                }
                else if (playMode == GeometryMazeManager.PlayMode.EndlessStreak)
                {
                    titleText.text = $"{level.levelName} CLEARED!";
                    titleText.color = new Color(0.08f, 0.56f, 0.30f, 1f);
                }
                else
                {
                    titleText.text = hasNextLevel ? $"LEVEL {level.levelNumber} CLEARED!" : "ALL TRAYS MASTERED!";
                    titleText.color = new Color(0.08f, 0.56f, 0.30f, 1f);
                }
            }
            if (timeText != null)
            {
                if (playMode == GeometryMazeManager.PlayMode.DailyChallenge && level != null)
                {
                    GeometryMazeProgress.GetDailyTargetTimes(level, out float goldSec, out float silverSec);
                    float bestToday = GeometryMazeProgress.GetTodayDailyBestTime();
                    timeText.text = $"TIME: {timeTaken:0.0}s (BEST {bestToday:0.0}s)  •  GOLD <= {goldSec:0}s | SILVER <= {silverSec:0}s";
                }
                else
                {
                    string pinTag = allPinsCollected ? "  •  ALL PINS!" : string.Empty;
                    string cleanTag = isCleanRun ? "  •  CLEAN RUN!" : string.Empty;
                    timeText.text = totalPins > 0
                        ? $"TIME: {timeTaken:0.0}s  •  PINS: {pinsCollected}/{totalPins}{pinTag}  •  {stars}/3 STARS{cleanTag}"
                        : $"TIME: {timeTaken:0.0}s  •  {stars} / 3 STARS{cleanTag}";
                }
            }
            if (shareResultButton != null)
            {
                bool showShare = playMode == GeometryMazeManager.PlayMode.DailyChallenge && level != null;
                shareResultButton.gameObject.SetActive(showShare);
                if (showShare)
                {
                    currentSharePayload = GeometryMazeProgress.FormatDailyShareText(level, timeTaken);
                    if (shareResultLabel != null) shareResultLabel.text = "SHARE BEST TIME CARD";
                }
                else
                {
                    currentSharePayload = string.Empty;
                }
            }
            if (coinsBadgeText != null)
            {
                coinsBadgeText.text = allPinsCollected
                    ? $"+{coinsEarned} COINS  •  ALL PINS BADGE!"
                    : $"+{coinsEarned} COINS EARNED";
            }
            if (doubleAdButton != null)
            {
                doubleAdButton.gameObject.SetActive(coinsEarned > 0);
            }

            if (nextButton != null)
            {
                if (nextLabel != null)
                {
                    nextLabel.text = playMode == GeometryMazeManager.PlayMode.TutorialPractice
                        ? "START LEVEL 1"
                        : (playMode == GeometryMazeManager.PlayMode.EndlessStreak ? "NEXT STREAK" : "NEXT LEVEL");
                }
                nextButton.gameObject.SetActive(hasNextLevel);
            }

            lastEarnedStars = Mathf.Clamp(stars, 0, 3);
            if (starIcons != null)
            {
                for (int i = 0; i < starIcons.Length; i++)
                {
                    if (starIcons[i] != null)
                    {
                        bool earned = i < lastEarnedStars;
                        starIcons[i].transform.localScale = Vector3.one;
                        starIcons[i].color = (!Application.isPlaying && earned)
                            ? GeometryMazeUIKit.GoldStar
                            : new Color(0.55f, 0.60f, 0.68f, 0.45f);
                    }
                }
            }
        }

        public void SetCoinsDoubled(int newTotalCoins)
        {
            if (coinsBadgeText != null)
            {
                coinsBadgeText.text = $"DOUBLED! +{newTotalCoins} COINS";
            }
            if (doubleAdButton != null)
            {
                doubleAdButton.gameObject.SetActive(false);
            }
        }

        public void PopOpen()
        {
            GeometryMazeUIKit.PopOpenCard(winWindow);
            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                GeometryMazeAudio.PlayVictoryFanfare(lastEarnedStars);
                if (starRevealRoutine != null) StopCoroutine(starRevealRoutine);
                starRevealRoutine = StartCoroutine(PlayVictoryStarsRoutine());
            }
        }

        private IEnumerator PlayVictoryStarsRoutine()
        {
            Color dimStar = new Color(0.55f, 0.60f, 0.68f, 0.45f);
            if (starIcons != null)
            {
                for (int i = 0; i < starIcons.Length; i++)
                {
                    if (starIcons[i] != null)
                    {
                        starIcons[i].color = dimStar;
                        starIcons[i].transform.localScale = Vector3.one;
                    }
                }
            }

            yield return new WaitForSecondsRealtime(0.20f);

            int count = starIcons != null ? Mathf.Min(lastEarnedStars, starIcons.Length) : 0;
            for (int i = 0; i < count; i++)
            {
                Image star = starIcons[i];
                if (star != null)
                {
                    star.color = GeometryMazeUIKit.GoldStar;
                    GeometryMazeAudio.PlayStarAward(i);
                    float elapsed = 0f;
                    const float popDur = 0.16f;
                    while (elapsed < popDur)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        float u = Mathf.Clamp01(elapsed / popDur);
                        float scale = 1f + Mathf.Sin(u * Mathf.PI) * 0.34f;
                        star.transform.localScale = new Vector3(scale, scale, 1f);
                        yield return null;
                    }
                    star.transform.localScale = Vector3.one;
                }
                yield return new WaitForSecondsRealtime(0.06f);
            }

            starRevealRoutine = null;
        }

        public void ApplyResponsiveLayout()
        {
            if (winWindow != null && gameObject.activeSelf)
            {
                GeometryMazeUIKit.FitCardToViewport(winWindow, new Vector2(900f, 1080f));
            }
        }

        private static void BindButton(Button btn, Action callback)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            if (callback != null) btn.onClick.AddListener(() => callback());
        }
    }
}
