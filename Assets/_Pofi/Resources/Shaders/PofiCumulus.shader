// Yakındaki gerçek bulut (26 Aralık 2026, görsel yenileme): Bulut Basamakları'nın bulut denizi, Süzülüş'te içinden geçilen kümeler, zirvenin halkası.
// Kart hep kameraya döner. Doku (Nature/cumulus, art/gercekci/pisir/bulut.py) bulutun üç boyutlu yoğunluğundan pişmiş ışıktır: r sağdan, g yukarıdan, b soldan
// gelen ışık, a örtücülük. Güneş ekranda neredeyse o yönün payı alınır; güneşe karşı bakınca kenar gümüşlenir. uv2: bulutun ortasından kartın köşesi.
Shader "Pofi/Cumulus"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Bulut ışığı", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "IgnoreProjector" = "True" "DisableBatching" = "True" }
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
            #pragma multi_compile_fragment _ _POFI_OZEL
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PofiDoga.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 corner : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float4 lit : TEXCOORD2; float back : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o; float3 at = TransformObjectToWorld(v.positionOS.xyz), eye = GetCameraPositionWS() - at; float m = max(length(eye), 0.01); eye /= m;
                float3 right = normalize(cross(eye, float3(0.0, 1.0, 0.0)) + float3(0.0001, 0.0, 0.0)), up = normalize(cross(right, eye)); up = normalize(lerp(up, float3(0.0, 1.0, 0.0), 0.5));
                float sx = length(TransformObjectToWorldDir(float3(1.0, 0.0, 0.0), false)), sy = length(TransformObjectToWorldDir(float3(0.0, 1.0, 0.0), false));
                float3 L = GetMainLight().direction;
                // güneşin ekrandaki yeri; önden vuran ışık üç yöne pay edilir
                float r = dot(L, right), u = dot(L, up), f = saturate(dot(L, eye)); o.lit = float4(saturate(r) + f * 0.42, saturate(u) + f * 0.34, saturate(-r) + f * 0.42, smoothstep(0.8, 3.4, m / max(sx, 0.3))); o.back = saturate(-dot(L, eye));
                o.positionWS = at + right * (v.corner.x * sx) + up * (v.corner.y * sy); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = v.uv; return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); t.rgb = t.rgb * 0.85 + 0.10; float a = t.a * i.lit.w;
                float3 sun = GetMainLight().color * _PofiSky.z; float k = dot(t.rgb, i.lit.xyz), rim = i.back * i.back * t.a * (1.0 - t.a) * 3.2;
                float3 col = sun * (k * 0.42 + rim * 0.5) + PofiAmbient(float3(0.0, 0.45, 0.0)) * (0.36 + 0.62 * t.g);
                return half4(PofiTon(PofiAir(col, i.positionWS)) * a, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
