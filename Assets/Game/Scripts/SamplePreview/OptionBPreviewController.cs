using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Interactive sandbox controller for the BallOptionBPreview scene.
/// Lets the user drag/throw the Option B sample ball, drop extra stacked balls,
/// trigger squish bounces, and adjust Option B parameters live without touching the main game.
/// </summary>
public class OptionBPreviewController : MonoBehaviour
{
    [Header("Sample Ball Prefab")]
    [SerializeField] private GameObject ballJellyPrefab;

    [Header("Container Layout")]
    [SerializeField] private float containerWidth = 5.6f;
    [SerializeField] private float containerHeight = 7.8f;
    [SerializeField] private float floorY = -3.8f;

    private readonly List<OptionBSampleBall> spawnedBalls = new List<OptionBSampleBall>();
    private readonly List<GameObject> dynamicExtras = new List<GameObject>();
    private Transform gazeTargetMarker;
    private Camera mainCamera;

    private OptionBSampleBall draggedBall;
    private Vector3 lastPointerWorld;

    // Live Option B UI knobs
    private float currentDamping = 0.62f;
    private float currentFaceSmooth = 0.055f;
    private float currentEyeIntensity = 0.22f;

    private TMP_Text dampingValueText;
    private TMP_Text faceSmoothValueText;
    private TMP_Text eyeIntensityValueText;

    private static readonly Color[] BallColors =
    {
        new Color(0.38f, 0.94f, 0.56f, 1f),
        new Color(0.35f, 0.84f, 1.00f, 1f),
        new Color(1.00f, 0.58f, 0.78f, 1f),
        new Color(1.00f, 0.80f, 0.34f, 1f),
        new Color(0.74f, 0.56f, 1.00f, 1f),
    };

    private static Sprite s_boxSprite;

    private void Awake()
    {
        mainCamera = Camera.main;
#if UNITY_EDITOR
        if (ballJellyPrefab == null)
        {
            ballJellyPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Game/Prefab/Slime ball Prefabs/Ball jelly.prefab");
        }
#endif
        BuildContainerWalls();
        CreatePointerGazeTarget();
        BuildPreviewUI();
    }

