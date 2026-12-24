"""Uygulama simgesi: beş arkadaş, bugünkü simgenin resim diliyle (gün batımı, palmiye, deniz, kum; yumuşak boyanmış hacim, güneşten sıcak kenar ışığı).
   python plaka.py ; python ciz.py <çıktı klasörü> [ad …] [boy]     (ad: okti cit seki tini komur)
Kural: arkadaş kumda oturur, ayırt edici uzvu görünür, elinde inci; sağ alt köşe (Moyo rozeti) boş kalır."""
import os, sys
import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates
from firca import Tuval, rgb, mix, smin, step, gf, egri
D = os.path.dirname(os.path.abspath(__file__)); B = np.broadcast_to
RIM = dict(rim='#fff3bf', rimg=1.)


def zemin(t, ufuk=300, kiyi=640, sol=100):
    """Arka plan: palmiye köşeye çekilir (yaprağı kulağa karışmasın), ufuk yükselir (sıcak renkli baş serin denizin önünde kalsın)."""
    p = np.asarray(Image.open(D + '/plaka.png').convert('RGB')) / 255.; n = p.shape[0]; H = 373.
    x = sol + t.X * (1 - sol / 1000); y = np.where(t.Y < ufuk, H - (ufuk - t.Y) * .95, np.where(t.Y < kiyi, H + (t.Y - ufuk) * (kiyi - H) / (kiyi - ufuk), t.Y)); y = np.clip(y, 0, 1000)
    t.im = np.stack([map_coordinates(p[..., k], [y * n / 1000 - .5, x * n / 1000 - .5], order=1, mode='nearest') for k in range(3)], -1)


def yer(t, cx, cy, rx, g=.55):
    for k, a in ((1.25, .5), (.95, .8)): t.bas('#7a3b1e', np.exp(-(((t.X - cx - 14) / (rx * k)) ** 2 + ((t.Y - cy) / (rx * .16 * k)) ** 2) ** 1.4) * g * a)


def goz(t, cx, cy, r, iris, koyu, bak=0., ic=None, kapak='#1d2c66'):
    """Bugünkü simgenin gözü: ince ak, koyu iri bebek, altta renk ışıması, iki parlama."""
    d = t.ell(cx, cy, r * .94, r * 1.05); t.golge(d, 0, r * .05, r * .10, .38, koyu, ic); ad = t.ort(d)
    t.bas(kapak, t.ort(d - r * .03, 3.5) * .38); t.bas('#ffffff', ad); t.bas('#a9b6de', ad * step(-r * .42, 0, d) * step(cy + r * .7, cy - r, t.Y) * .55)
    ix, iy = cx + bak * r, cy + r * .03; di = t.ell(ix, iy, r * .80, r * .90); u = np.clip((t.Y - iy) / r * .55 + .5, 0, 1)
    t.bas(mix(B(rgb('#0c1030'), t.im.shape), B(rgb(koyu), t.im.shape), step(.25, .75, u)), t.ort(di, 1.6) * ad)
    h = np.exp(-(((t.X - ix) / (r * .56)) ** 2 + ((t.Y - iy - r * .50) / (r * .30)) ** 2) ** 1.4); t.bas(iris, h * .62 * t.ort(di + r * .05, 3) * ad)
    t.bas('#0a0c24', t.ort(t.ell(ix, iy - r * .06, r * .44, r * .50), r * .10) * ad * .9)
    t.bas(kapak, t.ort(np.maximum(d - r * .07, -t.ell(cx, cy + r * .12, r * 1.02, r * 1.10)), 2) * .7)
    t.bas('#ffffff', t.ort(t.ell(ix + r * .26, iy - r * .38, r * .21, r * .22), 1.6)); t.bas('#ffffff', t.ort(t.ell(ix + r * .46, iy - r * .08, r * .075, r * .08), 1.4) * .95); t.bas('#dfeaff', t.ort(t.ell(ix - r * .34, iy + r * .42, r * .12, r * .13), 2.5) * .75)


