using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Invisible Graphic that captures UI raycasts (e.g. ScrollRect viewports) across its entire rect.
    /// Keeps cullTransparentMesh disabled and emits a single micro-alpha quad so GraphicRaycaster
    /// always assigns depth >= 0 and never culls empty-space hit detection.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NonDrawingRaycastGraphic : Graphic
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            if (canvasRenderer != null)
            {
                canvasRenderer.cullTransparentMesh = false;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width <= 0f || r.height <= 0f) return;

            Color32 c = new Color32(0, 0, 0, 1);
            vh.AddVert(new Vector3(r.xMin, r.yMin), c, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin, r.yMax), c, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMax), c, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMin), c, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }
}
