using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    [Serializable]
    public class ChapterStickerDefinition
    {
        public enum StickerKind
        {
            CustomSprite = 0,
            Eraser = 1,
            SetSquare = 2,
            Magnet = 3,
            Protractor = 4
        }

        public string stickerName = "Sticker";
        public StickerKind kind = StickerKind.CustomSprite;
        public Sprite customSprite;

        [Tooltip("Level slot inside this chapter that this sticker anchors near (0 = first level of chapter).")]
        public int chapterLocalLevelIndex = 0;

        public Vector2 offsetFromNode = new Vector2(310f, -20f);
        public Vector2 size = new Vector2(100f, 100f);
        public float rotationDeg = -14f;
        public Color tint = new Color(1f, 1f, 1f, 0.78f);
    }

    /// <summary>
    /// Scalable ScriptableObject defining a single Campaign Chapter:
    /// chapter banner title, colors & text size overrides, ordered levels list,
    /// optional decorative notebook stickers, and optional end-of-chapter milestone gift.
    /// </summary>
    [CreateAssetMenu(fileName = "GeometryMazeChapter_01", menuName = "Geometry Box Maze/Chapter Data")]
    public class GeometryMazeChapterData : ScriptableObject
    {
        [Header("Chapter Identity")]
        public int chapterNumber = 1;
        public string chapterTitle = "CH. I  •  CLASSROOM BASICS";

        [Header("Chapter Banner Properties")]
        public Color bannerAccentColor = new Color(0.14f, 0.54f, 0.88f, 1f);
        [Range(0.25f, 3.0f)] public float bannerScale = 1f;

        [Tooltip("Automatically honored whenever custom values below differ from defaults (or check to force custom text/border colors).")]
        public bool overrideBannerTypography = false;
        [Min(8f)] public float customFontSize = 20f;
        public Color customTextColor = Color.white;
        public Color customBorderColor = new Color(0.988f, 0.974f, 0.936f, 0.98f);
        public Vector2 customBannerSize = new Vector2(448f, 48f);

        [Header("Chapter Spacing Overrides")]
        [Tooltip("Vertical extra gap inserted before this chapter (>= 0 overrides MapConfig chapterExtraGap; -1 uses MapConfig default).")]
        public float extraGapBeforeOverride = -1f;

        [Tooltip("Vertical offset from the midpoint between chapters (-9999 uses MapConfig chapterDividerYOffset).")]
        public float dividerYOffsetOverride = -9999f;

        [Header("Levels In This Chapter")]
        public List<GeometryMazeLevelData> levels = new List<GeometryMazeLevelData>();

        [Header("End-of-Chapter Milestone Gift")]
        public bool hasEndGift = false;
        public Vector2 endGiftOffsetFromLastNode = new Vector2(272f, -45f);
        [Tooltip("0 uses the default scaling formula (75 + afterLevel * 5).")]
        [Min(0)] public int giftBonusCoins = 0;
        [Min(1)] public int giftBonusShields = 1;

        [Header("Decorative Notebook Stickers")]
        public List<ChapterStickerDefinition> stickers = new List<ChapterStickerDefinition>();
    }
}
