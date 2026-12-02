using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Self-contained arcade HUD widget providing:
/// - Bottom Power-Up Bar (Swap, Rainbow, Hammer, Earthquake) integrated with PlayerDataManager coins
/// - Hammer targeting hint banner
/// - Live Gravity Flip countdown & Wind Zone indicator pill
/// - Optional live Coin balance badge for GameplayHUDPanel
/// </summary>
public class PowerUpHUDWidget : MonoBehaviour
{
    private struct BoosterButtonRefs
    {
        public Button button;
        public Image bgImage;
        public Image iconImage;
        public Image socketImage;
        public TMP_Text titleText;
        public TMP_Text costText;
        public Image costBadge;
    }

    private static readonly Color SWAP_COLOR = new Color(0.16f, 0.56f, 0.94f, 1f);
    private static readonly Color RAINBOW_COLOR = new Color(0.76f, 0.28f, 0.88f, 1f);
    private static readonly Color HAMMER_COLOR = new Color(0.92f, 0.36f, 0.20f, 1f);
    private static readonly Color SHAKE_COLOR = new Color(0.16f, 0.72f, 0.46f, 1f);

    private RectTransform rootRect;
    private GameObject bottomBarObj;
    private GameObject hammerHintObj;
    private GameObject coinsBadgeObj;
    private TMP_Text coinsText;

    private GameObject envPillObj;
    private Image envPillBg;
    private Image envProgressFill;
    private TMP_Text envStatusText;

    private BoosterButtonRefs swapBtn;
    private BoosterButtonRefs rainbowBtn;
    private BoosterButtonRefs hammerBtn;
    private BoosterButtonRefs shakeBtn;

    private bool showCoinsBadge = true;
    private bool initialized = false;
    private Tween hammerPulseTween;

    private static Sprite cachedPanelSprite;
    private static Sprite cachedRoundedRect;
    private static Sprite cachedBoosterCardSprite;
    private static Sprite cachedSwapIcon;
    private static Sprite cachedRainbowIcon;
    private static Sprite cachedHammerIcon;
    private static Sprite cachedShakeIcon;
    private static Sprite cachedCoinIcon;

    public static PowerUpHUDWidget AttachTo(Transform parent, bool includeCoinsBadge, Vector2? customBottomOffset = null)
    {
        if (parent == null) return null;

        PowerUpHUDWidget existing = parent.GetComponentInChildren<PowerUpHUDWidget>(true);
        if (existing != null)
        {
            existing.showCoinsBadge = includeCoinsBadge;
            existing.EnsureBuilt(customBottomOffset);
            existing.RefreshAll();
            return existing;
        }

        GameObject holder = new GameObject("PowerUpHUDWidget");
        holder.transform.SetParent(parent, false);
        RectTransform rt = holder.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        PowerUpHUDWidget widget = holder.AddComponent<PowerUpHUDWidget>();
        widget.showCoinsBadge = includeCoinsBadge;
        widget.EnsureBuilt(customBottomOffset);
        widget.RefreshAll();
        return widget;
    }

    private void OnEnable()
    {
        PlayerDataManager.OnCoinsChanged += HandleCoinsChanged;
        GameEvents.OnPowerUpsStateChanged += RefreshBoosterStates;
        GameEvents.OnHammerModeChanged += HandleHammerModeChanged;
        GameEvents.OnNextBallUpdated += RefreshBoosterStates;
        GameEvents.OnGravityShiftUpdated += HandleGravityUpdated;
        GameEvents.OnWindZonesCountChanged += HandleWindCountChanged;

        if (initialized)
        {
            RefreshAll();
        }
    }

    private void OnDisable()
    {
        PlayerDataManager.OnCoinsChanged -= HandleCoinsChanged;
        GameEvents.OnPowerUpsStateChanged -= RefreshBoosterStates;
        GameEvents.OnHammerModeChanged -= HandleHammerModeChanged;
        GameEvents.OnNextBallUpdated -= RefreshBoosterStates;
        GameEvents.OnGravityShiftUpdated -= HandleGravityUpdated;
        GameEvents.OnWindZonesCountChanged -= HandleWindCountChanged;
        hammerPulseTween?.Kill();
    }

