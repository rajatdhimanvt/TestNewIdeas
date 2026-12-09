Shader "GeometryBoxMaze/SpotlightMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Dim Color", Color) = (0.02, 0.04, 0.08, 0.78)
        _ScreenAspect ("Screen Aspect (W/H)", Float) = 0.5625
        _Hole0 ("Hole 0 (UV.xy, RadiusV, Feather)", Vector) = (0.5, 0.5, 0.0, 0.02)
        _Hole1 ("Hole 1 (UV.xy, RadiusV, Feather)", Vector) = (0.5, 0.5, 0.0, 0.02)
        _Hole2 ("Hole 2 (UV.xy, RadiusV, Feather)", Vector) = (0.5, 0.5, 0.0, 0.02)
        _Hole3 ("Hole 3 (UV.xy, RadiusV, Feather)", Vector) = (0.5, 0.5, 0.0, 0.02)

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
            float _ScreenAspect;
            float4 _Hole0;
            float4 _Hole1;
            float4 _Hole2;
            float4 _Hole3;

            float HoleMask(float2 uv, float4 hole, float aspect)
            {
                if (hole.z <= 0.0001) return 1.0;
                float2 d = uv - hole.xy;
                d.x *= aspect;
                float dist = length(d);
                float feather = max(0.004, hole.w);
                return smoothstep(hole.z - feather, hole.z + feather, dist);
            }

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
                fixed4 col = tex2D(_MainTex, i.texcoord) * i.color;
                float aspect = max(0.25, _ScreenAspect);
                float mask = 1.0;
                mask *= HoleMask(i.texcoord, _Hole0, aspect);
                mask *= HoleMask(i.texcoord, _Hole1, aspect);
                mask *= HoleMask(i.texcoord, _Hole2, aspect);
                mask *= HoleMask(i.texcoord, _Hole3, aspect);
                col.a *= mask;
                return col;
            }
            ENDCG
        }
    }
}
