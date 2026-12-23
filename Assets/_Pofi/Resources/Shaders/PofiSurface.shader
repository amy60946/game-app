// Su yüzeyi alttan (23 Aralık 2026, serbest dalış): tam üstte gökyüzü penceresi, yanlara doğru suyun kendi rengi; kırışan parlak ağ ve ölçülü güneş.
Shader "Pofi/Surface"
{
    Properties
    {
        _Water ("Su", Color) = (0.12, 0.48, 0.58, 1)
        _Sky ("Gök", Color) = (0.72, 0.93, 0.96, 1)
        _Light ("Ağ ışığı", Color) = (0.80, 1.0, 0.94, 1)
        _Rough ("Kırışıklık", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+20" }
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Water, _Sky, _Light;
                float _Rough;
            CBUFFER_END
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            #include "PofiHaze.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o; o.w = TransformObjectToWorld(v.positionOS.xyz); float t = _Time.y; o.w.y += 0.10 * sin(o.w.x * 0.55 + t * 0.9) + 0.07 * sin(o.w.z * 0.8 - t * 1.2); o.positionCS = TransformWorldToHClip(o.w); return o;
            }
            float3 N3(float2 uv) { return SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, uv).rgb; }
            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y; float2 p = i.w.xz; float3 v = normalize(i.w - _WorldSpaceCameraPos.xyz); float3 a = N3(p / 13.0 + float2(t * 0.012, t * 0.008)), b = N3(p / 5.7 - float2(t * 0.019, -t * 0.011) + 0.4);
                float2 g = ((a.rg - 0.5) * 1.3 + (b.gr - 0.5) * 0.8) * _Rough; float up = v.y + dot(normalize(v.xz + 0.0001), g) * 0.42; float win = smoothstep(0.42, 0.78, up);
                float web = pow(saturate(1.0 - abs(a.g - b.g) * 4.2), 6.0); float3 col = lerp(_Water.rgb * (0.86 + 0.5 * a.r), _Sky.rgb, win) + _Light.rgb * web * lerp(0.13, 0.30, win);
                Light l = GetMainLight(); float s = saturate(dot(normalize(v + float3(g.x, 0.0, g.y) * 0.5), l.direction)); col += l.color * (pow(s, 26.0) * 0.30 + pow(s, 140.0) * 0.45);
                return half4(PofiHaze(col, i.w), 1.0);
            }
            ENDHLSL
        }
    }
}
