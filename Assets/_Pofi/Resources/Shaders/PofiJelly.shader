// Denizanası (26 Aralık 2026): saydam çan, dört at nalı bez, kenar kanalları, fırfırlı ağız kolları ve ince dokunaçlar.
// Ağ art/gercekci/model/denizince.py: uv = (çevre 0..1, boy 0..1), uv2 = (nabız payı: tepe 0, kenar 1, dokunaç ucu 2; parça: 0 çan üstü, 1 çan altı, 2 ağız kolu, 3 dokunaç).
// Çan nabız gibi kasılır, kollar ve dokunaçlar gecikmeyle izler. Işığı geçirir: güneş arkasındaysa içi aydınlanır, kenarı koyulaşır.
Shader "Pofi/Jelly"
{
    Properties
    {
        [MainTexture] _BaseMap ("Doku (yedek)", 2D) = "white" {}
        [MainColor] _BaseColor ("Renk", Color) = (1, 1, 1, 1)
        _Tint ("Çanın rengi", Color) = (0.80, 0.42, 0.62, 1)
        _Tint2 ("Kolların rengi", Color) = (0.95, 0.62, 0.66, 1)
        _Pale ("Solgun", Range(0, 1)) = 0
        _Pulse ("Nabız hızı", Float) = 2.3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" "IgnoreProjector" = "True" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #define _POFI_OZEL 1      // yalnız özel sahnelerde kullanılır
            #include "PofiDoga.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float4 _Tint;
                float4 _Tint2;
                float _Pale;
                float _Pulse;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; float3 n : TEXCOORD2; float3 w : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o; float3 p = v.positionOS.xyz; float3 yer = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float k = v.uv2.x, t = _Time.y * _Pulse + yer.x * 1.7 + yer.z * 2.3, kas = 0.5 + 0.5 * sin(t - k * 1.25); kas = kas * kas * (3.0 - 2.0 * kas);
                float pay = min(k, 1.0); pay *= pay; float sag = max(k - 1.0, 0.0);
                p.xz *= 1.0 - 0.24 * kas * pay * (1.0 - 0.45 * sag); p.y += 0.05 * kas * (1.0 - pay) - 0.035 * kas * pay;
                float aci = v.uv.x * 6.2832; p.xz += sag * float2(sin(t * 0.43 - k * 2.6 + aci), cos(t * 0.37 - k * 2.2 + aci * 1.3)) * 0.075; p.y += sag * 0.05 * sin(t - k * 2.0);
                o.w = TransformObjectToWorld(p); o.positionCS = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv; o.k = v.uv2; return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos.xyz - i.w), n = normalize(i.n); float nv = abs(dot(n, V)), kenar = pow(1.0 - nv, 2.4), k = i.k.x; int parca = (int)(i.k.y + 0.5);
                float3 renk; float ort;
                if (parca < 2)
                {
                    float a = i.uv.x * 6.2832, r = min(k, 1.0); float2 q = float2(cos(a), sin(a)) * r;
                    // dört at nalı bez, içten dışa açık
                    float2 m = abs(q) - 0.265; float d = length(m), nal = smoothstep(0.055, 0.02, abs(d - 0.125)) * smoothstep(-0.09, 0.02, dot(m, float2(-0.7071, -0.7071)) + 0.085);
                    float kanal = pow(abs(cos(a * 16.0)), 18.0) * smoothstep(0.36, 0.60, r) * 0.5 + pow(abs(cos(a * 48.0 + sin(r * 21.0) * 0.6)), 8.0) * smoothstep(0.62, 0.80, r) * 0.22, bant = smoothstep(0.90, 0.985, r), benek = smoothstep(0.60, 0.78, PofiG(q * 4.5 + 7.0)) * (1.0 - r);
                    renk = lerp(_Tint.rgb, _Tint2.rgb, 0.25 * r + 0.5 * kanal); renk = lerp(renk, _Tint2.rgb * float3(1.0, 0.72, 0.85), nal); renk = lerp(renk, _Tint.rgb * 0.7, bant * 0.6);
                    ort = parca == 0 ? 0.16 + 0.62 * kenar + 0.40 * kanal + 0.45 * bant + 0.12 * benek : 0.08 + 0.18 * kenar + 0.62 * nal;
                }
                else if (parca == 2) { float kat = abs(i.uv.x * 2.0 - 1.0); renk = lerp(_Tint2.rgb, _Tint.rgb, kat * 0.6); ort = (0.42 + 0.30 * kenar + 0.20 * kat) * smoothstep(1.0, 0.80, i.uv.y); }
                else { renk = _Tint.rgb * 0.95; ort = (0.50 + 0.25 * pow(abs(sin(i.uv.y * 60.0)), 6.0)) * (1.0 - 0.75 * i.uv.y); }
                renk = lerp(renk, dot(renk, float3(0.3, 0.5, 0.2)) * float3(0.92, 1.0, 1.05), saturate(_Pale)) * _BaseColor.rgb;

                Light l = GetMainLight(); float3 L = l.direction, isik = l.color, H = normalize(L + V); [branch] if (_PofiDip.w > 0.5) isik *= PofiDipIsik(i.w, L, 1.0);
                float3 amb = _PofiSky.w > 0.5 ? PofiAmbient(n) : max(SampleSH(n), 0.0); float arka = pow(saturate(dot(-V, L) * 0.5 + 0.5), 3.0);
                float3 c = renk * (amb * 1.25 + isik * (0.20 + 0.22 * saturate(dot(n, L) * 0.5 + 0.5) + 0.55 * arka)); float3 par = isik * pow(saturate(abs(dot(n, H))), 90.0) * (parca == 0 ? 0.55 : 0.08);
                ort = saturate(ort); [branch] if (_PofiDip.w > 0.5) c = PofiDipHava(c, i.w);
                return half4(c * ort + par, ort);
            }
            ENDHLSL
        }
    }
}
