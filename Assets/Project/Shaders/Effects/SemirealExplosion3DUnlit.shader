Shader "Project/Semireal Explosion 3D Unlit"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [HDR][MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [HDR] _RimColor("Rim Color", Color) = (1, 1, 1, 0)
        _Brightness("Brightness", Float) = 1
        _RimStrength("Rim Strength", Float) = 0
        _RimPower("Rim Power", Float) = 2
        _NoiseStrength("Noise Strength", Float) = 0
        _NoiseScale("Noise Scale", Float) = 1
        _Ambient("Ambient", Range(0, 1)) = 0.55
        _SurfaceContrast("Surface Contrast", Range(0, 1)) = 0.25
        _LightDirection("Fake Light Direction", Vector) = (0.35, 0.78, -0.45, 0)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [Enum(Off,0,On,1)] _ZWrite("ZWrite", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest", Float) = 4
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
            "RenderType" = "Opaque"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            ZTest [_ZTest]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _RimColor;
                half _Brightness;
                half _RimStrength;
                half _RimPower;
                half _NoiseStrength;
                half _NoiseScale;
                half _Ambient;
                half _SurfaceContrast;
                half4 _LightDirection;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                float2 uv : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                half3 lightDirWS = normalize(_LightDirection.xyz);
                half fresnel = pow(saturate(1.0h - abs(dot(normalWS, viewDirWS))), max(0.001h, _RimPower));
                half diffuse = saturate(dot(normalWS, lightDirWS) * 0.5h + 0.5h);
                half lighting = lerp(1.0h, lerp(_Ambient, 1.0h, diffuse), _SurfaceContrast);
                half noise = frac(sin(dot(input.positionWS * max(0.001h, _NoiseScale), float3(12.9898, 78.233, 37.719))) * 43758.5453);
                half shade = lighting * lerp(1.0h, lerp(0.76h, 1.18h, noise), _NoiseStrength);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 tint = _BaseColor * input.color * tex;
                half3 color = (tint.rgb * shade * _Brightness) + (_RimColor.rgb * fresnel * _RimStrength);
                half alpha = saturate(tint.a + (_RimColor.a * fresnel * _RimStrength));
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
