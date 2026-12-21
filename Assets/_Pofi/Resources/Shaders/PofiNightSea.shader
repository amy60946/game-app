// Gece denizi (Fener Nöbeti): koyu mavi su, ay yolu, ufka doğru gök rengine karışma; fenerin ışık gölü (_Spot) suyu turkuaza açar,
// içinde kostik ağ kıpırdar; kayaların çevresinde köpük. _Dawn 0 gece → 1 gün doğumu. Tek düzlem, doku yok.
Shader "Pofi/NightSea"
{
    Properties
    {
        _Deep ("Gece suyu", Color) = (0.055, 0.12, 0.27, 1)
        _Crest ("Dalga sırtı", Color) = (0.13, 0.27, 0.47, 1)
        _Lit ("Işık altında su", Color) = (0.18, 0.66, 0.70, 1)
        _Warm ("Işık rengi", Color) = (1, 0.86, 0.55, 1)
        _Horizon ("Ufuk", Color) = (0.25, 0.30, 0.55, 1)
        _DawnSea ("Gün doğumu suyu", Color) = (0.36, 0.60, 0.72, 1)
        _Spot ("Işık gölü (x, z, yarıçap, güç)", Vector) = (0, 14, 4, 1)
        _Origin ("Oyun kökü", Vector) = (0, 0, 0, 0)
        _Dawn ("Gün doğumu", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Crest, _Lit, _Warm, _Horizon, _DawnSea, _Spot, _Origin;
                float _Dawn;
            CBUFFER_END
            float4 _SeaRocks[12];          // x, z, yarıçap (0 = yok)

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; float3 view : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.p = w - _Origin.xyz;
                o.view = GetCameraPositionWS() - w;
                return o;
            }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

            float Cells(float2 p, float t)
            {
                float2 c = floor(p), f = frac(p); float d = 1.0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 g = float2(x, y); float h = hash21(c + g);
                    float2 o = 0.5 + 0.4 * sin(t * (0.6 + h) + h * 6.28 + float2(0, 1.7));
                    d = min(d, length(g + o - f));
                }
                return d;
            }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 c = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(c), hash21(c + float2(1, 0)), f.x), lerp(hash21(c + float2(0, 1)), hash21(c + 1.0), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y; float2 p = i.p.xz;
                float dist = length(i.view); float3 vd = i.view / max(dist, 0.001);
                float nearF = saturate(1.0 - (dist - 25.0) / 70.0);
                // iki yönlü uzun dalga + ince çırpıntı → eğim
                float w1 = sin(dot(p, float2(0.35, 0.55)) + t * 0.8), w2 = sin(dot(p, float2(-0.62, 0.41)) + t * 1.15);
                float2 rip = float2(cos(p.x * 1.9 + p.y * 0.7 + t * 1.6) + cos(p.y * 2.6 - t * 1.2), cos(p.y * 2.2 - p.x * 0.8 + t * 1.4) + cos(p.x * 3.1 + t * 1.9)) * 0.055 * nearF;
                float3 n = normalize(float3(rip.x + w1 * 0.03, 1.0, rip.y + w2 * 0.03));

                float crest = smoothstep(0.55, 1.6, w1 + w2 + rip.x * 6.0);
                float3 night = lerp(_Deep.rgb, _Crest.rgb, crest * 0.75 * nearF + 0.12);
                float3 day = lerp(_DawnSea.rgb * 0.82, _DawnSea.rgb * 1.15, crest * nearF);
                float3 col = lerp(night, day, _Dawn);

                // ay yolu: ufka doğru uzanan titrek parıltı
                float lane = exp(-pow((i.p.x - 16.0 * saturate(i.p.z / 60.0)) / (2.0 + i.p.z * 0.10), 2.0));
                float ph = p.y * 1.5 + t * 1.3 + noise(p * float2(0.9, 0.5) + t * 0.25) * 7.0;
                float aa = saturate(1.0 - fwidth(ph) * 0.45);      // uzakta çizgiler hare yapmasın: düz parıltıya döner
                float tw = lerp(0.32, smoothstep(0.55, 1.0, sin(ph) * 0.5 + 0.5) * noise(p * float2(1.7, 0.9) - t * 0.3) * 1.7, aa);
                col += lerp(float3(0.75, 0.82, 1.0), float3(1.0, 0.72, 0.42), _Dawn) * lane * tw * 0.30 * saturate(i.p.z / 18.0);

                // fenerin ışık gölü
                float d = distance(p, _Spot.xy); float r = max(_Spot.z, 0.01);
                float s = (1.0 - smoothstep(r * 0.45, r * 1.12, d)) * _Spot.w * (1.0 - _Dawn * 0.75);
                float cau = (1.0 - smoothstep(0.04, 0.32, Cells(p * 0.95, t * 0.9)));
                col = lerp(col, _Lit.rgb, s * 0.85);
                col += _Warm.rgb * s * (0.10 + cau * 0.26 + crest * 0.12);
                col += _Warm.rgb * (1.0 - smoothstep(0.0, 0.10, abs(d / r - 1.0))) * 0.10 * _Spot.w * (1.0 - _Dawn);

                // kaya dibinde köpük halkası
                float foam = 0.0;
                [loop] for (int k = 0; k < 12; k++)
                {
                    float4 q = _SeaRocks[k];
                    if (q.z <= 0.0) break;
                    float a = distance(p, q.xy) - q.z;
                    float wob = 0.12 * sin(atan2(p.y - q.y, p.x - q.x) * 5.0 + t * 1.1 + q.x) + 0.08 * sin(t * 1.8 + q.y);
                    foam = max(foam, (1.0 - smoothstep(0.10, 0.42, abs(a - 0.18 - wob))));
                }
                col = lerp(col, lerp(float3(0.42, 0.55, 0.78), float3(1, 1, 1), max(s, _Dawn)), foam * 0.7);

                float fres = pow(1.0 - saturate(dot(n, vd)), 5.0);
                col = lerp(col, _Horizon.rgb, saturate(fres * 0.55 + smoothstep(60.0, 260.0, dist)));
                return half4(min(col, 1.0), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
