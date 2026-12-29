"""Okti'nin masasının resimleri: yağlanmış masif ahşap (renk + yükseklik) ve elle boyanmış ada haritası (26 Aralık 2026).
<PIL'li python> arayuz/masa_doku.py <klasör> [boy=4096]   →  tahta_r.png, tahta_y.png (16 bit), harita_r.png
Ahşap: her tahta gerçek kesit gibi: öz çizgisine uzaklık = yıl halkası; budak halkaları kendine çeker; üstüne lif, gözenek, cila."""
import sys, os, math, numpy as np
from PIL import Image, ImageDraw, ImageFilter
C = sys.argv[1]; W = int(sys.argv[2]) if len(sys.argv) > 2 else 4096; H = W * 9 // 16; B = W / 10.24            # 1 birim = B nokta; tuval 10.24 × 5.76
TAHTA = [(0., 1.22), (1.22, 2.37), (2.37, 3.66), (3.66, 4.79), (4.79, 5.76)]                                        # üstten alta, birim
def gz(h, w, sy, sx, toh):
    """nokta cinsinden (sy, sx) büyüklüğünde yumuşak gürültü, −1..1 dolayında"""
    R = np.random.default_rng(toh); g = R.normal(0, 1, (max(2, int(math.ceil(h / sy)) + 2), max(2, int(math.ceil(w / sx)) + 2))).astype(np.float32); q = Image.fromarray(g).resize((int(g.shape[1] * sx), int(g.shape[0] * sy)), Image.BICUBIC); return np.asarray(q)[:h, :w] if q.size[0] >= w and q.size[1] >= h else np.asarray(q.resize((w, h), Image.BICUBIC))
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def renk(h): h = h.lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
def tahta(i, y0, y1):
    h = int(round(y1 * B)) - int(round(y0 * B)); x = np.arange(W, dtype=np.float32)[None] / B; y = (np.arange(h, dtype=np.float32)[:, None] / B) - (y1 - y0) / 2; T = 100 * i; R = np.random.default_rng(T + 7)
    s = B; x0 = R.uniform(-3, 3); m = [(-.18, .34), (.62, .22), (.10, .30), (-.50, .26), (.24, .36)][i]                      # öz çizgisinin yanı ve derinliği
    dy = .10 * gz(h, W, s * 3, s * 3.4, T + 1) + .022 * gz(h, W, s * .7, s * 1.3, T + 2) + .006 * gz(h, W, s * .16, s * .55, T + 3); dz = .16 * gz(h, W, s * 5, s * 2.8, T + 4) + .03 * gz(h, W, s * 2, s * .9, T + 5)
    v = y - m[0] + dy; z = m[1] + .055 * (x - 5 + x0) + dz; r = np.sqrt(v * v + z * z)
    bud = [[(7.9, .10, .070)], [(3.05, -.12, .085)], [(6.9, .30, .078), (2.6, -.40, .045)], [(8.3, -.10, .060)], [(4.4, .02, .075)]][i]; kd = np.zeros_like(r); kh = np.zeros_like(r); ky = np.zeros_like(r)
    for bx, by, br in bud:
        ex, ey = (x - bx) / 1.75, y - by; d = np.sqrt(ex * ex + ey * ey) * (1 + .10 * gz(h, W, s * .12, s * .16, T + 31)) ; et = np.exp(-(d / (br * 3.1)) ** 1.5); r = r * (1 - .85 * et) + (d * .95 + .02) * .85 * et; q = ss(br * 1.12, br * .80, d); kd = np.maximum(kd, q); ky = np.maximum(ky, ss(br * 1.7, br * .9, d) * (1 - q)); kh = np.where(q > .02, d / br, kh)
    ara = .034; hal = r / ara + .55 * gz(1, 4096, 1, 90, T + 6)[0][np.clip((r / 3.2 * 4095).astype(int), 0, 4095)] * 2; p = hal - np.floor(hal); yas = np.floor(hal).astype(int); g_ = np.random.default_rng(T + 8).uniform(.55, 1.15, 4096)[np.clip(yas, 0, 4095)]
    gec = (ss(.30, .93, p) ** 1.7) * (1 - ss(.955, 1., p)) * g_; dar = 1 / (1 + (np.abs(np.gradient(r, axis=0)) * B * 1.15) ** 2); gec = gec * (.62 + .38 * (1 - dar))         # yıl halkası: yavaş koyulaşır, birden açılır
    lif = .5 * gz(h, W, 2.2 * W / 4096, 170 * W / 4096, T + 11) + .32 * gz(h, W, 1.25 * W / 4096, 60 * W / 4096, T + 12) + .4 * gz(h, W, 7 * W / 4096, 420 * W / 4096, T + 13)
    goz = ss(1.25, 2.1, gz(h, W, 1.7 * W / 4096, 34 * W / 4096, T + 14) + .35 * (1 - p)) * (1 - kd); dalga = gz(h, W, s * .55, s * .10, T + 15) * ss(-.4, 1.2, gz(h, W, s * .9, s * 1.6, T + 16)); bul = gz(h, W, s * 1.1, s * 3.2, T + 17)
    A, K, D = [renk(q) for q in (('b0763f', '733f1c', '45210c'), ('a2683a', '6a3819', '3f1d0a'), ('b67d47', '78441f', '48240d'), ('a87040', '6c3b1b', '41200b'), ('b27943', '75411d', '47230c'))[i]]
    t = np.clip(gec * .86 + .13 * lif + .05 * bul + .06, 0, 1)[..., None]; c = A * (1 - t) + K * t; c = c * (1 + .012 * dalga + .035 * bul + .075 * lif)[..., None]; c = c * (1 - .42 * goz)[..., None] + D * (.42 * goz)[..., None] * .8
    kr = np.clip(.45 + .30 * np.sin(kh * 15) + .25 * gz(h, W, s * .03, s * .03, T + 32), 0, 1)[..., None]; bk = renk('6a3a18') * (1 - kr) + renk('3a1a09') * kr; bk = bk * (1 - .55 * ss(.42, .0, kh))[..., None]; c = c * (1 - kd[..., None]) + bk * kd[..., None]; c = c * (1 - .38 * ky)[..., None]
    k = np.minimum(y + (y1 - y0) / 2, (y1 - y0) / 2 - y) + .010 * gz(1, W, 1, s * .5, T + 21) + .004 * gz(1, W, 1, s * .09, T + 22); acik = ss(.055, .022, k) * ss(-.2, .9, gz(h, W, s * .05, s * .5, T + 23)); c = c * (1 - .34 * acik[..., None]) + renk('d8ac74') * (.34 * acik[..., None])        # aşınmış kenar
    yk = -.16 * (1 - ss(0, 1, np.clip(k / .042, 0, 1)) ** .5) - .0035 * goz - .0016 * gec + .0011 * lif + .004 * gz(h, W, s * .8, s * 2.2, T + 24) - .004 * kd * kr[..., 0]
    return c, yk
