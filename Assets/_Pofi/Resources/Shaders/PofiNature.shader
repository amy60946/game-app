// Pofi Nature (URP, 23 Aralık 2026): kodla örülen kaya, sarılan kök, kütük, tahta ve halat (Logic/Island/NatureShape, World/NatureMeshes).
// Köşe rengi: r kapanma, g ton, b yosun payı, a tür: 0 kaya · 0,25 kabuk/kök · 0,5 kesilmiş tahta · 0,75 halat · 1 düz renk (uv.x = palet).
Shader "Pofi/Nature"
{
    Properties
    {
        _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _Wood ("Kabuk rengi", Color) = (0.245, 0.155, 0.100, 1)
        _Scale ("Tabaka sıklığı", Float) = 1.9
        _Moss ("Yosun", Float) = 1
        _Bleach ("Ağarmış ahşap", Float) = 0
        _Fade ("Soldurma (kamera önü)", Float) = 1
        _Env ("Kışın karlanır", Float) = 1
        _Wet ("Su çizgisi (bu yüksekliğin altı ıslak)", Float) = -100
        _WetUv ("Su çizgisi ikinci UV'de", Float) = 0
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half4 _Wood;
        float _Scale;
        half _Moss;
        half _Bleach;
        half _Fade;
        half _Env;
        float _Wet; half _WetUv;
    CBUFFER_END
    half _PofiSnow;
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "NatureForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #define POFI_TAS
            #include "PofiDoga.hlsl"
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            #include "PofiRock.hlsl"
            #include "PofiBark.hlsl"
            TEXTURE2D(_PofiWood); SAMPLER(sampler_PofiWood);
            TEXTURE2D(_PofiWoodN); SAMPLER(sampler_PofiWoodN);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 level : TEXCOORD1; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : TEXCOORD3;
                float2 fogWet : TEXCOORD4;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv; o.color = v.color; o.fogWet = float2(ComputeFogFactor(o.positionCS.z), _WetUv > 0.5 ? v.level.x : _Wet);
                return o;
            }

            half3 Noise3(float2 p) { return SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, p).rgb; }

            half4 frag(Varyings i) : SV_Target
            {
                if (_Fade < 0.999)
                {
                    float dz = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715))));
                    clip(_Fade - dz - 0.001);
                }
                half kind = i.color.a, ao = i.color.r, tone = i.color.g, grow = i.color.b * _Moss;
                float3 w = i.positionWS, n = normalize(i.normalWS);
                half3 c; half moss = 0.0, groove = 0.0; float3 bump = float3(0.0, 0.0, 0.0);
                float cav = 1.0, rrough = 0.80; float2 e = float2(0.0, 0.0);
                [branch] if (kind < 0.12 && _PofiSky.w > 0.5) { c = PofiStone(w, n, saturate(grow * 1.3), cav, rrough) * lerp(0.80, 1.12, tone); }
                else if (kind < 0.12)
                {
                    c = RockFace(w, n, _Scale, groove, bump, moss) * _BaseColor.rgb * lerp(0.86, 1.14, tone);
                    moss *= grow;
                }
                else if (kind < 0.37)      // kabuk: uv.x çevre, uv.y boy (m)
                {
                    float3 q = Noise3(float2(i.uv.x * 0.9, i.uv.y * 0.55) / 4.0 + tone * 3.0); float2 p = i.uv / 1.6 + float2(tone * 3.7, tone * 5.3);
                    float3 nh = SAMPLE_TEXTURE2D(_PofiBarkN, sampler_PofiBarkN, p).rgb; float r = nh.z; e = nh.xy * 2.0 - 1.0;
                    c = SAMPLE_TEXTURE2D(_PofiBark, sampler_PofiBark, p).rgb * _Wood.rgb * half3(7.8, 12.3, 19.0) * lerp(0.80, 1.22, q.r); groove = (1.0 - r) * 0.5;
                    moss = smoothstep(0.44, 0.62, q.g * 0.55 + saturate(n.y) * 0.42 + (0.5 - r) * 0.16) * smoothstep(0.10, 0.45, q.b + 0.2) * grow;
                }
                else if (kind < 0.62)      // kesilmiş tahta: damar uv.y boyunca; uç kesitte halkalar (uv.x yarıçap, tone > 0,9)
                {
                    float3 q = Noise3(float2(i.uv.x * 5.0 + tone * 9.0, i.uv.y * 0.55) / 5.0);
                    [branch] if (tone > 0.9)
                    {   // uç kesit: yaş halkaları
                        float ring = sin(i.uv.x * 46.0 + q.r * 4.0); c = lerp(half3(0.205, 0.130, 0.075), half3(0.400, 0.275, 0.165), saturate(0.50 + 0.26 * ring + (q.g - 0.5) * 0.9)) * lerp(0.78, 1.16, frac(tone * 7.3));
                    }
                    else
                    {
                        float2 p = i.uv + float2(tone * 5.9, tone * 3.1); float3 nh = SAMPLE_TEXTURE2D(_PofiWoodN, sampler_PofiWoodN, p).rgb; e = nh.xy * 2.0 - 1.0; groove = saturate(0.6 - nh.z);
                        c = SAMPLE_TEXTURE2D(_PofiWood, sampler_PofiWood, p).rgb * lerp(0.72, 1.14, frac(tone * 7.3)) * lerp(0.88, 1.10, q.g);
                    }
                    c = lerp(c, dot(c, half3(0.3, 0.6, 0.1)) * half3(1.75, 1.66, 1.52), _Bleach);      // güneşte ağarmış: gümüşi, damarı kalır
                    moss = smoothstep(0.56, 0.74, q.g * 0.6 + saturate(n.y) * 0.30) * grow;
                }
                else if (kind < 0.87)      // halat: burgulu iki kat
                {
                    float tw = sin(i.uv.y * 62.0 + i.uv.x * 6.2832);
                    c = lerp(half3(0.225, 0.150, 0.080), half3(0.520, 0.400, 0.245), saturate(0.55 + 0.45 * tw)) * lerp(0.86, 1.1, tone); bump = float3(0, tw * 0.25, 0);
                }
                else      // düz renk: uv.x palet (sap · kırmızı benekli · altın sarısı), uv.y tepeden aşağı
                {
                    float3 q = Noise3(w.xz * 1.15 + 0.3);
                    half3 red = lerp(half3(0.62, 0.075, 0.045), half3(0.86, 0.80, 0.70), smoothstep(0.60, 0.66, q.g) * step(i.uv.y, 0.8)), gold = lerp(half3(0.78, 0.42, 0.09), half3(0.55, 0.22, 0.05), i.uv.y);
                    c = (i.uv.x < 0.2 ? half3(0.74, 0.66, 0.52) : i.uv.x < 0.5 ? red : gold) * lerp(0.7, 1.05, tone) * _BaseColor.rgb;
                    float3 lif = Noise3(w.xz * 7.0 + w.y * 5.0);      // şapkanın ve sapın ince lifi, lekesi: plastik gibi düz durmasın
                    c *= lerp(0.50, 0.98, saturate(lif.r * 0.7 + q.r * 0.45)); if (i.uv.x > 0.2) c = lerp(c, c * half3(0.80, 1.9, 1.5), saturate(lif.g * 1.5 - 0.65)); bump = (lif - 0.5) * 0.22;
                }

                half3 green = RockMoss(w);
                c = lerp(c, green, moss * 0.92); groove *= 1.0 - moss * 0.6; bump *= 1.0 - moss * 0.45;
                // zemine değen yer koyulaşır; su çizgisinin altı ıslak
                c *= lerp(0.42, 1.0, ao);
                half wet = saturate((i.fogWet.y - w.y) * 6.0 + 0.5); c *= lerp(1.0, 0.52, wet);
                #if !defined(POFI_NO_SNOW)
                half sn = smoothstep(0.35, 0.75, n.y + (Noise3(w.xz / 6.0).g - 0.5) * 0.5) * _PofiSnow * _Env; c = lerp(c, half3(0.86, 0.90, 0.96), sn);
                #endif
                n = PofiTilt(normalize(n + bump * 0.75), ddx(w), ddy(w), ddx(i.uv), ddy(i.uv), e * (1.0 - moss * 0.5));
                Light l = GetMainLight(TransformWorldToShadowCoord(w));
                [branch] if (_PofiSky.w > 0.5) return half4(PofiReal(PofiGreen(c) * lerp(kind < 0.12 ? 1.15 : 1.30, 1.0, wet) * (1.0 - groove * 0.35), n, w, lerp(kind > 0.87 ? (i.uv.x < 0.2 ? 0.88 : 0.60) : rrough, 0.22, wet), 0.04, 0.0, lerp(0.50, 1.0, ao) * cav, l.color, l.direction, l.shadowAttenuation), 1.0);
                half nl = saturate(dot(n, l.direction)) , wrap = saturate(dot(n, l.direction) * 0.65 + 0.35);
                half lit = lerp(nl, wrap * wrap, 0.45) * lerp(1.0, l.shadowAttenuation, 0.92);
                half3 col = c * (SampleSH(n) * lerp(0.70, 1.0, ao) + l.color * lit * (1.0 - groove * 0.45));
                // ıslak taşta kısa parıltı
                float3 v = normalize(GetWorldSpaceViewDir(w)); half sp = pow(saturate(dot(n, normalize(l.direction + v))), 48.0) * wet * 0.45; col += l.color * sp * l.shadowAttenuation;
                col = PofiHaze(col, w);
                return half4(MixFog(col, i.fogWet.x), 1.0);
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
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { clip(_Fade - frac(52.9829189 * frac(dot(p.xy, float2(0.06711056, 0.00583715)))) * step(_Fade, 0.999) - 0.001); return 0; }
            ENDHLSL
        }
    }
}
