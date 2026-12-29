// Ay toprağı ve taşı (26 Aralık 2026): modelin kendi rengi iri biçimi, regolit dokusu (Resources/Nature/regolit: RG eğim, B açıklık, A oyuk; art/gercekci/pisir/ay.py) yakından
// görünen krateri, taşı ve tozu verir. Hava yok: gölge keskin ve koyu, yatık bakışta zemin sönmez (toz ışığı her yöne eşit yollar). Rengin saydamlığı boyalı ya da madeni parçadır.
Shader "Pofi/Moon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Renk (A: boyalı parça)", 2D) = "white" {}
        [MainColor] _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Kabartma", 2D) = "bump" {}
        _Yerel ("Doku modelin kendi yerinden (0 dünya)", Range(0, 1)) = 0
        _Boy ("Dokunun boyu (m)", Float) = 8
        _Boya ("Saydamlık boyalı parçayı söylüyor", Range(0, 1)) = 0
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_PofiRegolit); SAMPLER(sampler_PofiRegolit);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _Yerel, _Boy, _Boya;
            CBUFFER_END
            #define _POFI_OZEL 1      // yalnız özel sahnelerde kullanılır
            #include "PofiDoga.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; float4 t : TEXCOORD3; float3 o : TEXCOORD4; };

            Varyings vert(Attributes v)
            {
                Varyings o; o.w = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv;
                o.t = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale()); o.o = o.w - TransformObjectToWorld(float3(0.0, 0.0, 0.0)) * _Yerel; return o;
            }
            // iki boyda döşenen toprak: xy eğim, z açıklık, w oyuk
            float4 Toprak(float2 p)
            {
                float4 a = SAMPLE_TEXTURE2D(_PofiRegolit, sampler_PofiRegolit, p / _Boy); float2 q = float2(p.x * 0.80 + p.y * 0.60, p.y * 0.80 - p.x * 0.60); float4 b = SAMPLE_TEXTURE2D(_PofiRegolit, sampler_PofiRegolit, q / (_Boy * 0.23) + 0.37);
                float2 e = b.xy * 2.0 - 1.0; e = float2(e.x * 0.80 - e.y * 0.60, e.y * 0.80 + e.x * 0.60);
                return float4((a.xy * 2.0 - 1.0) * 1.05 + e * 0.62, (a.z * 1.10 + b.z * 0.90) - 1.0, lerp(1.0, a.w, 0.75) * lerp(1.0, b.w, 0.55));
            }

            half4 frag(Varyings i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float3 g = normalize(i.n), L = l.direction; float4 bm = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); float4 nm = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv);
                #if defined(UNITY_NO_DXT5nm)
                float3 tn = nm.xyz * 2.0 - 1.0;
                #else
                float3 tn = UnpackNormal(nm);
                #endif
                float3 T = normalize(i.t.xyz - g * dot(i.t.xyz, g) + 0.00001), n = normalize(T * tn.x + cross(g, T) * i.t.w * tn.y + g * tn.z), c = bm.rgb * _BaseColor.rgb * float3(1.24, 1.27, 1.34); float by = bm.a * _Boya;
                // üç yandan döşeme: düz zeminde yalnız üstten bakan kullanılır
                float3 k = abs(g); k = k * k * k; k /= k.x + k.y + k.z; float4 y = Toprak(i.o.xz); float3 e = float3(y.x, 0.0, y.y) * k.y; float2 za = y.zw * k.y;
                [branch] if (k.y < 0.97) { float4 x1 = Toprak(i.o.zy), z1 = Toprak(i.o.xy); e += float3(0.0, x1.y, x1.x) * k.x + float3(z1.x, z1.y, 0.0) * k.z; za += x1.zw * k.x + z1.zw * k.z; }
                float uz = length(i.w - _WorldSpaceCameraPos.xyz), gu = 1.0 - 0.45 * saturate(uz / 90.0); float3 m = normalize(n - (e - n * dot(e, n)) * gu * (1.0 - by)); c *= lerp(1.0 + za.x * 0.85, 1.0, by); float ao = lerp(za.y, 1.0, by);
                [branch] if (by > 0.5) return half4(PofiReal(c, n, i.w, 0.42, 0.06, 0.0, 1.0, l.color, L, l.shadowAttenuation), 1.0);
                float3 sun = l.color * _PofiSky.z, V = normalize(_WorldSpaceCameraPos.xyz - i.w); float nl = saturate(dot(m, L)), nv = max(dot(m, V), 0.05), sh = l.shadowAttenuation * saturate(dot(g, L) * 9.0 + 0.35);
                float toz = lerp(nl, 0.72 * nl / (nl + nv * 0.75 + 0.04), 0.60), karsi = pow(saturate(dot(V, L)), 10.0);      // toz: yatık bakışta sönmez; güneş arkadayken kendi gölgesini saklar, parlar
                float3 col = c * (sun * toz * sh * (1.0 + 0.45 * karsi) / 3.14159 + PofiAmbient(m) * ao);
                [branch] if (_PofiLamN > 0.5) { float3 par = float3(0.0, 0.0, 0.0); col += c * PofiLambalar(i.w, m, V, 0.9, 0.0, par); }
                return half4(PofiTon(col), 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            float4 vert(float4 p : POSITION, float3 no : NORMAL) : SV_POSITION
            {
                float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p.xyz), TransformObjectToWorldNormal(no), _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