def cizik(c, yk):
    """çizik, ezik, bardak izi, mürekkep damlası"""
    R = np.random.default_rng(5); a = Image.new('L', (W, H)); d = ImageDraw.Draw(a)
    for _ in range(46):
        x, y, L, q = R.uniform(0, W), R.uniform(0, H), R.uniform(.12, 1.1) * B, R.normal(0, .5); P = [(x + L * t * math.cos(q + .18 * t), y + L * t * math.sin(q + .18 * t)) for t in np.linspace(0, 1, 12)]; d.line(P, fill=int(R.uniform(40, 150)), width=max(1, int(R.uniform(.6, 2.2) * W / 4096)))
    z = np.asarray(a.filter(ImageFilter.GaussianBlur(.7)), np.float32) / 255; c = c * (1 - .30 * z[..., None]) + renk('dcb684') * .30 * z[..., None]; yk = yk - .003 * z; X, Y = np.meshgrid(np.arange(W) / B, np.arange(H) / B)
    r = np.hypot(X - 7.35, Y - 1.62) + .010 * gz(H, W, B * .3, B * .3, 77); h = np.exp(-((r - .46) / .020) ** 2) * ss(-.7, .8, gz(H, W, B * .35, B * .35, 78)); c = c * (1 - .20 * h[..., None])
    for x, y, q in ((9.02, 3.06, .050), (8.90, 3.21, .020), (9.16, 3.27, .014)): k = ss(q, q * .72, np.hypot(X - x, Y - y) + .006 * gz(H, W, B * .04, B * .04, 79))[..., None]; c = c * (1 - .80 * k) + renk('1c2748') * .80 * k
    return c, yk
