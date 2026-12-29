// Pofi Adası denizi (URP): dalga (köşe noktasında), küçük dalgacık parıltısı, sığ turkuaz / derin lacivert,
// kıyı köpüğü. Kıyı bilgisi _ShoreMap'ten (r: sığlık, g: köpük şeridi) gelir; MapWorld arazi yüksekliğinden üretir.
// 23 Aralık 2026 (kullanıcı: "denizi daha gerçekçi yap, farklı tonlamalar"): açıkta koyu petrol mavisi, orta derinlikte turkuaz, kıyıda dibin kumu;
// dipte yosun/mercan lekeleri, rüzgârın koyulttuğu yüzey şeritleri, güneşe bakan dalga tepesinde yeşil ışık, seyrek beyaz tepecikler, dantel köpük.
// Bütün dalgacık ayrıntısı ortak gürültü dokusundan (_PofiNoise) okunur: önceki piksel başına hesaplardan ucuz.
// Işık ölçülü tutulur (kullanıcı uyarısı: ekran parlamasın).
Shader "Pofi/Water"
{
    Properties
    {
        _Deep ("Derin", Color) = (0.07, 0.41, 0.60, 1)
        _Shallow ("Sığ", Color) = (0.27, 0.77, 0.78, 1)
        _Bed ("Kıyıda dibin rengi", Color) = (0.80, 0.93, 0.84, 1)
        _Sky ("Gökyüzü yansıması", Color) = (0.55, 0.75, 0.95, 1)
        _Foam ("Köpük", Color) = (0.97, 0.99, 1, 1)
        _ShoreMap ("Kıyı haritası", 2D) = "black" {}
        _ShoreRect ("Kıyı haritası alanı (minX, minZ, genX, genZ)", Vector) = (0, 0, 1, 1)
        _WaveAmp ("Dalga yüksekliği", Float) = 0.09
        _Gloss ("Parıltı keskinliği", Float) = 140
        _SpecStrength ("Parıltı gücü", Float) = 0.45
        _Clear ("Kıyıda saydamlık", Range(0, 1)) = 0.62
        _Calm ("Göl (1) / deniz (0)", Range(0, 1)) = 0
        [NoScaleOffset] _EnvCube ("Çevre yansıması (göl)", Cube) = "black" {}
        _EnvAt ("Yansımanın çekildiği yer (xyz) ve kıyı yarıçapı (w)", Vector) = (0, 0, 0, 20)
        _Reflect ("Yansıma gücü", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Shallow, _Bed, _Sky, _Foam, _ShoreRect, _EnvAt;
                float _WaveAmp, _Gloss, _SpecStrength, _Clear, _Calm, _Reflect;
            CBUFFER_END
            float4 _PofiSwim;      // yüzen Okti: xyz yer, w güç
            TEXTURE2D(_ShoreMap); SAMPLER(sampler_ShoreMap);
            TEXTURECUBE(_EnvCube); SAMPLER(sampler_EnvCube);
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            #include "PofiHaze.hlsl"
            #define POFI_HALKA
            #include "PofiDoga.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 shore : TEXCOORD2; };

            float4 Shore(float2 xz)
            {
                float2 uv = (xz - _ShoreRect.xy) / _ShoreRect.zw;
                return SAMPLE_TEXTURE2D_LOD(_ShoreMap, sampler_ShoreMap, uv, 0);
            }

            // iki kısa dalga + açıktan gelen uzun ölü dalga (28 m); yükseklik ve eğim. Ağ adımı 2,56 m: daha kısa dalga köşede değil pikselde
            float Waves(float2 p, float t, float open, out float2 grad)
            {
                const float2 d1 = float2(0.8, 0.6), d2 = float2(-0.5, 0.86), d3 = float2(0.31, 0.95);
                const float k1 = 0.55, k2 = 0.9, k3 = 0.22;
                float a1 = 0.85, a2 = 0.45, a3 = 0.75 * open;
                float p1 = dot(d1, p) * k1 + t * 0.9, p2 = dot(d2, p) * k2 + t * 1.3, p3 = dot(d3, p) * k3 + t * 0.62;
                float h = a1 * sin(p1) + a2 * sin(p2) + a3 * sin(p3);
                grad = a1 * k1 * cos(p1) * d1 + a2 * k2 * cos(p2) * d2 + a3 * k3 * cos(p3) * d3;
                return h;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                float4 sh = Shore(w.xz);
                float calm = 1.0 - sh.r * 0.6;                       // sığda daha sakin
                float2 g;
                float wave = Waves(w.xz, _Time.y, (1.0 - _Calm) * saturate(1.0 - sh.r * 1.4), g);
                w.y += wave * _WaveAmp * calm; sh.a = wave;
                o.positionWS = w;
                o.normalWS = normalize(float3(-g.x * _WaveAmp * calm, 1.0, -g.y * _WaveAmp * calm));
                o.positionCS = TransformWorldToHClip(w);
                o.shore = sh;
                return o;
            }

            float4 Tex(float2 uv) { return SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, uv); }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.positionWS.xz;
                float3 toCam = GetCameraPositionWS() - i.positionWS;
                float camDist = length(toCam);
                float3 viewDir = toCam / max(camDist, 0.001);
                Light light = GetMainLight();
                // uzakta ince ayrıntı söner (kuşbakışında zikzak hare yapıyordu)
                float nearF = saturate(1.0 - (camDist - 16.0) / 30.0);

                // iki yöne akan dalgacık: her okuma dört boyda (2 m, 1 m, 57 cm, 20 cm) yükseklik verir, komşu okumalarla eğim
                const float e = 0.0052;
                float2 ua = p / 16.0 + t * float2(0.0205, 0.0128), ub = float2(p.x * 0.83 - p.y * 0.56, p.x * 0.56 + p.y * 0.83) / 22.0 + t * float2(-0.0168, 0.0152);
                float4 a0 = Tex(ua), b0 = Tex(ub);
                float4 ax = Tex(ua + float2(e, 0)) - a0, ay = Tex(ua + float2(0, e)) - a0, bx = Tex(ub + float2(e, 0)) - b0, by = Tex(ub + float2(0, e)) - b0;
                const float4 size = float4(0.75, 0.42, 0.10, 0.62);
                float2 rip = (float2(dot(ax, size), dot(ay, size)) + float2(dot(bx, size), dot(by, size)) * 0.8) * lerp(0.35, 1.0, nearF) * lerp(1.0, 0.6, _Calm);
                // rüzgâr şeritleri: yüzeyin bir yeri pürüzlü (koyu), bir yeri ayna gibi (açık)
                float4 wide = Tex(p / 170.0 + t * float2(0.0011, 0.0007));
                float gust = smoothstep(0.30, 0.72, wide.a * 0.65 + wide.r * 0.35) * (1.0 - _Calm);
                rip *= lerp(0.72, 1.25, gust);
                // Okti'nin başının çevresinde açılan halkalar ve ardında kalan iz: su ona eşlik eder
                float2 sd = i.positionWS.xz - _PofiSwim.xz; float sr = length(sd), swim = _PofiSwim.w * smoothstep(2.6, 0.2, sr);
                float swimRing = sin(sr * 13.0 - _Time.y * 7.0) * swim; rip += sd / max(sr, 0.05) * swimRing * 0.30;
                float3 n = normalize(i.normalWS + float3(-rip.x, 0, -rip.y));
                float swell = a0.r * 0.5 + b0.a * 0.5;

                [branch] if (_PofiSky.w > 0.5)      // gerçek ışık: dibi görünen kıyı, derinleşen renk, gökyüzü ve kıyının yansıması
                {
                    float deep = pow(1.0 - saturate(i.shore.r), 1.4) * 2.6; float3 sun = light.color * _PofiSky.z, L = light.direction, N; float2 hk = PofiHalka(i.positionWS.xz); N = normalize(float3(-rip.x * 0.75 - hk.x, 1.0, -rip.y * 0.75 - hk.y));
                    float ndv = max(dot(N, viewDir), 0.03), path = deep / max(viewDir.y * 0.75 + 0.25, 0.10), F = 0.02 + 0.98 * pow(1.0 - ndv, 5.0), dense = 1.0 - exp(-path * 1.25);
                    float3 inner = lerp(float3(0.045, 0.190, 0.140), float3(0.012, 0.085, 0.090), smoothstep(0.3, 1.9, deep)) * (sun * L.y * 0.20 + PofiSkyColor(float3(0.0, 1.0, 0.0), 6.0) * 0.75);
                    float3 R = reflect(-viewDir, N); R = normalize(float3(R.x, abs(R.y) + 0.02, R.z)); float3 mirror = PofiSkyColor(R, 1.5), H = normalize(viewDir + L);
                    float glint = min(PofiGGX(saturate(dot(N, H)), 0.13) * 0.25 / max(ndv, 0.15), 26.0) * (0.02 + 0.98 * pow(1.0 - saturate(dot(viewDir, H)), 5.0));
                    float ringF = smoothstep(0.55, 0.95, swimRing) * 0.35 + smoothstep(0.62, 0.34, sr) * _PofiSwim.w * 0.25, rim = smoothstep(0.80, 1.0, i.shore.g) * smoothstep(0.42, 0.72, a0.g * 0.6 + b0.b * 0.4) * 0.40, white = saturate(ringF + rim);
                    float a1 = 1.0 - (1.0 - dense) * (1.0 - F); float3 own = PofiTon(min((inner * dense * (1.0 - F) + mirror * F) / max(a1, 0.02) + sun * glint, 14.0));
                    [branch] if (_Reflect > 0.01)
                    {
                        float3 r1 = normalize(float3(R.x, max(R.y, 0.03), R.z)), q1 = i.positionWS - _EnvAt.xyz; float b1 = dot(q1, r1), c1 = dot(q1, q1) - _EnvAt.w * _EnvAt.w;
                        own = lerp(own, SAMPLE_TEXTURECUBE_LOD(_EnvCube, sampler_EnvCube, q1 + r1 * (-b1 + sqrt(max(b1 * b1 - c1, 0.0))), 0.0).rgb, saturate(F / max(a1, 0.02) * 0.92) * _Reflect);
                    }
                    float shoreFade = 1.0 - smoothstep(0.985, 1.0, i.shore.r);
                    return half4(lerp(own, float3(0.86, 0.90, 0.90), white * 0.8), saturate(max(a1, white * 0.8) * shoreFade));
                }

                // derinlik: petrol mavisi → turkuaz → kıyıda dibin kumu
                float shallow = i.shore.r, band = i.shore.g, wave = i.shore.a;
                float s = saturate(shallow + (swell - 0.5) * 0.14 * step(0.02, shallow));
                float3 col = lerp(_Deep.rgb, lerp(_Deep.rgb, _Shallow.rgb, 0.55), smoothstep(0.0, 0.42, s));
                col = lerp(col, _Shallow.rgb, smoothstep(0.34, 0.78, s));
                col = lerp(col, _Bed.rgb, smoothstep(0.70, 1.0, s) * 0.62);
                // dipteki yosun ve mercan lekeleri: orta derinlikte görünür, açıkta kaybolur
                float reef = smoothstep(0.50, 0.68, Tex(p / 58.0 + rip * 0.02).r * 0.7 + b0.r * 0.3) * smoothstep(0.10, 0.34, s) * smoothstep(0.95, 0.68, s) * (1.0 - _Calm);
                col *= lerp(float3(1, 1, 1), float3(0.50, 0.74, 0.78), reef * 0.62);
                // açıkta geniş ton farkları
                col *= lerp(float3(1, 1, 1), lerp(float3(1.10, 1.08, 1.03), float3(0.80, 0.88, 0.94), gust), 1.0 - smoothstep(0.3, 0.8, s));
                col *= 0.92 + 0.16 * lerp(0.5, swell, nearF);

                // kostik ağ: iki gürültünün eşitlendiği ince çizgiler; yalnız sığda, kameraya yakın
                float lineA = 1.0 - saturate(abs(a0.a - b0.a) * 5.5), lineB = 1.0 - saturate(abs(a0.g - b0.g) * 4.5);
                float net = lineA * lineA * lineA * smoothstep(0.45, 0.85, shallow) * (1.0 - band) * nearF;
                col += net * 0.34 * float3(0.95, 1.0, 0.90);

                // dalganın tepesinden geçen güneş: ince suda yeşil turkuaz ışıma
                float back = saturate(dot(viewDir, -normalize(light.direction * float3(1.0, 0.25, 1.0))) * 0.6 + 0.4);
                float crest = saturate(wave * 0.24 + 0.30 + (a0.r - 0.5) * 0.9 + (b0.r - 0.5) * 0.8);
                col += _Shallow.rgb * float3(0.75, 1.05, 0.90) * crest * crest * (0.07 + 0.24 * back) * lerp(0.45, 1.0, nearF) * (1.0 - _Calm * 0.6);

                // gökyüzü yansıması: bakış alçaldıkça artar, dalgacıkla kırılır
                float fres = pow(1.0 - saturate(dot(n, viewDir)), 4.0);
                float up = saturate(reflect(-viewDir, n).y);          // ufka yakın yansıma açık, tepeden gelen koyu mavi
                col = lerp(col, lerp(_Sky.rgb, _Sky.rgb * float3(0.52, 0.76, 0.96), saturate(up * 1.7)), saturate(fres) * lerp(0.62, 0.44, gust));
                // göl: kıyıdaki ağaç, kaya ve bulutlar suda (22 Aralık 2026). Bir kez çekilen küp resim, kıyı küresine göre kaydırılır; dalgacıkla titrer
                float mir = 0.0;
                [branch] if (_Reflect > 0.01)
                {
                    float3 rn = normalize(float3(-rip.x * 0.55, 1.0, -rip.y * 0.55));
                    float3 r = reflect(-viewDir, rn); r.y = max(r.y, 0.03); r = normalize(r);
                    float3 q = i.positionWS - _EnvAt.xyz; float qb = dot(q, r), qc = dot(q, q) - _EnvAt.w * _EnvAt.w;
                    float3 hit = q + r * (-qb + sqrt(max(qb * qb - qc, 0.0)));
                    float3 env = SAMPLE_TEXTURECUBE_LOD(_EnvCube, sampler_EnvCube, hit, 0.0).rgb;
                    mir = saturate(0.08 + 0.92 * pow(1.0 - saturate(dot(rn, viewDir)), 2.0)) * _Reflect;
                    col = lerp(col, env * float3(0.86, 0.95, 0.97), mir);
                }
                float lam = saturate(dot(n, light.direction));
                col *= 0.88 + 0.12 * lam;

                // kıyı köpüğü: kıyı çizgisinde nefes alan dantel + karaya koşan ince çizgiler
                float lace = saturate(lineB * 0.75 + (b0.b - 0.5) * 0.8);
                float wob = (swell - 0.5) * 0.5 + (a0.g - 0.5) * 0.35;
                float reach = 0.50 + 0.15 * sin(t * 0.9 + a0.r * 4.0);
                float edge = smoothstep(reach, reach + 0.12, band + wob * 0.55);
                float foam = edge * lerp(0.42 + 0.58 * lace, 1.0, smoothstep(0.80, 1.0, band));
                float run = frac(shallow * 2.2 - t * 0.13 + wob * 0.35);
                float wl = smoothstep(0.0, 0.03, run) * smoothstep(0.16, 0.03, run) * smoothstep(0.70, 0.95, shallow) * smoothstep(0.42, 0.75, b0.g) * (0.35 + 0.65 * lace) * nearF;
                foam = saturate(lerp(foam, foam * 0.35, _Calm) + wl * lerp(0.6, 0.0, _Calm));
                // açıkta seyrek beyaz tepecikler: yalnız rüzgârlı şeritte, dalganın tepesinde
                float capF = saturate(1.0 - (camDist - 30.0) / 60.0);
                foam = saturate(foam + smoothstep(0.66, 0.88, crest * 0.85 + a0.g * 0.35 - 0.04) * smoothstep(0.5, 0.9, gust) * smoothstep(0.25, 0.75, lace) * (1.0 - smoothstep(0.25, 0.5, shallow)) * capF * 0.75);
                foam = saturate(foam + smoothstep(0.55, 0.95, swimRing * (0.75 + b0.g * 0.5)) * 0.55 + smoothstep(0.62, 0.34, sr + b0.g * 0.10) * _PofiSwim.w * 0.35);
                col = lerp(col, _Foam.rgb * (0.9 + 0.1 * lam), foam * 0.92);

                // güneş yolu: dalgacıkta kırılan pullar; geniş parlama yok
                float3 hv = normalize(light.direction + viewDir);
                float nh = saturate(dot(n, hv));
                float grain = smoothstep(0.52, 0.80, a0.b * 0.55 + b0.b * 0.45);
                float spec = smoothstep(0.30, 0.75, pow(nh, _Gloss)) * _SpecStrength * lerp(0.14, 1.15 * grain, nearF);
                col += spec * light.color * (1.0 - foam);

                // sığda dip ve suyun altındakiler görünür; açık deniz ve harita dışı kapalı
                float a = lerp(1.0, 1.0 - _Clear, smoothstep(0.35, 1.0, shallow));
                a = lerp(a, 1.0, saturate(max(fres * 0.6, mir)));
                a = max(a, foam * 0.95);
                a *= lerp(1.0, smoothstep(1.0, 0.9, band), _Calm * 0.8);   // göl kenarı karaya yumuşak karışır
                col = PofiHaze(min(col, 1.0), i.positionWS);
                return half4(col, saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
