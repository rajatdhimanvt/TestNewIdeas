using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Ultra-lightweight top FPS meter isolated in its own Canvas so 2 Hz updates
    /// allocate zero heap memory and never trigger rebuilds on surrounding UI panels.
    /// </summary>
    public class GeometryMazeFpsCounter : MonoBehaviour
    {
        private const int MAX_CACHED_FPS = 240;
        private static string[] fpsLabelCache;

        [SerializeField] private RectTransform badgeRect;
        [SerializeField] private Image dotImage;
        [SerializeField] private TMP_Text fpsText;

        private int frameCount;
        private float accumTime;
        private float refreshInterval = 0.25f;
        private int lastDisplayedFps = -1;
        private int lastColorBucket = -1;
        private bool currentOnLevelMap = true;
        private float lastAppliedTopInset = -1f;

        public static GeometryMazeFpsCounter BindOrCreate(Transform canvasRoot, Sprite pillSprite, Sprite circleSprite, TMP_FontAsset font)
        {
            EnsureLabelCache();
            if (canvasRoot != null)
            {
                GeometryMazeFpsCounter existing = canvasRoot.GetComponentInChildren<GeometryMazeFpsCounter>(true);
                if (existing != null) return existing;
            }
            return Create(canvasRoot, pillSprite, circleSprite, font);
        }

        public static GeometryMazeFpsCounter Create(Transform canvasRoot, Sprite pillSprite, Sprite circleSprite, TMP_FontAsset font)
        {
            EnsureLabelCache();

            Transform old = canvasRoot != null ? canvasRoot.Find("TopFpsCounterCanvas") : null;
            if (old != null)
            {
                if (Application.isPlaying)
                {
                    old.gameObject.SetActive(false);
                    old.SetParent(null, false);
                    Destroy(old.gameObject);
                }
                else
                {
                    DestroyImmediate(old.gameObject);
                }
            }

            GameObject root = new GameObject("TopFpsCounterCanvas");
            root.transform.SetParent(canvasRoot, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-28f, -68f);
            rt.sizeDelta = new Vector2(128f, 42f);

            Canvas subCanvas = root.AddComponent<Canvas>();
            subCanvas.overrideSorting = true;
            subCanvas.sortingOrder = 60;

            Image bg = root.AddComponent<Image>();
            bg.sprite = pillSprite != null ? pillSprite : GeometryMazeRuntimeSprites.GetPillSprite();
            GeometryMazeUIKit.ConfigureSlicedImage(bg, bg.sprite, rt.sizeDelta);
            bg.color = new Color(0.10f, 0.15f, 0.24f, 0.86f);
            bg.raycastTarget = false;

            Image dot = GeometryMazeUIKit.CreateImage(root.transform, "Dot", new Vector2(-42f, 0f), new Vector2(14f, 14f), circleSprite, GeometryMazeUIKit.EmeraldPlay, true, raycastTarget: false);
            TMP_Text label = GeometryMazeUIKit.CreateText(root.transform, "FpsText", "60 FPS", new Vector2(12f, 0f), new Vector2(96f, 34f), 21f, Color.white, TextAlignmentOptions.Center, font);
            label.raycastTarget = false;

            GeometryMazeFpsCounter counter = root.AddComponent<GeometryMazeFpsCounter>();
            counter.badgeRect = rt;
            counter.dotImage = dot;
            counter.fpsText = label;
            return counter;
        }

        public void SetHeaderPlacement(bool onLevelMap)
        {
            currentOnLevelMap = onLevelMap;
            if (badgeRect == null) return;
            GeometryMazeUIKit.GetSafeAreaTopBottomInsets(badgeRect, out float topInset, out _);
            lastAppliedTopInset = topInset;
            Vector2 targetSize = onLevelMap ? new Vector2(128f, 42f) : new Vector2(104f, 30f);
            badgeRect.anchoredPosition = onLevelMap ? new Vector2(-34f, -58f - topInset) : new Vector2(0f, -16f - topInset);
            badgeRect.sizeDelta = targetSize;
            if (fpsText != null) fpsText.fontSize = onLevelMap ? 21f : 17f;
            Image bg = badgeRect.GetComponent<Image>();
            if (bg != null)
            {
                GeometryMazeUIKit.ConfigureSlicedImage(bg, bg.sprite, targetSize);
                bg.color = onLevelMap ? new Color(0.10f, 0.15f, 0.24f, 0.86f) : new Color(0.10f, 0.15f, 0.24f, 0.62f);
            }
        }

        private void Awake()
        {
            EnsureLabelCache();
        }

        private void Update()
        {
            frameCount++;
            accumTime += Time.unscaledDeltaTime;

            if (accumTime < refreshInterval) return;

            if (badgeRect != null)
            {
                GeometryMazeUIKit.GetSafeAreaTopBottomInsets(badgeRect, out float topInset, out _);
                if (Mathf.Abs(topInset - lastAppliedTopInset) > 0.5f)
                {
                    SetHeaderPlacement(currentOnLevelMap);
                }
            }

            if (fpsLabelCache == null) EnsureLabelCache();
            int fps = Mathf.Clamp(Mathf.RoundToInt(frameCount / Mathf.Max(0.0001f, accumTime)), 0, MAX_CACHED_FPS);
            frameCount = 0;
            accumTime = 0f;
            refreshInterval = 0.5f;

            if (fps != lastDisplayedFps && fpsText != null)
            {
                lastDisplayedFps = fps;
                fpsText.text = fpsLabelCache[fps];
            }

            int bucket = fps >= 50 ? 2 : (fps >= 35 ? 1 : 0);
            if (bucket != lastColorBucket)
            {
                lastColorBucket = bucket;
                Color accent = bucket == 2
                    ? GeometryMazeUIKit.EmeraldPlay
                    : (bucket == 1 ? GeometryMazeUIKit.GoldStar : GeometryMazeUIKit.CoralSpin);

                if (dotImage != null) dotImage.color = accent;
                if (fpsText != null) fpsText.color = bucket == 2 ? Color.white : accent;
            }
        }

        private static void EnsureLabelCache()
        {
            if (fpsLabelCache != null) return;
            fpsLabelCache = new string[MAX_CACHED_FPS + 1];
            for (int i = 0; i <= MAX_CACHED_FPS; i++)
            {
                fpsLabelCache[i] = string.Concat(i.ToString(), " FPS");
            }
        }
    }
}
