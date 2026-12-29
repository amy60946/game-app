// Kelebek (22 Aralık 2026, World/Butterflies): kanat çırpma köşe gölgelendiricisinde, desen kodla (dokusuz). uv.x = kanatta gövdeden uzaklık
// (−1 sol, 1 sağ, 0 gövde), uv.y = ön (1) / arka (0) kanat. _Flap: 0 kanatlar yavaşça açılıp kapanır (konmuş), 1 uçuyor.
Shader "Pofi/Flutter"
{
    Properties
    {
        _ColorA ("İç renk", Color) = (1, 0.78, 0.30, 1)
        _ColorB ("Kenar rengi", Color) = (0.36, 0.20, 0.12, 1)
        _Flap ("Çırpma", Range(0, 1)) = 1
        _Seed ("Tohum", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _POFI_OZEL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiDoga.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ColorA, _ColorB;
                float _Flap, _Seed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half lit : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o; float3 p = v.positionOS.xyz; float t = _Time.y + _Seed;
                float fast = 0.25 + 1.0 * sin(t * 26.0), slow = 0.75 + 0.55 * sin(t * 1.7);
                float a = lerp(slow, fast, _Flap) * (v.uv.y > 0.5 ? 1.0 : 0.86);
                float s = sign(v.uv.x), r = abs(p.x);
                if (abs(v.uv.x) > 0.01) { p.x = s * r * cos(a); p.y += r * sin(a); }
                p.y += _Flap * 0.012 * sin(t * 26.0 + 1.2);
                float3 w = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(w); o.uv = v.uv;
                o.lit = 0.72 + 0.28 * abs(cos(a));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float x = abs(i.uv.x);
                half3 c = lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(0.62, 0.80, x));
                c = lerp(c, half3(1.0, 0.98, 0.92), smoothstep(0.045, 0.03, length(float2(x - 0.88, frac(i.uv.y * 3.0) * 0.3 - 0.15))));   // kenarda açık benekler
                c = lerp(_ColorB.rgb, c, smoothstep(0.02, 0.10, x));
                Light l = GetMainLight();
                [branch] if (_PofiSky.w > 0.5) return half4(PofiTon(c * (l.color * _PofiSky.z * (0.10 + 0.24 * i.lit) + PofiAmbient(float3(0.0, 1.0, 0.0)))), 1);
                return half4(c * (l.color * 0.62 * i.lit + 0.36), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
