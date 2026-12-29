// Ufuktaki ada (26 Aralık 2026): adanın denizden çekilmiş resmi (Resources/Nature/isle). Işık resmin içindedir; uzak hava rengini hafifçe açar, dibi suyun pusuna karışır.
// Denizden (Transparent-60) sonra çizilir: deniz derinlik yazmaz, önce çizilse arkasındaki su adanın dibini örterdi.
Shader "Pofi/Isle"
{
    Properties { [NoScaleOffset] _BaseMap ("Ada", 2D) = "white" {} _Air ("Uzak hava", Range(0, 1)) = 0.16 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-55" "IgnoreProjector" = "True" }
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float _Air;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes v) { Varyings o; o.positionCS = TransformObjectToHClip(v.positionOS.xyz); o.uv = v.uv; return o; }
            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, -0.6);
                c.rgb = lerp(c.rgb, half3(0.62, 0.72, 0.80), _Air + 0.14 * smoothstep(0.30, 0.0, i.uv.y)); return c;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
