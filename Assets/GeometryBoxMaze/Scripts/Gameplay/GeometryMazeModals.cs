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

        [SerializeField] private GameObject shopModalRoot;
        [SerializeField] private Transform shopCard;
        [SerializeField] private Button shopCloseBtn;
        [SerializeField] private TMP_Text shopCoinsText;
        [SerializeField] private TMP_Text shopStatusText;
        private readonly Button[] skinButtons = new Button[6];
        private readonly TMP_Text[] skinButtonLabels = new TMP_Text[6];
        private readonly Button[] themeButtons = new Button[4];
        private readonly TMP_Text[] themeButtonLabels = new TMP_Text[4];
        private Action<string> onToastMessage;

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
            Transform oldShop = canvasRoot.Find("CosmeticsShopOverlay");
            if (oldShop != null) DestroyImmediate(oldShop.gameObject);

            Sprite wheel = spinWheelSprite != null ? spinWheelSprite : GeometryMazeRuntimeSprites.GetSpinWheelSprite();
            Sprite pointer = pointerSprite != null ? pointerSprite : GeometryMazeRuntimeSprites.GetWheelPointerSprite();
            Sprite pill = pillSprite != null ? pillSprite : GeometryMazeRuntimeSprites.GetPillSprite();

            BuildSpinnerModal(canvasRoot, cardSprite, pill, wheel, pointer, font);
            BuildShieldModal(canvasRoot, cardSprite, pill, font);
            BuildShopModal(canvasRoot, cardSprite, pill, font);
        }

        public void Initialize(
            Transform canvasRoot,
            Sprite cardSprite,
            Sprite pillSprite,
            Sprite spinWheelSprite,
            Sprite pointerSprite,
            TMP_FontAsset font,
            Action stateChangedCallback,
            Action<string> toastCallback = null)
        {
            onStateChanged = stateChangedCallback;
            onToastMessage = toastCallback;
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

            if (shopModalRoot == null && canvasRoot != null)
            {
                Transform existing = canvasRoot.Find("CosmeticsShopOverlay");
                if (existing != null) shopModalRoot = existing.gameObject;
            }
            if (shopModalRoot == null)
            {
                BuildShopModal(canvasRoot, cardSprite, pill, font);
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

        public void OpenCosmeticsShop()
        {
            if (shopModalRoot == null) return;
            RefreshShopModal();
            shopModalRoot.SetActive(true);
            shopModalRoot.transform.SetAsLastSibling();
            GeometryMazeUIKit.PopOpenCard(shopCard);
        }

        public void CloseAll()
        {
            if (spinnerModalRoot != null) spinnerModalRoot.SetActive(false);
            if (shieldModalRoot != null) shieldModalRoot.SetActive(false);
            if (shopModalRoot != null) shopModalRoot.SetActive(false);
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

        private void BuildShopModal(Transform canvasRoot, Sprite cardSprite, Sprite pillSprite, TMP_FontAsset font)
        {
            shopModalRoot = GeometryMazeUIKit.CreateFullScreenPanel(canvasRoot, "CosmeticsShopOverlay");
            GeometryMazeUIKit.EnsureSubCanvas(shopModalRoot, needsRaycaster: true);
            Image dim = shopModalRoot.AddComponent<Image>();
            dim.color = new Color(0.06f, 0.09f, 0.16f, 0.65f);

            GameObject card = GeometryMazeUIKit.CreateCard(shopModalRoot.transform, "ShopCard", Vector2.zero, new Vector2(920f, 1220f), cardSprite, GeometryMazeUIKit.PaperIvory, raycastTarget: true);
            shopCard = card.transform;

            GeometryMazeUIKit.CreateText(card.transform, "Title", "WORKSHOP • SKINS & BOXES", new Vector2(-42f, 540f), new Vector2(720f, 62f), 36f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            shopCloseBtn = GeometryMazeUIKit.CreateButton(card.transform, "CloseBtn", "X", new Vector2(390f, 540f), new Vector2(72f, 72f), pillSprite, GeometryMazeUIKit.CoralSpin, Color.white, 32f, font, out _);

            GameObject coinsPill = GeometryMazeUIKit.CreateCard(card.transform, "ShopCoinsPill", new Vector2(-210f, 466f), new Vector2(360f, 54f), pillSprite, new Color(0.86f, 0.96f, 0.89f, 1f), false);
            shopCoinsText = GeometryMazeUIKit.CreateText(coinsPill.transform, "Txt", "COINS: 100", Vector2.zero, new Vector2(320f, 44f), 25f, new Color(0.08f, 0.34f, 0.20f, 1f), TextAlignmentOptions.Center, font);
            shopStatusText = GeometryMazeUIKit.CreateText(card.transform, "StatusTxt", "Customize your Marble & Geometry Tray!", new Vector2(180f, 466f), new Vector2(450f, 48f), 22f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Right, font);

            GeometryMazeUIKit.CreateText(card.transform, "MarbleHeader", "MARBLE SKINS (3D ROLL SHADER & TRAIL)", new Vector2(0f, 404f), new Vector2(820f, 38f), 23f, GeometryMazeUIKit.SkyAccent, TextAlignmentOptions.Left, font);

            Sprite circle = GeometryMazeRuntimeSprites.GetDottedRingSprite();
            for (int i = 0; i < GeometryMazeCosmetics.MarbleSkins.Length && i < 6; i++)
            {
                var skin = GeometryMazeCosmetics.MarbleSkins[i];
                int col = i % 2;
                int row = i / 2;
                float px = col == 0 ? -212f : 212f;
                float py = 310f - row * 142f;

                GameObject tile = GeometryMazeUIKit.CreateCard(card.transform, $"SkinTile_{i}", new Vector2(px, py), new Vector2(404f, 124f), pillSprite, GeometryMazeUIKit.PaperChip, false);
                GeometryMazeUIKit.CreateImage(tile.transform, "SwatchBase", new Vector2(-148f, 0f), new Vector2(64f, 64f), null, skin.baseColor, false, false);
                GeometryMazeUIKit.CreateImage(tile.transform, "SwatchAcc", new Vector2(-148f, 0f), new Vector2(32f, 32f), circle, skin.accentColor, true, false);
                GeometryMazeUIKit.CreateText(tile.transform, "Name", skin.displayName, new Vector2(-8f, 26f), new Vector2(210f, 34f), 21f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);

                Button btn = GeometryMazeUIKit.CreateButton(tile.transform, "ActionBtn", "EQUIP", new Vector2(72f, -24f), new Vector2(198f, 52f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 20f, font, out TMP_Text lbl);
                skinButtons[i] = btn;
                skinButtonLabels[i] = lbl;
            }

            GeometryMazeUIKit.CreateText(card.transform, "ThemeHeader", "GEOMETRY BOX TRAY THEMES", new Vector2(0f, -92f), new Vector2(820f, 38f), 23f, GeometryMazeUIKit.AmberSwitch, TextAlignmentOptions.Left, font);

            for (int i = 0; i < GeometryMazeCosmetics.BoxThemes.Length && i < 4; i++)
            {
                var theme = GeometryMazeCosmetics.BoxThemes[i];
                int col = i % 2;
                int row = i / 2;
                float px = col == 0 ? -212f : 212f;
                float py = -194f - row * 148f;

                GameObject tile = GeometryMazeUIKit.CreateCard(card.transform, $"ThemeTile_{i}", new Vector2(px, py), new Vector2(404f, 128f), pillSprite, GeometryMazeUIKit.PaperChip, false);
                Color previewTray = theme.id == "classic_camlin" ? new Color(0.79f, 0.91f, 0.98f, 1f) : theme.trayTint;
                Color previewFrame = theme.id == "classic_camlin" ? new Color(0.18f, 0.47f, 0.76f, 1f) : theme.frameTint;
                GeometryMazeUIKit.CreateImage(tile.transform, "FrameSwatch", new Vector2(-148f, 0f), new Vector2(68f, 68f), null, previewFrame, false, false);
                GeometryMazeUIKit.CreateImage(tile.transform, "TraySwatch", new Vector2(-148f, 0f), new Vector2(42f, 42f), null, previewTray, false, false);
                GeometryMazeUIKit.CreateText(tile.transform, "Name", theme.displayName, new Vector2(-8f, 28f), new Vector2(210f, 36f), 20f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);

                Button btn = GeometryMazeUIKit.CreateButton(tile.transform, "ActionBtn", "EQUIP", new Vector2(72f, -24f), new Vector2(198f, 52f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 20f, font, out TMP_Text lbl);
                themeButtons[i] = btn;
                themeButtonLabels[i] = lbl;
            }

            shopModalRoot.SetActive(false);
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

            if (shopCloseBtn != null)
            {
                shopCloseBtn.onClick.RemoveAllListeners();
                shopCloseBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayClick(); shopModalRoot.SetActive(false); });
            }

            for (int i = 0; i < skinButtons.Length && i < GeometryMazeCosmetics.MarbleSkins.Length; i++)
            {
                int idx = i;
                if (skinButtons[idx] == null) continue;
                skinButtons[idx].onClick.RemoveAllListeners();
                skinButtons[idx].onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    if (GeometryMazeCosmetics.TryBuyOrEquipSkin(idx, out string msg))
                    {
                        GeometryMazeAudio.PlayGoalWin();
                        if (shopStatusText != null) shopStatusText.text = msg;
                        onToastMessage?.Invoke(msg);
                    }
                    else if (shopStatusText != null)
                    {
                        shopStatusText.text = msg;
                    }
                    RefreshShopModal();
                    onStateChanged?.Invoke();
                });
            }

            for (int i = 0; i < themeButtons.Length && i < GeometryMazeCosmetics.BoxThemes.Length; i++)
            {
                int idx = i;
                if (themeButtons[idx] == null) continue;
                themeButtons[idx].onClick.RemoveAllListeners();
                themeButtons[idx].onClick.AddListener(() =>
                {
                    GeometryMazeAudio.PlayClick();
                    if (GeometryMazeCosmetics.TryBuyOrEquipTheme(idx, out string msg))
                    {
                        GeometryMazeAudio.PlayGoalWin();
                        if (shopStatusText != null) shopStatusText.text = msg;
                        onToastMessage?.Invoke(msg);
                    }
                    else if (shopStatusText != null)
                    {
                        shopStatusText.text = msg;
                    }
                    RefreshShopModal();
                    onStateChanged?.Invoke();
                });
            }
        }

        private void RefreshShopModal()
        {
            if (shopCoinsText != null)
            {
                shopCoinsText.text = $"COINS: {GeometryMazeProgress.Coins:N0}";
            }

            string equippedSkin = GeometryMazeCosmetics.EquippedSkinId;
            for (int i = 0; i < skinButtons.Length && i < GeometryMazeCosmetics.MarbleSkins.Length; i++)
            {
                if (skinButtons[i] == null) continue;
                var skin = GeometryMazeCosmetics.MarbleSkins[i];
                bool unlocked = GeometryMazeCosmetics.IsSkinUnlocked(i);
                bool equipped = unlocked && skin.id == equippedSkin;

                Image bg = skinButtons[i].GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = equipped
                        ? GeometryMazeUIKit.EmeraldPlay
                        : (unlocked ? GeometryMazeUIKit.SkyAccent : GeometryMazeUIKit.AmberSwitch);
                }
                if (skinButtonLabels[i] != null)
                {
                    skinButtonLabels[i].text = equipped ? "EQUIPPED" : (unlocked ? "EQUIP" : $"{skin.price} COINS");
                }
            }

            string equippedTheme = GeometryMazeCosmetics.EquippedThemeId;
            for (int i = 0; i < themeButtons.Length && i < GeometryMazeCosmetics.BoxThemes.Length; i++)
            {
                if (themeButtons[i] == null) continue;
                var theme = GeometryMazeCosmetics.BoxThemes[i];
                bool unlocked = GeometryMazeCosmetics.IsThemeUnlocked(i);
                bool equipped = unlocked && theme.id == equippedTheme;

                Image bg = themeButtons[i].GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = equipped
                        ? GeometryMazeUIKit.EmeraldPlay
                        : (unlocked ? GeometryMazeUIKit.SkyAccent : GeometryMazeUIKit.AmberSwitch);
                }
                if (themeButtonLabels[i] != null)
                {
                    themeButtonLabels[i].text = equipped ? "EQUIPPED" : (unlocked ? "EQUIP" : $"{theme.price} COINS");
                }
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
