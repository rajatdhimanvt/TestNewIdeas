using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Interactive Cosmic Jelly Cat backdrop powered purely by a subdivided UI mesh vertex soft-body shader,
/// internal parallax nebula starfield, and morphing GPU SDF facial expressions.
/// </summary>
public class JellyMascotBackdrop : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerMoveHandler
{
    private enum CatMood
    {
        Cozy,
        CuriousL,
        CuriousR,
        PurrSmile,
        PlayfulWink,
        TapSquish,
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
        public Color baseColor;
    }

    private struct OrbitStar
    {
        public RectTransform rect;
        public Image image;
        public Vector2 basePos;
        public float phaseOffset;
        public float bobAmp;
    }

    private static readonly Vector2 BodyRectSize = new Vector2(696f, 730f);
    private static readonly Color StarGold = new Color(1.0f, 0.87f, 0.38f, 1.0f);
    private static readonly Color StarCoral = new Color(1.0f, 0.62f, 0.48f, 0.96f);

    private static Sprite s_softGlowSprite;
    private static Sprite s_fourPointStarSprite;
    private static Sprite s_heartSprite;

    // Shader property IDs cached cleanly
    private static readonly int PropCustomTime = Shader.PropertyToID("_CustomTime");
    private static readonly int PropRectSize = Shader.PropertyToID("_RectSize");
    private static readonly int PropSquishAmount = Shader.PropertyToID("_SquishAmount");
    private static readonly int PropSwayLean = Shader.PropertyToID("_SwayLean");
    private static readonly int PropEarPerkL = Shader.PropertyToID("_EarPerkL");
    private static readonly int PropEarPerkR = Shader.PropertyToID("_EarPerkR");

    private static readonly int PropPokeUV = Shader.PropertyToID("_PokeUV");
    private static readonly int PropPokeForce = Shader.PropertyToID("_PokeForce");
    private static readonly int PropPokeRipple = Shader.PropertyToID("_PokeRipple");
    private static readonly int PropPokePhase = Shader.PropertyToID("_PokePhase");
    private static readonly int PropPokeGlow = Shader.PropertyToID("_PokeGlow");

    private static readonly int PropIsTailMode = Shader.PropertyToID("_IsTailMode");
    private static readonly int PropTailSpeed = Shader.PropertyToID("_TailSpeed");
    private static readonly int PropTailAmp = Shader.PropertyToID("_TailAmp");

    private static readonly int PropAuroraColor = Shader.PropertyToID("_AuroraColor");
    private static readonly int PropRimGlowColor = Shader.PropertyToID("_RimGlowColor");
    private static readonly int PropParallaxOffset = Shader.PropertyToID("_ParallaxOffset");
    private static readonly int PropInteriorAlpha = Shader.PropertyToID("_InteriorAlpha");
    private static readonly int PropOutlineAlpha = Shader.PropertyToID("_OutlineAlpha");

    private static readonly int PropShowFace = Shader.PropertyToID("_ShowFace");
    private static readonly int PropGazeOffset = Shader.PropertyToID("_GazeOffset");
    private static readonly int PropBlinkL = Shader.PropertyToID("_BlinkL");
    private static readonly int PropBlinkR = Shader.PropertyToID("_BlinkR");
    private static readonly int PropHappySmile = Shader.PropertyToID("_HappySmile");
    private static readonly int PropWhiskerFlex = Shader.PropertyToID("_WhiskerFlex");

    private CanvasGroup backdropCanvasGroup;
    private RectTransform rootRect;
    private RectTransform stageRect;
    private RectTransform bodyRect;
    private RectTransform auraRect;
    private RectTransform shadowRect;

    private CosmicJellyMeshGraphic bodyMesh;
    private CosmicJellyMeshGraphic tailMesh;
    private Image auraImage;
    private Image shadowImage;

    private Material bodyJellyMat;
    private Material tailJellyMat;

    private bool isInitialized;
    private bool interactiveTap = true;
    private float targetOpacity = 0.72f;
    private float visualScale = 1.0f;

    // Continuous GPU soft-body physics & expression state (zero rigid Transform tweens)
    private float phaseTime;
    private float moodTimer;
    private float nextMoodDuration = 4.5f;
    private CatMood currentMood = CatMood.Cozy;

    private float squishDisp;
    private float squishVel;
    private float swayDisp;
    private float swayVel;
    private float targetSwayLean;

