// Orman altı bitkileri (22 Aralık 2026; World/Undergrowth): eğrelti, uzun ot, acı bakla, papatya, gelincik, iri yaprak, saz.
// Yaprak ve çiçekler ortak bitki resminden (Env/leaf_flora, art/gercekci/model/bitki.py) kesilen kartlar; kesek ve kar düz geometri. Yaprak ışığı geçirir (güneşe karşı sıcak yeşil), rüzgârda salınır, Okti geçince yana yatar.
// Köşe: uv.x yaprağın eni (-1..1), uv.y esneklik (0 kök .. 1 uç); uv.z = 1 + resimdeki u, uv.w = v (uv.z 0: resimsiz); renk rgb = ton (doğrusal), a = dip gölgesi (0 dip .. 1 açık).
Shader "Pofi/Flora"
{
    Properties
    {
        _Wind ("Rüzgâr", Float) = 0.10
        _Near ("Yakın solma (başla, bit)", Vector) = (0.5, 1.4, 0, 0)
        _Far ("Uzak solma (başla, bit)", Vector) = (36, 46, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #include "PofiDoga.hlsl"
            #include "PofiStage.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Near, _Far;
                float _Wind;
            CBUFFER_END
            half _PofiAutumn, _PofiSnow;
            TEXTURE2D(_PofiBitki); SAMPLER(sampler_PofiBitki); TEXTURE2D(_PofiBitkiN); SAMPLER(sampler_PofiBitkiN);
            float4 _PofiFoot;      // Okti'nin ayağı: xyz + etki yarıçapı

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1;
                float4 tint : TEXCOORD2; float4 k : TEXCOORD3;      // k: yaprak eni, esneklik, bulut gölgesi, solma
                float3 art : TEXCOORD4;      // resimdeki yer; z: 1 = resimli kart
            };

            float hash12(float2 p) { float3 p3 = frac(p.xyx * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
            float vnoise(float2 x)
            {
                float2 i = floor(x), f = x - i, u = f * f * (3.0 - 2.0 * f);
                float a = hash12(i), b = hash12(i + float2(1, 0)), c = hash12(i + float2(0, 1)), d = hash12(i + float2(1, 1));
                return a + (b - a) * u.x + (c - a) * u.y + (a - b - c + d) * u.x * u.y;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                float f = v.uv.y;
                float t = _Time.y;
                // esinti dalgası adayı boydan boya geçer; üstüne yaprağın kendi titreşimi
                float gust = 0.55 + 0.45 * sin(t * 0.7 + w.x * 0.11 + w.z * 0.07);
                float sway = sin(t * 1.7 + w.x * 0.9 + w.z * 0.6) + 0.45 * sin(t * 3.3 + w.z * 2.1 + w.x * 1.3);
                w.xz += float2(0.8, 0.5) * sway * gust * _Wind * f * f;
                w.y += 0.03 * sin(t * 2.6 + w.x * 3.0) * f * f * gust;
                // Okti'nin yolu: gövdeler dışa yatar, uçlar aşağı iner
                float2 away = w.xz - _PofiFoot.xz; float dist = length(away) + 1e-3;
                float push = saturate(1.0 - dist / max(_PofiFoot.w * 1.25, 1e-3)) * step(abs(w.y - _PofiFoot.y), 1.6) * f;
                w.xz += away / dist * push * 0.5; w.y -= push * 0.28;
                w.y = StageTrim(w);   // hikâye filmi: oyuncunun önündeki ot kısalır
                o.positionWS = w;
                o.positionCS = TransformWorldToHClip(w);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tint = v.color; o.art = float3(v.uv.z - 1.0, v.uv.w, step(0.5, v.uv.z));
                float2 cp = w.xz * 0.022 + t * float2(0.012, 0.007);
                float cloud = smoothstep(0.50, 0.74, vnoise(cp) * 0.7 + vnoise(cp * 2.3 + 4.0) * 0.3);
                float cd = distance(_WorldSpaceCameraPos.xyz, w);
                o.k = float4(v.uv.x, f, cloud, smoothstep(_Near.x, _Near.y, cd) * smoothstep(_Far.y, _Far.x, cd));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (i.k.w < 0.999)
                {
                    float dz = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                    clip(i.k.w - dz - 0.001);
                }
                float3 n = normalize(i.normalWS);      // yaprak ince: iki yüz de aynı (yukarı bakan) normalle boyanır, arkası kararmaz
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half3 albedo = i.tint.rgb; half alpha = 1.0; float gol = 1.0, uzak = 0.0;
                float4 tx = SAMPLE_TEXTURE2D(_PofiBitki, sampler_PofiBitki, i.art.xy); float3 ln = SAMPLE_TEXTURE2D(_PofiBitkiN, sampler_PofiBitkiN, i.art.xy).rgb;
                float3 px = ddx(i.positionWS), py = ddy(i.positionWS); float2 ux = ddx(i.art.xy), uy = ddy(i.art.xy); float aw = max(fwidth(tx.a), 0.12);
                if (i.art.z > 0.5)
                {
                    // kenarından görünen kart çizgi gibi uzamasın; kesim kenarı bir piksele yayılır (çoklu örneklem)
                    float3 gn = normalize(cross(py, px) + 1e-9); alpha = saturate((tx.a * smoothstep(0.03, 0.15, abs(dot(gn, v))) - 0.38) / aw + 0.5); clip(alpha - 0.04);
                    albedo *= tx.rgb; uzak = saturate(length(abs(ux) + abs(uy)) * 180.0);
                    n = PofiTilt(n, px, py, ux, uy, (ln.rg * 2.0 - 1.0) / (0.80 + uzak * 0.9)); n = normalize(n + v * max(0.0, 0.35 - dot(n, v))); gol = lerp(0.62, 1.0, ln.b);
                }
                albedo = lerp(albedo, albedo.ggg * half3(1.12, 0.86, 0.40), 0.30 * _PofiAutumn * saturate((albedo.g - max(albedo.r, albedo.b)) * 6.0));
                albedo = lerp(albedo, half3(0.88, 0.93, 1.0), 0.32 * _PofiSnow * saturate(n.y) * i.k.y);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float sh = light.shadowAttenuation * (1.0 - i.k.z * 0.32);
                [branch] if (_PofiSky.w > 0.5) {
                    float yesil = saturate((albedo.g - max(albedo.r * 0.95, albedo.b)) * 9.0);      // yaprak: canlı yeşil; çiçek ve başak kendi renginde
                    float3 c = i.art.z > 0.5 ? lerp(albedo * 1.12, PofiGreen(albedo) * 1.42, yesil) : PofiGreen(albedo) * 1.15;
                    return half4(PofiReal(c, n, i.positionWS, 0.50 + uzak * 0.30, 0.04, 0.85, lerp(0.30, 1.0, i.tint.a) * gol, light.color, light.direction, sh), alpha);
                }
                float ndl = dot(n, light.direction);
                float lit = saturate(ndl * 0.65 + 0.35) * sh;
                float thru = pow(saturate(dot(-v, light.direction)), 2.0) * saturate(0.6 - ndl) * sh;      // arkadan gelen güneş
                float ao = lerp(0.40, 1.0, i.tint.a);
                half3 amb = SampleSH(n * 0.6 + float3(0, 0.4, 0)) + half3(0.08, 0.115, 0.16) * (1.0 - lit);
                half3 col = albedo * (amb * ao + light.color * 0.80 * lit * lerp(0.75, 1.0, ao));
                col += albedo * half3(0.75, 0.80, 0.25) * thru * ao;
                col = lerp(col, 0.72 + 0.24 * (1.0 - exp(-(col - 0.72) / 0.24)), step(0.72, col));      // kar yanmasın (Pofi/Ground ile aynı)
                return half4(PofiHaze(col, i.positionWS), alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
