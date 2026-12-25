// Doğa (25 Aralık 2026, görsel yenileme): gökyüzü resmi, film eğrisi, kıyı haritası ve dalga. Deniz, ıslak kum, deniz dibi, kaya ve uzak hava
// aynı bilgiden okur: su kumun neresindeyse kum orada ıslaktır, köpük orada durur. Değerleri World/Nature yazar; yazılmadıysa (_PofiLandRect.w = 0,
// _PofiSky.w = 0) gölgelendiriciler eski hâliyle çalışır. Ölçü: metre, saniye, doğrusal ışık.
#ifndef POFI_DOGA_INCLUDED
#define POFI_DOGA_INCLUDED
TEXTURE2D(_PofiSkyTex); SAMPLER(sampler_PofiSkyTex);
TEXTURE2D(_PofiLand); SAMPLER(sampler_PofiLand);
float4 _PofiSky;         // x: gökyüzünün dönüşü (tur), y: parlaklığı, z: güneşin gücü, w: 1 = resim var
float4 _PofiLandRect;    // x, z: başlangıç (dünya), z, w: 1 / boy

// film eğrisi: parlak uç yumuşak kapanır, renk ölmez; sonuç yine doğrusal
float3 PofiTon(float3 c)
{
    float3 a = float3(dot(c, float3(0.59719, 0.35458, 0.04823)), dot(c, float3(0.07600, 0.90834, 0.01566)), dot(c, float3(0.02840, 0.13383, 0.83777)));
    a = (a * (a + 0.0245786) - 0.000090537) / (a * (0.983729 * a + 0.4329510) + 0.238081);
    c = saturate(float3(dot(a, float3(1.60475, -0.53108, -0.07367)), dot(a, float3(-0.10208, 1.10813, -0.00605)), dot(a, float3(-0.00327, -0.07276, 1.07602))));
    float l = dot(c, float3(0.2126, 0.7152, 0.0722)); c = max(lerp(float3(l, l, l), c, 1.22), 0.0);
    float3 g = sqrt(c); g = lerp(g, g * g * (3.0 - 2.0 * g), 0.20); return g * g;
}

// gökyüzü resmi: enlem ufka yakın satırlarda daha sık (art/gercekci/pisir/gok.mjs ile aynı eğri)
float3 PofiSkyColor(float3 d, float lod)
{
    float k = asin(clamp(d.y, 0.0, 1.0)) / 1.5707963;
    float2 u = float2(atan2(d.x, d.z) / 6.2831853 + _PofiSky.x, clamp((-0.45 + sqrt(0.2025 + 2.2 * k)) / 1.1, 0.010, 0.998));
    float3 c = SAMPLE_TEXTURE2D_LOD(_PofiSkyTex, sampler_PofiSkyTex, u, lod).rgb * 2.0; float l = dot(c, float3(0.2126, 0.7152, 0.0722));
    return max(lerp(float3(l, l, l), c, 1.22), 0.0) * _PofiSky.y;
}

float PofiH(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float PofiG(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(PofiH(i), PofiH(i + float2(1.0, 0.0)), f.x), lerp(PofiH(i + float2(0.0, 1.0)), PofiH(i + float2(1.0, 1.0)), f.x), f.y);
}
float2 PofiDon(float2 p, float a) { float c = cos(a), s = sin(a); return float2(c * p.x - s * p.y, s * p.x + c * p.y); }