    private float pokeForceDisp;
    private float pokeForceVel;
    private Vector2 pokeUV = new Vector2(0.491f, 0.50f);
    private float pokeRipple;
    private float pokePhase;
    private float pokeGlow;

    private float earPerkL;
    private float earPerkR;
    private float earTargetL;
    private float earTargetR;

    private Vector2 gazeCurrent;
    private Vector2 gazeTarget;
    private Vector2 gazeVel;
    private float idleGazeTimer = 2.8f;
    private float pointerActiveTimer;

    private float blinkTimer = 2.6f;
    private float blinkAnim = -1f;
    private float blinkL;
    private float blinkR;
    private float happySmile;

    private float tailSpeedCurrent = 1.75f;
    private float tailAmpCurrent = 16.0f;

    private Color currentAuroraColor = new Color(0.28f, 0.88f, 1.0f, 1f);
    private Color currentRimColor = new Color(0.86f, 0.52f, 1.0f, 1f);

    private readonly List<OrbitStar> orbitStars = new List<OrbitStar>(4);
    private readonly List<FloatingSparkle> activeParticles = new List<FloatingSparkle>(16);

    public static JellyMascotBackdrop AttachTo(
        Transform parent,
        Vector2 anchoredPosition,
        Vector2 size,
        float visualScale = 1f,
        float opacity = 0.72f,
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
        float newOpacity = 0.72f,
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

        if (bodyMesh != null)
        {
            bodyMesh.raycastTarget = interactiveTap;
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

    public void OnPointerMove(PointerEventData eventData)
    {
        if (!interactiveTap || eventData == null) return;
        if (TryGetBodyUV(eventData, out Vector2 uv))
        {
            pointerActiveTimer = 1.6f;
            gazeTarget = new Vector2(
                Mathf.Clamp((uv.x - 0.491f) * 2.2f, -1f, 1f),
                Mathf.Clamp((uv.y - 0.60f) * 2.2f, -0.75f, 0.75f));

            // Perk the ear closest to the cursor subtly!
            earTargetL = uv.x < 0.491f ? 10.5f : -2.0f;
            earTargetR = uv.x >= 0.491f ? 10.5f : -2.0f;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!interactiveTap) return;

        Vector2 hitUV = new Vector2(0.491f, 0.42f);
        if (eventData != null && TryGetBodyUV(eventData, out Vector2 uv))
        {
            hitUV = uv;
        }

        ApplyPokeImpulse(hitUV, strength: 1.0f);
        TriggerTapReaction(hitUV);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!interactiveTap || eventData == null) return;
        if (TryGetBodyUV(eventData, out Vector2 uv))
        {
            pointerActiveTimer = 1.6f;
            pokeUV = uv;
            pokeForceVel += 120f * Mathf.Min(Time.unscaledDeltaTime, 0.04f);
            pokeGlow = Mathf.Max(pokeGlow, 0.75f);

            swayVel += Mathf.Clamp(eventData.delta.x * 1.4f, -45f, 45f);
            gazeTarget = new Vector2(
                Mathf.Clamp((uv.x - 0.491f) * 2.4f, -1f, 1f),
                Mathf.Clamp((uv.y - 0.60f) * 2.4f, -0.75f, 0.75f));
        }
    }

    public void TriggerCelebrateReaction()
    {
        currentMood = CatMood.Celebrate;
        moodTimer = 0f;
        nextMoodDuration = 2.8f;

        ApplyPokeImpulse(new Vector2(0.491f, 0.40f), strength: 1.15f);
        squishVel = -0.95f;
        earTargetL = 16f;
        earTargetR = 16f;
        SpawnBurstParticles(6, includeHearts: true);
    }

    private void TriggerTapReaction(Vector2 hitUV)
    {
        currentMood = CatMood.TapSquish;
        moodTimer = 0f;
        nextMoodDuration = 1.85f;

        squishVel = -0.82f;
        swayVel += (hitUV.x - 0.491f) * -68f;
        earTargetL = hitUV.x < 0.55f ? 15f : 5f;
        earTargetR = hitUV.x > 0.43f ? 15f : 5f;

        SpawnBurstParticles(4, includeHearts: true);
        GameEvents.OnPlaySFX?.Invoke("Click");
        HapticManager.Play(HapticType.Light);
    }

    private void ApplyPokeImpulse(Vector2 hitUV, float strength)
    {
        pokeUV = new Vector2(Mathf.Clamp01(hitUV.x), Mathf.Clamp01(hitUV.y));
        pokeForceVel = -190f * strength;
        pokeRipple = 0.022f * strength;
        pokePhase = 0f;
        pokeGlow = Mathf.Min(1.0f, 0.92f * strength);
    }

    private bool TryGetBodyUV(PointerEventData eventData, out Vector2 uv)
    {
        uv = new Vector2(0.491f, 0.5f);
        if (bodyRect == null) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(bodyRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
        {
            return false;
        }

        Rect r = bodyRect.rect;
        if (r.width <= 1f || r.height <= 1f) return false;

        uv = new Vector2(
            Mathf.Clamp01((localPt.x - r.xMin) / r.width),
            Mathf.Clamp01((localPt.y - r.yMin) / r.height));
        return true;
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

        Shader softBodyShader = Resources.Load<Shader>("BallMerge/Shaders/UI_CosmicJellyWobble");
        if (softBodyShader == null) softBodyShader = Shader.Find("BallMerge/UI/CosmicJellyWobble");

        if (softBodyShader != null)
        {
            bodyJellyMat = new Material(softBodyShader) { hideFlags = HideFlags.DontSave };
            bodyJellyMat.SetFloat(PropIsTailMode, 0f);
            bodyJellyMat.SetFloat(PropShowFace, bodySprite != null && bodySprite.name.Contains("JellyCat") ? 1f : 0f);
            bodyJellyMat.SetVector(PropRectSize, new Vector4(BodyRectSize.x, BodyRectSize.y, 0f, 0f));
            bodyJellyMat.SetFloat(PropInteriorAlpha, 0.78f);
            bodyJellyMat.SetFloat(PropOutlineAlpha, 0.96f);

            tailJellyMat = new Material(softBodyShader) { hideFlags = HideFlags.DontSave };
            tailJellyMat.SetFloat(PropIsTailMode, 1f);
            tailJellyMat.SetFloat(PropShowFace, 0f);
            tailJellyMat.SetVector(PropRectSize, new Vector4(204f, 288f, 0f, 0f));
            tailJellyMat.SetFloat(PropInteriorAlpha, 0.80f);
            tailJellyMat.SetFloat(PropOutlineAlpha, 0.96f);
        }

        stageRect = CreateRect("CosmicCatStage", transform, Vector2.zero, new Vector2(860f, 780f));

        // 1. Subtle soft ambient nebula glow behind silhouette
        auraRect = CreateRect("CosmicAuraGlow", stageRect, new Vector2(0f, -20f), new Vector2(780f, 620f));
        auraImage = auraRect.gameObject.AddComponent<Image>();
        auraImage.sprite = GetSoftGlowSprite();
        auraImage.color = new Color(0.30f, 0.78f, 1.0f, 0.14f);
        auraImage.raycastTarget = false;

        // 2. Grounded floor contact shadow
        shadowRect = CreateRect("GroundShadow", stageRect, new Vector2(0f, -312f), new Vector2(540f, 84f));
        shadowImage = shadowRect.gameObject.AddComponent<Image>();
        shadowImage.sprite = GetSoftGlowSprite();
        shadowImage.color = new Color(0.08f, 0.04f, 0.14f, 0.22f);
        shadowImage.raycastTarget = false;

        // 3. Subdivided Fluid S-Wave Striped Cat Tail (16x24 grid tucked behind right hip, zero hinge pivot!)
        if (tailSprite != null)
        {
            RectTransform tailRect = CreateRect("JellyCatTail", stageRect, new Vector2(325f, 22f), new Vector2(204f, 288f));
            tailMesh = tailRect.gameObject.AddComponent<CosmicJellyMeshGraphic>();
            tailMesh.Configure(tailSprite, tailJellyMat, 16, 24);
            tailMesh.raycastTarget = false;
        }

        // 4. Subdivided 26x26 Vertex Soft-Body Cat Mesh (body + cosmos + ear twitches + poke dent + SDF face!)
        bodyRect = CreateRect("JellyCatBodyMesh", stageRect, new Vector2(0f, 10f), BodyRectSize);
        bodyMesh = bodyRect.gameObject.AddComponent<CosmicJellyMeshGraphic>();
        bodyMesh.Configure(bodySprite, bodyJellyMat, 26, 26);
        bodyMesh.raycastTarget = interactiveTap;

        // 5. Three orbiting cosmic sparkle stars around the ears & cheek
        AddOrbitStar(new Vector2(-232f, 224f), 42f, StarGold, 0.0f, 9f);
        AddOrbitStar(new Vector2(-282f, 168f), 24f, StarCoral, 1.7f, 7f);
        AddOrbitStar(new Vector2(246f, 198f), 30f, StarGold, 3.1f, 8f);

        ApplyThemePalette(instant: true);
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
            bobAmp = bobAmp
        });
    }

