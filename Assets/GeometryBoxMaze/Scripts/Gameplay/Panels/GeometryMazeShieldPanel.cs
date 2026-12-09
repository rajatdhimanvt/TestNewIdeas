using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Manages the Pit-Hole Revive Shield modal panel with its own Inspector references
    /// and a visual Pit-Hole Rescue showcase explaining what Revive Shields do.
    /// </summary>
    public class GeometryMazeShieldPanel : MonoBehaviour
    {
        [Header("Shield Card & Controls")]
        [SerializeField] private Transform shieldCard;
        [SerializeField] private Transform heroRescueBanner;
        [SerializeField] private Transform shieldHeroEmblem;
        [SerializeField] private Image shieldCardBg;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text statusBannerText;
        [SerializeField] private Button closeBtn;
        [SerializeField] private Button buyShieldBtn;
        [SerializeField] private Button adShieldBtn;
        [SerializeField] private Button adCoinsBtn;

        private Action onStateChanged;
        private Action onCoinsChanged;
        private float animClock;
        private Vector2 heroEmblemBasePos;

        public void CacheMissingRefsFromHierarchy()
        {
            if (shieldCard == null) shieldCard = transform.Find("ShieldCard");
            if (shieldCard == null) return;

            if (shieldCardBg == null) shieldCardBg = shieldCard.GetComponent<Image>();
            if (titleLabel == null) titleLabel = shieldCard.Find("Title")?.GetComponent<TMP_Text>();
            if (heroRescueBanner == null) heroRescueBanner = shieldCard.Find("HeroRescueBanner");
            if (shieldHeroEmblem == null && heroRescueBanner != null)
            {
                shieldHeroEmblem = heroRescueBanner.Find("Diagram/ShieldIcon");
            }
            if (shieldHeroEmblem is RectTransform emRt)
            {
                heroEmblemBasePos = emRt.anchoredPosition;
            }

            if (closeBtn == null) closeBtn = shieldCard.Find("CloseBtn")?.GetComponent<Button>();
            if (countText == null) countText = shieldCard.Find("OwnedPill/CountInfo")?.GetComponent<TMP_Text>();
            if (statusBannerText == null) statusBannerText = shieldCard.Find("StatusHint")?.GetComponent<TMP_Text>();
            if (buyShieldBtn == null) buyShieldBtn = shieldCard.Find("BuyShieldBtn")?.GetComponent<Button>();
            if (adShieldBtn == null) adShieldBtn = shieldCard.Find("AdShieldBtn")?.GetComponent<Button>();
            if (adCoinsBtn == null) adCoinsBtn = shieldCard.Find("AdCoinsBtn")?.GetComponent<Button>();
        }

        public void BuildInTarget(
            Sprite cardSprite,
            Sprite pillSprite,
            TMP_FontAsset font,
            Sprite pitShieldIcon = null,
            Sprite holeSprite = null,
            Sprite chromeBallSprite = null)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GeometryMazeUIKit.DestroyObjectCompat(transform.GetChild(i).gameObject);
            }

            shieldCard = null;
            heroRescueBanner = null;
            shieldHeroEmblem = null;
            shieldCardBg = null;
            titleLabel = null;
            closeBtn = null;
            countText = null;
            statusBannerText = null;
            buyShieldBtn = null;
            adShieldBtn = null;
            adCoinsBtn = null;

            RectTransform rt = GeometryMazeUIKit.GetOrAddComponent<RectTransform>(gameObject);
            GeometryMazeUIKit.StretchRect(rt, 0f, 0f, 0f, 0f);
            GeometryMazeUIKit.EnsureSubCanvas(gameObject, needsRaycaster: true);

            Image dim = GeometryMazeUIKit.GetOrAddComponent<Image>(gameObject);
            dim.color = new Color(0.04f, 0.08f, 0.16f, 0.68f);

            GameObject card = GeometryMazeUIKit.CreateCard(transform, "ShieldCard", Vector2.zero, new Vector2(910f, 940f), cardSprite, GeometryMazeUIKit.PaperIvory, raycastTarget: true);
            shieldCard = card.transform;
            shieldCardBg = card.GetComponent<Image>();

            titleLabel = GeometryMazeUIKit.CreateText(card.transform, "Title", "PIT-HOLE REVIVE SHIELDS", new Vector2(-46f, 386f), new Vector2(700f, 64f), 40f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Left, font);
            closeBtn = GeometryMazeUIKit.CreateButton(card.transform, "CloseBtn", "X", new Vector2(376f, 386f), new Vector2(82f, 82f), pillSprite, GeometryMazeUIKit.CoralSpin, Color.white, 36f, font, out _);

            // Hero Rescue Banner visually explaining Pit-Hole Revive Shield
            GameObject banner = GeometryMazeUIKit.CreateCard(card.transform, "HeroRescueBanner", new Vector2(0f, 198f), new Vector2(824f, 260f), cardSprite, new Color(0.07f, 0.15f, 0.28f, 1f), raycastTarget: false);
            heroRescueBanner = banner.transform;

            GameObject diag = GeometryMazeUIKit.CreateFullScreenPanel(banner.transform, "Diagram");
            RectTransform dRt = diag.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.5f, 0.5f);
            dRt.anchorMax = new Vector2(0.5f, 0.5f);
            dRt.sizeDelta = new Vector2(220f, 220f);
            dRt.anchoredPosition = new Vector2(-282f, 0f);

            Sprite shieldSpr = pitShieldIcon != null ? pitShieldIcon : GeometryMazeRuntimeSprites.GetPitShieldIconSprite();
            if (holeSprite != null)
            {
                GeometryMazeUIKit.CreateImage(diag.transform, "PitHolePreview", new Vector2(0f, -54f), new Vector2(108f, 108f), holeSprite, Color.white, true, raycastTarget: false);
            }
            else
            {
                GeometryMazeUIKit.CreateImage(diag.transform, "PitHoleFallback", new Vector2(0f, -54f), new Vector2(96f, 96f), pillSprite, new Color(0.06f, 0.06f, 0.10f, 0.92f), true, raycastTarget: false);
            }

            if (chromeBallSprite != null)
            {
                GeometryMazeUIKit.CreateImage(diag.transform, "RescuedBallPreview", new Vector2(0f, 18f), new Vector2(64f, 64f), chromeBallSprite, Color.white, true, raycastTarget: false);
            }

            Image sImg = GeometryMazeUIKit.CreateImage(diag.transform, "ShieldIcon", new Vector2(0f, 16f), new Vector2(160f, 160f), shieldSpr, new Color(1f, 1f, 1f, 0.94f), true, raycastTarget: false);
            shieldHeroEmblem = sImg.transform;
            heroEmblemBasePos = new Vector2(0f, 16f);

            GeometryMazeUIKit.CreateText(banner.transform, "HeroHeading", "FELL IN A PIT? SAVE YOUR RUN!", new Vector2(114f, 66f), new Vector2(544f, 52f), 29f, new Color(0.40f, 0.94f, 1f, 1f), TextAlignmentOptions.Left, font);
            TMP_Text heroBody = GeometryMazeUIKit.CreateText(
                banner.transform,
                "HeroExplain",
                "Whenever your marble drops into a black Pit Hole, tap REVIVE SHIELD on Game Over to respawn right back in safe motion — no full level restart!",
                new Vector2(114f, -26f),
                new Vector2(544f, 128f),
                23f,
                new Color(0.90f, 0.95f, 1f, 0.95f),
                TextAlignmentOptions.Left,
                font);
            heroBody.textWrappingMode = TextWrappingModes.Normal;

            // Live inventory pill
            GameObject ownedPill = GeometryMazeUIKit.CreateCard(card.transform, "OwnedPill", new Vector2(0f, 18f), new Vector2(824f, 76f), pillSprite, new Color(0.90f, 0.95f, 1f, 1f), raycastTarget: false);
            GeometryMazeUIKit.ConfigureSlicedImage(ownedPill.GetComponent<Image>(), pillSprite, new Vector2(824f, 76f));
            GeometryMazeUIKit.CreateImage(ownedPill.transform, "MiniShield", new Vector2(-366f, 0f), new Vector2(46f, 46f), shieldSpr, Color.white, true, raycastTarget: false);
            countText = GeometryMazeUIKit.CreateText(ownedPill.transform, "CountInfo", "PIT SHIELDS: 1   •   COINS: 5,000", new Vector2(18f, 0f), new Vector2(730f, 56f), 28f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);

            statusBannerText = GeometryMazeUIKit.CreateText(card.transform, "StatusHint", "Stock up Revive Shields before hard Pit-Hole levels!", new Vector2(0f, -46f), new Vector2(810f, 42f), 22f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font);

            buyShieldBtn = GeometryMazeUIKit.CreateButton(card.transform, "BuyShieldBtn", "BUY +1 PIT-HOLE SHIELD   •   100 COINS", new Vector2(0f, -128f), new Vector2(780f, 96f), pillSprite, GeometryMazeUIKit.SkyAccent, Color.white, 29f, font, out _);
            adShieldBtn = GeometryMazeUIKit.CreateButton(card.transform, "AdShieldBtn", "WATCH AD   •   FREE +1 PIT-HOLE SHIELD", new Vector2(0f, -242f), new Vector2(780f, 96f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 29f, font, out _);
            adCoinsBtn = GeometryMazeUIKit.CreateButton(card.transform, "AdCoinsBtn", "WATCH AD   •   +100 FREE COINS", new Vector2(0f, -356f), new Vector2(780f, 92f), pillSprite, GeometryMazeUIKit.AmberSwitch, Color.white, 28f, font, out _);

            gameObject.SetActive(false);
        }

        public void Initialize(
            Sprite cardSprite,
            Sprite pillSprite,
            TMP_FontAsset font,
            Action stateChangedCallback,
            Action coinsAddedCallback = null,
            Sprite pitShieldIcon = null,
            Sprite holeSprite = null,
            Sprite chromeBallSprite = null)
        {
            onStateChanged = stateChangedCallback;
            onCoinsChanged = coinsAddedCallback;
            CacheMissingRefsFromHierarchy();

            bool needsRebuild = shieldCard == null
                                || heroRescueBanner == null
                                || countText == null
                                || (shieldCard as RectTransform)?.sizeDelta.y < 920f;
            if (needsRebuild)
            {
                BuildInTarget(cardSprite, pillSprite, font, pitShieldIcon, holeSprite, chromeBallSprite);
            }

            BindCallbacks();
            ApplyResponsiveLayout();
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy || shieldHeroEmblem == null) return;
            animClock += Time.unscaledDeltaTime;
            float bob = Mathf.Sin(animClock * 2.8f) * 7f;
            if (shieldHeroEmblem is RectTransform rt)
            {
                rt.anchoredPosition = heroEmblemBasePos + new Vector2(0f, bob);
                float pulse = 1f + Mathf.Sin(animClock * 3.4f) * 0.045f;
                rt.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        public void Open()
        {
            CacheMissingRefsFromHierarchy();
            animClock = 0f;
            RefreshModal();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            ApplyResponsiveLayout();
            GeometryMazeUIKit.PopOpenCard(shieldCard);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        public void RefreshModal()
        {
            bool isCyber = GeometryMazeCosmetics.IsCyberUiActive;
            if (shieldCardBg != null)
            {
                shieldCardBg.color = isCyber ? new Color(0.08f, 0.14f, 0.25f, 1f) : GeometryMazeUIKit.PaperIvory;
            }
            if (titleLabel != null)
            {
                titleLabel.color = isCyber ? new Color(0.45f, 0.94f, 1f, 1f) : GeometryMazeUIKit.InkDark;
            }
            if (statusBannerText != null)
            {
                statusBannerText.text = "Stock up Revive Shields before hard Pit-Hole levels!";
                statusBannerText.color = isCyber ? new Color(0.72f, 0.85f, 0.98f, 1f) : GeometryMazeUIKit.InkMuted;
            }
            if (countText != null)
            {
                countText.text = $"PIT SHIELDS: {GeometryMazeProgress.Shields}   •   COINS: {GeometryMazeProgress.Coins:N0}";
            }
        }

        public void ApplyResponsiveLayout()
        {
            if (gameObject.activeSelf && shieldCard != null)
            {
                GeometryMazeUIKit.FitCardToViewport(shieldCard, new Vector2(910f, 940f));
            }
        }

        private void BindCallbacks()
        {
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(() => { GeometryMazeAudio.PlayBackClick(); gameObject.SetActive(false); });
            }
            if (buyShieldBtn != null)
            {
                buyShieldBtn.onClick.RemoveAllListeners();
                buyShieldBtn.onClick.AddListener(() =>
                {
                    if (GeometryMazeProgress.SpendCoins(100))
                    {
                        GeometryMazeProgress.AddShields(1);
                        GeometryMazeAudio.PlayShopPurchase();
                        GeometryMazeHaptics.TriggerLightImpact();
                        RefreshModal();
                        if (statusBannerText != null)
                        {
                            statusBannerText.text = "+1 PIT-HOLE SHIELD ADDED!";
                            statusBannerText.color = GeometryMazeUIKit.EmeraldPlay;
                        }
                        onStateChanged?.Invoke();
                    }
                    else
                    {
                        GeometryMazeAudio.PlayErrorBuzz();
                        if (statusBannerText != null)
                        {
                            statusBannerText.text = $"NEED 100 COINS (YOU HAVE {GeometryMazeProgress.Coins}) — WATCH AD FOR FREE SHIELD!";
                            statusBannerText.color = GeometryMazeUIKit.CoralSpin;
                        }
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
                        GeometryMazeAudio.PlayGiftOpen();
                        GeometryMazeHaptics.TriggerLightImpact();
                        RefreshModal();
                        if (statusBannerText != null)
                        {
                            statusBannerText.text = "FREE +1 PIT-HOLE SHIELD CLAIMED!";
                            statusBannerText.color = GeometryMazeUIKit.EmeraldPlay;
                        }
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
                        RefreshModal();
                        if (statusBannerText != null)
                        {
                            statusBannerText.text = "+100 COINS ADDED!";
                            statusBannerText.color = GeometryMazeUIKit.AmberSwitch;
                        }
                        onCoinsChanged?.Invoke();
                        onStateChanged?.Invoke();
                    });
                });
            }
        }
    }
}
