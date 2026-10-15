Shader "UI/Team305/SpeedometerFrameTint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        // =========================================================================
        // エンジン蒸かし（Revving）演出用パラメータ
        // =========================================================================
        // 演出全体の強度（0.0で通常表示、1.0で最大演出）
        _RevvingIntensity ("Revving Intensity", Range(0.0, 1.0)) = 0.5
        // 熱気による空気の揺らぎ（陽炎）の細かさ・波の周波数
        _HeatDistortionFrequency ("Distortion Frequency", Float) = 15.0
        // 熱気による空気の揺らぎ（陽炎）の揺れ幅
        _HeatDistortionAmplitude ("Distortion Amplitude", Float) = 0.006
        // エンジンの爆発・回転数に合わせた明滅（パルス）の速さ
        _RevPulseFrequency ("Pulse Frequency", Float) = 12.0
        // エンジン過熱・爆発をイメージした発光カラー
        _RevGlowColor ("Engine Glow Color", Color) = (1.0, 0.35, 0.05, 1.0)
        // 発光の最大輝度
        _RevGlowIntensity ("Glow Intensity", Range(0.0, 2.0)) = 0.8

        // =========================================================================
        // 速度連動ラジアルブラー（脈動）用パラメータ
        // =========================================================================
        // 最大ブラーの強度（広がり幅）
        _RadialBlurStrength ("Radial Blur Strength", Range(0.0, 0.08)) = 0.025
        // ブラーの中心となるUV座標（通常は中央の 0.5, 0.5）
        _RadialBlurCenter ("Radial Blur Center", Vector) = (0.5, 0.5, 0.0, 0.0)
        // ブラーが脈打つ周期（周波数）
        _BlurPulseFrequency ("Blur Pulse Frequency", Float) = 14.0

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

            // =========================================================================
            // C#スクリプトおよびマテリアルから渡される演出制御変数
            // =========================================================================
            // 蒸かし演出全体の適用強度
            half _RevvingIntensity;
            // 熱気歪みの波の周波数
            half _HeatDistortionFrequency;
            // 熱気歪みの振幅（オフセット量）
            half _HeatDistortionAmplitude;
            // 脈動パルスの周波数
            half _RevPulseFrequency;
            // 脈動発光の加算カラー
            fixed4 _RevGlowColor;
            // 脈動発光の強度
            half _RevGlowIntensity;

            // =========================================================================
            // 速度連動ラジアルブラー用のシェーダー変数
            // =========================================================================
            half _RadialBlurStrength;
            float4 _RadialBlurCenter;
            half _BlurPulseFrequency;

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
                // 経過時間（秒単位）を取得
                float elapsedTimeSeconds = _Time.y;
                // ---------------------------------------------------------------------
                // 1. 熱気歪み（ヒートヘイズ）の計算
                // ---------------------------------------------------------------------
                // Y座標と時間からX方向の揺らぎ波を生成
                float distortionWaveX = sin(elapsedTimeSeconds * _HeatDistortionFrequency + input.texcoord.y * 30.0f);
                // X座標と時間からY方向の揺らぎ波を生成
                float distortionWaveY = cos(elapsedTimeSeconds * _HeatDistortionFrequency * 0.8f + input.texcoord.x * 25.0f);
                // 演出強度を乗算して歪ませたUV座標を算出
                float2 distortedTexcoord = input.texcoord + float2(distortionWaveX, distortionWaveY) * (_HeatDistortionAmplitude * _RevvingIntensity);
                // 歪ませたUV座標でスプライトテクスチャをサンプリング
                // fixed4 spriteColor = tex2D(_MainTex, distortedTexcoord) + _TextureSampleAdd;
                
                // ---------------------------------------------------------------------
                // 2. 速度連動 × 脈動ラジアルブラーの計算
                // ---------------------------------------------------------------------
                // 中心から現在のUV座標への方向ベクトルを算出
                float2 directionFromCenter = distortedTexcoord - _RadialBlurCenter.xy;
                // エンジンの鼓動に合わせてブラーが波打つ脈動係数を算出（0.2?1.0）
                // 完全にゼロにならず最低限のブレを保つため最低値を0.2に設定
                float blurPulseWave = (sin(elapsedTimeSeconds * _BlurPulseFrequency) + 1.0f) * 0.5f;
                float blurPulseFactor = lerp(0.2f, 1.0f, blurPulseWave * blurPulseWave);
                // 速度（_RevvingIntensity）と鼓動（blurPulseFactor）に応じたブラー幅を計算
                float currentBlurAmount = _RadialBlurStrength * _RevvingIntensity * blurPulseFactor;
                // サンプリング回数定数（UIパフォーマンスを保つため4回サンプリング）
                const int BLUR_SAMPLE_COUNT = 4;
                fixed4 accumulatedSampleColor = fixed4(0.0f, 0.0f, 0.0f, 0.0f);
                // 中心方向に向けてUVをずらしながらサンプリングして加算
                for (int sampleIndex = 0; sampleIndex < BLUR_SAMPLE_COUNT; sampleIndex++)
                {
                    // 0.0から1.0までのステップ比率
                    float sampleStepRatio = (float)sampleIndex / (float)(BLUR_SAMPLE_COUNT - 1);
                    // 中心へ向かってオフセットさせたUV座標
                    float2 sampleTexcoord = distortedTexcoord - directionFromCenter * (sampleStepRatio * currentBlurAmount);
                    accumulatedSampleColor += tex2D(_MainTex, sampleTexcoord);
                }
                // サンプリング数で割って平均化し、加算補正値を加える
                fixed4 spriteColor = (accumulatedSampleColor / (float)BLUR_SAMPLE_COUNT) + _TextureSampleAdd;

                // ---------------------------------------------------------------------
                // 3. 既存の外枠検出処理（ブラー後のテクスチャから検出）
                // ---------------------------------------------------------------------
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

                // ---------------------------------------------------------------------
                // 4. エンジン脈動発光（レブパルス）の計算
                // ---------------------------------------------------------------------
                // サイン波を 0.0 ? 1.0 の範囲に正規化
                float pulseCycle = (sin(elapsedTimeSeconds * _RevPulseFrequency) + 1.0f) * 0.5f;
                // ピストンの鋭い爆発感を出すために二乗してキレを出す
                float pulseSharpness = pulseCycle * pulseCycle;
                // 最終的な発光強度を算出
                float currentGlowPower = pulseSharpness * _RevGlowIntensity * _RevvingIntensity;
                // スプライトの不透明部分に対して熱気発光カラーを加算
                spriteColor.rgb += _RevGlowColor.rgb * currentGlowPower * spriteColor.a;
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
