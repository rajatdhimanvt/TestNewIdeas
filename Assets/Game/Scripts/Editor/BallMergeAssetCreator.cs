#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Editor utility to generate default assets, sample Ball Kits, environment Themes, 
/// and automatically build complete UGUI Canvas, panels, and visual button hierarchies in Unity.
/// Accessible via Unity Editor top menu: Tools -> Ball Merge.
/// </summary>
public static class BallMergeAssetCreator
{
    private const string DATA_FOLDER = "Assets/Game/Data";
    private const string KITS_FOLDER = "Assets/Game/Data/Kits";
    private const string THEMES_FOLDER = "Assets/Game/Data/Themes";

    [MenuItem("Tools/Ball Merge/1. Generate Default Level Assets, Kits & Themes")]
    public static void GenerateDefaultAssets()
    {
        EnsureFolderExists(DATA_FOLDER);
        EnsureFolderExists(KITS_FOLDER);
        EnsureFolderExists(THEMES_FOLDER);

        BallMergeSpriteImportProcessor.ConfigureAllManagedSprites();
        AssetDatabase.Refresh();

        // 1. Generate Classic Kit
        var classicTiersConfig = new[]
        {
            new { name = "Cherry", radius = 0.35f, color = new Color(0.95f, 0.2f, 0.25f), score = 2, mass = 0.8f, sprite = "Assets/Game/Sprites/BallKits/Ball_Classic_0_Cherry.png" },
            new { name = "Plum", radius = 0.50f, color = new Color(0.65f, 0.25f, 0.85f), score = 4, mass = 1.0f, sprite = "Assets/Game/Sprites/BallKits/Ball_Classic_1_Plum.png" },
            new { name = "Orange", radius = 0.70f, color = new Color(1.0f, 0.6f, 0.1f), score = 8, mass = 1.4f, sprite = "Assets/Game/Sprites/BallKits/Ball_Classic_2_Orange.png" },
            new { name = "Apple", radius = 0.95f, color = new Color(0.3f, 0.85f, 0.3f), score = 16, mass = 1.9f, sprite = "Assets/Game/Sprites/BallKits/Ball_Classic_3_Apple.png" },
            new { name = "Melon", radius = 1.25f, color = new Color(0.95f, 0.9f, 0.2f), score = 32, mass = 2.6f, sprite = "Assets/Game/Sprites/BallKits/Ball_Classic_4_Melon.png" },
            new { name = "Watermelon", radius = 1.60f, color = new Color(0.1f, 0.75f, 0.5f), score = 64, mass = 3.5f, sprite = "Assets/Game/Sprites/BallKits/Ball_Classic_5_Watermelon.png" }
        };
        BallKitSO classicKit = CreateKitAsset("classic_kit", "Classic Fruits", classicTiersConfig);

        // 2. Generate Ocean Kit
        var oceanTiersConfig = new[]
        {
            new { name = "Shell", radius = 0.35f, color = new Color(1.0f, 0.85f, 0.75f), score = 2, mass = 0.8f, sprite = "Assets/Game/Sprites/BallKits/Ball_Ocean_0_Shell.png" },
            new { name = "Starfish", radius = 0.50f, color = new Color(1.0f, 0.4f, 0.4f), score = 4, mass = 1.0f, sprite = "Assets/Game/Sprites/BallKits/Ball_Ocean_1_Starfish.png" },
            new { name = "Jellyfish", radius = 0.70f, color = new Color(0.9f, 0.4f, 0.9f), score = 8, mass = 1.4f, sprite = "Assets/Game/Sprites/BallKits/Ball_Ocean_2_Jellyfish.png" },
            new { name = "Crab", radius = 0.95f, color = new Color(0.95f, 0.3f, 0.2f), score = 16, mass = 1.9f, sprite = "Assets/Game/Sprites/BallKits/Ball_Ocean_3_Crab.png" },
            new { name = "Octopus", radius = 1.25f, color = new Color(0.5f, 0.2f, 0.7f), score = 32, mass = 2.6f, sprite = "Assets/Game/Sprites/BallKits/Ball_Ocean_4_Octopus.png" },
            new { name = "Whale", radius = 1.60f, color = new Color(0.1f, 0.4f, 0.9f), score = 64, mass = 3.5f, sprite = "Assets/Game/Sprites/BallKits/Ball_Ocean_5_Whale.png" }
        };
        BallKitSO oceanKit = CreateKitAsset("ocean_kit", "Ocean World", oceanTiersConfig);

        // 3. Generate Sky Kit
        var skyTiersConfig = new[]
        {
            new { name = "Cloud", radius = 0.35f, color = new Color(0.9f, 0.95f, 1.0f), score = 2, mass = 0.8f, sprite = "Assets/Game/Sprites/BallKits/Ball_Sky_0_Cloud.png" },
            new { name = "Bird", radius = 0.50f, color = new Color(0.3f, 0.75f, 1.0f), score = 4, mass = 1.0f, sprite = "Assets/Game/Sprites/BallKits/Ball_Sky_1_Bird.png" },
            new { name = "Kite", radius = 0.70f, color = new Color(1.0f, 0.5f, 0.2f), score = 8, mass = 1.4f, sprite = "Assets/Game/Sprites/BallKits/Ball_Sky_2_Kite.png" },
            new { name = "Airship", radius = 0.95f, color = new Color(0.85f, 0.3f, 0.3f), score = 16, mass = 1.9f, sprite = "Assets/Game/Sprites/BallKits/Ball_Sky_3_Airship.png" },
            new { name = "Moon", radius = 1.25f, color = new Color(0.95f, 0.95f, 0.7f), score = 32, mass = 2.6f, sprite = "Assets/Game/Sprites/BallKits/Ball_Sky_4_Moon.png" },
            new { name = "Star", radius = 1.60f, color = new Color(1.0f, 0.85f, 0.1f), score = 64, mass = 3.5f, sprite = "Assets/Game/Sprites/BallKits/Ball_Sky_5_Star.png" }
        };
        BallKitSO skyKit = CreateKitAsset("sky_kit", "Sky High", skyTiersConfig);

        // 4. Generate Visual Environment Themes
        CreateThemeAsset("dark_theme", "Dark Cosmic", new Color(0.12f, 0.13f, 0.18f), new Color(0.2f, 0.65f, 1.0f, 0.8f), new Color(1.0f, 0.3f, 0.3f, 0.4f), "Assets/Game/Sprites/BallMergeUI/Theme_Strip_Cosmic.png");
        CreateThemeAsset("ocean_theme", "Ocean Depth", new Color(0.04f, 0.11f, 0.22f), new Color(0.12f, 0.82f, 0.85f, 0.8f), new Color(1.0f, 0.5f, 0.2f, 0.4f), "Assets/Game/Sprites/BallMergeUI/Theme_Strip_Ocean.png");
        CreateThemeAsset("sky_theme", "Sky Breeze", new Color(0.16f, 0.29f, 0.49f), new Color(0.48f, 0.91f, 1.0f, 0.85f), new Color(1.0f, 0.4f, 0.7f, 0.4f), "Assets/Game/Sprites/BallMergeUI/Theme_Strip_Sky.png");
        CreateThemeAsset("sunset_theme", "Sunset Glow", new Color(0.16f, 0.08f, 0.21f), new Color(1.0f, 0.49f, 0.2f, 0.85f), new Color(1.0f, 0.82f, 0.0f, 0.4f), "Assets/Game/Sprites/BallMergeUI/Theme_Strip_Sunset.png");

        // 5. Create or update LevelDataSO assets (Endless, Level 1 & Default)
        LevelDataSO endlessData = CreateOrUpdateLevelAsset($"{DATA_FOLDER}/LevelData_Endless.asset", "Endless Mode", GameMode.Endless, 0, 0, 0, classicKit);
        LevelDataSO level1Data = CreateOrUpdateLevelAsset($"{DATA_FOLDER}/LevelData_Level1.asset", "Level 1: Target 500", GameMode.Level, 1, 500, 30, classicKit);

        string defaultPath = $"{DATA_FOLDER}/LevelData_Default.asset";
        LevelDataSO levelData = AssetDatabase.LoadAssetAtPath<LevelDataSO>(defaultPath);
        if (levelData == null)
        {
            levelData = ScriptableObject.CreateInstance<LevelDataSO>();
            AssetDatabase.CreateAsset(levelData, defaultPath);
        }

        levelData.gameMode = GameMode.Endless;
        levelData.levelNumber = 0;
        levelData.targetScore = 0;
        levelData.maxDrops = 0;
        levelData.levelName = "Classic Endless";
        levelData.defaultKit = classicKit;
        levelData.allTiers = classicKit.ballTiers;
        levelData.droppableTiers = classicKit.droppableTiers;
        levelData.containerWidth = 5.5f;
        levelData.containerHeight = 8.5f;
        levelData.wallThickness = 0.5f;
        levelData.dropHeight = 3.8f;
        levelData.dropCooldown = 0.5f;
        levelData.dangerLineY = 2.5f;
        levelData.dangerTimeLimit = 3.0f;

        EditorUtility.SetDirty(levelData);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[BallMergeAssetCreator] Successfully created Ball Kits, Environment Themes, Endless Data & Level 1 Data!");
        Selection.activeObject = levelData;
    }

    private static LevelDataSO CreateOrUpdateLevelAsset(string assetPath, string levelName, GameMode mode, int levelNum, int targetScore, int maxDrops, BallKitSO kit)
    {
        LevelDataSO data = AssetDatabase.LoadAssetAtPath<LevelDataSO>(assetPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<LevelDataSO>();
            AssetDatabase.CreateAsset(data, assetPath);
        }

        data.gameMode = mode;
        data.levelName = levelName;
        data.levelNumber = levelNum;
        data.targetScore = targetScore;
        data.maxDrops = maxDrops;
        data.defaultKit = kit;
        if (kit != null)
        {
            data.allTiers = kit.ballTiers;
            data.droppableTiers = kit.droppableTiers;
        }
        data.containerWidth = 5.5f;
        data.containerHeight = 8.5f;
        data.wallThickness = 0.5f;
        data.dropHeight = 3.8f;
        data.dropCooldown = 0.5f;
        data.dangerLineY = 2.5f;
        data.dangerTimeLimit = 3.0f;

        EditorUtility.SetDirty(data);
        return data;
    }

    private static BallKitSO CreateKitAsset<TConfig>(string kitId, string kitName, TConfig[] tiersConfig) where TConfig : class
    {
        string kitFolderPath = $"{KITS_FOLDER}/{kitId}";
        EnsureFolderExists(kitFolderPath);

        var allTiers = new List<BallDataSO>();

        for (int i = 0; i < tiersConfig.Length; i++)
        {
            dynamic cfg = tiersConfig[i];
            string ballName = cfg.name;
            string ballAssetPath = $"{kitFolderPath}/BallData_Tier_{i}_{ballName}.asset";

            BallDataSO ballData = AssetDatabase.LoadAssetAtPath<BallDataSO>(ballAssetPath);
            if (ballData == null)
            {
                ballData = ScriptableObject.CreateInstance<BallDataSO>();
                AssetDatabase.CreateAsset(ballData, ballAssetPath);
            }

            ballData.tier = i;
            ballData.ballName = ballName;
            ballData.radius = cfg.radius;
            ballData.ballColor = cfg.color;
            ballData.ballSprite = AssetDatabase.LoadAssetAtPath<Sprite>(cfg.sprite);
            ballData.scoreValue = cfg.score;
            ballData.mass = cfg.mass;
            ballData.bounciness = 0.2f;
            ballData.friction = 0.4f;

            EditorUtility.SetDirty(ballData);
            allTiers.Add(ballData);
        }

        string kitAssetPath = $"{KITS_FOLDER}/BallKit_{kitId}.asset";
        BallKitSO kitSO = AssetDatabase.LoadAssetAtPath<BallKitSO>(kitAssetPath);
        if (kitSO == null)
        {
            kitSO = ScriptableObject.CreateInstance<BallKitSO>();
            AssetDatabase.CreateAsset(kitSO, kitAssetPath);
        }

        kitSO.kitId = kitId;
        kitSO.kitName = kitName;
        if (allTiers.Count > 0 && allTiers[allTiers.Count - 1] != null)
        {
            kitSO.kitIcon = allTiers[allTiers.Count - 1].ballSprite;
        }
        kitSO.ballTiers = allTiers;
        kitSO.droppableTiers = new List<BallDataSO>
        {
            allTiers[0],
            allTiers[1],
            allTiers[2]
        };

        EditorUtility.SetDirty(kitSO);
        return kitSO;
    }

    private static ThemeDataSO CreateThemeAsset(string themeId, string themeName, Color bgCol, Color wallCol, Color dangerCol, string iconPath = null)
    {
        string themeAssetPath = $"{THEMES_FOLDER}/ThemeData_{themeId}.asset";
        ThemeDataSO themeSO = AssetDatabase.LoadAssetAtPath<ThemeDataSO>(themeAssetPath);
        if (themeSO == null)
        {
            themeSO = ScriptableObject.CreateInstance<ThemeDataSO>();
            AssetDatabase.CreateAsset(themeSO, themeAssetPath);
        }

        themeSO.themeId = themeId;
        themeSO.themeName = themeName;
        themeSO.backgroundColor = bgCol;
        themeSO.wallColor = wallCol;
        themeSO.dangerLineColor = dangerCol;
        if (!string.IsNullOrEmpty(iconPath))
        {
            themeSO.themeIcon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        }

        EditorUtility.SetDirty(themeSO);
        return themeSO;
    }

    private static void EnsureFolderExists(string folderPath)
    {
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            string parent = Path.GetDirectoryName(folderPath).Replace('\\', '/');
            string folderName = Path.GetFileName(folderPath);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolderExists(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
            AssetDatabase.Refresh();
        }
    }

    [MenuItem("Tools/Ball Merge/2. Auto Setup Complete Game Scene")]
    public static void AutoSetupScene()
    {
        // 1. Ensure assets & block library exist
        GenerateDefaultAssets();
        BlockLibrarySO blockLib = BlockLevelSetupUtility.EnsureBlockLibraryAndDefinitions();
        BlockLevelSetupUtility.EnsureSampleLevelsAndDatabase(blockLib);
        string levelPath = $"{DATA_FOLDER}/LevelData_Default.asset";
        LevelDataSO levelData = AssetDatabase.LoadAssetAtPath<LevelDataSO>(levelPath);

        // 2. Setup Main Camera
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            camObj.tag = "MainCamera";
        }
        cam.orthographic = true;
        cam.orthographicSize = 5.5f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.backgroundColor = new Color(0.12f, 0.13f, 0.18f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        if (cam.GetComponent<CameraShake2D>() == null) cam.gameObject.AddComponent<CameraShake2D>();

        // 3. Setup Managers GameObject
        GameObject managersObj = GameObject.Find("[Managers]");
        if (managersObj == null) managersObj = new GameObject("[Managers]");

        DependencyManager dm = managersObj.GetComponent<DependencyManager>();
        if (dm == null) dm = managersObj.AddComponent<DependencyManager>();

        GameManager gm = managersObj.GetComponent<GameManager>();
        if (gm == null) gm = managersObj.AddComponent<GameManager>();

        AudioManager am = managersObj.GetComponent<AudioManager>();
        if (am == null) am = managersObj.AddComponent<AudioManager>();

        BallMergeManager bmm = managersObj.GetComponent<BallMergeManager>();
        if (bmm == null) bmm = managersObj.AddComponent<BallMergeManager>();
        bmm.SetLevelData(levelData);

        FloatingScoreManager fsm = managersObj.GetComponent<FloatingScoreManager>();
        if (fsm == null) fsm = managersObj.AddComponent<FloatingScoreManager>();

        // Setup PlayerDataManager
        PlayerDataManager pdm = managersObj.GetComponent<PlayerDataManager>();
        if (pdm == null) pdm = managersObj.AddComponent<PlayerDataManager>();

        // Setup AdsManager
        AdsManager adsMgr = managersObj.GetComponent<AdsManager>();
        if (adsMgr == null) adsMgr = managersObj.AddComponent<AdsManager>();

        // Setup BallKitManager
        BallKitManager bkm = managersObj.GetComponent<BallKitManager>();
        if (bkm == null) bkm = managersObj.AddComponent<BallKitManager>();

        string classicPath = $"{KITS_FOLDER}/BallKit_classic_kit.asset";
        string oceanPath = $"{KITS_FOLDER}/BallKit_ocean_kit.asset";
        string skyPath = $"{KITS_FOLDER}/BallKit_sky_kit.asset";

        BallKitSO classicKit = AssetDatabase.LoadAssetAtPath<BallKitSO>(classicPath);
        BallKitSO oceanKit = AssetDatabase.LoadAssetAtPath<BallKitSO>(oceanPath);
        BallKitSO skyKit = AssetDatabase.LoadAssetAtPath<BallKitSO>(skyPath);

        var kits = new List<BallKitSO>();
        if (classicKit != null) kits.Add(classicKit);
        if (oceanKit != null) kits.Add(oceanKit);
        if (skyKit != null) kits.Add(skyKit);

        bkm.RegisterKits(kits, classicKit);

        // Setup ThemeManager
        ThemeManager tm = managersObj.GetComponent<ThemeManager>();
        if (tm == null) tm = managersObj.AddComponent<ThemeManager>();

        string darkThemePath = $"{THEMES_FOLDER}/ThemeData_dark_theme.asset";
        string oceanThemePath = $"{THEMES_FOLDER}/ThemeData_ocean_theme.asset";
        string skyThemePath = $"{THEMES_FOLDER}/ThemeData_sky_theme.asset";
        string sunsetThemePath = $"{THEMES_FOLDER}/ThemeData_sunset_theme.asset";

        ThemeDataSO darkTheme = AssetDatabase.LoadAssetAtPath<ThemeDataSO>(darkThemePath);
        ThemeDataSO oceanTheme = AssetDatabase.LoadAssetAtPath<ThemeDataSO>(oceanThemePath);
        ThemeDataSO skyTheme = AssetDatabase.LoadAssetAtPath<ThemeDataSO>(skyThemePath);
        ThemeDataSO sunsetTheme = AssetDatabase.LoadAssetAtPath<ThemeDataSO>(sunsetThemePath);

        var themes = new List<ThemeDataSO>();
        if (darkTheme != null) themes.Add(darkTheme);
        if (oceanTheme != null) themes.Add(oceanTheme);
        if (skyTheme != null) themes.Add(skyTheme);
        if (sunsetTheme != null) themes.Add(sunsetTheme);

        tm.RegisterThemes(themes, darkTheme);

        // 4. Setup Gameplay GameObject
        GameObject gameplayObj = GameObject.Find("[Gameplay]");
        if (gameplayObj == null) gameplayObj = new GameObject("[Gameplay]");

        GameplayController gc = gameplayObj.GetComponent<GameplayController>();
        if (gc == null) gc = gameplayObj.AddComponent<GameplayController>();

        ContainerBoundary cb = gameplayObj.GetComponent<ContainerBoundary>();
        if (cb == null) cb = gameplayObj.AddComponent<ContainerBoundary>();
        cb.Setup(levelData);

        // 5. Setup DangerLine
        GameObject dangerLineObj = GameObject.Find("DangerLine");
        if (dangerLineObj == null)
        {
            dangerLineObj = new GameObject("DangerLine");
            dangerLineObj.transform.SetParent(gameplayObj.transform);
        }
        DangerLine dl = dangerLineObj.GetComponent<DangerLine>();
        if (dl == null) dl = dangerLineObj.AddComponent<DangerLine>();
        dl.Setup(levelData);

        // 6. Setup BallDropper
        GameObject dropperObj = GameObject.Find("BallDropper");
        if (dropperObj == null)
        {
            dropperObj = new GameObject("BallDropper");
            dropperObj.transform.SetParent(gameplayObj.transform);
        }
        BallDropper bd = dropperObj.GetComponent<BallDropper>();
        if (bd == null) bd = dropperObj.AddComponent<BallDropper>();
        bd.Setup(levelData);

        // 6b. Setup LevelBlockManager
        GameObject blockMgrObj = GameObject.Find("LevelBlockManager");
        if (blockMgrObj == null)
        {
            blockMgrObj = new GameObject("LevelBlockManager");
            blockMgrObj.transform.SetParent(gameplayObj.transform);
        }
        LevelBlockManager lbm = blockMgrObj.GetComponent<LevelBlockManager>();
        if (lbm == null)
        {
            lbm = blockMgrObj.AddComponent<LevelBlockManager>();
        }

        // 6c. Setup ThemeAnimatedBackground
        GameObject bgFxObj = GameObject.Find("ThemeAnimatedBackground");
        if (bgFxObj == null)
        {
            bgFxObj = new GameObject("ThemeAnimatedBackground");
            bgFxObj.transform.SetParent(gameplayObj.transform);
        }
        ThemeAnimatedBackground tab = bgFxObj.GetComponent<ThemeAnimatedBackground>();
        if (tab == null)
        {
            tab = bgFxObj.AddComponent<ThemeAnimatedBackground>();
        }

        SerializedObject gcSo = new SerializedObject(gc);
        SafeSetProperty(gcSo, "blockManager", lbm);
        SafeSetProperty(gcSo, "animatedBackground", tab);
        gcSo.ApplyModifiedPropertiesWithoutUndo();

        // Initialize Level in GameplayController
        gc.InitializeLevel(levelData);

        // 7. Setup UI Canvas, Visual Hierarchy and Auto-Wire Buttons
        SetupUICanvas();

        // Apply theme visual update
        tm.ApplyCurrentTheme();

        // Mark scene dirty so changes are saved
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        Debug.Log("[BallMergeAssetCreator] COMPLETE GAME SCENE & UI CANVAS GENERATED SUCCESSFULLY!");
    }