    private void Update()
    {
        if (!isInitialized) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        phaseTime += dt;

        UpdateMoodAndIdleTargets(dt);
        UpdateSoftBodySprings(dt);
        UpdateFacialExpressions(dt);
        PushShaderUniforms();
        UpdateOrbitAndBurstParticles(dt);
    }

    private void UpdateMoodAndIdleTargets(float dt)
    {
        moodTimer += dt;
        if (moodTimer >= nextMoodDuration)
        {
            moodTimer = 0f;
            float r = Random.value;
            if (r < 0.36f)
            {
                currentMood = CatMood.Cozy;
                nextMoodDuration = Random.Range(4.0f, 5.8f);
                targetSwayLean = 0f;
                earTargetL = 0f;
                earTargetR = 0f;
            }
            else if (r < 0.58f)
            {
                currentMood = Random.value > 0.5f ? CatMood.CuriousL : CatMood.CuriousR;
                nextMoodDuration = Random.Range(3.2f, 4.4f);
                bool left = currentMood == CatMood.CuriousL;
                targetSwayLean = left ? -14f : 14f;
                earTargetL = left ? 11f : -3f;
                earTargetR = left ? -3f : 11f;
            }
            else if (r < 0.78f)
            {
                currentMood = CatMood.PurrSmile;
                nextMoodDuration = Random.Range(3.2f, 4.5f);
                squishVel = -0.35f;
                targetSwayLean = 0f;
                earTargetL = 5f;
                earTargetR = 5f;
                SpawnBurstParticles(2, includeHearts: true);
            }
            else
            {
                currentMood = CatMood.PlayfulWink;
                nextMoodDuration = Random.Range(2.0f, 2.8f);
                targetSwayLean = Random.value > 0.5f ? 8f : -8f;
                earTargetL = 8f;
                earTargetR = -2f;
            }
        }

        if (pointerActiveTimer > 0f)
        {
            pointerActiveTimer -= dt;
        }
        else
        {
            idleGazeTimer -= dt;
            if (idleGazeTimer <= 0f)
            {
                idleGazeTimer = Random.Range(2.2f, 4.4f);
                gazeTarget = new Vector2(Random.Range(-0.62f, 0.62f), Random.Range(-0.26f, 0.34f));
                if (currentMood == CatMood.Cozy)
                {
                    earTargetL = Random.Range(-1f, 5f);
                    earTargetR = Random.Range(-1f, 5f);
                }
            }
        }

        gazeCurrent = Vector2.SmoothDamp(gazeCurrent, gazeTarget, ref gazeVel, 0.30f, 3.6f, dt);
    }

