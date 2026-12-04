using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Shared bright Spiral-Notebook UI palette and widget builders for Geometry Box Maze.
    /// </summary>
    public static class GeometryMazeUIKit
    {
        public static readonly Color InkDark = new Color(0.10f, 0.16f, 0.25f, 1f);
        public static readonly Color InkMuted = new Color(0.34f, 0.42f, 0.54f, 1f);
        public static readonly Color PaperIvory = new Color(0.988f, 0.974f, 0.936f, 0.98f);
        public static readonly Color PaperChip = new Color(0.94f, 0.91f, 0.84f, 0.96f);
        public static readonly Color EmeraldPlay = new Color(0.12f, 0.76f, 0.44f, 1f);
        public static readonly Color SkyAccent = new Color(0.14f, 0.54f, 0.88f, 1f);
        public static readonly Color CoralSpin = new Color(0.92f, 0.32f, 0.38f, 1f);
        public static readonly Color GoldStar = new Color(0.98f, 0.78f, 0.14f, 1f);
        public static readonly Color AmberSwitch = new Color(0.92f, 0.56f, 0.14f, 1f);
        public static readonly Color FloatHudDark = new Color(0.08f, 0.13f, 0.22f, 0.82f);

        /// <summary>
        /// Invisible Graphic that captures UI raycasts (e.g. ScrollRect viewports) without submitting GPU quads.
        /// </summary>
        [RequireComponent(typeof(CanvasRenderer))]
        public sealed class NonDrawingRaycastGraphic : Graphic
        {
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
            }
        }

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

        public static void ConfigureSlicedImage(Image img, Sprite sprite, Vector2 targetSize)
        {
            if (img == null || sprite == null || sprite.border.sqrMagnitude <= 0.1f) return;
            img.type = Image.Type.Sliced;
            if (targetSize.x <= 4f || targetSize.y <= 4f) return;

            Vector4 b = sprite.border;
            float needW = (b.x + b.z) / Mathf.Max(8f, targetSize.x * 0.92f);
            float needH = (b.y + b.w) / Mathf.Max(8f, targetSize.y * 0.92f);
            float mult = Mathf.Max(1f, Mathf.Max(needW, needH));
            if (mult > 1.01f)
            {
                img.pixelsPerUnitMultiplier = mult;
            }
        }

        public static Canvas EnsureSubCanvas(GameObject go, bool needsRaycaster, bool overrideSorting = false, int sortingOrder = 0)
        {
            if (go == null) return null;
            Canvas c = go.GetComponent<Canvas>();
            if (c == null) c = go.AddComponent<Canvas>();
            c.overrideSorting = overrideSorting;
            if (overrideSorting)
            {
                c.sortingOrder = sortingOrder;
            }
            if (needsRaycaster && go.GetComponent<GraphicRaycaster>() == null)
            {
                go.AddComponent<GraphicRaycaster>();
            }
            return c;
        }

        public static GameObject CreateFullScreenPanel(Transform parent, string name)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return obj;
        }

        public static GameObject CreateCard(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color tint, bool raycastTarget = false)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            ConfigureSlicedImage(img, sprite, size);
            img.color = tint;
            img.raycastTarget = raycastTarget;
            return obj;
        }

        public static Image CreateImage(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color tint, bool preserveAspect, bool raycastTarget = false)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            if (!preserveAspect) ConfigureSlicedImage(img, sprite, size);
            img.color = tint;
            img.preserveAspect = preserveAspect;
            img.raycastTarget = raycastTarget;
            return img;
        }

        public static TMP_Text CreateText(
            Transform parent,
            string name,
            string content,
            Vector2 pos,
            Vector2 size,
            float fontSize,
            Color color,
            TextAlignmentOptions align,
            TMP_FontAsset font)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TMP_Text txt = obj.AddComponent<TextMeshProUGUI>();
            if (font != null) txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyles.Bold;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 pos,
            Vector2 size,
            Sprite btnSprite,
            Color bgColor,
            Color textColor,
            float fontSize,
            TMP_FontAsset font,
            out TMP_Text labelText)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = obj.AddComponent<Image>();
            img.sprite = btnSprite;
            ConfigureSlicedImage(img, btnSprite, size);
            img.color = bgColor;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;

            labelText = CreateText(obj.transform, "Text", label, Vector2.zero, size - new Vector2(18f, 8f), fontSize, textColor, TextAlignmentOptions.Center, font);
            return btn;
        }

        public static void PopOpenCard(Transform card, float targetScale = 1f)
        {
            if (card == null) return;
            float s = Mathf.Max(0.25f, targetScale);
            if (!Application.isPlaying)
            {
                card.localScale = Vector3.one * s;
                return;
            }
            card.DOKill();
            card.localScale = Vector3.one * (0.86f * s);
            card.DOScale(s, 0.28f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(card.gameObject);
        }
    }
}
