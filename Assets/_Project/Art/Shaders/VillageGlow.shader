// 밤에 켜지는 등불과 창문의 빛. 밝은 만큼 더해서, 등불의 모양과 창살이 비쳐 보인다. 마을의 어둠(Village Night)보다 뒤에 그린다.
// 켜진 정도(_VillageLamps)는 VillageNightView가 한꺼번에 정한다.
Shader "Sandwich/Village Glow"
{
    Properties
    {
        _Color("빛 색 (알파가 세기)", Color) = (1, 0.75, 0.35, 0.75)
        [Toggle] _Round("둥글게 퍼진다 (끄면 네모 그대로. 창문)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend OneMinusDstColor One   // 더하되 하얗게 넘치지 않는다
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Round;
            CBUFFER_END
            float _VillageLamps;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half near = saturate(1 - length(i.uv - 0.5) * 2);
                return half4(_Color.rgb * (_Color.a * _VillageLamps * lerp(1, near * near, _Round)), 1);
            }
            ENDHLSL
        }
    }
}
