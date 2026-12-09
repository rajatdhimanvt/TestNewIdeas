Shader "GeometryBoxMaze/AcrylicLidSweep"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TiltXY ("Mobile Tilt XY", Vector) = (0,0,0,0)
        _SweepStrength ("Sweep Gloss Intensity", Range(0.0, 1.0)) = 0.28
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

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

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
            float4 _TiltXY;
            float _SweepStrength;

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
                fixed4 baseCol = tex2D(_MainTex, i.texcoord) * i.color;

                // Diagonal specular glass band sliding subtly as player tilts phone
                float shift = _TiltXY.x * 0.28 - _TiltXY.y * 0.22 + sin(_Time.y * 0.55) * 0.04;
                float diag = (i.texcoord.x * 0.72 + i.texcoord.y * 0.68) - 0.70 - shift;

                float broadBand = exp(-diag * diag * 26.0);
                float sharpBand = exp(-(diag - 0.09) * (diag - 0.09) * 180.0);

                // Subtle perimeter acrylic bevel highlight
                float2 edgeDist = min(i.texcoord, 1.0 - i.texcoord);
                float minEdge = min(edgeDist.x, edgeDist.y);
                float edgeRim = smoothstep(0.032, 0.004, minEdge) * 0.22;

                float glossAlpha = saturate((broadBand * 0.65 + sharpBand * 0.85) * _SweepStrength + edgeRim);
                // Keep bright glass color where base texture alpha is 0 so transparent areas never darken
                fixed3 baseRgb = baseCol.a > 0.001 ? baseCol.rgb : fixed3(0.94, 0.98, 1.0) * i.color.rgb;
                fixed3 rgb = lerp(baseRgb, fixed3(0.96, 0.99, 1.0), saturate(glossAlpha));
                float outAlpha = saturate(baseCol.a + glossAlpha * 0.35 * i.color.a);
                return fixed4(rgb, outAlpha);
            }
            ENDCG
        }
    }
}
