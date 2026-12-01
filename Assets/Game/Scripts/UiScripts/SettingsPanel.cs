using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Production Settings UI Panel with Audio & Music volume sliders, Mute toggle, and Back navigation.
/// </summary>
public class SettingsPanel : UIBasePanel
{
    [Header("Settings UI References")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private Toggle muteToggle;
    [SerializeField] private Button backButton;

    [Header("Optional Value Labels")]
    [SerializeField] private TMP_Text masterPercentText;
    [SerializeField] private TMP_Text musicPercentText;
    [SerializeField] private TMP_Text sfxPercentText;
    [SerializeField] private TMP_Text muteStateText;

    private Button hapticsToggleButton;
    private Image hapticsToggleBg;
    private TMP_Text hapticsStateText;

    public override void Init(UIManager manager)
    {
        base.Init(manager);
        showBackgroundDim = true;
        animateScale = true;

        EnsureHapticsRow();

        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackClicked);
        }

        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
        }

        if (muteToggle != null)
        {
            muteToggle.onValueChanged.AddListener(OnMuteToggled);
        }
    }

    public override void OnShow()
    {
        base.OnShow();
        EnsureHapticsRow();
        LoadCurrentSettings();
    }

    private void LoadCurrentSettings()
    {
        if (AudioManager.HasInstance)
        {
            if (masterVolumeSlider != null) masterVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
            if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.SFXVolume);
            if (muteToggle != null) muteToggle.SetIsOnWithoutNotify(AudioManager.Instance.IsMuted);
            UpdateLabels(AudioManager.Instance.MasterVolume, AudioManager.Instance.MusicVolume, AudioManager.Instance.SFXVolume, AudioManager.Instance.IsMuted);
        }
        RefreshHapticsLabel();
    }

    private void EnsureHapticsRow()
    {
        if (hapticsToggleButton != null) return;
        Transform windowBox = transform.Find("WindowBox");
        if (windowBox == null) return;

        Transform existing = windowBox.Find("HapticsRow");
        if (existing != null)
        {
            hapticsToggleButton = existing.GetComponentInChildren<Button>(true);
            hapticsStateText = existing.Find("HapticsToggleBtn/HapticsStateText")?.GetComponent<TMP_Text>();
            hapticsToggleBg = hapticsToggleButton != null ? hapticsToggleButton.GetComponent<Image>() : null;
            return;
        }

        RectTransform winRt = windowBox.GetComponent<RectTransform>();
        if (winRt != null && winRt.sizeDelta.y < 1100f)
        {
            winRt.sizeDelta = new Vector2(winRt.sizeDelta.x, 1110f);
        }

        Transform headerRibbon = windowBox.Find("HeaderRibbon");
        if (headerRibbon is RectTransform hdrRt && hdrRt.anchoredPosition.y < 470f)
        {
            hdrRt.anchoredPosition = new Vector2(hdrRt.anchoredPosition.x, 490f);
        }

        if (backButton != null && backButton.transform is RectTransform backRt)
        {
            backRt.anchoredPosition = new Vector2(backRt.anchoredPosition.x, -420f);
        }

        GameObject rowObj = new GameObject("HapticsRow");
        rowObj.transform.SetParent(windowBox, false);
        RectTransform rowRt = rowObj.AddComponent<RectTransform>();
        rowRt.anchoredPosition = new Vector2(0f, -310f);
        rowRt.sizeDelta = new Vector2(750f, 96f);

        Image rowBg = rowObj.AddComponent<Image>();
        rowBg.color = new Color(0.08f, 0.11f, 0.19f, 0.72f);

        GameObject lblObj = new GameObject("RowLabel");
        lblObj.transform.SetParent(rowObj.transform, false);
        RectTransform lblRt = lblObj.AddComponent<RectTransform>();
        lblRt.anchoredPosition = new Vector2(-135f, 0f);
        lblRt.sizeDelta = new Vector2(360f, 52f);
        TMP_Text lbl = lblObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(lbl);
        lbl.text = "HAPTICS (VIBRATION)";
        lbl.fontSize = 27f;
        lbl.fontStyle = FontStyles.Bold;
        lbl.color = Color.white;
        lbl.alignment = TextAlignmentOptions.Left;

        GameObject btnObj = new GameObject("HapticsToggleBtn");
        btnObj.transform.SetParent(rowObj.transform, false);
        RectTransform btnRt = btnObj.AddComponent<RectTransform>();
        btnRt.anchoredPosition = new Vector2(215f, 0f);
        btnRt.sizeDelta = new Vector2(230f, 68f);
        hapticsToggleBg = btnObj.AddComponent<Image>();
        Sprite btnSpr = Resources.Load<Sprite>("BallMerge/UI/Btn_Capsule_Green");
        if (btnSpr != null)
        {
            hapticsToggleBg.sprite = btnSpr;
            hapticsToggleBg.type = Image.Type.Sliced;
        }
        hapticsToggleButton = btnObj.AddComponent<Button>();
        hapticsToggleButton.targetGraphic = hapticsToggleBg;
        hapticsToggleButton.onClick.AddListener(OnHapticsToggleClicked);

        GameObject stObj = new GameObject("HapticsStateText");
        stObj.transform.SetParent(btnObj.transform, false);
        RectTransform stRt = stObj.AddComponent<RectTransform>();
        stRt.anchorMin = Vector2.zero;
        stRt.anchorMax = Vector2.one;
        stRt.offsetMin = Vector2.zero;
        stRt.offsetMax = Vector2.zero;
        hapticsStateText = stObj.AddComponent<TextMeshProUGUI>();
        BallMergeUITheme.ApplyFont(hapticsStateText);
        hapticsStateText.fontSize = 25f;
        hapticsStateText.fontStyle = FontStyles.Bold;
        hapticsStateText.alignment = TextAlignmentOptions.Center;
        hapticsStateText.color = Color.white;
    }

    private void OnHapticsToggleClicked()
    {
        HapticManager hm = HapticManager.EnsureInstance();
        hm.SetEnabled(!hm.IsEnabled);
        GameEvents.OnPlaySFX?.Invoke("Click");
        RefreshHapticsLabel();
    }

    private void RefreshHapticsLabel()
    {
        bool on = HapticManager.EnsureInstance().IsEnabled;
        if (hapticsStateText != null)
        {
            hapticsStateText.text = on ? "HAPTICS ON" : "HAPTICS OFF";
        }
        if (hapticsToggleBg != null)
        {
            hapticsToggleBg.color = on
                ? new Color(0.22f, 0.80f, 0.45f, 1f)
                : new Color(0.68f, 0.25f, 0.28f, 1f);
        }
    }

    private void UpdateLabels(float master, float music, float sfx, bool muted)
    {
        if (masterPercentText != null) masterPercentText.text = $"{Mathf.RoundToInt(master * 100f)}%";
        if (musicPercentText != null) musicPercentText.text = $"{Mathf.RoundToInt(music * 100f)}%";
        if (sfxPercentText != null) sfxPercentText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
        if (muteStateText != null)
        {
            muteStateText.text = muted ? "MUTED" : "SOUND ON";
            muteStateText.color = muted ? new Color(1f, 0.45f, 0.45f) : new Color(0.35f, 0.95f, 0.58f);
        }
    }

    private void OnMasterVolumeChanged(float value)
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.SetMasterVolume(value);
            UpdateLabels(value, AudioManager.Instance.MusicVolume, AudioManager.Instance.SFXVolume, AudioManager.Instance.IsMuted);
        }
    }

    private void OnMusicVolumeChanged(float value)
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.SetMusicVolume(value);
            UpdateLabels(AudioManager.Instance.MasterVolume, value, AudioManager.Instance.SFXVolume, AudioManager.Instance.IsMuted);
        }
    }

    private void OnSFXVolumeChanged(float value)
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.SetSFXVolume(value);
            UpdateLabels(AudioManager.Instance.MasterVolume, AudioManager.Instance.MusicVolume, value, AudioManager.Instance.IsMuted);
        }
    }

    private void OnMuteToggled(bool isMuted)
    {
        if (AudioManager.HasInstance)
        {
            AudioManager.Instance.SetMute(isMuted);
            UpdateLabels(AudioManager.Instance.MasterVolume, AudioManager.Instance.MusicVolume, AudioManager.Instance.SFXVolume, isMuted);
            if (!isMuted)
            {
                GameEvents.OnPlaySFX?.Invoke("Click");
            }
        }
    }

    private void OnBackClicked()
    {
        if (uiManager != null)
        {
            uiManager.GoBack();
        }
    }
}
