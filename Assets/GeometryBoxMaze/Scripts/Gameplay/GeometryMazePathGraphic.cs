using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Renders all Zigzag Level Map cubic-bezier drafting ribbons and dashed ink legs
    /// inside a single MaskableGraphic mesh (1 draw call, zero child GameObjects, clipped by RectMask2D),
    /// cleanly breaking around Chapter Divider banners so lines never cut across text.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class GeometryMazePathGraphic : MaskableGraphic
    {
        [SerializeField] private List<Vector2> nodePositions = new List<Vector2>();
        [SerializeField] private List<float> dividerSplitYs = new List<float>();
        [SerializeField] private float dividerBreakHalfHeight = 32f;
        [SerializeField] private int unlockedCount = 1;

        [Header("Ribbon & Dash Style")]
        [SerializeField] private float ribbonHalfWidth = 15f;
        [SerializeField] private float dashHalfLength = 9f;
        [SerializeField] private float dashHalfThickness = 3.2f;
        [SerializeField] private Color unlockedRibbonColor = new Color(0.14f, 0.54f, 0.88f, 0.14f);
        [SerializeField] private Color lockedRibbonColor = new Color(0.55f, 0.60f, 0.68f, 0.12f);
        [SerializeField] private Color unlockedDashColor = new Color(0.14f, 0.54f, 0.88f, 1f);
        [SerializeField] private Color lockedDashColor = new Color(0.62f, 0.67f, 0.74f, 0.85f);

        public void ApplyStyleFromConfig(GeometryMazeMapConfig cfg)
        {
            if (cfg == null) return;
            ribbonHalfWidth = Mathf.Max(2f, cfg.ribbonHalfWidth);
            dashHalfLength = Mathf.Max(2f, cfg.dashHalfLength);
            dashHalfThickness = Mathf.Max(1f, cfg.dashHalfThickness);
            unlockedRibbonColor = cfg.unlockedRibbonColor;
            lockedRibbonColor = cfg.lockedRibbonColor;
            unlockedDashColor = cfg.unlockedDashColor;
            lockedDashColor = cfg.lockedDashColor;
            dividerBreakHalfHeight = Mathf.Max(8f, cfg.chapterPathBreakHalfHeight);
            SetVerticesDirty();
        }

        public void SetThemeColors(bool isCyber, GeometryMazeMapConfig cfg = null)
        {
            if (isCyber)
            {
                unlockedRibbonColor = new Color(0.22f, 0.74f, 1.0f, 0.24f);
                lockedRibbonColor = new Color(0.32f, 0.44f, 0.62f, 0.14f);
                unlockedDashColor = new Color(0.34f, 0.88f, 1.0f, 1.0f);
                lockedDashColor = new Color(0.42f, 0.54f, 0.72f, 0.56f);
                SetVerticesDirty();
                return;
            }

            if (cfg != null)
            {
                ApplyStyleFromConfig(cfg);
            }
            else
            {
                unlockedRibbonColor = new Color(0.14f, 0.54f, 0.88f, 0.14f);
                lockedRibbonColor = new Color(0.55f, 0.60f, 0.68f, 0.12f);
                unlockedDashColor = new Color(0.14f, 0.54f, 0.88f, 1f);
                lockedDashColor = new Color(0.62f, 0.67f, 0.74f, 0.85f);
                SetVerticesDirty();
            }
        }

        public void SetPathData(IReadOnlyList<Vector2> positions, int unlockedLevelCount, IReadOnlyList<float> chapterSplitYs = null, float splitHalfHeight = 32f)
        {
            nodePositions.Clear();
            if (positions != null)
            {
                for (int i = 0; i < positions.Count; i++)
                {
                    nodePositions.Add(positions[i]);
                }
            }

            dividerSplitYs.Clear();
            if (chapterSplitYs != null)
            {
                for (int i = 0; i < chapterSplitYs.Count; i++)
                {
                    dividerSplitYs.Add(chapterSplitYs[i]);
                }
            }

            dividerBreakHalfHeight = Mathf.Max(8f, splitHalfHeight);
            unlockedCount = Mathf.Max(1, unlockedLevelCount);
            SetVerticesDirty();
        }

        public void SetUnlockedCount(int unlockedLevelCount)
        {
            int clamped = Mathf.Max(1, unlockedLevelCount);
            if (clamped == unlockedCount) return;
            unlockedCount = clamped;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int count = nodePositions.Count;
            if (count < 2) return;

            // Node positions are authored in top-center coordinates of ZigzagContent
            Rect r = rectTransform.rect;
            Vector2 originOffset = new Vector2(r.center.x, r.yMax);

            const int ribbonSegs = 20;
            float ribbonHalfW = Mathf.Max(2f, ribbonHalfWidth);
            const int dashSamples = 12;
            float dashHalfLen = Mathf.Max(2f, dashHalfLength);
            float dashHalfThick = Mathf.Max(1f, dashHalfThickness);

            Color32 uRibbonCol = unlockedRibbonColor;
            Color32 lRibbonCol = lockedRibbonColor;
            Color32 uDashCol = unlockedDashColor;
            Color32 lDashCol = lockedDashColor;

            for (int i = 0; i < count - 1; i++)
            {
                bool unlockedLeg = (i + 1) < unlockedCount;
                Color32 ribbonCol = unlockedLeg ? uRibbonCol : lRibbonCol;
                Color32 dashCol = unlockedLeg ? uDashCol : lDashCol;

                Vector2 aLocal = nodePositions[i];
                Vector2 bLocal = nodePositions[i + 1];
                Vector2 a = aLocal + originOffset;
                Vector2 b = bLocal + originOffset;
                float midY = (a.y + b.y) * 0.5f;
                Vector2 c1 = new Vector2(a.x, midY);
                Vector2 c2 = new Vector2(b.x, midY);

                // 1. Continuous soft translucent cubic-bezier drafting ribbon (broken cleanly across chapter banners)
                Vector2 prevPt = a;
                Vector2 prevN = EvalTangent(a, c1, c2, b, 0.001f);
                prevN = new Vector2(-prevN.y, prevN.x) * ribbonHalfW;

                for (int s = 1; s <= ribbonSegs; s++)
                {
                    float t = s / (float)ribbonSegs;
                    Vector2 pt = EvalCubicBezier(a, c1, c2, b, t);
                    Vector2 tan = EvalTangent(a, c1, c2, b, Mathf.Min(0.999f, t));
                    Vector2 n = new Vector2(-tan.y, tan.x) * ribbonHalfW;

                    float segMidLocalY = (prevPt.y + pt.y) * 0.5f - originOffset.y;
                    if (!IsInsideChapterSplit(segMidLocalY, 0f))
                    {
                        AddQuad(vh, prevPt - prevN, prevPt + prevN, pt + n, pt - n, ribbonCol);
                    }
                    prevPt = pt;
                    prevN = n;
                }

                // 2. Crisp dashed drafting ink segments (also skipping chapter banner gap)
                for (int d = 1; d < dashSamples; d++)
                {
                    float t = d / (float)dashSamples;
                    Vector2 center = EvalCubicBezier(a, c1, c2, b, t);
                    float centerLocalY = center.y - originOffset.y;
                    if (IsInsideChapterSplit(centerLocalY, 4f)) continue;

                    Vector2 tan = EvalTangent(a, c1, c2, b, t);
                    Vector2 perp = new Vector2(-tan.y, tan.x);

                    Vector2 fwd = tan * dashHalfLen;
                    Vector2 side = perp * dashHalfThick;

                    AddQuad(
                        vh,
                        center - fwd - side,
                        center - fwd + side,
                        center + fwd + side,
                        center + fwd - side,
                        dashCol);
                }
            }
        }

        private bool IsInsideChapterSplit(float localY, float extraPad)
        {
            float pad = dividerBreakHalfHeight + extraPad;
            for (int i = 0; i < dividerSplitYs.Count; i++)
            {
                if (Mathf.Abs(localY - dividerSplitYs[i]) <= pad)
                {
                    return true;
                }
            }
            return false;
        }

        private static void AddQuad(VertexHelper vh, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, Color32 color)
        {
            int startIdx = vh.currentVertCount;
            vh.AddVert(p0, color, Vector2.zero);
            vh.AddVert(p1, color, Vector2.zero);
            vh.AddVert(p2, color, Vector2.zero);
            vh.AddVert(p3, color, Vector2.zero);
            vh.AddTriangle(startIdx, startIdx + 1, startIdx + 2);
            vh.AddTriangle(startIdx, startIdx + 2, startIdx + 3);
        }

        private static Vector2 EvalCubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }

        private static Vector2 EvalTangent(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float u = 1f - t;
            Vector2 deriv = 3f * u * u * (p1 - p0)
                          + 6f * u * t * (p2 - p1)
                          + 3f * t * t * (p3 - p2);
            float sqr = deriv.sqrMagnitude;
            if (sqr < 0.0001f) return Vector2.down;
            return deriv / Mathf.Sqrt(sqr);
        }
    }
}
