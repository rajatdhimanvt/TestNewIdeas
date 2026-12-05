using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Self-contained gameplay overlay HUD widget providing:
/// 1. Craft Recipe Goal Strip (target ball icons + X/Y counters + checkmarks)
/// 2. Boss Monster HP Bar & Freeze Attack countdown
/// 3. Overflow Danger Panic Banner (synced with DangerLine)
/// 4. Daily Seeded Challenge identifier pill
/// 5. Mission Completed celebratory toast banner
/// Works seamlessly inside both GameplayHUDPanel (GameTest) and BlockTestingController (Block testing).
/// </summary>
public class GameplayFeatureHUD : MonoBehaviour
{
    private class RecipeChipRefs
    {
        public GameObject root;
        public Image icon;
        public Image bg;
        public TMP_Text countText;
        public int targetTier;
        public int requiredCount;
        public string labelName;
    }

    private GameObject recipeStripObj;
    private Transform recipeChipsContainer;
    private readonly List<RecipeChipRefs> recipeChips = new List<RecipeChipRefs>();

    private GameObject bossBarObj;
    private Image bossFillImage;
    private TMP_Text bossTitleText;
    private TMP_Text bossHpText;

    private GameObject dangerBannerObj;
    private TMP_Text dangerBannerText;
    private Tween dangerPulseTween;

    private GameObject dailySeedPillObj;
    private TMP_Text dailySeedText;

    private GameObject missionToastObj;
    private TMP_Text missionToastText;
    private Tween toastTween;

    private GameObject feverBarObj;
    private Image feverFillImage;
    private Outline feverBarOutline;
    private TMP_Text feverLabelText;
    private TMP_Text feverValueText;

    private bool built = false;

    public static GameplayFeatureHUD AttachTo(Transform parent)
    {
        if (parent == null) return null;

        GameplayFeatureHUD existing = parent.GetComponentInChildren<GameplayFeatureHUD>(true);
        if (existing != null)
        {
            existing.EnsureBuilt();
            existing.RefreshAll();
            return existing;
        }

        GameObject holder = new GameObject("GameplayFeatureHUD");
        holder.transform.SetParent(parent, false);
        RectTransform rt = holder.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        GameplayFeatureHUD hud = holder.AddComponent<GameplayFeatureHUD>();
        hud.EnsureBuilt();
        hud.RefreshAll();
        return hud;
    }

    private void OnEnable()
    {
        GameEvents.OnRecipeProgressChanged += RefreshRecipeProgress;
        GameEvents.OnBossUpdated += HandleBossUpdated;
        GameEvents.OnOverflowWarningUpdated += HandleOverflowWarningUpdated;
        GameEvents.OnMissionCompleted += HandleMissionCompleted;
        GameEvents.OnLevelStarted += HandleLevelStarted;
        GameEvents.OnFeverStateUpdated += HandleFeverStateUpdated;

        if (built)
        {
            RefreshAll();
        }
    }

    private void OnDisable()
    {
        GameEvents.OnRecipeProgressChanged -= RefreshRecipeProgress;
        GameEvents.OnBossUpdated -= HandleBossUpdated;
        GameEvents.OnOverflowWarningUpdated -= HandleOverflowWarningUpdated;
        GameEvents.OnMissionCompleted -= HandleMissionCompleted;
        GameEvents.OnLevelStarted -= HandleLevelStarted;
        GameEvents.OnFeverStateUpdated -= HandleFeverStateUpdated;
    }

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;

