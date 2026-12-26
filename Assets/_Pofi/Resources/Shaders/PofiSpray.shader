// Su sıçraması (25 Aralık 2026): içinden gökyüzü geçen damlalar + ince su tozu. Tek ağ; hareketin tamamı burada hesaplanır (World/Splash).
// NORMAL = ilk hız · uv = köşe (−1…1) · uv1 = boy, gecikme, tür (0 damla · 1 su tozu · 2 su perdesi), tohum
Shader "Pofi/Spray"
{
    Properties { _Splash ("yaş (sn) · güç", Vector) = (0, 1, 0, 0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiDoga.hlsl"
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Splash;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 uvA : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 right : TEXCOORD2; float3 up : TEXCOORD3; float2 k : TEXCOORD4; };
            Varyings vert(Attributes i)
            {
                Varyings o; float pw = _Splash.y, t = max(_Splash.x - i.k.y, 0.0), kind = i.k.z, soft = step(0.5, kind); float drag = lerp(0.9, 2.6, soft), fall = lerp(4.9, 1.1, soft);
                float3 v0 = i.normalOS * sqrt(pw), c = i.positionOS.xyz * pw + v0 * (1.0 - exp(-drag * t)) / drag; c.y -= fall * t * t; float3 v = v0 * exp(-drag * t); v.y -= 2.0 * fall * t;
                float3 at = TransformObjectToWorld(float3(0.0, 0.0, 0.0)) + c, V = normalize(GetCameraPositionWS() - at), ax = v - V * dot(v, V); float sp = length(ax);
                float3 up = sp > 0.05 ? ax / max(sp, 0.001) : float3(0.0, 1.0, 0.0); up = normalize(lerp(up, float3(0.0, 1.0, 0.0), soft * 0.7) + float3(0.0, 0.001, 0.0)); up = normalize(up - V * dot(up, V)); float3 right = cross(up, V);
                float size = i.k.x * lerp(1.0, sqrt(pw) * (1.0 + 2.4 * t), soft), tall = kind > 1.5 ? 1.9 : lerp(1.0 + min(sp * 0.16, 1.3), 1.0, soft);
                float gone = step(0.0001, _Splash.x - i.k.y) * smoothstep(-0.06, 0.02, c.y); float life = lerp(1.0 - smoothstep(0.75, 1.05, t), exp(-3.2 * t) * smoothstep(0.0, 0.05, t), soft);
                at += (right * i.uv.x + up * i.uv.y * tall) * size * step(0.001, gone * life);
                o.positionWS = at; o.positionCS = TransformWorldToHClip(at); o.uvA = float3(i.uv, gone * life); o.right = right; o.up = up; o.k = float2(kind, i.k.w); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 q = i.uvA.xy; float r2 = dot(q, q); if (r2 > 1.0) discard;
                Light light = GetMainLight(); float3 sun = light.color * max(_PofiSky.z, 1.0), L = light.direction, V = normalize(GetCameraPositionWS() - i.positionWS);
                if (i.k.x > 0.5)
                {
                    float2 g = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, q * 0.10 + i.k.y * 7.3).rg, g2 = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, q * 0.34 + i.k.y * 3.1).rg;
                    float a = smoothstep(0.34, 0.74, g.r * 0.5 + g2.g * 0.5 + (1.0 - r2) * 0.42 - 0.20) * (1.0 - r2) * i.uvA.z * (i.k.x > 1.5 ? 0.85 : 0.42);
                    return half4(PofiTon(float3(0.86, 0.90, 0.92) * (sun * 0.22 + PofiAmbient(float3(0.0, 1.0, 0.0)))) * a, a);
                }
                float3 n = normalize(i.right * q.x + i.up * q.y + V * sqrt(max(1.0 - r2, 0.0))), d = normalize(-V - n * 1.15), H = normalize(V + L);       // damla ters gösterir: altı gök, üstü deniz
                float3 thru = lerp(float3(0.05, 0.24, 0.26) * (sun * 0.18 + 0.35), PofiSkyColor(normalize(float3(d.x, abs(d.y) + 0.02, d.z)), 2.5), smoothstep(-0.25, 0.25, d.y));
                float F = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, V)), 4.0), g = pow(saturate(dot(n, H)), 160.0) * 7.0 + pow(saturate(dot(n, normalize(-L + V * 0.4))), 14.0) * 0.5;
                float a = i.uvA.z * lerp(0.55, 0.95, smoothstep(0.2, 0.9, r2)) * (1.0 - smoothstep(0.86, 1.0, r2));
                return half4(PofiTon(lerp(thru, PofiSkyColor(reflect(-V, n), 2.0), F) + sun * g) * a, a);
            }
            ENDHLSL
        }
    }
}
