#ifndef POFI_MALZEME
#define POFI_MALZEME
// Yapı ve eşya yüzeyleri (25 Aralık 2026): renk modelden, doku döşenen gerçek yüzeylerden (art/gercekci/model/kabuk.py, malzeme.py;
// World/NoiseMap.Surfaces yükler). uv metre: x en, y tahtanın / ipin boyu. Pofi/Craft ve Pofi/Toon (yapılar) aynı işlevi kullanır.
TEXTURE2D(_PofiWood); SAMPLER(sampler_PofiWood);
TEXTURE2D(_PofiWoodN); SAMPLER(sampler_PofiWoodN);
TEXTURE2D(_PofiKumas); SAMPLER(sampler_PofiKumas);
TEXTURE2D(_PofiOrgu); SAMPLER(sampler_PofiOrgu);
TEXTURE2D(_PofiHalat); SAMPLER(sampler_PofiHalat);
TEXTURE2D(_PofiTas); SAMPLER(sampler_PofiTas);

#define M_BOYA 0.0
#define M_AHSAP 1.0
#define M_BOYALI 2.0
#define M_KIREMIT 3.0
#define M_KUMAS 4.0
#define M_SAMAN 5.0
#define M_HALAT 6.0
#define M_TAS 7.0
#define M_ORGU 8.0
#define M_CILA 9.0
#define M_YOK 10.0
#define M_SIVA 11.0
#define M_TOPRAK 12.0

struct Yuzey { half3 c; float2 e; half pur, f0, isik, gol; };      // renk, eğim, pürüz, yansıma, arkadan ışık, kuytu

