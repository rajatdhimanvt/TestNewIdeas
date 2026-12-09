using System.Collections;
using TMPro;
using UnityEngine;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Controls the floating GlobalToastPill banner with its own Inspector references.
    /// </summary>
    public class GeometryMazeToastPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform pillRect;
        [SerializeField] private TMP_Text toastText;

        private Coroutine toastRoutine;

        public TMP_Text ToastText => toastText;

        public void CacheMissingRefsFromHierarchy()
        {
            if (pillRect == null) pillRect = GetComponent<RectTransform>();
            if (toastText == null)
            {
                Transform txtTf = transform.Find("Text");
                toastText = txtTf != null ? txtTf.GetComponent<TMP_Text>() : GetComponentInChildren<TMP_Text>(true);
            }
        }

        public void RestyleAndBind(TMP_FontAsset sharedFont, bool preserveExistingLayout = false)
        {
            CacheMissingRefsFromHierarchy();
            bool applyStyling = (!Application.isPlaying && !preserveExistingLayout) || pillRect == null || (toastText != null && toastText.font == null);
            if (applyStyling)
            {
                if (pillRect != null) pillRect.sizeDelta = new Vector2(780f, 74f);
                if (toastText != null)
                {
                    if (sharedFont != null && (toastText.font == null || toastText.font == TMP_Settings.defaultFontAsset))
                    {
                        toastText.font = sharedFont;
                    }
                    toastText.fontSize = 28f;
                    toastText.rectTransform.sizeDelta = new Vector2(740f, 62f);
                }
            }
            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: false, overrideSorting: true, sortingOrder: 55);
            ApplySafeArea();
        }

        public void ApplySafeArea()
        {
            CacheMissingRefsFromHierarchy();
            if (pillRect == null) return;
            GeometryMazeUIKit.GetSafeAreaInsets(transform, out _, out _, out _, out float topInset);
            pillRect.anchorMin = new Vector2(0.5f, 1f);
            pillRect.anchorMax = new Vector2(0.5f, 1f);
            pillRect.pivot = new Vector2(0.5f, 0.5f);
            pillRect.anchoredPosition = new Vector2(0f, -248f - topInset);
        }

        public void ShowMessage(string message)
        {
            CacheMissingRefsFromHierarchy();
            if (toastText == null || string.IsNullOrEmpty(message)) return;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        public void HideImmediate()
        {
            if (toastRoutine != null)
            {
                StopCoroutine(toastRoutine);
                toastRoutine = null;
            }
            gameObject.SetActive(false);
        }

        private IEnumerator ToastRoutine(string message)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            toastText.text = message;
            GeometryMazeUIKit.PopOpenCard(pillRect != null ? pillRect : transform);
            yield return new WaitForSecondsRealtime(1.55f);
            gameObject.SetActive(false);
            toastRoutine = null;
        }
    }
}
