using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Modular UI component attached to MilestoneGift.prefab.
    /// </summary>
    public class GeometryMazeMilestoneGiftItem : MonoBehaviour
    {
        public RectTransform rootRect;
        public Image bgImage;
        public Image innerImage;
        public TMP_Text labelText;
        public Button button;

        public void ApplyVisualState(
            bool claimed,
            bool ready,
            int rewardShields,
            Color readyColor,
            Color lockedColor,
            Color claimedColor,
            Color activeTextColor,
            Color claimedTextColor,
            ref bool wasReady)
        {
            if (rootRect != null && rootRect.sizeDelta.x < 114f)
            {
                rootRect.sizeDelta = new Vector2(118f, 118f);
            }
            if (bgImage != null)
            {
                bgImage.color = claimed ? claimedColor : (ready ? readyColor : lockedColor);
            }
            if (labelText != null)
            {
                string shieldSuffix = rewardShields > 1 ? $"+{rewardShields} SHLD" : "+1 SHLD";
                labelText.text = claimed ? "OPENED" : (ready ? $"CLAIM!\n{shieldSuffix}" : $"GIFT\n{shieldSuffix}");
                labelText.color = claimed ? claimedTextColor : activeTextColor;
                if (labelText.fontSize < 20f) labelText.fontSize = 21f;
            }

            if (ready != wasReady)
            {
                wasReady = ready;
                if (Application.isPlaying)
                {
                    transform.DOKill();
                    if (ready)
                    {
                        transform.DOScale(1.10f, 0.55f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject);
                    }
                    else
                    {
                        transform.localScale = Vector3.one;
                    }
                }
                else
                {
                    transform.localScale = Vector3.one;
                }
            }
        }

        public static GeometryMazeMilestoneGiftItem CreateDefaultObject(
            Transform parent,
            Sprite circleSprite,
            TMP_FontAsset font)
        {
            GameObject giftObj = GeometryMazeUIKit.CreateCard(parent, "MilestoneGift", Vector2.zero, new Vector2(118f, 118f), circleSprite, GeometryMazeUIKit.GoldStar, raycastTarget: true);
            RectTransform rt = giftObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(118f, 118f);

            Image inner = GeometryMazeUIKit.CreateImage(giftObj.transform, "Inner", Vector2.zero, Vector2.zero, circleSprite, GeometryMazeUIKit.PaperIvory, true, raycastTarget: false);
            inner.rectTransform.anchorMin = new Vector2(0.073f, 0.073f);
            inner.rectTransform.anchorMax = new Vector2(0.927f, 0.927f);
            inner.rectTransform.offsetMin = Vector2.zero;
            inner.rectTransform.offsetMax = Vector2.zero;

            TMP_Text lbl = GeometryMazeUIKit.CreateText(giftObj.transform, "GiftTxt", "GIFT\n+1 SHLD", Vector2.zero, Vector2.zero, 21f, GeometryMazeUIKit.CoralSpin, TextAlignmentOptions.Center, font);
            lbl.rectTransform.anchorMin = new Vector2(0.06f, 0.1f);
            lbl.rectTransform.anchorMax = new Vector2(0.94f, 0.9f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            Button btn = giftObj.AddComponent<Button>();
            btn.targetGraphic = giftObj.GetComponent<Image>();

            GeometryMazeMilestoneGiftItem item = giftObj.AddComponent<GeometryMazeMilestoneGiftItem>();
            item.rootRect = rt;
            item.bgImage = giftObj.GetComponent<Image>();
            item.innerImage = inner;
            item.labelText = lbl;
            item.button = btn;
            return item;
        }
    }
}
