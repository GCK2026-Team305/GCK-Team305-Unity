Shader "Team305/UI/StageLocked"
{
    Properties
    {
        [PerRendererData] _MainTex ("Main Tex", 2D) = "white" {}
        _Brightness ("Brightness", Float) = .3
    }

    SubShader
    {
        Tags
        { 
            "Queue" = "Transparent" 
            "IgnoreProjector" = "True" 
            "RenderType" = "Transparent" 
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma fragment frag
            #pragma vertex vert
            #include "UnityCG.cginc"
            
            struct appdata_t 
            {
                float4 vertex   : POSITION0;
                float4 color    : COLOR0;
                float2 uv : TEXCOORD0;
            };

            struct v2f 
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR0;
                half2 uv  : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed _Brightness;

            fixed3 Grayscale(fixed3 color)
            {
                return dot(color, float3(0.3, 0.59, 0.11));
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f t) : SV_Target 
            {
                fixed4 tex = tex2D(_MainTex, t.uv) * t.color;
                fixed4 final;
                final.rgb = Grayscale(tex.rgb) * _Brightness * tex.a;
                final.a = tex.a;
                return final;
            }
    
        ENDCG
        }
    }
}