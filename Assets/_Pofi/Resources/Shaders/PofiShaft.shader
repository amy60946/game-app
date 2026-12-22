// Orman ışığı (22 Aralık 2026; World/ForestLight): yaprakların arasından süzülen yumuşak ışık demetleri ve havada gezen polen.
// İkisi de tek ağ, konum köşe gölgelendiricisinde: _Kind 0 demet (güneş ekseni çevresinde kameraya döner), 1 polen (kamera çevresindeki
// kutuda sarmalanır). Ölçülü: ekran parlamaz (kullanıcı uyarısı), bakışa ve uzaklığa göre söner.
Shader "Pofi/Shaft"
{
    Properties
    {
        _Color ("Renk", Color) = (1, 0.93, 0.70, 1)
        _Power ("Güç", Float) = 0.14
        _Kind ("0 demet, 1 polen, 2 sis", Float) = 0
        [HideInInspector] _Dst ("Karışım", Float) = 1
        _FloorY ("Su yüzeyi: polen altına inmez", Float) = -1000
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }
        Blend SrcAlpha [_Dst]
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
                float _Power, _Kind, _FloorY;
            CBUFFER_END
            TEXTURE2D(_PofiNoise); SAMPLER(sampler_PofiNoise);

            // demet: konum = dip noktası; uv = (-1..1, 0..1); k = (boy, yarı en, tohum). Polen: konum = 0..1 tohum, k.z = tohum
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float3 k : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 a : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 cam = _WorldSpaceCameraPos.xyz;
                float t = _Time.y; float3 w; float a;
                if (_Kind < 0.5)
                {
                    float3 at = TransformObjectToWorld(v.positionOS.xyz);
                    float3 ax = normalize(_MainLightPosition.xyz * float3(1.0, 1.35, 1.0) + float3(0.0, 1e-3, 0.0));
                    float3 mid = at + ax * v.k.x * 0.5;
                    float3 side = normalize(cross(ax, cam - mid) + 1e-4);
                    w = at + ax * v.uv.y * v.k.x + side * v.uv.x * v.k.y;
                    float d = distance(cam, mid);
                    a = smoothstep(3.0, 9.0, d) * smoothstep(52.0, 30.0, d) * (0.62 + 0.38 * sin(t * 0.35 + v.k.z * 40.0));
                }
                else if (_Kind > 1.5)
                {
                    // sis şeridi: yere yatık, kameraya döner, ağır ağır kayar
                    float3 at = TransformObjectToWorld(v.positionOS.xyz); at.x += sin(t * 0.07 + v.k.z * 30.0) * 1.2; at.z += cos(t * 0.06 + v.k.z * 17.0) * 1.2;
                    float3 to = cam - at; float3 side = normalize(cross(float3(0, 1, 0), to) + 1e-4);
                    w = at + side * v.uv.x * v.k.x + float3(0, 1, 0) * v.uv.y * v.k.y; float d = length(to.xz);
                    a = smoothstep(4.0, 11.0, d) * smoothstep(62.0, 34.0, d) * (0.70 + 0.30 * sin(t * 0.23 + v.k.z * 40.0));
                }
                else
                {
                    const float3 box = float3(16.0, 7.0, 16.0);
                    float3 drift = float3(0.35 * sin(t * 0.13 + v.k.z * 20.0) + t * 0.06, 0.22 * sin(t * 0.31 + v.k.z * 50.0), 0.35 * cos(t * 0.11 + v.k.z * 31.0));
                    float3 c = frac(v.positionOS.xyz + drift / box - cam / box) - 0.5;
                    float3 rel = c * box; w = cam + rel;
                    float d = length(rel);
                    float3 f = normalize(rel), r = normalize(cross(float3(0, 1, 0), f) + float3(1e-4, 0, 0)), u = cross(f, r);
                    w += (r * v.uv.x + u * v.uv.y) * lerp(0.008, 0.020, v.k.x);
                    a = step(_FloorY, w.y) * smoothstep(1.2, 2.6, d) * smoothstep(8.0, 5.0, d) * (0.45 + 0.55 * sin(t * (0.8 + v.k.x) + v.k.z * 90.0));
                }
                o.positionCS = TransformWorldToHClip(w);
                o.uv = v.uv; o.a = float2(a, v.k.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float s;
                if (_Kind < 0.5)
                {
                    float x = i.uv.x, y = i.uv.y;
                    float e = 1.0 - x * x;
                    float streak = 0.70 + 0.30 * sin(x * 9.0 + i.a.y * 60.0) * sin(x * 4.3 + i.a.y * 23.0);
                    s = e * e * streak * smoothstep(0.0, 0.30, y) * smoothstep(1.0, 0.45, y);
                }
                else if (_Kind > 1.5)
                {
                    float x = i.uv.x, y = i.uv.y; float n1 = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(x * 0.11 + i.a.y * 3.7 + _Time.y * 0.004, y * 0.05 + i.a.y)).r, n2 = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(x * 0.09 - _Time.y * 0.006, y * 0.07 + i.a.y * 5.1)).g;
                    float top = 0.55 + 0.45 * n1; s = smoothstep(1.0, 0.35, abs(x)) * smoothstep(0.0, 0.16, y) * smoothstep(top, top * 0.25, y) * (0.45 + 0.9 * n1 * n2 * 2.0);
                }
                else { float r2 = dot(i.uv, i.uv); s = saturate(1.0 - r2); s *= s; }
                return half4(_Color.rgb, saturate(s * i.a.x) * _Power);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
