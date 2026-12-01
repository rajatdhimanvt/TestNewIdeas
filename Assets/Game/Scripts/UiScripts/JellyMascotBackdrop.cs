using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Animated Cosmic Galaxy Jelly Cat mascot backdrop powered by the BallMerge/UI/CosmicJellyWobble shader.
/// Sits behind menu UI panels without blocking interactive buttons, reacts smoothly to pointer gaze,
/// direct taps, theme palette changes, and celebration triggers.
/// </summary>
public class JellyMascotBackdrop : MonoBehaviour, IPointerDownHandler
{
    private enum CatMood
    {
        Cozy,
        Curious,
        GentleBounce,
        PlayfulWink,
        CozyPurr,
        TapBounce,
        Celebrate
    }

    private struct FloatingSparkle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float lifetime;
        public float maxLifetime;
        public float spinSpeed;
        public float baseScale;
        public Color baseColor;
    }

    private struct OrbitStar
    {
        public RectTransform rect;
        public Image image;
        public Vector2 basePos;
        public float phaseOffset;
        public float bobAmp;
        public float baseScale;
    }

    private static readonly Color InkDarkBrown = new Color32(44, 20, 12, 255); // #2C140C comic outline ink
    private static readonly Color RosyBlush = new Color(1.0f, 0.56f, 0.52f, 0.54f);
    private static readonly Color StarGold = new Color(1.0f, 0.87f, 0.38f, 1.0f);
    private static readonly Color StarCoral = new Color(1.0f, 0.62f, 0.48f, 0.96f);

    private static Sprite s_softGlowSprite;
    private static Sprite s_eyeButtonSprite;
    private static Sprite s_eyeWinkSprite;
    private static Sprite s_eyeCatchlightSprite;
    private static Sprite s_kittyMouthSprite;
    private static Sprite s_whiskerPairSprite;
    private static Sprite s_fourPointStarSprite;
    private static Sprite s_heartSprite;

    // Shader property IDs cached for zero-allocation frame updates
    private static readonly int PropWobbleAmp = Shader.PropertyToID("_WobbleAmp");
    private static readonly int PropWobbleSpeed = Shader.PropertyToID("_WobbleSpeed");
    private static readonly int PropSquishAmount = Shader.PropertyToID("_SquishAmount");
    private static readonly int PropCustomTime = Shader.PropertyToID("_CustomTime");
    private static readonly int PropAuroraColor = Shader.PropertyToID("_AuroraColor");
    private static readonly int PropRimGlowColor = Shader.PropertyToID("_RimGlowColor");
    private static readonly int PropCausticStrength = Shader.PropertyToID("_CausticStrength");
    private static readonly int PropRimStrength = Shader.PropertyToID("_RimStrength");
    private static readonly int PropSparkleStrength = Shader.PropertyToID("_SparkleStrength");
    private static readonly int PropThemeTintMix = Shader.PropertyToID("_ThemeTintMix");
    private static readonly int PropRippleStrength = Shader.PropertyToID("_RippleStrength");
    private static readonly int PropRipplePhase = Shader.PropertyToID("_RipplePhase");
    private static readonly int PropInteriorAlpha = Shader.PropertyToID("_InteriorAlpha");
    private static readonly int PropOutlineAlpha = Shader.PropertyToID("_OutlineAlpha");

    private CanvasGroup backdropCanvasGroup;
    private RectTransform rootRect;
    private RectTransform stageRect;
    private RectTransform squishRoot;
    private RectTransform shadowRect;
    private RectTransform auraRect;
    private RectTransform tailRect;
    private RectTransform faceRoot;

    private RectTransform eyeLeftAnchor;
    private RectTransform eyeRightAnchor;
    private RectTransform eyeLeftPupilRect;
    private RectTransform eyeRightPupilRect;
    private RectTransform eyeLeftSparkleRect;
    private RectTransform eyeRightSparkleRect;
    private Image eyeLeftImage;
    private Image eyeRightImage;
    private Image eyeLeftSparkleImg;
    private Image eyeRightSparkleImg;
    private Image eyeLeftWinkImg;
    private Image eyeRightWinkImg;

    private RectTransform blushLeftRect;
    private RectTransform blushRightRect;
    private Image blushLeftImg;
    private Image blushRightImg;

    private RectTransform whiskerLeftRect;
    private RectTransform whiskerRightRect;

    private RectTransform mouthRect;
    private Image mouthImage;
    private Sprite tongueMouthSprite;

    private Image shadowImage;
    private Image auraImage;
    private Image bodyImage;
    private Image tailImage;

    private Material bodyJellyMat;
    private Material tailJellyMat;
    private bool isInitialized;
    private bool interactiveTap = true;
    private float targetOpacity = 1.0f;
    private float visualScale = 1.0f;

    // Motion & damped jelly spring state
    private float phaseTime;
    private float moodTimer;
    private float nextMoodDuration = 4.6f;
    private CatMood currentMood = CatMood.Cozy;

    private float blinkTimer = 2.8f;
    private float blinkProgress = -1f;
    private bool pendingDoubleBlink;
    private bool winkLeftOnly;
    private bool winkRightOnly;

    private float jellyDisp;
    private float jellyVel;
    private float rippleEnergy;
    private float ripplePhase;
    private float whiskerTwitch;

    private Vector2 lookNormalized;
    private Vector2 targetLookNormalized;
    private Vector2 lookVelocity;
    private float idleGazeSwitchTimer = 2.6f;

    private Color currentAuroraColor = new Color(0.32f, 0.86f, 1.0f, 1f);
    private Color currentRimColor = new Color(0.86f, 0.56f, 1.0f, 1f);

    private readonly List<OrbitStar> orbitStars = new List<OrbitStar>(4);
    private readonly List<FloatingSparkle> activeParticles = new List<FloatingSparkle>(16);

    public static JellyMascotBackdrop AttachTo(
        Transform parent,
        Vector2 anchoredPosition,
        Vector2 size,
        float visualScale = 1f,
        float opacity = 0.94f,
        bool interactiveTap = true,
        int insertSiblingIndex = 1)
    {
        if (parent == null) return null;

        JellyMascotBackdrop existing = parent.GetComponentInChildren<JellyMascotBackdrop>(true);
        if (existing != null)
        {
            existing.Configure(anchoredPosition, size, visualScale, opacity, interactiveTap);
            if (insertSiblingIndex >= 0 && insertSiblingIndex < parent.childCount)
            {
                existing.transform.SetSiblingIndex(insertSiblingIndex);
            }
            return existing;
        }

        GameObject host = new GameObject("JellyMascotBackdrop");
        host.transform.SetParent(parent, false);
        RectTransform rt = host.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        if (insertSiblingIndex >= 0 && insertSiblingIndex <= parent.childCount)
        {
            host.transform.SetSiblingIndex(insertSiblingIndex);
        }

        JellyMascotBackdrop mascot = host.AddComponent<JellyMascotBackdrop>();
        mascot.BuildHierarchy();
        mascot.Configure(anchoredPosition, size, visualScale, opacity, interactiveTap);
        return mascot;
    }

    public void Configure(
        Vector2 anchoredPosition,
        Vector2 size,
        float newVisualScale = 1f,
        float newOpacity = 0.74f,
        bool allowInteractiveTap = true)
    {
        if (rootRect == null) rootRect = GetComponent<RectTransform>();
        if (rootRect != null)
        {
            rootRect.anchoredPosition = anchoredPosition;
            rootRect.sizeDelta = size;
        }

        visualScale = Mathf.Clamp(newVisualScale, 0.35f, 2.2f);
        targetOpacity = Mathf.Clamp01(newOpacity);
        interactiveTap = allowInteractiveTap;

        if (!isInitialized)
        {
            BuildHierarchy();
        }

        if (stageRect != null)
        {
            stageRect.localScale = Vector3.one * visualScale;
        }

        if (backdropCanvasGroup != null)
        {
            backdropCanvasGroup.alpha = targetOpacity;
            backdropCanvasGroup.interactable = false;
            backdropCanvasGroup.blocksRaycasts = interactiveTap;
        }

        if (bodyImage != null)
        {
            bodyImage.raycastTarget = interactiveTap;
        }
    }

    private void OnEnable()
    {
        ThemeManager.OnThemeChanged += HandleThemeChanged;
        ApplyThemePalette(instant: true);
    }

    private void OnDisable()
    {
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
    }

    private void OnDestroy()
    {
        if (bodyJellyMat != null)
        {
            Destroy(bodyJellyMat);
            bodyJellyMat = null;
        }

        if (tailJellyMat != null)
        {
            Destroy(tailJellyMat);
            tailJellyMat = null;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!interactiveTap) return;

        // Focus gaze briefly toward touch point in local stage coordinates
        if (stageRect != null && eventData != null)
        {
            Camera cam = eventData.pressEventCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRect, eventData.position, cam, out Vector2 localPt))
            {
                targetLookNormalized = new Vector2(
                    Mathf.Clamp(localPt.x / 280f, -1f, 1f),
                    Mathf.Clamp((localPt.y - 60f) / 220f, -0.8f, 0.8f));
                idleGazeSwitchTimer = 1.9f;
            }
        }

        TriggerTapReaction();
    }

    public void TriggerTapReaction()
    {
        currentMood = CatMood.TapBounce;
        moodTimer = 0f;
        nextMoodDuration = 1.85f;

        jellyVel = Mathf.Min(jellyVel, -0.58f);
        rippleEnergy = 0.85f;
        ripplePhase = 0f;
        whiskerTwitch = 0.75f;

        winkLeftOnly = false;
        winkRightOnly = Random.value > 0.35f;
        SpawnBurstParticles(4, includeHearts: true);

        GameEvents.OnPlaySFX?.Invoke("Click");
        HapticManager.Play(HapticType.Light);
    }

    public void TriggerCelebrateReaction()
    {
        currentMood = CatMood.Celebrate;
        moodTimer = 0f;
        nextMoodDuration = 2.6f;

        jellyVel = Mathf.Min(jellyVel, -0.72f);
        rippleEnergy = 1.0f;
        ripplePhase = 0f;
        whiskerTwitch = 0.9f;
        winkLeftOnly = false;
        winkRightOnly = false;

        SpawnBurstParticles(6, includeHearts: true);
    }

    private void BuildHierarchy()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (rootRect == null) rootRect = GetComponent<RectTransform>();
        backdropCanvasGroup = GetComponent<CanvasGroup>();
        if (backdropCanvasGroup == null)
        {
            backdropCanvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        backdropCanvasGroup.alpha = targetOpacity;
        backdropCanvasGroup.interactable = false;
        backdropCanvasGroup.blocksRaycasts = interactiveTap;

        Sprite bodySprite = Resources.Load<Sprite>("BallMerge/UI/JellyCat_Body");
        if (bodySprite == null) bodySprite = Resources.Load<Sprite>("BallMerge/UI/Jelly_GlassBody");

        Sprite tailSprite = Resources.Load<Sprite>("BallMerge/UI/JellyCat_Tail");
        tongueMouthSprite = Resources.Load<Sprite>("BallMerge/UI/Jelly_TongueMouth");

        Shader wobbleShader = Resources.Load<Shader>("BallMerge/Shaders/UI_CosmicJellyWobble");
        if (wobbleShader == null) wobbleShader = Shader.Find("BallMerge/UI/CosmicJellyWobble");

        if (wobbleShader != null)
        {
            bodyJellyMat = new Material(wobbleShader) { hideFlags = HideFlags.DontSave };
            bodyJellyMat.SetFloat(PropInteriorAlpha, 0.78f);
            bodyJellyMat.SetFloat(PropOutlineAlpha, 0.96f);

            tailJellyMat = new Material(wobbleShader) { hideFlags = HideFlags.DontSave };
            tailJellyMat.SetFloat(PropInteriorAlpha, 0.80f);
            tailJellyMat.SetFloat(PropOutlineAlpha, 0.96f);
        }

        // Centered stage box matching JellyCat proportions cleanly
        stageRect = CreateRect("CosmicCatStage", transform, Vector2.zero, new Vector2(820f, 760f));

        // 1. Subtle cosmic aura behind the cat silhouette (low alpha so menu stays readable)
        auraRect = CreateRect("CosmicAuraGlow", stageRect, new Vector2(0f, -15f), new Vector2(780f, 640f));
        auraImage = auraRect.gameObject.AddComponent<Image>();
        auraImage.sprite = GetSoftGlowSprite();
        auraImage.color = new Color(0.32f, 0.78f, 1.0f, 0.14f);
        auraImage.raycastTarget = false;

        // 2. Soft floor contact shadow directly beneath the jelly belly base
        shadowRect = CreateRect("GroundShadow", stageRect, new Vector2(0f, -312f), new Vector2(540f, 84f));
        shadowImage = shadowRect.gameObject.AddComponent<Image>();
        shadowImage.sprite = GetSoftGlowSprite();
        shadowImage.color = new Color(0.08f, 0.04f, 0.14f, 0.22f);
        shadowImage.raycastTarget = false;

        // 3. Squish root anchored at bottom base (uv.y ~ 0.16) so belly plumps naturally upward!
        //    JellyCat_Body is 945 x 991 -> 696 x 730 preserves exact aspect.
        squishRoot = CreateRect("JellySquishRoot", stageRect, new Vector2(0f, -238f), new Vector2(696f, 730f));
        squishRoot.pivot = new Vector2(0.5f, 0.16f);

        // 4. Striped Jelly Tail positioned cleanly at outer right hip to avoid double-alpha overlap behind body
        if (tailSprite != null)
        {
            tailRect = CreateRect("JellyCatTail", squishRoot, new Vector2(292f, -62f), new Vector2(204f, 288f));
            tailRect.pivot = new Vector2(0.18f, 0.12f);
            tailImage = tailRect.gameObject.AddComponent<Image>();
            tailImage.sprite = tailSprite;
            tailImage.preserveAspect = true;
            tailImage.raycastTarget = false;
            if (tailJellyMat != null) tailImage.material = tailJellyMat;
        }

        // 5. Cosmic Jelly Cat Loaf Body with shader wave + caustics + rim glow
        RectTransform bodyRect = CreateRect("JellyCatBody", squishRoot, Vector2.zero, Vector2.zero);
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = Vector2.zero;
        bodyRect.offsetMax = Vector2.zero;
        bodyImage = bodyRect.gameObject.AddComponent<Image>();
        bodyImage.sprite = bodySprite;
        bodyImage.preserveAspect = true;
        bodyImage.raycastTarget = interactiveTap;
        if (bodyJellyMat != null) bodyImage.material = bodyJellyMat;

        // 6. Face Overlay Root positioned at the blank cream forehead-to-cheek zone (uvY ~ 0.647 -> +107px)
        faceRoot = CreateRect("FaceRoot", squishRoot, new Vector2(0f, 107f), new Vector2(540f, 220f));

        // Rosy cheeks
        blushLeftRect = CreateRect("BlushLeft", faceRoot, new Vector2(-136f, -14f), new Vector2(68f, 38f));
        blushLeftImg = blushLeftRect.gameObject.AddComponent<Image>();
        blushLeftImg.sprite = GetSoftGlowSprite();
        blushLeftImg.color = RosyBlush;
        blushLeftImg.raycastTarget = false;

        blushRightRect = CreateRect("BlushRight", faceRoot, new Vector2(136f, -14f), new Vector2(68f, 38f));
        blushRightImg = blushRightRect.gameObject.AddComponent<Image>();
        blushRightImg.sprite = GetSoftGlowSprite();
        blushRightImg.color = RosyBlush;
        blushRightImg.raycastTarget = false;

        // Whiskers straddling left & right cheeks (mirrors cleanly along X)
        whiskerLeftRect = CreateRect("WhiskersLeft", faceRoot, new Vector2(-240f, -2f), new Vector2(96f, 68f));
        whiskerLeftRect.pivot = new Vector2(0.88f, 0.5f);
        whiskerLeftRect.localScale = new Vector3(-1f, 1f, 1f);
        Image wlImg = whiskerLeftRect.gameObject.AddComponent<Image>();
        wlImg.sprite = GetWhiskerPairSprite();
        wlImg.color = InkDarkBrown;
        wlImg.raycastTarget = false;

        whiskerRightRect = CreateRect("WhiskersRight", faceRoot, new Vector2(240f, -2f), new Vector2(96f, 68f));
        whiskerRightRect.pivot = new Vector2(0.88f, 0.5f);
        Image wrImg = whiskerRightRect.gameObject.AddComponent<Image>();
        wrImg.sprite = GetWhiskerPairSprite();
        wrImg.color = InkDarkBrown;
        wrImg.raycastTarget = false;

        // Cute button eyes (#2C140C) + tiny sparkle catchlights + happy ^ wink arcs
        BuildEye(faceRoot, "EyeLeft", new Vector2(-94f, 16f),
            out eyeLeftAnchor, out eyeLeftPupilRect, out eyeLeftSparkleRect,
            out eyeLeftImage, out eyeLeftSparkleImg, out eyeLeftWinkImg);
        BuildEye(faceRoot, "EyeRight", new Vector2(94f, 16f),
            out eyeRightAnchor, out eyeRightPupilRect, out eyeRightSparkleRect,
            out eyeRightImage, out eyeRightSparkleImg, out eyeRightWinkImg);

        // Classic :3 kitty mouth (swaps cleanly to happy tongue blep during celebration/hop)
        mouthRect = CreateRect("KittyMouth", faceRoot, new Vector2(0f, -14f), new Vector2(92f, 48f));
        mouthImage = mouthRect.gameObject.AddComponent<Image>();
        mouthImage.sprite = GetKittyMouthSprite();
        mouthImage.color = InkDarkBrown;
        mouthImage.preserveAspect = true;
        mouthImage.raycastTarget = false;

        // 7. Orbiting Cosmic 4-Point Sparkle Stars matching the floating star near left ear in reference
        AddOrbitStar(new Vector2(-232f, 224f), 46f, StarGold, 0.0f, 11f);
        AddOrbitStar(new Vector2(-282f, 168f), 26f, StarCoral, 1.7f, 8f);
        AddOrbitStar(new Vector2(246f, 198f), 32f, StarGold, 3.1f, 9f);

        ApplyThemePalette(instant: true);
    }

    private void BuildEye(
        RectTransform parent,
        string name,
        Vector2 pos,
        out RectTransform eyeAnchor,
        out RectTransform pupilRect,
        out RectTransform sparkleRect,
        out Image pupilImg,
        out Image sparkleImg,
        out Image winkImg)
    {
        eyeAnchor = CreateRect(name, parent, pos, new Vector2(54f, 54f));

        pupilRect = CreateRect("ButtonPupil", eyeAnchor, Vector2.zero, new Vector2(40f, 40f));
        pupilImg = pupilRect.gameObject.AddComponent<Image>();
        pupilImg.sprite = GetButtonEyeSprite();
        pupilImg.color = InkDarkBrown;
        pupilImg.raycastTarget = false;

        sparkleRect = CreateRect("Catchlight", pupilRect, new Vector2(-8f, 9f), new Vector2(12f, 12f));
        sparkleImg = sparkleRect.gameObject.AddComponent<Image>();
        sparkleImg.sprite = GetEyeCatchlightSprite();
        sparkleImg.color = new Color(1f, 0.99f, 0.96f, 0.92f);
        sparkleImg.raycastTarget = false;

        RectTransform winkRt = CreateRect("WinkArc", eyeAnchor, new Vector2(0f, 2f), new Vector2(48f, 34f));
        winkImg = winkRt.gameObject.AddComponent<Image>();
        winkImg.sprite = GetHappyWinkSprite();
        winkImg.color = InkDarkBrown;
        winkImg.preserveAspect = true;
        winkImg.raycastTarget = false;
        winkImg.gameObject.SetActive(false);
    }

    private void AddOrbitStar(Vector2 basePos, float size, Color tint, float phaseOffset, float bobAmp)
    {
        RectTransform rt = CreateRect("OrbitStar_" + orbitStars.Count, stageRect, basePos, new Vector2(size, size));
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = GetFourPointStarSprite();
        img.color = tint;
        img.raycastTarget = false;

        orbitStars.Add(new OrbitStar
        {
            rect = rt,
            image = img,
            basePos = basePos,
            phaseOffset = phaseOffset,
            bobAmp = bobAmp,
            baseScale = 1f
        });
    }

    private void Update()
    {
        if (!isInitialized) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        phaseTime += dt;

        UpdateMoodState(dt);
        UpdatePointerAndGaze(dt);
        UpdateBlinkAndWinks(dt);
        UpdateBodyPhysicsAndShader(dt);
        UpdateFaceAndTail(dt);
        UpdateOrbitStars(dt);
        UpdateFloatingParticles(dt);
    }

    private void UpdateMoodState(float dt)
    {
        moodTimer += dt;
        if (moodTimer < nextMoodDuration) return;

        moodTimer = 0f;
        winkLeftOnly = false;
        winkRightOnly = false;

        // Calm, cozy idle cadence (avoid frequent twitchy jumps)
        float r = Random.value;
        if (r < 0.42f)
        {
            currentMood = CatMood.Cozy;
            nextMoodDuration = Random.Range(4.2f, 6.2f);
        }
        else if (r < 0.62f)
        {
            currentMood = CatMood.Curious;
            nextMoodDuration = Random.Range(3.2f, 4.6f);
            whiskerTwitch = 0.45f;
        }
        else if (r < 0.78f)
        {
            currentMood = CatMood.GentleBounce;
            nextMoodDuration = Random.Range(2.4f, 3.2f);
            jellyVel = -0.34f; // One soft plush cushion squish-and-rise
        }
        else if (r < 0.90f)
        {
            currentMood = CatMood.PlayfulWink;
            nextMoodDuration = Random.Range(1.8f, 2.5f);
            winkRightOnly = Random.value > 0.5f;
            winkLeftOnly = !winkRightOnly;
        }
        else
        {
            currentMood = CatMood.CozyPurr;
            nextMoodDuration = Random.Range(3.2f, 4.4f);
            SpawnBurstParticles(2, includeHearts: true);
        }
    }

    private void UpdatePointerAndGaze(float dt)
    {
        // Only follow pointer gently if mouse is within the upper showcase zone; otherwise drift smoothly
        bool followedPointer = false;
        if (stageRect != null && Input.mousePresent)
        {
            Vector3 mp = Input.mousePosition;
            if (mp.x >= 0f && mp.y >= 0f && mp.x <= Screen.width && mp.y <= Screen.height)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRect, mp, null, out Vector2 localPt))
                {
                    if (Mathf.Abs(localPt.x) < 420f && localPt.y > -220f && localPt.y < 360f)
                    {
                        targetLookNormalized = new Vector2(
                            Mathf.Clamp(localPt.x / 360f, -0.85f, 0.85f),
                            Mathf.Clamp((localPt.y - 60f) / 300f, -0.55f, 0.55f));
                        followedPointer = true;
                    }
                }
            }
        }

        if (!followedPointer)
        {
            idleGazeSwitchTimer -= dt;
            if (idleGazeSwitchTimer <= 0f)
            {
                idleGazeSwitchTimer = Random.Range(2.4f, 4.5f);
                targetLookNormalized = new Vector2(Random.Range(-0.55f, 0.55f), Random.Range(-0.22f, 0.30f));
            }
        }

        lookNormalized = Vector2.SmoothDamp(lookNormalized, targetLookNormalized, ref lookVelocity, 0.28f, 4f, dt);
    }

    private void UpdateBlinkAndWinks(float dt)
    {
        if (blinkProgress >= 0f)
        {
            blinkProgress += dt * 6.5f;
            if (blinkProgress >= 1f)
            {
                blinkProgress = -1f;
                if (pendingDoubleBlink)
                {
                    pendingDoubleBlink = false;
                    blinkProgress = 0f;
                }
                else
                {
                    blinkTimer = Random.Range(2.6f, 5.2f);
                }
            }
        }
        else
        {
            blinkTimer -= dt;
            if (blinkTimer <= 0f)
            {
                blinkProgress = 0f;
                pendingDoubleBlink = Random.value < 0.20f;
            }
        }
    }

    private void UpdateBodyPhysicsAndShader(float dt)
    {
        // Smooth damped harmonic cushion oscillator (settled, rubber-jelly pudding feel without buzz)
        float springAcc = -72f * jellyDisp - 7.8f * jellyVel;
        jellyVel += springAcc * dt;
        jellyDisp = Mathf.Clamp(jellyDisp + jellyVel * dt, -0.14f, 0.14f);

        rippleEnergy = Mathf.MoveTowards(rippleEnergy, 0f, dt * 1.15f);
        ripplePhase += dt * 9.5f;
        whiskerTwitch = Mathf.MoveTowards(whiskerTwitch, 0f, dt * 1.25f);

        // Cohesive gentle breathing + smooth volume-preserving cushion squish
        float breathe = Mathf.Sin(phaseTime * 1.35f) * 0.022f;
        float purrSquat = currentMood == CatMood.CozyPurr ? -0.028f : 0f;
        float scaleY = Mathf.Clamp(1.0f + breathe + purrSquat + jellyDisp, 0.88f, 1.12f);
        float scaleX = 1.0f / Mathf.Max(0.88f, scaleY);

        // Subtle serene head sway (no chaotic multi-axis jerking)
        float gentleSway = Mathf.Sin(phaseTime * 0.95f) * 1.3f;
        float curiousTilt = currentMood == CatMood.Curious ? lookNormalized.x * -2.6f : lookNormalized.x * -1.2f;
        float bodyTilt = gentleSway + curiousTilt;

        // Soft vertical cushion lift only on positive spring rebound (stays planted at bottom!)
        float liftY = Mathf.Max(0f, jellyDisp) * 48f;

        if (squishRoot != null)
        {
            squishRoot.anchoredPosition = new Vector2(0f, -238f + liftY);
            squishRoot.localScale = new Vector3(scaleX, scaleY, 1f);
            squishRoot.localRotation = Quaternion.Euler(0f, 0f, bodyTilt);
        }

        if (shadowRect != null && shadowImage != null)
        {
            float shadowScale = Mathf.Clamp(1.0f - liftY * 0.004f + (scaleX - 1f) * 0.65f, 0.85f, 1.12f);
            shadowRect.localScale = new Vector3(shadowScale, 0.92f, 1f);
            Color sc = shadowImage.color;
            sc.a = Mathf.Clamp(0.22f - liftY * 0.002f, 0.12f, 0.24f);
            shadowImage.color = sc;
        }

        if (auraRect != null && auraImage != null)
        {
            float pulse = 1.0f + Mathf.Sin(phaseTime * 1.25f) * 0.032f + Mathf.Abs(jellyDisp) * 0.18f;
            auraRect.localScale = new Vector3(pulse, pulse, 1f);
            Color ac = Color.Lerp(currentAuroraColor, currentRimColor, 0.5f + 0.5f * Mathf.Sin(phaseTime * 0.85f));
            ac.a = 0.13f + Mathf.Abs(jellyDisp) * 0.22f;
            auraImage.color = ac;
        }

        // Feed calm, cohesive gelatin deformation uniforms to GPU shader
        float springMotion = Mathf.Clamp(Mathf.Abs(jellyVel) * 0.012f + Mathf.Abs(jellyDisp) * 0.015f, 0f, 0.009f);
        float liveWobbleAmp = 0.0022f + springMotion;
        float liveWobbleSpeed = 1.35f + Mathf.Min(1.2f, Mathf.Abs(jellyVel) * 1.8f);
        float liveSquish = Mathf.Clamp((1f - scaleY) * 0.45f, -0.14f, 0.14f);

        if (bodyJellyMat != null)
        {
            bodyJellyMat.SetFloat(PropCustomTime, phaseTime);
            bodyJellyMat.SetFloat(PropWobbleAmp, liveWobbleAmp);
            bodyJellyMat.SetFloat(PropWobbleSpeed, liveWobbleSpeed);
            bodyJellyMat.SetFloat(PropSquishAmount, liveSquish);
            bodyJellyMat.SetFloat(PropRippleStrength, rippleEnergy * 0.018f);
            bodyJellyMat.SetFloat(PropRipplePhase, ripplePhase);
            bodyJellyMat.SetColor(PropAuroraColor, currentAuroraColor);
            bodyJellyMat.SetColor(PropRimGlowColor, currentRimColor);
        }

        if (tailJellyMat != null)
        {
            tailJellyMat.SetFloat(PropCustomTime, phaseTime + 0.6f);
            tailJellyMat.SetFloat(PropWobbleAmp, liveWobbleAmp * 0.35f);
            tailJellyMat.SetFloat(PropWobbleSpeed, liveWobbleSpeed * 0.9f);
            tailJellyMat.SetFloat(PropSquishAmount, 0f);
            tailJellyMat.SetFloat(PropRippleStrength, 0f);
            tailJellyMat.SetColor(PropAuroraColor, currentAuroraColor);
            tailJellyMat.SetColor(PropRimGlowColor, currentRimColor);
        }

        // Lock FaceRoot strictly to the shader's smooth uvY=0.647 shift (no extra floating slide!)
        if (faceRoot != null)
        {
            float tNorm = Mathf.Clamp01((0.647f - 0.10f) / 0.72f);
            float hWeight = tNorm * tNorm * (3f - 2f * tNorm);
            float shaderWaveX = Mathf.Sin(0.647f * 1.8f - phaseTime * liveWobbleSpeed) * liveWobbleAmp * hWeight;
            float shaderWaveY = Mathf.Cos(0.5f * 1.3f + phaseTime * (liveWobbleSpeed * 0.78f)) * (liveWobbleAmp * 0.45f) * hWeight;
            Vector2 shaderLock = new Vector2(-shaderWaveX * 696f, -shaderWaveY * 730f);
            faceRoot.anchoredPosition = new Vector2(0f, 107f) + shaderLock;
        }
    }

    private void UpdateFaceAndTail(float dt)
    {
        // Tail wagging: graceful calm cat tail sweep, livelier during celebrate/tap
        if (tailRect != null)
        {
            bool excited = currentMood == CatMood.Celebrate || currentMood == CatMood.TapBounce || currentMood == CatMood.GentleBounce;
            float wagSpeed = excited ? 3.4f : 1.55f;
            float wagAmp = excited ? 12.5f : 7.5f;
            float tailAngle = Mathf.Sin(phaseTime * wagSpeed) * wagAmp;
            tailRect.localRotation = Quaternion.Euler(0f, 0f, tailAngle);
        }

        // Eyelids / happy ^ ^ arcs vs blinking button eyes
        bool allHappyWink = currentMood == CatMood.CozyPurr || currentMood == CatMood.Celebrate || currentMood == CatMood.GentleBounce;
        float blinkScaleY = 1f;
        if (blinkProgress >= 0f)
        {
            blinkScaleY = Mathf.Max(0.12f, Mathf.Abs(Mathf.Cos(blinkProgress * Mathf.PI)));
        }

        UpdateSingleEye(
            eyeLeftAnchor, eyeLeftPupilRect, eyeLeftSparkleRect,
            eyeLeftImage, eyeLeftSparkleImg, eyeLeftWinkImg,
            showWink: allHappyWink || winkLeftOnly,
            blinkScaleY: blinkScaleY);

        UpdateSingleEye(
            eyeRightAnchor, eyeRightPupilRect, eyeRightSparkleRect,
            eyeRightImage, eyeRightSparkleImg, eyeRightWinkImg,
            showWink: allHappyWink || winkRightOnly,
            blinkScaleY: blinkScaleY);

        // Gentle calm whisker breathing sway
        float twitchWave = Mathf.Sin(phaseTime * 1.6f) * 1.4f + Mathf.Sin(phaseTime * 9.5f) * whiskerTwitch * 3.2f;
        if (whiskerLeftRect != null)
        {
            whiskerLeftRect.localRotation = Quaternion.Euler(0f, 0f, -twitchWave);
        }
        if (whiskerRightRect != null)
        {
            whiskerRightRect.localRotation = Quaternion.Euler(0f, 0f, twitchWave);
        }

        // Rosy blush warms gently when purring / celebrating
        if (blushLeftImg != null && blushRightImg != null)
        {
            float blushAlpha = (allHappyWink || currentMood == CatMood.TapBounce) ? 0.66f : 0.44f;
            Color bc = RosyBlush;
            bc.a = blushAlpha;
            blushLeftImg.color = bc;
            blushRightImg.color = bc;
        }

        // Swap smoothly between :3 kitty smile and playful open tongue blep on big happy moments
        if (mouthImage != null && mouthRect != null)
        {
            bool showTongue = tongueMouthSprite != null &&
                              (currentMood == CatMood.Celebrate ||
                               (currentMood == CatMood.TapBounce && moodTimer < 0.85f));
            if (showTongue)
            {
                if (mouthImage.sprite != tongueMouthSprite)
                {
                    mouthImage.sprite = tongueMouthSprite;
                    mouthImage.color = Color.white;
                    mouthRect.sizeDelta = new Vector2(74f, 60f);
                    mouthRect.anchoredPosition = new Vector2(0f, -18f);
                }
            }
            else
            {
                Sprite kitty = GetKittyMouthSprite();
                if (mouthImage.sprite != kitty)
                {
                    mouthImage.sprite = kitty;
                    mouthImage.color = InkDarkBrown;
                    mouthRect.sizeDelta = new Vector2(92f, 48f);
                    mouthRect.anchoredPosition = new Vector2(0f, -14f);
                }
            }
        }
    }

    private void UpdateSingleEye(
        RectTransform eyeAnchor,
        RectTransform pupilRect,
        RectTransform sparkleRect,
        Image pupilImg,
        Image sparkleImg,
        Image winkImg,
        bool showWink,
        float blinkScaleY)
    {
        if (eyeAnchor == null) return;

        eyeAnchor.anchoredPosition = new Vector2(
            eyeAnchor.name.Contains("Left") ? -94f : 94f,
            16f) + lookNormalized * new Vector2(6f, 3f);

        if (winkImg != null) winkImg.gameObject.SetActive(showWink);
        if (pupilImg != null) pupilImg.gameObject.SetActive(!showWink);
        if (sparkleImg != null) sparkleImg.gameObject.SetActive(!showWink && blinkScaleY > 0.45f);

        if (!showWink && pupilRect != null)
        {
            pupilRect.localScale = new Vector3(1f + (1f - blinkScaleY) * 0.10f, blinkScaleY, 1f);
            if (sparkleRect != null)
            {
                sparkleRect.anchoredPosition = new Vector2(-8f, 9f) + lookNormalized * new Vector2(2f, 1.5f);
            }
        }
    }

    private void UpdateOrbitStars(float dt)
    {
        float liftOffset = Mathf.Max(0f, jellyDisp) * 14f;
        for (int i = 0; i < orbitStars.Count; i++)
        {
            OrbitStar st = orbitStars[i];
            if (st.rect == null || st.image == null) continue;

            float t = phaseTime + st.phaseOffset;
            st.rect.anchoredPosition = st.basePos + new Vector2(
                Mathf.Cos(t * 0.75f) * 4f,
                Mathf.Sin(t * 1.25f) * st.bobAmp + liftOffset);
            st.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 10f);

            float twinkle = 0.86f + 0.16f * Mathf.Sin(t * 2.1f) + Mathf.Abs(jellyDisp) * 0.28f;
            st.rect.localScale = Vector3.one * (st.baseScale * twinkle);
        }
    }

    private void SpawnBurstParticles(int count, bool includeHearts)
    {
        if (stageRect == null) return;

        for (int i = 0; i < count; i++)
        {
            if (activeParticles.Count >= 18) break;

            bool isHeart = includeHearts && (i % 2 == 0);
            GameObject go = new GameObject(isHeart ? "JellyHeartFX" : "JellyStarFX");
            go.transform.SetParent(stageRect, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(Random.Range(-210f, 210f), Random.Range(40f, 230f));
            float sz = isHeart ? Random.Range(32f, 44f) : Random.Range(24f, 38f);
            rt.sizeDelta = new Vector2(sz, sz);

            Image img = go.AddComponent<Image>();
            img.sprite = isHeart ? GetHeartSprite() : GetFourPointStarSprite();
            img.raycastTarget = false;
            Color col = isHeart
                ? new Color(1.0f, 0.56f, 0.68f, 0.96f)
                : (i % 3 == 0 ? StarGold : currentAuroraColor);
            img.color = col;

            activeParticles.Add(new FloatingSparkle
            {
                rect = rt,
                image = img,
                velocity = new Vector2(Random.Range(-65f, 65f), Random.Range(95f, 165f)),
                lifetime = 0f,
                maxLifetime = Random.Range(0.9f, 1.35f),
                spinSpeed = Random.Range(-110f, 110f),
                baseScale = 1f,
                baseColor = col
            });
        }
    }

    private void UpdateFloatingParticles(float dt)
    {
        for (int i = activeParticles.Count - 1; i >= 0; i--)
        {
            FloatingSparkle p = activeParticles[i];
            p.lifetime += dt;
            if (p.lifetime >= p.maxLifetime || p.rect == null || p.image == null)
            {
                if (p.rect != null) Destroy(p.rect.gameObject);
                activeParticles.RemoveAt(i);
                continue;
            }

            float norm = p.lifetime / p.maxLifetime;
            p.rect.anchoredPosition += p.velocity * dt;
            p.velocity.y += 28f * dt;
            p.rect.Rotate(0f, 0f, p.spinSpeed * dt);

            float popScale = norm < 0.2f ? Mathf.Lerp(0.3f, 1.15f, norm / 0.2f) : Mathf.Lerp(1.15f, 0.5f, (norm - 0.2f) / 0.8f);
            p.rect.localScale = Vector3.one * (p.baseScale * popScale);

            Color c = p.baseColor;
            c.a = Mathf.Clamp01((1f - norm) * 1.4f);
            p.image.color = c;
        }
    }

    private void HandleThemeChanged(ThemeDataSO _)
    {
        ApplyThemePalette(instant: false);
    }

    private void ApplyThemePalette(bool instant)
    {
        ThemeDataSO theme = ThemeManager.HasInstance ? ThemeManager.Instance.CurrentTheme : null;
        if (theme != null)
        {
            currentAuroraColor = Color.Lerp(theme.wallColor, new Color(0.32f, 0.90f, 1.0f, 1f), 0.50f);
            currentAuroraColor.a = 1f;
            currentRimColor = Color.Lerp(theme.dangerLineColor, new Color(0.86f, 0.56f, 1.0f, 1f), 0.55f);
            currentRimColor.a = 1f;
        }
        else
        {
            currentAuroraColor = new Color(0.32f, 0.88f, 1.0f, 1f);
            currentRimColor = new Color(0.86f, 0.58f, 1.0f, 1f);
        }

        if (instant && bodyJellyMat != null)
        {
            bodyJellyMat.SetColor(PropAuroraColor, currentAuroraColor);
            bodyJellyMat.SetColor(PropRimGlowColor, currentRimColor);
        }
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    // -------------------------------------------------------------------------
    // Crisp Anti-Aliased Procedural Vector Sprites (cached statically once)
    // -------------------------------------------------------------------------

    private static Sprite GetSoftGlowSprite()
    {
        if (s_softGlowSprite != null) return s_softGlowSprite;
        const int sz = 128;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x + 0.5f) / sz * 2f - 1f;
                float ny = (y + 0.5f) / sz * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_softGlowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_softGlowSprite;
    }

    private static Sprite GetButtonEyeSprite()
    {
        if (s_eyeButtonSprite != null) return s_eyeButtonSprite;
        const int sz = 96;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x + 0.5f) / sz * 2f - 1f;
                float ny = (y + 0.5f) / sz * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01((0.90f - d) * 28f);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_eyeButtonSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_eyeButtonSprite;
    }

    private static Sprite GetEyeCatchlightSprite()
    {
        if (s_eyeCatchlightSprite != null) return s_eyeCatchlightSprite;
        const int sz = 48;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = (x + 0.5f) / sz * 2f - 1f;
                float ny = (y + 0.5f) / sz * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01((0.86f - d) * 14f);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_eyeCatchlightSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_eyeCatchlightSprite;
    }

    private static Sprite GetHappyWinkSprite()
    {
        if (s_eyeWinkSprite != null) return s_eyeWinkSprite;
        const int w = 128;
        const int h = 96;
        Texture2D tex = CreateTex(w, h);
        Color[] px = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w * 2f - 1f; // -1..1
                float ny = (y + 0.5f) / h * 2f - 1f; // -1..1

                // Smooth upward curved ^ arc sampled along x in [-0.72..0.72]
                float minDist = 99f;
                for (int s = 0; s <= 40; s++)
                {
                    float sx = Mathf.Lerp(-0.70f, 0.70f, s / 40f);
                    float sy = 0.40f - sx * sx * 1.15f;
                    float dx = nx - sx;
                    float dy = ny - sy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < minDist) minDist = dist;
                }

                float a = Mathf.Clamp01((0.145f - minDist) * 28f);
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_eyeWinkSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return s_eyeWinkSprite;
    }

    private static Sprite GetKittyMouthSprite()
    {
        if (s_kittyMouthSprite != null) return s_kittyMouthSprite;
        const int w = 192;
        const int h = 104;
        Texture2D tex = CreateTex(w, h);
        Color[] px = new Color[w * h];

        // Symmetric ':3' kitty mouth constructed via mirrored rounded U-lobe meeting cleanly at center
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float ax = Mathf.Abs(((x + 0.5f) / w * 2f - 1f) * 1.85f);
                float ny = (y + 0.5f) / h * 2f - 1f;

                float minDist = 99f;
                const float cx = 0.56f;
                const float cy = 0.14f;
                for (int s = 0; s <= 48; s++)
                {
                    float t = s / 48f;
                    float ang = Mathf.Lerp(Mathf.PI + 0.08f, -0.38f, t);
                    float pxPt = cx + Mathf.Cos(ang) * 0.56f;
                    float pyPt = cy - Mathf.Sin(ang) * 0.58f;
                    float dx = ax - pxPt;
                    float dy = ny - pyPt;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < minDist) minDist = dist;
                }

                float a = Mathf.Clamp01((0.155f - minDist) * 26f);
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_kittyMouthSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return s_kittyMouthSprite;
    }

    private static Sprite GetWhiskerPairSprite()
    {
        if (s_whiskerPairSprite != null) return s_whiskerPairSprite;
        const int w = 160;
        const int h = 112;
        Texture2D tex = CreateTex(w, h);
        Color[] px = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = ((x + 0.5f) / w * 2f - 1f) * 1.42f;
                float ny = (y + 0.5f) / h * 2f - 1f;

                float minDist = 99f;
                for (int s = 0; s <= 32; s++)
                {
                    float t = s / 32f;
                    // Upper whisker curving slightly upward rightward
                    float ux = Mathf.Lerp(-0.95f, 1.05f, t);
                    float uy = 0.26f + t * 0.28f - t * t * 0.08f;
                    float du = Mathf.Sqrt((nx - ux) * (nx - ux) + (ny - uy) * (ny - uy));
                    if (du < minDist) minDist = du;

                    // Lower whisker curving slightly downward rightward
                    float lx = Mathf.Lerp(-0.98f, 1.02f, t);
                    float ly = -0.22f - t * 0.20f - t * t * 0.06f;
                    float dl = Mathf.Sqrt((nx - lx) * (nx - lx) + (ny - ly) * (ny - ly));
                    if (dl < minDist) minDist = dl;
                }

                float a = Mathf.Clamp01((0.115f - minDist) * 28f);
                px[y * w + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_whiskerPairSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return s_whiskerPairSprite;
    }

    private static Sprite GetFourPointStarSprite()
    {
        if (s_fourPointStarSprite != null) return s_fourPointStarSprite;
        const int sz = 128;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = Mathf.Abs((x + 0.5f) / sz * 2f - 1f);
                float ny = Mathf.Abs((y + 0.5f) / sz * 2f - 1f);
                // Crisp astroid / 4-point sparkle star SDF
                float d = Mathf.Pow(nx, 0.55f) + Mathf.Pow(ny, 0.55f);
                float a = Mathf.Clamp01((0.92f - d) * 16f);
                float core = Mathf.Clamp01((0.55f - d) * 3f);
                Color col = Color.Lerp(new Color(1f, 0.85f, 0.42f, a), new Color(1f, 0.99f, 0.88f, a), core);
                px[y * sz + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_fourPointStarSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_fourPointStarSprite;
    }

    private static Sprite GetHeartSprite()
    {
        if (s_heartSprite != null) return s_heartSprite;
        const int sz = 96;
        Texture2D tex = CreateTex(sz, sz);
        Color[] px = new Color[sz * sz];
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float nx = ((x + 0.5f) / sz * 2f - 1f) * 1.22f;
                float ny = ((y + 0.5f) / sz * 2f - 1f) * 1.22f + 0.15f;
                float aTerm = nx * nx + ny * ny - 1f;
                float implicitVal = aTerm * aTerm * aTerm - nx * nx * ny * ny * ny;
                float a = Mathf.Clamp01((-implicitVal) * 8f);
                px[y * sz + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        s_heartSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f);
        return s_heartSprite;
    }

    private static Texture2D CreateTex(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };
    }
}
