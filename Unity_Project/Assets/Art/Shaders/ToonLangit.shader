// Toon Langit: skybox gradasi dengan awan datar, dihitung di shader (tanpa tekstur).
Shader "RacingNpc/Toon Langit"
{
    Properties
    {
        _Atas ("Warna atas", Color) = (0.2,0.55,0.95,1)
        _Bawah ("Warna cakrawala (samakan dengan kabut)", Color) = (0.75,0.9,1,1)
        _Awan ("Warna awan", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Atas;
                half4 _Bawah;
                half4 _Awan;
            CBUFFER_END
            struct Antar { float4 posisiCS : SV_POSITION; float3 arah : TEXCOORD0; };
            Antar Vert(float4 p : POSITION)
            {
                Antar o;
                o.posisiCS = TransformObjectToHClip(p.xyz);
                o.arah = p.xyz;
                return o;
            }
            half4 Frag(Antar i) : SV_Target
            {
                float3 d = normalize(i.arah);
                half3 w = lerp(_Bawah.rgb, _Atas.rgb, smoothstep(0.02, 0.55, d.y));
                // Awan kartun: barisan bulatan dengan dasar rata.
                float sudut = atan2(d.x, d.z) * (14.0 / 6.2831853);
                float petak = floor(sudut);
                float acak = frac(sin(petak * 91.7) * 4375.5);
                float x = frac(sudut) - 0.5;
                float y = (d.y - 0.17 - acak * 0.2) * 3.2;
                float bulat = min(length(float2(x, y - 0.06)) - 0.15, min(length(float2(x - 0.17, y)) - 0.1, length(float2(x + 0.17, y)) - 0.11));
                half awan = step(max(bulat, -y - 0.02), 0.0) * step(0.35, acak);
                return half4(lerp(w, _Awan.rgb, awan * 0.85), 1);
            }
            ENDHLSL
        }
    }
}
