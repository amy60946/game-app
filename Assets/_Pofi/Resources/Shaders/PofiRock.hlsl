// Ortak kaya yüzü (23 Aralık 2026): yar ve tepe duvarları (PofiGround) ile tek tek kayalar (Pofi/Nature) aynı taştan görünür.
// Eğik, farklı kalınlıkta, farklı renkte tabakalar; içlerinde ince çizgiler; düzensiz dikey yarıklar; tabaka üstünde yosun.
// Gürültü ortak dokudan (_PofiNoise: r 8, g 28, b 80 hücre), piksel başına hesap yok. Dokuyu ve örnekleyiciyi içeren dosya tanımlar.
#ifndef POFI_ROCK_INCLUDED
#define POFI_ROCK_INCLUDED

float RockHash(float x) { return frac(sin(x * 127.1 + 11.7) * 43758.5453); }

// y: yükseklik, a: yüzey boyunca yatay konum, dip: eğik tabaka kayması (iki izdüşümde aynı → köşede dikiş olmaz), s: ölçek (iri yar 1, tek kaya ~2)
half3 RockSide(float y, float a, float dip, float s, out half groove, out half2 tilt)
{
    float3 q = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(a, y * 0.7) * s / 26.0).rgb;             // geniş: kıvrım, yarık yolu
    float3 f = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(a * 0.8 + 3.0, y * 1.9) * s / 9.0).rgb;    // ince: pütür
    float h = (y + dip) * s + (q.r - 0.5) * 1.5 + (q.g - 0.5) * 0.35;
    float hh = h * 0.66 + 0.40 * sin(h * 0.83) + 0.17 * sin(h * 2.31 + 1.7);      // tabaka kalınlığı 0,45–2,8 m arası oynar
    float id = floor(hh), fr = hh - id, r1 = RockHash(id), r2 = RockHash(id + 37.0);
    // tabaka rengi: sıcak gri · açık mineral · soğuk arduvaz · pas; komşu tabakalar birbirine yakın, keskin pasta dilimi değil
    half3 c = r1 < 0.42 ? half3(0.225, 0.196, 0.166) : r1 < 0.64 ? half3(0.330, 0.285, 0.222) : r1 < 0.85 ? half3(0.172, 0.163, 0.162) : half3(0.262, 0.186, 0.130);
    c = lerp(c, half3(0.225, 0.200, 0.175), 0.28);
    float st = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, float2(a * 0.75, y * 0.075) * s / 9.0 + 0.6).g;      // yukarıdan sızan su lekesi: dikey akar
    c *= 0.66 + 0.42 * f.g + 0.30 * (f.b - 0.5) + 0.52 * (q.g - 0.25) - 0.42 * smoothstep(0.58, 0.80, st) + 0.16 * smoothstep(0.42, 0.20, st);
    // tabaka içi ince çizgiler: her tabakada sıklığı ve rengi başka
    float ln = abs(frac(fr * (2.0 + floor(r2 * 4.0)) + q.g * 0.7) - 0.5) * 2.0;
    c = lerp(c, r2 > 0.5 ? half3(0.36, 0.31, 0.24) : half3(0.085, 0.075, 0.078), smoothstep(0.78, 0.97, ln) * (0.10 + 0.42 * smoothstep(0.35, 0.65, f.r)));
    // düzensiz dikey yarıklar: tabaka başına kayar; kimi geniş oyuk, kimi yarı yolda kaybolan ince çatlak
    float hv = RockHash(floor(id * 0.5) + 5.0), u = a * s / lerp(1.5, 4.6, hv) + r2 * 7.0 + (q.r - 0.5) * 1.5 + (f.r - 0.5) * 0.22 + fr * (r1 - 0.5) * 0.35, cu = floor(u), fu = u - cu, r3 = RockHash(cu + id * 3.1);
    float w = lerp(0.006, 0.060, r3 * r3) * (0.35 + 1.1 * f.g);
    half crack = smoothstep(w, w * 0.2, min(fu, 1.0 - fu)) * smoothstep(0.30, 0.50, q.b * 0.4 + r3 * 0.6 + (0.5 - abs(fr - 0.5)) * 0.2);
    // birkaç tabakayı birden kesen uzun, eğik kırık
    float v = a * 0.115 * s + y * lerp(0.03, 0.06, hv) * s + (q.g - 0.5) * 0.20 + (f.r - 0.5) * 0.030, fv = abs(frac(v) - 0.5);
    half fissure = smoothstep(0.022, 0.004, abs(fv - 0.25)) * smoothstep(0.42, 0.56, q.r);
    half under = smoothstep(0.24, 0.0, fr) * (0.45 + 0.75 * f.r), lip = smoothstep(0.76, 0.96, fr);
    groove = saturate(max(max(crack * 0.95, fissure * 0.8), under * 0.85));
    c = lerp(c, half3(0.050, 0.046, 0.050), groove * 0.74);
    c *= 1.0 + 0.26 * lip * (1.0 - groove);
    half blk = RockHash(cu * 7.3 + id) - 0.5;
    c *= 1.0 + blk * 0.34;
    tilt = half2(blk * 0.75 + (f.g - 0.5) * 0.55, lip * 0.75 - under * 0.55 + (f.b - 0.5) * 0.35);
    return c;
}

// w: yüzey konumu, n: yumuşak normal; bump: normal bükmesi (toplanır), moss: yosun payı
half3 RockFace(float3 w, float3 n, float s, out half groove, out float3 bump, out half moss)
{
    float dip = w.x * 0.27 + w.z * 0.13;
    float kx = abs(n.x), kz = abs(n.z), ks = kx + kz + 1e-4; kx = smoothstep(0.25, 0.75, kx / ks); kz = 1.0 - kx;
    half g1, g2; half2 t1, t2;
    half3 c1 = RockSide(w.y, w.z, dip, s, g1, t1), c2 = RockSide(w.y, w.x + 19.0, dip, s, g2, t2);
    groove = g1 * kx + g2 * kz; half2 t = t1 * kx + t2 * kz; half3 c = c1 * kx + c2 * kz;
    float3 m = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, w.xz * s / 11.0 + 0.2).rgb;
    // üstten görünen düz yüz: tabaka deseni yerine pütürlü tek ton
    half top = smoothstep(0.62, 0.90, n.y);
    c = lerp(c, half3(0.235, 0.215, 0.185) * (0.62 + 0.75 * m.g + 0.3 * (m.b - 0.5)), top * 0.75); groove *= 1.0 - top * 0.7;
    bump = normalize(float3(-n.z, 0.0, n.x) + 1e-4) * t.x * (1.0 - top) + float3(0, 1, 0) * (t.y - groove * 0.35) * (1.0 - top) + float3(m.g - 0.5, 0.0, m.b - 0.5) * 0.5 * top;
    moss = smoothstep(0.50, 0.68, m.r * 0.42 + m.g * 0.22 + saturate(n.y + t.y * 0.35) * 0.42);
    return c;
}

half3 RockMoss(float3 w)
{
    float3 m = SAMPLE_TEXTURE2D(_PofiNoise, sampler_PofiNoise, (w.xz + float2(0.7, -0.6) * w.y) / 3.1).rgb;
    return lerp(half3(0.055, 0.110, 0.022), half3(0.205, 0.305, 0.055), saturate(m.g * 0.75 + m.b * 0.45 - 0.12));
}
#endif
