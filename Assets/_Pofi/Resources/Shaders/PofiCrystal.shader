// Kristal, ayna, ışıldayan mantar ve pişmiş taş tek ağda (26 Aralık 2026). Ağ art/gercekci/model/magara.py:
// uv2.x = tür: 0 pişmiş yüzey (uv2.y metal payı), 1 kristal, 2 ayna, 3 kendi ışıyan (uv2.y kökten uca 0..1); köşe rengi kristalin ve ışığın rengi.
// Kristalin içi görünür: kırılan bakış, içindeki bulutlar, arka yüzlerin parıltısı, kökten gelen ışık. _BaseColor sönükleştikçe içindeki ışık da söner.
Shader "Pofi/Crystal"
{
    Properties
    {
        [MainTexture] _BaseMap ("Doku", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        [MainColor] _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _Pale ("Solgun", Range(0, 1)) = 0
        _Isik ("İçindeki ışık", Float) = 0.55
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #define _POFI_OZEL 1      // yalnız özel sahnelerde kullanılır
            #include "PofiDoga.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _Pale;
                float _Isik;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 k : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; float4 t : TEXCOORD3; float3 o : TEXCOORD4; float3 c : TEXCOORD5; };

            Varyings vert(Attributes v)
            {
                Varyings o; o.w = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.normalOS);
                o.t = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale()); o.k = float4(v.uv, v.uv2); o.o = o.w - TransformObjectToWorld(float3(0.0, 0.0, 0.0)); o.c = v.color.rgb; return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float3 g = normalize(i.n), V = normalize(_WorldSpaceCameraPos.xyz - i.w); float tur = i.k.z, h = i.k.w;
                float can = saturate((max(_BaseColor.r, max(_BaseColor.g, _BaseColor.b)) - 0.60) * 2.5) * (1.0 - _Pale);
                [branch] if (tur < 0.5)
                {
                    float3 d = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.k.xy).rgb; float4 nm = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.k.xy);
                    #if defined(UNITY_NO_DXT5nm)
                    float3 tn = nm.xyz * 2.0 - 1.0;
                    #else
                    float3 tn = UnpackNormal(nm);
                    #endif
                    float3 T = normalize(i.t.xyz - g * dot(i.t.xyz, g)), n = normalize(T * tn.x + cross(g, T) * i.t.w * tn.y + g * tn.z);
                    float3 r = lerp(float3(1.0, 1.0, 1.0), _BaseColor.rgb, 0.55); return half4(PofiReal(d * r * lerp(1.0, 0.45, h), n, i.w, lerp(0.70, 0.36, h), lerp(0.04, 0.42, h), 0.0, 1.0, l.color, l.direction, l.shadowAttenuation), 1.0);
                }
                float sh = l.shadowAttenuation; [branch] if (_PofiOda.w > 1.5) sh *= PofiDelik(i.w, l.direction);
                float3 sun = l.color * _PofiSky.z, c = i.c * _BaseColor.rgb, R = reflect(-V, g); float lum = dot(c, float3(0.3, 0.55, 0.15)); c = lerp(c, float3(lum, lum, lum) * float3(0.82, 0.90, 1.05), _Pale); float ndv = saturate(dot(g, V)), fr = pow(1.0 - ndv, 5.0);
                float3 par = float3(0.0, 0.0, 0.0), lam = float3(0.0, 0.0, 0.0), amb = PofiAmbient(g); [branch] if (_PofiLamN > 0.5) lam = PofiLambalar(i.w, g, V, 0.16, 0.7, par);
                float3 H = normalize(V + l.direction); float3 ayna = PofiSkyColor(normalize(R + float3(0.0, 0.04, 0.0)), 1.6); float pir = min(PofiGGX(saturate(dot(g, H)), 0.13) * 0.25, 9.0) * sh * saturate(dot(g, l.direction) * 6.0); float3 col;
                [branch] if (tur < 1.5)
                {
                    float3 K = refract(-V, g, 0.66), q = i.o * 1.0; float3 a = q + K * 0.05, b = q + K * 0.15;
                    float p1 = PofiG(a.xy * 8.0 + a.z * 5.0), p2 = PofiG(b.zy * 4.6 + b.x * 6.0 + 3.0), per = smoothstep(0.52, 0.86, p1) * 0.55 + smoothstep(0.48, 0.88, p2) * 0.55;
                    // arka yüzler: kırılan bakış kristalin içinde başka yüzlerden döner
                    float3 y1 = normalize(frac(K * float3(2.3, 1.9, 2.7) + g * 1.37 + q * 0.6) - 0.5), y2 = normalize(frac(K.zxy * float3(3.1, 2.2, 1.8) - g * 0.91 + b * 1.1) - 0.5); float3 arka = PofiSkyColor(y1, 4.0) * 0.55 + PofiSkyColor(y2, 4.0) * 0.35;
                    float ic = saturate(0.10 + h * 0.62 + per * 0.45 + (1.0 - ndv) * 0.20); float3 beyaz = lerp(c, float3(1.0, 1.0, 1.0) * max(c.r, max(c.g, c.b)), 0.45), m = lerp(c * c * 0.40, lerp(c, beyaz, per * 0.6), ic);
                    float gec = 0.30 + 0.70 * saturate(dot(g, l.direction) * 0.5 + 0.5) + 0.9 * pow(saturate(dot(-V, l.direction)), 3.0);      // ışık içinden geçer
                    // kırılan güneş yüzden yüze değişen parlak lekeler bırakır
                    float leke = pow(saturate(dot(y1, l.direction)), 6.0) * 1.1 + pow(saturate(dot(y2, l.direction)), 10.0) * 0.8;
                    col = m * (amb * 1.35 + sun * sh * gec * 0.34 + lam * 0.85) + beyaz * (arka * (0.55 + per) + sun * leke * (0.10 + 0.30 * sh)) * 0.42 + c * _Isik * can * (0.10 + 0.55 * pow(1.0 - h, 1.6) + per * 0.45);
                    col = lerp(col, ayna, 0.05 + 0.80 * fr) + (sun * pir + par * 0.8) * (0.06 + 0.94 * fr);
                }
                else if (tur < 2.5)
                {
                    // ayna: önündeki salonu gösterir (gök yönü tavan, yer yönü ışıklı zemin)
                    float yer = saturate(-R.y * 1.6 + 0.12); float3 oda = lerp(PofiSkyColor(R, 0.6) * 1.6 + float3(0.075, 0.095, 0.120) * (0.7 + 0.9 * saturate(R.y)), float3(0.34, 0.30, 0.24) * (amb * 2.0 + sun * 0.16) + lam * 0.16, yer);
                    col = oda * lerp(float3(0.90, 0.97, 1.0), c, 0.25) * (0.93 + 0.07 * PofiG(i.o.xy * 22.0)) + (sun * pir + par) * 0.9 + c * 0.05 * h;
                }
                else
                {
                    float yum = pow(1.0 - ndv, 2.0); col = c * (amb * 0.9 + sun * sh * 0.20 + lam * 0.4) + c * _Isik * (0.35 + 0.65 * can) * (0.25 + 1.75 * h * h) * (0.75 + 0.55 * yum) + (sun * pir + par * 0.5) * 0.04; col = lerp(col, ayna, 0.03 + 0.25 * fr);
                }
                return half4(PofiTon(PofiAir(PofiSubmerged(col, i.w, V.y), i.w)), 1.0);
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