    private void EnsureBuilt(Vector2? customBottomOffset)
    {
        if (initialized) return;
        initialized = true;
        rootRect = GetComponent<RectTransform>();

        Vector2 barPos = customBottomOffset ?? new Vector2(0f, 82f);
        BuildBottomBoosterBar(barPos);
        BuildHammerHintBanner(barPos + new Vector2(0f, 98f));
        BuildEnvironmentStatusPill();
        if (showCoinsBadge)
        {
            BuildCoinsBadge();
        }
    }

    private void BuildBottomBoosterBar(Vector2 anchoredPos)
    {
        bottomBarObj = new GameObject("PowerUpBottomBar");
        bottomBarObj.transform.SetParent(transform, false);
        RectTransform barRt = bottomBarObj.AddComponent<RectTransform>();
        barRt.anchorMin = new Vector2(0.5f, 0f);
        barRt.anchorMax = new Vector2(0.5f, 0f);
        barRt.pivot = new Vector2(0.5f, 0.5f);
        barRt.anchoredPosition = anchoredPos;
        barRt.sizeDelta = new Vector2(1012f, 146f);

        Image barBg = bottomBarObj.AddComponent<Image>();
        Sprite panelSpr = GetPanelSprite();
        barBg.sprite = panelSpr;
        barBg.type = Image.Type.Sliced;
        barBg.pixelsPerUnitMultiplier = 1.65f;
        barBg.color = panelSpr != cachedRoundedRect
            ? new Color(0.86f, 0.90f, 1f, 0.98f)
            : new Color(0.08f, 0.12f, 0.22f, 0.96f);

        Outline barOutline = bottomBarObj.AddComponent<Outline>();
        barOutline.effectColor = new Color(0.03f, 0.05f, 0.10f, 0.88f);
        barOutline.effectDistance = new Vector2(3f, -4f);

        HorizontalLayoutGroup hlg = bottomBarObj.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(22, 22, 16, 18);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;

        swapBtn = CreateBoosterButton(bottomBarObj.transform, "SwapBooster", "SWAP", GetSwapIcon(),
            SWAP_COLOR, new Color(0.75f, 0.96f, 1f), OnSwapClicked);
        rainbowBtn = CreateBoosterButton(bottomBarObj.transform, "RainbowBooster", "RAINBOW", GetRainbowIcon(),
            RAINBOW_COLOR, Color.white, OnRainbowClicked);
        hammerBtn = CreateBoosterButton(bottomBarObj.transform, "HammerBooster", "HAMMER", GetHammerIcon(),
            HAMMER_COLOR, Color.white, OnHammerClicked);
        shakeBtn = CreateBoosterButton(bottomBarObj.transform, "ShakeBooster", "SHAKE", GetShakeIcon(),
            SHAKE_COLOR, new Color(0.92f, 1f, 0.72f), OnShakeClicked);
    }

