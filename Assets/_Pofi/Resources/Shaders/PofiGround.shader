// Pofi Adası zemini (URP): boyanmış doku (_BaseMap; alfa = kum ağırlığı) + kumda rüzgâr çizgileri ve ıslak kum,
// çimende ince ton dalgası. Ana ışık + gölge + ortam ışığı. Işık dengeli (parlama yok).
Shader "Pofi/Ground"
{
    Properties
    {
        _BaseMap ("Doku", 2D) = "white" {}
        _RippleStrength ("Kum çizgisi gücü", Float) = 0.35
        _WetLevel ("Islak kum yüksekliği", Float) = 0.28
        _RockStrata ("Dik yüzde kaya tabakası (v6)", Float) = 0
        _MaskMap ("Maske (r: kanyon kaldırımı)", 2D) = "black" {}
        _Cobble ("Kaldırım taşı gücü", Float) = 0
        _DetailMap ("Ayrıntı maskesi (r: yola yakınlık 3 m, g: ağaç gölgesi, b: göl kıyısı 2,5 m)", 2D) = "black" {}
        _Detail ("Patika ve orman tabanı ayrıntısı", Float) = 0
        _Kova ("Kazılan kum: boyanın nemi kumda görünür, dalga içeri vurmaz (Kumsal Ustası)", Float) = 0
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
            #pragma multi_compile_fragment _ _POFI_OZEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _RippleStrength, _WetLevel, _RockStrata, _Cobble, _Detail, _Kova;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
            TEXTURE2D(_PofiOt); SAMPLER(sampler_PofiOt);          // gerçek çimen, üstten (art/gercekci/model/cimen.py)
            TEXTURE2D(_PofiOtN); SAMPLER(sampler_PofiOtN);
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);      // ortak gürültü (World/NoiseMap)
            #include "PofiRock.hlsl"
            #define POFI_KUM
            #define POFI_TAS
            #include "PofiDoga.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            float hash12(float2 p) { float3 p3 = frac(p.xyx * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
            float vnoise(float2 x)
            {
                float2 i = floor(x), f = x - i, u = f * f * (3.0 - 2.0 * f);
                float a = hash12(i), b = hash12(i + float2(1, 0)), c = hash12(i + float2(0, 1)), d = hash12(i + float2(1, 1));
                return a + (b - a) * u.x + (c - a) * u.y + (a - b - c + d) * u.x * u.y;
            }
            float3 Lin(float3 c) { return c * c * (c * 0.305306011 + 0.682171111) + 0.012522878; }   // sRGB → doğrusal (yaklaşık)

            float2 hash22(float2 p) { float3 p3 = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.xx + p3.yz) * p3.zy); }

            // kanyon kaldırımı: dünya koordinatlı Voronoi taşları (~0,15 m), aralarda kahve toprak; uzakta söner (titreme olmasın)
            float3 Cobbles(float2 p, out float edge)
            {
                float2 g = p / 0.13; float2 c = floor(g), f = g - c;
                float d1 = 8.0, d2 = 8.0; float2 id = 0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 o = float2(x, y); float2 r = o + hash22(c + o) * 0.85 - f;
                    float d = dot(r, r);
                    if (d < d1) { d2 = d1; d1 = d; id = c + o; } else if (d < d2) d2 = d;
                }
                edge = smoothstep(0.16, 0.04, sqrt(d2) - sqrt(d1));
                float h = hash12(id);
                // taslaktaki kaldırım: orta-koyu gri taşlar (açık bej değil), arada koyu toprak derzi
                float3 stone = lerp(Lin(float3(0.36, 0.37, 0.40)), Lin(float3(0.60, 0.60, 0.61)), h * h);
                stone = lerp(stone, Lin(float3(0.52, 0.46, 0.40)), step(0.8, hash12(id + 5.0)) * 0.5);
                float3 dirt = Lin(float3(0.27, 0.22, 0.17));
                return lerp(stone, dirt, edge);
            }

            // seyrek taş/yaprak serpintisi: parça kendi gözünün içinde kalır (piksel başına tek göz okunur, telefonda ucuz).
            // xy: merkeze göre konum, z: parçanın rastgele sayısı, w: örtme
            float4 Scatter(float2 p, float cell, float keep, float r0, float r1)
            {
                p = float2(p.x * 0.87 - p.y * 0.49, p.x * 0.49 + p.y * 0.87);            // ızgara eksene paralel durmasın
                float2 g = p / cell; g.x += 0.37 * floor(g.y); float2 c = floor(g), f = g - c;
                float h = hash12(c + 7.7), rad = lerp(r0, r1, hash12(c + 1.3)), a = h * 41.0, cs = cos(a), sn = sin(a);
                float2 q = f - (rad + (1.0 - 2.0 * rad) * hash22(c));
                q = float2(q.x * cs + q.y * sn, (q.y * cs - q.x * sn) * (1.25 + 0.6 * hash12(c + 3.1)));
                return float4(q / rad, hash12(c + 5.9), smoothstep(rad, rad * 0.72, length(q)) * step(h, keep));
            }

            // (22 Aralık 2026, kullanıcı: "patika yol") yolun kenarı düz şerit değil: çimen girinti çıkıntıyla taşar; yolda gömülü taş, tekerlek izi
            // gibi basılmış orta, kenarda koyu toprak; ağaç altında yaprak döküntülü koyu orman tabanı; göl kıyısında ıslak çamur
            float3 Detailed(float3 albedo, float3 dm, float big, float3 nz, float2 uv, float2 p, float camd, float steep, float sand, inout float3 n)
            {
                float keep = _Detail * (1.0 - steep) * (1.0 - sand);
                float nearK = saturate(1.5 - camd / 13.0), midK = saturate(1.6 - camd / 34.0);
                float n1 = nz.r, n2 = nz.g, n3 = nz.b;
                // çimen: iri ton dalgası + orta ölçekte tutam gölgesi (düz yeşil halı durmasın)
                float3 g = albedo * lerp(float3(0.86, 0.94, 0.80), float3(1.16, 1.06, 0.92), big);
                g *= 1.0 + ((n2 - 0.5) * 0.26 + (n3 - 0.5) * 0.20 * midK);
                // orman tabanı
                float shade = smoothstep(0.35, 0.85, dm.g + (n1 - 0.5) * 0.5);
                float3 humus = lerp(Lin(float3(0.23, 0.27, 0.13)), Lin(float3(0.36, 0.31, 0.18)), n2) * (0.82 + 0.36 * n3);
                g = lerp(g, humus, shade * 0.62);
                [branch] if (nearK > 0.01 && shade > 0.02)
                {
                    float pile = smoothstep(0.35, 0.75, SAMPLE_TEXTURE2D_LOD(_PofiNoise, sampler_PofiNoise, p / 5.0 + 0.3, 0.0).r);                 // döküntü yer yer birikir
                    float4 lf = Scatter(p, 0.17, 0.12 + 0.45 * pile, 0.18, 0.40); float4 l2 = Scatter(p.yx + 3.7, 0.12, 0.10 + 0.40 * pile, 0.18, 0.40); if (l2.w > lf.w) lf = l2;
                    float3 lc = lf.z < 0.4 ? Lin(float3(0.50, 0.35, 0.18)) : lf.z < 0.8 ? Lin(float3(0.36, 0.25, 0.14)) : Lin(float3(0.60, 0.50, 0.24));
                    lc *= 0.8 + 0.4 * smoothstep(0.02, 0.10, abs(lf.x)) ;
                    g = lerp(g, lc, lf.w * shade * nearK * 0.85);
                }
                // yol: uzaklık haritası gürültüyle kırılır
                float dist = (1.0 - dm.r) * 3.0;
                float e = dist + (n1 - 0.5) * 0.62 + (n2 - 0.5) * 0.30 + (n3 - 0.5) * 0.12 * midK;
                float path = smoothstep(0.98, 0.72, e) * step(0.02, dm.r);
                [branch] if (dm.r > 0.02 && camd < 60.0)
                {
                    // pişmiş dokuda yola boyanmış ama artık çimen olması gereken kenar: rengi yolun dışındaki çimenden al
                    const float2 h = float2(1.0 / 1024.0, 1.0 / 901.0) * 3.0;
                    float2 dir = float2(SAMPLE_TEXTURE2D_LOD(_DetailMap, sampler_DetailMap, uv - float2(h.x, 0.0), 0.0).r - SAMPLE_TEXTURE2D_LOD(_DetailMap, sampler_DetailMap, uv + float2(h.x, 0.0), 0.0).r,
                                        SAMPLE_TEXTURE2D_LOD(_DetailMap, sampler_DetailMap, uv - float2(0.0, h.y), 0.0).r - SAMPLE_TEXTURE2D_LOD(_DetailMap, sampler_DetailMap, uv + float2(0.0, h.y), 0.0).r);
                    float dl = length(dir);
                    // iki patikanın arasında "dışarısı" öteki yola düşer: orada adanın orta çimeni kullanılır (yoksa solgun leke, ortasında ince yeşil çizgi kalır)
                    float3 disari = float3(0.160, 0.255, 0.055);
                    if (dl > 1e-4)
                    {
                        float3 outside = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv + dir / dl * max(0.0, 3.3 - dist) * float2(1.0 / 200.0, 1.0 / 176.0), 1.0).rgb;
                        disari = lerp(disari, outside, saturate((outside.g - outside.r) * 16.0));
                    }
                    float band = smoothstep(2.95, 2.1, dist) * smoothstep(0.35, 0.7, dist);
                    g = lerp(g, disari * (0.9 + 0.25 * n2), band * 0.92 * (1.0 - shade * 0.5));
                }
                float3 soil = albedo * lerp(0.80, 1.10, n2) * lerp(float3(0.96, 0.92, 0.86), float3(1.04, 1.03, 1.0), n1);
                float worn = smoothstep(0.12, 0.30, abs(e - 0.36));                      // iki ayak izi şeridi biraz açık ve düz
                soil *= lerp(1.08, 0.94, worn);
                soil *= lerp(0.62, 1.0, smoothstep(0.98, 0.66, e));                      // kenarda nemli koyu toprak
                [branch] if (nearK > 0.01 && path > 0.02)
                {
                    float4 st = Scatter(p, 0.22, 0.42 + 0.25 * worn, 0.14, 0.44); float4 s2 = Scatter(p.yx + 9.1, 0.13, 0.40, 0.16, 0.42); if (s2.w > st.w) st = s2;
                    float4 gr = Scatter(p + 5.0, 0.07, 0.62, 0.18, 0.40);
                    float3 sc = lerp(Lin(float3(0.55, 0.52, 0.47)), Lin(float3(0.76, 0.72, 0.64)), st.z);
                    float dome = sqrt(saturate(1.0 - dot(st.xy, st.xy)));
                    soil *= 1.0 - 0.35 * nearK * smoothstep(0.0, 0.5, st.w) * (1.0 - st.w);          // taşın dibinde ince gölge
                    soil = lerp(soil, sc * (0.70 + 0.42 * dome), st.w * nearK);
                    soil = lerp(soil, sc * (0.75 + 0.4 * gr.z), gr.w * nearK * 0.55 * (1.0 - st.w));
                    n = normalize(n + float3(st.x, 0.0, st.y) * 0.55 * st.w * nearK * path * keep);
                }
                float3 col = lerp(g, soil, path);
                // göl kıyısı: çimenden çamura
                float mud = smoothstep(0.55, 0.95, dm.b + (n1 - 0.5) * 0.35) * (1.0 - path);
                col = lerp(col, Lin(float3(0.40, 0.33, 0.22)) * (0.8 + 0.4 * n2), mud * 0.8);
                return lerp(albedo, col, keep);
            }

            // karlı tepe (23 Aralık 2026, kullanıcı: "kar detayı, toprak zemindeki detaylar gibi"): rüzgârın yonttuğu uzun dalgalar, ince kırışık,
            // yer yer sert kabuk, tavşan ve kuş izleri. x yükseklik (m), y çukur payı 0..1, z iz
            float3 SnowForm(float2 p, float2 px, float2 py, float nearK)      // px, py: p'nin ekran türevi (dal içinde türev alınmaz)
            {
                float2 w = float2(p.x * 0.88 + p.y * 0.47, p.y * 0.88 - p.x * 0.47);                       // esme yönü boyunca
                float2 wx = float2(px.x * 0.88 + px.y * 0.47, px.y * 0.88 - px.x * 0.47), wy = float2(py.x * 0.88 + py.y * 0.47, py.y * 0.88 - py.x * 0.47);
                float3 a = SAMPLE_TEXTURE2D_GRAD(_PofiNoise, sampler_PofiNoise, float2(w.x, w.y * 2.4) / 26.0, float2(wx.x, wx.y * 2.4) / 26.0, float2(wy.x, wy.y * 2.4) / 26.0).rgb;
                float3 b = SAMPLE_TEXTURE2D_GRAD(_PofiNoise, sampler_PofiNoise, float2(w.x * 1.0 + a.r * 1.5, w.y * 3.4) / 7.5 + 0.37, float2(wx.x, wx.y * 3.4) / 7.5, float2(wy.x, wy.y * 3.4) / 7.5).rgb;
                float crest = 1.0 - abs(a.g * 2.0 - 1.0); crest *= crest;                                 // sırtı keskin, yamacı uzun
                float h = a.r * 0.30 + crest * 0.085 + b.g * 0.030 + (1.0 - abs(b.r * 2.0 - 1.0)) * 0.045 + b.b * 0.007 * nearK;
                float hollow = saturate(1.15 - (a.r * 0.9 + crest * 0.55 + b.r * 0.25));
                // izler: kıvrılan şeritler boyunca sıçrama sıçrama; bir şerit tavşan, öteki kuş
                float2 d = float2(0.80, -0.60), q = float2(dot(p, d), dot(p, float2(-d.y, d.x)));
                float lane = floor(q.y / 4.8), hs = hash12(float2(lane, 3.7));
                q.y -= (lane + 0.5) * 4.8 + sin(q.x * 0.33 + lane * 2.1) * 0.95 + sin(q.x * 0.12 + lane * 5.0) * 0.75;
                float st = hs > 0.45 ? 0.95 : 0.34, c = floor(q.x / st), f = q.x - (c + 0.5) * st, sd = frac(c * 0.5) < 0.25 ? -1.0 : 1.0, tr;
                if (hs > 0.45)      // tavşan: arkada yan yana iki uzun, önde art arda iki küçük
                {
                    float2 e = float2((f - 0.12) / 0.120, (abs(q.y) - 0.100) / 0.050), g = float2((f + 0.15 + sd * sign(q.y) * 0.060) / 0.058, (abs(q.y) - 0.040) / 0.044);
                    tr = max(1.0 - dot(e, e), 1.0 - dot(g, g));
                }
                else                // kuş: üç ince parmak
                {
                    float2 t = float2(f, q.y - sd * 0.075); float ang = abs(t.y) - (t.x + 0.060) * 0.55;
                    tr = (1.0 - smoothstep(0.007, 0.019, min(abs(t.y), abs(ang)))) * step(-0.060, t.x) * step(t.x, 0.080) * 0.8;
                }
                tr = saturate(tr * 1.6) * step(0.15, hs) * nearK * (1.0 - smoothstep(0.00006, 0.00040, max(dot(px, px), dot(py, py)))) * smoothstep(0.28, 0.50, b.g + a.g * 0.4);      // yer yer rüzgâr silmiş
                return float3(h * (1.0 - tr * 0.6) - tr * 0.045, hollow, tr);
            }

            // gerçekçi ışık (25 Aralık 2026): gerçek kum, kıyıda ıslak cilalı bant, deniz dibi ve ışık ağı; güneş + gökyüzü + film eğrisi (PofiDoga)
            float3 Real(float3 albedo, float3 n, float3 ws, float sand, float snowK, float camd, float3 nz, float rockK)
            {
                Light light = GetMainLight(TransformWorldToShadowCoord(ws)); float3 sun = light.color * _PofiSky.z, L = light.direction, V = normalize(GetCameraPositionWS() - ws);
                float2 p = ws.xz; float rough = 0.9, wet = 0.0, under = 0.0, depth = 0.0; float cav = 1.0, sheen = 0.0;
                // çimen kuma bulanık yeşil bir haleyle değil, tutam tutam biter
                float yes = saturate((albedo.g - max(albedo.r, albedo.b)) / max(albedo.g, 0.02) * 9.0); sand = lerp(sand, smoothstep(0.34, 0.54, sand + (nz.g - 0.5) * 0.42 + (nz.b - 0.5) * 0.24), yes);
                float3 c = PofiGreen(albedo) * lerp(1.30, 1.0, sand);
                float egim = n.y;
                // çimen: adanın yeşili nerede ve ne tondaysa orada gerçek çimen yaprakları; toprağa geçişte önce uzun tutamlar kalır
                float ot = saturate((albedo.g - max(albedo.r, albedo.b)) / max(albedo.g, 0.02) * 5.0) * (1.0 - sand) * (1.0 - snowK) * (1.0 - rockK);
                [branch] if (ot > 0.01)
                {
                    float3 t = SAMPLE_TEXTURE2D(_PofiOt, sampler_PofiOt, p / 1.5).rgb, on = SAMPLE_TEXTURE2D(_PofiOtN, sampler_PofiOtN, p / 1.5).rgb;
                    float3 t2 = SAMPLE_TEXTURE2D(_PofiOt, sampler_PofiOt, float2(p.x * 0.8 + p.y * 0.6, p.y * 0.8 - p.x * 0.6) / 6.7 + 0.37).rgb;
                    float w2 = 0.30 + 0.35 * smoothstep(6.0, 26.0, camd); t = lerp(t, t2, w2);
                    float k = smoothstep(0.0, 0.22, ot - 0.55 + (on.z - 0.35) * 1.1); float3 hue = c / max(c.g, 0.02) / float3(0.652, 1.0, 0.128);
                    float3 oc = t * (c.g * 0.80 / 0.115) * lerp(float3(1.0, 1.0, 1.0), hue, 0.42) * lerp(0.86, 1.14, nz.g);
                    c = lerp(c, oc, k); cav = lerp(1.0, lerp(0.50, 1.10, on.z), k * (1.0 - w2)); float2 e = (on.xy * 2.0 - 1.0) * k * (1.0 - w2) * 0.75; n = normalize(n - float3(e.x, 0.0, e.y));
                }
                // tepedeki donmuş toprak ve çimenle kayanın arasında kalan yamaç: pişmiş renk burada bulanık; tane, kesek ve kuru ot kırıntısı üstüne gelir
                float top = max(smoothstep(6.0, 8.0, ws.y), smoothstep(0.95, 0.86, egim)) * (1.0 - sand) * (1.0 - snowK) * (1.0 - rockK) * (1.0 - ot);
                [branch] if (top > 0.02)
                {
                    float2 q = float2(p.x * 0.8 + p.y * 0.6, p.y * 0.8 - p.x * 0.6); float3 t = SAMPLE_TEXTURE2D(_PofiSand, sampler_PofiSand, q / 1.7).rgb, tn = SAMPLE_TEXTURE2D(_PofiSandN, sampler_PofiSandN, q / 1.7).xyz, g = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p / 2.3).rgb;
                    float kes = smoothstep(0.35, 0.68, g.g * 0.6 + g.b * 0.4), l = dot(t, float3(0.3, 0.6, 0.1)) / 0.36; float3 yer = lerp(c, dot(c, float3(0.3, 0.6, 0.1)) * float3(1.12, 1.0, 0.80), 0.45) * lerp(1.0, l, 0.95) * lerp(0.58, 0.98, kes) * lerp(float3(0.90, 0.92, 0.98), float3(1.03, 1.0, 0.92), g.r);
                    float2 e = tn.xy * 2.0 - 1.0; c = lerp(c, yer, top); n = normalize(n - float3(e.x, 0.0, e.y) * 1.1 * top); cav = lerp(cav, lerp(0.72, 1.06, kes), top);
                }
                [branch] if (rockK > 0.01)
                {
                    float3 rn = n; float ra, rr; float3 rc = PofiStone(ws, rn, smoothstep(0.6, 2.4, ws.y), ra, rr); float low = 1.0 - smoothstep(0.25, 1.1, ws.y - _PofiSu + nz.r * 0.5); rc *= lerp(1.0, 0.55, low * step(0.5, _PofiLandRect.w * 1000.0)); rr = lerp(rr, 0.35, low);
                    c = lerp(c, rc, rockK); n = normalize(lerp(n, rn, rockK)); rough = lerp(rough, rr, rockK); cav = lerp(1.0, ra, rockK); sheen = rockK;
                }
                [branch] if (sand > 0.01)
                {
                    float2 slope, hs = _PofiLandRect.w > 0.0 ? PofiLandSoft(p) : float2(1.0, -20.0); float y = _PofiLandRect.w > 0.0 ? ws.y - _PofiSu : 1.0, r;
                    float3 k = PofiSandColor(p, 1.0 - smoothstep(9.0, 30.0, camd), nz.b, slope, r);
                    float swash = lerp(PofiSwash(PofiPhase(p)), -0.03, _Kova * smoothstep(-0.5, -1.8, hs.y)), film = 1.0 - smoothstep(swash, swash + 0.10, y); wet = 1.0 - smoothstep(0.08, 0.20, y + (nz.r - 0.5) * 0.07); under = 1.0 - smoothstep(-0.06, 0.03, y - swash);
                    depth = max(PofiDepth(hs) + swash * under, 0.0) * step(0.0, hs.y + 0.5);
                    k = lerp(k, k * k * float3(0.92, 0.86, 0.80) * 1.02, wet * lerp(0.93, 0.40, smoothstep(0.0, 0.25, depth) * under)); r = lerp(r, lerp(0.52, 0.17, film), wet); slope *= lerp(1.0, lerp(0.42, 0.10, film), wet);
                    k *= lerp(1.0, clamp(dot(albedo, float3(0.3, 0.6, 0.1)) / 0.67, 0.35, 1.08), _Kova);      // eşelenen kum nemli ve koyudur
                    // deniz dibi: açık renk kum, çayır ve resif lekeleri
                    float reef = smoothstep(0.50, 0.62, PofiG(p * 0.052 + 3.0) * 0.62 + PofiG(p * 0.17) * 0.28 + PofiG(p * 0.7) * 0.10) * smoothstep(0.75, 1.5, depth);
                    k = lerp(k, float3(0.70, 0.64, 0.50) * (0.85 + 0.3 * nz.r), smoothstep(0.03, 0.6, depth) * under * 0.75); k = lerp(k, float3(0.075, 0.085, 0.050) * (0.5 + 1.1 * nz.g), reef * 0.90);
                    c = lerp(albedo, k * float3(0.98, 0.91, 0.81), sand); rough = lerp(rough, r, sand); wet *= sand; under *= sand;
                    n = normalize(lerp(n, float3(0.0, 1.0, 0.0), wet * 0.75) + float3(-slope.x, 0.0, -slope.y) * 1.15 * sand);
                }
                float ndl = saturate(dot(n, L)), sh = light.shadowAttenuation; float3 amb = PofiAmbient(n) * cav; sh *= lerp(1.0, cav, 0.35);
                float2 cp = p * 0.022 + _Time.y * float2(0.012, 0.007); sh *= 1.0 - 0.18 * smoothstep(0.50, 0.74, vnoise(cp) * 0.7 + vnoise(cp * 2.3 + 4.0) * 0.3) * (1.0 - under);
                float3 col = c * (sun * ndl * sh / 3.14159 * lerp(1.12, 1.0, under) + amb * lerp(lerp(1.25, 0.66, sand), 1.0, under));
                // ıslak kumda gökyüzü ve güneş; kuru kumda hafif parlaklık
                float ndv = max(dot(n, V), 0.02), F = (0.04 + 0.96 * pow(1.0 - ndv, 5.0)) * lerp(0.0, 1.0, wet) * (1.0 - under);
                float3 H = normalize(V + L); float a2 = rough * rough * rough * rough, nh = saturate(dot(n, H)), dd = nh * nh * (a2 - 1.0) + 1.0;
                col = lerp(col, PofiSkyColor(normalize(reflect(-V, n) + float3(0.0, 0.02, 0.0)), lerp(2.0, 6.0, rough)), F * (1.0 - rough)) + sun * min(a2 / (3.14159 * dd * dd) * 0.05, 4.0) * ndl * sh * (1.0 - under) * (sand + snowK * 0.3 + sheen * 0.5);
                [branch] if (under > 0.01)
                {
                    [branch] if (_PofiPlain < 0.5) col *= 1.0 + under * (PofiCaustics(ws, L) * 0.36 - 0.07) * smoothstep(0.04, 0.45, depth) * exp(-depth * 0.20) * (1.0 - smoothstep(7.0, 38.0, camd)) * lerp(0.35, 1.0, sh);
                    col *= lerp(float3(1.0, 1.0, 1.0), PofiAbsorb(depth, V.y), under);
                }
                return PofiTon(PofiAir(col, ws));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float sand = tex.a;
                float2 p = i.positionWS.xz;
                float3 n = normalize(i.normalWS);

                // kum: rüzgâr çizgileri (normal bükme) — dalgalı, hafif kıvrımlı
                float warp = sin(p.y * 0.35 + sin(p.x * 0.21) * 2.0) * 1.5;
                float ph = (p.x * 0.85 + p.y * 0.45 + warp) * 6.2832 / 0.55;
                float rip = cos(ph);
                n = normalize(n + float3(0.8, 0, 0.42) * rip * _RippleStrength * 0.25 * sand);

                float3 albedo = tex.rgb;
                // dik yüz: üstten pişmiş doku burada sıkışık; yerine dünya koordinatlı tabaka (yar yüzü gerçek derinlik hissi)
                float steep = smoothstep(0.84, 0.60, n.y) * _RockStrata;
                // yamaç: üstten pişen doku eğimde çizgi çizgi uzuyordu. Bulanık rengi alınır, ayrıntısı yüzeye yatık gürültüden gelir
                float slope = smoothstep(0.95, 0.80, n.y) * _RockStrata;
                [branch] if (_PofiSky.w > 0.5)
                {
                    float2 sp = i.positionWS.xz; float3 sg = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, sp / 6.5 + 0.21).rgb;
                    steep = smoothstep(0.80, 0.68, n.y + (sg.r - 0.5) * 0.10 + (sg.b - 0.5) * 0.10) * _RockStrata; albedo = lerp(albedo, SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, 4.0).rgb * (0.74 + 0.30 * sg.g + 0.26 * sg.b), slope);
                }
                else if (slope > 0.001)
                {
                    float2 q = float2(i.positionWS.x * n.z - i.positionWS.z * n.x, i.positionWS.y / max(0.35, sqrt(1.0 - n.y * n.y)));      // yamacın kendi düzlemi (metre)
                    float3 gr = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, q / 6.5 + 0.21).rgb;
                    float3 calm = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, 4.5).rgb * (0.80 + 0.26 * gr.g + 0.16 * gr.b);
                    albedo = lerp(albedo, calm, slope);
                }
                [branch] if (steep > 0.001 && _PofiSky.w < 0.5)
                {
                    // 23 Aralık 2026: tek tek kayalarla aynı taş (PofiRock.hlsl) — eğik, renk renk tabakalar, yarıklar, çıkıntılarda yosun
                    half groove, rmoss; float3 bend;
                    half3 rk = RockFace(i.positionWS, n, 1.0, groove, bend, rmoss);
                    rk = lerp(rk, RockMoss(i.positionWS), rmoss * 0.85 * smoothstep(0.4, 1.6, i.positionWS.y));
                    rk *= lerp(0.62, 1.0, smoothstep(0.0, 1.5, i.positionWS.y));      // deniz kıyısında ıslak
                    albedo = lerp(albedo, rk, steep);
                    // blok eğimi + oyuk gölgesi (normal aşağı/içe bükülür): tabaka altları ve çatlaklar ışık almaz
                    n = normalize(n + bend * 0.80 * steep);
                }
                if (_PofiSky.w > 0.5) steep = max(steep, smoothstep(0.76, 0.64, normalize(i.normalWS).y));      // dik yamaçta üstten serilen desen uzayıp çizgi olmasın: orası kaya
                // kanyon tabanı kaldırım taşı (maske dokusu r), kameraya yakınken
                float4 mk = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);
                float cob = mk.r * _Cobble * (1.0 - steep);
                float camd = distance(GetCameraPositionWS(), i.positionWS);
                // çiçek tarlası (maske g: çan çiçeği, b: turuncu): 45 metreye kadar gerçek çiçekler var (GrassField, Undergrowth), ötesinde seyrek renk olarak
                float farF = (_PofiSky.w > 0.5 ? lerp(0.22, 0.75, smoothstep(26.0, 52.0, camd)) * smoothstep(6.0, 12.0, camd) : smoothstep(7.0, 13.0, camd)) * _Cobble * (1.0 - steep);
                float speck = smoothstep(0.35, 0.75, vnoise(p * 2.3) * 0.6 + vnoise(p * 7.0) * 0.4);
                albedo = lerp(albedo, lerp(Lin(float3(0.36, 0.33, 0.66)), Lin(float3(0.52, 0.46, 0.80)), speck), saturate(mk.g * 1.4) * lerp(0.55, 0.9, speck) * farF);
                albedo = lerp(albedo, Lin(float3(0.90, 0.56, 0.26)), saturate(mk.b * 1.2) * speck * 0.6 * farF);
                float3 dm = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, i.uv).rgb;
                float big = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p / 94.0 + 0.4).r;
                float3 nz = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p / 9.0 + (big - 0.5) * 0.35).rgb;      // iri dalga karoyu kaydırır: yineleme seçilmez
                float dk = smoothstep(90.0, 60.0, camd) * (1.0 - smoothstep(0.02, 0.3, mk.r)) * smoothstep(0.85, 0.6, dot(albedo, float3(0.333, 0.333, 0.333)));
                [branch] if (_Detail > 0.5 && dk > 0.01)
                {
                    float3 dn = n; float3 dc = Detailed(albedo, dm, big, nz, i.uv, p, camd, steep, sand, dn);
                    albedo = lerp(albedo, dc, dk); n = normalize(lerp(n, dn, dk));
                }
                cob *= smoothstep(38.0, 18.0, camd);
                if (cob > 0.001)
                {
                    float edge;
                    float3 cb = Cobbles(p, edge);
                    albedo = lerp(albedo, cb * lerp(0.9, 1.1, tex.g), cob * 0.95);
                    n = normalize(n + float3(0, -0.25, 0) * edge * cob);
                }
                // kar: pişmiş dokunun beyazı; kenarı gürültüyle kırılır (düz geçiş değil, erimiş öbekler)
                float snowK = 0.0, snowH = 0.0, snowN = saturate(1.6 - camd / 22.0);
                float2 px = ddx(p), py = ddy(p);
                [branch] if (i.positionWS.y > 8.0 && min(albedo.r, albedo.b) > 0.06)
                {
                    float3 wide = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, 5.0).rgb;      // 3 m çevrede kar var mı: çıplak gri kaya etkilenmez
                    snowK = smoothstep(0.40, 0.56, min(albedo.r, albedo.b) + (nz.g - 0.5) * 0.34 + (nz.b - 0.5) * 0.14) * (1.0 - sand); if (_PofiSky.w > 0.5) snowK *= smoothstep(0.60, 0.80, normalize(i.normalWS).y + (nz.r - 0.5) * 0.16);      // kar dik yüzde tutunmaz
                    float3 sf = SnowForm(p, px, py, snowN); snowH = sf.x * snowK;
                    float3 powder = 0.80 * lerp(float3(0.90, 0.935, 0.98), float3(0.60, 0.72, 0.90), sf.y * 0.50 + sf.z * 0.75);
                    powder *= lerp(0.955, 1.03, nz.b) * lerp(0.94, 1.02, big);
                    // karın eridiği kenar: donmuş toprak ve ezilmiş kuru ot
                    float3 thaw = lerp(Lin(float3(0.42, 0.36, 0.27)), Lin(float3(0.66, 0.60, 0.42)), nz.g) * lerp(0.75, 1.1, nz.b);
                    float edge = smoothstep(0.07, 0.15, min(albedo.r, albedo.b) + (nz.g - 0.5) * 0.10) * smoothstep(0.22, 0.42, min(wide.r, wide.b)) * (1.0 - steep);
                    albedo = lerp(lerp(albedo, thaw, edge), powder, snowK);
                }
                float3 sx = ddx(i.positionWS), sy = ddy(i.positionWS), s1 = cross(sy, n), s2 = cross(n, sx); float sdet = dot(sx, s1);
                float hx = ddx(snowH), hy = ddy(snowH);
                // uzakta ve yatık bakışta bir piksel birkaç kırışığı birden örter: eğim noktalanmasın diye söner
                float ayak = max(dot(px, px), dot(py, py)), kar = snowK * snowK * (1.0 - smoothstep(0.0002, 0.0040, ayak));
                if (snowK > 0.01) n = normalize(abs(sdet) * n - sign(sdet) * lerp(0.70, 1.10, snowN) * (_PofiSky.w > 0.5 ? kar : 1.0) * (hx * s1 + hy * s2) + n * 1e-9);
                [branch] if (_PofiSky.w > 0.5) return half4(Real(albedo, n, i.positionWS, sand * (1.0 - steep), snowK, camd, nz, steep), 1.0);
                // ıslak kum: suya yakın alçak kum koyulaşır
                float wet = saturate((_WetLevel - i.positionWS.y) / _WetLevel) * sand;
                albedo *= lerp(1.0, 0.72, wet);
                // çimen: ince ton dalgası
                float tint = sin(p.x * 1.7 + sin(p.y * 1.3) * 1.5) * sin(p.y * 2.1 - p.x * 0.6);
                albedo *= 1.0 + tint * 0.05 * (1.0 - sand);

                float4 sc = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(sc);
                float ndl = saturate(dot(n, light.direction));
                // ağır ağır geçen bulut gölgeleri (çim gölgelendiricisi PofiGrass ile aynı desen); yakında yumuşak, abartısız
                float2 cp = p * 0.022 + _Time.y * float2(0.012, 0.007);
                float cloud = smoothstep(0.50, 0.74, vnoise(cp) * 0.7 + vnoise(cp * 2.3 + 4.0) * 0.3);
                float lit = ndl * light.shadowAttenuation * (1.0 - cloud * 0.32);
                float3 diffuse = light.color * lit;
                float3 ambient = SampleSH(n);
                // gölgede renk ölmesin: güneş almayan yer gökyüzünden serin dolgu ışığı alır (parlaklık tavanı değişmez)
                ambient += float3(0.10, 0.135, 0.19) * (1.0 - lit) * saturate(0.45 + 0.55 * n.y);
                ambient += float3(0.02, 0.055, 0.13) * snowK * (1.0 - lit);            // karın gölgesi mavidir
                float3 col = albedo * (ambient + diffuse);
                // kar ve açık kum yanmasın: parlak uç yumuşak basılır
                col = lerp(col, 0.72 + 0.24 * (1.0 - exp(-(col - 0.72) / 0.24)), step(0.72, col));
                // kum taneleri: bakış açısı değiştikçe tek tek göz kırpan incecik parıltı; yalnız yakında, kuru ve güneşli kumda
                float glit = max(sand * (1.0 - wet), snowK * 1.25) * lit * smoothstep(lerp(11.0, 17.0, snowK), 4.0, camd) * (1.0 - steep);
                if (glit > 0.02)
                {
                    float2 g = p * 26.0; float2 gc = floor(g); float2 gr = hash22(gc);
                    float dotm = smoothstep(0.30, 0.08, length(frac(g) - 0.3 - 0.4 * gr));
                    float3 vd = normalize(GetCameraPositionWS() - i.positionWS);
                    float tw = smoothstep(0.86, 1.0, sin(gr.x * 6.2832 + dot(vd, float3(23.0, 17.0, 29.0)) + dot(gc, float2(0.7, 1.3))));
                    col = min(col + light.color * lerp(float3(1.0, 0.95, 0.82), float3(0.86, 0.95, 1.0), snowK) * dotm * tw * step(lerp(0.62, 0.40, snowK), gr.y) * glit * 0.7, lerp(0.97, 1.0, snowK));
                }
                return half4(PofiHaze(col, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
