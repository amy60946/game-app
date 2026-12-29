// Pofi Adası'nın denizi (25 Aralık 2026, görsel yenileme): kıyıya yürüyüp kırılan dalgalar, kumda ilerleyip çekilen ince su, gerçek derinliğe göre renk,
// gökyüzünün yansıması, güneş kırpıntısı, dantel köpük. Suyun altındaki zemin kendi soğurmasını ve ışık ağını kendisi çizer (PofiGround); bu yüzey yalnız
// yansımayı, saçılan rengi ve köpüğü üstüne ekler: ekranın kopyası gerekmez, telefonda ucuz. Bilgi PofiDoga.hlsl'den.
Shader "Pofi/Sea"
{
    Properties
    {
        [NoScaleOffset] _Waves ("Dalgacık eğimi", 2D) = "grey" {}
        [NoScaleOffset] _FoamTex ("Köpük danteli", 2D) = "black" {}
        _Half ("Ağın yarı boyu (m)", Float) = 192
        _Near ("Yakındaki sıklık (m)", Float) = 20
        _Far ("Ufuk (m)", Float) = 3800
        _Level ("Su seviyesi", Float) = -0.02
        _Dipsiz ("Altında çizilmiş dip yok: sığ yerde saydamlaşmaz (gece feneri)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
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
                float _Half, _Near, _Far, _Level, _Dipsiz;
            CBUFFER_END
            float4 _PofiSwim;      // yüzen Okti: xyz yer, w güç
            float4 _PofiKazik[6], _PofiIskele, _PofiIskeleB;      // iskelenin kazıkları (x, z, yarıçap, sudan yükseklik); iskele: x, z, çevre, açık; güverte: yarı boy x, z, alt, üst (World/Nature.Pier)
            TEXTURE2D(_Waves); SAMPLER(sampler_Waves);
            TEXTURE2D(_FoamTex); SAMPLER(sampler_FoamTex);
            #define POFI_HALKA
            #include "PofiDoga.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 toSea : TEXCOORD1; float edge : TEXCOORD2; };

            // açık denizin ölü dalgaları: yükseklik ve eğim
            float Swell(float2 p, float t, out float2 g)
            {
                const float2 d1 = float2(0.2425, 0.9701), d2 = float2(-0.3303, 0.9439), d3 = float2(0.7526, 0.6585), d4 = float2(-0.8742, 0.4856);
                float a1 = dot(p, d1) * 0.42 - t * 1.35, a2 = dot(p, d2) * 0.63 - t * 1.75 + 0.6, a3 = dot(p, d3) * 1.05 - t * 2.35, a4 = dot(p, d4) * 1.7 - t * 2.9;
                g = 0.0546 * cos(a1) * d1 + 0.0391 * cos(a2) * d2 + 0.0273 * cos(a3) * d3 + 0.0170 * cos(a4) * d4;
                return 0.13 * sin(a1) + 0.062 * sin(a2) + 0.026 * sin(a3) + 0.010 * sin(a4);
            }
            // kıyıya yürüyen dalga: s kıyıya uzaklık, d derinlik. foam: kırılan tepe ve ardında kalan köpük
            float Breaker(float s, float d, float phase, float vary, out float foam)
            {
                float a = 2.0 * sqrt((max(s, 0.0) + 0.35) / 0.60) / POFI_TT + phase - 0.10, f = frac(a), n = floor(a + 0.5), g = 0.62 + 0.38 * frac(sin(n * 12.98) * 43758.5);
                float par = 0.55 + 0.75 * PofiG(float2(vary + n * 3.7, n * 1.7));
                float run = (1.0 - smoothstep(1.1, 2.6, d)) * smoothstep(0.0, 0.16, d), cut = lerp(5.0, 13.0, 1.0 - smoothstep(0.3, 1.1, d));
                float e = (f < 0.5 ? f : f - 1.0) * cut * (f < 0.5 ? 0.75 : 1.5), top = exp(-e * e);
                float brk = 1.0 - smoothstep(0.55, 0.95, d * (1.6 - par * 0.6));
                foam = brk * smoothstep(0.0, 0.02, d) * (top * 1.15 * g * par + exp(-f * 4.6) * 0.85 * g * step(f, 0.96));
                return run * top * 0.36 * g * par * lerp(0.55, 1.0, smoothstep(0.1, 0.55, d));
            }
            // bir noktadaki su: x yükseklik (seviyeye göre), y kumun üstündeki ince su payı
            float2 Water(float2 hs, float d, float phase, float vary, float swell, out float foam)
            {
                float y = swell * saturate(d / 3.2) + Breaker(hs.y, d, phase, vary, foam), kb = PofiSwash(phase), k = 1.0 - smoothstep(0.0, 0.30, d);
                return float2(lerp(y, max(kb, y * 0.25), k), k);
            }

            Varyings vert(Attributes v)
            {
                Varyings o; float2 u = v.positionOS.xz / _Half, a = abs(u); float3 cam = GetCameraPositionWS();
                float2 a2 = a * a, q = sign(u) * (a * _Near + a2 * a2 * a2 * a * _Far) + cam.xz;                 // yakında sık, ufka doğru seyrek
                float2 hs = PofiLandAt(q); float d = PofiDepth(hs), foam; float2 g;
                float phase = PofiPhase(q), y = Water(hs, d, phase, dot(q, float2(0.11, 0.07)), Swell(q, _Time.y, g), foam).x;
                y *= 1.0 - smoothstep(120.0, 400.0, distance(cam.xz, q));
                o.positionWS = float3(q.x, _PofiSu + _Level + y, q.y); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.toSea = float2(PofiLandAt(q + float2(0.7, 0.0)).y - PofiLandAt(q - float2(0.7, 0.0)).y, PofiLandAt(q + float2(0.0, 0.7)).y - PofiLandAt(q - float2(0.0, 0.7)).y) / 1.4;
                o.edge = max(a.x, a.y);
                return o;
            }

            float GGX(float nh, float r) { float a = r * r, a2 = a * a, d = nh * nh * (a2 - 1.0) + 1.0; return a2 / (3.14159 * d * d); }

            half4 frag(Varyings i) : SV_Target
            {
                if (i.edge > 1.0005) discard;
                float t = _Time.y; float2 p = i.positionWS.xz; float3 eye = GetCameraPositionWS() - i.positionWS; float far = length(eye); float3 V = eye / max(far, 0.001);
                Light light = GetMainLight(); float3 sun = light.color * _PofiSky.z, L = light.direction;
                // dalga: yükseklik ve eğim
                float2 hs = PofiLandSoft(p); float d0 = PofiDepth(hs), phase = PofiPhase(p), vary = dot(p, float2(0.11, 0.07)), k0, k1; float2 sg;
                float sw = Swell(p, t, sg); float2 w0 = Water(hs, d0, phase, vary, sw, k0), w1 = Water(hs + float2(-0.006, 0.08), d0 + 0.005, phase, vary, sw, k1);
                float2 dir = i.toSea / max(length(i.toSea), 0.2); float calm = 1.0 - smoothstep(120.0, 400.0, far);
                float2 eg = ((w1.x - w0.x) / 0.08 * dir + sg * saturate(d0 / 3.2) * (1.0 - w0.y)) * calm;
                float D = max(_Level + w0.x + d0, 0.0);                                                         // o andaki su kalınlığı
                // dalgacıklar: dört boy, dört yön; uzakta söner
                float2 r = (SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 0.31 + t * float2(0.030, 0.052)).xy - 0.5) * 0.9 + (SAMPLE_TEXTURE2D(_Waves, sampler_Waves, PofiDon(p, 2.1) * 0.113 + t * float2(-0.018, 0.021)).yx - 0.5) * 1.15
                         + (SAMPLE_TEXTURE2D(_Waves, sampler_Waves, PofiDon(p, 0.7) * 0.83 + t * float2(0.071, -0.052)).xy - 0.5) * 0.55;
                float2 r2 = (SAMPLE_TEXTURE2D(_Waves, sampler_Waves, PofiDon(p, 1.3) * 0.021 + t * float2(0.006, 0.009)).xy - 0.5) * 1.5 + (SAMPLE_TEXTURE2D(_Waves, sampler_Waves, p * 0.0057 + t * float2(-0.002, 0.003)).xy - 0.5) * 1.3;
                eg += (r * 0.52 * lerp(0.18, 1.0, 1.0 - smoothstep(25.0, 170.0, far)) + r2 * 0.26) * lerp(0.20, 1.0, smoothstep(0.05, 1.6, D));
                // yüzen arkadaşın çevresinde açılan halkalar
                float2 sd = p - _PofiSwim.xz; float sr = length(sd), swim = _PofiSwim.w * smoothstep(2.6, 0.2, sr), ring = sin(sr * 13.0 - t * 7.0) * swim; eg += sd / max(sr, 0.05) * ring * 0.22 + PofiHalka(p);
                eg *= min(1.0, 0.80 / max(length(eg), 0.001));
                // alçak kameradan (giriş koyu) yatık bakışta dalgalar birbirini gizler: eğim yatışır, yansıma çizgi çizgi kırılmaz
                eg *= lerp(1.0, 0.24, (1.0 - smoothstep(0.6, 2.6, _WorldSpaceCameraPos.y)) * smoothstep(0.36, 0.05, V.y) * smoothstep(2.0, 7.0, far));
                // yüksekten bakınca komşu pikseller göğün uzak yerlerini yansıtıp leke yapmasın: eğim yatışır, dalga gölgeyle okunur
                float2 e0 = eg; float du = smoothstep(2.5, 8.0, far) * smoothstep(0.10, 0.42, V.y); eg *= lerp(1.0, 0.38, du); float3 N = normalize(float3(-eg.x, 1.0, -eg.y)); float ndv = dot(N, V), nm = 0.62 * V.y + 0.02, nt = 0.5 * (ndv + nm + sqrt((ndv - nm) * (ndv - nm) + 0.030)); N = normalize(N + V * (nt - ndv)); ndv = max(dot(N, V), 0.02);      // dalganın öte yüzü görünmez: eğim yumuşakça kameraya çekilir (yoksa yansıma ufku iki kez geçip lekenin kenarına parlak çizgi çiziyordu)
                // suyun içi: derinlikle koyulaşan turkuaz, saçılan ışık
                float path = min(d0 / max(V.y * 0.75 + 0.25, 0.08), 60.0); path = max(path, D);
                float3 skyUp = PofiSkyColor(float3(0.0, 1.0, 0.0), 6.0), glow = sun * L.y * 0.20 + skyUp * 0.75;
                float3 inner = lerp(float3(0.0120, 0.2296, 0.2138), float3(0.004, 0.080, 0.150), smoothstep(2.0, 9.0, d0)) * glow * (1.0 - exp(-(path * 0.17 + d0 * 0.10)));
                float3 bed = float3(0.62, 0.56, 0.44) * (sun * L.y / 3.14159 + skyUp) * exp(-float3(0.40, 0.062, 0.040) * (path + d0 * 0.9)) * lerp(1.0, lerp(0.62, 1.0, smoothstep(0.2, 2.4, d0)), _Dipsiz);
                float back = pow(saturate(dot(V, -normalize(L + N * 0.35))), 3.0) * max(w0.x + 0.06, 0.0) * 3.2 * smoothstep(55.0, 9.0, far) * (0.25 + 0.75 * PofiG(p * float2(0.31, 0.23) + t * 0.12));             // dalga tepesinden süzülen güneş
                inner += float3(0.03, 0.42, 0.36) * back * sun * 0.32;
                // yansıma
                float3 R = reflect(-V, N); R.y = sqrt(R.y * R.y + 0.022) - 0.05 + 0.20 * smoothstep(12.0, 140.0, far); float rough = lerp(0.035, 0.20, smoothstep(10.0, 400.0, far));
                float3 sky = PofiSkyColor(normalize(R), min(lerp(1.5, 5.5, smoothstep(8.0, 140.0, far)) + 6.8 * smoothstep(0.01, 0.14, length(eg)), 8.2));     // eğimli yüzde görünmeyen kırışıklar göğü dağıtır: bulutun kenarı suda keskin leke olmaz // dalganın kameradan kaçan yüzünü tepe gizler: düz sudan çok ayna olmaz (kıyıda mavi çizgi yapıyordu)
                float low = 1.0 - smoothstep(0.6, 2.6, _WorldSpaceCameraPos.y); float nb0 = V.y * 0.92, nf = saturate(0.5 * (ndv + nb0 + sqrt((ndv - nb0) * (ndv - nb0) + 0.020))); float F = lerp(0.02 + 0.98 * pow(1.0 - nf, 5.0), 0.02 + 0.98 * pow(1.0 - max(nf, 0.10), 3.8) / 1.9, low) * lerp(1.0, 0.62, smoothstep(60.0, 900.0, far));
                inner *= clamp(1.0 - dot(e0, normalize(L.xz)) * 0.9 * du, 0.62, 1.5);
                float3 H = normalize(V + L); float vh = saturate(dot(V, H));
                float glint = min(GGX(saturate(dot(N, H)), max(rough, 0.055) * 1.25 + 0.02) * 0.25 / max(ndv, 0.12) * (0.02 + 0.98 * pow(1.0 - vh, 5.0)), 22.0) * saturate(dot(N, L));
                // köpük: dantel doku eşikle açılır; kıyı çizgisinde ince kenar, kırılan tepede yoğun
                float2 fu = p * 0.27 + eg * 0.05; float ak = t * 0.05;
                float2 f1 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, fu + float2(ak * 0.25, ak)).rg, f2 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, PofiDon(p, 1.9) * 0.115 + float2(-ak * 0.2, ak * 0.35)).rg, f3 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, PofiDon(p, 0.8) * 0.93).rg;
                float rim = (1.0 - smoothstep(0.0, 0.05, D)) * smoothstep(0.0, 0.005, D) * 1.05, thin = (1.0 - smoothstep(0.02, 0.40, D)) * (0.52 + 0.30 * PofiG(p * 0.8 + t * 0.1)) * w0.y;
                float ka = saturate(max(max(k0, rim), max(thin, smoothstep(0.55, 0.95, ring) * 0.5 + smoothstep(0.62, 0.34, sr) * _PofiSwim.w * 0.6)));
                // iskele: kazığın suya girdiği yerde köpük halkası, suyun yüzünde kazıkların ve güvertenin koyu yansıması (yoksa iskele havada duruyor gibi görünür)
                [branch] if (_PofiIskele.w > 0.5 && dot(p - _PofiIskele.xy, p - _PofiIskele.xy) < _PofiIskele.z * _PofiIskele.z)
                {
                    float vh2 = max(length(V.xz), 0.05), slope = max(V.y / vh2, 0.02), dark = 0.0, touch = 0.0; float2 go = -V.xz / vh2, pe = p + eg * 0.55;
                    for (int k = 0; k < 6; k++)
                    {
                        float4 g = _PofiKazik[k]; float2 q = g.xy - pe; float ahead = dot(q, go), side = abs(q.x * go.y - q.y * go.x), up = ahead * slope;
                        dark = max(dark, smoothstep(g.z * 1.25, g.z * 0.70, side) * step(-g.z, ahead) * smoothstep(g.w, g.w * 0.75, up));
                        float gap = length(p - g.xy) - g.z; touch = max(touch, smoothstep(0.42 + 0.16 * sin(t * 1.3 + k * 1.7), 0.0, gap));
                    }
                    float2 u0 = abs(pe + go * (_PofiIskeleB.z / slope) - _PofiIskele.xy) - _PofiIskeleB.xy, u1 = abs(pe + go * (_PofiIskeleB.w / slope) - _PofiIskele.xy) - _PofiIskeleB.xy;
                    dark = max(dark, smoothstep(0.10, -0.10, min(max(u0.x, u0.y), max(u1.x, u1.y))));
                    sky = lerp(sky, float3(0.055, 0.042, 0.032) * (skyUp * 2.0 + sun * 0.12), dark * 0.88); glint *= 1.0 - dark; inner *= 1.0 - 0.42 * max(dark * 0.7, touch);
                    ka = max(ka, touch * 0.80);
                }
                float lace = saturate(max(f1.r, f2.r * 0.9) * 0.74 + f1.g * 0.10 + f3.r * 0.16 + f3.g * 0.08), ko = smoothstep(1.0 - ka, 1.42 - ka * 0.95, lace) * smoothstep(0.0, 0.05, ka) * 0.93;
                float3 foam = (sun * (0.30 + 0.70 * saturate(dot(normalize(N + float3(eg.x, 0.0, eg.y) * 0.6), L))) * 0.27 + skyUp * 0.62) * float3(0.95, 0.97, 0.97) * (0.66 + 0.46 * lace);
                // deniz fenerinin ışık gölü: ışık suya girer, dalgaların topladığı ağ kıpırdar, suyun içi turkuaza açılır, yüzünde parıltı oynar
                [branch] if (_PofiFener.w > 0.001)
                {
                    float3 fl; float fs = PofiFenerPay(i.positionWS, fl); float2 fq = p + eg * 0.5;
                    float na = SAMPLE_TEXTURE2D(_PofiCaustic, sampler_PofiCaustic, fq * 0.17 + t * float2(0.020, 0.014)).r, nb = SAMPLE_TEXTURE2D(_PofiCaustic, sampler_PofiCaustic, fq * 0.21 - t * float2(0.017, 0.023) + 0.4).g, ag = min(na, nb) * 2.6 + na * nb * 1.2;
                    float3 fc = _PofiFenerC.rgb * fs; inner += fc * float3(0.030, 0.112, 0.150) * (0.30 + 0.85 * ag);
                    inner += fc * min(GGX(saturate(dot(N, normalize(V + fl))), 0.16) * 0.25, 5.0) * 0.045; foam += fc * 0.30 * (0.66 + 0.46 * lace);
                }
                // yüzeyin üstüne ekleme: dip görünürken saydam, derinde ve harita dışında dibi de kendisi çizer
                // kabaran dalganın içi su doludur: alçaktan bakınca tepenin içinden arkadaki dip görünmez
                // harita ağının bittiği yerde dip yoktur: son birkaç metrede dibi deniz kendisi çizer (yoksa kenar düz çizgi, arkası gök)
                float2 ue = abs((p - _PofiLandRect.xy) * _PofiLandRect.zw - 0.5); float edge = smoothstep(0.468, 0.496, max(ue.x, ue.y)) * step(0.0000001, _PofiLandRect.w);
                float own = max(max(smoothstep(1.1, 2.6, d0), edge), max(smoothstep(0.10, 0.55, d0 + w0.x) * (1.0 - smoothstep(0.15, 0.50, V.y)), _Dipsiz)), a = lerp(F, 1.0, own); float3 col = lerp(inner + bed * own, sky, F) + sun * glint;
                col = lerp(col, foam, ko); a = lerp(a, 1.0, ko); float seen = smoothstep(0.0, 0.012, D);
                float3 hd = normalize(float3(-V.x, 0.012, -V.z)); float fog = 1.0 - exp(-far / 5200.0 * (1.0 + far / 5200.0 * 0.6)); col = lerp(col, PofiSkyColor(hd, 5.0), fog); 
                col = lerp(col, PofiSkyColor(hd, 2.0), smoothstep(1800.0, 3300.0, far));
                return half4(PofiTon(min(col, 24.0)) * seen, a * seen);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
