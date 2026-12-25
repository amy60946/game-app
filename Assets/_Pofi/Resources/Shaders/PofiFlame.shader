// Kamp ateşi (23 Aralık 2026, yeniden): alev dilleri, kor parıltısı, kıvılcım ve duman tek ağda, tek çizim. Köşe rengi = (tohum, en, boy, tür):
// tür 0 zemindeki kor ışığı · 0.34 duman · 0.67 alev · 1 kıvılcım. Alev kameraya döner; biçimi iki kat akan gürültünün bükmesiyle oluşur
// (dibinde mavi-beyaz, içi sarı, ucu kızıl, kopan diller). Ön çarpımlı karışım: gündüz de görünür, parlama (bloom) istemez.
Shader "Pofi/Flame"
{
    Properties
    {
        _Heat ("Güç", Range(0, 2.5)) = 1
        _Gust ("Rüzgâr", Vector) = (0.2, 0, 0.1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Gust;
                float _Heat;
            CBUFFER_END
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float seed = v.color.r * 37.0, w = v.color.g * 2.0, h = v.color.b * 4.0, kind = v.color.a;
                float3 c = TransformObjectToWorld(v.positionOS.xyz);
                float3 toCam = _WorldSpaceCameraPos - c; toCam.y *= 0.15; toCam = normalize(toCam);
                float3 right = normalize(cross(float3(0, 1, 0), toCam)), up = float3(0, 1, 0);
                float2 q = v.uv; float life = 0.0; float3 p = c;
                if (kind < 0.2)                                             // zemin: yatay kor ışığı
                {
                    p += float3((q.x - 0.5) * w, 0.0, (q.y - 0.5) * w);
                }
                else if (kind < 0.5)                                        // duman: döner, büyür, rüzgârla kayar
                {
                    life = frac(_Time.y * 0.16 + seed); float a = (q.x - 0.5), b = (q.y - 0.5); float s = sin(seed * 5.0 + life * 1.4), k = cos(seed * 5.0 + life * 1.4); float sz = w * (0.35 + life * 1.5);
                    p += up * life * h + (_Gust.xyz + float3(sin(seed), 0, cos(seed)) * 0.18) * life * life * 3.2 + right * (a * k - b * s) * sz + up * (a * s + b * k) * sz;
                }
                else if (kind < 0.8)                                        // alev
                {
                    float grow = 0.72 + 0.28 * _Heat, sway = sin(_Time.y * 2.7 + seed) * 0.10 + sin(_Time.y * 4.9 + seed * 2.0) * 0.05;
                    p += right * (q.x - 0.5) * w * (0.85 + 0.15 * grow) + up * q.y * h * grow * (1.0 + 0.07 * sin(_Time.y * 8.0 + seed)) + (_Gust.xyz + right * sway) * q.y * q.y * h * 0.6;
                }
                else                                                        // kıvılcım
                {
                    life = frac(_Time.y * (0.28 + 0.25 * frac(seed * 3.7)) + seed); float r = 0.10 + 0.55 * life; float an = seed * 9.0 + life * 5.0;
                    p += float3(cos(an) * r, life * h * (0.7 + 0.3 * _Heat), sin(an) * r) * float3(1, 1, 1) + _Gust.xyz * life * 1.4; float sz = w * (1.0 - life) * (0.6 + 0.4 * sin(_Time.y * 30.0 + seed * 9.0)) * step(frac(seed * 5.3), 0.35 + 0.45 * _Heat);
                    p += right * (q.x - 0.5) * sz + up * (q.y - 0.5) * sz * 1.6;
                }
                o.positionCS = TransformWorldToHClip(p); o.uv = float3(q, life); o.color = v.color; o.color.r = frac(seed * 0.731); return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float kind = i.color.a, seed = i.color.r * 11.0, t = _Time.y; float2 uv = i.uv.xy;
                if (kind < 0.2)
                {
                    float d = length(uv - 0.5) * 2.0; float f = 0.85 + 0.10 * sin(t * 11.0) + 0.06 * sin(t * 23.0 + 1.0); float g = saturate(1.0 - d); g = g * g * f * _Heat;
                    return half4(half3(1.0, 0.42, 0.10) * g * 0.55, 0.0);
                }
                if (kind < 0.5)
                {
                    float d = length(uv - 0.5) * 2.0; float n = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, uv * 0.13 + seed).g; float a = saturate(1.0 - d - (n - 0.4) * 0.9); a = a * a * (3.0 - 2.0 * a);
                    a *= smoothstep(0.0, 0.18, i.uv.z) * (1.0 - smoothstep(0.35, 1.0, i.uv.z)) * 0.34; half3 col = lerp(half3(0.52, 0.40, 0.33), half3(0.80, 0.80, 0.82), i.uv.z); return half4(col * a, a);
                }
                if (kind > 0.8)
                {
                    float d = length(uv - 0.5) * 2.0; float a = saturate(1.0 - d); a *= a; return half4(lerp(half3(1.0, 0.86, 0.45), half3(1.0, 0.32, 0.05), i.uv.z) * a * 1.6, a * 0.5);
                }
                // alev: iki kat gürültü yukarı akar, birincisi ikincisini büker
                float2 a1 = float2(uv.x * 0.16 + seed, uv.y * 0.13 - t * 0.17); float3 n1 = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, a1).rgb;
                float2 a2 = float2(uv.x * 0.11 + seed * 1.7 + (n1.g - 0.5) * 0.10, uv.y * 0.075 - t * 0.115); float3 n2 = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, a2).rgb;
                float n = n1.g * 0.45 + n2.g * 0.40 + n1.b * 0.15; float bend = (n2.r - 0.5) * 0.9 * uv.y; float x = (uv.x - 0.5 + bend * 0.55) * 2.0;
                float body = 0.92 * pow(saturate(uv.y * 5.0 + 0.25), 0.5) * pow(saturate(1.02 - uv.y), 0.62); float edge = 1.0 - abs(x) / max(body, 0.02);
                float ince = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(uv.x * 0.52 + seed + (n1.r - 0.5) * 0.22, uv.y * 0.30 - t * 0.42)).b;      // ince dil: yukarı doğru parçalanır
                float f = edge - (n - 0.40) * (0.55 + 2.4 * uv.y) - (ince - 0.45) * (0.25 + 1.1 * uv.y) - uv.y * 0.18; f *= smoothstep(1.0, 0.86, uv.y);
                // sıcaklık → renk: aynı eğri kızıldan sarı beyaza kendiliğinden geçer; ışık eklenir, arkası az örtülür (is)
                float k = saturate(f * 1.15) * smoothstep(0.0, 0.06, uv.y), isi = k * k * (3.4 - 1.5 * uv.y) + k * 0.55; half3 col = 1.0 - exp(-half3(1.55, 0.50, 0.095) * isi * 1.55);
                col += half3(0.10, 0.22, 0.62) * (1.0 - smoothstep(0.0, 0.13, uv.y)) * smoothstep(0.0, 0.25, k) * 0.55;      // dipte mavi
                float al = smoothstep(0.0, 0.42, k) * lerp(0.80, 0.42, smoothstep(0.2, 0.9, uv.y)); return half4(col, al);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
