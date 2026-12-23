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

            half4 frag(Varyings i) : SV_Target
            {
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
