// 캐릭터 셀 셰이딩 (아트 스타일가이드 1.0). 밝은 면과 그늘 두 단계 + 얇은 외곽선.
// 풍경 막(SkinScenery, Transparent-100)이 마녀 앞에 서 있어서, 막보다 나중에 그린다. 앞의 조리대에는 그대로 가려진다.
// 장면의 그림자는 받지 않는다: 가게 지붕 그늘에 얼굴이 묻히지 않고 늘 같은 색으로 보이게.
Shader "Sandwich/Toon Character"
{
    Properties
    {
        [MainTexture] _BaseMap("색", 2D) = "white" {}
        [MainColor] _BaseColor("밝은 면 색", Color) = (1, 1, 1, 1)
        _ShadeColor("그늘 색 (곱하기)", Color) = (0.72, 0.70, 0.82, 1)
        _ShadeEdge("그늘이 시작되는 자리", Range(-1, 1)) = 0
        _ShadeSoft("경계의 부드러움", Range(0.001, 0.5)) = 0.03
        [Toggle] _UseShadeMap("그늘 색을 그림에서 읽기", Float) = 0
        [NoScaleOffset] _ShadeMap("그늘 색 그림 (부위마다 다른 그늘 색)", 2D) = "white" {}
        [Toggle] _OutlineTangent("외곽선을 탄젠트에 넣어 둔 방향으로 밀기", Float) = 0
        _OutlineColor("외곽선 색", Color) = (0.10, 0.09, 0.16, 1)
        _OutlineWidth("외곽선 굵기 (1080p 픽셀)", Range(0, 8)) = 2
        _CutHeight("이 높이 아래는 안 그림 (월드 y)", Float) = -1000
        _BackColor("뒤집힌 면 색 (알파 0이면 텍스처 그대로)", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_ShadeMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadeColor;
            half _ShadeEdge;
            half _ShadeSoft;
            half4 _OutlineColor;
            float _OutlineWidth;
            float _CutHeight;
            half4 _BackColor;
            half _UseShadeMap;
            half _OutlineTangent;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float height : TEXCOORD2; };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
            o.height = TransformObjectToWorld(v.positionOS.xyz).y;
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Toon"
            Cull Off   // 앉으면서 치마가 접혀 뒤집힌 면도 같은 색으로 메운다
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(i.height - _CutHeight);
                half ndl = dot(normalize(i.normalWS) * (front ? 1 : -1), GetMainLight().direction);
                half lit = smoothstep(_ShadeEdge - _ShadeSoft, _ShadeEdge + _ShadeSoft, ndl);
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                if (!front) color = lerp(color, _BackColor.rgb, _BackColor.a);
                half3 shade = lerp(color * _ShadeColor.rgb, SAMPLE_TEXTURE2D(_ShadeMap, sampler_BaseMap, i.uv).rgb, _UseShadeMap);
                return half4(lerp(shade, color, lit), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            Offset 1, 0   // 접힌 치마 사이로 외곽선이 얼룩처럼 비치지 않게 뒤로 민다. 더 밀면 팔과 몸통 사이의 선이 사라진다
            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            // 화면에서 늘 같은 굵기로 보이게 밀어낸다
            float4 OutlineVert(Attributes v, out float height : TEXCOORD0) : SV_POSITION
            {
                height = TransformObjectToWorld(v.positionOS.xyz).y;
                float4 p = TransformObjectToHClip(v.positionOS.xyz);
                float2 n = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(_OutlineTangent > 0.5 ? v.tangentOS.xyz : v.normalOS)).xy;
                n.x *= _ScreenParams.x / _ScreenParams.y;
                n = normalize(n + 1e-5);
                n.x *= _ScreenParams.y / _ScreenParams.x;
                p.xy += n * (_OutlineWidth * 2.0 / 1080.0) * p.w;
                return p;
            }
            half4 OutlineFrag(float4 positionCS : SV_POSITION, float height : TEXCOORD0) : SV_Target { clip(height - _CutHeight); return half4(_OutlineColor.rgb, 1); }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.normalOS), _LightDirection)));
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
            half4 DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