        BuildRecipeStrip();
        BuildBossBar();
        BuildDailySeedPill();
        BuildDangerBanner();
        BuildMissionToast();
        BuildFeverBar();
    }

    public void RefreshAll()
    {
        EnsureBuilt();

        GameplayController gc = GameplayController.HasInstance ? GameplayController.Instance : FindAnyObjectByType<GameplayController>();
        LevelDataSO levelData = gc != null ? gc.ActiveLevelData : null;

        RefreshDailySeedPill(levelData);
        RebuildRecipeChips(levelData);
        RefreshRecipeProgress();
        if (dangerBannerObj != null) dangerBannerObj.SetActive(false);

        // Sync live Boss if already spawned
        DestructibleBlock liveBoss = null;
        if (LevelBlockManager.HasInstance)
        {
            var blocks = LevelBlockManager.Instance.ActiveBlocks;
            for (int i = 0; i < blocks.Count; i++)
            {
                if (blocks[i] != null && !blocks[i].IsDestroyed && blocks[i].BehaviorType == BlockBehaviorType.BossMonster)
                {
                    liveBoss = blocks[i];
                    break;
                }
            }
        }

        if (liveBoss == null)
        {
            HandleBossUpdated(string.Empty, 0, 0, 0);
        }

        if (gc != null)
        {
            HandleFeverStateUpdated(gc.FeverProgress01, gc.IsFeverActive, 0f, 10f);
        }
    }

    private void HandleLevelStarted(int _)
    {
        RefreshAll();
    }

    private void BuildRecipeStrip()
    {
        recipeStripObj = new GameObject("RecipeGoalStrip");
        recipeStripObj.transform.SetParent(transform, false);
        RectTransform rt = recipeStripObj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, 518f);
        rt.sizeDelta = new Vector2(680f, 74f);

        Image bg = recipeStripObj.AddComponent<Image>();
        bg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.08f, 0.13f, 0.23f, 0.92f);
        bg.raycastTarget = false;

        Outline outline = recipeStripObj.AddComponent<Outline>();
        outline.effectColor = new Color(0.32f, 0.86f, 0.56f, 0.80f);
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject headerObj = new GameObject("RecipeHeader");
        headerObj.transform.SetParent(recipeStripObj.transform, false);
        RectTransform hrt = headerObj.AddComponent<RectTransform>();
        hrt.anchoredPosition = new Vector2(-262f, 0f);
        hrt.sizeDelta = new Vector2(130f, 54f);
        TMP_Text hTmp = headerObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(hTmp);
        hTmp.text = "RECIPE\nGOALS:";
        hTmp.fontSize = 19f;
        hTmp.fontStyle = FontStyles.Bold;
        hTmp.color = new Color(0.45f, 1f, 0.65f);
        hTmp.alignment = TextAlignmentOptions.Center;
        hTmp.raycastTarget = false;

        GameObject rowObj = new GameObject("RecipeChips");
        rowObj.transform.SetParent(recipeStripObj.transform, false);
        RectTransform rrt = rowObj.AddComponent<RectTransform>();
        rrt.anchoredPosition = new Vector2(68f, 0f);
        rrt.sizeDelta = new Vector2(520f, 62f);
        HorizontalLayoutGroup hlg = rowObj.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        recipeChipsContainer = rowObj.transform;

        recipeStripObj.SetActive(false);
    }

    private void RebuildRecipeChips(LevelDataSO levelData)
    {
        for (int i = recipeChipsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(recipeChipsContainer.GetChild(i).gameObject);
        }
        recipeChips.Clear();

        if (levelData == null || levelData.winCondition != LevelWinCondition.CraftRecipe || levelData.recipeGoals == null || levelData.recipeGoals.Count == 0)
        {
            recipeStripObj.SetActive(false);
            return;
        }

        recipeStripObj.SetActive(true);
        for (int i = 0; i < levelData.recipeGoals.Count; i++)
        {
            BallRecipeRequirement goal = levelData.recipeGoals[i];
            if (goal == null) continue;

            BallDataSO tierData = levelData.GetTierDataByIndex(goal.targetTier);
            string displayName = levelData.GetRecipeTierName(goal.targetTier, goal.labelOverride);

            GameObject chip = new GameObject($"Chip_Tier{goal.targetTier}");
            chip.transform.SetParent(recipeChipsContainer, false);
            RectTransform crt = chip.AddComponent<RectTransform>();
            crt.sizeDelta = new Vector2(246f, 54f);
            Image chipBg = chip.AddComponent<Image>();
            chipBg.sprite = BallMergeUITheme.GetRoundedRectSprite();
            chipBg.type = Image.Type.Sliced;
            chipBg.color = new Color(0.14f, 0.20f, 0.34f, 0.95f);
            chipBg.raycastTarget = false;

            GameObject iconObj = new GameObject("Icon");
            iconObj.transform.SetParent(chip.transform, false);
            RectTransform irt = iconObj.AddComponent<RectTransform>();
            irt.anchoredPosition = new Vector2(-100f, 0f);
            irt.sizeDelta = new Vector2(44f, 44f);
            Image iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = tierData != null && tierData.ballSprite != null ? tierData.ballSprite : BallMergeUITheme.GetCircleSprite();
            iconImg.color = tierData != null ? tierData.ballColor : Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(chip.transform, false);
            RectTransform trt = txtObj.AddComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(24f, 0f);
            trt.sizeDelta = new Vector2(198f, 48f);
            TMP_Text tmp = txtObj.AddComponent<TextMeshProUGUI>();
            BallMergeUITheme.ApplyFont(tmp);
            tmp.fontSize = 21f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.color = Color.white;
            tmp.raycastTarget = false;

            recipeChips.Add(new RecipeChipRefs
            {
                root = chip,
                icon = iconImg,
                bg = chipBg,
                countText = tmp,
                targetTier = goal.targetTier,
                requiredCount = Mathf.Max(1, goal.requiredCount),
                labelName = displayName
            });
        }
    }

    private void RefreshRecipeProgress()
    {
        if (recipeStripObj == null || !recipeStripObj.activeSelf) return;

        GameplayController gc = GameplayController.HasInstance ? GameplayController.Instance : FindAnyObjectByType<GameplayController>();
        for (int i = 0; i < recipeChips.Count; i++)
        {
            RecipeChipRefs chip = recipeChips[i];
            int crafted = gc != null ? gc.GetCraftedCount(chip.targetTier) : 0;
            bool done = crafted >= chip.requiredCount;

            chip.countText.text = done
                ? $"{chip.requiredCount}/{chip.requiredCount} {chip.labelName} ✓"
                : $"{crafted}/{chip.requiredCount} {chip.labelName}";
            chip.countText.color = done ? new Color(0.42f, 1f, 0.56f) : Color.white;
            chip.bg.color = done ? new Color(0.14f, 0.36f, 0.24f, 0.96f) : new Color(0.14f, 0.20f, 0.34f, 0.95f);
        }
    }

    private void BuildBossBar()
    {
        bossBarObj = new GameObject("BossMonsterHUD");
        bossBarObj.transform.SetParent(transform, false);
        RectTransform rt = bossBarObj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, 518f);
        rt.sizeDelta = new Vector2(660f, 70f);

        Image bg = bossBarObj.AddComponent<Image>();
        bg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.16f, 0.06f, 0.24f, 0.94f);
        bg.raycastTarget = false;

        Outline outline = bossBarObj.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.35f, 0.85f, 0.90f);
        outline.effectDistance = new Vector2(2f, -2f);

        // Bar Track
        GameObject track = new GameObject("Track");
        track.transform.SetParent(bossBarObj.transform, false);
        RectTransform trt = track.AddComponent<RectTransform>();
        trt.anchoredPosition = new Vector2(0f, -13f);
        trt.sizeDelta = new Vector2(616f, 22f);
        Image trackImg = track.AddComponent<Image>();
        trackImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        trackImg.type = Image.Type.Sliced;
        trackImg.color = new Color(0.06f, 0.04f, 0.10f, 1f);
        trackImg.raycastTarget = false;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(track.transform, false);
        RectTransform frt = fill.AddComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(3f, 3f);
        frt.offsetMax = new Vector2(-3f, -3f);
        bossFillImage = fill.AddComponent<Image>();
        bossFillImage.sprite = BallMergeUITheme.GetWhiteSprite();
        bossFillImage.type = Image.Type.Filled;
        bossFillImage.fillMethod = Image.FillMethod.Horizontal;
        bossFillImage.color = new Color(0.95f, 0.24f, 0.64f, 1f);
        bossFillImage.raycastTarget = false;

        bossTitleText = CreateHudText(bossBarObj.transform, "BossTitle", "JELLY BOSS", 21f, new Color(1f, 0.84f, 0.24f), new Vector2(-150f, 15f), new Vector2(300f, 28f), TextAlignmentOptions.Left);
        bossHpText = CreateHudText(bossBarObj.transform, "BossHPText", "TIER 3+ TO HIT", 20f, new Color(0.75f, 0.96f, 1f), new Vector2(130f, 15f), new Vector2(350f, 28f), TextAlignmentOptions.Right);

        bossBarObj.SetActive(false);
    }

    private void HandleBossUpdated(string bossName, int currentHP, int maxHP, int dropsUntilFreeze)
    {
        if (bossBarObj == null) return;

        bool active = !string.IsNullOrEmpty(bossName) && maxHP > 0 && currentHP > 0;
        bossBarObj.SetActive(active);
        if (!active) return;

        // If recipe strip happens to also be active, push boss bar slightly below it
        RectTransform brt = bossBarObj.GetComponent<RectTransform>();
        bool recipeVisible = recipeStripObj != null && recipeStripObj.activeSelf;
        brt.anchoredPosition = new Vector2(0f, recipeVisible ? 442f : 520f);

        bossTitleText.text = bossName.ToUpperInvariant();
        bossHpText.text = $"HP {currentHP}/{maxHP}  •  FREEZE IN {dropsUntilFreeze}";

        float targetFill = Mathf.Clamp01((float)currentHP / maxHP);
        bossFillImage.DOKill();
        bossFillImage.DOFillAmount(targetFill, 0.22f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(bossBarObj);
    }

    private void BuildDailySeedPill()
    {
        dailySeedPillObj = new GameObject("DailySeedBadge");
        dailySeedPillObj.transform.SetParent(transform, false);
        RectTransform rt = dailySeedPillObj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, 622f);
        rt.sizeDelta = new Vector2(380f, 36f);
        Image bg = dailySeedPillObj.AddComponent<Image>();
        bg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.14f, 0.28f, 0.44f, 0.94f);
        bg.raycastTarget = false;

        dailySeedText = CreateHudText(dailySeedPillObj.transform, "Label", "DAILY SEED", 20f, new Color(1f, 0.88f, 0.26f), Vector2.zero, new Vector2(420f, 34f), TextAlignmentOptions.Center);
        dailySeedPillObj.SetActive(false);
    }

    private void RefreshDailySeedPill(LevelDataSO levelData)
    {
        if (dailySeedPillObj == null) return;
        bool isDaily = levelData != null && levelData.isDailyChallenge;
        dailySeedPillObj.SetActive(isDaily);
        if (isDaily && dailySeedText != null)
        {
            dailySeedText.text = $"DAILY SEED #{levelData.dailyChallengeSeed} (1 TRY)";
        }
    }

    private void BuildDangerBanner()
    {
        dangerBannerObj = new GameObject("OverflowDangerBanner");
        dangerBannerObj.transform.SetParent(transform, false);
        RectTransform rt = dangerBannerObj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, 434f);
        rt.sizeDelta = new Vector2(520f, 48f);

        Image bg = dangerBannerObj.AddComponent<Image>();
        bg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.76f, 0.12f, 0.16f, 0.94f);
        bg.raycastTarget = false;

        Outline outline = dangerBannerObj.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.55f, 0.55f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        dangerBannerText = CreateHudText(dangerBannerObj.transform, "Label", "OVERFLOW DANGER!", 25f, Color.white, Vector2.zero, new Vector2(510f, 42f), TextAlignmentOptions.Center);
        dangerBannerObj.SetActive(false);
    }

    private void HandleOverflowWarningUpdated(bool isActive, float remainingSec, float totalSec)
    {
        if (dangerBannerObj == null) return;

        if (!isActive)
        {
            dangerPulseTween?.Kill();
            dangerBannerObj.SetActive(false);
            return;
        }

        if (!dangerBannerObj.activeSelf)
        {
            dangerBannerObj.SetActive(true);
            dangerBannerObj.transform.localScale = Vector3.one;
            dangerPulseTween?.Kill();
            dangerPulseTween = dangerBannerObj.transform.DOScale(1.07f, 0.3f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(dangerBannerObj);
        }

        dangerBannerText.text = $"OVERFLOW DANGER! {Mathf.Max(0f, remainingSec):F1}s";
    }

    private void BuildMissionToast()
    {
        missionToastObj = new GameObject("MissionCompleteToast");
        missionToastObj.transform.SetParent(transform, false);
        RectTransform rt = missionToastObj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, 900f);
        rt.sizeDelta = new Vector2(680f, 60f);

        Image bg = missionToastObj.AddComponent<Image>();
        bg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.11f, 0.56f, 0.28f, 0.96f);
        bg.raycastTarget = false;

        Outline outline = missionToastObj.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.88f, 0.25f, 0.95f);
        outline.effectDistance = new Vector2(3f, -3f);

        missionToastText = CreateHudText(missionToastObj.transform, "Label", "QUEST COMPLETE!", 25f, Color.white, Vector2.zero, new Vector2(640f, 48f), TextAlignmentOptions.Center);
        missionToastObj.SetActive(false);
    }

    private void HandleMissionCompleted(string missionTitle)
    {
        if (missionToastObj == null) return;

        missionToastObj.SetActive(true);
        missionToastText.text = $"QUEST DONE: {missionTitle.ToUpperInvariant()}!";

        toastTween?.Kill();
        RectTransform rt = missionToastObj.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, 1005f);
        missionToastObj.transform.localScale = Vector3.one * 0.85f;

        toastTween = DOTween.Sequence()
            .Append(rt.DOAnchorPosY(896f, 0.26f).SetEase(Ease.OutBack))
            .Join(missionToastObj.transform.DOScale(1f, 0.26f).SetEase(Ease.OutBack))
            .AppendInterval(2.4f)
            .Append(rt.DOAnchorPosY(1020f, 0.25f).SetEase(Ease.InBack))
            .OnComplete(() => { if (missionToastObj != null) missionToastObj.SetActive(false); })
            .SetUpdate(true)
            .SetLink(missionToastObj);
    }

    private void BuildFeverBar()
    {
        feverBarObj = new GameObject("PurrFeverMeter");
        feverBarObj.transform.SetParent(transform, false);
        RectTransform rt = feverBarObj.AddComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(0f, 668f);
        rt.sizeDelta = new Vector2(420f, 38f);

        Image bg = feverBarObj.AddComponent<Image>();
        bg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.11f, 0.08f, 0.22f, 0.90f);
        bg.raycastTarget = false;

        feverBarOutline = feverBarObj.AddComponent<Outline>();
        feverBarOutline.effectColor = new Color(0.98f, 0.50f, 0.86f, 0.78f);
        feverBarOutline.effectDistance = new Vector2(2f, -2f);

        GameObject track = new GameObject("Track");
        track.transform.SetParent(feverBarObj.transform, false);
        RectTransform trt = track.AddComponent<RectTransform>();
        trt.anchoredPosition = new Vector2(0f, -9f);
        trt.sizeDelta = new Vector2(390f, 10f);
        Image trackImg = track.AddComponent<Image>();
        trackImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        trackImg.type = Image.Type.Sliced;
        trackImg.color = new Color(0.05f, 0.03f, 0.10f, 1f);
        trackImg.raycastTarget = false;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(track.transform, false);
        RectTransform frt = fill.AddComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(2f, 2f);
        frt.offsetMax = new Vector2(-2f, -2f);
        feverFillImage = fill.AddComponent<Image>();
        feverFillImage.sprite = BallMergeUITheme.GetWhiteSprite();
        feverFillImage.type = Image.Type.Filled;
        feverFillImage.fillMethod = Image.FillMethod.Horizontal;
        feverFillImage.fillAmount = 0f;
        feverFillImage.color = new Color(1.0f, 0.45f, 0.78f, 1f);
        feverFillImage.raycastTarget = false;

        feverLabelText = CreateHudText(feverBarObj.transform, "Title", "PURR FEVER", 15f, new Color(1f, 0.84f, 0.96f), new Vector2(-105f, 7f), new Vector2(180f, 20f), TextAlignmentOptions.Left);
        feverValueText = CreateHudText(feverBarObj.transform, "Value", "0%", 15f, new Color(0.55f, 0.96f, 1f), new Vector2(105f, 7f), new Vector2(180f, 20f), TextAlignmentOptions.Right);
    }

    private void HandleFeverStateUpdated(float progress01, bool isFeverActive, float remainingSec, float totalSec)
    {
        if (feverBarObj == null || feverFillImage == null) return;

        if (isFeverActive)
        {
            float normRem = totalSec > 0.01f ? Mathf.Clamp01(remainingSec / totalSec) : 0f;
            feverFillImage.fillAmount = normRem;
            feverFillImage.color = Color.Lerp(new Color(0.32f, 0.95f, 1f), new Color(1f, 0.85f, 0.28f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
            if (feverBarOutline != null) feverBarOutline.effectColor = new Color(1f, 0.84f, 0.28f, 0.95f);
            if (feverLabelText != null)
            {
                feverLabelText.text = "COSMIC FEVER 2x!";
                feverLabelText.color = new Color(1f, 0.90f, 0.35f);
            }
            if (feverValueText != null)
            {
                feverValueText.text = $"{Mathf.Max(0f, remainingSec):F1}s";
                feverValueText.color = Color.white;
            }
        }
        else
        {
            feverFillImage.fillAmount = Mathf.Clamp01(progress01);
            feverFillImage.color = Color.Lerp(new Color(0.95f, 0.42f, 0.78f), new Color(0.36f, 0.92f, 1f), progress01);
            if (feverBarOutline != null) feverBarOutline.effectColor = new Color(0.98f, 0.50f, 0.86f, 0.78f);
            if (feverLabelText != null)
            {
                feverLabelText.text = "PURR FEVER / PAW";
                feverLabelText.color = new Color(1f, 0.84f, 0.96f);
            }
            if (feverValueText != null)
            {
                feverValueText.text = $"{Mathf.RoundToInt(progress01 * 100f)}%";
                feverValueText.color = new Color(0.55f, 0.96f, 1f);
            }
        }
    }

    private static TMP_Text CreateHudText(Transform parent, string name, string text, float fontSize, Color color, Vector2 pos, Vector2 size, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TMP_Text tmp = obj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(tmp);
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}
