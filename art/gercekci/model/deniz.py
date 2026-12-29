"""Mercan resifi takımı (25 Aralık 2026): dallı mercan, tüp sünger, beyin mercanı, tabla mercan, deniz şakayığı, resif kayası, palyaço balığı, mavi cerrah balığı.
bash bl.sh deniz.py <çıktı> bak [ad…]   : yüksek ayrıntının görüntüsü (<ad>.png)
bash bl.sh deniz.py <çıktı> yap [ad…]   : düşük çokgen + pişmiş dokular (<ad>.npz); hepsi bitince: … deniz.py <çıktı> birlestir → deniz.glb + deniz_renk.png + deniz_normal.png
Birim metre, zemin z = 0 (balıklarda orta), balık burnu −y. Renkler doğal türlerden; hiçbir hazır model ya da görsel kullanılmadı."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from arac import *
C = ARG[0]; KIP = ARG[1]; ISTE = ARG[2:]; os.makedirs(C, exist_ok=True)
def smin(a, b, k): q = np.maximum(k - np.abs(a - b), 0) / k; return np.minimum(a, b) - q * q * k * .25

class Izgara:
    def __init__(s, lo, hi, h):
        s.lo, s.h = np.array(lo, float), h; s.n = np.ceil((np.array(hi) - s.lo) / h).astype(int); s.ax = [(s.lo[i] + np.arange(s.n[i]) * h).astype(np.float32) for i in range(3)]; s.D = np.full(s.n, 6 * h, np.float32)
    def dilim(s, a, b): i0 = np.clip(((np.asarray(a) - s.lo) / s.h).astype(int), 0, s.n - 1); i1 = np.clip(((np.asarray(b) - s.lo) / s.h).astype(int) + 2, 1, s.n); return tuple(slice(i0[k], i1[k]) for k in range(3))
    def yer(s, sl): return np.meshgrid(*[s.ax[k][sl[k]] for k in range(3)], indexing='ij', sparse=True)
    def ekle(s, sl, d, k): s.D[sl] = smin(s.D[sl], d.astype(np.float32), k)
    def cikar(s, sl, d, k): s.D[sl] = -smin(-s.D[sl], d.astype(np.float32), k)
    def kap(s, p, q, r0, r1, k=.02, cikar=False):
        p, q = np.asarray(p, float), np.asarray(q, float); m = max(r0, r1) + k + 3 * s.h; sl = s.dilim(np.minimum(p, q) - m, np.maximum(p, q) + m); x, y, z = s.yer(sl); v = q - p; l2 = max(v @ v, 1e-9)
        t = np.clip(((x - p[0]) * v[0] + (y - p[1]) * v[1] + (z - p[2]) * v[2]) / l2, 0, 1); d = np.sqrt((x - p[0] - t * v[0]) ** 2 + (y - p[1] - t * v[1]) ** 2 + (z - p[2] - t * v[2]) ** 2) - (r0 + (r1 - r0) * t); (s.cikar if cikar else s.ekle)(sl, d, k)
    def elips(s, c, r, k=.02, cikar=False):
        c, r = np.asarray(c, float), np.asarray(r, float); m = k + 3 * s.h; sl = s.dilim(c - r - m, c + r + m); x, y, z = s.yer(sl); e = np.sqrt(((x - c[0]) / r[0]) ** 2 + ((y - c[1]) / r[1]) ** 2 + ((z - c[2]) / r[2]) ** 2 + 1e-9); d = (e - 1) * r.min(); (s.cikar if cikar else s.ekle)(sl, d, k)
    def ag(s, ad, alt=None):
        if alt is not None: x, y, z = s.yer(tuple(slice(None) for _ in range(3))); s.D = np.maximum(s.D, alt - z).astype(np.float32)
        return sdf_ag(s.D, s.h, s.lo, ad)
def yakin(v, P, R=None):
    """her köşenin en yakın noktaya uzaklığı (ve sırası)"""
    P = np.asarray(P, np.float32); a = np.empty(len(v), np.float32); b = np.empty(len(v), np.int32)
    for i in range(0, len(v), 20000): d = ((v[i:i + 20000, None] - P[None]) ** 2).sum(-1); b[i:i + 20000] = d.argmin(1); a[i:i + 20000] = np.sqrt(d.min(1))
    return a, b
def birim(v): return v / max(np.linalg.norm(v), 1e-9)
def kabart(o, f): v = kose(o); n = dik(o); yaz_kose(o, v + n * f(v, n)[:, None]); return kose(o), dik(o)

# ---------- türler: her biri (yüksek ağ) döndürür; rengi Col özniteliğinde (doğrusal)
def dalli():
    """geyik boynuzu mercanı: çatallanan dallar, uçlar açık, yüzeyde küçük tomurcuklar"""
    r = np.random.default_rng(7); g = Izgara((-.62, -.62, -.10), (.62, .62, .98), .0062); uc = []; ek = []
    def dal(p, y, R, n):
        L = r.uniform(.13, .20) * (1 if n else 1.15); q = p + y * L; q2 = q + birim(y + r.normal(0, .18, 3) + (0, 0, .22)) * L * .55; g.kap(p, q, R, R * .86, .022); g.kap(q, q2, R * .86, R * .74, .018); ek.extend([p, q])
        if n >= 4 or q2[2] > .84 or np.hypot(q2[0], q2[1]) > .54: u = q2 + birim(q2 - q) * L * .30; g.kap(q2, u, R * .74, R * .42, .012); uc.append(u); return
        for k in range(2 if r.random() < .80 else 3):
            e = birim(np.cross(birim(q2 - q), r.normal(0, 1, 3))); a = r.uniform(.45, .80); dal(q2, birim(birim(q2 - q) * math.cos(a) + e * math.sin(a) + np.array((0, 0, .30))), R * .82, n + 1)
    for k in range(7): a = k * .8976 + r.uniform(-.25, .25); e = r.uniform(.45, .95); dal(np.array((math.cos(a) * .05, math.sin(a) * .05, 0.)), birim(np.array((math.cos(a) * e, math.sin(a) * e, 1.))), .043, 0)
    g.elips((0, 0, -.02), (.20, .19, .09), .06); o = g.ag('dalli', -.08); v0 = kose(o)
    def f(v, n): a, b, _ = voronoi(v * 36, 3); t = 1 - ss(.10, .42, a); return t * .0052 + fbm(v * 9, 3, 2) * .004
    v, n = kabart(o, f); a, _, h = voronoi(v0 * 36, 3); t = 1 - ss(.10, .42, a); d, _ = yakin(v, uc); u = 1 - ss(.015, .16, d); z = np.clip(v[:, 2] / .9, 0, 1)
    c = mix(hx('8a5a86'), hx('b98fc0'), (z * .8 + .2 * fbm(v * 5, 3, 9))[:, None].clip(0, 1)); c = mix(c, hx('f2e6ee'), (u ** 1.3 * .92)[:, None]); c = mix(c, c * 1.35 + .03, (t * .45)[:, None]); c *= (.86 + .28 * h)[:, None]
    c = mix(c, hx('6b6a4a') * .8, (1 - ss(.0, .16, v[:, 2] + .05 * fbm(v * 14, 3, 4)))[:, None] * .75); boya(o, c.clip(0, 1)); return o
def sunger():
    """tüp sünger öbeği: içi boş, dudağı açık, boyuna oluklu"""
    r = np.random.default_rng(12); g = Izgara((-.62, -.62, -.08), (.62, .62, 1.02), .0066); T = []
    for k in range(9):
        a = k * 2.399; d = .05 + .27 * math.sqrt(k / 9); b = np.array((math.cos(a) * d, math.sin(a) * d, -.02)); H = r.uniform(.42, .90) * (1.05 - .55 * k / 9); e = np.array((math.cos(a), math.sin(a), 0)) * r.uniform(.10, .30) * H; R = r.uniform(.062, .088); m = b + e * .35 + (0, 0, H * .55); u = b + e + (0, 0, H); T.append((b, m, u, R))
        g.kap(b, m, R * .74, R * .95, .05); g.kap(m, u, R * .95, R * 1.12, .02)
    g.elips((0, 0, -.02), (.36, .34, .10), .06)
    for b, m, u, R in T: y = birim(u - m); g.kap(m - (m - b) * .3, u + y * .10, R * .50, R * .86, .016, cikar=True)
    o = g.ag('sunger', -.06); v = kose(o); _, k = yakin(v, [m for _, m, _, _ in T]); M = np.array([[*m, *u, R] for _, m, u, R in T])[k]; E = M[:, 3:6] - M[:, :3]; E /= np.linalg.norm(E, axis=1)[:, None]; w = v - M[:, :3]; ax = (w * E).sum(1); rad = w - ax[:, None] * E; ic = np.linalg.norm(rad, axis=1) / M[:, 6]; ay = np.arctan2(rad[:, 1], rad[:, 0])
    n0 = dik(o); icte = ((n0 * rad).sum(1) < 0) & (ic < 1.02) & (ax > -.1); ust = np.linalg.norm(M[:, 3:6] - M[:, :3], axis=1); agiz = ss(-.035, .012, ax - ust)
    def f(v, n): oluk = np.sin(ay * 11 + fbm(v * 7, 2, 5) * 5); a, b, _ = voronoi(v * 30, 5); return np.where(icte, 0, oluk * .0042 * (1 - agiz) + fbm(v * 10, 4, 3) * .012 - (1 - ss(.06, .22, a)) * .006)
    v, n = kabart(o, f); oluk = np.sin(ay * 11 + fbm(v * 7, 2, 5) * 5); a, _, _ = voronoi(v * 30, 5); z = np.clip(v[:, 2] / .9, 0, 1); c = mix(hx('c2741c'), hx('eaa92e'), (z * .75 + .35 * fbm(v * 6, 3, 8) + .12)[:, None].clip(0, 1)); c = mix(c, c * 1.28, ((oluk * .5 + .5) * .5)[:, None]); c *= (1 - .42 * (1 - ss(.05, .20, a)))[:, None]
    c = mix(c, hx('ffe39a'), (agiz * ~icte * .75)[:, None]); c = mix(c, hx('4a2408') * .7, (icte * (1 - agiz * .8))[:, None]); c = mix(c, hx('77705a') * .7, ((1 - ss(.0, .12, v[:, 2] + .06 * fbm(v * 12, 3, 4))) * ~icte)[:, None] * .7); boya(o, c.clip(0, 1)); return o
def beyin():
    """beyin mercanı: yumru üstünde kıvrılan oluklar"""
    g = Izgara((-.66, -.62, -.10), (.66, .62, .62), .0066); g.elips((0, 0, .06), (.53, .49, .43), .02); g.elips((.26, -.12, .05), (.31, .30, .30), .14); g.elips((-.27, .17, .03), (.30, .28, .27), .14); o = g.ag('beyin', -.06)
    def oluk(v): q = v * 13.5 + .60 * np.stack([fbm(v * 5.1 + 3.7 * k, 2, 20 + k) for k in range(3)], -1); return np.abs(perlin(q, 6))
    v0 = kose(o); L = oluk(v0); kn = ss(.03, .20, L)
    def f(v, n): return kn * .017 + (1 - np.abs(np.sin(L * 60)) ** 2) * .0016 * kn + fbm(v * 3.5, 3, 2) * .02
    v, n = kabart(o, f); c = mix(hx('3f6b3a'), hx('b89a4c'), kn[:, None]); c = mix(c, hx('d8c27a'), (ss(.75, 1, kn) * ss(.24, .42, L) * .55)[:, None]); c *= (.86 + .34 * (fbm(v * 4, 3, 7) * .5 + .5))[:, None]; c = mix(c, hx('8b7a68') * .7, (1 - ss(.02, .15, v[:, 2] + .06 * fbm(v * 10, 3, 4)))[:, None] * .85); boya(o, c.clip(0, 1)); return o
def tabla():
    """tabla mercan: kısa gövde üstünde üç kat ince yelpaze; kenar açık, üstü ince tomurcuklu"""
    g = Izgara((-.74, -.74, -.08), (.74, .74, .60), .0070); K = [((.02, .0, .36), .60, 0., .16), ((-.20, .14, .22), .40, 2.2, .12), ((.24, -.20, .14), .34, 5.1, .10)]
    for c, R, f0, eg in K:
        sl = g.dilim((c[0] - R - .1, c[1] - R - .1, c[2] - .2), (c[0] + R + .1, c[1] + R + .1, c[2] + .25)); x, y, z = g.yer(sl); dx, dy = x - c[0], y - c[1]; q = np.sqrt(dx * dx + dy * dy); a = np.arctan2(dy, dx); sinir = R * (1 + .07 * np.sin(a * 3 + f0) + .05 * np.sin(a * 7 + f0 * 2) + .03 * np.sin(a * 13 + 1.7 * f0)); yuz = c[2] + eg * (q / R) ** 1.6 * .62 + .018 * np.sin(a * 9 + f0) * (q / R) ** 2; kal = .026 - .013 * np.clip(q / R, 0, 1); d = np.maximum(np.abs(z - yuz) * .9 - kal, (q - sinir) * .8); g.ekle(sl, d, .02)
        g.kap((c[0] * .35, c[1] * .35, -.03), (c[0], c[1], c[2] - .005), .105, .085, .07)
    g.elips((0, 0, -.02), (.24, .22, .09), .06); o = g.ag('tabla', -.06); v0 = kose(o); n0 = dik(o); ust = ss(.35, .75, n0[:, 2]); a, _, h = voronoi(v0 * (30, 30, 12), 8); t = 1 - ss(.12, .46, a)
    def f(v, n): return t * .010 * ust + fbm(v * 8, 3, 3) * .006
    v, n = kabart(o, f); kat = np.argmin([np.abs(v0[:, 2] - c[2] - eg * .62 * np.clip(np.hypot(v0[:, 0] - c[0], v0[:, 1] - c[1]) / R, 0, 1.2) ** 1.6) + 9 * (np.hypot(v0[:, 0] - c[0], v0[:, 1] - c[1]) > R * 1.2) for c, R, _, eg in K], 0); ken = np.choose(kat, [np.abs(np.hypot(v0[:, 0] - c[0], v0[:, 1] - c[1]) - R * (1 + .07 * np.sin(np.arctan2(v0[:, 1] - c[1], v0[:, 0] - c[0]) * 3 + f0))) for c, R, f0, _ in K]); u = 1 - ss(.015, .085, ken); c = mix(hx('5a4a2c'), hx('b0935a'), (t * ust * .85 + .15 * (fbm(v * 5, 3, 9) + .5)).clip(0, 1)[:, None]); c = mix(c, hx('6f8a4a'), (ss(-.1, .4, fbm(v * 2.6, 3, 17)) * .45)[:, None]); c = mix(c, hx('dcc99a'), (u * .62)[:, None]); c = mix(c, hx('5d4d48') * .8, ((1 - ss(-.4, .2, n[:, 2])) * (1 - u) * .75)[:, None]); c *= (.84 + .3 * h)[:, None]; boya(o, c.clip(0, 1)); return o
def sakayik():
    """deniz şakayığı: kısa gövde, uçları yumru dokunaçlar"""
    r = np.random.default_rng(5); g = Izgara((-.60, -.60, -.06), (.60, .60, .64), .0058); g.elips((0, 0, .02), (.24, .23, .14), .03); uc = []
    for k in range(120):
        t = math.sqrt((k + .5) / 120); a = k * 2.39996; y = np.array((math.cos(a), math.sin(a), 0)); p = y * t * .20 + (0, 0, .14 - .09 * t * t); L = r.uniform(.24, .36) * (1 - .15 * t); e = birim(y * (.12 + 1.15 * t) + (0, 0, 1.05 - .62 * t) + r.normal(0, .13, 3)); e2 = birim(e + y * .25 * t + r.normal(0, .30, 3) + (0, 0, .18)); q = p + e * L * .55; s = q + e2 * L * .45; g.kap(p, q, .0165, .0150, .010); g.kap(q, s, .0150, .0125, .006); g.elips(s, (.0175, .0175, .0190), .006); uc.append(s)
    o = g.ag('sakayik', -.04); v = kose(o); d, _ = yakin(v, uc); u = 1 - ss(.014, .040, d); q = np.linalg.norm(v[:, :2], axis=1); z = v[:, 2]; c = mix(hx('6f5a3a'), hx('c9b27c'), ss(.08, .34, z + q * .3)[:, None]); c = mix(c, hx('d85f9a'), (u * .88)[:, None]); c = mix(c, hx('7c2f55'), ((1 - ss(.02, .10, z)) * .8)[:, None]); c *= (.9 + .2 * fbm(v * 14, 2, 4))[:, None]; boya(o, c.clip(0, 1)); return o
def kaya():
    """resif kayası: oyuklu kireçtaşı, üstünde pembe kireçli yosun ve kısa çimsi yosun"""
    g = Izgara((-1.0, -.86, -.12), (1.0, .86, .96), .0100); x, y, z = g.yer(tuple(slice(None) for _ in range(3)))
    for c, q, k in (((0, 0, .20), (.72, .60, .52), .02), ((.42, .16, .14), (.44, .42, .36), .16), ((-.44, -.16, .22), (.40, .42, .48), .16), ((-.10, .30, .42), (.34, .30, .34), .14)): g.elips(c, q, k)
    for c, q in (((.18, -.56, .24), (.26, .24, .17)), ((-.62, .22, .30), (.20, .20, .16)), ((.52, .46, .34), (.20, .20, .13))): g.elips(c, q, .08, cikar=True)
    o = g.ag('kaya', -.10)
    def f(v, n): a, b, _ = voronoi(v * 4.2 + fbm(v * 3, 2, 3)[:, None] * .5, 4); d, _, _ = voronoi(v * 15, 9); return sirt(v * 2.3, 5, 2) * .038 - .05 * (1 - ss(.02, .22, b - a)) * .6 - (1 - ss(.10, .34, d)) * .016 * ss(-.2, .3, fbm(v * 5, 2, 6))
    v0 = kose(o); v, n = kabart(o, f); a, b, h = voronoi(v0 * 4.2 + fbm(v0 * 3, 2, 3)[:, None] * .5, 4); d, _, _ = voronoi(v0 * 15, 9); m = fbm(v * 3.1, 4, 12); m2 = fbm(v * 4.3 + 9, 4, 15); ust = ss(.1, .7, n[:, 2])
    c = mix(hx('4a463f'), hx('877c68'), (.5 + fbm(v * 7, 4, 1))[:, None].clip(0, 1)); c = mix(c, hx('b0627e'), (ss(.0, .30, m) * .85)[:, None]); c = mix(c, hx('66733a'), (ss(.0, .30, m2) * ust * .9)[:, None]); c = mix(c, hx('c98a45'), (ss(.36, .52, fbm(v * 6 + 4, 3, 31)) * .7)[:, None]); c *= (1 - .55 * (1 - ss(.02, .16, b - a)) - .35 * (1 - ss(.08, .30, d)))[:, None].clip(.2, 1); boya(o, (c * (.85 + .3 * h)[:, None]).clip(0, 1)); return o

# ---------- balıklar: gövde kesit eğrilerinden, yüzgeçler ışınlı ince yüzey
def balik(ad, S, UST, ALT, GEN, YUZ, renk, h=.0042):
    """S: burundan kuyruk sapına oranlar; UST/ALT/GEN yarı ölçüler. YUZ: (kök çizgisi, uç çizgisi, kalınlık) — (y, z) noktaları ya da yan yüzgeçte (x, y, z)"""
    BOY = 1.0; g = Izgara((-.26, -.56, -.44), (.26, .56, .44), h); x, y, z = g.yer(tuple(slice(None) for _ in range(3))); s = y + .47; I = lambda Q: np.interp(s, S, Q).astype(np.float32); u, a, w = I(UST), I(ALT), I(GEN); m = (u - a) / 2; ry = (u + a) / 2
    e = ((np.abs(x) / w) ** 2 + (np.abs(z - m) / ry) ** 1.9 + 1e-9) ** .5; d = (e - 1) * np.minimum(w, ry) * .9; g.D = np.maximum(d, np.maximum(S[0] - s, s - S[-1])).astype(np.float32); isin = []
    # göz çukuru ve ağız
    return g
def tup(yol, r, kes=10):
    yol = np.asarray(yol, float); V, F = [], []
    for i, p in enumerate(yol):
        t = birim(yol[min(i + 1, len(yol) - 1)] - yol[max(i - 1, 0)]); a = birim(np.cross(t, (0, 0, 1.)) if abs(t[2]) < .9 else np.cross(t, (1., 0, 0))); b = np.cross(t, a); q = np.arange(kes) / kes * 2 * math.pi; V.append(p + r[i] * (np.cos(q)[:, None] * a + np.sin(q)[:, None] * b))
    for i in range(len(yol) - 1):
        for k in range(kes): a = i * kes + k; b = i * kes + (k + 1) % kes; F.append((a, b, b + kes, a + kes))
    return np.vstack(V), np.array(F)
def yuzgec(kok, uc, N=26, M=9, kal=.0055, dal=.006, simetri=False):
    """kök ve uç eğrileri arasında ışınlı ince yüzey (iki yüzü kapalı)"""
    kok, uc = np.asarray(kok, float), np.asarray(uc, float); t = np.linspace(0, 1, N * 6); K = np.stack([np.interp(t, np.linspace(0, 1, len(kok)), kok[:, i]) for i in range(3)], -1); U = np.stack([np.interp(t, np.linspace(0, 1, len(uc)), uc[:, i]) for i in range(3)], -1); p = np.linspace(0, 1, M * 3); isin = np.abs(np.sin(t * N * math.pi)); U = K + (U - K) * (1 - .045 * (1 - isin))[:, None]
    P = K[:, None] + (U - K)[:, None] * p[None, :, None]; tn = np.gradient(P, axis=0); sn = np.gradient(P, axis=1); n = np.cross(tn, sn); n /= np.linalg.norm(n, axis=-1)[..., None] + 1e-9; dalga = dal * np.sin(t * 9)[:, None] * p[None] ** 1.5; k = (kal * (1 - .75 * p[None]) * (.55 + .45 * isin[:, None]) + .0008); P = P + n * dalga[..., None]
    A, B = P + n * k[..., None], P - n * k[..., None]; a, b = A.shape[:2]; V = np.vstack([A.reshape(-1, 3), B.reshape(-1, 3)]); F = []; o = a * b
    for i in range(a - 1):
        for j in range(b - 1): q = i * b + j; F.append((q, q + b, q + b + 1, q + 1)); F.append((o + q, o + q + 1, o + q + b + 1, o + q + b))
        q = i * b + b - 1; F.append((q, q + b, o + q + b, o + q))
    for j in range(b - 1): F.append((j, j + 1, o + j + 1, o + j)); q = (a - 1) * b + j; F.append((q, o + q, o + q + 1, q + 1))
    pay = np.tile(np.repeat(p[None], a, 0).ravel(), 2); ism = np.tile(np.repeat(isin[:, None], b, 1).ravel(), 2); return V, np.array(F), pay, ism
def balik_yap(ad, S, UST, ALT, GEN, YZ, boyama, goz):
    g = balik(ad, S, UST, ALT, GEN, None, None); gz, gr = goz
    for q in (1, -1): g.elips((gz[0] * q, gz[1], gz[2]), (gr * .55, gr * 1.12, gr * 1.12), .01, cikar=True)
    g.kap((-.03, -.475, gz[2] - .085), (.03, -.475, gz[2] - .085), .006, .006, .008, cikar=True)
    for q in (1, -1):      # solungaç kapağı: ince yay
        for i in range(10): a0, a1 = [(-1.15 + 2.3 * t / 10) for t in (i, i + 1)]; P = [(q * np.interp(gz[1] + .10 + .055 * math.cos(a) + .47, S, GEN) * 1.0, gz[1] + .085 + .062 * math.cos(a), gz[2] - .05 + .12 * math.sin(a)) for a in (a0, a1)]; g.kap(P[0], P[1], .0050, .0050, .004, cikar=True)
    o = g.ag(ad); v0 = kose(o); n = dik(o); sy, sz = v0[:, 1] * 52, v0[:, 2] * 52; sy = sy + (np.floor(sz) % 2) * .5; fy, fz = sy - np.floor(sy) - .5, sz - np.floor(sz) - .5; pul = np.sqrt((fy + .25) ** 2 + fz ** 2); kf = ss(-.36, -.24, v0[:, 1]); v, n = kabart(o, lambda v, n: (1 - ss(.30, .62, pul)) * .0016 * kf); bc = boyama(v, np.zeros(len(v)), np.ones(len(v)), 'govde') * (.90 + .16 * (1 - ss(.35, .6, pul)) * kf)[:, None]; boya(o, bc.clip(0, 1)); L = [o]
    for tur, kok, uc, *ek in YZ:
        for q in ((1, -1) if tur in ('yan', 'karin') else (1,)):
            K, U = np.array(kok, float), np.array(uc, float); K[:, 0] *= q; U[:, 0] *= q; V, F, p, i = yuzgec(K, U, *(ek or (22,))); F = F if q == 1 else F[:, ::-1]; y = nesne('yz', V, F); boya(y, (boyama(V, p, i, tur) * (.80 + .25 * i)[:, None]).clip(0, 1)); L.append(y)
    for q in (1, -1):      # göz: kubbe, iris halkası, siyah bebek
        e = kure(5); w = kose(e); yaz_kose(e, w * (gr * .62, gr, gr) + (gz[0] * q * .90, gz[1], gz[2])); d = np.hypot(w[:, 1], w[:, 2]); ic = w[:, 0] * q > 0; c = mix(hx('0a0a0c'), IRIS[ad], ss(.52, .58, d)[:, None]); c = mix(c, hx('141012'), ss(.86, .94, d)[:, None]); boya(e, np.where(ic[:, None], c, .02)); e.data.shade_smooth(); L.append(e)
    sec(*L[1:], L[0]); bpy.ops.object.join(); return L[0]
IRIS = {'palyaco': hx('e07818'), 'cerrah': hx('2a4aa8')}
def palyaco():
    """palyaço balığı: turuncu, siyah kenarlı üç beyaz kuşak"""
    S = np.array([0, .02, .06, .12, .20, .32, .45, .58, .70, .78, .84]); U = np.array([.012, .055, .105, .150, .190, .218, .212, .175, .120, .088, .080]); A = np.array([.012, .045, .085, .125, .165, .195, .190, .155, .105, .080, .074]); G = np.array([.012, .046, .072, .092, .108, .114, .106, .080, .046, .026, .018])
    def b(v, p, i, tur):
        y, z = v[:, 1] + .47, v[:, 2]; c = mix(hx('e2590c'), hx('f58a1f'), ss(.10, -.16, z)[:, None]); c = mix(c, hx('c8400a'), (ss(.08, .20, z) * .55)[:, None]) if tur == 'govde' else np.repeat(hx('ec6a10')[None], len(v), 0)
        def kus(m, g, eg=0., kab=0.): return np.abs(y - (m + eg * z + kab * np.exp(-(z / .09) ** 2))) - g
        k = np.minimum.reduce([kus(.215, .040, .10), kus(.455, .042, 0, -.055), kus(.735, .026)]) + .006 * fbm(v * 16, 2, 3)
        if tur == 'yan': k = np.full(len(v), 1.)
        c = mix(c, hx('0d0b0c'), (1 - ss(.010, .017, k))[:, None]); c = mix(c, hx('f3f1ea'), (1 - ss(-.004, .003, k))[:, None])
        if tur != 'govde': c = mix(c, hx('0d0b0c'), ss(.80, .90, p)[:, None]); c = mix(c, hx('dfe6ea'), (ss(.965, .99, p) * .7)[:, None])
        return c
    Y = [('sirt', [(0, -.25, .19), (0, -.05, .205), (0, .08, .165), (0, .22, .10)], [(0, -.22, .245), (0, -.10, .285), (0, .02, .245), (0, .10, .255), (0, .24, .215), (0, .30, .135)], 24, 7), ('kuyruk', [(0, .345, .078), (0, .365, .0), (0, .345, -.072)], [(0, .47, .165), (0, .525, .10), (0, .54, .0), (0, .525, -.10), (0, .47, -.160)], 18, 8), ('dip', [(0, .02, -.165), (0, .12, -.125), (0, .23, -.085)], [(0, .07, -.255), (0, .18, -.255), (0, .29, -.135)], 14, 7),
         ('yan', [(.104, -.215, -.005), (.108, -.205, -.045), (.104, -.200, -.085)], [(.215, -.10, .070), (.245, -.055, -.02), (.225, -.055, -.105), (.180, -.085, -.150)], 14, 7), ('karin', [(.030, -.215, -.155), (.040, -.175, -.170)], [(.085, -.165, -.300), (.095, -.095, -.285)], 9, 6)]
    return balik_yap('palyaco', S, U, A, G, Y, b, ((.076, -.375, .038), .030))
def cerrah():
    """mavi cerrah balığı: oval kobalt gövde, siyah palet deseni, sarı kuyruk"""
    S = np.array([0, .02, .06, .12, .20, .32, .45, .58, .70, .78, .84]); U = np.array([.012, .055, .115, .180, .235, .265, .255, .205, .125, .062, .046]); A = np.array([.012, .050, .100, .155, .210, .245, .235, .190, .115, .058, .044]); G = np.array([.010, .036, .054, .068, .078, .084, .078, .060, .036, .020, .015])
    def b(v, p, i, tur):
        y, z = v[:, 1] + .47, v[:, 2]; c = mix(hx('1238b4'), hx('2d6fe0'), ss(.16, -.18, z)[:, None])
        if tur == 'govde':
            w = .010 * fbm(v * 9, 2, 3); d1 = np.abs(np.hypot((y - .50) / 1.35, (z - .035)) - .150) - .036 + w; d1 = np.where(z < -.085, 1., d1); d2 = np.maximum(np.abs(z - .165 + .4 * np.maximum(y - .5, 0)) - .045, np.maximum(.12 - y, y - .70)); d3 = np.maximum(np.abs(z - .06 + .30 * (y - .16)) - .020, np.maximum(.09 - y, y - .28)); k = np.minimum.reduce([d1, d2, d3]) + w; c = mix(c, hx('07070d'), (1 - ss(-.004, .006, k))[:, None])
            s = np.maximum(.735 - y, (np.abs(z) - .035) - (y - .735) * .5); c = mix(c, hx('f5c211'), (1 - ss(-.004, .006, s))[:, None])
        elif tur == 'kuyruk': c = np.repeat(hx('f7c515')[None], len(v), 0); c = mix(c, hx('07070d'), ss(.105, .125, np.abs(z) + .02 * (1 - p))[:, None])
        elif tur == 'yan': c = mix(np.repeat(hx('2456cc')[None], len(v), 0), hx('f5c211'), ss(.45, .75, p)[:, None])
        else: c = mix(c, hx('07070d'), ss(.55, .85, p)[:, None])
        return c
    Y = [('sirt', [(0, -.30, .215), (0, -.10, .255), (0, .10, .205), (0, .26, .085)], [(0, -.26, .262), (0, -.08, .312), (0, .12, .285), (0, .30, .175), (0, .325, .110)], 30, 7), ('kuyruk', [(0, .345, .045), (0, .360, .0), (0, .345, -.043)], [(0, .515, .205), (0, .485, .11), (0, .470, .0), (0, .485, -.11), (0, .515, -.200)], 18, 8), ('dip', [(0, -.08, -.235), (0, .10, -.188), (0, .26, -.080)], [(0, -.04, -.292), (0, .12, -.265), (0, .30, -.165), (0, .325, -.105)], 22, 7),
         ('yan', [(.078, -.205, .010), (.081, -.195, -.030), (.078, -.190, -.065)], [(.170, -.075, .100), (.195, -.045, .020), (.170, -.065, -.055)], 13, 7), ('karin', [(.022, -.215, -.205), (.028, -.180, -.215)], [(.050, -.150, -.320), (.055, -.105, -.290)], 7, 6)]
    return balik_yap('cerrah', S, U, A, G, Y, b, ((.053, -.355, .058), .027))

def kaplumbaga():
    """yeşil deniz kaplumbağası: pullu kabuk (5 orta, 4+4 yan, kenar plakaları), pul desenli deri, uzun ön yüzgeç; burun −y, boy ~1.3"""
    g = Izgara((-1.06, -.82, -.20), (1.06, .78, .40), .0072); x, y, z = g.yer(tuple(slice(None) for _ in range(3))); by = .52 + .06 * np.clip(y, 0, 1); bx = .43 * (1 - .32 * np.clip((y - .02) / .55, 0, 1) ** 1.7); zz = np.where(z > .02, (z - .02) / .235, (z - .02) / .085)
    e = np.sqrt((x / bx) ** 2 + ((y - .03) / by) ** 2 + zz ** 2 + 1e-9); D = (e - 1) * np.where(z > .02, .20, .08); g.D = np.minimum(g.D, D.astype(np.float32)); sl = tuple(slice(None) for _ in range(3)); r2 = np.sqrt((x / (bx * 1.05)) ** 2 + ((y - .03) / (by * 1.045)) ** 2); g.ekle(sl, np.maximum((r2 - 1) * .40, np.abs(z - .022 - .012 * np.sin(np.arctan2(y, x) * 24)) - .016), .018)
    g.kap((0, -.42, .04), (0, -.62, .075), .095, .088, .06); g.elips((0, -.665, .085), (.092, .135, .090), .05); g.kap((0, -.74, .052), (0, -.785, .052), .046, .030, .04)
    def yassi(P, k):       # yassı yüzgeç: (x, y, z, yarı en, yarı kalınlık)
        for q in (1, -1):
            for a, b in zip(P[:-1], P[1:]):
                a, b = np.array(a, float), np.array(b, float); a[0] *= q; b[0] *= q; m = max(a[3], b[3]) + .06; s_ = g.dilim(np.minimum(a[:3], b[:3]) - m, np.maximum(a[:3], b[:3]) + m); X, Y, Z = g.yer(s_); v = (b - a)[:3]; t = np.clip(((X - a[0]) * v[0] + (Y - a[1]) * v[1]) / (v[0] ** 2 + v[1] ** 2), 0, 1); w = a[3] + (b[3] - a[3]) * t; h = a[4] + (b[4] - a[4]) * t; u = np.sqrt((X - a[0] - t * v[0]) ** 2 + (Y - a[1] - t * v[1]) ** 2) / w; c = np.abs(Z - a[2] - t * v[2]) / h; g.ekle(s_, (np.sqrt(u * u + c * c + 1e-9) - 1) * h, k)
    yassi([(.26, -.30, .015, .115, .050), (.46, -.42, .02, .115, .040), (.66, -.36, .03, .105, .030), (.84, -.18, .04, .080, .022), (.96, .05, .045, .035, .014)], .035); yassi([(.22, .42, .0, .085, .036), (.33, .55, -.005, .095, .024), (.38, .68, -.01, .060, .014)], .03); g.kap((0, .52, .0), (0, .66, -.01), .030, .008, .02)
    for q in (1, -1): g.elips((q * .078, -.700, .108), (.018, .027, .027), .008, cikar=True)
    o = g.ag('kaplumbaga'); v0 = kose(o); n0 = dik(o); r = np.sqrt((v0[:, 0] / (.43 * (1 - .32 * np.clip((v0[:, 1] - .02) / .55, 0, 1) ** 1.7))) ** 2 + ((v0[:, 1] - .03) / (.52 + .06 * np.clip(v0[:, 1], 0, 1))) ** 2); kab = (r < 1.09) & (v0[:, 2] > -.012) & (np.abs(v0[:, 1] - .03) < .60); kab &= ~((v0[:, 1] < -.44) & (np.abs(v0[:, 0]) < .13) & (v0[:, 2] > .06)); kr = (r < 1.0) & (v0[:, 2] <= -.012)
    ORT = [(0, -.40), (0, -.20), (0, .02), (0, .23), (0, .42)] + [(q * a, b) for q in (1, -1) for a, b in ((.25, -.31), (.275, -.09), (.25, .14), (.19, .35))]; ken = [(1.10 * .43 * (1 - .32 * max(0, min(1, (math.sin(a) * .54 - .0) / .55)) ** 1.7) * math.cos(a), .03 + math.sin(a) * .545) for a in np.linspace(0, 2 * math.pi, 24, endpoint=False) + .13]; P2 = np.array(ORT + ken, np.float32)
    dd = np.sqrt(((v0[:, None, :2] - P2[None]) ** 2).sum(-1)); dd[:, len(ORT):] += .055; k = np.argsort(dd, 1)[:, :2]; a = np.take_along_axis(dd, k, 1); sinir = a[:, 1] - a[:, 0]; ac = np.arctan2(v0[:, 1] - P2[k[:, 0], 1], v0[:, 0] - P2[k[:, 0], 0]); hal = np.sin(a[:, 0] * 150); isin = .5 + .5 * np.sin(ac * 9 + k[:, 0] * 2.1 + fbm(v0 * 6, 2, 3) * 3)
    pa, pb, ph = voronoi(v0 * np.where(v0[:, 1:2] < -.5, 21, 15) + fbm(v0 * 5, 2, 7)[:, None] * .3, 5); pc = ss(.03, .13, pb - pa)
    def f(v, n): return np.where(kab, ss(.0, .022, sinir) * .0075 + hal * .0007 + fbm(v * 12, 3, 2) * .0025, pc * .0030 * ~kr + fbm(v * 9, 3, 2) * .002)
    v, n = kabart(o, f); c = mix(hx('5b3a17'), hx('b9803a'), (.30 + isin * .34 + .55 * fbm(v * 7, 4, 4)).clip(0, 1)[:, None]); c = mix(c, hx('3a2a14'), (ss(.02, .13, a[:, 0]) * .35)[:, None]); c = mix(hx('2c2410'), c, ss(.002, .020, sinir)[:, None]); c = mix(c, hx('6f7f3c'), (ss(.05, .35, fbm(v * 5, 3, 21)) * .35)[:, None])
    der = mix(hx('cfc79a'), mix(hx('3f5a3a'), hx('6a7f4c'), ph[:, None]), pc[:, None]); der = mix(der, hx('e2dab4'), (1 - ss(-.5, .1, n[:, 2]))[:, None] * .75); c = np.where(kab[:, None], c, der); c = np.where(kr[:, None], mix(hx('d9cc97'), hx('b8a468'), ss(.0, .3, fbm(v * 6, 3, 6))[:, None]), c); boya(o, c.clip(0, 1)); L = [o]
    for q in (1, -1): e_ = kure(4); w = kose(e_); yaz_kose(e_, w * (.014, .023, .023) + (q * .077, -.700, .108)); dq = np.hypot(w[:, 1], w[:, 2]); boya(e_, np.where((w[:, 0] * q > 0)[:, None], mix(hx('08080a'), hx('4a3a1c'), ss(.66, .74, dq)[:, None]), .02)); e_.data.shade_smooth(); L.append(e_)
    sec(*L[1:], L[0]); bpy.ops.object.join(); return L[0]

#        üretici, üçgen, doku, atlas yeri, kafes payı, AO gücü, uv açısı
TUR = {'dalli': (dalli, 3600, 1024, (0, 0), .020, .85), 'kaya': (kaya, 1300, 1024, (1024, 0), .05, .9), 'sunger': (sunger, 2200, 512, (0, 1024), .025, .9), 'beyin': (beyin, 900, 512, (512, 1024), .035, .9), 'tabla': (tabla, 1900, 512, (1024, 1024), .022, .85), 'sakayik': (sakayik, 4200, 512, (1536, 1024), .014, .8),
       'kaplumbaga': (kaplumbaga, 3200, 512, (1024, 1536), .02, .6), 'palyaco': (palyaco, 2000, 512, (0, 1536), .012, .5), 'cerrah': (cerrah, 2000, 512, (512, 1536), .012, .5)}
if KIP == 'bak':
    for ad in ISTE or TUR:
        temiz(); o = TUR[ad][0](); say(ad, len(o.data.vertices), [round(x, 2) for x in o.dimensions]); m = bpy.data.materials.new('b'); m.use_nodes = True; a = m.node_tree.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .35 if ad in IRIS else .6; m.node_tree.links.new(a.outputs[0], b.inputs['Base Color']); o.data.materials.clear(); o.data.materials.append(m)
        if ad == 'kaplumbaga': cek(f'{C}/{ad}.png', 1000, 700, (1.5, -2.0, 1.25), (0, -.02, .03), 50, 40, (.6, -.5, .7))
        elif ad in IRIS: cek(f'{C}/{ad}.png', 900, 640, (1.75, -1.15, .45), (0, .02, 0), 60, 40, (.6, -.5, .7))
        else: cek(f'{C}/{ad}.png', 900, 800, (1.5, -2.2, 1.5), (0, 0, .34), 50 if ad != 'kaya' else 38, 40, (.6, -.5, .7))
elif KIP == 'yap':
    for ad in ISTE or TUR:
        f, uc, N, _, kf, ao = TUR[ad]; temiz(); hi = f(); lo = sadelestir(hi, uc, ad + '_lo'); lo.data.shade_smooth(); [lo.data.color_attributes.remove(a) for a in list(lo.data.color_attributes)]; uvac(lo, 60, .006)
        R = pisir(hi, lo, N, 'renk', 4, kf); Q = pisir(hi, lo, N, 'NORMAL', 8, kf); bpy.context.scene.world = bpy.data.worlds.new('w'); G = pisir(hi, lo, N, 'AO', 48, kf); v = kose(lo); m = lo.data; m.calc_loop_triangles(); L = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', L); u = np.empty(len(m.loops) * 2, np.float32); m.uv_layers[0].data.foreach_get('uv', u); nn = np.empty(len(m.loops) * 3, np.float32); m.corner_normals.foreach_get('vector', nn)
        np.savez_compressed(f'{C}/{ad}.npz', v=v, L=L.reshape(-1, 3), u=u.reshape(-1, 2), n=nn.reshape(-1, 3), renk=(srgb(R[..., :3] * mix(1, G[..., :1], ao)) * 255 + .5).astype(np.uint8), dolu=R[..., 3] > .5, nor=(np.clip(Q[..., :3], 0, 1) * 255 + .5).astype(np.uint8)); say(ad, len(L) // 3, 'üçgen')
elif KIP == 'birlestir':
    temiz(); A = np.zeros((2048, 2048, 3), np.uint8); B = np.full((2048, 2048, 3), (128, 128, 255), np.uint8); os_ = []
    for ad, (_, _, N, (x, y), _, _) in TUR.items():
        if not os.path.exists(f'{C}/{ad}.npz'): continue
        d = np.load(f'{C}/{ad}.npz'); A[y:y + N, x:x + N] = d['renk']; B[y:y + N, x:x + N] = d['nor']; o = nesne(ad, d['v'], d['L']); u = o.data.uv_layers.new(name='UVMap'); u.data.foreach_set('uv', ((d['u'] * N + (x, y)) / 2048).astype(np.float32).ravel()); o.data.normals_split_custom_set(d['n']); os_.append(o)
    resim_yaz(A / 255., f'{C}/deniz_renk.png'); resim_yaz(B / 255., f'{C}/deniz_normal.png'); glb(f'{C}/deniz.glb', *os_)
