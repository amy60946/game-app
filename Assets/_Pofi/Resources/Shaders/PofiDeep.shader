// Su altının zemini ve yarı (23 Aralık 2026, serbest dalış): düzlükte kum dalgacıkları, dik yüzde adanın katmanlı kayası (yosun tutmuş), üstünde kıpırdayan güneş ağı.
// Derine indikçe ışık azalır, uzak yer suyun rengine karışır (PofiHaze). Gürültü ortak dokudan.
Shader "Pofi/Deep"
{
    Properties
    {
        _Sand ("Kum", Color) = (0.93, 0.84, 0.62, 1)
        _Shade ("Kum gölgesi", Color) = (0.42, 0.66, 0.62, 1)
        _Moss ("Yosun", Color) = (0.20, 0.42, 0.24, 1)
        _Top ("Yüzey yüksekliği (dünya) ve derinlik", Vector) = (10, 10, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Sand, _Shade, _Moss, _Top;
            CBUFFER_END
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            #include "PofiRock.hlsl"
            #include "PofiHaze.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            Varyings vert(Attributes v) { Varyings o; o.w = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.normalOS); return o; }

            float3 N3(float2 uv) { return SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, uv).rgb; }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y; float2 p = i.w.xz; float3 n = normalize(i.n); float3 big = N3(p / 23.0), mid = N3(p / 6.1 + 0.3), fine = N3(p / 1.7);
                // kum: rüzgâr değil akıntı dalgacığı; çizgiler kıvrılır, çukurlarda ince kırıntı toplanır
                float ridge = sin((p.y + (big.r - 0.5) * 9.0 + (mid.g - 0.5) * 1.3) * 7.5 + p.x * 1.1) * 0.5 + 0.5; ridge = ridge * ridge;
                float3 sand = lerp(_Shade.rgb, _Sand.rgb, saturate(0.25 + big.r * 0.75 + ridge * 0.22)) * (0.86 + 0.22 * fine.b); sand = lerp(sand, _Moss.rgb * (0.8 + 0.6 * mid.b), smoothstep(0.56, 0.72, big.g * 0.6 + mid.r * 0.45) * 0.55);
                // kaya: iki dik izdüşüm
                half g1, g2; half2 t1, t2; float dip = p.x * 0.07 + p.y * 0.05; float3 a = abs(n); float wx = a.x / max(0.001, a.x + a.z); half3 rx = RockSide(i.w.y, p.y, dip, 1.1, g1, t1), rz = RockSide(i.w.y, p.x, dip, 1.1, g2, t2);
                float3 rock = lerp(rz, rx, wx) * float3(1.15, 1.45, 1.40); rock *= 1.0 - 0.55 * lerp(g2, g1, wx); rock = lerp(rock, _Moss.rgb * (0.7 + 0.7 * fine.g), smoothstep(0.45, 0.68, mid.g + n.y * 0.35) * 0.6);
                float flat01 = smoothstep(0.62, 0.86, n.y + (mid.b - 0.5) * 0.18); float3 col = lerp(rock, sand, flat01);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float lit = saturate(dot(n, l.direction) * 0.75 + 0.25) * lerp(0.45, 1.0, l.shadowAttenuation); float up = saturate((i.w.y - _Top.x + _Top.y) / _Top.y);
                // güneş ağı: iki kayan gürültünün eşitlendiği ince çizgiler
                float c1 = N3(p / 7.0 + float2(t * 0.021, t * 0.013)).g, c2 = N3(p / 5.3 - float2(t * 0.017, t * 0.026) + 0.37).g; float web = pow(saturate(1.0 - abs(c1 - c2) * 5.0), 7.0) * saturate(n.y + 0.15);
                float3 sh = SampleSH(n); col = col * (sh * 0.95 + l.color * lit * lerp(0.55, 0.95, up)) + float3(0.55, 0.85, 0.72) * web * lerp(0.10, 0.34, up) * lerp(0.4, 1.0, l.shadowAttenuation);
                return half4(PofiHaze(col, i.w), 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Sand, _Shade, _Moss, _Top;
            CBUFFER_END
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
