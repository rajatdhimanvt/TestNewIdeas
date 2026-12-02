using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen Mini-Missions & Quests Panel displaying 3 Active Quests with rich category medallions,
/// live progress bars, coin balance header, Claim All option, and automatic quest rotation upon claim.
/// Keeps MissionsModal.Show(...) entry point so MainMenuPanel and PausePanel open it seamlessly.
/// </summary>
public class MissionsModal : MonoBehaviour
{
    private static MissionsModal activePanel;

    private GameObject panelRoot;
    private CanvasGroup canvasGroup;
    private Transform cardsContainer;
    private TMP_Text coinBalanceText;
    private TMP_Text summarySubText;
    private TMP_Text readyPillText;
    private Image chestIconImage;
    private Button claimAllButton;
    private GameObject readyPillObj;
    private Action onClosedCallback;

    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>(16);

    public static void Show(Transform canvasRoot, Action onClosed = null)
    {
        if (canvasRoot == null)
        {
            Canvas anyCanvas = FindAnyObjectByType<Canvas>();
            if (anyCanvas == null) return;
            canvasRoot = anyCanvas.transform;
        }

        if (activePanel == null)
        {
            GameObject host = new GameObject("MissionsPanel");
            host.transform.SetParent(canvasRoot, false);
            RectTransform rt = host.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            activePanel = host.AddComponent<MissionsModal>();
            activePanel.CacheSceneSprites(canvasRoot);
            activePanel.BuildFullScreenUI(host);
        }
        else if (activePanel.transform.parent != canvasRoot)
        {
            activePanel.transform.SetParent(canvasRoot, false);
            activePanel.CacheSceneSprites(canvasRoot);
        }

        activePanel.onClosedCallback = onClosed;
        activePanel.transform.SetAsLastSibling();
        activePanel.Open();
    }

    private void OnEnable()
    {
        GameEvents.OnMissionsChanged += HandleMissionsChanged;
        PlayerDataManager.OnCoinsChanged += HandleCoinsChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnMissionsChanged -= HandleMissionsChanged;
        PlayerDataManager.OnCoinsChanged -= HandleCoinsChanged;
    }

    private void HandleMissionsChanged()
    {
        if (panelRoot != null && panelRoot.activeSelf)
        {
            RefreshAll(animateEntrance: false);
        }
    }

    private void HandleCoinsChanged(int coins)
    {
        UpdateCoinBalanceText(coins, animatePunch: true);
    }

    private void CacheSceneSprites(Transform canvasRoot)
    {
        string[] wantedNames =
        {
            "Bg_Cosmic_Menu",
            "Icon_Coin_Star",
            "Icon_Check_Green",
            "Badge_Combo_Burst",
            "Badge_Best_Crown",
            "Icon_Blocks_Cross",
            "Icon_Drop_Green",
            "Icon_Home_Star"
        };

        // Load guaranteed sprites from Resources first
        TryCacheResource("Banner_Scroll_Gold", "BallMerge/UI/Banner_Scroll_Gold");
        TryCacheResource("Panel_GoldFrame", "BallMerge/UI/Panel_GoldFrame");
        TryCacheResource("Btn_Capsule_Blue", "BallMerge/UI/Btn_Capsule_Blue");
        TryCacheResource("Btn_Capsule_Green", "BallMerge/UI/Btn_Capsule_Green");
        TryCacheResource("Btn_Capsule_Gold", "BallMerge/UI/Btn_Capsule_Gold");
        TryCacheResource("Chest_Open", "BallMerge/UI/Chest_Open");
        TryCacheResource("Chest_Closed", "BallMerge/UI/Chest_Closed");
        TryCacheResource("Jelly_DreamCloud", "BallMerge/UI/Jelly_DreamCloud");

        if (canvasRoot == null) return;

        Image[] sceneImages = canvasRoot.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < sceneImages.Length; i++)
        {
            Image img = sceneImages[i];
            if (img == null || img.sprite == null) continue;
            string sName = img.sprite.name;
            for (int w = 0; w < wantedNames.Length; w++)
            {
                if (!spriteCache.ContainsKey(wantedNames[w]) &&
                    sName.IndexOf(wantedNames[w], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    spriteCache[wantedNames[w]] = img.sprite;
                }
            }
        }
    }

