// 일렁이는 조리대 표면 (바다 스킨, 기획서 4.16).
// 같은 질감 두 겹을 서로 다른 크기·방향으로 천천히 흔들어 겹친다. 모양은 움직이지 않고 무늬만 움직인다.
// 무늬는 모형의 UV가 아니라 월드 좌표로 입힌다. 그래야 몸통·통·뚜껑이 따로여도 물결이 한 장으로 이어진다.
// 조리대는 앞(+Z)으로 갈수록 내려가므로 v = z - y로 펴면 윗면·경사·앞면이 끊기지 않는다.
Shader "Sandwich/Counter Water"
{
    Properties
    {
        [MainTexture] _BaseMap("질감 (이어 붙는 그림)", 2D) = "white" {}
        [MainColor] _BaseColor("색", Color) = (1, 1, 1, 1)
        _TileSize("질감 한 장의 크기 (m)", Range(0.2, 4)) = 1.4
        _Smoothness("매끈함", Range(0, 1)) = 0.3

        [Header(Motion)]
        _Speed("빠르기", Range(0, 3)) = 1
        _Sway("왔다 갔다 하는 폭 (m)", Range(0, 0.3)) = 0.06
        _Bend("무늬가 휘는 정도 (m)", Range(0, 0.1)) = 0.025
        _Swell("넘실거리는 밝기", Range(0, 0.4)) = 0.1

        // 아래 셋은 URP Lit에서 빌려 쓰는 그림자·깊이 패스가 읽는다
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _BumpScale("Bump", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _TileSize;
                half _Smoothness;
                float _Speed;
                float _Sway;
                float _Bend;
                half _Swell;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half3 Water(float2 p, float t, out half swell)
            {
                float2 bend = float2(sin(p.y * 7.0 + t * 0.9), sin(p.x * 6.0 - t * 0.7)) * _Bend;
                float2 swayA = float2(sin(t * 0.45), cos(t * 0.35)) * _Sway;
                float2 swayB = float2(-cos(t * 0.38), sin(t * 0.52)) * _Sway;

                half3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, (p + bend + swayA) / _TileSize).rgb;
                half3 b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, (p.yx * 1.23 - bend + swayB) / _TileSize + 0.37).rgb;

                swell = sin(p.x * 2.6 + p.y * 1.7 + t * 0.8) * 0.6 + sin(p.x * -1.4 + p.y * 3.4 + t * 0.55) * 0.4;
                // 밝은 빛무늬는 두 겹 모두 살리고, 나머지는 섞어 부드럽게
                return lerp((a + b) * 0.5, max(a, b), 0.5);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                float3 ws = input.positionWS;
                float2 p = abs(normal.x) > 0.7 ? float2(ws.z, -ws.y) : float2(ws.x, ws.z - ws.y);

                half swell;
                half3 albedo = Water(p, _Time.y * _Speed, swell) * _BaseColor.rgb;
                albedo *= 1.0h + swell * _Swell;

                InputData lighting = (InputData)0;
                lighting.positionWS = ws;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normal;
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(ws);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    lighting.shadowCoord = ComputeScreenPos(TransformWorldToHClip(ws));
                #else
                    lighting.shadowCoord = TransformWorldToShadowCoord(ws);
                #endif
                lighting.fogCoord = input.fog;
                lighting.bakedGI = SampleSH(normal);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = saturate(albedo);
                surface.smoothness = _Smoothness;
                surface.occlusion = 1;
                surface.alpha = 1;

                half4 color = UniversalFragmentPBR(lighting, surface);
                color.rgb = MixFog(color.rgb, input.fog);
                return half4(color.rgb, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
