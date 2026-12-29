// Mercan Koyu'nun dibi: kum dalgacıkları, kıpırdayan güneş ağı, uzakta mavi derinlik. Bahçeler (_Beds: x, z, yarıçap, canlılık)
// solgunken gri-bulanık, canlanınca sıcak kum + yosun yeşili. Tek düzlem, doku yok.
Shader "Pofi/Seabed"
{
    Properties
    {
        _Sand ("Kum", Color) = (0.95, 0.88, 0.66, 1)
        _Shade ("Kum gölgesi", Color) = (0.44, 0.78, 0.78, 1)
        _Water ("Derin su", Color) = (0.10, 0.45, 0.66, 1)
        _Origin ("Oyun kökü", Vector) = (0, 0, 0, 0)
        _HalfW ("Koy yarı eni", Float) = 12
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define POFI_KUM
            #define _POFI_OZEL 1      // yalnız özel sahnelerde kullanılır
            #include "PofiDoga.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Sand, _Shade, _Water, _Origin;
                float _HalfW;
            CBUFFER_END
            float4 _Beds[8];

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 p : TEXCOORD0; float3 w : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.w);
                o.p = o.w - _Origin.xyz;
                return o;
            }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 c = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(c), hash21(c + float2(1, 0)), f.x), lerp(hash21(c + float2(0, 1)), hash21(c + 1.0), f.x), f.y);
            }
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

            // gerçek kum: akıntı dalgacığı, canlanan bahçede yosun ve kabuk örtüsü, solgun bahçede gri tortu
            half4 Gercek(Varyings i)
            {
                float2 p = i.p.xz; float uz = distance(_WorldSpaceCameraPos.xyz, i.w), b1 = PofiG(p * 0.11 + 3.0), b2 = PofiG(p * 0.33 + 9.0), b3 = PofiG(p * 0.9 + 1.7), b4 = PofiG(p * 3.1); float2 slope; float rough; float3 kum = PofiSandColor(p, saturate(1.6 - uz * 0.07), 0.0, slope, rough);
                float alive = 0.0, dead = 0.0;
                [loop] for (int k = 0; k < 8; k++)
                {
                    float4 q = _Beds[k]; if (q.z <= 0.0) break;
                    float m = 1.0 - smoothstep(q.z * 0.5, max(q.z * 1.25, 0.001), distance(p, q.xy) + (b3 - 0.5) * 2.2 + (b4 - 0.5) * 0.6); alive = max(alive, m * q.w); dead = max(dead, m * (1.0 - q.w));
                }
                float2 yon = normalize(float2(0.25 + (b2 - 0.5) * 0.7, 1.0)); float f = dot(p, yon) * 10.0 + b1 * 11.0 + b2 * 5.0, sn = sin(f), guc = saturate(1.35 - uz * 0.055) * smoothstep(0.30, 0.62, b1 * 0.55 + b3 * 0.45) * (1.0 - 0.8 * max(alive, dead)), h = lerp(0.5, 1.0 - abs(sn), guc); float2 g = yon * -sign(sn) * cos(f) * 0.30 * guc * saturate(1.5 - uz * 0.06);
                kum *= lerp(float3(0.62, 0.74, 0.70), float3(1.12, 1.10, 1.02), h); kum = lerp(kum, float3(0.13, 0.17, 0.07) * (0.5 + 0.9 * b4), smoothstep(0.62, 0.82, b2 * 0.6 + b3 * 0.5) * 0.62);
                kum = lerp(kum, dot(kum, float3(0.3, 0.55, 0.15)) * float3(0.80, 0.86, 0.86), dead * 0.65);
                float yama = b4 * 0.6 + b3 * 0.5; float3 ortu = lerp(float3(0.10, 0.20, 0.06), float3(0.46, 0.20, 0.25), smoothstep(0.50, 0.66, yama)); kum = lerp(kum, ortu * (0.55 + 0.8 * b4), alive * smoothstep(0.30, 0.55, yama) * 0.72);
                float3 n = normalize(float3(slope.x * -0.9 + g.x, 1.0, slope.y * -0.9 + g.y)); Light l = GetMainLight(TransformWorldToShadowCoord(i.w));
                return half4(PofiReal(kum, n, i.w, 0.86, 0.03, 0.0, 0.70 + 0.30 * h, l.color, l.direction, l.shadowAttenuation), 1.0);
            }

            half4 frag(Varyings i) : SV_Target
            {
                [branch] if (_PofiSky.w > 0.5) return Gercek(i);
                float t = _Time.y; float2 p = i.p.xz;
                float big = noise(p * 0.18) * 0.65 + noise(p * 0.55) * 0.35;
                float ridge = sin((p.y + noise(p * 0.35) * 5.0) * 3.2 + p.x * 0.5) * 0.5 + 0.5;
                float3 col = lerp(_Shade.rgb, _Sand.rgb, saturate(big * 0.9 + 0.22 + ridge * 0.14));
                col *= 0.93 + 0.11 * noise(p * 9.0);

                float alive = 0.0, dead = 0.0;
                [loop] for (int k = 0; k < 8; k++)
                {
                    float4 q = _Beds[k];
                    if (q.z <= 0.0) break;
                    float m = (1.0 - smoothstep(q.z * 0.5, max(q.z * 1.25, 0.001), distance(p, q.xy) + (noise(p * 0.8 + q.xy) - 0.5) * 1.8));
                    alive = max(alive, m * q.w); dead = max(dead, m * (1.0 - q.w));
                }
                float g = dot(col, float3(0.3, 0.55, 0.15));
                col = lerp(col, g * float3(0.66, 0.74, 0.80), dead * 0.6);
                col = lerp(col, col * float3(0.72, 1.06, 0.80) + float3(0.02, 0.07, 0.02), alive * (0.35 + 0.4 * noise(p * 1.4)));

                Light l = GetMainLight(TransformWorldToShadowCoord(i.w));
                col *= lerp(0.62, 1.0, l.shadowAttenuation);
                float cau = (1.0 - smoothstep(0.05, 0.34, Cells(p * 0.75 + float2(t * 0.10, 0), t * 0.8))) + 0.5 * (1.0 - smoothstep(0.05, 0.30, Cells(p * 1.7, t * 1.1)));
                col += float3(0.85, 1.0, 0.85) * cau * 0.17 * l.shadowAttenuation * (1.0 - dead * 0.5);

                float dist = distance(GetCameraPositionWS(), i.w);
                float deep = saturate((1.0 - exp(-max(0.0, dist - 9.0) / 13.0)) * 0.96 + smoothstep(_HalfW * 0.85, _HalfW * 1.7, abs(i.p.x)) * 0.8);
                col = lerp(col * float3(0.86, 1.04, 1.12), _Water.rgb, deep);
                return half4(min(col, 1.0), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
