#ifndef POFI_STAGE_INCLUDED
#define POFI_STAGE_INCLUDED
// Hikâye filmi: oyuncuların önündeki uzun otlar kısalır (yüzler otun arkasında kalmasın). _PofiStage: xyz sahne ortası, w yarıçap (0 = kapalı); _PofiStageDir: kamera yönü (xz).
float4 _PofiStage;
float4 _PofiStageDir;
float StageTrim(float3 w)
{
    if (_PofiStage.w <= 0.0) return w.y;
    float2 d = w.xz - _PofiStage.xz;
    float in01 = saturate((_PofiStage.w - length(d)) * 1.2) * saturate((dot(d, _PofiStageDir.xy) + 1.1) * 2.0);
    float2 c = floor(w.xz * 3.0);
    float top = _PofiStage.y + 0.16 + 0.12 * frac(sin(dot(c, float2(12.9898, 78.233))) * 43758.5453);
    return lerp(w.y, min(w.y, top), in01);
}
#endif
