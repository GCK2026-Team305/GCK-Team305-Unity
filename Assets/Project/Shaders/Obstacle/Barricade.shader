Shader "Custom/Barricade"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _ExplosionProgress ("Explosion Progress", Range(0, 1)) = 0.0
        _ExplosionForce ("Explosion Force", Float) = 2.0
        _ImpactCenter ("Impact Center (World)", Vector) = (0,0,0,0)
        _Radius ("Impact Radius", Float) = 2.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100
        Cull Off // 破片の裏面も表示するためにカリングをOFFに設定

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2g
            {
                float4 vertex : SV_POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            struct g2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _ExplosionProgress;
            float _ExplosionForce;
            float4 _ImpactCenter;
            float _Radius;

            v2g vert (appdata v)
            {
                v2g o;
                o.vertex = v.vertex;
                o.normal = v.normal;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // 簡単なランダム値の生成関数
            float rand(float3 seed)
            {
                return frac(sin(dot(seed, float3(12.9898, 78.233, 45.5432))) * 43758.5453);
            }

            [maxvertexcount(3)]
            void geom(triangle v2g input[3], inout TriangleStream<g2f> outputStream)
            {
                // 三角形ポリゴンの重心を計算
                float3 faceCenter = (input[0].worldPos + input[1].worldPos + input[2].worldPos) / 3.0;

                // 衝突中心からの距離と方向を計算
                float dist = distance(faceCenter, _ImpactCenter.xyz);
                float3 explodeDir = normalize(faceCenter - _ImpactCenter.xyz);

                // 衝突範囲内にあるポリゴンのみ粉砕を実行
                float isAffected = step(dist, _Radius);
                float effectProgress = _ExplosionProgress * isAffected;

                // ランダムな方向と回転力を加算
                float randomOffset = rand(faceCenter) * 0.5 + 0.5;
                float3 moveVector = (explodeDir + float3(0, 0.5, 0)) * _ExplosionForce * effectProgress * randomOffset;

                // 重力の影響を追加
                moveVector.y -= 9.8 * effectProgress * effectProgress * 0.1;

                // 法線ベクトルを再計算
                float3 edge1 = input[1].vertex.xyz - input[0].vertex.xyz;
                float3 edge2 = input[2].vertex.xyz - input[0].vertex.xyz;
                float3 newNormal = normalize(cross(edge1, edge2));

                for (int i = 0; i < 3; i++)
                {
                    g2f o;
                    // ワールド座標系で頂点を動かす
                    float3 worldPos = input[i].worldPos + moveVector;
                    o.vertex = mul(UNITY_MATRIX_VP, float4(worldPos, 1.0));
                    o.uv = input[i].uv;
                    o.normal = UnityObjectToWorldNormal(newNormal);
                    outputStream.Append(o);
                }
                outputStream.RestartStrip();
            }

            fixed4 frag (g2f i) : SV_Target
            {
                // ライティングの適用
                float3 lightDir = _WorldSpaceLightPos0.xyz;
                float ndotl = max(0.2, dot(i.normal, lightDir));

                fixed4 col = tex2D(_MainTex, i.uv) * _Color;
                col.rgb *= ndotl;
                return col;
            }
            ENDCG
        }
    }
}