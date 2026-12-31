Shader "UI/SoftAlphaMask"
{
    Properties
    {
        [PerRendererData] _MainTex ("Main Texture", 2D) = "white" {}
        _MaskTex ("Mask Texture", 2D) = "white" {}

        _Color ("Tint", Color) = (1,1,1,1)

        _Feather ("Feather", Range(0.0, 1.0)) = 0.01
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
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

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            sampler2D _MainTex;
            sampler2D _MaskTex;

            float4 _Color;
            float _Feather;

            v2f vert(appdata v)
            {
                v2f o;

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;

                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col =
                    tex2D(_MainTex, i.uv) * i.color;

                // The circular mask already contains the base opacity.
                // Feather only widens the inward fade, never moving the UVs.
                float maskAlpha = tex2D(_MaskTex, i.uv).a;
                float distanceToEdge = 1.0 - length(i.uv * 2.0 - 1.0);
                float width = saturate(_Feather);
                float fade = width > 0.0
                    ? smoothstep(0.0, max(width, 0.00001), distanceToEdge)
                    : 1.0;

                // Match the original opacity at Feather = 0.
                col.a *= maskAlpha * maskAlpha * fade;

                return col;
            }

            ENDCG
        }
    }
}