    private BoosterButtonRefs CreateBoosterButton(
        Transform parent,
        string objName,
        string label,
        Sprite iconSprite,
        Color baseColor,
        Color iconTint,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(objName);
        btnObj.transform.SetParent(parent, false);
        btnObj.AddComponent<RectTransform>();

        Image bg = btnObj.AddComponent<Image>();
        bg.sprite = GetBoosterCardSprite();
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 1.15f;
        bg.color = baseColor;

        Outline btnOutline = btnObj.AddComponent<Outline>();
        btnOutline.effectColor = new Color(0.05f, 0.07f, 0.14f, 0.9f);
        btnOutline.effectDistance = new Vector2(2f, -3f);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = bg;
        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(() =>
        {
            btnObj.transform.DOKill();
            btnObj.transform.localScale = Vector3.one;
            btnObj.transform.DOPunchScale(Vector3.one * -0.07f, 0.14f, 6, 0.6f).SetUpdate(true).SetLink(btnObj);
            onClick?.Invoke();
        });

        // Circular dark medallion socket behind booster icon (left)
        GameObject socketObj = new GameObject("IconSocket");
        socketObj.transform.SetParent(btnObj.transform, false);
        RectTransform socketRt = socketObj.AddComponent<RectTransform>();
        socketRt.anchorMin = new Vector2(0f, 0.5f);
        socketRt.anchorMax = new Vector2(0f, 0.5f);
        socketRt.pivot = new Vector2(0.5f, 0.5f);
        socketRt.anchoredPosition = new Vector2(44f, 2f);
        socketRt.sizeDelta = new Vector2(62f, 62f);
        Image socketImg = socketObj.AddComponent<Image>();
        socketImg.sprite = BallMergeUITheme.GetCircleSprite();
        socketImg.color = new Color(0.04f, 0.06f, 0.12f, 0.34f);
        socketImg.raycastTarget = false;

        // Crisp Icon centered inside medallion socket
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(socketObj.transform, false);
        RectTransform iconRt = iconObj.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 0.5f);
        iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = Vector2.zero;
        iconRt.sizeDelta = new Vector2(46f, 46f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.color = iconTint;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        // Booster Title Label (top right)
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(btnObj.transform, false);
        RectTransform titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.50f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(78f, 2f);
        titleRt.offsetMax = new Vector2(-10f, -8f);
        TMP_Text titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(titleTxt);
        titleTxt.text = label;
        titleTxt.fontSize = 23f;
        titleTxt.enableAutoSizing = true;
        titleTxt.fontSizeMin = 17f;
        titleTxt.fontSizeMax = 24f;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.color = Color.white;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.raycastTarget = false;
        Outline txtOutline = titleObj.AddComponent<Outline>();
        txtOutline.effectColor = new Color(0f, 0f, 0f, 0.65f);
        txtOutline.effectDistance = new Vector2(1.5f, -1.5f);

        // Dark sleek Cost Pill (bottom right)
        GameObject costObj = new GameObject("CostBadge");
        costObj.transform.SetParent(btnObj.transform, false);
        RectTransform costRt = costObj.AddComponent<RectTransform>();
        costRt.anchorMin = new Vector2(0f, 0f);
        costRt.anchorMax = new Vector2(1f, 0.48f);
        costRt.offsetMin = new Vector2(82f, 10f);
        costRt.offsetMax = new Vector2(-12f, -4f);
        Image costBg = costObj.AddComponent<Image>();
        costBg.sprite = GetRoundedRectSprite();
        costBg.type = Image.Type.Sliced;
        costBg.color = new Color(0.05f, 0.08f, 0.14f, 0.80f);
        costBg.raycastTarget = false;

        GameObject coinIconObj = new GameObject("CoinDot");
        coinIconObj.transform.SetParent(costObj.transform, false);
        RectTransform coinIconRt = coinIconObj.AddComponent<RectTransform>();
        coinIconRt.anchorMin = new Vector2(0f, 0.5f);
        coinIconRt.anchorMax = new Vector2(0f, 0.5f);
        coinIconRt.anchoredPosition = new Vector2(20f, 0f);
        coinIconRt.sizeDelta = new Vector2(24f, 24f);
        Image coinIconImg = coinIconObj.AddComponent<Image>();
        coinIconImg.sprite = GetCoinIcon();
        coinIconImg.color = Color.white;
        coinIconImg.preserveAspect = true;
        coinIconImg.raycastTarget = false;

        GameObject costTxtObj = new GameObject("CostText");
        costTxtObj.transform.SetParent(costObj.transform, false);
        RectTransform costTxtRt = costTxtObj.AddComponent<RectTransform>();
        costTxtRt.anchorMin = Vector2.zero;
        costTxtRt.anchorMax = Vector2.one;
        costTxtRt.offsetMin = new Vector2(32f, 0f);
        costTxtRt.offsetMax = new Vector2(-6f, 0f);
        TMP_Text costTxt = costTxtObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(costTxt);
        costTxt.text = "25";
        costTxt.fontSize = 22f;
        costTxt.enableAutoSizing = true;
        costTxt.fontSizeMin = 16f;
        costTxt.fontSizeMax = 22f;
        costTxt.fontStyle = FontStyles.Bold;
        costTxt.color = new Color(1f, 0.90f, 0.35f);
        costTxt.alignment = TextAlignmentOptions.Center;
        costTxt.raycastTarget = false;

        return new BoosterButtonRefs
        {
            button = btn,
            bgImage = bg,
            iconImage = iconImg,
            socketImage = socketImg,
            titleText = titleTxt,
            costText = costTxt,
            costBadge = costBg
        };
    }

    private void BuildHammerHintBanner(Vector2 anchoredPos)
    {
        hammerHintObj = new GameObject("HammerHintBanner");
        hammerHintObj.transform.SetParent(transform, false);
        RectTransform rt = hammerHintObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(760f, 48f);

        Image bg = hammerHintObj.AddComponent<Image>();
        bg.sprite = GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.88f, 0.24f, 0.16f, 0.95f);
        bg.raycastTarget = false;

