// 마을의 저녁과 밤. 카메라 앞의 판 하나가 화면 전체에 빛의 색을 곱한다: 하늘빛에, 등불과 마녀 둘레의 빛을 더한 색.
// 물건과 캐릭터의 셰이더(Toon)는 조명의 색을 쓰지 않아서, 조명 대신 이렇게 어둡게 한다. 값은 VillageNightView가 넣는다.
Shader "Sandwich/Village Night"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero   // 곱하기
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            #define MAX_SPOTS 8   // VillageNightView와 같다
            float4 _Sky;                       // 색은 모두 눈에 보이는 값(sRGB) 그대로. 더한 뒤에 바꾼다
            float4 _Spots[MAX_SPOTS];          // 화면에서의 자리(0~1), 반지름(화면 높이가 1), 세로로 눌린 정도
            float4 _SpotColors[MAX_SPOTS];     // 세기를 곱한 색
            float _SpotCount;

            struct Varyings { float4 positionCS : SV_POSITION; float2 screen : TEXCOORD0; };

            // 판이 어디에 있든 화면을 꼭 채운다
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.screen = positionOS.xy + 0.5;
                o.positionCS = float4(positionOS.xy * 2, 0.5, 1);
                o.positionCS.y *= _ProjectionParams.x;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 light = _Sky.rgb;
                for (int s = 0; s < (int)_SpotCount; s++)
                {
                    float2 away = (i.screen - _Spots[s].xy) * float2(_ScreenParams.x / _ScreenParams.y, 1 / _Spots[s].w);
                    float t = saturate(length(away) / _Spots[s].z);
                    light += _SpotColors[s].rgb * (t < 0.45 ? lerp(1, 0.55, t / 0.45) : lerp(0.55, 0, (t - 0.45) / 0.55));
                }
                light /= max(1, max(light.r, max(light.g, light.b)));   // 빛이 겹쳐 넘치면 색을 지키며 줄인다
                return half4(SRGBToLinear(light), 1);
            }
            ENDHLSL
        }
    }
}
