// Işık halkası (23 Aralık 2026): içinde ters yönlere dönen iki parlak yay, iç kenarda soluk dalga çizgileri, ince parıltılar. _Gone: geçilince genişleyip söner.
Shader "Pofi/Ring"
{
    Properties
    {
        _Color ("Renk", Color) = (1, 0.82, 0.36, 1)
        _Gone ("Geçildi (0..1)", Range(0, 1)) = 0
        _Seed ("Tohum", Float) = 0
        _Fade ("Görünürlük", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+12" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Gone, _Seed, _Fade;
            CBUFFER_END
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o; float3 p = v.positionOS.xyz * (1.0 + 0.55 * _Gone); o.positionCS = TransformWorldToHClip(TransformObjectToWorld(p)); o.uv = v.uv * 2.0 - 1.0; return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y + _Seed * 7.0, r = length(i.uv), a = atan2(i.uv.y, i.uv.x) / 6.28318;
                float wob = (SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(a * 0.5 + t * 0.012, _Seed * 0.37)).r - 0.5) * 0.030; float d = abs(r - 0.82 - wob);
                float w = lerp(0.040, 0.014, _Gone), core = smoothstep(w, w * 0.35, d), halo = exp(-d * 13.0) * 0.42;
                // iki yay: biri saat yönünde, öteki ters; kuyrukları incelir
                float s1 = frac(a - t * 0.16), s2 = frac(-a - t * 0.23 + 0.4), arc = pow(1.0 - s1, 5.0) + pow(1.0 - s2, 7.0) * 0.8;
                float d2 = abs(r - 0.70 - 0.035 * sin(a * 18.85 + t * 1.6)), inner = smoothstep(0.020, 0.004, d2) * (0.18 + 0.55 * pow(1.0 - s2, 3.0));
                float d3 = abs(r - 0.92 + 0.020 * sin(a * 25.13 - t * 1.2)), outer = smoothstep(0.012, 0.003, d3) * (0.12 + 0.50 * pow(1.0 - s1, 3.0));
                float2 sp = float2(a * 14.0, t * 0.7); float cell = floor(sp.x), h = frac(sin(cell * 91.7 + _Seed * 13.1) * 437.5); float2 q = float2(frac(sp.x) - 0.5, (r - 0.82 - (h - 0.5) * 0.24) * 5.0);
                float star = saturate(1.0 - abs(q.x) * 7.0) * saturate(1.0 - abs(q.y) * 7.0) * pow(abs(sin(t * (1.0 + h) + h * 20.0)), 8.0);
                float film = smoothstep(0.80, 0.45, r) * 0.05; float3 hot = lerp(_Color.rgb, float3(1, 1, 1), 0.72);
                float al = saturate(core * (0.62 + 0.38 * arc) + halo * (0.55 + 0.6 * arc) + inner + outer + star + film); float3 col = lerp(_Color.rgb, hot, saturate(core * arc + star + inner * 0.4));
                float k = (1.0 - _Gone) * _Fade; al *= k; return half4(col * al, al * 0.82);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
