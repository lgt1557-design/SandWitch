// 자라는 넝쿨 (숲 조리대). Toon Prop과 같은 명암과 외곽선에, 점마다 정해진 때에 줄기에서 자라 나오는 움직임을 더했다.
// 모델의 점에 들어 있는 것: UV1 = (자라기 시작하는 때, 걸리는 만큼), UV2 = 자라 나오는 자리의 x·y, UV3.x = 그 자리의 z.
// 만드는 코드 Docs/Art/모델/만들기/숲조리대/vines.py. 그림자와 깊이도 자란 만큼만 그려야 해서 Lit의 것을 빌리지 않고 따로 둔다.
Shader "Sandwich/Toon Vine"
{
    Properties
    {
        [MainTexture] _BaseMap("색", 2D) = "white" {}
        [MainColor] _BaseColor("색 (곱하기)", Color) = (1, 1, 1, 1)
        [HDR] _LitColor("밝은 면의 빛", Color) = (1.12, 1.06, 0.98, 1)
        _ShadeColor("그늘 색 (곱하기)", Color) = (0.81, 0.81, 0.83, 1)
        _ShadeEdge("그늘이 시작되는 자리", Range(-1, 1)) = 0.15
        _ShadeSoft("경계의 부드러움", Range(0.001, 1)) = 0.04
        _ShadowStrength("드리운 그림자의 세기", Range(0, 1)) = 0.8
        _OutlineColor("외곽선 색", Color) = (0.11, 0.075, 0.055, 1)
        _OutlineWidth("외곽선 굵기 (1080p 픽셀)", Range(0, 8)) = 1.6
        _Grow("자란 정도 (0 = 없음, 1 = 다 자람)", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _LitColor;
            half4 _ShadeColor;
            half _ShadeEdge;
            half _ShadeSoft;
            half _ShadowStrength;
            half4 _OutlineColor;
            float _OutlineWidth;
            float _Grow;
        CBUFFER_END
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float2 growTime : TEXCOORD1;
            float2 growFromXY : TEXCOORD2;
            float2 growFromZ : TEXCOORD3;
        };
        struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float3 positionWS : TEXCOORD2; };

        float Grown(Attributes v) { return saturate((_Grow - v.growTime.x) / max(v.growTime.y, 1e-4)); }
        float3 GrownPosition(Attributes v) { return lerp(float3(v.growFromXY, v.growFromZ.x), v.positionOS.xyz, Grown(v)); }

        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(GrownPosition(v));
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
            return o;
        }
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
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                return half4(color * lerp(_ShadeColor.rgb, _LitColor.rgb, lit), 1);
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
            // Toon Prop과 같되, 아직 안 자란 줄기가 검은 실로 보이지 않게 자란 만큼만 굵다
            float4 OutlineVert(Attributes v) : SV_POSITION
            {
                float4 p = TransformObjectToHClip(GrownPosition(v));
                float2 n = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(v.normalOS)).xy;
                n.x *= _ScreenParams.x / _ScreenParams.y;
                n = normalize(n + 1e-5);
                n.x *= _ScreenParams.y / _ScreenParams.x;
                p.xy += n * (_OutlineWidth * Grown(v) * 2.0 / 1080.0) * p.w;
                return p;
            }
            half4 OutlineFrag() : SV_Target { return half4(_OutlineColor.rgb, 1); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            float3 _LightDirection;
            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(GrownPosition(v));
                // 그림자 보정도 자란 만큼만 민다. 안 그러면 안 자란 줄기가 실금 같은 그림자를 드리운다
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS) * Grown(v);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection)));
            }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
