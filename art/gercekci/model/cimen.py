"""Üstten görünen gerçek çimen: karo (1,5 m) olarak dikişsiz renk + eğim/yükseklik.
Kullanım: python -I art/gercekci/model/cimen.py <çıktı> [boy=1024]
grass.png    renk (sRGB; ortalaması sabit, adanın kendi yeşiliyle çarpılır)
grass_n.png  rg: eğim, b: yükseklik (dipteki karanlık buradan)
"""
import sys, math
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter as bul
cik = sys.argv[1]; N = int(sys.argv[2]) if len(sys.argv) > 2 else 1024; K = 2; W = N * K; M = W / 1.5      # M: piksel / metre
r = np.random.RandomState(7)
def hx(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float)
im = Image.new('RGB', (W, W), (38, 34, 20)); hi = Image.new('L', (W, W), 0); d, dh = ImageDraw.Draw(im), ImageDraw.Draw(hi)
# dipte kuru ot ve toprak kırıntısı
for _ in range(5200):
    x, y, a, l, w = r.rand() * W, r.rand() * W, r.rand() * 6.283, r.uniform(.02, .07) * M, r.uniform(.0012, .003) * M
    c = tuple((hx('#6B5A34') * r.uniform(.45, 1.0)).astype(int)); dx, dy = math.cos(a), math.sin(a)
    for ox in (-W, 0, W):
        for oy in (-W, 0, W):
            if -l < x + ox < W + l and -l < y + oy < W + l: d.line([(x + ox, y + oy), (x + ox + dx * l, y + oy + dy * l)], fill=c, width=max(1, int(w)))
KOK, ORTA, UC = hx('#2C3A14'), hx('#5E7A2A'), hx('#93A94A'); KURU, SOLUK = hx('#A89A5C'), hx('#7F9A52')
gx = np.arange(W) / W
# iri ölçekte yatma yönü: çimen öbek öbek aynı yöne yatar
f1, f2 = r.uniform(0, 6.28, 6), r.uniform(0, 6.28, 6)
def yon(x, y):
    u, v = x / W * 6.283, y / W * 6.283
    return 1.3 * math.sin(u + f1[0]) + 1.1 * math.sin(v + f1[1]) + .8 * math.sin(2 * u + v + f1[2]) + .7 * math.sin(2 * v - u + f1[3])
say = 62000
for k in range(say):
    t = k / say                                  # alttan üste: üsttekiler açık ve uzun
    x, y = r.rand() * W, r.rand() * W; a = yon(x, y) + r.normal() * .95; l = r.uniform(.030, .085) * M * (.7 + .5 * t); w = r.uniform(.0016, .0034) * M
    kiv = r.normal() * .5; sec = r.rand(); ton = r.uniform(.78, 1.16); p = []
    q, qx, qy = a, x, y
    for i in range(5): p.append((qx, qy, q)); q += kiv / 4; qx += math.cos(q) * l / 4; qy += math.sin(q) * l / 4
    uc = UC if sec < .80 else SOLUK if sec < .93 else KURU; orta = ORTA if sec < .93 else KURU * .8; kok = KOK if sec < .93 else hx('#5A4C28')
    yan = math.sin(a - .8) * .10
    for ox in (-W, 0, W):
        if not -l < x + ox < W + l: continue
        for oy in (-W, 0, W):
            if not -l < y + oy < W + l: continue
            for i in range(4):
                (x0, y0, a0), (x1, y1, a1) = p[i], p[i + 1]; s = (i + .5) / 4; e = [1, .95, .75, .42, .05]
                c = kok + (orta - kok) * min(1, s * 2) if s < .5 else orta + (uc - orta) * (s * 2 - 1)
                c = c * ton * (.50 + .50 * t) * (1 + yan)
                n0, n1 = (-math.sin(a0) * w * e[i], math.cos(a0) * w * e[i]), (-math.sin(a1) * w * e[i + 1], math.cos(a1) * w * e[i + 1])
                A, B = (x0 + ox, y0 + oy), (x1 + ox, y1 + oy); h = int(255 * min(1, (.12 + .60 * t) + .30 * s))
                # iki yüz: damarın bir yanı açık bir yanı koyu (yaprak V kesitli)
                for z, kk in ((1, 1.10), (-1, .86)):
                    pl = [A, B, (B[0] + n1[0] * z, B[1] + n1[1] * z), (A[0] + n0[0] * z, A[1] + n0[1] * z)]
                    d.polygon(pl, fill=tuple(int(min(255, max(0, v))) for v in c * kk)); dh.polygon(pl, fill=max(0, min(255, h + (0 if z > 0 else -9))))
im = im.resize((N, N), Image.LANCZOS); h = np.asarray(hi.resize((N, N), Image.BOX), float) / 255
c = (np.asarray(im, float) / 255) ** 2.2
g = lambda a, s: bul(a, s, mode='wrap')
ao = np.clip(1 - (g(h, 5) - h) * 1.5, .35, 1.12); c *= ao[..., None]
iri = g(c.mean(2), 60); c *= (iri.mean() / iri)[..., None] ** .85                # karo seçilmesin: iri ton eşitlenir
c *= .115 / c[..., 1].mean()
Image.fromarray((np.clip(c, 0, 1) ** (1 / 2.2) * 255 + .5).astype(np.uint8)).save(cik + '/grass.png', optimize=True)
hb = g(h, .7); gy, gx = (np.roll(hb, -1, 0) - np.roll(hb, 1, 0)), (np.roll(hb, -1, 1) - np.roll(hb, 1, 1)); k = 2.6
n = np.stack([-gx * k, gy * k, h], -1); n[..., :2] = n[..., :2] / np.sqrt(1 + (n[..., :2] ** 2).sum(-1, keepdims=True)) * .5 + .5
Image.fromarray((np.clip(n, 0, 1) * 255 + .5).astype(np.uint8)).save(cik + '/grass_n.png', optimize=True)
print('CIMEN tamam', c.reshape(-1, 3).mean(0).round(4), flush=True)
