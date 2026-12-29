// Fungsi bersama untuk semua shader contoh toon.
#ifndef CONTOH_TOON_UMUM
#define CONTOH_TOON_UMUM

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Angka acak 0..1 dari posisi objek, supaya tiap pohon punya warna sedikit berbeda tanpa data tambahan.
half AcakPosisi(float3 p)
{
    return frac(sin(dot(floor(p.xz * 10.0), float2(12.9898, 78.233)) * 0.01) * 43758.5453);
}

// Bayangan 2 tingkat: terang atau teduh, dengan batas yang dihaluskan sedikit.
half3 WarnaToon(half3 dasar, half3 normalWS, half bayangan, half3 arahCahaya, half3 warnaCahaya, half3 teduh, half batas, half halus)
{
    half ndl = dot(normalWS, arahCahaya);
    half terang = smoothstep(batas - halus, batas + halus, ndl) * smoothstep(0.3h, 0.7h, bayangan);
    return dasar * lerp(teduh, warnaCahaya, terang);
}

// Kabut bawaan URP dengan kekuatan yang bisa dikurangi per material.
half3 KabutToon(half3 warna, float faktor, half kekuatan)
{
    return lerp(warna, MixFog(warna, faktor), kekuatan);
}
#endif