def kas(t, cx, cy, g, yon, renk):
    """Kısa, yumuşak fırça vuruşu; yon: dış uca doğru eğim (-1 sol, 1 sağ)."""
    y = 1 if yon > 0 else -1; d = t.kol([(cx - y * g, cy + 2), (cx, cy - 7), (cx + y * g, cy + 8)], [6.5, 10.5, 6], 16); t.bas(renk, t.ort(d, 2.2) * .72)


def gulus(t, cx, cy, g, y, koyu='#5a1730'):
    """Küçük açık gülüş: uçları yukarı kıvrık."""
    x = (t.X - cx) / g; ust = cy - (np.abs(x) ** 2.4) * y * .30; alt = cy + y * np.sqrt(np.clip(1 - np.abs(x) ** 2.2, 0, 1)) - (np.abs(x) ** 2.4) * y * .30
    d = gf(np.maximum(np.maximum(ust - t.Y, t.Y - alt), (np.abs(x) - 1) * g), 2 * t.b); a = t.ort(d, 1.4); t.bas(koyu, t.ort(d - 4, 2)); t.bas('#7a1f3a', a); t.bas('#ff8b97', t.ort(t.ell(cx, cy + y * .98, g * .56, y * .46), 2) * a)
    for s in (-1, 1): t.bas(koyu, t.ort(t.kol([(cx + s * (g - 4), cy - y * .27), (cx + s * (g + 8), cy - y * .48)], [4.4, 3], 6), 1.5) * .9)


def cil(t, noktalar, renk, ic, g=.45):
    for x, y, r in noktalar: t.bas(renk, t.ort(t.ell(x, y, r, r * .8, -25), 3) * g * t.ort(ic + 6))


def avuc(t, K, cx, cy, parmak, boy=(20, 24)):
    """İnciyi alttan tutan el: avuç bileğe bağlı, parmaklar incinin önünde."""
    d = t.ell(cx, cy, 46, 34)
    for x, y in parmak: d = smin(d, smin(t.kol([(cx + (x - cx) * .55, cy - 4), (x, y)], [boy[0], boy[0] * .85], 8), t.ell(x, y, boy[1], boy[1] * 1.06), 10), 7)
    t.golge(d, 0, 6, 7, .28); t.sekil(d, R=24, **K)


def derin(t, cx, cy, r=165, ufuk=300): t.bas('#138aa6', np.exp(-(((t.X - cx) / r) ** 2 + ((t.Y - cy) / (r * .95)) ** 2) ** 1.6) * step(ufuk - 1, ufuk + 40, t.Y) * step(-30, 40, 612 + (t.X - 700) * .10 - t.Y) * .62)


def inci(t, cx, cy, r):
    """Krem, sedefli inci: sıcak gölge, arkadan güneş, tek net parlama."""
    t.isik(cx, cy, r * 1.5, '#ffe9b0', .14); d = t.ell(cx, cy, r, r); a = t.ort(d); t.golge(d, 0, 7, 8, .28); f = lambda h: B(rgb(h), t.im.shape); q = np.hypot(t.X - cx + r * .30, t.Y - cy + r * .34) / r
    c = mix(f('#fffaf0'), f('#f6ddd0'), step(.15, .80, q)); c = mix(c, f('#d3a294'), step(.72, 1.28, q) * .95); c = mix(c, f('#ffe6c4'), np.exp(-((d + 7) / 7) ** 2) * step(-.2, .9, ((t.X - cx) * .8 + (t.Y - cy) * .5) / r) * .85)
    t.bas(c, a); t.bas('#a87468', step(-3.5, 0, d) * a * .35); t.bas('#ffffff', gf(t.ort(t.ell(cx + r * .16, cy - r * .46, r * .24, r * .17, 28)), 2.2 * t.b))


