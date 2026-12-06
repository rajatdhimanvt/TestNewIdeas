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
        [SerializeField] private Button headerSettingsBtn;
        [SerializeField] private Button rulerJumpBtn;
        [SerializeField] private Button rulerSpinBtn;
        [SerializeField] private Button rulerShieldBtn;
        [SerializeField] private NodeVisual activeHeroNode;

        [SerializeField] private Button featureDailyBtn;
        [SerializeField] private Button featureEndlessBtn;
        [SerializeField] private Button featureShopBtn;
        [SerializeField] private TMP_Text featureDailyLabel;
        [SerializeField] private TMP_Text featureEndlessLabel;

        [SerializeField] private Sprite cachedCircleSoft;
        [SerializeField] private Sprite cachedCard9Slice;
        [SerializeField] private Sprite cachedPill9Slice;
        [SerializeField] private Sprite cachedStarSprite;
        [SerializeField] private Sprite cachedChromeBallSprite;
        [SerializeField] private Sprite cachedEraserSprite;
        [SerializeField] private Sprite cachedSetSquareSprite;
        [SerializeField] private Sprite cachedMagnetSprite;
        [SerializeField] private Sprite cachedProtractorSprite;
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

        public GameObject PanelRoot => panelRoot;
        public GeometryMazeLevelCatalog Catalog => catalog;
        public GeometryMazeMapConfig MapConfig => mapConfig;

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

            Transform existing = canvasRoot.Find("LevelsMapPanel");
            if (existing != null)
            {
                DestroyImmediate(existing.gameObject);
            }
            ClearTrackingLists();
            panelRoot = null;

            BuildMapHierarchy(canvasRoot);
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
                Transform existing = transform.Find("LevelsMapPanel");
                if (existing != null) panelRoot = existing.gameObject;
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
            if (mapConfig != null)
            {
                pathGraphic?.ApplyStyleFromConfig(mapConfig);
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
            Action onStartEndless = null)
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

            if (runtimeInitialized) return;
            runtimeInitialized = true;

            if (panelRoot == null && canvasRoot != null)
            {
                Transform existing = canvasRoot.Find("LevelsMapPanel");
                if (existing != null) panelRoot = existing.gameObject;
            }

            if (panelRoot == null)
            {
                BuildMapHierarchy(canvasRoot);
            }
            else
            {
                Transform nb = panelRoot.transform.Find("NotebookSheet");
                if (nb != null) EnsureModeFeatureBar(nb);
            }

            BindRuntimeCallbacks();

            if (Application.isPlaying && spinFreeBadge != null)
            {
                spinFreeBadge.transform.DOKill();
                spinFreeBadge.transform.localScale = Vector3.one;
                spinFreeBadge.transform.DOScale(1.09f, 0.65f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(spinFreeBadge);
            }

            GeometryMazeProgress.OnProgressChanged -= RefreshStatsLabels;
            GeometryMazeProgress.OnProgressChanged += RefreshStatsLabels;
        }

        public void ShowAndRefresh(GeometryMazeLevelCatalog levelCatalog, int unlockedCount, bool autoFocusUnlocked = true)
        {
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

            int coins = GeometryMazeProgress.Coins;
            if (coins != lastRefreshedCoins && coinsHeaderText != null)
            {
                lastRefreshedCoins = coins;
                coinsHeaderText.text = $"{coins:N0}";
            }

            int shields = GeometryMazeProgress.Shields;
            if (shields != lastRefreshedShields && rulerShieldText != null)
            {
                lastRefreshedShields = shields;
                rulerShieldText.text = $"SHIELD ({shields})";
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
                featureDailyLabel.text = dailyDone
                    ? $"DAILY DONE ({dStreak}d)"
                    : "DAILY MAZE • +150";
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
            if (coinsHeaderText != null) coinsHeaderText.text = "100";
            if (rulerShieldText != null) rulerShieldText.text = "SHIELD (1)";
            if (rulerLvlText != null)
            {
                int totalLvls = catalog != null ? catalog.LevelCount : 15;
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
            sprites = EnsureSpriteFallbacks(sprites);
            font = font != null ? font : (cachedFont != null ? cachedFont : TMP_Settings.defaultFontAsset);
        }

        private void BuildMapHierarchy(Transform canvasRoot)
        {
            panelRoot = GeometryMazeUIKit.CreateFullScreenPanel(canvasRoot, "LevelsMapPanel");

            // 1. Static Background Sub-Canvas (builds mesh ONCE, zero per-frame rebuilds!)
            GameObject staticBgCanvas = GeometryMazeUIKit.CreateFullScreenPanel(panelRoot.transform, "NotebookStaticBgCanvas");
            GeometryMazeUIKit.EnsureSubCanvas(staticBgCanvas, needsRaycaster: false);

            Image deskBg = GeometryMazeUIKit.CreateImage(staticBgCanvas.transform, "DeskFrameBg", Vector2.zero, Vector2.zero, sprites.deskWood, new Color(0.92f, 0.88f, 0.85f, 1f), false, raycastTarget: false);
            StretchWithPadding(deskBg.rectTransform, 0f, 0f, 0f, 0f);

            GameObject notebookShadow = GeometryMazeUIKit.CreateCard(staticBgCanvas.transform, "NotebookShadow", new Vector2(8f, -10f), Vector2.zero, sprites.card9Slice, new Color(0f, 0f, 0f, 0.35f), raycastTarget: false);
            StretchWithPadding(notebookShadow.GetComponent<RectTransform>(), 18f, 16f, 18f, 14f);

            GameObject notebookBgClip = GeometryMazeUIKit.CreateFullScreenPanel(staticBgCanvas.transform, "NotebookBgClip");
            RectTransform nbBgRt = notebookBgClip.GetComponent<RectTransform>();
            StretchWithPadding(nbBgRt, 18f, 16f, 18f, 14f);
            notebookBgClip.AddComponent<RectMask2D>();

            BuildGraphPaperBackground(notebookBgClip.transform);

            GeometryMazeUIKit.CreateImage(notebookBgClip.transform, "RedMarginLine", new Vector2(-426f, 0f), new Vector2(4f, 1920f), null, new Color(0.88f, 0.32f, 0.36f, 0.32f), false, raycastTarget: false);
            BuildSpiralBindingRings(notebookBgClip.transform);

            // 2. Interactive & Scrolling Notebook Layers
            GameObject notebookObj = GeometryMazeUIKit.CreateFullScreenPanel(panelRoot.transform, "NotebookSheet");
            RectTransform nbRt = notebookObj.GetComponent<RectTransform>();
            StretchWithPadding(nbRt, 18f, 16f, 18f, 14f);

            BuildScrollArea(notebookObj.transform);
            BuildTopHeader(notebookObj.transform);
            EnsureModeFeatureBar(notebookObj.transform);
            BuildBottomRulerDock(notebookObj.transform);
        }

        private void EnsureModeFeatureBar(Transform notebookParent)
        {
            if (notebookParent == null) return;
            Transform existingBar = notebookParent.Find("ModeFeatureBar");
            if (existingBar != null)
            {
                featureDailyBtn = existingBar.Find("DailyBtn")?.GetComponent<Button>();
                featureEndlessBtn = existingBar.Find("EndlessBtn")?.GetComponent<Button>();
                featureShopBtn = existingBar.Find("ShopBtn")?.GetComponent<Button>();
                featureDailyLabel = featureDailyBtn != null ? featureDailyBtn.GetComponentInChildren<TMP_Text>(true) : null;
                featureEndlessLabel = featureEndlessBtn != null ? featureEndlessBtn.GetComponentInChildren<TMP_Text>(true) : null;
            }
            else
            {
                GameObject bar = GeometryMazeUIKit.CreateCard(notebookParent, "ModeFeatureBar", Vector2.zero, Vector2.zero, null, new Color(0.965f, 0.945f, 0.895f, 0.96f), raycastTarget: true);
                GeometryMazeUIKit.EnsureSubCanvas(bar, needsRaycaster: true);
                RectTransform rt = bar.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -114f);
                rt.sizeDelta = new Vector2(0f, 84f);

                Image div = GeometryMazeUIKit.CreateImage(bar.transform, "FeatureDivider", Vector2.zero, Vector2.zero, null, new Color(0.14f, 0.22f, 0.36f, 0.14f), false, raycastTarget: false);
                div.rectTransform.anchorMin = new Vector2(0f, 0f);
                div.rectTransform.anchorMax = new Vector2(1f, 0f);
                div.rectTransform.pivot = new Vector2(0.5f, 0f);
                div.rectTransform.anchoredPosition = Vector2.zero;
                div.rectTransform.sizeDelta = new Vector2(0f, 3f);

                Sprite pill = sprites.pill9Slice != null ? sprites.pill9Slice : cachedPill9Slice;
                TMP_FontAsset fnt = font != null ? font : cachedFont;

                featureDailyBtn = GeometryMazeUIKit.CreateButton(bar.transform, "DailyBtn", "DAILY MAZE • +150", new Vector2(-334f, 0f), new Vector2(296f, 60f), pill, GeometryMazeUIKit.EmeraldPlay, Color.white, 20f, fnt, out featureDailyLabel);
                featureEndlessBtn = GeometryMazeUIKit.CreateButton(bar.transform, "EndlessBtn", "ENDLESS • BEST 0", new Vector2(0f, 0f), new Vector2(296f, 60f), pill, GeometryMazeUIKit.SkyAccent, Color.white, 20f, fnt, out featureEndlessLabel);
                featureShopBtn = GeometryMazeUIKit.CreateButton(bar.transform, "ShopBtn", "SKINS & BOXES", new Vector2(334f, 0f), new Vector2(296f, 60f), pill, GeometryMazeUIKit.AmberSwitch, Color.white, 20f, fnt, out _);
            }

            if (scrollViewportRt == null)
            {
                scrollViewportRt = notebookParent.Find("ZigzagViewport") as RectTransform;
            }
            if (scrollViewportRt != null)
            {
                scrollViewportRt.offsetMax = new Vector2(0f, -198f);
            }
        }

        private void BuildGraphPaperBackground(Transform parent)
        {
            if (sprites.graphPaper != null && !sprites.graphPaper.packed && sprites.graphPaper.texture != null && sprites.graphPaper.texture.wrapMode == TextureWrapMode.Repeat)
            {
                GameObject rawObj = new GameObject("GraphPaperBg");
                rawObj.transform.SetParent(parent, false);
                RawImage raw = rawObj.AddComponent<RawImage>();
                raw.texture = sprites.graphPaper.texture;
                raw.raycastTarget = false;
                float texW = Mathf.Max(128f, sprites.graphPaper.texture.width);
                float texH = Mathf.Max(128f, sprites.graphPaper.texture.height);
                raw.uvRect = new Rect(0f, 0f, 1044f / (texW * 0.87f), 1890f / (texH * 0.87f));
                StretchWithPadding(raw.rectTransform, 0f, 0f, 0f, 0f);
                return;
            }

            Image paperBg = GeometryMazeUIKit.CreateImage(parent, "GraphPaperBg", Vector2.zero, Vector2.zero, sprites.graphPaper, Color.white, false, raycastTarget: false);
            paperBg.type = Image.Type.Tiled;
            paperBg.pixelsPerUnitMultiplier = 1.15f;
            StretchWithPadding(paperBg.rectTransform, 0f, 0f, 0f, 0f);
        }

        private void OnDestroy()
        {
            GeometryMazeProgress.OnProgressChanged -= RefreshStatsLabels;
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
            GameObject header = GeometryMazeUIKit.CreateCard(parent, "TopNotebookHeader", Vector2.zero, Vector2.zero, null, new Color(0.988f, 0.975f, 0.938f, 0.96f), raycastTarget: true);
            GeometryMazeUIKit.EnsureSubCanvas(header, needsRaycaster: true);
            RectTransform hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = Vector2.zero;
            hRt.sizeDelta = new Vector2(0f, 114f);

            Image div = GeometryMazeUIKit.CreateImage(header.transform, "HeaderDivider", Vector2.zero, Vector2.zero, null, new Color(0.14f, 0.22f, 0.36f, 0.14f), false, raycastTarget: false);
            div.rectTransform.anchorMin = new Vector2(0f, 0f);
            div.rectTransform.anchorMax = new Vector2(1f, 0f);
            div.rectTransform.pivot = new Vector2(0.5f, 0f);
            div.rectTransform.anchoredPosition = Vector2.zero;
            div.rectTransform.sizeDelta = new Vector2(0f, 3f);

            GeometryMazeUIKit.CreateText(header.transform, "TitleText", "GEOMETRY BOX", new Vector2(-262f, 18f), new Vector2(360f, 46f), 38f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            GeometryMazeUIKit.CreateImage(header.transform, "StarIcon", new Vector2(-426f, -24f), new Vector2(26f, 26f), sprites.star, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
            starsHeaderText = GeometryMazeUIKit.CreateText(header.transform, "StarsText", "0 / 45", new Vector2(-248f, -24f), new Vector2(316f, 34f), 23f, new Color(0.84f, 0.56f, 0.08f, 1f), TextAlignmentOptions.Left, font);

            GameObject coinPill = GeometryMazeUIKit.CreateCard(header.transform, "CoinsAdPill", new Vector2(198f, 0f), new Vector2(284f, 68f), sprites.pill9Slice, new Color(0.86f, 0.96f, 0.89f, 1f), raycastTarget: true);
            headerCoinBtn = coinPill.AddComponent<Button>();
            headerCoinBtn.targetGraphic = coinPill.GetComponent<Image>();

            GeometryMazeUIKit.CreateImage(coinPill.transform, "CoinIcon", new Vector2(-104f, 0f), new Vector2(36f, 36f), sprites.circleSoft, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(coinPill.transform, "CoinCore", new Vector2(-104f, 0f), new Vector2(20f, 20f), sprites.circleSoft, new Color(0.80f, 0.54f, 0.06f, 1f), true, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(coinPill.transform, "CoinGlint", new Vector2(-109f, 5f), new Vector2(8f, 8f), sprites.circleSoft, new Color(1f, 0.96f, 0.72f, 0.9f), true, raycastTarget: false);
            coinsHeaderText = GeometryMazeUIKit.CreateText(coinPill.transform, "CoinsValue", "100", new Vector2(-24f, 0f), new Vector2(122f, 42f), 25f, new Color(0.08f, 0.34f, 0.20f, 1f), TextAlignmentOptions.Left, font);

            GameObject adTag = GeometryMazeUIKit.CreateCard(coinPill.transform, "AdTag", new Vector2(76f, 0f), new Vector2(104f, 46f), sprites.pill9Slice, GeometryMazeUIKit.EmeraldPlay, raycastTarget: false);
            GeometryMazeUIKit.CreateText(adTag.transform, "AdLabel", "+100 AD", Vector2.zero, new Vector2(98f, 40f), 19f, Color.white, TextAlignmentOptions.Center, font);

            headerSettingsBtn = GeometryMazeUIKit.CreateButton(header.transform, "SettingsBtn", "", new Vector2(422f, 0f), new Vector2(74f, 74f), sprites.pill9Slice, new Color(0.89f, 0.91f, 0.94f, 1f), GeometryMazeUIKit.InkDark, 30f, font, out _);
            GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Bar1", new Vector2(0f, 11f), new Vector2(34f, 4.5f), sprites.pill9Slice, GeometryMazeUIKit.InkDark, false, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Dot1", new Vector2(8f, 11f), new Vector2(10f, 10f), sprites.circleSoft, GeometryMazeUIKit.SkyAccent, true, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Bar2", new Vector2(0f, 0f), new Vector2(34f, 4.5f), sprites.pill9Slice, GeometryMazeUIKit.InkDark, false, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Dot2", new Vector2(-8f, 0f), new Vector2(10f, 10f), sprites.circleSoft, GeometryMazeUIKit.CoralSpin, true, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Bar3", new Vector2(0f, -11f), new Vector2(34f, 4.5f), sprites.pill9Slice, GeometryMazeUIKit.InkDark, false, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(headerSettingsBtn.transform, "Dot3", new Vector2(5f, -11f), new Vector2(10f, 10f), sprites.circleSoft, GeometryMazeUIKit.EmeraldPlay, true, raycastTarget: false);
        }

        private void BuildScrollArea(Transform parent)
        {
            GameObject viewport = new GameObject("ZigzagViewport");
            viewport.transform.SetParent(parent, false);
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(0f, 152f);
            vpRt.offsetMax = new Vector2(0f, -198f);
            scrollViewportRt = vpRt;

            GeometryMazeUIKit.EnsureSubCanvas(viewport, needsRaycaster: true);

            var vpRay = viewport.AddComponent<GeometryMazeUIKit.NonDrawingRaycastGraphic>();
            vpRay.raycastTarget = true;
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
        }

        private void BuildBottomRulerDock(Transform parent)
        {
            GameObject ruler = GeometryMazeUIKit.CreateCard(parent, "SchoolRulerDock", Vector2.zero, Vector2.zero, sprites.rulerDock, Color.white, raycastTarget: true);
            GeometryMazeUIKit.EnsureSubCanvas(ruler, needsRaycaster: true);
            RectTransform rRt = ruler.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0f);
            rRt.anchorMax = new Vector2(1f, 0f);
            rRt.pivot = new Vector2(0.5f, 0f);
            rRt.anchoredPosition = Vector2.zero;
            rRt.sizeDelta = new Vector2(0f, 152f);

            float[] xs = { -308f, 0f, 308f };
            Vector2 btnSize = new Vector2(276f, 108f);

            rulerJumpBtn = GeometryMazeUIKit.CreateButton(ruler.transform, "RulerActiveBtn", "", new Vector2(xs[0], -10f), btnSize, sprites.btn9Slice, new Color(1f, 0.98f, 0.92f, 0.90f), GeometryMazeUIKit.InkDark, 20f, font, out _);
            GeometryMazeUIKit.CreateText(rulerJumpBtn.transform, "Icon", "ACTIVE", new Vector2(0f, 20f), new Vector2(236f, 34f), 21f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Center, font);
            rulerLvlText = GeometryMazeUIKit.CreateText(rulerJumpBtn.transform, "Sub", "LVL 1/15", new Vector2(0f, -18f), new Vector2(236f, 36f), 25f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);

            rulerSpinBtn = GeometryMazeUIKit.CreateButton(ruler.transform, "RulerSpinBtn", "", new Vector2(xs[1], -10f), btnSize, sprites.btn9Slice, GeometryMazeUIKit.CoralSpin, Color.white, 20f, font, out _);
            GeometryMazeUIKit.CreateText(rulerSpinBtn.transform, "Label", "SPIN", new Vector2(0f, -28f), new Vector2(220f, 32f), 23f, Color.white, TextAlignmentOptions.Center, font);

            GameObject spinAnimLayer = new GameObject("SpinAnimLayer");
            spinAnimLayer.transform.SetParent(rulerSpinBtn.transform, false);
            RectTransform saRt = spinAnimLayer.AddComponent<RectTransform>();
            saRt.anchorMin = Vector2.zero;
            saRt.anchorMax = Vector2.one;
            saRt.offsetMin = Vector2.zero;
            saRt.offsetMax = Vector2.zero;
            GeometryMazeUIKit.EnsureSubCanvas(spinAnimLayer, needsRaycaster: false);

            Image wheelIcon = GeometryMazeUIKit.CreateImage(spinAnimLayer.transform, "WheelIcon", new Vector2(0f, 16f), new Vector2(52f, 52f), sprites.spinWheel, Color.white, true, raycastTarget: false);
            miniSpinWheelIcon = wheelIcon.transform;

            spinFreeBadge = GeometryMazeUIKit.CreateCard(spinAnimLayer.transform, "FreeBadge", new Vector2(88f, 44f), new Vector2(84f, 32f), sprites.pill9Slice, GeometryMazeUIKit.EmeraldPlay, raycastTarget: false);
            GeometryMazeUIKit.CreateText(spinFreeBadge.transform, "Txt", "FREE", Vector2.zero, new Vector2(78f, 28f), 17f, Color.white, TextAlignmentOptions.Center, font);

            rulerShieldBtn = GeometryMazeUIKit.CreateButton(ruler.transform, "RulerShieldBtn", "", new Vector2(xs[2], -10f), btnSize, sprites.btn9Slice, GeometryMazeUIKit.SkyAccent, Color.white, 20f, font, out _);
            GeometryMazeUIKit.CreateText(rulerShieldBtn.transform, "Icon", "REVIVE", new Vector2(0f, 20f), new Vector2(236f, 34f), 21f, new Color(0.84f, 0.96f, 1f, 1f), TextAlignmentOptions.Center, font);
            rulerShieldText = GeometryMazeUIKit.CreateText(rulerShieldBtn.transform, "Sub", "SHIELD (1)", new Vector2(0f, -18f), new Vector2(236f, 36f), 23f, Color.white, TextAlignmentOptions.Center, font);
        }

        private void BuildSpiralBindingRings(Transform notebookParent)
        {
            for (int i = 0; i < 14; i++)
            {
                float y = 780f - i * 120f;
                GameObject ring = GeometryMazeUIKit.CreateCard(notebookParent, $"SpiralRing_{i}", new Vector2(-494f, y), new Vector2(46f, 16f), sprites.pill9Slice, new Color(0.52f, 0.57f, 0.64f, 1f), raycastTarget: false);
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
            if (ch != null && ch.hasEndGift)
            {
                BuildMilestoneGift(afterLevelNum, positions[lastGlobalIdx] + ch.endGiftOffsetFromLastNode, ch.giftBonusCoins, ch.giftBonusShields);
            }
            else if (ch == null && (afterLevelNum == 5 || afterLevelNum == 10))
            {
                Vector2 offset = afterLevelNum == 5 ? new Vector2(272f, -45f) : new Vector2(-265f, -45f);
                BuildMilestoneGift(afterLevelNum, positions[lastGlobalIdx] + offset, 0, 1);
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

        private void BuildMilestoneGift(int afterLevel, Vector2 pos, int customCoins, int customShields)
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
                customCoins = customCoins,
                customShields = Mathf.Max(1, customShields),
                item = giftItem
            });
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
                int bonusCoinsCfg = g.customCoins;
                int bonusShieldsCfg = Mathf.Max(1, g.customShields);
                GameObject gObj = g.item.gameObject;

                g.item.button.onClick.RemoveAllListeners();
                g.item.button.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    if (GeometryMazeProgress.CanClaimMilestoneGift(afterLvl, lastUnlockedCount))
                    {
                        GeometryMazeProgress.ClaimMilestoneGift(afterLvl, out int bonusCoins, out int awardedShields, bonusCoinsCfg, bonusShieldsCfg);
                        GeometryMazeAudio.PlayGoalWin();
                        GeometryMazeHaptics.TriggerSuccess();
                        manager?.NotifyBannerToast($"MILESTONE GIFT! +{bonusCoins} COINS & +{awardedShields} SHIELD!");
                        RefreshAllNodes();
                        RefreshStatsLabels();
                    }
                    else if (GeometryMazeProgress.IsMilestoneGiftClaimed(afterLvl))
                    {
                        manager?.NotifyBannerToast("GIFT ALREADY CLAIMED!");
                    }
                    else
                    {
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
                GeometryMazeAudio.PlayClick();
                if (idx < nodes.Count && nodes[idx].item != null)
                {
                    nodes[idx].item.transform.DOShakePosition(0.32f, new Vector3(12f, 0f, 0f), 14).SetUpdate(true);
                }
                manager?.NotifyBannerToast($"CLEAR LEVEL {idx} TO UNLOCK!");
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
            pathGraphic?.SetUnlockedCount(lastUnlockedCount);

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
                bool ready = GeometryMazeProgress.CanClaimMilestoneGift(g.afterLevel, lastUnlockedCount);
                g.item.ApplyVisualState(claimed, ready, g.customShields, readyCol, lockedCol, claimedCol, activeTxtCol, claimedTxtCol, ref g.wasReady);
            }

            activeHeroNode?.item?.StopPlayPulse();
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
            switch (chapterIndex % 3)
            {
                case 0: return GeometryMazeUIKit.SkyAccent;
                case 1: return GeometryMazeUIKit.CoralSpin;
                default: return GeometryMazeUIKit.AmberSwitch;
            }
        }

        private static string ExtractMechanicBadge(GeometryMazeLevelData lvl)
        {
            if (lvl == null) return string.Empty;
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

        private static SpriteBundle EnsureSpriteFallbacks(SpriteBundle b)
        {
            if (b.graphPaper == null) b.graphPaper = GeometryMazeRuntimeSprites.GetGraphPaperSprite();
            if (b.spinWheel == null) b.spinWheel = GeometryMazeRuntimeSprites.GetSpinWheelSprite();
            if (b.pill9Slice == null) b.pill9Slice = GeometryMazeRuntimeSprites.GetPillSprite();
            if (b.dottedRing == null) b.dottedRing = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            if (b.rulerDock == null) b.rulerDock = GeometryMazeRuntimeSprites.GetRulerDockSprite();
            if (b.setSquare == null) b.setSquare = GeometryMazeRuntimeSprites.GetSetSquareSprite();
            return b;
        }
    }
}
