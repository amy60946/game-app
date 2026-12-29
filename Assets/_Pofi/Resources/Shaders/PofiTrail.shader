// Kanat, yelken ve dalga izi (TrailRenderer): köşe rengi, kenarda yumuşar, içinde akan ince teller.
Shader "Pofi/Trail"
{
    Properties { _Color ("Renk", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+11" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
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
                half4 _Color;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : TEXCOORD1; };
            // iz kameranın yanından geçerken söner: 29 Aralık 2026, Halkalı Süzülüş'te kanat izi bir an ekranın yarısını kaplıyordu
            Varyings vert(Attributes v) { Varyings o; float3 w = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(w); o.uv = v.uv; o.color = v.color; o.color.a *= smoothstep(1.5, 5.0, distance(w, _WorldSpaceCameraPos)); return o; }
            half4 frag(Varyings i) : SV_Target
            {
                float y = abs(i.uv.y * 2.0 - 1.0); half s = smoothstep(1.0, 0.25, y) * (0.80 + 0.20 * sin(i.uv.y * 19.0 + i.uv.x * 9.0 - _Time.y * 5.0)); half4 c = i.color * _Color;
                return half4(lerp(c.rgb, half3(1, 1, 1), smoothstep(0.45, 0.0, y) * 0.35), c.a * s);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
