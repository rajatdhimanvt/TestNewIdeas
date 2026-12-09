using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Crisp vector right-pointing Play triangle icon (avoids missing Unicode font glyphs).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PlayTriangleGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 c = r.center;
            float hw = r.width * 0.5f;
            float hh = r.height * 0.5f;
            Color32 col = color;

            vh.AddVert(new Vector2(c.x - hw * 0.72f, c.y - hh * 0.92f), col, Vector2.zero);
            vh.AddVert(new Vector2(c.x - hw * 0.72f, c.y + hh * 0.92f), col, Vector2.zero);
            vh.AddVert(new Vector2(c.x + hw * 0.92f, c.y), col, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
        }
    }
}
