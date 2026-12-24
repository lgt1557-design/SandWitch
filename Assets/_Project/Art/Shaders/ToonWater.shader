// 만화식 연못 물 (아트 가이드 1.0). 색이 단으로 끊기고, 가장자리의 흰 선과 수면의 물결 선이 천천히 움직인다.
// 그림자와 빛은 받지 않는다. 연못의 가운데와 크기는 월드 좌표로 받는다 (ForestBuilder가 넣는다).
Shader "Sandwich/Toon Water"
{
    Properties
    {
        _Pond("연못 (가운데 x, z, 반지름 x, z)", Vector) = (0, 0, 1, 1)
        _ShallowColor("얕은 가장자리", Color) = (0.42, 0.80, 0.74, 1)
        _MiddleColor("중간", Color) = (0.20, 0.66, 0.66, 1)
        _DeepColor("깊은 가운데", Color) = (0.11, 0.52, 0.58, 1)
        _ReflectColor("뒤쪽에 비친 숲", Color) = (0.07, 0.40, 0.42, 1)
        _FoamColor("흰 선", Color) = (0.90, 1, 0.96, 1)
        _InkColor("검은 선", Color) = (0.05, 0.16, 0.18, 1)
        _Speed("움직이는 빠르기", Range(0, 3)) = 1
        _Ripple("물결 선의 굵기와 개수", Range(0, 2)) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Pond;
            half4 _ShallowColor;
            half4 _MiddleColor;
            half4 _DeepColor;
            half4 _ReflectColor;
            half4 _FoamColor;
            half4 _InkColor;
            float _Speed;
            float _Ripple;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            // 또렷하지만 계단지지 않는 경계: 화면 한 픽셀만큼만 부드럽다
            half Edge(float x) { return saturate(x / max(fwidth(x), 1e-5) + 0.5); }

            // 수면의 짧은 가로 물결 선. 칸마다 하나씩, 저마다 다른 때에 나타났다 사라지며 옆으로 흐른다.
            half Dashes(float2 at, float2 cell, float seed, float time)
            {
                float2 q = at / cell;
                q.x += Hash(float2(floor(q.y), seed)) * 5 + time * 0.06;
                float2 id = floor(q), f = frac(q) - 0.5;
                float pick = Hash(id + seed);
                float life = sin(time * 0.9 + pick * 40) * 0.5 + 0.5;
                f.y += (Hash(id + seed + 7) - 0.5) * 0.5 + 0.06 * sin(f.x * 9 + pick * 6);
                float across = f.x / (0.42 * life * (0.5 + 0.5 * pick) + 1e-3);
                return step(1 - 0.55 * _Ripple, pick) * step(abs(across), 1) * Edge(0.11 * _Ripple * life * (1 - across * across) - abs(f.y));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float time = _Time.y * _Speed;
                float2 local = i.positionWS.xz - _Pond.xy;
                float2 p = local / _Pond.zw;
                p.y = -p.y;                                   // + 가 뒤쪽(숲 쪽)
                float angle = atan2(p.y, p.x);
                float r = length(p) + 0.018 * sin(angle * 9 + time * 0.8) + 0.012 * sin(angle * 17 - time * 1.1);

                half3 color = lerp(_DeepColor.rgb, _MiddleColor.rgb, Edge(r - 0.52));
                // 뒤쪽 물에는 숲이 들쭉날쭉하게 비친다
                float trees = 0.42 + 0.13 * sin(p.x * 11) + 0.09 * sin(p.x * 23 + 1) + 0.02 * sin(p.x * 60 + time * 2);
                color = lerp(color, _ReflectColor.rgb, Edge(p.y - trees) * 0.75);
                color = lerp(color, _ShallowColor.rgb, Edge(r - 0.84));

                half white = Dashes(local, float2(0.62, 0.17), 3, time);
                half dark = Dashes(local + 0.31, float2(0.8, 0.23), 11, time * 0.8);
                color = lerp(color, _InkColor.rgb, dark * 0.55 * step(r, 0.82));
                color = lerp(color, _FoamColor.rgb, white * step(r, 0.88));

                // 가장자리: 끊어진 흰 선, 그 바깥은 물가의 검은 선
                half gap = step(-0.55, sin(angle * 7 + 1.5 + 0.4 * sin(time * 0.5)) + 0.5 * sin(angle * 13));
                color = lerp(color, _FoamColor.rgb, Edge(0.014 - abs(r - 0.895)) * gap);
                color = lerp(color, _InkColor.rgb, Edge(length(p) - 0.985));
                return half4(color, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
