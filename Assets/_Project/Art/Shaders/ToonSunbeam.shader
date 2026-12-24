// 숲에 비스듬히 내리는 만화식 빛줄기 (아트 가이드 1.1). 번지지 않고 밝은 안쪽과 옅은 바깥쪽 두 단으로 끊긴다.
// 네모 판(Quad) 하나가 빛줄기 하나다. 판의 위가 빛이 들어오는 쪽이고, 아래로 갈수록 넓어지며 서서히 사라진다.
// 줄기마다 놓인 자리에 따라 퍼지는 정도와 안쪽 띠의 자리·폭이 달라서 같은 모양이 되풀이되지 않는다.
// 바다 스킨의 막(SkinScenery, Transparent-100)보다 먼저 그려서 바다 풍경이 진해지면 숲과 함께 가려진다.
Shader "Sandwich/Toon Sunbeam"
{
    Properties
    {
        _Color("빛 색", Color) = (1, 0.86, 0.50, 1)
        _Inner("안쪽 진하기", Range(0, 1)) = 0.2
        _Outer("바깥쪽 진하기", Range(0, 1)) = 0.1
        _Fade("아래가 사라지는 길이", Range(0.02, 1)) = 0.4
        _Round("아래 끝의 둥글기 (땅에 닿는 빛)", Range(0, 0.3)) = 0
        _Breath("밝기가 오르내리는 폭", Range(0, 1)) = 0.35
        _Speed("밝기가 오르내리는 빠르기", Range(0, 3)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-110" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One   // 더하기: 어두운 숲 위에서 회색으로 탁해지지 않는다
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Inner;
                half _Outer;
                float _Fade;
                float _Round;
                half _Breath;
                float _Speed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float phase : TEXCOORD1; float3 shape : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.phase = TransformObjectToWorld(float3(0, 0, 0)).x * 2.7;   // 줄기마다 다른 때에 밝아진다
                o.shape = frac(sin(o.phase * float3(12.99, 78.23, 37.72)) * 437.58);   // 줄기마다 다른 0~1 세 개
                return o;
            }

            // 또렷하지만 계단지지 않는 경계 (Toon Water와 같다)
            half Edge(float x) { return saturate(x / max(fwidth(x), 1e-5) + 0.5); }

            half4 Frag(Varyings i) : SV_Target
            {
                float time = _Time.y * _Speed;
                float side = (i.uv.x - 0.5) / lerp(0.48, lerp(0.2, 0.36, i.shape.x), i.uv.y);   // 0 가운데, -1과 1이 가장자리
                float inner = abs(side - lerp(-0.35, 0.35, i.shape.y)) / lerp(0.3, 0.6, i.shape.z);
                half alpha = lerp(_Outer * Edge(1 - abs(side)), _Inner, Edge(1 - inner));
                float y = i.uv.y - _Round * (1 - sqrt(saturate(1 - side * side)));   // 둥근 기둥이 땅에 닿은 모양
                alpha *= smoothstep(0, _Fade, y);
                alpha *= 1 - _Breath * (0.5 + 0.5 * sin(time + i.phase));
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
