using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactive Mini-Missions Quest modal displaying 3 Active Quests with live progress bars,
/// coin rewards, CLAIM buttons, and automatic quest rotation upon claim.
/// </summary>
public class MissionsModal : MonoBehaviour
{
    private static MissionsModal activeModal;

    private GameObject overlayObj;
    private Transform cardTransform;
    private Transform cardsContainer;
    private Action onClosedCallback;

    public static void Show(Transform canvasRoot, Action onClosed = null)
    {
        if (canvasRoot == null)
        {
            Canvas anyCanvas = FindAnyObjectByType<Canvas>();
            if (anyCanvas == null) return;
            canvasRoot = anyCanvas.transform;
        }

        if (activeModal == null)
        {
            GameObject host = new GameObject("MissionsModal");
            host.transform.SetParent(canvasRoot, false);
            RectTransform rt = host.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            activeModal = host.AddComponent<MissionsModal>();
            activeModal.BuildUI(host);
        }
        else if (activeModal.transform.parent != canvasRoot)
        {
            activeModal.transform.SetParent(canvasRoot, false);
        }

        activeModal.onClosedCallback = onClosed;
        activeModal.transform.SetAsLastSibling();
        activeModal.Open();
    }

    private void OnEnable()
    {
        GameEvents.OnMissionsChanged += HandleMissionsChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnMissionsChanged -= HandleMissionsChanged;
    }

    private void HandleMissionsChanged()
    {
        if (overlayObj != null && overlayObj.activeSelf)
        {
            RefreshCards();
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
        crt.sizeDelta = new Vector2(920f, 1080f);
        Image cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.09f, 0.12f, 0.21f, 0.98f);

        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.72f, 0.22f, 0.92f);
        outline.effectDistance = new Vector2(4f, -4f);

        // Header
        GameObject headerObj = new GameObject("HeaderStrip");
        headerObj.transform.SetParent(card.transform, false);
        RectTransform hrt = headerObj.AddComponent<RectTransform>();
        hrt.anchoredPosition = new Vector2(0f, 472f);
        hrt.sizeDelta = new Vector2(880f, 96f);
        Image headerImg = headerObj.AddComponent<Image>();
        headerImg.color = new Color(0.22f, 0.16f, 0.40f, 1f);

        CreateText(headerObj.transform, "Title", "MINI MISSIONS (3 ACTIVE QUESTS)", 38f, Color.white, Vector2.zero, new Vector2(740f, 68f));

        Button closeBtn = CreateButton(headerObj.transform, "CloseX", "X", new Color(0.82f, 0.22f, 0.28f, 1f), new Vector2(390f, 0f), new Vector2(72f, 72f), out _);
        closeBtn.onClick.AddListener(Close);

        // Cards Stack
        GameObject stackObj = new GameObject("QuestCardsStack");
        stackObj.transform.SetParent(card.transform, false);
        RectTransform srt = stackObj.AddComponent<RectTransform>();
        srt.anchoredPosition = new Vector2(0f, 10f);
        srt.sizeDelta = new Vector2(860f, 740f);

