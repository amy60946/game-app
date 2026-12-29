// Tüy katmanları (26 Aralık 2026): gövdenin tüylü yüzleri üst üste ince katmanlarla çizilir (World/FurLayers). _Kat 0 = dip, 1 = uç.
// _KurkMap (art/arkadas/kurk.py): RG tüyün yatışı (teğet düzlem), B boy, A öbek. _PofiTel (art/gercekci/model/tel.py): R telin boyu, G tonu, BA öbek ortası.
Shader "Pofi/Fur"
{
    Properties
    {
        _BaseMap ("Renk", 2D) = "white" {}
        _KurkMap ("Yatış, boy, öbek", 2D) = "black" {}
        _Kat ("Katman", Float) = 0.5
        _Boy ("Boy (m, harita 1 iken)", Float) = 0.05
        _Sik ("Tel dokusu sıklığı", Float) = 9
        _Yat ("Yatış", Float) = 0.9
        _Obek ("Öbeklenme", Float) = 0.6
        _Parla ("Tüy parıltısı", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-400" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _Kat;
            float _Boy;
            float _Sik;
            float _Yat;
            float _Obek;
            float _Parla;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "FurForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #include "PofiDoga.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_KurkMap); SAMPLER(sampler_KurkMap);
            TEXTURE2D(_PofiTel); SAMPLER(sampler_PofiTel);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 telWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float4 k = SAMPLE_TEXTURE2D_LOD(_KurkMap, sampler_KurkMap, v.uv, 0.0);
                VertexNormalInputs t = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                float2 c = k.rg * 2.0 - 1.0; float3 yat = (t.tangentWS * c.x + t.bitangentWS * c.y) * _Yat + float3(0.0, -0.16, 0.0); yat -= t.normalWS * dot(yat, t.normalWS);
                float boy = k.b * _Boy, e = _Kat * _Kat * 0.55 + _Kat * 0.45;                       // tel dipte dik çıkar, uca doğru yatar
                float3 ws = TransformObjectToWorld(v.positionOS.xyz) + (t.normalWS * _Kat * (1.0 - 0.28 * _Kat) + yat * e) * boy;
                o.positionWS = ws; o.positionCS = TransformWorldToHClip(ws); o.normalWS = t.normalWS; o.telWS = t.normalWS * (1.0 - 0.56 * _Kat) + yat * (0.45 + 1.1 * _Kat); o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 k = SAMPLE_TEXTURE2D(_KurkMap, sampler_KurkMap, i.uv); if (k.b < 0.05) discard;
                float2 u = i.uv * _Sik; float2 o = SAMPLE_TEXTURE2D(_PofiTel, sampler_PofiTel, u).ba * 2.0 - 1.0;
                float4 q = SAMPLE_TEXTURE2D(_PofiTel, sampler_PofiTel, u - o * (_Kat * _Kat * _Obek * 0.055));                   // uçlar öbeğin ortasına toplanır
                // tel bir iki pikselden inceyse tek tek seçilmez, kum gibi karıncalanır: telin karanlığı ve tonu ortalamaya yaklaşır
                float ince = smoothstep(0.34, 1.0, max(length(ddx(u)), length(ddy(u))) * 56.0), kat = lerp(_Kat, 0.50 + 0.50 * _Kat, ince * 0.70); q.g = lerp(q.g, 0.5, ince * 0.60);
                float h = q.r * lerp(0.80, 1.12, k.a), w = max(fwidth(h) * 0.9, 0.05 + 0.25 * ince), a = saturate((h - _Kat) / w + 0.5); if (a < 0.12) discard;
                float3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb, n = normalize(i.normalWS), T = normalize(i.telWS), V = normalize(_WorldSpaceCameraPos.xyz - i.positionWS);
                float uzun = smoothstep(0.10, 0.50, k.b); c *= lerp(lerp(0.88, 0.70, uzun), lerp(1.12, 1.30, uzun), q.g) * lerp(lerp(0.66, 0.26, uzun), lerp(1.08, 1.16, uzun), smoothstep(0.0, 0.85, kat));                                      // dip karanlık, uç açık; her tel kendi tonunda
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS + n * 0.03)); float sh = light.shadowAttenuation; float3 L = light.direction, sun = light.color * (_PofiSky.w > 0.5 ? _PofiSky.z : 2.2);
                float nl = dot(n, L), tl = dot(T, L), ndv = saturate(dot(n, V)); float dif = saturate((nl + 0.30) / 1.30) * lerp(1.0, sqrt(saturate(1.0 - tl * tl)), 0.45);
                float3 col = c * (sun * dif * sh / 3.14159 + PofiAmbient(n) * lerp(0.50, 1.12, kat));
                // iki parıltı: telin yüzünden beyaz, içinden geçip dönen tüy renginde
                float3 H = normalize(V + L); float t1 = dot(normalize(T + n * (0.10 + 0.22 * (q.g - 0.5))), H), t2 = dot(normalize(T - n * (0.12 + 0.22 * (q.g - 0.5))), H); float is = saturate(nl * 1.6 + 0.35) * sh * _Kat * _Parla;
                col += sun * is * (0.030 * pow(saturate(1.0 - t1 * t1), 40.0) + c * 0.42 * pow(saturate(1.0 - t2 * t2), 9.0));
                col += PofiAmbient(n) * (0.030 + 0.10 * pow(1.0 - ndv, 3.0)) * kat * saturate(1.0 - 2.2 * dot(c, float3(0.299, 0.587, 0.114)));                                               // göğün ince parlaklığı: koyu tüy gölgede kara lekeye dönmez
                // güneşe karşı: kenardaki uçlar ışığı geçirir
                col += (sun * sh * pow(saturate(dot(-V, L) * 0.5 + 0.5), 3.0) * 0.55 + PofiAmbient(float3(0.0, 1.0, 0.0)) * 0.45) * c * pow(1.0 - ndv, 2.5) * _Kat;
                if (_PofiSky.w < 0.5) return half4(saturate(c * (0.62 + 0.62 * saturate(nl * 0.5 + 0.5) * lerp(0.75, 1.0, sh))), a);      // iç mekân ve seçim ekranı: düz yumuşak ışık
                return half4(PofiTon(PofiAir(PofiSubmerged(col, i.positionWS, V.y), i.positionWS)), a);
            }
            ENDHLSL
        }
    }
}
