// 재에서 가늘게 오르는 만화식 연기. 판의 uv: x = 0과 1이 양 가장자리, y = 아래에서 위로. 위로 갈수록 크게 흔들리고 옅어진다
Shader "Sandwich/Toon Smoke"
{
    Properties
    {
        _Color("연기 색", Color) = (0.945, 0.929, 0.902, 1)
        _Alpha("진하기", Range(0, 1)) = 0.34
        _Sway("흔들리는 폭 (m)", Range(0, 1)) = 0.16
        _Speed("흔들리는 빠르기", Range(0, 3)) = 0.9
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Alpha;
                float _Sway;
                float _Speed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                float phase = TransformObjectToWorld(float3(0, 0, 0)).x * 1.7;   // 줄기마다 다른 때에 흔들린다
                world.x += _Sway * v.uv.y * sin(_Time.y * _Speed + phase - v.uv.y * 4.0);
                o.positionCS = TransformWorldToHClip(world);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half alpha = _Alpha * (1 - smoothstep(0.55, 1.0, i.uv.y));
                return half4(_Color.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
