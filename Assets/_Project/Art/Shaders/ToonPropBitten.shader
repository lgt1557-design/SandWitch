// 마녀가 베어 먹는 샌드위치: Toon Prop에 입 모양(U자) 자국을 더한 것. 손에 든 동안만 SandwichModel이 이 셰이더로 바꿔 끼운다.
Shader "Sandwich/Toon Prop Bitten"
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
        [HideInInspector] _Gray("색을 뺀 정도 (조리대 주문서)", Range(0, 1)) = 0
        [HideInInspector] _Paint("덧칠할 색, 알파가 세기 (조리대 주문서)", Color) = (0, 0, 0, 0)
        [HideInInspector] _BiteAlong("", Vector) = (1, 0, 0, 0)
        [HideInInspector] _BiteAcross("", Vector) = (0, 0, 1, 0)
        [HideInInspector] _BiteUp("", Vector) = (0, 1, 0, 0)
        [HideInInspector] _BiteEdge("", Float) = -9
        [HideInInspector] _InsideColor("", Color) = (1, 1, 1, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #define TOON_BITTEN
        #include "ToonProp.hlsl"
        #pragma editor_sync_compilation   // 에디터에서 처음 한 입에 임시 색(하늘색)이 보이지 않게
        ENDHLSL

        Pass
        {
            Name "Toon"
            Cull Off   // 잘린 자리로 안쪽이 보인다
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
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
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half4 DepthFrag(Varyings i) : SV_Target { clip(LeftAfterBite(i.bitePos)); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalsFrag
            half4 NormalsFrag(Varyings i) : SV_Target { clip(LeftAfterBite(i.bitePos)); return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
