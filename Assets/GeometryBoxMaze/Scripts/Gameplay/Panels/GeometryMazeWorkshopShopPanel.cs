using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the full-screen Workshop panel (`CosmeticsShopOverlay`) with its own Inspector
    /// references, live interactive 2.5D board &amp; 3D rolling marble preview stage,
    /// marble skin / board theme grids, and 1-level free ad trials.
    /// </summary>
    public class GeometryMazeWorkshopShopPanel : MonoBehaviour
    {
        private static readonly string[] ThemeSubtitles =
        {
            "CAMLIN STEEL TIN",
            "WARM OAK TRAY",
            "NEON CYAN BOARD",
            "ROSE QUARTZ BOX"
        };

        private enum ShopItemKind
        {
            MarbleSkin = 0,
            BoardTheme = 1,
            UiTheme = 2,
            Trail = 3,
            Sticker = 4
        }

        private const int TRAIL_DOT_COUNT = 7;

        [Header("Shop Catalog SO")]
        [SerializeField] private GeometryMazeShopCatalog shopCatalog;

        [Header("Workshop Frame & Header")]
        [SerializeField] private Transform shopCard; // WorkshopShell
        [SerializeField] private Button shopCloseBtn;
        [SerializeField] private Button shopCoinsAdBtn;
        [SerializeField] private TMP_Text shopCoinsText;
        [SerializeField] private TMP_Text shopStatusText;
        [SerializeField] private Button tabMarblesBtn;
        [SerializeField] private Button tabThemesBtn;
        [SerializeField] private Button tabUiThemesBtn;
        [SerializeField] private Button tabTrailsBtn;
        [SerializeField] private Button tabStickersBtn;
        [SerializeField] private TMP_Text tabMarblesLabel;
        [SerializeField] private TMP_Text tabThemesLabel;
        [SerializeField] private TMP_Text tabUiThemesLabel;
        [SerializeField] private TMP_Text tabTrailsLabel;
        [SerializeField] private TMP_Text tabStickersLabel;
        [SerializeField] private GameObject marblesSectionRoot;
        [SerializeField] private GameObject themesSectionRoot;
        [SerializeField] private GameObject uiThemesSectionRoot;
        [SerializeField] private GameObject trailsSectionRoot;
        [SerializeField] private GameObject stickersSectionRoot;
        [SerializeField] private ScrollRect shopScrollRect;
        [SerializeField] private RectTransform shopScrollViewport;
        [SerializeField] private RectTransform shopScrollContent;

        [Header("Live 2.5D Board & Marble Stage Refs")]
        [SerializeField] private RectTransform liveBoardStageRt;
        [SerializeField] private RectTransform miniBoardRig;
        [SerializeField] private Image shopFullDeskBg;
        [SerializeField] private Image stageDeskBg;
        [SerializeField] private Image stageOuterFrame;
        [SerializeField] private Image stageInnerTray;
        [SerializeField] private Image[] stageWallTops = new Image[4];
        [SerializeField] private Image[] stageWallExtrudes = new Image[4];
        [SerializeField] private RectTransform[] stageWallShadows = new RectTransform[4];
        [SerializeField] private TMP_Text previewBoardPillText;
        [SerializeField] private TMP_Text previewMarblePillText;
        [SerializeField] private RectTransform stageGoldPinRt;
        [SerializeField] private RectTransform stageBoxShadowRt;
        [SerializeField] private RectTransform stageBallRt;
        [SerializeField] private RectTransform stageBallShadowRt;
        [SerializeField] private Image stageBallImage;
        [SerializeField] private Image[] stageTrailDots = new Image[TRAIL_DOT_COUNT];
        [SerializeField] private Image stageStickerBadgeBg;
        [SerializeField] private Image stageStickerBadgeStar;

        [Header("Footer CTA")]
        [SerializeField] private TMP_Text footerSelTitleText;
        [SerializeField] private TMP_Text footerSelSubText;
        [SerializeField] private Button footerActionBtn;
        [SerializeField] private TMP_Text footerActionLabel;
        [SerializeField] private Button footerTrialBtn;
        [SerializeField] private TMP_Text footerTrialLabel;

        [Header("Catalog Tiles")]
        [SerializeField] private List<Button> skinSelectButtons = new List<Button>();
        [SerializeField] private List<Image> skinOutlineImages = new List<Image>();
        [SerializeField] private List<Button> skinButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> skinButtonLabels = new List<TMP_Text>();
        [SerializeField] private List<Button> skinTrialButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> skinTrialLabels = new List<TMP_Text>();
        [SerializeField] private List<TMP_Text> skinSubLabels = new List<TMP_Text>();
        [SerializeField] private List<Image> skinPreviewImages = new List<Image>();

        [SerializeField] private List<Button> themeSelectButtons = new List<Button>();
        [SerializeField] private List<Image> themeOutlineImages = new List<Image>();
        [SerializeField] private List<Button> themeButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> themeButtonLabels = new List<TMP_Text>();
        [SerializeField] private List<Button> themeTrialButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> themeTrialLabels = new List<TMP_Text>();
        [SerializeField] private List<TMP_Text> themeSubLabels = new List<TMP_Text>();

        [SerializeField] private List<Button> uiThemeSelectButtons = new List<Button>();
        [SerializeField] private List<Image> uiThemeOutlineImages = new List<Image>();
        [SerializeField] private List<Button> uiThemeButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> uiThemeButtonLabels = new List<TMP_Text>();
        [SerializeField] private List<Button> uiThemeTrialButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> uiThemeTrialLabels = new List<TMP_Text>();
        [SerializeField] private List<TMP_Text> uiThemeSubLabels = new List<TMP_Text>();

        [SerializeField] private List<Button> trailSelectButtons = new List<Button>();
        [SerializeField] private List<Image> trailOutlineImages = new List<Image>();
        [SerializeField] private List<Button> trailButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> trailButtonLabels = new List<TMP_Text>();
        [SerializeField] private List<Button> trailTrialButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> trailTrialLabels = new List<TMP_Text>();
        [SerializeField] private List<TMP_Text> trailSubLabels = new List<TMP_Text>();

        [SerializeField] private List<Button> stickerSelectButtons = new List<Button>();
        [SerializeField] private List<Image> stickerOutlineImages = new List<Image>();
        [SerializeField] private List<Button> stickerButtons = new List<Button>();
        [SerializeField] private List<TMP_Text> stickerButtonLabels = new List<TMP_Text>();
        [SerializeField] private List<TMP_Text> stickerSubLabels = new List<TMP_Text>();

        private readonly List<Material> skinPreviewMaterials = new List<Material>();
        private Material stageBallMaterial;
        private Sprite cachedChromeBallSprite;
        private Action onStateChanged;
        private Action<string> onToastMessage;
        private Action onWatchAdCoinsCb;
        private Action onPlayWithTrial;

        private int activeShopTab; // 0=Marbles, 1=Trails, 2=Boards, 3=UI Themes, 4=Stickers
        private int previewSkinIndex;
        private int previewThemeIndex;
        private int previewUiThemeIndex;
        private int previewTrailIndex;
        private int previewStickerIndex;
        private ShopItemKind lastSelectionKind = ShopItemKind.MarbleSkin;

        private float stageAnimTime;
        private Vector2 stagePrevBallPos;
        private Quaternion stageBallRollRot = Quaternion.identity;
        private readonly Vector2[] stageTrailHistory = new Vector2[TRAIL_DOT_COUNT];
        private bool isStageDragging;
        private Vector2 stageDragOrigin;
        private Vector2 stageManualTilt;
        private Vector2 stageSmoothedTilt;
        private readonly Vector2[] wallShadowBasePositions = new Vector2[4];
        private bool wallShadowBasesCached;

        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropAccentColor = Shader.PropertyToID("_AccentColor");
        private static readonly int PropSkinMode = Shader.PropertyToID("_SkinMode");
        private static readonly int PropDiscRadius = Shader.PropertyToID("_DiscRadius");
        private static readonly int PropHighlightDir = Shader.PropertyToID("_HighlightDir");
        private static readonly int PropRollRow0 = Shader.PropertyToID("_RollRow0");
        private static readonly int PropRollRow1 = Shader.PropertyToID("_RollRow1");
        private static readonly int PropRollRow2 = Shader.PropertyToID("_RollRow2");
        private static readonly int PropSpeedNorm = Shader.PropertyToID("_SpeedNorm");

        public bool IsOpen => gameObject.activeSelf;

        public void SetShopCatalog(GeometryMazeShopCatalog catalog)
        {
            if (catalog != null) shopCatalog = catalog;
            if (shopCatalog != null) GeometryMazeCosmetics.SetCatalog(shopCatalog);
        }

        public void BuildInTarget(
            Sprite cardSprite,
            Sprite pillSprite,
            TMP_FontAsset font,
            Sprite chromeBallSprite = null,
            GeometryMazeShopPreviewSprites previewSprites = default,
            GeometryMazeShopCatalog overrideCatalog = null)
        {
            SetShopCatalog(overrideCatalog);

            GeometryMazeShopPreviewSprites merged = MergePreviewFallbacks(previewSprites, cardSprite, pillSprite, chromeBallSprite);
            cachedChromeBallSprite = merged.chromeBall;
            Sprite pill = pillSprite != null ? pillSprite : GeometryMazeRuntimeSprites.GetPillSprite();

            ClearRuntimeReferences();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GeometryMazeUIKit.DestroyObjectCompat(transform.GetChild(i).gameObject);
            }

            RectTransform rootRt = GeometryMazeUIKit.GetOrAddComponent<RectTransform>(gameObject);
            GeometryMazeUIKit.StretchRect(rootRt, 0f, 0f, 0f, 0f);
            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: true);

            shopFullDeskBg = GeometryMazeUIKit.CreateImage(transform, "ShopDeskBg", Vector2.zero, Vector2.zero, merged.deskWood, new Color(0.86f, 0.80f, 0.74f, 1f), false, raycastTarget: true);
            GeometryMazeUIKit.StretchRect(shopFullDeskBg.rectTransform, 0f, 0f, 0f, 0f);

            Image shade = GeometryMazeUIKit.CreateImage(transform, "ShopBgShade", Vector2.zero, Vector2.zero, null, new Color(0.05f, 0.08f, 0.14f, 0.34f), false, raycastTarget: false);
            GeometryMazeUIKit.StretchRect(shade.rectTransform, 0f, 0f, 0f, 0f);

            GameObject shell = GeometryMazeUIKit.CreateFullScreenPanel(transform, "WorkshopShell");
            shopCard = shell.transform;
            GeometryMazeUIKit.StretchRect(shell.GetComponent<RectTransform>(), 14f, 14f, 14f, 12f);

            GameObject shellBgClip = GeometryMazeUIKit.CreateFullScreenPanel(shell.transform, "WorkshopBgClip");
            Image shellPaper = shellBgClip.AddComponent<Image>();
            shellPaper.sprite = cardSprite;
            GeometryMazeUIKit.ConfigureSlicedImage(shellPaper, cardSprite, new Vector2(1040f, 1880f));
            shellPaper.color = GeometryMazeUIKit.PaperIvory;
            shellPaper.raycastTarget = true;
            shellBgClip.AddComponent<RectMask2D>();

            if (merged.graphPaper != null && !merged.graphPaper.packed && merged.graphPaper.texture != null)
            {
                GameObject gpObj = new GameObject("GraphPaperBg");
                gpObj.transform.SetParent(shellBgClip.transform, false);
                RawImage gp = gpObj.AddComponent<RawImage>();
                gp.texture = merged.graphPaper.texture;
                gp.color = new Color(1f, 1f, 1f, 0.32f);
                gp.raycastTarget = false;
                gp.uvRect = new Rect(0f, 0f, 2.3f, 4.1f);
                GeometryMazeUIKit.StretchRect(gp.rectTransform, 0f, 0f, 0f, 0f);
            }

            BuildWorkshopHeader(shell.transform, pill, font, merged);
            BuildLiveBoardStage(shell.transform, pill, font, merged);
            BuildTabBar(shell.transform, pill, font);
            BuildCatalogScrollArea(shell.transform, cardSprite, pill, font, merged);
            BuildShopFooterBar(shell.transform, pill, font);

            gameObject.SetActive(false);
        }

        public void Initialize(
            Sprite cardSprite,
            Sprite pillSprite,
            TMP_FontAsset font,
            Action stateChangedCallback,
            Action<string> toastCallback = null,
            Sprite chromeBallSprite = null,
            GeometryMazeShopPreviewSprites previewSprites = default,
            Action onWatchAdCoins = null,
            GeometryMazeShopCatalog overrideCatalog = null,
            Action playWithTrialCallback = null)
        {
            SetShopCatalog(overrideCatalog);
            onStateChanged = stateChangedCallback;
            onToastMessage = toastCallback;
            onWatchAdCoinsCb = onWatchAdCoins;
            onPlayWithTrial = playWithTrialCallback;

            GeometryMazeShopPreviewSprites merged = MergePreviewFallbacks(previewSprites, cardSprite, pillSprite, chromeBallSprite);
            cachedChromeBallSprite = merged.chromeBall;
            Sprite pill = pillSprite != null ? pillSprite : GeometryMazeRuntimeSprites.GetPillSprite();

            if (NeedsWorkshopUpgrade())
            {
                BuildInTarget(cardSprite, pill, font, merged.chromeBall, merged, overrideCatalog);
            }

            CacheMissingRefsFromHierarchy();
            SyncEquippedIndicesToPreview();
            ApplyStageBoardSpritesIfMissing(merged);
            SetupLiveShopPreviews();
            BindCallbacks();
            ApplyResponsiveLayout();
            RefreshShopModal();
        }

        public void Open()
        {
            SyncEquippedIndicesToPreview();
            lastSelectionKind = ResolveKindForTab(activeShopTab);
            ResetStageBallMotion();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ApplyResponsiveLayout();
            RefreshShopModal();
            if (shopScrollRect != null)
            {
                shopScrollRect.verticalNormalizedPosition = 1f;
            }
            if (shopCard != null && Application.isPlaying)
            {
                shopCard.DOKill();
                shopCard.localScale = Vector3.one * 0.96f;
                shopCard.DOScale(1f, 0.22f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(shopCard.gameObject);
            }
        }

        public void Close()
        {
            isStageDragging = false;
            gameObject.SetActive(false);
        }

        public void ApplyResponsiveLayout()
        {
            if (shopCard == null && !NeedsWorkshopUpgrade())
            {
                shopCard = transform.Find("WorkshopShell");
            }
            if (!gameObject.activeInHierarchy && Application.isPlaying && shopCard == null) return;
            if (shopCard is not RectTransform shellRt) return;

            GeometryMazeUIKit.GetRootCanvasSize(transform, out Vector2 canvasSize);
            GeometryMazeUIKit.GetSafeAreaInsets(transform, out float leftInset, out float bottomInset, out float rightInset, out float topInset);

            const float MaxWorkshopWidth = 1084f;
            float leftPad = 14f + leftInset;
            float rightPad = 14f + rightInset;
            if (canvasSize.x - (leftPad + rightPad) > MaxWorkshopWidth)
            {
                float centeredPad = (canvasSize.x - MaxWorkshopWidth) * 0.5f;
                leftPad = Mathf.Max(leftPad, centeredPad);
                rightPad = Mathf.Max(rightPad, centeredPad);
            }

            float bottomPad = 14f + bottomInset;
            float topPad = 12f + topInset;

            shellRt.anchorMin = Vector2.zero;
            shellRt.anchorMax = Vector2.one;
            shellRt.offsetMin = new Vector2(leftPad, bottomPad);
            shellRt.offsetMax = new Vector2(-rightPad, -topPad);

            float shellW = Mathf.Max(420f, canvasSize.x - leftPad - rightPad);
            float shellH = Mathf.Max(600f, canvasSize.y - topPad - bottomPad);

            const float headerH = 124f;
            const float footerH = 156f;
            const float tabH = 84f;
            const float minCatalogH = 300f;
            float maxStageH = Mathf.Min(560f, Mathf.Max(290f, shellH - headerH - tabH - footerH - minCatalogH - 36f));
            float stageH = Mathf.Clamp(shellH * 0.30f, 290f, maxStageH);

            if (liveBoardStageRt != null)
            {
                liveBoardStageRt.anchorMin = new Vector2(0f, 1f);
                liveBoardStageRt.anchorMax = new Vector2(1f, 1f);
                liveBoardStageRt.pivot = new Vector2(0.5f, 1f);
                liveBoardStageRt.anchoredPosition = new Vector2(0f, -(headerH + 10f));
                liveBoardStageRt.sizeDelta = new Vector2(-36f, stageH);

                if (miniBoardRig != null)
                {
                    float boardAreaW = Mathf.Max(260f, shellW - 76f);
                    float boardAreaH = Mathf.Max(180f, stageH - 104f);
                    float fit = Mathf.Clamp(Mathf.Min(boardAreaW / 540f, boardAreaH / 416f), 0.42f, 1.15f);
                    miniBoardRig.localScale = Vector3.one * fit;
                }
            }

            Transform tabBarTf = shellRt.Find("TabBar");
            if (tabBarTf is RectTransform tabRt)
            {
                tabRt.anchorMin = new Vector2(0f, 1f);
                tabRt.anchorMax = new Vector2(1f, 1f);
                tabRt.pivot = new Vector2(0.5f, 1f);
                tabRt.anchoredPosition = new Vector2(0f, -(headerH + stageH + 22f));
                tabRt.sizeDelta = new Vector2(-40f, tabH);
            }

            if (shopScrollViewport != null)
            {
                shopScrollViewport.anchorMin = Vector2.zero;
                shopScrollViewport.anchorMax = Vector2.one;
                shopScrollViewport.offsetMin = new Vector2(18f, footerH + 10f);
                shopScrollViewport.offsetMax = new Vector2(-18f, -(headerH + stageH + tabH + 34f));
            }
        }

        public void RefreshShopModal()
        {
            if (shopCoinsText != null)
            {
                shopCoinsText.text = $"{GeometryMazeProgress.Coins:N0}";
            }

            if (marblesSectionRoot != null) marblesSectionRoot.SetActive(activeShopTab == 0);
            if (trailsSectionRoot != null) trailsSectionRoot.SetActive(activeShopTab == 1);
            if (themesSectionRoot != null) themesSectionRoot.SetActive(activeShopTab == 2);
            if (uiThemesSectionRoot != null) uiThemesSectionRoot.SetActive(activeShopTab == 3);
            if (stickersSectionRoot != null) stickersSectionRoot.SetActive(activeShopTab == 4);
            if (shopScrollContent != null)
            {
                shopScrollContent.sizeDelta = new Vector2(0f, GetShopSectionContentHeight(activeShopTab));
            }

            if (tabMarblesBtn != null && tabMarblesBtn.targetGraphic is Image mTabBg)
            {
                mTabBg.color = activeShopTab == 0 ? GeometryMazeUIKit.SkyAccent : GeometryMazeUIKit.PaperChip;
            }
            if (tabMarblesLabel != null)
            {
                tabMarblesLabel.text = $"MARBLES ({GeometryMazeCosmetics.SkinCount})";
                tabMarblesLabel.color = activeShopTab == 0 ? Color.white : GeometryMazeUIKit.InkMuted;
            }
            if (tabTrailsBtn != null && tabTrailsBtn.targetGraphic is Image trTabBg)
            {
                trTabBg.color = activeShopTab == 1 ? new Color(0.54f, 0.24f, 0.86f, 1f) : GeometryMazeUIKit.PaperChip;
            }
            if (tabTrailsLabel != null)
            {
                tabTrailsLabel.text = $"TRAILS ({GeometryMazeCosmetics.TrailCount})";
                tabTrailsLabel.color = activeShopTab == 1 ? Color.white : GeometryMazeUIKit.InkMuted;
            }
            if (tabThemesBtn != null && tabThemesBtn.targetGraphic is Image tTabBg)
            {
                tTabBg.color = activeShopTab == 2 ? GeometryMazeUIKit.AmberSwitch : GeometryMazeUIKit.PaperChip;
            }
            if (tabThemesLabel != null)
            {
                tabThemesLabel.text = $"BOARDS ({GeometryMazeCosmetics.ThemeCount})";
                tabThemesLabel.color = activeShopTab == 2 ? Color.white : GeometryMazeUIKit.InkMuted;
            }
            if (tabUiThemesBtn != null && tabUiThemesBtn.targetGraphic is Image uTabBg)
            {
                uTabBg.color = activeShopTab == 3 ? new Color(0.18f, 0.34f, 0.78f, 1f) : GeometryMazeUIKit.PaperChip;
            }
            if (tabUiThemesLabel != null)
            {
                tabUiThemesLabel.text = $"THEMES ({GeometryMazeCosmetics.UiThemeCount})";
                tabUiThemesLabel.color = activeShopTab == 3 ? Color.white : GeometryMazeUIKit.InkMuted;
            }
            if (tabStickersBtn != null && tabStickersBtn.targetGraphic is Image stTabBg)
            {
                stTabBg.color = activeShopTab == 4 ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.PaperChip;
            }
            if (tabStickersLabel != null)
            {
                int unlCount = GeometryMazeCosmetics.GetUnlockedStickerCount(GeometryMazeProgress.TotalStarsEarnedQuick);
                tabStickersLabel.text = $"STICKERS ({unlCount}/{GeometryMazeCosmetics.StickerCount})";
                tabStickersLabel.color = activeShopTab == 4 ? Color.white : GeometryMazeUIKit.InkMuted;
            }

            Color trialTeal = new Color(0.08f, 0.62f, 0.50f, 1f);
            RefreshSkinTiles(trialTeal);
            RefreshTrailTiles(trialTeal);
            RefreshThemeTiles(trialTeal);
            RefreshUiThemeTiles(trialTeal);
            RefreshStickerTiles();
            ApplyLiveBoardAndMarblePreview();
            RefreshFooterCta();
        }

        private void ClearRuntimeReferences()
        {
            shopCard = null;
            shopCloseBtn = null;
            shopCoinsAdBtn = null;
            shopCoinsText = null;
            shopStatusText = null;
            tabMarblesBtn = null;
            tabThemesBtn = null;
            tabUiThemesBtn = null;
            tabTrailsBtn = null;
            tabStickersBtn = null;
            tabMarblesLabel = null;
            tabThemesLabel = null;
            tabUiThemesLabel = null;
            tabTrailsLabel = null;
            tabStickersLabel = null;
            marblesSectionRoot = null;
            themesSectionRoot = null;
            uiThemesSectionRoot = null;
            trailsSectionRoot = null;
            stickersSectionRoot = null;
            stageStickerBadgeBg = null;
            stageStickerBadgeStar = null;
            shopScrollRect = null;
            shopScrollViewport = null;
            shopScrollContent = null;
            liveBoardStageRt = null;
            miniBoardRig = null;
            shopFullDeskBg = null;
            stageDeskBg = null;
            stageOuterFrame = null;
            stageInnerTray = null;
            stageWallTops = new Image[4];
            stageWallExtrudes = new Image[4];
            stageWallShadows = new RectTransform[4];
            previewBoardPillText = null;
            previewMarblePillText = null;
            stageGoldPinRt = null;
            stageBoxShadowRt = null;
            stageBallRt = null;
            stageBallShadowRt = null;
            stageBallImage = null;
            stageTrailDots = new Image[TRAIL_DOT_COUNT];
            footerSelTitleText = null;
            footerSelSubText = null;
            footerActionBtn = null;
            footerActionLabel = null;
            footerTrialBtn = null;
            footerTrialLabel = null;
            wallShadowBasesCached = false;

            skinSelectButtons.Clear();
            skinOutlineImages.Clear();
            skinButtons.Clear();
            skinButtonLabels.Clear();
            skinTrialButtons.Clear();
            skinTrialLabels.Clear();
            skinSubLabels.Clear();
            skinPreviewImages.Clear();
            themeSelectButtons.Clear();
            themeOutlineImages.Clear();
            themeButtons.Clear();
            themeButtonLabels.Clear();
            themeTrialButtons.Clear();
            themeTrialLabels.Clear();
            themeSubLabels.Clear();
            uiThemeSelectButtons.Clear();
            uiThemeOutlineImages.Clear();
            uiThemeButtons.Clear();
            uiThemeButtonLabels.Clear();
            uiThemeTrialButtons.Clear();
            uiThemeTrialLabels.Clear();
            uiThemeSubLabels.Clear();
            trailSelectButtons.Clear();
            trailOutlineImages.Clear();
            trailButtons.Clear();
            trailButtonLabels.Clear();
            trailTrialButtons.Clear();
            trailTrialLabels.Clear();
            trailSubLabels.Clear();
            stickerSelectButtons.Clear();
            stickerOutlineImages.Clear();
            stickerButtons.Clear();
            stickerButtonLabels.Clear();
            stickerSubLabels.Clear();
        }

        private bool NeedsWorkshopUpgrade()
        {
            Transform shell = transform.Find("WorkshopShell");
            if (shell == null) return true;
            if (shell.Find("LiveBoardStage") == null) return true;
            if (shell.Find("WorkshopFooter/FooterTrialBtn") == null) return true;
            if (shell.Find("TabBar/TabUiThemesBtn") == null) return true;
            if (shell.Find("TabBar/TabTrailsBtn") == null) return true;
            if (shell.Find("TabBar/TabStickersBtn") == null) return true;
            if ((shell.Find("WorkshopHeader") as RectTransform)?.sizeDelta.y < 120f) return true;

            Transform content = shell.Find("CatalogViewport/CatalogContent");
            if (content == null) return true;
            Transform mRoot = content.Find("MarblesSection");
            Transform trRoot = content.Find("TrailsSection");
            Transform tRoot = content.Find("ThemesSection");
            Transform uRoot = content.Find("UiThemesSection");
            Transform sRoot = content.Find("StickersSection");
            if (mRoot == null || trRoot == null || tRoot == null || uRoot == null || sRoot == null) return true;
            return mRoot.childCount != GeometryMazeCosmetics.SkinCount
                || trRoot.childCount != GeometryMazeCosmetics.TrailCount
                || tRoot.childCount != GeometryMazeCosmetics.ThemeCount
                || uRoot.childCount != GeometryMazeCosmetics.UiThemeCount
                || sRoot.childCount != GeometryMazeCosmetics.StickerCount;
        }

        private void BuildWorkshopHeader(Transform shellParent, Sprite pillSprite, TMP_FontAsset font, GeometryMazeShopPreviewSprites ps)
        {
            GameObject header = GeometryMazeUIKit.CreateCard(shellParent, "WorkshopHeader", Vector2.zero, Vector2.zero, null, new Color(0.985f, 0.972f, 0.935f, 0.98f), raycastTarget: true);
            RectTransform hdrRt = header.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0f, 1f);
            hdrRt.anchorMax = new Vector2(1f, 1f);
            hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.anchoredPosition = Vector2.zero;
            hdrRt.sizeDelta = new Vector2(0f, 124f);

            Image hdrDiv = GeometryMazeUIKit.CreateImage(header.transform, "HeaderDivider", Vector2.zero, Vector2.zero, null, new Color(0.14f, 0.22f, 0.36f, 0.14f), false, raycastTarget: false);
            hdrDiv.rectTransform.anchorMin = new Vector2(0f, 0f);
            hdrDiv.rectTransform.anchorMax = new Vector2(1f, 0f);
            hdrDiv.rectTransform.pivot = new Vector2(0.5f, 0f);
            hdrDiv.rectTransform.anchoredPosition = Vector2.zero;
            hdrDiv.rectTransform.sizeDelta = new Vector2(0f, 3f);

            TMP_Text titleTxt = GeometryMazeUIKit.CreateText(header.transform, "Title", "WORKSHOP", new Vector2(28f, 18f), new Vector2(390f, 50f), 42f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            GeometryMazeUIKit.PinTopLeft(titleTxt.rectTransform, new Vector2(28f, -14f));
            TMP_Text subTxt = GeometryMazeUIKit.CreateText(header.transform, "Subtitle", "LIVE BOARD & MARBLE PREVIEW", new Vector2(28f, -24f), new Vector2(460f, 34f), 21f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Left, font);
            GeometryMazeUIKit.PinTopLeft(subTxt.rectTransform, new Vector2(28f, -72f));

            GameObject coinPill = GeometryMazeUIKit.CreateCard(header.transform, "ShopCoinsPill", Vector2.zero, new Vector2(308f, 72f), pillSprite, new Color(0.86f, 0.96f, 0.89f, 1f), raycastTarget: true);
            GeometryMazeUIKit.PinTopRight(coinPill.GetComponent<RectTransform>(), new Vector2(-120f, -26f));
            shopCoinsAdBtn = coinPill.AddComponent<Button>();
            shopCoinsAdBtn.targetGraphic = coinPill.GetComponent<Image>();

            GeometryMazeUIKit.CreateImage(coinPill.transform, "CoinIcon", new Vector2(-118f, 0f), new Vector2(36f, 36f), ps.circle, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(coinPill.transform, "CoinCore", new Vector2(-118f, 0f), new Vector2(18f, 18f), ps.circle, new Color(0.80f, 0.54f, 0.06f, 1f), true, raycastTarget: false);
            shopCoinsText = GeometryMazeUIKit.CreateText(coinPill.transform, "Txt", "5,000", new Vector2(-36f, 0f), new Vector2(126f, 44f), 27f, new Color(0.08f, 0.34f, 0.20f, 1f), TextAlignmentOptions.Left, font);
            GameObject adTag = GeometryMazeUIKit.CreateCard(coinPill.transform, "AdTag", new Vector2(88f, 0f), new Vector2(110f, 50f), pillSprite, GeometryMazeUIKit.EmeraldPlay, raycastTarget: false);
            GeometryMazeUIKit.CreateText(adTag.transform, "AdLbl", "+100 AD", Vector2.zero, new Vector2(104f, 40f), 20f, Color.white, TextAlignmentOptions.Center, font);

            shopCloseBtn = GeometryMazeUIKit.CreateButton(header.transform, "CloseBtn", "X", Vector2.zero, new Vector2(80f, 80f), pillSprite, GeometryMazeUIKit.CoralSpin, Color.white, 36f, font, out _);
            GeometryMazeUIKit.PinTopRight(shopCloseBtn.GetComponent<RectTransform>(), new Vector2(-22f, -22f));
        }

        private void BuildTabBar(Transform shellParent, Sprite pillSprite, TMP_FontAsset font)
        {
            GameObject tabBar = new GameObject("TabBar");
            tabBar.transform.SetParent(shellParent, false);
            RectTransform tabRt = tabBar.AddComponent<RectTransform>();
            tabRt.anchorMin = new Vector2(0f, 1f);
            tabRt.anchorMax = new Vector2(1f, 1f);
            tabRt.pivot = new Vector2(0.5f, 1f);
            tabRt.anchoredPosition = new Vector2(0f, -688f);
            tabRt.sizeDelta = new Vector2(-40f, 84f);

            tabMarblesBtn = GeometryMazeUIKit.CreateButton(tabBar.transform, "TabMarblesBtn", $"MARBLES ({GeometryMazeCosmetics.SkinCount})", Vector2.zero, Vector2.zero, pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 20f, font, out tabMarblesLabel);
            ConfigureAutoSizeLabel(tabMarblesLabel, 13f, 21f);
            RectTransform tmRt = tabMarblesBtn.GetComponent<RectTransform>();
            tmRt.anchorMin = new Vector2(0f, 0f);
            tmRt.anchorMax = new Vector2(0.190f, 1f);
            tmRt.offsetMin = Vector2.zero;
            tmRt.offsetMax = Vector2.zero;

            tabTrailsBtn = GeometryMazeUIKit.CreateButton(tabBar.transform, "TabTrailsBtn", $"TRAILS ({GeometryMazeCosmetics.TrailCount})", Vector2.zero, Vector2.zero, pillSprite, GeometryMazeUIKit.PaperChip, GeometryMazeUIKit.InkMuted, 20f, font, out tabTrailsLabel);
            ConfigureAutoSizeLabel(tabTrailsLabel, 13f, 21f);
            RectTransform trRt = tabTrailsBtn.GetComponent<RectTransform>();
            trRt.anchorMin = new Vector2(0.202f, 0f);
            trRt.anchorMax = new Vector2(0.392f, 1f);
            trRt.offsetMin = Vector2.zero;
            trRt.offsetMax = Vector2.zero;

            tabThemesBtn = GeometryMazeUIKit.CreateButton(tabBar.transform, "TabThemesBtn", $"BOARDS ({GeometryMazeCosmetics.ThemeCount})", Vector2.zero, Vector2.zero, pillSprite, GeometryMazeUIKit.PaperChip, GeometryMazeUIKit.InkMuted, 20f, font, out tabThemesLabel);
            ConfigureAutoSizeLabel(tabThemesLabel, 13f, 21f);
            RectTransform ttRt = tabThemesBtn.GetComponent<RectTransform>();
            ttRt.anchorMin = new Vector2(0.404f, 0f);
            ttRt.anchorMax = new Vector2(0.594f, 1f);
            ttRt.offsetMin = Vector2.zero;
            ttRt.offsetMax = Vector2.zero;

            tabUiThemesBtn = GeometryMazeUIKit.CreateButton(tabBar.transform, "TabUiThemesBtn", $"THEMES ({GeometryMazeCosmetics.UiThemeCount})", Vector2.zero, Vector2.zero, pillSprite, GeometryMazeUIKit.PaperChip, GeometryMazeUIKit.InkMuted, 20f, font, out tabUiThemesLabel);
            ConfigureAutoSizeLabel(tabUiThemesLabel, 13f, 21f);
            RectTransform tuRt = tabUiThemesBtn.GetComponent<RectTransform>();
            tuRt.anchorMin = new Vector2(0.606f, 0f);
            tuRt.anchorMax = new Vector2(0.796f, 1f);
            tuRt.offsetMin = Vector2.zero;
            tuRt.offsetMax = Vector2.zero;

            tabStickersBtn = GeometryMazeUIKit.CreateButton(tabBar.transform, "TabStickersBtn", $"STICKERS (0/{GeometryMazeCosmetics.StickerCount})", Vector2.zero, Vector2.zero, pillSprite, GeometryMazeUIKit.PaperChip, GeometryMazeUIKit.InkMuted, 20f, font, out tabStickersLabel);
            ConfigureAutoSizeLabel(tabStickersLabel, 12f, 20f);
            RectTransform stRt = tabStickersBtn.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.808f, 0f);
            stRt.anchorMax = new Vector2(1f, 1f);
            stRt.offsetMin = Vector2.zero;
            stRt.offsetMax = Vector2.zero;
        }

        private void BuildLiveBoardStage(Transform shellParent, Sprite pillSprite, TMP_FontAsset font, GeometryMazeShopPreviewSprites ps)
        {
            GameObject stage = GeometryMazeUIKit.CreateCard(shellParent, "LiveBoardStage", Vector2.zero, new Vector2(-36f, 550f), pillSprite, new Color(0.92f, 0.89f, 0.82f, 1f), raycastTarget: true);
            liveBoardStageRt = stage.GetComponent<RectTransform>();
            liveBoardStageRt.anchorMin = new Vector2(0f, 1f);
            liveBoardStageRt.anchorMax = new Vector2(1f, 1f);
            liveBoardStageRt.pivot = new Vector2(0.5f, 1f);
            liveBoardStageRt.anchoredPosition = new Vector2(0f, -122f);
            stage.AddComponent<RectMask2D>();

            stageDeskBg = GeometryMazeUIKit.CreateImage(stage.transform, "StageDeskBg", Vector2.zero, Vector2.zero, ps.deskWood, new Color(0.94f, 0.90f, 0.86f, 1f), false, raycastTarget: false);
            GeometryMazeUIKit.StretchRect(stageDeskBg.rectTransform, -24f, -24f, -24f, -24f);

            GameObject rigObj = new GameObject("MiniBoardRig");
            rigObj.transform.SetParent(stage.transform, false);
            miniBoardRig = rigObj.AddComponent<RectTransform>();
            miniBoardRig.anchorMin = new Vector2(0.5f, 0.5f);
            miniBoardRig.anchorMax = new Vector2(0.5f, 0.5f);
            miniBoardRig.pivot = new Vector2(0.5f, 0.5f);
            miniBoardRig.anchoredPosition = new Vector2(0f, -2f);
            miniBoardRig.sizeDelta = new Vector2(540f, 416f);

            Sprite traySpr = ps.trayBase != null ? ps.trayBase : pillSprite;
            Sprite wallSpr = ps.wall != null ? ps.wall : pillSprite;

            Image shadowImg = GeometryMazeUIKit.CreateImage(miniBoardRig, "BoxShadow", new Vector2(10f, -12f), new Vector2(494f, 408f), traySpr, new Color(0.02f, 0.02f, 0.04f, 0.48f), false, false);
            GeometryMazeUIKit.ConfigureSlicedImage(shadowImg, traySpr, new Vector2(494f, 408f));
            stageBoxShadowRt = shadowImg.rectTransform;

            Image chromeRim = GeometryMazeUIKit.CreateImage(miniBoardRig, "ChromeRim", Vector2.zero, new Vector2(486f, 402f), traySpr, new Color(0.78f, 0.83f, 0.90f, 1f), false, false);
            GeometryMazeUIKit.ConfigureSlicedImage(chromeRim, traySpr, new Vector2(486f, 402f));

            stageOuterFrame = GeometryMazeUIKit.CreateImage(miniBoardRig, "OuterFrame", Vector2.zero, new Vector2(468f, 384f), traySpr, new Color(0.18f, 0.47f, 0.76f, 1f), false, false);
            GeometryMazeUIKit.ConfigureSlicedImage(stageOuterFrame, traySpr, new Vector2(468f, 384f));

            if (ps.hinge != null)
            {
                GeometryMazeUIKit.CreateImage(miniBoardRig, "HingeTop", new Vector2(-240f, 102f), new Vector2(24f, 42f), ps.hinge, Color.white, true, false);
                GeometryMazeUIKit.CreateImage(miniBoardRig, "HingeBot", new Vector2(-240f, -102f), new Vector2(24f, 42f), ps.hinge, Color.white, true, false);
            }
            if (ps.clasp != null)
            {
                GeometryMazeUIKit.CreateImage(miniBoardRig, "ClaspLatch", new Vector2(240f, 0f), new Vector2(34f, 42f), ps.clasp, Color.white, true, false);
            }

            stageInnerTray = GeometryMazeUIKit.CreateImage(miniBoardRig, "InnerTrayFloor", Vector2.zero, new Vector2(416f, 336f), traySpr, new Color(0.79f, 0.91f, 0.98f, 1f), false, false);
            GeometryMazeUIKit.ConfigureSlicedImage(stageInnerTray, traySpr, new Vector2(416f, 336f));

            if (ps.protractor != null)
            {
                GeometryMazeUIKit.CreateImage(miniBoardRig, "ProtractorWatermark", new Vector2(0f, -12f), new Vector2(238f, 238f), ps.protractor, new Color(1f, 1f, 1f, 0.56f), true, false);
            }
            if (ps.ruler != null)
            {
                GeometryMazeUIKit.CreateImage(miniBoardRig, "TopRulerStrip", new Vector2(0f, 176f), new Vector2(368f, 18f), ps.ruler, new Color(1f, 1f, 1f, 0.80f), false, false);
                Image leftRuler = GeometryMazeUIKit.CreateImage(miniBoardRig, "LeftRulerStrip", new Vector2(-216f, 0f), new Vector2(290f, 18f), ps.ruler, new Color(1f, 1f, 1f, 0.74f), false, false);
                leftRuler.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            if (ps.hole != null)
            {
                GeometryMazeUIKit.CreateImage(miniBoardRig, "MiniHole", new Vector2(-150f, 114f), new Vector2(46f, 46f), ps.hole, Color.white, true, false);
            }
            if (ps.goal != null)
            {
                GeometryMazeUIKit.CreateImage(miniBoardRig, "MiniGoal", new Vector2(148f, -110f), new Vector2(54f, 54f), ps.goal, Color.white, true, false);
            }
            if (ps.eraser != null)
            {
                Image er = GeometryMazeUIKit.CreateImage(miniBoardRig, "MiniEraser", new Vector2(-146f, -110f), new Vector2(64f, 34f), ps.eraser, Color.white, true, false);
                er.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
            }
            if (ps.goldPin != null)
            {
                Image pin = GeometryMazeUIKit.CreateImage(miniBoardRig, "MiniGoldPin", new Vector2(146f, 114f), new Vector2(32f, 32f), ps.goldPin, Color.white, true, false);
                stageGoldPinRt = pin.rectTransform;
            }

            Vector2[] wallPos =
            {
                new Vector2(-78f, 0f),
                new Vector2(78f, 0f),
                new Vector2(0f, 116f),
                new Vector2(0f, -116f)
            };
            Vector2[] wallSize =
            {
                new Vector2(22f, 74f),
                new Vector2(22f, 74f),
                new Vector2(88f, 20f),
                new Vector2(88f, 20f)
            };

            for (int w = 0; w < 4; w++)
            {
                Vector2 shPos = wallPos[w] + new Vector2(6f, -7f);
                wallShadowBasePositions[w] = shPos;
                Image sh = GeometryMazeUIKit.CreateImage(miniBoardRig, $"StageWallShadow_{w}", shPos, wallSize[w], wallSpr, new Color(0.04f, 0.08f, 0.16f, 0.30f), false, false);
                GeometryMazeUIKit.ConfigureSlicedImage(sh, wallSpr, wallSize[w]);
                stageWallShadows[w] = sh.rectTransform;

                Image ext = GeometryMazeUIKit.CreateImage(miniBoardRig, $"StageWallExtrude_{w}", wallPos[w] + new Vector2(0f, -5f), wallSize[w], wallSpr, new Color(0.55f, 0.65f, 0.78f, 1f), false, false);
                GeometryMazeUIKit.ConfigureSlicedImage(ext, wallSpr, wallSize[w]);
                stageWallExtrudes[w] = ext;

                Image top = GeometryMazeUIKit.CreateImage(miniBoardRig, $"StageWallTop_{w}", wallPos[w], wallSize[w], wallSpr, Color.white, false, false);
                GeometryMazeUIKit.ConfigureSlicedImage(top, wallSpr, wallSize[w]);
                stageWallTops[w] = top;
            }
            wallShadowBasesCached = true;

            for (int d = TRAIL_DOT_COUNT - 1; d >= 0; d--)
            {
                float frac = d / (float)(TRAIL_DOT_COUNT - 1);
                float dotSize = Mathf.Lerp(26f, 8f, frac);
                Image dot = GeometryMazeUIKit.CreateImage(miniBoardRig, $"StageTrailDot_{d}", Vector2.zero, new Vector2(dotSize, dotSize), ps.circle, new Color(0.75f, 0.92f, 1f, 0.45f), true, false);
                stageTrailDots[d] = dot;
            }

            Image bSh = GeometryMazeUIKit.CreateImage(miniBoardRig, "StageBallShadow", new Vector2(5f, -6f), new Vector2(46f, 46f), ps.circle, new Color(0.03f, 0.05f, 0.10f, 0.36f), true, false);
            stageBallShadowRt = bSh.rectTransform;

            stageBallImage = GeometryMazeUIKit.CreateImage(miniBoardRig, "StagePreviewBall", Vector2.zero, new Vector2(46f, 46f), ps.chromeBall, Color.white, true, false);
            stageBallRt = stageBallImage.rectTransform;

            if (ps.acrylicLid != null)
            {
                GeometryMazeUIKit.CreateImage(miniBoardRig, "StageAcrylicSheen", Vector2.zero, new Vector2(436f, 356f), ps.acrylicLid, new Color(1f, 1f, 1f, 0.22f), false, false);
            }

            stageStickerBadgeBg = GeometryMazeUIKit.CreateImage(miniBoardRig, "StageStickerBadge", new Vector2(182f, 138f), new Vector2(44f, 44f), ps.circle, GeometryMazeUIKit.SkyAccent, true, false);
            stageStickerBadgeBg.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            stageStickerBadgeStar = GeometryMazeUIKit.CreateImage(stageStickerBadgeBg.transform, "Star", Vector2.zero, new Vector2(30f, 30f), GeometryMazeRuntimeSprites.GetSparkStarSprite(), GeometryMazeUIKit.GoldStar, true, false);
            stageStickerBadgeBg.gameObject.SetActive(false);

            GameObject boardBadge = GeometryMazeUIKit.CreateCard(stage.transform, "PreviewBoardPill", Vector2.zero, new Vector2(360f, 38f), pillSprite, GeometryMazeUIKit.FloatHudDark, false);
            GeometryMazeUIKit.PinTopLeft(boardBadge.GetComponent<RectTransform>(), new Vector2(14f, -12f));
            previewBoardPillText = GeometryMazeUIKit.CreateText(boardBadge.transform, "Txt", "BOARD: CLASSIC GEOMETRY", Vector2.zero, new Vector2(336f, 32f), 16f, Color.white, TextAlignmentOptions.Center, font);

            GameObject marbleBadge = GeometryMazeUIKit.CreateCard(stage.transform, "PreviewMarblePill", Vector2.zero, new Vector2(340f, 38f), pillSprite, GeometryMazeUIKit.FloatHudDark, false);
            GeometryMazeUIKit.PinTopRight(marbleBadge.GetComponent<RectTransform>(), new Vector2(-14f, -12f));
            previewMarblePillText = GeometryMazeUIKit.CreateText(marbleBadge.transform, "Txt", "MARBLE: CHROME STEEL", Vector2.zero, new Vector2(316f, 32f), 16f, new Color(0.55f, 0.92f, 1f), TextAlignmentOptions.Center, font);

            GameObject hintChip = GeometryMazeUIKit.CreateCard(stage.transform, "DragHintChip", Vector2.zero, new Vector2(174f, 32f), pillSprite, new Color(0.08f, 0.13f, 0.22f, 0.72f), false);
            RectTransform hcRt = hintChip.GetComponent<RectTransform>();
            hcRt.anchorMin = new Vector2(1f, 0f);
            hcRt.anchorMax = new Vector2(1f, 0f);
            hcRt.pivot = new Vector2(1f, 0f);
            hcRt.anchoredPosition = new Vector2(-14f, 12f);
            GeometryMazeUIKit.CreateText(hintChip.transform, "Txt", "DRAG TO TILT", Vector2.zero, new Vector2(158f, 26f), 14f, new Color(0.95f, 0.98f, 1f), TextAlignmentOptions.Center, font);

            GameObject statusPill = GeometryMazeUIKit.CreateCard(stage.transform, "StatusPill", Vector2.zero, new Vector2(610f, 36f), pillSprite, new Color(0.98f, 0.97f, 0.94f, 0.92f), false);
            RectTransform spRt = statusPill.GetComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0f, 0f);
            spRt.anchorMax = new Vector2(0f, 0f);
            spRt.pivot = new Vector2(0f, 0f);
            spRt.anchoredPosition = new Vector2(14f, 10f);
            shopStatusText = GeometryMazeUIKit.CreateText(statusPill.transform, "StatusTxt", "Tap any Skin or Board Theme to preview live!", Vector2.zero, new Vector2(586f, 30f), 17f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
        }

        private void BuildCatalogScrollArea(Transform shellParent, Sprite cardSprite, Sprite pillSprite, TMP_FontAsset font, GeometryMazeShopPreviewSprites ps)
        {
            GameObject viewport = new GameObject("CatalogViewport");
            viewport.transform.SetParent(shellParent, false);
            shopScrollViewport = viewport.AddComponent<RectTransform>();
            shopScrollViewport.anchorMin = Vector2.zero;
            shopScrollViewport.anchorMax = Vector2.one;
            shopScrollViewport.offsetMin = new Vector2(18f, 166f);
            shopScrollViewport.offsetMax = new Vector2(-18f, -774f);

            var vpRay = viewport.AddComponent<NonDrawingRaycastGraphic>();
            vpRay.raycastTarget = true;
            viewport.AddComponent<RectMask2D>();

            shopScrollRect = viewport.AddComponent<ScrollRect>();
            shopScrollRect.viewport = shopScrollViewport;
            shopScrollRect.horizontal = false;
            shopScrollRect.vertical = true;
            shopScrollRect.movementType = ScrollRect.MovementType.Elastic;
            shopScrollRect.elasticity = 0.08f;
            shopScrollRect.decelerationRate = 0.14f;
            shopScrollRect.scrollSensitivity = 36f;

            GameObject content = new GameObject("CatalogContent");
            content.transform.SetParent(viewport.transform, false);
            shopScrollContent = content.AddComponent<RectTransform>();
            shopScrollContent.anchorMin = new Vector2(0f, 1f);
            shopScrollContent.anchorMax = new Vector2(1f, 1f);
            shopScrollContent.pivot = new Vector2(0.5f, 1f);
            shopScrollContent.anchoredPosition = Vector2.zero;
            shopScrollContent.sizeDelta = new Vector2(0f, 740f);
            shopScrollRect.content = shopScrollContent;

            GameObject hitBg = new GameObject("ScrollHitBg");
            hitBg.transform.SetParent(shopScrollContent, false);
            GeometryMazeUIKit.StretchRect(hitBg.AddComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Image hitImg = hitBg.AddComponent<Image>();
            hitImg.color = new Color(0f, 0f, 0f, 0.004f);
            hitImg.raycastTarget = true;
            if (hitImg.canvasRenderer != null) hitImg.canvasRenderer.cullTransparentMesh = false;

            BuildMarbleTilesSection(cardSprite, pillSprite, font, ps);
            BuildTrailTilesSection(cardSprite, pillSprite, font, ps);
            BuildThemeTilesSection(cardSprite, pillSprite, font, ps);
            BuildUiThemeTilesSection(cardSprite, pillSprite, font, ps);
            BuildStickerTilesSection(cardSprite, pillSprite, font, ps);
            trailsSectionRoot.SetActive(false);
            themesSectionRoot.SetActive(false);
            uiThemesSectionRoot.SetActive(false);
            stickersSectionRoot.SetActive(false);
        }

        private void BuildMarbleTilesSection(Sprite cardSprite, Sprite pillSprite, TMP_FontAsset font, GeometryMazeShopPreviewSprites ps)
        {
            var skins = GeometryMazeCosmetics.MarbleSkins;
            int skinRows = Mathf.Max(1, Mathf.CeilToInt(skins.Count / 2f));
            float marblesHeight = skinRows * 224f + 40f;

            marblesSectionRoot = new GameObject("MarblesSection");
            marblesSectionRoot.transform.SetParent(shopScrollContent, false);
            RectTransform msRt = marblesSectionRoot.AddComponent<RectTransform>();
            msRt.anchorMin = new Vector2(0.5f, 1f);
            msRt.anchorMax = new Vector2(0.5f, 1f);
            msRt.pivot = new Vector2(0.5f, 1f);
            msRt.anchoredPosition = Vector2.zero;
            msRt.sizeDelta = new Vector2(960f, marblesHeight);

            Sprite ringSpr = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            for (int i = 0; i < skins.Count; i++)
            {
                var skin = skins[i];
                int col = i % 2;
                int row = i / 2;
                float px = col == 0 ? -240f : 240f;
                float py = -114f - row * 224f;

                GameObject outline = GeometryMazeUIKit.CreateCard(marblesSectionRoot.transform, $"SkinTile_{i}", new Vector2(px, py), new Vector2(462f, 206f), cardSprite, GeometryMazeUIKit.SkyAccent, raycastTarget: true);
                RectTransform tRt = outline.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = new Vector2(px, py);

                Button selBtn = outline.AddComponent<Button>();
                selBtn.targetGraphic = outline.GetComponent<Image>();
                skinSelectButtons.Add(selBtn);
                skinOutlineImages.Add(outline.GetComponent<Image>());

                GameObject inner = GeometryMazeUIKit.CreateCard(outline.transform, "InnerCard", Vector2.zero, Vector2.zero, cardSprite, GeometryMazeUIKit.PaperChip, raycastTarget: false);
                GeometryMazeUIKit.StretchRect(inner.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);

                GeometryMazeUIKit.CreateImage(inner.transform, "SwatchRim", new Vector2(-148f, 6f), new Vector2(114f, 114f), ringSpr, new Color(skin.accentColor.r, skin.accentColor.g, skin.accentColor.b, 0.42f), true, false);
                Image previewBall = GeometryMazeUIKit.CreateImage(inner.transform, "SwatchBall", new Vector2(-148f, 6f), new Vector2(98f, 98f), ps.chromeBall, Color.white, true, false);
                skinPreviewImages.Add(previewBall);

                for (int td = 0; td < 4; td++)
                {
                    float u = td / 3f;
                    Color dc = Color.Lerp(skin.trailStartColor, skin.accentColor, u * 0.4f);
                    dc.a = Mathf.Lerp(0.95f, 0.35f, u);
                    float sz = Mathf.Lerp(14f, 7f, u);
                    GeometryMazeUIKit.CreateImage(inner.transform, $"TrailSwatch_{td}", new Vector2(-170f + td * 16f, -64f), new Vector2(sz, sz), ps.circle, dc, true, false);
                }

                GeometryMazeUIKit.CreateText(inner.transform, "Name", skin.displayName, new Vector2(54f, 56f), new Vector2(272f, 42f), 25f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
                skinSubLabels.Add(GeometryMazeUIKit.CreateText(inner.transform, "Sub", skin.price == 0 ? "STARTER MARBLE" : $"{skin.price} COINS", new Vector2(54f, 16f), new Vector2(272f, 32f), 19f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Left, font));

                Button btn = GeometryMazeUIKit.CreateButton(inner.transform, "ActionBtn", "EQUIP", new Vector2(54f, -40f), new Vector2(268f, 66f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 24f, font, out TMP_Text lbl);
                ConfigureAutoSizeLabel(lbl, 14f, 24f);
                skinButtons.Add(btn);
                skinButtonLabels.Add(lbl);

                Button trialBtn = GeometryMazeUIKit.CreateButton(inner.transform, "TrialBtn", "AD: TRY\n1 LEVEL", new Vector2(119f, -40f), new Vector2(140f, 66f), pillSprite, new Color(0.08f, 0.62f, 0.50f, 1f), Color.white, 17f, font, out TMP_Text trialLbl);
                ConfigureAutoSizeLabel(trialLbl, 12f, 18f);
                skinTrialButtons.Add(trialBtn);
                skinTrialLabels.Add(trialLbl);
            }
        }

        private void BuildThemeTilesSection(Sprite cardSprite, Sprite pillSprite, TMP_FontAsset font, GeometryMazeShopPreviewSprites ps)
        {
            var themes = GeometryMazeCosmetics.BoxThemes;
            int themeRows = Mathf.Max(1, Mathf.CeilToInt(themes.Count / 2f));
            float themesHeight = themeRows * 314f + 36f;

            themesSectionRoot = new GameObject("ThemesSection");
            themesSectionRoot.transform.SetParent(shopScrollContent, false);
            RectTransform tsRt = themesSectionRoot.AddComponent<RectTransform>();
            tsRt.anchorMin = new Vector2(0.5f, 1f);
            tsRt.anchorMax = new Vector2(0.5f, 1f);
            tsRt.pivot = new Vector2(0.5f, 1f);
            tsRt.anchoredPosition = Vector2.zero;
            tsRt.sizeDelta = new Vector2(960f, themesHeight);

            Sprite traySpr = ps.trayBase != null ? ps.trayBase : pillSprite;
            Sprite wallSpr = ps.wall != null ? ps.wall : pillSprite;

            for (int i = 0; i < themes.Count; i++)
            {
                var theme = themes[i];
                int col = i % 2;
                int row = i / 2;
                float px = col == 0 ? -240f : 240f;
                float py = -160f - row * 314f;

                GameObject outline = GeometryMazeUIKit.CreateCard(themesSectionRoot.transform, $"ThemeTile_{i}", new Vector2(px, py), new Vector2(462f, 294f), cardSprite, GeometryMazeUIKit.AmberSwitch, raycastTarget: true);
                RectTransform tRt = outline.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = new Vector2(px, py);

                Button selBtn = outline.AddComponent<Button>();
                selBtn.targetGraphic = outline.GetComponent<Image>();
                themeSelectButtons.Add(selBtn);
                themeOutlineImages.Add(outline.GetComponent<Image>());

                GameObject inner = GeometryMazeUIKit.CreateCard(outline.transform, "InnerCard", Vector2.zero, Vector2.zero, cardSprite, GeometryMazeUIKit.PaperChip, raycastTarget: false);
                GeometryMazeUIKit.StretchRect(inner.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);

                ResolveThemePreviewColors(theme, out Color trayCol, out Color frameCol, out Color wallCol, out Color deskCol);

                GameObject miniWin = GeometryMazeUIKit.CreateCard(inner.transform, "MiniBoardThumb", new Vector2(0f, 68f), new Vector2(416f, 128f), pillSprite, deskCol, raycastTarget: false);
                miniWin.AddComponent<RectMask2D>();
                if (ps.deskWood != null)
                {
                    Image dImg = GeometryMazeUIKit.CreateImage(miniWin.transform, "Desk", Vector2.zero, new Vector2(420f, 132f), ps.deskWood, deskCol, false, false);
                    dImg.transform.SetAsFirstSibling();
                }

                Image mRim = GeometryMazeUIKit.CreateImage(miniWin.transform, "Rim", Vector2.zero, new Vector2(218f, 106f), traySpr, new Color(0.80f, 0.84f, 0.90f, 1f), false, false);
                GeometryMazeUIKit.ConfigureSlicedImage(mRim, traySpr, new Vector2(218f, 106f));
                Image mFrame = GeometryMazeUIKit.CreateImage(miniWin.transform, "Frame", Vector2.zero, new Vector2(208f, 96f), traySpr, frameCol, false, false);
                GeometryMazeUIKit.ConfigureSlicedImage(mFrame, traySpr, new Vector2(208f, 96f));
                Image mTray = GeometryMazeUIKit.CreateImage(miniWin.transform, "Tray", Vector2.zero, new Vector2(182f, 74f), traySpr, trayCol, false, false);
                GeometryMazeUIKit.ConfigureSlicedImage(mTray, traySpr, new Vector2(182f, 74f));

                if (ps.hinge != null)
                {
                    GeometryMazeUIKit.CreateImage(miniWin.transform, "H1", new Vector2(-107f, 22f), new Vector2(10f, 18f), ps.hinge, Color.white, true, false);
                    GeometryMazeUIKit.CreateImage(miniWin.transform, "H2", new Vector2(-107f, -22f), new Vector2(10f, 18f), ps.hinge, Color.white, true, false);
                }
                if (ps.clasp != null)
                {
                    GeometryMazeUIKit.CreateImage(miniWin.transform, "Clasp", new Vector2(107f, 0f), new Vector2(14f, 18f), ps.clasp, Color.white, true, false);
                }

                Color extrudeCol = Color.Lerp(wallCol, new Color(0.18f, 0.28f, 0.42f, 1f), 0.38f);
                GeometryMazeUIKit.CreateImage(miniWin.transform, "W1Ex", new Vector2(-36f, -3f), new Vector2(12f, 44f), wallSpr, extrudeCol, false, false);
                GeometryMazeUIKit.CreateImage(miniWin.transform, "W1", new Vector2(-36f, 0f), new Vector2(12f, 44f), wallSpr, wallCol, false, false);
                GeometryMazeUIKit.CreateImage(miniWin.transform, "W2Ex", new Vector2(30f, -15f), new Vector2(54f, 12f), wallSpr, extrudeCol, false, false);
                GeometryMazeUIKit.CreateImage(miniWin.transform, "W2", new Vector2(30f, -12f), new Vector2(54f, 12f), wallSpr, wallCol, false, false);
                if (ps.goal != null) GeometryMazeUIKit.CreateImage(miniWin.transform, "Goal", new Vector2(68f, 20f), new Vector2(22f, 22f), ps.goal, Color.white, true, false);
                if (ps.hole != null) GeometryMazeUIKit.CreateImage(miniWin.transform, "Hole", new Vector2(-68f, -16f), new Vector2(20f, 20f), ps.hole, Color.white, true, false);

                string sub = ResolveThemeSubtitle(theme, i);
                GeometryMazeUIKit.CreateText(inner.transform, "Name", theme.displayName, new Vector2(0f, -14f), new Vector2(420f, 40f), 25f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);
                themeSubLabels.Add(GeometryMazeUIKit.CreateText(inner.transform, "Sub", sub, new Vector2(0f, -45f), new Vector2(420f, 30f), 18f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font));

                Button btn = GeometryMazeUIKit.CreateButton(inner.transform, "ActionBtn", "EQUIP", new Vector2(0f, -96f), new Vector2(386f, 64f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 24f, font, out TMP_Text lbl);
                ConfigureAutoSizeLabel(lbl, 15f, 24f);
                themeButtons.Add(btn);
                themeButtonLabels.Add(lbl);

                Button trialBtn = GeometryMazeUIKit.CreateButton(inner.transform, "TrialBtn", "AD: TRY FREE\n1 LEVEL", new Vector2(98f, -96f), new Vector2(186f, 64f), pillSprite, new Color(0.08f, 0.62f, 0.50f, 1f), Color.white, 17f, font, out TMP_Text trialLbl);
                ConfigureAutoSizeLabel(trialLbl, 13f, 19f);
                themeTrialButtons.Add(trialBtn);
                themeTrialLabels.Add(trialLbl);
            }
        }

        private void BuildUiThemeTilesSection(Sprite cardSprite, Sprite pillSprite, TMP_FontAsset font, GeometryMazeShopPreviewSprites ps)
        {
            var uiThemes = GeometryMazeCosmetics.UiThemes;
            int rows = Mathf.Max(1, Mathf.CeilToInt(uiThemes.Count / 2f));
            float secHeight = rows * 314f + 36f;

            uiThemesSectionRoot = new GameObject("UiThemesSection");
            uiThemesSectionRoot.transform.SetParent(shopScrollContent, false);
            RectTransform usRt = uiThemesSectionRoot.AddComponent<RectTransform>();
            usRt.anchorMin = new Vector2(0.5f, 1f);
            usRt.anchorMax = new Vector2(0.5f, 1f);
            usRt.pivot = new Vector2(0.5f, 1f);
            usRt.anchoredPosition = Vector2.zero;
            usRt.sizeDelta = new Vector2(960f, secHeight);

            Sprite classicGridSpr = ps.graphPaper != null ? ps.graphPaper : GeometryMazeRuntimeSprites.GetGraphPaperSprite();
            Sprite cyberGridSpr = GeometryMazeRuntimeSprites.GetCyberGraphPaperSprite();

            for (int i = 0; i < uiThemes.Count; i++)
            {
                var ut = uiThemes[i];
                bool isCyber = !string.IsNullOrEmpty(ut.id) && ut.id.Contains("cyber");
                int col = i % 2;
                int row = i / 2;
                float px = col == 0 ? -240f : 240f;
                float py = -160f - row * 314f;

                GameObject outline = GeometryMazeUIKit.CreateCard(uiThemesSectionRoot.transform, $"UiThemeTile_{i}", new Vector2(px, py), new Vector2(462f, 294f), cardSprite, isCyber ? new Color(0.22f, 0.84f, 1f, 1f) : GeometryMazeUIKit.SkyAccent, raycastTarget: true);
                RectTransform tRt = outline.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = new Vector2(px, py);

                Button selBtn = outline.AddComponent<Button>();
                selBtn.targetGraphic = outline.GetComponent<Image>();
                uiThemeSelectButtons.Add(selBtn);
                uiThemeOutlineImages.Add(outline.GetComponent<Image>());

                GameObject inner = GeometryMazeUIKit.CreateCard(outline.transform, "InnerCard", Vector2.zero, Vector2.zero, cardSprite, GeometryMazeUIKit.PaperChip, raycastTarget: false);
                GeometryMazeUIKit.StretchRect(inner.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);

                // Mini Notebook Phone Preview matching HTML Classic vs Cyber UI look
                GameObject miniPhone = GeometryMazeUIKit.CreateCard(inner.transform, "MiniUiThumb", new Vector2(0f, 68f), new Vector2(416f, 128f), pillSprite, ut.deskFrameColor, raycastTarget: false);
                miniPhone.AddComponent<RectMask2D>();

                Sprite sheetSpr = isCyber ? cyberGridSpr : classicGridSpr;
                Image sheetImg = GeometryMazeUIKit.CreateImage(miniPhone.transform, "Sheet", Vector2.zero, new Vector2(394f, 112f), sheetSpr, Color.white, false, false);
                if (sheetSpr != null)
                {
                    sheetImg.type = Image.Type.Tiled;
                    sheetImg.pixelsPerUnitMultiplier = 2.4f;
                }

                // Miniature red / cyan double margin line
                GeometryMazeUIKit.CreateImage(sheetImg.transform, "MarginV", new Vector2(-156f, 0f), new Vector2(2f, 112f), null, ut.marginLineColor, false, false);
                GeometryMazeUIKit.CreateImage(sheetImg.transform, "MarginH", new Vector2(0f, 22f), new Vector2(394f, 2f), null, ut.marginLineColor, false, false);

                // Floating mini top capsules + cyan border rim on Cyber
                if (isCyber)
                {
                    GeometryMazeUIKit.CreateImage(sheetImg.transform, "CapRim", new Vector2(-88f, 38f), new Vector2(150f, 24f), pillSprite, ut.capsuleBorderColor, false, false);
                    GeometryMazeUIKit.CreateImage(sheetImg.transform, "CapRim2", new Vector2(102f, 38f), new Vector2(124f, 24f), pillSprite, ut.capsuleBorderColor, false, false);
                }
                GeometryMazeUIKit.CreateImage(sheetImg.transform, "CapL", new Vector2(-88f, 38f), new Vector2(146f, 20f), pillSprite, ut.capsuleBgColor, false, false);
                GeometryMazeUIKit.CreateImage(sheetImg.transform, "CapR", new Vector2(102f, 38f), new Vector2(120f, 20f), pillSprite, ut.capsuleBgColor, false, false);

                // Mini path nodes
                Image n1 = GeometryMazeUIKit.CreateImage(sheetImg.transform, "Node1", new Vector2(-72f, -4f), new Vector2(26f, 26f), ps.circle, GeometryMazeUIKit.EmeraldPlay, true, false);
                Image n2 = GeometryMazeUIKit.CreateImage(sheetImg.transform, "Node2", new Vector2(12f, 4f), new Vector2(32f, 32f), ps.circle, ut.accentColor, true, false);
                Image n3 = GeometryMazeUIKit.CreateImage(sheetImg.transform, "Node3", new Vector2(98f, -6f), new Vector2(24f, 24f), ps.circle, isCyber ? new Color(0.18f, 0.25f, 0.36f, 1f) : new Color(0.78f, 0.82f, 0.88f, 1f), true, false);
                GeometryMazeUIKit.CreateText(n2.transform, "Lbl", "4", Vector2.zero, new Vector2(28f, 28f), 16f, Color.white, TextAlignmentOptions.Center, font);

                // Mini bottom ruler / cyber dock
                GeometryMazeUIKit.CreateImage(sheetImg.transform, "Dock", new Vector2(0f, -44f), new Vector2(394f, 24f), null, isCyber ? ut.rulerDockColor : new Color(0.86f, 0.65f, 0.32f, 1f), false, false);
                if (isCyber)
                {
                    GeometryMazeUIKit.CreateImage(sheetImg.transform, "DockRim", new Vector2(0f, -32f), new Vector2(394f, 2f), null, ut.capsuleBorderColor, false, false);
                }

                string sub = !string.IsNullOrWhiteSpace(ut.subtitle) ? ut.subtitle.ToUpperInvariant() : (isCyber ? "DARK NEON CYBER LOOK" : "DEFAULT NOTEBOOK LOOK");
                GeometryMazeUIKit.CreateText(inner.transform, "Name", ut.displayName, new Vector2(0f, -14f), new Vector2(420f, 40f), 25f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);
                uiThemeSubLabels.Add(GeometryMazeUIKit.CreateText(inner.transform, "Sub", sub, new Vector2(0f, -45f), new Vector2(420f, 30f), 18f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font));

                Button btn = GeometryMazeUIKit.CreateButton(inner.transform, "ActionBtn", "EQUIP", new Vector2(0f, -96f), new Vector2(386f, 64f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 24f, font, out TMP_Text lbl);
                ConfigureAutoSizeLabel(lbl, 15f, 24f);
                uiThemeButtons.Add(btn);
                uiThemeButtonLabels.Add(lbl);

                Button trialBtn = GeometryMazeUIKit.CreateButton(inner.transform, "TrialBtn", "AD: TRY FREE\n1 LEVEL", new Vector2(98f, -96f), new Vector2(186f, 64f), pillSprite, new Color(0.08f, 0.62f, 0.50f, 1f), Color.white, 17f, font, out TMP_Text trialLbl);
                ConfigureAutoSizeLabel(trialLbl, 13f, 19f);
                uiThemeTrialButtons.Add(trialBtn);
                uiThemeTrialLabels.Add(trialLbl);
            }
        }

        private void BuildTrailTilesSection(Sprite cardSprite, Sprite pillSprite, TMP_FontAsset font, GeometryMazeShopPreviewSprites ps)
        {
            var trails = GeometryMazeCosmetics.MarbleTrails;
            int rows = Mathf.Max(1, Mathf.CeilToInt(trails.Count / 2f));
            float secHeight = rows * 294f + 36f;

            trailsSectionRoot = new GameObject("TrailsSection");
            trailsSectionRoot.transform.SetParent(shopScrollContent, false);
            RectTransform trsRt = trailsSectionRoot.AddComponent<RectTransform>();
            trsRt.anchorMin = new Vector2(0.5f, 1f);
            trsRt.anchorMax = new Vector2(0.5f, 1f);
            trsRt.pivot = new Vector2(0.5f, 1f);
            trsRt.anchoredPosition = Vector2.zero;
            trsRt.sizeDelta = new Vector2(960f, secHeight);

            for (int i = 0; i < trails.Count; i++)
            {
                var tr = trails[i];
                int col = i % 2;
                int row = i / 2;
                float px = col == 0 ? -240f : 240f;
                float py = -150f - row * 294f;

                GameObject outline = GeometryMazeUIKit.CreateCard(trailsSectionRoot.transform, $"TrailTile_{i}", new Vector2(px, py), new Vector2(462f, 274f), cardSprite, new Color(0.54f, 0.24f, 0.86f, 1f), raycastTarget: true);
                RectTransform tRt = outline.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = new Vector2(px, py);

                Button selBtn = outline.AddComponent<Button>();
                selBtn.targetGraphic = outline.GetComponent<Image>();
                trailSelectButtons.Add(selBtn);
                trailOutlineImages.Add(outline.GetComponent<Image>());

                GameObject inner = GeometryMazeUIKit.CreateCard(outline.transform, "InnerCard", Vector2.zero, Vector2.zero, cardSprite, GeometryMazeUIKit.PaperChip, raycastTarget: false);
                GeometryMazeUIKit.StretchRect(inner.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);

                // Mini curved trail swatch strip with 6 graduating beads + marble head
                GameObject trackBg = GeometryMazeUIKit.CreateCard(inner.transform, "TrailSwatchBg", new Vector2(0f, 64f), new Vector2(400f, 92f), pillSprite, new Color(0.11f, 0.14f, 0.22f, 1f), raycastTarget: false);
                for (int d = 0; d < 6; d++)
                {
                    float u = d / 5f;
                    Color beadCol = tr.particleStyle == 4
                        ? Color.HSVToRGB(u * 0.82f, 0.85f, 1f)
                        : Color.Lerp(tr.endColor, tr.startColor, u);
                    beadCol.a = Mathf.Lerp(0.32f, 0.96f, u);
                    float sz = Mathf.Lerp(14f, 34f, u);
                    float bx = Mathf.Lerp(-120f, 65f, u);
                    float by = Mathf.Sin(u * Mathf.PI * 1.4f) * 14f;
                    GeometryMazeUIKit.CreateImage(trackBg.transform, $"Bead_{d}", new Vector2(bx, by), new Vector2(sz, sz), ps.circle, beadCol, true, false);
                }
                GeometryMazeUIKit.CreateImage(trackBg.transform, "HeadBall", new Vector2(110f, -4f), new Vector2(46f, 46f), ps.chromeBall, Color.white, true, false);

                GeometryMazeUIKit.CreateText(inner.transform, "Name", tr.displayName, new Vector2(0f, -6f), new Vector2(420f, 38f), 24f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);
                trailSubLabels.Add(GeometryMazeUIKit.CreateText(inner.transform, "Sub", string.IsNullOrWhiteSpace(tr.subtitle) ? "MARBLE TRAIL" : tr.subtitle.ToUpperInvariant(), new Vector2(0f, -38f), new Vector2(420f, 28f), 18f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font));

                Button btn = GeometryMazeUIKit.CreateButton(inner.transform, "ActionBtn", "EQUIP", new Vector2(0f, -88f), new Vector2(386f, 62f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 24f, font, out TMP_Text lbl);
                ConfigureAutoSizeLabel(lbl, 15f, 24f);
                trailButtons.Add(btn);
                trailButtonLabels.Add(lbl);

                Button trialBtn = GeometryMazeUIKit.CreateButton(inner.transform, "TrialBtn", "AD: TRY FREE\n1 LEVEL", new Vector2(98f, -88f), new Vector2(186f, 62f), pillSprite, new Color(0.08f, 0.62f, 0.50f, 1f), Color.white, 17f, font, out TMP_Text trialLbl);
                ConfigureAutoSizeLabel(trialLbl, 13f, 19f);
                trailTrialButtons.Add(trialBtn);
                trailTrialLabels.Add(trialLbl);
            }
        }

        private void BuildStickerTilesSection(Sprite cardSprite, Sprite pillSprite, TMP_FontAsset font, GeometryMazeShopPreviewSprites ps)
        {
            var stickers = GeometryMazeCosmetics.MilestoneStickers;
            int rows = Mathf.Max(1, Mathf.CeilToInt(stickers.Count / 2f));
            float secHeight = rows * 254f + 36f;

            stickersSectionRoot = new GameObject("StickersSection");
            stickersSectionRoot.transform.SetParent(shopScrollContent, false);
            RectTransform ssRt = stickersSectionRoot.AddComponent<RectTransform>();
            ssRt.anchorMin = new Vector2(0.5f, 1f);
            ssRt.anchorMax = new Vector2(0.5f, 1f);
            ssRt.pivot = new Vector2(0.5f, 1f);
            ssRt.anchoredPosition = Vector2.zero;
            ssRt.sizeDelta = new Vector2(960f, secHeight);

            Sprite starSpr = GeometryMazeRuntimeSprites.GetSparkStarSprite();
            for (int i = 0; i < stickers.Count; i++)
            {
                var st = stickers[i];
                int col = i % 2;
                int row = i / 2;
                float px = col == 0 ? -240f : 240f;
                float py = -132f - row * 254f;

                GameObject outline = GeometryMazeUIKit.CreateCard(stickersSectionRoot.transform, $"StickerTile_{i}", new Vector2(px, py), new Vector2(462f, 234f), cardSprite, st.accentColor, raycastTarget: true);
                RectTransform tRt = outline.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = new Vector2(px, py);

                Button selBtn = outline.AddComponent<Button>();
                selBtn.targetGraphic = outline.GetComponent<Image>();
                stickerSelectButtons.Add(selBtn);
                stickerOutlineImages.Add(outline.GetComponent<Image>());

                GameObject inner = GeometryMazeUIKit.CreateCard(outline.transform, "InnerCard", Vector2.zero, Vector2.zero, cardSprite, GeometryMazeUIKit.PaperChip, raycastTarget: false);
                GeometryMazeUIKit.StretchRect(inner.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);

                Image disc = GeometryMazeUIKit.CreateImage(inner.transform, "StickerDisc", new Vector2(-136f, 28f), new Vector2(96f, 96f), ps.circle, st.secondaryColor, true, false);
                GeometryMazeUIKit.CreateImage(disc.transform, "StarCore", Vector2.zero, new Vector2(62f, 62f), starSpr, st.accentColor, true, false);

                GeometryMazeUIKit.CreateText(inner.transform, "Name", st.displayName, new Vector2(54f, 44f), new Vector2(280f, 38f), 23f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
                stickerSubLabels.Add(GeometryMazeUIKit.CreateText(inner.transform, "Sub", $"EARN {st.requiredStars}★ TO UNLOCK", new Vector2(54f, 8f), new Vector2(280f, 32f), 18f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Left, font));

                Button btn = GeometryMazeUIKit.CreateButton(inner.transform, "ActionBtn", "EQUIP STICKER", new Vector2(0f, -66f), new Vector2(396f, 60f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 22f, font, out TMP_Text lbl);
                ConfigureAutoSizeLabel(lbl, 15f, 23f);
                stickerButtons.Add(btn);
                stickerButtonLabels.Add(lbl);
            }
        }

        private void BuildShopFooterBar(Transform shellParent, Sprite pillSprite, TMP_FontAsset font)
        {
            GameObject footer = GeometryMazeUIKit.CreateCard(shellParent, "WorkshopFooter", Vector2.zero, Vector2.zero, null, new Color(0.985f, 0.972f, 0.935f, 0.98f), raycastTarget: true);
            RectTransform fRt = footer.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.pivot = new Vector2(0.5f, 0f);
            fRt.anchoredPosition = Vector2.zero;
            fRt.sizeDelta = new Vector2(0f, 156f);

            Image div = GeometryMazeUIKit.CreateImage(footer.transform, "FooterDivider", Vector2.zero, Vector2.zero, null, new Color(0.14f, 0.22f, 0.36f, 0.14f), false, false);
            div.rectTransform.anchorMin = new Vector2(0f, 1f);
            div.rectTransform.anchorMax = new Vector2(1f, 1f);
            div.rectTransform.pivot = new Vector2(0.5f, 1f);
            div.rectTransform.anchoredPosition = Vector2.zero;
            div.rectTransform.sizeDelta = new Vector2(0f, 3f);

            footerSelTitleText = GeometryMazeUIKit.CreateText(footer.transform, "SelTitle", "CHROME STEEL", Vector2.zero, new Vector2(404f, 44f), 29f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            ConfigureAutoSizeLabel(footerSelTitleText, 18f, 29f);
            GeometryMazeUIKit.PinBottomLeft(footerSelTitleText.rectTransform, new Vector2(24f, 84f));

            footerSelSubText = GeometryMazeUIKit.CreateText(footer.transform, "SelSub", "CURRENTLY EQUIPPED", Vector2.zero, new Vector2(404f, 48f), 20f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Left, font);
            ConfigureAutoSizeLabel(footerSelSubText, 13f, 21f);
            GeometryMazeUIKit.PinBottomLeft(footerSelSubText.rectTransform, new Vector2(24f, 26f));

            footerTrialBtn = GeometryMazeUIKit.CreateButton(footer.transform, "FooterTrialBtn", "WATCH AD:\nTRY FREE THIS LEVEL", Vector2.zero, new Vector2(356f, 104f), pillSprite, new Color(0.08f, 0.62f, 0.50f, 1f), Color.white, 20f, font, out footerTrialLabel);
            ConfigureAutoSizeLabel(footerTrialLabel, 14f, 21f);
            RectTransform tBtnRt = footerTrialBtn.GetComponent<RectTransform>();
            tBtnRt.anchorMin = new Vector2(1f, 0.5f);
            tBtnRt.anchorMax = new Vector2(1f, 0.5f);
            tBtnRt.pivot = new Vector2(1f, 0.5f);
            tBtnRt.anchoredPosition = new Vector2(-254f, 0f);

            footerActionBtn = GeometryMazeUIKit.CreateButton(footer.transform, "FooterActionBtn", "EQUIPPED", Vector2.zero, new Vector2(436f, 104f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 26f, font, out footerActionLabel);
            ConfigureAutoSizeLabel(footerActionLabel, 16f, 27f);
            RectTransform btnRt = footerActionBtn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 0.5f);
            btnRt.anchorMax = new Vector2(1f, 0.5f);
            btnRt.pivot = new Vector2(1f, 0.5f);
            btnRt.anchoredPosition = new Vector2(-24f, 0f);
        }

        private void CacheMissingRefsFromHierarchy()
        {
            Transform shell = transform.Find("WorkshopShell");
            if (shell == null) return;
            shopCard = shell;

            if (shopFullDeskBg == null) shopFullDeskBg = transform.Find("ShopDeskBg")?.GetComponent<Image>();

            Transform hdr = shell.Find("WorkshopHeader");
            if (hdr != null)
            {
                if (shopCloseBtn == null) shopCloseBtn = hdr.Find("CloseBtn")?.GetComponent<Button>();
                if (shopCoinsAdBtn == null) shopCoinsAdBtn = hdr.Find("ShopCoinsPill")?.GetComponent<Button>();
                if (shopCoinsText == null) shopCoinsText = hdr.Find("ShopCoinsPill/Txt")?.GetComponent<TMP_Text>();
            }

            Transform stage = shell.Find("LiveBoardStage");
            if (stage != null)
            {
                liveBoardStageRt = stage as RectTransform;
                if (stageDeskBg == null) stageDeskBg = stage.Find("StageDeskBg")?.GetComponent<Image>();
                if (stageDeskBg != null) GeometryMazeUIKit.StretchRect(stageDeskBg.rectTransform, -24f, -24f, -24f, -24f);
                if (previewBoardPillText == null) previewBoardPillText = stage.Find("PreviewBoardPill/Txt")?.GetComponent<TMP_Text>();
                if (previewMarblePillText == null) previewMarblePillText = stage.Find("PreviewMarblePill/Txt")?.GetComponent<TMP_Text>();
                if (shopStatusText == null) shopStatusText = stage.Find("StatusPill/StatusTxt")?.GetComponent<TMP_Text>();

                Transform rig = stage.Find("MiniBoardRig");
                if (rig != null)
                {
                    miniBoardRig = rig as RectTransform;
                    if (stageOuterFrame == null) stageOuterFrame = rig.Find("OuterFrame")?.GetComponent<Image>();
                    if (stageInnerTray == null) stageInnerTray = rig.Find("InnerTrayFloor")?.GetComponent<Image>();
                    if (stageGoldPinRt == null) stageGoldPinRt = rig.Find("MiniGoldPin") as RectTransform;
                    if (stageBoxShadowRt == null) stageBoxShadowRt = rig.Find("BoxShadow") as RectTransform;
                    if (stageBallShadowRt == null) stageBallShadowRt = rig.Find("StageBallShadow") as RectTransform;
                    if (stageBallImage == null) stageBallImage = rig.Find("StagePreviewBall")?.GetComponent<Image>();
                    if (stageBallRt == null && stageBallImage != null) stageBallRt = stageBallImage.rectTransform;

                    for (int w = 0; w < 4; w++)
                    {
                        if (stageWallTops[w] == null) stageWallTops[w] = rig.Find($"StageWallTop_{w}")?.GetComponent<Image>();
                        if (stageWallExtrudes[w] == null) stageWallExtrudes[w] = rig.Find($"StageWallExtrude_{w}")?.GetComponent<Image>();
                        if (stageWallShadows[w] == null) stageWallShadows[w] = rig.Find($"StageWallShadow_{w}") as RectTransform;
                        if (stageWallShadows[w] != null && !wallShadowBasesCached)
                        {
                            wallShadowBasePositions[w] = stageWallShadows[w].anchoredPosition;
                        }
                    }
                    wallShadowBasesCached = true;

                    for (int d = 0; d < TRAIL_DOT_COUNT; d++)
                    {
                        if (stageTrailDots[d] == null) stageTrailDots[d] = rig.Find($"StageTrailDot_{d}")?.GetComponent<Image>();
                    }
                    if (stageStickerBadgeBg == null) stageStickerBadgeBg = rig.Find("StageStickerBadge")?.GetComponent<Image>();
                    if (stageStickerBadgeStar == null && stageStickerBadgeBg != null) stageStickerBadgeStar = stageStickerBadgeBg.transform.Find("Star")?.GetComponent<Image>();
                }
            }

            Transform tabBar = shell.Find("TabBar");
            if (tabBar != null)
            {
                if (tabMarblesBtn == null) tabMarblesBtn = tabBar.Find("TabMarblesBtn")?.GetComponent<Button>();
                if (tabTrailsBtn == null) tabTrailsBtn = tabBar.Find("TabTrailsBtn")?.GetComponent<Button>();
                if (tabThemesBtn == null) tabThemesBtn = tabBar.Find("TabThemesBtn")?.GetComponent<Button>();
                if (tabUiThemesBtn == null) tabUiThemesBtn = tabBar.Find("TabUiThemesBtn")?.GetComponent<Button>();
                if (tabStickersBtn == null) tabStickersBtn = tabBar.Find("TabStickersBtn")?.GetComponent<Button>();
                if (tabMarblesLabel == null && tabMarblesBtn != null) tabMarblesLabel = tabMarblesBtn.GetComponentInChildren<TMP_Text>(true);
                if (tabTrailsLabel == null && tabTrailsBtn != null) tabTrailsLabel = tabTrailsBtn.GetComponentInChildren<TMP_Text>(true);
                if (tabThemesLabel == null && tabThemesBtn != null) tabThemesLabel = tabThemesBtn.GetComponentInChildren<TMP_Text>(true);
                if (tabUiThemesLabel == null && tabUiThemesBtn != null) tabUiThemesLabel = tabUiThemesBtn.GetComponentInChildren<TMP_Text>(true);
                if (tabStickersLabel == null && tabStickersBtn != null) tabStickersLabel = tabStickersBtn.GetComponentInChildren<TMP_Text>(true);
            }

            Transform vp = shell.Find("CatalogViewport");
            if (vp != null)
            {
                shopScrollViewport = vp as RectTransform;
                shopScrollRect = vp.GetComponent<ScrollRect>();
                Transform content = vp.Find("CatalogContent");
                if (content != null)
                {
                    shopScrollContent = content as RectTransform;
                    if (marblesSectionRoot == null) marblesSectionRoot = content.Find("MarblesSection")?.gameObject;
                    if (trailsSectionRoot == null) trailsSectionRoot = content.Find("TrailsSection")?.gameObject;
                    if (themesSectionRoot == null) themesSectionRoot = content.Find("ThemesSection")?.gameObject;
                    if (uiThemesSectionRoot == null) uiThemesSectionRoot = content.Find("UiThemesSection")?.gameObject;
                    if (stickersSectionRoot == null) stickersSectionRoot = content.Find("StickersSection")?.gameObject;
                }
            }

            Transform footer = shell.Find("WorkshopFooter");
            if (footer != null)
            {
                if (footerSelTitleText == null) footerSelTitleText = footer.Find("SelTitle")?.GetComponent<TMP_Text>();
                if (footerSelSubText == null) footerSelSubText = footer.Find("SelSub")?.GetComponent<TMP_Text>();
                if (footerActionBtn == null) footerActionBtn = footer.Find("FooterActionBtn")?.GetComponent<Button>();
                if (footerActionLabel == null && footerActionBtn != null) footerActionLabel = footerActionBtn.GetComponentInChildren<TMP_Text>(true);
                if (footerTrialBtn == null) footerTrialBtn = footer.Find("FooterTrialBtn")?.GetComponent<Button>();
                if (footerTrialLabel == null && footerTrialBtn != null) footerTrialLabel = footerTrialBtn.GetComponentInChildren<TMP_Text>(true);
            }

            if (marblesSectionRoot != null && skinButtons.Count != GeometryMazeCosmetics.SkinCount)
            {
                CacheTileRefsFromSection(marblesSectionRoot.transform, "SkinTile_", GeometryMazeCosmetics.SkinCount,
                    skinSelectButtons, skinOutlineImages, skinButtons, skinButtonLabels, skinTrialButtons, skinTrialLabels, skinSubLabels, skinPreviewImages);
            }
            if (themesSectionRoot != null && themeButtons.Count != GeometryMazeCosmetics.ThemeCount)
            {
                CacheTileRefsFromSection(themesSectionRoot.transform, "ThemeTile_", GeometryMazeCosmetics.ThemeCount,
                    themeSelectButtons, themeOutlineImages, themeButtons, themeButtonLabels, themeTrialButtons, themeTrialLabels, themeSubLabels, null);
            }
            if (uiThemesSectionRoot != null && uiThemeButtons.Count != GeometryMazeCosmetics.UiThemeCount)
            {
                CacheTileRefsFromSection(uiThemesSectionRoot.transform, "UiThemeTile_", GeometryMazeCosmetics.UiThemeCount,
                    uiThemeSelectButtons, uiThemeOutlineImages, uiThemeButtons, uiThemeButtonLabels, uiThemeTrialButtons, uiThemeTrialLabels, uiThemeSubLabels, null);
            }
            if (trailsSectionRoot != null && trailButtons.Count != GeometryMazeCosmetics.TrailCount)
            {
                CacheTileRefsFromSection(trailsSectionRoot.transform, "TrailTile_", GeometryMazeCosmetics.TrailCount,
                    trailSelectButtons, trailOutlineImages, trailButtons, trailButtonLabels, trailTrialButtons, trailTrialLabels, trailSubLabels, null);
            }
            if (stickersSectionRoot != null && stickerButtons.Count != GeometryMazeCosmetics.StickerCount)
            {
                List<Button> unusedTrialBtns = new List<Button>();
                List<TMP_Text> unusedTrialLbls = new List<TMP_Text>();
                CacheTileRefsFromSection(stickersSectionRoot.transform, "StickerTile_", GeometryMazeCosmetics.StickerCount,
                    stickerSelectButtons, stickerOutlineImages, stickerButtons, stickerButtonLabels, unusedTrialBtns, unusedTrialLbls, stickerSubLabels, null);
            }
        }

        private static void CacheTileRefsFromSection(
            Transform sectionRoot,
            string prefix,
            int count,
            List<Button> selectBtns,
            List<Image> outlines,
            List<Button> actionBtns,
            List<TMP_Text> actionLabels,
            List<Button> trialBtns,
            List<TMP_Text> trialLabels,
            List<TMP_Text> subLabels,
            List<Image> previewImages)
        {
            selectBtns.Clear();
            outlines.Clear();
            actionBtns.Clear();
            actionLabels.Clear();
            trialBtns.Clear();
            trialLabels.Clear();
            subLabels.Clear();
            previewImages?.Clear();

            for (int i = 0; i < count; i++)
            {
                Transform tileTf = sectionRoot.Find($"{prefix}{i}");
                if (tileTf == null) continue;

                selectBtns.Add(tileTf.GetComponent<Button>());
                outlines.Add(tileTf.GetComponent<Image>());
                Transform innerTf = tileTf.Find("InnerCard");
                if (innerTf == null) innerTf = tileTf;
                subLabels.Add(innerTf.Find("Sub")?.GetComponent<TMP_Text>());

                Transform btnTf = innerTf.Find("ActionBtn");
                actionBtns.Add(btnTf != null ? btnTf.GetComponent<Button>() : null);
                actionLabels.Add(btnTf != null ? btnTf.GetComponentInChildren<TMP_Text>(true) : null);

                Transform trialTf = innerTf.Find("TrialBtn");
                trialBtns.Add(trialTf != null ? trialTf.GetComponent<Button>() : null);
                trialLabels.Add(trialTf != null ? trialTf.GetComponentInChildren<TMP_Text>(true) : null);

                previewImages?.Add(innerTf.Find("SwatchBall")?.GetComponent<Image>());
            }
        }

        private void BindCallbacks()
        {
            if (shopCloseBtn != null)
            {
                shopCloseBtn.onClick.RemoveAllListeners();
                shopCloseBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayBackClick(); Close(); });
            }

            if (shopCoinsAdBtn != null)
            {
                shopCoinsAdBtn.onClick.RemoveAllListeners();
                shopCoinsAdBtn.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    if (onWatchAdCoinsCb != null)
                    {
                        onWatchAdCoinsCb.Invoke();
                    }
                    else
                    {
                        AdsManager.EnsureInstance().ShowRewarded(AdPlacement.HudFreeCoins, () =>
                        {
                            GeometryMazeProgress.AddCoins(100);
                            GeometryMazeAudio.PlayPinPickup();
                            RefreshShopModal();
                            onStateChanged?.Invoke();
                            onToastMessage?.Invoke("+100 FREE COINS!");
                        });
                    }
                });
            }

            if (tabMarblesBtn != null)
            {
                tabMarblesBtn.onClick.RemoveAllListeners();
                tabMarblesBtn.onClick.AddListener(() => SwitchShopTab(0));
            }
            if (tabTrailsBtn != null)
            {
                tabTrailsBtn.onClick.RemoveAllListeners();
                tabTrailsBtn.onClick.AddListener(() => SwitchShopTab(1));
            }
            if (tabThemesBtn != null)
            {
                tabThemesBtn.onClick.RemoveAllListeners();
                tabThemesBtn.onClick.AddListener(() => SwitchShopTab(2));
            }
            if (tabUiThemesBtn != null)
            {
                tabUiThemesBtn.onClick.RemoveAllListeners();
                tabUiThemesBtn.onClick.AddListener(() => SwitchShopTab(3));
            }
            if (tabStickersBtn != null)
            {
                tabStickersBtn.onClick.RemoveAllListeners();
                tabStickersBtn.onClick.AddListener(() => SwitchShopTab(4));
            }

            if (footerActionBtn != null)
            {
                footerActionBtn.onClick.RemoveAllListeners();
                footerActionBtn.onClick.AddListener(() => ExecuteBuyOrEquip(lastSelectionKind, GetPreviewIndexForKind(lastSelectionKind)));
            }
            if (footerTrialBtn != null)
            {
                footerTrialBtn.onClick.RemoveAllListeners();
                footerTrialBtn.onClick.AddListener(() => ExecuteTryFree(lastSelectionKind, GetPreviewIndexForKind(lastSelectionKind)));
            }

            BindTileList(ShopItemKind.MarbleSkin, GeometryMazeCosmetics.SkinCount, skinSelectButtons, skinButtons, skinTrialButtons);
            BindTileList(ShopItemKind.Trail, GeometryMazeCosmetics.TrailCount, trailSelectButtons, trailButtons, trailTrialButtons);
            BindTileList(ShopItemKind.BoardTheme, GeometryMazeCosmetics.ThemeCount, themeSelectButtons, themeButtons, themeTrialButtons);
            BindTileList(ShopItemKind.UiTheme, GeometryMazeCosmetics.UiThemeCount, uiThemeSelectButtons, uiThemeButtons, uiThemeTrialButtons);
            BindTileList(ShopItemKind.Sticker, GeometryMazeCosmetics.StickerCount, stickerSelectButtons, stickerButtons, new List<Button>());

            if (liveBoardStageRt != null && Application.isPlaying)
            {
                EventTrigger trig = GeometryMazeUIKit.GetOrAddComponent<EventTrigger>(liveBoardStageRt.gameObject);
                trig.triggers.Clear();

                var pDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                pDown.callback.AddListener(data =>
                {
                    if (data is PointerEventData ped)
                    {
                        isStageDragging = true;
                        stageDragOrigin = ped.position;
                        stageManualTilt = Vector2.zero;
                    }
                });
                trig.triggers.Add(pDown);

                var pDrag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
                pDrag.callback.AddListener(data =>
                {
                    if (data is PointerEventData ped && isStageDragging)
                    {
                        stageManualTilt = Vector2.ClampMagnitude((ped.position - stageDragOrigin) / 90f, 1.25f);
                    }
                });
                trig.triggers.Add(pDrag);

                var pUp = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                pUp.callback.AddListener(_ =>
                {
                    isStageDragging = false;
                    stageManualTilt = Vector2.zero;
                });
                trig.triggers.Add(pUp);
            }

            GeometryMazeProgress.OnProgressChanged -= HandleExternalProgressChanged;
            GeometryMazeProgress.OnProgressChanged += HandleExternalProgressChanged;
        }

        private static ShopItemKind ResolveKindForTab(int tabIdx)
        {
            switch (tabIdx)
            {
                case 1: return ShopItemKind.Trail;
                case 2: return ShopItemKind.BoardTheme;
                case 3: return ShopItemKind.UiTheme;
                case 4: return ShopItemKind.Sticker;
                default: return ShopItemKind.MarbleSkin;
            }
        }

        private int GetPreviewIndexForKind(ShopItemKind kind)
        {
            switch (kind)
            {
                case ShopItemKind.BoardTheme: return previewThemeIndex;
                case ShopItemKind.UiTheme: return previewUiThemeIndex;
                case ShopItemKind.Trail: return previewTrailIndex;
                case ShopItemKind.Sticker: return previewStickerIndex;
                default: return previewSkinIndex;
            }
        }

        private void BindTileList(
            ShopItemKind kind,
            int count,
            List<Button> selectBtns,
            List<Button> actionBtns,
            List<Button> trialBtns)
        {
            for (int i = 0; i < count && i < actionBtns.Count; i++)
            {
                int idx = i;
                if (i < selectBtns.Count && selectBtns[idx] != null)
                {
                    selectBtns[idx].onClick.RemoveAllListeners();
                    selectBtns[idx].onClick.AddListener(() => SelectPreviewItem(kind, idx));
                }
                if (actionBtns[idx] != null)
                {
                    actionBtns[idx].onClick.RemoveAllListeners();
                    actionBtns[idx].onClick.AddListener(() => ExecuteBuyOrEquip(kind, idx));
                }
                if (idx < trialBtns.Count && trialBtns[idx] != null)
                {
                    trialBtns[idx].onClick.RemoveAllListeners();
                    trialBtns[idx].onClick.AddListener(() => ExecuteTryFree(kind, idx));
                }
            }
        }

        private void SelectPreviewItem(ShopItemKind kind, int idx)
        {
            GeometryMazeAudio.PlayClick();
            lastSelectionKind = kind;
            if (kind == ShopItemKind.BoardTheme)
            {
                previewThemeIndex = idx;
                if (shopStatusText != null)
                {
                    var t = GeometryMazeCosmetics.BoxThemes[idx];
                    bool unl = GeometryMazeCosmetics.IsThemeUnlocked(idx);
                    bool tri = GeometryMazeCosmetics.IsThemeTrialActive(idx);
                    shopStatusText.text = unl
                        ? $"Previewing {t.displayName} Board (Owned)"
                        : (tri ? $"Previewing {t.displayName} (Free 1-Level Trial Armed!)" : $"Previewing {t.displayName} — {t.price} Coins or Watch Ad to Try!");
                    shopStatusText.color = tri ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.InkDark;
                }
            }
            else if (kind == ShopItemKind.UiTheme)
            {
                previewUiThemeIndex = idx;
                if (shopStatusText != null)
                {
                    var u = GeometryMazeCosmetics.UiThemes[idx];
                    bool unl = GeometryMazeCosmetics.IsUiThemeUnlocked(idx);
                    bool tri = GeometryMazeCosmetics.IsUiThemeTrialActive(idx);
                    shopStatusText.text = unl
                        ? $"Selected {u.displayName} (Owned)"
                        : (tri ? $"Selected {u.displayName} (Free 1-Level Trial Armed!)" : $"Selected {u.displayName} — {u.price} Coins or Watch Ad to Try!");
                    shopStatusText.color = tri ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.InkDark;
                }
            }
            else if (kind == ShopItemKind.Trail)
            {
                previewTrailIndex = idx;
                if (shopStatusText != null)
                {
                    var tr = GeometryMazeCosmetics.MarbleTrails[idx];
                    bool unl = GeometryMazeCosmetics.IsTrailUnlocked(idx);
                    bool tri = GeometryMazeCosmetics.IsTrailTrialActive(idx);
                    shopStatusText.text = unl
                        ? $"Previewing Trail: {tr.displayName} (Owned)"
                        : (tri ? $"Previewing Trail: {tr.displayName} (1-Level Trial Armed!)" : $"Previewing {tr.displayName} — {tr.price} Coins or Watch Ad to Try!");
                    shopStatusText.color = tri ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.InkDark;
                }
            }
            else if (kind == ShopItemKind.Sticker)
            {
                previewStickerIndex = idx;
                if (shopStatusText != null)
                {
                    var st = GeometryMazeCosmetics.MilestoneStickers[idx];
                    int totalStars = GeometryMazeProgress.TotalStarsEarnedQuick;
                    bool unl = GeometryMazeCosmetics.IsStickerUnlocked(idx, totalStars);
                    shopStatusText.text = unl
                        ? $"Sticker Ready: {st.displayName} ({st.requiredStars}★ Milestone Unlocked!)"
                        : $"{st.displayName} — Earn {st.requiredStars}★ Total Stars to Unlock ({totalStars}/{st.requiredStars}★)";
                    shopStatusText.color = unl ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.InkDark;
                }
            }
            else
            {
                previewSkinIndex = idx;
                if (shopStatusText != null)
                {
                    var s = GeometryMazeCosmetics.MarbleSkins[idx];
                    bool unl = GeometryMazeCosmetics.IsSkinUnlocked(idx);
                    bool tri = GeometryMazeCosmetics.IsSkinTrialActive(idx);
                    shopStatusText.text = unl
                        ? $"Previewing {s.displayName} (Owned)"
                        : (tri ? $"Previewing {s.displayName} (Free 1-Level Trial Armed!)" : $"Previewing {s.displayName} — {s.price} Coins or Watch Ad to Try!");
                    shopStatusText.color = tri ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.InkDark;
                }
            }
            RefreshShopModal();
        }

        private void OnDestroy()
        {
            GeometryMazeProgress.OnProgressChanged -= HandleExternalProgressChanged;
            for (int i = 0; i < skinPreviewMaterials.Count; i++)
            {
                if (skinPreviewMaterials[i] != null) Destroy(skinPreviewMaterials[i]);
            }
            skinPreviewMaterials.Clear();
            if (stageBallMaterial != null)
            {
                Destroy(stageBallMaterial);
                stageBallMaterial = null;
            }
        }

        private void HandleExternalProgressChanged()
        {
            if (gameObject.activeInHierarchy) RefreshShopModal();
        }

        private void SwitchShopTab(int tabIdx)
        {
            GeometryMazeAudio.PlayTabSwitch();
            activeShopTab = Mathf.Clamp(tabIdx, 0, 4);
            lastSelectionKind = ResolveKindForTab(activeShopTab);
            if (marblesSectionRoot != null) marblesSectionRoot.SetActive(activeShopTab == 0);
            if (trailsSectionRoot != null) trailsSectionRoot.SetActive(activeShopTab == 1);
            if (themesSectionRoot != null) themesSectionRoot.SetActive(activeShopTab == 2);
            if (uiThemesSectionRoot != null) uiThemesSectionRoot.SetActive(activeShopTab == 3);
            if (stickersSectionRoot != null) stickersSectionRoot.SetActive(activeShopTab == 4);
            if (shopScrollContent != null)
            {
                shopScrollContent.sizeDelta = new Vector2(0f, GetShopSectionContentHeight(activeShopTab));
            }
            if (shopScrollRect != null)
            {
                shopScrollRect.verticalNormalizedPosition = 1f;
            }
            RefreshShopModal();
        }

        private void ExecuteTryFree(ShopItemKind kind, int idx)
        {
            GeometryMazeAudio.PlayClick();
            lastSelectionKind = kind;
            if (kind == ShopItemKind.Sticker)
            {
                ExecuteBuyOrEquip(kind, idx);
                return;
            }

            int clampedIdx;
            bool unlocked;
            bool trialActive;

            if (kind == ShopItemKind.BoardTheme)
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.ThemeCount - 1));
                previewThemeIndex = clampedIdx;
                unlocked = GeometryMazeCosmetics.IsThemeUnlocked(clampedIdx);
                trialActive = GeometryMazeCosmetics.IsThemeTrialActive(clampedIdx);
            }
            else if (kind == ShopItemKind.UiTheme)
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.UiThemeCount - 1));
                previewUiThemeIndex = clampedIdx;
                unlocked = GeometryMazeCosmetics.IsUiThemeUnlocked(clampedIdx);
                trialActive = GeometryMazeCosmetics.IsUiThemeTrialActive(clampedIdx);
            }
            else if (kind == ShopItemKind.Trail)
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.TrailCount - 1));
                previewTrailIndex = clampedIdx;
                unlocked = GeometryMazeCosmetics.IsTrailUnlocked(clampedIdx);
                trialActive = GeometryMazeCosmetics.IsTrailTrialActive(clampedIdx);
            }
            else
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.SkinCount - 1));
                previewSkinIndex = clampedIdx;
                unlocked = GeometryMazeCosmetics.IsSkinUnlocked(clampedIdx);
                trialActive = GeometryMazeCosmetics.IsSkinTrialActive(clampedIdx);
            }

            if (unlocked)
            {
                ExecuteBuyOrEquip(kind, clampedIdx);
                return;
            }

            if (trialActive)
            {
                Close();
                if (onPlayWithTrial != null)
                {
                    onPlayWithTrial.Invoke();
                }
                else
                {
                    GeometryMazeManager mgr = FindAnyObjectByType<GeometryMazeManager>();
                    if (mgr != null) mgr.PlayContinueOrLevel1();
                    else onToastMessage?.Invoke("TRIAL ARMED — TAP ANY LEVEL TO PLAY!");
                }
                return;
            }

            RefreshShopModal();
            AdsManager.EnsureInstance().ShowRewarded(AdPlacement.ShopCosmeticTrial, () =>
            {
                string msg;
                bool granted;
                if (kind == ShopItemKind.BoardTheme) granted = GeometryMazeCosmetics.GrantTrialThemeForOneLevel(clampedIdx, out msg);
                else if (kind == ShopItemKind.UiTheme) granted = GeometryMazeCosmetics.GrantTrialUiThemeForOneLevel(clampedIdx, out msg);
                else if (kind == ShopItemKind.Trail) granted = GeometryMazeCosmetics.GrantTrialTrailForOneLevel(clampedIdx, out msg);
                else granted = GeometryMazeCosmetics.GrantTrialSkinForOneLevel(clampedIdx, out msg);
                if (!granted) return;

                GeometryMazeAudio.PlayGiftOpen();
                GeometryMazeHaptics.TriggerLightImpact();
                if (shopStatusText != null)
                {
                    shopStatusText.text = msg;
                    shopStatusText.color = GeometryMazeUIKit.EmeraldPlay;
                }
                onToastMessage?.Invoke(msg);
                RefreshShopModal();
                onStateChanged?.Invoke();
            });
        }

        private void ExecuteBuyOrEquip(ShopItemKind kind, int idx)
        {
            lastSelectionKind = kind;
            int clampedIdx;
            string msg;
            bool ok;

            if (kind == ShopItemKind.BoardTheme)
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.ThemeCount - 1));
                previewThemeIndex = clampedIdx;
                ok = GeometryMazeCosmetics.TryBuyOrEquipTheme(clampedIdx, out msg);
            }
            else if (kind == ShopItemKind.UiTheme)
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.UiThemeCount - 1));
                previewUiThemeIndex = clampedIdx;
                ok = GeometryMazeCosmetics.TryBuyOrEquipUiTheme(clampedIdx, out msg);
            }
            else if (kind == ShopItemKind.Trail)
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.TrailCount - 1));
                previewTrailIndex = clampedIdx;
                ok = GeometryMazeCosmetics.TryBuyOrEquipTrail(clampedIdx, out msg);
            }
            else if (kind == ShopItemKind.Sticker)
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.StickerCount - 1));
                previewStickerIndex = clampedIdx;
                ok = GeometryMazeCosmetics.TryEquipSticker(clampedIdx, GeometryMazeProgress.TotalStarsEarnedQuick, out msg);
            }
            else
            {
                clampedIdx = Mathf.Clamp(idx, 0, Mathf.Max(0, GeometryMazeCosmetics.SkinCount - 1));
                previewSkinIndex = clampedIdx;
                ok = GeometryMazeCosmetics.TryBuyOrEquipSkin(clampedIdx, out msg);
            }
            if (ok)
            {
                GeometryMazeAudio.PlayShopPurchase();
                GeometryMazeHaptics.TriggerLightImpact();
                if (shopStatusText != null)
                {
                    shopStatusText.text = msg;
                    shopStatusText.color = GeometryMazeUIKit.EmeraldPlay;
                }
                onToastMessage?.Invoke(msg);
            }
            else
            {
                GeometryMazeAudio.PlayErrorBuzz();
                if (shopStatusText != null)
                {
                    shopStatusText.text = $"{msg} (Try Free 1 Level via Ad or +100 AD!)";
                    shopStatusText.color = GeometryMazeUIKit.CoralSpin;
                }
            }
            RefreshShopModal();
            onStateChanged?.Invoke();
        }

        private void RefreshSkinTiles(Color trialTeal)
        {
            var skins = GeometryMazeCosmetics.MarbleSkins;
            string equippedSkin = GeometryMazeCosmetics.EquippedSkinId;
            for (int i = 0; i < skinButtons.Count && i < skins.Count; i++)
            {
                var skin = skins[i];
                bool unlocked = GeometryMazeCosmetics.IsSkinUnlocked(i);
                bool trialActive = GeometryMazeCosmetics.IsSkinTrialActive(i);
                bool equipped = unlocked && skin.id == equippedSkin;
                bool isPreview = i == previewSkinIndex;

                if (i < skinOutlineImages.Count && skinOutlineImages[i] != null)
                {
                    skinOutlineImages[i].color = isPreview
                        ? GeometryMazeUIKit.SkyAccent
                        : ((equipped || trialActive) ? GeometryMazeUIKit.EmeraldPlay : new Color(0.84f, 0.80f, 0.72f, 1f));
                }
                if (i < skinSubLabels.Count && skinSubLabels[i] != null)
                {
                    skinSubLabels[i].text = trialActive
                        ? "TRIAL ON (1 LVL) • LIVE"
                        : (equipped
                            ? (isPreview ? "EQUIPPED • ON STAGE" : "EQUIPPED")
                            : (unlocked ? (isPreview ? "PREVIEWING • OWNED" : "OWNED") : (isPreview ? $"PREVIEWING • {skin.price} C" : $"{skin.price} COINS")));
                    skinSubLabels[i].color = trialActive
                        ? trialTeal
                        : (isPreview ? GeometryMazeUIKit.SkyAccent : GeometryMazeUIKit.InkMuted);
                }

                if (skinButtons[i] != null)
                {
                    RectTransform actRt = skinButtons[i].GetComponent<RectTransform>();
                    if (actRt != null)
                    {
                        actRt.anchoredPosition = unlocked ? new Vector2(54f, -40f) : new Vector2(-19f, -40f);
                        actRt.sizeDelta = unlocked ? new Vector2(268f, 66f) : new Vector2(122f, 66f);
                    }
                    Image bg = skinButtons[i].GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = equipped
                            ? GeometryMazeUIKit.EmeraldPlay
                            : (unlocked ? GeometryMazeUIKit.SkyAccent : GeometryMazeUIKit.AmberSwitch);
                    }
                }
                if (i < skinButtonLabels.Count && skinButtonLabels[i] != null)
                {
                    skinButtonLabels[i].text = equipped ? "EQUIPPED" : (unlocked ? "EQUIP" : $"{skin.price}\nCOINS");
                }

                if (i < skinTrialButtons.Count && skinTrialButtons[i] != null)
                {
                    skinTrialButtons[i].gameObject.SetActive(!unlocked);
                    Image tbg = skinTrialButtons[i].GetComponent<Image>();
                    if (tbg != null) tbg.color = trialActive ? GeometryMazeUIKit.EmeraldPlay : trialTeal;
                }
                if (i < skinTrialLabels.Count && skinTrialLabels[i] != null)
                {
                    skinTrialLabels[i].text = trialActive ? "PLAY NEXT\nTRIAL ▶" : "AD: TRY\n1 LEVEL";
                }
            }
        }

        private void RefreshThemeTiles(Color trialTeal)
        {
            var themes = GeometryMazeCosmetics.BoxThemes;
            string equippedTheme = GeometryMazeCosmetics.EquippedThemeId;
            for (int i = 0; i < themeButtons.Count && i < themes.Count; i++)
            {
                var theme = themes[i];
                bool unlocked = GeometryMazeCosmetics.IsThemeUnlocked(i);
                bool trialActive = GeometryMazeCosmetics.IsThemeTrialActive(i);
                bool equipped = unlocked && theme.id == equippedTheme;
                bool isPreview = i == previewThemeIndex;

                if (i < themeOutlineImages.Count && themeOutlineImages[i] != null)
                {
                    themeOutlineImages[i].color = isPreview
                        ? GeometryMazeUIKit.AmberSwitch
                        : ((equipped || trialActive) ? GeometryMazeUIKit.EmeraldPlay : new Color(0.84f, 0.80f, 0.72f, 1f));
                }
                if (i < themeSubLabels.Count && themeSubLabels[i] != null)
                {
                    string baseSub = ResolveThemeSubtitle(theme, i);
                    themeSubLabels[i].text = trialActive
                        ? $"TRIAL ON (1 LVL) • {baseSub}"
                        : (isPreview ? $"ON LIVE STAGE • {baseSub}" : (equipped ? $"EQUIPPED • {baseSub}" : baseSub));
                    themeSubLabels[i].color = trialActive
                        ? trialTeal
                        : (isPreview ? GeometryMazeUIKit.AmberSwitch : GeometryMazeUIKit.InkMuted);
                }

                if (themeButtons[i] != null)
                {
                    RectTransform actRt = themeButtons[i].GetComponent<RectTransform>();
                    if (actRt != null)
                    {
                        actRt.anchoredPosition = unlocked ? new Vector2(0f, -96f) : new Vector2(-98f, -96f);
                        actRt.sizeDelta = unlocked ? new Vector2(386f, 64f) : new Vector2(182f, 64f);
                    }
                    Image bg = themeButtons[i].GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = equipped
                            ? GeometryMazeUIKit.EmeraldPlay
                            : (unlocked ? GeometryMazeUIKit.SkyAccent : GeometryMazeUIKit.AmberSwitch);
                    }
                }
                if (i < themeButtonLabels.Count && themeButtonLabels[i] != null)
                {
                    themeButtonLabels[i].text = equipped ? "EQUIPPED" : (unlocked ? "EQUIP" : $"{theme.price} COINS");
                }

                if (i < themeTrialButtons.Count && themeTrialButtons[i] != null)
                {
                    themeTrialButtons[i].gameObject.SetActive(!unlocked);
                    Image tbg = themeTrialButtons[i].GetComponent<Image>();
                    if (tbg != null) tbg.color = trialActive ? GeometryMazeUIKit.EmeraldPlay : trialTeal;
                }
                if (i < themeTrialLabels.Count && themeTrialLabels[i] != null)
                {
                    themeTrialLabels[i].text = trialActive ? "TRIAL ON ✓\nPLAY NOW ▶" : "AD: TRY FREE\n1 LEVEL";
                }
            }
        }

        private void RefreshUiThemeTiles(Color trialTeal)
        {
            var uiThemes = GeometryMazeCosmetics.UiThemes;
            string equippedUi = GeometryMazeCosmetics.EquippedUiThemeId;
            for (int i = 0; i < uiThemeButtons.Count && i < uiThemes.Count; i++)
            {
                var ut = uiThemes[i];
                bool unlocked = GeometryMazeCosmetics.IsUiThemeUnlocked(i);
                bool trialActive = GeometryMazeCosmetics.IsUiThemeTrialActive(i);
                bool equipped = unlocked && ut.id == equippedUi;
                bool isPreview = i == previewUiThemeIndex;
                bool isCyber = !string.IsNullOrEmpty(ut.id) && ut.id.Contains("cyber");

                if (i < uiThemeOutlineImages.Count && uiThemeOutlineImages[i] != null)
                {
                    uiThemeOutlineImages[i].color = isPreview
                        ? (isCyber ? new Color(0.22f, 0.88f, 1f, 1f) : GeometryMazeUIKit.SkyAccent)
                        : ((equipped || trialActive) ? GeometryMazeUIKit.EmeraldPlay : new Color(0.84f, 0.80f, 0.72f, 1f));
                }
                if (i < uiThemeSubLabels.Count && uiThemeSubLabels[i] != null)
                {
                    string baseSub = !string.IsNullOrWhiteSpace(ut.subtitle) ? ut.subtitle.ToUpperInvariant() : (isCyber ? "DARK NEON CYBER LOOK" : "DEFAULT NOTEBOOK LOOK");
                    uiThemeSubLabels[i].text = trialActive
                        ? $"TRIAL ON (1 LVL) • {baseSub}"
                        : (equipped ? $"ACTIVE • {baseSub}" : (isPreview ? $"SELECTED • {baseSub}" : baseSub));
                    uiThemeSubLabels[i].color = trialActive
                        ? trialTeal
                        : (equipped ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.InkMuted);
                }

                if (uiThemeButtons[i] != null)
                {
                    RectTransform actRt = uiThemeButtons[i].GetComponent<RectTransform>();
                    if (actRt != null)
                    {
                        actRt.anchoredPosition = unlocked ? new Vector2(0f, -96f) : new Vector2(-98f, -96f);
                        actRt.sizeDelta = unlocked ? new Vector2(386f, 64f) : new Vector2(182f, 64f);
                    }
                    Image bg = uiThemeButtons[i].GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = equipped
                            ? GeometryMazeUIKit.EmeraldPlay
                            : (unlocked ? GeometryMazeUIKit.SkyAccent : new Color(0.18f, 0.42f, 0.88f, 1f));
                    }
                }
                if (i < uiThemeButtonLabels.Count && uiThemeButtonLabels[i] != null)
                {
                    uiThemeButtonLabels[i].text = equipped ? "ACTIVE UI" : (unlocked ? "USE THEME" : $"{ut.price} COINS");
                }

                if (i < uiThemeTrialButtons.Count && uiThemeTrialButtons[i] != null)
                {
                    uiThemeTrialButtons[i].gameObject.SetActive(!unlocked);
                    Image tbg = uiThemeTrialButtons[i].GetComponent<Image>();
                    if (tbg != null) tbg.color = trialActive ? GeometryMazeUIKit.EmeraldPlay : trialTeal;
                }
                if (i < uiThemeTrialLabels.Count && uiThemeTrialLabels[i] != null)
                {
                    uiThemeTrialLabels[i].text = trialActive ? "TRIAL ON ✓\nPLAY NOW ▶" : "AD: TRY FREE\n1 LEVEL";
                }
            }
        }

        private void RefreshTrailTiles(Color trialTeal)
        {
            var trails = GeometryMazeCosmetics.MarbleTrails;
            string eqTrail = GeometryMazeCosmetics.EquippedTrailId;
            Color purpleAccent = new Color(0.54f, 0.24f, 0.86f, 1f);
            for (int i = 0; i < trailButtons.Count && i < trails.Count; i++)
            {
                var tr = trails[i];
                bool unlocked = GeometryMazeCosmetics.IsTrailUnlocked(i);
                bool trialActive = GeometryMazeCosmetics.IsTrailTrialActive(i);
                bool equipped = unlocked && tr.id == eqTrail;
                bool isPreview = i == previewTrailIndex;

                if (i < trailOutlineImages.Count && trailOutlineImages[i] != null)
                {
                    trailOutlineImages[i].color = isPreview
                        ? purpleAccent
                        : ((equipped || trialActive) ? GeometryMazeUIKit.EmeraldPlay : new Color(0.84f, 0.80f, 0.72f, 1f));
                }
                if (i < trailSubLabels.Count && trailSubLabels[i] != null)
                {
                    string baseSub = string.IsNullOrWhiteSpace(tr.subtitle) ? "MARBLE TRAIL" : tr.subtitle.ToUpperInvariant();
                    trailSubLabels[i].text = trialActive
                        ? $"TRIAL ON (1 LVL) • {baseSub}"
                        : (equipped ? $"ACTIVE • {baseSub}" : (isPreview ? $"PREVIEWING • {baseSub}" : baseSub));
                    trailSubLabels[i].color = trialActive ? trialTeal : (equipped ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.InkMuted);
                }

                if (trailButtons[i] != null)
                {
                    RectTransform actRt = trailButtons[i].GetComponent<RectTransform>();
                    if (actRt != null)
                    {
                        actRt.anchoredPosition = unlocked ? new Vector2(0f, -88f) : new Vector2(-98f, -88f);
                        actRt.sizeDelta = unlocked ? new Vector2(386f, 62f) : new Vector2(182f, 62f);
                    }
                    Image bg = trailButtons[i].GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = equipped ? GeometryMazeUIKit.EmeraldPlay : (unlocked ? purpleAccent : new Color(0.24f, 0.34f, 0.78f, 1f));
                    }
                }
                if (i < trailButtonLabels.Count && trailButtonLabels[i] != null)
                {
                    trailButtonLabels[i].text = equipped ? "EQUIPPED" : (unlocked ? "EQUIP" : $"{tr.price} COINS");
                }
                if (i < trailTrialButtons.Count && trailTrialButtons[i] != null)
                {
                    trailTrialButtons[i].gameObject.SetActive(!unlocked);
                    Image tbg = trailTrialButtons[i].GetComponent<Image>();
                    if (tbg != null) tbg.color = trialActive ? GeometryMazeUIKit.EmeraldPlay : trialTeal;
                }
                if (i < trailTrialLabels.Count && trailTrialLabels[i] != null)
                {
                    trailTrialLabels[i].text = trialActive ? "TRIAL ON ✓\nPLAY NOW ▶" : "AD: TRY FREE\n1 LEVEL";
                }
            }
        }

        private void RefreshStickerTiles()
        {
            var stickers = GeometryMazeCosmetics.MilestoneStickers;
            int totalStars = GeometryMazeProgress.TotalStarsEarnedQuick;
            bool hasEq = GeometryMazeCosmetics.TryGetEquippedSticker(totalStars, out StickerBadgeDefinition eqSticker);
            for (int i = 0; i < stickerButtons.Count && i < stickers.Count; i++)
            {
                var st = stickers[i];
                bool unlocked = GeometryMazeCosmetics.IsStickerUnlocked(i, totalStars);
                bool equipped = unlocked && hasEq && eqSticker.id == st.id;
                bool isPreview = i == previewStickerIndex;

                if (i < stickerOutlineImages.Count && stickerOutlineImages[i] != null)
                {
                    stickerOutlineImages[i].color = isPreview
                        ? st.accentColor
                        : (equipped ? GeometryMazeUIKit.EmeraldPlay : new Color(0.84f, 0.80f, 0.72f, 1f));
                }
                if (i < stickerSubLabels.Count && stickerSubLabels[i] != null)
                {
                    stickerSubLabels[i].text = unlocked
                        ? (equipped ? "STUCK ON BOX & NOTEBOOK" : $"UNLOCKED AT {st.requiredStars}★")
                        : $"PROGRESS: {totalStars}/{st.requiredStars}★";
                    stickerSubLabels[i].color = equipped ? GeometryMazeUIKit.EmeraldPlay : GeometryMazeUIKit.InkMuted;
                }
                if (stickerButtons[i] != null)
                {
                    Image bg = stickerButtons[i].GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = equipped
                            ? GeometryMazeUIKit.EmeraldPlay
                            : (unlocked ? GeometryMazeUIKit.SkyAccent : new Color(0.72f, 0.76f, 0.82f, 1f));
                    }
                }
                if (i < stickerButtonLabels.Count && stickerButtonLabels[i] != null)
                {
                    stickerButtonLabels[i].text = equipped ? "ON BOX ✓" : (unlocked ? "STICK ON BOX" : $"NEED {st.requiredStars}★");
                }
            }
        }

        private void ApplyLiveBoardAndMarblePreview()
        {
            var themes = GeometryMazeCosmetics.BoxThemes;
            var skins = GeometryMazeCosmetics.MarbleSkins;
            if (themes.Count == 0 || skins.Count == 0) return;

            previewThemeIndex = Mathf.Clamp(previewThemeIndex, 0, themes.Count - 1);
            previewSkinIndex = Mathf.Clamp(previewSkinIndex, 0, skins.Count - 1);

            BoxThemeDefinition theme = themes[previewThemeIndex];
            MarbleSkinDefinition skin = skins[previewSkinIndex];

            ResolveThemePreviewColors(theme, out Color trayCol, out Color frameCol, out Color wallCol, out Color deskCol);
            Color extrudeCol = Color.Lerp(wallCol, new Color(0.18f, 0.28f, 0.42f, 1f), 0.38f);

            if (shopFullDeskBg != null) shopFullDeskBg.color = deskCol;
            if (stageDeskBg != null) stageDeskBg.color = deskCol;
            if (stageOuterFrame != null) stageOuterFrame.color = frameCol;
            if (stageInnerTray != null) stageInnerTray.color = trayCol;

            for (int w = 0; w < stageWallTops.Length; w++)
            {
                if (stageWallTops[w] != null) stageWallTops[w].color = wallCol;
                if (w < stageWallExtrudes.Length && stageWallExtrudes[w] != null) stageWallExtrudes[w].color = extrudeCol;
            }

            if (previewBoardPillText != null)
            {
                bool themeTrial = GeometryMazeCosmetics.IsThemeTrialActive(previewThemeIndex);
                previewBoardPillText.text = themeTrial ? $"BOARD [TRIAL]: {theme.displayName}" : $"BOARD: {theme.displayName}";
            }
            if (previewMarblePillText != null)
            {
                bool skinTrial = GeometryMazeCosmetics.IsSkinTrialActive(previewSkinIndex);
                previewMarblePillText.text = skinTrial ? $"MARBLE [TRIAL]: {skin.displayName}" : $"MARBLE: {skin.displayName}";
            }

            if (stageBallMaterial != null)
            {
                stageBallMaterial.SetColor(PropBaseColor, skin.baseColor);
                stageBallMaterial.SetColor(PropAccentColor, skin.accentColor);
                stageBallMaterial.SetFloat(PropSkinMode, skin.shaderMode);
            }
            else if (stageBallImage != null)
            {
                stageBallImage.color = Color.Lerp(skin.baseColor, skin.accentColor, 0.35f);
            }

            var trails = GeometryMazeCosmetics.MarbleTrails;
            TrailDefinition previewTrail = trails.Count > 0 ? trails[Mathf.Clamp(previewTrailIndex, 0, trails.Count - 1)] : default;
            bool useSkinColors = string.IsNullOrEmpty(previewTrail.id) || previewTrail.id == "default_glow";
            float widthScale = useSkinColors ? 1f : Mathf.Max(0.75f, previewTrail.widthMultiplier);

            for (int d = 0; d < stageTrailDots.Length; d++)
            {
                if (stageTrailDots[d] == null) continue;
                float u = d / (float)Mathf.Max(1, TRAIL_DOT_COUNT - 1);
                Color tc;
                if (!useSkinColors && previewTrail.particleStyle == 4)
                {
                    tc = Color.HSVToRGB(u * 0.85f, 0.90f, 1f);
                }
                else
                {
                    Color sc = useSkinColors ? skin.trailStartColor : previewTrail.startColor;
                    Color ec = useSkinColors ? skin.trailEndColor : previewTrail.endColor;
                    tc = Color.Lerp(sc, ec, u);
                }
                tc.a = Mathf.Lerp(0.84f, 0.14f, u);
                stageTrailDots[d].color = tc;
                float dotSz = Mathf.Lerp(26f * widthScale, 8f, u);
                stageTrailDots[d].rectTransform.sizeDelta = new Vector2(dotSz, dotSz);
            }

            if (stageStickerBadgeBg != null)
            {
                int totalStars = GeometryMazeProgress.TotalStarsEarnedQuick;
                var stickers = GeometryMazeCosmetics.MilestoneStickers;
                bool showBadge = false;
                StickerBadgeDefinition badgeDef = default;
                if (activeShopTab == 4 && stickers.Count > 0)
                {
                    badgeDef = stickers[Mathf.Clamp(previewStickerIndex, 0, stickers.Count - 1)];
                    showBadge = true;
                }
                else if (GeometryMazeCosmetics.TryGetEquippedSticker(totalStars, out badgeDef))
                {
                    showBadge = true;
                }

                stageStickerBadgeBg.gameObject.SetActive(showBadge);
                if (showBadge)
                {
                    stageStickerBadgeBg.color = badgeDef.secondaryColor;
                    if (stageStickerBadgeStar != null) stageStickerBadgeStar.color = badgeDef.accentColor;
                }
            }
        }

        private void RefreshFooterCta()
        {
            if (footerActionBtn == null || footerActionLabel == null) return;

            Image ctaBg = footerActionBtn.GetComponent<Image>();
            RectTransform ctaRt = footerActionBtn.GetComponent<RectTransform>();
            Image trialBg = footerTrialBtn != null ? footerTrialBtn.GetComponent<Image>() : null;
            Color trialTeal = new Color(0.08f, 0.62f, 0.50f, 1f);

            bool unlocked;
            bool equipped;
            bool trialActive;
            int price;
            string itemTitle;
            string unlockedSub;
            string lockedSub;
            string equipText;

            if (lastSelectionKind == ShopItemKind.BoardTheme)
            {
                var themes = GeometryMazeCosmetics.BoxThemes;
                var theme = themes[Mathf.Clamp(previewThemeIndex, 0, themes.Count - 1)];
                unlocked = GeometryMazeCosmetics.IsThemeUnlocked(previewThemeIndex);
                trialActive = GeometryMazeCosmetics.IsThemeTrialActive(previewThemeIndex);
                equipped = unlocked && theme.id == GeometryMazeCosmetics.EquippedThemeId;
                price = theme.price;
                itemTitle = theme.displayName;
                unlockedSub = equipped ? "BOARD SKIN • EQUIPPED IN GAME" : "BOARD SKIN • OWNED (TAP TO EQUIP)";
                lockedSub = trialActive ? "FREE TRIAL ARMED • PLAY NEXT LEVEL!" : $"LOCKED • {price} COINS OR FREE AD TRIAL";
                equipText = "EQUIP BOARD";
            }
            else if (lastSelectionKind == ShopItemKind.UiTheme)
            {
                var uiThemes = GeometryMazeCosmetics.UiThemes;
                var ut = uiThemes[Mathf.Clamp(previewUiThemeIndex, 0, uiThemes.Count - 1)];
                unlocked = GeometryMazeCosmetics.IsUiThemeUnlocked(previewUiThemeIndex);
                trialActive = GeometryMazeCosmetics.IsUiThemeTrialActive(previewUiThemeIndex);
                equipped = unlocked && ut.id == GeometryMazeCosmetics.EquippedUiThemeId;
                price = ut.price;
                itemTitle = ut.displayName;
                unlockedSub = equipped ? "UI THEME • ACTIVE ON LEVEL MAP" : "UI THEME • OWNED (TAP TO APPLY)";
                lockedSub = trialActive ? "FREE TRIAL ARMED • PLAY NEXT LEVEL!" : $"LOCKED • {price} COINS OR FREE AD TRIAL";
                equipText = "APPLY UI";
            }
            else if (lastSelectionKind == ShopItemKind.Trail)
            {
                var trails = GeometryMazeCosmetics.MarbleTrails;
                var tr = trails[Mathf.Clamp(previewTrailIndex, 0, trails.Count - 1)];
                unlocked = GeometryMazeCosmetics.IsTrailUnlocked(previewTrailIndex);
                trialActive = GeometryMazeCosmetics.IsTrailTrialActive(previewTrailIndex);
                equipped = unlocked && tr.id == GeometryMazeCosmetics.EquippedTrailId;
                price = tr.price;
                itemTitle = tr.displayName;
                unlockedSub = equipped ? "MARBLE TRAIL • EQUIPPED IN GAME" : "MARBLE TRAIL • OWNED (TAP TO EQUIP)";
                lockedSub = trialActive ? "FREE TRIAL ARMED • PLAY NEXT LEVEL!" : $"LOCKED • {price} COINS OR FREE AD TRIAL";
                equipText = "EQUIP TRAIL";
            }
            else if (lastSelectionKind == ShopItemKind.Sticker)
            {
                var stickers = GeometryMazeCosmetics.MilestoneStickers;
                var st = stickers[Mathf.Clamp(previewStickerIndex, 0, stickers.Count - 1)];
                int totalStars = GeometryMazeProgress.TotalStarsEarnedQuick;
                unlocked = GeometryMazeCosmetics.IsStickerUnlocked(previewStickerIndex, totalStars);
                trialActive = false;
                equipped = unlocked && GeometryMazeCosmetics.TryGetEquippedSticker(totalStars, out StickerBadgeDefinition eqSt) && eqSt.id == st.id;
                price = 0;
                itemTitle = st.displayName;
                unlockedSub = equipped ? "NOTEBOOK & BOX STICKER • ACTIVE" : $"MILESTONE REWARD ({st.requiredStars}★) • READY TO EQUIP";
                lockedSub = $"EARN {st.requiredStars}★ ON CAMPAIGN LEVELS ({totalStars}/{st.requiredStars}★)";
                equipText = "STICK ON BOX";
            }
            else
            {
                var skins = GeometryMazeCosmetics.MarbleSkins;
                var skin = skins[Mathf.Clamp(previewSkinIndex, 0, skins.Count - 1)];
                unlocked = GeometryMazeCosmetics.IsSkinUnlocked(previewSkinIndex);
                trialActive = GeometryMazeCosmetics.IsSkinTrialActive(previewSkinIndex);
                equipped = unlocked && skin.id == GeometryMazeCosmetics.EquippedSkinId;
                price = skin.price;
                itemTitle = skin.displayName;
                unlockedSub = equipped ? "3D MARBLE & TRAIL • EQUIPPED IN GAME" : "3D MARBLE & TRAIL • OWNED (TAP TO EQUIP)";
                lockedSub = trialActive ? "FREE TRIAL ARMED • PLAY NEXT LEVEL!" : $"LOCKED • {price} COINS OR FREE AD TRIAL";
                equipText = "EQUIP MARBLE";
            }

            if (footerSelTitleText != null) footerSelTitleText.text = itemTitle;
            if (footerSelSubText != null) footerSelSubText.text = unlocked ? unlockedSub : lockedSub;

            bool showTrialBtn = !unlocked && lastSelectionKind != ShopItemKind.Sticker && footerTrialBtn != null;
            if (footerTrialBtn != null)
            {
                footerTrialBtn.gameObject.SetActive(showTrialBtn);
                if (trialBg != null) trialBg.color = trialActive ? GeometryMazeUIKit.EmeraldPlay : trialTeal;
                if (footerTrialLabel != null)
                {
                    footerTrialLabel.text = trialActive ? "TRIAL ACTIVE ✓\nPLAY NEXT LVL ▶" : "WATCH AD:\nTRY FREE THIS LEVEL";
                }
            }

            if (ctaRt != null)
            {
                ctaRt.sizeDelta = showTrialBtn ? new Vector2(216f, 104f) : new Vector2(436f, 104f);
                ctaRt.anchoredPosition = new Vector2(-24f, 0f);
            }

            if (lastSelectionKind == ShopItemKind.Sticker && !unlocked)
            {
                var stickers = GeometryMazeCosmetics.MilestoneStickers;
                var st = stickers[Mathf.Clamp(previewStickerIndex, 0, stickers.Count - 1)];
                footerActionLabel.text = $"NEED {st.requiredStars}★";
                if (ctaBg != null) ctaBg.color = new Color(0.68f, 0.72f, 0.78f, 1f);
            }
            else
            {
                footerActionLabel.text = equipped ? "EQUIPPED" : (unlocked ? equipText : $"BUY\n{price} COINS");
                if (ctaBg != null)
                {
                    ctaBg.color = equipped ? GeometryMazeUIKit.EmeraldPlay : (unlocked ? GeometryMazeUIKit.SkyAccent : GeometryMazeUIKit.AmberSwitch);
                }
            }
        }

        private void ApplyStageBoardSpritesIfMissing(GeometryMazeShopPreviewSprites ps)
        {
            if (shopFullDeskBg != null && shopFullDeskBg.sprite == null && ps.deskWood != null) shopFullDeskBg.sprite = ps.deskWood;
            if (stageDeskBg != null && stageDeskBg.sprite == null && ps.deskWood != null) stageDeskBg.sprite = ps.deskWood;

            if (miniBoardRig == null) return;
            SetImgSpriteIfNull(miniBoardRig, "BoxShadow", ps.trayBase, sliced: true);
            SetImgSpriteIfNull(miniBoardRig, "ChromeRim", ps.trayBase, sliced: true);
            SetImgSpriteIfNull(miniBoardRig, "OuterFrame", ps.trayBase, sliced: true);
            SetImgSpriteIfNull(miniBoardRig, "InnerTrayFloor", ps.trayBase, sliced: true);
            SetImgSpriteIfNull(miniBoardRig, "HingeTop", ps.hinge, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "HingeBot", ps.hinge, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "ClaspLatch", ps.clasp, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "ProtractorWatermark", ps.protractor, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "TopRulerStrip", ps.ruler, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "LeftRulerStrip", ps.ruler, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "MiniHole", ps.hole, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "MiniGoal", ps.goal, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "MiniEraser", ps.eraser, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "MiniGoldPin", ps.goldPin, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "StageBallShadow", ps.circle, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "StagePreviewBall", ps.chromeBall, sliced: false);
            SetImgSpriteIfNull(miniBoardRig, "StageAcrylicSheen", ps.acrylicLid, sliced: false);

            for (int w = 0; w < 4; w++)
            {
                if (stageWallTops[w] != null && stageWallTops[w].sprite == null && ps.wall != null)
                {
                    stageWallTops[w].sprite = ps.wall;
                    GeometryMazeUIKit.ConfigureSlicedImage(stageWallTops[w], ps.wall, stageWallTops[w].rectTransform.sizeDelta);
                }
                if (stageWallExtrudes[w] != null && stageWallExtrudes[w].sprite == null && ps.wall != null)
                {
                    stageWallExtrudes[w].sprite = ps.wall;
                    GeometryMazeUIKit.ConfigureSlicedImage(stageWallExtrudes[w], ps.wall, stageWallExtrudes[w].rectTransform.sizeDelta);
                }
                if (stageWallShadows[w] != null)
                {
                    Image sh = stageWallShadows[w].GetComponent<Image>();
                    if (sh != null && sh.sprite == null && ps.wall != null)
                    {
                        sh.sprite = ps.wall;
                        GeometryMazeUIKit.ConfigureSlicedImage(sh, ps.wall, stageWallShadows[w].sizeDelta);
                    }
                }
            }
        }

        private void SetupLiveShopPreviews()
        {
            Shader ballShader = Shader.Find("GeometryBoxMaze/BallRoll3D");
            if (ballShader == null)
            {
                ballShader = Resources.Load<Shader>("GeometryBoxMaze/Shaders/GeometryMaze_BallRoll3D");
            }

            if (ballShader != null && Application.isPlaying)
            {
                try
                {
                    if (stageBallMaterial == null)
                    {
                        stageBallMaterial = new Material(ballShader) { name = "ShopStagePreviewBall" };
                    }
                    stageBallMaterial.SetFloat(PropDiscRadius, 0.484f);
                    stageBallMaterial.SetVector(PropHighlightDir, new Vector4(-0.34f, 0.42f, 0f, 0f));
                    stageBallMaterial.SetFloat(PropSpeedNorm, 0.68f);
                    if (stageBallImage != null)
                    {
                        if (stageBallImage.sprite == null) stageBallImage.sprite = cachedChromeBallSprite;
                        stageBallImage.color = Color.white;
                        stageBallImage.material = stageBallMaterial;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GeometryMazeWorkshopShopPanel] Stage preview material skipped: {ex.Message}");
                }
            }

            var skins = GeometryMazeCosmetics.MarbleSkins;
            for (int i = 0; i < skinPreviewMaterials.Count; i++)
            {
                if (skinPreviewMaterials[i] != null) Destroy(skinPreviewMaterials[i]);
            }
            skinPreviewMaterials.Clear();

            for (int i = 0; i < skins.Count && i < skinPreviewImages.Count; i++)
            {
                Image ballImg = skinPreviewImages[i];
                skinPreviewMaterials.Add(null);
                if (ballImg == null) continue;
                if (ballImg.sprite == null) ballImg.sprite = cachedChromeBallSprite;
                ballImg.color = Color.white;
                ballImg.preserveAspect = true;

                MarbleSkinDefinition skin = skins[i];
                if (ballShader != null && Application.isPlaying)
                {
                    try
                    {
                        Material m = new Material(ballShader) { name = $"ShopBallPreview_{skin.id}" };
                        m.SetColor(PropBaseColor, skin.baseColor);
                        m.SetColor(PropAccentColor, skin.accentColor);
                        m.SetFloat(PropSkinMode, skin.shaderMode);
                        m.SetFloat(PropDiscRadius, 0.484f);
                        m.SetVector(PropHighlightDir, new Vector4(-0.34f, 0.42f, 0f, 0f));
                        m.SetFloat(PropSpeedNorm, 0.34f);
                        ballImg.material = m;
                        skinPreviewMaterials[i] = m;
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[GeometryMazeWorkshopShopPanel] Shop preview material skipped: {ex.Message}");
                    }
                }
            }
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;

            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float t = Time.unscaledTime;

            if (marblesSectionRoot == null || marblesSectionRoot.activeSelf)
            {
                for (int i = 0; i < skinPreviewMaterials.Count; i++)
                {
                    Material m = skinPreviewMaterials[i];
                    if (m == null) continue;

                    Quaternion spin = Quaternion.Euler(t * 48f + i * 32f, t * 76f + i * 48f, t * 22f);
                    Matrix4x4 rot = Matrix4x4.Rotate(spin);
                    m.SetVector(PropRollRow0, rot.GetRow(0));
                    m.SetVector(PropRollRow1, rot.GetRow(1));
                    m.SetVector(PropRollRow2, rot.GetRow(2));
                }
            }

            TickLiveStagePreview(dt, t);
        }

        private void TickLiveStagePreview(float dt, float t)
        {
            stageAnimTime += dt * 1.18f;

            Vector2 pos = new Vector2(
                Mathf.Sin(stageAnimTime) * 144f,
                Mathf.Sin(stageAnimTime * 2f) * 86f);

            Vector2 delta = pos - stagePrevBallPos;
            stagePrevBallPos = pos;

            float speedPx = dt > 0.0001f ? delta.magnitude / dt : 0f;
            float speedNorm = Mathf.Clamp01(speedPx / 340f);
            Vector2 dir = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.right;

            Vector2 desiredTilt = isStageDragging
                ? stageManualTilt
                : dir * (0.48f * speedNorm);
            stageSmoothedTilt = Vector2.Lerp(stageSmoothedTilt, desiredTilt, 1f - Mathf.Exp(-9f * dt));

            if (miniBoardRig != null)
            {
                miniBoardRig.localRotation = Quaternion.Euler(stageSmoothedTilt.y * 5.2f, -stageSmoothedTilt.x * 5.2f, -stageSmoothedTilt.x * 1.3f);
            }
            if (stageDeskBg != null)
            {
                stageDeskBg.rectTransform.anchoredPosition = new Vector2(stageSmoothedTilt.x * 16f, stageSmoothedTilt.y * 16f);
            }
            if (stageBoxShadowRt != null)
            {
                stageBoxShadowRt.anchoredPosition = new Vector2(10f - stageSmoothedTilt.x * 11f, -12f - stageSmoothedTilt.y * 11f);
            }

            if (wallShadowBasesCached)
            {
                Vector2 shOff = new Vector2(-stageSmoothedTilt.x * 6f, -stageSmoothedTilt.y * 6f);
                for (int w = 0; w < 4; w++)
                {
                    if (stageWallShadows[w] != null)
                    {
                        stageWallShadows[w].anchoredPosition = wallShadowBasePositions[w] + shOff;
                    }
                }
            }

            if (stageGoldPinRt != null)
            {
                float pinPulse = 1f + Mathf.Sin(t * 4.2f) * 0.08f;
                stageGoldPinRt.localScale = Vector3.one * pinPulse;
            }

            if (stageBallRt != null) stageBallRt.anchoredPosition = pos;
            if (stageBallShadowRt != null)
            {
                stageBallShadowRt.anchoredPosition = pos + new Vector2(5f - stageSmoothedTilt.x * 4f, -6f - stageSmoothedTilt.y * 4f);
            }

            if (delta.sqrMagnitude > 0.01f)
            {
                stageTrailHistory[0] = Vector2.Lerp(stageTrailHistory[0], pos, Mathf.Clamp01(dt * 24f));
                for (int d = 1; d < TRAIL_DOT_COUNT; d++)
                {
                    stageTrailHistory[d] = Vector2.Lerp(stageTrailHistory[d], stageTrailHistory[d - 1], Mathf.Clamp01(dt * 14f));
                }
            }
            for (int d = 0; d < stageTrailDots.Length; d++)
            {
                if (stageTrailDots[d] != null)
                {
                    stageTrailDots[d].rectTransform.anchoredPosition = stageTrailHistory[d];
                }
            }

            if (stageBallMaterial != null)
            {
                float rollDeg = (delta.magnitude / 23f) * Mathf.Rad2Deg;
                if (rollDeg > 0.01f)
                {
                    Vector3 axis = new Vector3(-dir.y, dir.x, 0f).normalized;
                    stageBallRollRot = Quaternion.AngleAxis(rollDeg, axis) * stageBallRollRot;
                }
                Matrix4x4 rot = Matrix4x4.Rotate(stageBallRollRot);
                stageBallMaterial.SetVector(PropRollRow0, rot.GetRow(0));
                stageBallMaterial.SetVector(PropRollRow1, rot.GetRow(1));
                stageBallMaterial.SetVector(PropRollRow2, rot.GetRow(2));
                stageBallMaterial.SetFloat(PropSpeedNorm, speedNorm);
                stageBallMaterial.SetVector(PropHighlightDir, new Vector4(-0.34f + stageSmoothedTilt.x * 0.14f, 0.42f + stageSmoothedTilt.y * 0.14f, 0f, 0f));
            }
        }

        private void ResetStageBallMotion()
        {
            stageAnimTime = 0f;
            Vector2 startPos = Vector2.zero;
            stagePrevBallPos = startPos;
            stageBallRollRot = Quaternion.identity;
            stageSmoothedTilt = Vector2.zero;
            for (int d = 0; d < stageTrailHistory.Length; d++)
            {
                stageTrailHistory[d] = startPos;
            }
        }

        private void SyncEquippedIndicesToPreview()
        {
            var skins = GeometryMazeCosmetics.MarbleSkins;
            string eqSkin = GeometryMazeCosmetics.EffectiveSkinId;
            previewSkinIndex = 0;
            for (int i = 0; i < skins.Count; i++)
            {
                if (skins[i].id == eqSkin) { previewSkinIndex = i; break; }
            }

            var themes = GeometryMazeCosmetics.BoxThemes;
            string eqTheme = GeometryMazeCosmetics.EffectiveThemeId;
            previewThemeIndex = 0;
            for (int i = 0; i < themes.Count; i++)
            {
                if (themes[i].id == eqTheme) { previewThemeIndex = i; break; }
            }

            var uiThemes = GeometryMazeCosmetics.UiThemes;
            string eqUiTheme = GeometryMazeCosmetics.EffectiveUiThemeId;
            previewUiThemeIndex = 0;
            for (int i = 0; i < uiThemes.Count; i++)
            {
                if (uiThemes[i].id == eqUiTheme) { previewUiThemeIndex = i; break; }
            }

            var trails = GeometryMazeCosmetics.MarbleTrails;
            string eqTrail = GeometryMazeCosmetics.EffectiveTrailId;
            previewTrailIndex = 0;
            for (int i = 0; i < trails.Count; i++)
            {
                if (trails[i].id == eqTrail) { previewTrailIndex = i; break; }
            }

            var stickers = GeometryMazeCosmetics.MilestoneStickers;
            previewStickerIndex = 0;
            int totalStars = GeometryMazeProgress.TotalStarsEarnedQuick;
            if (GeometryMazeCosmetics.TryGetEquippedSticker(totalStars, out StickerBadgeDefinition eqSticker))
            {
                for (int i = 0; i < stickers.Count; i++)
                {
                    if (stickers[i].id == eqSticker.id) { previewStickerIndex = i; break; }
                }
            }
        }

        private static float GetShopSectionContentHeight(int tabIdx)
        {
            if (tabIdx == 0)
            {
                int rows = Mathf.Max(1, Mathf.CeilToInt(GeometryMazeCosmetics.SkinCount / 2f));
                return rows * 224f + 40f;
            }
            if (tabIdx == 1)
            {
                int trRows = Mathf.Max(1, Mathf.CeilToInt(GeometryMazeCosmetics.TrailCount / 2f));
                return trRows * 294f + 36f;
            }
            if (tabIdx == 3)
            {
                int uiRows = Mathf.Max(1, Mathf.CeilToInt(GeometryMazeCosmetics.UiThemeCount / 2f));
                return uiRows * 314f + 36f;
            }
            if (tabIdx == 4)
            {
                int stRows = Mathf.Max(1, Mathf.CeilToInt(GeometryMazeCosmetics.StickerCount / 2f));
                return stRows * 254f + 36f;
            }
            int themeRows = Mathf.Max(1, Mathf.CeilToInt(GeometryMazeCosmetics.ThemeCount / 2f));
            return themeRows * 314f + 36f;
        }

        private static string ResolveThemeSubtitle(BoxThemeDefinition theme, int index)
        {
            if (!string.IsNullOrWhiteSpace(theme.subtitle))
            {
                return theme.subtitle.ToUpperInvariant();
            }
            return index < ThemeSubtitles.Length ? ThemeSubtitles[index] : "CUSTOM BOARD";
        }

        private static void ResolveThemePreviewColors(BoxThemeDefinition theme, out Color trayCol, out Color frameCol, out Color wallCol, out Color deskCol)
        {
            if (theme.id == "classic_camlin")
            {
                trayCol = new Color(0.79f, 0.91f, 0.98f, 1f);
                frameCol = new Color(0.18f, 0.47f, 0.76f, 1f);
                wallCol = new Color(0.95f, 0.98f, 1f, 1f);
                deskCol = theme.deskTint;
                return;
            }
            trayCol = theme.trayTint;
            frameCol = theme.frameTint;
            wallCol = theme.wallTint;
            deskCol = theme.deskTint;
        }

        private static GeometryMazeShopPreviewSprites MergePreviewFallbacks(GeometryMazeShopPreviewSprites src, Sprite cardSprite, Sprite pillSprite, Sprite chromeBallSprite)
        {
            Sprite circle = src.circle != null ? src.circle : GeometryMazeRuntimeSprites.GetCircleSprite();
            if (src.chromeBall == null) src.chromeBall = chromeBallSprite != null ? chromeBallSprite : circle;
            src.circle = circle;
            if (src.graphPaper == null) src.graphPaper = GeometryMazeRuntimeSprites.GetGraphPaperSprite();
            if (src.trayBase == null) src.trayBase = cardSprite != null ? cardSprite : pillSprite;
            if (src.wall == null) src.wall = pillSprite != null ? pillSprite : src.trayBase;
            if (src.protractor == null) src.protractor = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            if (src.goal == null) src.goal = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            if (src.hole == null) src.hole = circle;
            if (src.goldPin == null) src.goldPin = circle;
            return src;
        }

        private static void SetImgSpriteIfNull(Transform root, string childName, Sprite sp, bool sliced)
        {
            if (sp == null || root == null) return;
            Transform tf = root.Find(childName);
            if (tf == null) return;
            Image img = tf.GetComponent<Image>();
            if (img != null && img.sprite == null)
            {
                img.sprite = sp;
                if (sliced) GeometryMazeUIKit.ConfigureSlicedImage(img, sp, img.rectTransform.sizeDelta);
            }
        }

        private static void ConfigureAutoSizeLabel(TMP_Text lbl, float minSize, float maxSize)
        {
            if (lbl == null) return;
            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = minSize;
            lbl.fontSizeMax = maxSize;
        }
    }
}