    private void TryCacheResource(string key, string resourcePath)
    {
        if (spriteCache.ContainsKey(key)) return;
        Sprite s = Resources.Load<Sprite>(resourcePath);
        if (s != null) spriteCache[key] = s;
    }

    private Sprite GetCachedSprite(string key)
    {
        return spriteCache.TryGetValue(key, out Sprite s) ? s : null;
    }

    private void BuildFullScreenUI(GameObject root)
    {
        panelRoot = new GameObject("FullScreenMissionsView");
        panelRoot.transform.SetParent(root.transform, false);
        RectTransform rootRt = panelRoot.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        canvasGroup = panelRoot.AddComponent<CanvasGroup>();

        // 1. Full-bleed Cosmic Background (zero popup dim box!)
        GameObject bgObj = new GameObject("CosmicBackground");
        bgObj.transform.SetParent(panelRoot.transform, false);
        StretchFill(bgObj);
        Image bgImg = bgObj.AddComponent<Image>();
        Sprite cosmicBg = GetCachedSprite("Bg_Cosmic_Menu");
        if (cosmicBg != null)
        {
            bgImg.sprite = cosmicBg;
            bgImg.color = new Color(0.84f, 0.86f, 0.98f, 1f);
        }
        else
        {
            bgImg.color = new Color(0.06f, 0.08f, 0.18f, 1f);
        }

        // Subtle dark violet gradient wash to maximize quest card readability
        GameObject washObj = new GameObject("BackdropDepthWash");
        washObj.transform.SetParent(panelRoot.transform, false);
        StretchFill(washObj);
        Image washImg = washObj.AddComponent<Image>();
        washImg.color = new Color(0.05f, 0.06f, 0.14f, 0.48f);
        washImg.raycastTarget = false;

        // Soft decorative dream clouds at top & bottom corners
        Sprite cloudSprite = GetCachedSprite("Jelly_DreamCloud");
        if (cloudSprite != null)
        {
            CreateCornerDecor(panelRoot.transform, "CloudTopL", cloudSprite, new Vector2(0f, 1f), new Vector2(-40f, -120f), new Vector2(460f, 280f), new Color(0.75f, 0.65f, 1f, 0.16f));
            CreateCornerDecor(panelRoot.transform, "CloudBotR", cloudSprite, new Vector2(1f, 0f), new Vector2(60f, 110f), new Vector2(520f, 315f), new Color(0.75f, 0.65f, 1f, 0.16f));
        }

        // -----------------------------------------------------------------
        // 2. TOP HEADER AREA (Top-Anchored for all phone aspect ratios)
        // -----------------------------------------------------------------
        GameObject headerRoot = new GameObject("TopHeaderSection");
        headerRoot.transform.SetParent(panelRoot.transform, false);
        RectTransform hdrRt = headerRoot.AddComponent<RectTransform>();
        hdrRt.anchorMin = new Vector2(0f, 1f);
        hdrRt.anchorMax = new Vector2(1f, 1f);
        hdrRt.pivot = new Vector2(0.5f, 1f);
        hdrRt.anchoredPosition = Vector2.zero;
        hdrRt.sizeDelta = new Vector2(0f, 455f);

        // Top Bar: Left Back Button + Right Coin Balance Pill (top-anchored)
        Button topBackBtn = CreateStyledButton(headerRoot.transform, "TopBackButton", "< BACK",
            GetCachedSprite("Btn_Capsule_Blue"), new Color(0.20f, 0.56f, 0.94f),
            new Vector2(-360f, -64f), new Vector2(220f, 76f), 28f, out _);
        PinToTop(topBackBtn.gameObject, new Vector2(-360f, -64f));
        topBackBtn.onClick.AddListener(Close);

        BuildCoinPill(headerRoot.transform, new Vector2(330f, -64f));

        // Ornate Golden Title Scroll Banner
        GameObject bannerObj = new GameObject("TitleScrollBanner");
        bannerObj.transform.SetParent(headerRoot.transform, false);
        RectTransform bRt = bannerObj.AddComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 1f);
        bRt.anchorMax = new Vector2(0.5f, 1f);
        bRt.pivot = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = new Vector2(0f, -184f);
        bRt.sizeDelta = new Vector2(850f, 188f);
        Image bannerImg = bannerObj.AddComponent<Image>();
        Sprite scrollSprite = GetCachedSprite("Banner_Scroll_Gold");
        if (scrollSprite != null)
        {
            bannerImg.sprite = scrollSprite;
            bannerImg.preserveAspect = true;
            bannerImg.color = Color.white;
        }
        else
        {
            bannerImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
            bannerImg.type = Image.Type.Sliced;
            bannerImg.color = new Color(0.88f, 0.62f, 0.16f, 1f);
        }
        bannerImg.raycastTarget = false;
        CreateText(bannerObj.transform, "HeaderTitle", "QUESTS & MISSIONS", 46f, Color.white, new Vector2(0f, 4f), new Vector2(680f, 80f));

