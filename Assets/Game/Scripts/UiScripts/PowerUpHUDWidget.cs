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
        public TMP_Text titleText;
        public TMP_Text costText;
        public Image costBadge;
    }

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
    private static Sprite cachedSwapIcon;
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

        BuildBottomBoosterBar(customBottomOffset ?? new Vector2(0f, 80f));
        BuildHammerHintBanner((customBottomOffset ?? new Vector2(0f, 80f)) + new Vector2(0f, 92f));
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
        barRt.sizeDelta = new Vector2(996f, 128f);

        Image barBg = bottomBarObj.AddComponent<Image>();
        Sprite panelSpr = GetPanelSprite();
        barBg.sprite = panelSpr;
        barBg.type = Image.Type.Sliced;
        barBg.color = new Color(0.08f, 0.11f, 0.18f, 0.92f);

        HorizontalLayoutGroup hlg = bottomBarObj.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(16, 16, 12, 12);
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;

        swapBtn = CreateBoosterButton(bottomBarObj.transform, "SwapBooster", "SWAP", GetSwapIcon(),
            new Color(0.16f, 0.54f, 0.88f, 1f), OnSwapClicked);
        rainbowBtn = CreateBoosterButton(bottomBarObj.transform, "RainbowBooster", "RAINBOW", BallMergeUITheme.GetStarSprite(),
            new Color(0.76f, 0.28f, 0.84f, 1f), OnRainbowClicked);
        hammerBtn = CreateBoosterButton(bottomBarObj.transform, "HammerBooster", "HAMMER", GetHammerIcon(),
            new Color(0.88f, 0.36f, 0.20f, 1f), OnHammerClicked);
        shakeBtn = CreateBoosterButton(bottomBarObj.transform, "ShakeBooster", "SHAKE", GetShakeIcon(),
            new Color(0.18f, 0.68f, 0.48f, 1f), OnShakeClicked);
    }

    private BoosterButtonRefs CreateBoosterButton(
        Transform parent,
        string objName,
        string label,
        Sprite iconSprite,
        Color baseColor,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(objName);
        btnObj.transform.SetParent(parent, false);
        btnObj.AddComponent<RectTransform>();

        Image bg = btnObj.AddComponent<Image>();
        bg.sprite = GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = baseColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.onClick.AddListener(() =>
        {
            btnObj.transform.DOKill();
            btnObj.transform.localScale = Vector3.one;
            btnObj.transform.DOPunchScale(Vector3.one * -0.07f, 0.14f, 6, 0.6f).SetUpdate(true).SetLink(btnObj);
            onClick?.Invoke();
        });

        // Icon on left
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(btnObj.transform, false);
        RectTransform iconRt = iconObj.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = new Vector2(38f, 4f);
        iconRt.sizeDelta = new Vector2(46f, 46f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.raycastTarget = false;

        // Label on top-right
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(btnObj.transform, false);
        RectTransform titleRt = titleObj.AddComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.5f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(66f, 0f);
        titleRt.offsetMax = new Vector2(-10f, -6f);
        TMP_Text titleTxt = titleObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(titleTxt);
        titleTxt.text = label;
        titleTxt.fontSize = 23f;
        titleTxt.fontStyle = FontStyles.Bold;
        titleTxt.color = Color.white;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.raycastTarget = false;

        // Cost pill on bottom-right
        GameObject costObj = new GameObject("CostBadge");
        costObj.transform.SetParent(btnObj.transform, false);
        RectTransform costRt = costObj.AddComponent<RectTransform>();
        costRt.anchorMin = new Vector2(0f, 0f);
        costRt.anchorMax = new Vector2(1f, 0.5f);
        costRt.offsetMin = new Vector2(72f, 8f);
        costRt.offsetMax = new Vector2(-14f, -2f);
        Image costBg = costObj.AddComponent<Image>();
        costBg.sprite = GetRoundedRectSprite();
        costBg.type = Image.Type.Sliced;
        costBg.color = new Color(0.06f, 0.08f, 0.14f, 0.72f);
        costBg.raycastTarget = false;

        GameObject coinIconObj = new GameObject("CoinDot");
        coinIconObj.transform.SetParent(costObj.transform, false);
        RectTransform coinIconRt = coinIconObj.AddComponent<RectTransform>();
        coinIconRt.anchorMin = new Vector2(0f, 0.5f);
        coinIconRt.anchorMax = new Vector2(0f, 0.5f);
        coinIconRt.anchoredPosition = new Vector2(20f, 0f);
        coinIconRt.sizeDelta = new Vector2(20f, 20f);
        Image coinIconImg = coinIconObj.AddComponent<Image>();
        coinIconImg.sprite = GetCoinIcon();
        coinIconImg.color = new Color(1f, 0.86f, 0.24f);
        coinIconImg.raycastTarget = false;

        GameObject costTxtObj = new GameObject("CostText");
        costTxtObj.transform.SetParent(costObj.transform, false);
        RectTransform costTxtRt = costTxtObj.AddComponent<RectTransform>();
        costTxtRt.anchorMin = Vector2.zero;
        costTxtRt.anchorMax = Vector2.one;
        costTxtRt.offsetMin = new Vector2(28f, 0f);
        costTxtRt.offsetMax = new Vector2(-6f, 0f);
        TMP_Text costTxt = costTxtObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(costTxt);
        costTxt.text = "25";
        costTxt.fontSize = 21f;
        costTxt.fontStyle = FontStyles.Bold;
        costTxt.color = new Color(1f, 0.90f, 0.35f);
        costTxt.alignment = TextAlignmentOptions.Center;
        costTxt.raycastTarget = false;

        return new BoosterButtonRefs
        {
            button = btn,
            bgImage = bg,
            iconImage = iconImg,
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
        bg.color = new Color(0.88f, 0.24f, 0.16f, 0.94f);
        bg.raycastTarget = false;

        GameObject txtObj = new GameObject("HintText");
        txtObj.transform.SetParent(hammerHintObj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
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
        rt.anchoredPosition = new Vector2(254f, 868f);
        rt.sizeDelta = new Vector2(204f, 54f);

        Image bg = coinsBadgeObj.AddComponent<Image>();
        bg.sprite = GetRoundedRectSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.11f, 0.15f, 0.24f, 0.92f);
        bg.raycastTarget = false;

        GameObject iconObj = new GameObject("CoinIcon");
        iconObj.transform.SetParent(coinsBadgeObj.transform, false);
        RectTransform iconRt = iconObj.AddComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(26f, 0f);
        iconRt.sizeDelta = new Vector2(28f, 28f);
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = GetCoinIcon();
        iconImg.color = new Color(1f, 0.86f, 0.24f);
        iconImg.raycastTarget = false;

        GameObject txtObj = new GameObject("CoinsText");
        txtObj.transform.SetParent(coinsBadgeObj.transform, false);
        RectTransform txtRt = txtObj.AddComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(46f, 0f);
        txtRt.offsetMax = new Vector2(-10f, 0f);
        coinsText = txtObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(coinsText);
        coinsText.text = "200";
        coinsText.fontSize = 26f;
        coinsText.fontStyle = FontStyles.Bold;
        coinsText.color = new Color(1f, 0.90f, 0.35f);
        coinsText.alignment = TextAlignmentOptions.Center;
        coinsText.raycastTarget = false;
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

        UpdateBoosterVisual(swapBtn, swapCost, coins >= swapCost, false, new Color(0.16f, 0.54f, 0.88f, 1f));
        UpdateBoosterVisual(rainbowBtn, rainbowCost, coins >= rainbowCost, false, new Color(0.76f, 0.28f, 0.84f, 1f));
        UpdateBoosterVisual(hammerBtn, hammerCost, coins >= hammerCost || hammerActive, hammerActive, new Color(0.88f, 0.36f, 0.20f, 1f));
        UpdateBoosterVisual(shakeBtn, shakeCost, coins >= shakeCost, false, new Color(0.18f, 0.68f, 0.48f, 1f));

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
                    : new Color(baseColor.r * 0.45f, baseColor.g * 0.45f, baseColor.b * 0.45f, 0.72f);
            }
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
        cachedCoinIcon = BallMergeUITheme.GetCircleSprite();
        return cachedCoinIcon;
    }

    private static Sprite GetSwapIcon()
    {
        if (cachedSwapIcon != null) return cachedSwapIcon;
        const int s = 64;
        Texture2D tex = CreateClearTex(s);
        DrawLine(tex, s, new Vector2(14, 42), new Vector2(48, 42), Color.white, 4);
        DrawLine(tex, s, new Vector2(38, 52), new Vector2(50, 42), Color.white, 4);
        DrawLine(tex, s, new Vector2(38, 32), new Vector2(50, 42), Color.white, 4);

        DrawLine(tex, s, new Vector2(50, 22), new Vector2(16, 22), Color.white, 4);
        DrawLine(tex, s, new Vector2(26, 32), new Vector2(14, 22), Color.white, 4);
        DrawLine(tex, s, new Vector2(26, 12), new Vector2(14, 22), Color.white, 4);
        tex.Apply();
        cachedSwapIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return cachedSwapIcon;
    }

    private static Sprite GetHammerIcon()
    {
        if (cachedHammerIcon != null) return cachedHammerIcon;
        const int s = 64;
        Texture2D tex = CreateClearTex(s);
        // Handle
        DrawLine(tex, s, new Vector2(16, 14), new Vector2(40, 38), Color.white, 4);
        // Head
        DrawLine(tex, s, new Vector2(26, 48), new Vector2(50, 24), Color.white, 7);
        tex.Apply();
        cachedHammerIcon = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
        return cachedHammerIcon;
    }

    private static Sprite GetShakeIcon()
    {
        if (cachedShakeIcon != null) return cachedShakeIcon;
        const int s = 64;
        Texture2D tex = CreateClearTex(s);
        // Zigzag seismic wave
        Vector2[] pts =
        {
            new Vector2(8, 32),
            new Vector2(18, 32),
            new Vector2(24, 50),
            new Vector2(32, 14),
            new Vector2(40, 48),
            new Vector2(46, 26),
            new Vector2(56, 32)
        };
        for (int i = 0; i < pts.Length - 1; i++)
        {
            DrawLine(tex, s, pts[i], pts[i + 1], Color.white, 3);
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
}
