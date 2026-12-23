// Canlı portre (23 Aralık 2026): karakter ayrı bir kamerayla saydam dokuya çizilir; kenar yumuşatması zemini siyahla karıştırdığı
// için renkler "önceden çarpılmış" gelir. Bu gölgelendirici onu doğru karıştırır (koyu saçak kalmaz) ve alt kenarı yumuşakça
// söndürür: gövde yaprakların arkasında kaybolur, düz kesik çizgisi görünmez.
Shader "Pofi/UIPortrait"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Fade ("Bottom Fade", Float) = 0.12
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off Lighting Off ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct A { float4 v : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; fixed4 c : COLOR; float2 uv : TEXCOORD0; };
            sampler2D _MainTex; fixed4 _Color; float _Fade;
            V vert(A i) { V o; o.p = UnityObjectToClipPos(i.v); o.c = i.c * _Color; o.uv = i.uv; return o; }
            fixed4 frag(V i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                float a = i.c.a * smoothstep(0.0, max(0.001, _Fade), i.uv.y);
                t.rgb *= i.c.rgb;
                return t * a;
            }
            ENDCG
        }
    }
}
