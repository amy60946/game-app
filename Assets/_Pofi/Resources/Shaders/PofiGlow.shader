// Yumuşak ışık lekesi / halka (URP, toplamalı, çift yüzlü): kazanım efektlerinde (XP yıldızı, Güneş Taşı, parıltı) pete akan
// ışık ve petin parlaması. Dörtgenin uv'sinden daire: _Ring 0 = ortası dolu leke, 1 = ince halka (_Radius çevresinde).
Shader "Pofi/Glow"
{
    Properties
    {
        _Color ("Renk", Color) = (1, 0.85, 0.3, 1)
        _Intensity ("Parlaklık", Float) = 1
        _Ring ("Halka (0 leke, 1 halka)", Float) = 0
        _Radius ("Halka yarıçapı (0..1)", Float) = 0.7
        _Pull ("Derinlik payı (metre, kameraya doğru)", Float) = 0
        _Lift ("Yerden yüksekliği (metre): leke zemine doğru söner", Float) = 1000
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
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
                float _Intensity, _Ring, _Radius, _Pull, _Lift;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float above : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                if (_Pull > 0.0)
                {
                    float3 to = _WorldSpaceCameraPos.xyz - ws;
                    float d = length(to);
                    float4 n = TransformWorldToHClip(ws + to / max(d, 0.01) * min(_Pull, d * 0.6));
                    o.positionCS.z = n.z / n.w * o.positionCS.w;
                }
                o.uv = v.uv;
                o.above = (ws.y - TransformObjectToWorld(float3(0.0, 0.0, 0.0)).y + _Lift) / (_Lift * 0.9);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv * 2.0 - 1.0);
                float blob = saturate(1.0 - r); blob *= blob;
                float d = (r - _Radius) / 0.09;
                float ring = exp(-d * d) * step(r, 1.0);
                float a = lerp(blob, ring, saturate(_Ring)) * _Intensity * smoothstep(0.0, 1.0, i.above);
                return half4(_Color.rgb * a, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
