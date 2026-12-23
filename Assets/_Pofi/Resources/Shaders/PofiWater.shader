// Pofi Adası denizi (URP): dalga (köşe noktasında), küçük dalgacık parıltısı, sığ turkuaz / derin lacivert,
// kıyı köpüğü. Kıyı bilgisi _ShoreMap'ten (r: sığlık, g: köpük şeridi) gelir; MapWorld arazi yüksekliğinden üretir.
// Renkler (22 Ekim 2026): onaylı v6 taslağındaki açık gök mavisi deniz (eski derin lacivertti).
// Işık ölçülü tutulur (kullanıcı uyarısı: ekran parlamasın).
Shader "Pofi/Water"
{
    Properties
    {
        _Deep ("Derin", Color) = (0.16, 0.52, 0.76, 1)
        _Shallow ("Sığ", Color) = (0.24, 0.78, 0.82, 1)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep, _Shallow, _Sky, _Foam, _ShoreRect, _EnvAt;
                float _WaveAmp, _Gloss, _SpecStrength, _Clear, _Calm, _Reflect;
            CBUFFER_END
            float4 _PofiSwim;      // yüzen Okti: xyz yer, w güç
            TEXTURE2D(_ShoreMap); SAMPLER(sampler_ShoreMap);
            TEXTURECUBE(_EnvCube); SAMPLER(sampler_EnvCube);

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 shore : TEXCOORD2; };

            float4 Shore(float2 xz)
            {
                float2 uv = (xz - _ShoreRect.xy) / _ShoreRect.zw;
                return SAMPLE_TEXTURE2D_LOD(_ShoreMap, sampler_ShoreMap, uv, 0);
            }

            // 3 yönlü sinüs dalgası; yükseklik ve eğim
            float Waves(float2 p, float t, out float2 grad)
            {
                const float2 d1 = float2(0.8, 0.6), d2 = float2(-0.5, 0.86), d3 = float2(0.2, -0.98);
                const float k1 = 0.55, k2 = 0.9, k3 = 1.6;
                // üçüncü (3,9 m) dalga kaldırıldı: büyük adada ağ adımı 2,56 m, bu dalga köşelerde örneklenince kuşbakışında
                // zikzak kırık + güneş lekesi yapıyordu (ince ayrıntı piksel başına dalgacıkta)
                float a1 = 1.0, a2 = 0.55, a3 = 0.0;
                float p1 = dot(d1, p) * k1 + t * 0.9, p2 = dot(d2, p) * k2 + t * 1.3, p3 = dot(d3, p) * k3 + t * 1.9;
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
                float h = Waves(w.xz, _Time.y, g) * _WaveAmp * calm;
                w.y += h;
                o.positionWS = w;
                o.normalWS = normalize(float3(-g.x * _WaveAmp * calm, 1.0, -g.y * _WaveAmp * calm));
                o.positionCS = TransformWorldToHClip(w);
                o.shore = sh;
                return o;
            }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

            // ucuz hücre deseni (kostik / parıltı için): en yakın nokta uzaklığı, 3x3 komşu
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

            // değer gürültüsü ve eğimi (yz): dalgacık normali; sinüs ızgarası gibi düzenli desen vermez
            float3 NoiseD(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f), du = 6.0 * f * (1.0 - f);
                float a = hash21(i), b = hash21(i + float2(1, 0)), c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                float k = a - b - c + d;
                return float3(a + (b - a) * u.x + (c - a) * u.y + k * u.x * u.y, du * float2(b - a + k * u.y, c - a + k * u.x));
            }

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

                // iki yöne akan yumuşak dalgacık
                float3 n1 = NoiseD(p * 0.85 + float2(t * 0.34, t * 0.21));
                float3 n2 = NoiseD(p * 1.9 + float2(-t * 0.42, t * 0.33) + n1.x * 0.8);
                float2 rip = (n1.yz * 0.16 + n2.yz * 0.10) * nearF * lerp(1.0, 0.65, _Calm);
                // Okti'nin başının çevresinde açılan halkalar ve ardında kalan iz: su ona eşlik eder
                float2 sd = i.positionWS.xz - _PofiSwim.xz; float sr = length(sd), swim = _PofiSwim.w * smoothstep(2.6, 0.2, sr);
                float swimRing = sin(sr * 13.0 - _Time.y * 7.0) * swim; rip += sd / max(sr, 0.05) * swimRing * 0.30;
                float3 n = normalize(i.normalWS + float3(-rip.x, 0, -rip.y));
                float swell = n1.x * 0.6 + n2.x * 0.4;

                // derinlik: lacivert-mavi → turkuaz → kıyıda açık camgöbeği; geniş renk lekeleri düz yüzey hissini kırar
                float shallow = i.shore.r, band = i.shore.g;
                float s = saturate(shallow + (swell - 0.5) * 0.12 * step(0.02, shallow));
                float3 col = lerp(_Deep.rgb, _Shallow.rgb, smoothstep(0.0, 0.75, s));
                col = lerp(col, float3(0.56, 0.91, 0.87), smoothstep(0.72, 1.0, s) * 0.6);
                col *= 0.93 + 0.14 * lerp(0.5, swell, nearF);

                // yumuşak kenarlı kostik ağ: yalnız sığda, kameraya yakın
                float cst = 0.0;
                [branch] if (nearF > 0.01 && shallow > 0.25) cst = Cells(p * 0.95 + rip * 1.2, t * 0.7);      // açıkta ve uzakta hesaplanmaz
                float net = smoothstep(0.5, 0.95, cst) * smoothstep(0.3, 0.8, shallow) * (1.0 - band) * nearF;
                col += net * 0.16;

                // gökyüzü yansıması: bakış alçaldıkça artar, dalgacıkla kırılır
                float fres = pow(1.0 - saturate(dot(n, viewDir)), 3.5);
                col = lerp(col, _Sky.rgb, saturate(fres) * 0.55);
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

                // kıyı köpüğü: karaya koşan, gürültüyle kırılan iki şerit + kıyı çizgisinde nefes alan dantel
                // ince gürültü: köpük kenarı dantel gibi, güneş parıltısı iri leke değil küçük pul
                float fine = 0.5, grain = 0.25;
                [branch] if (nearF > 0.01) fine = lerp(0.5, NoiseD(p * 5.2 + float2(t * 0.5, -t * 0.38) + n2.xx * 1.5).x, nearF);
                [branch] if (nearF > 0.01) grain = fine * NoiseD(p * 15.0 + float2(-t * 0.7, t * 0.55)).x;      // iğne ucu pırıltı
                float wob = (swell - 0.5) * 0.5 + (fine - 0.5) * 0.4;
                float reach = 0.52 + 0.14 * sin(t * 0.9 + n1.x * 3.0);
                float edge = smoothstep(reach, reach + 0.10, band + wob * 0.6);
                float hole = smoothstep(0.55, 0.8, cst);
                float foam = edge * (1.0 - hole * 0.55 * (1.0 - smoothstep(0.8, 1.0, band)));
                float run = frac(shallow * 2.2 - t * 0.13 + wob * 0.35);
                // açıktan gelen ince dalga çizgisi: gürültüyle kopuk kopuk, yama gibi kalın değil
                float wl = smoothstep(0.0, 0.03, run) * smoothstep(0.075, 0.03, run) * smoothstep(0.72, 0.95, shallow) * smoothstep(0.45, 0.8, n2.x) * nearF;
                foam = saturate(lerp(foam, foam * 0.35, _Calm) + wl * lerp(0.5, 0.0, _Calm));
                foam = saturate(foam + smoothstep(0.55, 0.95, swimRing * (0.75 + n2.x * 0.5)) * 0.55 + smoothstep(0.62, 0.34, sr + n2.x * 0.10) * _PofiSwim.w * 0.35);
                col = lerp(col, _Foam.rgb * (0.9 + 0.1 * lam), foam * 0.92);

                // güneş yolu: dalgacıkta kırılan pırıltı; geniş parlama yok
                float3 hv = normalize(light.direction + viewDir);
                float nh = saturate(dot(n, hv));
                float spec = smoothstep(0.35, 0.7, pow(nh, _Gloss)) * _SpecStrength * lerp(0.12, 0.8 * smoothstep(0.40, 0.62, grain), nearF);
                col += spec * light.color * (1.0 - foam);

                // sığda dip ve suyun altındakiler görünür; açık deniz ve harita dışı kapalı
                float a = lerp(1.0, 1.0 - _Clear, smoothstep(0.35, 1.0, shallow));
                a = lerp(a, 1.0, saturate(max(fres * 0.6, mir)));
                a = max(a, foam * 0.95);
                a *= lerp(1.0, smoothstep(1.0, 0.9, band), _Calm * 0.8);   // göl kenarı karaya yumuşak karışır
                return half4(min(col, 1.0), saturate(a));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
