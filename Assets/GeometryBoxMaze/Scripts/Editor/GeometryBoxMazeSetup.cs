#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GeometryBoxMaze.Editor
{
    /// <summary>
    /// Complete one-click scene, prefab, sprite, and 5-level asset generator for
    /// the standalone Geometry Box Tilt Maze mini-game under Assets/GeometryBoxMaze/.
    /// Menu: Tools -> Geometry Box Maze -> Build Scene & Assets.
    /// </summary>
    [InitializeOnLoad]
    public static class GeometryBoxMazeSetup
    {
        public const string ROOT_FOLDER = "Assets/GeometryBoxMaze";
        public const string SCENES_FOLDER = "Assets/GeometryBoxMaze/Scenes";
        public const string PREFABS_FOLDER = "Assets/GeometryBoxMaze/Prefabs";
        public const string UI_PANELS_PREFAB_FOLDER = "Assets/GeometryBoxMaze/Prefabs/UI Panels";
        public const string MAP_PREFABS_FOLDER = "Assets/GeometryBoxMaze/Prefabs/Map";
        public const string DATA_FOLDER = "Assets/GeometryBoxMaze/Data";
        public const string RESOURCES_FOLDER = "Assets/GeometryBoxMaze/Resources";
        public const string CHAPTERS_FOLDER = "Assets/GeometryBoxMaze/Data/Chapters";
        public const string SCENE_PATH = "Assets/GeometryBoxMaze/Scenes/GeometryBoxMaze.unity";
        public const string BALL_PREFAB_PATH = "Assets/GeometryBoxMaze/Prefabs/GeometryBall.prefab";
        public const string CATALOG_PATH = "Assets/GeometryBoxMaze/Data/GeometryMazeLevelCatalog.asset";
        public const string SHOP_CATALOG_PATH = "Assets/GeometryBoxMaze/Resources/GeometryMazeShopCatalog.asset";
        public const string MAP_CONFIG_PATH = "Assets/GeometryBoxMaze/Data/GeometryMazeMapConfig.asset";
        public const string LEVEL_NODE_PREFAB_PATH = "Assets/GeometryBoxMaze/Prefabs/Map/LevelNode.prefab";
        public const string CHAPTER_DIVIDER_PREFAB_PATH = "Assets/GeometryBoxMaze/Prefabs/Map/ChapterDivider.prefab";
        public const string MILESTONE_GIFT_PREFAB_PATH = "Assets/GeometryBoxMaze/Prefabs/Map/MilestoneGift.prefab";

        static GeometryBoxMazeSetup()
        {
            EditorApplication.delayCall += AutoBuildInitialAssetsAndSceneOnce;
        }

        private static void AutoBuildInitialAssetsAndSceneOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("GeometryBoxMaze_InitialBuildV19", false)) return;
            SessionState.SetBool("GeometryBoxMaze_InitialBuildV19", true);

            EnsureBuildSettingsScenes();

            Scene previousScene = SceneManager.GetActiveScene();
            string previousPath = previousScene.path;

            bool needsMazeUpgrade = !File.Exists("Assets/GeometryBoxMaze/Sprites/Desk_Wood_Bg.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Eraser_Bumper.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Gold_Pin.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Acrylic_Lid_Glare.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Magnet_Tile.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Compass_Pendulum.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Speed_Strip.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Sticky_Strip.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Breakable_Chalk_Wall.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/OneWay_Valve_Gate.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Phone_Tilt_Icon.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Hand_Pointer_Icon.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/UI_GraphPaper_Bg.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/Geometry_SpinWheel.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/UI_DottedRing.png")
                                    || !File.Exists("Assets/GeometryBoxMaze/Sprites/UI_RulerDock.png")
                                    || !File.Exists($"{CHAPTERS_FOLDER}/GeometryMazeChapter_04.asset")
                                    || !File.Exists(SHOP_CATALOG_PATH)
                                    || !File.Exists(MAP_CONFIG_PATH)
                                    || !File.Exists(LEVEL_NODE_PREFAB_PATH)
                                    || !File.Exists(CHAPTER_DIVIDER_PREFAB_PATH)
                                    || !File.Exists(MILESTONE_GIFT_PREFAB_PATH);
            if (!needsMazeUpgrade && File.Exists(MAP_CONFIG_PATH))
            {
                GeometryMazeMapConfig existingCfg = AssetDatabase.LoadAssetAtPath<GeometryMazeMapConfig>(MAP_CONFIG_PATH);
                if (existingCfg == null || (existingCfg.compactCircleScale <= 1.01f && existingCfg.rowStepY < 290f))
                {
                    needsMazeUpgrade = true;
                }
            }
            if (!needsMazeUpgrade && File.Exists(CATALOG_PATH))
            {
                GeometryMazeLevelCatalog existingCat = AssetDatabase.LoadAssetAtPath<GeometryMazeLevelCatalog>(CATALOG_PATH);
                GeometryMazeLevelData lvl1 = existingCat != null ? existingCat.GetLevelByIndex(0) : null;
                if (existingCat == null || existingCat.LevelCount < 20 || !existingCat.HasChapters || lvl1 == null || lvl1.walls == null || lvl1.walls.Count < 6)
                {
                    needsMazeUpgrade = true;
                }
            }
            bool sceneMissingCore = !File.Exists(SCENE_PATH);
            bool sceneNeedsInPlacePanelUpgrade = false;
            bool prefabsNeedInitialSync = false;

            if (!sceneMissingCore)
            {
                string sceneRaw = File.ReadAllText(SCENE_PATH);
                bool hasPerPanelScene = sceneRaw.Contains("topHudBar:")
                    && sceneRaw.Contains("workshopShopPanel:")
                    && sceneRaw.Contains("BrandStarsCapsule")
                    && sceneRaw.Contains("TopRedMarginLine1")
                    && sceneRaw.Contains("RulerShopBtn")
                    && sceneRaw.Contains("HudGuideBtn")
                    && sceneRaw.Contains("HeroRescueBanner")
                    && sceneRaw.Contains("TabUiThemesBtn")
                    && sceneRaw.Contains("MusicBtn");
                if (!hasPerPanelScene)
                {
                    if (sceneRaw.Contains("GameplayHUDPanel"))
                    {
                        sceneNeedsInPlacePanelUpgrade = true;
                    }
                    else
                    {
                        needsMazeUpgrade = true;
                    }
                }
                else
                {
                    string hudPrefabPath = $"{UI_PANELS_PREFAB_FOLDER}/GameplayHUDPanel.prefab";
                    prefabsNeedInitialSync = !File.Exists(hudPrefabPath) || !File.ReadAllText(hudPrefabPath).Contains("topHudBar:");
                }
            }

            if (needsMazeUpgrade || sceneMissingCore || !File.Exists(CATALOG_PATH) || !File.Exists(BALL_PREFAB_PATH))
            {
                if (previousScene.isDirty)
                {
                    GeometryBoxSpriteGenerator.GenerateAllSprites();
                    EnsureCampaignLevelsAndCatalog();
                    Debug.LogWarning("[GeometryBoxMazeSetup] Updated sprites & 20 levels; active scene has unsaved changes — run 'Tools -> Geometry Box Maze -> 1. Build Scene & All Assets' to rebuild scene.");
                    return;
                }
                bool shouldRestorePrevious = !string.IsNullOrEmpty(previousPath) && previousPath != SCENE_PATH;
                BuildSceneAndAllAssets(openResultScene: !shouldRestorePrevious);
                if (shouldRestorePrevious)
                {
                    EditorSceneManager.OpenScene(previousPath);
                }
                return;
            }

            if (sceneNeedsInPlacePanelUpgrade)
            {
                if (previousScene.isDirty)
                {
                    Debug.LogWarning("[GeometryBoxMazeSetup] GeometryBoxMaze.unity needs per-panel upgrade; save changes and run 'Tools -> Geometry Box Maze -> 8. Upgrade Open Scene Panels (Keep Edits)'.");
                    return;
                }
                bool shouldRestorePrevious = !string.IsNullOrEmpty(previousPath) && previousPath != SCENE_PATH;
                UpgradeExistingScenePanelsInPlace(SCENE_PATH, preserveExistingLayout: true, openResultScene: !shouldRestorePrevious);
                if (shouldRestorePrevious)
                {
                    EditorSceneManager.OpenScene(previousPath);
                }
                return;
            }

            if (prefabsNeedInitialSync && !previousScene.isDirty)
            {
                bool shouldRestorePrevious = !string.IsNullOrEmpty(previousPath) && previousPath != SCENE_PATH;
                if (previousPath != SCENE_PATH) EditorSceneManager.OpenScene(SCENE_PATH);
                GeometryMazeUI mazeUI = Object.FindAnyObjectByType<GeometryMazeUI>(FindObjectsInactive.Include);
                if (mazeUI != null)
                {
                    SaveUIPanelPrefabs(mazeUI.transform);
                    AssetDatabase.SaveAssets();
                }
                if (shouldRestorePrevious) EditorSceneManager.OpenScene(previousPath);
                return;
            }

            // Repair chapter banner stretch overrides / null catalog reference on existing GeometryBoxMaze.unity without wiping user assets
            if (!previousScene.isDirty && File.Exists(SCENE_PATH) && File.ReadAllText(SCENE_PATH).Contains("2679452152295248561"))
            {
                bool shouldRestorePrevious = !string.IsNullOrEmpty(previousPath) && previousPath != SCENE_PATH;
                RebuildZigzagMapInOpenScene();
                if (shouldRestorePrevious)
                {
                    EditorSceneManager.OpenScene(previousPath);
                }
                return;
            }

            if (previousPath == SCENE_PATH && !previousScene.isDirty)
            {
                RepairOpenSceneCatalogIfNeeded(previousScene);
            }
            else if (File.ReadAllText(SCENE_PATH).Contains("levelCatalog: {fileID: 0}") && !previousScene.isDirty)
            {
                EditorSceneManager.OpenScene(SCENE_PATH);
                RepairOpenSceneCatalogIfNeeded(SceneManager.GetActiveScene());
                if (!string.IsNullOrEmpty(previousPath) && previousPath != SCENE_PATH)
                {
                    EditorSceneManager.OpenScene(previousPath);
                }
            }
        }

        private static void EnsureBuildSettingsScenes()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool changed = false;
            string[] required = { "Assets/Game/Scene/GameTest.unity", SCENE_PATH };
            foreach (string path in required)
            {
                if (!File.Exists(path)) continue;
                int idx = scenes.FindIndex(s => s.path == path);
                if (idx < 0)
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                    changed = true;
                }
                else if (!scenes[idx].enabled)
                {
                    scenes[idx].enabled = true;
                    changed = true;
                }
            }
            if (changed)
            {
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }

        private static void RepairOpenSceneCatalogIfNeeded(Scene scene)
        {
            GeometryMazeManager mgr = Object.FindAnyObjectByType<GeometryMazeManager>(FindObjectsInactive.Include);
            if (mgr == null) return;

            SerializedObject mgrSo = new SerializedObject(mgr);
            SerializedProperty catProp = mgrSo.FindProperty("levelCatalog");
            if (catProp != null && catProp.objectReferenceValue == null)
            {
                GeometryMazeLevelCatalog catalog = EnsureCampaignLevelsAndCatalog();
                catProp.objectReferenceValue = catalog;
                mgrSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(mgr);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[GeometryBoxMazeSetup] Repaired LevelCatalog reference in GeometryBoxMaze.unity!");
            }
        }

        public static void BuildBatchMode()
        {
            BuildSceneAndAllAssets(openResultScene: false);
        }

        [MenuItem("Tools/Geometry Box Maze/1. Build Scene & All Assets")]
        public static void BuildMenuAction()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.isDirty && active.path != SCENE_PATH)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
            }
            BuildSceneAndAllAssets(openResultScene: true);
        }

        [MenuItem("Tools/Geometry Box Maze/2. Open GeometryBoxMaze Scene")]
        public static void OpenSceneAction()
        {
            if (!File.Exists(SCENE_PATH))
            {
                BuildMenuAction();
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(SCENE_PATH);
            }
        }

        [MenuItem("Tools/Geometry Box Maze/4. Rebuild Zigzag Map in Scene")]
        public static void RebuildZigzagMapAction()
        {
            RebuildZigzagMapInOpenScene();
        }

        [MenuItem("Tools/Geometry Box Maze/5. Reset Map Prefabs to Default")]
        public static void ResetMapPrefabsAction()
        {
            EnsureFolder(PREFABS_FOLDER);
            EnsureFolder(MAP_PREFABS_FOLDER);
            EnsureMapPrefabs(forceOverwrite: true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            RebuildZigzagMapInOpenScene();
            Debug.Log("[GeometryBoxMazeSetup] Reset LevelNode, ChapterDivider & MilestoneGift prefabs and rebuilt map.");
        }

        [MenuItem("Tools/Geometry Box Maze/6. Select Shop Catalog (Skins & Themes)")]
        public static void SelectShopCatalogAction()
        {
            EnsureFolder(ROOT_FOLDER);
            EnsureFolder(RESOURCES_FOLDER);
            GeometryMazeShopCatalog shopCat = EnsureShopCatalogAsset();
            AssetDatabase.SaveAssets();
            Selection.activeObject = shopCat;
            EditorGUIUtility.PingObject(shopCat);
        }

        [MenuItem("Tools/Geometry Box Maze/7. Export UI Panel Prefabs")]
        public static void ExportUIPanelPrefabsAction()
        {
            GeometryMazeUI mazeUI = Object.FindAnyObjectByType<GeometryMazeUI>(FindObjectsInactive.Include);
            if (mazeUI == null && File.Exists(SCENE_PATH) && !Application.isPlaying)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(SCENE_PATH);
                mazeUI = Object.FindAnyObjectByType<GeometryMazeUI>(FindObjectsInactive.Include);
            }
            if (mazeUI == null)
            {
                Debug.LogWarning("[GeometryBoxMazeSetup] GeometryMazeUI not found in scene. Run '1. Build Scene & All Assets' first.");
                return;
            }
            SaveUIPanelPrefabs(mazeUI.transform);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[GeometryBoxMazeSetup] Exported UI panel prefabs to '{UI_PANELS_PREFAB_FOLDER}'.");
        }

        [MenuItem("Tools/Geometry Box Maze/8. Upgrade Open Scene Panels (Keep Edits)")]
        public static void UpgradeOpenScenePanelsAction()
        {
            Scene active = SceneManager.GetActiveScene();
            string targetPath = !string.IsNullOrEmpty(active.path) && Object.FindAnyObjectByType<GeometryMazeUI>(FindObjectsInactive.Include) != null
                ? active.path
                : SCENE_PATH;
            UpgradeExistingScenePanelsInPlace(targetPath, preserveExistingLayout: true, openResultScene: true);
        }

        public static void UpgradeExistingScenePanelsInPlace(string scenePath, bool preserveExistingLayout, bool openResultScene)
        {
            if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath))
            {
                BuildSceneAndAllAssets(openResultScene);
                return;
            }

            Scene active = SceneManager.GetActiveScene();
            if (active.path != scenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(scenePath);
            }

            GeometryMazeUI mazeUI = Object.FindAnyObjectByType<GeometryMazeUI>(FindObjectsInactive.Include);
            if (mazeUI == null)
            {
                BuildSceneAndAllAssets(openResultScene);
                return;
            }

            GeometryBoxSpriteGenerator.GenerateAllSprites();
            EnsureMapPrefabs(forceOverwrite: false);
            GeometryMazeMapConfig mapConfig = EnsureMapConfigAsset(out _);
            GeometryMazeShopCatalog shopCatalog = EnsureShopCatalogAsset();
            GeometryMazeCosmetics.SetCatalog(shopCatalog);
            GeometryMazeLevelCatalog catalog = EnsureCampaignLevelsAndCatalog();
            EnsureBuildSettingsScenes();

            Sprite cardSprite = GeometryBoxSpriteGenerator.LoadSprite("UI_Card_9Slice.png");
            Sprite btnSprite = GeometryBoxSpriteGenerator.LoadSprite("UI_Button_9Slice.png");
            Sprite starSprite = GeometryBoxSpriteGenerator.LoadSprite("Star_Icon.png");
            Sprite circleSprite = GeometryBoxSpriteGenerator.LoadSprite("Circle_Soft.png");
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("BallMerge/UI/LilitaOne SDF");
            if (font == null) font = TMP_Settings.defaultFontAsset;

            SerializedObject uiSo = new SerializedObject(mazeUI);
            SetPropIfNull(uiSo, "uiFont", font);
            SetPropIfNull(uiSo, "circleSprite", circleSprite);
            SetPropIfNull(uiSo, "uiCardSprite", cardSprite);
            SetPropIfNull(uiSo, "uiButtonSprite", btnSprite);
            SetPropIfNull(uiSo, "starSprite", starSprite);
            SetPropIfNull(uiSo, "deskWoodSprite", GeometryBoxSpriteGenerator.LoadSprite("Desk_Wood_Bg.png"));
            SetPropIfNull(uiSo, "graphPaperSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_GraphPaper_Bg.png"));
            SetPropIfNull(uiSo, "pillSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_Pill_9Slice.png"));
            SetPropIfNull(uiSo, "dottedRingSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_DottedRing.png"));
            SetPropIfNull(uiSo, "rulerDockSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_RulerDock.png"));
            SetPropIfNull(uiSo, "setSquareSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_SetSquare.png"));
            SetPropIfNull(uiSo, "chromeBallSprite", GeometryBoxSpriteGenerator.LoadSprite("Chrome_Steel_Ball.png"));
            SetPropIfNull(uiSo, "eraserSprite", GeometryBoxSpriteGenerator.LoadSprite("Eraser_Bumper.png"));
            SetPropIfNull(uiSo, "magnetSprite", GeometryBoxSpriteGenerator.LoadSprite("Magnet_Tile.png"));
            SetPropIfNull(uiSo, "protractorSprite", GeometryBoxSpriteGenerator.LoadSprite("Protractor_Watermark.png"));
            SetPropIfNull(uiSo, "spinWheelSprite", GeometryBoxSpriteGenerator.LoadSprite("Geometry_SpinWheel.png"));
            SetPropIfNull(uiSo, "wheelPointerSprite", GeometryBoxSpriteGenerator.LoadSprite("Geometry_WheelPointer.png"));
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            mazeUI.SetExtraTutorialSprites(
                GeometryBoxSpriteGenerator.LoadSprite("Goal_Pocket.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Hole_Pit.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Gold_Pin.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Breakable_Chalk_Wall.png"),
                GeometryBoxSpriteGenerator.LoadSprite("OneWay_Valve_Gate.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Phone_Tilt_Icon.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Hand_Pointer_Icon.png"));

            mazeUI.SetExtraBoardPreviewSprites(
                GeometryBoxSpriteGenerator.LoadSprite("Tray_Plastic_Base.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Maze_Wall_Segment.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Box_Hinge.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Box_Clasp.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Ruler_Edge.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Acrylic_Lid_Glare.png"),
                GeometryBoxSpriteGenerator.LoadSprite("UI_PitShield_Icon.png"),
                GeometryBoxSpriteGenerator.LoadSprite("School_Pencil.png"),
                GeometryBoxSpriteGenerator.LoadSprite("School_Sharpener.png"),
                GeometryBoxSpriteGenerator.LoadSprite("UI_CyberGraphPaper_Bg.png"));

            Shader maskShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/GeometryBoxMaze/Shaders/GeometryMaze_SpotlightMask.shader");
            if (maskShader == null) maskShader = Resources.Load<Shader>("GeometryBoxMaze/Shaders/GeometryMaze_SpotlightMask");

            mazeUI.BuildSceneUIPreBaked(catalog, font, circleSprite, mapConfig, shopCatalog, maskShader, preserveExistingLayout);
            RepairOpenSceneCatalogIfNeeded(SceneManager.GetActiveScene());
            SaveUIPanelPrefabs(mazeUI.transform);

            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[GeometryBoxMazeSetup] Upgraded UI per-panel scripts in-place inside '{scenePath}' while preserving scene edits.");
        }

        public static void RebuildZigzagMapInOpenScene()
        {
            AssetDatabase.SaveAssets();
            GeometryMazeZigzagMapView mapView = Object.FindAnyObjectByType<GeometryMazeZigzagMapView>(FindObjectsInactive.Include);
            if (mapView == null && File.Exists(SCENE_PATH))
            {
                if (Application.isPlaying) return;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(SCENE_PATH);
                mapView = Object.FindAnyObjectByType<GeometryMazeZigzagMapView>(FindObjectsInactive.Include);
            }
            if (mapView == null)
            {
                if (!Application.isPlaying) BuildSceneAndAllAssets(openResultScene: true);
                return;
            }

            mapView.RebuildMapFromConfigInEditor();
            if (!Application.isPlaying)
            {
                EditorSceneManager.SaveScene(mapView.gameObject.scene);
                SceneView.RepaintAll();
            }
            Debug.Log("[GeometryBoxMazeSetup] Rebuilt Zigzag Map in scene from Catalog, Chapters, MapConfig & Prefabs.");
        }

        public static void BuildSceneAndAllAssets(bool openResultScene)
        {
            EnsureFolder(ROOT_FOLDER);
            EnsureFolder(SCENES_FOLDER);
            EnsureFolder(PREFABS_FOLDER);
            EnsureFolder(MAP_PREFABS_FOLDER);
            EnsureFolder(DATA_FOLDER);
            EnsureFolder(RESOURCES_FOLDER);
            EnsureFolder(CHAPTERS_FOLDER);
            EnsureBuildSettingsScenes();

            // 1. Generate nostalgic geometry-box sprites
            GeometryBoxSpriteGenerator.GenerateAllSprites();

            Sprite ballSprite = GeometryBoxSpriteGenerator.LoadSprite("Chrome_Steel_Ball.png");
            Sprite ballGlintSprite = GeometryBoxSpriteGenerator.LoadSprite("Chrome_Ball_Glint.png");
            Sprite shadowSprite = GeometryBoxSpriteGenerator.LoadSprite("Ball_Shadow.png");
            Sprite deskWoodSprite = GeometryBoxSpriteGenerator.LoadSprite("Desk_Wood_Bg.png");
            Sprite traySprite = GeometryBoxSpriteGenerator.LoadSprite("Tray_Plastic_Base.png");
            Sprite wallSprite = GeometryBoxSpriteGenerator.LoadSprite("Maze_Wall_Segment.png");
            Sprite holeSprite = GeometryBoxSpriteGenerator.LoadSprite("Hole_Pit.png");
            Sprite goalSprite = GeometryBoxSpriteGenerator.LoadSprite("Goal_Pocket.png");
            Sprite obstacleSprite = GeometryBoxSpriteGenerator.LoadSprite("Obstacle_Bar.png");
            Sprite eraserSprite = GeometryBoxSpriteGenerator.LoadSprite("Eraser_Bumper.png");
            Sprite goldPinSprite = GeometryBoxSpriteGenerator.LoadSprite("Gold_Pin.png");
            Sprite switchSprite = GeometryBoxSpriteGenerator.LoadSprite("Switch_Plate.png");
            Sprite lockedGateSprite = GeometryBoxSpriteGenerator.LoadSprite("Locked_Gate.png");
            Sprite hingeSprite = GeometryBoxSpriteGenerator.LoadSprite("Box_Hinge.png");
            Sprite claspSprite = GeometryBoxSpriteGenerator.LoadSprite("Box_Clasp.png");
            Sprite protractorSprite = GeometryBoxSpriteGenerator.LoadSprite("Protractor_Watermark.png");
            Sprite rulerSprite = GeometryBoxSpriteGenerator.LoadSprite("Ruler_Edge.png");
            Sprite starSprite = GeometryBoxSpriteGenerator.LoadSprite("Star_Icon.png");
            Sprite circleSprite = GeometryBoxSpriteGenerator.LoadSprite("Circle_Soft.png");
            Sprite uiCardSprite = GeometryBoxSpriteGenerator.LoadSprite("UI_Card_9Slice.png");
            Sprite uiBtnSprite = GeometryBoxSpriteGenerator.LoadSprite("UI_Button_9Slice.png");
            Sprite acrylicLidSprite = GeometryBoxSpriteGenerator.LoadSprite("Acrylic_Lid_Glare.png");
            Sprite magnetSprite = GeometryBoxSpriteGenerator.LoadSprite("Magnet_Tile.png");
            Sprite pendulumSprite = GeometryBoxSpriteGenerator.LoadSprite("Compass_Pendulum.png");
            Sprite speedStripSprite = GeometryBoxSpriteGenerator.LoadSprite("Speed_Strip.png");
            Sprite stickyStripSprite = GeometryBoxSpriteGenerator.LoadSprite("Sticky_Strip.png");
            Sprite breakableChalkSprite = GeometryBoxSpriteGenerator.LoadSprite("Breakable_Chalk_Wall.png");
            Sprite oneWayGateSprite = GeometryBoxSpriteGenerator.LoadSprite("OneWay_Valve_Gate.png");

            // 2. Create Ball Prefab, Map Item Prefabs, MapConfig SO & Scalable Chapters + Catalog
            GeometryMazeBallController ballPrefab = EnsureBallPrefab(ballSprite, ballGlintSprite, shadowSprite, circleSprite);
            EnsureMapPrefabs(forceOverwrite: false);
            GeometryMazeMapConfig mapConfig = EnsureMapConfigAsset(out bool upgradedMapLayout);
            if (upgradedMapLayout)
            {
                EnsureMapPrefabs(forceOverwrite: true);
            }
            GeometryMazeShopCatalog shopCatalog = EnsureShopCatalogAsset();
            GeometryMazeCosmetics.SetCatalog(shopCatalog);
            GeometryMazeLevelCatalog catalog = EnsureCampaignLevelsAndCatalog();

            // 3. Create fresh standalone GeometryBoxMaze.unity scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera (portrait framing optimized for 1080x1920 + top/bottom HUD clearance)
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8.4f;
            cam.transform.position = new Vector3(0f, 0.25f, -10f);
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.18f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camObj.AddComponent<AudioListener>();
            System.Type urpCamDataType = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpCamDataType != null && camObj.GetComponent(urpCamDataType) == null)
            {
                camObj.AddComponent(urpCamDataType);
            }

            // EventSystem (Input System UI Module)
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = esObj.AddComponent<InputSystemUIInputModule>();
            if (uiModule != null && uiModule.actionsAsset == null)
            {
                uiModule.AssignDefaultActions();
            }

            // Root Systems
            GameObject systemsObj = new GameObject("[GeometryMazeSystems]");
            GeometryMazeAudio audioComp = systemsObj.AddComponent<GeometryMazeAudio>();
            GeometryMazeTiltInput tiltInput = systemsObj.AddComponent<GeometryMazeTiltInput>();
            GeometryMazeManager manager = systemsObj.AddComponent<GeometryMazeManager>();

            // Board Root
            GameObject boardObj = new GameObject("[GeometryMazeBoard]");
            GeometryMazeBoardBuilder boardBuilder = boardObj.AddComponent<GeometryMazeBoardBuilder>();
            boardBuilder.SetSprites(
                deskWoodSprite, traySprite, wallSprite, holeSprite, goalSprite, obstacleSprite,
                eraserSprite, goldPinSprite, switchSprite, lockedGateSprite, hingeSprite, claspSprite,
                protractorSprite, rulerSprite, circleSprite, acrylicLidSprite, magnetSprite,
                pendulumSprite, speedStripSprite, stickyStripSprite,
                breakableChalkSprite, oneWayGateSprite);
            boardBuilder.SetBallPrefab(ballPrefab);

            SerializedObject bbSo = new SerializedObject(boardBuilder);
            SetProp(bbSo, "tiltInput", tiltInput);
            bbSo.ApplyModifiedPropertiesWithoutUndo();

            // Reload persisted catalog & config after NewScene so cross-asset GUID references never serialize null
            if (catalog == null)
            {
                catalog = AssetDatabase.LoadAssetAtPath<GeometryMazeLevelCatalog>(CATALOG_PATH);
            }
            if (mapConfig == null)
            {
                mapConfig = AssetDatabase.LoadAssetAtPath<GeometryMazeMapConfig>(MAP_CONFIG_PATH);
            }

            // UI Canvas & All Pre-Baked Scene Panels (Zigzag Map, Modals, FPS Pill, HUD + Tuning Drawer, Overlays)
            GeometryMazeUI mazeUI = BuildMazeCanvas(uiCardSprite, uiBtnSprite, starSprite, circleSprite, catalog, mapConfig);
            SaveUIPanelPrefabs(mazeUI.transform);

            // Wire GeometryMazeManager references
            SerializedObject mgrSo = new SerializedObject(manager);
            SetProp(mgrSo, "levelCatalog", catalog);
            SetProp(mgrSo, "boardBuilder", boardBuilder);
            SetProp(mgrSo, "tiltInput", tiltInput);
            SetProp(mgrSo, "mazeUI", mazeUI);
            mgrSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);

            EditorSceneManager.SaveScene(scene, SCENE_PATH);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (openResultScene)
            {
                EditorSceneManager.OpenScene(SCENE_PATH);
            }

            Debug.Log($"[GeometryBoxMazeSetup] Created Geometry Box Tilt Maze scene at '{SCENE_PATH}' with 20 levels (4 Chapters), Tutorial Field Manual & InputSystemUIInputModule!");
        }

        private static GeometryMazeBallController EnsureBallPrefab(Sprite ballSprite, Sprite glintSprite, Sprite shadowSprite, Sprite rippleSprite)
        {
            GameObject root = new GameObject("GeometryBall");

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = ballSprite;
            sr.sortingOrder = 8;

            GameObject shadowObj = new GameObject("BallShadow");
            shadowObj.transform.SetParent(root.transform, false);
            shadowObj.transform.localPosition = new Vector3(0.055f, -0.07f, 0f);
            shadowObj.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
            SpriteRenderer shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = shadowSprite;
            shadowSr.sortingOrder = 5;

            GameObject glintObj = new GameObject("BallGlint");
            glintObj.transform.SetParent(root.transform, false);
            glintObj.transform.localPosition = Vector3.zero;
            glintObj.transform.localScale = new Vector3(1.24f, 1.24f, 1f);
            SpriteRenderer glintSr = glintObj.AddComponent<SpriteRenderer>();
            glintSr.sprite = glintSprite;
            glintSr.sortingOrder = 9;

            root.AddComponent<Rigidbody2D>();
            root.AddComponent<CircleCollider2D>();
            GeometryMazeBallController controller = root.AddComponent<GeometryMazeBallController>();

            SerializedObject so = new SerializedObject(controller);
            SetProp(so, "shadowTransform", shadowObj.transform);
            SetProp(so, "glintTransform", glintObj.transform);
            SetProp(so, "rippleSprite", rippleSprite);
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, BALL_PREFAB_PATH);
            Object.DestroyImmediate(root);
            return savedPrefab.GetComponent<GeometryMazeBallController>();
        }

        private static GeometryMazeLevelCatalog EnsureCampaignLevelsAndCatalog()
        {
            List<GeometryMazeLevelData> levelList = new List<GeometryMazeLevelData>
            {
                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 1,
                    levelName = "Classic Box I",
                    difficultyLabel = "EASY",
                    modeLabel = "5x7 MAZE",
                    cols = 5,
                    rows = 7,
                    seed = 1104,
                    holeCount = 1,
                    pinCount = 3,
                    includeEraserBumper = false,
                    includeSwitchGate = false,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    threeStarTime = 18f,
                    twoStarTime = 34f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.79f, 0.91f, 0.98f, 1f),
                    outerFrameColor = new Color(0.18f, 0.47f, 0.76f, 1f),
                    wallColor = new Color(0.95f, 0.98f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 2,
                    levelName = "Speed Ruler",
                    difficultyLabel = "EASY",
                    modeLabel = "5x8 BOOST",
                    cols = 5,
                    rows = 8,
                    seed = 2048,
                    holeCount = 1,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includeSpeedStrip = true,
                    threeStarTime = 22f,
                    twoStarTime = 40f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.78f, 0.96f, 0.89f, 1f),
                    outerFrameColor = new Color(0.12f, 0.56f, 0.42f, 1f),
                    wallColor = new Color(0.95f, 1.0f, 0.97f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 3,
                    levelName = "Switch & Glue",
                    difficultyLabel = "EASY+",
                    modeLabel = "6x8 SWITCH",
                    cols = 6,
                    rows = 8,
                    seed = 3317,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = false,
                    includeSwitchGate = true,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includeStickyStrip = true,
                    threeStarTime = 26f,
                    twoStarTime = 48f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.84f, 0.88f, 0.92f, 1f),
                    outerFrameColor = new Color(0.26f, 0.32f, 0.40f, 1f),
                    wallColor = new Color(0.96f, 0.97f, 0.99f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 4,
                    levelName = "Eraser Bounce",
                    difficultyLabel = "MEDIUM",
                    modeLabel = "6x9 ERASER",
                    cols = 6,
                    rows = 9,
                    seed = 4192,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includeSpeedStrip = true,
                    threeStarTime = 28f,
                    twoStarTime = 50f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.84f, 0.83f, 0.97f, 1f),
                    outerFrameColor = new Color(0.32f, 0.28f, 0.64f, 1f),
                    wallColor = new Color(0.96f, 0.96f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 5,
                    levelName = "Slider Run",
                    difficultyLabel = "MEDIUM",
                    modeLabel = "6x9 SLIDER",
                    cols = 6,
                    rows = 9,
                    seed = 5119,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = false,
                    includeSwitchGate = false,
                    includeMovingSlider = true,
                    includeSpinner = false,
                    includeSpeedStrip = true,
                    threeStarTime = 28f,
                    twoStarTime = 52f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.76f, 0.87f, 0.98f, 1f),
                    outerFrameColor = new Color(0.14f, 0.34f, 0.62f, 1f),
                    wallColor = new Color(0.98f, 0.98f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 6,
                    levelName = "Magnet Alley",
                    difficultyLabel = "MEDIUM+",
                    modeLabel = "6x10 MAGNET",
                    cols = 6,
                    rows = 10,
                    seed = 6689,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includeMagnet = true,
                    includeSpeedStrip = true,
                    includeStickyStrip = true,
                    threeStarTime = 32f,
                    twoStarTime = 56f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.98f, 0.86f, 0.82f, 1f),
                    outerFrameColor = new Color(0.68f, 0.22f, 0.26f, 1f),
                    wallColor = new Color(1.0f, 0.96f, 0.94f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 7,
                    levelName = "Switch Vault",
                    difficultyLabel = "HARD",
                    modeLabel = "7x10 VAULT",
                    cols = 7,
                    rows = 10,
                    seed = 7043,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includeSwitchGate = true,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includeMagnet = true,
                    threeStarTime = 34f,
                    twoStarTime = 60f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.80f, 0.94f, 0.95f, 1f),
                    outerFrameColor = new Color(0.10f, 0.45f, 0.56f, 1f),
                    wallColor = new Color(0.95f, 1.0f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 8,
                    levelName = "Compass Dodge",
                    difficultyLabel = "HARD",
                    modeLabel = "7x10 COMPASS",
                    cols = 7,
                    rows = 10,
                    seed = 7741,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includePendulum = true,
                    includeSpeedStrip = true,
                    threeStarTime = 34f,
                    twoStarTime = 60f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.76f, 0.92f, 0.90f, 1f),
                    outerFrameColor = new Color(0.08f, 0.42f, 0.46f, 1f),
                    wallColor = new Color(0.94f, 1.0f, 0.98f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 9,
                    levelName = "Spinner Arena",
                    difficultyLabel = "HARD",
                    modeLabel = "7x10 SPINNER",
                    cols = 7,
                    rows = 10,
                    seed = 5593,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includeSwitchGate = true,
                    includeMovingSlider = false,
                    includeSpinner = true,
                    includeStickyStrip = true,
                    threeStarTime = 36f,
                    twoStarTime = 64f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.86f, 0.88f, 0.98f, 1f),
                    outerFrameColor = new Color(0.24f, 0.30f, 0.62f, 1f),
                    wallColor = new Color(0.96f, 0.97f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 10,
                    levelName = "Speed Rush Trial",
                    difficultyLabel = "HARD+",
                    modeLabel = "7x11 TRIAL",
                    cols = 7,
                    rows = 11,
                    seed = 4471,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = true,
                    includeSpinner = false,
                    includeSpeedStrip = true,
                    threeStarTime = 34f,
                    twoStarTime = 54f,
                    timeTrialLimit = 75f,
                    trayColor = new Color(0.84f, 0.83f, 0.97f, 1f),
                    outerFrameColor = new Color(0.32f, 0.28f, 0.64f, 1f),
                    wallColor = new Color(0.96f, 0.96f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 11,
                    levelName = "Pendulum Switch",
                    difficultyLabel = "EXPERT",
                    modeLabel = "7x11 PUZZLE",
                    cols = 7,
                    rows = 11,
                    seed = 9103,
                    holeCount = 3,
                    pinCount = 4,
                    includeEraserBumper = true,
                    includeSwitchGate = true,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includePendulum = true,
                    includeStickyStrip = true,
                    threeStarTime = 40f,
                    twoStarTime = 68f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.79f, 0.91f, 0.98f, 1f),
                    outerFrameColor = new Color(0.16f, 0.42f, 0.72f, 1f),
                    wallColor = new Color(0.96f, 0.98f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 12,
                    levelName = "Magnet Gauntlet",
                    difficultyLabel = "EXPERT",
                    modeLabel = "7x11 PRO",
                    cols = 7,
                    rows = 11,
                    seed = 9427,
                    holeCount = 3,
                    pinCount = 4,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = true,
                    includeSpinner = true,
                    includeMagnet = true,
                    includeSpeedStrip = true,
                    threeStarTime = 40f,
                    twoStarTime = 68f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.94f, 0.86f, 0.96f, 1f),
                    outerFrameColor = new Color(0.46f, 0.18f, 0.54f, 1f),
                    wallColor = new Color(0.99f, 0.96f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 13,
                    levelName = "Twin Marbles I",
                    difficultyLabel = "2-BALL",
                    modeLabel = "6x9 TWIN",
                    cols = 6,
                    rows = 9,
                    seed = 8311,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includeSpeedStrip = true,
                    includeSecondBall = true,
                    threeStarTime = 36f,
                    twoStarTime = 62f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.98f, 0.93f, 0.80f, 1f),
                    outerFrameColor = new Color(0.64f, 0.40f, 0.14f, 1f),
                    wallColor = new Color(1.0f, 0.98f, 0.94f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 14,
                    levelName = "Twin Magnet Box",
                    difficultyLabel = "2-BALL+",
                    modeLabel = "7x10 TWIN",
                    cols = 7,
                    rows = 10,
                    seed = 8657,
                    holeCount = 2,
                    pinCount = 4,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includeMagnet = true,
                    includeStickyStrip = true,
                    includeSecondBall = true,
                    threeStarTime = 40f,
                    twoStarTime = 70f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.84f, 0.96f, 0.88f, 1f),
                    outerFrameColor = new Color(0.14f, 0.52f, 0.36f, 1f),
                    wallColor = new Color(0.96f, 1.0f, 0.97f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 15,
                    levelName = "Twin Master Finale",
                    difficultyLabel = "MASTER",
                    modeLabel = "7x11 COLOR MATCH",
                    cols = 7,
                    rows = 11,
                    seed = 8897,
                    holeCount = 3,
                    pinCount = 4,
                    includeEraserBumper = true,
                    includeSwitchGate = false,
                    includeMovingSlider = false,
                    includeSpinner = false,
                    includeMagnet = true,
                    includePendulum = true,
                    includeSpeedStrip = true,
                    includeStickyStrip = true,
                    includeSecondBall = true,
                    requireColorMatchedGoals = true,
                    threeStarTime = 45f,
                    twoStarTime = 78f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.98f, 0.91f, 0.78f, 1f),
                    outerFrameColor = new Color(0.68f, 0.36f, 0.14f, 1f),
                    wallColor = new Color(1.0f, 0.98f, 0.94f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 16,
                    levelName = "Ink Warp Lab",
                    difficultyLabel = "PORTALS",
                    modeLabel = "6x9 PORTALS",
                    cols = 6,
                    rows = 9,
                    seed = 9103,
                    holeCount = 2,
                    pinCount = 3,
                    includeEraserBumper = true,
                    includePortalPair = true,
                    threeStarTime = 30f,
                    twoStarTime = 52f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.86f, 0.90f, 0.99f, 1f),
                    outerFrameColor = new Color(0.32f, 0.24f, 0.72f, 1f),
                    wallColor = new Color(0.97f, 0.98f, 1.0f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 17,
                    levelName = "Chalk Smash Run",
                    difficultyLabel = "CHALK",
                    modeLabel = "6x10 BREAKABLE",
                    cols = 6,
                    rows = 10,
                    seed = 9241,
                    holeCount = 2,
                    pinCount = 4,
                    includeSpeedStrip = true,
                    includeBreakableWall = true,
                    threeStarTime = 32f,
                    twoStarTime = 55f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.96f, 0.92f, 0.84f, 1f),
                    outerFrameColor = new Color(0.56f, 0.38f, 0.16f, 1f),
                    wallColor = new Color(1.0f, 0.98f, 0.94f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 18,
                    levelName = "Protractor Bridge",
                    difficultyLabel = "SPINNER",
                    modeLabel = "7x10 ROTATE",
                    cols = 7,
                    rows = 10,
                    seed = 9377,
                    holeCount = 3,
                    pinCount = 4,
                    includeBreakableWall = true,
                    includeRotatingBridge = true,
                    threeStarTime = 35f,
                    twoStarTime = 60f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.84f, 0.95f, 0.91f, 1f),
                    outerFrameColor = new Color(0.12f, 0.50f, 0.42f, 1f),
                    wallColor = new Color(0.96f, 1.0f, 0.98f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 19,
                    levelName = "Valves & Slingshot",
                    difficultyLabel = "VALVE",
                    modeLabel = "7x10 SLINGSHOT",
                    cols = 7,
                    rows = 10,
                    seed = 9511,
                    holeCount = 3,
                    pinCount = 4,
                    includeSpeedStrip = true,
                    includeOneWayGate = true,
                    includeSlingshot = true,
                    threeStarTime = 36f,
                    twoStarTime = 62f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.95f, 0.87f, 0.92f, 1f),
                    outerFrameColor = new Color(0.62f, 0.18f, 0.42f, 1f),
                    wallColor = new Color(1.0f, 0.96f, 0.98f, 1f),
                }),

                CreateGeneratedCampaignLevel(new GeometryMazeGenerator.GenerationConfig
                {
                    levelNumber = 20,
                    levelName = "Grand Lab Finale",
                    difficultyLabel = "MASTER+",
                    modeLabel = "7x11 ALL LAB",
                    cols = 7,
                    rows = 11,
                    seed = 9787,
                    holeCount = 3,
                    pinCount = 4,
                    includeEraserBumper = true,
                    includePortalPair = true,
                    includeBreakableWall = true,
                    includeRotatingBridge = true,
                    includeOneWayGate = true,
                    includeSlingshot = true,
                    includeSecondBall = true,
                    requireColorMatchedGoals = true,
                    threeStarTime = 48f,
                    twoStarTime = 84f,
                    timeTrialLimit = 0f,
                    trayColor = new Color(0.88f, 0.93f, 0.99f, 1f),
                    outerFrameColor = new Color(0.14f, 0.34f, 0.68f, 1f),
                    wallColor = new Color(0.97f, 0.99f, 1.0f, 1f),
                }),
            };

            GeometryMazeLevelCatalog catalog = AssetDatabase.LoadAssetAtPath<GeometryMazeLevelCatalog>(CATALOG_PATH);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GeometryMazeLevelCatalog>();
                AssetDatabase.CreateAsset(catalog, CATALOG_PATH);
            }

            // Preserve any extra user-created levels (> 20) already added to the flat list
            if (catalog.levels != null)
            {
                for (int i = 0; i < catalog.levels.Count; i++)
                {
                    var extra = catalog.levels[i];
                    if (extra != null && extra.levelNumber > 20 && !levelList.Contains(extra))
                    {
                        levelList.Add(extra);
                    }
                }
            }

            // Ensure Chapters 1..4 exist cleanly; clean stray Stage 16/17 out of Chapter 1 if present
            GeometryMazeChapterData ch1 = EnsureChapterAsset(1, "CH. I  •  CLASSROOM BASICS", GeometryMazeUIKit.SkyAccent, levelList.GetRange(0, 5), hasGift: true, new Vector2(272f, -45f), new List<ChapterStickerDefinition>
            {
                new ChapterStickerDefinition { stickerName = "Eraser", kind = ChapterStickerDefinition.StickerKind.Eraser, chapterLocalLevelIndex = 0, offsetFromNode = new Vector2(315f, -36f), size = new Vector2(92f, 50f), rotationDeg = -14f, tint = new Color(1f, 1f, 1f, 0.78f) },
                new ChapterStickerDefinition { stickerName = "SetSquare", kind = ChapterStickerDefinition.StickerKind.SetSquare, chapterLocalLevelIndex = 2, offsetFromNode = new Vector2(-310f, -16f), size = new Vector2(126f, 126f), rotationDeg = 12f, tint = new Color(1f, 1f, 1f, 0.72f) },
            });
            if (ch1.levels != null && ch1.levels.Count > 5)
            {
                ch1.levels = new List<GeometryMazeLevelData>(levelList.GetRange(0, 5));
                EditorUtility.SetDirty(ch1);
            }

            GeometryMazeChapterData ch2 = EnsureChapterAsset(2, "CH. II  •  MAGNETS & COMPASS", GeometryMazeUIKit.CoralSpin, levelList.GetRange(5, 5), hasGift: true, new Vector2(-265f, -45f), new List<ChapterStickerDefinition>
            {
                new ChapterStickerDefinition { stickerName = "Magnet", kind = ChapterStickerDefinition.StickerKind.Magnet, chapterLocalLevelIndex = 0, offsetFromNode = new Vector2(312f, 12f), size = new Vector2(88f, 88f), rotationDeg = 18f, tint = new Color(1f, 1f, 1f, 0.72f) },
            });
            GeometryMazeChapterData ch3 = EnsureChapterAsset(3, "CH. III  •  TWIN MARBLE FINALE", GeometryMazeUIKit.AmberSwitch, levelList.GetRange(10, 5), hasGift: true, new Vector2(272f, -45f), new List<ChapterStickerDefinition>
            {
                new ChapterStickerDefinition { stickerName = "Protractor", kind = ChapterStickerDefinition.StickerKind.Protractor, chapterLocalLevelIndex = 0, offsetFromNode = new Vector2(-265f, -30f), size = new Vector2(190f, 190f), rotationDeg = -18f, tint = new Color(0.18f, 0.42f, 0.72f, 0.22f) },
            });
            GeometryMazeChapterData ch4 = EnsureChapterAsset(4, "CH. IV  •  PORTALS & CHALK LAB", GeometryMazeUIKit.EmeraldPlay, levelList.GetRange(15, 5), hasGift: true, new Vector2(-265f, -45f), new List<ChapterStickerDefinition>
            {
                new ChapterStickerDefinition { stickerName = "SetSquare", kind = ChapterStickerDefinition.StickerKind.SetSquare, chapterLocalLevelIndex = 1, offsetFromNode = new Vector2(308f, -10f), size = new Vector2(118f, 118f), rotationDeg = -18f, tint = new Color(1f, 1f, 1f, 0.74f) },
                new ChapterStickerDefinition { stickerName = "Protractor", kind = ChapterStickerDefinition.StickerKind.Protractor, chapterLocalLevelIndex = 4, offsetFromNode = new Vector2(-260f, -20f), size = new Vector2(170f, 170f), rotationDeg = 14f, tint = new Color(0.14f, 0.58f, 0.40f, 0.24f) },
            });

            if (catalog.chapters == null) catalog.chapters = new List<GeometryMazeChapterData>();
            if (!catalog.HasChapters)
            {
                catalog.chapters.Clear();
                catalog.chapters.Add(ch1);
                catalog.chapters.Add(ch2);
                catalog.chapters.Add(ch3);
                catalog.chapters.Add(ch4);
            }
            else if (!catalog.chapters.Contains(ch4))
            {
                catalog.chapters.Add(ch4);
            }
            catalog.SyncLevelsListFromChapters();

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(CATALOG_PATH, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<GeometryMazeLevelCatalog>(CATALOG_PATH);
        }

        private static GeometryMazeChapterData EnsureChapterAsset(
            int chapterNum,
            string title,
            Color accent,
            List<GeometryMazeLevelData> defaultLevels,
            bool hasGift,
            Vector2 giftOffset,
            List<ChapterStickerDefinition> defaultStickers)
        {
            string chPath = $"{CHAPTERS_FOLDER}/GeometryMazeChapter_{chapterNum:00}.asset";
            GeometryMazeChapterData ch = AssetDatabase.LoadAssetAtPath<GeometryMazeChapterData>(chPath);
            if (ch == null)
            {
                ch = ScriptableObject.CreateInstance<GeometryMazeChapterData>();
                ch.chapterNumber = chapterNum;
                ch.chapterTitle = title;
                ch.bannerAccentColor = accent;
                ch.hasEndGift = hasGift;
                ch.endGiftOffsetFromLastNode = giftOffset;
                ch.giftBonusCoins = 0;
                ch.giftBonusShields = 1;
                ch.levels = new List<GeometryMazeLevelData>(defaultLevels);
                ch.stickers = new List<ChapterStickerDefinition>(defaultStickers);
                AssetDatabase.CreateAsset(ch, chPath);
                EditorUtility.SetDirty(ch);
            }
            else if (ch.levels == null || ch.levels.Count == 0)
            {
                ch.levels = new List<GeometryMazeLevelData>(defaultLevels);
                EditorUtility.SetDirty(ch);
            }
            return ch;
        }

        private static void EnsureMapPrefabs(bool forceOverwrite)
        {
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("BallMerge/UI/LilitaOne SDF");
            if (font == null) font = TMP_Settings.defaultFontAsset;

            Sprite cardSprite = GeometryBoxSpriteGenerator.LoadSprite("UI_Card_9Slice.png");
            Sprite circleSprite = GeometryBoxSpriteGenerator.LoadSprite("Circle_Soft.png");
            Sprite starSprite = GeometryBoxSpriteGenerator.LoadSprite("Star_Icon.png");
            Sprite chromeBallSprite = GeometryBoxSpriteGenerator.LoadSprite("Chrome_Steel_Ball.png");
            Sprite pillSprite = GeometryBoxSpriteGenerator.LoadSprite("UI_Pill_9Slice.png");
            if (pillSprite == null) pillSprite = GeometryMazeRuntimeSprites.GetPillSprite();

            if (forceOverwrite || !File.Exists(LEVEL_NODE_PREFAB_PATH))
            {
                var item = GeometryMazeLevelNodeItem.CreateDefaultObject(null, circleSprite, starSprite, cardSprite, pillSprite, chromeBallSprite, font);
                PrefabUtility.SaveAsPrefabAsset(item.gameObject, LEVEL_NODE_PREFAB_PATH);
                Object.DestroyImmediate(item.gameObject);
            }

            if (forceOverwrite || !File.Exists(CHAPTER_DIVIDER_PREFAB_PATH))
            {
                var div = GeometryMazeChapterDividerItem.CreateDefaultObject(null, pillSprite, font);
                PrefabUtility.SaveAsPrefabAsset(div.gameObject, CHAPTER_DIVIDER_PREFAB_PATH);
                Object.DestroyImmediate(div.gameObject);
            }

            if (forceOverwrite || !File.Exists(MILESTONE_GIFT_PREFAB_PATH))
            {
                var gift = GeometryMazeMilestoneGiftItem.CreateDefaultObject(null, circleSprite, font);
                PrefabUtility.SaveAsPrefabAsset(gift.gameObject, MILESTONE_GIFT_PREFAB_PATH);
                Object.DestroyImmediate(gift.gameObject);
            }
        }

        private static GeometryMazeMapConfig EnsureMapConfigAsset(out bool upgradedLayout)
        {
            upgradedLayout = false;
            var nodePrefab = AssetDatabase.LoadAssetAtPath<GeometryMazeLevelNodeItem>(LEVEL_NODE_PREFAB_PATH);
            var divPrefab = AssetDatabase.LoadAssetAtPath<GeometryMazeChapterDividerItem>(CHAPTER_DIVIDER_PREFAB_PATH);
            var giftPrefab = AssetDatabase.LoadAssetAtPath<GeometryMazeMilestoneGiftItem>(MILESTONE_GIFT_PREFAB_PATH);

            GeometryMazeMapConfig cfg = AssetDatabase.LoadAssetAtPath<GeometryMazeMapConfig>(MAP_CONFIG_PATH);
            bool dirty = false;
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<GeometryMazeMapConfig>();
                AssetDatabase.CreateAsset(cfg, MAP_CONFIG_PATH);
                dirty = true;
                upgradedLayout = true;
            }
            else if (cfg.compactCircleScale <= 1.01f && cfg.rowStepY < 290f)
            {
                GeometryMazeMapConfig defaults = ScriptableObject.CreateInstance<GeometryMazeMapConfig>();
                cfg.compactCircleScale = defaults.compactCircleScale;
                cfg.heroNodeScale = defaults.heroNodeScale;
                cfg.compactNumberFontSize = defaults.compactNumberFontSize;
                cfg.playButtonOffset = defaults.playButtonOffset;
                cfg.playButtonSize = defaults.playButtonSize;
                cfg.playButtonFontSize = defaults.playButtonFontSize;
                cfg.chapterBannerSize = defaults.chapterBannerSize;
                cfg.chapterFontSize = defaults.chapterFontSize;
                cfg.firstChapterHeaderY = defaults.firstChapterHeaderY;
                cfg.chapterPathBreakHalfHeight = defaults.chapterPathBreakHalfHeight;
                cfg.topPadding = defaults.topPadding;
                cfg.rowStepY = defaults.rowStepY;
                cfg.chapterExtraGap = defaults.chapterExtraGap;
                cfg.bottomPadding = defaults.bottomPadding;
                Object.DestroyImmediate(defaults);
                dirty = true;
                upgradedLayout = true;
            }
            if (cfg.levelNodePrefab == null && nodePrefab != null) { cfg.levelNodePrefab = nodePrefab; dirty = true; }
            if (cfg.chapterDividerPrefab == null && divPrefab != null) { cfg.chapterDividerPrefab = divPrefab; dirty = true; }
            if (cfg.milestoneGiftPrefab == null && giftPrefab != null) { cfg.milestoneGiftPrefab = giftPrefab; dirty = true; }

            if (dirty) EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static GeometryMazeShopCatalog EnsureShopCatalogAsset()
        {
            EnsureFolder(RESOURCES_FOLDER);
            GeometryMazeShopCatalog cat = AssetDatabase.LoadAssetAtPath<GeometryMazeShopCatalog>(SHOP_CATALOG_PATH);
            bool dirty = false;
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<GeometryMazeShopCatalog>();
                cat.PopulateDefaultsIfEmpty();
                AssetDatabase.CreateAsset(cat, SHOP_CATALOG_PATH);
                dirty = true;
            }
            else
            {
                if (cat.marbleSkins == null || cat.marbleSkins.Count == 0)
                {
                    cat.PopulateDefaultsIfEmpty();
                    dirty = true;
                }

                if (cat.boxThemes == null || cat.boxThemes.Count == 0)
                {
                    cat.boxThemes = new System.Collections.Generic.List<BoxThemeDefinition>(GeometryMazeCosmetics.DefaultBoxThemes);
                    dirty = true;
                }
                else
                {
                    for (int d = 0; d < GeometryMazeCosmetics.DefaultBoxThemes.Length; d++)
                    {
                        BoxThemeDefinition def = GeometryMazeCosmetics.DefaultBoxThemes[d];
                        bool exists = false;
                        for (int e = 0; e < cat.boxThemes.Count; e++)
                        {
                            if (cat.boxThemes[e].id == def.id) { exists = true; break; }
                        }
                        if (!exists)
                        {
                            int insertAt = Mathf.Clamp(d, 0, cat.boxThemes.Count);
                            cat.boxThemes.Insert(insertAt, def);
                            dirty = true;
                        }
                    }
                }

                if (cat.uiThemes == null || cat.uiThemes.Count == 0)
                {
                    cat.uiThemes = new System.Collections.Generic.List<UiThemeDefinition>(GeometryMazeCosmetics.DefaultUiThemes);
                    dirty = true;
                }
            }

            if (dirty) EditorUtility.SetDirty(cat);
            return cat;
        }

        private static GeometryMazeLevelData CreateGeneratedCampaignLevel(GeometryMazeGenerator.GenerationConfig cfg)
        {
            string assetPath = $"{DATA_FOLDER}/GeometryMazeLevel_{cfg.levelNumber:00}.asset";
            GeometryMazeLevelData asset = AssetDatabase.LoadAssetAtPath<GeometryMazeLevelData>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GeometryMazeLevelData>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            GeometryMazeGenerator.PopulateLevelData(asset, cfg);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GeometryMazeUI BuildMazeCanvas(Sprite cardSprite, Sprite btnSprite, Sprite starSprite, Sprite circleSprite, GeometryMazeLevelCatalog catalog, GeometryMazeMapConfig mapConfig)
        {
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("BallMerge/UI/LilitaOne SDF");
            if (font == null) font = TMP_Settings.defaultFontAsset;

            GameObject canvasObj = new GameObject("[GeometryMaze_Canvas]");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            GeometryMazeUI mazeUI = canvasObj.AddComponent<GeometryMazeUI>();

            // -------------------------------------------------------------
            // 1. GAMEPLAY HUD PANEL (clean floating top & bottom pills framing central maze tray)
            // -------------------------------------------------------------
            GameObject hud = CreateFullScreenPanel(canvasObj.transform, "GameplayHUDPanel");
            GameObject topBar = CreateUICard(hud.transform, "TopHUDBar", new Vector2(0f, 835f), new Vector2(980f, 160f), cardSprite, new Color(0.10f, 0.15f, 0.24f, 0.94f));
            TMP_Text hudTitle = CreateUIText(topBar.transform, "LevelTitleText", "LVL 1: FIRST ROLL", new Vector2(-150f, 34f), new Vector2(560f, 52f), 32f, new Color(1f, 0.90f, 0.30f), TextAlignmentOptions.Left, font);
            TMP_Text hudMode = CreateUIText(topBar.transform, "ModeBadgeText", "EASY • CLASSIC", new Vector2(-230f, -14f), new Vector2(360f, 36f), 23f, new Color(0.45f, 0.88f, 1f), TextAlignmentOptions.Left, font);
            TMP_Text hudPins = CreateUIText(topBar.transform, "PinsText", "PINS: 0/3", new Vector2(18f, -14f), new Vector2(180f, 40f), 25f, new Color(1f, 0.86f, 0.32f), TextAlignmentOptions.Center, font);
            TMP_Text hudTimer = CreateUIText(topBar.transform, "TimerText", "TIME: 0.0s", new Vector2(205f, -14f), new Vector2(225f, 48f), 33f, Color.white, TextAlignmentOptions.Right, font);
            Button hudPauseBtn = CreateUIButton(topBar.transform, "PauseButton", "II", new Vector2(405f, 0f), new Vector2(108f, 108f), btnSprite, new Color(0.22f, 0.56f, 0.90f), Color.white, 40f, font);

            // Toast notification banner for Calibration feedback
            TMP_Text toastTxt = CreateUIText(hud.transform, "CalibrationToastText", "TILT ZEROED!", new Vector2(0f, 690f), new Vector2(780f, 74f), 28f, new Color(0.32f, 1f, 0.56f), TextAlignmentOptions.Center, font);
            toastTxt.gameObject.SetActive(false);

            // Bottom HUD bar with live Spirit-Level Bubble, Calibrate Button, & Retry Button
            GameObject botBar = CreateUICard(hud.transform, "BottomHUDBar", new Vector2(0f, -825f), new Vector2(980f, 172f), cardSprite, new Color(0.10f, 0.15f, 0.24f, 0.94f));

            // Bubble Spirit-Level Indicator (left)
            Image levelOuter = CreateUIImage(botBar.transform, "SpiritLevelRing", new Vector2(-414f, 6f), new Vector2(100f, 100f), circleSprite, new Color(0.18f, 0.26f, 0.40f, 1f), true);
            CreateUIImage(levelOuter.transform, "CenterTarget", Vector2.zero, new Vector2(24f, 24f), circleSprite, new Color(1f, 1f, 1f, 0.24f), true);
            Image bubble = CreateUIImage(levelOuter.transform, "BubbleDot", Vector2.zero, new Vector2(32f, 32f), circleSprite, new Color(0.30f, 0.95f, 0.62f, 1f), true);

            Button hudCalibrateBtn = CreateUIButton(botBar.transform, "CalibrateButton", "CALIBRATE TILT", new Vector2(-168f, 6f), new Vector2(348f, 88f), btnSprite, new Color(0.18f, 0.72f, 0.54f), Color.white, 27f, font);
            Button hudRestartBtn = CreateUIButton(botBar.transform, "RestartButton", "RETRY", new Vector2(124f, 6f), new Vector2(204f, 88f), btnSprite, new Color(0.92f, 0.62f, 0.14f), Color.white, 27f, font);
            TMP_Text hudHint = CreateUIText(botBar.transform, "ControlsHintText", "WASD / ARROWS OR DRAG TO TILT", new Vector2(0f, -62f), new Vector2(920f, 40f), 21f, new Color(0.75f, 0.85f, 0.98f), TextAlignmentOptions.Center, font);

            // -------------------------------------------------------------
            // 4. PAUSE PANEL
            // -------------------------------------------------------------
            GameObject pause = CreateFullScreenPanel(canvasObj.transform, "PausePanel");
            CreateUIImage(pause.transform, "DimOverlay", Vector2.zero, new Vector2(1080, 1920), null, new Color(0f, 0f, 0f, 0.78f), false);
            GameObject pauseWin = CreateUICard(pause.transform, "PauseWindow", Vector2.zero, new Vector2(900f, 1140f), cardSprite, new Color(0.12f, 0.17f, 0.27f, 1f));
            CreateUIText(pauseWin.transform, "Title", "PAUSED", new Vector2(0f, 468f), new Vector2(760f, 86f), 58f, new Color(1f, 0.88f, 0.28f), TextAlignmentOptions.Center, font);
            Slider pauseSensSlider = CreateSensitivitySlider(pauseWin.transform, "PauseSensitivityRow", new Vector2(0f, 312f), cardSprite, btnSprite, circleSprite, font, out TMP_Text pauseSensTxt);
            Button pauseMuteBtn = CreateUIButton(pauseWin.transform, "MuteButton", "SOUND: ON", new Vector2(-186f, 148f), new Vector2(344f, 90f), btnSprite, new Color(0.24f, 0.50f, 0.86f), Color.white, 26f, font);
            TMP_Text pauseMuteTxt = pauseMuteBtn.GetComponentInChildren<TMP_Text>();
            Button pauseCalBtn = CreateUIButton(pauseWin.transform, "CalibrateButton", "CALIBRATE", new Vector2(186f, 148f), new Vector2(344f, 90f), btnSprite, new Color(0.18f, 0.72f, 0.54f), Color.white, 26f, font);

            Button pauseResumeBtn = CreateUIButton(pauseWin.transform, "ResumeButton", "RESUME", new Vector2(0f, 12f), new Vector2(540f, 98f), btnSprite, new Color(0.18f, 0.78f, 0.44f), Color.white, 33f, font);
            Button pauseRestartBtn = CreateUIButton(pauseWin.transform, "RestartButton", "RESTART LEVEL", new Vector2(0f, -108f), new Vector2(540f, 98f), btnSprite, new Color(0.95f, 0.65f, 0.12f), Color.white, 31f, font);
            Button pauseSwitchBtn = CreateUIButton(pauseWin.transform, "SwitchGameButton", "SWITCH GAME", new Vector2(0f, -228f), new Vector2(540f, 94f), btnSprite, new Color(0.62f, 0.36f, 0.86f), Color.white, 30f, font);
            Button pauseHomeBtn = CreateUIButton(pauseWin.transform, "HomeButton", "MAIN MENU", new Vector2(0f, -348f), new Vector2(540f, 98f), btnSprite, new Color(0.86f, 0.28f, 0.28f), Color.white, 31f, font);

            // -------------------------------------------------------------
            // 5. LEVEL COMPLETE PANEL
            // -------------------------------------------------------------
            GameObject winPanel = CreateFullScreenPanel(canvasObj.transform, "LevelCompletePanel");
            CreateUIImage(winPanel.transform, "DimOverlay", Vector2.zero, new Vector2(1080, 1920), null, new Color(0f, 0f, 0f, 0.78f), false);
            GameObject winWin = CreateUICard(winPanel.transform, "WinWindow", Vector2.zero, new Vector2(900f, 1080f), cardSprite, new Color(0.12f, 0.19f, 0.26f, 1f));
            TMP_Text winTitle = CreateUIText(winWin.transform, "WinTitleText", "LEVEL 1 CLEARED!", new Vector2(0f, 410f), new Vector2(820f, 96f), 54f, new Color(0.30f, 0.96f, 0.56f), TextAlignmentOptions.Center, font);

            Image[] winStars = new Image[3];
            winStars[0] = CreateUIImage(winWin.transform, "WinStar_1", new Vector2(-124f, 240f), new Vector2(92f, 92f), starSprite, new Color(1f, 0.88f, 0.22f), true);
            winStars[1] = CreateUIImage(winWin.transform, "WinStar_2", new Vector2(0f, 268f), new Vector2(114f, 114f), starSprite, new Color(1f, 0.88f, 0.22f), true);
            winStars[2] = CreateUIImage(winWin.transform, "WinStar_3", new Vector2(124f, 240f), new Vector2(92f, 92f), starSprite, new Color(1f, 0.88f, 0.22f), true);

            TMP_Text winTime = CreateUIText(winWin.transform, "WinTimeText", "TIME: 0.0s • 3 / 3 STARS", new Vector2(0f, 96f), new Vector2(800f, 64f), 36f, Color.white, TextAlignmentOptions.Center, font);
            Button winNextBtn = CreateUIButton(winWin.transform, "NextButton", "NEXT LEVEL", new Vector2(0f, -120f), new Vector2(540f, 104f), btnSprite, new Color(0.18f, 0.78f, 0.44f), Color.white, 34f, font);
            Button winReplayBtn = CreateUIButton(winWin.transform, "ReplayButton", "REPLAY", new Vector2(0f, -246f), new Vector2(540f, 96f), btnSprite, new Color(0.95f, 0.65f, 0.12f), Color.white, 31f, font);
            Button winLevelsBtn = CreateUIButton(winWin.transform, "LevelsButton", "ALL LEVELS", new Vector2(0f, -368f), new Vector2(540f, 96f), btnSprite, new Color(0.22f, 0.56f, 0.90f), Color.white, 31f, font);

            // -------------------------------------------------------------
            // 6. GAME OVER PANEL
            // -------------------------------------------------------------
            GameObject gameOver = CreateFullScreenPanel(canvasObj.transform, "GameOverPanel");
            CreateUIImage(gameOver.transform, "DimOverlay", Vector2.zero, new Vector2(1080, 1920), null, new Color(0f, 0f, 0f, 0.78f), false);
            GameObject goWin = CreateUICard(gameOver.transform, "GameOverWindow", Vector2.zero, new Vector2(890f, 920f), cardSprite, new Color(0.18f, 0.13f, 0.19f, 1f));
            TMP_Text goTitle = CreateUIText(goWin.transform, "GameOverTitleText", "FELL INTO PIT HOLE!", new Vector2(0f, 290f), new Vector2(800f, 92f), 50f, new Color(1f, 0.36f, 0.36f), TextAlignmentOptions.Center, font);
            TMP_Text goHint = CreateUIText(goWin.transform, "GameOverHintText", "Tilt gently near hole rims!", new Vector2(0f, 150f), new Vector2(780f, 76f), 28f, new Color(0.90f, 0.92f, 0.98f), TextAlignmentOptions.Center, font);
            Button goRetryBtn = CreateUIButton(goWin.transform, "RetryButton", "TRY AGAIN", new Vector2(0f, -150f), new Vector2(520f, 102f), btnSprite, new Color(0.18f, 0.78f, 0.44f), Color.white, 34f, font);
            Button goMenuBtn = CreateUIButton(goWin.transform, "MenuButton", "MAIN MENU", new Vector2(0f, -280f), new Vector2(520f, 94f), btnSprite, new Color(0.84f, 0.28f, 0.28f), Color.white, 30f, font);

            // Attach dedicated per-panel scripts and wire each panel's own Inspector references
            GeometryMazeGameplayHudPanel hudPanel = hud.AddComponent<GeometryMazeGameplayHudPanel>();
            SerializedObject hudSo = new SerializedObject(hudPanel);
            SetProp(hudSo, "topHudBar", topBar.GetComponent<RectTransform>());
            SetProp(hudSo, "bottomHudBar", botBar.GetComponent<RectTransform>());
            SetProp(hudSo, "spiritLevelRing", levelOuter.rectTransform);
            SetProp(hudSo, "spiritLevelBubble", bubble.rectTransform);
            SetProp(hudSo, "levelTitleText", hudTitle);
            SetProp(hudSo, "modeBadgeText", hudMode);
            SetProp(hudSo, "timerText", hudTimer);
            SetProp(hudSo, "pinsText", hudPins);
            SetProp(hudSo, "controlsHintText", hudHint);
            SetProp(hudSo, "calibrationToastText", toastTxt);
            SetProp(hudSo, "calibrateButton", hudCalibrateBtn);
            SetProp(hudSo, "restartButton", hudRestartBtn);
            SetProp(hudSo, "pauseButton", hudPauseBtn);
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            GeometryMazePausePanel pausePanelComp = pause.AddComponent<GeometryMazePausePanel>();
            SerializedObject pauseSo = new SerializedObject(pausePanelComp);
            SetProp(pauseSo, "pauseWindow", pauseWin.GetComponent<RectTransform>());
            SetProp(pauseSo, "sensitivityRow", pauseWin.transform.Find("PauseSensitivityRow") as RectTransform);
            SetProp(pauseSo, "sensitivitySlider", pauseSensSlider);
            SetProp(pauseSo, "sensitivityText", pauseSensTxt);
            SetProp(pauseSo, "muteButton", pauseMuteBtn);
            SetProp(pauseSo, "muteText", pauseMuteTxt);
            SetProp(pauseSo, "calibrateButton", pauseCalBtn);
            SetProp(pauseSo, "resumeButton", pauseResumeBtn);
            SetProp(pauseSo, "restartButton", pauseRestartBtn);
            SetProp(pauseSo, "switchGameButton", pauseSwitchBtn);
            SetProp(pauseSo, "homeButton", pauseHomeBtn);
            pauseSo.ApplyModifiedPropertiesWithoutUndo();

            GeometryMazeWinPanel winPanelComp = winPanel.AddComponent<GeometryMazeWinPanel>();
            SerializedObject winSo = new SerializedObject(winPanelComp);
            SetProp(winSo, "winWindow", winWin.GetComponent<RectTransform>());
            SetProp(winSo, "titleText", winTitle);
            SetProp(winSo, "timeText", winTime);
            SetPropArray(winSo, "starIcons", winStars);
            SetProp(winSo, "nextButton", winNextBtn);
            SetProp(winSo, "replayButton", winReplayBtn);
            SetProp(winSo, "levelsButton", winLevelsBtn);
            winSo.ApplyModifiedPropertiesWithoutUndo();

            GeometryMazeGameOverPanel goPanelComp = gameOver.AddComponent<GeometryMazeGameOverPanel>();
            SerializedObject goSo = new SerializedObject(goPanelComp);
            SetProp(goSo, "gameOverWindow", goWin.GetComponent<RectTransform>());
            SetProp(goSo, "titleText", goTitle);
            SetProp(goSo, "hintText", goHint);
            SetProp(goSo, "retryButton", goRetryBtn);
            SetProp(goSo, "menuButton", goMenuBtn);
            goSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire coordinator & shared sprites on GeometryMazeUI
            SerializedObject uiSo = new SerializedObject(mazeUI);
            SetProp(uiSo, "gameplayHudPanel", hudPanel);
            SetProp(uiSo, "pausePanel", pausePanelComp);
            SetProp(uiSo, "winPanel", winPanelComp);
            SetProp(uiSo, "gameOverPanel", goPanelComp);

            SetProp(uiSo, "uiFont", font);
            SetProp(uiSo, "circleSprite", circleSprite);
            SetProp(uiSo, "uiCardSprite", cardSprite);
            SetProp(uiSo, "uiButtonSprite", btnSprite);
            SetProp(uiSo, "starSprite", starSprite);
            SetProp(uiSo, "deskWoodSprite", GeometryBoxSpriteGenerator.LoadSprite("Desk_Wood_Bg.png"));
            SetProp(uiSo, "graphPaperSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_GraphPaper_Bg.png"));
            SetProp(uiSo, "pillSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_Pill_9Slice.png"));
            SetProp(uiSo, "dottedRingSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_DottedRing.png"));
            SetProp(uiSo, "rulerDockSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_RulerDock.png"));
            SetProp(uiSo, "setSquareSprite", GeometryBoxSpriteGenerator.LoadSprite("UI_SetSquare.png"));
            SetProp(uiSo, "chromeBallSprite", GeometryBoxSpriteGenerator.LoadSprite("Chrome_Steel_Ball.png"));
            SetProp(uiSo, "eraserSprite", GeometryBoxSpriteGenerator.LoadSprite("Eraser_Bumper.png"));
            SetProp(uiSo, "magnetSprite", GeometryBoxSpriteGenerator.LoadSprite("Magnet_Tile.png"));
            SetProp(uiSo, "protractorSprite", GeometryBoxSpriteGenerator.LoadSprite("Protractor_Watermark.png"));
            SetProp(uiSo, "spinWheelSprite", GeometryBoxSpriteGenerator.LoadSprite("Geometry_SpinWheel.png"));
            SetProp(uiSo, "wheelPointerSprite", GeometryBoxSpriteGenerator.LoadSprite("Geometry_WheelPointer.png"));
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            mazeUI.SetExtraTutorialSprites(
                GeometryBoxSpriteGenerator.LoadSprite("Goal_Pocket.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Hole_Pit.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Gold_Pin.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Breakable_Chalk_Wall.png"),
                GeometryBoxSpriteGenerator.LoadSprite("OneWay_Valve_Gate.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Phone_Tilt_Icon.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Hand_Pointer_Icon.png"));

            mazeUI.SetExtraBoardPreviewSprites(
                GeometryBoxSpriteGenerator.LoadSprite("Tray_Plastic_Base.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Maze_Wall_Segment.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Box_Hinge.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Box_Clasp.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Ruler_Edge.png"),
                GeometryBoxSpriteGenerator.LoadSprite("Acrylic_Lid_Glare.png"),
                GeometryBoxSpriteGenerator.LoadSprite("UI_PitShield_Icon.png"),
                GeometryBoxSpriteGenerator.LoadSprite("School_Pencil.png"),
                GeometryBoxSpriteGenerator.LoadSprite("School_Sharpener.png"),
                GeometryBoxSpriteGenerator.LoadSprite("UI_CyberGraphPaper_Bg.png"));

            // Pre-bake ALL per-panel scripts, widgets & Inspector references directly into the scene hierarchy!
            GeometryMazeShopCatalog shopCat = EnsureShopCatalogAsset();
            Shader maskShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/GeometryBoxMaze/Shaders/GeometryMaze_SpotlightMask.shader");
            if (maskShader == null) maskShader = Resources.Load<Shader>("GeometryBoxMaze/Shaders/GeometryMaze_SpotlightMask");
            mazeUI.BuildSceneUIPreBaked(catalog, font, circleSprite, mapConfig, shopCat, maskShader);

            return mazeUI;
        }

        private static void SaveUIPanelPrefabs(Transform canvasRoot)
        {
            if (canvasRoot == null) return;
            EnsureFolder(PREFABS_FOLDER);
            EnsureFolder(UI_PANELS_PREFAB_FOLDER);

            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                GameObject panelGo = canvasRoot.GetChild(i).gameObject;
                if (!IsManagedUiPanelName(panelGo.name)) continue;
                string prefabPath = $"{UI_PANELS_PREFAB_FOLDER}/{panelGo.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(panelGo, prefabPath);
            }
        }

        private static bool IsManagedUiPanelName(string panelName)
        {
            return panelName == "GameplayHUDPanel"
                || panelName == "PausePanel"
                || panelName == "LevelCompletePanel"
                || panelName == "GameOverPanel"
                || panelName == "GlobalToastPill"
                || panelName == "LevelsMapPanel"
                || panelName == "SpinnerModalOverlay"
                || panelName == "ShieldModalOverlay"
                || panelName == "CosmeticsShopOverlay"
                || panelName == "TutorialGuideOverlay"
                || panelName == "MechanicHintBanner"
                || panelName == "TopFpsCounterCanvas";
        }

        private static Slider CreateSensitivitySlider(
            Transform parent,
            string name,
            Vector2 pos,
            Sprite cardSprite,
            Sprite fillSprite,
            Sprite circleSprite,
            TMP_FontAsset font,
            out TMP_Text labelTxt)
        {
            GameObject box = CreateUICard(parent, name, pos, new Vector2(740f, 134f), cardSprite, new Color(0.08f, 0.12f, 0.20f, 0.95f));
            labelTxt = CreateUIText(box.transform, "SensitivityLabel", "TILT SENSITIVITY: 1.2x", new Vector2(0f, 34f), new Vector2(680f, 42f), 25f, new Color(0.88f, 0.94f, 1f), TextAlignmentOptions.Center, font);

            GameObject sObj = new GameObject("Slider");
            sObj.transform.SetParent(box.transform, false);
            RectTransform sRt = sObj.AddComponent<RectTransform>();
            sRt.anchoredPosition = new Vector2(0f, -20f);
            sRt.sizeDelta = new Vector2(616f, 46f);

            Slider slider = sObj.AddComponent<Slider>();
            slider.minValue = 0.5f;
            slider.maxValue = 2.4f;
            slider.value = 1.15f;

            Image bg = CreateUIImage(sObj.transform, "Track", Vector2.zero, new Vector2(616f, 24f), cardSprite, new Color(0.18f, 0.24f, 0.36f, 1f), false);
            if (cardSprite != null) bg.type = Image.Type.Sliced;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.22f);
            faRt.anchorMax = new Vector2(1f, 0.78f);
            faRt.offsetMin = new Vector2(6f, 0f);
            faRt.offsetMax = new Vector2(-6f, 0f);
            Image fill = CreateUIImage(fillArea.transform, "Fill", Vector2.zero, Vector2.zero, fillSprite, new Color(0.25f, 0.85f, 0.96f, 1f), false);
            if (fillSprite != null) fill.type = Image.Type.Sliced;
            slider.fillRect = fill.rectTransform;

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(16f, 0f);
            haRt.offsetMax = new Vector2(-16f, 0f);
            Image handle = CreateUIImage(handleArea.transform, "Handle", Vector2.zero, new Vector2(42f, 42f), circleSprite, Color.white, true);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            return slider;
        }

        private static GameObject CreateFullScreenPanel(Transform parent, string name)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return obj;
        }

        private static GameObject CreateUICard(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color tint)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            if (sprite != null) img.type = Image.Type.Sliced;
            img.color = tint;
            return obj;
        }

        private static Image CreateUIImage(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color tint, bool preserveAspect)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.preserveAspect = preserveAspect;
            return img;
        }

        private static TMP_Text CreateUIText(Transform parent, string name, string content, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, TMP_FontAsset font)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TMP_Text txt = obj.AddComponent<TextMeshProUGUI>();
            if (font != null) txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyles.Bold;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateUIButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Sprite btnSprite, Color bgColor, Color textColor, float fontSize, TMP_FontAsset font)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = obj.AddComponent<Image>();
            img.sprite = btnSprite;
            if (btnSprite != null) img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;

            CreateUIText(obj.transform, "Text", label, Vector2.zero, size, fontSize, textColor, TextAlignmentOptions.Center, font);
            return btn;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
            string child = Path.GetFileName(folderPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }

        private static void SetProp(SerializedObject so, string name, Object value)
        {
            SerializedProperty prop = so.FindProperty(name);
            if (prop != null) prop.objectReferenceValue = value;
            else Debug.LogWarning($"[GeometryBoxMazeSetup] Serialized field '{name}' not found on {so.targetObject.GetType().Name}");
        }

        private static void SetPropIfNull(SerializedObject so, string name, Object value)
        {
            SerializedProperty prop = so.FindProperty(name);
            if (prop != null && prop.objectReferenceValue == null && value != null)
            {
                prop.objectReferenceValue = value;
            }
        }

        private static void SetPropArray(SerializedObject so, string name, Object[] values)
        {
            SerializedProperty prop = so.FindProperty(name);
            if (prop != null && prop.isArray && values != null)
            {
                prop.ClearArray();
                for (int i = 0; i < values.Length; i++)
                {
                    prop.InsertArrayElementAtIndex(i);
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }
            }
        }
    }
}
#endif