def tuy(t, ic, renk, n, kutu, boy=22, g=.20, tohum=1):
    """Birkaç yumuşak tüy vuruşu: boyanmış yüzey."""
    q = np.random.default_rng(tohum); a = np.zeros_like(t.X); x0, y0, x1, y1 = kutu
    for _ in range(n):
        x, y = q.uniform(x0, x1), q.uniform(y0, y1); s = (x - (x0 + x1) / 2) / (x1 - x0) * .9; i0, i1, j0, j1 = [int(np.clip(v * t.b, 0, t.n)) for v in (y - 6, y + boy + 6, x - boy, x + boy)]
        if i1 - i0 < 3 or j1 - j0 < 3: continue
        X, Y = t.X[i0:i1, j0:j1], t.Y[i0:i1, j0:j1]; h = np.clip((Y - y) / boy, 0, 1); d = np.abs(X - x - s * h * boy) - 2.4 * np.sin(np.pi * h); a[i0:i1, j0:j1] = np.maximum(a[i0:i1, j0:j1], np.clip(.6 - d, 0, 1) * (h > 0) * (h < 1))
    t.bas(renk, a * t.ort(ic + 12) * g)


def ayak(t, cx, cy, K, taban, r=74, rot=0, parmak=3, ucr=None):
    """Bize bakan ayak: taban ve parmaklar."""
    d = t.ell(cx, cy, r, r * .92, rot); uc = []
    for k in range(parmak): a = np.radians(-90 + rot + (k - (parmak - 1) / 2) * 40); uc.append((cx + r * .82 * np.cos(a), cy + r * .78 * np.sin(a)))
    for q in uc: d = smin(d, t.ell(*q, r * .36, r * .36), 16)
    t.golge(d, 0, 8, 12, .32); t.sekil(d, R=r * .75, **K); t.bas(taban, t.ort(t.ell(cx, cy + r * .10, r * .50, r * .44, rot), 7) * .9)
    for q in uc: t.bas(ucr or taban, t.ort(t.ell(*q, r * .19, r * .19), 4) * .9)


def okti(t):
    """Bugünkü simgenin Okti'si aynen; fener ve kumdaki küçük eşya kalkar, karakter büyür."""
    n = 1024; a = np.asarray(Image.open(D + '/../moyo_oyun/src_okti_m1.png').convert('RGB').resize((n, n), Image.LANCZOS)) / 255.; p = np.asarray(Image.open(D + '/plaka.png').convert('RGB')) / 255.
    v = (np.arange(n) + .5) / 1.024; X, Y = np.meshgrid(v, v); m = np.zeros_like(X); e = lambda x, y, r, q: ((X - x) / r) ** 2 + ((Y - y) / q) ** 2 < 1
    for k in (e(175, 893, 118, 82), e(400, 930, 130, 56), e(590, 947, 66, 44), e(40, 641, 30, 22), e(960, 648, 34, 30), e(745, 850, 34, 24), e(825, 818, 26, 16), (X > 885) & (Y > 235) & (Y < 385)): m = np.maximum(m, k)
    m = gf(m, 5)[..., None]; a = a * (1 - m) + p * m; o = 1.04; w = int(n / o); x0, y0 = 22, 39; t.im = np.clip(np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype('uint8')).crop((x0, y0, x0 + w, y0 + w)).resize((t.n, t.n), Image.LANCZOS)) / 255., 0, 1)


def otur(t, K, karin, cx=430, gx=165, gy=185, cy=715):
    d = t.ell(cx, cy, gx, gy); t.golge(d, 0, 12, 16, .3); t.sekil(d, R=140, hale=.6, **K)
    if karin: t.bas(karin, t.ort(t.ell(cx, cy + 25, gx * .64, gy * .74), 24) * t.ort(d) * .95)
    return d


def kolsag(t, K, yol=((555, 640), (680, 690), (758, 610)), r=(50, 46, 40)): d = t.kol(list(yol), list(r)); t.golge(d, 0, 8, 10, .25); t.sekil(d, R=44, hale=.5, **K)
def kolsol(t, K, yol=((315, 640), (235, 720), (250, 810)), r=(50, 46, 42)): d = t.kol(list(yol), list(r)); t.golge(d, 0, 8, 10, .25); t.sekil(d, R=44, hale=.5, **K)