    private void UpdateSoftBodySprings(float dt)
    {
        // 1. Damped gelatin belly cushion squish
        float breathTarget = Mathf.Sin(phaseTime * 1.45f) * 0.032f + (currentMood == CatMood.PurrSmile ? 0.045f : 0f);
        float squishAcc = 86f * (breathTarget - squishDisp) - 7.4f * squishVel;
        squishVel += squishAcc * dt;
        squishDisp = Mathf.Clamp(squishDisp + squishVel * dt, -0.22f, 0.22f);

        // 2. Smooth fluid spine sway (no rigid box tilt)
        float swayIdle = targetSwayLean + Mathf.Sin(phaseTime * 0.92f) * 6.5f + gazeCurrent.x * 7.5f;
        float swayAcc = 42f * (swayIdle - swayDisp) - 6.8f * swayVel;
        swayVel += swayAcc * dt;
        swayDisp = Mathf.Clamp(swayDisp + swayVel * dt, -38f, 38f);

        // 3. Soft finger-poke spring recovery & bioluminescent decay
        float pokeAcc = 125f * (0f - pokeForceDisp) - 8.2f * pokeForceVel;
        pokeForceVel += pokeAcc * dt;
        pokeForceDisp = Mathf.Clamp(pokeForceDisp + pokeForceVel * dt, -38f, 38f);

        pokeRipple = Mathf.MoveTowards(pokeRipple, 0f, dt * 0.022f);
        pokePhase += dt * 15f;
        pokeGlow = Mathf.MoveTowards(pokeGlow, 0f, dt * 0.85f);

        // 4. Independent smooth ear perks
        earPerkL = Mathf.Lerp(earPerkL, earTargetL + Mathf.Sin(phaseTime * 1.8f) * 1.6f, dt * 6.5f);
        earPerkR = Mathf.Lerp(earPerkR, earTargetR + Mathf.Sin(phaseTime * 1.8f + 0.9f) * 1.6f, dt * 6.5f);

        // 5. Tail traveling wave energy responds organically to mood/taps
        bool excited = currentMood == CatMood.Celebrate || currentMood == CatMood.TapSquish || currentMood == CatMood.PurrSmile;
        tailSpeedCurrent = Mathf.Lerp(tailSpeedCurrent, excited ? 3.3f : 1.75f, dt * 3.5f);
        tailAmpCurrent = Mathf.Lerp(tailAmpCurrent, excited ? 24f : 14f, dt * 3.5f);
    }

