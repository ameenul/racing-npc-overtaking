// Toon Mobil: bayangan 2 tingkat, ringan untuk HP dan WebGL.
Shader "RacingNpc/Toon Mobil"
{
    Properties
    {
        [MainTexture] _BaseMap ("Tekstur", 2D) = "white" {}
        [MainColor] _BaseColor ("Warna", Color) = (1,1,1,1)
        _ShadeColor ("Warna sisi teduh", Color) = (0.5,0.55,0.75,1)
        _Threshold ("Batas terang", Range(-1,1)) = 0.1
        _Softness ("Kehalusan batas", Range(0.001,0.5)) = 0.03
        [Toggle] _VertexColor ("Pakai warna titik", Float) = 0
        _TintA ("Warna daun A", Color) = (1,1,1,1)
        _TintB ("Warna daun B", Color) = (1,1,1,1)
        [Toggle(_GARIS_BODI)] _Garis ("Garis balap di bodi", Float) = 0
        _FogAmount ("Kekuatan kabut", Range(0,1)) = 1
        _StripeColor ("Warna garis bodi", Color) = (1,1,1,1)
        _StripeInner ("Garis: tepi dalam", Float) = 0.06
        _StripeOuter ("Garis: tepi luar", Float) = 0.17
        _StripeHeight ("Garis: hanya di sisi atas", Range(-1,1)) = 0.3
        _OutlineColor ("Warna garis tepi", Color) = (0,0,0,1)
        _OutlineWidth ("Tebal garis tepi (piksel di 1080p)", Range(0,8)) = 2.5
        _OutlineMaxDistance ("Garis menipis setelah (m)", Float) = 14
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex VertToon
            #pragma fragment FragToon
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma shader_feature_local_fragment _GARIS_BODI
            #include "ToonInti.hlsl"
            ENDHLSL
        }

        // Garis tepi: model digambar sekali lagi, sedikit digemukkan, hanya sisi belakangnya (inverted hull).
        Pass
        {
            Name "GarisTepi"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex VertGaris
            #pragma fragment FragGaris
            #pragma multi_compile_fog
            #include "ToonInti.hlsl"

            struct MasukanGaris
            {
                float4 posisi : POSITION;
                float3 normalHalus : TEXCOORD3; // normal rata-rata, supaya garis tidak putus di sudut tajam
            };
            struct AntarGaris { float4 posisiCS : SV_POSITION; half kabut : TEXCOORD0; };

            AntarGaris VertGaris(MasukanGaris i)
            {
                AntarGaris o;
                o.posisiCS = TransformObjectToHClip(i.posisi.xyz);
                float2 arah = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldDir(i.normalHalus)).xy;
                arah.x *= _ScreenParams.x / _ScreenParams.y;
                arah = arah / max(length(arah), 1e-4);
                arah.x *= _ScreenParams.y / _ScreenParams.x;
                // Tebal tetap dalam piksel saat dekat, lalu menipis saat mobil menjauh.
                o.posisiCS.xy += arah * (_OutlineWidth * 2.0 / 1080.0) * min(o.posisiCS.w, _OutlineMaxDistance);
                o.kabut = ComputeFogFactor(o.posisiCS.z);
                return o;
            }

            half4 FragGaris(AntarGaris i) : SV_Target { return half4(KabutToon(_OutlineColor.rgb, i.kabut, _FogAmount), 1); }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertBayangan
            #pragma fragment FragKosong
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "ToonInti.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex VertKedalaman
            #pragma fragment FragKosong
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "ToonInti.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex VertKedalaman
            #pragma fragment FragNormal
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #include "ToonInti.hlsl"
            ENDHLSL
        }
    }
}
