using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the Pause & Settings card panel with its own Inspector references.
    /// </summary>
    public class GeometryMazePausePanel : MonoBehaviour
    {
        [Header("Card & Typography")]
        [SerializeField] private RectTransform pauseWindow;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private RectTransform sensitivityRow;

        [Header("Tilt & Audio Settings")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityText;
        [SerializeField] private Button tiltModeButton;
        [SerializeField] private TMP_Text tiltModeLabel;
        [SerializeField] private Button autoCenterButton;
        [SerializeField] private TMP_Text autoCenterLabel;
        [SerializeField] private Button muteButton;
        [SerializeField] private TMP_Text muteText;
        [SerializeField] private Button musicButton;
        [SerializeField] private TMP_Text musicText;
        [SerializeField] private Button hapticsButton;
        [SerializeField] private TMP_Text hapticsText;

        [Header("Navigation Buttons")]
        [SerializeField] private Button calibrateButton;
        [SerializeField] private Button howToPlayButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private TMP_Text resumeLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button switchGameButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private TMP_Text homeLabel;

        public void CacheMissingRefsFromHierarchy()
        {
            if (pauseWindow == null) pauseWindow = transform.Find("PauseWindow") as RectTransform;
            if (pauseWindow == null) return;

            if (titleText == null) titleText = pauseWindow.Find("Title")?.GetComponent<TMP_Text>();
            if (sensitivityRow == null) sensitivityRow = pauseWindow.Find("PauseSensitivityRow") as RectTransform;
            if (sensitivitySlider == null && sensitivityRow != null) sensitivitySlider = sensitivityRow.GetComponentInChildren<Slider>(true);
            if (sensitivityText == null && sensitivityRow != null) sensitivityText = sensitivityRow.Find("SensitivityLabel")?.GetComponent<TMP_Text>();

            if (tiltModeButton == null) tiltModeButton = pauseWindow.Find("TiltModeBtn")?.GetComponent<Button>();
            if (tiltModeLabel == null && tiltModeButton != null) tiltModeLabel = tiltModeButton.GetComponentInChildren<TMP_Text>(true);
            if (autoCenterButton == null) autoCenterButton = pauseWindow.Find("AutoCenterBtn")?.GetComponent<Button>();
            if (autoCenterLabel == null && autoCenterButton != null) autoCenterLabel = autoCenterButton.GetComponentInChildren<TMP_Text>(true);

            if (muteButton == null) muteButton = pauseWindow.Find("MuteButton")?.GetComponent<Button>();
            if (muteText == null && muteButton != null) muteText = muteButton.GetComponentInChildren<TMP_Text>(true);
            if (musicButton == null) musicButton = pauseWindow.Find("MusicBtn")?.GetComponent<Button>();
            if (musicText == null && musicButton != null) musicText = musicButton.GetComponentInChildren<TMP_Text>(true);
            if (hapticsButton == null) hapticsButton = pauseWindow.Find("HapticsBtn")?.GetComponent<Button>();
            if (hapticsText == null && hapticsButton != null) hapticsText = hapticsButton.GetComponentInChildren<TMP_Text>(true);
            if (calibrateButton == null) calibrateButton = pauseWindow.Find("CalibrateButton")?.GetComponent<Button>();
            if (howToPlayButton == null) howToPlayButton = pauseWindow.Find("HowToPlayBtn")?.GetComponent<Button>();
            if (resumeButton == null) resumeButton = pauseWindow.Find("ResumeButton")?.GetComponent<Button>();
            if (resumeLabel == null && resumeButton != null) resumeLabel = resumeButton.GetComponentInChildren<TMP_Text>(true);
            if (restartButton == null) restartButton = pauseWindow.Find("RestartButton")?.GetComponent<Button>();
            if (switchGameButton == null) switchGameButton = pauseWindow.Find("SwitchGameButton")?.GetComponent<Button>();
            if (homeButton == null) homeButton = pauseWindow.Find("HomeButton")?.GetComponent<Button>();
            if (homeLabel == null && homeButton != null) homeLabel = homeButton.GetComponentInChildren<TMP_Text>(true);
        }

        public void RestyleAndBind(
            TMP_FontAsset font,
            Sprite pillSprite,
            Action onCalibrate,
            Action onResume,
            Action onRestart,
            Action onSwitchGame,
            Action onOpenMap,
            Action onCycleTiltMode,
            Action onToggleAutoCenter,
            Action onToggleMute,
            Action onToggleHaptics,
            Action onOpenHowToPlay,
            Action<float> onSensitivityChanged,
            bool preserveExistingLayout = false,
            Action onToggleMusic = null)
        {
            CacheMissingRefsFromHierarchy();
            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: true);
            if (pauseWindow == null) return;

            bool applyStyling = (!Application.isPlaying && !preserveExistingLayout)
                                || tiltModeButton == null
                                || autoCenterButton == null
                                || musicButton == null
                                || hapticsButton == null
                                || howToPlayButton == null;
            if (applyStyling)
            {
                pauseWindow.sizeDelta = new Vector2(900f, 1140f);
                Image bg = pauseWindow.GetComponent<Image>();
                if (bg != null) bg.color = GeometryMazeUIKit.PaperIvory;

                if (titleText != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(titleText.transform, new Vector2(0f, 488f));
                    titleText.color = GeometryMazeUIKit.InkDark;
                    titleText.fontSize = 52f;
                }
                if (sensitivityText != null)
                {
                    sensitivityText.color = GeometryMazeUIKit.InkDark;
                    sensitivityText.fontSize = 27f;
                }
                if (sensitivityRow != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(sensitivityRow, new Vector2(0f, 366f), new Vector2(720f, 124f));
                    Image sBg = sensitivityRow.GetComponent<Image>();
                    if (sBg != null) sBg.color = GeometryMazeUIKit.PaperChip;
                }

                if (tiltModeButton == null)
                {
                    tiltModeButton = GeometryMazeUIKit.CreateButton(pauseWindow, "TiltModeBtn", "CONTROL: GYRO 3D ROTATE", new Vector2(-120f, 246f), new Vector2(472f, 78f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 23f, font, out tiltModeLabel);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(tiltModeButton.transform, new Vector2(-120f, 246f), new Vector2(472f, 78f));
                    if (tiltModeLabel != null)
                    {
                        tiltModeLabel.fontSize = 23f;
                        tiltModeLabel.rectTransform.sizeDelta = new Vector2(448f, 64f);
                    }
                }

                if (autoCenterButton == null)
                {
                    autoCenterButton = GeometryMazeUIKit.CreateButton(pauseWindow, "AutoCenterBtn", "AUTO-CTR: ON", new Vector2(244f, 246f), new Vector2(232f, 78f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 22f, font, out autoCenterLabel);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(autoCenterButton.transform, new Vector2(244f, 246f), new Vector2(232f, 78f));
                    if (autoCenterLabel != null) autoCenterLabel.fontSize = 22f;
                }

                if (muteButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(muteButton.transform, new Vector2(-294f, 138f), new Vector2(184f, 82f));
                    ConfigureCompactToggleLabel(muteText, 168f);
                }

                if (musicButton == null)
                {
                    musicButton = GeometryMazeUIKit.CreateButton(pauseWindow, "MusicBtn", "MUSIC: ON", new Vector2(-98f, 138f), new Vector2(184f, 82f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 20f, font, out musicText);
                    ConfigureCompactToggleLabel(musicText, 168f);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(musicButton.transform, new Vector2(-98f, 138f), new Vector2(184f, 82f));
                    ConfigureCompactToggleLabel(musicText, 168f);
                }

                if (hapticsButton == null)
                {
                    hapticsButton = GeometryMazeUIKit.CreateButton(pauseWindow, "HapticsBtn", "HAPTICS: ON", new Vector2(98f, 138f), new Vector2(184f, 82f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 20f, font, out hapticsText);
                    ConfigureCompactToggleLabel(hapticsText, 168f);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(hapticsButton.transform, new Vector2(98f, 138f), new Vector2(184f, 82f));
                    ConfigureCompactToggleLabel(hapticsText, 168f);
                }

                if (calibrateButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(calibrateButton.transform, new Vector2(294f, 138f), new Vector2(184f, 82f));
                    TMP_Text cLbl = calibrateButton.GetComponentInChildren<TMP_Text>(true);
                    ConfigureCompactToggleLabel(cLbl, 168f);
                }

                if (howToPlayButton == null)
                {
                    howToPlayButton = GeometryMazeUIKit.CreateButton(pauseWindow, "HowToPlayBtn", "HOW TO PLAY  •  FIELD MANUAL", new Vector2(0f, 36f), new Vector2(580f, 80f), pillSprite, new Color(0.24f, 0.42f, 0.84f, 1f), Color.white, 26f, font, out _);
                }
                else
                {
                    GeometryMazeUIKit.SetAnchorPos(howToPlayButton.transform, new Vector2(0f, 36f), new Vector2(580f, 80f));
                    TMP_Text hLbl = howToPlayButton.GetComponentInChildren<TMP_Text>(true);
                    if (hLbl != null) { hLbl.fontSize = 26f; hLbl.rectTransform.sizeDelta = new Vector2(550f, 68f); }
                }

                if (resumeButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(resumeButton.transform, new Vector2(0f, -68f), new Vector2(580f, 88f));
                    if (resumeLabel != null) resumeLabel.fontSize = 31f;
                }
                if (restartButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(restartButton.transform, new Vector2(0f, -172f), new Vector2(580f, 86f));
                    TMP_Text rLbl = restartButton.GetComponentInChildren<TMP_Text>(true);
                    if (rLbl != null) rLbl.fontSize = 29f;
                }
                if (switchGameButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(switchGameButton.transform, new Vector2(0f, -276f), new Vector2(580f, 86f));
                    TMP_Text swLbl = switchGameButton.GetComponentInChildren<TMP_Text>(true);
                    if (swLbl != null) swLbl.fontSize = 29f;
                }
                if (homeButton != null)
                {
                    GeometryMazeUIKit.SetAnchorPos(homeButton.transform, new Vector2(0f, -380f), new Vector2(580f, 88f));
                    if (homeLabel != null)
                    {
                        homeLabel.text = "LEVELS MAP";
                        homeLabel.fontSize = 30f;
                    }
                }
            }

            BindButton(tiltModeButton, onCycleTiltMode);
            BindButton(autoCenterButton, onToggleAutoCenter);
            BindButton(muteButton, onToggleMute);
            BindButton(musicButton, onToggleMusic);
            BindButton(hapticsButton, onToggleHaptics);
            BindButton(calibrateButton, onCalibrate);
            BindButton(howToPlayButton, onOpenHowToPlay);
            BindButton(resumeButton, onResume);
            BindButton(restartButton, onRestart);
            BindButton(switchGameButton, onSwitchGame);
            BindButton(homeButton, onOpenMap);

            if (sensitivitySlider != null)
            {
                sensitivitySlider.onValueChanged.RemoveAllListeners();
                if (onSensitivityChanged != null)
                {
                    sensitivitySlider.onValueChanged.AddListener(v => onSensitivityChanged(v));
                }
            }

            UpdateHapticsLabel();
            UpdateMuteLabel();
            UpdateMusicLabel();
            UpdateAutoCenterLabel();
        }

        public void ConfigureForMode(bool openedFromMap)
        {
            if (titleText != null) titleText.text = openedFromMap ? "TILT & SETTINGS" : "PAUSED";
            if (resumeLabel != null) resumeLabel.text = openedFromMap ? "CLOSE" : "RESUME";
            if (restartButton != null) restartButton.gameObject.SetActive(!openedFromMap);
            if (homeButton != null) homeButton.gameObject.SetActive(!openedFromMap);
            if (calibrateButton != null) calibrateButton.gameObject.SetActive(!openedFromMap);

            if (openedFromMap)
            {
                if (muteButton != null) GeometryMazeUIKit.SetAnchorPos(muteButton.transform, new Vector2(-246f, 138f), new Vector2(232f, 82f));
                if (musicButton != null) GeometryMazeUIKit.SetAnchorPos(musicButton.transform, new Vector2(0f, 138f), new Vector2(232f, 82f));
                if (hapticsButton != null) GeometryMazeUIKit.SetAnchorPos(hapticsButton.transform, new Vector2(246f, 138f), new Vector2(232f, 82f));
            }
            else
            {
                if (muteButton != null) GeometryMazeUIKit.SetAnchorPos(muteButton.transform, new Vector2(-294f, 138f), new Vector2(184f, 82f));
                if (musicButton != null) GeometryMazeUIKit.SetAnchorPos(musicButton.transform, new Vector2(-98f, 138f), new Vector2(184f, 82f));
                if (hapticsButton != null) GeometryMazeUIKit.SetAnchorPos(hapticsButton.transform, new Vector2(98f, 138f), new Vector2(184f, 82f));
                if (calibrateButton != null) GeometryMazeUIKit.SetAnchorPos(calibrateButton.transform, new Vector2(294f, 138f), new Vector2(184f, 82f));
            }

            SyncSensitivityWidgets();
            SyncTiltModeLabel();
            UpdateMuteLabel();
            UpdateMusicLabel();
            UpdateHapticsLabel();
            GeometryMazeUIKit.PopOpenCard(pauseWindow);
        }

        public void SyncSensitivityWidgets()
        {
            float sens = GeometryMazeRuntimeTuning.TiltSensitivity;
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(sens);
            if (sensitivityText != null) sensitivityText.text = $"TILT SENSITIVITY: {sens:0.0}x";
            if (gameObject.activeSelf) ApplyResponsiveLayout();
        }

        public void SyncTiltModeLabel()
        {
            if (tiltModeLabel != null)
            {
                tiltModeLabel.text = $"CONTROL: {GeometryMazeCosmetics.GetTiltModeLabel(GeometryMazeCosmetics.TiltMode)}";
            }
            UpdateAutoCenterLabel();
        }

        public void UpdateAutoCenterLabel()
        {
            if (autoCenterLabel != null)
            {
                bool on = GeometryMazeCosmetics.AutoCenterOnLevelStart;
                autoCenterLabel.text = on ? "AUTO-CTR: ON" : "AUTO-CTR: OFF";
                if (autoCenterButton != null && autoCenterButton.targetGraphic is Image bg)
                {
                    bg.color = on ? GeometryMazeUIKit.EmeraldPlay : new Color(0.56f, 0.62f, 0.70f, 1f);
                }
            }
        }

        public void UpdateMuteLabel()
        {
            bool on = !GeometryMazeAudio.IsMuted;
            if (muteText != null)
            {
                muteText.text = on ? "SOUND: ON" : "SOUND: OFF";
            }
            if (muteButton != null && muteButton.targetGraphic is Image bg)
            {
                bg.color = on ? GeometryMazeUIKit.EmeraldPlay : new Color(0.56f, 0.62f, 0.70f, 1f);
            }
        }

        public void UpdateMusicLabel()
        {
            bool on = !GeometryMazeAudio.IsMusicMuted;
            if (musicText != null)
            {
                musicText.text = on ? "MUSIC: ON" : "MUSIC: OFF";
            }
            if (musicButton != null && musicButton.targetGraphic is Image bg)
            {
                bg.color = on ? GeometryMazeUIKit.SkyAccent : new Color(0.56f, 0.62f, 0.70f, 1f);
            }
        }

        private static void ConfigureCompactToggleLabel(TMP_Text lbl, float maxWidth)
        {
            if (lbl == null) return;
            lbl.enableAutoSizing = true;
            lbl.fontSizeMin = 14f;
            lbl.fontSizeMax = 21f;
            lbl.fontSize = 20f;
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            lbl.rectTransform.sizeDelta = new Vector2(maxWidth, 64f);
        }

        public void UpdateHapticsLabel()
        {
            if (hapticsText != null)
            {
                bool on = GeometryMazeHaptics.IsEnabled;
                hapticsText.text = on ? "HAPTICS: ON" : "HAPTICS: OFF";
                if (hapticsButton != null && hapticsButton.targetGraphic is Image bg)
                {
                    bg.color = on ? GeometryMazeUIKit.EmeraldPlay : new Color(0.56f, 0.62f, 0.70f, 1f);
                }
            }
        }

        public void ApplyResponsiveLayout()
        {
            if (pauseWindow != null && gameObject.activeSelf)
            {
                GeometryMazeUIKit.FitCardToViewport(pauseWindow, new Vector2(900f, 1140f));
            }
        }

        private static void BindButton(Button btn, Action callback)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            if (callback != null) btn.onClick.AddListener(() => callback());
        }
    }
}
