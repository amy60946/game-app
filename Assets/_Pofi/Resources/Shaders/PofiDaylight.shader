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

            // gece göğü: dolunay (lekeleriyle), bulutsuz yerde yıldızlar, Samanyolu'nun silik kuşağı
            float Yildiz(float2 q, float esik)
            {
                float2 g = floor(q), f = frac(q) - 0.5; float h = PofiH(g + 7.3); if (h < esik) return 0.0;
                float2 o = (float2(PofiH(g + 1.7), PofiH(g + 4.1)) - 0.5) * 0.6; float r = length(f - o), b = (h - esik) / (1.0 - esik);
                return smoothstep(0.13, 0.02, r) * (0.15 + b * b * b) * (0.75 + 0.25 * sin(_Time.y * (1.0 + h * 3.0) + h * 40.0));
            }
            float3 Gece(float3 d, float3 m, float3 gok)
            {
                float acik = smoothstep(0.62, 0.40, gok.r / max(gok.b, 0.0001)); float2 a = float2(atan2(d.x, d.z), d.y) * 38.0;      // mavi yer açık gök, gri yer bulut
                float kus = exp(-pow(dot(d, normalize(float3(0.62, 0.55, -0.35))) * 3.4, 2.0)) * (0.5 + 0.5 * PofiG(d.xy * 7.0 + d.z * 5.0));
                float3 c = float3(0.86, 0.92, 1.0) * (Yildiz(a, 0.86) * 0.9 + Yildiz(a * 2.1 + 9.0, 0.80 - 0.22 * kus) * 0.35) * acik * smoothstep(0.0, 0.10, d.y); c += float3(0.030, 0.036, 0.055) * kus * acik;
                float3 sx = normalize(cross(float3(0.0, 1.0, 0.0), m)), sy = cross(m, sx); float2 q = float2(dot(d, sx), dot(d, sy)) / 0.024; float r = length(q), on = step(0.0, dot(d, m));
                float leke = PofiG(q * 1.5 + 3.0) * 0.6 + PofiG(q * 3.4 + 8.0) * 0.4;
                c += float3(1.0, 0.95, 0.84) * smoothstep(1.0, 0.94, r) * on * (1.0 - 0.42 * smoothstep(0.45, 0.75, leke)) * (0.80 + 0.20 * sqrt(max(1.0 - r * r, 0.0))) * 1.6;
                float s = saturate(dot(d, m)); return c + float3(0.52, 0.62, 0.86) * (pow(s, 900.0) * 0.16 + pow(s, 60.0) * 0.045 + pow(s, 8.0) * 0.010);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir); float3 c = PofiSkyColor(normalize(float3(d.x, max(d.y, 0.0), d.z)), 0.0); Light l = GetMainLight(); float s = saturate(dot(d, l.direction));
                c += l.color * _PofiSky.z * (1.0 - _PofiGece.x) * (smoothstep(0.99955, 0.99978, s) * 5.0 + pow(s, 900.0) * 0.45 + pow(s, 60.0) * 0.04) * _Disc * step(0.0, d.y);
                [branch] if (_PofiGece.x > 0.001) c += Gece(d, l.direction, c) * _PofiGece.x;
                return half4(PofiTon(min(c, 24.0)), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
