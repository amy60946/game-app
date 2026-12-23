#ifndef POFI_BARK_INCLUDED
#define POFI_BARK_INCLUDED
// Ağaç kabuğu ve yaş halkaları (23 Aralık 2026, kullanıcı: "gövdelerde yaş halkaları, dış kabuk detayları"). Pofi/Leaf ve Pofi/Toon ortak kullanır.
// - Kabuk: boyuna derin çatlaklarla ayrılmış plakalar, plakanın üstünde ince yatay çizikler, yer yer budak; damar budağın çevresinden dolanır.
// - Kesik yüz: öz odun koyu, dışa doğru açık; düzensiz yaş halkaları, birkaç ışınsal çatlak, en dışta kabuk.
// Gürültü ortak dokudan (World/NoiseMap: r 8, g 28, b 80 göz / karo), budak ve halka yalnız hesap.

float BarkHash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

// Halka çizgisi: t halka sayısı; piksel genişliği w'den ince çizgiler söner (uzakta karıncalanmaz)
float BarkRings(float t, float w) { return smoothstep(0.62, 0.95, abs(frac(t) * 2.0 - 1.0)) * saturate(1.6 - w * 2.6); }

// p: x çevre, y boy (m). Dönen: x yükseklik 0..1, y budağın içi, z budak halkası
float3 BarkPlates(float2 p, float wob, float px)
{
    float2 cs = float2(0.62, 1.15), id = floor(p / cs); float h = BarkHash(id), on = step(0.50, h);
    float2 f = (frac(p / cs) - 0.5) * cs - (float2(frac(h * 7.1), frac(h * 13.7)) - 0.5) * float2(0.16, 0.46);
    float r0 = lerp(0.055, 0.095, frac(h * 31.7)), e = length(f * float2(1.0, 0.68)) + (wob - 0.5) * 0.02, t = e / r0;
    p.x -= on * f.x / (e + 0.02) * r0 * 1.5 * exp(-t * t * 0.28);
    float a = abs(SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(p.x * 17.0 + wob * 2.2, p.y * 2.1) / 8.0).r * 2.0 - 1.0);
    float b = abs(SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(p.x * 38.0 - wob * 1.6, p.y * 6.0 + 7.0) / 8.0).r * 2.0 - 1.0);
    float c = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(p.x * 1.3 + 0.3, p.y * 4.4 + p.x * 0.7) / 8.0).b;       // plakayı enine bölen ince çatlak
    float plate = smoothstep(0.03, 0.40, a);                                     // çatlak dar ve derin, plakanın sırtı düz
    float hgt = saturate(plate * (0.70 + 0.30 * smoothstep(0.02, 0.35, b)) - smoothstep(0.60, 0.74, c) * 0.34 * plate + b * 0.14);
    float rim = on * smoothstep(1.55, 1.12, t) * smoothstep(0.62, 0.98, t), inside = on * smoothstep(1.06, 0.86, t);
    float ring = BarkRings(t * 2.6 + wob * 0.7, px / r0 * 2.6);
    hgt = lerp(hgt, 1.0, rim * 0.85); hgt = lerp(hgt, 0.42 + 0.22 * (1.0 - ring) - 0.36 * smoothstep(0.42, 0.10, t), inside);
    return float3(hgt, inside, ring);
}

// Yosun: çatlaktan başlar, öbek öbek büyür, kenarı tüylü; dipte ve kuzey yüzde. wob iri öbek, fine ince tane, h kabuk yüksekliği
float BarkMoss(float wob, float fine, float h, float side, float foot) { return smoothstep(0.50, 0.60, wob * 0.72 + side + (fine - 0.5) * 0.42 + (0.55 - h) * 0.16) * foot; }

// Kesik dal ya da kütük yüzü. r: özden kabuğa 0..1, a: açı (radyan), wob: gürültü, px: r'nin piksel genişliği
half3 CutWood(float r, float a, float wob, float px, half3 bark)
{
    float rr = r + (wob - 0.5) * 0.16 * r + 0.018 * sin(a * 3.0 + 1.3) * r;
    float ring = BarkRings(rr * 7.5 + 0.35 * sin(rr * 21.0), px * 7.5);
    half3 wood = lerp(half3(0.40, 0.20, 0.085), half3(0.70, 0.47, 0.24), smoothstep(0.08, 0.62, rr));
    wood = lerp(wood, wood * half3(0.44, 0.32, 0.24), ring * 0.9);
    float ray = abs(frac(a * 0.7958 + wob * 0.10 + 0.13) - 0.5) * r;             // özden çıkan beş kuruma çatlağı
    wood *= lerp(0.42, 1.0, saturate(smoothstep(0.004, 0.022, ray) + smoothstep(0.62, 0.86, r + wob * 0.3 - 0.15) + smoothstep(0.10, 0.0, r)));
    wood *= lerp(0.90, 1.08, wob);
    return lerp(wood, bark * 0.85, smoothstep(0.86, 0.90, r + (wob - 0.5) * 0.05));
}
#endif