        VerticalLayoutGroup vlg = stackObj.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 12, 12);
        vlg.spacing = 22f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        cardsContainer = stackObj.transform;

        CreateText(card.transform, "FooterHint", "Claim rewards to immediately unlock fresh bonus quests!", 23f, new Color(0.75f, 0.86f, 1f), new Vector2(0f, -385f), new Vector2(840f, 40f));

        Button backBtn = CreateButton(card.transform, "CloseBtn", "CLOSE", new Color(0.26f, 0.34f, 0.48f, 1f), new Vector2(0f, -460f), new Vector2(340f, 74f), out _);
        backBtn.onClick.AddListener(Close);
    }

    private void Open()
    {
        overlayObj.SetActive(true);
        RefreshCards();

        if (cardTransform != null)
        {
            cardTransform.DOKill();
            cardTransform.localScale = Vector3.one * 0.78f;
            cardTransform.DOScale(1f, 0.28f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
    }

    private void RefreshCards()
    {
        if (cardsContainer == null) return;
        for (int i = cardsContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(cardsContainer.GetChild(i).gameObject);
        }

        MissionManager mgr = MissionManager.EnsureInstance();
        IReadOnlyList<ActiveMissionSlot> slots = mgr.ActiveSlots;
        for (int i = 0; i < slots.Count; i++)
        {
            BuildQuestCard(slots[i]);
        }
    }

    private void BuildQuestCard(ActiveMissionSlot slot)
    {
        if (slot == null || !slot.IsValid) return;

        MissionDefinitionSO def = slot.definition;
        GameObject card = new GameObject($"QuestCard_{slot.slotIndex}");
        card.transform.SetParent(cardsContainer, false);
        RectTransform rt = card.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(840f, 218f);

        Image bg = card.AddComponent<Image>();
        bg.color = slot.IsClaimable
            ? new Color(0.14f, 0.30f, 0.22f, 0.98f)
            : new Color(0.13f, 0.17f, 0.28f, 0.96f);

        Outline cardBorder = card.AddComponent<Outline>();
        cardBorder.effectColor = slot.IsClaimable
            ? new Color(0.35f, 1f, 0.55f, 0.95f)
            : new Color(def.accentColor.r, def.accentColor.g, def.accentColor.b, 0.55f);
        cardBorder.effectDistance = new Vector2(3f, -3f);

        // Left Color Stripe
        GameObject stripe = new GameObject("AccentStripe");
        stripe.transform.SetParent(card.transform, false);
        RectTransform stRt = stripe.AddComponent<RectTransform>();
        stRt.anchoredPosition = new Vector2(-406f, 0f);
        stRt.sizeDelta = new Vector2(18f, 198f);
        Image stImg = stripe.AddComponent<Image>();
        stImg.color = def.accentColor;

        // Title + Description
        TMP_Text titleTxt = CreateText(card.transform, "Title", def.title.ToUpperInvariant(), 32f, Color.white, new Vector2(-120f, 62f), new Vector2(510f, 44f));
        titleTxt.alignment = TextAlignmentOptions.Left;

        TMP_Text descTxt = CreateText(card.transform, "Desc", def.description, 23f, new Color(0.78f, 0.86f, 0.98f), new Vector2(-120f, 14f), new Vector2(510f, 54f));
        descTxt.alignment = TextAlignmentOptions.Left;

        // Progress Track
        GameObject barTrack = new GameObject("ProgressTrack");
        barTrack.transform.SetParent(card.transform, false);
        RectTransform btRt = barTrack.AddComponent<RectTransform>();
        btRt.anchoredPosition = new Vector2(-120f, -54f);
        btRt.sizeDelta = new Vector2(500f, 34f);
        Image trackImg = barTrack.AddComponent<Image>();
        trackImg.color = new Color(0.06f, 0.08f, 0.14f, 1f);

        GameObject barFill = new GameObject("Fill");
        barFill.transform.SetParent(barTrack.transform, false);
        RectTransform bfRt = barFill.AddComponent<RectTransform>();
        bfRt.anchorMin = new Vector2(0f, 0f);
        bfRt.anchorMax = new Vector2(Mathf.Clamp01(slot.NormalizedProgress), 1f);
        bfRt.offsetMin = new Vector2(2f, 2f);
        bfRt.offsetMax = new Vector2(-2f, -2f);
        Image fillImg = barFill.AddComponent<Image>();
        fillImg.color = slot.IsCompleted ? new Color(0.28f, 0.94f, 0.48f, 1f) : def.accentColor;

        CreateText(barTrack.transform, "ProgressText", $"{slot.progress} / {slot.Target}", 20f, Color.white, Vector2.zero, new Vector2(460f, 30f));

        // Right Reward & Action CTA
        CreateText(card.transform, "Reward", $"+{def.coinReward} COINS", 25f, new Color(1f, 0.85f, 0.24f), new Vector2(275f, 58f), new Vector2(220f, 36f));

        int capturedSlot = slot.slotIndex;
        if (slot.IsClaimable)
        {
            Button claimBtn = CreateButton(card.transform, "ClaimBtn", "CLAIM!", new Color(0.16f, 0.80f, 0.36f, 1f), new Vector2(275f, -26f), new Vector2(210f, 82f), out _);
            claimBtn.onClick.AddListener(() =>
            {
                if (MissionManager.EnsureInstance().ClaimMission(capturedSlot))
                {
                    RefreshCards();
                }
            });
            claimBtn.transform.DOScale(1.06f, 0.48f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(card);
        }
        else
        {
            GameObject activePill = new GameObject("ActivePill");
            activePill.transform.SetParent(card.transform, false);
            RectTransform apRt = activePill.AddComponent<RectTransform>();
            apRt.anchoredPosition = new Vector2(275f, -26f);
            apRt.sizeDelta = new Vector2(210f, 76f);
            Image apImg = activePill.AddComponent<Image>();
            apImg.color = new Color(0.18f, 0.22f, 0.34f, 0.95f);
            CreateText(activePill.transform, "Status", slot.rewardClaimed ? "CLAIMED" : "IN PROGRESS", 22f, new Color(0.75f, 0.82f, 0.95f), Vector2.zero, new Vector2(190f, 44f));
        }
    }

    public void Close()
    {
        GameEvents.OnPlaySFX?.Invoke("Click");
        if (overlayObj != null)
        {
            overlayObj.SetActive(false);
        }
        onClosedCallback?.Invoke();
        onClosedCallback = null;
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
        labelTmp = CreateText(go.transform, "Label", label, Mathf.Clamp(size.y * 0.36f, 22f, 34f), Color.white, Vector2.zero, size - new Vector2(14f, 8f));
        return btn;
    }
}
