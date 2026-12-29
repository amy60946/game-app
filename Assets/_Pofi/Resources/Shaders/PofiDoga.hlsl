// Doğa (25 Aralık 2026, görsel yenileme): gökyüzü resmi, film eğrisi, kıyı haritası ve dalga. Deniz, ıslak kum, deniz dibi, kaya ve uzak hava
// aynı bilgiden okur: su kumun neresindeyse kum orada ıslaktır, köpük orada durur. Değerleri World/Nature yazar; yazılmadıysa (_PofiLandRect.w = 0,
// _PofiSky.w = 0) gölgelendiriciler eski hâliyle çalışır. Ölçü: metre, saniye, doğrusal ışık.
#ifndef POFI_DOGA_INCLUDED
#define POFI_DOGA_INCLUDED
TEXTURE2D(_PofiSkyTex); SAMPLER(sampler_PofiSkyTex);
TEXTURE2D(_PofiLand); SAMPLER(sampler_PofiLand);
TEXTURE2D(_PofiCaustic); SAMPLER(sampler_PofiCaustic);
// Özel sahnelerin ışığı (ev, mağara, su altı, gece, uzay, yakın ışıklar) yalnız o sahnelerde derlenir: kapalıyken bile dalları ekran kartında yer tutup
// adayı yavaşlatıyordu (26 Aralık 2026, Mac'te ölçüldü: çıkınca orman 1,5–2 kat hızlandı). Anahtarı World/Nature açar; gölgelendirici `#pragma multi_compile_fragment _ _POFI_OZEL`
// ile iki sürüm derler, yalnız özel sahnede kullanılan ise başa `#define _POFI_OZEL 1` yazar.
#if defined(_POFI_OZEL)
float4 _PofiGece;        // gece: x 0 gündüz … 1 gece, yzw göğün gece boyası (World/Nature.Night)
float4 _PofiFener;       // deniz fenerinin suya düşen ışığı: xy yeri (dünya x, z), z yarıçapı, w gücü (0 yok)
float4 _PofiFenerP;      // fenerin merceği (dünya)
float4 _PofiFenerC;      // ışığının rengi × gücü
float4 _PofiOda;         // ev içi: xy pencereden giren güneşin yeri (güneşe dik düzlemde, metre), z arka duvar (dünya z), w: 1 = oda (World/Nature.Room), 2 = mağara: xyz tavandaki delikten giren ışığın yerdeki ortası (Nature.Cave)
// yakındaki ışıklar (fener, parlayan kristal; Nature.Lamps): xyz dünya yeri, w erimi; rgb renk × güç
float _PofiLamN;
float4 _PofiLamP[12];
float4 _PofiLamC[12];
float4 _PofiDip;         // su altı (World/Nature.Dive): rgb uzakta suyun rengi (doğrusal), w: 1 = su altındayız
float4 _PofiDipK;        // x: su yüzünün dünya yüksekliği, y: görüş (1 / m), z: kırılan ışık ağının gücü, w: derinlikle sönme çarpanı
#else
#define _PofiGece float4(0.0, 0.0, 0.0, 0.0)
#define _PofiFener float4(0.0, 0.0, 0.0, 0.0)
#define _PofiFenerP float4(0.0, 0.0, 0.0, 0.0)
#define _PofiFenerC float4(0.0, 0.0, 0.0, 0.0)
#define _PofiOda float4(0.0, 0.0, 0.0, 0.0)
#define _PofiLamN 0.0
#define _PofiDip float4(0.0, 0.0, 0.0, 0.0)
#define _PofiDipK float4(0.0, 0.0, 0.0, 0.0)
#endif
float4 _PofiDusk;        // akşam: rgb gökyüzünün boyası, w 0 gündüz … 1 alacakaranlık (World/Nature.Dusk)
float _PofiPlain;      // 1: hafif görüntü (eski telefon), ince ayrıntılar kapalı (World/ViewCare)
float4 _PofiSky;         // x: gökyüzünün dönüşü (tur), y: parlaklığı, z: güneşin gücü, w: 1 = resim var
float _PofiSu;           // deniz yüzeyinin dünya yüksekliği: adada 0, giriş koyunda kumsalın altında (World/Nature.Shore)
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
// odanın içi: zemin, sıvalı duvar, ahşap tavan ve güneşin girdiği pencere (cila ve gözdeki yansıma)
float3 PofiOdaRengi(float3 d, float lod)
{
    [branch] if (_PofiOda.w > 1.5) { float g = 0.05 + 0.03 * lod; return lerp(float3(0.010, 0.011, 0.016), float3(0.050, 0.056, 0.074), smoothstep(-0.2, 0.7, d.y)) + float3(0.95, 1.15, 1.35) / (1.0 + lod * 0.8) * smoothstep(0.93 - g, 0.93 + g * 0.6, dot(d, float3(0.30, 0.86, -0.41))); }
    float3 c = lerp(float3(0.17, 0.10, 0.055), float3(0.56, 0.46, 0.34), smoothstep(-0.35, 0.10, d.y)); c = lerp(c, float3(0.20, 0.13, 0.08), smoothstep(0.35, 0.85, d.y));
    float w = 0.030 + 0.045 * lod; return c + float3(2.3, 2.15, 1.85) / (1.0 + lod * 0.55) * smoothstep(0.955 - w, 0.955 + w * 0.5, dot(d, float3(0.436, 0.462, -0.772)));
}
float3 PofiGokResmi(float3 d, float lod)
{
    float k = asin(clamp(d.y, 0.0, 1.0)) / 1.5707963;
    // tam tepede yön yoktur: açı tanımsız kalırsa ekran kartı çizgi çizgi değer uydurur
    float2 u = float2(atan2(d.x, d.z + 0.00001) / 6.2831853 + _PofiSky.x, clamp((-0.45 + sqrt(0.2025 + 2.2 * k)) / 1.1, 0.010, 0.998));
    float3 c = SAMPLE_TEXTURE2D_LOD(_PofiSkyTex, sampler_PofiSkyTex, u, lod).rgb * 2.0; float l = dot(c, float3(0.2126, 0.7152, 0.0722));
    c = max(lerp(float3(l, l, l), c, 1.22), 0.0) * _PofiSky.y;
    c = lerp(c, c * _PofiDusk.rgb + float3(0.55, 0.20, 0.10) * exp(-max(d.y, 0.0) * 9.0), _PofiDusk.w);
    return lerp(c, c * _PofiGece.yzw + float3(0.012, 0.020, 0.040) * exp(-max(d.y, 0.0) * 6.0), _PofiGece.x);
}
// su altında bakılan yönün rengi: aşağısı koyu, yukarısı aydınlık, güneşin geldiği yan parlak
float3 PofiDipRenk(float3 d)
{
    float3 c = _PofiDip.rgb * (0.30 + 0.70 * smoothstep(-0.80, 0.12, d.y) + 1.15 * pow(saturate(d.y), 1.5)); float s = saturate(dot(d, float3(0.296, 0.830, -0.473)));
    return c * (1.0 + 0.9 * s * s * s) + float3(0.10, 0.16, 0.13) * pow(s, 9.0);
}
// uzay (_PofiGece.x = 2): gök siyah, aşağıda güneşli Ay toprağı, bir yanda Dünya'nın mavi ışığı (_PofiGece.yzw yönünde)
float3 PofiUzay(float3 d, float lod)
{
    float y = 0.03 + 0.06 * lod, s = saturate(dot(d, _PofiGece.yzw)); float3 c = lerp(float3(0.170, 0.162, 0.150), float3(0.0016, 0.0019, 0.0032), smoothstep(-y, y, d.y + 0.02));
    return c + float3(0.16, 0.34, 0.70) * smoothstep(0.990 - 0.030 * lod, 0.998, s) / (1.0 + lod * 0.7);
}
float3 PofiSkyColor(float3 d, float lod)
{
    [branch] if (_PofiGece.x > 1.5) return PofiUzay(d, lod);
    [branch] if (_PofiDip.w > 0.5) return PofiDipRenk(d);
    [branch] if (_PofiOda.w > 0.5) return PofiOdaRengi(d, lod);
    return PofiGokResmi(d, lod);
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
    float o = length((u - k) / max(_PofiLandRect.zw, 1e-6)); return float2(r.x * exp(-o * 0.30), r.y + o);      // kenardaki zemin biçimi dışarı uzamasın: çizgi çizgi görünürdü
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
    float2 r = lerp(b, a, g0.y); float o = length((u - k) / max(_PofiLandRect.zw, 1e-6)); return float2(r.x * exp(-o * 0.30), r.y + o);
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
// pencereden giren güneş: çıtalı pencerelerin aydınlığı zemine ve duvara eğik düşer, dışarıdaki palmiyenin gölgesi içinde salınır. 0 gölge … 1 güneş
float PofiPencere(float3 ws, float3 L)
{
    float3 X = normalize(float3(L.z, 0.0, -L.x)), Y = cross(L, X); float2 q = float2(dot(ws, X), dot(ws, Y)) - _PofiOda.xy; q.x -= 3.8 * floor(q.x / 3.8 + 0.5);
    float2 a = abs(q); const float s = 0.055; float w = smoothstep(1.50 + s, 1.50 - s, a.x) * smoothstep(1.95 + s, 1.95 - s, a.y);
    w *= lerp(0.35, 1.0, smoothstep(0.022, 0.022 + s, abs(a.x - 0.50))) * lerp(0.35, 1.0, smoothstep(0.022, 0.022 + s, abs(a.y - 0.65)));
    float t = _Time.y, y = PofiG(q * float2(3.1, 1.5) + float2(sin(t * 0.7) * 0.16, sin(t * 0.45 + 1.0) * 0.10) + floor(ws.x * 0.001)); return w * lerp(1.0, smoothstep(0.30, 0.62, y), 0.62 * smoothstep(-0.3, 1.3, q.y + q.x * 0.5));
}
// odanın kuytusu: tavana, köşeye ve duvar dibine doğru ortam ışığı azalır
float PofiGGX(float nh, float rough) { float a = rough * rough, a2 = max(a * a, 1e-4), d = nh * nh * (a2 - 1.0) + 1.0; return a2 / (3.14159 * d * d); }
// mağara: güneş yalnız tavandaki delikten, kenarı kaya gibi girintili bir ışık havuzu olarak iner
float PofiDelik(float3 ws, float3 L)
{
    float3 e = ws - _PofiOda.xyz; e -= L * dot(e, L); float r = length(e); float2 q = float2(dot(e, normalize(float3(L.z, 0.0, -L.x))), e.y); return smoothstep(5.6, 2.4, r + (PofiG(q * 0.55 + 3.0) - 0.5) * 3.4 + (PofiG(q * 1.7) - 0.5) * 1.0);
}
// yakındaki ışıklar: dağınık payı döner, parlamayı parla'ya ekler
// deniz fenerinin ışık konisi: mercekten bakılan noktaya uzanan doğru su yüzünde ışık gölünün içine düşüyorsa nokta aydınlıktır
float PofiFenerPay(float3 ws, out float3 l)
{
    float3 e = _PofiFenerP.xyz - ws; l = e / max(length(e), 0.01); float2 q = _PofiFenerP.xz - e.xz * ((_PofiFenerP.y - _PofiSu) / max(e.y, 0.5));
    return _PofiFener.w * smoothstep(1.10, 0.62, distance(q, _PofiFener.xy) / max(_PofiFener.z, 0.01));
}
#if defined(_POFI_OZEL)
float3 PofiLambalar(float3 ws, float3 n, float3 V, float rough, float sar, inout float3 parla)
{
    float3 t = float3(0.0, 0.0, 0.0);
    [loop] for (int k = 0; k < 12; k++)
    {
        if (float(k) + 0.5 > _PofiLamN) break;
        float3 e = _PofiLamP[k].xyz - ws; float d2 = dot(e, e), r2 = _PofiLamP[k].w * _PofiLamP[k].w; if (d2 > r2) continue;
        float g = 1.0 - d2 / r2; g = g * g / (0.30 + d2); float3 l = e / sqrt(max(d2, 1e-4)), c = _PofiLamC[k].rgb * g; t += c * saturate((dot(n, l) + sar) / (1.0 + sar)); parla += c * min(PofiGGX(saturate(dot(n, normalize(l + V))), max(rough, 0.12)) * 0.25, 5.0) * saturate(dot(n, l) * 4.0);
    }
    return t;
}
#else
float3 PofiLambalar(float3 ws, float3 n, float3 V, float rough, float sar, inout float3 parla) { return float3(0.0, 0.0, 0.0); }
#endif
float PofiKuytu(float3 ws)
{
    float duvar = max(_PofiOda.z - ws.z, 0.0), y = max(ws.y, 0.0);
    return lerp(1.0, 0.62, smoothstep(1.9, 4.1, y)) * (1.0 - 0.34 * exp(-duvar * 1.7) * exp(-y * 1.1)) * lerp(1.0, 0.72, smoothstep(3.4, 7.0, abs(ws.x)));
}
// su altına inen güneş: önce kırmızısı söner, dalgaların topladığı ışık ağı kıpırdar (derinde yayılır ve silikleşir)
// pay: yüzeyin ağı ne kadar aldığı (dik yamaçta ağ perde gibi uzar, uzakta kum gibi karıncalanır: ikisinde de söner)
float3 PofiDipIsik(float3 ws, float3 L, float pay)
{
    float uz = distance(_WorldSpaceCameraPos.xyz, ws), d = max(_PofiDipK.x - ws.y, 0.0); d = d > 120.0 ? 0.0 : d; float lod = max(log2(uz * 0.16 + 0.02), 0.0) + d * 0.05; float2 q = ws.xz + L.xz / max(L.y, 0.4) * ws.y * 0.72;
    float a = SAMPLE_TEXTURE2D_LOD(_PofiCaustic, sampler_PofiCaustic, q * 0.21 + _Time.y * float2(0.022, 0.015), lod).r, b = SAMPLE_TEXTURE2D_LOD(_PofiCaustic, sampler_PofiCaustic, q * 0.26 - _Time.y * float2(0.018, 0.025) + 0.4, lod).g;
    return exp(-float3(0.082, 0.026, 0.018) * d * _PofiDipK.w) * lerp(1.0, 0.78 + (min(a, b) * 2.6 + a * b * 1.2) * 0.84, _PofiDipK.z * exp(-d * 0.045) * pay * lerp(1.0, 0.22, smoothstep(14.0, 40.0, uz)));
}
float3 PofiDipHava(float3 c, float3 ws)
{
    float3 e = ws - _WorldSpaceCameraPos.xyz; float m = length(e); float3 t = exp(-m * _PofiDipK.y * float3(1.45, 1.0, 0.86)); return c * t + PofiDipRenk(e / max(m, 0.001)) * (1.0 - t);
}
// uzak hava: kilometreler ötede ufkun rengine karışır
float3 PofiAir(float3 c, float3 ws)
{
    [branch] if (_PofiDip.w > 0.5) return PofiDipHava(c, ws);
    [branch] if (_PofiGece.x > 1.5) return c;      // uzayda hava yok
    float3 e = ws - _WorldSpaceCameraPos.xyz; float m = length(e), k = 1.0 / 5200.0; float3 d = e / max(m, 0.001);
    return lerp(c, PofiSkyColor(normalize(float3(d.x, max(d.y, 0.012), d.z)), 5.0), saturate(1.0 - exp(-m * k * (1.0 + m * k * 0.6))));
}

// Dokunun eğimi (e) dünya yönüne: ux, uy uv'nin; px, py konumun ekran türevi (dalın dışında alınır)
float3 PofiTilt(float3 n, float3 px, float3 py, float2 ux, float2 uy, float2 e)
{
    float s = sign(ux.x * uy.y - ux.y * uy.x + 1e-20);
    return normalize(n + normalize((px * uy.y - py * ux.y) * s + 1e-9) * e.x + normalize((py * ux.x - px * uy.x) * s + 1e-9) * e.y);
}

// bitki rengi: boyalı parlak yeşil yerine güneşte zeytin-sarı, gölgede koyu yeşil (yalnız yeşilin payı değişir)
float3 PofiGreen(float3 c)
{
    float ex = saturate((c.g - max(c.r, c.b)) / max(c.g, 0.02) * 2.2); return lerp(c, float3(c.g * 0.60 + c.r * 0.22, c.g * 0.86, c.g * 0.20 + c.b * 0.25), ex * 0.85);
}

// suyun içinden geçen ışık (dibe inen ve göze gelen yol): önce kırmızı söner
float3 PofiAbsorb(float depth, float vy) { return exp(-float3(0.40, 0.062, 0.040) * (min(depth / max(vy * 0.75 + 0.25, 0.08), 60.0) + depth * 0.9)); }
// denizin içinde kalan parça (yüzen arkadaş, kazık, taş): suyun rengine girer
float3 PofiSubmerged(float3 c, float3 ws, float vy)
{
    float d = _PofiLandRect.w > 0.0 ? max(-0.04 - (ws.y - _PofiSu), 0.0) : 0.0; d = d > 120.0 ? 0.0 : d; return c * PofiAbsorb(d, vy);      // canlı portrenin stüdyosu -420 m'de: deniz değil
}
// bir yüzeyin gerçekçi rengi: güneş + gök + yansıma + uzak hava + film eğrisi. rough pürüz, f0 dik bakışta yansıma,
// trans arkadan süzülen ışık (yaprak, kumaş), ao kuytuluk. Gölge payı çağırandan gelir
float3 PofiReal(float3 c, float3 n, float3 ws, float rough, float f0, float trans, float ao, float3 lightColor, float3 L, float sh)
{
    [branch] if (_PofiOda.w > 1.5) sh *= PofiDelik(ws, L); else if (_PofiOda.w > 0.5) { sh *= PofiPencere(ws, L); ao *= PofiKuytu(ws); }
    lightColor *= ws.y < -300.0 ? 0.66 : 1.0;      // canlı portrenin stüdyosu: gölgesiz öğle güneşi rengi sarartmasın
    [branch] if (_PofiDip.w > 0.5) lightColor *= PofiDipIsik(ws, L, lerp(0.12, 1.0, smoothstep(0.35, 0.85, n.y)));
    float3 sun = lightColor * _PofiSky.z, V = normalize(_WorldSpaceCameraPos.xyz - ws); float nl = dot(n, L), ndv = max(dot(n, V), 0.03), nd = saturate(nl) * sh;
    float3 col = c * (sun * nd / 3.14159 + PofiAmbient(n) * ao * (1.35 - 0.35 * sh));
    col += c * float3(1.10, 1.05, 0.55) * sun * trans * sh * (0.10 + 0.22 * saturate(-nl) + 0.40 * pow(saturate(dot(-V, L)), 4.0)) * lerp(0.5, 1.0, ao);
    [branch] if (_PofiLamN > 0.5) { float3 par = float3(0.0, 0.0, 0.0), lam = PofiLambalar(ws, n, V, rough, trans, par); col += (c * lam + par * (f0 + 0.02)) * ao; }
    [branch] if (_PofiFener.w > 0.001) { float3 fl; float fs = PofiFenerPay(ws, fl); col += _PofiFenerC.rgb * fs * (c * saturate((dot(n, fl) + trans * 0.5) / (1.0 + trans * 0.5)) / 3.14159 + PofiGGX(saturate(dot(n, normalize(V + fl))), max(rough, 0.15)) * f0 * 0.25 * saturate(dot(n, fl) * 4.0)); }
    float3 H = normalize(V + L); float fr = pow(1.0 - ndv, 5.0), F = (f0 + (max(1.0 - rough, f0) - f0) * fr) * ao;
    col += sun * min(PofiGGX(saturate(dot(n, H)), rough) * 0.25 / max(ndv, 0.25), 6.0) * nd * (f0 + (1.0 - f0) * pow(1.0 - saturate(dot(V, H)), 5.0));
    col = lerp(col, PofiSkyColor(normalize(reflect(-V, n) + float3(0.0, 0.05, 0.0)), 1.0 + rough * 6.0) * (0.35 + 0.65 * sh), F);
    return PofiTon(PofiAir(PofiSubmerged(col, ws, V.y), ws));
}

// canlı deri: gölge sınırında kızıl geçiş (deri altı ışık), kenarda gökten gelen ince ışık; ıslak yer ve göz parlar.
// isl: 0 deri, 0,6 ağız içi, 1 göz
// ic: ağzın içi (1) gökyüzünü görmez; yansıması kısılmazsa dil gri-mavi lekeli görünüyordu (28 Aralık 2026)
float3 PofiDeriIc(float3 c, float3 n, float3 ws, float isl, float ao, float3 lightColor, float3 L, float sh, float ic)
{
    [branch] if (_PofiOda.w > 1.5) sh *= PofiDelik(ws, L);
    lightColor *= ws.y < -300.0 ? 0.66 : 1.0;      // canlı portrenin stüdyosu: gölgesiz öğle güneşi rengi sarartmasın
    [branch] if (_PofiDip.w > 0.5) lightColor *= PofiDipIsik(ws, L, 0.55);
    float3 sun = lightColor * _PofiSky.z, V = normalize(_WorldSpaceCameraPos.xyz - ws); float nl = dot(n, L), ndv = max(dot(n, V), 0.03), nd = saturate(nl) * sh, deri = 1.0 - smoothstep(0.72, 0.95, isl), rough = lerp(0.48, 0.060, isl);
    float3 col = c * (sun * nd / 3.14159 + PofiAmbient(n) * ao * (1.35 - 0.35 * sh)); float w = 0.42;
    col += c * sun / 3.14159 * (saturate((nl + w) / (1.0 + w)) - saturate(nl)) * float3(0.68, 0.21, 0.09) * deri * lerp(0.30, 1.0, sh);
    col += c * PofiAmbient(float3(0.0, 1.0, 0.0)) * pow(1.0 - ndv, 3.0) * 0.55 * deri * ao;
    float3 H = normalize(V + L); float f0 = 0.035, F = (f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - ndv, 5.0)) * ao * lerp(1.0, 0.15, ic);
    col += sun * min(PofiGGX(saturate(dot(n, H)), rough) * 0.25 / max(ndv, 0.25), 14.0) * nd * (f0 + (1.0 - f0) * pow(1.0 - saturate(dot(V, H)), 5.0));
    float3 R = reflect(-V, n); col = lerp(col, PofiSkyColor(normalize(R + float3(0.0, 0.05, 0.0)), 1.0 + rough * 6.0) * lerp(0.35 + 0.65 * sh, 1.0, isl) * lerp(1.0, saturate(R.y * 2.0 + 0.7), isl), F);
    [branch] if (_PofiLamN > 0.5) { float3 par = float3(0.0, 0.0, 0.0), lam = PofiLambalar(ws, n, V, rough, 0.35, par); col += (c * lam + par * 0.05) * ao; }
    // gözde her yönden görünen gök penceresi: bakış canlı kalır
    float3 K = normalize(V + float3(0.0, 0.62, 0.0) - normalize(cross(float3(0.0, 1.0, 0.0), V)) * 0.42); col += lerp(float3(1.0, 1.0, 1.0), PofiSkyColor(float3(0.0, 1.0, 0.0), 4.0), 0.25) * 1.1 * smoothstep(0.905, 0.985, dot(R, K)) * smoothstep(0.88, 0.97, isl);
    return PofiTon(PofiAir(PofiSubmerged(col, ws, V.y), ws));
}
float3 PofiDeri(float3 c, float3 n, float3 ws, float isl, float ao, float3 lightColor, float3 L, float sh) { return PofiDeriIc(c, n, ws, isl, ao, lightColor, L, sh, 0.0); }

