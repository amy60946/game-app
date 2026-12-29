// Pofi Toon (URP): boyalı/maket görünüm + "vinyl oyuncak" yüzeyi. Görsel stil çalışması (15 Ekim 2026).
// - Işık: iki yumuşak ton geçişi (aydınlık / gölge), gölge tarafı hafif serin-mor, alt yüzler biraz koyu (ortam ışığından).
// - Vinyl: pürüzsüzlüğe (_Smoothness) göre küçük, yumuşak kenarlı parlama + kenarda ince gökyüzü ışığı.
// - Dış çizgi: ters kabuk (SRPDefaultUnlit geçişi), ekranda sabit piksel kalınlığı, uzakta söner; rengi dokunun koyusu.
// RealAssets'teki URP Lit malzemesiyle aynı özellik adlarını kullanır (_BaseMap, _BaseColor, _BumpMap, _Smoothness):
// Look.Set ile shader değiştirilince doku/renk korunur.
Shader "Pofi/Toon"
{
    Properties
    {
        _BaseMap ("Doku", 2D) = "white" {}
        _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _BumpMap ("Normal", 2D) = "bump" {}
        _Smoothness ("Pürüzsüzlük (vinyl parlaması)", Range(0, 1)) = 0.2
        _Metallic ("(kullanılmaz)", Range(0, 1)) = 0
        _OutlineWidth ("Dış çizgi (px, 720p)", Float) = 1.4
        _Rim ("Kenar ışığı", Float) = 1
        _BumpScale ("Normal gücü", Float) = 0.5
        _Fade ("Soldurma (kamera önü)", Float) = 1
        _Foliage ("Yaprak (mevsim tonu)", Float) = 0
        _Env ("Ada süsü/yapısı (kışın karlanır)", Float) = 0
        _Pale ("Solgunluk (Mercan Koyu: 1 = rengi kaçmış)", Float) = 0
        _Bark ("Ağaç kabuğu (1 gövde, 2 kök)", Float) = 0
        _Skin ("Canlı deri (UV2.x parlaklık: 1 göz)", Float) = 0
        _Tuy ("Tüylü arkadaş (renk dokusunun saydamlığı parlaklık: 1 göz)", Float) = 0
        _Frond ("Palmiye (UV2.x kuytuluk, 1 üstü yaprak; UV2.y salınma)", Float) = 0
        _Swim ("Yüzme (UV2.x gövdede yer, 1 kuyruk; UV2.y yüzgeç): dalganın boyu, 0 yana 1 aşağı-yukarı, çırpma, hız", Vector) = (0, 0, 0, 0)
        _Esya ("Giyilen (0 yok; PofiMalzeme türü + 1, ItemSurface)", Float) = 0
        _EsyaOlcek ("Giyilen: dokunun bir birimi kaç metre", Float) = 1
        _Yapi ("Yapı (UV2: tahtanın eni + 16·ton, boyu + 64·malzeme; PofiMalzeme)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Çizilen yüz", Float) = 2
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
        float4 _BumpMap_ST;
        half _Smoothness;
        half _Metallic;
        float _OutlineWidth;
        half _Rim;
        half _BumpScale;
        half _Fade;
        half _Foliage;
        half _Env;
        half _Pale;
        half _Bark;
        half _Skin;
        half _Tuy;
        half _Frond;
        float4 _Swim;
        half _Esya;
        float _EsyaOlcek;
        half _Yapi;
        half _Cull;
    CBUFFER_END

    // palmiye rüzgârı: dal ucuna doğru artan salınma; ışık ve gölge geçişi aynı işlevi kullanır
    float3 PofiPalm(float3 ws, float sway)
    {
        float g = 0.6 + 0.4 * sin(_Time.y * 0.37 + ws.x * 0.05);
        float3 k = float3(sin(_Time.y * 1.15 + ws.x * 0.22 + ws.z * 0.17) * 0.60 + sin(_Time.y * 2.9 + ws.x * 0.9 + ws.y * 0.7) * 0.18,
                          sin(_Time.y * 1.7 + ws.z * 0.33 + ws.x * 0.21) * 0.32 + sin(_Time.y * 4.3 + ws.x * 1.7 + ws.z * 1.3) * 0.07,
                          cos(_Time.y * 1.05 + ws.x * 0.13 + ws.z * 0.27) * 0.42);
        return ws + k * (sway * g);
    }
    // yüzen canlı: dalga baştan kuyruğa ilerler, yüzgeç ya da kanat çırpar (nesne uzayı: y yukarı, baş −z)
    float3 PofiSwim(float3 p, float2 k)
    {
        float t = _Time.y * _Swim.w + UNITY_MATRIX_M._m03 * 0.4 + UNITY_MATRIX_M._m23 * 0.3, s = _Swim.x * k.x * sin(t - k.x * 2.4);
        return p + float3(s * (1.0 - _Swim.y), s * _Swim.y + _Swim.z * k.y * sin(t + 0.5), 0.0);
    }
    // mevsim (H6, World/SeasonLook): 0..1, Shader.SetGlobalFloat; gerçek takvimden
    half _PofiAutumn;
    half _PofiSnow;
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            // malzemeler çalışma anında kurulduğu için shader_feature değil (değişken atılmasın)
            #pragma multi_compile_local _ _NORMALMAP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #include "PofiDoga.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float2 fog : TEXCOORD4;      // y: UV2.x (göz ve ağız parlaklığı)
                float2 yapi : TEXCOORD5;
            };

            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);      // ortak gürültü (World/NoiseMap): r 8, g 28, b 80 göz / karo

            #include "PofiBark.hlsl"
            #include "PofiMalzeme.hlsl"
            TEXTURE2D(_PofiOt); SAMPLER(sampler_PofiOt);
            // foot: kökün ağacı (x, z) ve z = 1 ise kök; damar gövdede yukarı, kökte kökün boyunca akar (kok: enine, boyuna metre; TreeRoots). dn: kabuğun eğimi
            half3 Bark(half3 albedo, float3 ws, float3 n, float rootH, float nearK, half wood, float3 foot, float2 kok, out float3 dn)
            {
                float3 q = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, (ws.xz * 0.7 + ws.y * float2(0.35, 0.52)) / 8.0).rgb;      // r iri ton, g yosun öbeği, b ince tane
                float px = distance(_WorldSpaceCameraPos.xyz, ws) * 0.0014; float3 c; float4 r;
                [branch] if (foot.z > 0.5)
                {
                    float2 o = ws.xz - foot.xy; float d = length(o) + 1e-3; float2 a = o / d;
                    BarkFace(kok, q.g, px, c, r); dn = float3(-a.y * r.x + a.x * r.y, r.x * 0.5, a.x * r.x + a.y * r.y);
                }
                else
                {
                    float3 k = abs(n), ca, cb; float4 sa, sb; k = k * k * k; k /= k.x + k.y + k.z + 1e-4;
                    BarkFace(ws.zy, q.g, px, ca, sa); BarkFace(ws.xy + 31.0, q.g, px, cb, sb); r = sa * k.x + sb * k.z + float4(0.0, 0.0, 0.5, 0.0) * k.y;
                    c = ca * k.x + cb * k.z + albedo * 0.6 * k.y; dn = float3(sb.x * k.z, r.y, sa.x * k.x);
                }
                c *= lerp(half3(1.0, 1.0, 1.0), albedo / (dot(albedo, half3(0.333, 0.333, 0.333)) + 0.01), 0.45) * 1.95 * lerp(0.82, 1.16, q.r);
                float moss = BarkMoss(q.g, q.b, r.z, 0.14 * saturate(n.y) + 0.12 * saturate(-n.x), smoothstep(2.2, 0.1, rootH)) * smoothstep(0.10, 0.42, q.b + r.z * 0.25);
                c = lerp(c, lerp(half3(0.040, 0.060, 0.014), half3(0.19, 0.215, 0.062), saturate(q.b * 1.1 + r.z * 0.45 - 0.35)), moss * 0.85);
                c *= lerp(0.62, 1.0, smoothstep(-0.05, 0.55, rootH));                    // dip gölgesi: gövde toprağa oturur
                dn *= nearK * wood * (1.0 - moss * 0.35);
                return lerp(albedo, c, wood * saturate(nearK * 1.3 + 0.35));
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(_Swim.w > 0.0 ? PofiSwim(v.positionOS.xyz, v.uv2) : v.positionOS.xyz);
                if (_Frond > 0.5) o.positionWS = PofiPalm(o.positionWS, v.uv2.y);
                // ağaç ve çalı tacı rüzgârda ağır ağır salınır (22 Aralık 2026): kök sabit, yükseldikçe artar; ağaç başına ayrı evre
                if (_Foliage * _Env > 0.001)
                {
                    float3 root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                    float up = max(0.0, o.positionWS.y - root.y - 0.4);
                    float ph = root.x * 0.37 + root.z * 0.53;
                    float sw = sin(_Time.y * 1.1 + ph) + 0.35 * sin(_Time.y * 2.7 + ph * 2.0 + o.positionWS.x * 0.8);
                    o.positionWS.xz += float2(0.8, 0.5) * sw * min(0.16, up * 0.022);
                }
                o.positionCS = TransformWorldToHClip(o.positionWS);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.normalWS = n.normalWS;
                o.tangentWS = float4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = float2(ComputeFogFactor(o.positionCS.z), v.uv2.x);
                o.yapi = v.uv2;
                return o;
            }

            float4 _PofiRootFade[16];      // World/CameraClear: x, z, görünürlük, dolu mu

            half4 frag(Varyings i) : SV_Target
            {
                // kamerayla pet arasına giren süs (World/CameraClear): ekran uzayı titreşimli soldurma, saydam geçiş gerekmez
                float vis = _Fade;
                if (_Bark > 1.5)      // kök: ağacıyla birlikte solar
                    for (int q = 0; q < 16; q++)
                    {
                        float2 rd = i.uv - _PofiRootFade[q].xy;
                        if (_PofiRootFade[q].w > 0.5 && dot(rd, rd) < 0.04) vis = min(vis, _PofiRootFade[q].z);
                    }
                if (vis < 0.999)
                {
                    float dz = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                    clip(vis - dz - 0.001);
                }
                half4 ham = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half3 albedo = ham.rgb * _BaseColor.rgb;
                float3 n = normalize(i.normalWS);
                // sonbahar: yeşil yapraklar ağaç ağaç altın/turuncu/kızıla döner (dörtte biri yeşil kalır)
                if (_PofiAutumn * _Foliage > 0.001)
                {
                    half green = saturate((albedo.g - max(albedo.r, albedo.b)) * 5.0);
                    float cell = frac(sin(dot(floor(i.positionWS.xz / 5.0), float2(12.9898, 78.233))) * 43758.5453);
                    half3 gold = half3(albedo.g * 1.22, albedo.g * 0.78, albedo.b * 0.35);
                    half3 red = half3(albedo.g * 1.3, albedo.g * 0.42, albedo.b * 0.3);
                    half3 autumn = lerp(gold, red, step(0.62, cell));
                    albedo = lerp(albedo, autumn, green * _PofiAutumn * _Foliage * step(0.25, cell));
                }
                // ağaç kabuğu (22 Aralık 2026, kullanıcı: "ağaç kabukları"): boyuna oluklu, sırtları açık, dipte yosunlu; yalnız kahverengi gövde
                float3 barkN = float3(0.0, 0.0, 0.0);
                [branch] if (_Bark > 0.5)
                {
                    half wood = saturate((albedo.r - albedo.g * 1.08) * 14.0);
                    float bd = distance(_WorldSpaceCameraPos.xyz, i.positionWS);
                    float rootH = _Bark > 1.5 ? 0.25 : i.positionWS.y - UNITY_MATRIX_M._m13;
                    albedo = Bark(albedo, i.positionWS, n, rootH, saturate(1.4 - bd / 18.0), wood, float3(i.uv, _Bark - 1.0), i.yapi, barkN);
                    n = normalize(n + barkN);
                }
                // kış: ada süslerinin ve yapıların üste bakan yüzleri karla örtülür (pet ve eşya karlanmaz)
                // (22 Aralık 2026) düz gri levha gibi duruyordu: kenarı dalgalı ve yumuşak, içinden dal/yaprak seçilir, gölgesi mavi, ışıkta ince pırıltı
                half snow = 0.0;
                if (_PofiSnow * _Env > 0.001)
                {
                    float3 sp3 = i.positionWS;
                    float wob = sin(sp3.x * 3.1 + sin(sp3.z * 2.3) * 1.7) * sin(sp3.z * 3.7 + sin(sp3.x * 1.9) * 1.4);
                    half leaf = dot(albedo, half3(0.3, 0.55, 0.15));
                    // az karda (hafif serpinti) yalnız en tepedeki lekeler; çok karda bütün üst yüzler
                    half s0 = lerp(0.94, 0.52, saturate(_PofiSnow * 1.15 - 0.15));
                    snow = saturate(_PofiSnow * 2.0) * _Env * smoothstep(s0, s0 + 0.34, n.y + wob * 0.13 + (leaf - 0.35) * 0.35);
                    albedo = lerp(albedo, half3(0.95, 0.975, 1.0), snow * 0.9);
                }
            #if defined(_NORMALMAP)
                // doku ayrıntısı: pet/eşyada yarım güç (boyalı yüzey sakin), taslaktan pişmiş çevre modellerinde tam (RealAssets)
                half3 nts = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 t = normalize(i.tangentWS.xyz);
                float3 b = cross(n, t) * i.tangentWS.w;
                n = normalize(nts.x * t + nts.y * b + nts.z * n);
            #endif
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float leaf = _Frond * step(1.2, i.fog.y);      // tam 1 = hiç kapanmamış gövde (palmiyenin dibi kararıyordu)
                if (leaf > 0.5 && dot(n, v) < 0.0) n = -n;      // yaprağın iki yüzü de bakana döner

                // yapı: boyalı, pişmiş renk uzaktan aynı; yakında üstünde gerçek ahşap damarı, dokuma, sıva (25 Aralık 2026)
                half pur = lerp(0.82, 0.24, _Smoothness), kuytu = lerp(0.75, 1.0, saturate(n.y * 0.5 + 0.7)), arka = 0.0;
                // giyilen: boyası aynı kalır, yakında ipliği, hasırı, cilası görünür (26 Aralık 2026)
                [branch] if (_Esya > 0.5 && _PofiSky.w > 0.5)
                {
                    float2 p = i.uv * _EsyaOlcek * 2.6, ux = ddx(p), uy = ddy(p); Yuzey y = PofiYuzey(_Esya - 1.0, albedo, p, ux, uy, 0.5);
                    albedo = lerp(albedo, y.c, 0.55); n = PofiTilt(n, ddx(i.positionWS), ddy(i.positionWS), ux, uy, y.e * 0.8); pur = y.pur; kuytu *= lerp(1.0, y.gol, 0.6); arka = y.isik * 0.15;
                }
                [branch] if (_Yapi > 0.5)
                {
                    float2 ux = ddx(i.yapi), uy = ddy(i.yapi); half tur = i.yapi.x + i.yapi.y < 0.01 ? M_YOK : floor(i.yapi.y / 64.0), ton = frac(floor(i.yapi.x / 16.0) * 0.618);
                    Yuzey y = PofiYuzey(tur, albedo, float2(i.yapi.x, i.yapi.y - tur * 64.0), ux, uy, ton);
                    albedo = lerp(y.c, albedo, snow); if (tur < 9.5) n = PofiTilt(n, ddx(i.positionWS), ddy(i.positionWS), ux, uy, y.e * (1.0 - snow)); pur = tur > 9.5 ? pur : y.pur; kuytu *= y.gol; arka = y.isik;
                    // avlu çimeni (tapınak terasları): düz yeşil yerine adanın zeminindeki çimen dokusu, aynı ölçüde (PofiGround ile aynı hesap)
                    half ot = tur < 9.5 ? 0.0 : saturate((albedo.g - max(albedo.r, albedo.b)) / max(albedo.g, 0.02) * 5.0) * smoothstep(0.70, 0.92, n.y) * (1.0 - snow);
                    [branch] if (ot > 0.01)
                    {
                        float2 p = i.positionWS.xz; half3 t = SAMPLE_TEXTURE2D(_PofiOt, sampler_PofiOt, p / 1.5).rgb, t2 = SAMPLE_TEXTURE2D(_PofiOt, sampler_PofiOt, float2(p.x * 0.8 + p.y * 0.6, p.y * 0.8 - p.x * 0.6) / 6.7 + 0.37).rgb;
                        half yer = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p * 0.021).g; albedo = lerp(albedo, lerp(t, t2, 0.38) * lerp(half3(0.88, 0.90, 0.86), half3(1.30, 1.16, 1.02), yer) * lerp(0.8, 1.2, saturate(albedo.g * 3.0)), ot); pur = lerp(pur, 0.9, ot);
                    }
                    half golet = tur < 9.5 ? 0.0 : saturate((albedo.b - albedo.r * 1.8) * 6.0) * smoothstep(0.93, 0.985, n.y);      // avludaki gölet: düz turkuaz boya yerine koyu, parlak, kıpırdayan su
                    [branch] if (golet > 0.01)
                    {
                        float2 p = i.positionWS.xz; half3 a = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p * 0.42 + _Time.y * float2(0.012, 0.017)).rgb, b = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p.yx * 0.61 - _Time.y * float2(0.015, 0.009)).rgb;
                        n = normalize(n + half3(a.r - b.g, 0.0, a.g - b.r) * 0.16 * golet); albedo = lerp(albedo, albedo * half3(0.30, 0.34, 0.30) + half3(0.006, 0.016, 0.012), golet); pur = lerp(pur, 0.07, golet);
                    }
                }

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                [branch] if (_PofiSky.w > 0.5)      // gerçekçi ışık (PofiDoga)
                {
                    if (_Frond > 0.5) return half4(PofiReal(albedo, n, i.positionWS, lerp(0.88, 0.42, leaf), 0.04, leaf * 0.9, i.fog.y - leaf * 0.999, light.color, light.direction, light.shadowAttenuation), 1);
                    if (_Skin + _Tuy > 0.5) return half4(PofiDeriIc(albedo * (_Tuy > 0.5 ? lerp(0.42, 1.0, smoothstep(0.015, 0.08, ham.a)) : 1.0), n, i.positionWS, _Tuy > 0.5 ? smoothstep(0.08, 1.0, ham.a) : saturate(i.fog.y), lerp(0.70, 1.0, saturate(n.y * 0.5 + 0.7)), light.color, light.direction, light.shadowAttenuation, _Tuy > 0.5 ? 0.0 : smoothstep(0.40, 0.55, i.fog.y) * (1.0 - smoothstep(0.65, 0.80, i.fog.y))), 1);
                    half3 r = PofiReal(lerp(albedo, PofiGreen(albedo) * 1.20, _Foliage), n, i.positionWS, pur, 0.04, max(_Foliage * 0.8, arka), kuytu, light.color, light.direction, light.shadowAttenuation);
                    return half4(lerp(r, dot(r, half3(0.3, 0.55, 0.15)) * half3(0.80, 0.86, 0.90) + 0.06, _Pale), 1);
                }
                float ndl = dot(n, light.direction);
                float shadow = light.shadowAttenuation;
                // iki ton: geniş yumuşak geçiş + aydınlık tarafta ikinci hafif kademe (boyalı his)
                float lit = smoothstep(-0.05, 0.18, ndl) * shadow;
                float lit2 = smoothstep(0.45, 0.75, ndl) * shadow;

                // ortam: gökyüzü/ufuk/zemin (SH); alt yüzler biraz koyu → nesne zemine oturur
                half3 amb = SampleSH(n) * lerp(0.72, 1.0, saturate(n.y * 0.5 + 0.5));
                half3 shadowTint = half3(0.36, 0.40, 0.62);             // gölge hafif serin-mor (soluk gri değil)
                half3 shadowCol = albedo * (amb * 0.82 + shadowTint * 0.16);
                half3 litCol = albedo * (amb * 0.38 + light.color * (0.78 + 0.10 * lit2));
                // yaprak ışığı geçirir: güneşe karşı bakınca gölgedeki taç kenarı sıcak yeşile döner
                shadowCol += albedo * half3(0.34, 0.36, 0.10) * (_Foliage * _Env) * pow(saturate(dot(-v, light.direction)), 2.0) * shadow;
                half3 col = lerp(shadowCol, litCol, lit);
                float cells = length(fwidth(i.positionWS)) * 16.0;      // piksel başına parıltı hücresi: uzakta titremesin diye söner
                if (snow > 0.001)
                {
                    col += snow * half3(0.05, 0.11, 0.22) * (1.0 - lit);
                    float3 cellP = floor(i.positionWS * 16.0);
                    float glint = frac(sin(dot(cellP, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                    col += snow * lit * step(0.988, glint) * 0.35 * saturate(1.6 - cells * 2.4);
                }

                // vinyl parlaması: küçük, yumuşak kenarlı; pürüzsüzlük arttıkça belirginleşir
                float3 h = normalize(light.direction + v);
                float sp = pow(saturate(dot(n, h)), 24.0 + _Smoothness * 160.0);
                sp = smoothstep(0.30, 0.62, sp) * _Smoothness * 0.55 * lit;
                col += light.color * sp;

                // kenar ışığı: ince, gökyüzü renginde (yalnız silüete yakın)
                float fres = pow(1.0 - saturate(dot(n, v)), 3.0);
                col += half3(0.55, 0.75, 1.0) * smoothstep(0.45, 0.85, fres) * 0.14 * _Rim * (0.35 + 0.65 * lit);

                col = lerp(col, dot(col, half3(0.3, 0.55, 0.15)) * half3(0.80, 0.86, 0.90) + 0.06, _Pale);
                col = PofiHaze(col, i.positionWS);
                col = MixFog(col, i.fog.x);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            // dış çizgi: ters kabuk; normal yönünde ekranda sabit piksel kadar şişir
            Name "ToonOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 pws = TransformObjectToWorld(v.positionOS.xyz);
                float3 nws = normalize(TransformObjectToWorldNormal(v.normalOS));
                float4 cs = TransformWorldToHClip(pws);
                float2 ncs = mul((float3x3)UNITY_MATRIX_VP, nws).xy;
                float dist = length(_WorldSpaceCameraPos.xyz - pws);
                float fade = saturate((40.0 - dist) / 18.0);           // uzaktaki küçük süslerde çizgi söner
                float px = _OutlineWidth * fade * (_ScreenParams.y / 720.0);
                float2 dir = ncs / max(length(ncs), 1e-5);
                cs.xy += dir * px * 2.0 / _ScreenParams.xy * cs.w;
                o.positionCS = cs;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                // çizgi rengi: dokunun koyu, biraz doygun hali (siyah değil → yumuşak, çocuk dostu)
                half lum = dot(albedo, half3(0.3, 0.59, 0.11));
                half3 sat = saturate(lerp(lum.xxx, albedo, 1.35));
                half3 col = sat * half3(0.30, 0.24, 0.26) + half3(0.04, 0.03, 0.05);
                col = lerp(col, dot(col, half3(0.3, 0.55, 0.15)) * half3(0.80, 0.86, 0.90) + 0.06, _Pale);
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 pws = TransformObjectToWorld(_Swim.w > 0.0 ? PofiSwim(v.positionOS.xyz, v.uv2) : v.positionOS.xyz);
                if (_Frond > 0.5) pws = PofiPalm(pws, v.uv2.y);
                float3 nws = TransformObjectToWorldNormal(v.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 ld = normalize(_LightPosition - pws);
            #else
                float3 ld = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(pws, nws, ld));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs;
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); return o; }
            half frag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0.0); }
            ENDHLSL
        }
    }
    FallBack Off
}
