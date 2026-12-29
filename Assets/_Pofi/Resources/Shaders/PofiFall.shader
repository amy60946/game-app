// Şelale (22 Aralık 2026): kodla kurulan şerit ağ üstünde aşağı akan su telleri. uv.x: enine 0..1, uv.y: tepeden metre;
// color.r: dibe yaklaştıkça 1 (köpük), color.g: dudakta 1. Saydam, ışıksız, tek çizim. Beyazlık ölçülü (ekran parlamasın).
Shader "Pofi/Fall"
{
    Properties
    {
        _Water ("Su", Color) = (0.52, 0.82, 0.93, 1)
        _Foam ("Köpük", Color) = (0.95, 0.99, 1, 1)
        _Speed ("Akış (m/sn)", Float) = 3.4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiDoga.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Water, _Foam;
                float _Speed;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv; o.k = v.color.rg;
                return o;
            }
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            // Akış kollara ayrılır (23 Aralık 2026): her kol kendi hızında düşer (ortada 5, kenarda 2,8 m/sn), komşular yumuşakça karışır.
            half3 Lane(float k, float2 uv)
            {
                float sp = _Speed * lerp(1.45, 0.82, saturate(abs(k / 6.0 * 2.0 - 1.0))) * (0.92 + 0.16 * frac(sin(k * 91.7) * 47.3));
                float y = uv.y - _Time.y * sp; return SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(uv.x * 0.62 + k * 0.173, y * 0.052 + k * 0.31)).rgb;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float u = i.uv.x, wav = (SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(u * 0.4, i.uv.y * 0.05 - _Time.y * 0.11)).r - 0.5) * 0.16;
                float k = (u + wav) * 6.0, k0 = floor(k), f = smoothstep(0.25, 0.75, k - k0);
                half3 q = lerp(Lane(k0, i.uv), Lane(k0 + 1.0, i.uv), f);
                // kol kenarları koyu, ortası açık: tek düz perde değil, yan yana akan teller
                half rope = 1.0 - abs(frac(k) * 2.0 - 1.0), body = q.r * 0.55 + q.g * 0.45;
                half white = smoothstep(0.40, 0.66, body * 0.72 + rope * 0.16 + (q.b - 0.5) * 0.22 + i.k.x * 0.34 + i.k.y * 0.05);
                half3 deep = _Water.rgb * half3(0.42, 0.66, 0.74), col = lerp(lerp(deep, _Water.rgb, smoothstep(0.25, 0.62, body) * 0.75 + rope * 0.25), _Foam.rgb * (0.80 + 0.20 * body), white * 0.90);
                col *= lerp(0.80, 1.0, smoothstep(0.0, 0.22, min(u, 1.0 - u)));
                float side = min(u, 1.0 - u) + (q.g - 0.5) * 0.16 + (SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(u > 0.5 ? 0.7 : 0.2, i.uv.y * 0.10 - _Time.y * 0.30)).g - 0.5) * 0.12;
                float hole = smoothstep(0.30, 0.42, body + rope * 0.10 + i.k.y);      // arada kaya görünen boşluklar
                float a = smoothstep(0.02, 0.10, side) * lerp(0.62, 0.95, white) * lerp(0.62, 1.0, hole) * smoothstep(0.0, 0.25, 1.0 - i.k.y * 0.75);
                [branch] if (_PofiSky.w > 0.5)      // gerçek ışık: dökülen su köpüklü beyaz, aralarında camgöbeği
                {
                    Light l = GetMainLight(); float3 c = lerp(float3(0.13, 0.27, 0.29), float3(0.90, 0.93, 0.94), saturate(white * 0.85 + body * 0.18)) * lerp(0.72, 1.0, smoothstep(0.0, 0.22, min(u, 1.0 - u))) * lerp(0.80, 1.06, rope);
                    return half4(PofiTon(c * (l.color * _PofiSky.z * 0.20 + PofiAmbient(float3(0.0, 0.45, -0.89)))), a);
                }
                return half4(col, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
