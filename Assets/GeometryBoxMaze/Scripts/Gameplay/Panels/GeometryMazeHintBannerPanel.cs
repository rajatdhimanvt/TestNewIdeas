using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the non-blocking contextual mechanic callout banner (`MechanicHintBanner`)
    /// with its own Inspector references.
    /// </summary>
    public class GeometryMazeHintBannerPanel : MonoBehaviour
    {
        [Header("Hint Banner Refs")]
        [SerializeField] private CanvasGroup bannerCanvasGroup;
        [SerializeField] private Image accentDot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button dismissBtn;

        private Coroutine autoHideCoroutine;
        private Func<bool> pauseTickerCondition;

        public void BuildInTarget(TMP_FontAsset sharedFont, GeometryMazeTutorial.TutorialSprites iconSprites)
        {
            var sprites = GeometryMazeTutorial.EnsureFallbacks(iconSprites);
            TMP_FontAsset font = sharedFont != null ? sharedFont : TMP_Settings.defaultFontAsset;

            ClearRuntimeRefs();
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GeometryMazeUIKit.DestroyObjectCompat(transform.GetChild(i).gameObject);
            }

            RectTransform rt = GeometryMazeUIKit.GetOrAddComponent<RectTransform>(gameObject);
            rt.anchoredPosition = new Vector2(0f, -248f);
            rt.sizeDelta = new Vector2(930f, 114f);

            Image bg = GeometryMazeUIKit.GetOrAddComponent<Image>(gameObject);
            bg.sprite = sprites.pill9Slice;
            GeometryMazeUIKit.ConfigureSlicedImage(bg, sprites.pill9Slice, new Vector2(930f, 114f));
            bg.color = GeometryMazeUIKit.FloatHudDark;
            bg.raycastTarget = true;

            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: true);
            bannerCanvasGroup = GeometryMazeUIKit.GetOrAddComponent<CanvasGroup>(gameObject);

            accentDot = GeometryMazeUIKit.CreateImage(transform, "AccentDot", new Vector2(-412f, 0f), new Vector2(32f, 32f), sprites.circleSoft, GeometryMazeUIKit.GoldStar, true, false);
            titleText = GeometryMazeUIKit.CreateText(transform, "HintTitle", "NEW GADGET", new Vector2(-42f, 24f), new Vector2(680f, 38f), 25f, GeometryMazeUIKit.GoldStar, TextAlignmentOptions.Left, font);
            bodyText = GeometryMazeUIKit.CreateText(transform, "HintBody", "Tip text goes here.", new Vector2(-42f, -20f), new Vector2(680f, 46f), 22f, Color.white, TextAlignmentOptions.Left, font);
            dismissBtn = GeometryMazeUIKit.CreateButton(transform, "DismissBtn", "GOT IT", new Vector2(374f, 0f), new Vector2(148f, 64f), sprites.pill9Slice, GeometryMazeUIKit.EmeraldPlay, Color.white, 23f, font, out _);

            PositionBanner();
            gameObject.SetActive(false);
        }

        public void Initialize(
            TMP_FontAsset sharedFont,
            GeometryMazeTutorial.TutorialSprites iconSprites,
            Func<bool> pauseTicker = null)
        {
            pauseTickerCondition = pauseTicker;

            bool needsUpgrade = transform.Find("HintTitle") == null
                                || (transform is RectTransform existingRt && existingRt.sizeDelta.x < 910f);
            if (needsUpgrade)
            {
                BuildInTarget(sharedFont, iconSprites);
            }
            else
            {
                CacheMissingRefsFromHierarchy();
            }

            if (dismissBtn != null)
            {
                dismissBtn.onClick.RemoveAllListeners();
                dismissBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); Dismiss(); });
            }

            PositionBanner();
            gameObject.SetActive(false);
        }

        public void ShowHint(
            string title,
            string body,
            Color accent,
            float autoHideSeconds,
            Func<bool> pauseTicker = null)
        {
            if (pauseTicker != null) pauseTickerCondition = pauseTicker;
            CacheMissingRefsFromHierarchy();

            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (accentDot != null) accentDot.color = accent;

            PositionBanner();

            gameObject.SetActive(true);
            transform.SetAsLastSibling();

            if (bannerCanvasGroup != null)
            {
                bannerCanvasGroup.alpha = 0f;
                bannerCanvasGroup.DOKill();
                bannerCanvasGroup.DOFade(1f, 0.24f).SetUpdate(true);
            }

            if (autoHideCoroutine != null) StopCoroutine(autoHideCoroutine);
            if (gameObject.activeInHierarchy)
            {
                autoHideCoroutine = StartCoroutine(AutoDismissRoutine(autoHideSeconds));
            }
        }

        public void PositionBanner()
        {
            if (transform is not RectTransform rt) return;
            GeometryMazeUIKit.GetRootCanvasSize(transform, out Vector2 canvasSize);
            GeometryMazeUIKit.GetSafeAreaInsets(transform, out float leftInset, out _, out float rightInset, out float topInset);

            float usableW = Mathf.Max(360f, canvasSize.x - leftInset - rightInset - 28f);
            float fitScale = Mathf.Clamp(usableW / 930f, 0.45f, 1f);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one * fitScale;
            rt.anchoredPosition = new Vector2(0f, -248f * fitScale - topInset);
        }

        public void Dismiss()
        {
            if (autoHideCoroutine != null)
            {
                StopCoroutine(autoHideCoroutine);
                autoHideCoroutine = null;
            }
            if (!gameObject.activeSelf) return;

            if (bannerCanvasGroup != null && Application.isPlaying)
            {
                bannerCanvasGroup.DOKill();
                bannerCanvasGroup.DOFade(0f, 0.22f).SetUpdate(true).OnComplete(() =>
                {
                    gameObject.SetActive(false);
                });
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        public void HideImmediate()
        {
            if (autoHideCoroutine != null)
            {
                StopCoroutine(autoHideCoroutine);
                autoHideCoroutine = null;
            }
            if (bannerCanvasGroup != null) bannerCanvasGroup.DOKill();
            gameObject.SetActive(false);
        }

        private void ClearRuntimeRefs()
        {
            bannerCanvasGroup = null;
            accentDot = null;
            titleText = null;
            bodyText = null;
            dismissBtn = null;
        }

        private void CacheMissingRefsFromHierarchy()
        {
            if (bannerCanvasGroup == null) bannerCanvasGroup = GetComponent<CanvasGroup>();
            if (accentDot == null) accentDot = transform.Find("AccentDot")?.GetComponent<Image>();
            if (titleText == null) titleText = transform.Find("HintTitle")?.GetComponent<TMP_Text>();
            if (bodyText == null) bodyText = transform.Find("HintBody")?.GetComponent<TMP_Text>();
            if (dismissBtn == null) dismissBtn = transform.Find("DismissBtn")?.GetComponent<Button>();
        }

        private IEnumerator AutoDismissRoutine(float duration)
        {
            float remaining = Mathf.Max(1.5f, duration);
            while (remaining > 0f)
            {
                bool paused = Time.timeScale <= 0.05f || (pauseTickerCondition != null && pauseTickerCondition.Invoke());
                if (!paused)
                {
                    remaining -= Time.deltaTime;
                }
                yield return null;
            }
            Dismiss();
        }
    }
}
