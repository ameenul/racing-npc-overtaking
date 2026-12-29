// Toon: bayangan 2 tingkat, ringan untuk HP dan WebGL.
Shader "RacingNpc/Toon"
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
        _FogAmount ("Kekuatan kabut", Range(0,1)) = 1
        [HideInInspector] _StripeColor ("", Color) = (1,1,1,1)
        [HideInInspector] _StripeInner ("", Float) = 0
        [HideInInspector] _StripeOuter ("", Float) = 0
        [HideInInspector] _StripeHeight ("", Float) = 0
        [HideInInspector] _OutlineColor ("", Color) = (0,0,0,1)
        [HideInInspector] _OutlineWidth ("", Float) = 0
        [HideInInspector] _OutlineMaxDistance ("", Float) = 0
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
            #include "ToonInti.hlsl"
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
