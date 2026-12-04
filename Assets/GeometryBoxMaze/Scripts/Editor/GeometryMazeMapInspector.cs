#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GeometryBoxMaze.Editor
{
    internal static class GeometryMazeInspectorActions
    {
        public static void DrawRebuildMapButtons(bool showApplyStylingFirst = false)
        {
            GUILayout.Space(8f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Scene & Prefab Sync Actions", EditorStyles.boldLabel);

            if (showApplyStylingFirst && GUILayout.Button("Apply Styling Only to Scene (Play Offset, Scales, Font Size)", GUILayout.Height(26f)))
            {
                var view = Object.FindAnyObjectByType<GeometryMazeZigzagMapView>(FindObjectsInactive.Include);
                if (view != null)
                {
                    view.ApplyMapConfigStyling(applyHeroScaleImmediately: true);
                    EditorUtility.SetDirty(view);
                    if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
                }
                else
                {
                    GeometryBoxMazeSetup.RebuildZigzagMapInOpenScene();
                }
            }

            GUI.backgroundColor = new Color(0.45f, 0.90f, 0.56f);
            if (GUILayout.Button("Rebuild Zigzag Map in Open Scene (From Catalog, Chapters & Prefabs)", GUILayout.Height(30f)))
            {
                GeometryBoxMazeSetup.RebuildZigzagMapInOpenScene();
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndVertical();
        }

        public static void CreateAndAppendNewLevel(GeometryMazeChapterData chapter)
        {
            if (chapter == null) return;

            var catalog = AssetDatabase.LoadAssetAtPath<GeometryMazeLevelCatalog>(GeometryBoxMazeSetup.CATALOG_PATH);
            int maxLvlNum = 0;
            if (catalog != null)
            {
                for (int i = 0; i < catalog.LevelCount; i++)
                {
                    var lvl = catalog.GetLevelByIndex(i);
                    if (lvl != null && lvl.levelNumber > maxLvlNum) maxLvlNum = lvl.levelNumber;
                }
            }
            if (chapter.levels != null)
            {
                for (int i = 0; i < chapter.levels.Count; i++)
                {
                    if (chapter.levels[i] != null && chapter.levels[i].levelNumber > maxLvlNum)
                    {
                        maxLvlNum = chapter.levels[i].levelNumber;
                    }
                }
            }

            int nextNum = maxLvlNum + 1;
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{GeometryBoxMazeSetup.DATA_FOLDER}/GeometryMazeLevel_{nextNum:00}.asset");
            GeometryMazeLevelData newLvl = ScriptableObject.CreateInstance<GeometryMazeLevelData>();
            GeometryMazeGenerator.PopulateLevelData(newLvl, new GeometryMazeGenerator.GenerationConfig
            {
                levelNumber = nextNum,
                levelName = $"Stage {nextNum}",
                difficultyLabel = "MEDIUM",
                modeLabel = "6x9 MAZE",
                cols = 6,
                rows = 9,
                seed = 3000 + nextNum * 137,
                holeCount = 2,
                pinCount = 3,
                includeEraserBumper = true,
                trayColor = new Color(0.84f, 0.94f, 0.99f, 1f),
                outerFrameColor = chapter.bannerAccentColor,
                wallColor = new Color(0.96f, 0.99f, 1f, 1f),
                threeStarTime = 24f,
                twoStarTime = 42f
            });

            AssetDatabase.CreateAsset(newLvl, assetPath);
            if (chapter.levels == null) chapter.levels = new List<GeometryMazeLevelData>();
            chapter.levels.Add(newLvl);
            EditorUtility.SetDirty(chapter);

            if (catalog != null)
            {
                catalog.SyncLevelsListFromChapters();
                EditorUtility.SetDirty(catalog);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorGUIUtility.PingObject(newLvl);
            GeometryBoxMazeSetup.RebuildZigzagMapInOpenScene();
        }

        public static void CreateAndAppendNewChapter(GeometryMazeLevelCatalog catalog)
        {
            if (catalog == null) return;
            if (catalog.chapters == null) catalog.chapters = new List<GeometryMazeChapterData>();

            int nextChapterNum = catalog.chapters.Count + 1;
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{GeometryBoxMazeSetup.CHAPTERS_FOLDER}/GeometryMazeChapter_{nextChapterNum:00}.asset");
            GeometryMazeChapterData ch = ScriptableObject.CreateInstance<GeometryMazeChapterData>();
            ch.chapterNumber = nextChapterNum;
            ch.chapterTitle = $"CH. {nextChapterNum}  •  NEW CHAPTER";
            ch.bannerAccentColor = Color.HSVToRGB((nextChapterNum * 0.23f) % 1f, 0.72f, 0.85f);
            ch.levels = new List<GeometryMazeLevelData>();
            AssetDatabase.CreateAsset(ch, assetPath);

            catalog.chapters.Add(ch);
            EditorUtility.SetDirty(ch);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorGUIUtility.PingObject(ch);
        }
    }

    [CustomEditor(typeof(GeometryMazeZigzagMapView))]
    public class GeometryMazeZigzagMapViewEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var view = (GeometryMazeZigzagMapView)target;
            GUILayout.Space(8f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Map Scaling & Scene Tools", EditorStyles.boldLabel);

            if (GUILayout.Button("Apply MapConfig Styling (Play Offset / Circle Scale / Chapter Font)", GUILayout.Height(26f)))
            {
                view.ApplyMapConfigStyling(applyHeroScaleImmediately: true);
                EditorUtility.SetDirty(view);
                if (!Application.isPlaying) EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            }

            GUI.backgroundColor = new Color(0.45f, 0.90f, 0.56f);
            if (GUILayout.Button("Rebuild Zigzag Map in Scene (From Catalog, Chapters & Prefabs)", GUILayout.Height(30f)))
            {
                view.RebuildMapFromConfigInEditor();
                if (!Application.isPlaying) EditorSceneManager.SaveScene(view.gameObject.scene);
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndVertical();
        }
    }

    [CustomEditor(typeof(GeometryMazeMapConfig))]
    public class GeometryMazeMapConfigEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var cfg = (GeometryMazeMapConfig)target;
            GeometryMazeInspectorActions.DrawRebuildMapButtons(showApplyStylingFirst: true);

            if (cfg.levelNodePrefab != null)
            {
                GUILayout.Space(4f);
                if (GUILayout.Button("Open / Ping LevelNode Prefab (Edit Circle Size Directly)", GUILayout.Height(24f)))
                {
                    EditorGUIUtility.PingObject(cfg.levelNodePrefab.gameObject);
                    AssetDatabase.OpenAsset(cfg.levelNodePrefab.gameObject);
                }
            }
        }
    }

    [CustomEditor(typeof(GeometryMazeChapterData))]
    public class GeometryMazeChapterDataEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var ch = (GeometryMazeChapterData)target;

            GUILayout.Space(8f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Chapter Scaling Tools", EditorStyles.boldLabel);

            GUI.backgroundColor = new Color(0.55f, 0.85f, 1f);
            if (GUILayout.Button("+ Create & Add New Level Asset to This Chapter", GUILayout.Height(28f)))
            {
                GeometryMazeInspectorActions.CreateAndAppendNewLevel(ch);
            }
            GUI.backgroundColor = Color.white;

            if (GUILayout.Button("Reset Chapter Typography, Size & Scale to MapConfig Defaults", GUILayout.Height(24f)))
            {
                Undo.RecordObject(ch, "Reset Chapter Style");
                ch.overrideBannerTypography = false;
                ch.bannerScale = 1f;
                ch.customFontSize = 20f;
                ch.customBannerSize = new Vector2(448f, 48f);
                ch.customTextColor = Color.white;
                ch.customBorderColor = GeometryMazeUIKit.PaperIvory;
                EditorUtility.SetDirty(ch);
                GeometryBoxMazeSetup.RebuildZigzagMapInOpenScene();
            }
            EditorGUILayout.EndVertical();

            GeometryMazeInspectorActions.DrawRebuildMapButtons(showApplyStylingFirst: true);
        }
    }

    [CustomEditor(typeof(GeometryMazeLevelCatalog))]
    public class GeometryMazeLevelCatalogEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var catalog = (GeometryMazeLevelCatalog)target;

            GUILayout.Space(8f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Catalog Scaling Tools", EditorStyles.boldLabel);

            GUI.backgroundColor = new Color(0.55f, 0.85f, 1f);
            if (GUILayout.Button("+ Create & Add New Chapter SO to Catalog", GUILayout.Height(28f)))
            {
                GeometryMazeInspectorActions.CreateAndAppendNewChapter(catalog);
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndVertical();

            GeometryMazeInspectorActions.DrawRebuildMapButtons(showApplyStylingFirst: false);
        }
    }

    [CustomEditor(typeof(GeometryMazeLevelNodeItem))]
    public class GeometryMazeLevelNodeItemEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var item = (GeometryMazeLevelNodeItem)target;
            GUILayout.Space(8f);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Prefab Circle & Hero Preview Tools", EditorStyles.boldLabel);

            if (GUILayout.Button("Toggle Compact Circle vs Hero Box Preview", GUILayout.Height(26f)))
            {
                bool showHero = item.heroRoot != null && !item.heroRoot.gameObject.activeSelf;
                if (item.compactRoot != null) item.compactRoot.gameObject.SetActive(!showHero);
                if (item.heroRoot != null) item.heroRoot.gameObject.SetActive(showHero);
                EditorUtility.SetDirty(item);
            }

            EditorGUILayout.HelpBox("Resize 'CompactBadge' RectTransform in this prefab to enlarge ALL level circles at once, or adjust scale/PLAY offset in GeometryMazeMapConfig.", MessageType.Info);
            EditorGUILayout.EndVertical();
        }
    }
}
#endif