def seki(t):
    zemin(t, 262, sol=20); t.bas('#ff8257', np.exp(-(((t.X - 400) / 330) ** 2 + ((t.Y - 150) / 105) ** 2) ** 1.5) * step(262, 250, t.Y) * .42); K = dict(renk='#ff9f1a', koyu='#c94a0c', acik='#ffd65c', **RIM); U = dict(renk='#ff7d2e', koyu='#c2410f', acik='#ffb978', **RIM); derin(t, 806, 480, ufuk=262); yer(t, 400, 905, 420, .7); leke = '#e8581c'
    p = [(400, 846), (245, 893), (128, 832), (106, 694), (170, 602), (240, 640), (222, 708)]; r = [82, 74, 62, 51, 41, 30, 16]; ku = t.kol(p, r); t.golge(ku, 0, 14, 16, .3)
    t.sekil(ku, R=60, desen=lambda c: mix(c, B(rgb('#f4721f'), c.shape), step(900, 640, t.Y) * .5), hale=.7, **K)
    cil(t, [(*egri(p, 60)[i], q) for i, q in ((10, 20), (16, 24), (23, 22), (30, 18), (37, 14))], leke, ku, .75)
    kolsag(t, K, ((560, 660), (690, 690), (778, 600))); gov = otur(t, K, '#fff0c4', gx=158); kolsol(t, K)
    for q in ((222, 832), (258, 846), (294, 834)): d = t.ell(*q, 25, 23); t.golge(d, 0, 4, 5, .25); t.sekil(d, R=22, **U)
    ayak(t, 322, 868, K, '#ff8a3d', 70, -14, 3, '#ff7d2e'); ayak(t, 545, 868, K, '#ff8a3d', 70, 14, 3, '#ff7d2e'); cil(t, ((575, 690, 15), (560, 740, 11), (300, 700, 12)), leke, gov, .7)
    bas = smin(smin(t.ell(430, 440, 312, 168), t.ell(262, 312, 134, 134), 70), t.ell(598, 312, 134, 134), 70); bas = smin(bas, t.ell(430, 345, 200, 140), 60); t.golge(bas, 0, 16, 18, .32)
    t.sekil(bas, R=190, desen=lambda c: mix(c, B(rgb('#fff0c8'), c.shape), step(425, 520, t.Y - 58 * np.cos((t.X - 430) / 165) + 52)), parla=.2, hale=.9, **K)
    cil(t, ((152, 425, 21), (186, 400, 10), (706, 420, 21), (672, 402, 10), (365, 330, 13), (498, 336, 13), (392, 375, 8), (472, 372, 8)), leke, bas, .7)
    for x, y, q in ((430, 288, 35), (368, 232, 23), (492, 232, 23), (430, 196, 20)): d = t.ell(x, y, q, q * 1.02); t.golge(d, 0, 6, 6, .42, '#7a2c10', bas - 14); t.sekil(d, '#3a66e0', '#1b2a8c', '#8fb8ff', R=q, parla=.8, rim='#ffe9b8', rimg=.5)
    for x, b in ((262, .10), (598, -.10)): goz(t, x, 318, 93, '#38b8f0', '#123f9c', b, bas, '#7a3410')
    t.yanak(178, 510, 38, '#ff7a6a', .75, bas); t.yanak(682, 510, 38, '#ff7a6a', .75, bas)
    for x in (408, 452): t.bas('#b5541c', t.ort(t.ell(x, 430, 7, 5), 2))
    gulus(t, 430, 500, 104, 62); avuc(t, U, 798, 606, ((722, 538), (798, 530), (876, 540)), (17, 25)); inci(t, 800, 502, 72)


