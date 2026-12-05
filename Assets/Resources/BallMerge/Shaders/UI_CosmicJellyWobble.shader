Shader "BallMerge/UI/CosmicJellyWobble"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Vertex SoftBody Physics)]
        _CustomTime ("Unscaled Time", Float) = 0.0
        _RectSize ("Canvas Rect Size (XY)", Vector) = (696, 730, 0, 0)
        _SquishAmount ("Belly Cushion Squish", Range(-0.35, 0.35)) = 0.0
        _SwayLean ("Spine Sway Lean (px)", Range(-60.0, 60.0)) = 0.0
        _EarPerkL ("Left Ear Perk (px)", Range(-28.0, 42.0)) = 0.0
        _EarPerkR ("Right Ear Perk (px)", Range(-28.0, 42.0)) = 0.0
        _EarTiltL ("Left Ear Tilt (rad)", Range(-0.55, 0.55)) = 0.0
        _EarTiltR ("Right Ear Tilt (rad)", Range(-0.55, 0.55)) = 0.0
        _EarTwitchAmp ("Ear Shader Twitch Amp", Range(0.0, 2.0)) = 1.0

        [Header(Interactive Touch Poke Deformation)]
        _PokeUV ("Poke UV (XY)", Vector) = (0.5, 0.5, 0, 0)
        _PokeForce ("Poke Depth (px)", Range(-45.0, 45.0)) = 0.0
        _PokeRipple ("Poke Ripple Amp", Range(0.0, 0.04)) = 0.0
        _PokePhase ("Poke Ripple Phase", Float) = 0.0
        _PokeGlow ("Poke Bioluminescence", Range(0.0, 1.0)) = 0.0

        [Header(Tail Spline Mode)]
        _IsTailMode ("Is Tail Pass (0/1)", Float) = 0.0
        _TailSpeed ("Tail Wave Speed", Float) = 1.9
        _TailAmp ("Tail Wave Amplitude (px)", Float) = 18.0

        [Header(Internal Parallax Cosmos and Translucency)]
        _AuroraColor ("Aurora Color", Color) = (0.28, 0.88, 1.0, 1.0)
        _RimGlowColor ("Iridescent Rim Color", Color) = (0.86, 0.52, 1.0, 1.0)
        _ParallaxOffset ("Cosmos Parallax UV", Vector) = (0, 0, 0, 0)
        _CausticStrength ("Nebula Glow Strength", Range(0.0, 1.0)) = 0.34
        _RimStrength ("Fresnel Rim Glow", Range(0.0, 1.2)) = 0.45
        _SparkleStrength ("Cosmos Star Sparkle", Range(0.0, 1.2)) = 0.45
        _InteriorAlpha ("Jelly Interior Opacity", Range(0.15, 1.0)) = 0.72
        _OutlineAlpha ("Outline & Face Opacity", Range(0.2, 1.0)) = 0.94

        [Header(GPU Analytical SDF Face)]
        _ShowFace ("Render SDF Face (0/1)", Float) = 1.0
        _GazeOffset ("Eye Gaze UV Offset", Vector) = (0, 0, 0, 0)
        _BlinkL ("Left Eye Blink/Wink (0..1)", Range(0.0, 1.0)) = 0.0
        _BlinkR ("Right Eye Blink/Wink (0..1)", Range(0.0, 1.0)) = 0.0
        _HappySmile ("Happy Tongue/Blush (0..1)", Range(0.0, 1.0)) = 0.0
        _WhiskerFlex ("Whisker Flex Offset", Range(-0.025, 0.025)) = 0.0

        [Header(Expressive Pose and Wave)]
        _JellyWaveAmp ("Dance Jelly Wave Amp (px)", Float) = 0.0
        _JellyWaveFreq ("Dance Jelly Wave Speed", Float) = 7.0
        _MouthOpen ("Open Yawn or Cheer Mouth (0..1)", Range(0.0, 1.0)) = 0.0
        _SleepyDroop ("Sleepy Eyelid Droop (0..1)", Range(0.0, 1.0)) = 0.0
        _EyeSparkle ("Starry Eye Highlight (0..1)", Range(0.0, 1.0)) = 0.0
        _PanicAmount ("Danger Panic (0..1)", Range(0.0, 1.0)) = 0.0
        _AlertAngry ("Boss Alert Glare (0..1)", Range(0.0, 1.0)) = 0.0
        _FeverAmount ("Cosmic Fever Aura (0..1)", Range(0.0, 1.0)) = 0.0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "CosmicJellySoftBody"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local __ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local __ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4 mask          : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;

            float _CustomTime;
            float4 _RectSize;
            float _SquishAmount;
            float _SwayLean;
            float _EarPerkL;
            float _EarPerkR;
            float _EarTiltL;
            float _EarTiltR;
            float _EarTwitchAmp;

            float4 _PokeUV;
            float _PokeForce;
            float _PokeRipple;
            float _PokePhase;
            float _PokeGlow;

            float _IsTailMode;
            float _TailSpeed;
            float _TailAmp;

            fixed4 _AuroraColor;
            fixed4 _RimGlowColor;
            float4 _ParallaxOffset;
            float _CausticStrength;
            float _RimStrength;
            float _SparkleStrength;
            float _InteriorAlpha;
            float _OutlineAlpha;

            float _ShowFace;
            float4 _GazeOffset;
            float _BlinkL;
            float _BlinkR;
            float _HappySmile;
            float _WhiskerFlex;
            float _JellyWaveAmp;
            float _JellyWaveFreq;
            float _MouthOpen;
            float _SleepyDroop;
            float _EyeSparkle;
            float _PanicAmount;
            float _AlertAngry;
            float _FeverAmount;

            // Signed distance to a smooth rounded-cap circular arc centered at origin around +Y
            float sdArc(float2 p, float2 sca, float2 scb, float ra, float rb)
            {
                p = mul(float2x2(sca.x, sca.y, -sca.y, sca.x), p);
                p.x = abs(p.x);
                return ((scb.y * p.x > scb.x * p.y) ? length(p - scb * ra) : abs(length(p) - ra)) - rb;
            }

            // Exact Euclidean distance to curved segment
            float sdSegment(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = clamp(dot(pa, ba) / max(1e-5, dot(ba, ba)), 0.0, 1.0);
                return length(pa - ba * h);
            }

            // Procedural multi-scale hash for crisp deep starfield inside the belly
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float starLayer(float2 uv, float scale, float twinkleTime)
            {
                float2 gv = frac(uv * scale) - 0.5;
                float2 id = floor(uv * scale);
                float n = hash21(id);
                if (n < 0.72) return 0.0;

                float2 offs = float2(frac(n * 34.5) - 0.5, frac(n * 71.2) - 0.5) * 0.55;
                float d = length(gv - offs);
                float size = lerp(0.035, 0.095, frac(n * 19.3));
                float pulse = 0.55 + 0.45 * sin(twinkleTime * (1.8 + n * 2.5) + n * 18.0);
                float core = smoothstep(size, 0.0, d);
                // Tiny diamond cross glint on brighter stars
                float crossRay = max(0.0, 1.0 - abs(gv.x - offs.x) * 32.0) * max(0.0, 1.0 - abs(gv.y - offs.y) * 9.0)
                               + max(0.0, 1.0 - abs(gv.y - offs.y) * 32.0) * max(0.0, 1.0 - abs(gv.x - offs.x) * 9.0);
                return (core + crossRay * step(0.89, n) * 0.65) * pulse;
            }

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float t = _CustomTime;
                float2 uv = v.texcoord;
                float4 pos = v.vertex;

                if (_IsTailMode > 0.5)
                {
                    // Traveling fluid S-curve cat-tail spline anchored strictly at bottom-left hip root
                    float anchorPin = saturate((uv.y - 0.05) * 1.15);
                    float tailBend = pow(anchorPin, 1.45);
                    float wave = sin(t * _TailSpeed - uv.y * 2.95) * _TailAmp * tailBend;
                    float secondaryCurl = cos(t * (_TailSpeed * 0.5) + uv.y * 1.8) * (_TailAmp * 0.22) * tailBend;
                    pos.x += wave + secondaryCurl;
                    pos.y += -abs(wave) * 0.14 * tailBend;
                }
                else
                {
                    // Bottom paws pinned smoothly on ground (v <= 0.09 stays anchored)
                    float heightFactor = smoothstep(0.07, 0.88, uv.y);

                    // Organic soft belly squish bulge (volume-preserving radial curve along height)
                    float bellyBell = sin(saturate((uv.y - 0.04) * 1.08) * 3.14159);
                    float centerDx = uv.x - 0.491;
                    pos.x += -centerDx * _SquishAmount * bellyBell * _RectSize.x * 0.42;
                    pos.y += (uv.y - 0.07) * _SquishAmount * _RectSize.y * 0.28;

                    // Quadratic soft-spine lean / breath sway (never stiff linear cutout rotation!)
                    float swayCurve = pow(heightFactor, 1.38);
                    pos.x += _SwayLean * swayCurve;
                    pos.y += -abs(_SwayLean) * 0.09 * swayCurve;

                    // Fluid S-wave body dance ripple (paws stay pinned, upper spine & ears groove smoothly!)
                    float wavePhase = uv.y * 5.4 - t * _JellyWaveFreq;
                    pos.x += sin(wavePhase) * _JellyWaveAmp * heightFactor;
                    pos.y += cos(wavePhase * 0.85) * (_JellyWaveAmp * 0.22) * heightFactor;

                    // Subtle nervous shiver when DangerLine overflow panic is active
                    if (_PanicAmount > 0.02)
                    {
                        pos.x += sin(t * 48.0 + uv.y * 6.0) * 1.55 * _PanicAmount * heightFactor;
                    }

                    // Shader-animated cat ears (pivot bend + organic feline ear twitch + perk/fold)
                    // Strictly isolated above uv.y = 0.792 so forehead stripes & eyes never warp
                    float earRise = smoothstep(0.792, 0.948, uv.y);
                    float maskXL = smoothstep(0.455, 0.365, uv.x) * smoothstep(0.090, 0.195, uv.x);
                    float maskXR = smoothstep(0.525, 0.615, uv.x) * smoothstep(0.895, 0.790, uv.x);
                    float wEarL = pow(earRise, 1.10) * maskXL;
                    float wEarR = pow(earRise, 1.10) * maskXR;

                    // Built-in shader periodic feline double-flick & gentle breathing sway
                    float cycleL = frac(t * 0.27);
                    float flickL = sin(cycleL * 36.0) * exp(-cycleL * 11.5) * step(cycleL, 0.32);
                    float cycleR = frac(t * 0.27 + 0.47);
                    float flickR = sin(cycleR * 36.0) * exp(-cycleR * 11.5) * step(cycleR, 0.32);

                    float breathEarL = sin(t * 2.1 + 0.3) * 0.045;
                    float breathEarR = sin(t * 2.1 + 1.1) * 0.045;

                    float totalTiltL = _EarTiltL + (flickL * 0.24 + breathEarL) * _EarTwitchAmp;
                    float totalTiltR = _EarTiltR + (-flickR * 0.24 - breathEarR) * _EarTwitchAmp;
                    float totalPerkL = _EarPerkL + (abs(flickL) * 11.0 + sin(t * 2.1) * 3.0) * _EarTwitchAmp;
                    float totalPerkR = _EarPerkR + (abs(flickR) * 11.0 + cos(t * 2.1) * 3.0) * _EarTwitchAmp;

                    float2 pivotL = float2(0.302, 0.815);
                    float2 relL = (uv - pivotL) * _RectSize.xy;
                    float angleL = clamp(totalTiltL * wEarL, -0.55, 0.55);
                    float sL = sin(angleL);
                    float cL = cos(angleL);
                    float2 rotL = float2(relL.x * cL - relL.y * sL, relL.x * sL + relL.y * cL);
                    pos.xy += (rotL - relL);
                    pos.y += wEarL * totalPerkL;
                    pos.x += -wEarL * totalPerkL * 0.22;

                    float2 pivotR = float2(0.683, 0.815);
                    float2 relR = (uv - pivotR) * _RectSize.xy;
                    float angleR = clamp(totalTiltR * wEarR, -0.55, 0.55);
                    float sR = sin(angleR);
                    float cR = cos(angleR);
                    float2 rotR = float2(relR.x * cR - relR.y * sR, relR.x * sR + relR.y * cR);
                    pos.xy += (rotR - relR);
                    pos.y += wEarR * totalPerkR;
                    pos.x += wEarR * totalPerkR * 0.22;

                    // Interactive silicone jelly dent & bulge around user tap/drag coordinate!
                    float2 toVert = (uv - _PokeUV.xy);
                    float distPoke = length(toVert) + 1e-4;
                    float pokeInfluence = exp(-distPoke * distPoke * 18.0) * heightFactor;
                    float rippleWave = sin(distPoke * 22.0 - _PokePhase) * _PokeRipple * _RectSize.x * 0.45 * exp(-distPoke * 3.2) * heightFactor;
                    float2 dirPoke = toVert / distPoke;
                    // Indent gently downward/inward around finger point like soft marshmallow
                    pos.xy += dirPoke * (_PokeForce * 0.65 * pokeInfluence + rippleWave);
                    pos.y += _PokeForce * 0.55 * pokeInfluence;
                }

                float4 vPosition = UnityObjectToClipPos(pos);
                OUT.worldPosition = pos;
                OUT.vertex = vPosition;

                float2 pixelSize = vPosition.w;
                pixelSize /= abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));
                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                OUT.texcoord = TRANSFORM_TEX(uv, _MainTex);
                OUT.mask = half4(pos.xy * 2.0 - clampedRect.xy - clampedRect.zw,
                                 0.25 / (0.25 * half2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize.xy)));

                if (_UIVertexColorAlwaysGammaSpace && !IsGammaSpace())
                {
                    v.color.rgb = UIGammaToLinear(v.color.rgb);
                }
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float t = _CustomTime;
                float2 uv = IN.texcoord;

                // Subtle fragment ripple from touch point to enrich soft-body skin wave
                float2 pokeVec = uv - _PokeUV.xy;
                float pokeDist = length(pokeVec) + 1e-4;
                float fragRipple = sin(pokeDist * 26.0 - _PokePhase) * _PokeRipple * 0.42 * exp(-pokeDist * 3.4);
                float2 sampleUV = uv + (pokeVec / pokeDist) * fragRipple;

                half outMask = step(0.0, sampleUV.x) * step(sampleUV.x, 1.0) * step(0.0, sampleUV.y) * step(sampleUV.y, 1.0);
                half4 tex = (tex2D(_MainTex, saturate(sampleUV)) + _TextureSampleAdd);
                tex.a *= outMask;

                float lum = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                float bodyInterior = smoothstep(0.18, 0.42, lum) * smoothstep(0.25, 0.65, tex.a);
                float sparkleZone = smoothstep(0.76, 0.96, lum) * bodyInterior;

                fixed3 col = tex.rgb;

                // ------------------------------------------------------------------
                // 1. INTERNAL PARALLAX COSMIC NEBULA & DEEP STARFIELD (Inside Belly)
                // ------------------------------------------------------------------
                if (_IsTailMode < 0.5)
                {
                    // Smooth gradient isolating lower-to-mid cosmic belly without clouding upper face skin
                    float bellyMask = smoothstep(0.58, 0.26, sampleUV.y) * bodyInterior;

                    // Dual parallax aurora nebula bands flowing deep inside the glass belly
                    float2 nebulaUV1 = sampleUV + _ParallaxOffset.xy * 0.055;
                    float2 nebulaUV2 = sampleUV + _ParallaxOffset.xy * 0.105;

                    float flowA = sin(nebulaUV1.x * 8.5 + t * 0.55 + sin(nebulaUV1.y * 5.2 - t * 0.42));
                    float flowB = cos(nebulaUV1.y * 7.8 - t * 0.48 + cos(nebulaUV1.x * 6.0 + t * 0.36));
                    float nebulaDensity = pow(saturate((flowA * flowB) * 0.5 + 0.42), 1.8) * bellyMask;
                    col += _AuroraColor.rgb * (nebulaDensity * (_CausticStrength + _FeverAmount * 0.32));

                    // 2 parallax twinkling cosmic star layers deep behind the belly surface
                    float starsFar = starLayer(nebulaUV1 * float2(0.9536, 1.0), 11.0, t) * 0.65;
                    float starsNear = starLayer(nebulaUV2 * float2(0.9536, 1.0) + 0.37, 7.5, t * 1.2) * 0.90;
                    fixed3 starTint = lerp(_AuroraColor.rgb, fixed3(1.0, 0.95, 0.72), 0.55);
                    col += starTint * ((starsFar + starsNear) * bellyMask * (_SparkleStrength + _FeverAmount * 0.48));
                }

                // ------------------------------------------------------------------
                // 2. IRIDESCENT FRESNEL SILHOUETTE RIM + BIOLUMINESCENT TOUCH BLOOM
                // ------------------------------------------------------------------
                float2 px = float2(0.0085, 0.0085);
                float aL = tex2D(_MainTex, saturate(sampleUV - float2(px.x, 0))).a;
                float aR = tex2D(_MainTex, saturate(sampleUV + float2(px.x, 0))).a;
                float aD = tex2D(_MainTex, saturate(sampleUV - float2(0, px.y))).a;
                float aU = tex2D(_MainTex, saturate(sampleUV + float2(0, px.y))).a;
                float rimMask = saturate(1.0 - min(min(aL, aR), min(aD, aU))) * bodyInterior;

                // Steady soap-bubble cyan <-> violet rim shimmer travelling around silhouette (boosted in Fever)
                float rimShift = 0.5 + 0.5 * sin(atan2(sampleUV.y - 0.48, sampleUV.x - 0.49) * 2.0 + t * lerp(0.85, 3.6, _FeverAmount));
                fixed3 iridRim = lerp(_AuroraColor.rgb, _RimGlowColor.rgb, rimShift);
                fixed3 feverGold = fixed3(1.0, 0.86, 0.38);
                iridRim = lerp(iridRim, lerp(iridRim, feverGold, 0.5 + 0.5 * sin(t * 5.0 + sampleUV.y * 8.0)), _FeverAmount * 0.65);
                col += iridRim * (rimMask * (_RimStrength + _FeverAmount * 0.45));

                // Twinkling built-in golden belly stars
                float starTwinkle = 0.5 + 0.5 * sin(t * 2.4 + sampleUV.x * 16.0 + sampleUV.y * 19.0);
                col += fixed3(1.0, 0.94, 0.68) * (sparkleZone * pow(starTwinkle, 3.0) * _SparkleStrength * 0.65);

                // Bioluminescent touch bloom around tap/merge point
                float bloom = exp(-pokeDist * pokeDist * 24.0) * _PokeGlow * bodyInterior;
                col += lerp(_AuroraColor.rgb, fixed3(1.0, 0.92, 0.62), 0.35) * (bloom * 0.62);

                // ------------------------------------------------------------------
                // 3. ANALYTICAL GPU SDF CAT FACE (Eyes, Happy ^ Wink, :3, Tongue, Whiskers)
                // ------------------------------------------------------------------
                float whiskerAlpha = 0.0;
                float faceInkMask = 0.0;

                if (_IsTailMode < 0.5 && _ShowFace > 0.5)
                {
                    fixed3 inkCol = fixed3(44.0 / 255.0, 20.0 / 255.0, 12.0 / 255.0);
                    const float centerX = 0.491;

                    // Soft internal rosy cheek blush
                    float2 bLP = (sampleUV - float2(0.308, 0.634)) * float2(0.9536, 1.0) / float2(0.044, 0.024);
                    float2 bRP = (sampleUV - float2(0.674, 0.634)) * float2(0.9536, 1.0) / float2(0.044, 0.024);
                    float blush = max(exp(-dot(bLP, bLP) * 1.7), exp(-dot(bRP, bRP) * 1.7)) * lerp(0.38, 0.64, _HappySmile);
                    col = lerp(col, fixed3(1.0, 0.52, 0.48), blush * bodyInterior);

                    // Left & Right Eyes (smoothly morphs circle + catchlight -> curved ^ arc as blink/happy increases)
                    float2 panicJitter = float2(sin(t * 42.0), cos(t * 37.0)) * (0.0018 * _PanicAmount);
                    float2 gaze = _GazeOffset.xy * float2(0.016, 0.014) + panicJitter;
                    float2 pEyeL = (sampleUV - (float2(0.365, 0.672) + gaze)) * float2(0.9536, 1.0);
                    float2 pEyeR = (sampleUV - (float2(0.617, 0.672) + gaze)) * float2(0.9536, 1.0);

                    // Open button circles squash gently before closing into ^ arc (widen during Panic!)
                    float openL = saturate(1.0 - _BlinkL * 1.35);
                    float openR = saturate(1.0 - _BlinkR * 1.35);
                    float2 sqL = float2(pEyeL.x, pEyeL.y / max(0.18, lerp(0.18, 1.0, openL)));
                    float2 sqR = float2(pEyeR.x, pEyeR.y / max(0.18, lerp(0.18, 1.0, openR)));

                    float eyeRadIn = lerp(0.0230, 0.0295, _PanicAmount);
                    float eyeRadOut = eyeRadIn + 0.0035;
                    float circleL = (1.0 - smoothstep(eyeRadIn, eyeRadOut, length(sqL))) * smoothstep(0.0, 0.35, openL);
                    float circleR = (1.0 - smoothstep(eyeRadIn, eyeRadOut, length(sqR))) * smoothstep(0.0, 0.35, openR);

                    // Wide alarmed sclera ring on panic (composited after dark eye ink)
                    float panicWhiteL = 0.0;
                    float panicWhiteR = 0.0;
                    if (_PanicAmount > 0.08)
                    {
                        float pupilL = 1.0 - smoothstep(0.0085, 0.0115, length(pEyeL));
                        float pupilR = 1.0 - smoothstep(0.0085, 0.0115, length(pEyeR));
                        panicWhiteL = saturate(circleL - pupilL) * _PanicAmount * 0.90;
                        panicWhiteR = saturate(circleR - pupilR) * _PanicAmount * 0.90;
                    }

                    // Twin white specular eye catchlights + optional excited star sparkle
                    float catchL = (1.0 - smoothstep(0.0050, 0.0082, length(pEyeL - float2(-0.007, 0.008) - gaze * 0.25))) * circleL;
                    float catchR = (1.0 - smoothstep(0.0050, 0.0082, length(pEyeR - float2(-0.007, 0.008) - gaze * 0.25))) * circleR;

                    // Cozy half-lidded eyelid droop for Sleepy Yawn / relaxed purr states
                    float sleepyLidMask = 0.0;
                    if (_SleepyDroop > 0.01)
                    {
                        float lidBaseY = lerp(0.032, -0.003, saturate(_SleepyDroop));
                        float lidLineL = lidBaseY - (pEyeL.x * pEyeL.x) * 8.5;
                        float lidLineR = lidBaseY - (pEyeR.x * pEyeR.x) * 8.5;
                        float lidCutL = smoothstep(lidLineL + 0.0025, lidLineL - 0.0035, pEyeL.y);
                        float lidCutR = smoothstep(lidLineR + 0.0025, lidLineR - 0.0035, pEyeR.y);
                        float lidWeight = saturate(_SleepyDroop * 1.45);
                        circleL *= lerp(1.0, lidCutL, lidWeight);
                        circleR *= lerp(1.0, lidCutR, lidWeight);
                        catchL *= lerp(1.0, lidCutL, lidWeight);
                        catchR *= lerp(1.0, lidCutR, lidWeight);

                        float dLidL = abs(pEyeL.y - lidLineL) + max(0.0, abs(pEyeL.x) - 0.024) * 1.6;
                        float dLidR = abs(pEyeR.y - lidLineR) + max(0.0, abs(pEyeR.x) - 0.024) * 1.6;
                        float sleepyShow = smoothstep(0.06, 0.35, _SleepyDroop);
                        sleepyLidMask = max(
                            (1.0 - smoothstep(0.0040, 0.0066, dLidL)) * smoothstep(0.0, 0.35, openL),
                            (1.0 - smoothstep(0.0040, 0.0066, dLidR)) * smoothstep(0.0, 0.35, openR)
                        ) * sleepyShow;
                    }

                    // Starry diamond anime glint inside open eyes when excited or popping peekaboo
                    float starGlintL = 0.0;
                    float starGlintR = 0.0;
                    if (_EyeSparkle > 0.03)
                    {
                        float2 spL = abs(pEyeL - float2(0.0055, -0.0055));
                        float2 spR = abs(pEyeR - float2(0.0055, -0.0055));
                        float sparklePulse = 0.78 + 0.22 * sin(t * 14.0);
                        starGlintL = (1.0 - smoothstep(0.026, 0.035, pow(spL.x + 1e-5, 0.65) + pow(spL.y + 1e-5, 0.65))) * circleL * _EyeSparkle * sparklePulse;
                        starGlintR = (1.0 - smoothstep(0.026, 0.035, pow(spR.x + 1e-5, 0.65) + pow(spR.y + 1e-5, 0.65))) * circleR * _EyeSparkle * sparklePulse;
                    }

                    // Curved happy ^ wink arcs fading smoothly in when blink > 0.35 (sca = cos,sin identity)
                    float2 winkSca = float2(1.0, 0.0);
                    float2 winkScb = float2(sin(1.08), cos(1.08));
                    float arcL = 1.0 - smoothstep(0.0046, 0.0074, sdArc(pEyeL - float2(0.0, -0.015), winkSca, winkScb, 0.028, 0.0));
                    float arcR = 1.0 - smoothstep(0.0046, 0.0074, sdArc(pEyeR - float2(0.0, -0.015), winkSca, winkScb, 0.028, 0.0));
                    float showWinkL = smoothstep(0.32, 0.72, _BlinkL);
                    float showWinkR = smoothstep(0.32, 0.72, _BlinkR);

                    float finalEyeL = max(circleL, arcL * showWinkL);
                    float finalEyeR = max(circleR, arcR * showWinkR);
                    float eyesMask = max(max(finalEyeL, finalEyeR), sleepyLidMask);

                    // Determined / Angry anime eyebrows during Boss Monster alert
                    if (_AlertAngry > 0.05)
                    {
                        float dBrowL = sdSegment(sampleUV, float2(0.335, 0.715), float2(0.398, 0.696));
                        float dBrowR = sdSegment(sampleUV, float2(0.648, 0.715), float2(0.585, 0.696));
                        float browMask = (1.0 - smoothstep(0.0048, 0.0072, min(dBrowL, dBrowR))) * smoothstep(0.05, 0.35, _AlertAngry);
                        faceInkMask = max(faceInkMask, browMask);
                    }

                    // Cute pink tongue peek below center of :3 when happy/celebrating/poked
                    float tongueShow = _HappySmile * saturate(1.0 - _MouthOpen * 0.9);
                    if (tongueShow > 0.05)
                    {
                        float2 tPt = (sampleUV - float2(centerX, 0.630 - tongueShow * 0.007)) * float2(0.9536, 1.0);
                        tPt /= float2(0.018 * (0.4 + 0.6 * tongueShow), 0.022 * tongueShow);
                        float tongue = (1.0 - smoothstep(0.75, 1.02, length(tPt))) * step(tPt.y, 0.25) * tongueShow;
                        col = lerp(col, fixed3(1.0, 0.44, 0.56), tongue * 0.92);
                        // Delicate dark border around peeking tongue
                        float tongueRim = (smoothstep(0.72, 0.90, length(tPt)) - smoothstep(0.96, 1.15, length(tPt))) * step(tPt.y, 0.2) * tongueShow;
                        faceInkMask = max(faceInkMask, tongueRim * 0.85);
                    }

                    // Open rounded "O" mouth for Yawns, Peekaboo surprises, and Cheers
                    if (_MouthOpen > 0.03)
                    {
                        float2 mOpenPt = (sampleUV - float2(centerX, 0.629 - _MouthOpen * 0.004)) * float2(0.9536, 1.0);
                        mOpenPt /= float2(lerp(0.012, 0.024, _MouthOpen), max(0.006, 0.030 * _MouthOpen));
                        float dOpenOval = length(mOpenPt);
                        float openFade = smoothstep(0.04, 0.22, _MouthOpen);
                        float openFill = (1.0 - smoothstep(0.84, 1.0, dOpenOval)) * openFade;
                        float openRim = (1.0 - smoothstep(0.0, 0.26, abs(dOpenOval - 0.94))) * openFade;
                        fixed3 mouthInner = lerp(fixed3(0.74, 0.20, 0.32), fixed3(1.0, 0.54, 0.64), smoothstep(0.25, -0.75, mOpenPt.y));
                        col = lerp(col, mouthInner, openFill * 0.96);
                        faceInkMask = max(faceInkMask, openRim);
                    }

                    // Classic Pusheen ':3' double U-lobe smile via analytic IQ sdArc (fades into open mouth or wavy panic mouth)
                    float2 mouthLocal = float2(abs(sampleUV.x - centerX) * 0.9536, sampleUV.y - 0.646);
                    // Rotate downward around -Y with slight cheeky outward tilt (sca = cos,sin)
                    float2 mSca = float2(cos(0.06), sin(0.06));
                    float2 mScb = float2(sin(1.66), cos(1.66));
                    float dMouth = sdArc(float2(mouthLocal.x - 0.023, -(mouthLocal.y - 0.006)), mSca, mScb, 0.023, 0.0);
                    float mouthMask = (1.0 - smoothstep(0.0052, 0.0076, dMouth)) * saturate(1.0 - _MouthOpen * 1.35) * saturate(1.0 - _PanicAmount * 1.35);

                    // Nervous wavy mouth + anime sweat drop when Danger Panic is active
                    if (_PanicAmount > 0.08)
                    {
                        float mx = sampleUV.x - centerX;
                        float waveY = 0.638 + sin(mx * 165.0 + t * 18.0) * 0.0048 * _PanicAmount;
                        float dPanicMouth = abs(sampleUV.y - waveY) + max(0.0, abs(mx) - 0.036) * 2.0;
                        float panicMouthMask = (1.0 - smoothstep(0.0045, 0.0072, dPanicMouth)) * smoothstep(0.08, 0.35, _PanicAmount);
                        mouthMask = max(mouthMask, panicMouthMask);

                        // Sliding anime blue sweat drop on right temple
                        float dropCycle = frac(t * 0.95);
                        float2 dropCenter = float2(0.742, 0.748 - dropCycle * 0.055);
                        float2 dPt = (sampleUV - dropCenter) * float2(0.9536, 1.0);
                        dPt.x /= lerp(0.015, 0.005, saturate((dPt.y + 0.015) / 0.038));
                        dPt.y /= 0.024;
                        float sweatFade = smoothstep(0.0, 0.15, dropCycle) * (1.0 - smoothstep(0.75, 1.0, dropCycle)) * _PanicAmount;
                        float sweatFill = (1.0 - smoothstep(0.78, 1.02, length(dPt))) * sweatFade;
                        float sweatRim = (smoothstep(0.72, 0.88, length(dPt)) - smoothstep(0.96, 1.12, length(dPt))) * sweatFade;
                        col = lerp(col, fixed3(0.45, 0.88, 1.0), sweatFill * 0.92);
                        faceInkMask = max(faceInkMask, sweatRim * 0.85);
                    }

                    // Symmetrical cheek whiskers flexing softly with taps/ears
                    float2 wP = float2(abs(sampleUV.x - centerX) * 0.9536, sampleUV.y);
                    float wFlex = _WhiskerFlex;
                    float dwTop = sdSegment(wP, float2(0.312, 0.671), float2(0.422, 0.691 + wFlex));
                    float dwBot = sdSegment(wP, float2(0.318, 0.641), float2(0.426, 0.625 - wFlex * 0.8));
                    whiskerAlpha = 1.0 - smoothstep(0.0050, 0.0074, min(dwTop, dwBot));

                    faceInkMask = max(faceInkMask, max(eyesMask, max(mouthMask, whiskerAlpha)));
                    col = lerp(col, inkCol, faceInkMask);
                    col = lerp(col, fixed3(1.0, 0.98, 0.96), saturate(max(panicWhiteL, panicWhiteR)));
                    // Glossy catchlights + starry glints on top of button eyes
                    float eyeHighlightL = max(catchL, starGlintL) * (1.0 - showWinkL * step(sampleUV.x, centerX));
                    float eyeHighlightR = max(catchR, starGlintR) * (1.0 - showWinkR * step(centerX, sampleUV.x));
                    col = lerp(col, fixed3(1.0, 0.99, 0.95), saturate(max(eyeHighlightL, eyeHighlightR)));
                }

                // ------------------------------------------------------------------
                // 4. COHESIVE GLASS-JELLY TRANSPARENCY COMPOSITE
                // ------------------------------------------------------------------
                float combinedRawAlpha = max(tex.a, whiskerAlpha);
                float crispFeatureMask = saturate(rimMask * 0.72 + sparkleZone * 0.82 + faceInkMask);
                float effectiveLayerAlpha = lerp(_OutlineAlpha, _InteriorAlpha, bodyInterior);
                effectiveLayerAlpha = lerp(effectiveLayerAlpha, _OutlineAlpha, crispFeatureMask);

                half4 finalColor = half4(col, combinedRawAlpha * IN.color.a * effectiveLayerAlpha);

                #if UNITY_UI_CLIP_RECT
                half2 m = saturate((_ClipRect.zw - _ClipRect.xy - abs(IN.mask.xy)) * IN.mask.zw);
                finalColor *= m.x * m.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(finalColor.a - 0.001);
                #endif

                return finalColor;
            }
            ENDCG
        }
    }
}
