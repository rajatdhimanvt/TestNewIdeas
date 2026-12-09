using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the Protractor Lucky Spin Wheel modal panel with its own Inspector references.
    /// </summary>
    public class GeometryMazeSpinnerPanel : MonoBehaviour
    {
        private struct WheelPrize
        {
            public string label;
            public int coins;
            public int shields;
            public float cwAngle;

            public WheelPrize(string lbl, int c, int s, float cw)
            {
                label = lbl;
                coins = c;
                shields = s;
                cwAngle = cw;
            }
        }

        private readonly WheelPrize[] prizes =
        {
            new WheelPrize("+50 COINS", 50, 0, 0f),
            new WheelPrize("+100 COINS", 100, 0, 60f),
            new WheelPrize("+1 SHIELD", 0, 1, 120f),
            new WheelPrize("+150 COINS", 150, 0, 180f),
            new WheelPrize("+250 COINS", 250, 0, 240f),
            new WheelPrize("500 JACKPOT!", 500, 0, 300f)
        };

        [Header("Spinner Card & Controls")]
        [SerializeField] private Transform spinnerCard;
        [SerializeField] private Transform wheelTransform;
        [SerializeField] private Button closeBtn;
        [SerializeField] private Button freeSpinBtn;
        [SerializeField] private TMP_Text freeSpinLabel;
        [SerializeField] private Button adSpinBtn;
        [SerializeField] private TMP_Text resultText;

        private bool isSpinning;
        private Action onStateChanged;

        public void CacheMissingRefsFromHierarchy()
        {
            if (spinnerCard == null) spinnerCard = transform.Find("SpinnerCard");
            if (spinnerCard == null) return;

            if (wheelTransform == null) wheelTransform = spinnerCard.Find("WheelContainer");
            if (closeBtn == null) closeBtn = spinnerCard.Find("CloseBtn")?.GetComponent<Button>();
            if (freeSpinBtn == null) freeSpinBtn = spinnerCard.Find("FreeSpinBtn")?.GetComponent<Button>();
            if (freeSpinLabel == null && freeSpinBtn != null) freeSpinLabel = freeSpinBtn.GetComponentInChildren<TMP_Text>(true);
            if (adSpinBtn == null) adSpinBtn = spinnerCard.Find("AdSpinBtn")?.GetComponent<Button>();
            if (resultText == null) resultText = spinnerCard.Find("ResultText")?.GetComponent<TMP_Text>();
        }

        public void BuildInTarget(
            Sprite cardSprite,
            Sprite pillSprite,
            Sprite wheelSprite,
            Sprite pointerSprite,
            TMP_FontAsset font)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GeometryMazeUIKit.DestroyObjectCompat(transform.GetChild(i).gameObject);
            }
            spinnerCard = null;
            wheelTransform = null;
            closeBtn = null;
            freeSpinBtn = null;
            freeSpinLabel = null;
            adSpinBtn = null;
            resultText = null;

            RectTransform rt = GeometryMazeUIKit.GetOrAddComponent<RectTransform>(gameObject);
            GeometryMazeUIKit.StretchRect(rt, 0f, 0f, 0f, 0f);
            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: true);

            Image dim = GeometryMazeUIKit.GetOrAddComponent<Image>(gameObject);
            dim.color = new Color(0.06f, 0.09f, 0.16f, 0.62f);

            GameObject card = GeometryMazeUIKit.CreateCard(transform, "SpinnerCard", Vector2.zero, new Vector2(900f, 980f), cardSprite, GeometryMazeUIKit.PaperIvory, raycastTarget: true);
            spinnerCard = card.transform;

            GeometryMazeUIKit.CreateText(card.transform, "Title", "PROTRACTOR LUCKY SPIN", new Vector2(-42f, 412f), new Vector2(720f, 68f), 42f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            closeBtn = GeometryMazeUIKit.CreateButton(card.transform, "CloseBtn", "X", new Vector2(376f, 412f), new Vector2(80f, 80f), pillSprite, GeometryMazeUIKit.CoralSpin, Color.white, 36f, font, out _);

            GameObject wheelHolder = new GameObject("WheelContainer");
            wheelHolder.transform.SetParent(card.transform, false);
            RectTransform wrt = wheelHolder.AddComponent<RectTransform>();
            wrt.anchoredPosition = new Vector2(0f, 54f);
            wrt.sizeDelta = new Vector2(540f, 540f);
            GeometryMazeUIKit.EnsureSubCanvas(wheelHolder, needsRaycaster: false);
            Image wImg = wheelHolder.AddComponent<Image>();
            wImg.sprite = wheelSprite;
            wImg.preserveAspect = true;
            wImg.raycastTarget = false;
            wheelTransform = wheelHolder.transform;

            string[] sliceTexts = { "+50", "+100", "+1 SHD", "+150", "+250", "500!" };
            for (int i = 0; i < 6; i++)
            {
                float cwDeg = i * 60f + 30f;
                float rad = (90f - cwDeg) * Mathf.Deg2Rad;
                Vector2 labelPos = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 164f;
                TMP_Text lbl = GeometryMazeUIKit.CreateText(wheelHolder.transform, $"SliceLbl_{i}", sliceTexts[i], labelPos, new Vector2(148f, 52f), 27f, Color.white, TextAlignmentOptions.Center, font);
                lbl.transform.localRotation = Quaternion.Euler(0f, 0f, -cwDeg);
            }

            GeometryMazeUIKit.CreateImage(card.transform, "WheelPointer", new Vector2(0f, 330f), new Vector2(76f, 88f), pointerSprite, Color.white, true);

            resultText = GeometryMazeUIKit.CreateText(card.transform, "ResultText", "Win Coins & Pit-Hole Shields!", new Vector2(0f, -258f), new Vector2(800f, 58f), 31f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Center, font);
            freeSpinBtn = GeometryMazeUIKit.CreateButton(card.transform, "FreeSpinBtn", "FREE SPIN", new Vector2(-204f, -372f), new Vector2(384f, 104f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 30f, font, out freeSpinLabel);
            adSpinBtn = GeometryMazeUIKit.CreateButton(card.transform, "AdSpinBtn", "WATCH AD SPIN", new Vector2(204f, -372f), new Vector2(384f, 104f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 28f, font, out _);

            gameObject.SetActive(false);
        }

        public void Initialize(
            Sprite cardSprite,
            Sprite pillSprite,
            Sprite wheelSprite,
            Sprite pointerSprite,
            TMP_FontAsset font,
            Action stateChangedCallback)
        {
            onStateChanged = stateChangedCallback;
            CacheMissingRefsFromHierarchy();

            bool needsRebuild = spinnerCard == null
                                || (spinnerCard as RectTransform)?.sizeDelta.x < 880f;
            if (needsRebuild)
            {
                BuildInTarget(cardSprite, pillSprite, wheelSprite, pointerSprite, font);
            }

            BindCallbacks();
            ApplyResponsiveLayout();
        }

        public void Open()
        {
            CacheMissingRefsFromHierarchy();
            RefreshButtons();
            if (resultText != null) resultText.text = "Win Coins & Pit-Hole Shields!";
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            GeometryMazeUIKit.PopOpenCard(spinnerCard);
        }

        public void Close(bool force = false)
        {
            if (isSpinning && !force) return;
            if (force && isSpinning)
            {
                StopAllCoroutines();
                isSpinning = false;
            }
            gameObject.SetActive(false);
        }

        public void ApplyResponsiveLayout()
        {
            if (gameObject.activeSelf && spinnerCard != null)
            {
                GeometryMazeUIKit.FitCardToViewport(spinnerCard, new Vector2(900f, 980f));
            }
        }

        private void BindCallbacks()
        {
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(() => { if (!isSpinning) { GeometryMazeAudio.PlayBackClick(); gameObject.SetActive(false); } });
            }
            if (freeSpinBtn != null)
            {
                freeSpinBtn.onClick.RemoveAllListeners();
                freeSpinBtn.onClick.AddListener(OnFreeSpinClicked);
            }
            if (adSpinBtn != null)
            {
                adSpinBtn.onClick.RemoveAllListeners();
                adSpinBtn.onClick.AddListener(OnAdSpinClicked);
            }
        }

        private void RefreshButtons()
        {
            bool canFree = GeometryMazeProgress.CanFreeSpin();
            if (freeSpinBtn != null)
            {
                freeSpinBtn.interactable = canFree && !isSpinning;
                Image bg = freeSpinBtn.GetComponent<Image>();
                if (bg != null) bg.color = canFree ? GeometryMazeUIKit.EmeraldPlay : new Color(0.65f, 0.70f, 0.76f, 1f);
            }
            if (freeSpinLabel != null)
            {
                freeSpinLabel.text = canFree ? "FREE SPIN" : "USED TODAY";
            }
            if (adSpinBtn != null)
            {
                adSpinBtn.interactable = !isSpinning;
            }
        }

        private void OnFreeSpinClicked()
        {
            if (isSpinning || !GeometryMazeProgress.CanFreeSpin()) return;
            GeometryMazeProgress.RecordFreeSpin();
            StartSpinSequence();
        }

        private void OnAdSpinClicked()
        {
            if (isSpinning) return;
            GeometryMazeAudio.PlayClick();
            AdsManager.EnsureInstance().ShowRewarded(AdPlacement.DailyExtraSpin, StartSpinSequence);
        }

        private void StartSpinSequence()
        {
            if (isSpinning) return;
            StartCoroutine(SpinRoutine());
        }

        private IEnumerator SpinRoutine()
        {
            isSpinning = true;
            RefreshButtons();
            if (resultText != null) resultText.text = "SPINNING...";

            int chosenIdx = UnityEngine.Random.Range(0, prizes.Length);
            WheelPrize prize = prizes[chosenIdx];

            float startZ = wheelTransform != null ? wheelTransform.eulerAngles.z : 0f;
            float targetMod = Mathf.Repeat(prize.cwAngle, 360f);
            float startMod = Mathf.Repeat(startZ, 360f);
            float delta = targetMod - startMod;
            if (delta <= 0f) delta += 360f;
            float totalDelta = 360f * 5f + delta;

            float duration = 3.1f;
            float elapsed = 0f;
            int lastTickStep = -1;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3.6f);
                float curZ = startZ + totalDelta * eased;

                if (wheelTransform != null)
                {
                    wheelTransform.rotation = Quaternion.Euler(0f, 0f, curZ);
                }

                int step = Mathf.FloorToInt(curZ / 30f);
                if (step != lastTickStep)
                {
                    lastTickStep = step;
                    GeometryMazeAudio.PlayWheelTick(1f - u);
                }

                yield return null;
            }

            if (wheelTransform != null)
            {
                wheelTransform.rotation = Quaternion.Euler(0f, 0f, startZ + totalDelta);
            }

            if (prize.coins > 0) GeometryMazeProgress.AddCoins(prize.coins);
            if (prize.shields > 0) GeometryMazeProgress.AddShields(prize.shields);

            GeometryMazeAudio.PlayGiftOpen();
            GeometryMazeHaptics.TriggerSuccess();

            if (resultText != null)
            {
                resultText.text = $"WON {prize.label}!";
                resultText.transform.DOKill();
                resultText.transform.localScale = Vector3.one * 0.85f;
                resultText.transform.DOScale(1.1f, 0.28f).SetEase(Ease.OutBack).SetUpdate(true).OnComplete(() =>
                {
                    if (resultText != null) resultText.transform.DOScale(1f, 0.16f).SetUpdate(true);
                });
            }

            isSpinning = false;
            RefreshButtons();
            onStateChanged?.Invoke();
        }
    }
}