    private void UpdateFacialExpressions(float dt)
    {
        // Blink curve
        if (blinkAnim >= 0f)
        {
            blinkAnim += dt * 4.5f;
            if (blinkAnim >= 1f)
            {
                blinkAnim = -1f;
                blinkTimer = Random.Range(2.4f, 4.8f);
            }
        }
        else
        {
            blinkTimer -= dt;
            if (blinkTimer <= 0f) blinkAnim = 0f;
        }

        float blinkEnvelope = blinkAnim >= 0f ? Mathf.Sin(blinkAnim * Mathf.PI) : 0f;

        bool happyBoth = currentMood == CatMood.Celebrate || currentMood == CatMood.PurrSmile ||
                         (currentMood == CatMood.TapSquish && moodTimer < 0.75f);
        float targetBlinkL = happyBoth ? 0.95f : (currentMood == CatMood.PlayfulWink ? 0.95f : blinkEnvelope);
        float targetBlinkR = happyBoth ? 0.95f : blinkEnvelope;

        blinkL = Mathf.Lerp(blinkL, targetBlinkL, dt * 11f);
        blinkR = Mathf.Lerp(blinkR, targetBlinkR, dt * 11f);

        float targetHappy = happyBoth ? 1.0f : (currentMood == CatMood.TapSquish ? 0.55f : 0.0f);
        happySmile = Mathf.Lerp(happySmile, targetHappy, dt * 6.5f);
    }

    private void PushShaderUniforms()
    {
        Vector4 parallax = new Vector4(
            gazeCurrent.x + Mathf.Sin(phaseTime * 0.45f) * 0.25f,
            gazeCurrent.y + Mathf.Cos(phaseTime * 0.38f) * 0.18f,
            0f, 0f);

        float whiskerFlex = Mathf.Sin(phaseTime * 1.9f) * 0.002f + Mathf.Abs(pokeForceDisp) * 0.00045f;

        if (bodyJellyMat != null)
        {
            bodyJellyMat.SetFloat(PropCustomTime, phaseTime);
            bodyJellyMat.SetFloat(PropSquishAmount, squishDisp);
            bodyJellyMat.SetFloat(PropSwayLean, swayDisp);
            bodyJellyMat.SetFloat(PropEarPerkL, earPerkL);
            bodyJellyMat.SetFloat(PropEarPerkR, earPerkR);

            bodyJellyMat.SetVector(PropPokeUV, new Vector4(pokeUV.x, pokeUV.y, 0f, 0f));
            bodyJellyMat.SetFloat(PropPokeForce, pokeForceDisp);
            bodyJellyMat.SetFloat(PropPokeRipple, pokeRipple);
            bodyJellyMat.SetFloat(PropPokePhase, pokePhase);
            bodyJellyMat.SetFloat(PropPokeGlow, pokeGlow);

            bodyJellyMat.SetColor(PropAuroraColor, currentAuroraColor);
            bodyJellyMat.SetColor(PropRimGlowColor, currentRimColor);
            bodyJellyMat.SetVector(PropParallaxOffset, parallax);

            bodyJellyMat.SetVector(PropGazeOffset, new Vector4(gazeCurrent.x, gazeCurrent.y, 0f, 0f));
            bodyJellyMat.SetFloat(PropBlinkL, blinkL);
            bodyJellyMat.SetFloat(PropBlinkR, blinkR);
            bodyJellyMat.SetFloat(PropHappySmile, happySmile);
            bodyJellyMat.SetFloat(PropWhiskerFlex, whiskerFlex);
        }

        if (tailJellyMat != null)
        {
            tailJellyMat.SetFloat(PropCustomTime, phaseTime);
            tailJellyMat.SetFloat(PropTailSpeed, tailSpeedCurrent);
            tailJellyMat.SetFloat(PropTailAmp, tailAmpCurrent);
            tailJellyMat.SetColor(PropAuroraColor, currentAuroraColor);
            tailJellyMat.SetColor(PropRimGlowColor, currentRimColor);
        }

        if (auraRect != null && auraImage != null)
        {
            float auraScale = 1f + Mathf.Sin(phaseTime * 1.2f) * 0.025f + pokeGlow * 0.05f;
            auraRect.localScale = new Vector3(auraScale, auraScale, 1f);
            Color ac = Color.Lerp(currentAuroraColor, currentRimColor, 0.5f + 0.5f * Mathf.Sin(phaseTime * 0.8f));
            ac.a = 0.13f + pokeGlow * 0.14f;
            auraImage.color = ac;
        }
    }

