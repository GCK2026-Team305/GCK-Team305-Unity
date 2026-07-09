Shader "Obstacle/Oil"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.18, 0.75, 0.95, 0.55)
        _DeepColor ("Deep Color", Color) = (0.02, 0.18, 0.38, 0.72)
        _FoamColor ("Foam Color", Color) = (0.85, 0.98, 1.0, 0.75)
        _FlowSpeed ("Flow Speed", Range(0, 5)) = 1.2
        _WaveScale ("Wave Scale", Range(0.1, 8)) = 2.2
        _WaveHeight ("Wave Height", Range(0, 0.5)) = 0.08
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.35
        _Alpha ("Alpha", Range(0, 1)) = 0.32
        _Glossiness ("Smoothness", Range(0, 1)) = 0.92
        _SpecularPower ("Specular Power", Range(0, 2)) = 0.8
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
        }

        LOD 100

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float _FlowSpeed;
                float _WaveScale;
                float _WaveHeight;
                float _FoamAmount;
                float _Alpha;
                float _Glossiness;
                float _SpecularPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
            };

            float WavePattern(float2 position, float time)
            {
                float waveA = sin((position.x * 1.35 + time * 1.45) * _WaveScale);
                float waveB = sin((position.y * 1.85 - time * 1.05) * _WaveScale);
                float waveC = sin(((position.x + position.y) * 1.2 + time * 0.7) * _WaveScale);
                return (waveA + waveB + waveC) / 3.0;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float time = _Time.y * _FlowSpeed;

                float wave = WavePattern(positionWS.xz, time);
                positionWS.y += wave * _WaveHeight;

                OUT.positionWS = positionWS;
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                OUT.normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                OUT.viewDirWS = normalize(_WorldSpaceCameraPos.xyz - positionWS);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float time = _Time.y * _FlowSpeed;

                float2 flowA = IN.positionWS.xz * 0.22 + float2(time * 0.18, time * 0.05);
                float2 flowB = IN.positionWS.xz * 0.47 + float2(-time * 0.08, time * 0.2);

                float waveA = WavePattern(flowA, time);
                float waveB = WavePattern(flowB, time * 0.75);
                float ripple = saturate((waveA + waveB) * 0.5 + 0.5);

                float3 normalWS = normalize(IN.normalWS);
                float3 viewDirWS = normalize(IN.viewDirWS);

                float fresnel = pow(1.0 - saturate(dot(viewDirWS, normalWS)), 3.0);

                float colorMix = saturate(ripple * 0.65 + fresnel * 0.35);
                float4 waterColor = lerp(_DeepColor, _ShallowColor, colorMix);

                float foamMask = smoothstep(1.0 - _FoamAmount, 1.0, ripple);
                float3 finalColor = lerp(waterColor.rgb, _FoamColor.rgb, foamMask * 0.45);

                float3 fakeLightDir = normalize(float3(0.35, 0.8, 0.45));
                float diffuse = saturate(dot(normalWS, fakeLightDir)) * 0.45 + 0.55;

                float3 halfDir = normalize(fakeLightDir + viewDirWS);
                float specPower = lerp(16.0, 128.0, saturate(_Glossiness));
                float specular = pow(saturate(dot(normalWS, halfDir)), specPower);
                specular *= saturate(_SpecularPower) * 0.45;

                float3 emission = finalColor * (0.06 + fresnel * 0.16);
                float3 color = finalColor * diffuse + specular.xxx + emission;

                float alpha = saturate(_Alpha + fresnel * 0.08 + foamMask * 0.04);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}