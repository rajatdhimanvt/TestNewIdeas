using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GeometryBoxMaze
{
    /// <summary>
    /// Modular UI component attached to LevelNode.prefab.
    /// Keeps all serialized hierarchy references intact across Prefab Mode edits
    /// so resizing circles, fonts, rings, or buttons in the prefab updates every node in the game.
    /// </summary>
    public class GeometryMazeLevelNodeItem : MonoBehaviour
    {
        [Header("Root")]
        public RectTransform rootRect;

        [Header("Compact Circle Stamp Elements")]
        public RectTransform compactRoot;
        public RectTransform compactShadowRect;
        public Image compactRim;
        public Image compactTray;
        public TMP_Text compactNum;
        public TMP_Text compactLock;
        public Image[] compactStars;
        public Button compactBtn;
        public GameObject compactPinBadge;
        public GameObject compactCrownBadge;
        public GameObject heroPinBadge;
        public GameObject heroCrownBadge;

        [Header("Active Hero Pop-Up Box Elements")]
        public RectTransform heroRoot;
        public Image heroHalo;
        public Transform dottedRingOuter;
        public DashedRingGraphic dottedRingGraphic;
        public Transform marblePivot;
        public Transform orbitBallTransform;
        public RectTransform cardShadowRect;
        public Image heroRim;
        public Image heroTray;
        public GameObject heroTagBg;
        public Image heroTagBgImg;
        public TMP_Text heroTag;
        public TMP_Text heroNum;
        public TMP_Text heroName;
        public Button heroBoxBtn;
        public Button heroPlayBtn;
        public RectTransform heroPlayBtnRect;
        public TMP_Text heroPlayLabel;

        public void BindLevelData(GeometryMazeLevelData lvl)
        {
            if (lvl == null) return;
            if (compactNum != null) compactNum.text = lvl.levelNumber.ToString();
            if (heroNum != null)
            {
                heroNum.text = lvl.levelNumber.ToString();
                heroNum.fontSize = 52f;
            }
            if (heroName != null)
            {
                heroName.text = lvl.levelName;
                heroName.enableAutoSizing = true;
                heroName.fontSizeMin = 15f;
                heroName.fontSizeMax = 21f;
            }
            if (heroTag != null) heroTag.fontSize = 18f;
            if (compactLock != null) compactLock.fontSize = 20f;
            if (heroRim != null) heroRim.color = lvl.outerFrameColor;
            if (heroTray != null) heroTray.color = lvl.trayColor;
            if (heroTagBgImg != null) heroTagBgImg.color = lvl.outerFrameColor;
        }

        public void ApplyVisualState(GeometryMazeLevelData lvl, bool unlocked, bool selected, int stars, string mechanicTag, float heroTargetScale = 1f)
        {
            if (lvl == null) return;

            if (compactRoot != null && compactRoot.gameObject.activeSelf == selected)
            {
                compactRoot.gameObject.SetActive(!selected);
            }
            if (heroRoot != null && heroRoot.gameObject.activeSelf != selected)
            {
                heroRoot.gameObject.SetActive(selected);
            }

            bool isCyber = GeometryMazeCosmetics.IsCyberUiActive;
            if (!selected)
            {
                Color lockedRim = isCyber ? new Color(0.18f, 0.34f, 0.56f, 1f) : new Color(0.58f, 0.64f, 0.72f, 1f);
                Color lockedTray = isCyber ? new Color(0.09f, 0.16f, 0.28f, 1f) : new Color(0.86f, 0.89f, 0.92f, 1f);
                Color lockedNum = isCyber ? new Color(0.60f, 0.76f, 0.94f, 1f) : GeometryMazeUIKit.InkMuted;

                if (compactRim != null) compactRim.color = unlocked ? lvl.outerFrameColor : lockedRim;
                if (compactTray != null) compactTray.color = unlocked ? lvl.trayColor : lockedTray;
                if (compactNum != null) compactNum.color = unlocked ? GeometryMazeUIKit.InkDark : lockedNum;
                if (compactLock != null && compactLock.gameObject.activeSelf == unlocked)
                {
                    compactLock.gameObject.SetActive(!unlocked);
                }
                if (compactStars != null)
                {
                    for (int s = 0; s < compactStars.Length; s++)
                    {
                        if (compactStars[s] == null) continue;
                        if (compactStars[s].gameObject.activeSelf != unlocked) compactStars[s].gameObject.SetActive(unlocked);
                        if (unlocked)
                        {
                            compactStars[s].color = s < stars ? GeometryMazeUIKit.GoldStar : new Color(0.45f, 0.52f, 0.62f, 0.35f);
                        }
                    }
                }
            }
            else
            {
                if (heroTagBg != null) heroTagBg.SetActive(!string.IsNullOrEmpty(mechanicTag));
                if (heroTag != null) heroTag.text = mechanicTag ?? string.Empty;
                transform.SetAsLastSibling();
                if (heroRoot != null) GeometryMazeUIKit.PopOpenCard(heroRoot, heroTargetScale);
                if (heroPlayBtn != null)
                {
                    heroPlayBtn.transform.localScale = Vector3.one;
                    if (Application.isPlaying)
                    {
                        heroPlayBtn.transform.DOKill();
                        heroPlayBtn.transform.DOScale(1.06f, 0.72f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(heroPlayBtn.gameObject);
                    }
                }
            }

            bool allPinsDone = unlocked && GeometryMazeProgress.HasAllPinsBadge(lvl.levelNumber);
            bool cleanCrownDone = unlocked && GeometryMazeProgress.HasCleanRunCrown(lvl.levelNumber);

            Sprite circle = GeometryMazeRuntimeSprites.GetCircleSprite();
            Transform compactParent = compactRoot != null ? (Transform)compactRoot : transform;

            if (allPinsDone && compactPinBadge == null)
            {
                Transform existing = compactParent.Find("AllPinsBadge");
                if (existing != null)
                {
                    compactPinBadge = existing.gameObject;
                }
                else
                {
                    GameObject badge = GeometryMazeUIKit.CreateCard(compactParent, "AllPinsBadge", new Vector2(46f, 44f), new Vector2(34f, 34f), circle, new Color(0.96f, 0.68f, 0.10f, 1f), false);
                    GeometryMazeUIKit.CreateImage(badge.transform, "Inner", Vector2.zero, new Vector2(24f, 24f), GeometryMazeRuntimeSprites.GetPinIconSprite(), Color.white, true, false);
                    compactPinBadge = badge;
                }
            }
            if (compactPinBadge != null)
            {
                bool showOnCompact = allPinsDone && !selected;
                if (compactPinBadge.activeSelf != showOnCompact) compactPinBadge.SetActive(showOnCompact);
            }

            if (cleanCrownDone && compactCrownBadge == null)
            {
                Transform existing = compactParent.Find("CleanCrownBadge");
                if (existing != null)
                {
                    compactCrownBadge = existing.gameObject;
                }
                else
                {
                    GameObject badge = GeometryMazeUIKit.CreateCard(compactParent, "CleanCrownBadge", new Vector2(-46f, 44f), new Vector2(34f, 34f), circle, new Color(0.10f, 0.64f, 0.44f, 1f), false);
                    GeometryMazeUIKit.CreateImage(badge.transform, "Crown", Vector2.zero, new Vector2(24f, 24f), GeometryMazeRuntimeSprites.GetCrownIconSprite(), Color.white, true, false);
                    compactCrownBadge = badge;
                }
            }
            if (compactCrownBadge != null)
            {
                bool showOnCompact = cleanCrownDone && !selected;
                if (compactCrownBadge.activeSelf != showOnCompact) compactCrownBadge.SetActive(showOnCompact);
            }

            Transform heroBadgeParent = heroRim != null ? heroRim.transform : (heroRoot != null ? (Transform)heroRoot : transform);
            if (allPinsDone && heroPinBadge == null)
            {
                Transform existing = heroBadgeParent.Find("HeroAllPinsBadge");
                if (existing != null) heroPinBadge = existing.gameObject;
                else
                {
                    GameObject badge = GeometryMazeUIKit.CreateCard(heroBadgeParent, "HeroAllPinsBadge", new Vector2(72f, 58f), new Vector2(34f, 34f), circle, new Color(0.96f, 0.68f, 0.10f, 1f), false);
                    GeometryMazeUIKit.CreateImage(badge.transform, "Inner", Vector2.zero, new Vector2(24f, 24f), GeometryMazeRuntimeSprites.GetPinIconSprite(), Color.white, true, false);
                    heroPinBadge = badge;
                }
            }
            if (heroPinBadge != null)
            {
                bool showOnHero = allPinsDone && selected;
                if (heroPinBadge.activeSelf != showOnHero) heroPinBadge.SetActive(showOnHero);
            }

            if (cleanCrownDone && heroCrownBadge == null)
            {
                Transform existing = heroBadgeParent.Find("HeroCleanCrownBadge");
                if (existing != null) heroCrownBadge = existing.gameObject;
                else
                {
                    GameObject badge = GeometryMazeUIKit.CreateCard(heroBadgeParent, "HeroCleanCrownBadge", new Vector2(-72f, 58f), new Vector2(34f, 34f), circle, new Color(0.10f, 0.64f, 0.44f, 1f), false);
                    GeometryMazeUIKit.CreateImage(badge.transform, "Crown", Vector2.zero, new Vector2(24f, 24f), GeometryMazeRuntimeSprites.GetCrownIconSprite(), Color.white, true, false);
                    heroCrownBadge = badge;
                }
            }
            if (heroCrownBadge != null)
            {
                bool showOnHero = cleanCrownDone && selected;
                if (heroCrownBadge.activeSelf != showOnHero) heroCrownBadge.SetActive(showOnHero);
            }
        }

        public void ApplyConfigOverrides(GeometryMazeMapConfig cfg, bool applyHeroScaleImmediately = false)
        {
            if (cfg == null) return;

            if (compactRoot != null)
            {
                Vector3 targetScale = Vector3.one * Mathf.Max(0.25f, cfg.compactCircleScale);
                if ((compactRoot.localScale - targetScale).sqrMagnitude > 0.0001f)
                {
                    compactRoot.localScale = targetScale;
                }

                if (cfg.overrideCompactCircleDiameter > 1f)
                {
                    float padRatio = 130f / 122f;
                    Vector2 badgeSz = new Vector2(cfg.overrideCompactCircleDiameter * padRatio, cfg.overrideCompactCircleDiameter * padRatio);
                    if ((compactRoot.sizeDelta - badgeSz).sqrMagnitude > 0.01f)
                    {
                        compactRoot.sizeDelta = badgeSz;
                    }
                }

                if (cfg.compactNumberFontSize > 1f && compactNum != null && !Mathf.Approximately(compactNum.fontSize, cfg.compactNumberFontSize))
                {
                    compactNum.fontSize = cfg.compactNumberFontSize;
                }
            }

            if (heroRoot != null && (!Application.isPlaying || applyHeroScaleImmediately))
            {
                Vector3 targetHeroScale = Vector3.one * Mathf.Max(0.25f, cfg.heroNodeScale);
                if ((heroRoot.localScale - targetHeroScale).sqrMagnitude > 0.0001f)
                {
                    heroRoot.localScale = targetHeroScale;
                }
            }

            if (cfg.controlPlayButtonFromConfig)
            {
                RectTransform playRt = heroPlayBtnRect != null ? heroPlayBtnRect : (heroPlayBtn != null ? heroPlayBtn.GetComponent<RectTransform>() : null);
                if (playRt != null)
                {
                    if ((playRt.anchoredPosition - cfg.playButtonOffset).sqrMagnitude > 0.01f)
                    {
                        playRt.anchoredPosition = cfg.playButtonOffset;
                    }
                    if ((playRt.sizeDelta - cfg.playButtonSize).sqrMagnitude > 0.01f)
                    {
                        playRt.sizeDelta = cfg.playButtonSize;
                    }
                }
                if (heroPlayLabel != null && !Mathf.Approximately(heroPlayLabel.fontSize, cfg.playButtonFontSize))
                {
                    heroPlayLabel.fontSize = cfg.playButtonFontSize;
                }
                if (heroPlayBtn != null && heroPlayBtn.targetGraphic is Image playImg && playImg.color != cfg.playButtonColor)
                {
                    playImg.color = cfg.playButtonColor;
                }
            }
        }

        public void StopPlayPulse()
        {
            if (heroPlayBtn != null)
            {
                if (Application.isPlaying) heroPlayBtn.transform.DOKill();
                heroPlayBtn.transform.localScale = Vector3.one;
            }
        }

        public static GeometryMazeLevelNodeItem CreateDefaultObject(
            Transform parent,
            Sprite circleSprite,
            Sprite starSprite,
            Sprite cardSprite,
            Sprite pillSprite,
            Sprite chromeBallSprite,
            TMP_FontAsset font)
        {
            GameObject root = new GameObject("LevelNode");
            if (parent != null) root.transform.SetParent(parent, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(260f, 260f);

            GeometryMazeLevelNodeItem item = root.AddComponent<GeometryMazeLevelNodeItem>();
            item.rootRect = rt;

            // 1. Compact Circular Tray Stamp (uses proportional stretch anchors so resizing CompactBadge scales circles cleanly)
            GameObject compact = new GameObject("CompactBadge");
            compact.transform.SetParent(root.transform, false);
            RectTransform crt = compact.AddComponent<RectTransform>();
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(130f, 130f);

            Image cShadow = CreateStretchedImage(compact.transform, "Shadow", new Vector2(0.023f, 0.023f), new Vector2(0.977f, 0.977f), new Vector2(4f, -7f), circleSprite, new Color(0f, 0f, 0f, 0.22f), true, false);
            Image cRim = CreateStretchedImage(compact.transform, "Rim", new Vector2(0.0308f, 0.0308f), new Vector2(0.9692f, 0.9692f), Vector2.zero, circleSprite, GeometryMazeUIKit.SkyAccent, true, true);
            Image cTray = CreateStretchedImage(compact.transform, "Tray", new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), Vector2.zero, circleSprite, new Color(0.79f, 0.91f, 0.98f, 1f), true, false);

            TMP_Text cNum = GeometryMazeUIKit.CreateText(compact.transform, "Num", "1", Vector2.zero, Vector2.zero, 48f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);
            PinStretch(cNum.rectTransform, new Vector2(0.13f, 0.36f), new Vector2(0.87f, 0.80f), Vector2.zero);

            TMP_Text cLock = GeometryMazeUIKit.CreateText(compact.transform, "Lock", "LOCK", Vector2.zero, Vector2.zero, 20f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font);
            PinStretch(cLock.rectTransform, new Vector2(0.16f, 0.20f), new Vector2(0.84f, 0.40f), Vector2.zero);

            Image[] cStars = new Image[3];
            for (int s = 0; s < 3; s++)
            {
                Image starImg = GeometryMazeUIKit.CreateImage(compact.transform, $"Star_{s}", new Vector2((s - 1) * 28f, 0f), new Vector2(28f, 28f), starSprite, GeometryMazeUIKit.GoldStar, true, raycastTarget: false);
                starImg.rectTransform.anchorMin = new Vector2(0.5f, 0.285f);
                starImg.rectTransform.anchorMax = new Vector2(0.5f, 0.285f);
                starImg.rectTransform.anchoredPosition = new Vector2((s - 1) * 28f, 0f);
                cStars[s] = starImg;
            }

            Button cBtn = cRim.gameObject.AddComponent<Button>();
            cBtn.targetGraphic = cRim;

            // 2. Hero Pop-Up Mini Geometry Box w/ Dashed Ring + Orbiting Marble + PLAY Button Below
            GameObject hero = new GameObject("HeroActiveNode");
            hero.transform.SetParent(root.transform, false);
            RectTransform hrt = hero.AddComponent<RectTransform>();
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(300f, 360f);

            Image heroHaloImg = GeometryMazeUIKit.CreateImage(hero.transform, "HeroHalo", Vector2.zero, new Vector2(216f, 216f), circleSprite, new Color(0.14f, 0.56f, 0.90f, 0.09f), true, raycastTarget: false);

            GameObject ringObj = new GameObject("DottedRingOuter");
            ringObj.transform.SetParent(hero.transform, false);
            RectTransform ringRt = ringObj.AddComponent<RectTransform>();
            ringRt.anchoredPosition = Vector2.zero;
            ringRt.sizeDelta = new Vector2(236f, 236f);
            var ringGraphic = ringObj.AddComponent<DashedRingGraphic>();
            ringGraphic.DashCount = 28;
            ringGraphic.DashFillRatio = 0.54f;
            ringGraphic.Thickness = 4.5f;
            ringGraphic.color = new Color(0.14f, 0.56f, 0.90f, 0.86f);
            ringGraphic.raycastTarget = false;

            GameObject orbitPivot = new GameObject("MarbleOrbitPivot");
            orbitPivot.transform.SetParent(hero.transform, false);
            orbitPivot.AddComponent<RectTransform>();
            Image orbitBall = GeometryMazeUIKit.CreateImage(orbitPivot.transform, "OrbitChromeBall", new Vector2(116f, 0f), new Vector2(34f, 34f), chromeBallSprite, Color.white, true, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(orbitBall.transform, "BallGlow", Vector2.zero, new Vector2(46f, 46f), circleSprite, new Color(1f, 1f, 1f, 0.35f), true, raycastTarget: false).transform.SetAsFirstSibling();

            GameObject cardShadowObj = GeometryMazeUIKit.CreateCard(hero.transform, "CardShadow", new Vector2(0f, -8f), new Vector2(164f, 148f), cardSprite, new Color(0f, 0f, 0f, 0.22f), raycastTarget: false);
            GameObject rimCard = GeometryMazeUIKit.CreateCard(hero.transform, "MiniBoxRim", Vector2.zero, new Vector2(164f, 146f), cardSprite, GeometryMazeUIKit.SkyAccent, raycastTarget: true);
            GameObject trayCard = GeometryMazeUIKit.CreateCard(rimCard.transform, "MiniBoxTray", Vector2.zero, new Vector2(144f, 126f), cardSprite, new Color(0.79f, 0.91f, 0.98f, 1f), raycastTarget: false);

            GeometryMazeUIKit.CreateImage(trayCard.transform, "MiniWall1", new Vector2(-40f, 40f), new Vector2(32f, 5f), pillSprite, new Color(1f, 1f, 1f, 0.58f), false, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(trayCard.transform, "MiniWall2", new Vector2(44f, 16f), new Vector2(5f, 26f), pillSprite, new Color(1f, 1f, 1f, 0.58f), false, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(trayCard.transform, "MiniGoal", new Vector2(46f, 42f), new Vector2(14f, 14f), circleSprite, GeometryMazeUIKit.EmeraldPlay, true, raycastTarget: false);
            GeometryMazeUIKit.CreateImage(trayCard.transform, "MiniPit", new Vector2(-46f, 14f), new Vector2(12f, 12f), circleSprite, new Color(0.75f, 0.16f, 0.18f, 0.85f), true, raycastTarget: false);

            GameObject tagBg = GeometryMazeUIKit.CreateCard(rimCard.transform, "MechanicTag", new Vector2(0f, 74f), new Vector2(134f, 32f), pillSprite, GeometryMazeUIKit.SkyAccent, raycastTarget: false);
            TMP_Text tagTxt = GeometryMazeUIKit.CreateText(tagBg.transform, "TagText", "", Vector2.zero, new Vector2(124f, 26f), 18f, Color.white, TextAlignmentOptions.Center, font);

            TMP_Text hNum = GeometryMazeUIKit.CreateText(trayCard.transform, "HeroNum", "1", new Vector2(0f, 12f), new Vector2(128f, 58f), 52f, GeometryMazeUIKit.InkDark, TextAlignmentOptions.Center, font);
            TMP_Text hName = GeometryMazeUIKit.CreateText(trayCard.transform, "HeroName", "Level", new Vector2(0f, -34f), new Vector2(140f, 34f), 20f, GeometryMazeUIKit.InkMuted, TextAlignmentOptions.Center, font);
            hName.enableAutoSizing = true;
            hName.fontSizeMin = 15f;
            hName.fontSizeMax = 21f;

            Button boxBtn = rimCard.AddComponent<Button>();
            boxBtn.targetGraphic = rimCard.GetComponent<Image>();

            Button playBtn = GeometryMazeUIKit.CreateButton(hero.transform, "PlayUnderRingBtn", "", new Vector2(0f, -162f), new Vector2(226f, 64f), pillSprite, GeometryMazeUIKit.EmeraldPlay, Color.white, 30f, font, out _);
            GameObject triObj = new GameObject("PlayIcon");
            triObj.transform.SetParent(playBtn.transform, false);
            RectTransform triRt = triObj.AddComponent<RectTransform>();
            triRt.anchoredPosition = new Vector2(-48f, 0f);
            triRt.sizeDelta = new Vector2(22f, 24f);
            var triGraphic = triObj.AddComponent<PlayTriangleGraphic>();
            triGraphic.color = Color.white;
            triGraphic.raycastTarget = false;
            TMP_Text playLbl = GeometryMazeUIKit.CreateText(playBtn.transform, "PlayLabel", "PLAY", new Vector2(14f, 0f), new Vector2(136f, 50f), 30f, Color.white, TextAlignmentOptions.Center, font);

            hero.SetActive(false);

            item.compactRoot = crt;
            item.compactShadowRect = cShadow.rectTransform;
            item.compactRim = cRim;
            item.compactTray = cTray;
            item.compactNum = cNum;
            item.compactLock = cLock;
            item.compactStars = cStars;
            item.compactBtn = cBtn;
            item.heroRoot = hrt;
            item.heroHalo = heroHaloImg;
            item.dottedRingOuter = ringObj.transform;
            item.dottedRingGraphic = ringGraphic;
            item.marblePivot = orbitPivot.transform;
            item.orbitBallTransform = orbitBall.transform;
            item.cardShadowRect = cardShadowObj.GetComponent<RectTransform>();
            item.heroRim = rimCard.GetComponent<Image>();
            item.heroTray = trayCard.GetComponent<Image>();
            item.heroTagBg = tagBg;
            item.heroTagBgImg = tagBg.GetComponent<Image>();
            item.heroTag = tagTxt;
            item.heroNum = hNum;
            item.heroName = hName;
            item.heroBoxBtn = boxBtn;
            item.heroPlayBtn = playBtn;
            item.heroPlayBtnRect = playBtn.GetComponent<RectTransform>();
            item.heroPlayLabel = playLbl;
            return item;
        }

        private static Image CreateStretchedImage(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredOffset,
            Sprite sprite,
            Color tint,
            bool preserveAspect,
            bool raycastTarget)
        {
            Image img = GeometryMazeUIKit.CreateImage(parent, name, anchoredOffset, Vector2.zero, sprite, tint, preserveAspect, raycastTarget);
            PinStretch(img.rectTransform, anchorMin, anchorMax, anchoredOffset);
            return img;
        }

        private static void PinStretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredOffset)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = anchoredOffset;
            rt.offsetMax = anchoredOffset;
        }
    }
}
