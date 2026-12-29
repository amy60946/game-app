// Pofi Leaf (URP, 23 Aralık 2026): dal ve yaprak kartlarından örülen ağaç (World/TreeMeshes, Logic/Island/TreeShape).
// - Kart: art/code3d/foliage/yaprak_atlasi.py resmi; saydam kesim kenarı çoklu örneklemeyle yumuşar (AlphaToMask), saydam geçiş yok.
// - Işık: normaller taç merkezinden dışa bakar (kart kart değil, topak topak ışık); içeride koyu, uçta açık; güneşe karşı ışık geçirir.
// - Gövde aynı ağda (köşe rengi a = 1): oluklu, yosunlu kabuk. a = 0,5 taç içi koyu dolgu.
Shader "Pofi/Leaf"
{
    Properties
    {
        _BaseMap ("Kart", 2D) = "white" {}
        [NoScaleOffset] _LeafN ("Yaprak eğimi (rg), yaprak gölgesi (b)", 2D) = "gray" {}
        [NoScaleOffset] _Birk ("Huş kabuğu", 2D) = "white" {}
        [NoScaleOffset] _BirkN ("Huş yüzeyi", 2D) = "gray" {}
        _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _Wood ("Gövde rengi", Color) = (0.33, 0.215, 0.145, 1)
        _Inner ("Taç içi", Color) = (0.42, 0.50, 0.46, 1)
        _Fade ("Soldurma (kamera önü)", Float) = 1
        _Foliage ("Sonbaharda döner", Float) = 0
        _Env ("Kışın karlanır", Float) = 1
        _White ("Karlı ağaç", Float) = 0
        _Birch ("Huş gövdesi", Float) = 0
        _Tone ("Ağaç ağaç ton farkı", Float) = 0.22
        _Cell ("Hücre ağı (kök ve tür köşede)", Float) = 0
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        half4 _BaseColor;
        half4 _Wood;
        half4 _Inner;
        half _Fade;
        half _Foliage;
        half _Env;
        half _White;
        half _Birch;
        half _Tone;
        half _Cell;
    CBUFFER_END
    half _PofiAutumn;
    half _PofiSnow;
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    TEXTURE2D(_LeafN); SAMPLER(sampler_LeafN);
    TEXTURE2D(_Birk); SAMPLER(sampler_Birk);
    TEXTURE2D(_BirkN); SAMPLER(sampler_BirkN);

    // rüzgâr: gövdeyle ağır salınım + dal ucunda küçük titreme; kök sabit
    // kök: tek ağaçta nesnenin kendisi; hücre ağında (World/FarCells) köşenin taşıdığı yer.
    float3 Root(float3 r) { return TransformObjectToWorld(r * _Cell); }
    float3 Wind(float3 ws, half flex, half tone, float3 root)
    {
        float up = max(0.0, ws.y - root.y - 0.4), ph = root.x * 0.37 + root.z * 0.53;
        float sw = sin(_Time.y * 1.1 + ph) + 0.35 * sin(_Time.y * 2.7 + ph * 2.0 + ws.x * 0.8);
        ws.xz += float2(0.8, 0.5) * sw * min(0.16, up * 0.020);
        float f = sin(_Time.y * 2.3 + tone * 17.0 + ph) * 0.65 + sin(_Time.y * 4.9 + tone * 41.0) * 0.35;
        ws += float3(0.010, 0.034, 0.012) * f * flex;
        return ws;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Pass
        {
            Name "LeafForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #include "PofiDoga.hlsl"
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float3 root : TEXCOORD1; float3 kind : TEXCOORD2; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : TEXCOORD3;
                float4 tree : TEXCOORD4;      // x ağaç tohumu, y kökten yükseklik, z sis, w sonbahar hücresi
                half4 kind : TEXCOORD5;       // ton farkı, huş, kar, sonbaharda döner
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = Wind(TransformObjectToWorld(v.positionOS.xyz), v.color.b * (1.0 - step(0.75, v.color.a)), v.color.g, Root(v.root));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv; o.color = v.color;
                float3 foot = Root(v.root); float2 root = foot.xz; float3 kind = v.kind * _Cell; float turns = step(5.0, kind.x); o.kind = half4(_Tone + kind.x - 10.0 * turns, _Birch + kind.y, _White + kind.z, _Foliage + turns);
                float cell = frac(sin(dot(floor(root * 3.0), float2(12.9898, 78.233))) * 43758.5453);
                o.tree = float4(cell, o.positionWS.y - foot.y, ComputeFogFactor(o.positionCS.z), frac(cell * 7.31));
                return o;
            }

            #include "PofiBark.hlsl"

            half4 frag(Varyings i) : SV_Target
            {
                half cov = 1.0;      // kameranın önünde solma: çoklu örneklemenin dört basamağı + ince pürüz (noktalı desen görünmez)
                if (_Fade < 0.999) { cov = saturate(_Fade + (frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.5) * min(0.25, _Fade)); clip(cov - 0.06); }
                half kind = i.color.a, ao = i.color.r, tone = i.color.g;
                half4 tx = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float3 n = normalize(i.normalWS), v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half3 albedo; half alpha = 1.0, leaf = 0.0; float3 dn = float3(0.0, 0.0, 0.0); float near1 = 0.0;
                if (kind > 0.75)      // gövde
                {
                    float3 k = abs(n); k = k * k * k; k /= k.x + k.y + k.z + 1e-4;
                    float3 q = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, (i.positionWS.xz * 0.7 + i.positionWS.y * float2(0.35, 0.52)) / 8.0).rgb;
                    float dist = distance(_WorldSpaceCameraPos.xyz, i.positionWS), px = dist * 0.0014; near1 = saturate(1.5 - dist / 20.0);
                    float2 pa = i.positionWS.zy + i.tree.x * 9.0, pb = i.positionWS.xy + 31.0 + i.tree.x * 9.0; float4 r = float4(0.0, 0.0, 0.5, 0.0);
                    [branch] if (i.kind.y > 0.5)
                    {   // huş: beyaz kabuk, enine çizgiler, soyulan şeritler, budak izleri
                        float3 a = SAMPLE_TEXTURE2D(_BirkN, sampler_BirkN, pa / 1.6).rgb, b = SAMPLE_TEXTURE2D(_BirkN, sampler_BirkN, pb / 1.6).rgb;
                        albedo = (SAMPLE_TEXTURE2D(_Birk, sampler_Birk, pa / 1.6).rgb * k.x + SAMPLE_TEXTURE2D(_Birk, sampler_Birk, pb / 1.6).rgb * k.z + half3(0.6, 0.55, 0.5) * k.y) * lerp(0.80, 1.0, q.r);
                        dn = float3((b.x * 2.0 - 1.0) * k.z, (a.y * 2.0 - 1.0) * k.x + (b.y * 2.0 - 1.0) * k.z, (a.x * 2.0 - 1.0) * k.x); r.z = a.z * k.x + b.z * k.z;
                    }
                    else
                    {
                        float3 ca, cb; float4 sa, sb; BarkFace(pa, q.g, px, ca, sa); BarkFace(pb, q.g, px, cb, sb); r = sa * k.x + sb * k.z;
                        albedo = (ca * k.x + cb * k.z + half3(0.16, 0.12, 0.09) * k.y) * _Wood.rgb * half3(6.4, 9.8, 14.4) * lerp(0.82, 1.18, q.r);
                        dn = float3(sb.x * k.z, r.y, sa.x * k.x);
                    }
                    float moss = BarkMoss(q.g, q.b, r.z, 0.12 * saturate(-n.x) + 0.10 * saturate(n.y), smoothstep(3.0, 0.2, i.tree.y)) * step(i.uv.y, 5.0);
                    moss *= smoothstep(0.10, 0.42, q.b + r.z * 0.25); albedo = lerp(albedo, lerp(half3(0.040, 0.060, 0.014), half3(0.19, 0.215, 0.062), saturate(q.b * 1.1 + r.z * 0.45 - 0.35)), moss * 0.85); dn *= 1.0 - moss * 0.35;
                    if (i.uv.y > 5.0)      // kesik dal ucu: yaş halkaları (TreeShape.Stub)
                    {
                        float2 cut = i.uv - float2(0.0, 10.0); float rad = length(cut), ang = atan2(cut.y, cut.x + 1e-5);
                        albedo = CutWood(rad, ang, q.b, fwidth(rad), albedo) * lerp(0.8, 1.0, ao); dn = float3(0.0, 0.0, 0.0);
                    }
                    albedo *= lerp(0.55, 1.0, smoothstep(-0.05, 0.6, i.tree.y));
                }
                else
                {
                    leaf = 1.0;
                    if (kind > 0.25) { alpha = saturate((tx.a - 0.30) / max(fwidth(tx.a), 0.12) + 0.5); clip(alpha - 0.04); albedo = tx.rgb * _Inner.rgb * _BaseColor.rgb * 1.35; }      // aynı yaprakların gölgedeki hâli
                    else
                    {
                        // kenarından görünen kart çizgi gibi uzamasın: bakışa paralelleşince söner
                        float3 gn = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)) + 1e-9);
                        tx.a *= smoothstep(0.10, 0.34, abs(dot(gn, v)));
                        // kesim eşiği: uzakta küçülen kartlar incelip kaybolmasın (mip kapsaması) → kenar bir piksele yayılır
                        alpha = saturate((tx.a - 0.36) / max(fwidth(tx.a), 0.12) + 0.5);
                        clip(alpha - 0.04);
                        albedo = tx.rgb * _BaseColor.rgb;
                    }
                    // ağaç ağaç ve dal dal ton: kimi mavimsi koyu, kimi sarımsı
                    half3 warm = half3(1.12, 1.12, 0.66), cool = half3(0.74, 0.98, 1.00);
                    half fresh = saturate((albedo.g - max(albedo.r * 0.92, albedo.b)) * 9.0); albedo *= lerp(half3(1, 1, 1), half3(0.90, 1.20, 0.78), fresh);      // canlı, zeytine kaçmayan yeşil; pembe ve beyaz çiçekler aynı kalır
                    albedo *= lerp(half3(1.0, 1.0, 1.0), lerp(cool, warm, i.tree.x), i.kind.x * 1.6) * lerp(1.0, lerp(0.80, 1.20, tone), i.kind.x * 2.6);
                    if (_PofiAutumn * i.kind.w > 0.001)
                    {
                        half green = saturate((albedo.g - max(albedo.r * 0.9, albedo.b)) * 6.0);
                        half3 gold = half3(albedo.g * 1.30, albedo.g * 0.82, albedo.b * 0.35), red = half3(albedo.g * 1.4, albedo.g * 0.44, albedo.b * 0.3);
                        albedo = lerp(albedo, lerp(gold, red, step(0.62, i.tree.w)), green * _PofiAutumn * i.kind.w * step(0.25, i.tree.w));
                    }
                }
                // kabuğun ve yaprağın kendi eğimi (dalın dışında alınır): yaprakta kartın boyu ve eni dünya yönüne çevrilir
                float3 px1 = ddx(i.positionWS), py1 = ddy(i.positionWS); float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 ln = SAMPLE_TEXTURE2D(_LeafN, sampler_LeafN, i.uv).rgb; float gol = 1.0, uzak = 0.0;
                if (kind > 0.75) n = normalize(n + dn * (0.30 + 0.70 * near1));
                else
                {
                    float2 e = ln.rg * 2.0 - 1.0; uzak = saturate(length(fwidth(i.uv)) * 220.0);
                    n = PofiTilt(n, px1, py1, ux, uy, e / (0.75 + uzak * 0.7)); gol = lerp(0.55, 1.0, ln.b); n = normalize(n + v * max(0.0, 0.55 - dot(n, v)));      // tacın kenarında yapraklar göğü ayna gibi yansıtmasın
                }
                albedo *= lerp(0.46, 1.24, ao * ao);      // içeride koyu, dal ucunda açık: katlar birbirinden ayrılır

                // kar: yalnız üste bakan dal uçları; dalın içi görünür kalır
                half snow = saturate(max(_PofiSnow * 1.1 * _Env, i.kind.z * 0.95));
                if (snow > 0.001)
                {
                    float w = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, i.positionWS.xz * 0.21 + i.positionWS.y * 0.13).g;
                    half s = snow * smoothstep(lerp(0.98, 0.52, snow), 1.12, n.y * 0.62 + w * 0.50 + (ao - 0.6) * 0.45 + (dot(tx.rgb, half3(0.3, 0.6, 0.1)) - 0.16) * 1.1 * leaf) * lerp(0.35, 1.0, leaf);
                    albedo = lerp(albedo, half3(0.93, 0.96, 1.0), saturate(s * 1.2) * 0.92);
                }

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                [branch] if (_PofiSky.w > 0.5) return half4(PofiReal(PofiGreen(albedo) * lerp(1.25, 1.60, leaf), n, i.positionWS, lerp(0.85, 0.42 + uzak * 0.36, leaf), 0.04, leaf * 0.85, lerp(0.34, 1.0, ao) * gol, light.color, light.direction, light.shadowAttenuation), alpha * cov);
                float shadow = light.shadowAttenuation, ndl = dot(n, light.direction);
                float lit = smoothstep(-0.20, 0.62, ndl) * shadow * lerp(0.55, 1.0, ao);
                half3 amb = SampleSH(n) * lerp(0.62, 1.0, saturate(n.y * 0.5 + 0.5)) * lerp(0.55, 1.0, ao);
                half3 shadowCol = albedo * (amb * 0.80 + half3(0.30, 0.40, 0.50) * 0.16);
                half3 litCol = albedo * (amb * 0.40 + light.color * 0.92);
                half3 col = lerp(shadowCol, litCol, lit);
                // güneş yaprağın arkasındaysa kenarlar sıcak yeşil yanar
                float back = pow(saturate(dot(-v, light.direction)), 3.0);
                col += albedo * light.color * half3(1.05, 1.0, 0.35) * back * 0.85 * leaf * step(kind, 0.25) * lerp(0.2, 1.0, ao) * lerp(0.4, 1.0, shadow);
                col = PofiHaze(col, i.positionWS);
                col = MixFog(col, i.tree.z);
                return half4(col, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float3 root : TEXCOORD1; float3 kind : TEXCOORD2; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half kind : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 pws = Wind(TransformObjectToWorld(v.positionOS.xyz), v.color.b * (1.0 - step(0.75, v.color.a)), v.color.g, Root(v.root));
                float4 cs = TransformWorldToHClip(ApplyShadowBias(pws, _LightDirection, _LightDirection));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs; o.uv = v.uv; o.kind = v.color.a;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                if (i.kind < 0.25) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.4);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float3 root : TEXCOORD1; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half kind : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o; o.positionCS = TransformWorldToHClip(Wind(TransformObjectToWorld(v.positionOS.xyz), v.color.b * (1.0 - step(0.75, v.color.a)), v.color.g, Root(v.root))); o.uv = v.uv; o.kind = v.color.a; return o;
            }
            half frag(Varyings i) : SV_Target { clip(_Fade - frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))) * step(_Fade, 0.999) - 0.001); if (i.kind < 0.25) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.4); return i.positionCS.z; }
            ENDHLSL
        }
    }
}
