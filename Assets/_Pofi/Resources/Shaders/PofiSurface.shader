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
            #define _POFI_OZEL 1      // yalnız özel sahnelerde kullanılır
            #include "PofiDoga.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 w : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o; o.w = TransformObjectToWorld(v.positionOS.xyz); float t = _Time.y; o.w.y += 0.10 * sin(o.w.x * 0.55 + t * 0.9) + 0.07 * sin(o.w.z * 0.8 - t * 1.2); o.positionCS = TransformWorldToHClip(o.w); return o;
            }
            float3 N3(float2 uv) { return SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, uv).rgb; }
            float2 Egim(float2 p)
            {
                float t = _Time.y; float3 a = N3(p / 17.0 + float2(t * 0.016, t * 0.010)), b = N3(p / 7.3 - float2(t * 0.024, -t * 0.015) + 0.4), c = N3(p / 2.6 + float2(-t * 0.040, t * 0.052) + 0.7);
                return ((a.rg - 0.5) * 1.5 + (b.gb - 0.5) * 1.1 + (c.br - 0.5) * 0.55) * _Rough;
            }
            // alttan bakınca: başın üstünde kırılan gökyüzü penceresi, dışında su yüzü dibi yansıtır (tam yansıma); dalgalar sınırı kıvırır
            half4 Gercek(Varyings i)
            {
                float3 e = i.w - _WorldSpaceCameraPos.xyz; float m = length(e); float3 v = e / max(m, 0.001); float2 g = Egim(i.w.xz) * saturate(1.35 - m * 0.018); float3 n = normalize(float3(g.x, -1.0, g.y)); float c = max(dot(-v, n), 0.02);
                float k = 1.0 - 1.333 * 1.333 * (1.0 - c * c), pencere = smoothstep(-0.10, 0.16, k); float3 r = normalize(1.333 * v + (1.333 * c - sqrt(max(k, 0.0))) * n), yan = reflect(v, n);
                float3 gok = PofiGokResmi(float3(r.x, max(r.y, 0.03), r.z), 2.5) * float3(0.86, 1.0, 1.0) * 1.25, dip = PofiDipRenk(float3(yan.x, clamp(yan.y, -0.45, 0.0), yan.z)) * 1.25; Light l = GetMainLight();
                float s = saturate(dot(r, l.direction)); gok += l.color * _PofiSky.z * (pow(s, 90.0) * 0.55 + pow(s, 900.0) * 3.5);
                float ag = SAMPLE_TEXTURE2D(_PofiCaustic, sampler_PofiCaustic, i.w.xz * 0.115 + g * 0.05 + _Time.y * 0.012).r; dip += _PofiDip.rgb * ag * 1.6;
                float3 col = lerp(dip, gok, pencere * (1.0 - 0.75 * pow(1.0 - c, 4.0))) + _PofiDip.rgb * 0.9 * exp(-k * k * 90.0);      // sınırda ince parlak halka
                return half4(PofiTon(PofiDipHava(col, i.w)), 1.0);
            }
            half4 frag(Varyings i) : SV_Target
            {
                [branch] if (_PofiDip.w > 0.5) return Gercek(i);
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
