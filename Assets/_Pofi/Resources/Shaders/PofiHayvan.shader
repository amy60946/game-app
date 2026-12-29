// Gerçekçi hayvanlar (26 Aralık 2026; kaplumbağa, martı, kelebek; World/FaunaRig). Işık adanın ışığı (PofiDoga). Tüyün kenarı dokunun saydamlığından
// kesilir, kelebeğin kanadı burada çırpar. Dünya konumu ve zaman hesapları float: half iPhone'da (Metal) derlenmiyor ya da titriyor.
Shader "Pofi/Hayvan"
{
    Properties
    {
        [MainTexture] _BaseMap ("Renk (saydamlık: tüyün kenarı)", 2D) = "white" {}
        _Yuzey ("Yüzey (RG kabartma, B pürüz, A kuytu)", 2D) = "gray" {}
        _Kes ("Kenar eşiği (0: kesme yok)", Float) = 0
        _Kabartma ("Kabartmanın gücü", Float) = 1
        _Isik ("Arkadan süzülen ışık", Float) = 0
        _Boya ("Kanadın rengi (saydamlık: ne kadar)", Color) = (1, 1, 1, 0)
        _Kanat ("1: kelebek (UV2: x menteşeden yana, y arka kanat)", Float) = 0
        _Flap ("Kelebek: 1 uçar, 0 konmuş", Float) = 1
        _Seed ("Kelebek: kendi zamanı", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Çizilmeyen yüz", Float) = 2
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _Boya;
        float _Kes;
        float _Kabartma;
        float _Isik;
        float _Kanat;
        float _Flap;
        float _Seed;
        float _Cull;
    CBUFFER_END
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

    // kelebek (nesne uzayı: y yukarı, z ileri): kanat menteşesinde döner, arka kanat önü geriden izler; arada çırpmadan süzülür, konunca kanatları kapanır
    void Kanat(inout float3 p, inout float3 n, float2 k)
    {
        if (_Kanat < 0.5) return;
        float t = _Time.y + _Seed * 1.7, gec = k.y * 0.55, suz = smoothstep(0.35, 0.85, sin(t * 1.9 + _Seed));
        float ucus = 0.30 + (1.0 - suz * 0.88) * 0.92 * sin(t * 34.0 - gec), kon = 1.36 - 0.80 * smoothstep(0.25, 1.0, sin(t * 0.8 + _Seed * 2.0)) - k.y * 0.05;
        float a = lerp(kon, ucus * (1.0 - 0.10 * k.y), saturate(_Flap)), govde = -0.055 * (1.0 - suz * 0.88) * sin(t * 34.0) * saturate(_Flap);
        if (abs(k.x) > 0.0001)
        {
            float yan = p.x < 0.0 ? -1.0 : 1.0, s = sin(a) * yan, c = cos(a), x = p.x - yan * 0.055;
            p = float3(x * c - p.y * s + yan * 0.055, x * s + p.y * c, p.z); n = float3(n.x * c - n.y * s, n.x * s + n.y * c, n.z);
        }
        p.y += govde;
    }
    void Kenar(float2 uv) { if (_Kes > 0.001) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a - _Kes); }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "HayvanForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiHaze.hlsl"
            #include "PofiDoga.hlsl"
            TEXTURE2D(_Yuzey); SAMPLER(sampler_Yuzey);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 tangentWS : TEXCOORD2; float2 uv : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o; float3 p = v.positionOS.xyz, n = v.normalOS; Kanat(p, n, v.uv2);
                o.positionWS = TransformObjectToWorld(p); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(n);
                float3 yer = v.positionOS.xyz, teg = v.tangentOS.xyz; Kanat(yer, teg, v.uv2);      // kabartmanın yönü de kanatla döner
                o.tangentWS = float4(TransformObjectToWorldDir(teg), v.tangentOS.w * GetOddNegativeScale()); o.uv = v.uv; return o;
            }

            float4 frag(Varyings i, FRONT_FACE_TYPE yuz : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float4 ham = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); if (_Kes > 0.001) clip(ham.a - _Kes);
                float4 y = SAMPLE_TEXTURE2D(_Yuzey, sampler_Yuzey, i.uv); float3 renk = ham.rgb;
                float ust = max(renk.r, max(renk.g, renk.b)), doy = saturate((ust - min(renk.r, min(renk.g, renk.b))) * 4.0 - 0.15); renk = lerp(renk, _Boya.rgb * ust, doy * _Boya.a);
                float3 n = normalize(i.normalWS), t = normalize(i.tangentWS.xyz + 1e-5), b = cross(n, t) * i.tangentWS.w; float2 e = (y.xy * 2.0 - 1.0) * _Kabartma;
                n = normalize(t * e.x + b * e.y + n * sqrt(saturate(1.0 - dot(e, e)) + 0.02)) * (IS_FRONT_VFACE(yuz, 1.0, -1.0));
                Light g = GetMainLight(TransformWorldToShadowCoord(i.positionWS)); float3 isik = g.color, yon = g.direction; float golge = g.shadowAttenuation;
                [branch] if (_PofiSky.w > 0.5) return float4(PofiReal(renk, n, i.positionWS, clamp(y.b, 0.22, 1.0), 0.04, _Isik, lerp(0.45, 1.0, y.a), isik, yon, golge), 1.0);
                float3 c = renk * (SampleSH(n) * lerp(0.5, 1.0, y.a) + isik * saturate(dot(n, yon) * 0.85 + 0.15) * golge); return float4(PofiHaze(c, i.positionWS), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v)
            {
                Varyings o; float3 p = v.positionOS.xyz, n = v.normalOS; Kanat(p, n, v.uv2); float3 ws = TransformObjectToWorld(p), nws = TransformObjectToWorldNormal(n);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 yon = normalize(_LightPosition - ws);
            #else
                float3 yon = _LightDirection;
            #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nws, yon));
            #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
            #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = cs; o.uv = v.uv; return o;
            }
            float4 frag(Varyings i) : SV_Target { Kenar(i.uv); return float4(0.0, 0.0, 0.0, 0.0); }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; float3 p = v.positionOS.xyz, n = v.normalOS; Kanat(p, n, v.uv2); o.positionCS = TransformObjectToHClip(p); o.uv = v.uv; return o; }
            float frag(Varyings i) : SV_Target { Kenar(i.uv); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings vert(Attributes v) { Varyings o; float3 p = v.positionOS.xyz, n = v.normalOS; Kanat(p, n, v.uv2); o.positionCS = TransformObjectToHClip(p); o.normalWS = TransformObjectToWorldNormal(n); o.uv = v.uv; return o; }
            float4 frag(Varyings i) : SV_Target { Kenar(i.uv); return float4(NormalizeNormalPerPixel(i.normalWS), 0.0); }
            ENDHLSL
        }
    }
    FallBack Off
}
