Shader "GeometryBoxMaze/BallRoll3D"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _BaseColor ("Marble Base Color", Color) = (0.78, 0.83, 0.90, 1)
        _AccentColor ("Marble Swirl / Accent", Color) = (0.26, 0.62, 0.96, 1)
        _SkinMode ("Skin Pattern Mode", Float) = 0.0
        _DiscRadius ("UV Sphere Radius", Float) = 0.484
        _HighlightDir ("Light Offset XY", Vector) = (-0.36, 0.44, 0, 0)
        _RollRow0 ("Roll Matrix Row 0", Vector) = (1, 0, 0, 0)
        _RollRow1 ("Roll Matrix Row 1", Vector) = (0, 1, 0, 0)
        _RollRow2 ("Roll Matrix Row 2", Vector) = (0, 0, 1, 0)
        _SpeedNorm ("Normalized Speed", Range(0.0, 1.0)) = 0.0
        _BrakeGlow ("Brake Shield Glow", Range(0.0, 1.0)) = 0.0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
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
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _BaseColor;
            fixed4 _AccentColor;
            float _SkinMode;
            float _DiscRadius;
            float4 _HighlightDir;
            float4 _RollRow0;
            float4 _RollRow1;
            float4 _RollRow2;
            float _SpeedNorm;
            float _BrakeGlow;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 spriteSample = tex2D(_MainTex, i.texcoord);
                float2 p = (i.texcoord - float2(0.5, 0.5)) / max(0.25, _DiscRadius);
                float r2 = dot(p, p);
                if (r2 > 1.04) discard;

                float r = sqrt(max(0.0, r2));
                float nz = sqrt(max(0.0001, 1.0 - min(0.9999, r2)));
                float3 n = float3(p.x, p.y, nz);

                // Rotate surface normal in local 3D marble space using integrated roll matrix
                float3 rotatedN = float3(
                    dot(_RollRow0.xyz, n),
                    dot(_RollRow1.xyz, n),
                    dot(_RollRow2.xyz, n)
                );

                // Spherical coordinates on rolled ball surface
                float lon = atan2(rotatedN.x, rotatedN.z);
                float lat = asin(clamp(rotatedN.y, -1.0, 1.0));

                float3 albedo = _BaseColor.rgb;
                float3 accent = _AccentColor.rgb;

                // Skin 0: Brushed Chrome Steel Bearing with subtle machined rings & cross-seam so 3D spin is crisp
                if (_SkinMode < 0.5)
                {
                    float brushed = sin(rotatedN.y * 28.0 + sin(lon * 3.0) * 1.4) * 0.5 + 0.5;
                    float seam = smoothstep(0.09, 0.02, abs(rotatedN.y)) * 0.25 + smoothstep(0.10, 0.02, abs(rotatedN.x)) * 0.14;
                    float microDots = smoothstep(0.92, 0.98, cos(lon * 6.0) * cos(lat * 6.0));
                    albedo = lerp(albedo * 0.80, albedo * 1.08, brushed);
                    albedo = lerp(albedo, accent, saturate(seam * 0.55 + microDots * 0.35));
                }
                // Skin 1: Cat's-Eye Glass Marble (curved internal ribbon wave)
                else if (_SkinMode < 1.5)
                {
                    float swirl = sin(lon * 2.0 + rotatedN.y * 5.2 + cos(lat * 4.0) * 1.6);
                    float ribbon = smoothstep(0.15, 0.72, swirl);
                    float coreGlow = smoothstep(0.92, 0.45, r);
                    albedo = lerp(albedo * 0.62, accent * 1.18, ribbon);
                    albedo += accent * (coreGlow * 0.22);
                }
                // Skin 2: Neon Plasma Circuit Core
                else if (_SkinMode < 2.5)
                {
                    float gridA = smoothstep(0.75, 0.96, abs(sin(lon * 4.0)));
                    float gridB = smoothstep(0.75, 0.96, abs(sin(lat * 5.0 + lon * 1.5)));
                    float energy = saturate(gridA + gridB);
                    albedo = lerp(albedo * 0.38, accent * 1.35, energy);
                }
                // Skin 3: Golden Vintage Brass Compass Ball
                else if (_SkinMode < 3.5)
                {
                    float eqBand = smoothstep(0.14, 0.03, abs(rotatedN.y));
                    float meridian = smoothstep(0.11, 0.02, abs(sin(lon * 2.0)));
                    albedo = lerp(albedo * 0.85, accent * 1.25, saturate(eqBand + meridian * 0.6));
                }
                // Skin 4: Volcanic Lava Core
                else if (_SkinMode < 4.5)
                {
                    float crack = sin(lon * 5.0 + sin(lat * 6.0) * 2.2) * cos(lat * 4.5 - rotatedN.x * 3.0);
                    float magma = smoothstep(0.28, 0.68, crack);
                    albedo = lerp(albedo * 0.25, accent * 1.45, magma);
                }
                // Skin 5: Cosmic Iridescent Prism
                else
                {
                    float huePhase = lon * 0.8 + lat * 1.3 + _Time.y * 0.7;
                    float3 rainbow = 0.55 + 0.45 * cos(huePhase + float3(0.0, 2.094, 4.188));
                    float band = smoothstep(0.2, 0.85, sin(rotatedN.y * 7.0 + lon * 3.0) * 0.5 + 0.5);
                    albedo = lerp(albedo * 0.72, rainbow * 1.15, band * 0.85);
                }

                // Studio 3-point marble lighting shifted subtly with mobile tilt
                float3 lightDir = normalize(float3(_HighlightDir.x - 0.35, _HighlightDir.y + 0.48, 0.78));
                float ndl = saturate(dot(n, lightDir));
                float3 viewDir = float3(0.0, 0.0, 1.0);
                float3 halfVec = normalize(lightDir + viewDir);
                float specMain = pow(saturate(dot(n, halfVec)), 36.0) * 1.15;
                float specBroad = pow(saturate(dot(n, halfVec)), 8.0) * 0.22;

                // Secondary subtle floor bounce & studio sky reflection
                float horizonEnv = smoothstep(-0.35, 0.55, rotatedN.y * 0.35 + n.y * 0.65);
                float3 envReflect = lerp(float3(0.14, 0.19, 0.28), float3(0.92, 0.96, 1.0), horizonEnv) * 0.34;

                float fresnel = pow(1.0 - n.z, 2.8);
                float3 rimCol = lerp(accent, float3(0.32, 0.88, 1.0), _BrakeGlow);

                float3 finalRgb = albedo * (0.38 + 0.68 * ndl) + envReflect + float3(1.0, 0.99, 0.96) * (specMain + specBroad);
                finalRgb += rimCol * (fresnel * (0.38 + _SpeedNorm * 0.22 + _BrakeGlow * 0.75));
                finalRgb *= i.color.rgb;

                // Crisp anti-aliased sphere edge blended cleanly with sprite alpha
                float aa = fwidth(r);
                float discAlpha = 1.0 - smoothstep(1.0 - max(0.015, aa * 1.5), 1.0, r);
                float alpha = saturate(discAlpha * max(spriteSample.a, discAlpha)) * i.color.a;
                return fixed4(finalRgb, alpha);
            }
            ENDCG
        }
    }
}