        Outline hintOutline = hammerHintObj.AddComponent<Outline>();
        hintOutline.effectColor = new Color(1f, 0.85f, 0.35f, 0.85f);
        hintOutline.effectDistance = new Vector2(2f, -2f);

        GameObject txtObj = new GameObject("HintText");
        txtObj.transform.SetParent(hammerHintObj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtTxtSetup(txtRt);
        TMP_Text tmp = txtObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(tmp);
        tmp.text = "TAP ANY BALL TO POP  •  TAP HAMMER TO CANCEL";
        tmp.fontSize = 22f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        hammerHintObj.SetActive(false);
    }

    private static void txtTxtSetup(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(14f, 0f);
        rt.offsetMax = new Vector2(-14f, 0f);
    }

    private void BuildEnvironmentStatusPill()
    {
        envPillObj = new GameObject("EnvironmentStatusPill");
        envPillObj.transform.SetParent(transform, false);
        RectTransform rt = envPillObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 592f);
        rt.sizeDelta = new Vector2(410f, 44f);

        envPillBg = envPillObj.AddComponent<Image>();
        envPillBg.sprite = GetRoundedRectSprite();
        envPillBg.type = Image.Type.Sliced;
        envPillBg.color = new Color(0.10f, 0.14f, 0.24f, 0.90f);
        envPillBg.raycastTarget = false;

