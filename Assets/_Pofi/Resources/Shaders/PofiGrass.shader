// Çim telleri (URP): kökten uca koyudan açığa, öbek tonu köşe renginden, rüzgârda sallanma (uca doğru artar).
// Köşe (GrassField.Clump): uv.x telin tohumu (ton, yön ve kuru tel), uv.y boy; renk = öbeğin tonu. Çiçekler Pofi/Flora ile çizilir.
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
            #pragma multi_compile_fragment _ _POFI_OZEL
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
            TEXTURE2D(_PofiZemin); SAMPLER(sampler_PofiZemin); float4 _PofiZeminRect;      // adanın zemin resmi (x, z başlangıç; 1 / boy): tel bittiği yerin rengini alır
            float4 _PofiFoot;      // Okti'nin ayağı: xyz + etki yarıçapı

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float h : TEXCOORD1; float3 tint : TEXCOORD2; float2 bloom : TEXCOORD3; float3 ground : TEXCOORD4; float3 nrm : TEXCOORD5; };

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
                float seed = v.uv.x, s2 = frac(seed * 7.31), dry = step(0.93, frac(seed * 13.7));      // telin tohumu: açıklık, sarılık, arada kuru tel
                o.ground = float3(0.0, 0.0, 0.0);
                if (_PofiSky.w > 0.5 && _PofiZeminRect.w > 0.0) { float3 z = SAMPLE_TEXTURE2D_LOD(_PofiZemin, sampler_PofiZemin, (w.xz - _PofiZeminRect.xy) * _PofiZeminRect.zw, 1.0).rgb; o.ground = PofiGreen(z) * 1.30; }
                o.tint = v.color.rgb * lerp(0.78, 1.20, seed) * lerp(float3(0.90, 1.0, 1.08), float3(1.16, 1.02, 0.86), s2) * lerp(float3(1.0, 1.0, 1.0), float3(2.1, 1.12, 1.9), dry);
                float2 cp = w.xz * 0.022 + _Time.y * float2(0.012, 0.007);
                o.nrm = normalize(float3(cos(seed * 43.0) * 0.55, 1.0, sin(seed * 43.0) * 0.55));
                o.bloom = float2(0.0, smoothstep(0.50, 0.74, vnoise(cp) * 0.7 + vnoise(cp * 2.3 + 4.0) * 0.3));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 albedo = lerp(_Root.rgb, _Tip.rgb, i.h) * i.tint;
                {
                    albedo = lerp(albedo, albedo.ggg * float3(1.05, 0.88, 0.45), 0.28 * _PofiAutumn);
                    albedo = lerp(albedo, float3(0.9, 0.94, 1.0), 0.45 * _PofiSnow * i.h);
                }
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float lit = light.shadowAttenuation * (1.0 - i.bloom.y * 0.32);
                [branch] if (_PofiSky.w > 0.5)
                {
                    float3 g = max(PofiGreen(albedo) * 1.15, 0.0); float gl = i.ground.g;
                    if (gl > 0.01)
                    {   // dipte zeminle aynı ton ve gölge, uca doğru güneş alan canlı yeşil
                        float3 hue = lerp(float3(0.652, 1.0, 0.128), i.ground / gl, 0.42);
                        g = hue * gl * 0.80 * lerp(0.42, 1.75, i.h * i.h * 0.35 + i.h * 0.65) * i.tint; g = lerp(g, g.g * float3(1.05, 1.0, 0.36), 0.35 * i.h);
                    }
                    return half4(PofiReal(g, normalize(i.nrm + light.direction * 0.15), i.positionWS, 0.55, 0.03, 0.8 * i.h, lerp(0.50, 1.0, i.h), light.color, light.direction, lit), 1);
                }
                float3 col = albedo * (SampleSH(float3(0, 1, 0)) + float3(0.10, 0.135, 0.19) * (1.0 - lit) + light.color * 0.75 * lit);
                return half4(PofiHaze(col, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
