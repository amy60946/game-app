// Gezegen kapısının içi (23 Aralık 2026): dönerek derinleşen ışık tüneli. Kutupsal uzayda üç gürültü katı farklı hızda akar (yakın kat
// hızlı, uzak kat yavaş: derinlik), sarmal kollar altın rengi parlar, ortada gidilecek gezegen durur. Ortası hiç kararmaz.
// _Lit: Okti yaklaştıkça canlanır; _Ripple: "Gir"de yüzey dalgalanır; _Full: tüm ekranı kaplayan geçiş tüneli.
Shader "Pofi/Portal"
{
    Properties
    {
        [NoScaleOffset] _Dunya ("Dünya resmi", 2D) = "black" {}
        _Resim ("Resim var", Range(0, 1)) = 0
        _Lit ("Canlılık", Range(0, 1)) = 0
        _Ripple ("Dalga", Range(0, 1)) = 0
        _Full ("Tüm ekran", Range(0, 1)) = 0
        _Fade ("Saydamlık", Range(0, 1)) = 1
        _Aspect ("En / boy", Float) = 1
        _Zoom ("Gezegene yaklaşma", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-60" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            // LightMode etiketi yok: aynı geçiş hem dünyada (URP) hem arayüzde (geçiş tüneli) çizilir
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Resim;
                half _Lit;
                half _Ripple;
                half _Full;
                half _Fade;
                float _Aspect;
                half _Zoom;
            CBUFFER_END
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);
            TEXTURE2D(_Dunya); SAMPLER(sampler_Dunya);
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; return o; }
            half3 N(float2 p) { return SAMPLE_TEXTURE2D_LOD(_PofiNoise, sampler_PofiNoise, p, 0.0).rgb; }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0; p.x *= _Aspect;
                float r = length(p) * lerp(1.0, 0.62, _Full), t = _Time.y * lerp(0.55, 1.15, _Lit);
                r += _Ripple * 0.10 * sin(r * 26.0 - _Time.y * 13.0) * (1.0 - r);
                float a = atan2(p.y, p.x) / 6.2831853;                       // -0,5 … 0,5; tam sayı katları dikişsiz
                float z = 0.34 / (r + 0.10);                                   // derinlik: ortaya doğru uzar
                half3 n1 = N(float2(a * 2.0 + z * 0.10 + t * 0.020, z * 0.30 + t * 0.10)), n2 = N(float2(a * 4.0 - z * 0.16 + t * 0.045, z * 0.55 + t * 0.21)), n3 = N(float2(a * 8.0 + z * 0.22, z * 0.9 + t * 0.36));
                half cloud = n1.r * 0.55 + n2.g * 0.30 + n3.b * 0.15;
                half arm = 0.5 + 0.5 * sin((a * 3.0 + z * 0.62 + t * 0.34 + (n1.g - 0.5) * 0.7) * 6.2831853); arm *= arm;
                half3 deep = half3(0.030, 0.045, 0.210), blue = half3(0.055, 0.270, 0.640), aqua = half3(0.150, 0.720, 0.760), gold = half3(1.000, 0.640, 0.190), rose = half3(0.620, 0.160, 0.480);
                half3 c = lerp(deep, blue, smoothstep(0.25, 0.62, cloud)); c = lerp(c, rose, smoothstep(0.52, 0.80, n2.r) * 0.45);
                c = lerp(c, aqua, arm * smoothstep(0.34, 0.66, cloud) * 0.95);
                c += gold * pow(arm, 5.0) * smoothstep(0.44, 0.78, n2.b) * lerp(0.55, 1.25, _Lit);
                // akan yıldızlar: açıya göre kulvar, her kulvarda dışa süzülen kısa çizgi
                float lane = floor((a + 0.5) * 54.0), h = frac(sin(lane * 91.7) * 4375.5), s = frac(z * 0.22 + t * (0.10 + 0.16 * h) + h);
                float across = abs(frac((a + 0.5) * 54.0) - 0.5); c += half3(0.86, 0.95, 1.0) * smoothstep(0.30, 0.0, across) * smoothstep(0.045, 0.0, abs(s - 0.5)) * smoothstep(0.10, 0.45, r) * step(0.45, h) * 1.2;
                // uçta aydınlık ve gezegen
                half core = saturate(1.0 - r / 0.46); c += half3(0.62, 0.92, 1.0) * core * core * lerp(0.45, 0.85, _Lit);
                float pr = lerp(0.150, 0.205, _Lit) + _Zoom * 1.6; float2 q = p / pr; float d2 = dot(q, q);
                if (d2 < 1.0)
                {
                    float3 nn = float3(q, sqrt(1.0 - d2)); half3 g = N(float2(nn.x * 0.42 + _Time.y * 0.012, nn.y * 0.42 + 0.2)), w = N(float2(nn.x * 0.9 + _Time.y * 0.02, nn.y * 0.55 + 0.7));
                    half3 land = lerp(half3(0.075, 0.300, 0.620), half3(0.300, 0.560, 0.180), smoothstep(0.50, 0.55, g.r)); land = lerp(land, half3(0.90, 0.95, 1.0), smoothstep(0.58, 0.72, w.g) * 0.85);
                    half lit = saturate(dot(nn, normalize(float3(-0.5, 0.6, 0.62)))) * 1.15 + 0.18; half3 pl = land * lit + half3(0.35, 0.75, 1.0) * pow(1.0 - nn.z, 2.5) * 0.9;
                    pl = lerp(pl, SAMPLE_TEXTURE2D_LOD(_Dunya, sampler_Dunya, q * 0.4525 + 0.5, 1.0).rgb * 1.15 + half3(0.10, 0.24, 0.40) * pow(1.0 - nn.z, 2.0), _Resim);
                    c = lerp(c, pl, smoothstep(1.0, 0.94, d2));
                }
                else c += half3(0.40, 0.80, 1.0) * saturate(1.0 - (sqrt(d2) - 1.0) * 3.2) * 0.55;
                // kenar: taşa değen yerde dalgalanan ince ışık çizgisi
                half edge = 1.0 - _Full, rim = smoothstep(0.80, 0.985, r + (n3.g - 0.5) * 0.10); c = lerp(c, half3(0.70, 0.97, 1.0), rim * edge * 0.75);
                c *= lerp(0.62, 1.0, _Lit);
                half alpha = lerp(smoothstep(1.0, 0.975, length(i.uv * 2.0 - 1.0)), 1.0, _Full) * _Fade;
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
