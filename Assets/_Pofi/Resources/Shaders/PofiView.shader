// Pencereden görünen ada (26 Aralık 2026): adanın kendisinden çekilmiş manzara (Resources/Nature/view, art/gercekci/pisir/manzara.py). Bakış kayınca manzara da kayar
// (camın arkasında derinlik), denizin pırıltısı kıpırdar, çerçeve dibinde kararır. Işık resmin içindedir: gölge ve güneş hesabı yapılmaz.
Shader "Pofi/View"
{
    Properties { [NoScaleOffset] _BaseMap ("Manzara", 2D) = "white" {} _Span ("Resmin eni, boyu; kayma x, y", Vector) = (3.4, 2.12, 0.74, 0.5) _Mid ("Ufkun yeri (uv)", Vector) = (0.5, 0.47, 0, 0) _Half ("Camın yarı boyu", Float) = 0.64 }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Span, _Mid; float _Half;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; float2 e : TEXCOORD1; };
            Varyings vert(Attributes v)
            {
                Varyings o; float3 w = TransformObjectToWorld(v.positionOS.xyz), m = TransformObjectToWorld(float3(0.0, 0.0, 0.0)), d = m - GetCameraPositionWS();
                o.positionCS = TransformWorldToHClip(w); o.p = v.positionOS.xy; o.e = d.xy / max(d.z, 1.0); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = _Mid.xy + i.p / _Span.xy + clamp(i.e * _Span.zw, -0.32, 0.32); float t = _Time.y;
                float deniz = smoothstep(0.425, 0.36, uv.y) * smoothstep(0.30, 0.46, uv.x + uv.y * 0.25);
                uv += deniz * float2(sin(uv.y * 190.0 + t * 1.3) * 0.0007, sin(uv.x * 46.0 - t * 1.7 + uv.y * 90.0) * 0.0011);
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb; float r = length(i.p) / _Half;
                c *= lerp(1.0, 0.55, smoothstep(0.80, 1.02, r)); c = lerp(c, half3(1.0, 0.97, 0.90), 0.05 + 0.10 * smoothstep(0.5, -0.9, i.p.x / _Half - i.p.y / _Half));      // camda ince ışık
                return half4(c, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
