// Mağara salonu (26 Aralık 2026): dokusuz ağ, kaya dünya konumundan okunur. Kireç taşı, akma taşı (sarkıt, dikit, perde), ıslak zemin ve su birikintisi.
// Ağ art/gercekci/model/magara.py kr_cavern: uv = (kuytuluk, ıslaklık), uv2.x = akma taşı payı. Işık: tavandaki delik (Nature.Cave) + yakındaki kristaller (Nature.Lamp).
Shader "Pofi/Cave"
{
    Properties
    {
        [MainTexture] _BaseMap ("Doku (yedek)", 2D) = "white" {}
        [MainColor] _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _Pale ("Solgun", Range(0, 1)) = 0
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
            #define POFI_TAS
            #define _POFI_OZEL 1      // yalnız özel sahnelerde kullanılır
            #include "PofiDoga.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _Pale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 k : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o; o.w = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.normalOS); o.k = float4(v.uv, v.uv2.x, 0.0); return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float3 g = normalize(i.n), n = g; float ao, rough; float3 c = PofiStone(i.w, n, 0.0, ao, rough);
                float lum = dot(c, float3(0.30, 0.55, 0.15)); c = lerp(float3(lum, lum, lum), c, 0.30) * float3(1.26, 1.10, 0.90);
                // akma taşı: krem rengi, ince halkalı, cilalı
                float ak = saturate(i.k.z), dal = PofiG(i.w.xz * 1.3 + i.w.y * 0.4), hal = 0.5 + 0.5 * sin(i.w.y * 26.0 + dal * 9.0);
                c = lerp(c, lerp(float3(0.30, 0.215, 0.130), float3(0.62, 0.54, 0.41), saturate(hal * 0.35 + dal * 0.8)) * (0.70 + 0.30 * ao), ak * 0.72); n = normalize(lerp(n, g, ak * 0.55)); rough = lerp(rough, 0.36, ak * 0.8);
                // ıslaklık: önce koyulaşır, birikintide ayna gibi düzleşir
                float isl = saturate(i.k.y + (PofiG(i.w.xz * 2.1) - 0.5) * 0.35 * step(0.02, i.k.y) * step(i.k.y, 0.98)), su = smoothstep(0.72, 0.94, isl), nem = smoothstep(0.05, 0.60, isl);
                float t = _Time.y; float2 dal2 = float2(PofiG(i.w.xz * 2.7 + t * 0.11), PofiG(i.w.zx * 2.7 - t * 0.09)) - 0.5;
                c *= lerp(1.0, 0.52, nem); c = lerp(c, c * float3(0.52, 0.72, 0.74), su); n = normalize(lerp(n, normalize(float3(dal2.x * 0.05, 1.0, dal2.y * 0.05)), su)); rough = lerp(lerp(rough, 0.34, nem * 0.8), 0.13, su); ao = lerp(ao, 1.0, su);
                return half4(PofiReal(c * _BaseColor.rgb, n, i.w, rough, lerp(0.04, 0.05, su), 0.0, ao * i.k.x, l.color, l.direction, l.shadowAttenuation), 1.0);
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