// kıyı haritası: x zeminin yüksekliği, y kıyıya uzaklık (denizde artı). Haritanın dışında açık deniz sürer
float2 PofiLandAt(float2 p)
{
    float2 u = (p - _PofiLandRect.xy) * _PofiLandRect.zw, k = clamp(u, 0.004, 0.996);
    float2 r = SAMPLE_TEXTURE2D_LOD(_PofiLand, sampler_PofiLand, k, 0.0).rg;
    return float2(r.x, r.y + length((u - k) / max(_PofiLandRect.zw, 1e-6)));
}
// aynısı, köşesiz (kübik; dört okuma): su kenarı arazinin üçgenlerini göstermesin
float2 PofiLandSoft(float2 p)
{
    float2 u = (p - _PofiLandRect.xy) * _PofiLandRect.zw, k = clamp(u, 0.006, 0.994); const float2 size = float2(512.0, 451.0);
    float2 x = k * size - 0.5, i = floor(x), f = x - i, f2 = f * f, f3 = f2 * f;
    float2 w0 = (1.0 - f) * (1.0 - f) * (1.0 - f) / 6.0, w1 = (4.0 - 6.0 * f2 + 3.0 * f3) / 6.0, w3 = f3 / 6.0, w2 = 1.0 - w0 - w1 - w3;
    float2 g0 = w0 + w1, g1 = w2 + w3, h0 = (i - 0.5 + w1 / g0) / size, h1 = (i + 1.5 + w3 / g1) / size;
    float2 a = lerp(SAMPLE_TEXTURE2D_LOD(_PofiLand, sampler_PofiLand, float2(h1.x, h0.y), 0.0).rg, SAMPLE_TEXTURE2D_LOD(_PofiLand, sampler_PofiLand, h0, 0.0).rg, g0.x);
    float2 b = lerp(SAMPLE_TEXTURE2D_LOD(_PofiLand, sampler_PofiLand, h1, 0.0).rg, SAMPLE_TEXTURE2D_LOD(_PofiLand, sampler_PofiLand, float2(h0.x, h1.y), 0.0).rg, g0.x);
    float2 r = lerp(b, a, g0.y); return float2(r.x, r.y + length((u - k) / max(_PofiLandRect.zw, 1e-6)));
}
// denizin derinliği (m): arazi −0,6 m'de kesik; açıkta kıyıya uzaklıktan iner
float PofiDepth(float2 hs)
{
    float s = hs.y, d = 0.060 * min(s, 10.0) + 0.55 * smoothstep(7.0, 26.0, s) + 1.5 * smoothstep(24.0, 60.0, s) + 3.8 * smoothstep(55.0, 120.0, s) + 9.0 * smoothstep(110.0, 200.0, s);
    return s <= 0.0 ? -max(hs.x, 0.0) : max(d, -hs.x);
}

// kıyı dalgasının saati: her dalga kıyı boyunca biraz başka anda gelir. x: kaçıncı dalga, y: içindeki yeri (0..1), z: gücü
#define POFI_TT 7.4
float PofiPhase(float2 p) { return _Time.y / POFI_TT + PofiG(p * 0.045) * 0.55 + PofiG(p * 0.13 + 7.0) * 0.16; }
float3 PofiBeat(float a) { float n = floor(a); return float3(n, a - n, 0.62 + 0.38 * frac(sin(n * 12.98) * 43758.5)); }
// kumda çıkıp inen suyun yüksekliği (m): hızlı çıkış, yavaş dönüş
float PofiSwash(float phase) { float3 b = PofiBeat(phase); return -0.030 + 0.190 * b.z * (b.y < 0.30 ? sin(b.y / 0.30 * 1.5708) : 0.5 + 0.5 * cos((b.y - 0.30) / 0.70 * 3.14159)); }

// gölgede kalan yerin ışığı: gökyüzü resminin ve yerden seken sıcak ışığın toplamı (World/Nature hesabı; yöne göre üç renk katsayısı)
float4 _PofiAmbR, _PofiAmbG, _PofiAmbB;
float3 PofiAmbient(float3 n) { float4 k = float4(n, 1.0); return max(float3(dot(_PofiAmbR, k), dot(_PofiAmbG, k), dot(_PofiAmbB, k)), 0.0); }
// uzak hava: kilometreler ötede ufkun rengine karışır
float3 PofiAir(float3 c, float3 ws)
{
    float3 e = ws - _WorldSpaceCameraPos.xyz; float m = length(e), k = 1.0 / 5200.0; float3 d = e / max(m, 0.001);
    return lerp(c, PofiSkyColor(normalize(float3(d.x, max(d.y, 0.012), d.z)), 5.0), saturate(1.0 - exp(-m * k * (1.0 + m * k * 0.6))));
}

