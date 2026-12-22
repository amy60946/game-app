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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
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
            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float fall = i.uv.y - _Time.y * _Speed;
                float strands = Noise(float2(i.uv.x * 11.0, fall * 0.55)) * 0.6 + Noise(float2(i.uv.x * 26.0, fall * 0.95 + 7.0)) * 0.4;
                float clump = Noise(float2(i.uv.x * 4.0 + 3.0, fall * 0.32));
                float white = smoothstep(0.48, 0.68, strands * 0.7 + clump * 0.3 + i.k.x * 0.22 + i.k.y * 0.12);
                float3 col = lerp(_Water.rgb * (0.86 + 0.18 * clump), _Foam.rgb, white * 0.85);
                float side = min(i.uv.x, 1.0 - i.uv.x) + (Noise(float2(i.uv.x > 0.5 ? 9.0 : 2.0, fall * 0.7)) - 0.5) * 0.12;
                float a = smoothstep(0.02, 0.12, side) * lerp(0.72, 0.96, white) * smoothstep(0.0, 0.25, 1.0 - i.k.y * 0.75);
                return half4(col, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
