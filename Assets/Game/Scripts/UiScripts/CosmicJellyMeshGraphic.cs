using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

/// <summary>
/// Subdivided UI MaskableGraphic grid that enables smooth GPU vertex-shader soft-body
/// deformations (ear twitches, spine sway, tail spline waves, and interactive finger pokes)
/// natively inside Unity's CanvasRenderer instead of using rigid 2-triangle quad transforms.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class CosmicJellyMeshGraphic : MaskableGraphic
{
    [SerializeField] private Sprite targetSprite;
    [SerializeField] private int subdivisionsX = 26;
    [SerializeField] private int subdivisionsY = 26;

    public Sprite TargetSprite => targetSprite;

    public override Texture mainTexture =>
        targetSprite != null && targetSprite.texture != null
            ? targetSprite.texture
            : s_WhiteTexture;

    public void Configure(Sprite sprite, Material mat, int gridX = 26, int gridY = 26)
    {
        targetSprite = sprite;
        subdivisionsX = Mathf.Clamp(gridX, 4, 48);
        subdivisionsY = Mathf.Clamp(gridY, 4, 48);
        material = mat;

        SetVerticesDirty();
        SetMaterialDirty();
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0.01f || rect.height <= 0.01f) return;

        int cols = Mathf.Clamp(subdivisionsX, 4, 48);
        int rows = Mathf.Clamp(subdivisionsY, 4, 48);

        Vector4 outerUv = targetSprite != null
            ? DataUtility.GetOuterUV(targetSprite)
            : new Vector4(0f, 0f, 1f, 1f);

        Color32 vertColor = color;
        UIVertex vert = UIVertex.simpleVert;
        vert.color = vertColor;

        int stride = cols + 1;

        for (int y = 0; y <= rows; y++)
        {
            float ty = y / (float)rows;
            float py = Mathf.Lerp(rect.yMin, rect.yMax, ty);
            float uy = Mathf.Lerp(outerUv.y, outerUv.w, ty);

            for (int x = 0; x <= cols; x++)
            {
                float tx = x / (float)cols;
                float px = Mathf.Lerp(rect.xMin, rect.xMax, tx);
                float ux = Mathf.Lerp(outerUv.x, outerUv.z, tx);

                vert.position = new Vector3(px, py, 0f);
                vert.uv0 = new Vector2(ux, uy);
                vh.AddVert(vert);
            }
        }

        for (int y = 0; y < rows; y++)
        {
            int rowStart = y * stride;
            int nextRowStart = (y + 1) * stride;

            for (int x = 0; x < cols; x++)
            {
                int i0 = rowStart + x;
                int i1 = nextRowStart + x;
                int i2 = nextRowStart + x + 1;
                int i3 = rowStart + x + 1;

                vh.AddTriangle(i0, i1, i2);
                vh.AddTriangle(i0, i2, i3);
            }
        }
    }
}
