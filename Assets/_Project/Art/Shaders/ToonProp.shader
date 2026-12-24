// 물건·음식 셀 셰이딩 (아트 스타일가이드 1.0). 마녀(Toon Character)와 같은 외곽선에, 장면의 그림자를 받고 윤기를 더할 수 있다.
// 조리대는 명암을 또렷하게 끊고(부드러움 작게), 음식은 부드러운 명암과 윤기를 쓴다(부드러움 크게).
Shader "Sandwich/Toon Prop"
{
    Properties
    {
        [MainTexture] _BaseMap("색", 2D) = "white" {}
        [MainColor] _BaseColor("색 (곱하기, 틀린 키의 빨강도 여기로 들어온다)", Color) = (1, 1, 1, 1)
        [HDR] _LitColor("밝은 면의 빛", Color) = (1.2, 1.15, 1.08, 1)
        _ShadeColor("그늘 색 (곱하기)", Color) = (0.72, 0.60, 0.66, 1)
        _ShadeOffset("그늘 색을 읽을 그림 자리 (가로로 옮김. 0이면 밝은 색과 같은 자리)", Range(0, 1)) = 0
        _ShadeEdge("그늘이 시작되는 자리", Range(-1, 1)) = 0.7
        _ShadeSoft("경계의 부드러움", Range(0.001, 1)) = 0.06
        _ShadowStrength("드리운 그림자의 세기", Range(0, 1)) = 0.8
        _Gloss("윤기", Range(0, 1)) = 0
        _GlossSize("윤기의 크기", Range(0.001, 0.3)) = 0.06
        _OutlineColor("외곽선 색", Color) = (0.22, 0.11, 0.07, 1)
        _OutlineWidth("외곽선 굵기 (1080p 픽셀)", Range(0, 8)) = 1.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _LitColor;
            half4 _ShadeColor;
            float _ShadeOffset;
            half _ShadeEdge;
            half _ShadeSoft;
            half _ShadowStrength;
            half _Gloss;
            half _GlossSize;
            half4 _OutlineColor;
            float _OutlineWidth;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float3 positionWS : TEXCOORD2; };
        ENDHLSL

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                Light light = GetMainLight(ComputeScreenPos(TransformWorldToHClip(i.positionWS)));
                #else
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                #endif
                half lit = smoothstep(_ShadeEdge - _ShadeSoft, _ShadeEdge + _ShadeSoft, dot(n, light.direction));
                lit *= lerp(1, light.shadowAttenuation, _ShadowStrength);
                half3 bright = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _LitColor.rgb;
                half3 shade = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv + float2(_ShadeOffset, 0)).rgb * _ShadeColor.rgb;
                half3 color = lerp(shade, bright, lit) * _BaseColor.rgb;
                half shine = dot(n, SafeNormalize(light.direction + GetWorldSpaceNormalizeViewDir(i.positionWS)));
                color += smoothstep(1 - _GlossSize, 1 - _GlossSize * 0.5, shine) * _Gloss * lit;
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            Offset 4, 200
            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            // 화면에서 늘 같은 굵기로 보이게 밀어낸다 (Toon Character와 같다)
            float4 OutlineVert(Attributes v) : SV_POSITION
            {
                float4 p = TransformObjectToHClip(v.positionOS.xyz);
                float2 n = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(v.normalOS)).xy;
                n.x *= _ScreenParams.x / _ScreenParams.y;
                n = normalize(n + 1e-5);
                n.x *= _ScreenParams.y / _ScreenParams.x;
                p.xy += n * (_OutlineWidth * 2.0 / 1080.0) * p.w;
                return p;
            }
            half4 OutlineFrag() : SV_Target { return half4(_OutlineColor.rgb, 1); }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
