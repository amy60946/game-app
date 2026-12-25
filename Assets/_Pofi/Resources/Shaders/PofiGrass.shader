// Çim telleri (URP): kökten uca koyudan açığa, öbek tonu köşe renginden, rüzgârda sallanma (uca doğru artar).
// Çiçek öbekleri (22 Ekim 2026, GrassField): uv.x 0..1 çim teli (ton = köşe rengi), 2 sap (ton = köşe alfası), 3 çiçek (renk = köşe rengi).
Shader "Pofi/Grass"
{
    Properties
    {
        _Root ("Kök", Color) = (0.2, 0.35, 0.13, 1)
        _Tip ("Uç", Color) = (0.54, 0.67, 0.31, 1)
        _Wind ("Rüzgâr", Float) = 0.12
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #include "PofiDoga.hlsl"
            #include "PofiStage.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Root, _Tip;
                float _Wind;
            CBUFFER_END
            half _PofiAutumn;   // mevsim (H6): çimen biraz kurur, altın tona kayar
            half _PofiSnow;
            float4 _PofiFoot;      // Okti'nin ayağı: xyz + etki yarıçapı

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float h : TEXCOORD1; float3 tint : TEXCOORD2; float2 bloom : TEXCOORD3; };

            // geçen bulut gölgesi: PofiGround ile aynı desen (değişirse ikisi birlikte)
            float hash12(float2 p) { float3 p3 = frac(p.xyx * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
            float vnoise(float2 x)
            {
                float2 i = floor(x), f = x - i, u = f * f * (3.0 - 2.0 * f);
                float a = hash12(i), b = hash12(i + float2(1, 0)), c = hash12(i + float2(0, 1)), d = hash12(i + float2(1, 1));
                return a + (b - a) * u.x + (c - a) * u.y + (a - b - c + d) * u.x * u.y;
            }

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                float h = v.uv.y;
                float sway = sin(_Time.y * 1.8 + w.x * 0.6 + w.z * 0.4) + 0.4 * sin(_Time.y * 3.1 + w.z * 1.3);
                w.xz += float2(0.8, 0.5) * sway * _Wind * h * h;
                float2 away = w.xz - _PofiFoot.xz; float dist = length(away) + 1e-3;
                float push = saturate(1.0 - dist / max(_PofiFoot.w, 1e-3)) * step(abs(w.y - _PofiFoot.y), 1.2) * h;
                w.xz += away / dist * push * 0.34; w.y -= push * 0.16;
                w.y = StageTrim(w);   // hikâye filmi: oyuncunun önündeki ot kısalır
                o.positionWS = w;
                o.positionCS = TransformWorldToHClip(w);
                o.h = h;
                float mode = v.uv.x;
                o.tint = mode >= 2.5 ? v.color.rgb : (mode >= 1.5 ? v.color.aaa : v.color.rgb);   // öbek başına ton (GrassField köşe rengi)
                float2 cp = w.xz * 0.022 + _Time.y * float2(0.012, 0.007);
                o.bloom = float2(mode >= 2.5 ? 1.0 : 0.0, smoothstep(0.50, 0.74, vnoise(cp) * 0.7 + vnoise(cp * 2.3 + 4.0) * 0.3));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 albedo = i.bloom.x > 0.5 ? i.tint * (0.8 + 0.2 * i.h) : lerp(_Root.rgb, _Tip.rgb, i.h) * i.tint;
                if (i.bloom.x < 0.5)
                {
                    albedo = lerp(albedo, albedo.ggg * float3(1.05, 0.88, 0.45), 0.28 * _PofiAutumn);
                    albedo = lerp(albedo, float3(0.9, 0.94, 1.0), 0.45 * _PofiSnow * i.h);
                }
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float lit = light.shadowAttenuation * (1.0 - i.bloom.y * 0.32);
                [branch] if (_PofiSky.w > 0.5) return half4(PofiReal(PofiGreen(albedo) * 1.15, normalize(float3(0.0, 1.0, 0.0) + light.direction * 0.15), i.positionWS, 0.62, 0.03, 0.7 * i.h, lerp(0.45, 1.0, i.h), light.color, light.direction, lit), 1);
                float3 col = albedo * (SampleSH(float3(0, 1, 0)) + float3(0.10, 0.135, 0.19) * (1.0 - lit) + light.color * 0.75 * lit);
                return half4(PofiHaze(col, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