// suyun içinden geçen ışık (dibe inen ve göze gelen yol): önce kırmızı söner
float3 PofiAbsorb(float depth, float vy) { return exp(-float3(0.40, 0.062, 0.040) * (min(depth / max(vy * 0.75 + 0.25, 0.08), 60.0) + depth * 0.9)); }
// denizin içinde kalan parça (yüzen arkadaş, kazık, taş): suyun rengine girer
float3 PofiSubmerged(float3 c, float3 ws, float vy)
{
    float d = _PofiLandRect.w > 0.0 ? max(-0.04 - ws.y, 0.0) : 0.0; return c * PofiAbsorb(d, vy);
}
float PofiGGX(float nh, float rough) { float a = rough * rough, a2 = max(a * a, 1e-4), d = nh * nh * (a2 - 1.0) + 1.0; return a2 / (3.14159 * d * d); }
// bir yüzeyin gerçekçi rengi: güneş + gök + yansıma + uzak hava + film eğrisi. rough pürüz, f0 dik bakışta yansıma,
// trans arkadan süzülen ışık (yaprak, kumaş), ao kuytuluk. Gölge payı çağırandan gelir
float3 PofiReal(float3 c, float3 n, float3 ws, float rough, float f0, float trans, float ao, float3 lightColor, float3 L, float sh)
{
    float3 sun = lightColor * _PofiSky.z, V = normalize(_WorldSpaceCameraPos.xyz - ws); float nl = dot(n, L), ndv = max(dot(n, V), 0.03), nd = saturate(nl) * sh;
    float3 col = c * (sun * nd / 3.14159 + PofiAmbient(n) * ao);
    col += c * float3(1.10, 1.05, 0.55) * sun * trans * sh * (0.10 + 0.22 * saturate(-nl) + 0.40 * pow(saturate(dot(-V, L)), 4.0)) * lerp(0.5, 1.0, ao);
    float3 H = normalize(V + L); float fr = pow(1.0 - ndv, 5.0), F = (f0 + (max(1.0 - rough, f0) - f0) * fr) * ao;
    col += sun * min(PofiGGX(saturate(dot(n, H)), rough) * 0.25 / max(ndv, 0.25), 6.0) * nd * (f0 + (1.0 - f0) * pow(1.0 - saturate(dot(V, H)), 5.0));
    col = lerp(col, PofiSkyColor(normalize(reflect(-V, n) + float3(0.0, 0.05, 0.0)), 1.0 + rough * 6.0) * (0.35 + 0.65 * sh), F);
    return PofiTon(PofiAir(PofiSubmerged(col, ws, V.y), ws));
}

#ifdef POFI_KUM
// kum: iki ayrı açı ve boyda döşenen gerçek kum, kıyıda ıslanan cilalı bant, suyun altında ışık ağı
TEXTURE2D(_PofiSand); SAMPLER(sampler_PofiSand);         // renk
TEXTURE2D(_PofiSandN); SAMPLER(sampler_PofiSandN);       // xy eğim, z pürüz
TEXTURE2D(_PofiCaustic); SAMPLER(sampler_PofiCaustic);
float3 PofiSandColor(float2 p, float near, float speck, out float2 slope, out float rough)
{
    float2 u1 = p / 2.4, u2 = PofiDon(p, 1.07) / 3.7 + 0.37; float k = smoothstep(0.38, 0.62, PofiG(p * 0.55 + 11.0));
    float3 c = lerp(SAMPLE_TEXTURE2D(_PofiSand, sampler_PofiSand, u1).rgb, SAMPLE_TEXTURE2D(_PofiSand, sampler_PofiSand, u2).rgb, k);
    float3 n1 = SAMPLE_TEXTURE2D(_PofiSandN, sampler_PofiSandN, u1).xyz, n2 = SAMPLE_TEXTURE2D(_PofiSandN, sampler_PofiSandN, u2).xyz;
    slope = lerp(n1.xy * 2.0 - 1.0, PofiDon(n2.xy * 2.0 - 1.0, -1.07), k) * near; rough = lerp(n1.z, n2.z, k);
    float3 wide = SAMPLE_TEXTURE2D(_PofiSand, sampler_PofiSand, PofiDon(p, 0.4) / 17.0).rgb; return c * lerp(float3(1.0, 1.0, 1.0), wide / float3(0.45, 0.36, 0.25) * 0.82, 0.35);
}
float PofiCaustics(float3 ws, float3 L)
{
    float2 q = ws.xz + L.xz / max(L.y, 0.2) * ws.y;
    float a = SAMPLE_TEXTURE2D(_PofiCaustic, sampler_PofiCaustic, q * 0.34 + _Time.y * float2(0.032, 0.021)).r, b = SAMPLE_TEXTURE2D(_PofiCaustic, sampler_PofiCaustic, q * 0.41 - _Time.y * float2(0.027, 0.036) + 0.4).g;
    return min(a, b) * 2.6 + a * b * 1.2;
}
#endif
#endif