def cit(t):
    zemin(t, sol=60); t.bas('#ff9a5c', step(330, 230, t.X) * step(300 + 20, 300 - 40, t.Y) * .58); K = dict(renk='#c8783a', koyu='#7f3f1c', acik='#f2b272', **RIM); derin(t, 790, 490); yer(t, 410, 905, 410); yol = [(340, 868), (212, 832), (150, 684), (166, 512)]; rr0 = [54, 86, 90, 16]
    ku = t.kol(yol, rr0); t.golge(ku, 0, 14, 16, .32); t.sekil(ku, '#6b3d26', '#3d2118', '#a56a40', R=90, **RIM); n = 10; p = egri(yol, n); rr = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, 4), rr0)
    for i in range(n - 1, 0, -1):                                                                      # kozalak pulları: uçtan dibe, sivri uçlu
        e = p[i] - p[i - 1]; e = e / np.hypot(*e); nr = np.array([-e[1], e[0]])
        for k in ((-.92, .92, 0) if i % 2 else (-.48, .48)):
            f = e + nr * k * .85; f /= np.hypot(*f); g = np.array([-f[1], f[0]]); w = rr[i] * .46 + 8; h = rr[i] * .60 + 14; q = p[i - 1] + nr * rr[i] * k * .74 + f * h * .30; ac = np.degrees(np.arctan2(f[1], f[0]))
            d = smin(-smin(-t.ell(*(q + g * w * .55), h * 1.02, w * 1.32, ac), -t.ell(*(q - g * w * .55), h * 1.02, w * 1.32, ac), 5), 1e6, 1); t.golge(d, 0, 6, 9, .32, '#3a1c10'); t.sekil(d, '#b9733f', '#6b3620', '#f6c48c', R=24, hale=.55, **RIM)
    P = dict(renk='#f3c58c', koyu='#b3692f', acik='#ffe9c8', **RIM); kolsag(t, K); gov = otur(t, K, '#ffe8c2'); tuy(t, gov, '#8a4a22', 34, (270, 540, 590, 880), tohum=2); kolsol(t, K); d = t.ell(256, 826, 48, 40); t.sekil(d, R=36, **P); ayak(t, 322, 868, P, '#e39a74', 70, -14); ayak(t, 545, 868, P, '#e39a74', 70, 14)
    for sx in (-1, 1):                                                                                 # yaprak kulaklar
        o = 430; uc = (o + sx * 352, 78); d = t.cokgen(np.vstack([egri([(o + sx * 135, 270), (o + sx * 160, 120), (o + sx * 265, 72), uc], 26), egri([uc, (o + sx * 345, 200), (o + sx * 285, 300), (o + sx * 155, 335)], 26)])); t.golge(d, 0, 10, 12, .25); t.sekil(d, '#86c93e', '#2f7f3a', '#d3f07a', R=70, hale=.6, **RIM)
        t.bas('#eaffb0', t.ort(t.kol([(o + sx * 155, 290), (o + sx * 245, 185), uc], [8, 5, 1]), 1.5) * .8)
        for u, v in ((.30, .8), (.52, .7), (.72, .45)):
            bx, by = o + sx * (155 + 190 * u), 290 - 205 * u
            for w in (1, -1): t.bas('#eaffb0', t.ort(np.maximum(t.kol([(bx, by), (bx + sx * (50 if w > 0 else 4) * v, by - (4 if w > 0 else 60) * v)], [4, 1.6], 6), d + 10), 1.4) * .55)
    bas = smin(t.ell(430, 365, 238, 212), t.ell(430, 445, 250, 142), 56); t.golge(bas, 0, 16, 16, .3)
    t.sekil(bas, R=180, desen=lambda c: mix(mix(c, B(rgb('#ffe6bd'), c.shape), step(.18, -.30, np.hypot((t.X - 430) / 208, (t.Y - 545) / 145) - 1)), B(rgb('#f3c385'), c.shape), step(.2, -.6, np.hypot((t.X - 430) / 50, (t.Y - 200) / 95) - 1) * .8), parla=.10, hale=.9, **K)
    tuy(t, bas, '#8a4a22', 46, (200, 160, 660, 420), tohum=4); tuy(t, bas, '#ffe9c8', 26, (200, 170, 660, 420), g=.25, tohum=5)
    d = t.cokgen(egri([(390, 178), (405, 105), (468, 66), (458, 124), (505, 118), (478, 182)], 40)); t.sekil(d - 5, '#f0bd80', '#b3692f', '#ffe0ae', R=34, **RIM)
    for x, b in ((318, .07), (542, -.07)): goz(t, x, 388, 73, '#e08a2c', '#5a2c14', b, bas, '#4a2412')
    kas(t, 312, 275, 27, -.8, '#7f3f1c'); kas(t, 548, 275, 27, .8, '#7f3f1c'); t.yanak(232, 492, 38, '#ff7f78', .7, bas); t.yanak(628, 492, 38, '#ff7f78', .7, bas); d = t.ell(430, 452, 34, 25); t.sekil(d, '#4a2a2a', '#1d0e14', '#8d6a6a', R=22, parla=.6, **RIM); gulus(t, 430, 508, 54, 44); inci(t, 790, 500, 74)
    avuc(t, P, 776, 598, ((728, 566), (776, 576), (826, 566)))


