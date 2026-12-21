// Işık huzmesi (URP, toplamalı): Fener Nöbeti'nin deniz feneri ışını, Kristal Işığı'nın ışınları, Mercan Koyu'nda ışık sütunu.
// Koni/silindir ağında kenar yumuşar (bakış açısına göre), uv.y boyunca söner, içinde yavaş toz dalgası akar.
Shader "Pofi/Beam"
{
    Properties
    {
        _Color ("Renk", Color) = (1, 0.9, 0.6, 1)
        _Intensity ("Parlaklık", Float) = 0.5
        _Soft ("Kenar yumuşaklığı", Float) = 2
        _Fade ("Uca doğru sönme (0..1)", Float) = 0.8
        _Dust ("Toz dalgası", Float) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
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
                float _Intensity, _Soft, _Fade, _Dust;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 viewWS : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetCameraPositionWS() - w;
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float dist = length(i.viewWS);
                float facing = abs(dot(normalize(i.normalWS), i.viewWS / max(dist, 0.001)));
                float a = pow(saturate(facing), _Soft) * lerp(1.0, 1.0 - i.uv.y, _Fade) * _Intensity;
                a *= 1.0 + _Dust * sin(i.uv.y * 18.0 - _Time.y * 1.3 + sin(i.uv.x * 25.0 + _Time.y * 0.7) * 1.5);
                a *= saturate(dist * 0.35 - 0.2);                 // kameranın burnunda beyaz perde olmasın
                return half4(_Color.rgb * max(a, 0.0), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