// tur: yukarıdaki sayılardan biri. dx, dy: uv'nin ekran türevi (dalın dışında alınır). ton: tahta tahta değişen 0..1
Yuzey PofiYuzey(half tur, half3 c, float2 uv, float2 dx, float2 dy, half ton)
{
    Yuzey y; y.c = c; y.e = float2(0.0, 0.0); y.pur = 0.72; y.f0 = 0.04; y.isik = 0.0; y.gol = 1.0;
    half l = dot(c, half3(0.30, 0.59, 0.11));
    [branch] if (tur < 0.5)               // boya, sıva: çok hafif dalga ve toz
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiTas, sampler_PofiTas, uv * 0.9, dx * 0.9, dy * 0.9);
        y.c *= lerp(0.90, 1.10, q.b); y.e = (q.rg * 2.0 - 1.0) * 0.16; y.pur = 0.52;
    }
    else if (tur < 2.5)                   // ahşap: 1 ham, 2 boyalı (damar boyanın altından belli olur, yer yer boya dökülmüş)
    {
        float2 p = uv * 0.75 + float2(ton * 5.9, ton * 3.1);
        half3 w = SAMPLE_TEXTURE2D_GRAD(_PofiWood, sampler_PofiWood, p, dx * 0.75, dy * 0.75).rgb, k = w / half3(0.347, 0.206, 0.113); half3 nh = SAMPLE_TEXTURE2D_GRAD(_PofiWoodN, sampler_PofiWoodN, p, dx * 0.75, dy * 0.75).rgb;
        half kl = dot(k, half3(0.30, 0.59, 0.11)); y.e = nh.xy * 2.0 - 1.0;
        if (tur < 1.5)
        {
            y.c = lerp(half3(l, l, l), c, 0.74); y.c *= lerp(half3(1.0, 1.0, 1.0), lerp(half3(kl, kl, kl), k, 0.55), 0.78) * lerp(0.84, 1.14, ton); y.pur = 0.70; y.gol = lerp(0.55, 1.0, saturate(nh.z * 1.6));
        }
        else
        {
            half dok = smoothstep(0.30, 0.16, nh.z) * 0.75; y.c = lerp(c * lerp(0.86, 1.10, saturate(kl * 0.6)), w * 0.9, dok); y.e *= 0.55; y.pur = 0.48;
        }
    }
    else if (tur < 3.5)                   // kiremit, seramik, sıvalı duvar: gözenek ve kir
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiTas, sampler_PofiTas, uv * 1.3, dx * 1.3, dy * 1.3);
        y.c = lerp(half3(l, l, l), c, 0.86) * lerp(0.62, 1.38, q.b); y.e = (q.rg * 2.0 - 1.0) * 0.42; y.pur = 0.74; y.gol = q.a;
    }
    else if (tur < 4.5)                   // keten kumaş
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiKumas, sampler_PofiKumas, uv * 5.0, dx * 5.0, dy * 5.0);
        y.c *= lerp(0.55, 1.45, q.b); y.e = (q.rg * 2.0 - 1.0) * 0.85; y.pur = 0.92; y.f0 = 0.03; y.isik = 0.45; y.gol = lerp(0.8, 1.0, q.a);
    }
    else if (tur < 5.5)                   // saman, hasır dam: ince uzun lif
    {
        float2 p = uv * float2(2.6, 1.1); half3 nh = SAMPLE_TEXTURE2D_GRAD(_PofiWoodN, sampler_PofiWoodN, p, dx * float2(2.6, 1.1), dy * float2(2.6, 1.1)).rgb;
        y.c = lerp(half3(l, l, l), c, 0.82) * lerp(0.40, 1.42, saturate(nh.z * 1.25)); y.e = (nh.xy * 2.0 - 1.0) * 1.5; y.pur = 0.86; y.gol = saturate(nh.z * 2.0);
    }
    else if (tur < 6.5)                   // halat: üç kollu burgu
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiHalat, sampler_PofiHalat, uv, dx, dy);
        y.c *= lerp(0.35, 1.55, q.b); y.e = (q.rg * 2.0 - 1.0) * 0.8; y.pur = 0.90; y.f0 = 0.03; y.gol = lerp(0.45, 1.0, q.a);
    }
    else if (tur < 7.5)                   // taş
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiTas, sampler_PofiTas, uv * 0.8, dx * 0.8, dy * 0.8);
        y.c = lerp(l * half3(1.05, 1.0, 0.92), c, 0.42) * lerp(0.46, 1.54, q.b); y.c *= lerp(1.0, 0.72, saturate(l * 2.2 - 0.6)); y.e = (q.rg * 2.0 - 1.0) * 0.85; y.pur = 0.82; y.gol = q.a;
    }
    else if (tur < 8.5)                   // sepet, hasır örgü
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiOrgu, sampler_PofiOrgu, uv * 2.0, dx * 2.0, dy * 2.0);
        y.c *= lerp(0.30, 1.70, q.b); y.e = (q.rg * 2.0 - 1.0) * 0.95; y.pur = 0.66; y.gol = lerp(0.35, 1.0, q.a);
    }
    else if (tur < 9.5)                   // cilalı: sedef, pirinç, boncuk
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiTas, sampler_PofiTas, uv * 0.6, dx * 0.6, dy * 0.6);
        y.c *= lerp(0.90, 1.10, q.b); y.e = (q.rg * 2.0 - 1.0) * 0.05; y.pur = 0.20; y.f0 = 0.10;
    }
    else if (tur > 10.5 && tur < 11.5)    // kireç badana: mala izi, hafif lekeli, mat
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiTas, sampler_PofiTas, uv * 0.31, dx * 0.31, dy * 0.31), r = SAMPLE_TEXTURE2D_GRAD(_PofiTas, sampler_PofiTas, uv.yx * 1.13 + 0.4, dx.yx * 1.13, dy.yx * 1.13);
        y.c *= lerp(0.88, 1.08, q.b) * lerp(0.95, 1.05, r.b); y.e = (q.rg * 2.0 - 1.0) * 0.26 + (r.gr * 2.0 - 1.0) * 0.12; y.pur = 0.88; y.f0 = 0.03;
    }
    else if (tur > 11.5)                  // işlenmiş toprak: iri ve ufak kesek, aralarında koyu boşluk
    {
        half4 q = SAMPLE_TEXTURE2D_GRAD(_PofiTas, sampler_PofiTas, uv * 1.7, dx * 1.7, dy * 1.7), r = SAMPLE_TEXTURE2D_GRAD(_PofiTas, sampler_PofiTas, uv.yx * 4.6 + 0.3, dx.yx * 4.6, dy.yx * 4.6);
        half h = q.b * 0.55 + r.b * 0.45; y.c *= lerp(0.42, 1.55, h * h * 1.15); y.e = (q.rg * 2.0 - 1.0) * 0.80 + (r.gr * 2.0 - 1.0) * 0.75; y.pur = 0.95; y.f0 = 0.02; y.gol = lerp(0.40, 1.0, saturate(h * 1.7 - 0.2));
    }
    return y;
}
#endif
