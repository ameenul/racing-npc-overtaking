// Toon Papan: pohon jauh berupa kartu datar yang selalu menghadap kamera.
// Bentuknya dari segitiga padat, bukan tekstur transparan, jadi tidak ada alpha test yang mahal di HP.
Shader "RacingNpc/Toon Papan"
{
    Properties
    {
        _BaseColor ("Warna", Color) = (1,1,1,1)
        _ShadeColor ("Warna sisi teduh", Color) = (0.5,0.55,0.75,1)
        _TintA ("Warna daun A", Color) = (1,1,1,1)
        _TintB ("Warna daun B", Color) = (1,1,1,1)
        _Threshold ("Batas terang", Range(-1,1)) = 0.1
        _FogAmount ("Kekuatan kabut", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        HLSLINCLUDE
        #include "ToonUmum.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadeColor;
            half4 _TintA;
            half4 _TintB;
            half _Threshold;
            half _FogAmount;
        CBUFFER_END

        struct Masukan
        {
            float4 posisi : POSITION;
            float2 sisi : TEXCOORD0;   // x: -1 kiri, +1 kanan
            half4 warna : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Antar { float4 posisiCS : SV_POSITION; half4 warna : TEXCOORD0; half3 normalWS : TEXCOORD1; };

        Antar VertPapan(Masukan i)
        {
            Antar o;
            UNITY_SETUP_INSTANCE_ID(i);
            float3 asal = TransformObjectToWorld(float3(0, 0, 0));
            float skala = length(TransformObjectToWorld(float3(0, 1, 0)) - asal);
            float3 keKamera = _WorldSpaceCameraPos - asal;
            keKamera.y = 0;
            keKamera = normalize(keKamera + float3(1e-4, 0, 0));
            float3 kanan = float3(-keKamera.z, 0, keKamera.x);
            o.posisiCS = TransformWorldToHClip(asal + (kanan * i.posisi.x + float3(0, i.posisi.y, 0)) * skala);
            o.normalWS = normalize(kanan * i.sisi.x + keKamera * 0.7 + float3(0, 0.45, 0));

            Light cahaya = GetMainLight();
            half3 daun = lerp(_TintA.rgb, _TintB.rgb, AcakPosisi(asal));
            half3 dasar = i.warna.rgb * lerp(daun, half3(1, 1, 1), i.warna.a) * _BaseColor.rgb;
            half terang = smoothstep(_Threshold - 0.1, _Threshold + 0.1, dot(o.normalWS, cahaya.direction));
            o.warna.rgb = dasar * lerp(_ShadeColor.rgb, cahaya.color, terang);
            o.warna.a = ComputeFogFactor(o.posisiCS.z);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Papan"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex VertPapan
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            #pragma multi_compile_fog
            half4 Frag(Antar i) : SV_Target { return half4(KabutToon(i.warna.rgb, i.warna.a, _FogAmount), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex VertPapan
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex VertPapan
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling
            half4 Frag(Antar i) : SV_Target { return half4(i.normalWS, 0); }
            ENDHLSL
        }
    }
}
