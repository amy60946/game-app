#ifndef POFI_BARK_INCLUDED
#define POFI_BARK_INCLUDED
// Ağaç kabuğu ve yaş halkaları (23 Aralık 2026, kullanıcı: "gövdelerde yaş halkaları, dış kabuk detayları"). Pofi/Leaf ve Pofi/Toon ortak kullanır.
// - Kabuk: boyuna derin çatlaklarla ayrılmış plakalar, plakanın üstünde ince yatay çizikler, yer yer budak; damar budağın çevresinden dolanır.
// - Kesik yüz: öz odun koyu, dışa doğru açık; düzensiz yaş halkaları, birkaç ışınsal çatlak, en dışta kabuk.
// Gürültü ortak dokudan (World/NoiseMap: r 8, g 28, b 80 göz / karo), budak ve halka yalnız hesap.

float BarkHash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

// Halka çizgisi: t halka sayısı; piksel genişliği w'den ince çizgiler söner (uzakta karıncalanmaz)
float BarkRings(float t, float w) { return smoothstep(0.62, 0.95, abs(frac(t) * 2.0 - 1.0)) * saturate(1.6 - w * 2.6); }

// Gerçek kabuk (25 Aralık 2026): renk + yüzey resmi (art/gercekci/model/kabuk.py, karo 1,6 m); doku World/NoiseMap'te bir kez bağlanır.
TEXTURE2D(_PofiBark); SAMPLER(sampler_PofiBark);
TEXTURE2D(_PofiBarkN); SAMPLER(sampler_PofiBarkN);

// Dokunun eğimi (e) dünya yönüne: ux, uy uv'nin; px, py konumun ekran türevi (dalın dışında alınır)
float3 PofiTilt(float3 n, float3 px, float3 py, float2 ux, float2 uy, float2 e)
{
    float s = sign(ux.x * uy.y - ux.y * uy.x + 1e-20);
    return normalize(n + normalize((px * uy.y - py * ux.y) * s + 1e-9) * e.x + normalize((py * ux.x - px * uy.x) * s + 1e-9) * e.y);
}

// p: x çevre, y boy (m). col renk; s: xy eğim, z yükseklik 0..1, w budağın içi. Damarlar budağın çevresinden dolanır.
void BarkFace(float2 p, float wob, float px, out float3 col, out float4 s)
{
    float2 cs = float2(0.62, 1.15), id = floor(p / cs); float h = BarkHash(id), on = step(0.62, h);
    float2 f = (frac(p / cs) - 0.5) * cs - (float2(frac(h * 7.1), frac(h * 13.7)) - 0.5) * float2(0.16, 0.46);
    float r0 = lerp(0.045, 0.080, frac(h * 31.7)), e = length(f * float2(1.0, 0.68)) + (wob - 0.5) * 0.02, t = e / r0;
    p.x -= on * f.x / (e + 0.02) * r0 * 1.5 * exp(-t * t * 0.28);
    float3 n = SAMPLE_TEXTURE2D(_PofiBarkN, sampler_PofiBarkN, p / 1.6).rgb; col = SAMPLE_TEXTURE2D(_PofiBark, sampler_PofiBark, p / 1.6).rgb;
    float rim = on * smoothstep(1.55, 1.12, t) * smoothstep(0.62, 0.98, t), inside = on * smoothstep(1.06, 0.86, t);
    float ring = BarkRings(t * 2.6 + wob * 0.7, px / r0 * 2.6);
    col = lerp(col, float3(0.30, 0.185, 0.105) * lerp(1.0, 0.45, ring) * lerp(1.0, 0.18, smoothstep(0.62, 0.05, t)), inside * 0.92) * (1.0 + rim * 0.25);
    s = float4((n.xy * 2.0 - 1.0) * (1.0 - inside * 0.8) + f / (e + 0.01) * (rim * 0.45 - inside * 0.55), lerp(n.z, 0.55, inside), inside);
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
