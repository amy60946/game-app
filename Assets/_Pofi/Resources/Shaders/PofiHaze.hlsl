// Uzak hava (22 Aralık 2026): uzaklaşan ada gökyüzünün mavisine karışır, derinlik duygusu verir. Yalnız adada yürürken açık
// (MapScreen yazar); kuşbakışı haritada, evde ve oyun yerlerinde gücü 0'dır.
#ifndef POFI_HAZE_INCLUDED
#define POFI_HAZE_INCLUDED
float4 _PofiHaze;        // rgb: hava rengi, a: en çok ne kadar karışır
float4 _PofiHazeRange;   // x: başladığı uzaklık (m), y: 1 / yarı yol (m)
float3 PofiHaze(float3 col, float3 ws)
{
    float d = max(0.0, distance(_WorldSpaceCameraPos.xyz, ws) - _PofiHazeRange.x) * _PofiHazeRange.y;
    return lerp(col, _PofiHaze.rgb, _PofiHaze.a * (1.0 - exp(-d)));
}
#endif