        GameObject fillObj = new GameObject("ProgressFill");
        fillObj.transform.SetParent(envPillObj.transform, false);
        RectTransform fillRt = fillObj.AddComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0f, 0f);
        fillRt.anchorMax = new Vector2(1f, 0f);
        fillRt.pivot = new Vector2(0.5f, 0f);
        fillRt.anchoredPosition = new Vector2(0f, 2f);
        fillRt.sizeDelta = new Vector2(-18f, 6f);
        envProgressFill = fillObj.AddComponent<Image>();
        envProgressFill.sprite = Texture2D.whiteTexture != null
            ? Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f))
            : null;
        envProgressFill.type = Image.Type.Filled;
        envProgressFill.fillMethod = Image.FillMethod.Horizontal;
        envProgressFill.color = new Color(0.35f, 0.90f, 1f, 0.95f);
        envProgressFill.raycastTarget = false;

        GameObject txtObj = new GameObject("EnvStatusText");
        txtObj.transform.SetParent(envPillObj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(12f, 4f);
        txtRt.offsetMax = new Vector2(-12f, -2f);
        envStatusText = txtObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(envStatusText);
        envStatusText.text = "WIND ZONE ACTIVE";
        envStatusText.fontSize = 21f;
        envStatusText.fontStyle = FontStyles.Bold;
        envStatusText.color = Color.white;
        envStatusText.alignment = TextAlignmentOptions.Center;
        envStatusText.raycastTarget = false;

        envPillObj.SetActive(false);
    }

    private void BuildCoinsBadge()
    {
        coinsBadgeObj = new GameObject("HUDCoinsBadge");
        coinsBadgeObj.transform.SetParent(transform, false);
        RectTransform rt = coinsBadgeObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(246f, 868f);
        rt.sizeDelta = new Vector2(236f, 56f);

        Image bg = coinsBadgeObj.AddComponent<Image>();
        bg.sprite = GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.10f, 0.14f, 0.25f, 0.94f);
        bg.raycastTarget = true;

        Button coinsAdBtn = coinsBadgeObj.AddComponent<Button>();
        coinsAdBtn.targetGraphic = bg;
        coinsAdBtn.onClick.AddListener(OnFreeCoinsAdClicked);

        Outline outline = coinsBadgeObj.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.80f, 0.22f, 0.72f);
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject iconObj = new GameObject("CoinIcon");
        iconObj.transform.SetParent(coinsBadgeObj.transform, false);
        RectTransform iconRt = iconObj.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(24f, 0f);
        iconRt.sizeDelta = new Vector2(30f, 30f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = GetCoinIcon();
        iconImg.color = Color.white;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        GameObject txtObj = new GameObject("CoinsText");
        txtObj.transform.SetParent(coinsBadgeObj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(40f, 0f);
        txtRt.offsetMax = new Vector2(-60f, 0f);
        coinsText = txtObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(coinsText);
        coinsText.text = "200";
        coinsText.fontSize = 24f;
        coinsText.fontStyle = FontStyles.Bold;
        coinsText.color = new Color(1f, 0.90f, 0.35f);
        coinsText.alignment = TextAlignmentOptions.Center;
        coinsText.raycastTarget = false;

        // Compact +AD pill tag so players know tapping awards +150 free coins via Rewarded Ad
        GameObject adChip = new GameObject("AdPlusChip");
        adChip.transform.SetParent(coinsBadgeObj.transform, false);
        RectTransform adRt = adChip.AddComponent<RectTransform>();
        adRt.anchorMin = new Vector2(1f, 0.5f);
        adRt.anchorMax = new Vector2(1f, 0.5f);
        adRt.anchoredPosition = new Vector2(-32f, 0f);
        adRt.sizeDelta = new Vector2(54f, 38f);
        Image adBg = adChip.AddComponent<Image>();
        adBg.sprite = GetRoundedRectSprite();
        adBg.type = Image.Type.Sliced;
        adBg.color = new Color(0.16f, 0.76f, 0.36f, 0.98f);
        adBg.raycastTarget = false;

        GameObject adTxtObj = new GameObject("Label");
        adTxtObj.transform.SetParent(adChip.transform, false);
        RectTransform atRt = adTxtObj.AddComponent<RectTransform>();
        atRt.anchorMin = Vector2.zero;
        atRt.anchorMax = Vector2.one;
        atRt.offsetMin = Vector2.zero;
        atRt.offsetMax = Vector2.zero;
        TMP_Text adTmp = adTxtObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(adTmp);
        adTmp.text = "+AD";
        adTmp.fontSize = 18f;
        adTmp.fontStyle = FontStyles.Bold;
        adTmp.color = Color.white;
        adTmp.alignment = TextAlignmentOptions.Center;
        adTmp.raycastTarget = false;
    }

    private void OnFreeCoinsAdClicked()
    {
        GameEvents.OnPlaySFX?.Invoke("Click");
        AdsManager.EnsureInstance().ShowRewarded(AdPlacement.HudFreeCoins, () =>
        {
            if (PlayerDataManager.HasInstance)
            {
                PlayerDataManager.Instance.AddCoins(150);
            }
            GameEvents.OnPlaySFX?.Invoke("MissionDone");
            GameEvents.OnShowToast?.Invoke("+150 FREE COINS!");
        });
    }

    public void RefreshAll()
    {
        int coins = PlayerDataManager.HasInstance ? PlayerDataManager.Instance.Coins : 200;
        HandleCoinsChanged(coins);
        RefreshBoosterStates();

        if (ContainerEnvironmentController.HasInstance)
        {
            var env = ContainerEnvironmentController.Instance;
            HandleGravityUpdated(env.ActiveDirection, env.ShiftRemainingSeconds, env.ShiftTotalSeconds);
        }
        else
        {
            HandleGravityUpdated(GravityShiftDirection.Normal, 0f, 5f);
        }
    }

    private void HandleCoinsChanged(int newCoins)
    {
        if (coinsText != null)
        {
            coinsText.text = newCoins.ToString("N0");
        }
        RefreshBoosterStates();
    }

    private void RefreshBoosterStates()
    {
        if (!initialized) return;

        PowerUpManager pm = PowerUpManager.HasInstance ? PowerUpManager.Instance : FindAnyObjectByType<PowerUpManager>();
        int swapCost = pm != null ? pm.SwapCost : 25;
        int rainbowCost = pm != null ? pm.RainbowCost : 60;
        int hammerCost = pm != null ? pm.HammerCost : 45;
        int shakeCost = pm != null ? pm.ShakeCost : 35;
        bool hammerActive = pm != null && pm.IsHammerMode;

        int coins = PlayerDataManager.HasInstance ? PlayerDataManager.Instance.Coins : 9999;

        UpdateBoosterVisual(swapBtn, swapCost, coins >= swapCost, false, SWAP_COLOR);
        UpdateBoosterVisual(rainbowBtn, rainbowCost, coins >= rainbowCost, false, RAINBOW_COLOR);
        UpdateBoosterVisual(hammerBtn, hammerCost, coins >= hammerCost || hammerActive, hammerActive, HAMMER_COLOR);
        UpdateBoosterVisual(shakeBtn, shakeCost, coins >= shakeCost, false, SHAKE_COLOR);

        if (hammerHintObj != null)
        {
            hammerHintObj.SetActive(hammerActive);
        }
    }

    private static void UpdateBoosterVisual(BoosterButtonRefs refs, int cost, bool affordable, bool highlighted, Color baseColor)
    {
        if (refs.costText != null)
        {
            refs.costText.text = highlighted ? "CANCEL" : cost.ToString();
            refs.costText.color = highlighted
                ? Color.white
                : (affordable ? new Color(1f, 0.90f, 0.35f) : new Color(1f, 0.42f, 0.38f));
        }

        if (refs.bgImage != null)
        {
            if (highlighted)
            {
                refs.bgImage.color = new Color(1f, 0.32f, 0.18f, 1f);
            }
            else
            {
                refs.bgImage.color = affordable
                    ? baseColor
                    : new Color(baseColor.r * 0.45f, baseColor.g * 0.45f, baseColor.b * 0.45f, 0.78f);
            }
        }

        if (refs.titleText != null)
        {
            refs.titleText.color = affordable || highlighted ? Color.white : new Color(0.85f, 0.88f, 0.95f, 0.75f);
        }

        if (refs.iconImage != null)
        {
            Color ic = refs.iconImage.color;
            ic.a = affordable || highlighted ? 1f : 0.6f;
            refs.iconImage.color = ic;
        }
    }

    private void HandleHammerModeChanged(bool active)
    {
        RefreshBoosterStates();
        hammerPulseTween?.Kill();
        if (hammerBtn.bgImage != null)
        {
            hammerBtn.bgImage.transform.localScale = Vector3.one;
            if (active)
            {
                hammerPulseTween = hammerBtn.bgImage.transform
                    .DOScale(1.06f, 0.42f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetUpdate(true)
                    .SetLink(hammerBtn.bgImage.gameObject);
            }
        }
    }

    private void HandleGravityUpdated(GravityShiftDirection dir, float remaining, float total)
    {
        if (!initialized || envPillObj == null) return;

        int windCount = ContainerEnvironmentController.HasInstance ? ContainerEnvironmentController.Instance.ActiveWindZoneCount : 0;

        if (dir != GravityShiftDirection.Normal && remaining > 0f)
        {
            envPillObj.SetActive(true);
            string dirLabel = dir == GravityShiftDirection.Left
                ? "GRAVITY ← LEFT"
                : (dir == GravityShiftDirection.Right
                    ? "GRAVITY → RIGHT"
                    : (dir == GravityShiftDirection.Up ? "GRAVITY ↑ UP" : "GRAVITY ↓ DOWN"));
            if (envStatusText != null) envStatusText.text = $"{dirLabel}  {remaining:0.0}s";
            if (envProgressFill != null)
            {
                envProgressFill.gameObject.SetActive(true);
                envProgressFill.fillAmount = total > 0.01f ? Mathf.Clamp01(remaining / total) : 0f;
                envProgressFill.color = dir == GravityShiftDirection.Up
                    ? new Color(0.32f, 0.92f, 1f, 0.95f)
                    : (dir == GravityShiftDirection.Down
                        ? new Color(1f, 0.68f, 0.22f, 0.95f)
                        : new Color(0.84f, 0.50f, 1f, 0.95f));
            }
            if (envPillBg != null)
            {
                envPillBg.color = dir == GravityShiftDirection.Up
                    ? new Color(0.08f, 0.24f, 0.36f, 0.94f)
                    : (dir == GravityShiftDirection.Down
                        ? new Color(0.32f, 0.18f, 0.08f, 0.94f)
                        : new Color(0.22f, 0.12f, 0.34f, 0.94f));
            }
        }
        else if (windCount > 0)
        {
            envPillObj.SetActive(true);
            if (envStatusText != null) envStatusText.text = windCount > 1 ? $"WIND ZONES ACTIVE ({windCount})" : "WIND ZONE ACTIVE";
            if (envProgressFill != null) envProgressFill.gameObject.SetActive(false);
            if (envPillBg != null) envPillBg.color = new Color(0.08f, 0.22f, 0.30f, 0.88f);
        }
        else
        {
            envPillObj.SetActive(false);
        }
    }

    private void HandleWindCountChanged(int count)
    {
        if (ContainerEnvironmentController.HasInstance)
        {
            var env = ContainerEnvironmentController.Instance;
            HandleGravityUpdated(env.ActiveDirection, env.ShiftRemainingSeconds, env.ShiftTotalSeconds);
        }
        else
        {
            HandleGravityUpdated(GravityShiftDirection.Normal, 0f, 5f);
        }
    }

    private static PowerUpManager EnsurePowerUpManager()
    {
        if (PowerUpManager.HasInstance) return PowerUpManager.Instance;
        PowerUpManager existing = FindAnyObjectByType<PowerUpManager>();
        if (existing != null) return existing;
        GameObject obj = new GameObject("PowerUpManager");
        return obj.AddComponent<PowerUpManager>();
    }

    private void OnSwapClicked() => EnsurePowerUpManager().TryUseSwap();
    private void OnRainbowClicked() => EnsurePowerUpManager().TryUseRainbow();
    private void OnHammerClicked() => EnsurePowerUpManager().ToggleHammerMode();
    private void OnShakeClicked() => EnsurePowerUpManager().TryUseEarthquake();

    private static Sprite GetPanelSprite()
    {
        if (cachedPanelSprite != null) return cachedPanelSprite;
        cachedPanelSprite = Resources.Load<Sprite>("BallMerge/UI/Panel_GoldFrame");
        if (cachedPanelSprite == null) cachedPanelSprite = GetRoundedRectSprite();
        return cachedPanelSprite;
    }

    private static Sprite GetBoosterCardSprite()
    {
        if (cachedBoosterCardSprite != null) return cachedBoosterCardSprite;

        const int size = 64;
        const int radius = 14;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / (size - 1);
            for (int x = 0; x < size; x++)
            {
                int cx = Mathf.Clamp(x, radius, size - 1 - radius);
                int cy = Mathf.Clamp(y, radius, size - 1 - radius);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                float a = Mathf.Clamp01((radius - d) * 0.9f + 0.5f);

                // 3D arcade shading: bottom lip darker, middle clean, top rim glossy
                float shade = Mathf.Lerp(0.70f, 1.02f, Mathf.Clamp01((v - 0.14f) / 0.86f));
                if (v < 0.15f) shade = 0.58f; // 3D bottom depth lip
                else if (v > 0.72f) shade += (v - 0.72f) * 0.65f; // Top specular sheen

                Color col = new Color(Mathf.Min(1f, shade), Mathf.Min(1f, shade), Mathf.Min(1f, shade), a);
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        cachedBoosterCardSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18));
        return cachedBoosterCardSprite;
    }

    private static Sprite GetRoundedRectSprite()
    {
        if (cachedRoundedRect != null) return cachedRoundedRect;

        const int size = 32;
        const int radius = 8;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int cx = Mathf.Clamp(x, radius, size - 1 - radius);
                int cy = Mathf.Clamp(y, radius, size - 1 - radius);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                float a = Mathf.Clamp01((radius - d) * 0.85f + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        cachedRoundedRect = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
        return cachedRoundedRect;
    }

    private static Sprite GetCoinIcon()
    {
        if (cachedCoinIcon != null) return cachedCoinIcon;

        const int s = 64;
        Texture2D tex = CreateClearTex(s);
        Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
        Color rim = new Color(0.84f, 0.48f, 0.04f, 1f);
        Color bodyBright = new Color(1.0f, 0.88f, 0.20f, 1f);
        Color bodyWarm = new Color(0.96f, 0.68f, 0.08f, 1f);
        Color shine = new Color(1.0f, 0.98f, 0.78f, 1f);

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x, y);
                float dist = Vector2.Distance(p, c);
                if (dist > 29f) continue;

                float alpha = Mathf.Clamp01(29f - dist);
                Color col = dist > 23f ? rim : Color.Lerp(bodyWarm, bodyBright, (float)y / s);
                if (dist >= 16f && dist <= 19f) col = rim;
                if (Vector2.Distance(p, new Vector2(24f, 40f)) < 5f) col = shine;
                if (Mathf.Abs(x - 32) <= 2 && Mathf.Abs(y - 32) <= 8) col = shine;
                col.a = alpha;
                tex.SetPixel(x, y, col);
            }
        }
        tex.Apply();
        cachedCoinIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return cachedCoinIcon;
    }

    private static Sprite GetRainbowIcon()
    {
        if (cachedRainbowIcon != null) return cachedRainbowIcon;

        const int s = 64;
        Texture2D tex = CreateClearTex(s);
        Vector2 center = new Vector2(s * 0.5f, s * 0.5f);
        float outerR = 26f;
        float innerR = 12f;

        Vector2[] poly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.Deg2Rad * (90f + i * 36f);
            float r = (i % 2 == 0) ? outerR : innerR;
            poly[i] = center + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
        }

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                if (!PointInPolygon(p, poly)) continue;

                float angle01 = Mathf.Repeat(Mathf.Atan2(p.y - center.y, p.x - center.x) / (Mathf.PI * 2f) + 0.5f, 1f);
                Color hsv = Color.HSVToRGB(angle01, 0.85f, 1f);
                float distC = Vector2.Distance(p, center);
                Color c = distC < 8f ? Color.Lerp(Color.white, hsv, distC / 8f) : hsv;
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        cachedRainbowIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return cachedRainbowIcon;
    }

    private static Sprite GetSwapIcon()
    {
        if (cachedSwapIcon != null) return cachedSwapIcon;
        const int s = 64;
        Texture2D tex = CreateClearTex(s);
        Color glowCol = new Color(0.85f, 0.98f, 1f, 1f);
        DrawLine(tex, s, new Vector2(12, 43), new Vector2(50, 43), glowCol, 4);
        DrawLine(tex, s, new Vector2(39, 53), new Vector2(52, 43), glowCol, 4);
        DrawLine(tex, s, new Vector2(39, 33), new Vector2(52, 43), glowCol, 4);

        Color goldCol = new Color(1f, 0.88f, 0.30f, 1f);
        DrawLine(tex, s, new Vector2(52, 21), new Vector2(14, 21), goldCol, 4);
        DrawLine(tex, s, new Vector2(25, 31), new Vector2(12, 21), goldCol, 4);
        DrawLine(tex, s, new Vector2(25, 11), new Vector2(12, 21), goldCol, 4);
        tex.Apply();
        cachedSwapIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return cachedSwapIcon;
    }

    private static Sprite GetHammerIcon()
    {
        if (cachedHammerIcon != null) return cachedHammerIcon;
        const int s = 64;
        Texture2D tex = CreateClearTex(s);
        // Handle (warm wood)
        DrawLine(tex, s, new Vector2(13, 12), new Vector2(39, 38), new Color(0.95f, 0.72f, 0.34f, 1f), 4);
        // Heavy mallet head (metallic silver + gold cap)
        DrawLine(tex, s, new Vector2(25, 49), new Vector2(51, 23), new Color(0.92f, 0.95f, 1f, 1f), 7);
        DrawLine(tex, s, new Vector2(23, 51), new Vector2(29, 45), new Color(1f, 0.84f, 0.22f, 1f), 6);
        DrawLine(tex, s, new Vector2(47, 27), new Vector2(53, 21), new Color(1f, 0.84f, 0.22f, 1f), 6);
        tex.Apply();
        cachedHammerIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return cachedHammerIcon;
    }

    private static Sprite GetShakeIcon()
    {
        if (cachedShakeIcon != null) return cachedShakeIcon;
        const int s = 64;
        Texture2D tex = CreateClearTex(s);
        Vector2[] pts =
        {
            new Vector2(6, 32),
            new Vector2(16, 32),
            new Vector2(23, 52),
            new Vector2(32, 12),
            new Vector2(41, 50),
            new Vector2(48, 25),
            new Vector2(58, 32)
        };
        Color boltCol = new Color(1f, 0.94f, 0.42f, 1f);
        for (int i = 0; i < pts.Length - 1; i++)
        {
            DrawLine(tex, s, pts[i], pts[i + 1], boltCol, 4);
        }
        tex.Apply();
        cachedShakeIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return cachedShakeIcon;
    }

    private static Texture2D CreateClearTex(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Color[] clear = new Color[size * size];
        tex.SetPixels(clear);
        return tex;
    }

    private static void DrawLine(Texture2D tex, int size, Vector2 a, Vector2 b, Color col, int radius)
    {
        int steps = Mathf.Max(8, Mathf.CeilToInt(Vector2.Distance(a, b) * 2f));
        for (int i = 0; i <= steps; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, (float)i / steps);
            int cx = Mathf.RoundToInt(p.x);
            int cy = Mathf.RoundToInt(p.y);
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dy * dy > radius * radius) continue;
                    int px = cx + dx;
                    int py = cy + dy;
                    if (px >= 0 && px < size && py >= 0 && py < size)
                    {
                        tex.SetPixel(px, py, col);
                    }
                }
            }
        }
    }

    private static bool PointInPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        int n = poly.Length;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y + 1e-6f) + poly[i].x))
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
