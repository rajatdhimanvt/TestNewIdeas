using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Bright Spiral-Notebook modal popups overlaid cleanly onto the Zigzag Levels Map:
    /// 1. Protractor Lucky Spin Wheel (Free Daily Spin + Rewarded Ad Extra Spin)
    /// 2. Pit-Hole Revive Shield & Free Ad Rewards Sheet
    /// </summary>
    public class GeometryMazeModals : MonoBehaviour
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

        [SerializeField] private GameObject spinnerModalRoot;
        [SerializeField] private Transform spinnerCard;
        [SerializeField] private Transform wheelTransform;
        [SerializeField] private Button spinnerCloseBtn;
        [SerializeField] private Button freeSpinBtn;
        [SerializeField] private TMP_Text freeSpinLabel;
        [SerializeField] private Button adSpinBtn;
        [SerializeField] private TMP_Text spinnerResultText;

        [SerializeField] private GameObject shieldModalRoot;
        [SerializeField] private Transform shieldCard;
        [SerializeField] private Button shieldCloseBtn;
        [SerializeField] private TMP_Text shieldCountText;
        [SerializeField] private Button buyShieldBtn;
        [SerializeField] private Button adShieldBtn;
        [SerializeField] private Button adCoinsBtn;

        private bool isSpinning;
        private Action onStateChanged;

        public void BuildForEditorScene(
            Transform canvasRoot,
            Sprite cardSprite,
            Sprite pillSprite,
            Sprite spinWheelSprite,
            Sprite pointerSprite,
            TMP_FontAsset font)
        {
            Transform oldSpin = canvasRoot.Find("SpinnerModalOverlay");
            if (oldSpin != null) DestroyImmediate(oldSpin.gameObject);
            Transform oldShield = canvasRoot.Find("ShieldModalOverlay");
            if (oldShield != null) DestroyImmediate(oldShield.gameObject);

            Sprite wheel = spinWheelSprite != null ? spinWheelSprite : GeometryMazeRuntimeSprites.GetSpinWheelSprite();
            Sprite pointer = pointerSprite != null ? pointerSprite : GeometryMazeRuntimeSprites.GetWheelPointerSprite();
            Sprite pill = pillSprite != null ? pillSprite : GeometryMazeRuntimeSprites.GetPillSprite();

            BuildSpinnerModal(canvasRoot, cardSprite, pill, wheel, pointer, font);
            BuildShieldModal(canvasRoot, cardSprite, pill, font);
        }

        public void Initialize(
            Transform canvasRoot,
            Sprite cardSprite,
            Sprite pillSprite,
            Sprite spinWheelSprite,
            Sprite pointerSprite,
            TMP_FontAsset font,
            Action stateChangedCallback)
        {
            onStateChanged = stateChangedCallback;
            Sprite wheel = spinWheelSprite != null ? spinWheelSprite : GeometryMazeRuntimeSprites.GetSpinWheelSprite();
            Sprite pointer = pointerSprite != null ? pointerSprite : GeometryMazeRuntimeSprites.GetWheelPointerSprite();
            Sprite pill = pillSprite != null ? pillSprite : GeometryMazeRuntimeSprites.GetPillSprite();

            if (spinnerModalRoot == null && canvasRoot != null)
            {
                Transform existing = canvasRoot.Find("SpinnerModalOverlay");
                if (existing != null) spinnerModalRoot = existing.gameObject;
            }
            if (spinnerModalRoot == null)
            {
                BuildSpinnerModal(canvasRoot, cardSprite, pill, wheel, pointer, font);
            }

            if (shieldModalRoot == null && canvasRoot != null)
            {
                Transform existing = canvasRoot.Find("ShieldModalOverlay");
                if (existing != null) shieldModalRoot = existing.gameObject;
            }
            if (shieldModalRoot == null)
            {
                BuildShieldModal(canvasRoot, cardSprite, pill, font);
            }

            BindModalCallbacks();
        }

        public void OpenSpinner()
        {
            if (spinnerModalRoot == null) return;
            RefreshSpinnerButtons();
            if (spinnerResultText != null) spinnerResultText.text = "Win Coins & Pit-Hole Shields!";
            spinnerModalRoot.SetActive(true);
            spinnerModalRoot.transform.SetAsLastSibling();
            GeometryMazeUIKit.PopOpenCard(spinnerCard);
        }

        public void OpenShieldShop()
        {
            if (shieldModalRoot == null) return;
            RefreshShieldModal();
            shieldModalRoot.SetActive(true);
            shieldModalRoot.transform.SetAsLastSibling();
            GeometryMazeUIKit.PopOpenCard(shieldCard);
        }

        public void CloseAll()
        {
            if (spinnerModalRoot != null) spinnerModalRoot.SetActive(false);
            if (shieldModalRoot != null) shieldModalRoot.SetActive(false);
        }

        private void BuildSpinnerModal(Transform canvasRoot, Sprite cardSprite, Sprite pillSprite, Sprite wheelSprite, Sprite pointerSprite, TMP_FontAsset font)
        {
            spinnerModalRoot = GeometryMazeUIKit.CreateFullScreenPanel(canvasRoot, "SpinnerModalOverlay");
            GeometryMazeUIKit.EnsureSubCanvas(spinnerModalRoot, needsRaycaster: true);
            Image dim = spinnerModalRoot.AddComponent<Image>();
            dim.color = new Color(0.06f, 0.09f, 0.16f, 0.62f);

            GameObject card = GeometryMazeUIKit.CreateCard(spinnerModalRoot.transform, "SpinnerCard", Vector2.zero, new Vector2(860f, 940f), cardSprite, GeometryMazeUIKit.PaperIvory, raycastTarget: true);
            spinnerCard = card.transform;

            GeometryMazeUIKit.CreateText(card.transform, "Title", "PROTRACTOR LUCKY SPIN", new Vector2(-42f, 396f), new Vector2(680f, 64f), 38f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            spinnerCloseBtn = GeometryMazeUIKit.CreateButton(card.transform, "CloseBtn", "X", new Vector2(362f, 396f), new Vector2(72f, 72f), pillSprite, GeometryMazeUIKit.CoralSpin, Color.white, 34f, font, out _);

            // 6-Slice Protractor Wheel + Rotating Labels (isolated in its own Sub-Canvas for silky 60fps spin!)
            GameObject wheelHolder = new GameObject("WheelContainer");
            wheelHolder.transform.SetParent(card.transform, false);
            RectTransform wrt = wheelHolder.AddComponent<RectTransform>();
            wrt.anchoredPosition = new Vector2(0f, 52f);
            wrt.sizeDelta = new Vector2(520f, 520f);
            GeometryMazeUIKit.EnsureSubCanvas(wheelHolder, needsRaycaster: false);
            Image wImg = wheelHolder.AddComponent<Image>();
            wImg.sprite = wheelSprite;
            wImg.preserveAspect = true;
            wImg.raycastTarget = false;
            wheelTransform = wheelHolder.transform;

            string[] shortLabels = { "+50", "+100", "+1 SLD", "+150", "+250", "500 MAX" };
            for (int i = 0; i < 6; i++)
            {
                float cwDeg = i * 60f;
                float rad = (90f - cwDeg) * Mathf.Deg2Rad;
                Vector2 labelPos = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 155f;
                TMP_Text lbl = GeometryMazeUIKit.CreateText(wheelHolder.transform, $"SliceLabel_{i}", shortLabels[i], labelPos, new Vector2(138f, 44f), 26f, i == 5 ? GeometryMazeUIKit.InkDark : Color.white, TextAlignmentOptions.Center, font);
                lbl.transform.localRotation = Quaternion.Euler(0f, 0f, -cwDeg);
            }

            // Crimson Top Compass Pointer
            GeometryMazeUIKit.CreateImage(card.transform, "WheelPointer", new Vector2(0f, 316f), new Vector2(72f, 84f), pointerSprite, Color.white, true);

            spinnerResultText = GeometryMazeUIKit.CreateText(card.transform, "ResultText", "Win Coins & Pit-Hole Shields!", new Vector2(0f, -248f), new Vector2(760f, 52f), 28f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Center, font);

            freeSpinBtn = GeometryMazeUIKit.CreateButton(card.transform, "FreeSpinBtn", "FREE SPIN", new Vector2(-196f, -356f), new Vector2(360f, 96f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 28f, font, out freeSpinLabel);

            adSpinBtn = GeometryMazeUIKit.CreateButton(card.transform, "AdSpinBtn", "WATCH AD SPIN", new Vector2(196f, -356f), new Vector2(360f, 96f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 26f, font, out _);

            spinnerModalRoot.SetActive(false);
        }

        private void BuildShieldModal(Transform canvasRoot, Sprite cardSprite, Sprite pillSprite, TMP_FontAsset font)
        {
            shieldModalRoot = GeometryMazeUIKit.CreateFullScreenPanel(canvasRoot, "ShieldModalOverlay");
            GeometryMazeUIKit.EnsureSubCanvas(shieldModalRoot, needsRaycaster: true);
            Image dim = shieldModalRoot.AddComponent<Image>();
            dim.color = new Color(0.06f, 0.09f, 0.16f, 0.62f);

            GameObject card = GeometryMazeUIKit.CreateCard(shieldModalRoot.transform, "ShieldCard", Vector2.zero, new Vector2(820f, 700f), cardSprite, GeometryMazeUIKit.PaperIvory, raycastTarget: true);
            shieldCard = card.transform;

            GeometryMazeUIKit.CreateText(card.transform, "Title", "PIT-HOLE REVIVE SHIELDS", new Vector2(-38f, 266f), new Vector2(640f, 60f), 36f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            shieldCloseBtn = GeometryMazeUIKit.CreateButton(card.transform, "CloseBtn", "X", new Vector2(342f, 266f), new Vector2(70f, 70f), pillSprite, GeometryMazeUIKit.CoralSpin, Color.white, 32f, font, out _);

            shieldCountText = GeometryMazeUIKit.CreateText(card.transform, "CountInfo", "YOU HAVE: 1 SHIELD\nSaves your ball if you fall in a Pit Hole!", new Vector2(0f, 152f), new Vector2(740f, 110f), 26f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font);

            buyShieldBtn = GeometryMazeUIKit.CreateButton(card.transform, "BuyShieldBtn", "BUY +1 SHIELD  •  100 COINS", new Vector2(0f, 10f), new Vector2(640f, 92f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 27f, font, out _);
            adShieldBtn = GeometryMazeUIKit.CreateButton(card.transform, "AdShieldBtn", "WATCH AD  •  FREE +1 SHIELD", new Vector2(0f, -110f), new Vector2(640f, 92f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 27f, font, out _);
            adCoinsBtn = GeometryMazeUIKit.CreateButton(card.transform, "AdCoinsBtn", "WATCH AD  •  +100 COINS", new Vector2(0f, -230f), new Vector2(640f, 88f), pillSprite, GeometryMazeUIKit.AmberSwitch, Color.white, 26f, font, out _);

            shieldModalRoot.SetActive(false);
        }

        private void BindModalCallbacks()
        {
            if (spinnerCloseBtn != null)
            {
                spinnerCloseBtn.onClick.RemoveAllListeners();
                spinnerCloseBtn.onClick.AddListener(() => { if (!isSpinning) { GeometryMazeAudio.PlayClick(); spinnerModalRoot.SetActive(false); } });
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
            if (shieldCloseBtn != null)
            {
                shieldCloseBtn.onClick.RemoveAllListeners();
                shieldCloseBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); shieldModalRoot.SetActive(false); });
            }
            if (buyShieldBtn != null)
            {
                buyShieldBtn.onClick.RemoveAllListeners();
                buyShieldBtn.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    if (GeometryMazeProgress.SpendCoins(100))
                    {
                        GeometryMazeProgress.AddShields(1);
                        GeometryMazeAudio.PlayGoalWin();
                        RefreshShieldModal();
                        onStateChanged?.Invoke();
                    }
                    else
                    {
                        shieldCountText.text = $"NEED 100 COINS (YOU HAVE {GeometryMazeProgress.Coins})\nWatch an Ad below for Free Shield or Coins!";
                    }
                });
            }
            if (adShieldBtn != null)
            {
                adShieldBtn.onClick.RemoveAllListeners();
                adShieldBtn.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    AdsManager.EnsureInstance().ShowRewarded(AdPlacement.HudFreeCoins, () =>
                    {
                        GeometryMazeProgress.AddShields(1);
                        GeometryMazeAudio.PlayGoalWin();
                        RefreshShieldModal();
                        onStateChanged?.Invoke();
                    });
                });
            }
            if (adCoinsBtn != null)
            {
                adCoinsBtn.onClick.RemoveAllListeners();
                adCoinsBtn.onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    AdsManager.EnsureInstance().ShowRewarded(AdPlacement.HudFreeCoins, () =>
                    {
                        GeometryMazeProgress.AddCoins(100);
                        GeometryMazeAudio.PlayPinPickup();
                        RefreshShieldModal();
                        onStateChanged?.Invoke();
                    });
                });
            }
        }

        private void RefreshShieldModal()
        {
            if (shieldCountText != null)
            {
                shieldCountText.text = $"SHIELDS: {GeometryMazeProgress.Shields}   •   COINS: {GeometryMazeProgress.Coins:N0}\nUse a Shield to respawn safely after falling into a pit!";
            }
        }

        private void RefreshSpinnerButtons()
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
            RefreshSpinnerButtons();
            if (spinnerResultText != null) spinnerResultText.text = "SPINNING...";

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

                int step = Mathf.FloorToInt(curZ / 60f);
                if (step != lastTickStep)
                {
                    lastTickStep = step;
                    GeometryMazeAudio.PlayClick();
                }

                yield return null;
            }

            if (wheelTransform != null)
            {
                wheelTransform.rotation = Quaternion.Euler(0f, 0f, startZ + totalDelta);
            }

            if (prize.coins > 0) GeometryMazeProgress.AddCoins(prize.coins);
            if (prize.shields > 0) GeometryMazeProgress.AddShields(prize.shields);

            GeometryMazeAudio.PlayGoalWin();
            GeometryMazeHaptics.TriggerSuccess();

            if (spinnerResultText != null)
            {
                spinnerResultText.text = $"WON {prize.label}!";
                spinnerResultText.transform.DOKill();
                spinnerResultText.transform.localScale = Vector3.one * 0.85f;
                spinnerResultText.transform.DOScale(1.1f, 0.28f).SetEase(Ease.OutBack).SetUpdate(true).OnComplete(() =>
                {
                    if (spinnerResultText != null) spinnerResultText.transform.DOScale(1f, 0.16f).SetUpdate(true);
                });
            }

            isSpinning = false;
            RefreshSpinnerButtons();
            onStateChanged?.Invoke();
        }
    }
}
