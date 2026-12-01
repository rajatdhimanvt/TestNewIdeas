Shader "BallMerge/UI/CosmicJellyWobble"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Liquid Jelly Wobble)]
        _WobbleAmp ("Wobble Amplitude", Range(0.0, 0.06)) = 0.014
        _WobbleSpeed ("Wobble Speed", Range(0.2, 12.0)) = 3.2
        _SquishAmount ("Landing Squish", Range(-0.25, 0.25)) = 0.0
        _CustomTime ("Unscaled Time", Float) = 0.0

        [Header(Cosmic Jelly Caustics and Rim)]
        _AuroraColor ("Aurora Shimmer Color", Color) = (0.35, 0.85, 1.0, 1.0)
        _RimGlowColor ("Rim Glow Color", Color) = (0.85, 0.60, 1.0, 1.0)
        _CausticStrength ("Caustic Shimmer", Range(0.0, 0.8)) = 0.20
        _RimStrength ("Inner Rim Glow", Range(0.0, 1.0)) = 0.36
        _SparkleStrength ("Sparkle Glint", Range(0.0, 1.0)) = 0.34
        _ThemeTintMix ("Theme Tint Influence", Range(0.0, 0.5)) = 0.14
        _InteriorAlpha ("Jelly Interior Opacity", Range(0.2, 1.0)) = 0.68
        _OutlineAlpha ("Outline and Highlight Opacity", Range(0.2, 1.0)) = 0.88

        [Header(Tap Ripple Wave)]
        _RippleStrength ("Tap Ripple Strength", Range(0.0, 0.05)) = 0.0
        _RipplePhase ("Tap Ripple Phase", Float) = 0.0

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
            Name "CosmicJelly"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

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
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float _UIMaskSoftnessX;
            float _UIMaskSoftnessY;
            int _UIVertexColorAlwaysGammaSpace;

            float _WobbleAmp;
            float _WobbleSpeed;
            float _SquishAmount;
            float _CustomTime;

            fixed4 _AuroraColor;
            fixed4 _RimGlowColor;
            float _CausticStrength;
            float _RimStrength;
            float _SparkleStrength;
            float _ThemeTintMix;
            float _InteriorAlpha;
            float _OutlineAlpha;

            float _RippleStrength;
            float _RipplePhase;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float4 vPosition = UnityObjectToClipPos(v.vertex);
                OUT.worldPosition = v.vertex;
                OUT.vertex = vPosition;

                float2 pixelSize = vPosition.w;
                pixelSize /= abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy));

                float4 clampedRect = clamp(_ClipRect, -2e10, 2e10);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.mask = half4(v.vertex.xy * 2.0 - clampedRect.xy - clampedRect.zw,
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
                float t = _CustomTime > 0.001 ? _CustomTime : _Time.y;
                float2 uv = IN.texcoord;

                // Smooth, cohesive gelatin cushion sway (low spatial frequency so ears/face never ripple weirdly)
                float hWeight = smoothstep(0.10, 0.82, uv.y);
                float centerX = uv.x - 0.5;
                float centerY = uv.y - 0.45;

                // Cohesive pendulum/jelly cushion shift across height rather than jagged S-waves
                float waveX = sin(uv.y * 1.8 - t * _WobbleSpeed) * _WobbleAmp * hWeight;
                float waveY = cos(uv.x * 1.3 + t * (_WobbleSpeed * 0.78)) * (_WobbleAmp * 0.45) * hWeight;

                // Volume-preserving plush belly squish
                float bellyWeight = sin(saturate(uv.y) * 3.14159);
                float squishX = -centerX * _SquishAmount * bellyWeight * 0.95;
                float squishY = (0.45 - uv.y) * _SquishAmount * 0.55;

                // Soft concentric tap ripple through belly
                float2 dVec = float2(centerX, centerY);
                float dLen = length(dVec) + 1e-4;
                float ripple = sin(dLen * 16.0 - _RipplePhase) * _RippleStrength * exp(-dLen * 2.8);
                float2 rippleOffset = (dVec / dLen) * ripple;

                float2 warpedUV = uv + float2(waveX + squishX, waveY + squishY) + rippleOffset;

                // Clamp cleanly and discard out-of-bounds UV bleed
                half outMask = step(0.0, warpedUV.x) * step(warpedUV.x, 1.0) * step(0.0, warpedUV.y) * step(warpedUV.y, 1.0);
                half4 tex = (tex2D(_MainTex, saturate(warpedUV)) + _TextureSampleAdd);
                tex.a *= outMask;

                // Luminance mask distinguishes dark comic ink outline (#2C140C) from translucent jelly body
                float lum = dot(tex.rgb, float3(0.299, 0.587, 0.114));
                float bodyInterior = smoothstep(0.18, 0.42, lum) * smoothstep(0.25, 0.65, tex.a);
                float sparkleZone = smoothstep(0.76, 0.96, lum) * bodyInterior;

                // Subtle Theme color tint blend on translucent interior
                fixed3 tintedInterior = lerp(tex.rgb, tex.rgb * (0.68 + 0.52 * IN.color.rgb), _ThemeTintMix * bodyInterior);

                // Slow flowing liquid galaxy caustics swirling in the lower translucent jelly
                float causticA = sin(warpedUV.x * 10.0 + t * 0.95 + sin(warpedUV.y * 6.0 - t * 0.72));
                float causticB = cos(warpedUV.y * 9.0 - t * 0.85 + cos(warpedUV.x * 6.5 + t * 0.65));
                float caustic = saturate((causticA * causticB) * 0.5 + 0.35);
                caustic = pow(caustic, 2.2) * bodyInterior * saturate(1.12 - warpedUV.y * 1.08);
                tintedInterior += _AuroraColor.rgb * (caustic * _CausticStrength);

                // Soft inner Fresnel-like silhouette rim glow
                float2 px = float2(0.008, 0.008);
                float aL = tex2D(_MainTex, saturate(warpedUV - float2(px.x, 0))).a;
                float aR = tex2D(_MainTex, saturate(warpedUV + float2(px.x, 0))).a;
                float aD = tex2D(_MainTex, saturate(warpedUV - float2(0, px.y))).a;
                float aU = tex2D(_MainTex, saturate(warpedUV + float2(0, px.y))).a;
                float edgeGrad = saturate(1.0 - min(min(aL, aR), min(aD, aU)));
                float rimMask = edgeGrad * bodyInterior;
                tintedInterior += _RimGlowColor.rgb * (rimMask * _RimStrength);

                // Gentle twinkling glints across golden stars & galaxy highlights inside the belly
                float twinkleWave = 0.5 + 0.5 * sin(t * 2.8 + warpedUV.x * 17.0 + warpedUV.y * 21.0);
                float highlightZone = smoothstep(0.68, 0.92, lum) * bodyInterior;
                tintedInterior += fixed3(1.0, 0.94, 0.68) * (highlightZone * pow(twinkleWave, 3.0) * _SparkleStrength);

                // Glass-jelly translucent backdrop: creamy body lets cosmic menu show gently through while stars/rim stay clear
                float interiorFade = lerp(_OutlineAlpha, _InteriorAlpha, bodyInterior);
                interiorFade = lerp(interiorFade, _OutlineAlpha, saturate(rimMask * 0.75 + sparkleZone * 0.8));

                half4 finalColor = half4(tintedInterior, tex.a * IN.color.a * interiorFade);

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
