// Dere (23 Aralık 2026): yatak, su ve köpük tek şeritte (World/StreamView). Şerit suyun biraz dışına taşar; orada ıslak çakıl olarak söner.
// uv.x: enine metre, uv.y: akış boyunca metre, uv.z: kum payı (kumsalda yatak kum), uv.w: denize karışma (1 → 0). Köşe rengi: r derinlik (m; 0,5 = su çizgisi, ×2−1), g akış hızı (0..1 → 0,3–2,4 m/sn),
// b çağlayan (0..1), a en yakın taşa uzaklık (m, 0..1). Kırılma: yatak, bakış yönünde derinlik kadar kaydırılıp okunur; saydam geçiş yalnız kıyıda.
Shader "Pofi/Brook"
{
    Properties
    {
        _Shallow ("Sığ", Color) = (0.36, 0.66, 0.58, 1)
        _Deep ("Derin", Color) = (0.055, 0.26, 0.29, 1)
        _Sky ("Yansıma", Color) = (0.60, 0.80, 0.94, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -1, -1
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #include "PofiDoga.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow;
                half4 _Deep;
                half4 _Sky;
            CBUFFER_END
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            float4 _BrookPet;      // Okti: xyz yer (dünya), w halka gücü
            struct Attributes { float4 positionOS : POSITION; float4 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float4 uv : TEXCOORD1; half4 color : TEXCOORD2; float fogCoord : TEXCOORD3; };
            Varyings vert(Attributes v)
            {
                Varyings o; o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv; o.color = v.color; o.fogCoord = ComputeFogFactor(o.positionCS.z); return o;
            }
            half3 Noise3(float2 p) { return SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p).rgb; }
            float2 hash22(float2 p) { float3 p3 = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.xx + p3.yz) * p3.zy); }
            // çakıl yatağı: sık Voronoi taşları; taş başına renk, kenarda koyu aralık
            half3 Pebbles(float2 p, out half dome)
            {
                float2 g = p / 0.17, c = floor(g), f = g - c; float d1 = 8.0, d2 = 8.0; float2 id = c;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 o = float2(x, y), h = hash22(c + o), r = o + 0.12 + 0.76 * h - f; float d = dot(r, r);
                    if (d < d1) { d2 = d1; d1 = d; id = c + o; } else if (d < d2) d2 = d;
                }
                float e = sqrt(d2) - sqrt(d1); dome = smoothstep(0.02, 0.30, e); float2 h2 = hash22(id + 7.3);
                half3 col = h2.x < 0.4 ? half3(0.27, 0.235, 0.195) : h2.x < 0.7 ? half3(0.40, 0.34, 0.26) : h2.x < 0.9 ? half3(0.185, 0.19, 0.20) : half3(0.36, 0.215, 0.14);
                return col * (0.72 + 0.55 * h2.y) * lerp(0.30, 1.08, dome);
            }
            // kum yatağı: akışa dik ince kırışıklar, seyrek kabuk kırıntısı; ıslakken koyulaşır
            half3 NoiseG(float2 p, float2 dx, float2 dy) { return SAMPLE_TEXTURE2D_GRAD(_PofiNoise, sampler_PofiNoise, p, dx, dy).rgb; }      // dal içinde: türev dışarıdan
            half3 SandBed(float2 p, float2 dx, float2 dy, float2 uv, half3 q)
            {
                half3 a = NoiseG(p * 0.9, dx * 0.9, dy * 0.9), b = NoiseG(p * 4.6, dx * 4.6, dy * 4.6); float w = uv.y * 21.0 + (a.r - 0.5) * 9.0 + sin(uv.x * 2.1 + a.g * 5.0) * 1.7;
                half rip = 0.5 + 0.5 * sin(w); half3 col = lerp(half3(0.60, 0.46, 0.28), half3(0.78, 0.64, 0.42), 0.35 + 0.45 * rip * (0.4 + 0.6 * a.b)) * (0.86 + 0.28 * b.g);
                float2 g = p / 0.62, c = floor(g), h = hash22(c); half chip = step(0.80, h.x) * smoothstep(0.085, 0.045, length(g - c - 0.25 - 0.5 * h.yx)); return lerp(col, h.y < 0.5 ? half3(0.86, 0.80, 0.70) : half3(0.55, 0.40, 0.32), chip * 0.8);
            }
            // akan doku: iki evre üst üste biner, esneyip kopmaz
            half3 Flow(float2 uv, float2 sc, float v, float seed)
            {
                float t = _Time.y * 0.45 + seed, a = frac(t), b = frac(t + 0.5), w = abs(a * 2.0 - 1.0);
                half3 n1 = Noise3(float2(uv.x, uv.y - v * a / 0.45) * sc + floor(t) * 0.37), n2 = Noise3(float2(uv.x, uv.y - v * b / 0.45) * sc + floor(t + 0.5) * 0.37 + 0.5);
                return lerp(n1, n2, w);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float d = i.color.r * 2.0 - 1.0, v = lerp(0.3, 2.4, i.color.g); half fall = i.color.b; float stone = i.color.a;
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS)); half water = smoothstep(-0.015, 0.03, d);
                half3 fl = Flow(i.uv.xy, float2(1.0, 0.42) / 2.6, v, 0.0), ff = Flow(i.uv.xy + 3.7, float2(1.0, 0.50) / 1.1, v * 1.15, 0.3);
                float2 slope = float2(fl.g - 0.5 + (ff.g - 0.5) * 0.7, fl.r - 0.5 + (ff.b - 0.5) * 0.6);
                // yeni görünüm: uzakta ince dalga yatışır (benek benek titremesin)
                float uzak = _PofiSky.w > 0.5 ? saturate((length(_WorldSpaceCameraPos - i.positionWS) - 6.0) / 20.0) : 0.0; slope *= lerp(1.0, 0.30, uzak);
                // Okti'nin çevresinde açılan halkalar
                float2 pd = i.positionWS.xz - _BrookPet.xz; float pr = length(pd), ring = sin(pr * 17.0 - _Time.y * 9.0) * smoothstep(1.5, 0.15, pr) * _BrookPet.w; slope += normalize(pd + 1e-4) * ring * 0.55;
                // yatak: kırılma + su altında ışık ağı
                float2 bedp = i.positionWS.xz - V.xz / max(0.35, V.y) * max(0.0, d) * 0.72 + slope * 0.10 * water;
                half dome; half3 bed = Pebbles(bedp, dome); half3 q = Noise3(i.positionWS.xz / 7.0);
                bed *= 0.80 + 0.45 * q.g; bed = lerp(bed, half3(0.105, 0.155, 0.045), smoothstep(0.52, 0.70, q.r) * 0.55 * dome);
                half sand = i.uv.z; float2 bx = ddx(bedp), by = ddy(bedp); [branch] if (sand > 0.002) bed = lerp(bed, SandBed(bedp, bx, by, i.uv.xy, q), smoothstep(0.0, 1.0, saturate(sand * 1.5 - 0.5 * dome)));
                float2 cp = bedp * 0.55 + slope * 0.12; half c1 = Noise3(cp + _Time.y * 0.021).g, c2 = Noise3(cp * 1.25 - _Time.y * 0.026 + 0.4).g;
                half web = smoothstep(0.075, 0.0, abs(c1 - c2)) * saturate(d * 6.0);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); half sh = lerp(0.45, 1.0, l.shadowAttenuation);
                half3 lightc = l.color * 0.82 * sh + SampleSH(float3(0, 1, 0)) * 0.55;
                bed = lerp(bed, bed * lerp(half3(0.62, 0.60, 0.58), half3(0.80, 0.74, 0.66), sand), smoothstep(-0.30, -0.02, d));      // su kenarı ıslak
                half3 col = bed * (lightc + web * 0.75 * l.color * sh);
                // suyun rengi: sığda açık turkuaz, derinde koyu
                half thick = 1.0 - exp(-max(0.0, d) * (3.4 + 1.6 / max(0.35, V.y)) * 0.62);
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, saturate(d * 2.4 - 0.12)) * lightc; body = lerp(body, half3(0.30, 0.74, 0.72) * lightc, sand); col = lerp(col, body, thick * lerp(0.80, 0.62, sand) * water);
                float3 n = normalize(float3(slope.x * 0.62, 1.0, slope.y * 0.62)); half fr = pow(1.0 - saturate(dot(n, V)), 3.0);
                col = lerp(col, _Sky.rgb * (0.70 + 0.30 * sh), saturate(0.05 + fr * 0.62) * water * (1.0 - fall * 0.5));
                half sp = pow(saturate(dot(n, normalize(l.direction + V))), 130.0); col += l.color * sp * 0.55 * water * l.shadowAttenuation;
                // köpük: kıyıda ince, taşların çevresinde halka, çağlayanda bol; akışla uzar, delik deliktir
                half lace = ff.g * 0.62 + fl.b * 0.38; half foam = smoothstep(0.10, 0.0, abs(d - 0.012)) * 0.40 + smoothstep(0.20, 0.02, stone) * 0.62 + fall * 0.68 + smoothstep(0.55, 1.0, i.color.g) * 0.12 + ring * 0.14;
                foam = smoothstep(0.44, 0.66, foam * 0.62 + lace * 0.62 - 0.10) * water * saturate(foam * 3.5);
                col = lerp(col, half3(0.88, 0.96, 0.97) * (lightc * 0.66 + 0.14), foam * 0.88);
                [branch] if (_PofiSky.w > 0.5)
                {
                    float3 sun = l.color * _PofiSky.z, up = PofiAmbient(float3(0.0, 1.0, 0.0)), light1 = sun * l.direction.y / 3.14159 * l.shadowAttenuation + up; float dd = max(d, 0.0) * 0.8, dense = 1.0 - exp(-dd * 2.6 / max(0.35, V.y));
                    float3 c = bed * light1 * exp(-float3(1.5, 0.35, 0.30) * dd * 2.0) + bed * web * sun * 0.16 * l.shadowAttenuation; c = lerp(c, lerp(float3(0.10, 0.30, 0.24), float3(0.035, 0.16, 0.15), saturate(d * 1.6)) * light1, dense * 0.75 * water);
                    float3 N = normalize(float3(slope.x * 0.62, 1.0, slope.y * 0.62)), R = reflect(-V, N), H = normalize(l.direction + V); float F = 0.02 + 0.98 * pow(1.0 - saturate(dot(N, V)), 5.0);
                    c = lerp(c, PofiSkyColor(normalize(float3(R.x, abs(R.y) + 0.03, R.z)), 2.5) * lerp(0.45, 1.0, l.shadowAttenuation), F * water * (1.0 - fall * 0.5));
                    c += sun * min(PofiGGX(saturate(dot(N, H)), lerp(0.14, 0.36, uzak)) * 0.012, 1.6) * water * l.shadowAttenuation; c = lerp(c, float3(0.80, 0.84, 0.84) * light1, foam * 0.90);
                    col = PofiTon(min(c, 14.0));
                }
                float kar = _PofiSky.w > 0.5 ? min(i.uv.w, smoothstep(0.1, 2.6, i.uv.y)) : i.uv.w;      // yeni görünümde göl ucu da aynı parça parça geçişle
                half a = max(water, smoothstep(-0.34, -0.10, d + (q.b - 0.5) * 0.16) * lerp(1.0, 0.75, sand)); a *= smoothstep(0.0, 1.0, saturate(kar * 1.35 - (1.0 - kar) * (ff.g - 0.15) * 0.9));      // ağızda parça parça denize karışır
                if (_PofiSky.w < 0.5) col = PofiHaze(col, i.positionWS);
                return half4(MixFog(col, i.fogCoord), a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
