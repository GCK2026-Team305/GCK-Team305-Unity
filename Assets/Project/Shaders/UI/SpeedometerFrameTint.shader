Shader "UI/Team305/SpeedometerFrameTint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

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
            "CanUseSpriteAtlas"="False"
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
            Name "Default"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            v2f vert(appdata_t input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.worldPosition = input.vertex;
                output.vertex = UnityObjectToClipPos(output.worldPosition);
                output.texcoord = TRANSFORM_TEX(input.texcoord, _MainTex);
                output.color = input.color * _Color;
                return output;
            }

            fixed IsTransparent(float2 uv)
            {
                return 1.0h - step(0.1h, tex2D(_MainTex, uv).a);
            }

            fixed4 frag(v2f input) : SV_Target
            {
                fixed4 spriteColor = tex2D(_MainTex, input.texcoord) + _TextureSampleAdd;
                fixed maximumChannel = max(spriteColor.r, max(spriteColor.g, spriteColor.b));
                fixed darkPixel = step(maximumChannel, 0.35h) * step(0.5h, spriteColor.a);

                const float edgeProbe = 0.006f;
                fixed nearTransparentEdge = max(
                    max(
                        IsTransparent(input.texcoord + float2(edgeProbe, edgeProbe)),
                        IsTransparent(input.texcoord + float2(edgeProbe, -edgeProbe))
                    ),
                    max(
                        IsTransparent(input.texcoord + float2(-edgeProbe, edgeProbe)),
                        IsTransparent(input.texcoord - float2(edgeProbe, edgeProbe))
                    )
                );

                fixed frameMask = darkPixel * nearTransparentEdge;
                fixed textureStrength = saturate(0.65h + maximumChannel);
                spriteColor.rgb = lerp(
                    spriteColor.rgb,
                    input.color.rgb * textureStrength,
                    frameMask
                );
                spriteColor.a *= input.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                spriteColor.a *= UnityGet2DClipping(input.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(spriteColor.a - 0.001h);
                #endif

                return spriteColor;
            }
            ENDCG
        }
    }
}
