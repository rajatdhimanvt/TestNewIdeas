using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Modular UI component attached to ChapterDivider.prefab.
    /// Receives title, accent color, font size, border & pill dimensions from GeometryMazeChapterData + GeometryMazeMapConfig.
    /// </summary>
    public class GeometryMazeChapterDividerItem : MonoBehaviour
    {
        [Header("Chapter Divider Refs")]
        public RectTransform rootRect;
        public RectTransform shadowRect;
        public Image shadowImage;
        public RectTransform cardRect;
        public Image cardImage;
        public RectTransform fillRect;
        public Image fillImage;
        public RectTransform labelRect;
        public TMP_Text labelText;

        public void Configure(
            string title,
            Color accentColor,
            Color borderColor,
            Color shadowColor,
            Color textColor,
            float fontSize,
            Vector2 bannerSize,
            float borderThickness,
            Vector2 shadowOffset,
            float bannerScale = 1f)
        {
            if (rootRect == null) rootRect = GetComponent<RectTransform>();
            if (rootRect != null)
            {
                if ((rootRect.sizeDelta - bannerSize).sqrMagnitude > 0.01f)
                {
                    rootRect.sizeDelta = bannerSize;
                }
                Vector3 targetScale = Vector3.one * Mathf.Max(0.2f, bannerScale);
                if ((rootRect.localScale - targetScale).sqrMagnitude > 0.0001f)
                {
                    rootRect.localScale = targetScale;
                }
            }

            if (shadowRect != null)
            {
                if (shadowRect.anchorMin == Vector2.zero && shadowRect.anchorMax == Vector2.one)
                {
                    shadowRect.offsetMin = shadowOffset;
                    shadowRect.offsetMax = shadowOffset;
                }
                else
                {
                    if ((shadowRect.sizeDelta - bannerSize).sqrMagnitude > 0.01f) shadowRect.sizeDelta = bannerSize;
                    if ((shadowRect.anchoredPosition - shadowOffset).sqrMagnitude > 0.01f) shadowRect.anchoredPosition = shadowOffset;
                }
            }
            if (shadowImage != null)
            {
                shadowImage.color = shadowColor;
                GeometryMazeUIKit.ConfigureSlicedImage(shadowImage, shadowImage.sprite, bannerSize);
            }

            if (cardRect != null)
            {
                if (cardRect.anchorMin == Vector2.zero && cardRect.anchorMax == Vector2.one)
                {
                    cardRect.offsetMin = Vector2.zero;
                    cardRect.offsetMax = Vector2.zero;
                }
                else if ((cardRect.sizeDelta - bannerSize).sqrMagnitude > 0.01f)
                {
                    cardRect.sizeDelta = bannerSize;
                }
            }
            if (cardImage != null)
            {
                cardImage.color = borderColor;
                GeometryMazeUIKit.ConfigureSlicedImage(cardImage, cardImage.sprite, bannerSize);
            }

            float inset = Mathf.Max(0f, borderThickness);
            Vector2 targetFillSize = new Vector2(Mathf.Max(24f, bannerSize.x - inset * 2f), Mathf.Max(16f, bannerSize.y - inset * 2f));
            if (fillRect != null)
            {
                if (fillRect.anchorMin == Vector2.zero && fillRect.anchorMax == Vector2.one)
                {
                    fillRect.offsetMin = new Vector2(inset, inset);
                    fillRect.offsetMax = new Vector2(-inset, -inset);
                }
                else if ((fillRect.sizeDelta - targetFillSize).sqrMagnitude > 0.01f)
                {
                    fillRect.sizeDelta = targetFillSize;
                }
            }
            if (fillImage != null)
            {
                fillImage.color = accentColor;
                GeometryMazeUIKit.ConfigureSlicedImage(fillImage, fillImage.sprite, targetFillSize);
            }

            if (labelText != null)
            {
                labelText.text = title;
                labelText.fontSize = Mathf.Max(12f, fontSize);
                labelText.enableAutoSizing = true;
                labelText.fontSizeMin = 15f;
                labelText.fontSizeMax = Mathf.Max(15f, fontSize);
                labelText.color = textColor;
                labelText.textWrappingMode = TextWrappingModes.NoWrap;
                labelText.overflowMode = TextOverflowModes.Ellipsis;
            }
            if (labelRect != null && labelRect.anchorMin == new Vector2(0.5f, 0.5f) && labelRect.anchorMax == new Vector2(0.5f, 0.5f))
            {
                labelRect.sizeDelta = new Vector2(Mathf.Max(20f, bannerSize.x - 32f), Mathf.Max(16f, bannerSize.y - 12f));
            }
        }

        public static GeometryMazeChapterDividerItem CreateDefaultObject(
            Transform parent,
            Sprite pillSprite,
            TMP_FontAsset font)
        {
            GameObject root = new GameObject("ChapterDivider");
            if (parent != null) root.transform.SetParent(parent, false);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 1f);
            rootRt.anchorMax = new Vector2(0.5f, 1f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(510f, 58f);

            GameObject shadow = GeometryMazeUIKit.CreateCard(root.transform, "Shadow", new Vector2(0f, -4f), new Vector2(510f, 58f), pillSprite, new Color(0f, 0f, 0f, 0.16f), raycastTarget: false);
            RectTransform sRt = shadow.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(0f, -4f);
            sRt.offsetMax = new Vector2(0f, -4f);

            GameObject card = GeometryMazeUIKit.CreateCard(root.transform, "BannerCard", Vector2.zero, new Vector2(510f, 58f), pillSprite, GeometryMazeUIKit.PaperIvory, raycastTarget: false);
            RectTransform cRt = card.GetComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            GameObject fill = GeometryMazeUIKit.CreateCard(card.transform, "Fill", Vector2.zero, new Vector2(502f, 50f), pillSprite, GeometryMazeUIKit.SkyAccent, raycastTarget: false);
            RectTransform fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(4f, 4f);
            fRt.offsetMax = new Vector2(-4f, -4f);

            TMP_Text lbl = GeometryMazeUIKit.CreateText(fill.transform, "Lbl", "CH. I  •  CHAPTER", Vector2.zero, Vector2.zero, 25f, Color.white, TextAlignmentOptions.Center, font);
            RectTransform lRt = lbl.rectTransform;
            lRt.anchorMin = new Vector2(0.03f, 0.08f);
            lRt.anchorMax = new Vector2(0.97f, 0.92f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;

            GeometryMazeChapterDividerItem item = root.AddComponent<GeometryMazeChapterDividerItem>();
            item.rootRect = rootRt;
            item.shadowRect = sRt;
            item.shadowImage = shadow.GetComponent<Image>();
            item.cardRect = cRt;
            item.cardImage = card.GetComponent<Image>();
            item.fillRect = fRt;
            item.fillImage = fill.GetComponent<Image>();
            item.labelRect = lRt;
            item.labelText = lbl;
            return item;
        }
    }
}
