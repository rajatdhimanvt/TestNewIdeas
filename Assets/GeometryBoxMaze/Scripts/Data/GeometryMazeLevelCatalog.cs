using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Ordered catalog of all Geometry Box Tilt Maze Chapters & Levels stored under Assets/GeometryBoxMaze/Data.
    /// Supports adding scalable GeometryMazeChapterData ScriptableObjects while staying backward-compatible
    /// with flat level lists.
    /// </summary>
    [CreateAssetMenu(fileName = "GeometryMazeLevelCatalog", menuName = "Geometry Box Maze/Level Catalog")]
    public class GeometryMazeLevelCatalog : ScriptableObject
    {
        public readonly struct ChapterSection
        {
            public readonly GeometryMazeChapterData chapter;
            public readonly int chapterIndex;
            public readonly int startLevelIndex;
            public readonly int levelCount;

            public ChapterSection(GeometryMazeChapterData chapter, int chapterIndex, int startLevelIndex, int levelCount)
            {
                this.chapter = chapter;
                this.chapterIndex = chapterIndex;
                this.startLevelIndex = startLevelIndex;
                this.levelCount = levelCount;
            }
        }

        [Header("Scalable Chapter List (Recommended)")]
        [Tooltip("Add GeometryMazeChapterData ScriptableObjects here to grow the campaign with new chapters & levels.")]
        public List<GeometryMazeChapterData> chapters = new List<GeometryMazeChapterData>();

        [Header("Flattened / Fallback Levels List")]
        [Tooltip("Automatically mirrored from Chapters when Chapters is populated, or used directly if Chapters is empty.")]
        public List<GeometryMazeLevelData> levels = new List<GeometryMazeLevelData>();

        public bool HasChapters
        {
            get
            {
                if (chapters == null || chapters.Count == 0) return false;
                for (int c = 0; c < chapters.Count; c++)
                {
                    GeometryMazeChapterData ch = chapters[c];
                    if (ch == null || ch.levels == null) continue;
                    for (int i = 0; i < ch.levels.Count; i++)
                    {
                        if (ch.levels[i] != null) return true;
                    }
                }
                return false;
            }
        }

        public int LevelCount
        {
            get
            {
                if (HasChapters)
                {
                    int total = 0;
                    for (int c = 0; c < chapters.Count; c++)
                    {
                        GeometryMazeChapterData ch = chapters[c];
                        if (ch == null || ch.levels == null) continue;
                        for (int i = 0; i < ch.levels.Count; i++)
                        {
                            if (ch.levels[i] != null) total++;
                        }
                    }
                    return total;
                }
                return levels != null ? levels.Count : 0;
            }
        }

        public GeometryMazeLevelData GetLevelByIndex(int index)
        {
            int total = LevelCount;
            if (total <= 0) return null;
            int clamped = Mathf.Clamp(index, 0, total - 1);

            if (HasChapters)
            {
                int cursor = 0;
                for (int c = 0; c < chapters.Count; c++)
                {
                    GeometryMazeChapterData ch = chapters[c];
                    if (ch == null || ch.levels == null) continue;
                    for (int i = 0; i < ch.levels.Count; i++)
                    {
                        GeometryMazeLevelData lvl = ch.levels[i];
                        if (lvl == null) continue;
                        if (cursor == clamped) return lvl;
                        cursor++;
                    }
                }
                return null;
            }

            return levels[clamped];
        }

        public int FindLevelIndexByNumber(int levelNumber)
        {
            int total = LevelCount;
            for (int i = 0; i < total; i++)
            {
                GeometryMazeLevelData lvl = GetLevelByIndex(i);
                if (lvl != null && lvl.levelNumber == levelNumber) return i;
            }
            return -1;
        }

        public void GetChapterSections(List<ChapterSection> outputSections, List<GeometryMazeLevelData> outputFlatLevels)
        {
            if (outputSections != null) outputSections.Clear();
            if (outputFlatLevels != null) outputFlatLevels.Clear();

            if (HasChapters)
            {
                int startIdx = 0;
                int chOrder = 0;
                for (int c = 0; c < chapters.Count; c++)
                {
                    GeometryMazeChapterData ch = chapters[c];
                    if (ch == null || ch.levels == null) continue;

                    int chCount = 0;
                    for (int i = 0; i < ch.levels.Count; i++)
                    {
                        GeometryMazeLevelData lvl = ch.levels[i];
                        if (lvl == null) continue;
                        outputFlatLevels?.Add(lvl);
                        chCount++;
                    }

                    if (chCount > 0)
                    {
                        outputSections?.Add(new ChapterSection(ch, chOrder, startIdx, chCount));
                        startIdx += chCount;
                        chOrder++;
                    }
                }
                return;
            }

            if (levels != null && levels.Count > 0)
            {
                for (int i = 0; i < levels.Count; i++)
                {
                    if (levels[i] != null) outputFlatLevels?.Add(levels[i]);
                }
                if (outputFlatLevels != null && outputFlatLevels.Count > 0)
                {
                    outputSections?.Add(new ChapterSection(null, 0, 0, outputFlatLevels.Count));
                }
            }
        }

        public void SyncLevelsListFromChapters()
        {
            if (!HasChapters) return;
            if (levels == null) levels = new List<GeometryMazeLevelData>();
            levels.Clear();
            for (int c = 0; c < chapters.Count; c++)
            {
                GeometryMazeChapterData ch = chapters[c];
                if (ch == null || ch.levels == null) continue;
                for (int i = 0; i < ch.levels.Count; i++)
                {
                    if (ch.levels[i] != null) levels.Add(ch.levels[i]);
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (HasChapters)
            {
                SyncLevelsListFromChapters();
            }
        }
#endif
    }
}
