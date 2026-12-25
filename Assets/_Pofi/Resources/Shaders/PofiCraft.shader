// El işi yüzeyler (23 Aralık 2026): sepet örgüsü, kumaş, boyalı ahşap, oyma taş, cilalı kabuk. Köşe rengi asıl rengi, alfa türü taşır;
// uv metre cinsinden (x en, y boy). uv2.x gölge (0 dip), uv2.y kendi ışığı (0–1); 2 + sıra (0–1) ise _Glow o sırayı geçince yanar. Desenler ortak gürültü dokusundan, ek doku yok.
Shader "Pofi/Craft"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _Glow ("Işık", Float) = 1
        _Sway ("Rüzgârda dalgalanma", Float) = 0
        _Fade ("Soldurma (kamera önü)", Float) = 1
        _Env ("Kışın karlanır", Float) = 1
        [Enum(Off,0,Back,2)] _Cull ("Yüz", Float) = 2
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half _Glow;
        half _Sway;
        half _Fade;
        half _Env;
        float _Cull;
    CBUFFER_END
    half _PofiSnow;
    float3 Swayed(float3 p, half kind, float2 uv)
    {
        float k = _Sway * step(0.5, kind) * step(kind, 0.7);      // yalnız kumaş
        return p + float3(sin(_Time.y * 2.1 + p.x * 1.7 + p.z), sin(_Time.y * 2.7 + p.x * 2.3), cos(_Time.y * 1.9 + p.z * 1.6)) * (0.035 * k);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]
        Pass
        {
            Name "CraftForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #include "PofiDoga.hlsl"
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 extra : TEXCOORD1; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 uv : TEXCOORD2;
                half4 color : TEXCOORD3;
                float fog : TEXCOORD4;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = Swayed(TransformObjectToWorld(v.positionOS.xyz), v.color.a, v.uv);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = float4(v.uv, v.extra); o.color = v.color; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 Noise3(float2 p) { return SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p).rgb; }
            // köz: kömürleşmiş odunun çatlaklarından süzülen kızıl ışık (ışık kanalı 1,3–1,7; büyüdükçe sıcak), ağır ağır nefes alır
            half3 Kor(float2 uv, half k)
            {
                half s = saturate((k - 1.3) * 2.5) * step(1.25, k) * step(k, 1.75); if (s < 0.01) return half3(0.0, 0.0, 0.0);
                half3 q = Noise3(uv * float2(1.9, 0.62)), r = Noise3(uv * float2(0.5, 0.21) + _Time.y * 0.012); half dam = min(abs(q.g - 0.5), abs(q.b - 0.47) * 1.3);
                half h = s * smoothstep(0.30, 0.62, r.r + s * 0.18), ic = smoothstep(0.075, 0.0, dam) * h, hale = smoothstep(0.22, 0.0, dam) * h;
                return half3(1.0, 0.24, 0.035) * hale * 0.42 + half3(1.0, 0.56, 0.16) * ic * (0.80 + 0.20 * sin(_Time.y * 2.3 + r.g * 20.0));
            }

            half4 frag(Varyings i, half face : VFACE) : SV_Target
            {
                if (_Fade < 0.999) clip(_Fade - frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.001);
                half kind = i.color.a, ao = i.uv.z; float2 uv = i.uv.xy;
                float3 w = i.positionWS, n = normalize(i.normalWS) * (face > 0.0 ? 1.0 : -1.0);
                float3 t = normalize(cross(float3(0.0, 1.0, 0.001), n) + float3(1e-4, 0, 0)), b = cross(n, t);
                half3 c = i.color.rgb * _BaseColor.rgb; float2 bump = float2(0.0, 0.0); half gloss = 0.0, back = 0.0;
                if (kind < 0.1)            // boya / sıva: hafif fırça izi
                {
                    half3 q = Noise3(uv * 0.45); half s = Noise3(uv * float2(3.2, 0.7)).r;
                    c *= lerp(0.86, 1.12, q.r) * lerp(0.94, 1.05, s); bump = (q.gb - 0.5) * 0.25; gloss = 0.12;
                }
                else if (kind < 0.3)       // ahşap: damar uv.y boyunca, budak ve ince çatlak
                {
                    half3 q = Noise3(float2(uv.x * 1.6, uv.y * 0.22)); half g = Noise3(float2(uv.x * 9.0 + q.r * 1.6, uv.y * 0.55)).g; half f = Noise3(float2(uv.x * 26.0, uv.y * 1.3)).b;
                    half crack = smoothstep(0.20, 0.08, Noise3(float2(uv.x * 5.0 + 3.7, uv.y * 0.30)).r);
                    c *= lerp(0.62, 1.28, g) * lerp(0.86, 1.10, f) * (1.0 - 0.45 * crack); bump = float2((g - 0.5) * 0.5, 0.0) - float2(crack * 0.3, 0.0);
                }
                else if (kind < 0.5)       // örgü (hasır, sepet): bir üstten bir alttan geçen şeritler
                {
                    float2 g = uv * float2(9.0, 13.0); float2 id = floor(g), f = frac(g) - 0.5; float over = frac(abs(id.x + id.y) * 0.5) < 0.25 ? 1.0 : 0.0;
                    float a = over > 0.5 ? f.y : f.x, l = over > 0.5 ? f.x : f.y;                  // a: şeridin eni, l: boyu
                    float hgt = (1.0 - 3.4 * a * a) * (1.0 - 2.2 * l * l); half fibre = Noise3(over > 0.5 ? float2(g.x * 0.12, g.y * 1.4) : float2(g.x * 1.4, g.y * 0.12)).r;
                    half tone = Noise3(id * 0.137).g;
                    c *= lerp(0.30, 1.18, saturate(hgt * 1.15)) * lerp(0.80, 1.18, fibre) * lerp(0.86, 1.14, tone);
                    bump = over > 0.5 ? float2(l * 0.9, a * 1.5) : float2(a * 1.5, l * 0.9);
                }
                else if (kind < 0.7)       // kumaş: ince dokuma, yumuşak kıvrım gölgesi, arkadan ışık geçirir
                {
                    float2 g = uv * 46.0; half weave = 0.5 + 0.25 * (sin(g.x * 6.2832) + sin(g.y * 6.2832)); half fold = Noise3(uv * float2(0.55, 0.16)).r;
                    float px = fwidth(g.x) + fwidth(g.y); weave = lerp(weave, 0.5, saturate(px * 1.2));
                    c *= lerp(0.90, 1.08, weave) * lerp(0.80, 1.14, fold); bump = float2(fold - 0.5, 0.0) * 0.6; back = 0.55;
                }
                else if (kind < 0.9)       // oyma taş: benek, çatlak, dipte yosun
                {
                    half3 q = Noise3(uv * 0.33), s = Noise3(uv * 2.3); half crack = smoothstep(0.16, 0.05, abs(Noise3(uv * 0.42 + 0.31).g - 0.5));
                    c *= lerp(0.72, 1.20, q.r) * lerp(0.88, 1.10, s.g) * (1.0 - 0.42 * crack * q.b); bump = (s.rg - 0.5) * 0.5 - crack * 0.2;
                    half moss = smoothstep(0.52, 0.72, q.g * 0.6 + saturate(n.y) * 0.38 + (1.0 - ao) * 0.22); c = lerp(c, half3(0.13, 0.24, 0.055) * lerp(0.7, 1.4, s.r), moss * 0.85);
                }
                else                       // cilalı (sedef, pirinç, cam boncuk): keskin parıltı, gök yansısı
                {
                    half3 q = Noise3(uv * 0.6); c *= lerp(0.88, 1.10, q.r); gloss = 1.0; bump = (q.gb - 0.5) * 0.12;
                }
                n = normalize(n + (t * bump.x + b * bump.y) * 0.55);
                c *= lerp(0.36, 1.0, ao);
                #if !defined(POFI_NO_SNOW)
                half sn = smoothstep(0.45, 0.80, n.y + (Noise3(w.xz / 6.0).g - 0.5) * 0.5) * _PofiSnow * _Env; c = lerp(c, half3(0.86, 0.90, 0.96), sn);
                #endif
                Light l = GetMainLight(TransformWorldToShadowCoord(w));
                [branch] if (_PofiSky.w > 0.5)
                {
                    half gl = i.uv.w < 1.25 ? i.uv.w * _Glow : i.uv.w < 1.75 ? 0.0 : saturate((_Glow - (i.uv.w - 2.0)) * 8.0) * 1.25;
                    return half4(saturate(PofiReal(c, n, w, lerp(0.78, 0.16, gloss), lerp(0.04, 0.10, gloss), back, lerp(0.55, 1.0, ao), l.color, l.direction, l.shadowAttenuation) + i.color.rgb * gl + Kor(uv, i.uv.w)), 1.0);
                }
                half d = dot(n, l.direction), nl = saturate(d), wrap = saturate(d * 0.65 + 0.35);
                half lit = (lerp(nl, wrap * wrap, 0.45) + back * saturate(-d) * 0.75) * lerp(1.0, l.shadowAttenuation, 0.92);
                half3 col = c * (SampleSH(n) * lerp(0.70, 1.0, ao) + l.color * lit);
                float3 v = normalize(GetWorldSpaceViewDir(w)); half sp = pow(saturate(dot(n, normalize(l.direction + v))), lerp(18.0, 90.0, gloss));
                half fr = pow(1.0 - saturate(dot(n, v)), 4.0);
                col += l.color * sp * gloss * 0.42 * l.shadowAttenuation + SampleSH(reflect(-v, n)) * c * fr * gloss * 0.8;
                half em = i.uv.w < 1.25 ? i.uv.w * _Glow : i.uv.w < 1.75 ? 0.0 : saturate((_Glow - (i.uv.w - 2.0)) * 8.0) * 1.25;
                col += i.color.rgb * em + Kor(uv, i.uv.w);
                col = PofiHaze(col, w);
                return half4(MixFog(col, i.fog), 1.0);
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
            float4 vert(float4 p : POSITION, float3 no : NORMAL, half4 c : COLOR, float2 uv : TEXCOORD0) : SV_POSITION
            {
                float4 cs = TransformWorldToHClip(ApplyShadowBias(Swayed(TransformObjectToWorld(p.xyz), c.a, uv), TransformObjectToWorldNormal(no), _LightDirection));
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
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION, half4 c : COLOR, float2 uv : TEXCOORD0) : SV_POSITION { return TransformWorldToHClip(Swayed(TransformObjectToWorld(p.xyz), c.a, uv)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { clip(_Fade - frac(52.9829189 * frac(dot(p.xy, float2(0.06711056, 0.00583715)))) * step(_Fade, 0.999) - 0.001); return 0; }
            ENDHLSL
        }
    }
}
