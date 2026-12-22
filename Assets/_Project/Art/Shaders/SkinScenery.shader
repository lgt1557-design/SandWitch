// 스킨 풍경 막 (기획서 4.16). 조리대 뒤에 세운 판에 풍경 그림을 화면 기준으로 그린다.
// 화면 기준이라 카메라가 고기 ↔ 야채로 옮겨도 풍경은 멀리 있는 것처럼 조금만 움직인다.
// 파란 부분(바다)만 살짝 일렁인다.
Shader "Sandwich/Skin Scenery"
{
    Properties
    {
        [MainTexture] _BaseMap("풍경 그림 (16:9)", 2D) = "white" {}
        _Strength("보이는 정도", Range(0, 1)) = 1
        _Center("카메라가 움직이는 폭의 가운데 (월드 x)", Float) = -16.8
        _Parallax("카메라 1m마다 풍경이 밀리는 양", Range(0, 0.05)) = 0.012
        _Wave("바다가 일렁이는 폭", Range(0, 0.02)) = 0.003
        _SeaBottom("바다가 끝나는 높이 (0 = 그림 아래)", Range(0, 1)) = 0.62
        _SeaTop("수평선 높이", Range(0, 1)) = 0.84
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }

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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _Strength;
                float _Center;
                float _Parallax;
                float _Wave;
                float _SeaBottom;
                float _SeaTop;
            CBUFFER_END

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(positionCS);
                // 화면을 덮게 맞춘다. 남는 쪽을 자르고, 위(하늘)는 항상 보이게 둔다
                float aspect = (_ScreenParams.x / _ScreenParams.y) / (16.0 / 9.0);
                uv.x = (uv.x - 0.5) * min(1.0, aspect) + 0.5;
                uv.y = 1.0 - (1.0 - uv.y) * min(1.0, 1.0 / aspect);
                uv.x = (uv.x - 0.5) * 0.92 + 0.5;
                // 카메라는 -Z를 보므로 +X로 가면 풍경은 화면 오른쪽으로 밀린다
                uv.x += clamp((_WorldSpaceCameraPos.x - _Center) * -_Parallax, -0.04, 0.04);

                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                float sea = smoothstep(_SeaBottom, _SeaBottom + 0.04, uv.y) * (1.0 - smoothstep(_SeaTop - 0.03, _SeaTop, uv.y));
                sea *= saturate((color.b - color.r) * 4.0);
                float2 wave = float2(sin(uv.y * 160.0 + _Time.y * 1.7), sin(uv.x * 40.0 + _Time.y * 1.3)) * _Wave * sea;
                color = lerp(color, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv + wave).rgb, step(0.001, sea));
                color += sea * 0.05 * sin(uv.x * 30.0 + uv.y * 90.0 - _Time.y * 2.0);
                return half4(color, _Strength);
            }
            ENDHLSL
        }
    }
}
