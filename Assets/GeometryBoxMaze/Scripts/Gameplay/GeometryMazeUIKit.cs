using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    public struct GeometryMazeShopPreviewSprites
    {
        public Sprite deskWood;
        public Sprite graphPaper;
        public Sprite trayBase;
        public Sprite wall;
        public Sprite hinge;
        public Sprite clasp;
        public Sprite protractor;
        public Sprite ruler;
        public Sprite hole;
        public Sprite goal;
        public Sprite goldPin;
        public Sprite eraser;
        public Sprite acrylicLid;
        public Sprite circle;
        public Sprite chromeBall;
    }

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

        public static void ConfigureSlicedImage(Image img, Sprite sprite, Vector2 targetSize)
        {
            if (img == null || sprite == null || sprite.border.sqrMagnitude <= 0.1f) return;
            img.type = Image.Type.Sliced;
            if (targetSize.x <= 4f || targetSize.y <= 4f) return;

            Vector4 b = sprite.border;
            float needW = (b.x + b.z) / Mathf.Max(8f, targetSize.x * 0.99f);
            float needH = (b.y + b.w) / Mathf.Max(8f, targetSize.y * 0.99f);
            img.pixelsPerUnitMultiplier = Mathf.Max(1f, Mathf.Max(needW, needH));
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

        public static void PopOpenCard(Transform card, float targetScale = -1f)
        {
            if (card == null) return;
            float s = targetScale > 0f
                ? Mathf.Max(0.25f, targetScale)
                : ComputeFitScale(card, Vector2.zero, 1f);
            if (!Application.isPlaying)
            {
                card.localScale = Vector3.one * s;
                return;
            }
            card.DOKill();
            card.localScale = Vector3.one * (0.86f * s);
            card.DOScale(s, 0.28f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(card.gameObject);
        }

        public static void GetRootCanvasSize(Transform canvasTransform, out Vector2 size)
        {
            size = new Vector2(1080f, 1920f);
            if (canvasTransform == null) return;

            Canvas rootCanvas = canvasTransform.GetComponentInParent<Canvas>();
            RectTransform rt = rootCanvas != null ? rootCanvas.rootCanvas.GetComponent<RectTransform>() : canvasTransform as RectTransform;
            if (rt != null && rt.rect.width > 10f && rt.rect.height > 10f)
            {
                size = rt.rect.size;
            }
            else if (Screen.width > 0 && Screen.height > 0)
            {
                float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
                if (aspect >= 1080f / 1920f)
                {
                    size = new Vector2(1920f * aspect, 1920f);
                }
                else
                {
                    size = new Vector2(1080f, 1080f / Mathf.Max(0.25f, aspect));
                }
            }
        }

        public static void GetSafeAreaInsets(Transform canvasTransform, out float leftInset, out float bottomInset, out float rightInset, out float topInset)
        {
            leftInset = 0f;
            bottomInset = 0f;
            rightInset = 0f;
            topInset = 0f;

            int sh = Screen.height;
            int sw = Screen.width;
            if (sh <= 0 || sw <= 0) return;

            Rect safe = Screen.safeArea;
            float leftPx = Mathf.Max(0f, safe.x);
            float bottomPx = Mathf.Max(0f, safe.y);
            float rightPx = Mathf.Max(0f, sw - (safe.x + safe.width));
            float topPx = Mathf.Max(0f, sh - (safe.y + safe.height));
            if (leftPx <= 0.5f && bottomPx <= 0.5f && rightPx <= 0.5f && topPx <= 0.5f) return;

            GetRootCanvasSize(canvasTransform, out Vector2 canvasSize);
            float scaleX = canvasSize.x / Mathf.Max(1f, (float)sw);
            float scaleY = canvasSize.y / Mathf.Max(1f, (float)sh);

            leftInset = Mathf.Clamp(leftPx * scaleX, 0f, 130f);
            rightInset = Mathf.Clamp(rightPx * scaleX, 0f, 130f);
            topInset = Mathf.Clamp(topPx * scaleY, 0f, 135f);
            bottomInset = Mathf.Clamp(bottomPx * scaleY, 0f, 115f);
        }

        /// <summary>
        /// Converts Screen.safeArea top and bottom pixel cutouts into UI canvas units.
        /// Returns (0, 0) on un-notched displays so default framing stays identical.
        /// </summary>
        public static void GetSafeAreaTopBottomInsets(Transform canvasTransform, out float topInset, out float bottomInset)
        {
            GetSafeAreaInsets(canvasTransform, out _, out bottomInset, out _, out topInset);
        }

        public static float ComputeFitScale(Transform cardTransform, Vector2 referenceCardSize, float maxScale = 1f)
        {
            if (cardTransform == null) return Mathf.Max(0.35f, maxScale);

            Vector2 size = referenceCardSize;
            if ((size.x <= 1f || size.y <= 1f) && cardTransform is RectTransform rt)
            {
                size = rt.rect.size;
                if (size.x <= 1f || size.y <= 1f) size = rt.sizeDelta;
            }
            if (size.x <= 1f || size.y <= 1f) return Mathf.Max(0.35f, maxScale);

            GetRootCanvasSize(cardTransform, out Vector2 canvasSize);
            GetSafeAreaInsets(cardTransform, out float l, out float b, out float r, out float t);

            float availW = Mathf.Max(300f, canvasSize.x - l - r - 40f);
            float availH = Mathf.Max(300f, canvasSize.y - t - b - 44f);
            float sx = availW / size.x;
            float sy = availH / size.y;
            return Mathf.Clamp(Mathf.Min(maxScale, Mathf.Min(sx, sy)), 0.35f, Mathf.Max(0.35f, maxScale));
        }

        public static void FitCardToViewport(Transform cardTransform, Vector2 referenceCardSize = default, float maxScale = 1f)
        {
            if (cardTransform == null) return;
            float s = ComputeFitScale(cardTransform, referenceCardSize, maxScale);
            cardTransform.localScale = Vector3.one * s;
        }

        public static void SetAnchorPos(Transform tf, Vector2 pos, Vector2? size = null)
        {
            if (tf is not RectTransform rt) return;
            rt.anchoredPosition = pos;
            if (size.HasValue) rt.sizeDelta = size.Value;
        }

        public static void StretchRect(RectTransform rt, float left, float bottom, float right, float top)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void PinTopLeft(RectTransform rt, Vector2 pos)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
        }

        public static void PinTopRight(RectTransform rt, Vector2 pos)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = pos;
        }

        public static void PinBottomLeft(RectTransform rt, Vector2 pos)
        {
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = pos;
        }

        public static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            if (go == null) return null;
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        public static void DestroyObjectCompat(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying)
            {
                go.SetActive(false);
                go.transform.SetParent(null, false);
                Object.Destroy(go);
            }
            else
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