def tini(t):
    zemin(t); K = dict(renk='#f0698f', koyu='#b8326a', acik='#ffb8c8', **RIM); P = dict(renk='#ff9db6', koyu='#c8416f', acik='#ffd9e2', **RIM); derin(t, 790, 490); yer(t, 415, 905, 370)
    for sx, uc, rot in ((-1, (142, 222), -38), (1, (724, 226), 34)):                                    # boru kulaklar
        o = 430; d = t.kol([(o + sx * 105, 300), (o + sx * 132, 178), (o + sx * 205, 134), uc], [54, 46, 60, 88]); t.golge(d, 0, 12, 14, .28); t.sekil(d, R=60, hale=.7, **K); e = t.ell(uc[0], uc[1] + 6, 100, 85, rot); t.golge(e, 0, 8, 8, .25); t.sekil(e, R=26, **P)
        i = t.ell(uc[0], uc[1] + 8, 75, 62, rot); t.bas(mix(B(rgb('#c98a2c'), t.im.shape), B(rgb('#ffe68a'), t.im.shape), np.clip((t.Y - uc[1] + 66) / 124, 0, 1)), t.ort(i, 2)); t.bas('#5e2a12', t.ort(t.ell(uc[0] - sx * 6, uc[1] - 2, 46, 35, rot), 14) * .9)
    kolsag(t, K); gov = otur(t, K, None, gx=185); tuy(t, gov, '#b8326a', 36, (250, 540, 610, 880), tohum=2)
    for y, w in ((690, 46), (735, 66), (782, 84)): t.bas('#ffe08a', t.ort(t.kol([(430 - w, y), (430 - w * .5, y + 17), (430, y), (430 + w * .5, y + 17), (430 + w, y)], [8.5, 8.5, 8.5]), 1.5))
    kolsol(t, K); d = t.ell(256, 826, 46, 38); t.sekil(d, R=34, **P); ayak(t, 318, 872, P, '#e8638a', 70, -14); ayak(t, 548, 872, P, '#e8638a', 70, 14)
    bas = smin(t.ell(430, 385, 225, 215), t.ell(430, 470, 222, 140), 54); t.golge(bas, 0, 16, 16, .3)
    t.sekil(bas, R=175, desen=lambda c: mix(c, B(rgb('#ffdfe2'), c.shape), step(.12, -.45, np.hypot((t.X - 430) / 186, (t.Y - 530) / 142) - 1)), parla=.18, hale=.9, **K); tuy(t, bas, '#b8326a', 44, (215, 170, 645, 430), tohum=4); tuy(t, bas, '#ffd9e2', 28, (215, 180, 645, 430), g=.28, tohum=5)
    for x, b in ((326, .07), (534, -.07)): goz(t, x, 402, 73, '#2fc9b4', '#0f4f5c', b, bas, '#6d1a48')
    kas(t, 320, 290, 27, -.8, '#b8326a'); kas(t, 540, 290, 27, .8, '#b8326a'); t.yanak(240, 508, 38, '#ff4f7c', .7, bas); t.yanak(620, 508, 38, '#ff4f7c', .7, bas); gulus(t, 430, 500, 60, 48); inci(t, 790, 500, 74)
    avuc(t, P, 776, 598, ((728, 566), (776, 576), (826, 566)))


