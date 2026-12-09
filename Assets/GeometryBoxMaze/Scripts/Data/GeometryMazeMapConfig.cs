using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Centralized ScriptableObject controlling Zigzag Map layout, item prefabs,
    /// PLAY button placement below active level nodes, circle/hero scaling,
    /// chapter banner typography/sizing, and ribbon/dash styling.
    /// </summary>
    [CreateAssetMenu(fileName = "GeometryMazeMapConfig", menuName = "Geometry Box Maze/Map Layout Config")]
    public class GeometryMazeMapConfig : ScriptableObject
    {
        [Header("Reusable UI Prefabs (Edit prefab to update all scene & runtime nodes)")]
        public GeometryMazeLevelNodeItem levelNodePrefab;
        public GeometryMazeChapterDividerItem chapterDividerPrefab;
        public GeometryMazeMilestoneGiftItem milestoneGiftPrefab;

        [Header("Level Node Circle & Hero Box Controls")]
        [Tooltip("Uniform multiplier on the compact level circle node (1.0 = use exact LevelNode.prefab size).")]
        [Range(0.5f, 2.2f)] public float compactCircleScale = 1.18f;

        [Tooltip("If > 0, overrides the outer Rim/Tray/Shadow diameter on every compact node (keep 0 to resize directly in LevelNode.prefab).")]
        [Min(0f)] public float overrideCompactCircleDiameter = 0f;

        [Tooltip("Uniform multiplier on the active hero pop-up card + dotted ring.")]
        [Range(0.5f, 2.0f)] public float heroNodeScale = 1.14f;

        [Tooltip("If > 0, overrides the compact node number text size (0 preserves LevelNode.prefab font size).")]
        [Min(0f)] public float compactNumberFontSize = 50f;

        [Header("PLAY Button Distance & Style (Kitni Neeche Aaye)")]
        [Tooltip("When enabled, PLAY button offset/size/font below the active level ring are driven from this config across all nodes.")]
        public bool controlPlayButtonFromConfig = true;

        [Tooltip("Anchored position of PLAY button relative to the active node center (more negative Y pushes PLAY lower down).")]
        public Vector2 playButtonOffset = new Vector2(0f, -162f);

        public Vector2 playButtonSize = new Vector2(226f, 64f);
        [Min(8f)] public float playButtonFontSize = 30f;
        public Color playButtonColor = new Color(0.12f, 0.76f, 0.44f, 1f);

        [Header("Chapter Banner Properties")]
        public Vector2 chapterBannerSize = new Vector2(510f, 58f);
        [Range(0.25f, 3.0f)] public float chapterBannerScale = 1f;
        [Min(8f)] public float chapterFontSize = 25f;
        public Color chapterTextColor = Color.white;
        public Color chapterBorderColor = new Color(0.988f, 0.974f, 0.936f, 0.98f);
        public Color chapterShadowColor = new Color(0f, 0f, 0f, 0.16f);
        public Vector2 chapterShadowOffset = new Vector2(0f, -4f);
        [Min(0f)] public float chapterBorderThickness = 4f;
        public float firstChapterHeaderY = -62f;
        public float chapterDividerYOffset = -30f;
        [Min(8f)] public float chapterPathBreakHalfHeight = 40f;

        [Header("Zigzag Path Layout & Spacing")]
        public float[] zigzagXPattern = { -160f, 35f, 230f, 35f };
        public float topPadding = 230f;
        public float rowStepY = 314f;
        public float chapterExtraGap = 184f;
        public float bottomPadding = 248f;

        [Header("Drafting Ribbon & Dashed Path Styling")]
        [Min(2f)] public float ribbonHalfWidth = 15f;
        [Min(2f)] public float dashHalfLength = 9f;
        [Min(1f)] public float dashHalfThickness = 3.2f;
        public Color unlockedRibbonColor = new Color(0.14f, 0.54f, 0.88f, 0.14f);
        public Color lockedRibbonColor = new Color(0.55f, 0.60f, 0.68f, 0.12f);
        public Color unlockedDashColor = new Color(0.14f, 0.54f, 0.88f, 1f);
        public Color lockedDashColor = new Color(0.62f, 0.67f, 0.74f, 0.85f);

        [Header("Milestone Gift Colors")]
        public Color giftReadyColor = new Color(0.98f, 0.78f, 0.14f, 1f);
        public Color giftLockedColor = new Color(0.88f, 0.82f, 0.64f, 0.85f);
        public Color giftClaimedColor = new Color(0.78f, 0.82f, 0.86f, 1f);
        public Color giftTextColor = new Color(0.92f, 0.32f, 0.38f, 1f);
        public Color giftClaimedTextColor = new Color(0.34f, 0.42f, 0.54f, 1f);
    }
}
