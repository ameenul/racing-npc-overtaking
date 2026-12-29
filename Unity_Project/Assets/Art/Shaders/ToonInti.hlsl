// Isi pass yang dipakai bersama oleh "Toon" dan "Toon Mobil".
#ifndef CONTOH_TOON_INTI
#define CONTOH_TOON_INTI
#include "ToonUmum.hlsl"

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _ShadeColor;
    half4 _TintA;
    half4 _TintB;
    half4 _StripeColor;
    half4 _OutlineColor;
    half _Threshold;
    half _Softness;
    half _VertexColor;
    half _FogAmount;
    half _StripeInner;
    half _StripeOuter;
    half _StripeHeight;
    half _OutlineWidth;
    half _OutlineMaxDistance;
CBUFFER_END

struct Masukan
{
    float4 posisi : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
    half4 warna : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Antar
{
    float4 posisiCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    half4 warna : TEXCOORD1;      // rgb warna titik, a = kabut
    half3 normalWS : TEXCOORD2;
    float3 posisiWS : TEXCOORD3;
    float3 posisiOS : TEXCOORD4;
};

Antar VertToon(Masukan i)
{
    Antar o;
    UNITY_SETUP_INSTANCE_ID(i);
    o.posisiWS = TransformObjectToWorld(i.posisi.xyz);
    o.posisiCS = TransformWorldToHClip(o.posisiWS);
    o.normalWS = TransformObjectToWorldNormal(i.normal);
    o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
    o.posisiOS = i.posisi.xyz;
    // Alfa titik 0 = daun: diberi warna acak antara TintA dan TintB.
    half3 daun = lerp(_TintA.rgb, _TintB.rgb, AcakPosisi(TransformObjectToWorld(float3(0, 0, 0))));
    half3 titik = i.warna.rgb * lerp(daun, half3(1, 1, 1), i.warna.a);
    o.warna.rgb = lerp(half3(1, 1, 1), titik, _VertexColor) * _BaseColor.rgb;
    o.warna.a = ComputeFogFactor(o.posisiCS.z);
    return o;
}

half4 FragToon(Antar i) : SV_Target
{
    half3 dasar = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * i.warna.rgb;
    half3 n = normalize(i.normalWS);
#if defined(_GARIS_BODI)
    // Dua garis balap di atas bodi: posisi kiri-kanan dalam ruang objek mobil.
    half x = abs(i.posisiOS.x);
    half garis = step(_StripeInner, x) * step(x, _StripeOuter) * step(_StripeHeight, n.y) * step(0.5, i.uv.x);
    dasar = lerp(dasar, _StripeColor.rgb, garis);
#endif
    Light cahaya = GetMainLight(TransformWorldToShadowCoord(i.posisiWS));
    half3 w = WarnaToon(dasar, n, cahaya.shadowAttenuation, cahaya.direction, cahaya.color, _ShadeColor.rgb, _Threshold, _Softness);
    return half4(KabutToon(w, i.warna.a, _FogAmount), 1);
}

// --- Bayangan dan kedalaman ---
float3 _LightDirection;

float4 VertBayangan(Masukan i) : SV_POSITION
{
    UNITY_SETUP_INSTANCE_ID(i);
    float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.posisi.xyz), TransformObjectToWorldNormal(i.normal), _LightDirection));
#if UNITY_REVERSED_Z
    p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
#else
    p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return p;
}

half4 FragKosong() : SV_Target { return 0; }

struct AntarNormal { float4 posisiCS : SV_POSITION; half3 normalWS : TEXCOORD0; };

AntarNormal VertKedalaman(Masukan i)
{
    AntarNormal o;
    UNITY_SETUP_INSTANCE_ID(i);
    o.posisiCS = TransformObjectToHClip(i.posisi.xyz);
    o.normalWS = TransformObjectToWorldNormal(i.normal);
    return o;
}

half4 FragNormal(AntarNormal i) : SV_Target { return half4(normalize(i.normalWS), 0); }
#endif