def komur(t):
    zemin(t, sol=40); K = dict(renk='#5d69b4', koyu='#2b2a66', acik='#a3b0ec', **RIM); P = dict(renk='#ffe0b0', koyu='#c98a5c', acik='#fff4dc', **RIM); derin(t, 790, 480); yer(t, 415, 905, 370)
    kolsag(t, K, ((560, 660), (690, 710), (772, 620)), (58, 54, 48)); otur(t, K, '#98a2e0', gx=182); kolsol(t, K, ((305, 650), (190, 700), (138, 610)), (58, 54, 48))
    def el(cx, cy, yon, r=1., ac=27):                                                                          # kocaman kazıcı el
        for k in range(4):
            a = np.radians(-90 + yon + (k - 1.5) * ac); x, y = np.cos(a), np.sin(a); d = t.kol([(cx + 56 * x * r, cy + 53 * y * r), (cx + 128 * x * r, cy + 122 * y * r)], [28 * r, 10 * r], 14); t.golge(d, 0, 5, 5, .3); t.sekil(d, '#fff6e6', '#c9a48c', '#ffffff', R=20, **RIM)
        d = t.ell(cx, cy, 90 * r, 80 * r); t.golge(d, 0, 10, 10, .3); t.sekil(d, R=64, **P)
    ayak(t, 322, 872, P, '#ffb84e', 70, -14); ayak(t, 545, 872, P, '#ffb84e', 70, 14)
    for x in (202, 658): d = t.ell(x, 320, 41, 44); t.sekil(d, R=38, **K); t.bas('#c98aa6', t.ort(t.ell(x, 323, 22, 24), 5))
    bas = smin(t.ell(430, 350, 236, 236), t.ell(430, 460, 234, 138), 60); t.golge(bas, 0, 16, 16, .3); t.sekil(bas, R=185, parla=.22, hale=.9, **K); d = t.kol([(472, 116), (492, 158), (488, 212)], [8, 21, 5]); t.sekil(d, '#ffb648', '#d97a1e', '#ffe08e', R=18, **RIM)
    for x, b in ((312, .07), (548, -.07)): goz(t, x, 353, 73, '#a866f0', '#3a1a78', b, bas, '#1f1c54')
    kas(t, 306, 240, 27, -.8, '#2b2a66'); kas(t, 554, 240, 27, .8, '#2b2a66'); m = smin(t.ell(430, 480, 124, 88), t.ell(430, 430, 66, 58), 34); t.golge(m, 0, 7, 9, .25, ic=bas); t.sekil(m, '#ffe3bd', '#cf9a78', '#fff6e2', R=74, **RIM)
    t.yanak(236, 478, 36, '#ff6f95', .7, bas); t.yanak(624, 478, 36, '#ff6f95', .7, bas); d = t.ell(430, 420, 54, 39); t.golge(d, 0, 7, 7, .3, ic=m); t.sekil(d, '#f07f86', '#a83c56', '#ffc0bd', R=36, parla=.7, **RIM); gulus(t, 430, 492, 58, 44)
    el(152, 572, -6); t.bas('#ffb84e', t.ort(t.ell(152, 584, 45, 35), 7) * .9); el(790, 585, 4, 1., 38); inci(t, 792, 498, 66)


HEP = dict(okti=okti, cit=cit, seki=seki, tini=tini, komur=komur)
if __name__ == '__main__':
    out = sys.argv[1]; os.makedirs(out, exist_ok=True); boy = int(next((a for a in sys.argv[2:] if a.isdigit()), 1024))
    for ad in [a for a in sys.argv[2:] if a in HEP] or HEP:
        t = Tuval(boy * 2 if boy >= 1024 else boy); HEP[ad](t); t.pil(boy).save(os.path.join(out, ad + '.png')); print(ad, flush=True)