def harita(w=1500, h=2100):
    """suluboya ada haritası (parşömen üstüne): sular, kıyı taraması, ada, yollar, pusula gülü"""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32) / 1000; k = renk('e6cfa0') * (1 + .035 * gz(h, w, 260, 260, 1) + .020 * gz(h, w, 40, 40, 2) + .012 * gz(h, w, 3, 9, 3) + .010 * gz(h, w, 9, 3, 4))[..., None]
    adalar = [(.98, .62, .36, .27, .5), (.38, 1.32, .27, .31, 2.1), (1.10, 1.58, .16, .12, 4.), (1.18, 1.12, .07, .05, 1.)]; d = np.full((h, w), 9., np.float32)
    for ax, ay, rx, ry, f in adalar: a = np.arctan2((y - ay) / ry, (x - ax) / rx); q = 1 + .12 * np.sin(3 * a + f) + .08 * np.sin(5 * a + 2 * f) + .045 * np.sin(9 * a + f * 3) + .02 * np.sin(17 * a); d = np.minimum(d, (np.hypot((x - ax) / rx, (y - ay) / ry) - q) * min(rx, ry))
    d = d + .005 * gz(h, w, 34, 34, 5) + .001 * gz(h, w, 9, 9, 6); ic = np.minimum(np.minimum(x - .10, w / 1000 - .10 - x), np.minimum(y - .10, h / 1000 - .10 - y)); m = ss(0, .008, ic + .004 * gz(h, w, 14, 14, 7)); lk = .5 + .5 * np.clip(gz(h, w, 150, 150, 8) * .6 + gz(h, w, 46, 46, 9) * .35, -1, 1)
    su = renk('8fc0b8') * (1 - lk[..., None]) + renk('5f9fa6') * lk[..., None]; su = su * (1 - .16 * np.exp(-(ic / .02) ** 2))[..., None]; derin = ss(.02, .40, d)[..., None]; su = su * (1.10 - .16 * derin); q = m[..., None] * .86; c = k * (1 - q) + (k * .35 + su * .65) * q
    kum = ss(.004, -.004, d)[..., None]; yes = ss(-.030, -.055, d + .010 * gz(h, w, 60, 60, 10))[..., None]; ys = renk('9db25a') * (1 - lk[..., None]) + renk('63883c') * lk[..., None]; orm = ss(.35, .75, gz(h, w, 70, 70, 11))[..., None]; ys = ys * (1 - .45 * orm) + renk('3f6a30') * .45 * orm; c = c * (1 - kum) + renk('ecd59a') * (.97 + .05 * lk[..., None]) * kum; c = c * (1 - yes * .92) + ys * yes * .92
    kiyi = np.exp(-(d / .0036) ** 2)[..., None]; c = c * (1 - .72 * kiyi) + renk('4a3420') * .72 * kiyi
    for n in range(1, 6): z = (np.exp(-((d - .022 * n - .004 * n * n) / .0017) ** 2) * m * (.62 - .10 * n))[..., None]; c = c * (1 - z) + renk('38707c') * z
    I = Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)); D = ImageDraw.Draw(I, 'RGBA'); mr = (62, 40, 22, 225); R = np.random.default_rng(3)
    for ax, ay in ((.90, .58), (1.02, .53), (1.13, .60), (.33, 1.24), (.43, 1.19)):
        s = 62 if ay != .53 else 84; X_, Y_ = ax * 1000, ay * 1000; D.polygon([(X_ - s * .72, Y_ + s * .5), (X_ - s * .1, Y_ - s * .8), (X_ + s * .06, Y_ - s * .62), (X_ + s * .72, Y_ + s * .5)], fill=(214, 186, 134, 255)); D.polygon([(X_ - s * .05, Y_ - s * .76), (X_ + s * .72, Y_ + s * .5), (X_ + s * .10, Y_ + s * .5), (X_ + s * .16, Y_ - s * .1)], fill=(140, 104, 64, 190)); D.line([(X_ - s * .72, Y_ + s * .5), (X_ - s * .1, Y_ - s * .8), (X_ + s * .06, Y_ - s * .62), (X_ + s * .72, Y_ + s * .5)], fill=mr, width=4, joint='curve')
        for t in range(5): u = .15 + .16 * t; D.line([(X_ + s * (-.02 + .7 * u), Y_ + s * (-.68 + 1.1 * u)), (X_ + s * (.02 + .45 * u), Y_ + s * (-.40 + 1.1 * u))], fill=(62, 40, 22, 130), width=2)
    for _ in range(46):
        ax, ay, rx, ry, f = adalar[int(R.integers(0, 2))]; X_, Y_ = (ax + R.normal(0, .42) * rx) * 1000, (ay + .10 + R.normal(0, .42) * ry) * 1000
        if d[int(np.clip(Y_, 0, h - 1)), int(np.clip(X_, 0, w - 1))] > -.05: continue
        r = R.uniform(9, 14); D.line([(X_, Y_), (X_, Y_ + r * 1.5)], fill=mr, width=3); D.ellipse([X_ - r, Y_ - r * 1.3, X_ + r, Y_ + r * .6], fill=(66, 104, 46, 255), outline=(38, 58, 26, 255), width=2); D.ellipse([X_ - r * .7, Y_ - r * 1.1, X_ + r * .1, Y_ - r * .2], fill=(132, 166, 78, 170))
    P = [(.46, 1.10), (.52, .96), (.66, .90), (.80, .98), (.98, 1.04), (1.13, .98), (1.16, .86), (1.08, .76)]; P = np.array(P) * 1000; t = np.linspace(0, len(P) - 1, 200); Q = np.stack([np.interp(t, np.arange(len(P)), P[:, j]) for j in (0, 1)], -1); Q = np.stack([np.convolve(np.pad(Q[:, j], 12, 'edge'), np.ones(25) / 25, 'valid') for j in (0, 1)], -1)
    for a in range(0, 196, 10): D.line([tuple(q) for q in Q[a:a + 6]], fill=(176, 48, 30, 235), width=9)
    X_, Y_ = Q[-1]; D.line([(X_ - 22, Y_ - 40), (X_ + 22, Y_ + 4)], fill=(176, 48, 30, 255), width=11); D.line([(X_ + 22, Y_ - 40), (X_ - 22, Y_ + 4)], fill=(176, 48, 30, 255), width=11)
    for e, g in ((100, 7), (116, 3)): D.rectangle([e, e, w - e, h - e], outline=(74, 50, 28, 235), width=g)
    X_, Y_ = 430, 1800
    for j in range(8): a = j * math.pi / 4 + math.pi / 8 * 0; L = 118 if j % 2 == 0 else 66; e, f = (math.cos(a), math.sin(a)), (math.cos(a + math.pi / 2), math.sin(a + math.pi / 2)); g = 17 if j % 2 == 0 else 11; D.polygon([(X_, Y_), (X_ + e[0] * 22 + f[0] * g, Y_ + e[1] * 22 + f[1] * g), (X_ + e[0] * L, Y_ + e[1] * L)], fill=(58, 44, 34, 240)); D.polygon([(X_, Y_), (X_ + e[0] * 22 - f[0] * g, Y_ + e[1] * 22 - f[1] * g), (X_ + e[0] * L, Y_ + e[1] * L)], fill=(206, 164, 92, 240))
    D.ellipse([X_ - 84, Y_ - 84, X_ + 84, Y_ + 84], outline=(62, 40, 22, 200), width=3); c = np.asarray(I.filter(ImageFilter.GaussianBlur(.8)), np.float32) / 255
    for q, pos in ((h / 3, 'y'), (2 * h / 3, 'y'), (w / 2, 'x')): e = (np.arange(h)[:, None] if pos == 'y' else np.arange(w)[None]) - q; c = c * (1 - .16 * np.exp(-(e / 4.) ** 2) + .07 * np.exp(-((e - 9) / 7.) ** 2))[..., None]                    # kat izleri
    kn = np.minimum(np.minimum(x, w / 1000 - x), np.minimum(y, h / 1000 - y)); lek = ss(.12, 0, kn + .030 * gz(h, w, 90, 90, 12))[..., None]; c = c * (1 - .38 * lek) + c * renk('a8743c') * .38 * lek; return c * (1 + .02 * gz(h, w, 2.2, 2.2, 13))[..., None]
def yaz(ad, c): Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{C}/{ad}.png')
os.makedirs(C, exist_ok=True); L = [tahta(i, *t) for i, t in enumerate(TAHTA)]; c, yk = np.concatenate([q[0] for q in L])[:H], np.concatenate([q[1] for q in L])[:H]
if len(c) < H: c, yk = [np.concatenate([q, q[-1:].repeat(H - len(q), 0)]) for q in (c, yk)]
c, yk = cizik(c, yk); yaz('tahta_r', c); np.save(f'{C}/tahta_y.npy', yk.astype(np.float32)); Image.fromarray(((np.clip(yk + .2, 0, .25) / .25) * 65535).astype(np.uint16)).save(f'{C}/tahta_y.png'); yaz('harita_r', harita()); print('tamam', c.shape, float(yk.min()), float(yk.max()))
