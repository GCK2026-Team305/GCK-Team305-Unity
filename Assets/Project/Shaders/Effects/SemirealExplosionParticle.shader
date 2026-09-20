Shader "Project/Semireal Explosion Particle"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [HDR][MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _Brightness("Brightness", Float) = 1
        _AlphaPower("Alpha Power", Range(0.2, 3)) = 1
        _LightingInfluence("Environment Lighting", Range(0, 1)) = 0
        _SoftDistance("Intersection Fade Distance", Float) = 0.2
        _CameraFadeDistance("Camera Fade Distance", Float) = 0.3
        [Toggle(_FLIPBOOK_BLENDING)] _FlipbookBlending("Flipbook Blending", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 10
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite("ZWrite", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("ZTest", Float) = 4
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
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
            #pragma multi_compile_fog
            #pragma shader_feature_local _FLIPBOOK_BLENDING
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Brightness;
                half _AlphaPower;
                half _LightingInfluence;
                float _SoftDistance;
                float _CameraFadeDistance;
                half _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float blend : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float3 depthFogBlend : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.color = input.color;
                output.uv.xy = TRANSFORM_TEX(input.uv.xy, _BaseMap);
                output.uv.zw = TRANSFORM_TEX(input.uv.zw, _BaseMap);
                output.depthFogBlend = float3(-position.positionVS.z, ComputeFogFactor(position.positionCS.z), input.blend);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy);
                #if defined(_FLIPBOOK_BLENDING)
                    color = lerp(color, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.zw), saturate(input.depthFogBlend.z));
                #endif
                color *= input.color * _BaseColor;
                half3 environment = clamp(SampleSH(half3(0, 1, 0)) * .7h + GetMainLight().color * .35h, .08h, 1.3h);
                color.rgb *= _Brightness * lerp(half3(1, 1, 1), environment, _LightingInfluence);
                color.a = pow(saturate(color.a), _AlphaPower);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = SampleSceneDepth(screenUV);
                float sceneDepth = unity_OrthoParams.w == 0 ? LinearEyeDepth(depth, _ZBufferParams) : LinearDepthToEyeDepth(depth);
                color.a *= saturate((sceneDepth - input.depthFogBlend.x) / max(.001, _SoftDistance));
                color.a *= saturate((input.depthFogBlend.x - _ProjectionParams.y) / max(.001, _CameraFadeDistance));
                half3 fogColor = _DstBlend == 1 ? half3(0, 0, 0) : unity_FogColor.rgb;
                color.rgb = MixFogColor(color.rgb, fogColor, input.depthFogBlend.y);
                return color;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
