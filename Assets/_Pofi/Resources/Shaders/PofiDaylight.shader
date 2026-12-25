// Gerçek gökyüzü (25 Aralık 2026, görsel yenileme): hacimli bulutlarla önceden hesaplanmış gökyüzü resmi (art/gercekci/pisir/gok.mjs), güneşin çevresi,
// ufukta deniz pusu. Işık, yansıma ve uzak hava aynı resimden okur (PofiDoga.hlsl): deniz neyi yansıtıyorsa gökte o vardır.
Shader "Pofi/Daylight"
{
    Properties { _Disc ("Güneş", Range(0, 1)) = 1 }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Disc;
            CBUFFER_END
            #include "PofiDoga.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.dir = v.positionOS.xyz; return o; }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir); float3 c = PofiSkyColor(normalize(float3(d.x, max(d.y, 0.0), d.z)), 0.0); Light l = GetMainLight(); float s = saturate(dot(d, l.direction));
                c += l.color * _PofiSky.z * (smoothstep(0.99955, 0.99978, s) * 5.0 + pow(s, 900.0) * 0.45 + pow(s, 60.0) * 0.04) * _Disc * step(0.0, d.y);
                return half4(PofiTon(min(c, 24.0)), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
