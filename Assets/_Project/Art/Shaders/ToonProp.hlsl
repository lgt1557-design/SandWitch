// 물건·음식 셀 셰이딩의 계산. Toon Prop과, 베어 문 자국이 있는 Toon Prop Bitten(TOON_BITTEN)이 같이 쓴다.
#ifndef SANDWICH_TOON_PROP
#define SANDWICH_TOON_PROP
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
    half _Gray;
    half4 _Paint;
#ifdef TOON_BITTEN
    float4 _BiteAlong;
    float4 _BiteAcross;
    float4 _BiteUp;
    float _BiteEdge;
    half4 _InsideColor;
#endif
CBUFFER_END
struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float3 positionWS : TEXCOORD2;
#ifdef TOON_BITTEN
    float3 bitePos : TEXCOORD3;
#endif
};

#ifdef TOON_BITTEN
// 샌드위치에서의 자리: x = 길이(입 쪽이 -), y = 옆, z = 위 (m, 바닥 가운데가 0)
float3 BitePosition(float3 positionOS)
{
    float4 p = float4(positionOS, 1);
    return float3(dot(_BiteAlong, p), dot(_BiteAcross, p), dot(_BiteUp, p));
}
// 베어 문 자리에서 얼마나 안쪽인가. 0보다 작으면 먹혀서 없다. 위에서 보면 이 자국 물결이 있는 U자이고, 윗빵이 더 베어져 속이 보인다 (시안: 만들기/마녀3/meal_view.py)
float LeftAfterBite(float3 p)
{
    float u = p.y / 0.102;
    float bow = sqrt(max(1 - u * u, 0)) * 0.15;
    float teeth = abs(sin(p.y * 52)) * 0.014;
    return p.x - (_BiteEdge + bow + teeth + (p.z - 0.09) * 1.45);
}
#endif

Varyings Vert(Attributes v)
{
    Varyings o;
    o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
#ifdef TOON_BITTEN
    o.bitePos = BitePosition(v.positionOS.xyz);
#endif
    return o;
}

#ifdef TOON_BITTEN
half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
{
    float left = LeftAfterBite(i.bitePos);
    clip(left);
    if (left < 0.0045)
        return half4(_OutlineColor.rgb, 1);   // 자국의 가장자리는 펜 선
    if (!front)
    {
        half3 inside = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb * _LitColor.rgb * half3(0.85, 0.75, 0.75);
        return half4(lerp(inside, _InsideColor.rgb, _InsideColor.a), 1);   // 잘린 자리로 보이는 안쪽: 빵은 속살 색, 재료는 제 색
    }
#else
half4 Frag(Varyings i) : SV_Target
{
#endif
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
    color = lerp(color, dot(color, half3(0.3, 0.59, 0.11)).xxx, _Gray);
    color = lerp(color, _Paint.rgb, _Paint.a);
    return half4(color, 1);
}

// 화면에서 늘 같은 굵기로 보이게 밀어낸다 (Toon Character와 같다)
struct OutlineVaryings
{
    float4 positionCS : SV_POSITION;
#ifdef TOON_BITTEN
    float3 bitePos : TEXCOORD0;
#endif
};
OutlineVaryings OutlineVert(Attributes v)
{
    OutlineVaryings o;
    float4 p = TransformObjectToHClip(v.positionOS.xyz);
    float2 n = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(v.normalOS)).xy;
    n.x *= _ScreenParams.x / _ScreenParams.y;
    n = normalize(n + 1e-5);
    n.x *= _ScreenParams.y / _ScreenParams.x;
    p.xy += n * (_OutlineWidth * 2.0 / 1080.0) * p.w;
    o.positionCS = p;
#ifdef TOON_BITTEN
    o.bitePos = BitePosition(v.positionOS.xyz);
#endif
    return o;
}
half4 OutlineFrag(OutlineVaryings i) : SV_Target
{
#ifdef TOON_BITTEN
    clip(LeftAfterBite(i.bitePos));
#endif
    return half4(_OutlineColor.rgb, 1);
}
#endif
