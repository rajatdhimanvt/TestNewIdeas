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

        private readonly List<TuningSliderRow> rows = new List<TuningSliderRow>();
        private GameObject drawerRoot;
        private Button toggleHudButton;
        private TMP_Text toggleHudButtonLabel;
        private bool initialized;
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
            if (initialized || gameplayHudPanel == null) return;
            initialized = true;

            GeometryMazeRuntimeTuning.EnsureLoaded();
            GeometryMazeRuntimeTuning.OnTuningChanged += RefreshAllRows;

            AttachHudTuneButton(gameplayHudPanel.transform, buttonSprite, font);
            BuildDrawerUi(gameplayHudPanel.transform, cardSprite, buttonSprite, circleSprite, font);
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
                toggleHudButtonLabel.text = open ? "HIDE TUNE" : "TUNE BALL";
            }
            if (open)
            {
                RefreshAllRows();
            }
        }

        public void ToggleOpen()
        {
            GeometryMazeAudio.PlayClick();
            SetOpen(!isOpen);
        }

        private void AttachHudTuneButton(Transform hudRoot, Sprite buttonSprite, TMP_FontAsset font)
        {
            Transform botBar = hudRoot.Find("BottomHUDBar");
            if (botBar == null) return;

            // Reflow BottomHUDBar cleanly into 4 aligned controls with comfortable margins
            SetRect(botBar.Find("SpiritLevelRing"), new Vector2(-396f, 12f), new Vector2(86f, 86f));
            SetRect(botBar.Find("CalibrateButton"), new Vector2(-148f, 14f), new Vector2(325f, 84f));
            SetRect(botBar.Find("RestartButton"), new Vector2(128f, 14f), new Vector2(175f, 84f));

            Transform existing = botBar.Find("TuneButton");
            if (existing != null)
            {
                toggleHudButton = existing.GetComponent<Button>();
                toggleHudButtonLabel = existing.GetComponentInChildren<TMP_Text>(true);
            }
            else
            {
                toggleHudButton = CreateButton(
                    botBar,
                    "TuneButton",
                    "TUNE BALL",
                    new Vector2(342f, 14f),
                    new Vector2(212f, 84f),
                    buttonSprite,
                    new Color(0.14f, 0.64f, 0.86f, 1f),
                    24f,
                    font,
                    out toggleHudButtonLabel);
            }

            if (toggleHudButton != null)
            {
                toggleHudButton.onClick.RemoveListener(ToggleOpen);
                toggleHudButton.onClick.AddListener(ToggleOpen);
            }
        }

        private void BuildDrawerUi(
            Transform hudRoot,
            Sprite cardSprite,
            Sprite buttonSprite,
            Sprite circleSprite,
            TMP_FontAsset font)
        {
            drawerRoot = new GameObject("BallTuningDrawer");
            drawerRoot.transform.SetParent(hudRoot, false);
            RectTransform rt = drawerRoot.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(0f, -452f);
            rt.sizeDelta = new Vector2(960f, 570f);

            Image bg = drawerRoot.AddComponent<Image>();
            bg.sprite = cardSprite;
            if (cardSprite != null) bg.type = Image.Type.Sliced;
            bg.color = new Color(0.08f, 0.12f, 0.20f, 0.84f);

            // Header bar (title + quick presets + close)
            CreateText(drawerRoot.transform, "HeaderTitle", "LIVE BALL & TILT TUNING",
                new Vector2(-285f, 246f), new Vector2(350f, 44f), 23f, new Color(1f, 0.90f, 0.34f), TextAlignmentOptions.Left, font);

            Button lightBtn = CreateButton(drawerRoot.transform, "PresetLight", "LIGHT",
                new Vector2(-20f, 246f), new Vector2(106f, 46f), buttonSprite, new Color(0.20f, 0.56f, 0.88f, 1f), 18f, font, out _);
            lightBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); GeometryMazeRuntimeTuning.ApplyLightSteelPreset(); });

            Button fastBtn = CreateButton(drawerRoot.transform, "PresetFast", "FAST",
                new Vector2(95f, 246f), new Vector2(100f, 46f), buttonSprite, new Color(0.18f, 0.74f, 0.52f, 1f), 18f, font, out _);
            fastBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); GeometryMazeRuntimeTuning.ApplyFeatherFastPreset(); });

            Button heavyBtn = CreateButton(drawerRoot.transform, "PresetHeavy", "HEAVY",
                new Vector2(206f, 246f), new Vector2(104f, 46f), buttonSprite, new Color(0.72f, 0.44f, 0.20f, 1f), 18f, font, out _);
            heavyBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); GeometryMazeRuntimeTuning.ApplyHeavyClassicPreset(); });

            Button resetBtn = CreateButton(drawerRoot.transform, "PresetReset", "RESET",
                new Vector2(316f, 246f), new Vector2(100f, 46f), buttonSprite, new Color(0.50f, 0.34f, 0.78f, 1f), 18f, font, out _);
            resetBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); GeometryMazeRuntimeTuning.ResetToDefaults(); });

            Button closeBtn = CreateButton(drawerRoot.transform, "CloseDrawerBtn", "X",
                new Vector2(422f, 246f), new Vector2(68f, 46f), buttonSprite, new Color(0.84f, 0.28f, 0.28f, 1f), 22f, font, out _);
            closeBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); SetOpen(false); });

            // Scroll viewport
            GameObject viewport = new GameObject("ScrollViewport");
            viewport.transform.SetParent(drawerRoot.transform, false);
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.anchoredPosition = new Vector2(0f, -26f);
            vpRt.sizeDelta = new Vector2(920f, 470f);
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

            // Ball Physics Properties
            AddTuningRow(content.transform, "Acceleration (Force)", 15f, 95f, 2f,
                () => GeometryMazeRuntimeTuning.Acceleration, v => GeometryMazeRuntimeTuning.Acceleration = v, v => $"{v:F0}",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Max Roll Speed", 4f, 24f, 0.5f,
                () => GeometryMazeRuntimeTuning.MaxSpeed, v => GeometryMazeRuntimeTuning.MaxSpeed = v, v => $"{v:F1}",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Floor Drag (Brake)", 0f, 3.5f, 0.05f,
                () => GeometryMazeRuntimeTuning.LinearDrag, v => GeometryMazeRuntimeTuning.LinearDrag = v, v => $"{v:F2}",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Ball Mass (Weight)", 0.25f, 3.5f, 0.05f,
                () => GeometryMazeRuntimeTuning.Mass, v => GeometryMazeRuntimeTuning.Mass = v, v => $"{v:F2}",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Wall Bounce", 0f, 0.95f, 0.04f,
                () => GeometryMazeRuntimeTuning.Bounciness, v => GeometryMazeRuntimeTuning.Bounciness = v, v => $"{v:F2}",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Wall Friction", 0f, 0.40f, 0.005f,
                () => GeometryMazeRuntimeTuning.WallFriction, v => GeometryMazeRuntimeTuning.WallFriction = v, v => $"{v:F3}",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Ball Size Scale", 0.70f, 1.35f, 0.05f,
                () => GeometryMazeRuntimeTuning.BallSizeMult, v => GeometryMazeRuntimeTuning.BallSizeMult = v, v => $"{v:F2}x",
                cardSprite, buttonSprite, circleSprite, font);

            // Tilt & Sensor Properties
            AddTuningRow(content.transform, "Tilt Sensitivity", 0.50f, 2.50f, 0.05f,
                () => GeometryMazeRuntimeTuning.TiltSensitivity, v => GeometryMazeRuntimeTuning.TiltSensitivity = v, v => $"{v:F2}x",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Max Tilt Angle", 6f, 35f, 1f,
                () => GeometryMazeRuntimeTuning.MaxTiltDegrees, v => GeometryMazeRuntimeTuning.MaxTiltDegrees = v, v => $"{v:F0} deg",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Flat Dead Zone", 0f, 0.08f, 0.005f,
                () => GeometryMazeRuntimeTuning.DeadZone, v => GeometryMazeRuntimeTuning.DeadZone = v, v => $"{v:F3}",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Tilt Responsiveness", 6f, 45f, 1f,
                () => GeometryMazeRuntimeTuning.SmoothingSpeed, v => GeometryMazeRuntimeTuning.SmoothingSpeed = v, v => $"{v:F0}",
                cardSprite, buttonSprite, circleSprite, font);

            AddTuningRow(content.transform, "Start Curve (Exp)", 0.50f, 1.40f, 0.04f,
                () => GeometryMazeRuntimeTuning.ResponseExponent, v => GeometryMazeRuntimeTuning.ResponseExponent = v, v => $"{v:F2}",
                cardSprite, buttonSprite, circleSprite, font);

            RefreshAllRows();
        }

        private void AddTuningRow(
            Transform parent,
            string title,
            float minVal,
            float maxVal,
            float step,
            Func<float> getter,
            Action<float> setter,
            Func<float, string> formatter,
            Sprite cardSprite,
            Sprite buttonSprite,
            Sprite circleSprite,
            TMP_FontAsset font)
        {
            GameObject rowObj = new GameObject($"Row_{title}");
            rowObj.transform.SetParent(parent, false);
            RectTransform rowRt = rowObj.AddComponent<RectTransform>();
            rowRt.sizeDelta = new Vector2(876f, 68f);

            Image rowBg = rowObj.AddComponent<Image>();
            rowBg.sprite = cardSprite;
            if (cardSprite != null) rowBg.type = Image.Type.Sliced;
            rowBg.color = new Color(0.13f, 0.19f, 0.30f, 0.92f);

            CreateText(rowObj.transform, "Label", title,
                new Vector2(-288f, 0f), new Vector2(266f, 52f), 20f, new Color(0.90f, 0.95f, 1f), TextAlignmentOptions.Left, font);

            // "-" button
            Button minusBtn = CreateButton(rowObj.transform, "MinusBtn", "-",
                new Vector2(-118f, 0f), new Vector2(48f, 48f), buttonSprite, new Color(0.24f, 0.34f, 0.52f, 1f), 26f, font, out _);

            // Slider
            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(rowObj.transform, false);
            RectTransform sRt = sliderObj.AddComponent<RectTransform>();
            sRt.anchoredPosition = new Vector2(72f, 0f);
            sRt.sizeDelta = new Vector2(304f, 40f);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;

            Image track = CreateImage(sliderObj.transform, "Track", Vector2.zero, new Vector2(304f, 18f), cardSprite, new Color(0.08f, 0.12f, 0.20f, 1f), false);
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
            Image handle = CreateImage(handleArea.transform, "Handle", Vector2.zero, new Vector2(34f, 34f), circleSprite, Color.white, true);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            // "+" button
            Button plusBtn = CreateButton(rowObj.transform, "PlusBtn", "+",
                new Vector2(260f, 0f), new Vector2(48f, 48f), buttonSprite, new Color(0.24f, 0.34f, 0.52f, 1f), 26f, font, out _);

            TMP_Text valueTxt = CreateText(rowObj.transform, "ValueText", formatter(getter()),
                new Vector2(362f, 0f), new Vector2(132f, 52f), 20f, new Color(0.45f, 0.96f, 0.72f), TextAlignmentOptions.Right, font);

            var row = new TuningSliderRow
            {
                Slider = slider,
                ValueText = valueTxt,
                Getter = getter,
                Setter = setter,
                Formatter = formatter,
                Step = step
            };
            rows.Add(row);

            slider.onValueChanged.AddListener(val =>
            {
                if (isSyncingWidgets) return;
                setter(val);
            });
            minusBtn.onClick.AddListener(() =>
            {
                GeometryMazeAudio.PlayClick();
                setter(Mathf.Clamp(getter() - step, minVal, maxVal));
            });
            plusBtn.onClick.AddListener(() =>
            {
                GeometryMazeAudio.PlayClick();
                setter(Mathf.Clamp(getter() + step, minVal, maxVal));
            });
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
            if (btnSprite != null) img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = obj.AddComponent<Button>();
            btn.targetGraphic = img;

            labelTxt = CreateText(obj.transform, "Text", label, Vector2.zero, size, fontSize, Color.white, TextAlignmentOptions.Center, font);
            return btn;
        }
    }
}
