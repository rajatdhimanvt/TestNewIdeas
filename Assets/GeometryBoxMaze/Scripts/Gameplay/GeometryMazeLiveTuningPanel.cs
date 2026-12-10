using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Builds and controls an interactive in-game Live Ball & Tilt Physics Tuning Drawer
    /// inside GameplayHUDPanel so players can adjust acceleration, drag, bounce, mass, speed,
    /// ball size, tilt angle, dead-zone, smoothing, and start curve in real time during play.
    /// </summary>
    public class GeometryMazeLiveTuningPanel : MonoBehaviour
    {
        private sealed class TuningSliderRow
        {
            public Slider Slider;
            public TMP_Text ValueText;
            public Func<float> Getter;
            public Action<float> Setter;
            public Func<float, string> Formatter;
            public float Step;
        }

        private sealed class TuningSpec
        {
            public string Title;
            public float MinVal;
            public float MaxVal;
            public float Step;
            public Func<float> Getter;
            public Action<float> Setter;
            public Func<float, string> Formatter;
        }

        private readonly List<TuningSliderRow> rows = new List<TuningSliderRow>();
        [SerializeField] private GameObject drawerRoot;
        [SerializeField] private Button toggleHudButton;
        [SerializeField] private TMP_Text toggleHudButtonLabel;
        [NonSerialized] private bool initialized;
        private bool isOpen;
        private bool isSyncingWidgets;

        public bool IsOpen => isOpen;

        public void InitializeAndAttach(
            GameObject gameplayHudPanel,
            Sprite cardSprite,
            Sprite buttonSprite,
            Sprite circleSprite,
            TMP_FontAsset font)
        {
            if (gameplayHudPanel == null) return;
            if (Application.isPlaying && initialized) return;
            if (Application.isPlaying) initialized = true;

            GeometryMazeRuntimeTuning.EnsureLoaded();
            if (Application.isPlaying)
            {
                GeometryMazeRuntimeTuning.OnTuningChanged -= RefreshAllRows;
                GeometryMazeRuntimeTuning.OnTuningChanged += RefreshAllRows;
            }

            AttachHudTuneButton(gameplayHudPanel.transform, buttonSprite, font);

            bool onDrawerObject = gameObject != gameplayHudPanel && gameObject.name == "BallTuningDrawer";
            Transform existingDrawer = onDrawerObject ? transform : gameplayHudPanel.transform.Find("BallTuningDrawer");
            Transform contentCheck = existingDrawer != null ? existingDrawer.Find("ScrollViewport/TuningRowsContent") : null;
            bool isLargeDrawer = contentCheck != null
                                 && contentCheck.childCount > 0
                                 && contentCheck.GetChild(0) is RectTransform firstRowRt
                                 && firstRowRt.sizeDelta.y >= 74f;
            if (existingDrawer != null && isLargeDrawer && Application.isPlaying)
            {
                BindExistingDrawerUi(existingDrawer.gameObject);
            }
            else
            {
                if (onDrawerObject)
                {
                    for (int i = transform.childCount - 1; i >= 0; i--)
                    {
                        Transform child = transform.GetChild(i);
                        if (Application.isPlaying) Destroy(child.gameObject);
                        else DestroyImmediate(child.gameObject);
                    }
                    BuildDrawerUiInTarget(gameObject, cardSprite, buttonSprite, circleSprite, font);
                }
                else
                {
                    if (existingDrawer != null)
                    {
                        if (Application.isPlaying)
                        {
                            existingDrawer.gameObject.SetActive(false);
                            existingDrawer.SetParent(null, false);
                            Destroy(existingDrawer.gameObject);
                        }
                        else
                        {
                            DestroyImmediate(existingDrawer.gameObject);
                        }
                    }
                    GameObject drawerGo = new GameObject("BallTuningDrawer", typeof(RectTransform));
                    drawerGo.transform.SetParent(gameplayHudPanel.transform, false);
                    BuildDrawerUiInTarget(drawerGo, cardSprite, buttonSprite, circleSprite, font);
                }
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            GeometryMazeRuntimeTuning.OnTuningChanged -= RefreshAllRows;
        }

        public void SetOpen(bool open)
        {
            isOpen = open;
            if (drawerRoot != null)
            {
                drawerRoot.SetActive(open);
            }
            if (toggleHudButtonLabel != null)
            {
                toggleHudButtonLabel.text = open ? "HIDE" : "TUNE";
            }
            if (open)
            {
                ApplyResponsiveLayout();
                RefreshAllRows();
            }
        }

        public void ApplyResponsiveLayout()
        {
            if (drawerRoot == null) return;
            RectTransform rt = drawerRoot.GetComponent<RectTransform>();
            if (rt == null) return;

            GeometryMazeUIKit.GetSafeAreaInsets(rt, out _, out float bottomInset, out _, out _);
            float fit = GeometryMazeUIKit.ComputeFitScale(rt, new Vector2(960f, 600f), 1f);
            rt.localScale = Vector3.one * fit;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, (264f + bottomInset));
        }

        public void ToggleOpen()
        {
            GeometryMazeAudio.PlayClick();
            SetOpen(!isOpen);
        }

        private void AttachHudTuneButton(Transform hudRoot, Sprite buttonSprite, TMP_FontAsset font)
        {
            Transform topBar = hudRoot.Find("TopHUDBar");
            Transform botBar = hudRoot.Find("BottomHUDBar");
            Transform hostBar = topBar != null ? topBar : botBar;
            if (hostBar == null) return;

            // Remove legacy bottom-row TuneButton when relocating cleanly to the top mini cluster
            if (botBar != null && topBar != null)
            {
                Transform oldBottomTune = botBar.Find("TuneButton");
                if (oldBottomTune != null)
                {
                    if (Application.isPlaying) Destroy(oldBottomTune.gameObject);
                    else DestroyImmediate(oldBottomTune.gameObject);
                }
            }

            Vector2 tunePos = topBar != null ? new Vector2(336f, 0f) : new Vector2(346f, 6f);
            Vector2 tuneSize = topBar != null ? new Vector2(84f, 84f) : new Vector2(212f, 88f);
            float tuneFontSize = topBar != null ? 21f : 25f;
            Sprite circleSpr = GeometryMazeRuntimeSprites.GetCircleSprite();
            Sprite bgSpr = (topBar != null && circleSpr != null) ? circleSpr : buttonSprite;

            bool applyLayout = !Application.isPlaying || hostBar.Find("TuneButton") == null;
            Transform existing = hostBar.Find("TuneButton");
            if (existing != null)
            {
                if (applyLayout) SetRect(existing, tunePos, tuneSize);
                toggleHudButton = existing.GetComponent<Button>();
                toggleHudButtonLabel = existing.GetComponentInChildren<TMP_Text>(true);
                if (applyLayout && toggleHudButtonLabel != null)
                {
                    toggleHudButtonLabel.fontSize = tuneFontSize;
                    toggleHudButtonLabel.rectTransform.sizeDelta = tuneSize - new Vector2(10f, 10f);
                }
                Image tImg = existing.GetComponent<Image>();
                if (applyLayout && tImg != null && bgSpr != null)
                {
                    tImg.sprite = bgSpr;
                    if (topBar != null && circleSpr != null) tImg.type = Image.Type.Simple;
                    else GeometryMazeUIKit.ConfigureSlicedImage(tImg, bgSpr, tuneSize);
                    tImg.color = new Color(0.14f, 0.54f, 0.78f, 0.92f);
                }
            }
            else
            {
                toggleHudButton = CreateButton(
                    hostBar,
                    "TuneButton",
                    "TUNE",
                    tunePos,
                    tuneSize,
                    bgSpr,
                    new Color(0.14f, 0.54f, 0.78f, 0.92f),
                    tuneFontSize,
                    font,
                    out toggleHudButtonLabel);
                Image tImg = toggleHudButton.GetComponent<Image>();
                if (tImg != null && bgSpr != null)
                {
                    if (topBar != null && circleSpr != null) tImg.type = Image.Type.Simple;
                    else GeometryMazeUIKit.ConfigureSlicedImage(tImg, bgSpr, tuneSize);
                }
            }

            if (toggleHudButton != null)
            {
                toggleHudButton.onClick.RemoveListener(ToggleOpen);
                toggleHudButton.onClick.AddListener(ToggleOpen);
            }
        }

        private void BuildDrawerUiInTarget(
            GameObject targetObj,
            Sprite cardSprite,
            Sprite buttonSprite,
            Sprite circleSprite,
            TMP_FontAsset font)
        {
            drawerRoot = targetObj;
            RectTransform rt = GeometryMazeUIKit.GetOrAddComponent<RectTransform>(drawerRoot);
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 264f);
            rt.sizeDelta = new Vector2(960f, 600f);

            Image bg = GeometryMazeUIKit.GetOrAddComponent<Image>(drawerRoot);
            bg.sprite = cardSprite;
            if (cardSprite != null) bg.type = Image.Type.Sliced;
            bg.color = new Color(0.08f, 0.12f, 0.20f, 0.84f);

            // Header bar (title + quick presets + close)
            CreateText(drawerRoot.transform, "HeaderTitle", "LIVE BALL & TILT TUNING",
                new Vector2(-290f, 258f), new Vector2(360f, 48f), 25f, new Color(1f, 0.90f, 0.34f), TextAlignmentOptions.Left, font);

            Button lightBtn = CreateButton(drawerRoot.transform, "PresetLight", "REAL",
                new Vector2(-24f, 258f), new Vector2(106f, 52f), buttonSprite, new Color(0.20f, 0.56f, 0.88f, 1f), 21f, font, out _);
            lightBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); GeometryMazeRuntimeTuning.ApplyLightSteelPreset(); });

            Button fastBtn = CreateButton(drawerRoot.transform, "PresetFast", "FAST",
                new Vector2(90f, 258f), new Vector2(102f, 52f), buttonSprite, new Color(0.18f, 0.74f, 0.52f, 1f), 21f, font, out _);
            fastBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); GeometryMazeRuntimeTuning.ApplyFeatherFastPreset(); });

            Button heavyBtn = CreateButton(drawerRoot.transform, "PresetHeavy", "HEAVY",
                new Vector2(202f, 258f), new Vector2(106f, 52f), buttonSprite, new Color(0.72f, 0.44f, 0.20f, 1f), 21f, font, out _);
            heavyBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); GeometryMazeRuntimeTuning.ApplyHeavyClassicPreset(); });

            Button resetBtn = CreateButton(drawerRoot.transform, "PresetReset", "RESET",
                new Vector2(314f, 258f), new Vector2(104f, 52f), buttonSprite, new Color(0.50f, 0.34f, 0.78f, 1f), 21f, font, out _);
            resetBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); GeometryMazeRuntimeTuning.ResetToDefaults(); });

            Button closeBtn = CreateButton(drawerRoot.transform, "CloseDrawerBtn", "X",
                new Vector2(424f, 258f), new Vector2(72f, 52f), buttonSprite, new Color(0.84f, 0.28f, 0.28f, 1f), 25f, font, out _);
            closeBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); SetOpen(false); });

            // Scroll viewport
            GameObject viewport = new GameObject("ScrollViewport");
            viewport.transform.SetParent(drawerRoot.transform, false);
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchoredPosition = new Vector2(0f, -30f);
            vpRt.sizeDelta = new Vector2(924f, 496f);
            Image vpImg = viewport.AddComponent<Image>();
            vpImg.color = new Color(0.05f, 0.08f, 0.14f, 0.44f);
            viewport.AddComponent<RectMask2D>();

            ScrollRect scroll = viewport.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 32f;

            GameObject content = new GameObject("TuningRowsContent");
            content.transform.SetParent(viewport.transform, false);
            RectTransform cRt = content.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(0f, 800f);

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 12, 16);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = cRt;

            TuningSpec[] specs = BuildTuningSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                AddTuningRow(content.transform, specs[i], cardSprite, buttonSprite, circleSprite, font);
            }

            RefreshAllRows();
        }

        private void BindExistingDrawerUi(GameObject existingDrawer)
        {
            drawerRoot = existingDrawer;
            rows.Clear();

            BindPresetBtn(drawerRoot.transform, "PresetLight", GeometryMazeRuntimeTuning.ApplyLightSteelPreset);
            BindPresetBtn(drawerRoot.transform, "PresetFast", GeometryMazeRuntimeTuning.ApplyFeatherFastPreset);
            BindPresetBtn(drawerRoot.transform, "PresetHeavy", GeometryMazeRuntimeTuning.ApplyHeavyClassicPreset);
            BindPresetBtn(drawerRoot.transform, "PresetReset", GeometryMazeRuntimeTuning.ResetToDefaults);

            Transform closeTf = drawerRoot.transform.Find("CloseDrawerBtn");
            Button closeBtn = closeTf != null ? closeTf.GetComponent<Button>() : null;
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); SetOpen(false); });
            }

            Transform content = drawerRoot.transform.Find("ScrollViewport/TuningRowsContent");
            if (content == null) return;

            TuningSpec[] specs = BuildTuningSpecs();
            for (int i = 0; i < specs.Length; i++)
            {
                TuningSpec spec = specs[i];
                Transform rowTf = content.Find($"Row_{spec.Title}");
                if (rowTf == null) continue;

                Slider slider = rowTf.Find("Slider")?.GetComponent<Slider>();
                Button minusBtn = rowTf.Find("MinusBtn")?.GetComponent<Button>();
                Button plusBtn = rowTf.Find("PlusBtn")?.GetComponent<Button>();
                TMP_Text valueTxt = rowTf.Find("ValueText")?.GetComponent<TMP_Text>();
                BindTuningRowEvents(slider, minusBtn, plusBtn, valueTxt, spec);
            }

            RefreshAllRows();
        }

        private static void BindPresetBtn(Transform parent, string name, Action presetAction)
        {
            Button btn = parent.Find(name)?.GetComponent<Button>();
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); presetAction?.Invoke(); });
        }

        private static TuningSpec[] BuildTuningSpecs()
        {
            return new[]
            {
                new TuningSpec { Title = "Acceleration (Force)", MinVal = 10f, MaxVal = 95f, Step = 2f, Getter = () => GeometryMazeRuntimeTuning.Acceleration, Setter = v => GeometryMazeRuntimeTuning.Acceleration = v, Formatter = v => $"{v:F0}" },
                new TuningSpec { Title = "Max Roll Speed", MinVal = 4f, MaxVal = 26f, Step = 0.5f, Getter = () => GeometryMazeRuntimeTuning.MaxSpeed, Setter = v => GeometryMazeRuntimeTuning.MaxSpeed = v, Formatter = v => $"{v:F1}" },
                new TuningSpec { Title = "Floor Drag (Brake)", MinVal = 0f, MaxVal = 3.5f, Step = 0.05f, Getter = () => GeometryMazeRuntimeTuning.LinearDrag, Setter = v => GeometryMazeRuntimeTuning.LinearDrag = v, Formatter = v => $"{v:F2}" },
                new TuningSpec { Title = "Ball Mass (Weight)", MinVal = 0.25f, MaxVal = 3.5f, Step = 0.05f, Getter = () => GeometryMazeRuntimeTuning.Mass, Setter = v => GeometryMazeRuntimeTuning.Mass = v, Formatter = v => $"{v:F2}" },
                new TuningSpec { Title = "Wall Bounce", MinVal = 0f, MaxVal = 0.95f, Step = 0.04f, Getter = () => GeometryMazeRuntimeTuning.Bounciness, Setter = v => GeometryMazeRuntimeTuning.Bounciness = v, Formatter = v => $"{v:F2}" },
                new TuningSpec { Title = "Wall Friction", MinVal = 0f, MaxVal = 0.40f, Step = 0.005f, Getter = () => GeometryMazeRuntimeTuning.WallFriction, Setter = v => GeometryMazeRuntimeTuning.WallFriction = v, Formatter = v => $"{v:F3}" },
                new TuningSpec { Title = "Ball Size Scale", MinVal = 0.70f, MaxVal = 1.35f, Step = 0.05f, Getter = () => GeometryMazeRuntimeTuning.BallSizeMult, Setter = v => GeometryMazeRuntimeTuning.BallSizeMult = v, Formatter = v => $"{v:F2}x" },
                new TuningSpec { Title = "Tilt Sensitivity", MinVal = 0.50f, MaxVal = 2.50f, Step = 0.05f, Getter = () => GeometryMazeRuntimeTuning.TiltSensitivity, Setter = v => GeometryMazeRuntimeTuning.TiltSensitivity = v, Formatter = v => $"{v:F2}x" },
                new TuningSpec { Title = "Max Tilt Angle", MinVal = 8f, MaxVal = 55f, Step = 1f, Getter = () => GeometryMazeRuntimeTuning.MaxTiltDegrees, Setter = v => GeometryMazeRuntimeTuning.MaxTiltDegrees = v, Formatter = v => $"{v:F0} deg" },
                new TuningSpec { Title = "Flat Dead Zone", MinVal = 0f, MaxVal = 0.08f, Step = 0.005f, Getter = () => GeometryMazeRuntimeTuning.DeadZone, Setter = v => GeometryMazeRuntimeTuning.DeadZone = v, Formatter = v => $"{v:F3}" },
                new TuningSpec { Title = "Tilt Responsiveness", MinVal = 6f, MaxVal = 45f, Step = 1f, Getter = () => GeometryMazeRuntimeTuning.SmoothingSpeed, Setter = v => GeometryMazeRuntimeTuning.SmoothingSpeed = v, Formatter = v => $"{v:F0}" },
                new TuningSpec { Title = "Start Curve (Exp)", MinVal = 0.50f, MaxVal = 1.85f, Step = 0.04f, Getter = () => GeometryMazeRuntimeTuning.ResponseExponent, Setter = v => GeometryMazeRuntimeTuning.ResponseExponent = v, Formatter = v => $"{v:F2}" },
            };
        }

        private void AddTuningRow(
            Transform parent,
            TuningSpec spec,
            Sprite cardSprite,
            Sprite buttonSprite,
            Sprite circleSprite,
            TMP_FontAsset font)
        {
            GameObject rowObj = new GameObject($"Row_{spec.Title}");
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRt = rowObj.AddComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(888f, 76f);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.sprite = cardSprite;
            if (cardSprite != null) rowBg.type = Image.Type.Sliced;
            rowBg.color = new Color(0.13f, 0.19f, 0.30f, 0.92f);

            CreateText(rowObj.transform, "Label", spec.Title,
                new Vector2(-294f, 0f), new Vector2(272f, 58f), 23f, new Color(0.90f, 0.95f, 1f), TextAlignmentOptions.Left, font);

            // "-" button
            Button minusBtn = CreateButton(rowObj.transform, "MinusBtn", "-",
                new Vector2(-116f, 0f), new Vector2(56f, 56f), buttonSprite, new Color(0.24f, 0.34f, 0.52f, 1f), 30f, font, out _);

            // Slider
            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(rowObj.transform, false);
            RectTransform sRt = sliderObj.AddComponent<RectTransform>();
            sRt.anchoredPosition = new Vector2(70f, 0f);
            sRt.sizeDelta = new Vector2(292f, 44f);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.minValue = spec.MinVal;
            slider.maxValue = spec.MaxVal;

            Image track = CreateImage(sliderObj.transform, "Track", Vector2.zero, new Vector2(292f, 20f), cardSprite, new Color(0.08f, 0.12f, 0.20f, 1f), false);
            if (cardSprite != null) track.type = Image.Type.Sliced;

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(4f, 0f);
            faRt.offsetMax = new Vector2(-4f, 0f);
            Image fill = CreateImage(fillArea.transform, "Fill", Vector2.zero, Vector2.zero, buttonSprite, new Color(0.22f, 0.82f, 0.96f, 1f), false);
            if (buttonSprite != null) fill.type = Image.Type.Sliced;
            slider.fillRect = fill.rectTransform;

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(14f, 0f);
            haRt.offsetMax = new Vector2(-14f, 0f);
            Image handle = CreateImage(handleArea.transform, "Handle", Vector2.zero, new Vector2(38f, 38f), circleSprite, Color.white, true);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            // "+" button
            Button plusBtn = CreateButton(rowObj.transform, "PlusBtn", "+",
                new Vector2(260f, 0f), new Vector2(56f, 56f), buttonSprite, new Color(0.24f, 0.34f, 0.52f, 1f), 30f, font, out _);

            TMP_Text valueTxt = CreateText(rowObj.transform, "ValueText", spec.Formatter(spec.Getter()),
                new Vector2(366f, 0f), new Vector2(140f, 58f), 23f, new Color(0.45f, 0.96f, 0.72f), TextAlignmentOptions.Right, font);

            BindTuningRowEvents(slider, minusBtn, plusBtn, valueTxt, spec);
        }

        private void BindTuningRowEvents(Slider slider, Button minusBtn, Button plusBtn, TMP_Text valueTxt, TuningSpec spec)
        {
            var row = new TuningSliderRow
            {
                Slider = slider,
                ValueText = valueTxt,
                Getter = spec.Getter,
                Setter = spec.Setter,
                Formatter = spec.Formatter,
                Step = spec.Step
            };
            rows.Add(row);

            if (slider != null)
            {
                slider.onValueChanged.RemoveAllListeners();
                slider.onValueChanged.AddListener(val =>
                {
                    if (isSyncingWidgets) return;
                    spec.Setter(val);
                });
            }
            if (minusBtn != null)
            {
                minusBtn.onClick.RemoveAllListeners();
                minusBtn.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    spec.Setter(Mathf.Clamp(spec.Getter() - spec.Step, spec.MinVal, spec.MaxVal));
                });
            }
            if (plusBtn != null)
            {
                plusBtn.onClick.RemoveAllListeners();
                plusBtn.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    spec.Setter(Mathf.Clamp(spec.Getter() + spec.Step, spec.MinVal, spec.MaxVal));
                });
            }
        }

        private void RefreshAllRows()
        {
            isSyncingWidgets = true;
            for (int i = 0; i < rows.Count; i++)
            {
                TuningSliderRow r = rows[i];
                float v = r.Getter();
                if (r.Slider != null) r.Slider.SetValueWithoutNotify(v);
                if (r.ValueText != null) r.ValueText.text = r.Formatter(v);
            }
            isSyncingWidgets = false;
        }

        private static void SetRect(Transform t, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            if (t == null) return;
            RectTransform rt = t as RectTransform;
            if (rt == null) return;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static TMP_Text CreateText(Transform parent, string name, string content, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, TMP_FontAsset font)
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

        private static Image CreateImage(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color tint, bool preserveAspect)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint;
            img.preserveAspect = preserveAspect;
            return img;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 pos,
            Vector2 size,
            Sprite btnSprite,
            Color bgColor,
            float fontSize,
            TMP_FontAsset font,
            out TMP_Text labelTxt)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = obj.AddComponent<Image>();
            img.sprite = btnSprite;
            GeometryMazeUIKit.ConfigureSlicedImage(img, btnSprite, size);
            img.color = bgColor;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;

            labelTxt = CreateText(obj.transform, "Text", label, Vector2.zero, size, fontSize, Color.white, TextAlignmentOptions.Center, font);
            return btn;
        }
    }
}