        // Hero Active Quests Summary Strip + Claim All CTA
        GameObject summaryCard = CreateFramedCard(headerRoot.transform, "SummaryStripCard",
            new Vector2(0f, -366f), new Vector2(950f, 134f),
            new Color(0.14f, 0.12f, 0.28f, 0.96f), new Color(1f, 0.78f, 0.28f, 0.92f));
        PinToTop(summaryCard, new Vector2(0f, -366f));

        GameObject chestObj = new GameObject("QuestChestIcon");
        chestObj.transform.SetParent(summaryCard.transform, false);
        RectTransform cRt = chestObj.AddComponent<RectTransform>();
        cRt.anchoredPosition = new Vector2(-392f, 0f);
        cRt.sizeDelta = new Vector2(106f, 106f);
        chestIconImage = chestObj.AddComponent<Image>();
        chestIconImage.sprite = GetCachedSprite("Chest_Closed") ?? BallMergeUITheme.GetStarSprite();
        chestIconImage.preserveAspect = true;
        chestIconImage.raycastTarget = false;

        TMP_Text sumTitle = CreateText(summaryCard.transform, "SummaryTitle", "3 ACTIVE QUESTS", 32f, new Color(1f, 0.92f, 0.56f), new Vector2(-78f, 24f), new Vector2(460f, 44f));
        sumTitle.alignment = TextAlignmentOptions.Left;

        summarySubText = CreateText(summaryCard.transform, "SummarySub", "Complete objectives below for bonus coins!", 22f, new Color(0.82f, 0.90f, 1f), new Vector2(-78f, -22f), new Vector2(470f, 46f));
        summarySubText.alignment = TextAlignmentOptions.Left;

        claimAllButton = CreateStyledButton(summaryCard.transform, "ClaimAllButton", "CLAIM ALL!",
            GetCachedSprite("Btn_Capsule_Green"), new Color(0.16f, 0.78f, 0.36f),
            new Vector2(315f, 0f), new Vector2(246f, 84f), 28f, out _);
        claimAllButton.onClick.AddListener(OnClaimAllClicked);
        claimAllButton.gameObject.SetActive(false);

        readyPillObj = new GameObject("ReadyCounterPill");
        readyPillObj.transform.SetParent(summaryCard.transform, false);
        RectTransform rpRt = readyPillObj.AddComponent<RectTransform>();
        rpRt.anchoredPosition = new Vector2(315f, 0f);
        rpRt.sizeDelta = new Vector2(236f, 74f);
        Image rpImg = readyPillObj.AddComponent<Image>();
        rpImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        rpImg.type = Image.Type.Sliced;
        rpImg.color = new Color(0.08f, 0.11f, 0.22f, 0.96f);
        rpImg.raycastTarget = false;
        Outline rpOut = readyPillObj.AddComponent<Outline>();
        rpOut.effectColor = new Color(0.32f, 0.78f, 1f, 0.65f);
        rpOut.effectDistance = new Vector2(2f, -2f);
        readyPillText = CreateText(readyPillObj.transform, "ReadyCounterText", "0 / 3 READY", 24f, new Color(0.75f, 0.88f, 1f), Vector2.zero, new Vector2(216f, 46f));