    [MenuItem("Tools/Ball Merge/3. Rebuild Main Menu Panel (Hyper-Casual)")]
    public static void RebuildMainMenuOnly()
    {
        LoadUISprites();
        GameObject uiObj = FindOrCreateUICanvasObject();
        BuildMainMenuPanel(uiObj);

        UIManager uim = uiObj.GetComponent<UIManager>();
        if (uim != null)
        {
            SetPanelActiveStates(uiObj, typeof(MainMenuPanel));
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[BallMergeAssetCreator] Hyper-Casual Main Menu Panel rebuilt successfully!");
    }

    [MenuItem("Tools/Ball Merge/7. Apply Pro UI Polish to GameTest & Prefabs")]
    public static void PolishGameTestUIAndPrefabsMenu()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.path != BlockLevelSetupUtility.GAME_TEST_SCENE_PATH)
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(BlockLevelSetupUtility.GAME_TEST_SCENE_PATH);
            }
            else
            {
                return;
            }
        }

        ApplyProUIPolishToActiveSceneAndPrefabs(saveScene: true);
    }

    public static void ApplyProUIPolishToActiveSceneAndPrefabs(bool saveScene)
    {
        GenerateDefaultAssets();
        BlockLevelSetupUtility.EnsureBlockLibraryAndDefinitions();
        SetupUICanvas(applyEditModeVisibility: true);
        SyncUIPanelPrefabs();

        Scene active = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(active);
        if (saveScene)
        {
            EditorSceneManager.SaveScene(active);
            AssetDatabase.SaveAssets();
        }
        Debug.Log("[BallMergeAssetCreator] Pro UI Polish (Sprites, Kits, Themes, Blocks, All 14 UI Panels & Prefabs) applied & synced!");
    }

    private static void SyncUIPanelPrefabs()
    {
        GameObject uiObj = FindOrCreateUICanvasObject();
        if (uiObj == null) return;

        const string prefabFolder = "Assets/Game/Prefab/ui Panels";
        EnsureFolderExists(prefabFolder);

        UIBasePanel[] panels = uiObj.GetComponentsInChildren<UIBasePanel>(true);
        foreach (UIBasePanel panel in panels)
        {
            if (panel == null || panel.transform.parent != uiObj.transform) continue;

            GameObject go = panel.gameObject;
            bool wasActive = go.activeSelf;
            go.SetActive(true);
            string prefabPath = $"{prefabFolder}/{go.name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            go.SetActive(wasActive);
        }

        // Also keep LevelScrollView.prefab synced with new 3D map sprites
        LevelMapController lmc = uiObj.GetComponentInChildren<LevelMapController>(true);
        if (lmc != null)
        {
            PrefabUtility.ApplyPrefabInstance(lmc.gameObject, InteractionMode.AutomatedAction);
        }
        AssetDatabase.SaveAssets();
    }

    private const string UI_RESOURCES_FOLDER = "Assets/Resources/BallMerge/UI";
    private const string BALL_UI_FOLDER = "Assets/Game/Sprites/BallMergeUI";
    private const string BALL_KITS_FOLDER = "Assets/Game/Sprites/BallKits";
    public const string LILITA_FONT_ASSET_PATH = "Assets/Resources/BallMerge/UI/LilitaOne SDF.asset";
    private const string LILITA_TTF_PATH = "Assets/Game/LilitaOne-Regular.ttf";

    private static TMP_FontAsset s_lilitaFont;
    private static Sprite s_btnGreen;
    private static Sprite s_btnYellow;
    private static Sprite s_btnBlue;
    private static Sprite s_btnRed;
    private static Sprite s_btnOrange;
    private static Sprite s_btnSquareBlue;
    private static Sprite s_btnSquarePurple;
    private static Sprite s_btnSquareRed;
    private static Sprite s_frameBlue;
    private static Sprite s_frameCyan;
    private static Sprite s_framePurple;
    private static Sprite s_frameGoldPanel;
    private static Sprite s_framePurpleGoldCard;
    private static Sprite s_frameHudTopBar;
    private static Sprite s_frameSplashGold;
    private static Sprite s_pillGoldDark;
    private static Sprite s_pillCyanDark;
    private static Sprite s_bannerBlue;
    private static Sprite s_bannerYellow;
    private static Sprite s_bannerPurpleGold;
    private static Sprite s_bannerScrollGold;
    private static Sprite s_bannerRedRibbon;
    private static Sprite s_bannerFreeRibbon;
    private static Sprite s_circleSprite;

    // Backgrounds & Containers
    private static Sprite s_bgCosmicMenu;
    private static Sprite s_bgSplashCosmic;
    private static Sprite s_mapBackdrop;
    private static Sprite s_containerGlassU;
    private static Sprite s_loadingStripedFill;
    private static Sprite s_dayCardBase;

    // Theme Strips
    private static Sprite s_stripCosmic;
    private static Sprite s_stripOcean;
    private static Sprite s_stripSky;
    private static Sprite s_stripSunset;

    // Icons, Mascots, Map & Wheel
    private static Sprite s_logoBallMerge;
    private static Sprite s_iconShop;
    private static Sprite s_iconHome;
    private static Sprite s_iconCalendar;
    private static Sprite s_iconGear;
    private static Sprite s_iconTick;
    private static Sprite s_iconCheckGreen;
    private static Sprite s_iconCoin;
    private static Sprite s_iconCoinWheel;
    private static Sprite s_iconPlusGreen;
    private static Sprite s_iconTrophy;
    private static Sprite s_iconRankTrophy;
    private static Sprite s_iconTasksClipboard;
    private static Sprite s_iconChest;
    private static Sprite s_iconChestOpen;
    private static Sprite s_iconGift;
    private static Sprite s_iconWheel;
    private static Sprite s_spinWheelBase;
    private static Sprite s_wheelPointerRed;
    private static Sprite s_iconBack;
    private static Sprite s_iconPause;
    private static Sprite s_iconSpeaker;
    private static Sprite s_iconMusic;
    private static Sprite s_iconStar;
    private static Sprite s_iconStarLocked;
    private static Sprite s_iconClose;
    private static Sprite s_iconLock;
    private static Sprite s_iconDropGreen;
    private static Sprite s_iconBlocksCross;
    private static Sprite s_iconBallKitsTrio;
    private static Sprite s_iconThemesCards;
    private static Sprite s_iconQuitDoor;
    private static Sprite s_iconMapPin;
    private static Sprite s_iconPlayTri;
    private static Sprite s_badgeShieldPurple;
    private static Sprite s_badgeComboBurst;

    // Campaign Map 3D Nodes & Mascots
    private static Sprite s_nodeGreen3D;
    private static Sprite s_nodeGold3D;
    private static Sprite s_nodeLocked3D;
    private static Sprite s_mascotSlimeBlue;
    private static Sprite s_mascotSlimeGreen;
    private static Sprite s_slimeBody;
    private static Sprite s_slimeFace;
    private static Sprite s_slimeEyes;

    // Kit Preview Icons (Classic / Ocean / Sky)
    private static Sprite s_fruitCherry;
    private static Sprite s_fruitPlum;
    private static Sprite s_fruitOrange;
    private static Sprite s_fruitApple;
    private static Sprite s_fruitMelon;
    private static Sprite s_fruitWatermelon;
    private static Sprite s_oceanShell;
    private static Sprite s_oceanStarfish;
    private static Sprite s_oceanWhale;
    private static Sprite s_skyCloud;
    private static Sprite s_skyBird;
    private static Sprite s_skyStar;

    public static TMP_FontAsset EnsureLilitaOneFontAsset()
    {
        if (s_lilitaFont != null && s_lilitaFont.material != null) return s_lilitaFont;

        EnsureFolderExists(UI_RESOURCES_FOLDER);
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LILITA_FONT_ASSET_PATH);
        if (existing != null && existing.material != null && existing.atlasTexture != null)
        {
            ApplyCrispFontMaterialStyle(existing.material);
            s_lilitaFont = existing;
            return s_lilitaFont;
        }

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(LILITA_TTF_PATH);
        if (sourceFont == null)
        {
            Debug.LogWarning($"[BallMergeAssetCreator] Font not found at {LILITA_TTF_PATH}; falling back to TMP default font.");
            return TMP_Settings.defaultFontAsset;
        }

        if (existing != null)
        {
            AssetDatabase.DeleteAsset(LILITA_FONT_ASSET_PATH);
        }

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);

        if (fontAsset == null)
        {
            return TMP_Settings.defaultFontAsset;
        }

        fontAsset.name = "LilitaOne SDF";
        AssetDatabase.CreateAsset(fontAsset, LILITA_FONT_ASSET_PATH);

        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = "LilitaOne SDF Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
        }

        if (fontAsset.material != null)
        {
            fontAsset.material.name = "LilitaOne SDF Material";
            ApplyCrispFontMaterialStyle(fontAsset.material);
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        s_lilitaFont = fontAsset;
        return s_lilitaFont;
    }

    private static void ApplyCrispFontMaterialStyle(Material mat)
    {
        if (mat == null) return;
        if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth))
        {
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.16f);
        }
        if (mat.HasProperty(ShaderUtilities.ID_OutlineColor))
        {
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.04f, 0.06f, 0.16f, 0.96f));
        }
        if (mat.HasProperty(ShaderUtilities.ID_FaceDilate))
        {
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.04f);
        }
        EditorUtility.SetDirty(mat);
    }

    private static Sprite GetCircleSprite()
    {
        if (s_circleSprite != null) return s_circleSprite;
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float center = size * 0.5f;
        float radius = center - 1f;
        Color[] cols = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                float alpha = Mathf.Clamp01((radius - dist) + 0.5f);
                cols[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        s_circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return s_circleSprite;
    }

    private static Sprite LoadFirstSprite(string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
    }

    private static Dictionary<string, Sprite> LoadSpriteMap(string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<Sprite>()
            .GroupBy(s => s.name)
            .ToDictionary(g => g.Key, g => g.First());
    }

    private static Sprite LoadUISprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{BALL_UI_FOLDER}/{fileName}");
    }

    private static Sprite LoadKitSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{BALL_KITS_FOLDER}/{fileName}");
    }

    private static void LoadUISprites()
    {
        BallMergeSpriteImportProcessor.ConfigureAllManagedSprites();
        s_lilitaFont = EnsureLilitaOneFontAsset();

        // Fallback legacy sheets for any icons still reused (speaker, music, back)
        var pack1 = LoadSpriteMap("Assets/Game/Sprites/Full sprite sheet/UI-pack_Sprite_1.png");
        pack1.TryGetValue("UI-pack_Sprite_1_2", out s_iconHome);
        pack1.TryGetValue("UI-pack_Sprite_1_3", out s_iconCalendar);
        pack1.TryGetValue("UI-pack_Sprite_1_5", out s_iconTick);
        pack1.TryGetValue("UI-pack_Sprite_1_68", out s_iconWheel);
        pack1.TryGetValue("UI-pack_Sprite_1_80", out s_iconBack);

        var mainSheet = LoadSpriteMap("Assets/Game/Sprites/Main Sprite/Spritesheet.png");
        mainSheet.TryGetValue("Spritesheet_5", out s_iconSpeaker);
        mainSheet.TryGetValue("Spritesheet_10", out s_iconMusic);
        mainSheet.TryGetValue("Spritesheet_17", out s_iconClose);

        // New Glossy Ball Merge UI Pack
        s_btnGreen = LoadUISprite("Btn_Capsule_Green.png");
        s_btnYellow = LoadUISprite("Btn_Capsule_Gold.png");
        s_btnBlue = LoadUISprite("Btn_Capsule_Blue.png");
        s_btnRed = LoadUISprite("Btn_Capsule_Red.png");
        s_btnOrange = LoadUISprite("Btn_Capsule_Orange.png");

        s_btnSquareBlue = LoadUISprite("Btn_Square_Blue.png");
        s_btnSquarePurple = LoadUISprite("Btn_Square_Purple.png");
        s_btnSquareRed = LoadUISprite("Btn_Square_Red.png");

        s_frameGoldPanel = LoadUISprite("Panel_GoldFrame.png");
        s_framePurpleGoldCard = LoadUISprite("Card_Purple_GoldFrame.png");
        s_frameHudTopBar = LoadUISprite("Hud_TopBar_GoldFrame.png");
        s_frameSplashGold = LoadUISprite("Frame_Splash_Gold.png");
        s_pillGoldDark = LoadUISprite("Pill_GoldTrim_Dark.png");
        s_pillCyanDark = LoadUISprite("Pill_CyanBorder_Dark.png");

        s_frameBlue = s_frameGoldPanel;
        s_frameCyan = s_pillCyanDark != null ? s_pillCyanDark : s_frameGoldPanel;
        s_framePurple = s_framePurpleGoldCard != null ? s_framePurpleGoldCard : s_frameGoldPanel;

        s_bannerPurpleGold = LoadUISprite("Banner_Purple_Gold.png");
        s_bannerScrollGold = LoadUISprite("Banner_Scroll_Gold.png");
        s_bannerRedRibbon = LoadUISprite("Banner_Ribbon_Red.png");
        s_bannerFreeRibbon = LoadUISprite("Banner_Free_Ribbon.png");
        s_bannerBlue = s_bannerPurpleGold != null ? s_bannerPurpleGold : s_frameGoldPanel;
        s_bannerYellow = s_bannerScrollGold != null ? s_bannerScrollGold : s_bannerPurpleGold;

        s_bgCosmicMenu = LoadUISprite("Bg_Cosmic_Menu.png");
        s_bgSplashCosmic = LoadUISprite("Bg_Splash_Cosmic.png");
        s_mapBackdrop = LoadUISprite("Map_FloatingIslands_Bg.png") ?? LoadFirstSprite("Assets/Game/Sprites/Main Sprite/Gemini_Generated_Image_edwvwoedwvwoedwv.png");
        s_containerGlassU = LoadUISprite("Container_Glass_U.png");
        s_loadingStripedFill = LoadUISprite("LoadingBar_Striped_Fill.png");
        s_dayCardBase = LoadUISprite("Card_Day_Base.png");

        s_stripCosmic = LoadUISprite("Theme_Strip_Cosmic.png");
        s_stripOcean = LoadUISprite("Theme_Strip_Ocean.png");
        s_stripSky = LoadUISprite("Theme_Strip_Sky.png");
        s_stripSunset = LoadUISprite("Theme_Strip_Sunset.png");

        s_logoBallMerge = LoadUISprite("Logo_BallMerge.png");
        s_iconShop = LoadUISprite("Icon_Shop_Cart.png") ?? s_iconShop;
        s_iconGear = LoadUISprite("Btn_Settings_Glossy.png") ?? LoadUISprite("Btn_Settings_Circle.png");
        s_iconCheckGreen = LoadUISprite("Icon_Check_Green.png");
        s_iconCoin = LoadUISprite("Icon_Coin_Star.png") ?? LoadUISprite("Icon_Coin_Wheel.png");
        s_iconCoinWheel = LoadUISprite("Icon_Coin_Wheel.png") ?? s_iconCoin;
        s_iconPlusGreen = LoadUISprite("Btn_Plus_Green.png");
        s_iconTrophy = LoadUISprite("Icon_Trophy_Gold.png") ?? LoadUISprite("Icon_Trophy_Sparkle.png");
        s_iconRankTrophy = LoadUISprite("Icon_Rank_Trophy.png") ?? s_iconTrophy;
        s_iconTasksClipboard = LoadUISprite("Icon_Tasks_Clipboard.png") ?? s_iconTick;
        s_iconChest = LoadUISprite("Chest_Closed.png");
        s_iconChestOpen = LoadUISprite("Chest_Open.png");
        s_iconGift = LoadUISprite("Gift_Red_Small.png") ?? LoadUISprite("Gift_Red_Large.png");
        s_spinWheelBase = LoadUISprite("SpinWheel_6Slice.png");
        s_wheelPointerRed = LoadUISprite("Wheel_Pointer_Red.png");
        s_iconPause = LoadUISprite("Btn_Pause_Round.png");
        s_iconStar = LoadUISprite("Icon_Star_Gold.png");
        s_iconStarLocked = LoadUISprite("Icon_Star_Locked.png");
        s_iconLock = LoadUISprite("Icon_Padlock_Gold.png");
        s_iconDropGreen = LoadUISprite("Icon_Drop_Green.png");
        s_iconBlocksCross = LoadUISprite("Icon_Blocks_Cross.png");
        s_iconBallKitsTrio = LoadUISprite("Icon_BallKits_Trio.png");
        s_iconThemesCards = LoadUISprite("Icon_Themes_Cards.png");
        s_iconQuitDoor = LoadUISprite("Icon_Quit_Door.png");
        s_iconMapPin = LoadUISprite("Icon_Map_Pin.png");
        s_iconPlayTri = LoadUISprite("Icon_Play_Triangle.png");
        s_badgeShieldPurple = LoadUISprite("Badge_Shield_PurpleGold.png");
        s_badgeComboBurst = LoadUISprite("Badge_Combo_Burst.png");

        s_nodeGreen3D = LoadUISprite("Node_Green_3D.png");
        s_nodeGold3D = LoadUISprite("Node_Gold_3D.png");
        s_nodeLocked3D = LoadUISprite("Node_Locked_3D.png");
        s_mascotSlimeBlue = LoadUISprite("Mascot_Slime_Blue.png");
        s_mascotSlimeGreen = LoadUISprite("Mascot_Slime_Green.png");

        s_slimeBody = LoadFirstSprite("Assets/Game/Sprites/Slime/ChatGPT Image Mar 26, 2026, 11_01_24 AM-Photoroom 2.png");
        s_slimeFace = LoadFirstSprite("Assets/Game/Sprites/Slime/ChatGPT Image Mar 30, 2026, 06_54_10 PM-Photoroom.png");
        s_slimeEyes = LoadFirstSprite("Assets/Game/Sprites/Slime/ChatGPT Image Mar 27, 2026, 12_57_54 PM.png");

        s_fruitCherry = LoadKitSprite("Ball_Classic_0_Cherry.png");
        s_fruitPlum = LoadKitSprite("Ball_Classic_1_Plum.png");
        s_fruitOrange = LoadKitSprite("Ball_Classic_2_Orange.png");
        s_fruitApple = LoadKitSprite("Ball_Classic_3_Apple.png");
        s_fruitMelon = LoadKitSprite("Ball_Classic_4_Melon.png");
        s_fruitWatermelon = LoadKitSprite("Ball_Classic_5_Watermelon.png");
        s_oceanShell = LoadKitSprite("Ball_Ocean_0_Shell.png");
        s_oceanStarfish = LoadKitSprite("Ball_Ocean_1_Starfish.png");
        s_oceanWhale = LoadKitSprite("Ball_Ocean_5_Whale.png");
        s_skyCloud = LoadKitSprite("Ball_Sky_0_Cloud.png");
        s_skyBird = LoadKitSprite("Ball_Sky_1_Bird.png");
        s_skyStar = LoadKitSprite("Ball_Sky_5_Star.png");
    }

    private static GameObject FindOrCreateUICanvasObject()
    {
        GameObject uiObj = GameObject.Find("[UI]");
        if (uiObj == null) uiObj = GameObject.Find("UIManager_Canvas");
        if (uiObj == null)
        {
            UIManager existingUim = Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
            if (existingUim != null) uiObj = existingUim.gameObject;
        }
        if (uiObj == null) uiObj = new GameObject("[UI]");
        return uiObj;
    }

    private static void SetPanelActiveStates(GameObject uiObj, System.Type activePanelType)
    {
        UIBasePanel[] panels = uiObj.GetComponentsInChildren<UIBasePanel>(true);
        foreach (UIBasePanel panel in panels)
        {
            if (panel != null && panel.transform.parent == uiObj.transform)
            {
                panel.gameObject.SetActive(panel.GetType() == activePanelType);
            }
        }
    }

    private static void SetupUICanvas(bool applyEditModeVisibility = true)
    {
        LoadUISprites();
        // 1. Setup EventSystem
        if (UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // 2. Setup [UI] Canvas
        GameObject uiObj = FindOrCreateUICanvasObject();

        Canvas canvas = uiObj.GetComponent<Canvas>();
        if (canvas == null) canvas = uiObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = uiObj.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = uiObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;

        if (uiObj.GetComponent<GraphicRaycaster>() == null)
        {
            uiObj.AddComponent<GraphicRaycaster>();
        }

        UIManager uim = uiObj.GetComponent<UIManager>();
        if (uim == null) uim = uiObj.AddComponent<UIManager>();
        SerializedObject uimSo = new SerializedObject(uim);
        SafeSetProperty(uimSo, "scaler", scaler);
        uimSo.ApplyModifiedPropertiesWithoutUndo();

        // Build Visual Hierarchy for Panels
        BuildSplashScreenPanel(uiObj);
        BuildMainMenuPanel(uiObj);
        BuildLevelSelectionPanel(uiObj);
        BuildDailyRewardPanel(uiObj);
        BuildGameplayHUDPanel(uiObj);
        BuildPausePanel(uiObj);
        BuildGameOverPanel(uiObj);
        BuildLevelWinPanel(uiObj);
        BuildBallKitShopPanel(uiObj);
        BuildBallKitPreviewPanel(uiObj);
        BuildThemeShopPanel(uiObj);
        BuildThemePreviewPanel(uiObj);
        BuildSettingsPanel(uiObj);
        BuildGenericPopupPanel(uiObj);

        if (applyEditModeVisibility)
        {
            SetPanelActiveStates(uiObj, typeof(SplashScreenPanel));
        }
    }

    private static void BuildSplashScreenPanel(GameObject parent)
    {
        SplashScreenPanel panel = EnsurePanel<SplashScreenPanel>(parent);
        ClearChildren(panel.gameObject);

        // 1. Cosmic Sunburst Background + Ornate Gold Portrait Frame
        Image bg = CreateUIImage(panel.gameObject, "Background", Vector2.zero, new Vector2(1080, 1920), new Color(0.08f, 0.07f, 0.18f, 1f));
        if (s_bgSplashCosmic != null)
        {
            bg.sprite = s_bgSplashCosmic;
            bg.color = Color.white;
        }
        bg.raycastTarget = false;

        if (s_frameSplashGold != null)
        {
            Image frame = CreateUIImage(panel.gameObject, "OrnateGoldFrame", Vector2.zero, new Vector2(1080, 1920), Color.white);
            frame.sprite = s_frameSplashGold;
            frame.type = Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier = 1.0f;
            frame.raycastTarget = false;
        }

        // 2. Giant Chunky "BALL MERGE" Logo
        TMP_Text titleFallback = null;
        if (s_logoBallMerge != null)
        {
            CreateUISpriteImage(panel.gameObject, "SplashLogo", s_logoBallMerge, new Vector2(0, 395), new Vector2(780, 475), Color.white);
        }
        else
        {
            titleFallback = CreateUIText(panel.gameObject, "TitleText", "BALL\nMERGE", new Vector2(0, 395), new Vector2(920, 300), 112, new Color(1.0f, 0.86f, 0.2f), TextAlignmentOptions.Center);
            titleFallback.fontStyle = FontStyles.Bold;
        }

        // 3. Cute Kawaii Fruit Trio (Watermelon King + Cherry + Orange)
        List<Transform> mascots = new List<Transform>();
        if (s_fruitWatermelon != null)
        {
            Image wm = CreateUISpriteImage(panel.gameObject, "Mascot_Watermelon", s_fruitWatermelon, new Vector2(0, -10), new Vector2(360, 360), Color.white);
            mascots.Add(wm.transform);
        }
        if (s_fruitCherry != null)
        {
            Image ch = CreateUISpriteImage(panel.gameObject, "Mascot_Cherry", s_fruitCherry, new Vector2(-245, -165), new Vector2(265, 265), Color.white);
            mascots.Add(ch.transform);
        }
        if (s_fruitOrange != null)
        {
            Image og = CreateUISpriteImage(panel.gameObject, "Mascot_Orange", s_fruitOrange, new Vector2(245, -165), new Vector2(265, 265), Color.white);
            mascots.Add(og.transform);
        }

        // 4. Progress Text + Striped Green/Gold Loading Bar
        TMP_Text progressTxt = CreateUIText(panel.gameObject, "ProgressText", "LOADING... 0%", new Vector2(0, -475), new Vector2(720, 64), 40, Color.white, TextAlignmentOptions.Center);
        progressTxt.fontStyle = FontStyles.Bold;

        GameObject sliderObj = new GameObject("LoadingSlider");
        sliderObj.transform.SetParent(panel.transform, false);
        RectTransform sliderRect = sliderObj.AddComponent<RectTransform>();
        sliderRect.anchoredPosition = new Vector2(0, -565);
        sliderRect.sizeDelta = new Vector2(790, 74);

        Image sliderBg = CreateUIImage(sliderObj, "Background", Vector2.zero, new Vector2(790, 74), new Color(0.10f, 0.13f, 0.24f, 1f));
        if (s_pillGoldDark != null)
        {
            sliderBg.sprite = s_pillGoldDark;
            sliderBg.type = Image.Type.Sliced;
            sliderBg.pixelsPerUnitMultiplier = 2.0f;
            sliderBg.color = Color.white;
        }
        sliderBg.raycastTarget = false;

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRect = fillArea.AddComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(14f, 12f);
        fillAreaRect.offsetMax = new Vector2(-14f, -12f);

        Image fillImg = CreateUIImage(fillArea, "Fill", Vector2.zero, Vector2.zero, new Color(0.22f, 0.86f, 0.42f));
        RectTransform fillRt = fillImg.rectTransform;
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        if (s_loadingStripedFill != null)
        {
            fillImg.sprite = s_loadingStripedFill;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = 0;
            fillImg.fillAmount = 0f;
            fillImg.color = Color.white;
        }
        else if (s_btnGreen != null)
        {
            fillImg.sprite = s_btnGreen;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            fillImg.color = Color.white;
        }
        fillImg.raycastTarget = false;

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "titleText", titleFallback);
        SafeSetProperty(so, "loadingSlider", null);
        SafeSetProperty(so, "progressFillImage", fillImg);
        SafeSetProperty(so, "progressText", progressTxt);
        SafeSetArrayProperty(so, "mascotTransforms", mascots.ToArray());
        so.ApplyModifiedProperties();
    }

    #region Panel Visual Builders

    private static void BuildMainMenuPanel(GameObject parent)
    {
        MainMenuPanel panel = EnsurePanel<MainMenuPanel>(parent);
        ClearChildren(panel.gameObject);

        // 1. Deep Cosmic Starry Backdrop (full-bleed across all aspect ratios)
        Image bg = CreateUIImage(panel.gameObject, "Background", Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.16f, 1f));
        RectTransform bgRt = bg.rectTransform;
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = new Vector2(-90f, -140f);
        bgRt.offsetMax = new Vector2(90f, 140f);
        if (s_bgCosmicMenu != null)
        {
            bg.sprite = s_bgCosmicMenu;
            bg.color = Color.white;
        }
        bg.raycastTarget = false;

        // -------------------------------------------------------------
        // 2. TOP STATUS BAR (Y = +852, height 108 -> [+798 .. +906])
        // -------------------------------------------------------------
        GameObject topBar = new GameObject("TopStatusBar");
        topBar.transform.SetParent(panel.transform, false);
        RectTransform topBarRect = topBar.AddComponent<RectTransform>();
        topBarRect.anchoredPosition = new Vector2(0, 852);
        topBarRect.sizeDelta = new Vector2(980, 108);

        // Settings Glossy Blue Round Button (Left: -480 .. -372)
        Button settingsBtn = CreateIconOnlyButton(topBar, "SettingsButton", s_iconGear, new Vector2(-426, 0), new Vector2(104, 104), s_btnBlue);

        // HighScore Pill Badge (Center-Left: -312 .. +92)
        GameObject hsBadge = CreateUICard(topBar, "HighScoreBadge", new Vector2(-110, 0), new Vector2(404, 78), new Color(0.14f, 0.16f, 0.28f, 0.95f), s_pillGoldDark != null ? s_pillGoldDark : s_frameCyan, 2.2f);
        if (s_iconTrophy != null)
        {
            CreateUISpriteImage(hsBadge, "TrophyIcon", s_iconTrophy, new Vector2(-178, 2), new Vector2(80, 80), Color.white);
        }
        TMP_Text highScoreTxt = CreateUIText(hsBadge, "HighScoreText", "BEST: 0", new Vector2(22, 0), new Vector2(296, 58), 30, new Color(1.0f, 0.90f, 0.28f), TextAlignmentOptions.Center);
        highScoreTxt.fontStyle = FontStyles.Bold;

        // Coin Counter Pill Badge (Right: +118 .. +482)
        GameObject coinBadge = CreateUICard(topBar, "CoinBadge", new Vector2(300, 0), new Vector2(364, 78), new Color(0.14f, 0.16f, 0.28f, 0.95f), s_pillGoldDark != null ? s_pillGoldDark : s_frameCyan, 2.2f);
        if (s_iconCoin != null)
        {
            CreateUISpriteImage(coinBadge, "CoinIcon", s_iconCoin, new Vector2(-146, 0), new Vector2(76, 76), Color.white);
        }
        TMP_Text coinBalanceText = CreateUIText(coinBadge, "CoinBalanceText", "0", new Vector2(-8, 0), new Vector2(176, 58), 32, Color.white, TextAlignmentOptions.Center);
        coinBalanceText.fontStyle = FontStyles.Bold;
        Button coinPlusBtn = CreateIconOnlyButton(coinBadge, "CoinPlusButton", s_iconPlusGreen, new Vector2(142, 0), new Vector2(64, 64), s_btnGreen);

        // -------------------------------------------------------------
        // 3. COMPACT TOP LOGO & SIDE FRUITS (Y = +712 -> [+608 .. +804])
        //    Leaves [+154 .. +608] completely open for the Cosmic Jelly Cat!
        // -------------------------------------------------------------
        GameObject logoContainer = new GameObject("LogoContainer");
        logoContainer.transform.SetParent(panel.transform, false);
        RectTransform logoRect = logoContainer.AddComponent<RectTransform>();
        logoRect.anchoredPosition = new Vector2(0, 712);
        logoRect.sizeDelta = new Vector2(940, 196);

        if (s_logoBallMerge != null)
        {
            CreateUISpriteImage(logoContainer, "MainLogo", s_logoBallMerge, new Vector2(0, 16), new Vector2(380, 178), Color.white);
        }
        else
        {
            TMP_Text mainTitle = CreateUIText(logoContainer, "TitleText", "BALL MERGE", new Vector2(0, 16), new Vector2(760, 96), 74, new Color(1.0f, 0.86f, 0.18f), TextAlignmentOptions.Center);
            mainTitle.fontStyle = FontStyles.Bold;
        }

        GameObject subPill = CreateUICard(logoContainer, "SubtitlePill", new Vector2(0, -86), new Vector2(310, 36), new Color(0.12f, 0.18f, 0.34f, 0.95f), s_pillCyanDark != null ? s_pillCyanDark : s_frameCyan, 1.5f);
        TMP_Text subTitle = CreateUIText(subPill, "SubtitleText", "2D PHYSICS PUZZLE", Vector2.zero, new Vector2(290, 32), 18, Color.white, TextAlignmentOptions.Center);
        subTitle.fontStyle = FontStyles.Bold;

        List<Transform> decorBalls = new List<Transform>();
        if (s_fruitCherry != null)
        {
            Image cImg = CreateUISpriteImage(logoContainer, "DecorBall_Cherry", s_fruitCherry, new Vector2(-348, 10), new Vector2(110, 110), Color.white);
            decorBalls.Add(cImg.transform);
        }
        if (s_fruitWatermelon != null)
        {
            Image wImg = CreateUISpriteImage(logoContainer, "DecorBall_Watermelon", s_fruitWatermelon, new Vector2(348, 10), new Vector2(116, 116), Color.white);
            decorBalls.Add(wImg.transform);
        }

        // -------------------------------------------------------------
        // 4. GIANT HERO "PLAY NOW" BUTTON (Y = +88, height 132 -> [+22 .. +154])
        // -------------------------------------------------------------
        GameObject heroPlayBox = new GameObject("HeroPlayContainer");
        heroPlayBox.transform.SetParent(panel.transform, false);
        RectTransform heroPlayRect = heroPlayBox.AddComponent<RectTransform>();
        heroPlayRect.anchoredPosition = new Vector2(0, 88);
        heroPlayRect.sizeDelta = new Vector2(840, 132);

        Button playEndlessBtn = CreateUIButton(heroPlayBox, "PlayEndlessButton", "", Vector2.zero, new Vector2(840, 132), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 1.4f);
        TMP_Text playMainTxt = CreateUIText(playEndlessBtn.gameObject, "PlayTitle", "PLAY NOW", new Vector2(0, 15), new Vector2(760, 70), 54, new Color(1f, 0.97f, 0.72f), TextAlignmentOptions.Center);
        playMainTxt.fontStyle = FontStyles.Bold;
        TMP_Text playSubTxt = CreateUIText(playEndlessBtn.gameObject, "PlaySub", "ENDLESS HIGHSCORE MODE", new Vector2(0, -32), new Vector2(720, 32), 19, Color.white, TextAlignmentOptions.Center);
        playSubTxt.fontStyle = FontStyles.Bold;

        // -------------------------------------------------------------
        // 5. CAMPAIGN ADVENTURE GOLD-FRAMED CARD (Y = -118, height 226 -> [-231 .. -5])
        // -------------------------------------------------------------
        GameObject campaignCard = CreateUICard(panel.gameObject, "CampaignCard", new Vector2(0, -118), new Vector2(930, 226), new Color(0.28f, 0.14f, 0.56f, 0.95f), s_framePurpleGoldCard != null ? s_framePurpleGoldCard : s_frameGoldPanel, 1.0f);

        TMP_Text campTitle = CreateUIText(campaignCard, "CampTitle", "CAMPAIGN\nADVENTURE", new Vector2(-174, 48), new Vector2(470, 86), 36, new Color(1.0f, 0.84f, 0.22f), TextAlignmentOptions.Left);
        campTitle.fontStyle = FontStyles.Bold;

        // Shield Level Badge
        GameObject shieldObj = new GameObject("LevelShield");
        shieldObj.transform.SetParent(campaignCard.transform, false);
        RectTransform shieldRt = shieldObj.AddComponent<RectTransform>();
        shieldRt.anchoredPosition = new Vector2(-348, -42);
        shieldRt.sizeDelta = new Vector2(106, 112);
        Image shieldImg = shieldObj.AddComponent<Image>();
        shieldImg.sprite = s_badgeShieldPurple != null ? s_badgeShieldPurple : GetCircleSprite();
        shieldImg.preserveAspect = true;
        shieldImg.raycastTarget = false;
        CreateUIText(shieldObj, "ShieldTop", "LEVEL", new Vector2(0, 22), new Vector2(96, 24), 16, new Color(1f, 0.88f, 0.3f), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        TMP_Text campLvlTxt = CreateUIText(shieldObj, "CampaignLevelText", "1", new Vector2(0, -12), new Vector2(96, 46), 36, Color.white, TextAlignmentOptions.Center);
        campLvlTxt.fontStyle = FontStyles.Bold;

        // Star Progress Pill inside Campaign Card
        GameObject campStarPill = CreateUICard(campaignCard, "StarProgressPill", new Vector2(-124, -42), new Vector2(282, 54), new Color(0.10f, 0.14f, 0.28f, 0.95f), s_pillCyanDark != null ? s_pillCyanDark : s_frameCyan, 1.5f);
        if (s_iconStar != null)
        {
            CreateUISpriteImage(campStarPill, "CampaignStarIcon", s_iconStar, new Vector2(-108, 2), new Vector2(58, 58), Color.white);
        }
        TMP_Text campStarsTxt = CreateUIText(campStarPill, "CampaignStarsText", "0 / 150", new Vector2(22, 0), new Vector2(190, 42), 25, Color.white, TextAlignmentOptions.Center);
        campStarsTxt.fontStyle = FontStyles.Bold;

        // Right MAP & PLAY LVL Buttons
        Button mapBtn = CreateUIButton(campaignCard, "LevelMapButton", "MAP", new Vector2(262, 46), new Vector2(292, 82), new Color(0.2f, 0.6f, 0.92f), Color.white, s_btnBlue, 2.2f);
        TMP_Text mapBtnTxt = mapBtn.GetComponentInChildren<TMP_Text>();
        if (mapBtnTxt != null) mapBtnTxt.fontSize = 32;
        if (s_iconMapPin != null) AddButtonIcon(mapBtn, s_iconMapPin, new Vector2(68, 0), new Vector2(34, 34), Color.white, -20f);

        Button playCampaignBtn = CreateUIButton(campaignCard, "PlayCampaignButton", "PLAY LVL 1", new Vector2(262, -46), new Vector2(292, 84), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.2f);
        TMP_Text playCampaignBtnTxt = playCampaignBtn.GetComponentInChildren<TMP_Text>();
        if (playCampaignBtnTxt != null) playCampaignBtnTxt.fontSize = 26;
        if (s_iconPlayTri != null) AddButtonIcon(playCampaignBtn, s_iconPlayTri, new Vector2(106, 0), new Vector2(30, 30), Color.white, -16f);

        // -------------------------------------------------------------
        // 6. DAILY REWARDS & SPIN WHEEL BANNER (Y = -318, height 132 -> [-384 .. -252])
        // -------------------------------------------------------------
        GameObject dailyCard = CreateUICard(panel.gameObject, "DailyCard", new Vector2(0, -318), new Vector2(930, 132), new Color(0.22f, 0.15f, 0.34f, 0.95f), s_pillCyanDark != null ? s_pillCyanDark : s_framePurple, 1.5f);
        dailyCard.GetComponent<Image>().color = new Color(0.68f, 0.56f, 0.95f, 0.94f);

        TMP_Text dailyTitle = CreateUIText(dailyCard, "DailyTitle", "DAILY REWARD\n& SPIN WHEEL", new Vector2(-236, 0), new Vector2(376, 88), 29, Color.white, TextAlignmentOptions.Left);
        dailyTitle.fontStyle = FontStyles.Bold;

        if (s_iconGift != null)
        {
            CreateUISpriteImage(dailyCard, "GiftIcon", s_iconGift, new Vector2(22, 0), new Vector2(88, 88), Color.white);
        }
        if (s_spinWheelBase != null)
        {
            CreateUISpriteImage(dailyCard, "WheelMiniIcon", s_spinWheelBase, new Vector2(80, -6), new Vector2(76, 76), Color.white);
        }

        Button dailyRewardBtn = CreateUIButton(dailyCard, "DailyRewardButton", "SPIN &\nCLAIM", new Vector2(286, 0), new Vector2(264, 88), new Color(0.96f, 0.68f, 0.12f), Color.white, s_btnYellow, 2.1f);
        TMP_Text dailyBtnTxt = dailyRewardBtn.GetComponentInChildren<TMP_Text>();
        if (dailyBtnTxt != null) dailyBtnTxt.fontSize = 24;

        GameObject notifBadge = new GameObject("DailyNotificationBadge");
        notifBadge.transform.SetParent(dailyCard.transform, false);
        RectTransform notifRt = notifBadge.AddComponent<RectTransform>();
        notifRt.anchoredPosition = new Vector2(396, 40);
        notifRt.sizeDelta = new Vector2(126, 48);
        notifRt.localRotation = Quaternion.Euler(0f, 0f, -12f);
        Image notifImg = notifBadge.AddComponent<Image>();
        notifImg.sprite = s_bannerFreeRibbon != null ? s_bannerFreeRibbon : s_btnRed;
        notifImg.preserveAspect = true;
        notifImg.raycastTarget = false;
        TMP_Text notifTxt = CreateUIText(notifBadge, "BadgeText", s_bannerFreeRibbon != null ? "" : "FREE!", Vector2.zero, new Vector2(108, 36), 18, Color.white, TextAlignmentOptions.Center);
        notifTxt.fontStyle = FontStyles.Bold;

        // -------------------------------------------------------------
        // 7. DAILY SEEDED CHALLENGE & MINI MISSIONS ROW (Y = -470, height 130 -> [-535 .. -405])
        // -------------------------------------------------------------
        GameObject featureRow = new GameObject("FeatureModesRow");
        featureRow.transform.SetParent(panel.transform, false);
        RectTransform featureRt = featureRow.AddComponent<RectTransform>();
        featureRt.anchoredPosition = new Vector2(0, -470);
        featureRt.sizeDelta = new Vector2(930, 130);

        Button dailySeedBtn = CreateFeatureModeCard(
            featureRow,
            "DailySeedCardButton",
            new Vector2(-234, 0),
            new Vector2(454, 126),
            s_btnBlue,
            new Color(0.11f, 0.36f, 0.72f, 0.96f),
            s_iconRankTrophy,
            "DAILY SEED",
            "1 TRY TODAY",
            new Color(1.0f, 0.90f, 0.32f),
            "NEW!",
            1.9f,
            out TMP_Text dailySeedSubTxt,
            out GameObject dailySeedPill,
            out _);

        Button missionsBtn = CreateFeatureModeCard(
            featureRow,
            "MissionsCardButton",
            new Vector2(234, 0),
            new Vector2(454, 126),
            s_btnSquarePurple != null ? s_btnSquarePurple : s_framePurpleGoldCard,
            new Color(0.36f, 0.18f, 0.62f, 0.96f),
            s_iconTasksClipboard,
            "MINI MISSIONS",
            "3 ACTIVE QUESTS",
            new Color(0.68f, 0.94f, 1.0f),
            "CLAIM",
            1.6f,
            out TMP_Text missionsSubTxt,
            out GameObject missionsPill,
            out TMP_Text missionsPillTxt);

        // -------------------------------------------------------------
        // 8. BOTTOM 2 GLOSSY DOCK BUTTONS (Y = -636, height 158 -> [-715 .. -557])
        //    Cleanly aligned under Daily Seed (-234) & Mini Missions (+234)
        // -------------------------------------------------------------
        GameObject bottomDock = new GameObject("BottomDock");
        bottomDock.transform.SetParent(panel.transform, false);
        RectTransform dockRt = bottomDock.AddComponent<RectTransform>();
        dockRt.anchoredPosition = new Vector2(0, -636);
        dockRt.sizeDelta = new Vector2(930, 158);

        Button ballKitsBtn = CreateDockSquareButton(bottomDock, "BallKitsButton", "BALL KITS", s_btnSquareBlue, s_iconBallKitsTrio, new Vector2(-234, 0), new Vector2(454, 154), new Vector2(118, 82));
        Button themesBtn = CreateDockSquareButton(bottomDock, "ThemesButton", "THEMES", s_btnSquarePurple, s_iconThemesCards, new Vector2(234, 0), new Vector2(454, 154), new Vector2(114, 82));

        // Quick Game Switch Pill Button cleanly anchored with generous bottom safe margin
        Button switchGameBtn = CreateUIButton(panel.gameObject, "SwitchGameButton", "SWITCH GAME: TILT MAZE", new Vector2(0, -784), new Vector2(580, 74), new Color(0.95f, 0.65f, 0.12f), Color.white, s_btnYellow, 2.4f);
        TMP_Text switchTxt = switchGameBtn.GetComponentInChildren<TMP_Text>();
        if (switchTxt != null) switchTxt.fontSize = 24;

        // -------------------------------------------------------------
        // 9. AUTO-WIRE SERIALIZED OBJECT PROPERTIES
        // -------------------------------------------------------------
        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "playEndlessButton", playEndlessBtn);
        SafeSetProperty(so, "playButtonTransform", heroPlayBox.transform);
        SafeSetProperty(so, "playLevel1Button", playCampaignBtn);
        SafeSetProperty(so, "playLevelButtonText", playCampaignBtnTxt);
        SafeSetProperty(so, "levelMapButton", mapBtn);
        SafeSetProperty(so, "dailyRewardButton", dailyRewardBtn);
        SafeSetProperty(so, "dailyNotificationBadge", notifBadge);
        SafeSetProperty(so, "dailyBadgeText", notifTxt);
        SafeSetProperty(so, "dailySeedButton", dailySeedBtn);
        SafeSetProperty(so, "dailySeedSubText", dailySeedSubTxt);
        SafeSetProperty(so, "dailySeedBadge", dailySeedPill);
        SafeSetProperty(so, "missionsButton", missionsBtn);
        SafeSetProperty(so, "missionsSubText", missionsSubTxt);
        SafeSetProperty(so, "missionsBadge", missionsPill);
        SafeSetProperty(so, "missionsBadgeText", missionsPillTxt);
        SafeSetProperty(so, "ballKitsButton", ballKitsBtn);
        SafeSetProperty(so, "themesButton", themesBtn);
        SafeSetProperty(so, "settingsButton", settingsBtn);
        SafeSetProperty(so, "quitButton", null);
        SafeSetProperty(so, "switchGameButton", switchGameBtn);
        SafeSetProperty(so, "highScoreText", highScoreTxt);
        SafeSetProperty(so, "coinBalanceText", coinBalanceText);
        SafeSetProperty(so, "coinPlusButton", coinPlusBtn);
        SerializedProperty compactProp = so.FindProperty("compactCoinNumberOnly");
        if (compactProp != null) compactProp.boolValue = true;
        SafeSetProperty(so, "campaignLevelText", campLvlTxt);
        SafeSetProperty(so, "campaignStarsText", campStarsTxt);
        SafeSetProperty(so, "logoContainer", logoContainer.transform);
        SafeSetListProperty(so, "decorativeBalls", decorBalls);
        so.ApplyModifiedProperties();
    }

    private static Button CreateFeatureModeCard(
        GameObject parent,
        string name,
        Vector2 pos,
        Vector2 size,
        Sprite bgSprite,
        Color fallbackColor,
        Sprite iconSprite,
        string title,
        string subtitle,
        Color subColor,
        string badgeLabel,
        float ppuMultiplier,
        out TMP_Text subTxt,
        out GameObject badgeObj,
        out TMP_Text badgeTxt)
    {
        Button btn = CreateUIButton(parent, name, "", pos, size, fallbackColor, Color.white, bgSprite, ppuMultiplier);

        if (iconSprite != null)
        {
            CreateUISpriteImage(btn.gameObject, "Icon", iconSprite, new Vector2(-148, 2), new Vector2(76, 76), Color.white);
        }

        TMP_Text titleTxt = CreateUIText(btn.gameObject, "Title", title, new Vector2(46, 18), new Vector2(278, 42), 27, Color.white, TextAlignmentOptions.Left);
        titleTxt.fontStyle = FontStyles.Bold;

        subTxt = CreateUIText(btn.gameObject, "Subtitle", subtitle, new Vector2(46, -20), new Vector2(278, 34), 19, subColor, TextAlignmentOptions.Left);
        subTxt.fontStyle = FontStyles.Bold;

        badgeObj = new GameObject("NotificationPill");
        badgeObj.transform.SetParent(btn.transform, false);
        RectTransform brt = badgeObj.AddComponent<RectTransform>();
        brt.anchoredPosition = new Vector2(162, size.y * 0.5f - 21f);
        brt.sizeDelta = new Vector2(104, 32);
        Image bImg = badgeObj.AddComponent<Image>();
        if (s_btnGreen != null)
        {
            bImg.sprite = s_btnGreen;
            bImg.type = Image.Type.Sliced;
            bImg.pixelsPerUnitMultiplier = 2.8f;
            bImg.color = Color.white;
        }
        else
        {
            bImg.color = new Color(0.18f, 0.82f, 0.36f, 1f);
        }
        bImg.raycastTarget = false;

        badgeTxt = CreateUIText(badgeObj, "BadgeText", badgeLabel, Vector2.zero, new Vector2(96, 28), 16, Color.white, TextAlignmentOptions.Center);
        badgeTxt.fontStyle = FontStyles.Bold;
        return btn;
    }

    private static Button CreateDockSquareButton(GameObject parent, string name, string label, Sprite bgSprite, Sprite iconSprite, Vector2 pos, Vector2 size, Vector2 iconSize)
    {
        Button btn = CreateUIButton(parent, name, "", pos, size, new Color(0.25f, 0.55f, 0.9f), Color.white, bgSprite, 1.4f);
        float iconY = size.y * 0.14f;
        float labelY = -size.y * 0.30f;
        float labelFont = Mathf.Clamp(size.y * 0.19f, 24f, 32f);
        if (iconSprite != null)
        {
            CreateUISpriteImage(btn.gameObject, "Icon", iconSprite, new Vector2(0, iconY), iconSize, Color.white);
        }
        TMP_Text txt = CreateUIText(btn.gameObject, "Label", label, new Vector2(0, labelY), new Vector2(size.x - 24f, 44), labelFont, Color.white, TextAlignmentOptions.Center);
        txt.fontStyle = FontStyles.Bold;
        return btn;
    }

    private static Button CreateIconOnlyButton(GameObject parent, string name, Sprite iconSprite, Vector2 pos, Vector2 size, Sprite fallbackSprite)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.sprite = iconSprite != null ? iconSprite : fallbackSprite;
        img.preserveAspect = true;
        img.color = Color.white;
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        return btn;
    }

    private static void BuildLevelSelectionPanel(GameObject parent)
    {
        LevelSelectionPanel panel = EnsurePanel<LevelSelectionPanel>(parent);
        ClearChildren(panel.gameObject);

        // Full-bleed Floating Islands Adventure Backdrop
        Image bg = CreateUIImage(panel.gameObject, "Background", Vector2.zero, new Vector2(1080, 1920), new Color(0.08f, 0.14f, 0.28f, 1f));
        if (s_mapBackdrop != null)
        {
            bg.sprite = s_mapBackdrop;
            bg.color = Color.white;
        }
        bg.raycastTarget = false;

        // Ornate Purple-Gold Ribbon Banner Header
        GameObject headerCard = new GameObject("HeaderCard");
        headerCard.transform.SetParent(panel.transform, false);
        RectTransform hdrRt = headerCard.AddComponent<RectTransform>();
        hdrRt.anchoredPosition = new Vector2(0, 775);
        hdrRt.sizeDelta = new Vector2(980, 260);
        Image hdrImg = headerCard.AddComponent<Image>();
        hdrImg.sprite = s_bannerPurpleGold != null ? s_bannerPurpleGold : s_bannerBlue;
        hdrImg.preserveAspect = true;
        hdrImg.raycastTarget = false;
        CreateUIText(headerCard, "TitleText", "CAMPAIGN LEVELS", new Vector2(0, 12), new Vector2(820, 96), 54, new Color(1.0f, 0.90f, 0.25f), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        // Stars & Coins Pill Row (Y = 600)
        GameObject starsPill = CreateUICard(panel.gameObject, "StarsPill", new Vector2(-215, 600), new Vector2(440, 72), new Color(0.10f, 0.13f, 0.24f, 0.92f), s_pillGoldDark != null ? s_pillGoldDark : s_frameCyan, 2.2f);
        if (s_iconStar != null)
        {
            CreateUISpriteImage(starsPill, "TotalStarsIcon", s_iconStar, new Vector2(-190, 2), new Vector2(76, 76), Color.white);
        }
        TMP_Text totalStarsText = CreateUIText(starsPill, "TotalStarsText", "STARS: 0 / 150", new Vector2(22, 0), new Vector2(330, 54), 28, Color.white, TextAlignmentOptions.Center);
        totalStarsText.fontStyle = FontStyles.Bold;

        GameObject coinPill = CreateUICard(panel.gameObject, "CoinPill", new Vector2(245, 600), new Vector2(330, 72), new Color(0.10f, 0.13f, 0.24f, 0.92f), s_pillGoldDark != null ? s_pillGoldDark : s_frameCyan, 2.2f);
        if (s_iconCoin != null)
        {
            CreateUISpriteImage(coinPill, "CoinBalanceIcon", s_iconCoin, new Vector2(128, 0), new Vector2(72, 72), Color.white);
        }
        TMP_Text coinBalanceText = CreateUIText(coinPill, "CoinBalanceText", "0", new Vector2(-26, 0), new Vector2(210, 54), 32, Color.white, TextAlignmentOptions.Center);
        coinBalanceText.fontStyle = FontStyles.Bold;

        // Map Scroll Container directly over Floating Islands Backdrop
        GameObject gridCard = new GameObject("GridCard");
        gridCard.transform.SetParent(panel.transform, false);
        RectTransform gridRt = gridCard.AddComponent<RectTransform>();
        gridRt.anchoredPosition = new Vector2(0, -45);
        gridRt.sizeDelta = new Vector2(990, 1170);
        Image gridDim = gridCard.AddComponent<Image>();
        gridDim.color = new Color(0.04f, 0.08f, 0.16f, 0.14f);
        gridDim.raycastTarget = false;

        LevelMapController adventureMap = null;
        Transform gridContentTf = null;
        GameObject scrollPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlockLevelSetupUtility.LEVEL_SCROLL_PREFAB_PATH);
        if (scrollPrefab != null)
        {
            GameObject scrollInstance = PrefabUtility.InstantiatePrefab(scrollPrefab, gridCard.transform) as GameObject;
            if (scrollInstance != null)
            {
                scrollInstance.name = "LevelScrollView";
                RectTransform srt = scrollInstance.GetComponent<RectTransform>();
                if (srt != null)
                {
                    srt.anchorMin = Vector2.zero;
                    srt.anchorMax = Vector2.one;
                    srt.pivot = new Vector2(0.5f, 0.5f);
                    srt.offsetMin = new Vector2(8f, 8f);
                    srt.offsetMax = new Vector2(-8f, -8f);
                }

                Image bgImg = scrollInstance.GetComponent<Image>();
                if (bgImg != null) bgImg.color = new Color(0.05f, 0.10f, 0.18f, 0.06f);

                adventureMap = scrollInstance.GetComponent<LevelMapController>();
                if (adventureMap != null)
                {
                    SerializedObject lmcSo = new SerializedObject(adventureMap);
                    SerializedProperty loadAllProp = lmcSo.FindProperty("loadAllInitially");
                    if (loadAllProp != null) loadAllProp.boolValue = false;
                    SerializedProperty initCountProp = lmcSo.FindProperty("initialLoadCount");
                    if (initCountProp != null) initCountProp.intValue = 50;
                    SerializedProperty batchProp = lmcSo.FindProperty("batchLoadCount");
                    if (batchProp != null) batchProp.intValue = 25;
                    SafeSetProperty(lmcSo, "completedNodeSprite", s_nodeGreen3D);
                    SafeSetProperty(lmcSo, "currentNodeSprite", s_nodeGold3D);
                    SafeSetProperty(lmcSo, "lockedNodeSprite", s_nodeLocked3D);
                    SafeSetProperty(lmcSo, "starEarnedSprite", s_iconStar);
                    SafeSetProperty(lmcSo, "starEmptySprite", s_iconStarLocked);
                    SafeSetProperty(lmcSo, "padlockSprite", s_iconLock);
                    SafeSetProperty(lmcSo, "chestClosedSprite", s_iconChest);
                    SafeSetProperty(lmcSo, "chestOpenSprite", s_iconChestOpen);
                    SafeSetProperty(lmcSo, "currentMascotSprite", s_mascotSlimeBlue);
                    lmcSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
        else
        {
            GameObject scrollObj = new GameObject("ScrollView");
            scrollObj.transform.SetParent(gridCard.transform, false);
            RectTransform scrollRectTransform = scrollObj.AddComponent<RectTransform>();
            scrollRectTransform.anchoredPosition = Vector2.zero;
            scrollRectTransform.sizeDelta = new Vector2(960, 1140);

            ScrollRect scrollRect = scrollObj.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollObj.AddComponent<RectMask2D>();

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(scrollObj.transform, false);
            RectTransform contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(960, 2900);

            scrollRect.content = contentRect;
            gridContentTf = contentObj.transform;
        }

        // Bottom Navigation Bar: Back + Current Level
        Button backButton = CreateUIButton(panel.gameObject, "BackButton", "BACK TO MENU", new Vector2(-225, -760), new Vector2(450, 112), new Color(0.22f, 0.62f, 0.94f), Color.white, s_btnBlue, 2.0f);
        backButton.GetComponentInChildren<TMP_Text>().fontSize = 32;

        Button jumpButton = CreateUIButton(panel.gameObject, "JumpToCurrentButton", "CURRENT LVL", new Vector2(240, -760), new Vector2(410, 112), new Color(0.95f, 0.68f, 0.14f), Color.white, s_btnYellow, 2.0f);
        jumpButton.GetComponentInChildren<TMP_Text>().fontSize = 30;
        if (s_iconStar != null) AddButtonIcon(jumpButton, s_iconStar, new Vector2(-145, 0), new Vector2(44, 44), Color.white, 20f);

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "totalStarsText", totalStarsText);
        SafeSetProperty(so, "coinBalanceText", coinBalanceText);
        SerializedProperty compactProp = so.FindProperty("compactCoinNumberOnly");
        if (compactProp != null) compactProp.boolValue = true;
        SafeSetProperty(so, "levelGridContainer", gridContentTf);
        SafeSetProperty(so, "levelMapController", adventureMap);
        SafeSetProperty(so, "backButton", backButton);
        SafeSetProperty(so, "jumpToCurrentButton", jumpButton);
        so.ApplyModifiedProperties();
    }

    private static void BuildDailyRewardPanel(GameObject parent)
    {
        DailyRewardPanel panel = EnsurePanel<DailyRewardPanel>(parent);
        ClearChildren(panel.gameObject);

        // Cosmic Background
        Image bg = CreateUIImage(panel.gameObject, "Background", Vector2.zero, new Vector2(1080, 1920), new Color(0.07f, 0.08f, 0.16f, 1f));
        if (s_bgCosmicMenu != null)
        {
            bg.sprite = s_bgCosmicMenu;
            bg.color = Color.white;
        }
        bg.raycastTarget = false;

        // Ornate Golden Scroll Header Banner (Y = 770)
        GameObject headerObj = new GameObject("HeaderBanner");
        headerObj.transform.SetParent(panel.transform, false);
        RectTransform hdrRt = headerObj.AddComponent<RectTransform>();
        hdrRt.anchoredPosition = new Vector2(0, 770);
        hdrRt.sizeDelta = new Vector2(960, 290);
        Image hdrImg = headerObj.AddComponent<Image>();
        hdrImg.sprite = s_bannerScrollGold != null ? s_bannerScrollGold : s_bannerYellow;
        hdrImg.preserveAspect = true;
        hdrImg.raycastTarget = false;

        CreateUIText(headerObj, "TitleText", "DAILY REWARDS\n& SPIN WHEEL", new Vector2(0, -12), new Vector2(680, 150), 46, new Color(1f, 0.94f, 0.45f), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        TMP_Text statusText = CreateUIText(panel.gameObject, "StatusText", "Daily Free Spin & Login Reward Ready!", new Vector2(0, 610), new Vector2(880, 42), 24, new Color(0.65f, 0.92f, 1f), TextAlignmentOptions.Center);

        // 1. 7-Day Login Streak Card (Y = 395)
        GameObject streakCard = CreateUICard(panel.gameObject, "StreakCard", new Vector2(0, 395), new Vector2(960, 385), new Color(0.24f, 0.18f, 0.44f, 0.96f), s_framePurpleGoldCard != null ? s_framePurpleGoldCard : s_framePurple, 1.0f);
        TMP_Text streakDayText = CreateUIText(streakCard, "StreakDayText", "DAY 1 REWARD: +50 COINS", new Vector2(0, 146), new Vector2(820, 42), 25, new Color(1.0f, 0.90f, 0.35f), TextAlignmentOptions.Center);

        // 7 Horizontal Day Cards (Day 1..7)
        Image[] dayBgs = new Image[7];
        GameObject[] dayChecks = new GameObject[7];
        GameObject[] dayGlows = new GameObject[7];
        TMP_Text[] dayRewardTexts = new TMP_Text[7];
        string[] defaultAmounts = { "50", "50", "50", "200", "300", "600", "1,000" };

        for (int i = 0; i < 7; i++)
        {
            float cardX = -378f + i * 126f;
            GameObject dayObj = new GameObject($"DayCard_{i + 1}");
            dayObj.transform.SetParent(streakCard.transform, false);
            RectTransform drt = dayObj.AddComponent<RectTransform>();
            drt.anchoredPosition = new Vector2(cardX, 28);
            drt.sizeDelta = new Vector2(118, 178);

            // Active golden glow outline behind today's card
            GameObject glowObj = new GameObject("ActiveGlow");
            glowObj.transform.SetParent(dayObj.transform, false);
            RectTransform grt = glowObj.AddComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.sizeDelta = new Vector2(16, 16);
            Image gImg = glowObj.AddComponent<Image>();
            if (s_dayCardBase != null)
            {
                gImg.sprite = s_dayCardBase;
                gImg.type = Image.Type.Sliced;
            }
            gImg.color = new Color(1f, 0.88f, 0.22f, 0.95f);
            gImg.raycastTarget = false;
            dayGlows[i] = glowObj;
            glowObj.SetActive(i == 0);

            Image dImg = dayObj.AddComponent<Image>();
            if (s_dayCardBase != null)
            {
                dImg.sprite = s_dayCardBase;
                dImg.type = Image.Type.Sliced;
            }
            dImg.color = new Color(0.24f, 0.54f, 0.88f, 1f);
            dImg.raycastTarget = false;
            dayBgs[i] = dImg;

            CreateUIText(dayObj, "DayLabel", $"DAY {i + 1}", new Vector2(0, 62), new Vector2(108, 32), 20, Color.white, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

            if (s_iconCoin != null)
            {
                CreateUISpriteImage(dayObj, "CoinIcon", s_iconCoin, new Vector2(0, 6), new Vector2(68, 68), Color.white);
            }

            if (s_iconCheckGreen != null)
            {
                Image chk = CreateUISpriteImage(dayObj, "ClaimedCheck", s_iconCheckGreen, new Vector2(0, 6), new Vector2(72, 72), Color.white);
                dayChecks[i] = chk.gameObject;
                chk.gameObject.SetActive(false);
            }

            dayRewardTexts[i] = CreateUIText(dayObj, "RewardAmount", defaultAmounts[i], new Vector2(0, -56), new Vector2(108, 36), 24, Color.white, TextAlignmentOptions.Center);
            dayRewardTexts[i].fontStyle = FontStyles.Bold;
        }

        Button claimStreakButton = CreateUIButton(streakCard, "ClaimStreakButton", "CLAIM REWARD", new Vector2(0, -124), new Vector2(540, 96), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.0f);
        claimStreakButton.GetComponentInChildren<TMP_Text>().fontSize = 36;
        TMP_Text claimStreakText = claimStreakButton.GetComponentInChildren<TMP_Text>();

        // 2. Lucky Spin Wheel Card (Y = -235)
        GameObject wheelCard = CreateUICard(panel.gameObject, "WheelCard", new Vector2(0, -235), new Vector2(960, 775), new Color(0.22f, 0.16f, 0.42f, 0.96f), s_framePurpleGoldCard != null ? s_framePurpleGoldCard : s_frameBlue, 1.0f);

        // Rotating 6-Slice Golden Wheel
        GameObject wheelContainer = new GameObject("WheelContainer");
        wheelContainer.transform.SetParent(wheelCard.transform, false);
        RectTransform wheelRt = wheelContainer.AddComponent<RectTransform>();
        wheelRt.anchoredPosition = new Vector2(0, 38);
        wheelRt.sizeDelta = new Vector2(585, 585);

        Image wheelImg = wheelContainer.AddComponent<Image>();
        wheelImg.sprite = s_spinWheelBase != null ? s_spinWheelBase : GetCircleSprite();
        wheelImg.preserveAspect = true;
        wheelImg.color = Color.white;
        wheelImg.raycastTarget = false;

        // Rotating Prize Labels matching SpinWheel_6Slice clockwise: 0=100, 60=150, 120=200, 180=50, 240=500, 300=1,000
        string[] sliceLabels = { "100", "150", "200", "50", "500", "1,000" };
        for (int s = 0; s < 6; s++)
        {
            float cwDeg = s * 60f;
            float rad = cwDeg * Mathf.Deg2Rad;
            Vector2 labelPos = new Vector2(Mathf.Sin(rad) * 165f, Mathf.Cos(rad) * 165f);
            TMP_Text sliceTxt = CreateUIText(wheelContainer, $"SliceLabel_{s}", sliceLabels[s], labelPos, new Vector2(140, 56), s == 5 ? 36 : 32, Color.white, TextAlignmentOptions.Center);
            sliceTxt.fontStyle = FontStyles.Bold;
            sliceTxt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -cwDeg);
            sliceTxt.raycastTarget = false;
        }

        // Center Hub Coin on Wheel
        if (s_iconCoinWheel != null)
        {
            CreateUISpriteImage(wheelContainer, "CenterHubCoin", s_iconCoinWheel, Vector2.zero, new Vector2(126, 126), Color.white);
        }

        // Red Gem Pointer at Top 12 o'clock (fixed, doesn't rotate)
        Image pointer = CreateUIImage(wheelCard, "WheelPointer", new Vector2(0, 326), new Vector2(76, 98), Color.white);
        if (s_wheelPointerRed != null)
        {
            pointer.sprite = s_wheelPointerRed;
            pointer.preserveAspect = true;
        }
        else if (s_btnRed != null)
        {
            pointer.sprite = s_btnRed;
            pointer.type = Image.Type.Sliced;
        }
        pointer.raycastTarget = false;

        // Overlapping Gold FREE SPIN! Button
        Button spinButton = CreateUIButton(wheelCard, "SpinButton", "FREE SPIN!", new Vector2(0, -295), new Vector2(490, 114), new Color(0.95f, 0.65f, 0.1f), Color.white, s_btnYellow, 2.0f);
        TMP_Text spinButtonText = spinButton.GetComponentInChildren<TMP_Text>();
        if (spinButtonText != null)
        {
            spinButtonText.fontSize = 44;
            spinButtonText.color = new Color(1f, 0.96f, 0.78f);
        }

        // Bottom Blue BACK TO MENU Button (Y = -745)
        Button closeButton = CreateUIButton(panel.gameObject, "CloseButton", "BACK TO MENU", new Vector2(0, -745), new Vector2(540, 108), new Color(0.22f, 0.62f, 0.94f), Color.white, s_btnBlue, 2.0f);
        closeButton.GetComponentInChildren<TMP_Text>().fontSize = 36;

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "wheelTransform", wheelContainer.transform);
        SafeSetProperty(so, "spinButton", spinButton);
        SafeSetProperty(so, "spinButtonText", spinButtonText);
        SafeSetProperty(so, "statusText", statusText);
        SafeSetProperty(so, "streakDayText", streakDayText);
        SafeSetProperty(so, "claimStreakButton", claimStreakButton);
        SafeSetProperty(so, "claimStreakText", claimStreakText);
        SafeSetArrayProperty(so, "dayCardBackgrounds", dayBgs);
        SafeSetArrayProperty(so, "dayClaimedChecks", dayChecks);
        SafeSetArrayProperty(so, "dayActiveHighlights", dayGlows);
        SafeSetArrayProperty(so, "dayRewardTexts", dayRewardTexts);
        SafeSetProperty(so, "closeButton", closeButton);
        so.ApplyModifiedProperties();
    }

    private static void BuildGameplayHUDPanel(GameObject parent)
    {
        GameplayHUDPanel panel = EnsurePanel<GameplayHUDPanel>(parent);
        ClearChildren(panel.gameObject);

        // Mini Top Logo (Centered Y = 885)
        if (s_logoBallMerge != null)
        {
            CreateUISpriteImage(panel.gameObject, "MiniLogo", s_logoBallMerge, new Vector2(0, 888), new Vector2(240, 146), Color.white);
        }

        // Top-Left HighScore Gold-Trimmed Pill (X = -355, Y = 865)
        GameObject hsCard = CreateUICard(panel.gameObject, "HighScoreContainer", new Vector2(-355, 865), new Vector2(290, 62), new Color(0.10f, 0.13f, 0.24f, 0.95f), s_pillGoldDark != null ? s_pillGoldDark : s_frameBlue, 2.2f);
        TMP_Text highScore = CreateUIText(hsCard, "HighScoreText", "BEST: 0", Vector2.zero, new Vector2(260, 50), 26, new Color(1.0f, 0.88f, 0.3f), TextAlignmentOptions.Center);
        highScore.fontStyle = FontStyles.Bold;

        // Top-Right Round Glossy Pause Button (X = 445, Y = 870)
        Button pause = CreateIconOnlyButton(panel.gameObject, "PauseButton", s_iconPause, new Vector2(445, 870), new Vector2(114, 114), s_btnBlue);

        // Main Gold-Bordered HUD Header Bar (Y = 720)
        GameObject hudBar = CreateUICard(panel.gameObject, "TopHeaderBar", new Vector2(0, 720), new Vector2(990, 198), new Color(0.12f, 0.16f, 0.28f, 0.96f), s_frameHudTopBar != null ? s_frameHudTopBar : s_frameGoldPanel, 1.2f);

        // Left: Circular Gold NEXT Ball Frame
        GameObject nextBallObj = new GameObject("NextBallContainer");
        nextBallObj.transform.SetParent(hudBar.transform, false);
        RectTransform nextRt = nextBallObj.AddComponent<RectTransform>();
        nextRt.anchoredPosition = new Vector2(-355, 0);
        nextRt.sizeDelta = new Vector2(154, 154);

        Image nextRing = nextBallObj.AddComponent<Image>();
        nextRing.sprite = s_nodeGold3D != null ? s_nodeGold3D : GetCircleSprite();
        nextRing.preserveAspect = true;
        nextRing.raycastTarget = false;

        Image nextInner = CreateUIImage(nextBallObj, "InnerDark", Vector2.zero, new Vector2(124, 124), new Color(0.08f, 0.11f, 0.22f, 0.95f));
        nextInner.sprite = GetCircleSprite();
        nextInner.raycastTarget = false;

        CreateUIText(nextBallObj, "NextLabel", "NEXT:", new Vector2(0, 44), new Vector2(120, 28), 21, Color.white, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        Image nextBallImg = CreateUIImage(nextBallObj, "NextBallImage", new Vector2(0, -10), new Vector2(72, 72), Color.white);
        nextBallImg.sprite = s_fruitCherry != null ? s_fruitCherry : GetCircleSprite();
        nextBallImg.preserveAspect = true;
        nextBallImg.raycastTarget = false;

        TMP_Text nextBallName = CreateUIText(nextBallObj, "NextBallNameText", "Cherry", new Vector2(0, -54), new Vector2(140, 24), 16, new Color(0.75f, 0.88f, 1f), TextAlignmentOptions.Center);

        // Center: Red Level Ribbon Banner + Giant Bold Score
        GameObject modePill = new GameObject("ModePill");
        modePill.transform.SetParent(hudBar.transform, false);
        RectTransform modeRt = modePill.AddComponent<RectTransform>();
        modeRt.anchoredPosition = new Vector2(-15, 76);
        modeRt.sizeDelta = new Vector2(360, 86);
        Image modeBg = modePill.AddComponent<Image>();
        modeBg.sprite = s_bannerRedRibbon != null ? s_bannerRedRibbon : s_btnRed;
        modeBg.preserveAspect = true;
        modeBg.raycastTarget = false;

        TMP_Text modeTitle = CreateUIText(modePill, "ModeTitleText", "ENDLESS MODE", new Vector2(0, 4), new Vector2(300, 50), 27, Color.white, TextAlignmentOptions.Center);
        modeTitle.fontStyle = FontStyles.Bold;

        TMP_Text score = CreateUIText(hudBar, "ScoreText", "0", new Vector2(-15, -24), new Vector2(390, 96), 70, new Color(1f, 0.96f, 0.80f), TextAlignmentOptions.Center);
        score.fontStyle = FontStyles.Bold;

        // Right: DROPS & BLOCKS Inner Dark Pills with Crisp Icons
        GameObject dropsObj = CreateUICard(hudBar, "DropsContainer", new Vector2(325, 34), new Vector2(275, 70), new Color(0.08f, 0.12f, 0.22f, 0.96f), s_pillCyanDark != null ? s_pillCyanDark : s_frameCyan, 1.5f);
        CreateUIText(dropsObj, "DropsHeader", "DROPS:", new Vector2(18, 16), new Vector2(200, 24), 16, new Color(0.85f, 0.92f, 1f), TextAlignmentOptions.Center);
        if (s_iconDropGreen != null)
        {
            CreateUISpriteImage(dropsObj, "DropIcon", s_iconDropGreen, new Vector2(-95, -2), new Vector2(46, 46), Color.white);
        }
        TMP_Text drops = CreateUIText(dropsObj, "DropsText", "30 / 30", new Vector2(22, -10), new Vector2(185, 36), 24, Color.white, TextAlignmentOptions.Center);
        drops.fontStyle = FontStyles.Bold;

        GameObject blocksObj = CreateUICard(hudBar, "BlocksContainer", new Vector2(325, -42), new Vector2(275, 70), new Color(0.08f, 0.12f, 0.22f, 0.96f), s_pillCyanDark != null ? s_pillCyanDark : s_frameCyan, 1.5f);
        CreateUIText(blocksObj, "BlocksHeader", "BLOCKS:", new Vector2(18, 16), new Vector2(200, 24), 16, new Color(0.85f, 0.92f, 1f), TextAlignmentOptions.Center);
        if (s_iconBlocksCross != null)
        {
            CreateUISpriteImage(blocksObj, "BlockIcon", s_iconBlocksCross, new Vector2(-95, -2), new Vector2(44, 44), Color.white);
        }
        TMP_Text blocks = CreateUIText(blocksObj, "BlocksText", "0 / 0", new Vector2(22, -10), new Vector2(185, 36), 24, new Color(1f, 0.80f, 0.35f), TextAlignmentOptions.Center);
        blocks.fontStyle = FontStyles.Bold;

        // Combo Burst Overlay (triggers on OnComboAchieved >= 2)
        GameObject comboObj = new GameObject("ComboBurstPopup");
        comboObj.transform.SetParent(panel.transform, false);
        RectTransform comboRt = comboObj.AddComponent<RectTransform>();
        comboRt.anchoredPosition = new Vector2(160, -140);
        comboRt.sizeDelta = new Vector2(280, 280);
        Image comboBg = comboObj.AddComponent<Image>();
        comboBg.sprite = s_badgeComboBurst != null ? s_badgeComboBurst : GetCircleSprite();
        comboBg.preserveAspect = true;
        comboBg.raycastTarget = false;
        TMP_Text comboTxt = CreateUIText(comboObj, "ComboText", "COMBO\nx2!", Vector2.zero, new Vector2(220, 160), 44, new Color(1f, 0.94f, 0.28f), TextAlignmentOptions.Center);
        comboTxt.fontStyle = FontStyles.Bold;
        comboObj.SetActive(false);

        // Auto-wire SerializedObject
        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "scoreText", score);
        SafeSetProperty(so, "highScoreText", highScore);
        SafeSetProperty(so, "modeTitleText", modeTitle);
        SafeSetProperty(so, "dropsContainer", dropsObj);
        SafeSetProperty(so, "dropsText", drops);
        SafeSetProperty(so, "blocksContainer", blocksObj);
        SafeSetProperty(so, "blocksText", blocks);
        SafeSetProperty(so, "nextBallNameText", nextBallName);
        SafeSetProperty(so, "nextBallImage", nextBallImg);
        SafeSetProperty(so, "comboBurstObj", comboObj);
        SafeSetProperty(so, "comboBurstText", comboTxt);
        SafeSetProperty(so, "pauseButton", pause);
        so.ApplyModifiedProperties();
    }

    private static void BuildPausePanel(GameObject parent)
    {
        PausePanel panel = EnsurePanel<PausePanel>(parent);
        ClearChildren(panel.gameObject);

        CreateUIImage(panel.gameObject, "BackgroundDim", Vector2.zero, new Vector2(1080, 1920), new Color(0.03f, 0.04f, 0.10f, 0.84f));
        GameObject window = CreateUICard(panel.gameObject, "WindowBox", Vector2.zero, new Vector2(860, 960), new Color(0.15f, 0.17f, 0.28f, 1f), s_frameGoldPanel, 1.0f);

        GameObject banner = CreateBannerImage(window, "HeaderRibbon", s_bannerPurpleGold != null ? s_bannerPurpleGold : s_bannerBlue, new Vector2(0, 425), new Vector2(740, 210));
        TMP_Text title = CreateUIText(banner, "TitleText", "GAME PAUSED", new Vector2(0, 8), new Vector2(620, 88), 48, new Color(1f, 0.92f, 0.35f), TextAlignmentOptions.Center);

        Button resume = CreateUIButton(window, "ResumeButton", "RESUME", new Vector2(0, 185), new Vector2(540, 108), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.0f);
        AddButtonIcon(resume, s_iconPlayTri != null ? s_iconPlayTri : s_iconTick, new Vector2(-190, 0), new Vector2(40, 40), Color.white, 16f);

        Button restart = CreateUIButton(window, "RestartButton", "REPLAY", new Vector2(0, 52), new Vector2(540, 108), new Color(0.95f, 0.65f, 0.1f), Color.white, s_btnYellow, 2.0f);

        Button settings = CreateUIButton(window, "SettingsButton", "SETTINGS", new Vector2(0, -81), new Vector2(540, 108), new Color(0.2f, 0.6f, 0.86f), Color.white, s_btnBlue, 2.0f);
        AddButtonIcon(settings, s_iconGear, new Vector2(-190, 0), new Vector2(54, 54), Color.white, 16f);

        Button mainMenu = CreateUIButton(window, "MainMenuButton", "MAIN MENU", new Vector2(0, -214), new Vector2(540, 108), new Color(0.91f, 0.3f, 0.24f), Color.white, s_btnRed, 2.0f);
        AddButtonIcon(mainMenu, s_iconHome, new Vector2(-190, 0), new Vector2(44, 44), Color.white, 16f);

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "titleText", title);
        SafeSetProperty(so, "resumeButton", resume);
        SafeSetProperty(so, "restartButton", restart);
        SafeSetProperty(so, "settingsButton", settings);
        SafeSetProperty(so, "mainMenuButton", mainMenu);
        so.ApplyModifiedProperties();
    }

    private static void BuildGameOverPanel(GameObject parent)
    {
        GameOverPanel panel = EnsurePanel<GameOverPanel>(parent);
        ClearChildren(panel.gameObject);

        CreateUIImage(panel.gameObject, "BackgroundDim", Vector2.zero, new Vector2(1080, 1920), new Color(0.03f, 0.04f, 0.10f, 0.84f));
        GameObject window = CreateUICard(panel.gameObject, "WindowBox", Vector2.zero, new Vector2(860, 880), new Color(0.15f, 0.17f, 0.28f, 1f), s_frameGoldPanel, 1.0f);

        GameObject banner = CreateBannerImage(window, "HeaderRibbon", s_bannerRedRibbon != null ? s_bannerRedRibbon : s_btnRed, new Vector2(0, 380), new Vector2(720, 190));
        TMP_Text title = CreateUIText(banner, "TitleText", "GAME OVER", new Vector2(0, 10), new Vector2(620, 88), 52, Color.white, TextAlignmentOptions.Center);

        TMP_Text finalScore = CreateUIText(window, "FinalScoreText", "SCORE: 0", new Vector2(0, 155), new Vector2(750, 86), 54, Color.white, TextAlignmentOptions.Center);

        GameObject bestPill = CreateUICard(window, "BestScorePill", new Vector2(0, 46), new Vector2(460, 76), new Color(0.12f, 0.14f, 0.24f, 0.95f), s_pillGoldDark != null ? s_pillGoldDark : s_frameCyan, 2.2f);
        if (s_iconTrophy != null)
        {
            CreateUISpriteImage(bestPill, "TrophyIcon", s_iconTrophy, new Vector2(-180, 4), new Vector2(72, 72), Color.white);
        }
        TMP_Text highScore = CreateUIText(bestPill, "HighScoreText", "BEST: 0", new Vector2(22, 0), new Vector2(340, 60), 34, new Color(1.0f, 0.88f, 0.24f), TextAlignmentOptions.Center);

        Button restart = CreateUIButton(window, "RestartButton", "REPLAY", new Vector2(0, -110), new Vector2(520, 108), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.0f);
        Button mainMenu = CreateUIButton(window, "MainMenuButton", "MAIN MENU", new Vector2(0, -246), new Vector2(520, 108), new Color(0.91f, 0.3f, 0.24f), Color.white, s_btnRed, 2.0f);
        AddButtonIcon(mainMenu, s_iconHome, new Vector2(-180, 0), new Vector2(44, 44), Color.white, 16f);

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "titleText", title);
        SafeSetProperty(so, "finalScoreText", finalScore);
        SafeSetProperty(so, "highScoreText", highScore);
        SafeSetProperty(so, "restartButton", restart);
        SafeSetProperty(so, "mainMenuButton", mainMenu);
        so.ApplyModifiedProperties();
    }

    private static void BuildLevelWinPanel(GameObject parent)
    {
        LevelWinPanel panel = EnsurePanel<LevelWinPanel>(parent);
        ClearChildren(panel.gameObject);

        CreateUIImage(panel.gameObject, "BackgroundDim", Vector2.zero, new Vector2(1080, 1920), new Color(0.03f, 0.04f, 0.10f, 0.84f));
        GameObject window = CreateUICard(panel.gameObject, "WindowBox", Vector2.zero, new Vector2(870, 1020), new Color(0.14f, 0.17f, 0.28f, 1f), s_frameGoldPanel, 1.0f);

        GameObject banner = CreateBannerImage(window, "HeaderRibbon", s_bannerScrollGold != null ? s_bannerScrollGold : s_bannerYellow, new Vector2(0, 445), new Vector2(760, 220));
        TMP_Text title = CreateUIText(banner, "TitleText", "LEVEL PASSED!", new Vector2(0, -4), new Vector2(660, 92), 48, new Color(1f, 0.94f, 0.4f), TextAlignmentOptions.Center);

        GameObject starsRow = new GameObject("StarIconsContainer");
        starsRow.transform.SetParent(window.transform, false);
        RectTransform starsRowRt = starsRow.AddComponent<RectTransform>();
        starsRowRt.anchoredPosition = new Vector2(0, 270);
        starsRowRt.sizeDelta = new Vector2(390, 110);

        Sprite starSprite = s_iconStar != null ? s_iconStar : BallMergeUITheme.GetStarSprite();
        Image[] starIcons = new Image[3];
        starIcons[0] = CreateUISpriteImage(starsRow, "Star_1", starSprite, new Vector2(-118, -8), new Vector2(88, 88), Color.white);
        starIcons[1] = CreateUISpriteImage(starsRow, "Star_2", starSprite, new Vector2(0, 14), new Vector2(108, 108), Color.white);
        starIcons[2] = CreateUISpriteImage(starsRow, "Star_3", starSprite, new Vector2(118, -8), new Vector2(88, 88), Color.white);

        TMP_Text starsText = CreateUIText(window, "StarsText", "3 / 3 STARS", new Vector2(0, 182), new Vector2(750, 44), 30, new Color(1.0f, 0.88f, 0.3f), TextAlignmentOptions.Center);
        TMP_Text score = CreateUIText(window, "ScoreText", "FINAL SCORE: 0", new Vector2(0, 122), new Vector2(750, 56), 40, Color.white, TextAlignmentOptions.Center);
        TMP_Text dropsUsed = CreateUIText(window, "DropsUsedText", "DROPS USED: 0", new Vector2(0, 62), new Vector2(750, 46), 28, new Color(0.7f, 0.88f, 1f), TextAlignmentOptions.Center);
        TMP_Text coinBonus = CreateUIText(window, "CoinBonusText", "", new Vector2(0, -4), new Vector2(760, 62), 25, new Color(1f, 0.88f, 0.28f), TextAlignmentOptions.Center);

        Button nextLevel = CreateUIButton(window, "NextLevelButton", "NEXT LEVEL", new Vector2(0, -125), new Vector2(520, 102), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.0f);
        AddButtonIcon(nextLevel, s_iconPlayTri != null ? s_iconPlayTri : s_iconTick, new Vector2(-180, 0), new Vector2(36, 36), Color.white, 16f);

        Button replay = CreateUIButton(window, "ReplayButton", "REPLAY", new Vector2(0, -242), new Vector2(520, 102), new Color(0.2f, 0.6f, 0.86f), Color.white, s_btnYellow, 2.0f);
        Button mainMenu = CreateUIButton(window, "MainMenuButton", "MAIN MENU", new Vector2(0, -359), new Vector2(520, 102), new Color(0.91f, 0.3f, 0.24f), Color.white, s_btnRed, 2.0f);
        AddButtonIcon(mainMenu, s_iconHome, new Vector2(-180, 0), new Vector2(42, 42), Color.white, 16f);

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "titleText", title);
        SafeSetProperty(so, "starsText", starsText);
        SafeSetArrayProperty(so, "starIcons", starIcons);
        SafeSetProperty(so, "scoreText", score);
        SafeSetProperty(so, "dropsUsedText", dropsUsed);
        SafeSetProperty(so, "coinBonusText", coinBonus);
        SafeSetProperty(so, "nextLevelButton", nextLevel);
        SafeSetProperty(so, "replayButton", replay);
        SafeSetProperty(so, "mainMenuButton", mainMenu);
        so.ApplyModifiedProperties();
    }

    private static void BuildBallKitShopPanel(GameObject parent)
    {
        BallKitShopPanel panel = EnsurePanel<BallKitShopPanel>(parent);
        ClearChildren(panel.gameObject);

        Image bg = CreateUIImage(panel.gameObject, "Background", Vector2.zero, new Vector2(1080, 1920), new Color(0.07f, 0.08f, 0.16f, 1f));
        if (s_bgCosmicMenu != null)
        {
            bg.sprite = s_bgCosmicMenu;
            bg.color = Color.white;
        }
        bg.raycastTarget = false;

        // Bold Gold Shop Title (Y = 825)
        CreateUIText(panel.gameObject, "TitleText", "BALL KITS SHOP", new Vector2(0, 825), new Vector2(960, 96), 72, new Color(1.0f, 0.82f, 0.18f), TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        // Active Pill + Coin Pill (Y = 710)
        GameObject activePill = CreateUICard(panel.gameObject, "ActiveKitPill", new Vector2(-165, 710), new Vector2(590, 72), new Color(0.24f, 0.14f, 0.48f, 0.96f), s_pillCyanDark != null ? s_pillCyanDark : s_framePurple, 1.5f);
        activePill.GetComponent<Image>().color = new Color(0.68f, 0.50f, 0.96f, 0.96f);
        TMP_Text currentKit = CreateUIText(activePill, "CurrentKitNameText", "ACTIVE: CLASSIC FRUITS", Vector2.zero, new Vector2(560, 52), 27, Color.white, TextAlignmentOptions.Center);
        currentKit.fontStyle = FontStyles.Bold;

        GameObject coinPill = CreateUICard(panel.gameObject, "CoinPill", new Vector2(320, 710), new Vector2(320, 72), new Color(0.12f, 0.15f, 0.28f, 0.95f), s_pillGoldDark != null ? s_pillGoldDark : s_frameCyan, 2.2f);
        if (s_iconCoin != null)
        {
            CreateUISpriteImage(coinPill, "CoinIcon", s_iconCoin, new Vector2(-132, 0), new Vector2(78, 78), Color.white);
        }
        TMP_Text coinBalanceText = CreateUIText(coinPill, "CoinBalanceText", "0", new Vector2(22, 0), new Vector2(210, 54), 34, Color.white, TextAlignmentOptions.Center);
        coinBalanceText.fontStyle = FontStyles.Bold;

        // Kit Card 1: Classic Fruits (Y = 475)
        GameObject kit1Obj = CreateStyledKitCard(panel.gameObject, "ClassicCard", "CLASSIC FRUITS", new Color(0.55f, 0.36f, 0.95f), new Color(0.32f, 0.14f, 0.56f),
            s_stripCosmic, new Sprite[] { s_fruitCherry, s_fruitPlum, s_fruitWatermelon }, new Vector2(0, 475));
        Button inspectClassic = CreateUIButton(kit1Obj, "InspectClassicButton", "TIERS", new Vector2(305, 58), new Vector2(215, 76), new Color(0.2f, 0.55f, 0.92f), Color.white, s_btnBlue, 2.2f);
        inspectClassic.GetComponentInChildren<TMP_Text>().fontSize = 30;
        Button classicBtn = CreateUIButton(kit1Obj, "ClassicKitButton", "EQUIPPED", new Vector2(290, -48), new Vector2(275, 92), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.2f);
        classicBtn.GetComponentInChildren<TMP_Text>().fontSize = 32;

        // Kit Card 2: Ocean World (Y = 185)
        GameObject kit2Obj = CreateStyledKitCard(panel.gameObject, "OceanCard", "OCEAN WORLD", new Color(0.56f, 0.94f, 1.0f), new Color(0.08f, 0.44f, 0.68f),
            s_stripOcean, new Sprite[] { s_oceanShell, s_oceanStarfish, s_oceanWhale }, new Vector2(0, 185));
        Button inspectOcean = CreateUIButton(kit2Obj, "InspectOceanButton", "TIERS", new Vector2(305, 58), new Vector2(215, 76), new Color(0.2f, 0.55f, 0.92f), Color.white, s_btnBlue, 2.2f);
        inspectOcean.GetComponentInChildren<TMP_Text>().fontSize = 30;
        Button oceanBtn = CreateUIButton(kit2Obj, "OceanKitButton", "500", new Vector2(290, -48), new Vector2(275, 92), new Color(0.95f, 0.65f, 0.12f), Color.white, s_btnYellow, 2.2f);
        oceanBtn.GetComponentInChildren<TMP_Text>().fontSize = 34;
        if (s_iconCoin != null) AddButtonIcon(oceanBtn, s_iconCoin, new Vector2(82, 0), new Vector2(46, 46), Color.white, -24f);

        // Kit Card 3: Sky High (Y = -105)
        GameObject kit3Obj = CreateStyledKitCard(panel.gameObject, "SkyCard", "SKY HIGH", new Color(0.86f, 0.96f, 1.0f), new Color(0.24f, 0.58f, 0.92f),
            s_stripSky, new Sprite[] { s_skyCloud, s_skyBird, s_skyStar }, new Vector2(0, -105));
        Button inspectSky = CreateUIButton(kit3Obj, "InspectSkyButton", "TIERS", new Vector2(305, 58), new Vector2(215, 76), new Color(0.2f, 0.55f, 0.92f), Color.white, s_btnBlue, 2.2f);
        inspectSky.GetComponentInChildren<TMP_Text>().fontSize = 30;
        Button skyBtn = CreateUIButton(kit3Obj, "SkyKitButton", "1,000", new Vector2(290, -48), new Vector2(275, 92), new Color(0.95f, 0.65f, 0.12f), Color.white, s_btnYellow, 2.2f);
        skyBtn.GetComponentInChildren<TMP_Text>().fontSize = 34;
        if (s_iconCoin != null) AddButtonIcon(skyBtn, s_iconCoin, new Vector2(82, 0), new Vector2(46, 46), Color.white, -24f);

        // Inline TIER PREVIEW Box (Y = -435)
        GameObject previewCard = CreateUICard(panel.gameObject, "TierPreviewCard", new Vector2(0, -435), new Vector2(940, 290), new Color(0.11f, 0.14f, 0.24f, 0.96f), s_frameGoldPanel, 1.0f);
        TMP_Text tierPreviewHeader = CreateUIText(previewCard, "TierPreviewTitle", "TIER PREVIEW (CLASSIC FRUITS)", new Vector2(0, 102), new Vector2(780, 40), 26, Color.white, TextAlignmentOptions.Center);
        tierPreviewHeader.fontStyle = FontStyles.Bold;

        // DROPPABLE & MERGE ONLY status pills
        GameObject dropTag = CreateUICard(previewCard, "DroppableTag", new Vector2(-230, 54), new Vector2(260, 44), new Color(0.14f, 0.72f, 0.92f), s_btnBlue, 2.8f);
        CreateUIText(dropTag, "Txt", "DROPPABLE", Vector2.zero, new Vector2(240, 38), 21, Color.white, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        GameObject mergeTag = CreateUICard(previewCard, "MergeOnlyTag", new Vector2(230, 54), new Vector2(260, 44), new Color(0.92f, 0.30f, 0.30f), s_btnRed, 2.8f);
        CreateUIText(mergeTag, "Txt", "MERGE ONLY", Vector2.zero, new Vector2(240, 38), 21, Color.white, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        Image[] tierIcons = new Image[6];
        TMP_Text[] tierLabels = new TMP_Text[6];
        for (int i = 0; i < 6; i++)
        {
            float tx = -365f + i * 146f;
            float sz = 68f + i * 9f;
            tierIcons[i] = CreateUISpriteImage(previewCard, $"TierIcon_{i}", s_fruitCherry != null ? s_fruitCherry : GetCircleSprite(), new Vector2(tx, -24), new Vector2(sz, sz), Color.white);
            tierLabels[i] = CreateUIText(previewCard, $"TierLbl_{i}", $"T{i + 1}", new Vector2(tx, -104), new Vector2(96, 36), 26, Color.white, TextAlignmentOptions.Center);
            tierLabels[i].fontStyle = FontStyles.Bold;
        }

        // Bottom Orange BACK TO MENU Button (Y = -720)
        Button backBtn = CreateUIButton(panel.gameObject, "BackButton", "BACK TO MENU", new Vector2(0, -720), new Vector2(560, 114), new Color(0.95f, 0.50f, 0.14f), Color.white, s_btnOrange != null ? s_btnOrange : s_btnRed, 2.0f);
        backBtn.GetComponentInChildren<TMP_Text>().fontSize = 38;

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "currentKitNameText", currentKit);
        SafeSetProperty(so, "coinBalanceText", coinBalanceText);
        SerializedProperty compactProp = so.FindProperty("compactCoinNumberOnly");
        if (compactProp != null) compactProp.boolValue = true;
        SafeSetProperty(so, "classicKitButton", classicBtn);
        SafeSetProperty(so, "oceanKitButton", oceanBtn);
        SafeSetProperty(so, "skyKitButton", skyBtn);
        SafeSetProperty(so, "inspectClassicButton", inspectClassic);
        SafeSetProperty(so, "inspectOceanButton", inspectOcean);
        SafeSetProperty(so, "inspectSkyButton", inspectSky);
        SafeSetProperty(so, "tierPreviewHeaderText", tierPreviewHeader);
        SafeSetArrayProperty(so, "tierPreviewIcons", tierIcons);
        SafeSetArrayProperty(so, "tierPreviewLabels", tierLabels);
        SafeSetProperty(so, "backButton", backBtn);
        so.ApplyModifiedProperties();
    }

    private static GameObject CreateStyledKitCard(GameObject parent, string cardName, string title, Color titleColor, Color fallbackBg, Sprite stripSprite, Sprite[] previewSprites, Vector2 pos)
    {
        GameObject cardObj = CreateUICard(parent, cardName, pos, new Vector2(940, 260), fallbackBg, s_frameGoldPanel, 1.0f);

        if (stripSprite != null)
        {
            Image innerArt = CreateUIImage(cardObj, "BackdropStrip", Vector2.zero, new Vector2(906, 224), Color.white);
            innerArt.sprite = stripSprite;
            innerArt.type = Image.Type.Sliced;
            innerArt.pixelsPerUnitMultiplier = 1.5f;
            innerArt.raycastTarget = false;
        }

        CreateUIText(cardObj, "CardTitle", title, new Vector2(-150, 68), new Vector2(560, 64), 44, titleColor, TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;

        if (previewSprites != null)
        {
            for (int i = 0; i < previewSprites.Length; i++)
            {
                if (previewSprites[i] == null) continue;
                float iconSize = i == 2 ? 132f : 118f;
                CreateUISpriteImage(cardObj, $"PreviewBall_{i}", previewSprites[i], new Vector2(-345 + i * 145f, -38), new Vector2(iconSize, iconSize), Color.white);
            }
        }

        return cardObj;
    }

    private static void BuildBallKitPreviewPanel(GameObject parent)
    {
        BallKitPreviewPanel panel = EnsurePanel<BallKitPreviewPanel>(parent);
        ClearChildren(panel.gameObject);

        CreateUIImage(panel.gameObject, "BackgroundDim", Vector2.zero, new Vector2(1080, 1920), new Color(0.03f, 0.04f, 0.10f, 0.86f));

        GameObject window = CreateUICard(panel.gameObject, "WindowBox", Vector2.zero, new Vector2(890, 1180), new Color(0.14f, 0.16f, 0.28f, 1f), s_frameGoldPanel, 1.0f);

        GameObject banner = CreateBannerImage(window, "HeaderRibbon", s_bannerPurpleGold != null ? s_bannerPurpleGold : s_bannerBlue, new Vector2(0, 535), new Vector2(740, 200));
        TMP_Text title = CreateUIText(banner, "KitTitleText", "OCEAN WORLD", new Vector2(0, 10), new Vector2(620, 75), 44, new Color(1f, 0.92f, 0.35f), TextAlignmentOptions.Center);
        TMP_Text subtitle = CreateUIText(window, "KitSubtitleText", "6 BALL TIERS • DROPPABLE TIERS: 1 - 3", new Vector2(0, 405), new Vector2(800, 45), 24, new Color(0.68f, 0.88f, 1f), TextAlignmentOptions.Center);

        GameObject containerObj = CreateUICard(window, "TierListContainer", new Vector2(0, -5), new Vector2(800, 720), new Color(0.08f, 0.11f, 0.20f, 0.95f), s_pillCyanDark != null ? s_pillCyanDark : s_frameCyan, 1.5f);

        Button equipBtn = CreateUIButton(window, "EquipButton", "EQUIP THIS KIT", new Vector2(-195, -475), new Vector2(360, 96), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.0f);
        TMP_Text equipTxt = equipBtn.GetComponentInChildren<TMP_Text>();

        Button closeBtn = CreateUIButton(window, "CloseButton", "CLOSE", new Vector2(195, -475), new Vector2(360, 96), new Color(0.91f, 0.3f, 0.24f), Color.white, s_btnRed, 2.0f);
        AddButtonIcon(closeBtn, s_iconClose, new Vector2(-115, 0), new Vector2(34, 34), Color.white, 14f);

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "kitTitleText", title);
        SafeSetProperty(so, "kitSubtitleText", subtitle);
        SafeSetProperty(so, "tierListContainer", containerObj.transform);
        SafeSetProperty(so, "equipButton", equipBtn);
        SafeSetProperty(so, "equipButtonText", equipTxt);
        SafeSetProperty(so, "closeButton", closeBtn);
        so.ApplyModifiedProperties();
    }

    private static void BuildThemeShopPanel(GameObject parent)
    {
        ThemeShopPanel panel = EnsurePanel<ThemeShopPanel>(parent);
        ClearChildren(panel.gameObject);

        Image bg = CreateUIImage(panel.gameObject, "Background", Vector2.zero, new Vector2(1080, 1920), new Color(0.07f, 0.08f, 0.16f, 1f));
        if (s_bgCosmicMenu != null)
        {
            bg.sprite = s_bgCosmicMenu;
            bg.color = Color.white;
        }
        bg.raycastTarget = false;

        // Top-Right Coin Pill (Y = 865)
        GameObject coinPill = CreateUICard(panel.gameObject, "CoinPill", new Vector2(325, 865), new Vector2(320, 72), new Color(0.12f, 0.15f, 0.28f, 0.95f), s_pillGoldDark != null ? s_pillGoldDark : s_frameCyan, 2.2f);
        if (s_iconCoin != null)
        {
            CreateUISpriteImage(coinPill, "CoinIcon", s_iconCoin, new Vector2(-132, 0), new Vector2(78, 78), Color.white);
        }
        TMP_Text coinBalanceText = CreateUIText(coinPill, "CoinBalanceText", "0", new Vector2(22, 0), new Vector2(210, 54), 34, Color.white, TextAlignmentOptions.Center);
        coinBalanceText.fontStyle = FontStyles.Bold;

        // Ornate Golden THEME SHOP Header Plaque (Y = 745)
        GameObject hdrBanner = CreateBannerImage(panel.gameObject, "HeaderBanner", s_bannerScrollGold != null ? s_bannerScrollGold : s_bannerYellow, new Vector2(0, 745), new Vector2(880, 235));
        CreateUIText(hdrBanner, "TitleText", "THEME SHOP", new Vector2(0, 0), new Vector2(720, 90), 56, Color.white, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        GameObject activePill = CreateUICard(panel.gameObject, "ActiveThemePill", new Vector2(0, 615), new Vector2(490, 54), new Color(0.14f, 0.14f, 0.26f, 0.96f), s_pillGoldDark != null ? s_pillGoldDark : s_frameCyan, 2.5f);
        TMP_Text currentTheme = CreateUIText(activePill, "CurrentThemeNameText", "ACTIVE: DARK COSMIC", Vector2.zero, new Vector2(460, 44), 25, Color.white, TextAlignmentOptions.Center);
        currentTheme.fontStyle = FontStyles.Bold;

        // 4 Styled Theme Strip Cards
        GameObject t1 = CreateStyledThemeCard(panel.gameObject, "DarkCard", "DARK COSMIC", s_stripCosmic, new Vector2(0, 470), new Color(0.12f, 0.13f, 0.24f));
        Button inspectDark = CreateUIButton(t1, "InspectDarkButton", "PREVIEW", new Vector2(-290, -40), new Vector2(215, 56), new Color(0.2f, 0.55f, 0.92f), Color.white, s_btnBlue, 2.6f);
        inspectDark.GetComponentInChildren<TMP_Text>().fontSize = 23;
        Button darkBtn = CreateUIButton(t1, "DarkThemeButton", "APPLIED", new Vector2(300, 0), new Vector2(265, 92), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.2f);
        darkBtn.GetComponentInChildren<TMP_Text>().fontSize = 31;

        GameObject t2 = CreateStyledThemeCard(panel.gameObject, "OceanCard", "OCEAN DEPTH", s_stripOcean, new Vector2(0, 275), new Color(0.05f, 0.22f, 0.34f));
        Button inspectOcean = CreateUIButton(t2, "InspectOceanButton", "PREVIEW", new Vector2(-290, -40), new Vector2(215, 56), new Color(0.2f, 0.55f, 0.92f), Color.white, s_btnBlue, 2.6f);
        inspectOcean.GetComponentInChildren<TMP_Text>().fontSize = 23;
        Button oceanBtn = CreateUIButton(t2, "OceanThemeButton", "300", new Vector2(300, 0), new Vector2(265, 92), new Color(0.95f, 0.65f, 0.12f), Color.white, s_btnYellow, 2.2f);
        oceanBtn.GetComponentInChildren<TMP_Text>().fontSize = 34;
        if (s_iconCoin != null) AddButtonIcon(oceanBtn, s_iconCoin, new Vector2(-78, 0), new Vector2(46, 46), Color.white, 22f);

        GameObject t3 = CreateStyledThemeCard(panel.gameObject, "SkyCard", "SKY BREEZE", s_stripSky, new Vector2(0, 80), new Color(0.18f, 0.46f, 0.78f));
        Button inspectSky = CreateUIButton(t3, "InspectSkyButton", "PREVIEW", new Vector2(-290, -40), new Vector2(215, 56), new Color(0.2f, 0.55f, 0.92f), Color.white, s_btnBlue, 2.6f);
        inspectSky.GetComponentInChildren<TMP_Text>().fontSize = 23;
        Button skyBtn = CreateUIButton(t3, "SkyThemeButton", "600", new Vector2(300, 0), new Vector2(265, 92), new Color(0.95f, 0.65f, 0.12f), Color.white, s_btnYellow, 2.2f);
        skyBtn.GetComponentInChildren<TMP_Text>().fontSize = 34;
        if (s_iconCoin != null) AddButtonIcon(skyBtn, s_iconCoin, new Vector2(-78, 0), new Vector2(46, 46), Color.white, 22f);

        GameObject t4 = CreateStyledThemeCard(panel.gameObject, "SunsetCard", "SUNSET GLOW", s_stripSunset, new Vector2(0, -115), new Color(0.32f, 0.14f, 0.28f));
        Button inspectSunset = CreateUIButton(t4, "InspectSunsetButton", "PREVIEW", new Vector2(-290, -40), new Vector2(215, 56), new Color(0.2f, 0.55f, 0.92f), Color.white, s_btnBlue, 2.6f);
        inspectSunset.GetComponentInChildren<TMP_Text>().fontSize = 23;
        Button sunsetBtn = CreateUIButton(t4, "SunsetThemeButton", "1,000", new Vector2(300, 0), new Vector2(265, 92), new Color(0.95f, 0.65f, 0.12f), Color.white, s_btnYellow, 2.2f);
        sunsetBtn.GetComponentInChildren<TMP_Text>().fontSize = 34;
        if (s_iconCoin != null) AddButtonIcon(sunsetBtn, s_iconCoin, new Vector2(-78, 0), new Vector2(46, 46), Color.white, 22f);

        // Inline Live Glass Container PREVIEW Box (Y = -430)
        TMP_Text inlinePreviewLabel = CreateUIText(panel.gameObject, "InlinePreviewLabel", "PREVIEW: DARK COSMIC", new Vector2(0, -245), new Vector2(720, 44), 32, Color.white, TextAlignmentOptions.Center);
        inlinePreviewLabel.fontStyle = FontStyles.Bold;

        GameObject previewContainer = new GameObject("InlinePreviewContainer");
        previewContainer.transform.SetParent(panel.transform, false);
        RectTransform pRt = previewContainer.AddComponent<RectTransform>();
        pRt.anchoredPosition = new Vector2(0, -430);
        pRt.sizeDelta = new Vector2(680, 315);

        Image inlinePreviewBg = CreateUIImage(previewContainer, "PreviewBg", new Vector2(0, -8), new Vector2(610, 275), new Color(0.12f, 0.13f, 0.18f, 0.92f));
        inlinePreviewBg.raycastTarget = false;

        Image inlinePreviewDanger = CreateUIImage(previewContainer, "PreviewDangerLine", new Vector2(0, 45), new Vector2(580, 8), new Color(1.0f, 0.3f, 0.3f, 0.9f));
        inlinePreviewDanger.raycastTarget = false;

        Image inlinePreviewFrame = CreateUIImage(previewContainer, "PreviewGlassFrame", Vector2.zero, new Vector2(680, 315), Color.white);
        if (s_containerGlassU != null)
        {
            inlinePreviewFrame.sprite = s_containerGlassU;
            inlinePreviewFrame.type = Image.Type.Sliced;
            inlinePreviewFrame.pixelsPerUnitMultiplier = 0.85f;
        }
        inlinePreviewFrame.raycastTarget = false;

        // Bottom Blue BACK TO MENU Button (Y = -720)
        Button backBtn = CreateUIButton(panel.gameObject, "BackButton", "BACK TO MENU", new Vector2(0, -720), new Vector2(560, 112), new Color(0.22f, 0.62f, 0.94f), Color.white, s_btnBlue, 2.0f);
        backBtn.GetComponentInChildren<TMP_Text>().fontSize = 38;

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "currentThemeNameText", currentTheme);
        SafeSetProperty(so, "coinBalanceText", coinBalanceText);
        SerializedProperty compactProp = so.FindProperty("compactCoinNumberOnly");
        if (compactProp != null) compactProp.boolValue = true;
        SafeSetProperty(so, "darkThemeButton", darkBtn);
        SafeSetProperty(so, "oceanThemeButton", oceanBtn);
        SafeSetProperty(so, "skyThemeButton", skyBtn);
        SafeSetProperty(so, "sunsetThemeButton", sunsetBtn);
        SafeSetProperty(so, "inspectDarkButton", inspectDark);
        SafeSetProperty(so, "inspectOceanButton", inspectOcean);
        SafeSetProperty(so, "inspectSkyButton", inspectSky);
        SafeSetProperty(so, "inspectSunsetButton", inspectSunset);
        SafeSetProperty(so, "inlinePreviewLabel", inlinePreviewLabel);
        SafeSetProperty(so, "inlinePreviewBg", inlinePreviewBg);
        SafeSetProperty(so, "inlinePreviewFrame", inlinePreviewFrame);
        SafeSetProperty(so, "inlinePreviewDangerLine", inlinePreviewDanger);
        SafeSetProperty(so, "backButton", backBtn);
        so.ApplyModifiedProperties();
    }

    private static GameObject CreateStyledThemeCard(GameObject parent, string cardName, string title, Sprite stripSprite, Vector2 pos, Color fallbackBg)
    {
        GameObject cardObj = CreateUICard(parent, cardName, pos, new Vector2(930, 172), fallbackBg, s_frameGoldPanel, 1.35f);

        if (stripSprite != null)
        {
            Image stripImg = CreateUIImage(cardObj, "ThemeBackdropStrip", Vector2.zero, new Vector2(898, 144), Color.white);
            stripImg.sprite = stripSprite;
            stripImg.type = Image.Type.Sliced;
            stripImg.pixelsPerUnitMultiplier = 1.4f;
            stripImg.raycastTarget = false;
        }

        CreateUIText(cardObj, "CardTitle", title, new Vector2(-150, 32), new Vector2(510, 56), 40, Color.white, TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
        return cardObj;
    }

    private static void BuildThemePreviewPanel(GameObject parent)
    {
        ThemePreviewPanel panel = EnsurePanel<ThemePreviewPanel>(parent);
        ClearChildren(panel.gameObject);

        CreateUIImage(panel.gameObject, "BackgroundDim", Vector2.zero, new Vector2(1080, 1920), new Color(0.03f, 0.04f, 0.10f, 0.86f));

        GameObject window = CreateUICard(panel.gameObject, "WindowBox", Vector2.zero, new Vector2(900, 1180), new Color(0.14f, 0.16f, 0.28f, 1f), s_frameGoldPanel, 1.0f);

        GameObject banner = CreateBannerImage(window, "HeaderRibbon", s_bannerScrollGold != null ? s_bannerScrollGold : s_bannerYellow, new Vector2(0, 535), new Vector2(740, 200));
        TMP_Text title = CreateUIText(banner, "ThemeTitleText", "DARK COSMIC", new Vector2(0, 2), new Vector2(640, 75), 44, new Color(1f, 0.94f, 0.42f), TextAlignmentOptions.Center);
        TMP_Text subtitle = CreateUIText(window, "ThemeSubtitleText", "ENVIRONMENT VISUAL PALETTE PREVIEW", new Vector2(0, 405), new Vector2(800, 45), 22, new Color(0.72f, 0.86f, 1f), TextAlignmentOptions.Center);

        GameObject fieldObj = CreateUICard(window, "PreviewBackgroundBox", new Vector2(0, 120), new Vector2(740, 480), new Color(0.12f, 0.13f, 0.18f, 1f));
        Image wallLeft = CreateUIImage(fieldObj, "PreviewWallLeft", new Vector2(-345, 0), new Vector2(28, 480), new Color(0.2f, 0.6f, 1.0f, 0.85f));
        Image wallRight = CreateUIImage(fieldObj, "PreviewWallRight", new Vector2(345, 0), new Vector2(28, 480), new Color(0.2f, 0.6f, 1.0f, 0.85f));
        Image wallBottom = CreateUIImage(fieldObj, "PreviewWallBottom", new Vector2(0, -225), new Vector2(718, 28), new Color(0.2f, 0.6f, 1.0f, 0.85f));
        Image dangerLine = CreateUIImage(fieldObj, "PreviewDangerLine", new Vector2(0, 145), new Vector2(660, 8), new Color(1.0f, 0.3f, 0.3f, 0.9f));

        if (s_containerGlassU != null)
        {
            Image glassOverlay = CreateUIImage(fieldObj, "GlassOverlay", Vector2.zero, new Vector2(740, 480), Color.white);
            glassOverlay.sprite = s_containerGlassU;
            glassOverlay.type = Image.Type.Sliced;
            glassOverlay.raycastTarget = false;
        }

        TMP_Text bgTxt = CreateUIText(window, "BgColorText", "• Background: #1F212E (Camera Viewport)", new Vector2(0, -175), new Vector2(780, 45), 24, Color.white, TextAlignmentOptions.Left);
        TMP_Text wallTxt = CreateUIText(window, "WallColorText", "• Container Walls: #33A6FF (Side/Bottom Boundaries)", new Vector2(0, -230), new Vector2(780, 45), 24, Color.white, TextAlignmentOptions.Left);
        TMP_Text dangerTxt = CreateUIText(window, "DangerColorText", "• Danger Line: #FF4D4D (Overflow Warning)", new Vector2(0, -285), new Vector2(780, 45), 24, Color.white, TextAlignmentOptions.Left);

        Button applyBtn = CreateUIButton(window, "ApplyButton", "APPLY THIS THEME", new Vector2(-195, -475), new Vector2(360, 96), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.0f);
        TMP_Text applyTxt = applyBtn.GetComponentInChildren<TMP_Text>();

        Button closeBtn = CreateUIButton(window, "CloseButton", "CLOSE", new Vector2(195, -475), new Vector2(360, 96), new Color(0.91f, 0.3f, 0.24f), Color.white, s_btnRed, 2.0f);
        AddButtonIcon(closeBtn, s_iconClose, new Vector2(-115, 0), new Vector2(34, 34), Color.white, 14f);

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "themeTitleText", title);
        SafeSetProperty(so, "themeSubtitleText", subtitle);
        SafeSetProperty(so, "previewBackgroundBox", fieldObj.GetComponent<Image>());
        SafeSetProperty(so, "previewWallLeft", wallLeft);
        SafeSetProperty(so, "previewWallRight", wallRight);
        SafeSetProperty(so, "previewWallBottom", wallBottom);
        SafeSetProperty(so, "previewDangerLine", dangerLine);
        SafeSetProperty(so, "bgColorText", bgTxt);
        SafeSetProperty(so, "wallColorText", wallTxt);
        SafeSetProperty(so, "dangerColorText", dangerTxt);
        SafeSetProperty(so, "applyButton", applyBtn);
        SafeSetProperty(so, "applyButtonText", applyTxt);
        SafeSetProperty(so, "closeButton", closeBtn);
        so.ApplyModifiedProperties();
    }

    private static void BuildSettingsPanel(GameObject parent)
    {
        SettingsPanel panel = EnsurePanel<SettingsPanel>(parent);
        ClearChildren(panel.gameObject);

        CreateUIImage(panel.gameObject, "BackgroundDim", Vector2.zero, new Vector2(1080, 1920), new Color(0.03f, 0.04f, 0.10f, 0.84f));
        GameObject window = CreateUICard(panel.gameObject, "WindowBox", Vector2.zero, new Vector2(860, 1020), new Color(0.15f, 0.18f, 0.28f, 1f), s_frameGoldPanel, 1.0f);

        GameObject banner = CreateBannerImage(window, "HeaderRibbon", s_bannerPurpleGold != null ? s_bannerPurpleGold : s_bannerBlue, new Vector2(0, 445), new Vector2(720, 200));
        CreateUIText(banner, "TitleText", "SETTINGS", new Vector2(0, 8), new Vector2(600, 88), 52, new Color(1f, 0.92f, 0.35f), TextAlignmentOptions.Center);

        Slider masterSlider = CreateSettingsSliderRow(window, "MasterVolumeRow", "MASTER", new Vector2(0, 210), s_iconSpeaker, s_btnBlue, out TMP_Text masterPct);
        Slider musicSlider = CreateSettingsSliderRow(window, "MusicVolumeRow", "MUSIC", new Vector2(0, 75), s_iconMusic, s_btnGreen, out TMP_Text musicPct);
        Slider sfxSlider = CreateSettingsSliderRow(window, "SfxVolumeRow", "SOUND FX", new Vector2(0, -60), s_iconStar, s_btnYellow, out TMP_Text sfxPct);

        Toggle muteToggle = CreateSettingsMuteRow(window, "MuteAllRow", new Vector2(0, -205), out TMP_Text muteStateTxt);

        Button backBtn = CreateUIButton(window, "BackButton", "CLOSE", new Vector2(0, -375), new Vector2(460, 104), new Color(0.91f, 0.3f, 0.24f), Color.white, s_btnRed, 2.0f);

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "masterVolumeSlider", masterSlider);
        SafeSetProperty(so, "musicVolumeSlider", musicSlider);
        SafeSetProperty(so, "sfxVolumeSlider", sfxSlider);
        SafeSetProperty(so, "muteToggle", muteToggle);
        SafeSetProperty(so, "backButton", backBtn);
        SafeSetProperty(so, "masterPercentText", masterPct);
        SafeSetProperty(so, "musicPercentText", musicPct);
        SafeSetProperty(so, "sfxPercentText", sfxPct);
        SafeSetProperty(so, "muteStateText", muteStateTxt);
        so.ApplyModifiedProperties();
    }

    private static Slider CreateSettingsSliderRow(GameObject window, string rowName, string label, Vector2 pos, Sprite iconSprite, Sprite fillSprite, out TMP_Text percentText)
    {
        GameObject row = CreateUICard(window, rowName, pos, new Vector2(750, 114), new Color(0.11f, 0.14f, 0.24f, 0.95f), s_pillCyanDark != null ? s_pillCyanDark : s_frameCyan, 1.5f);

        if (iconSprite != null)
        {
            CreateUISpriteImage(row, "RowIcon", iconSprite, new Vector2(-315, 0), new Vector2(52, 52), Color.white);
        }

        CreateUIText(row, "RowLabel", label, new Vector2(-190, 0), new Vector2(180, 50), 26, Color.white, TextAlignmentOptions.Left);

        GameObject sliderObj = new GameObject("Slider");
        sliderObj.transform.SetParent(row.transform, false);
        RectTransform sRt = sliderObj.AddComponent<RectTransform>();
        sRt.anchoredPosition = new Vector2(45, 0);
        sRt.sizeDelta = new Vector2(310, 46);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.wholeNumbers = false;

        Image trackBg = CreateUIImage(sliderObj, "Background", Vector2.zero, new Vector2(310, 30), new Color(0.08f, 0.1f, 0.16f, 1f));
        if (s_pillGoldDark != null)
        {
            trackBg.sprite = s_pillGoldDark;
            trackBg.type = Image.Type.Sliced;
            trackBg.pixelsPerUnitMultiplier = 2.8f;
            trackBg.color = Color.white;
        }

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
        fillAreaRt.anchorMin = new Vector2(0f, 0.20f);
        fillAreaRt.anchorMax = new Vector2(1f, 0.80f);
        fillAreaRt.offsetMin = new Vector2(6f, 0f);
        fillAreaRt.offsetMax = new Vector2(-6f, 0f);

        Image fillImg = CreateUIImage(fillArea, "Fill", Vector2.zero, Vector2.zero, new Color(0.2f, 0.72f, 1f, 1f));
        if (fillSprite != null)
        {
            fillImg.sprite = fillSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.pixelsPerUnitMultiplier = 3.2f;
            fillImg.color = Color.white;
        }
        slider.fillRect = fillImg.rectTransform;

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderObj.transform, false);
        RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(18f, 0f);
        handleAreaRt.offsetMax = new Vector2(-18f, 0f);

        Image handleImg = CreateUIImage(handleArea, "Handle", Vector2.zero, new Vector2(46, 46), Color.white);
        handleImg.sprite = s_nodeGold3D != null ? s_nodeGold3D : GetCircleSprite();
        handleImg.preserveAspect = true;
        slider.handleRect = handleImg.rectTransform;
        slider.targetGraphic = handleImg;

        percentText = CreateUIText(row, "PercentText", "100%", new Vector2(282, 0), new Vector2(120, 48), 26, new Color(1.0f, 0.9f, 0.35f), TextAlignmentOptions.Right);
        return slider;
    }

    private static Toggle CreateSettingsMuteRow(GameObject window, string rowName, Vector2 pos, out TMP_Text stateText)
    {
        GameObject row = CreateUICard(window, rowName, pos, new Vector2(750, 110), new Color(0.11f, 0.14f, 0.24f, 0.95f), s_pillCyanDark != null ? s_pillCyanDark : s_framePurple, 1.5f);

        if (s_iconClose != null)
        {
            CreateUISpriteImage(row, "MuteIcon", s_iconClose, new Vector2(-315, 0), new Vector2(40, 40), new Color(1f, 0.5f, 0.45f));
        }
        CreateUIText(row, "RowLabel", "MUTE ALL AUDIO", new Vector2(-115, 0), new Vector2(340, 50), 27, Color.white, TextAlignmentOptions.Left);

        GameObject toggleObj = new GameObject("MuteToggle");
        toggleObj.transform.SetParent(row.transform, false);
        RectTransform tRt = toggleObj.AddComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(215, 0);
        tRt.sizeDelta = new Vector2(230, 72);

        Image toggleBg = toggleObj.AddComponent<Image>();
        if (s_btnGreen != null)
        {
            toggleBg.sprite = s_btnGreen;
            toggleBg.type = Image.Type.Sliced;
            toggleBg.pixelsPerUnitMultiplier = 2.4f;
            toggleBg.color = Color.white;
        }
        else
        {
            toggleBg.color = new Color(0.18f, 0.72f, 0.44f);
        }

        Image activeMark = CreateUIImage(toggleObj, "MutedGraphic", Vector2.zero, new Vector2(230, 72), new Color(0.9f, 0.24f, 0.24f));
        if (s_btnRed != null)
        {
            activeMark.sprite = s_btnRed;
            activeMark.type = Image.Type.Sliced;
            activeMark.pixelsPerUnitMultiplier = 2.4f;
            activeMark.color = Color.white;
        }

        stateText = CreateUIText(toggleObj, "MuteStateText", "SOUND ON", Vector2.zero, new Vector2(210, 56), 24, Color.white, TextAlignmentOptions.Center);

        Toggle toggle = toggleObj.AddComponent<Toggle>();
        toggle.targetGraphic = toggleBg;
        toggle.graphic = activeMark;
        toggle.isOn = false;

        return toggle;
    }

    private static void BuildGenericPopupPanel(GameObject parent)
    {
        GenericPopupPanel panel = EnsurePanel<GenericPopupPanel>(parent);
        ClearChildren(panel.gameObject);

        CreateUIImage(panel.gameObject, "BackgroundDim", Vector2.zero, new Vector2(1080, 1920), new Color(0.03f, 0.04f, 0.10f, 0.84f));
        GameObject window = CreateUICard(panel.gameObject, "WindowBox", Vector2.zero, new Vector2(790, 560), new Color(0.16f, 0.19f, 0.28f, 1f), s_frameGoldPanel, 1.0f);

        GameObject banner = CreateBannerImage(window, "HeaderRibbon", s_bannerPurpleGold != null ? s_bannerPurpleGold : s_bannerBlue, new Vector2(0, 250), new Vector2(640, 180));
        TMP_Text title = CreateUIText(banner, "TitleText", "ALERT", new Vector2(0, 6), new Vector2(520, 76), 40, new Color(1f, 0.92f, 0.35f), TextAlignmentOptions.Center);

        TMP_Text message = CreateUIText(window, "MessageText", "Popup notification message", new Vector2(0, 26), new Vector2(680, 170), 29, Color.white, TextAlignmentOptions.Center);

        Button confirmBtn = CreateUIButton(window, "ConfirmButton", "OK", new Vector2(-165, -165), new Vector2(270, 96), new Color(0.18f, 0.8f, 0.44f), Color.white, s_btnGreen, 2.2f);
        TMP_Text confirmTxt = confirmBtn.GetComponentInChildren<TMP_Text>();

        Button cancelBtn = CreateUIButton(window, "CancelButton", "CANCEL", new Vector2(165, -165), new Vector2(270, 96), new Color(0.91f, 0.3f, 0.24f), Color.white, s_btnRed, 2.2f);
        TMP_Text cancelTxt = cancelBtn.GetComponentInChildren<TMP_Text>();

        SerializedObject so = new SerializedObject(panel);
        SafeSetProperty(so, "titleText", title);
        SafeSetProperty(so, "messageText", message);
        SafeSetProperty(so, "confirmButton", confirmBtn);
        SafeSetProperty(so, "confirmButtonText", confirmTxt);
        SafeSetProperty(so, "cancelButton", cancelBtn);
        SafeSetProperty(so, "cancelButtonText", cancelTxt);
        so.ApplyModifiedProperties();
    }

    #endregion

    private static void SafeSetProperty(SerializedObject so, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
        }
        else
        {
            Debug.LogWarning($"[BallMergeAssetCreator] Property '{propertyName}' not found on {so.targetObject.GetType().Name}");
        }
    }

    private static void SafeSetArrayProperty(SerializedObject so, string propertyName, UnityEngine.Object[] items)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null && prop.isArray && items != null)
        {
            prop.ClearArray();
            for (int i = 0; i < items.Length; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }

    private static void SafeSetListProperty(SerializedObject so, string propertyName, List<Transform> items)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null && prop.isArray)
        {
            prop.ClearArray();
            for (int i = 0; i < items.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }
    }

    private static GameObject CreateDecorBall(GameObject parent, string name, Vector2 pos, float diameter, Color color, bool useSlimeMascot = false)
    {
        GameObject ballObj = new GameObject(name);
        ballObj.transform.SetParent(parent.transform, false);

        RectTransform rect = ballObj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(diameter, diameter);

        Image img = ballObj.AddComponent<Image>();
        img.sprite = (useSlimeMascot && s_slimeBody != null) ? s_slimeBody : GetCircleSprite();
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;

        if (useSlimeMascot && s_slimeFace != null)
        {
            Image faceImg = CreateUISpriteImage(ballObj, "SlimeFace", s_slimeFace, new Vector2(0f, -diameter * 0.04f), new Vector2(diameter * 0.64f, diameter * 0.64f), Color.white);
            faceImg.raycastTarget = false;
        }
        else
        {
            GameObject shineObj = new GameObject("Shine");
            shineObj.transform.SetParent(ballObj.transform, false);
            RectTransform shineRect = shineObj.AddComponent<RectTransform>();
            float shineSize = diameter * 0.28f;
            shineRect.anchoredPosition = new Vector2(-diameter * 0.18f, diameter * 0.18f);
            shineRect.sizeDelta = new Vector2(shineSize, shineSize);

            Image shineImg = shineObj.AddComponent<Image>();
            shineImg.sprite = GetCircleSprite();
            shineImg.color = new Color(1f, 1f, 1f, 0.65f);
            shineImg.raycastTarget = false;
        }

        return ballObj;
    }

    #region UGUI Helper Methods

    private static Image CreateUISpriteImage(GameObject parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color tint)
    {
        Image img = CreateUIImage(parent, name, pos, size, tint);
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    private static void AddButtonIcon(Button btn, Sprite icon, Vector2 iconPos, Vector2 iconSize, Color tint, float shiftTextX = 0f)
    {
        if (btn == null || icon == null) return;
        CreateUISpriteImage(btn.gameObject, "Icon", icon, iconPos, iconSize, tint);

        if (Mathf.Abs(shiftTextX) > 0.1f)
        {
            Transform txtTf = btn.transform.Find("Text");
            if (txtTf != null)
            {
                RectTransform rt = txtTf.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchoredPosition = new Vector2(shiftTextX, rt.anchoredPosition.y);
                    rt.sizeDelta = new Vector2(Mathf.Max(60f, rt.sizeDelta.x - Mathf.Abs(shiftTextX) * 1.4f), rt.sizeDelta.y);
                }
            }
        }
    }

    private static GameObject CreateBannerImage(GameObject parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return obj;
    }

    private static GameObject CreateUICard(GameObject parent, string name, Vector2 pos, Vector2 size, Color color, Sprite sprite = null, float ppuMultiplier = 1.0f)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        if (sprite == null)
        {
            if (name == "WindowBox")
                sprite = s_frameBlue;
            else if (name.Contains("Header") || name.Contains("Ribbon"))
                sprite = s_bannerBlue != null ? s_bannerBlue : s_frameBlue;
            else if (name.Contains("Container") || name.Contains("Badge") || name.Contains("Endless") || name.Contains("Grid") || name.Contains("Wheel"))
                sprite = s_frameCyan;
            else if (name.Contains("Daily") || name.Contains("Kits") || name.Contains("Themes") || name.Contains("Streak"))
                sprite = s_framePurple;
            else if (name.Contains("Card"))
                sprite = s_frameBlue;
        }

        Image img = obj.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.color = Color.white;
        }
        else
        {
            img.color = color;
        }
        img.raycastTarget = false;
        return obj;
    }

    private static T EnsurePanel<T>(GameObject parent) where T : UIBasePanel
    {
        string panelName = typeof(T).Name;
        Transform child = parent.transform.Find(panelName);
        GameObject panelObj;

        if (child == null)
        {
            panelObj = new GameObject(panelName);
            panelObj.transform.SetParent(parent.transform, false);
            RectTransform rect = panelObj.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
        else
        {
            panelObj = child.gameObject;
        }

        T component = panelObj.GetComponent<T>();
        if (component == null) component = panelObj.AddComponent<T>();

        return component;
    }

    private static Image CreateUIImage(GameObject parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private static TMP_Text CreateUIText(GameObject parent, string name, string content, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        TMP_Text text = obj.AddComponent<TextMeshProUGUI>();
        if (s_lilitaFont == null) s_lilitaFont = EnsureLilitaOneFontAsset();
        if (s_lilitaFont != null) text.font = s_lilitaFont;
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = align;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateUIButton(GameObject parent, string name, string labelText, Vector2 pos, Vector2 size, Color bgColor, Color textColor, Sprite sprite = null, float ppuMultiplier = 2.0f)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent.transform, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        if (sprite == null)
        {
            if (name.Contains("Endless") || name.Contains("Resume") || name.Contains("Next") || name.Contains("Confirm") || name.Contains("Spin") || name.Contains("Apply") || name.Contains("Equip") || name.Contains("Play1") || name.Contains("PlayLevel"))
                sprite = s_btnGreen;
            else if (name.Contains("Daily") || name.Contains("Map") || name.Contains("Restart") || name.Contains("Replay") || name.Contains("Streak"))
                sprite = s_btnYellow;
            else if (name.Contains("Quit") || name.Contains("Back") || name.Contains("Close") || name.Contains("Cancel") || name.Contains("MainMenu"))
                sprite = s_btnRed;
            else
                sprite = s_btnBlue;
        }

        Image img = obj.AddComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.color = Color.white;
        }
        else
        {
            img.color = bgColor;
        }

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock cb = btn.colors;
        cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        btn.colors = cb;

        // Label child text with bold style
        TMP_Text txt = CreateUIText(obj, "Text", labelText, Vector2.zero, size, size.y * 0.38f, textColor, TextAlignmentOptions.Center);
        txt.fontStyle = FontStyles.Bold;

        return btn;
    }

    private static void ClearChildren(GameObject parent)
    {
        for (int i = parent.transform.childCount - 1; i >= 0; i--)
        {
            UnityEngine.Object.DestroyImmediate(parent.transform.GetChild(i).gameObject);
        }
    }

    #endregion
}
#endif