    private void Start()
    {
        // Upgrade any pre-placed Ball jelly prefab instances in the scene to Option B cleanly
        Ball[] sceneBalls = FindObjectsByType<Ball>(FindObjectsSortMode.None);
        for (int i = 0; i < sceneBalls.Length; i++)
        {
            Ball b = sceneBalls[i];
            if (b == null) continue;
            if (b.GetComponent<OptionBSampleBall>() == null)
            {
                b.gameObject.AddComponent<OptionBSampleBall>();
            }
        }

        // Pick up any sample ball pre-placed in the scene
        OptionBSampleBall[] existing = FindObjectsByType<OptionBSampleBall>(FindObjectsSortMode.None);
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i] != null && !spawnedBalls.Contains(existing[i]))
            {
                existing[i].ConfigureVisual(0.95f, BallColors[i % BallColors.Length]);
                existing[i].ApplyLiveTuning(currentDamping, currentFaceSmooth, currentEyeIntensity);
                spawnedBalls.Add(existing[i]);
            }
        }

        if (spawnedBalls.Count == 0)
        {
            SpawnExtraBall(new Vector3(0f, 1.8f, 0f), isSceneRootSample: true);
        }
    }

    private void Update()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        Vector3 pointerWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        pointerWorld.z = 0f;

        if (gazeTargetMarker != null)
        {
            gazeTargetMarker.position = pointerWorld;
            EyesControl.SetSharedTarget(gazeTargetMarker);
        }

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        if (Input.GetMouseButtonDown(0) && !overUI)
        {
            draggedBall = FindClosestBall(pointerWorld, maxDist: 1.45f);
            lastPointerWorld = pointerWorld;
        }

        if (draggedBall != null && Input.GetMouseButton(0))
        {
            Vector3 ballCenter = draggedBall.GetWorldCenter();
            Vector2 delta = pointerWorld - ballCenter;
            Vector2 pointerVel = (pointerWorld - lastPointerWorld) / Mathf.Max(0.008f, Time.deltaTime);

            if (draggedBall.CenterRigidbody != null)
            {
                Vector2 desiredVel = Vector2.ClampMagnitude(delta * 14f, 18f);
                draggedBall.CenterRigidbody.linearVelocity = Vector2.Lerp(
                    draggedBall.CenterRigidbody.linearVelocity,
                    desiredVel,
                    Time.deltaTime * 18f);
            }
            lastPointerWorld = pointerWorld;
            if (Input.GetMouseButtonUp(0))
            {
                draggedBall.ApplySquishImpulse(Vector2.ClampMagnitude(pointerVel * 0.15f, 6f));
                draggedBall = null;
            }
        }
        else if (Input.GetMouseButtonUp(0))
        {
            draggedBall = null;
        }
    }

    private OptionBSampleBall FindClosestBall(Vector3 worldPt, float maxDist)
    {
        OptionBSampleBall best = null;
        float bestSqr = maxDist * maxDist;
        for (int i = 0; i < spawnedBalls.Count; i++)
        {
            OptionBSampleBall b = spawnedBalls[i];
            if (b == null) continue;
            float d2 = (b.GetWorldCenter() - worldPt).sqrMagnitude;
            if (d2 < bestSqr)
            {
                bestSqr = d2;
                best = b;
            }
        }
        return best;
    }

    private void CreatePointerGazeTarget()
    {
        GameObject marker = new GameObject("PointerGazeTarget");
        marker.transform.SetParent(transform, false);
        gazeTargetMarker = marker.transform;
    }

    private void BuildContainerWalls()
    {
        Transform existing = transform.Find("PreviewContainer");
        if (existing != null) return;

        GameObject root = new GameObject("PreviewContainer");
        root.transform.SetParent(transform, false);

        float thickness = 0.45f;
        float halfW = containerWidth * 0.5f;
        float wallCenterY = floorY + containerHeight * 0.5f;
        Color wallCol = new Color(0.28f, 0.86f, 1.0f, 0.85f);

        CreateWall(root.transform, "Floor", new Vector2(containerWidth + thickness * 2f, thickness), new Vector3(0f, floorY - thickness * 0.5f, 0f), wallCol);
        CreateWall(root.transform, "LeftWall", new Vector2(thickness, containerHeight), new Vector3(-halfW - thickness * 0.5f, wallCenterY, 0f), wallCol);
        CreateWall(root.transform, "RightWall", new Vector2(thickness, containerHeight), new Vector3(halfW + thickness * 0.5f, wallCenterY, 0f), wallCol);
    }

    private static void CreateWall(Transform parent, string name, Vector2 size, Vector3 pos, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetBoxSprite();
        sr.color = color;
        sr.sortingOrder = 2;
    }

    private void SpawnExtraBall(Vector3 worldPos, bool isSceneRootSample = false)
    {
        if (ballJellyPrefab == null)
        {
            Debug.LogWarning("[OptionBPreviewController] Ball jelly prefab reference is missing!");
            return;
        }

        GameObject go = Instantiate(ballJellyPrefab, worldPos, Quaternion.identity);
        go.name = isSceneRootSample ? "SampleBall_OptionB" : $"SampleBall_OptionB_{spawnedBalls.Count}";

        OptionBSampleBall sample = go.GetComponent<OptionBSampleBall>();
        if (sample == null) sample = go.AddComponent<OptionBSampleBall>();

        int colorIdx = spawnedBalls.Count % BallColors.Length;
        float radius = isSceneRootSample ? 0.95f : Random.Range(0.68f, 0.96f);
        sample.ConfigureVisual(radius, BallColors[colorIdx]);
        sample.ApplyLiveTuning(currentDamping, currentFaceSmooth, currentEyeIntensity);

        spawnedBalls.Add(sample);
        if (!isSceneRootSample)
        {
            dynamicExtras.Add(go);
        }
    }

    private void BounceAllBalls()
    {
        for (int i = 0; i < spawnedBalls.Count; i++)
        {
            if (spawnedBalls[i] != null)
            {
                spawnedBalls[i].ApplySquishImpulse(new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(5.5f, 8.0f)));
            }
        }
    }

    private void ResetPreviewBalls()
    {
        for (int i = dynamicExtras.Count - 1; i >= 0; i--)
        {
            if (dynamicExtras[i] != null)
            {
                OptionBSampleBall sb = dynamicExtras[i].GetComponent<OptionBSampleBall>();
                spawnedBalls.Remove(sb);
                Destroy(dynamicExtras[i]);
            }
        }
        dynamicExtras.Clear();

        if (spawnedBalls.Count > 0 && spawnedBalls[0] != null)
        {
            Destroy(spawnedBalls[0].gameObject);
            spawnedBalls.Clear();
        }
        SpawnExtraBall(new Vector3(0f, 1.8f, 0f), isSceneRootSample: true);
    }

    private void ApplyTuningToAll()
    {
        for (int i = 0; i < spawnedBalls.Count; i++)
        {
            if (spawnedBalls[i] != null)
            {
                spawnedBalls[i].ApplyLiveTuning(currentDamping, currentFaceSmooth, currentEyeIntensity);
            }
        }
    }

    private void BuildPreviewUI()
    {
        GameObject canvasGo = new GameObject("PreviewCanvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // Top Title Card
        RectTransform header = CreatePanel(canvasGo.transform, "HeaderCard", new Vector2(0f, 865f), new Vector2(960f, 130f), new Color(0.10f, 0.12f, 0.22f, 0.90f));
        CreateLabel(header, "Title", "OPTION B SAMPLE BALL PREVIEW", 34f, new Color(0.45f, 0.95f, 1f), new Vector2(0f, 26f), new Vector2(900f, 44f), TextAlignmentOptions.Center);
        CreateLabel(header, "Subtitle", "Damped Springs + Smoothed Face Anchor + Calm Eyes  •  Drag / Toss Balls!", 22f, new Color(0.88f, 0.92f, 1f), new Vector2(0f, -22f), new Vector2(900f, 36f), TextAlignmentOptions.Center);

        // Action Buttons Row at Bottom
        CreateButton(canvasGo.transform, "BtnDrop", "DROP BALL", new Vector2(-310f, -850f), new Vector2(280f, 92f), new Color(0.18f, 0.68f, 0.42f, 1f),
            () => SpawnExtraBall(new Vector3(Random.Range(-1.4f, 1.4f), 3.3f, 0f)));
        CreateButton(canvasGo.transform, "BtnBounce", "BOUNCE!", new Vector2(0f, -850f), new Vector2(280f, 92f), new Color(0.24f, 0.56f, 0.92f, 1f),
            BounceAllBalls);
        CreateButton(canvasGo.transform, "BtnReset", "RESET", new Vector2(310f, -850f), new Vector2(280f, 92f), new Color(0.76f, 0.28f, 0.36f, 1f),
            ResetPreviewBalls);

        // Compact Live Tuning Strip
        RectTransform tunePanel = CreatePanel(canvasGo.transform, "TuningStrip", new Vector2(0f, 715f), new Vector2(960f, 128f), new Color(0.08f, 0.10f, 0.19f, 0.85f));
        CreateSliderControl(tunePanel, "Spring Damping", new Vector2(-305f, 0f), 0.20f, 0.90f, currentDamping, out dampingValueText, v =>
        {
            currentDamping = v;
            if (dampingValueText != null) dampingValueText.text = $"Damping: {v:F2}";
            ApplyTuningToAll();
        });
        CreateSliderControl(tunePanel, "Face Smooth", new Vector2(0f, 0f), 0.00f, 0.14f, currentFaceSmooth, out faceSmoothValueText, v =>
        {
            currentFaceSmooth = v;
            if (faceSmoothValueText != null) faceSmoothValueText.text = $"Face Smooth: {v:F3}";
            ApplyTuningToAll();
        });
        CreateSliderControl(tunePanel, "Eye Intensity", new Vector2(305f, 0f), 0.05f, 0.85f, currentEyeIntensity, out eyeIntensityValueText, v =>
        {
            currentEyeIntensity = v;
            if (eyeIntensityValueText != null) eyeIntensityValueText.text = $"Eye Range: {v:F2}";
            ApplyTuningToAll();
        });

        dampingValueText.text = $"Damping: {currentDamping:F2}";
        faceSmoothValueText.text = $"Face Smooth: {currentFaceSmooth:F3}";
        eyeIntensityValueText.text = $"Eye Range: {currentEyeIntensity:F2}";
    }

    private static RectTransform CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size, Color bgCol)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.sprite = BallMergeUITheme.GetRoundedRectSprite();
        img.type = Image.Type.Sliced;
        img.color = bgCol;
        img.raycastTarget = false;
        return rt;
    }

    private static TMP_Text CreateLabel(Transform parent, string name, string text, float fontSize, Color col, Vector2 pos, Vector2 size, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(tmp);
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = col;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgCol, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.sprite = BallMergeUITheme.GetRoundedRectSprite();
        img.type = Image.Type.Sliced;
        img.color = bgCol;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        CreateLabel(go.transform, "Label", label, 28f, Color.white, Vector2.zero, size - new Vector2(20f, 12f), TextAlignmentOptions.Center);
    }

    private static void CreateSliderControl(
        Transform parent,
        string label,
        Vector2 pos,
        float min,
        float max,
        float initial,
        out TMP_Text valueLabel,
        UnityEngine.Events.UnityAction<float> onValueChanged)
    {
        GameObject holder = new GameObject($"Control_{label}");
        holder.transform.SetParent(parent, false);
        RectTransform hrt = holder.AddComponent<RectTransform>();
        hrt.anchoredPosition = pos;
        hrt.sizeDelta = new Vector2(280f, 100f);

        valueLabel = CreateLabel(hrt, "Value", label, 21f, Color.white, new Vector2(0f, 24f), new Vector2(270f, 30f), TextAlignmentOptions.Center);

        GameObject sliderGo = new GameObject("Slider");
        sliderGo.transform.SetParent(hrt, false);
        RectTransform srt = sliderGo.AddComponent<RectTransform>();
        srt.anchoredPosition = new Vector2(0f, -18f);
        srt.sizeDelta = new Vector2(240f, 34f);

        // Background track
        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(sliderGo.transform, false);
        RectTransform bgrt = bg.AddComponent<RectTransform>();
        bgrt.anchorMin = new Vector2(0f, 0.35f);
        bgrt.anchorMax = new Vector2(1f, 0.65f);
        bgrt.offsetMin = Vector2.zero;
        bgrt.offsetMax = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.18f, 0.22f, 0.34f, 1f);

        // Fill area
        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(sliderGo.transform, false);
        RectTransform fart = fillArea.AddComponent<RectTransform>();
        fart.anchorMin = new Vector2(0f, 0.35f);
        fart.anchorMax = new Vector2(1f, 0.65f);
        fart.offsetMin = Vector2.zero;
        fart.offsetMax = Vector2.zero;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform frt = fill.AddComponent<RectTransform>();
        frt.sizeDelta = Vector2.zero;
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = new Color(0.35f, 0.88f, 1f, 1f);

        // Handle
        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(sliderGo.transform, false);
        RectTransform hart = handleArea.AddComponent<RectTransform>();
        hart.anchorMin = Vector2.zero;
        hart.anchorMax = Vector2.one;
        hart.offsetMin = new Vector2(12f, 0f);
        hart.offsetMax = new Vector2(-12f, 0f);

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform hdrt = handle.AddComponent<RectTransform>();
        hdrt.sizeDelta = new Vector2(28f, 28f);
        Image handleImg = handle.AddComponent<Image>();
        handleImg.sprite = BallMergeUITheme.GetCircleSprite();
        handleImg.color = Color.white;

        Slider slider = sliderGo.AddComponent<Slider>();
        slider.fillRect = frt;
        slider.handleRect = hdrt;
        slider.targetGraphic = handleImg;
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = initial;
        slider.onValueChanged.AddListener(onValueChanged);
    }

    private static Sprite GetBoxSprite()
    {
        if (s_boxSprite != null) return s_boxSprite;
        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        s_boxSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return s_boxSprite;
    }
}
