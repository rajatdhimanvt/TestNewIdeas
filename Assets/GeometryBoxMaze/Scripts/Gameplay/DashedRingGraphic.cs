using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Crisp vector dashed circle halo (zero texture aliasing or chunky pixel blocks).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DashedRingGraphic : MaskableGraphic
    {
        public int DashCount = 28;
        public float DashFillRatio = 0.55f;
        public float Thickness = 4.5f;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float outerR = Mathf.Min(r.width, r.height) * 0.5f;
            if (outerR <= 4f || DashCount < 4) return;

            float innerR = Mathf.Max(1f, outerR - Thickness);
            Vector2 center = r.center;
            Color32 col = color;
            float stepRad = (Mathf.PI * 2f) / DashCount;
            float dashSpan = stepRad * Mathf.Clamp(DashFillRatio, 0.15f, 0.9f);

            for (int i = 0; i < DashCount; i++)
            {
                float a0 = i * stepRad;
                float a1 = a0 + dashSpan * 0.5f;
                float a2 = a0 + dashSpan;

                Vector2 dir0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0));
                Vector2 dir1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                Vector2 dir2 = new Vector2(Mathf.Cos(a2), Mathf.Sin(a2));

                int vIdx = vh.currentVertCount;
                vh.AddVert(center + dir0 * innerR, col, Vector2.zero);
                vh.AddVert(center + dir0 * outerR, col, Vector2.zero);
                vh.AddVert(center + dir1 * outerR, col, Vector2.zero);
                vh.AddVert(center + dir1 * innerR, col, Vector2.zero);
                vh.AddVert(center + dir2 * outerR, col, Vector2.zero);
                vh.AddVert(center + dir2 * innerR, col, Vector2.zero);

                vh.AddTriangle(vIdx, vIdx + 1, vIdx + 2);
                vh.AddTriangle(vIdx, vIdx + 2, vIdx + 3);
                vh.AddTriangle(vIdx + 3, vIdx + 2, vIdx + 4);
                vh.AddTriangle(vIdx + 3, vIdx + 4, vIdx + 5);
            }
        }
    }
}
