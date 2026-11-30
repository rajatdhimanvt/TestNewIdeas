using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Production-grade Splash Screen Panel.
/// Displays game branding, floating mascot characters, and a 3-second animated loading progress bar.
/// </summary>
public class SplashScreenPanel : UIBasePanel
{
    [Header("UI References")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Slider loadingSlider;
    [SerializeField] private Image progressFillImage;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Transform[] mascotTransforms;

    public override void Init(UIManager manager)
    {
        base.Init(manager);
        showBackgroundDim = false;
        animateScale = false;
    }

    public override void OnShow()
    {
        base.OnShow();
        SetProgress(0f);
        StartMascotFloat();
    }

    public override void OnHide()
    {
        StopMascotFloat();
        base.OnHide();
    }

    private void StartMascotFloat()
    {
        if (mascotTransforms == null) return;
        for (int i = 0; i < mascotTransforms.Length; i++)
        {
            Transform tf = mascotTransforms[i];
            if (tf == null) continue;
            tf.DOKill();
            tf.localScale = Vector3.one;
            tf.DOScale(1.06f, 0.95f + i * 0.16f)
                .SetDelay(i * 0.12f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetLink(gameObject);
        }
    }

    private void StopMascotFloat()
    {
        if (mascotTransforms == null) return;
        for (int i = 0; i < mascotTransforms.Length; i++)
        {
            if (mascotTransforms[i] != null)
            {
                mascotTransforms[i].DOKill();
                mascotTransforms[i].localScale = Vector3.one;
            }
        }
    }

    public void SetProgress(float value)
    {
        value = Mathf.Clamp01(value);
        if (loadingSlider != null)
        {
            loadingSlider.value = value;
        }

        if (progressFillImage != null)
        {
            progressFillImage.fillAmount = value;
        }

        if (progressText != null)
        {
            int percent = Mathf.RoundToInt(value * 100f);
            progressText.text = $"LOADING... {percent}%";
        }
    }
}
