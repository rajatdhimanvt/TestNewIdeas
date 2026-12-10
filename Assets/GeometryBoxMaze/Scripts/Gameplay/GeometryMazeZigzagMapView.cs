using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Builds and animates the Spiral-Bound Math Notebook Zigzag Level Journey:
    /// - Driven scalably by GeometryMazeLevelCatalog + GeometryMazeChapterData + GeometryMazeMapConfig SOs
    /// - Uses editable LevelNode, ChapterDivider, and MilestoneGift prefabs so visual edits apply globally
    /// - Pre-baked into GeometryBoxMaze.unity for Edit Mode inspection, and auto-syncs at runtime if SOs change
    /// </summary>
    public class GeometryMazeZigzagMapView : MonoBehaviour
    {
        public struct SpriteBundle
        {
            public Sprite deskWood;
            public Sprite graphPaper;
            public Sprite cyberGraphPaper;
            public Sprite card9Slice;
            public Sprite btn9Slice;
            public Sprite pill9Slice;
            public Sprite circleSoft;
            public Sprite star;
            public Sprite dottedRing;
            public Sprite rulerDock;
            public Sprite setSquare;
            public Sprite chromeBall;
            public Sprite eraser;
            public Sprite magnet;
            public Sprite protractor;
            public Sprite spinWheel;
            public Sprite ruler;
            public Sprite pitShieldIcon;
            public Sprite schoolPencil;
            public Sprite schoolSharpener;
            public Sprite goldPin;
        }

        [Serializable]
        private sealed class NodeVisual
        {
            public int index;
            public GeometryMazeLevelData level;
            public Vector2 position;
            public GeometryMazeLevelNodeItem item;
        }

        [Serializable]
        private sealed class GiftVisual
        {
            public int afterLevel;
            public int requiredClearedCount;
            public int customCoins;
            public int customShields;
            public GeometryMazeMilestoneGiftItem item;
            [NonSerialized] public bool wasReady;
        }

        [Serializable]
        private sealed class ChapterDividerVisual
        {
            public GeometryMazeChapterData chapter;
            public int chapterIndex;
            public string fallbackTitle;
            public Color fallbackAccent;
            public Vector2 position;
            public GeometryMazeChapterDividerItem item;
        }

        [Header("Scalable Campaign & Layout Assets")]
        [SerializeField] private GeometryMazeLevelCatalog catalog;
        [SerializeField] private GeometryMazeMapConfig mapConfig;

        [Header("Pre-Baked Scene References")]
        [SerializeField] private List<NodeVisual> nodes = new List<NodeVisual>();
        [SerializeField] private List<GiftVisual> gifts = new List<GiftVisual>();
        [SerializeField] private List<ChapterDividerVisual> chapterDividers = new List<ChapterDividerVisual>();

        [SerializeField] private GameObject panelRoot;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform scrollViewportRt;
        [SerializeField] private RectTransform scrollContent;
        [SerializeField] private RectTransform chaptersAndStickersRoot;
        [SerializeField] private RectTransform giftsRoot;
        [SerializeField] private RectTransform nodesRoot;
        [SerializeField] private GeometryMazePathGraphic pathGraphic;
        [SerializeField] private TMP_Text starsHeaderText;
        [SerializeField] private TMP_Text coinsHeaderText;
        [SerializeField] private TMP_Text rulerLvlText;
        [SerializeField] private TMP_Text rulerShieldText;
        [SerializeField] private GameObject spinFreeBadge;
        [SerializeField] private Transform miniSpinWheelIcon;
        [SerializeField] private Button headerCoinBtn;
        [SerializeField] private Button headerGuideBtn;
        [SerializeField] private Button headerSettingsBtn;
        [SerializeField] private Button rulerJumpBtn;
        [SerializeField] private Button rulerSpinBtn;
        [SerializeField] private Button rulerShieldBtn;
        [SerializeField] private Button rulerShopBtn;
        [SerializeField] private NodeVisual activeHeroNode;

        [SerializeField] private Button featureDailyBtn;
        [SerializeField] private Button featureEndlessBtn;
        [SerializeField] private Button featureShopBtn;
        [SerializeField] private Button featureShieldBtn;
        [SerializeField] private TMP_Text featureDailyLabel;
        [SerializeField] private TMP_Text featureEndlessLabel;
        [SerializeField] private TMP_Text featureShieldCountLabel;

        [Header("Floating Capsules & Theme Surfaces")]
        [SerializeField] private Image deskFrameBg;
        [SerializeField] private RawImage graphPaperRawBg;
        [SerializeField] private Image graphPaperImageBg;
        [SerializeField] private Image brandCapsuleBg;
        [SerializeField] private TMP_Text brandTitleText;
        [SerializeField] private Image headerStickerBadgeBg;
        [SerializeField] private Image headerStickerBadgeStar;
        [SerializeField] private Image coinsCapsuleBg;
        [SerializeField] private Image guideBtnBg;
        [SerializeField] private Image settingsBtnBg;
        [SerializeField] private Image rulerDockBg;
        [SerializeField] private Image featureShieldBg;

        [SerializeField] private Sprite cachedCircleSoft;
        [SerializeField] private Sprite cachedCard9Slice;
        [SerializeField] private Sprite cachedPill9Slice;
        [SerializeField] private Sprite cachedStarSprite;
        [SerializeField] private Sprite cachedChromeBallSprite;
        [SerializeField] private Sprite cachedEraserSprite;
        [SerializeField] private Sprite cachedSetSquareSprite;
        [SerializeField] private Sprite cachedMagnetSprite;
        [SerializeField] private Sprite cachedProtractorSprite;
        [SerializeField] private Sprite cachedRulerSprite;
        [SerializeField] private Sprite cachedPitShieldIconSprite;
        [SerializeField] private Sprite cachedSchoolPencilSprite;
        [SerializeField] private Sprite cachedSchoolSharpenerSprite;
        [SerializeField] private Sprite cachedGoldPinSprite;
        [SerializeField] private Sprite cachedGraphPaperSprite;
        [SerializeField] private Sprite cachedCyberGraphPaperSprite;
        [SerializeField] private TMP_FontAsset cachedFont;

        private static readonly float[] DefaultZigX = { -160f, 35f, 230f, 35f };

        private readonly List<GeometryMazeLevelCatalog.ChapterSection> sectionBuffer = new List<GeometryMazeLevelCatalog.ChapterSection>(8);
        private readonly List<GeometryMazeLevelData> flatLevelBuffer = new List<GeometryMazeLevelData>(32);

        private GeometryMazeManager manager;
        private SpriteBundle sprites;
        private TMP_FontAsset font;

        private Action onOpenSpinnerCb;
        private Action onOpenShieldsCb;
        private Action onOpenSettingsCb;
        private Action onOpenGuideCb;
        private Action onWatchAdCoinsCb;
        private Action onOpenShopCb;
        private Action onStartDailyCb;
        private Action onStartEndlessCb;

        private int selectedLevelIndex;
        private int lastUnlockedCount = 1;
        private int lastRefreshedStars = -1;
        private int lastRefreshedCoins = -1;
        private int lastRefreshedShields = -1;
        private int lastRefreshedUnlocked = -1;
        private int lastFreeSpinState = -1;
        [NonSerialized] private bool runtimeInitialized;

        public GameObject PanelRoot => panelRoot != null ? panelRoot : gameObject;
        public GeometryMazeLevelCatalog Catalog => catalog;
        public GeometryMazeMapConfig MapConfig => mapConfig;

        public void CopyConfigFrom(GeometryMazeZigzagMapView source)
        {
            if (source == null || source == this) return;
            if (catalog == null) catalog = source.catalog;
            if (mapConfig == null) mapConfig = source.mapConfig;
        }

        public void BuildForEditorScene(
            Transform canvasRoot,
            GeometryMazeManager mgr,
            GeometryMazeLevelCatalog levelCatalog,
            SpriteBundle bundle,
            TMP_FontAsset sharedFont,
            GeometryMazeMapConfig config = null)
        {
            manager = mgr;
            if (levelCatalog != null) catalog = levelCatalog;
            if (config != null) mapConfig = config;
            EnsureConfigLoadedInEditor();

            sprites = EnsureSpriteFallbacks(bundle);
            CacheStyleAssets(sprites, sharedFont);
            font = cachedFont;

            bool attachedOnMapPanel = gameObject.name == "LevelsMapPanel" || (canvasRoot != null && canvasRoot == transform);
            if (attachedOnMapPanel)
            {
                panelRoot = gameObject;
                for (int i = transform.childCount - 1; i >= 0; i--)
                {
                    DestroyImmediate(transform.GetChild(i).gameObject);
                }
            }
            else
            {
                Transform existing = canvasRoot != null ? canvasRoot.Find("LevelsMapPanel") : null;
                if (existing != null)
                {
                    DestroyImmediate(existing.gameObject);
                }
                panelRoot = null;
            }
            ClearRebuiltHierarchyRefs();
            ClearTrackingLists();

            BuildMapHierarchy(attachedOnMapPanel ? transform : canvasRoot);
            RebuildMapItemsAndPreview();
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor helper: rebuilds ONLY the Zigzag path, chapters, stickers, gifts, and level nodes
        /// inside the existing scene from current Catalog, Chapters, MapConfig, and Prefabs.
        /// </summary>
        [ContextMenu("Rebuild Zigzag Map in Scene")]
        public void RebuildMapFromConfigInEditor()
        {
            EnsureConfigLoadedInEditor();
            RestoreCachedSpritesIfNeeded();
            if (panelRoot == null)
            {
                panelRoot = gameObject.name == "LevelsMapPanel"
                    ? gameObject
                    : transform.Find("LevelsMapPanel")?.gameObject;
            }
            if (scrollContent == null && panelRoot != null)
            {
                Transform contentTr = panelRoot.transform.Find("NotebookSheet/ZigzagViewport/ZigzagContent");
                if (contentTr != null) scrollContent = contentTr as RectTransform;
            }
            if (scrollContent == null)
            {
                Debug.LogWarning("[GeometryMazeZigzagMapView] LevelsMapPanel/ZigzagContent not found. Run Tools -> Geometry Box Maze -> 1. Build Scene & All Assets.");
                return;
            }

            ClearDynamicMapItems();
            RebuildMapItemsAndPreview();
            if (Application.isPlaying)
            {
                BindRuntimeCallbacks();
            }
            Canvas.ForceUpdateCanvases();
            UnityEditor.EditorUtility.SetDirty(this);
            if (!Application.isPlaying)
            {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
                UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
                UnityEditor.SceneView.RepaintAll();
            }
        }
#endif

        /// <summary>
        /// Applies MapConfig sizing, PLAY button offset, chapter text size/colors, and path styling
        /// to existing map items without destroying or re-instantiating GameObjects.
        /// </summary>
        public void ApplyMapConfigStyling(bool applyHeroScaleImmediately = false)
        {
            if (pathGraphic != null)
            {
                if (mapConfig != null)
                {
                    pathGraphic.ApplyStyleFromConfig(mapConfig);
                }
                if (GeometryMazeCosmetics.IsCyberUiActive)
                {
                    pathGraphic.SetThemeColors(true, mapConfig);
                }
            }

            for (int i = 0; i < chapterDividers.Count; i++)
            {
                ConfigureChapterDividerVisual(chapterDividers[i]);
            }

            if (mapConfig != null)
            {
                for (int i = 0; i < nodes.Count; i++)
                {
                    if (nodes[i] != null && nodes[i].item != null)
                    {
                        nodes[i].item.ApplyConfigOverrides(mapConfig, applyHeroScaleImmediately);
                    }
                }
            }

            RefreshAllNodes();
            Canvas.ForceUpdateCanvases();
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
                UnityEditor.SceneView.RepaintAll();
            }
#endif
        }

        public void Initialize(
            Transform canvasRoot,
            GeometryMazeManager mgr,
            SpriteBundle bundle,
            TMP_FontAsset sharedFont,
            Action onOpenSpinner,
            Action onOpenShields,
            Action onOpenSettings,
            Action onWatchAdCoins,
            Action<string> onShowToast,
            Action onOpenShop = null,
            Action onStartDaily = null,
            Action onStartEndless = null,
            Action onOpenGuide = null)
        {
            manager = mgr;
            sprites = EnsureSpriteFallbacks(bundle);
            CacheStyleAssets(sprites, sharedFont);
            font = cachedFont;

            onOpenSpinnerCb = onOpenSpinner;
            onOpenShieldsCb = onOpenShields;
            onOpenSettingsCb = onOpenSettings;
            onWatchAdCoinsCb = onWatchAdCoins;
            onOpenShopCb = onOpenShop;
            onStartDailyCb = onStartDaily;
            onStartEndlessCb = onStartEndless;
            onOpenGuideCb = onOpenGuide;

            if (runtimeInitialized) return;
            runtimeInitialized = true;

            if (panelRoot == null)
            {
                if (gameObject.name == "LevelsMapPanel") panelRoot = gameObject;
                else if (canvasRoot != null)
                {
                    Transform existing = canvasRoot.Find("LevelsMapPanel");
                    if (existing != null) panelRoot = existing.gameObject;
                }
            }

            if (panelRoot == null || panelRoot.transform.Find("NotebookSheet") == null)
            {
                BuildMapHierarchy(gameObject.name == "LevelsMapPanel" ? transform : canvasRoot);
            }
            else
            {
                Transform staticBg = panelRoot.transform.Find("NotebookStaticBgCanvas");
                Transform bgClip = staticBg != null ? staticBg.Find("NotebookBgClip") : null;
                if (bgClip != null) EnsureNotebookMarginLinesAndStationery(staticBg, bgClip);

                Transform nb = panelRoot.transform.Find("NotebookSheet");
                if (nb != null)
                {
                    EnsureModeFeatureBar(nb);
                    Transform hdr = nb.Find("TopNotebookHeader");
                    if (hdr != null) EnsureHeaderGuideButton(hdr);
                    UpgradeRulerDockLayout(nb);
                }
            }

            ApplySafeAreaPadding();
            EnsureScrollHitCatchers();
            BindRuntimeCallbacks();
            ApplyEquippedMapThemeStyling();

            if (Application.isPlaying && spinFreeBadge != null)
            {
                spinFreeBadge.transform.DOKill();
                spinFreeBadge.transform.localScale = Vector3.one;
                spinFreeBadge.transform.DOScale(1.09f, 0.65f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(spinFreeBadge);
            }

            GeometryMazeProgress.OnProgressChanged -= RefreshStatsLabels;
            GeometryMazeProgress.OnProgressChanged += RefreshStatsLabels;
            GeometryMazeCosmetics.OnCosmeticsChanged -= ApplyEquippedMapThemeStyling;
            GeometryMazeCosmetics.OnCosmeticsChanged += ApplyEquippedMapThemeStyling;
        }

        public void ShowAndRefresh(GeometryMazeLevelCatalog levelCatalog, int unlockedCount, bool autoFocusUnlocked = true)
        {
            ApplySafeAreaPadding();
            EnsureScrollHitCatchers();
            ApplyEquippedMapThemeStyling();
            if (levelCatalog != null && !DoesBakedMapMatchCatalog(levelCatalog))
            {
                catalog = levelCatalog;
                ClearDynamicMapItems();
                EnsureNodesBuilt();
                BindRuntimeCallbacks();
            }
            else if (levelCatalog != null)
            {
                catalog = levelCatalog;
                EnsureNodesBuilt();
            }

            lastUnlockedCount = Mathf.Max(1, unlockedCount);
            if (catalog != null && catalog.LevelCount > 0)
            {
                if (autoFocusUnlocked || selectedLevelIndex >= lastUnlockedCount)
                {
                    selectedLevelIndex = Mathf.Clamp(lastUnlockedCount - 1, 0, catalog.LevelCount - 1);
                }
                ApplyMapConfigStyling();
                if (autoFocusUnlocked)
                {
                    ScrollToNode(selectedLevelIndex, instant: true);
                }
            }
            RefreshStatsLabels();
        }

        public void RefreshStatsLabels()
        {
            int totalStars = GeometryMazeProgress.GetTotalStarsEarned(catalog);
            if (totalStars != lastRefreshedStars && starsHeaderText != null)
            {
                lastRefreshedStars = totalStars;
                int maxStars = Mathf.Max(1, catalog != null ? catalog.LevelCount : 15) * 3;
                starsHeaderText.text = $"{totalStars} / {maxStars}";
            }
            RefreshHeaderStickerEmblem(totalStars);

            int coins = GeometryMazeProgress.Coins;
            if (coins != lastRefreshedCoins && coinsHeaderText != null)
            {
                lastRefreshedCoins = coins;
                coinsHeaderText.text = $"{coins:N0}";
            }

            int shields = GeometryMazeProgress.Shields;
            if (shields != lastRefreshedShields)
            {
                lastRefreshedShields = shields;
                if (featureShieldCountLabel != null) featureShieldCountLabel.text = $"SHIELD ({shields})";
                if (rulerShieldText != null) rulerShieldText.text = $"SHIELD ({shields})";
            }

            if (lastUnlockedCount != lastRefreshedUnlocked && rulerLvlText != null)
            {
                lastRefreshedUnlocked = lastUnlockedCount;
                int totalLvls = catalog != null ? catalog.LevelCount : 15;
                rulerLvlText.text = $"LVL {lastUnlockedCount}/{totalLvls}";
            }

            int freeState = GeometryMazeProgress.CanFreeSpin() ? 1 : 0;
            if (freeState != lastFreeSpinState && spinFreeBadge != null)
            {
                lastFreeSpinState = freeState;
                spinFreeBadge.SetActive(freeState == 1);
            }

            if (featureDailyLabel != null)
            {
                bool dailyDone = GeometryMazeProgress.IsDailyCompletedToday();
                int dStreak = GeometryMazeProgress.DailyStreak;
                float bestSec = GeometryMazeProgress.GetTodayDailyBestTime();
                GeometryMazeProgress.DailyMedalRank medal = GeometryMazeProgress.GetTodayDailySavedRank();
                if (dailyDone && bestSec > 0.01f)
                {
                    string medalTag = medal != GeometryMazeProgress.DailyMedalRank.None
                        ? $"{GeometryMazeProgress.GetDailyRankLabel(medal)} "
                        : string.Empty;
                    featureDailyLabel.text = $"{medalTag}{bestSec:0.0}s ({dStreak}d)";
                }
                else
                {
                    featureDailyLabel.text = dailyDone ? $"DAILY ({dStreak}d)" : "DAILY • +150";
                }
            }
            if (featureEndlessLabel != null)
            {
                featureEndlessLabel.text = $"ENDLESS • BEST {GeometryMazeProgress.BestEndlessStreak}";
            }
        }

        private void RebuildMapItemsAndPreview()
        {
            if (catalog != null && catalog.LevelCount > 0)
            {
                EnsureNodesBuilt();
                selectedLevelIndex = 0;
                lastUnlockedCount = 1;
                ApplyMapConfigStyling();
                if (scrollContent != null) scrollContent.anchoredPosition = Vector2.zero;
            }
            if (starsHeaderText != null)
            {
                int maxStars = Mathf.Max(1, catalog != null ? catalog.LevelCount : 15) * 3;
                starsHeaderText.text = $"0 / {maxStars}";
            }
            if (coinsHeaderText != null) coinsHeaderText.text = "5,000";
            if (featureShieldCountLabel != null) featureShieldCountLabel.text = "SHIELD (1)";
            if (rulerShieldText != null) rulerShieldText.text = "SHIELD (1)";
            if (rulerLvlText != null)
            {
                int totalLvls = catalog != null ? catalog.LevelCount : 20;
                rulerLvlText.text = $"LVL 1/{totalLvls}";
            }
        }

        private void EnsureConfigLoadedInEditor()
        {
#if UNITY_EDITOR
            if (catalog == null)
            {
                catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<GeometryMazeLevelCatalog>("Assets/GeometryBoxMaze/Data/GeometryMazeLevelCatalog.asset");
            }
            if (mapConfig == null)
            {
                mapConfig = UnityEditor.AssetDatabase.LoadAssetAtPath<GeometryMazeMapConfig>("Assets/GeometryBoxMaze/Data/GeometryMazeMapConfig.asset");
            }
#endif
        }

        private void CacheStyleAssets(SpriteBundle b, TMP_FontAsset sharedFont)
        {
            if (b.circleSoft != null) cachedCircleSoft = b.circleSoft;
            if (b.card9Slice != null) cachedCard9Slice = b.card9Slice;
            if (b.pill9Slice != null) cachedPill9Slice = b.pill9Slice;
            if (b.star != null) cachedStarSprite = b.star;
            if (b.chromeBall != null) cachedChromeBallSprite = b.chromeBall;
            if (b.eraser != null) cachedEraserSprite = b.eraser;
            if (b.setSquare != null) cachedSetSquareSprite = b.setSquare;
            if (b.magnet != null) cachedMagnetSprite = b.magnet;
            if (b.protractor != null) cachedProtractorSprite = b.protractor;
            if (b.ruler != null) cachedRulerSprite = b.ruler;
            if (b.pitShieldIcon != null) cachedPitShieldIconSprite = b.pitShieldIcon;
            if (b.schoolPencil != null) cachedSchoolPencilSprite = b.schoolPencil;
            if (b.schoolSharpener != null) cachedSchoolSharpenerSprite = b.schoolSharpener;
            if (b.goldPin != null) cachedGoldPinSprite = b.goldPin;
            if (b.graphPaper != null) cachedGraphPaperSprite = b.graphPaper;
            if (b.cyberGraphPaper != null) cachedCyberGraphPaperSprite = b.cyberGraphPaper;
            if (sharedFont != null) cachedFont = sharedFont;
            if (cachedFont == null) cachedFont = TMP_Settings.defaultFontAsset;
        }

        private void RestoreCachedSpritesIfNeeded()
        {
            sprites.circleSoft = sprites.circleSoft != null ? sprites.circleSoft : cachedCircleSoft;
            sprites.card9Slice = sprites.card9Slice != null ? sprites.card9Slice : cachedCard9Slice;
            sprites.pill9Slice = sprites.pill9Slice != null ? sprites.pill9Slice : cachedPill9Slice;
            sprites.star = sprites.star != null ? sprites.star : cachedStarSprite;
            sprites.chromeBall = sprites.chromeBall != null ? sprites.chromeBall : cachedChromeBallSprite;
            sprites.eraser = sprites.eraser != null ? sprites.eraser : cachedEraserSprite;
            sprites.setSquare = sprites.setSquare != null ? sprites.setSquare : cachedSetSquareSprite;
            sprites.magnet = sprites.magnet != null ? sprites.magnet : cachedMagnetSprite;
            sprites.protractor = sprites.protractor != null ? sprites.protractor : cachedProtractorSprite;
            sprites.ruler = sprites.ruler != null ? sprites.ruler : cachedRulerSprite;
            sprites.pitShieldIcon = sprites.pitShieldIcon != null ? sprites.pitShieldIcon : cachedPitShieldIconSprite;
            sprites.schoolPencil = sprites.schoolPencil != null ? sprites.schoolPencil : cachedSchoolPencilSprite;
            sprites.schoolSharpener = sprites.schoolSharpener != null ? sprites.schoolSharpener : cachedSchoolSharpenerSprite;
            sprites.goldPin = sprites.goldPin != null ? sprites.goldPin : cachedGoldPinSprite;
            sprites.graphPaper = sprites.graphPaper != null ? sprites.graphPaper : cachedGraphPaperSprite;
            sprites.cyberGraphPaper = sprites.cyberGraphPaper != null ? sprites.cyberGraphPaper : cachedCyberGraphPaperSprite;
            sprites = EnsureSpriteFallbacks(sprites);
            font = font != null ? font : (cachedFont != null ? cachedFont : TMP_Settings.defaultFontAsset);
        }

        private void BuildMapHierarchy(Transform canvasRoot)
        {
            if (gameObject.name == "LevelsMapPanel")
            {
                panelRoot = gameObject;
                RectTransform rootRt = GeometryMazeUIKit.GetOrAddComponent<RectTransform>(panelRoot);
                GeometryMazeUIKit.StretchRect(rootRt, 0f, 0f, 0f, 0f);
                for (int i = panelRoot.transform.childCount - 1; i >= 0; i--)
                {
                    GeometryMazeUIKit.DestroyObjectCompat(panelRoot.transform.GetChild(i).gameObject);
                }
            }
            else
            {
                panelRoot = canvasRoot != null && canvasRoot.name == "LevelsMapPanel"
                    ? canvasRoot.gameObject
                    : GeometryMazeUIKit.CreateFullScreenPanel(canvasRoot, "LevelsMapPanel");
            }

            // 1. Static Background Sub-Canvas (builds mesh ONCE, zero per-frame rebuilds!)
            GameObject staticBgCanvas = GeometryMazeUIKit.CreateFullScreenPanel(panelRoot.transform, "NotebookStaticBgCanvas");
            GeometryMazeUIKit.EnsureSubCanvas(staticBgCanvas, needsRaycaster: false);

            deskFrameBg = GeometryMazeUIKit.CreateImage(staticBgCanvas.transform, "DeskFrameBg", Vector2.zero, Vector2.zero, sprites.deskWood, new Color(0.92f, 0.88f, 0.85f, 1f), false, raycastTarget: false);
            StretchWithPadding(deskFrameBg.rectTransform, 0f, 0f, 0f, 0f);

            GameObject notebookShadow = GeometryMazeUIKit.CreateCard(staticBgCanvas.transform, "NotebookShadow", new Vector2(8f, -10f), Vector2.zero, sprites.card9Slice, new Color(0f, 0f, 0f, 0.35f), raycastTarget: false);
            StretchWithPadding(notebookShadow.GetComponent<RectTransform>(), 18f, 16f, 18f, 14f);

            GameObject notebookBgClip = GeometryMazeUIKit.CreateFullScreenPanel(staticBgCanvas.transform, "NotebookBgClip");
            RectTransform nbBgRt = notebookBgClip.GetComponent<RectTransform>();
            StretchWithPadding(nbBgRt, 18f, 16f, 18f, 14f);
            notebookBgClip.AddComponent<RectMask2D>();

            BuildGraphPaperBackground(notebookBgClip.transform);
            BuildSpiralBindingRings(notebookBgClip.transform);
            EnsureNotebookMarginLinesAndStationery(staticBgCanvas.transform, notebookBgClip.transform);

            // 2. Interactive & Scrolling Notebook Layers
            GameObject notebookObj = GeometryMazeUIKit.CreateFullScreenPanel(panelRoot.transform, "NotebookSheet");
            RectTransform nbRt = notebookObj.GetComponent<RectTransform>();
            StretchWithPadding(nbRt, 22f, 20f, 22f, 16f);

            BuildScrollArea(notebookObj.transform);
            BuildTopHeader(notebookObj.transform);
            EnsureModeFeatureBar(notebookObj.transform);
            BuildBottomRulerDock(notebookObj.transform);
        }

        private void EnsureNotebookMarginLinesAndStationery(Transform staticBgCanvas, Transform notebookBgClip)
        {
            if (notebookBgClip == null) return;

            Transform oldRed = notebookBgClip.Find("RedMarginLine");
            bool alreadyUpgraded = notebookBgClip.Find("TopRedMarginLine1") != null
                                   && notebookBgClip.Find("NotebookMarginStationery") != null;
            if (alreadyUpgraded) return;

            if (oldRed != null) GeometryMazeUIKit.DestroyObjectCompat(oldRed.gameObject);
            Transform oldRed2 = notebookBgClip.Find("RedMarginLine2");
            if (oldRed2 != null) GeometryMazeUIKit.DestroyObjectCompat(oldRed2.gameObject);
            Transform oldStat = notebookBgClip.Find("NotebookMarginStationery");
            if (oldStat != null) GeometryMazeUIKit.DestroyObjectCompat(oldStat.gameObject);
            Transform oldWash = notebookBgClip.Find("TopMarginTintWash");
            if (oldWash != null) GeometryMazeUIKit.DestroyObjectCompat(oldWash.gameObject);

            Sprite circleSpr = sprites.circleSoft != null
                ? sprites.circleSoft
                : (cachedCircleSoft != null ? cachedCircleSoft : GeometryMazeRuntimeSprites.GetCircleSprite());
            Sprite eraserSpr = sprites.eraser != null ? sprites.eraser : cachedEraserSprite;
            Sprite rulerSpr = sprites.ruler != null
                ? sprites.ruler
                : (cachedRulerSprite != null ? cachedRulerSprite : (sprites.rulerDock != null ? sprites.rulerDock : GeometryMazeRuntimeSprites.GetRulerDockSprite()));
            Sprite setSqSpr = sprites.setSquare != null
                ? sprites.setSquare
                : (cachedSetSquareSprite != null ? cachedSetSquareSprite : GeometryMazeRuntimeSprites.GetSetSquareSprite());
            Sprite protSpr = sprites.protractor != null ? sprites.protractor : cachedProtractorSprite;
            Sprite pencilSpr = sprites.schoolPencil != null
                ? sprites.schoolPencil
                : (cachedSchoolPencilSprite != null ? cachedSchoolPencilSprite : GeometryMazeRuntimeSprites.GetSchoolPencilSprite());
            Sprite sharpSpr = sprites.schoolSharpener != null
                ? sprites.schoolSharpener
                : (cachedSchoolSharpenerSprite != null ? cachedSchoolSharpenerSprite : GeometryMazeRuntimeSprites.GetSchoolSharpenerSprite());
            Sprite pinSpr = sprites.goldPin != null ? sprites.goldPin : cachedGoldPinSprite;

            // Background Geometry Box stationery layer inside notebook margins (non-blocking & keeps center path clean)
            GameObject stationeryLayer = GeometryMazeUIKit.CreateFullScreenPanel(notebookBgClip, "NotebookMarginStationery");
            Transform gpTr = notebookBgClip.Find("GraphPaperBg");
            if (gpTr != null) stationeryLayer.transform.SetSiblingIndex(gpTr.GetSiblingIndex() + 1);

            if (protSpr != null)
            {
                Image prot = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgProtractorProp", Vector2.zero, new Vector2(320f, 320f), protSpr, new Color(0.18f, 0.44f, 0.78f, 0.22f), true, raycastTarget: false);
                prot.rectTransform.anchorMin = new Vector2(1f, 1f);
                prot.rectTransform.anchorMax = new Vector2(1f, 1f);
                prot.rectTransform.anchoredPosition = new Vector2(-175f, -430f);
                prot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            }

            if (setSqSpr != null)
            {
                Image sq = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgSetSquareProp", Vector2.zero, new Vector2(210f, 210f), setSqSpr, new Color(0.88f, 0.96f, 1f, 0.36f), true, raycastTarget: false);
                sq.rectTransform.anchorMin = new Vector2(0f, 0f);
                sq.rectTransform.anchorMax = new Vector2(0f, 0f);
                sq.rectTransform.anchoredPosition = new Vector2(114f, 255f);
                sq.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            }

            if (rulerSpr != null)
            {
                Image rSh = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgScaleShadow", Vector2.zero, new Vector2(680f, 68f), rulerSpr, new Color(0.05f, 0.08f, 0.14f, 0.14f), false, raycastTarget: false);
                rSh.rectTransform.anchorMin = new Vector2(1f, 0.5f);
                rSh.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                rSh.rectTransform.anchoredPosition = new Vector2(-18f, -40f);
                rSh.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 88f);

                Image rImg = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgScaleProp", Vector2.zero, new Vector2(680f, 66f), rulerSpr, new Color(1f, 0.96f, 0.86f, 0.68f), false, raycastTarget: false);
                rImg.rectTransform.anchorMin = new Vector2(1f, 0.5f);
                rImg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                rImg.rectTransform.anchoredPosition = new Vector2(-24f, -32f);
                rImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 88f);
            }

            if (eraserSpr != null)
            {
                Image erSh = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgEraserShadow", Vector2.zero, new Vector2(148f, 78f), eraserSpr, new Color(0.04f, 0.06f, 0.10f, 0.22f), true, raycastTarget: false);
                erSh.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                erSh.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                erSh.rectTransform.anchoredPosition = new Vector2(64f, -218f);
                erSh.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);

                Image er = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgEraserProp", Vector2.zero, new Vector2(144f, 76f), eraserSpr, new Color(1f, 1f, 1f, 0.90f), true, raycastTarget: false);
                er.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                er.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                er.rectTransform.anchoredPosition = new Vector2(58f, -210f);
                er.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);
            }

            if (pencilSpr != null)
            {
                Image pSh = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgPencilShadow", Vector2.zero, new Vector2(340f, 56f), pencilSpr, new Color(0.04f, 0.06f, 0.10f, 0.20f), true, raycastTarget: false);
                pSh.rectTransform.anchorMin = new Vector2(1f, 0f);
                pSh.rectTransform.anchorMax = new Vector2(1f, 0f);
                pSh.rectTransform.anchoredPosition = new Vector2(-56f, 336f);
                pSh.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 74f);

                Image pImg = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgPencilProp", Vector2.zero, new Vector2(340f, 54f), pencilSpr, new Color(1f, 1f, 1f, 0.92f), true, raycastTarget: false);
                pImg.rectTransform.anchorMin = new Vector2(1f, 0f);
                pImg.rectTransform.anchorMax = new Vector2(1f, 0f);
                pImg.rectTransform.anchoredPosition = new Vector2(-62f, 344f);
                pImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 74f);
            }

            if (sharpSpr != null)
            {
                Image sSh = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgSharpenerShadow", Vector2.zero, new Vector2(98f, 66f), sharpSpr, new Color(0.04f, 0.06f, 0.10f, 0.20f), true, raycastTarget: false);
                sSh.rectTransform.anchorMin = new Vector2(0f, 1f);
                sSh.rectTransform.anchorMax = new Vector2(0f, 1f);
                sSh.rectTransform.anchoredPosition = new Vector2(64f, -322f);
                sSh.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);

                Image sImg = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgSharpenerProp", Vector2.zero, new Vector2(96f, 64f), sharpSpr, new Color(1f, 1f, 1f, 0.90f), true, raycastTarget: false);
                sImg.rectTransform.anchorMin = new Vector2(0f, 1f);
                sImg.rectTransform.anchorMax = new Vector2(0f, 1f);
                sImg.rectTransform.anchoredPosition = new Vector2(58f, -314f);
                sImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            }

            if (pinSpr != null)
            {
                Image gPin = GeometryMazeUIKit.CreateImage(stationeryLayer.transform, "BgGoldPinProp", Vector2.zero, new Vector2(36f, 36f), pinSpr, new Color(1f, 1f, 1f, 0.78f), true, raycastTarget: false);
                gPin.rectTransform.anchorMin = new Vector2(1f, 1f);
                gPin.rectTransform.anchorMax = new Vector2(1f, 1f);
                gPin.rectTransform.anchoredPosition = new Vector2(-46f, -220f);
            }

            // Classic Top Notebook Margin Wash + Authentic Double Red Notebook Margin Rules (Top + Left)
            Image topWash = GeometryMazeUIKit.CreateImage(notebookBgClip, "TopMarginTintWash", Vector2.zero, Vector2.zero, null, new Color(0.99f, 0.96f, 0.88f, 0.28f), false, raycastTarget: false);
            topWash.rectTransform.anchorMin = new Vector2(0f, 1f);
            topWash.rectTransform.anchorMax = new Vector2(1f, 1f);
            topWash.rectTransform.pivot = new Vector2(0.5f, 1f);
            topWash.rectTransform.offsetMin = new Vector2(0f, -180f);
            topWash.rectTransform.offsetMax = new Vector2(0f, 0f);

            Color notebookRed = new Color(0.88f, 0.28f, 0.34f, 0.44f);
            Image marginLeft1 = GeometryMazeUIKit.CreateImage(notebookBgClip, "RedMarginLine", Vector2.zero, Vector2.zero, null, notebookRed, false, raycastTarget: false);
            marginLeft1.rectTransform.anchorMin = new Vector2(0f, 0f);
            marginLeft1.rectTransform.anchorMax = new Vector2(0f, 1f);
            marginLeft1.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            marginLeft1.rectTransform.offsetMin = new Vector2(86f, 0f);
            marginLeft1.rectTransform.offsetMax = new Vector2(89f, 0f);

            Image marginLeft2 = GeometryMazeUIKit.CreateImage(notebookBgClip, "RedMarginLine2", Vector2.zero, Vector2.zero, null, new Color(notebookRed.r, notebookRed.g, notebookRed.b, 0.32f), false, raycastTarget: false);
            marginLeft2.rectTransform.anchorMin = new Vector2(0f, 0f);
            marginLeft2.rectTransform.anchorMax = new Vector2(0f, 1f);
            marginLeft2.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            marginLeft2.rectTransform.offsetMin = new Vector2(92f, 0f);
            marginLeft2.rectTransform.offsetMax = new Vector2(94.5f, 0f);

            Image topRed1 = GeometryMazeUIKit.CreateImage(notebookBgClip, "TopRedMarginLine1", Vector2.zero, Vector2.zero, null, new Color(notebookRed.r, notebookRed.g, notebookRed.b, 0.50f), false, raycastTarget: false);
            topRed1.rectTransform.anchorMin = new Vector2(0f, 1f);
            topRed1.rectTransform.anchorMax = new Vector2(1f, 1f);
            topRed1.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            topRed1.rectTransform.offsetMin = new Vector2(0f, -181f);
            topRed1.rectTransform.offsetMax = new Vector2(0f, -178f);

            Image topRed2 = GeometryMazeUIKit.CreateImage(notebookBgClip, "TopRedMarginLine2", Vector2.zero, Vector2.zero, null, new Color(notebookRed.r, notebookRed.g, notebookRed.b, 0.34f), false, raycastTarget: false);
            topRed2.rectTransform.anchorMin = new Vector2(0f, 1f);
            topRed2.rectTransform.anchorMax = new Vector2(1f, 1f);
            topRed2.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            topRed2.rectTransform.offsetMin = new Vector2(0f, -187f);
            topRed2.rectTransform.offsetMax = new Vector2(0f, -184.5f);

            // Punched paper holes aligned underneath each spiral binding wire ring
            for (int i = 0; i < 20; i++)
            {
                float y = -120f - i * 120f;
                Image hole = GeometryMazeUIKit.CreateImage(notebookBgClip, $"SpiralHole_{i}", new Vector2(44f, y), new Vector2(18f, 18f), circleSpr, new Color(0.16f, 0.14f, 0.12f, 0.52f), false, raycastTarget: false);
                hole.rectTransform.anchorMin = new Vector2(0f, 1f);
                hole.rectTransform.anchorMax = new Vector2(0f, 1f);
                hole.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                hole.rectTransform.anchoredPosition = new Vector2(44f, y);
                Transform spRing = notebookBgClip.Find($"SpiralRing_{i}");
                if (spRing != null)
                {
                    hole.transform.SetSiblingIndex(Mathf.Max(0, spRing.GetSiblingIndex()));
                }
            }

            if (notebookBgClip.Find("SpiralRing_0") != null)
            {
                for (int i = 0; i < 20; i++)
                {
                    Transform sp = notebookBgClip.Find($"SpiralRing_{i}");
                    if (sp != null) sp.SetAsLastSibling();
                }
            }

            // Ensure wider wood reveal on shadow/clip for visible wooden desk margin
            Transform shadowTr = staticBgCanvas != null ? staticBgCanvas.Find("NotebookShadow") : null;
            if (shadowTr is RectTransform sRt) StretchWithPadding(sRt, 22f, 20f, 22f, 16f);
            if (notebookBgClip.transform is RectTransform nbClipRt) StretchWithPadding(nbClipRt, 22f, 20f, 22f, 16f);
        }

        private void EnsureModeFeatureBar(Transform notebookParent)
        {
            if (notebookParent == null) return;
            Sprite pill = sprites.pill9Slice != null ? sprites.pill9Slice : cachedPill9Slice;
            Sprite shieldSpr = sprites.pitShieldIcon != null
                ? sprites.pitShieldIcon
                : (cachedPitShieldIconSprite != null ? cachedPitShieldIconSprite : GeometryMazeRuntimeSprites.GetPitShieldIconSprite());
            TMP_FontAsset fnt = font != null ? font : cachedFont;

            Transform existingBar = notebookParent.Find("ModeFeatureBar");
            bool hasNewShieldBar = existingBar != null && existingBar.Find("ShieldHeaderBtn") != null;
            if (hasNewShieldBar)
            {
                RectTransform rt = existingBar as RectTransform;
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(0f, -104f);
                    rt.sizeDelta = new Vector2(0f, 70f);
                }
                Image barBg = existingBar.GetComponent<Image>();
                if (barBg != null) { barBg.enabled = false; barBg.raycastTarget = false; }

                featureDailyBtn = existingBar.Find("DailyBtn")?.GetComponent<Button>();
                featureEndlessBtn = existingBar.Find("EndlessBtn")?.GetComponent<Button>();
                featureShieldBtn = existingBar.Find("ShieldHeaderBtn")?.GetComponent<Button>();
                featureShopBtn = null;
                featureDailyLabel = featureDailyBtn != null ? featureDailyBtn.GetComponentInChildren<TMP_Text>(true) : null;
                featureEndlessLabel = featureEndlessBtn != null ? featureEndlessBtn.GetComponentInChildren<TMP_Text>(true) : null;
                if (featureShieldBtn != null)
                {
                    featureShieldBg = featureShieldBtn.GetComponent<Image>();
                    featureShieldCountLabel = featureShieldBtn.transform.Find("CountLabel")?.GetComponent<TMP_Text>();
                }
            }
            else
            {
                if (existingBar != null)
                {
                    GeometryMazeUIKit.DestroyObjectCompat(existingBar.gameObject);
                }

                GameObject bar = GeometryMazeUIKit.CreateFullScreenPanel(notebookParent, "ModeFeatureBar");
                GeometryMazeUIKit.EnsureSubCanvas(bar, needsRaycaster: true);
                RectTransform rt = bar.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -104f);
                rt.sizeDelta = new Vector2(0f, 70f);

                featureDailyBtn = GeometryMazeUIKit.CreateButton(bar.transform, "DailyBtn", "DAILY • +150", new Vector2(-346f, 0f), new Vector2(284f, 62f), pill, GeometryMazeUIKit.EmeraldPlay, Color.white, 21f, fnt, out featureDailyLabel);
                featureEndlessBtn = GeometryMazeUIKit.CreateButton(bar.transform, "EndlessBtn", "ENDLESS • BEST 0", new Vector2(-36f, 0f), new Vector2(292f, 62f), pill, GeometryMazeUIKit.SkyAccent, Color.white, 21f, fnt, out featureEndlessLabel);
                featureShopBtn = null;

                // Dedicated Upper Floating Pit-Hole Revive Shield Capsule (clarifies Pit-Hole rescue purpose)
                GameObject shShadow = GeometryMazeUIKit.CreateCard(bar.transform, "ShieldCapsuleShadow", new Vector2(304f, -4f), new Vector2(342f, 66f), pill, new Color(0.04f, 0.08f, 0.16f, 0.18f), raycastTarget: false);
                GeometryMazeUIKit.ConfigureSlicedImage(shShadow.GetComponent<Image>(), pill, new Vector2(342f, 66f));

                featureShieldBtn = GeometryMazeUIKit.CreateButton(bar.transform, "ShieldHeaderBtn", "", new Vector2(302f, 0f), new Vector2(342f, 66f), pill, new Color(0.08f, 0.24f, 0.44f, 0.96f), Color.white, 20f, fnt, out _);
                featureShieldBg = featureShieldBtn.GetComponent<Image>();
                GeometryMazeUIKit.ConfigureSlicedImage(featureShieldBg, pill, new Vector2(342f, 66f));

                GeometryMazeUIKit.CreateImage(featureShieldBtn.transform, "PitShieldIcon", new Vector2(-132f, 0f), new Vector2(48f, 48f), shieldSpr, Color.white, true, raycastTarget: false);
                GeometryMazeUIKit.CreateText(featureShieldBtn.transform, "PurposeTag", "PIT-HOLE REVIVE", new Vector2(4f, 15f), new Vector2(210f, 22f), 14f, new Color(0.42f, 0.94f, 1f, 1f), TextAlignmentOptions.Left, fnt);
                featureShieldCountLabel = GeometryMazeUIKit.CreateText(featureShieldBtn.transform, "CountLabel", "SHIELD (1)", new Vector2(4f, -11f), new Vector2(210f, 32f), 22f, Color.white, TextAlignmentOptions.Left, fnt);

                GameObject plusTag = GeometryMazeUIKit.CreateCard(featureShieldBtn.transform, "PlusTag", new Vector2(134f, 0f), new Vector2(44f, 44f), pill, GeometryMazeUIKit.EmeraldPlay, raycastTarget: false);
                GeometryMazeUIKit.ConfigureSlicedImage(plusTag.GetComponent<Image>(), pill, new Vector2(44f, 44f));
                GeometryMazeUIKit.CreateText(plusTag.transform, "Plus", "+", Vector2.zero, new Vector2(40f, 40f), 28f, Color.white, TextAlignmentOptions.Center, fnt);
            }

            if (scrollViewportRt == null)
            {
                scrollViewportRt = notebookParent.Find("ZigzagViewport") as RectTransform;
            }
            if (scrollViewportRt != null)
            {
                scrollViewportRt.offsetMax = new Vector2(0f, -174f);
            }
        }

        private void UpgradeRulerDockLayout(Transform notebookParent)
        {
            if (notebookParent == null) return;
            Transform dock = notebookParent.Find("SchoolRulerDock");
            if (dock == null || dock.Find("RulerShopBtn") == null)
            {
                if (dock != null) GeometryMazeUIKit.DestroyObjectCompat(dock.gameObject);
                BuildBottomRulerDock(notebookParent);
                dock = notebookParent.Find("SchoolRulerDock");
            }
            if (dock is RectTransform dockRt)
            {
                dockRt.sizeDelta = new Vector2(0f, 168f);
            }
            if (scrollViewportRt == null)
            {
                scrollViewportRt = notebookParent.Find("ZigzagViewport") as RectTransform;
            }
            if (scrollViewportRt != null)
            {
                scrollViewportRt.offsetMin = new Vector2(0f, 168f);
            }

            Vector2 btnSize = new Vector2(298f, 120f);
            Sprite btnSpr = sprites.btn9Slice != null ? sprites.btn9Slice : cachedCard9Slice;
            if (rulerJumpBtn != null)
            {
                RectTransform jRt = rulerJumpBtn.GetComponent<RectTransform>();
                if (jRt != null) { jRt.anchoredPosition = new Vector2(-324f, -8f); jRt.sizeDelta = btnSize; }
                Image jImg = rulerJumpBtn.GetComponent<Image>();
                if (jImg != null && btnSpr != null) GeometryMazeUIKit.ConfigureSlicedImage(jImg, btnSpr, btnSize);
                TMP_Text icon = rulerJumpBtn.transform.Find("Icon")?.GetComponent<TMP_Text>();
                if (icon != null) { icon.fontSize = 24f; icon.rectTransform.anchoredPosition = new Vector2(0f, 22f); }
                if (rulerLvlText != null) { rulerLvlText.fontSize = 30f; rulerLvlText.rectTransform.anchoredPosition = new Vector2(0f, -20f); rulerLvlText.rectTransform.sizeDelta = new Vector2(268f, 42f); }
            }
            if (rulerSpinBtn != null)
            {
                RectTransform sRt = rulerSpinBtn.GetComponent<RectTransform>();
                if (sRt != null) { sRt.anchoredPosition = new Vector2(0f, -8f); sRt.sizeDelta = btnSize; }
                Image sImg = rulerSpinBtn.GetComponent<Image>();
                if (sImg != null && btnSpr != null) GeometryMazeUIKit.ConfigureSlicedImage(sImg, btnSpr, btnSize);
                TMP_Text lbl = rulerSpinBtn.transform.Find("Label")?.GetComponent<TMP_Text>();
                if (lbl != null) { lbl.fontSize = 28f; lbl.rectTransform.anchoredPosition = new Vector2(0f, -31f); }
                if (miniSpinWheelIcon is RectTransform wRt) { wRt.anchoredPosition = new Vector2(0f, 19f); wRt.sizeDelta = new Vector2(60f, 60f); }
                if (spinFreeBadge != null && spinFreeBadge.transform is RectTransform fRt)
                {
                    fRt.anchoredPosition = new Vector2(92f, 48f);
                    fRt.sizeDelta = new Vector2(94f, 36f);
                    TMP_Text fTxt = spinFreeBadge.GetComponentInChildren<TMP_Text>(true);
                    if (fTxt != null) fTxt.fontSize = 20f;
                }
            }
            if (rulerShopBtn != null)
            {
                RectTransform shRt = rulerShopBtn.GetComponent<RectTransform>();
                if (shRt != null) { shRt.anchoredPosition = new Vector2(324f, -8f); shRt.sizeDelta = btnSize; }
                Image shImg = rulerShopBtn.GetComponent<Image>();
                if (shImg != null && btnSpr != null) GeometryMazeUIKit.ConfigureSlicedImage(shImg, btnSpr, btnSize);
            }
        }

        private void BuildGraphPaperBackground(Transform parent)
        {
            if (sprites.graphPaper != null && !sprites.graphPaper.packed && sprites.graphPaper.texture != null && sprites.graphPaper.texture.wrapMode == TextureWrapMode.Repeat)
            {
                GameObject rawObj = new GameObject("GraphPaperBg");
                rawObj.transform.SetParent(parent, false);
                graphPaperRawBg = rawObj.AddComponent<RawImage>();
                graphPaperRawBg.texture = sprites.graphPaper.texture;
                graphPaperRawBg.raycastTarget = false;
                float texW = Mathf.Max(128f, sprites.graphPaper.texture.width);
                float texH = Mathf.Max(128f, sprites.graphPaper.texture.height);
                graphPaperRawBg.uvRect = new Rect(0f, 0f, 1044f / (texW * 0.87f), 1890f / (texH * 0.87f));
                StretchWithPadding(graphPaperRawBg.rectTransform, 0f, 0f, 0f, 0f);
                return;
            }

            graphPaperImageBg = GeometryMazeUIKit.CreateImage(parent, "GraphPaperBg", Vector2.zero, Vector2.zero, sprites.graphPaper, Color.white, false, raycastTarget: false);
            graphPaperImageBg.type = Image.Type.Tiled;
            graphPaperImageBg.pixelsPerUnitMultiplier = 1.15f;
            StretchWithPadding(graphPaperImageBg.rectTransform, 0f, 0f, 0f, 0f);
        }

        private void OnDestroy()
        {
            GeometryMazeProgress.OnProgressChanged -= RefreshStatsLabels;
            GeometryMazeCosmetics.OnCosmeticsChanged -= ApplyEquippedMapThemeStyling;
        }

        private void Update()
        {
            if (panelRoot == null || !panelRoot.activeInHierarchy) return;

            float dt = Time.unscaledDeltaTime;
            if (miniSpinWheelIcon != null)
            {
                miniSpinWheelIcon.Rotate(0f, 0f, -26f * dt);
            }

            if (activeHeroNode != null && activeHeroNode.item != null && activeHeroNode.item.heroRoot != null && activeHeroNode.item.heroRoot.gameObject.activeSelf)
            {
                if (activeHeroNode.item.dottedRingOuter != null) activeHeroNode.item.dottedRingOuter.Rotate(0f, 0f, -20f * dt);
                if (activeHeroNode.item.marblePivot != null)
                {
                    activeHeroNode.item.marblePivot.Rotate(0f, 0f, -68f * dt);
                    if (activeHeroNode.item.orbitBallTransform != null)
                    {
                        activeHeroNode.item.orbitBallTransform.rotation = Quaternion.identity;
                    }
                }
            }
        }

        private void BuildTopHeader(Transform parent)
        {
            GameObject header = GeometryMazeUIKit.CreateFullScreenPanel(parent, "TopNotebookHeader");
            GeometryMazeUIKit.EnsureSubCanvas(header, needsRaycaster: true);
            RectTransform hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 104f);

            EnsureHeaderGuideButton(header.transform);
        }

        private void BuildScrollArea(Transform parent)
        {
            GameObject viewport = new GameObject("ZigzagViewport");
            viewport.transform.SetParent(parent, false);
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(0f, 168f);
            vpRt.offsetMax = new Vector2(0f, -174f);
            scrollViewportRt = vpRt;

            GeometryMazeUIKit.EnsureSubCanvas(viewport, needsRaycaster: true);

            var vpRay = viewport.AddComponent<NonDrawingRaycastGraphic>();
            vpRay.raycastTarget = true;
            vpRay.raycastPadding = new Vector4(-24f, 0f, -24f, 0f);
            vpRay.canvasRenderer.cullTransparentMesh = false;
            viewport.AddComponent<RectMask2D>();

            scrollRect = viewport.AddComponent<ScrollRect>();
            scrollRect.viewport = vpRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.elasticity = 0.08f;
            scrollRect.decelerationRate = 0.14f;
            scrollRect.scrollSensitivity = 36f;

            GameObject content = new GameObject("ZigzagContent");
            content.transform.SetParent(viewport.transform, false);
            scrollContent = content.AddComponent<RectTransform>();
            scrollContent.anchorMin = new Vector2(0f, 1f);
            scrollContent.anchorMax = new Vector2(1f, 1f);
            scrollContent.pivot = new Vector2(0.5f, 1f);
            scrollContent.anchoredPosition = Vector2.zero;
            scrollContent.sizeDelta = new Vector2(0f, 2000f);
            scrollRect.content = scrollContent;
            EnsureScrollHitCatchers();
        }

        private void BuildBottomRulerDock(Transform parent)
        {
            GameObject ruler = GeometryMazeUIKit.CreateCard(parent, "SchoolRulerDock", Vector2.zero, Vector2.zero, sprites.rulerDock, Color.white, raycastTarget: true);
            rulerDockBg = ruler.GetComponent<Image>();
            GeometryMazeUIKit.EnsureSubCanvas(ruler, needsRaycaster: true);
            RectTransform rRt = ruler.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0f);
            rRt.anchorMax = new Vector2(1f, 0f);
            rRt.pivot = new Vector2(0.5f, 0f);
            rRt.anchoredPosition = Vector2.zero;
            rRt.sizeDelta = new Vector2(0f, 168f);

            float[] xs = { -324f, 0f, 324f };
            Vector2 btnSize = new Vector2(298f, 120f);

            rulerJumpBtn = GeometryMazeUIKit.CreateButton(ruler.transform, "RulerActiveBtn", "", new Vector2(xs[0], -8f), btnSize, sprites.btn9Slice, new Color(1f, 0.98f, 0.92f, 0.90f), GeometryMazeUIKit.InkDark, 24f, font, out _);
            GeometryMazeUIKit.CreateText(rulerJumpBtn.transform, "Icon", "ACTIVE", new Vector2(0f, 22f), new Vector2(260f, 36f), 24f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Center, font);
            rulerLvlText = GeometryMazeUIKit.CreateText(rulerJumpBtn.transform, "Sub", "LVL 1/20", new Vector2(0f, -20f), new Vector2(268f, 42f), 30f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);

            rulerSpinBtn = GeometryMazeUIKit.CreateButton(ruler.transform, "RulerSpinBtn", "", new Vector2(xs[1], -8f), btnSize, sprites.btn9Slice, GeometryMazeUIKit.CoralSpin, Color.white, 24f, font, out _);
            GeometryMazeUIKit.CreateText(rulerSpinBtn.transform, "Label", "SPIN", new Vector2(0f, -31f), new Vector2(240f, 36f), 28f, Color.white, TextAlignmentOptions.Center, font);

            GameObject spinAnimLayer = new GameObject("SpinAnimLayer");
            spinAnimLayer.transform.SetParent(rulerSpinBtn.transform, false);
            RectTransform saRt = spinAnimLayer.AddComponent<RectTransform>();
            saRt.anchorMin = Vector2.zero;
            saRt.anchorMax = Vector2.one;
            saRt.offsetMin = Vector2.zero;
            saRt.offsetMax = Vector2.zero;
            GeometryMazeUIKit.EnsureSubCanvas(spinAnimLayer, needsRaycaster: false);

            Image wheelIcon = GeometryMazeUIKit.CreateImage(spinAnimLayer.transform, "WheelIcon", new Vector2(0f, 19f), new Vector2(60f, 60f), sprites.spinWheel, Color.white, true, raycastTarget: false);
            miniSpinWheelIcon = wheelIcon.transform;

            spinFreeBadge = GeometryMazeUIKit.CreateCard(spinAnimLayer.transform, "FreeBadge", new Vector2(92f, 48f), new Vector2(94f, 36f), sprites.pill9Slice, GeometryMazeUIKit.EmeraldPlay, raycastTarget: false);
            GeometryMazeUIKit.CreateText(spinFreeBadge.transform, "Txt", "FREE", Vector2.zero, new Vector2(86f, 30f), 20f, Color.white, TextAlignmentOptions.Center, font);

            rulerShieldBtn = null;
            rulerShieldText = null;
            rulerShopBtn = GeometryMazeUIKit.CreateButton(ruler.transform, "RulerShopBtn", "", new Vector2(xs[2], -8f), btnSize, sprites.btn9Slice, GeometryMazeUIKit.AmberSwitch, Color.white, 24f, font, out _);
            if (sprites.chromeBall != null)
            {
                GeometryMazeUIKit.CreateImage(rulerShopBtn.transform, "MarbleIcon", new Vector2(-102f, 18f), new Vector2(36f, 36f), sprites.chromeBall, Color.white, true, raycastTarget: false);
            }
            GeometryMazeUIKit.CreateText(rulerShopBtn.transform, "Icon", "WORKSHOP", new Vector2(sprites.chromeBall != null ? 14f : 0f, 20f), new Vector2(220f, 36f), 23f, new Color(1f, 0.96f, 0.84f, 1f), TextAlignmentOptions.Center, font);
            GeometryMazeUIKit.CreateText(rulerShopBtn.transform, "Sub", "SKINS & BOX", new Vector2(0f, -20f), new Vector2(268f, 42f), 26f, Color.white, TextAlignmentOptions.Center, font);
        }

        private void BuildSpiralBindingRings(Transform notebookParent)
        {
            for (int i = 0; i < 20; i++)
            {
                float y = -120f - i * 120f;
                GameObject ring = GeometryMazeUIKit.CreateCard(notebookParent, $"SpiralRing_{i}", new Vector2(24f, y), new Vector2(46f, 16f), sprites.pill9Slice, new Color(0.52f, 0.57f, 0.64f, 1f), raycastTarget: false);
                RectTransform rrt = ring.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0f, 1f);
                rrt.anchorMax = new Vector2(0f, 1f);
                rrt.pivot = new Vector2(0.5f, 0.5f);
                rrt.anchoredPosition = new Vector2(24f, y);
                GeometryMazeUIKit.CreateImage(ring.transform, "Hi", new Vector2(0f, 3f), new Vector2(36f, 5f), null, new Color(0.92f, 0.95f, 0.99f, 0.85f), false, raycastTarget: false);
            }
        }

        private void ClearTrackingLists()
        {
            nodes.Clear();
            gifts.Clear();
            chapterDividers.Clear();
            activeHeroNode = null;
        }

        private void ClearRebuiltHierarchyRefs()
        {
            scrollRect = null;
            scrollViewportRt = null;
            scrollContent = null;
            chaptersAndStickersRoot = null;
            giftsRoot = null;
            nodesRoot = null;
            pathGraphic = null;
            starsHeaderText = null;
            coinsHeaderText = null;
            rulerLvlText = null;
            rulerShieldText = null;
            spinFreeBadge = null;
            miniSpinWheelIcon = null;
            headerCoinBtn = null;
            headerGuideBtn = null;
            headerSettingsBtn = null;
            rulerJumpBtn = null;
            rulerSpinBtn = null;
            rulerShieldBtn = null;
            rulerShopBtn = null;
            featureDailyBtn = null;
            featureEndlessBtn = null;
            featureShopBtn = null;
            featureShieldBtn = null;
            featureDailyLabel = null;
            featureEndlessLabel = null;
            featureShieldCountLabel = null;
            deskFrameBg = null;
            graphPaperRawBg = null;
            graphPaperImageBg = null;
            brandCapsuleBg = null;
            brandTitleText = null;
            coinsCapsuleBg = null;
            guideBtnBg = null;
            settingsBtnBg = null;
            rulerDockBg = null;
            featureShieldBg = null;
        }

        private void ClearDynamicMapItems()
        {
            if (scrollContent != null)
            {
                for (int i = scrollContent.childCount - 1; i >= 0; i--)
                {
                    GameObject childGo = scrollContent.GetChild(i).gameObject;
                    if (Application.isPlaying) Destroy(childGo);
                    else DestroyImmediate(childGo);
                }
            }
            pathGraphic = null;
            chaptersAndStickersRoot = null;
            giftsRoot = null;
            nodesRoot = null;
            ClearTrackingLists();
        }

        private bool DoesBakedMapMatchCatalog(GeometryMazeLevelCatalog targetCatalog)
        {
            if (targetCatalog == null) return false;
            if (catalog != targetCatalog || nodes.Count == 0) return false;

            ResolveSections(targetCatalog, sectionBuffer, flatLevelBuffer);
            if (nodes.Count != flatLevelBuffer.Count) return false;

            for (int i = 0; i < flatLevelBuffer.Count; i++)
            {
                if (nodes[i] == null || nodes[i].item == null || nodes[i].level != flatLevelBuffer[i])
                {
                    return false;
                }
            }

            if (chapterDividers.Count != sectionBuffer.Count) return false;
            for (int c = 0; c < sectionBuffer.Count; c++)
            {
                if (chapterDividers[c] == null || chapterDividers[c].item == null || chapterDividers[c].chapter != sectionBuffer[c].chapter)
                {
                    return false;
                }
            }
            return true;
        }

        private void ResolveSections(
            GeometryMazeLevelCatalog srcCatalog,
            List<GeometryMazeLevelCatalog.ChapterSection> outSections,
            List<GeometryMazeLevelData> outFlatLevels)
        {
            srcCatalog.GetChapterSections(outSections, outFlatLevels);
            if (!srcCatalog.HasChapters && outFlatLevels.Count > 0)
            {
                // Backward-compatible fallback: slice flat catalog into 5-level chapters
                outSections.Clear();
                int idx = 0;
                int chOrder = 0;
                while (idx < outFlatLevels.Count)
                {
                    int len = Mathf.Min(5, outFlatLevels.Count - idx);
                    outSections.Add(new GeometryMazeLevelCatalog.ChapterSection(null, chOrder, idx, len));
                    idx += len;
                    chOrder++;
                }
            }
        }

        private void EnsureNodesBuilt()
        {
            if (nodes.Count > 0 || catalog == null || scrollContent == null) return;

            ResolveSections(catalog, sectionBuffer, flatLevelBuffer);
            int count = flatLevelBuffer.Count;
            if (count == 0) return;

            float[] zigX = (mapConfig != null && mapConfig.zigzagXPattern != null && mapConfig.zigzagXPattern.Length > 0)
                ? mapConfig.zigzagXPattern
                : DefaultZigX;
            float topPad = mapConfig != null ? mapConfig.topPadding : 216f;
            float rowStep = mapConfig != null ? mapConfig.rowStepY : 284f;
            float defaultChapterGap = mapConfig != null ? mapConfig.chapterExtraGap : 160f;
            float bottomPad = mapConfig != null ? mapConfig.bottomPadding : 230f;
            float firstHeaderY = mapConfig != null ? mapConfig.firstChapterHeaderY : -58f;
            float defaultDivOffsetY = mapConfig != null ? mapConfig.chapterDividerYOffset : -30f;
            float breakHalfHeight = mapConfig != null ? mapConfig.chapterPathBreakHalfHeight : 34f;

            Vector2[] positions = new Vector2[count];
            var splitYs = new List<float>(Mathf.Max(0, sectionBuffer.Count - 1));
            var chapterBannerYs = new float[sectionBuffer.Count];

            float cumulativeExtraGap = 0f;
            for (int s = 0; s < sectionBuffer.Count; s++)
            {
                var sec = sectionBuffer[s];
                if (s > 0)
                {
                    float gap = (sec.chapter != null && sec.chapter.extraGapBeforeOverride >= 0f)
                        ? sec.chapter.extraGapBeforeOverride
                        : defaultChapterGap;
                    cumulativeExtraGap += gap;
                }

                for (int k = 0; k < sec.levelCount; k++)
                {
                    int i = sec.startLevelIndex + k;
                    positions[i] = new Vector2(zigX[i % zigX.Length], -(topPad + i * rowStep + cumulativeExtraGap));
                }

                if (s == 0)
                {
                    chapterBannerYs[0] = firstHeaderY;
                }
                else
                {
                    float prevLastY = positions[sec.startLevelIndex - 1].y;
                    float curFirstY = positions[sec.startLevelIndex].y;
                    float divOff = (sec.chapter != null && sec.chapter.dividerYOffsetOverride > -9000f)
                        ? sec.chapter.dividerYOffsetOverride
                        : defaultDivOffsetY;
                    float bannerY = (prevLastY + curFirstY) * 0.5f + divOff;
                    chapterBannerYs[s] = bannerY;
                    splitYs.Add(bannerY);
                }
            }

            float lastY = -positions[count - 1].y;
            scrollContent.sizeDelta = new Vector2(0f, lastY + bottomPad);

            // 1. Single-Batch Bezier Ribbon & Dashed Ink Legs (broken cleanly at every chapter banner)
            GameObject pathObj = new GameObject("ZigzagPathBatch");
            pathObj.transform.SetParent(scrollContent, false);
            RectTransform prt = pathObj.AddComponent<RectTransform>();
            StretchWithPadding(prt, 0f, 0f, 0f, 0f);
            pathGraphic = pathObj.AddComponent<GeometryMazePathGraphic>();
            pathGraphic.raycastTarget = false;
            pathGraphic.SetPathData(positions, lastUnlockedCount, splitYs, breakHalfHeight);
            pathGraphic.ApplyStyleFromConfig(mapConfig);

            // 2. Organized Layer Folders
            chaptersAndStickersRoot = CreateContentLayerRect("MapChaptersAndStickers");
            giftsRoot = CreateContentLayerRect("MapMilestoneGifts");
            nodesRoot = CreateContentLayerRect("MapLevelNodes");

            // 3. Chapter Dividers, Stickers, & End-of-Chapter Milestone Gifts
            for (int s = 0; s < sectionBuffer.Count; s++)
            {
                var sec = sectionBuffer[s];
                BuildChapterBannerAndExtras(sec, positions, chapterBannerYs[s]);
            }

            // 4. Level Nodes (from editable LevelNode.prefab)
            for (int i = 0; i < count; i++)
            {
                GeometryMazeLevelData lvl = flatLevelBuffer[i];
                if (lvl == null) continue;
                nodes.Add(CreateNodeVisual(i, lvl, positions[i]));
            }

            EnsureScrollHitCatchers();
        }

        private RectTransform CreateContentLayerRect(string layerName)
        {
            GameObject go = new GameObject(layerName);
            go.transform.SetParent(scrollContent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            StretchWithPadding(rt, 0f, 0f, 0f, 0f);
            return rt;
        }

        private void BuildChapterBannerAndExtras(GeometryMazeLevelCatalog.ChapterSection sec, Vector2[] positions, float bannerY)
        {
            GeometryMazeChapterData ch = sec.chapter;
            string fallbackTitle = GetFallbackChapterTitle(sec.chapterIndex);
            Color fallbackAccent = GetFallbackChapterAccent(sec.chapterIndex);

            Vector2 bannerPos = new Vector2(0f, bannerY);
            GeometryMazeChapterDividerItem dividerPrefab = mapConfig != null ? mapConfig.chapterDividerPrefab : null;
            GeometryMazeChapterDividerItem divItem = InstantiateItem(
                dividerPrefab,
                chaptersAndStickersRoot,
                () => GeometryMazeChapterDividerItem.CreateDefaultObject(chaptersAndStickersRoot, sprites.pill9Slice, font));

            string resolvedName = ch != null && !string.IsNullOrEmpty(ch.chapterTitle) ? ch.chapterTitle : fallbackTitle;
            divItem.gameObject.name = $"ChapterDivider_{sec.chapterIndex + 1}_{resolvedName}";
            PinToTopCenter(divItem.GetComponent<RectTransform>(), bannerPos);

            var divVisual = new ChapterDividerVisual
            {
                chapter = ch,
                chapterIndex = sec.chapterIndex,
                fallbackTitle = fallbackTitle,
                fallbackAccent = fallbackAccent,
                position = bannerPos,
                item = divItem
            };
            ConfigureChapterDividerVisual(divVisual);
            chapterDividers.Add(divVisual);

            // Stickers
            if (ch != null && ch.stickers != null && ch.stickers.Count > 0)
            {
                for (int i = 0; i < ch.stickers.Count; i++)
                {
                    ChapterStickerDefinition st = ch.stickers[i];
                    if (st == null) continue;
                    Sprite stSprite = ResolveStickerSprite(st);
                    if (stSprite == null) continue;
                    int localIdx = Mathf.Clamp(st.chapterLocalLevelIndex, 0, Mathf.Max(0, sec.levelCount - 1));
                    int globalIdx = sec.startLevelIndex + localIdx;
                    Vector2 stPos = positions[globalIdx] + st.offsetFromNode;
                    Image img = GeometryMazeUIKit.CreateImage(chaptersAndStickersRoot, $"Sticker_{sec.chapterIndex + 1}_{st.stickerName}", stPos, st.size, stSprite, st.tint, true);
                    PinToTopCenter(img.rectTransform, stPos);
                    img.transform.localRotation = Quaternion.Euler(0f, 0f, st.rotationDeg);
                }
            }
            else if (ch == null)
            {
                BuildLegacyStickersForSection(sec, positions);
            }

            // End-of-chapter milestone gift
            int lastGlobalIdx = sec.startLevelIndex + sec.levelCount - 1;
            int afterLevelNum = flatLevelBuffer[lastGlobalIdx] != null ? flatLevelBuffer[lastGlobalIdx].levelNumber : (lastGlobalIdx + 1);
            int requiredClearedCount = lastGlobalIdx + 1;
            if (ch != null && ch.hasEndGift)
            {
                BuildMilestoneGift(afterLevelNum, requiredClearedCount, positions[lastGlobalIdx] + ch.endGiftOffsetFromLastNode, ch.giftBonusCoins, ch.giftBonusShields);
            }
            else if (ch == null && (afterLevelNum == 5 || afterLevelNum == 10))
            {
                Vector2 offset = afterLevelNum == 5 ? new Vector2(272f, -45f) : new Vector2(-265f, -45f);
                BuildMilestoneGift(afterLevelNum, requiredClearedCount, positions[lastGlobalIdx] + offset, 0, 1);
            }
        }

        private void ConfigureChapterDividerVisual(ChapterDividerVisual dv)
        {
            if (dv == null || dv.item == null) return;

            GeometryMazeChapterData ch = dv.chapter;
            string title = ch != null && !string.IsNullOrEmpty(ch.chapterTitle) ? ch.chapterTitle : dv.fallbackTitle;
            Color accent = ch != null ? ch.bannerAccentColor : dv.fallbackAccent;

            Vector2 size = mapConfig != null ? mapConfig.chapterBannerSize : new Vector2(448f, 48f);
            float fontSize = mapConfig != null ? mapConfig.chapterFontSize : 20f;
            float scale = mapConfig != null ? mapConfig.chapterBannerScale : 1f;
            Color textCol = mapConfig != null ? mapConfig.chapterTextColor : Color.white;
            Color borderCol = mapConfig != null ? mapConfig.chapterBorderColor : GeometryMazeUIKit.PaperIvory;
            Color shadowCol = mapConfig != null ? mapConfig.chapterShadowColor : new Color(0f, 0f, 0f, 0.16f);
            Vector2 shadowOff = mapConfig != null ? mapConfig.chapterShadowOffset : new Vector2(0f, -4f);
            float borderThick = mapConfig != null ? mapConfig.chapterBorderThickness : 4f;

            if (ch != null)
            {
                scale *= Mathf.Max(0.2f, ch.bannerScale);

                if (ch.overrideBannerTypography || (ch.customFontSize > 0.1f && Mathf.Abs(ch.customFontSize - 20f) > 0.1f))
                {
                    fontSize = ch.customFontSize;
                }
                if (ch.overrideBannerTypography || ch.customTextColor != Color.white)
                {
                    textCol = ch.customTextColor;
                }
                if (ch.overrideBannerTypography || !ApproximatelySameColor(ch.customBorderColor, GeometryMazeUIKit.PaperIvory))
                {
                    borderCol = ch.customBorderColor;
                }
                if (ch.customBannerSize.x > 40f && ch.customBannerSize.y > 16f &&
                    (ch.overrideBannerTypography || Mathf.Abs(ch.customBannerSize.x - 448f) > 0.5f || Mathf.Abs(ch.customBannerSize.y - 48f) > 0.5f))
                {
                    size = ch.customBannerSize;
                }
            }

            if (GeometryMazeCosmetics.IsCyberUiActive)
            {
                accent = new Color(0.059f, 0.137f, 0.259f, 0.96f);
                borderCol = new Color(0.22f, 0.84f, 1.0f, 0.72f);
                textCol = new Color(0.90f, 0.96f, 1.0f, 1f);
                shadowCol = new Color(0.04f, 0.60f, 0.92f, 0.24f);
            }

            dv.item.Configure(title, accent, borderCol, shadowCol, textCol, fontSize, size, borderThick, shadowOff, scale);
        }

        private static bool ApproximatelySameColor(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) < 0.01f
                && Mathf.Abs(a.g - b.g) < 0.01f
                && Mathf.Abs(a.b - b.b) < 0.01f
                && Mathf.Abs(a.a - b.a) < 0.01f;
        }

        private void BuildLegacyStickersForSection(GeometryMazeLevelCatalog.ChapterSection sec, Vector2[] positions)
        {
            if (sec.chapterIndex == 0)
            {
                if (sprites.eraser != null)
                {
                    Image er = GeometryMazeUIKit.CreateImage(chaptersAndStickersRoot, "StickerEraser", new Vector2(315f, positions[sec.startLevelIndex].y - 36f), new Vector2(92f, 50f), sprites.eraser, new Color(1f, 1f, 1f, 0.78f), true);
                    PinToTopCenter(er.rectTransform);
                    er.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
                }
                if (sec.levelCount > 2 && sprites.setSquare != null)
                {
                    Image sq = GeometryMazeUIKit.CreateImage(chaptersAndStickersRoot, "StickerSetSquare", new Vector2(-310f, positions[sec.startLevelIndex + 2].y - 16f), new Vector2(126f, 126f), sprites.setSquare, new Color(1f, 1f, 1f, 0.72f), true);
                    PinToTopCenter(sq.rectTransform);
                    sq.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
                }
            }
            else if (sec.chapterIndex == 1 && sprites.magnet != null)
            {
                Image mag = GeometryMazeUIKit.CreateImage(chaptersAndStickersRoot, "StickerMagnet", new Vector2(312f, positions[sec.startLevelIndex].y + 12f), new Vector2(88f, 88f), sprites.magnet, new Color(1f, 1f, 1f, 0.72f), true);
                PinToTopCenter(mag.rectTransform);
                mag.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            }
            else if (sec.chapterIndex == 2 && sprites.protractor != null)
            {
                Image prot = GeometryMazeUIKit.CreateImage(chaptersAndStickersRoot, "StickerProtractor", new Vector2(-265f, positions[sec.startLevelIndex].y - 30f), new Vector2(190f, 190f), sprites.protractor, new Color(0.18f, 0.42f, 0.72f, 0.22f), true);
                PinToTopCenter(prot.rectTransform);
                prot.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            }
        }

        private Sprite ResolveStickerSprite(ChapterStickerDefinition st)
        {
            if (st.customSprite != null) return st.customSprite;
            switch (st.kind)
            {
                case ChapterStickerDefinition.StickerKind.Eraser: return sprites.eraser;
                case ChapterStickerDefinition.StickerKind.SetSquare: return sprites.setSquare;
                case ChapterStickerDefinition.StickerKind.Magnet: return sprites.magnet;
                case ChapterStickerDefinition.StickerKind.Protractor: return sprites.protractor;
                default: return null;
            }
        }

        private void BuildMilestoneGift(int afterLevel, int requiredClearedCount, Vector2 pos, int customCoins, int customShields)
        {
            GeometryMazeMilestoneGiftItem giftPrefab = mapConfig != null ? mapConfig.milestoneGiftPrefab : null;
            GeometryMazeMilestoneGiftItem giftItem = InstantiateItem(
                giftPrefab,
                giftsRoot,
                () => GeometryMazeMilestoneGiftItem.CreateDefaultObject(giftsRoot, sprites.circleSoft, font));

            giftItem.gameObject.name = $"MilestoneGift_{afterLevel}";
            PinToTopCenter(giftItem.GetComponent<RectTransform>(), pos);

            gifts.Add(new GiftVisual
            {
                afterLevel = afterLevel,
                requiredClearedCount = requiredClearedCount,
                customCoins = customCoins,
                customShields = Mathf.Max(1, customShields),
                item = giftItem
            });
        }

        private int ResolveGiftRequiredClearedCount(GiftVisual g)
        {
            if (g == null) return -1;
            if (g.requiredClearedCount > 0) return g.requiredClearedCount;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i]?.level != null && nodes[i].level.levelNumber == g.afterLevel)
                {
                    g.requiredClearedCount = i + 1;
                    return g.requiredClearedCount;
                }
            }
            return g.afterLevel;
        }

        private NodeVisual CreateNodeVisual(int idx, GeometryMazeLevelData lvl, Vector2 pos)
        {
            GeometryMazeLevelNodeItem nodePrefab = mapConfig != null ? mapConfig.levelNodePrefab : null;
            GeometryMazeLevelNodeItem nodeItem = InstantiateItem(
                nodePrefab,
                nodesRoot,
                () => GeometryMazeLevelNodeItem.CreateDefaultObject(nodesRoot, sprites.circleSoft, sprites.star, sprites.card9Slice, sprites.pill9Slice, sprites.chromeBall, font));

            nodeItem.gameObject.name = $"LevelNode_{lvl.levelNumber}";
            PinToTopCenter(nodeItem.GetComponent<RectTransform>(), pos);
            nodeItem.BindLevelData(lvl);
            nodeItem.ApplyConfigOverrides(mapConfig);

            return new NodeVisual
            {
                index = idx,
                level = lvl,
                position = pos,
                item = nodeItem
            };
        }

        private static T InstantiateItem<T>(T prefab, Transform parent, Func<T> fallbackFactory) where T : Component
        {
            if (prefab != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    UnityEngine.Object instantiated = UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
                    if (instantiated is T typed) return typed;
                    if (instantiated is GameObject go)
                    {
                        T comp = go.GetComponent<T>();
                        if (comp != null) return comp;
                    }
                }
#endif
                return Instantiate(prefab, parent, false);
            }
            return fallbackFactory();
        }

        private void BindRuntimeCallbacks()
        {
            if (headerCoinBtn != null)
            {
                headerCoinBtn.onClick.RemoveAllListeners();
                headerCoinBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); onWatchAdCoinsCb?.Invoke(); });
            }
            if (headerGuideBtn != null)
            {
                headerGuideBtn.onClick.RemoveAllListeners();
                headerGuideBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); onOpenGuideCb?.Invoke(); });
            }
            if (headerSettingsBtn != null)
            {
                headerSettingsBtn.onClick.RemoveAllListeners();
                headerSettingsBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); onOpenSettingsCb?.Invoke(); });
            }
            if (rulerJumpBtn != null)
            {
                rulerJumpBtn.onClick.RemoveAllListeners();
                rulerJumpBtn.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    if (catalog != null && catalog.LevelCount > 0)
                    {
                        selectedLevelIndex = Mathf.Clamp(lastUnlockedCount - 1, 0, catalog.LevelCount - 1);
                        RefreshAllNodes();
                        ScrollToNode(selectedLevelIndex, instant: false);
                    }
                });
            }
            if (rulerSpinBtn != null)
            {
                rulerSpinBtn.onClick.RemoveAllListeners();
                rulerSpinBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); onOpenSpinnerCb?.Invoke(); });
            }
            if (rulerShopBtn != null)
            {
                rulerShopBtn.onClick.RemoveAllListeners();
                rulerShopBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); onOpenShopCb?.Invoke(); });
            }
            if (rulerShieldBtn != null)
            {
                rulerShieldBtn.onClick.RemoveAllListeners();
                rulerShieldBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); onOpenShieldsCb?.Invoke(); });
            }
            if (featureDailyBtn != null)
            {
                featureDailyBtn.onClick.RemoveAllListeners();
                featureDailyBtn.onClick.AddListener(() => { onStartDailyCb?.Invoke(); });
            }
            if (featureEndlessBtn != null)
            {
                featureEndlessBtn.onClick.RemoveAllListeners();
                featureEndlessBtn.onClick.AddListener(() => { onStartEndlessCb?.Invoke(); });
            }
            if (featureShieldBtn != null)
            {
                featureShieldBtn.onClick.RemoveAllListeners();
                featureShieldBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); onOpenShieldsCb?.Invoke(); });
            }
            if (featureShopBtn != null)
            {
                featureShopBtn.onClick.RemoveAllListeners();
                featureShopBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); onOpenShopCb?.Invoke(); });
            }

            for (int i = 0; i < gifts.Count; i++)
            {
                GiftVisual g = gifts[i];
                if (g == null || g.item == null || g.item.button == null) continue;
                int afterLvl = g.afterLevel;
                int requiredCleared = ResolveGiftRequiredClearedCount(g);
                int bonusCoinsCfg = g.customCoins;
                int bonusShieldsCfg = Mathf.Max(1, g.customShields);
                GameObject gObj = g.item.gameObject;

                g.item.button.onClick.RemoveAllListeners();
                g.item.button.onClick.AddListener(() =>
                {
                    if (GeometryMazeProgress.CanClaimMilestoneGift(afterLvl, lastUnlockedCount, requiredCleared))
                    {
                        GeometryMazeProgress.ClaimMilestoneGift(afterLvl, out int bonusCoins, out int awardedShields, bonusCoinsCfg, bonusShieldsCfg);
                        GeometryMazeAudio.PlayGiftOpen();
                        GeometryMazeHaptics.TriggerSuccess();
                        manager?.NotifyBannerToast($"MILESTONE GIFT! +{bonusCoins} COINS & +{awardedShields} SHIELD!");
                        RefreshAllNodes();
                        RefreshStatsLabels();
                    }
                    else if (GeometryMazeProgress.IsMilestoneGiftClaimed(afterLvl))
                    {
                        GeometryMazeAudio.PlayClick();
                        manager?.NotifyBannerToast("GIFT ALREADY CLAIMED!");
                    }
                    else
                    {
                        GeometryMazeAudio.PlayErrorBuzz();
                        if (Application.isPlaying && gObj != null)
                        {
                            gObj.transform.DOShakePosition(0.32f, new Vector3(10f, 0f, 0f), 14).SetUpdate(true);
                        }
                        manager?.NotifyBannerToast($"CLEAR LEVEL {afterLvl} TO UNLOCK GIFT!");
                    }
                });
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                NodeVisual nv = nodes[i];
                if (nv == null || nv.item == null) continue;
                int capturedIdx = nv.index;
                if (nv.item.compactBtn != null)
                {
                    nv.item.compactBtn.onClick.RemoveAllListeners();
                    nv.item.compactBtn.onClick.AddListener(() => OnNodeClicked(capturedIdx));
                }
                if (nv.item.heroBoxBtn != null)
                {
                    nv.item.heroBoxBtn.onClick.RemoveAllListeners();
                    nv.item.heroBoxBtn.onClick.AddListener(() => OnNodeClicked(capturedIdx));
                }
                if (nv.item.heroPlayBtn != null)
                {
                    nv.item.heroPlayBtn.onClick.RemoveAllListeners();
                    nv.item.heroPlayBtn.onClick.AddListener(() =>
                    {
                        GeometryMazeAudio.PlayClick();
                        manager?.StartLevel(capturedIdx);
                    });
                }
            }
        }

        private void OnNodeClicked(int idx)
        {
            if (idx >= lastUnlockedCount)
            {
                GeometryMazeAudio.PlayErrorBuzz();
                if (idx < nodes.Count && nodes[idx].item != null)
                {
                    nodes[idx].item.transform.DOShakePosition(0.32f, new Vector3(12f, 0f, 0f), 14).SetUpdate(true);
                }
                int prevLevelNum = (idx > 0 && idx - 1 < nodes.Count && nodes[idx - 1]?.level != null)
                    ? nodes[idx - 1].level.levelNumber
                    : idx;
                manager?.NotifyBannerToast($"CLEAR LEVEL {prevLevelNum} TO UNLOCK!");
                return;
            }

            GeometryMazeAudio.PlayClick();
            if (selectedLevelIndex == idx)
            {
                manager?.StartLevel(idx);
            }
            else
            {
                selectedLevelIndex = idx;
                RefreshAllNodes();
                ScrollToNode(idx, instant: false);
            }
        }

        private void RefreshAllNodes()
        {
            if (pathGraphic != null)
            {
                pathGraphic.SetUnlockedCount(lastUnlockedCount);
            }

            Color readyCol = mapConfig != null ? mapConfig.giftReadyColor : GeometryMazeUIKit.GoldStar;
            Color lockedCol = mapConfig != null ? mapConfig.giftLockedColor : new Color(0.88f, 0.82f, 0.64f, 0.85f);
            Color claimedCol = mapConfig != null ? mapConfig.giftClaimedColor : new Color(0.78f, 0.82f, 0.86f, 1f);
            Color activeTxtCol = mapConfig != null ? mapConfig.giftTextColor : GeometryMazeUIKit.CoralSpin;
            Color claimedTxtCol = mapConfig != null ? mapConfig.giftClaimedTextColor : GeometryMazeUIKit.InkMuted;

            for (int i = 0; i < gifts.Count; i++)
            {
                GiftVisual g = gifts[i];
                if (g == null || g.item == null) continue;
                bool claimed = GeometryMazeProgress.IsMilestoneGiftClaimed(g.afterLevel);
                bool ready = GeometryMazeProgress.CanClaimMilestoneGift(g.afterLevel, lastUnlockedCount, ResolveGiftRequiredClearedCount(g));
                g.item.ApplyVisualState(claimed, ready, g.customShields, readyCol, lockedCol, claimedCol, activeTxtCol, claimedTxtCol, ref g.wasReady);
            }

            if (activeHeroNode != null && activeHeroNode.item != null)
            {
                activeHeroNode.item.StopPlayPulse();
            }
            activeHeroNode = null;

            float heroScale = mapConfig != null ? mapConfig.heroNodeScale : 1f;
            for (int i = 0; i < nodes.Count; i++)
            {
                NodeVisual nv = nodes[i];
                if (nv == null || nv.item == null || nv.level == null) continue;
                bool unlocked = i < lastUnlockedCount;
                bool isSelected = unlocked && (i == selectedLevelIndex);
                int stars = unlocked ? GeometryMazeProgress.GetSavedStars(nv.level.levelNumber) : 0;
                string tag = isSelected ? ExtractMechanicBadge(nv.level) : string.Empty;

                nv.item.ApplyVisualState(nv.level, unlocked, isSelected, stars, tag, heroScale);
                if (isSelected)
                {
                    activeHeroNode = nv;
                }
            }
        }

        private void ScrollToNode(int index, bool instant)
        {
            if (scrollRect == null || scrollContent == null || index < 0 || index >= nodes.Count) return;

            RectTransform vp = scrollViewportRt != null ? scrollViewportRt : (RectTransform)scrollRect.transform;
            float viewportH = vp.rect.height;
            if (viewportH <= 10f)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(vp);
                viewportH = vp.rect.height > 10f ? vp.rect.height : 1626f;
            }
            float contentH = scrollContent.rect.height > 10f ? scrollContent.rect.height : scrollContent.sizeDelta.y;
            float scrollable = Mathf.Max(1f, contentH - viewportH);
            float nodeYFromTop = -nodes[index].position.y;
            float targetY = Mathf.Clamp(nodeYFromTop - viewportH * 0.44f, 0f, scrollable);

            if (Application.isPlaying) scrollContent.DOKill();
            if (instant || !Application.isPlaying)
            {
                scrollContent.anchoredPosition = new Vector2(0f, targetY);
            }
            else
            {
                scrollContent.DOAnchorPosY(targetY, 0.38f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(scrollContent.gameObject);
            }
        }

        private static string GetFallbackChapterTitle(int chapterIndex)
        {
            switch (chapterIndex)
            {
                case 0: return "CH. I  •  CLASSROOM BASICS";
                case 1: return "CH. II  •  MAGNETS & COMPASS";
                case 2: return "CH. III  •  TWIN MARBLE FINALE";
                default: return $"CH. {chapterIndex + 1}  •  EXTRA LEVELS";
            }
        }

        private static Color GetFallbackChapterAccent(int chapterIndex)
        {
            switch (chapterIndex % 4)
            {
                case 0: return GeometryMazeUIKit.SkyAccent;
                case 1: return GeometryMazeUIKit.CoralSpin;
                case 2: return GeometryMazeUIKit.AmberSwitch;
                default: return GeometryMazeUIKit.EmeraldPlay;
            }
        }

        private static string ExtractMechanicBadge(GeometryMazeLevelData lvl)
        {
            if (lvl == null) return string.Empty;
            if (lvl.levelNumber > 0 && lvl.levelNumber % 5 == 0) return "BOSS";
            if (lvl.hasSecondBall && lvl.requireColorMatchedGoals) return "MATCH";
            if (lvl.portalPairs != null && lvl.portalPairs.Count > 0) return "PORTAL";
            if (lvl.breakableWalls != null && lvl.breakableWalls.Count > 0) return "CHALK";
            if (lvl.rotatingBridges != null && lvl.rotatingBridges.Count > 0) return "SPINNER";
            if (lvl.oneWayGates != null && lvl.oneWayGates.Count > 0) return "VALVE";
            if (lvl.slingshots != null && lvl.slingshots.Count > 0) return "SLING";
            if (lvl.hasSecondBall) return "2-BALL";
            if (lvl.timeTrialLimit > 0f) return "TRIAL";
            if (lvl.magnets != null && lvl.magnets.Count > 0) return "MAGNET";
            if (lvl.pendulums != null && lvl.pendulums.Count > 0) return "COMPASS";
            if (lvl.switchGates != null && lvl.switchGates.Count > 0) return "SWITCH";
            if (lvl.obstacles != null && lvl.obstacles.Count > 0) return "SLIDER";
            if (lvl.eraserBumpers != null && lvl.eraserBumpers.Count > 0) return "BOUNCE";
            if (lvl.surfaceZones != null && lvl.surfaceZones.Count > 0) return "SPEED";
            return string.Empty;
        }

        private static void PinToTopCenter(RectTransform rt, Vector2? pos = null)
        {
            if (rt == null) return;
            Vector2 targetPos = pos ?? rt.anchoredPosition;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = targetPos;
        }

        private static void StretchWithPadding(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private void EnsureHeaderGuideButton(Transform headerParent)
        {
            if (headerParent == null) return;

            if (headerParent is RectTransform hdrRt)
            {
                hdrRt.anchorMin = new Vector2(0f, 1f);
                hdrRt.anchorMax = new Vector2(1f, 1f);
                hdrRt.pivot = new Vector2(0.5f, 1f);
                hdrRt.anchoredPosition = Vector2.zero;
                hdrRt.sizeDelta = new Vector2(0f, 104f);
            }

            Image hdrBg = headerParent.GetComponent<Image>();
            if (hdrBg != null) { hdrBg.enabled = false; hdrBg.raycastTarget = false; }
            Transform oldDiv = headerParent.Find("HeaderDivider");
            if (oldDiv != null) oldDiv.gameObject.SetActive(false);

            Sprite pill = sprites.pill9Slice != null ? sprites.pill9Slice : cachedPill9Slice;
            Sprite starSpr = sprites.star != null ? sprites.star : cachedStarSprite;
            Sprite circleSpr = sprites.circleSoft != null ? sprites.circleSoft : cachedCircleSoft;
            TMP_FontAsset fnt = font != null ? font : cachedFont;

            if (headerParent.Find("BrandStarsCapsule") == null)
            {
                for (int i = headerParent.childCount - 1; i >= 0; i--)
                {
                    GeometryMazeUIKit.DestroyObjectCompat(headerParent.GetChild(i).gameObject);
                }

                // 1. Left Floating Frosted Capsule (Brand + Stars)
                GameObject brandShadow = GeometryMazeUIKit.CreateCard(headerParent, "BrandCapsuleShadow", new Vector2(-294f, -6f), new Vector2(360f, 78f), pill, new Color(0.05f, 0.09f, 0.16f, 0.14f), raycastTarget: false);
                GeometryMazeUIKit.ConfigureSlicedImage(brandShadow.GetComponent<Image>(), pill, new Vector2(360f, 78f));

                GameObject brandCap = GeometryMazeUIKit.CreateCard(headerParent, "BrandStarsCapsule", new Vector2(-296f, -2f), new Vector2(360f, 78f), pill, new Color(0.992f, 0.980f, 0.945f, 0.95f), raycastTarget: false);
                brandCapsuleBg = brandCap.GetComponent<Image>();
                GeometryMazeUIKit.ConfigureSlicedImage(brandCapsuleBg, pill, new Vector2(360f, 78f));

                brandTitleText = GeometryMazeUIKit.CreateText(brandCap.transform, "TitleText", "GEOMETRY BOX", new Vector2(0f, 16f), new Vector2(316f, 34f), 27f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, fnt);
                GeometryMazeUIKit.CreateImage(brandCap.transform, "StarIcon", new Vector2(-143f, -15f), new Vector2(28f, 28f), starSpr, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
                starsHeaderText = GeometryMazeUIKit.CreateText(brandCap.transform, "StarsText", "0 / 60", new Vector2(18f, -15f), new Vector2(280f, 32f), 23f, new Color(0.84f, 0.56f, 0.08f, 1f), TextAlignmentOptions.Left, fnt);

                headerStickerBadgeBg = GeometryMazeUIKit.CreateImage(brandCap.transform, "HeaderStickerBadge", new Vector2(142f, -6f), new Vector2(44f, 44f), circleSpr, GeometryMazeUIKit.SkyAccent, true, raycastTarget: false);
                headerStickerBadgeBg.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
                headerStickerBadgeStar = GeometryMazeUIKit.CreateImage(headerStickerBadgeBg.transform, "Star", Vector2.zero, new Vector2(29f, 29f), starSpr, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
                headerStickerBadgeBg.gameObject.SetActive(false);

                // 2. Center Floating Capsule (Coins + AD) — leaves gap at x=-34 for FPS pill
                GameObject coinShadow = GeometryMazeUIKit.CreateCard(headerParent, "CoinsCapsuleShadow", new Vector2(182f, -6f), new Vector2(272f, 78f), pill, new Color(0.05f, 0.09f, 0.16f, 0.14f), raycastTarget: false);
                GeometryMazeUIKit.ConfigureSlicedImage(coinShadow.GetComponent<Image>(), pill, new Vector2(272f, 78f));

                GameObject coinPill = GeometryMazeUIKit.CreateCard(headerParent, "CoinsAdPill", new Vector2(180f, -2f), new Vector2(272f, 78f), pill, new Color(0.94f, 0.99f, 0.95f, 0.95f), raycastTarget: true);
                coinsCapsuleBg = coinPill.GetComponent<Image>();
                GeometryMazeUIKit.ConfigureSlicedImage(coinsCapsuleBg, pill, new Vector2(272f, 78f));
                headerCoinBtn = coinPill.AddComponent<Button>();
                headerCoinBtn.targetGraphic = coinsCapsuleBg;

                GeometryMazeUIKit.CreateImage(coinPill.transform, "CoinIcon", new Vector2(-104f, 0f), new Vector2(36f, 36f), circleSpr, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
                GeometryMazeUIKit.CreateImage(coinPill.transform, "CoinCore", new Vector2(-104f, 0f), new Vector2(20f, 20f), circleSpr, new Color(0.80f, 0.54f, 0.06f, 1f), true, raycastTarget: false);
                GeometryMazeUIKit.CreateImage(coinPill.transform, "CoinGlint", new Vector2(-109f, 5f), new Vector2(8f, 8f), circleSpr, new Color(1f, 0.96f, 0.72f, 0.9f), true, raycastTarget: false);
                coinsHeaderText = GeometryMazeUIKit.CreateText(coinPill.transform, "CoinsValue", "100", new Vector2(-24f, 0f), new Vector2(114f, 46f), 28f, new Color(0.08f, 0.34f, 0.20f, 1f), TextAlignmentOptions.Left, fnt);

                GameObject adTag = GeometryMazeUIKit.CreateCard(coinPill.transform, "AdTag", new Vector2(76f, 0f), new Vector2(104f, 52f), pill, GeometryMazeUIKit.EmeraldPlay, raycastTarget: false);
                GeometryMazeUIKit.CreateText(adTag.transform, "AdLabel", "+100 AD", Vector2.zero, new Vector2(98f, 42f), 20f, Color.white, TextAlignmentOptions.Center, fnt);

                // 3. Right Floating Micro Capsules (Guide ? + Settings)
                headerGuideBtn = GeometryMazeUIKit.CreateButton(headerParent, "GuideBtn", "?", new Vector2(364f, -2f), new Vector2(76f, 76f), pill, new Color(0.86f, 0.94f, 1.0f, 0.96f), GeometryMazeUIKit.SkyAccent, 38f, fnt, out _);
                guideBtnBg = headerGuideBtn.GetComponent<Image>();

                headerSettingsBtn = GeometryMazeUIKit.CreateButton(headerParent, "SettingsBtn", "", new Vector2(454f, -2f), new Vector2(76f, 76f), pill, new Color(0.94f, 0.95f, 0.97f, 0.96f), GeometryMazeUIKit.InkDark, 32f, fnt, out _);
                settingsBtnBg = headerSettingsBtn.GetComponent<Image>();
                GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Bar1", new Vector2(0f, 12f), new Vector2(36f, 5f), pill, GeometryMazeUIKit.InkDark, false, raycastTarget: false);
                GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Dot1", new Vector2(9f, 12f), new Vector2(11f, 11f), circleSpr, GeometryMazeUIKit.SkyAccent, true, raycastTarget: false);
                GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Bar2", new Vector2(0f, 0f), new Vector2(36f, 5f), pill, GeometryMazeUIKit.InkDark, false, raycastTarget: false);
                GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Dot2", new Vector2(-9f, 0f), new Vector2(11f, 11f), circleSpr, GeometryMazeUIKit.CoralSpin, true, raycastTarget: false);
                GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Bar3", new Vector2(0f, -12f), new Vector2(36f, 5f), pill, GeometryMazeUIKit.InkDark, false, raycastTarget: false);
                GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Dot3", new Vector2(6f, -12f), new Vector2(11f, 11f), circleSpr, GeometryMazeUIKit.EmeraldPlay, true, raycastTarget: false);
            }
            else
            {
                CacheMapThemeSurfaceRefs();
            }

            ApplyEquippedMapThemeStyling();
            if (headerGuideBtn != null && guideBtnBg != null)
            {
                // Ensures sticker emblem syncs on header builds too
            }
            if (brandCapsuleBg != null && headerStickerBadgeBg == null)
            {
                Sprite badgeCircle = sprites.circleSoft != null ? sprites.circleSoft : cachedCircleSoft;
                Sprite badgeStar = sprites.star != null ? sprites.star : cachedStarSprite;
                if (badgeCircle != null && badgeStar != null)
                {
                    headerStickerBadgeBg = GeometryMazeUIKit.CreateImage(brandCapsuleBg.transform, "HeaderStickerBadge", new Vector2(142f, -6f), new Vector2(44f, 44f), badgeCircle, GeometryMazeUIKit.SkyAccent, true, raycastTarget: false);
                    headerStickerBadgeBg.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
                    headerStickerBadgeStar = GeometryMazeUIKit.CreateImage(headerStickerBadgeBg.transform, "Star", Vector2.zero, new Vector2(29f, 29f), badgeStar, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
                    headerStickerBadgeBg.gameObject.SetActive(false);
                }
            }
        }

        private void RefreshHeaderStickerEmblem(int totalStars)
        {
            if (headerStickerBadgeBg == null) return;
            bool hasSticker = GeometryMazeCosmetics.TryGetEquippedSticker(totalStars, out StickerBadgeDefinition st);
            headerStickerBadgeBg.gameObject.SetActive(hasSticker);
            if (hasSticker)
            {
                headerStickerBadgeBg.color = st.secondaryColor;
                if (headerStickerBadgeStar != null) headerStickerBadgeStar.color = st.accentColor;
            }
        }

        private void CacheMapThemeSurfaceRefs()
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;
            if (deskFrameBg == null) deskFrameBg = root.Find("NotebookStaticBgCanvas/DeskFrameBg")?.GetComponent<Image>();
            Transform gpTr = root.Find("NotebookStaticBgCanvas/NotebookBgClip/GraphPaperBg");
            if (gpTr != null)
            {
                if (graphPaperRawBg == null) graphPaperRawBg = gpTr.GetComponent<RawImage>();
                if (graphPaperImageBg == null) graphPaperImageBg = gpTr.GetComponent<Image>();
            }

            Transform hdr = root.Find("NotebookSheet/TopNotebookHeader");
            if (hdr != null)
            {
                Transform bc = hdr.Find("BrandStarsCapsule");
                if (bc != null)
                {
                    if (brandCapsuleBg == null) brandCapsuleBg = bc.GetComponent<Image>();
                    if (brandTitleText == null) brandTitleText = bc.Find("TitleText")?.GetComponent<TMP_Text>();
                    if (starsHeaderText == null) starsHeaderText = bc.Find("StarsText")?.GetComponent<TMP_Text>();
                    if (headerStickerBadgeBg == null) headerStickerBadgeBg = bc.Find("HeaderStickerBadge")?.GetComponent<Image>();
                    if (headerStickerBadgeStar == null && headerStickerBadgeBg != null) headerStickerBadgeStar = headerStickerBadgeBg.transform.Find("Star")?.GetComponent<Image>();
                }
                Transform cp = hdr.Find("CoinsAdPill");
                if (cp != null)
                {
                    if (coinsCapsuleBg == null) coinsCapsuleBg = cp.GetComponent<Image>();
                    if (headerCoinBtn == null) headerCoinBtn = cp.GetComponent<Button>();
                    if (coinsHeaderText == null) coinsHeaderText = cp.Find("CoinsValue")?.GetComponent<TMP_Text>();
                }
                if (headerGuideBtn == null) headerGuideBtn = hdr.Find("GuideBtn")?.GetComponent<Button>();
                if (guideBtnBg == null && headerGuideBtn != null) guideBtnBg = headerGuideBtn.GetComponent<Image>();
                if (headerSettingsBtn == null) headerSettingsBtn = hdr.Find("SettingsBtn")?.GetComponent<Button>();
                if (settingsBtnBg == null && headerSettingsBtn != null) settingsBtnBg = headerSettingsBtn.GetComponent<Image>();
            }
            if (rulerDockBg == null) rulerDockBg = root.Find("NotebookSheet/SchoolRulerDock")?.GetComponent<Image>();
            Transform bar = root.Find("NotebookSheet/ModeFeatureBar");
            if (bar != null)
            {
                if (featureShieldBtn == null) featureShieldBtn = bar.Find("ShieldHeaderBtn")?.GetComponent<Button>();
                if (featureShieldBg == null && featureShieldBtn != null) featureShieldBg = featureShieldBtn.GetComponent<Image>();
                if (featureShieldCountLabel == null && featureShieldBtn != null) featureShieldCountLabel = featureShieldBtn.transform.Find("CountLabel")?.GetComponent<TMP_Text>();
            }
        }

        private void ApplyEquippedMapThemeStyling()
        {
            CacheMapThemeSurfaceRefs();
            RefreshHeaderStickerEmblem(GeometryMazeProgress.TotalStarsEarnedQuick);
            UiThemeDefinition uiTheme = GeometryMazeCosmetics.GetEquippedUiTheme();
            bool isCyber = GeometryMazeCosmetics.IsCyberUiActive;

            if (deskFrameBg != null)
            {
                deskFrameBg.color = isCyber ? uiTheme.deskFrameColor : new Color(0.92f, 0.88f, 0.85f, 1f);
            }

            Sprite classicGrid = sprites.graphPaper != null
                ? sprites.graphPaper
                : (cachedGraphPaperSprite != null ? cachedGraphPaperSprite : GeometryMazeRuntimeSprites.GetGraphPaperSprite());
            Sprite cyberGrid = sprites.cyberGraphPaper != null
                ? sprites.cyberGraphPaper
                : (cachedCyberGraphPaperSprite != null ? cachedCyberGraphPaperSprite : GeometryMazeRuntimeSprites.GetCyberGraphPaperSprite());

            Sprite activeGrid = isCyber ? cyberGrid : classicGrid;
            if (graphPaperRawBg != null)
            {
                if (activeGrid != null && activeGrid.texture != null)
                {
                    graphPaperRawBg.texture = activeGrid.texture;
                }
                graphPaperRawBg.color = Color.white;
            }
            if (graphPaperImageBg != null)
            {
                if (activeGrid != null) graphPaperImageBg.sprite = activeGrid;
                graphPaperImageBg.color = Color.white;
            }

            Transform root = panelRoot != null ? panelRoot.transform : transform;
            Transform bgClip = root.Find("NotebookStaticBgCanvas/NotebookBgClip");
            if (bgClip != null)
            {
                Color lineCol = isCyber ? uiTheme.marginLineColor : new Color(0.88f, 0.28f, 0.34f, 0.44f);
                Image r1 = bgClip.Find("RedMarginLine")?.GetComponent<Image>();
                Image r2 = bgClip.Find("RedMarginLine2")?.GetComponent<Image>();
                Image t1 = bgClip.Find("TopRedMarginLine1")?.GetComponent<Image>();
                Image t2 = bgClip.Find("TopRedMarginLine2")?.GetComponent<Image>();
                Image wash = bgClip.Find("TopMarginTintWash")?.GetComponent<Image>();
                if (r1 != null) r1.color = lineCol;
                if (r2 != null) r2.color = new Color(lineCol.r, lineCol.g, lineCol.b, lineCol.a * 0.72f);
                if (t1 != null) t1.color = new Color(lineCol.r, lineCol.g, lineCol.b, lineCol.a * 1.12f);
                if (t2 != null) t2.color = new Color(lineCol.r, lineCol.g, lineCol.b, lineCol.a * 0.75f);
                if (wash != null) wash.color = isCyber ? new Color(0.03f, 0.08f, 0.17f, 0.46f) : new Color(0.99f, 0.96f, 0.88f, 0.28f);

                Transform statTr = bgClip.Find("NotebookMarginStationery");
                if (statTr != null)
                {
                    TintImageIfExists(statTr, "BgProtractorProp", isCyber ? new Color(0.28f, 0.82f, 1.0f, 0.24f) : new Color(0.18f, 0.44f, 0.78f, 0.22f));
                    TintImageIfExists(statTr, "BgSetSquareProp", isCyber ? new Color(0.32f, 0.88f, 1.0f, 0.28f) : new Color(0.88f, 0.96f, 1f, 0.36f));
                    TintImageIfExists(statTr, "BgScaleProp", isCyber ? new Color(0.24f, 0.48f, 0.76f, 0.56f) : new Color(1f, 0.96f, 0.86f, 0.68f));
                    TintImageIfExists(statTr, "BgEraserProp", isCyber ? new Color(0.68f, 0.80f, 0.96f, 0.72f) : new Color(1f, 1f, 1f, 0.90f));
                    TintImageIfExists(statTr, "BgPencilProp", isCyber ? new Color(0.74f, 0.84f, 0.96f, 0.72f) : new Color(1f, 1f, 1f, 0.92f));
                    TintImageIfExists(statTr, "BgSharpenerProp", isCyber ? new Color(0.54f, 0.82f, 1.0f, 0.78f) : new Color(1f, 1f, 1f, 0.90f));
                }
            }

            Sprite pill = sprites.pill9Slice != null ? sprites.pill9Slice : cachedPill9Slice;
            Transform hdr = root.Find("NotebookSheet/TopNotebookHeader");
            if (hdr != null)
            {
                StyleCapsuleRimOrShadow(hdr.Find("BrandCapsuleShadow"), new Vector2(-296f, -2f), new Vector2(360f, 78f), new Vector2(-294f, -6f), isCyber, uiTheme.capsuleBorderColor, pill);
                StyleCapsuleRimOrShadow(hdr.Find("CoinsCapsuleShadow"), new Vector2(180f, -2f), new Vector2(272f, 78f), new Vector2(182f, -6f), isCyber, uiTheme.capsuleBorderColor, pill);
            }

            Transform bar = root.Find("NotebookSheet/ModeFeatureBar");
            if (bar != null)
            {
                StyleCapsuleRimOrShadow(bar.Find("ShieldCapsuleShadow"), new Vector2(302f, 0f), new Vector2(342f, 66f), new Vector2(304f, -4f), isCyber, uiTheme.capsuleBorderColor, pill);
            }

            if (brandCapsuleBg != null)
            {
                brandCapsuleBg.color = isCyber ? uiTheme.capsuleBgColor : new Color(0.992f, 0.980f, 0.945f, 0.95f);
            }
            if (brandTitleText != null)
            {
                brandTitleText.color = isCyber ? uiTheme.primaryInkColor : GeometryMazeUIKit.InkDark;
            }
            if (starsHeaderText != null)
            {
                starsHeaderText.color = isCyber ? new Color(0.99f, 0.80f, 0.24f, 1f) : new Color(0.84f, 0.56f, 0.08f, 1f);
            }
            if (coinsCapsuleBg != null)
            {
                coinsCapsuleBg.color = isCyber ? uiTheme.capsuleBgColor : new Color(0.94f, 0.99f, 0.95f, 0.95f);
            }
            if (coinsHeaderText != null)
            {
                coinsHeaderText.color = isCyber ? new Color(0.43f, 0.91f, 0.72f, 1f) : new Color(0.08f, 0.34f, 0.20f, 1f);
            }
            if (guideBtnBg != null)
            {
                guideBtnBg.color = isCyber ? uiTheme.capsuleBgColor : new Color(0.86f, 0.94f, 1.0f, 0.96f);
                TMP_Text qTxt = guideBtnBg.GetComponentInChildren<TMP_Text>(true);
                if (qTxt != null) qTxt.color = isCyber ? new Color(0.42f, 0.92f, 1f, 1f) : GeometryMazeUIKit.SkyAccent;
            }
            if (settingsBtnBg != null)
            {
                settingsBtnBg.color = isCyber ? uiTheme.capsuleBgColor : new Color(0.94f, 0.95f, 0.97f, 0.96f);
            }
            if (headerSettingsBtn != null)
            {
                Color barCol = isCyber ? new Color(0.75f, 0.92f, 1f, 1f) : GeometryMazeUIKit.InkDark;
                for (int b = 1; b <= 3; b++)
                {
                    Image barImg = headerSettingsBtn.transform.Find($"Bar{b}")?.GetComponent<Image>();
                    if (barImg != null) barImg.color = barCol;
                }
            }
            if (featureShieldBg != null)
            {
                featureShieldBg.color = isCyber ? uiTheme.capsuleBgColor : new Color(0.08f, 0.24f, 0.44f, 0.96f);
            }

            if (rulerDockBg != null)
            {
                rulerDockBg.color = isCyber ? uiTheme.rulerDockColor : Color.white;
                Transform cyberRim = rulerDockBg.transform.Find("CyberDockTopRim");
                if (cyberRim == null && isCyber)
                {
                    Image rimImg = GeometryMazeUIKit.CreateImage(rulerDockBg.transform, "CyberDockTopRim", Vector2.zero, Vector2.zero, null, uiTheme.capsuleBorderColor, false, raycastTarget: false);
                    rimImg.rectTransform.anchorMin = new Vector2(0f, 1f);
                    rimImg.rectTransform.anchorMax = new Vector2(1f, 1f);
                    rimImg.rectTransform.pivot = new Vector2(0.5f, 1f);
                    rimImg.rectTransform.anchoredPosition = Vector2.zero;
                    rimImg.rectTransform.sizeDelta = new Vector2(0f, 3f);
                }
                else if (cyberRim != null)
                {
                    cyberRim.gameObject.SetActive(isCyber);
                    Image rimImg = cyberRim.GetComponent<Image>();
                    if (rimImg != null && isCyber) rimImg.color = uiTheme.capsuleBorderColor;
                }
            }
            if (rulerJumpBtn != null)
            {
                Image jImg = rulerJumpBtn.GetComponent<Image>();
                if (jImg != null) jImg.color = isCyber ? uiTheme.capsuleBgColor : new Color(1f, 0.98f, 0.92f, 0.90f);
                TMP_Text icon = rulerJumpBtn.transform.Find("Icon")?.GetComponent<TMP_Text>();
                if (icon != null) icon.color = isCyber ? new Color(0.40f, 0.90f, 1f, 1f) : GeometryMazeUIKit.SkyAccent;
                if (rulerLvlText != null) rulerLvlText.color = isCyber ? uiTheme.primaryInkColor : GeometryMazeUIKit.InkDark;
            }

            if (pathGraphic != null)
            {
                pathGraphic.SetThemeColors(isCyber, mapConfig);
            }
            for (int i = 0; i < chapterDividers.Count; i++)
            {
                ConfigureChapterDividerVisual(chapterDividers[i]);
            }
            if (nodes.Count > 0)
            {
                RefreshAllNodes();
            }
        }

        private static void TintImageIfExists(Transform parent, string name, Color col)
        {
            if (parent == null) return;
            Image img = parent.Find(name)?.GetComponent<Image>();
            if (img != null) img.color = col;
        }

        private static void StyleCapsuleRimOrShadow(
            Transform tr,
            Vector2 cyberPos,
            Vector2 baseSize,
            Vector2 classicShadowPos,
            bool isCyber,
            Color cyberRimCol,
            Sprite pill)
        {
            if (tr is not RectTransform rt) return;
            Vector2 targetSize = isCyber ? baseSize + new Vector2(5f, 5f) : baseSize;
            rt.anchoredPosition = isCyber ? cyberPos : classicShadowPos;
            rt.sizeDelta = targetSize;
            Image img = tr.GetComponent<Image>();
            if (img != null)
            {
                img.color = isCyber ? cyberRimCol : new Color(0.05f, 0.09f, 0.16f, 0.14f);
                if (pill != null) GeometryMazeUIKit.ConfigureSlicedImage(img, pill, targetSize);
            }
        }

        public void ApplyResponsiveLayout()
        {
            ApplySafeAreaPadding();
        }

        private void ApplySafeAreaPadding()
        {
            if (panelRoot == null) return;
            GeometryMazeUIKit.GetRootCanvasSize(panelRoot.transform, out Vector2 canvasSize);
            GeometryMazeUIKit.GetSafeAreaInsets(panelRoot.transform, out float leftInset, out float bottomInset, out float rightInset, out float topInset);

            const float MaxNotebookWidth = 1084f;
            float leftPad = 22f + leftInset;
            float rightPad = 22f + rightInset;
            if (canvasSize.x - (leftPad + rightPad) > MaxNotebookWidth)
            {
                float centeredPad = (canvasSize.x - MaxNotebookWidth) * 0.5f;
                leftPad = Mathf.Max(leftPad, centeredPad);
                rightPad = Mathf.Max(rightPad, centeredPad);
            }

            float bottomPad = 20f + bottomInset;
            float topPad = 16f + topInset;

            Transform shadow = panelRoot.transform.Find("NotebookStaticBgCanvas/NotebookShadow");
            if (shadow is RectTransform shadowRt) StretchWithPadding(shadowRt, leftPad, bottomPad, rightPad, topPad);

            Transform bgClip = panelRoot.transform.Find("NotebookStaticBgCanvas/NotebookBgClip");
            if (bgClip is RectTransform bgRt)
            {
                StretchWithPadding(bgRt, leftPad, bottomPad, rightPad, topPad);
                Transform redLine = bgClip.Find("RedMarginLine");
                if (redLine is RectTransform rRt)
                {
                    rRt.anchorMin = new Vector2(0f, 0f);
                    rRt.anchorMax = new Vector2(0f, 1f);
                    rRt.pivot = new Vector2(0.5f, 0.5f);
                    rRt.offsetMin = new Vector2(86f, 0f);
                    rRt.offsetMax = new Vector2(89f, 0f);
                }
                Transform redLine2 = bgClip.Find("RedMarginLine2");
                if (redLine2 is RectTransform r2Rt)
                {
                    r2Rt.anchorMin = new Vector2(0f, 0f);
                    r2Rt.anchorMax = new Vector2(0f, 1f);
                    r2Rt.pivot = new Vector2(0.5f, 0.5f);
                    r2Rt.offsetMin = new Vector2(92f, 0f);
                    r2Rt.offsetMax = new Vector2(94.5f, 0f);
                }
                for (int i = 0; i < 20; i++)
                {
                    Transform holeTr = bgClip.Find($"SpiralHole_{i}");
                    if (holeTr is RectTransform hRt)
                    {
                        hRt.anchorMin = new Vector2(0f, 1f);
                        hRt.anchorMax = new Vector2(0f, 1f);
                        hRt.pivot = new Vector2(0.5f, 0.5f);
                        hRt.anchoredPosition = new Vector2(44f, -120f - i * 120f);
                    }
                    Transform ringTr = bgClip.Find($"SpiralRing_{i}");
                    if (ringTr is RectTransform ringRt)
                    {
                        ringRt.anchorMin = new Vector2(0f, 1f);
                        ringRt.anchorMax = new Vector2(0f, 1f);
                        ringRt.pivot = new Vector2(0.5f, 0.5f);
                        ringRt.anchoredPosition = new Vector2(24f, -120f - i * 120f);
                    }
                }
            }

            Transform nb = panelRoot.transform.Find("NotebookSheet");
            if (nb is RectTransform nbRt) StretchWithPadding(nbRt, leftPad, bottomPad, rightPad, topPad);
        }

        private void EnsureScrollHitCatchers()
        {
            if (scrollViewportRt == null && panelRoot != null)
            {
                scrollViewportRt = panelRoot.transform.Find("NotebookSheet/ZigzagViewport") as RectTransform;
            }
            if (scrollViewportRt != null)
            {
                var vpRay = scrollViewportRt.GetComponent<NonDrawingRaycastGraphic>();
                if (vpRay != null)
                {
                    vpRay.raycastTarget = true;
                    vpRay.raycastPadding = new Vector4(-24f, 0f, -24f, 0f);
                    if (vpRay.canvasRenderer != null) vpRay.canvasRenderer.cullTransparentMesh = false;
                    vpRay.SetVerticesDirty();
                }

                if (scrollContent == null)
                {
                    scrollContent = scrollViewportRt.Find("ZigzagContent") as RectTransform;
                }
            }

            if (scrollContent != null)
            {
                Transform existingHit = scrollContent.Find("ScrollContentHitBg");
                Image hitImg;
                if (existingHit == null)
                {
                    GameObject hitObj = new GameObject("ScrollContentHitBg");
                    hitObj.transform.SetParent(scrollContent, false);
                    hitObj.transform.SetAsFirstSibling();
                    RectTransform hrt = hitObj.AddComponent<RectTransform>();
                    StretchWithPadding(hrt, -24f, 0f, -24f, 0f);
                    hitImg = hitObj.AddComponent<Image>();
                }
                else
                {
                    existingHit.SetAsFirstSibling();
                    hitImg = GeometryMazeUIKit.GetOrAddComponent<Image>(existingHit.gameObject);
                }
                hitImg.color = new Color(0f, 0f, 0f, 0.004f);
                hitImg.raycastTarget = true;
                hitImg.maskable = true;
                if (hitImg.canvasRenderer != null) hitImg.canvasRenderer.cullTransparentMesh = false;
            }
        }

        private static SpriteBundle EnsureSpriteFallbacks(SpriteBundle b)
        {
            if (b.graphPaper == null) b.graphPaper = GeometryMazeRuntimeSprites.GetGraphPaperSprite();
            if (b.cyberGraphPaper == null) b.cyberGraphPaper = GeometryMazeRuntimeSprites.GetCyberGraphPaperSprite();
            if (b.spinWheel == null) b.spinWheel = GeometryMazeRuntimeSprites.GetSpinWheelSprite();
            if (b.pill9Slice == null) b.pill9Slice = GeometryMazeRuntimeSprites.GetPillSprite();
            if (b.dottedRing == null) b.dottedRing = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            if (b.rulerDock == null) b.rulerDock = GeometryMazeRuntimeSprites.GetRulerDockSprite();
            if (b.setSquare == null) b.setSquare = GeometryMazeRuntimeSprites.GetSetSquareSprite();
            if (b.pitShieldIcon == null) b.pitShieldIcon = GeometryMazeRuntimeSprites.GetPitShieldIconSprite();
            if (b.schoolPencil == null) b.schoolPencil = GeometryMazeRuntimeSprites.GetSchoolPencilSprite();
            if (b.schoolSharpener == null) b.schoolSharpener = GeometryMazeRuntimeSprites.GetSchoolSharpenerSprite();
            return b;
        }
    }
}
