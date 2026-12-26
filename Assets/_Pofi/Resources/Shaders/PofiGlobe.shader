// Ay'dan görünen Dünya (26 Aralık 2026): Resources/Nature/dunya resmi (art/gercekci/pisir/ay.py), ışığı ve havasının mavi kenarı resmin içindedir.
Shader "Pofi/Globe"
{
    Properties { [NoScaleOffset] _BaseMap ("Resim", 2D) = "black" {} _Power ("Güç", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float _Power;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; return o; }
            half4 frag(Varyings i) : SV_Target { half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); return half4(c.rgb * _Power, c.a); }
            ENDHLSL
        }
    }
    FallBack Off
}