#ifdef POFI_KUM
// kum: iki ayrı açı ve boyda döşenen gerçek kum, kıyıda ıslanan cilalı bant, suyun altında ışık ağı
TEXTURE2D(_PofiSand); SAMPLER(sampler_PofiSand);         // renk
TEXTURE2D(_PofiSandN); SAMPLER(sampler_PofiSandN);       // xy eğim, z pürüz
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
#ifdef POFI_TAS
// gerçek kaya (art/gercekci/pisir/dokular.mjs tas_c, tas_n): iki yönden izdüşüm, yakında ikinci ince boy; üstte yosun. n yerinde bükülür, ao oyuk gölgesi
TEXTURE2D(_PofiRock); SAMPLER(sampler_PofiRock);
TEXTURE2D(_PofiRockN); SAMPLER(sampler_PofiRockN);
float3 PofiStone(float3 ws, inout float3 n, float mossy, out float ao, out float rough)
{
    float3 a = abs(n), g = normalize(n); float2 dither = float2(PofiG(ws.xz * 0.11 + ws.y * 0.07), PofiG(ws.zx * 0.09 + 5.0)) * 0.35;      // yineleme seçilmesin
    // en az bakan eksen atılır: kalan iki düzlemden okunur
    float3 w = a - min(a.x, min(a.y, a.z)); w = w * w * w; bool noX = a.x <= a.y && a.x <= a.z, noY = !noX && a.y <= a.z;
    float2 u1 = noX ? ws.xz : ws.zy, u2 = noX ? ws.xy : (noY ? ws.xy : ws.xz); float w1 = noX ? w.y : w.x, w2 = noX ? w.z : (noY ? w.z : w.y); float k = w1 / max(w1 + w2, 1e-5);
    float3 c1 = float3(0.0, 0.0, 0.0), c2 = c1, s1 = c1, s2 = c1, d1 = float3(0.5, 0.5, 1.0), d2 = d1; float2 x1 = ddx(u1), y1 = ddy(u1), x2 = ddx(u2), y2 = ddy(u2);
    float m1 = max(dot(x1, x1), dot(y1, y1)), m2 = max(dot(x2, x2), dot(y2, y2)); float near = saturate(1.6 - length(_WorldSpaceCameraPos.xyz - ws) / 9.0) * (1.0 - _PofiPlain);
    [branch] if (k > 0.03)
    {
        c1 = SAMPLE_TEXTURE2D_GRAD(_PofiRock, sampler_PofiRock, u1 / 5.2 + dither, x1 / 5.2, y1 / 5.2).rgb; s1 = SAMPLE_TEXTURE2D_GRAD(_PofiRockN, sampler_PofiRockN, u1 / 5.2 + dither, x1 / 5.2, y1 / 5.2).xyz;
        [branch] if (near > 0.01) d1 = SAMPLE_TEXTURE2D_GRAD(_PofiRockN, sampler_PofiRockN, u1 / 1.15, x1 / 1.15, y1 / 1.15).xyz;
    }
    [branch] if (k < 0.97)
    {
        c2 = SAMPLE_TEXTURE2D_GRAD(_PofiRock, sampler_PofiRock, u2 / 5.2 + dither, x2 / 5.2, y2 / 5.2).rgb; s2 = SAMPLE_TEXTURE2D_GRAD(_PofiRockN, sampler_PofiRockN, u2 / 5.2 + dither, x2 / 5.2, y2 / 5.2).xyz;
        [branch] if (near > 0.01) d2 = SAMPLE_TEXTURE2D_GRAD(_PofiRockN, sampler_PofiRockN, u2 / 1.15, x2 / 1.15, y2 / 1.15).xyz;
    }
    // oyukluğa göre keskin geçiş
    k = saturate((k - 0.5) * 2.2 + 0.5 + (s1.z - s2.z) * 0.6); float3 c = lerp(c2, c1, k); float cav = lerp(s2.z, s1.z, k), fine = lerp(d2.z, d1.z, k);
    float2 e1 = (s1.xy - 0.5) * 2.0 + (d1.xy - 0.5) * 1.1 * near, e2 = (s2.xy - 0.5) * 2.0 + (d2.xy - 0.5) * 1.1 * near;
    float3 b1 = noX ? float3(e1.x, 0.0, e1.y) : float3(0.0, e1.y, e1.x), b2 = noX ? float3(e2.x, e2.y, 0.0) : (noY ? float3(e2.x, e2.y, 0.0) : float3(e2.x, 0.0, e2.y));
    n = normalize(g - lerp(b2, b1, k) * 0.95); ao = lerp(0.35, 1.0, cav) * lerp(1.0, 0.55 + 0.45 * fine, near); rough = lerp(0.62, 0.86, cav);
    float big = PofiG(ws.xz * 0.16 + ws.y * 0.11); c *= lerp(float3(0.80, 0.80, 0.82), float3(1.14, 1.09, 1.00), big);
    // yosun: üst yüzlerde ve oyuklarda, parça parça
    float mk = smoothstep(0.50, 0.78, n.y * 0.55 + g.y * 0.25 + (PofiG(ws.xz * 0.9 + ws.y * 0.6) - 0.5) * 0.55 + (0.75 - cav) * 0.35) * mossy;
    float3 mc = lerp(float3(0.030, 0.046, 0.010), float3(0.110, 0.135, 0.036), saturate(cav * 0.6 + fine * 0.5 - 0.1)) * lerp(0.8, 1.25, big);
    c = lerp(c, mc, mk * 0.92); rough = lerp(rough, 0.95, mk); return c;
}
#endif
#ifdef POFI_HALKA
// su yüzünde açılan halkalar (World/Nature.Ring): x, z, başlangıç, güç → eğim
float4 _PofiRings[4];
float2 PofiHalka(float2 p)
{
    float2 e = float2(0.0, 0.0);
    for (int k = 0; k < 4; k++)
    {
        float4 g = _PofiRings[k]; float t = _Time.y - g.z; float2 d = p - g.xy; float r = length(d), R = t * 1.25;
        if (t > 0.0 && t < 3.2 && r < R + 0.6 && r > R - 1.3) { float s = (r - R + 0.35) / 0.42; e += d / max(r, 0.05) * cos((r - R) * 15.0) * exp(-s * s) * exp(-t * 1.25) * g.w * smoothstep(0.0, 0.25, r) * 0.42; }
    }
    return e;
}
#endif
#endif
