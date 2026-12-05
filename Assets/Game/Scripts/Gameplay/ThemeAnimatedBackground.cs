using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Renders subtle, lightweight animated ambient backgrounds driven by the active ThemeDataSO:
/// - Dark Cosmic: twinkling drifting stars
/// - Ocean Depth: rising swaying bubbles
/// - Sky Breeze: drifting soft clouds
/// - Sunset Glow: floating warm golden embers
/// </summary>
public class ThemeAnimatedBackground : MonoBehaviour
{
    public enum AmbientMode
    {
        Stars = 0,
        Bubbles = 1,
        Clouds = 2,
        Embers = 3
    }

    private class AmbientItem
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public float baseScale;
        public float baseAlpha;
        public float phase;
        public float pulseSpeed;
        public float swayAmplitude;
    }

    [Header("Spawn Bounds (World Space)")]
    [SerializeField] private Vector2 boundsHalfSize = new Vector2(4.2f, 6.4f);
    [SerializeField] private int sortingOrder = -40;

    private readonly List<AmbientItem> activeItems = new List<AmbientItem>();
    private AmbientMode currentMode = AmbientMode.Stars;
    private ThemeDataSO lastAppliedTheme;
    private bool hasBuiltPool = false;

    private ParticleSystem glowGradientParticles;
    private ParticleSystem twinkleStarParticles;
    private static Material s_softParticleMaterial;

    private static Sprite starSprite;
    private static Sprite bubbleSprite;
    private static Sprite cloudSprite;
    private static Sprite emberSprite;
    private float feverSpeedMultiplier = 1f;

    public void SetFeverMode(bool active)
    {
        feverSpeedMultiplier = active ? 2.8f : 1.0f;
        if (twinkleStarParticles != null)
        {
            var main = twinkleStarParticles.main;
            main.simulationSpeed = active ? 2.6f : 1.0f;
        }
        if (glowGradientParticles != null)
        {
            var main = glowGradientParticles.main;
            main.simulationSpeed = active ? 2.2f : 1.0f;
        }
    }

    private void OnEnable()
    {
        ThemeManager.OnThemeChanged += HandleThemeChanged;
        SyncWithCurrentTheme();
    }

    private void OnDisable()
    {
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
    }

    private void Start()
    {
        SyncWithCurrentTheme();
    }

    public void SyncWithCurrentTheme()
    {
        ThemeDataSO activeTheme = ThemeManager.HasInstance ? ThemeManager.Instance.CurrentEquippedTheme : null;
        ApplyTheme(activeTheme);
    }

    private void HandleThemeChanged(ThemeDataSO theme)
    {
        ApplyTheme(theme);
    }

    public void ApplyTheme(ThemeDataSO theme)
    {
        AmbientMode desiredMode = ResolveModeForTheme(theme);
        if (hasBuiltPool && desiredMode == currentMode && lastAppliedTheme == theme) return;

        lastAppliedTheme = theme;
        ApplyMode(desiredMode);
    }

    private static AmbientMode ResolveModeForTheme(ThemeDataSO theme)
    {
        if (theme == null) return AmbientMode.Stars;

        string id = !string.IsNullOrEmpty(theme.themeId) ? theme.themeId.ToLowerInvariant() : theme.themeName.ToLowerInvariant();
        if (id.Contains("ocean") || id.Contains("aqua") || id.Contains("sea"))
        {
            return AmbientMode.Bubbles;
        }
        if (id.Contains("sky") || id.Contains("cloud"))
        {
            return AmbientMode.Clouds;
        }
        if (id.Contains("sunset") || id.Contains("warm") || id.Contains("fire"))
        {
            return AmbientMode.Embers;
        }
        return AmbientMode.Stars;
    }

    public void ApplyMode(AmbientMode mode)
    {
        currentMode = mode;
        hasBuiltPool = true;
        ClearItems();

        switch (mode)
        {
            case AmbientMode.Stars:
                SpawnDreamSkyClouds(4, new Color(0.78f, 0.66f, 0.98f), minAlpha: 0.16f, maxAlpha: 0.30f);
                SpawnAmbientPool(34, GetStarSprite(), new Color(0.85f, 0.92f, 1f),
                    minScale: 0.08f, maxScale: 0.24f, minAlpha: 0.24f, maxAlpha: 0.85f,
                    vxRange: new Vector2(-0.08f, 0.08f), vyRange: new Vector2(-0.14f, -0.03f), sway: 0f);
                break;

            case AmbientMode.Bubbles:
                SpawnDreamSkyClouds(3, new Color(0.62f, 0.86f, 1.0f), minAlpha: 0.12f, maxAlpha: 0.22f);
                SpawnAmbientPool(24, GetBubbleSprite(), new Color(0.65f, 0.95f, 1f),
                    minScale: 0.14f, maxScale: 0.42f, minAlpha: 0.14f, maxAlpha: 0.42f,
                    vxRange: new Vector2(-0.05f, 0.05f), vyRange: new Vector2(0.28f, 0.68f), sway: 0.24f);
                break;

            case AmbientMode.Clouds:
                SpawnDreamSkyClouds(6, new Color(0.96f, 0.92f, 1f), minAlpha: 0.18f, maxAlpha: 0.34f);
                SpawnAmbientPool(8, GetCloudSprite(), new Color(1f, 1f, 1f),
                    minScale: 0.9f, maxScale: 1.75f, minAlpha: 0.12f, maxAlpha: 0.24f,
                    vxRange: new Vector2(0.16f, 0.40f), vyRange: new Vector2(-0.02f, 0.02f), sway: 0.04f);
                break;

            case AmbientMode.Embers:
                SpawnDreamSkyClouds(3, new Color(0.95f, 0.68f, 0.82f), minAlpha: 0.14f, maxAlpha: 0.26f);
                SpawnAmbientPool(28, GetEmberSprite(), new Color(1f, 0.72f, 0.28f),
                    minScale: 0.09f, maxScale: 0.25f, minAlpha: 0.25f, maxAlpha: 0.82f,
                    vxRange: new Vector2(-0.12f, 0.12f), vyRange: new Vector2(0.18f, 0.52f), sway: 0.22f);
                break;
        }

        EnsureGradientParticleLayers(mode);
    }

    private void SpawnDreamSkyClouds(int count, Color tint, float minAlpha, float maxAlpha)
    {
        Sprite dreamCloud = Resources.Load<Sprite>("BallMerge/UI/Jelly_DreamCloud");
        if (dreamCloud == null) dreamCloud = GetCloudSprite();

        // Preserve uniform Sprite scale relative to world bounds (Jelly_DreamCloud is ~704px wide @ 100 PPU = ~7 world units)
        float baseScale = dreamCloud.rect.width > 256f ? 0.42f : 1.15f;

        for (int i = 0; i < count; i++)
        {
            GameObject obj = new GameObject($"DreamSkyCloud_{i}");
            obj.transform.SetParent(transform, false);
            float sideSign = (i % 2 == 0) ? -1f : 1f;
            obj.transform.localPosition = new Vector3(
                sideSign * Random.Range(1.2f, boundsHalfSize.x * 0.95f),
                Random.Range(-boundsHalfSize.y * 0.75f, boundsHalfSize.y * 0.85f),
                2.5f);

            float s = baseScale * Random.Range(0.72f, 1.18f);
            obj.transform.localScale = new Vector3(s * (sideSign < 0 ? 1f : -1f), s, 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = dreamCloud;
            sr.sortingOrder = sortingOrder - 2;

            float alpha = Random.Range(minAlpha, maxAlpha);
            Color c = tint;
            c.a = alpha;
            sr.color = c;

            activeItems.Add(new AmbientItem
            {
                transform = obj.transform,
                renderer = sr,
                velocity = new Vector2(Random.Range(0.08f, 0.20f) * -sideSign, Random.Range(-0.01f, 0.015f)),
                baseScale = s,
                baseAlpha = alpha,
                phase = Random.Range(0f, Mathf.PI * 2f),
                pulseSpeed = Random.Range(0.35f, 0.75f),
                swayAmplitude = 0.05f
            });
        }
    }

    private void EnsureGradientParticleLayers(AmbientMode mode)
    {
        if (glowGradientParticles == null)
        {
            glowGradientParticles = CreateGradientParticleSystem(
                "GlowGradientParticles",
                GetEmberSprite(),
                sortingOrder + 3,
                maxParticles: 52,
                emitRate: 9.0f,
                lifeRange: new Vector2(4.2f, 7.2f),
                sizeRange: new Vector2(0.16f, 0.44f),
                speedY: new Vector2(0.18f, 0.48f),
                noiseStrength: 0.32f);
        }

        if (twinkleStarParticles == null)
        {
            twinkleStarParticles = CreateGradientParticleSystem(
                "TwinkleStarParticles",
                GetStarSprite(),
                sortingOrder + 2,
                maxParticles: 34,
                emitRate: 5.5f,
                lifeRange: new Vector2(3.6f, 6.0f),
                sizeRange: new Vector2(0.12f, 0.30f),
                speedY: new Vector2(-0.08f, 0.14f),
                noiseStrength: 0.14f);
        }

        ApplyParticleGradientsForMode(mode);
    }

    private ParticleSystem CreateGradientParticleSystem(
        string name,
        Sprite sprite,
        int order,
        int maxParticles,
        float emitRate,
        Vector2 lifeRange,
        Vector2 sizeRange,
        Vector2 speedY,
        float noiseStrength)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 1.5f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.maxParticles = maxParticles;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeRange.x, lifeRange.y);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeRange.x, sizeRange.y);
        main.startSpeed = 0f;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        var emission = ps.emission;
        emission.rateOverTime = emitRate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(boundsHalfSize.x * 2.1f, boundsHalfSize.y * 1.9f, 0.1f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.10f, 0.10f);
        vel.y = new ParticleSystem.MinMaxCurve(speedY.x, speedY.y);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = noiseStrength;
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.25f;

        var sizeLife = ps.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.18f),
            new Keyframe(0.28f, 1.0f),
            new Keyframe(0.75f, 0.85f),
            new Keyframe(1f, 0.12f)));

        var tsa = ps.textureSheetAnimation;
        tsa.enabled = true;
        tsa.mode = ParticleSystemAnimationMode.Sprites;
        tsa.AddSprite(sprite);

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            psr.sharedMaterial = GetSoftParticleMaterial();
            psr.sortingOrder = order;
        }

        ps.Play();
        return ps;
    }

    private void ApplyParticleGradientsForMode(AmbientMode mode)
    {
        Color a0, a1, a2;
        Color b0, b1, b2;
        switch (mode)
        {
            case AmbientMode.Bubbles:
                a0 = new Color(0.85f, 1.0f, 1.0f);
                a1 = new Color(0.32f, 0.88f, 1.0f);
                a2 = new Color(0.55f, 0.62f, 1.0f);
                b0 = new Color(1.0f, 0.96f, 0.82f);
                b1 = new Color(0.45f, 0.95f, 0.90f);
                b2 = new Color(0.84f, 0.54f, 1.0f);
                break;
            case AmbientMode.Clouds:
                a0 = new Color(1.0f, 0.96f, 0.82f);
                a1 = new Color(0.82f, 0.90f, 1.0f);
                a2 = new Color(0.95f, 0.68f, 0.96f);
                b0 = new Color(0.92f, 0.98f, 1.0f);
                b1 = new Color(1.0f, 0.78f, 0.88f);
                b2 = new Color(0.72f, 0.68f, 1.0f);
                break;
            case AmbientMode.Embers:
                a0 = new Color(1.0f, 0.96f, 0.72f);
                a1 = new Color(1.0f, 0.66f, 0.28f);
                a2 = new Color(0.98f, 0.34f, 0.62f);
                b0 = new Color(1.0f, 0.86f, 0.55f);
                b1 = new Color(1.0f, 0.45f, 0.55f);
                b2 = new Color(0.72f, 0.36f, 0.95f);
                break;
            default: // Stars / Cosmic night (Golden-Pink <-> Aqua-Violet dual aurora!)
                a0 = new Color(1.0f, 0.96f, 0.72f);
                a1 = new Color(1.0f, 0.60f, 0.76f);
                a2 = new Color(0.76f, 0.44f, 1.0f);
                b0 = new Color(0.82f, 1.0f, 1.0f);
                b1 = new Color(0.24f, 0.90f, 1.0f);
                b2 = new Color(0.58f, 0.50f, 1.0f);
                break;
        }

        if (glowGradientParticles != null)
        {
            var colLife = glowGradientParticles.colorOverLifetime;
            colLife.enabled = true;

            Gradient gradA = BuildSmoothColorGradient(a0, a1, a2, 0.92f, 0.75f, 0.32f);
            Gradient gradB = BuildSmoothColorGradient(b0, b1, b2, 0.88f, 0.72f, 0.30f);
            colLife.color = new ParticleSystem.MinMaxGradient(gradA, gradB);
        }

        if (twinkleStarParticles != null)
        {
            var starColLife = twinkleStarParticles.colorOverLifetime;
            starColLife.enabled = true;

            Gradient starGradA = BuildTwinkleStarGradient(Color.white, a0, a1);
            Gradient starGradB = BuildTwinkleStarGradient(Color.white, b0, b1);
            starColLife.color = new ParticleSystem.MinMaxGradient(starGradA, starGradB);
        }
    }

    private static Gradient BuildSmoothColorGradient(Color c0, Color c1, Color c2, float aEarly, float aMid, float aTail)
    {
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(c0, 0.0f),
                new GradientColorKey(c0, 0.22f),
                new GradientColorKey(c1, 0.58f),
                new GradientColorKey(c2, 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(aEarly, 0.18f),
                new GradientAlphaKey(aMid, 0.52f),
                new GradientAlphaKey(aTail, 0.80f),
                new GradientAlphaKey(0.0f, 1.0f)
            });
        return grad;
    }

    private static Gradient BuildTwinkleStarGradient(Color core, Color tintA, Color tintB)
    {
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(core, 0.0f),
                new GradientColorKey(tintA, 0.45f),
                new GradientColorKey(tintB, 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.95f, 0.18f),
                new GradientAlphaKey(0.32f, 0.48f),
                new GradientAlphaKey(0.90f, 0.74f),
                new GradientAlphaKey(0.0f, 1.0f)
            });
        return grad;
    }

    private static Material GetSoftParticleMaterial()
    {
        if (s_softParticleMaterial != null) return s_softParticleMaterial;

        Shader sh = Resources.Load<Shader>("BallMerge/Shaders/Particle_SoftAdditiveGlow");
        if (sh == null) sh = Shader.Find("BallMerge/Particles/SoftAdditiveGlow");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        s_softParticleMaterial = new Material(sh) { hideFlags = HideFlags.DontSave };
        if (s_softParticleMaterial.HasProperty("_GlowBoost"))
        {
            s_softParticleMaterial.SetFloat("_GlowBoost", 1.55f);
        }
        return s_softParticleMaterial;
    }

    private void ClearItems()
    {
        for (int i = 0; i < activeItems.Count; i++)
        {
            if (activeItems[i] != null && activeItems[i].transform != null)
            {
                Destroy(activeItems[i].transform.gameObject);
            }
        }
        activeItems.Clear();
    }

    private void SpawnAmbientPool(
        int count,
        Sprite sprite,
        Color baseTint,
        float minScale,
        float maxScale,
        float minAlpha,
        float maxAlpha,
        Vector2 vxRange,
        Vector2 vyRange,
        float sway)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject obj = new GameObject($"Ambient_{currentMode}_{i}");
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3(
                Random.Range(-boundsHalfSize.x, boundsHalfSize.x),
                Random.Range(-boundsHalfSize.y, boundsHalfSize.y),
                2f
            );

            float s = Random.Range(minScale, maxScale);
            obj.transform.localScale = new Vector3(s, s, 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;

            float alpha = Random.Range(minAlpha, maxAlpha);
            Color tint = baseTint;
            if (currentMode == AmbientMode.Embers)
            {
                tint = Color.Lerp(new Color(1f, 0.52f, 0.20f), new Color(1f, 0.88f, 0.35f), Random.value);
            }
            else if (currentMode == AmbientMode.Stars)
            {
                tint = Color.Lerp(new Color(0.75f, 0.88f, 1f), new Color(1f, 0.96f, 0.82f), Random.value);
            }
            tint.a = alpha;
            sr.color = tint;

            activeItems.Add(new AmbientItem
            {
                transform = obj.transform,
                renderer = sr,
                velocity = new Vector2(Random.Range(vxRange.x, vxRange.y), Random.Range(vyRange.x, vyRange.y)),
                baseScale = s,
                baseAlpha = alpha,
                phase = Random.Range(0f, Mathf.PI * 2f),
                pulseSpeed = Random.Range(1.4f, 3.6f),
                swayAmplitude = sway
            });
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime * feverSpeedMultiplier;
        float t = Time.time * Mathf.Lerp(1f, 1.85f, Mathf.Clamp01((feverSpeedMultiplier - 1f) / 1.8f));

        for (int i = 0; i < activeItems.Count; i++)
        {
            AmbientItem item = activeItems[i];
            if (item == null || item.transform == null) continue;

            Vector3 pos = item.transform.localPosition;
            pos.x += item.velocity.x * dt;
            pos.y += item.velocity.y * dt;

            if (item.swayAmplitude > 0f)
            {
                pos.x += Mathf.Sin(t * item.pulseSpeed + item.phase) * item.swayAmplitude * dt;
            }

            // Wrap seamlessly around camera bounds
            float pad = item.baseScale + 0.5f;
            if (pos.x > boundsHalfSize.x + pad) pos.x = -boundsHalfSize.x - pad;
            else if (pos.x < -boundsHalfSize.x - pad) pos.x = boundsHalfSize.x + pad;

            if (pos.y > boundsHalfSize.y + pad) pos.y = -boundsHalfSize.y - pad;
            else if (pos.y < -boundsHalfSize.y - pad) pos.y = boundsHalfSize.y + pad;

            item.transform.localPosition = pos;

            if (currentMode == AmbientMode.Stars || currentMode == AmbientMode.Embers)
            {
                float twinkle = 0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(t * item.pulseSpeed + item.phase));
                Color c = item.renderer.color;
                c.a = item.baseAlpha * twinkle;
                item.renderer.color = c;

                float scalePulse = item.baseScale * (0.85f + 0.25f * twinkle);
                item.transform.localScale = new Vector3(scalePulse, scalePulse, 1f);
            }
        }
    }

    #region Procedural Ambient Sprites

    private static Sprite GetStarSprite()
    {
        if (starSprite != null) return starSprite;

        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 rel = new Vector2(x, y) - center;
                float dist = rel.magnitude / (size * 0.5f);
                float core = Mathf.Clamp01(1f - dist * 1.4f);
                float cross = Mathf.Clamp01(1f - Mathf.Min(Mathf.Abs(rel.x), Mathf.Abs(rel.y)) / 2.2f) * Mathf.Clamp01(1f - dist);
                float a = Mathf.Clamp01(core * core + cross * 0.7f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        starSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return starSprite;
    }

    private static Sprite GetBubbleSprite()
    {
        if (bubbleSprite != null) return bubbleSprite;

        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        Vector2 highlight = new Vector2(size * 0.36f, size * 0.66f);
        float maxR = size * 0.46f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                if (d > maxR)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float norm = d / maxR;
                float rim = norm > 0.78f ? Mathf.Clamp01(1f - Mathf.Abs(norm - 0.89f) / 0.11f) : 0.14f;
                float spec = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), highlight) / 8f);
                float alpha = Mathf.Clamp01(rim + spec * 0.85f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        bubbleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return bubbleSprite;
    }

    private static Sprite GetCloudSprite()
    {
        if (cloudSprite != null) return cloudSprite;

        int w = 128;
        int h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

        Vector3[] puffs =
        {
            new Vector3(42f, 26f, 22f),
            new Vector3(64f, 34f, 26f),
            new Vector3(88f, 26f, 20f),
            new Vector3(64f, 20f, 22f)
        };

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float a = 0f;
                for (int p = 0; p < puffs.Length; p++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(puffs[p].x, puffs[p].y));
                    a = Mathf.Max(a, Mathf.Clamp01(1f - d / puffs[p].z));
                }
                a = Mathf.SmoothStep(0f, 1f, a);
                if (y < 14) a *= Mathf.Clamp01((y - 4f) / 10f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        cloudSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w * 0.5f);
        return cloudSprite;
    }

    private static Sprite GetEmberSprite()
    {
        if (emberSprite != null) return emberSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
        float maxR = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float t = 1f - Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), c) / maxR);
                // Luminous smooth core + ethereal exponential outer bloom
                float a = Mathf.Clamp01(Mathf.Pow(t, 2.2f) * 0.75f + Mathf.Pow(t, 5.5f) * 0.55f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        emberSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return emberSprite;
    }

    #endregion
}
