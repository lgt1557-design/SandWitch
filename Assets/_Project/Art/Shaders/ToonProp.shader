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
        [HideInInspector] _Gray("색을 뺀 정도 (조리대 주문서)", Range(0, 1)) = 0
        [HideInInspector] _Paint("덧칠할 색, 알파가 세기 (조리대 주문서)", Color) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "ToonProp.hlsl"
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

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