        // -----------------------------------------------------------------
        // 3. SCROLLABLE FULL-HEIGHT QUESTS VIEWPORT
        // -----------------------------------------------------------------
        GameObject scrollObj = new GameObject("QuestsScrollView");
        scrollObj.transform.SetParent(panelRoot.transform, false);
        RectTransform scRt = scrollObj.AddComponent<RectTransform>();
        scRt.anchorMin = Vector2.zero;
        scRt.anchorMax = Vector2.one;
        scRt.offsetMin = new Vector2(40f, 218f);
        scRt.offsetMax = new Vector2(-40f, -454f);

        ScrollRect scroll = scrollObj.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.elasticity = 0.08f;
        scroll.scrollSensitivity = 28f;

        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollObj.transform, false);
        StretchFill(viewport);
        Image vpImg = viewport.AddComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0.01f);
        viewport.AddComponent<RectMask2D>();
        scroll.viewport = viewport.GetComponent<RectTransform>();

        GameObject content = new GameObject("QuestCardsContent");
        content.transform.SetParent(viewport.transform, false);
        RectTransform cContRt = content.AddComponent<RectTransform>();
        cContRt.anchorMin = new Vector2(0f, 1f);
        cContRt.anchorMax = new Vector2(1f, 1f);
        cContRt.pivot = new Vector2(0.5f, 1f);
        cContRt.anchoredPosition = Vector2.zero;
        cContRt.sizeDelta = new Vector2(0f, 960f);

        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 12, 18);
        vlg.spacing = 24f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.content = cContRt;
        cardsContainer = content.transform;

        // -----------------------------------------------------------------
        // 4. BOTTOM FOOTER NAVIGATION DOCK
        // -----------------------------------------------------------------
        GameObject footerRoot = new GameObject("BottomFooterSection");
        footerRoot.transform.SetParent(panelRoot.transform, false);
        RectTransform fRt = footerRoot.AddComponent<RectTransform>();
        fRt.anchorMin = new Vector2(0f, 0f);
        fRt.anchorMax = new Vector2(1f, 0f);
        fRt.pivot = new Vector2(0.5f, 0f);
        fRt.anchoredPosition = Vector2.zero;
        fRt.sizeDelta = new Vector2(0f, 224f);

        TMP_Text hintTxt = CreateText(footerRoot.transform, "FooterHint",
            "Claimed quests immediately unlock fresh bonus challenges!",
            23f, new Color(0.78f, 0.88f, 1f), new Vector2(0f, 178f), new Vector2(920f, 40f));
        PinToBottom(hintTxt.gameObject, new Vector2(0f, 178f));

        Button backBtn = CreateStyledButton(footerRoot.transform, "BackToMenuButton", "BACK TO MENU",
            GetCachedSprite("Btn_Capsule_Blue"), new Color(0.20f, 0.56f, 0.94f),
            new Vector2(0f, 86f), new Vector2(540f, 108f), 36f, out _);
        PinToBottom(backBtn.gameObject, new Vector2(0f, 86f));
        backBtn.onClick.AddListener(Close);
    }

    private void BuildCoinPill(Transform parent, Vector2 anchoredPos)
    {
        GameObject coinPill = CreateFramedCard(parent, "CoinBalancePill", anchoredPos, new Vector2(290f, 74f),
            new Color(0.10f, 0.13f, 0.24f, 0.96f), new Color(1f, 0.80f, 0.28f, 0.92f));
        PinToTop(coinPill, anchoredPos);

        Sprite coinSprite = GetCachedSprite("Icon_Coin_Star") ?? BallMergeUITheme.GetStarSprite();
        GameObject iconObj = new GameObject("CoinIcon");
        iconObj.transform.SetParent(coinPill.transform, false);
        RectTransform iRt = iconObj.AddComponent<RectTransform>();
        iRt.anchoredPosition = new Vector2(-108f, 0f);
        iRt.sizeDelta = new Vector2(64f, 64f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = coinSprite;
        iconImg.preserveAspect = true;
        if (GetCachedSprite("Icon_Coin_Star") == null)
        {
            iconImg.color = new Color(1f, 0.85f, 0.22f, 1f);
        }
        iconImg.raycastTarget = false;

        coinBalanceText = CreateText(coinPill.transform, "CoinBalanceText", "0", 32f, Color.white, new Vector2(22f, 0f), new Vector2(190f, 48f));
    }

    private void Open()
    {
        panelRoot.SetActive(true);
        RefreshAll(animateEntrance: true);

        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            canvasGroup.DOFade(1f, 0.22f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }
    }

    private void RefreshAll(bool animateEntrance)
    {
        int coins = PlayerDataManager.HasInstance ? PlayerDataManager.Instance.Coins : 0;
        UpdateCoinBalanceText(coins, animatePunch: false);

        MissionManager mgr = MissionManager.EnsureInstance();
        int claimableCount = mgr.GetClaimableCount();
        int totalSlots = mgr.ActiveSlots.Count;

        if (chestIconImage != null)
        {
            Sprite openChest = GetCachedSprite("Chest_Open");
            Sprite closedChest = GetCachedSprite("Chest_Closed");
            if (claimableCount > 0 && openChest != null) chestIconImage.sprite = openChest;
            else if (closedChest != null) chestIconImage.sprite = closedChest;

            chestIconImage.transform.DOKill();
            chestIconImage.transform.localScale = Vector3.one;
            if (claimableCount > 0)
            {
                chestIconImage.transform.DOScale(1.10f, 0.55f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(panelRoot);
            }
        }

        if (summarySubText != null)
        {
            if (claimableCount > 0)
            {
                summarySubText.text = claimableCount == 1
                    ? "1 Quest Reward Ready to Claim!"
                    : $"{claimableCount} Quest Rewards Ready to Claim!";
                summarySubText.color = new Color(0.45f, 1f, 0.62f);
            }
            else
            {
                summarySubText.text = "Play rounds & hit goals below to earn Coins!";
                summarySubText.color = new Color(0.82f, 0.90f, 1f);
            }
        }

        if (claimAllButton != null && readyPillObj != null)
        {
            bool showClaimAll = claimableCount >= 2;
            claimAllButton.gameObject.SetActive(showClaimAll);
            readyPillObj.SetActive(!showClaimAll);

            if (showClaimAll)
            {
                claimAllButton.transform.DOKill();
                claimAllButton.transform.localScale = Vector3.one;
                claimAllButton.transform.DOScale(1.05f, 0.50f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(panelRoot);
            }
            else if (readyPillText != null)
            {
                readyPillText.text = $"{claimableCount} / {totalSlots} READY";
                readyPillText.color = claimableCount > 0 ? new Color(0.45f, 1f, 0.62f) : new Color(0.75f, 0.88f, 1f);
            }
        }

        RefreshCards(mgr.ActiveSlots, animateEntrance);
    }

    private void RefreshCards(IReadOnlyList<ActiveMissionSlot> slots, bool animateEntrance)
    {
        if (cardsContainer == null || slots == null) return;
        for (int i = cardsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(cardsContainer.GetChild(i).gameObject);
        }

        for (int i = 0; i < slots.Count; i++)
        {
            BuildQuestCard(slots[i], animateEntrance ? i : -1);
        }
    }

    private void BuildQuestCard(ActiveMissionSlot slot, int entranceIndex)
    {
        if (slot == null || !slot.IsValid) return;

        MissionDefinitionSO def = slot.definition;
        GameObject card = new GameObject($"QuestCard_{slot.slotIndex}");
        card.transform.SetParent(cardsContainer, false);
        RectTransform rt = card.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(930f, 286f);

        LayoutElement le = card.AddComponent<LayoutElement>();
        le.minHeight = 286f;
        le.preferredHeight = 286f;

        Image bg = card.AddComponent<Image>();
        bg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = slot.IsClaimable
            ? new Color(0.11f, 0.28f, 0.22f, 0.98f)
            : new Color(0.11f, 0.14f, 0.26f, 0.96f);

        Outline cardBorder = card.AddComponent<Outline>();
        cardBorder.effectColor = slot.IsClaimable
            ? new Color(0.36f, 1f, 0.56f, 0.95f)
            : new Color(def.accentColor.r, def.accentColor.g, def.accentColor.b, 0.72f);
        cardBorder.effectDistance = new Vector2(3.5f, -3.5f);

        // 1. Left Medallion & Quest Slot Badge
        GameObject medBg = new GameObject("CategoryMedallion");
        medBg.transform.SetParent(card.transform, false);
        RectTransform medRt = medBg.AddComponent<RectTransform>();
        medRt.anchoredPosition = new Vector2(-368f, 16f);
        medRt.sizeDelta = new Vector2(142f, 142f);
        Image medRing = medBg.AddComponent<Image>();
        medRing.sprite = BallMergeUITheme.GetCircleSprite();
        medRing.color = new Color(def.accentColor.r * 0.35f, def.accentColor.g * 0.35f, def.accentColor.b * 0.45f, 0.95f);
        medRing.raycastTarget = false;
        Outline medOut = medBg.AddComponent<Outline>();
        medOut.effectColor = new Color(def.accentColor.r, def.accentColor.g, def.accentColor.b, 0.90f);
        medOut.effectDistance = new Vector2(3f, -3f);

        GameObject medIconObj = new GameObject("Icon");
        medIconObj.transform.SetParent(medBg.transform, false);
        RectTransform miRt = medIconObj.AddComponent<RectTransform>();
        miRt.anchoredPosition = Vector2.zero;
        miRt.sizeDelta = new Vector2(88f, 88f);
        Image medIconImg = medIconObj.AddComponent<Image>();
        medIconImg.sprite = ResolveQuestIcon(def.eventType);
        medIconImg.preserveAspect = true;
        medIconImg.color = Color.white;
        medIconImg.raycastTarget = false;

        GameObject slotBadge = new GameObject("SlotTag");
        slotBadge.transform.SetParent(card.transform, false);
        RectTransform sbRt = slotBadge.AddComponent<RectTransform>();
        sbRt.anchoredPosition = new Vector2(-368f, -86f);
        sbRt.sizeDelta = new Vector2(146f, 38f);
        Image sbImg = slotBadge.AddComponent<Image>();
        sbImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        sbImg.type = Image.Type.Sliced;
        sbImg.color = new Color(def.accentColor.r, def.accentColor.g, def.accentColor.b, 0.88f);
        sbImg.raycastTarget = false;
        CreateText(slotBadge.transform, "SlotText", $"QUEST #{slot.slotIndex + 1}", 19f, Color.white, Vector2.zero, new Vector2(138f, 32f));

        // 2. Center Quest Info & Progress Bar
        TMP_Text titleTxt = CreateText(card.transform, "Title", def.title.ToUpperInvariant(),
            33f, slot.IsClaimable ? new Color(0.55f, 1f, 0.72f) : Color.white,
            new Vector2(-46f, 78f), new Vector2(455f, 46f));
        titleTxt.alignment = TextAlignmentOptions.Left;

        TMP_Text descTxt = CreateText(card.transform, "Desc", def.description,
            23f, new Color(0.80f, 0.88f, 1f),
            new Vector2(-46f, 14f), new Vector2(455f, 68f));
        descTxt.alignment = TextAlignmentOptions.Left;
        descTxt.textWrappingMode = TextWrappingModes.Normal;

        GameObject barTrack = new GameObject("ProgressTrack");
        barTrack.transform.SetParent(card.transform, false);
        RectTransform btRt = barTrack.AddComponent<RectTransform>();
        btRt.anchoredPosition = new Vector2(-46f, -72f);
        btRt.sizeDelta = new Vector2(455f, 44f);
        Image trackImg = barTrack.AddComponent<Image>();
        trackImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        trackImg.type = Image.Type.Sliced;
        trackImg.color = new Color(0.05f, 0.07f, 0.14f, 1f);
        trackImg.raycastTarget = false;
        Outline barOut = barTrack.AddComponent<Outline>();
        barOut.effectColor = new Color(1f, 1f, 1f, 0.14f);
        barOut.effectDistance = new Vector2(1.5f, -1.5f);

        float fillFrac = Mathf.Clamp01(slot.NormalizedProgress);
        if (fillFrac > 0.005f)
        {
            GameObject barFill = new GameObject("Fill");
            barFill.transform.SetParent(barTrack.transform, false);
            RectTransform bfRt = barFill.AddComponent<RectTransform>();
            bfRt.anchorMin = Vector2.zero;
            bfRt.anchorMax = new Vector2(fillFrac, 1f);
            bfRt.offsetMin = new Vector2(3f, 3f);
            bfRt.offsetMax = new Vector2(-3f, -3f);
            Image fillImg = barFill.AddComponent<Image>();
            fillImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = slot.IsCompleted ? new Color(0.24f, 0.92f, 0.48f, 1f) : def.accentColor;
            fillImg.raycastTarget = false;
        }

        int pct = Mathf.RoundToInt(fillFrac * 100f);
        CreateText(barTrack.transform, "ProgressText", $"{slot.progress} / {slot.Target}  ({pct}%)",
            21f, Color.white, Vector2.zero, new Vector2(435f, 36f));

        // 3. Right Column: Reward Badge + Claim / Status CTA
        GameObject rewardPill = new GameObject("RewardPill");
        rewardPill.transform.SetParent(card.transform, false);
        RectTransform rwRt = rewardPill.AddComponent<RectTransform>();
        rwRt.anchoredPosition = new Vector2(325f, 64f);
        rwRt.sizeDelta = new Vector2(220f, 60f);
        Image rwImg = rewardPill.AddComponent<Image>();
        rwImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
        rwImg.type = Image.Type.Sliced;
        rwImg.color = new Color(0.18f, 0.14f, 0.30f, 0.95f);
        rwImg.raycastTarget = false;
        Outline rwOut = rewardPill.AddComponent<Outline>();
        rwOut.effectColor = new Color(1f, 0.80f, 0.25f, 0.65f);
        rwOut.effectDistance = new Vector2(2f, -2f);

        GameObject rwCoinObj = new GameObject("RewardCoinIcon");
        rwCoinObj.transform.SetParent(rewardPill.transform, false);
        RectTransform rwcRt = rwCoinObj.AddComponent<RectTransform>();
        rwcRt.anchoredPosition = new Vector2(-68f, 0f);
        rwcRt.sizeDelta = new Vector2(44f, 44f);
        Image rwcImg = rwCoinObj.AddComponent<Image>();
        rwcImg.sprite = GetCachedSprite("Icon_Coin_Star") ?? BallMergeUITheme.GetStarSprite();
        rwcImg.preserveAspect = true;
        if (GetCachedSprite("Icon_Coin_Star") == null) rwcImg.color = new Color(1f, 0.85f, 0.22f, 1f);
        rwcImg.raycastTarget = false;

        CreateText(rewardPill.transform, "RewardText", $"+{def.coinReward}",
            29f, new Color(1f, 0.88f, 0.30f), new Vector2(20f, 0f), new Vector2(140f, 44f));

        int capturedSlot = slot.slotIndex;
        if (slot.IsClaimable)
        {
            Button claimBtn = CreateStyledButton(card.transform, "ClaimButton", "CLAIM!",
                GetCachedSprite("Btn_Capsule_Green"), new Color(0.16f, 0.78f, 0.36f),
                new Vector2(325f, -38f), new Vector2(226f, 94f), 32f, out _);
            claimBtn.onClick.AddListener(() =>
            {
                if (MissionManager.EnsureInstance().ClaimMission(capturedSlot))
                {
                    RefreshAll(animateEntrance: false);
                }
            });
            claimBtn.transform.DOScale(1.06f, 0.48f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(card);
        }
        else
        {
            GameObject activePill = new GameObject("StatusPill");
            activePill.transform.SetParent(card.transform, false);
            RectTransform apRt = activePill.AddComponent<RectTransform>();
            apRt.anchoredPosition = new Vector2(325f, -38f);
            apRt.sizeDelta = new Vector2(224f, 84f);
            Image apImg = activePill.AddComponent<Image>();
            apImg.sprite = BallMergeUITheme.GetRoundedRectSprite();
            apImg.type = Image.Type.Sliced;
            apImg.color = new Color(0.16f, 0.21f, 0.34f, 0.95f);
            apImg.raycastTarget = false;
            CreateText(activePill.transform, "StatusText",
                slot.rewardClaimed ? "CLAIMED" : "ACTIVE",
                25f, new Color(0.75f, 0.86f, 0.98f), Vector2.zero, new Vector2(204f, 48f));
        }

        if (entranceIndex >= 0)
        {
            CanvasGroup cg = card.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.DOFade(1f, 0.24f).SetDelay(entranceIndex * 0.05f).SetUpdate(true).SetLink(card);
        }
    }

    private Sprite ResolveQuestIcon(MissionEventType eventType)
    {
        switch (eventType)
        {
            case MissionEventType.AchieveCombo:
                return GetCachedSprite("Badge_Combo_Burst") ?? BallMergeUITheme.GetStarSprite();
            case MissionEventType.DestroyBlock:
                return GetCachedSprite("Icon_Blocks_Cross") ?? BallMergeUITheme.GetStarSprite();
            case MissionEventType.CraftBallTier:
            case MissionEventType.DropBalls:
            case MissionEventType.MergeCount:
                return GetCachedSprite("Icon_Drop_Green") ?? BallMergeUITheme.GetStarSprite();
            case MissionEventType.DefeatBoss:
            case MissionEventType.EarnThreeStars:
                return GetCachedSprite("Badge_Best_Crown") ?? BallMergeUITheme.GetStarSprite();
            default:
                return GetCachedSprite("Icon_Home_Star") ?? BallMergeUITheme.GetStarSprite();
        }
    }

    private void OnClaimAllClicked()
    {
        MissionManager mgr = MissionManager.EnsureInstance();
        bool anyClaimed = false;
        for (int i = 0; i < mgr.ActiveSlots.Count; i++)
        {
            if (mgr.ActiveSlots[i].IsClaimable && mgr.ClaimMission(mgr.ActiveSlots[i].slotIndex))
            {
                anyClaimed = true;
            }
        }

        if (anyClaimed)
        {
            RefreshAll(animateEntrance: false);
        }
    }

    private void UpdateCoinBalanceText(int coins, bool animatePunch)
    {
        if (coinBalanceText == null) return;
        coinBalanceText.text = $"{coins:N0}";
        if (animatePunch)
        {
            coinBalanceText.transform.DOKill();
            coinBalanceText.transform.localScale = Vector3.one;
            coinBalanceText.transform.DOPunchScale(Vector3.one * 0.16f, 0.22f, 5, 0.6f).SetUpdate(true).SetLink(panelRoot);
        }
    }

    public void Close()
    {
        GameEvents.OnPlaySFX?.Invoke("Click");
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
        onClosedCallback?.Invoke();
        onClosedCallback = null;
    }

    private static void StretchFill(GameObject go)
    {
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void PinToTop(GameObject go, Vector2 pos)
    {
        if (go == null) return;
        if (go.transform is RectTransform rt)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
        }
    }

    private static void PinToBottom(GameObject go, Vector2 pos)
    {
        if (go == null) return;
        if (go.transform is RectTransform rt)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
        }
    }

    private static void CreateCornerDecor(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color tint)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = tint;
        img.raycastTarget = false;
    }

    private GameObject CreateFramedCard(Transform parent, string name, Vector2 pos, Vector2 size, Color fillColor, Color borderColor)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.sprite = BallMergeUITheme.GetRoundedRectSprite();
        img.type = Image.Type.Sliced;
        img.color = fillColor;
        img.raycastTarget = false;

        Outline border = go.AddComponent<Outline>();
        border.effectColor = borderColor;
        border.effectDistance = new Vector2(3f, -3f);
        return go;
    }

    private static Button CreateStyledButton(Transform parent, string name, string label, Sprite capsuleSprite, Color fallbackColor, Vector2 pos, Vector2 size, float fontSize, out TMP_Text labelTmp)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        if (capsuleSprite != null)
        {
            img.sprite = capsuleSprite;
            img.type = capsuleSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
        }
        else
        {
            img.sprite = BallMergeUITheme.GetRoundedRectSprite();
            img.type = Image.Type.Sliced;
            img.color = fallbackColor;
        }

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        labelTmp = CreateText(go.transform, "Label", label, fontSize, Color.white, new Vector2(0f, 3f), size - new Vector2(20f, 12f));
        return btn;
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
}