    private void UpdateOrbitAndBurstParticles(float dt)
    {
        for (int i = 0; i < orbitStars.Count; i++)
        {
            OrbitStar st = orbitStars[i];
            if (st.rect == null) continue;

            float t = phaseTime + st.phaseOffset;
            st.rect.anchoredPosition = st.basePos + new Vector2(
                Mathf.Cos(t * 0.7f) * 4f + swayDisp * 0.35f,
                Mathf.Sin(t * 1.2f) * st.bobAmp);
            st.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 10f);
            float twinkle = 0.86f + 0.16f * Mathf.Sin(t * 2.1f) + pokeGlow * 0.25f;
            st.rect.localScale = Vector3.one * twinkle;
        }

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
            p.velocity.y += 24f * dt;
            p.rect.Rotate(0f, 0f, p.spinSpeed * dt);

            float popScale = norm < 0.2f ? Mathf.Lerp(0.3f, 1.1f, norm / 0.2f) : Mathf.Lerp(1.1f, 0.45f, (norm - 0.2f) / 0.8f);
            p.rect.localScale = Vector3.one * popScale;

            Color c = p.baseColor;
            c.a = Mathf.Clamp01((1f - norm) * 1.4f);
            p.image.color = c;
        }
    }

    private void SpawnBurstParticles(int count, bool includeHearts)
    {
        if (stageRect == null) return;

        for (int i = 0; i < count; i++)
        {
            if (activeParticles.Count >= 16) break;

            bool isHeart = includeHearts && (i % 2 == 0);
            GameObject go = new GameObject(isHeart ? "JellyHeartFX" : "JellyStarFX");
            go.transform.SetParent(stageRect, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(Random.Range(-210f, 210f), Random.Range(40f, 230f));
            float sz = isHeart ? Random.Range(30f, 40f) : Random.Range(22f, 34f);
            rt.sizeDelta = new Vector2(sz, sz);

            Image img = go.AddComponent<Image>();
            img.sprite = isHeart ? GetHeartSprite() : GetFourPointStarSprite();
            img.raycastTarget = false;
            Color col = isHeart
                ? new Color(1.0f, 0.56f, 0.68f, 0.94f)
                : (i % 3 == 0 ? StarGold : currentAuroraColor);
            img.color = col;

            activeParticles.Add(new FloatingSparkle
            {
                rect = rt,
                image = img,
                velocity = new Vector2(Random.Range(-55f, 55f), Random.Range(85f, 145f)),
                lifetime = 0f,
                maxLifetime = Random.Range(0.95f, 1.35f),
                spinSpeed = Random.Range(-95f, 95f),
                baseColor = col
            });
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
            currentAuroraColor = Color.Lerp(theme.wallColor, new Color(0.28f, 0.90f, 1.0f, 1f), 0.50f);
            currentAuroraColor.a = 1f;
            currentRimColor = Color.Lerp(theme.dangerLineColor, new Color(0.86f, 0.54f, 1.0f, 1f), 0.55f);
            currentRimColor.a = 1f;
        }
        else
        {
            currentAuroraColor = new Color(0.28f, 0.90f, 1.0f, 1f);
            currentRimColor = new Color(0.86f, 0.54f, 1.0f, 1f);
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
                float d = Mathf.Pow(nx, 0.55f) + Mathf.Pow(ny, 0.55f);
                float a = Mathf.Clamp01((0.92f - d) * 16f);
                float core = Mathf.Clamp01((0.55f - d) * 3f);
                px[y * sz + x] = Color.Lerp(new Color(1f, 0.85f, 0.42f, a), new Color(1f, 0.99f, 0.88f, a), core);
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
