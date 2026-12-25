"""Yer bitkilerinin ortak resmi (25 Aralık 2026): eğrelti, çimen tutamı, geniş yaprak, acı bakla, çan çiçeği, papatya, gelincik, yonca, çalı dalı, saz.

  $PY -I art/gercekci/model/bitki.py <çıktı klasörü> [boy=2048] [ornek=48]
Çıktı: leaf_flora.png (renk + kesim), leaf_flora_n.png (rg eğim, b gölge). Hücreler KUTU'da (birim: resmin yarısı, köşe sol alt); oyundaki eşi
Runtime/World/PlantMeshes `Cell`. Acı bakla, gelincik ve çalı çiçeği beyaza yakın çizilir: rengi oyunda çeşide göre verilir.
"""
import math, os, random, sys
import numpy as np
ARG = sys.argv[1:]; BURASI = os.path.dirname(os.path.abspath(__file__))
_a = sys.argv; sys.argv = ['x', ARG[0], 'yok'] + ([a for a in ARG[1:] if '=' in a] or ['boy=2048', 'ornek=48']); _s = open(os.path.join(BURASI, 'yaprak.py')).read(); __file__ = os.path.join(BURASI, 'yaprak.py'); exec(_s[:_s.index('\nfor ad in AD:')]); sys.argv = _a

KUTU = dict(egrelti=(0, 0, .5, 1), egrelti2=(1.5, 1, .5, 1), tutam=(.5, 0, 1, 1), genis=(1.5, 0, .25, .5), genis2=(1.75, 0, .25, .5), el=(1.5, .5, .5, .5), yonca=(0, 1, .5, .5), dal=(0, 1.5, .5, .5),
            bakla=(.5, 1, .25, .5), bakla2=(.75, 1, .25, .5), can=(.5, 1.5, .25, .5), can2=(.75, 1.5, .25, .5), saz=(1, 1, .125, .5), basak=(1.125, 1, .125, .5), papatya=(1.25, 1, .25, .25), papatya2=(1.25, 1.25, .25, .25),
            gelincik=(1, 1.5, .25, .25), gelincik2=(1.25, 1.5, .25, .25), kume=(1, 1.75, .25, .25), kume2=(1.25, 1.75, .25, .25))
SAP, YAP, TAC, OT, GEN = 0, 1, 2, 3, 4       # malzeme: sap, damarlı yaprak, taç yaprağı, uzun damarlı ot

def ot_resmi(w=512, h=128):
    u, v = np.meshgrid(np.linspace(0, 1, w), np.linspace(-1, 1, h)); rs = np.random.RandomState(5); a = np.abs(v)
    g = np.asarray(Image.fromarray((rs.rand(18, 26) * 255).astype('uint8')).resize((w, h), Image.BICUBIC)) / 255.; cz = np.asarray(Image.fromarray((rs.rand(h, 9) * 255).astype('uint8')).resize((w, h), Image.BICUBIC)) / 255.
    dam = np.abs(np.sin(v * 21)) ; orta = yum(.16, .03, a); c = np.ones((h, w, 3)) * (.86 + .16 * g + .14 * cz + .07 * dam)[..., None]
    c = c * (1 - .0 * orta[..., None]) + c * np.array([.42, .32, .45]) * orta[..., None]; kuru = yum(.86, 1.0, u + (g - .5) * .12)[..., None]
    return c * (1 - kuru) + np.array([1.9, 1.15, 1.2]) * .8 * kuru, .4 + .25 * dam * (1 - a) - .3 * orta

def genis_resmi(w=768, h=384):
    """Yay gibi uca akan derin damarlar, damar aralarında şişkin yüzey."""
    u, v = np.meshgrid(np.linspace(0, 1, w), np.linspace(-1, 1, h)); rs = np.random.RandomState(9); a = np.abs(v)
    g = lambda k: np.asarray(Image.fromarray((rs.rand(h // k + 3, w // k + 3) * 255).astype('uint8')).resize((w, h), Image.BICUBIC)) / 255.
    q = a ** 1.05 * 7 + (g(90) - .5) * .25; ff = np.abs(q % 1 - .5) * 2; dam = yum(.80, .98, ff) * yum(.03, .10, a); orta = yum(.050, .012, a * (1 + u)); kub = np.sqrt(np.clip(1 - ff ** 2.4, 0, 1)); capraz = yum(.80, .97, np.abs((u * 34 + q * 1.5 + g(24)) % 1 - .5) * 2) * .35
    c = np.ones((h, w, 3)) * (.82 + .20 * g(70) + .08 * g(6) + .13 * kub - .05 * capraz)[..., None]; t = np.clip(orta + dam * .42, 0, 1)[..., None]; c = c * (1 - t) + c * np.array([1.8, 1.38, 1.8]) * t
    return c, .35 + .45 * kub - .06 * capraz + .04 * g(4) - .3 * orta

class B(Kart):
    """Kartın sınırı hücreye göre; yaprak biçimi serbest."""
    def __init__(s, ad): super().__init__(sum(map(ord, ad))); s.w, s.h = KUTU[ad][2:]
    def cubuk(s, p, q, w0, w1, z0, z1, c):
        dx, dy = q[0] - p[0], q[1] - p[1]; n = math.hypot(dx, dy) or 1e-6; nx, ny = -dy / n, dx / n; v = []
        for (x, y), w, z in ((p, w0, z0), (q, w1, z1)):
            for k in range(5): a = math.pi * k / 4; v.append((x + nx * w * math.cos(a), y + ny * w * math.cos(a), z + w * math.sin(a)))
        s.ekle(v, [(k, k + 1, k + 6, k + 5) for k in range(4)], [tuple(c)] * 10, [(.5, .5)] * 10, SAP)
    def yap(s, x, y, z, aci, boy, eni, renk, m=YAP, egim=0., yat=0., kivrim=.15, kat=.25, tepe=.45, dis=(0, 0), donus=0., nu=8, uc=None, siv=1.):
        """x, y: dip; eni: yarı en (birim); donus: boyunca toplam yön değişimi (yay)."""
        ca = aci; v, u_, c = [], [], []; X, Y, Z = x, y, z; ds = boy / nu; vs = (-1, -.5, 0, .5, 1); cy, sy = math.cos(yat), math.sin(yat); uc = renk if uc is None else uc
        nu = max(nu, dis[0] * 2) if dis[0] else nu; ds = boy / nu
        for i in range(nu + 1):
            u = i / nu; g = (math.sin(min(u / tepe, 1) * math.pi / 2) ** .8 if u < tepe else math.cos((u - tepe) / (1 - tepe) * math.pi / 2) ** siv); w = eni * max(g, .02) * (1 + dis[1] * (1 if i % 2 else -1) if dis[0] else 1); r = karis(np.array(renk), np.array(uc), u)
            for q in vs:
                a, zz = q * w, kat * abs(q) * w; a, zz = a * cy - zz * sy, a * sy + zz * cy; v.append((X - math.sin(ca) * a, Y + math.cos(ca) * a, Z + zz)); u_.append((u, q * .5 + .5)); c.append(tuple(r))
            X += math.cos(ca) * ds * math.cos(egim); Y += math.sin(ca) * ds * math.cos(egim); Z += math.sin(egim) * ds - kivrim * boy * (2 * u) / nu; ca += donus / nu
        s.ekle(v, [(i * 5 + k, i * 5 + k + 1, (i + 1) * 5 + k + 1, (i + 1) * 5 + k) for i in range(nu) for k in range(4)], c, u_, m); return X, Y, Z

def egrelti(ad):
    k = B(ad); r = k.r; cift = 30 if ad == 'egrelti' else 24; K0, K1, K2 = lin('#22401C'), lin('#4C7A2E'), lin('#8FB04A'); x, y, a = .25, .004, math.pi / 2 + r.uniform(-.03, .03); L = .945; bk = r.uniform(-.10, .10)
    for i in range(cift):
        t = i / cift; nx, ny = x + math.cos(a) * L / cift, y + math.sin(a) * L / cift; k.cubuk((x, y), (nx, ny), .0052 * (1 - .8 * t), .0052 * (1 - .8 * (t + 1 / cift)), .02, .02, karis(lin('#6E5A2E'), lin('#7E9A44'), t)); a += bk / cift
        if t > .07:
            en_ = .225 * math.sin(math.pi * (.13 + .85 * t ** .80)) ** .75 * (1 if ad == 'egrelti' else .92)
            for yan in (-1, 1):
                b = a - yan * (1.28 - .42 * t + r.uniform(-.06, .06)); l = en_ * r.uniform(.92, 1.05); n = max(5, int(l / .0125)); px, py = nx, ny; z = .015 + r.uniform(-.012, .012); ton = r.uniform(.86, 1.12); dn = yan * .28
                for j in range(n):
                    s = (j + .5) / n; qx, qy = px + math.cos(b) * l / n, py + math.sin(b) * l / n; k.cubuk((px, py), (qx, qy), .0013, .0010, z, z, K1 * .9); b += dn / n; yb = .0235 * (1 - s) ** .55 * (.6 + .5 * en_ / .225) + .003
                    re = karis(K0, K1, min(1, .25 + s * 1.2)) if s < .6 else karis(K1, K2, (s - .6) * 1.5 + .25 * t)
                    for yy in (-1, 1): k.yap(px, py, z + .001 * yy, b + yy * r.uniform(.95, 1.15), yb * r.uniform(.95, 1.15), yb * .40, re * ton * r.uniform(.88, 1.12), YAP, r.uniform(-.25, .1), yy * .2, .1, .3, .35, nu=4)
                    px, py = qx, qy
                k.yap(px, py, z, b, .014, .0035, K2 * ton, nu=3)
        x, y = nx, ny
    k.yap(x, y, .02, a, .02, .004, K2, nu=3); return k

def tutam(ad):
    k = B(ad); r = k.r; D, O, U = lin('#26401A'), lin('#5C8230'), lin('#A3B858')
    for i in range(64):
        f = r.uniform(-1, 1); f = f * abs(f) ** .25; x = .5 + f * .075 + r.uniform(-.02, .02); boy = r.uniform(.42, .98) * (1 - .34 * abs(f)); don = -f * r.uniform(.35, 1.25) - r.uniform(-.18, .18); a = math.pi / 2 - f * .42 + r.uniform(-.10, .10); ton = r.uniform(.78, 1.18)
        uc = U if r.random() < .84 else lin('#C2AE68'); kk = i / 64; k.yap(x, .0, -.10 + .20 * kk, a, boy * .97, r.uniform(.0048, .0092), O * ton * (.55 + .5 * kk), OT, 0, r.uniform(-.5, .5), .0, .5, .22, donus=don, nu=16, uc=uc * ton * (.7 + .35 * kk))
    for i in range(5):      # başaklar
        f = r.uniform(-.8, .8); x, y, a = .5 + f * .05, 0., math.pi / 2 - f * .34; L = r.uniform(.72, .86); don = -f * .35
        for j in range(16): nx, ny = x + math.cos(a) * L / 16, y + math.sin(a) * L / 16; k.cubuk((x, y), (nx, ny), .0022, .0020, .12, .12, karis(O, lin('#B7A86A'), j / 15)); x, y = nx, ny; a += don / 16
        basakla(k, x, y, a, .11, .13)
    return k

def basakla(k, x, y, a, L, z, kal=1.):
    r = k.r; R = lin('#C9B47A')
    for j in range(15):
        t = j / 15; px, py = x + math.cos(a) * L * t, y + math.sin(a) * L * t
        for yan in (-1, 1): k.yap(px, py, z + r.uniform(0, .01), a + yan * r.uniform(.22, .42), L * .20 * (1 - .45 * t) * kal, L * .034 * kal, R * r.uniform(.75, 1.15), TAC, .1, 0, .0, .5, .4, nu=5)

def genis(ad):
    k = B(ad); r = k.r; ton = 1 if ad == 'genis' else .9; ucx = .125; d = lin('#2F5426') if ad == 'genis' else lin('#355B2C')
    k.cubuk((ucx, 0), (ucx, .05), .0055, .0045, 0, 0, d * 1.6); k.yap(ucx, .035, 0, math.pi / 2 + r.uniform(-.04, .04), .455, .108 if ad == 'genis' else .088, d * 1.55 * ton, egim=0, yat=0, kivrim=.05, kat=.16, tepe=.40 if ad == 'genis' else .46, donus=r.uniform(-.12, .12), nu=26, uc=lin('#6E9440') * ton, siv=.85, m=GEN); return k

def el(ad):
    k = B(ad); r = k.r
    for i in range(10): b = i * .6283 + r.uniform(-.06, .06); k.yap(.25 + .008 * math.cos(b), .25 + .008 * math.sin(b), .01 + .004 * (i % 2), b, r.uniform(.195, .232), r.uniform(.028, .034), lin('#3A6530') * r.uniform(.85, 1.1), YAP, .05, r.uniform(-.15, .15), .04, .40, .55, nu=14, uc=lin('#7CA048'), siv=.7)
    k.cubuk((.243, .25), (.257, .25), .010, .010, .02, .02, lin('#9DB760')); return k

def bakla(ad):
    k = B(ad); r = k.r; x0 = .125; H = .46; k.cubuk((x0, 0), (x0, H), .0050, .0022, 0, 0, lin('#7FA05A')); hal = 19
    for i in range(hal):
        t = i / (hal - 1); y = .035 + (H - .04) * t ** .93; R = .068 * (1 - t ** 1.6 * .86); n = 9 if t < .8 else 6; tomur = yum(.72, 1, t)
        for q in range(n):
            th = (q + (i % 2) * .5) / n * 2 * math.pi; cx, cz = math.sin(th), math.cos(th)
            if cz < -.25: continue
            px, pz = x0 + cx * R * .55, cz * R * .55; a = math.atan2(.35 + .5 * tomur, cx) if abs(cx) > .12 else math.pi / 2; l = .036 * (1 - .62 * tomur) * r.uniform(.9, 1.1); isik = (.62 + .38 * max(cz, 0)) * r.uniform(.88, 1.06)
            alt, ust = np.array([.80, .74, .92]) * isik, np.array([1., .98, 1.]) * isik; ta = np.array([.62, .74, .42]); alt, ust = karis(alt, ta, tomur * .75), karis(ust, ta * 1.15, tomur * .6)
            k.yap(px, y, pz, a - .35 * (1 if cx > 0 else -1), l, l * .34, alt, TAC, .15, cx * .8, -.05, .55, .55, nu=7); k.yap(px, y + l * .18, pz + .004, a + .55 * (1 if cx > 0 else -1), l * .86, l * .40, ust, TAC, .3, cx * .6, -.12, .35, .6, nu=7)
    return k

def can(ad):
    k = B(ad); r = k.r; x, y, a = .10, 0., math.pi / 2 + .02; L = .50; n = 22; yer = []
    for i in range(n):
        t = i / n; nx, ny = x + math.cos(a) * L / n, y + math.sin(a) * L / n; k.cubuk((x, y), (nx, ny), .0040 * (1 - .6 * t), .0040 * (1 - .6 * t), 0, 0, karis(lin('#4E6E34'), lin('#5D4F78'), t)); a -= (.0 if t < .45 else .10) * (1 if ad == 'can' else .8); x, y = nx, ny
        if t > .38 and i % 1 == 0: yer.append((x, y, t))
    for i, (px, py, t) in enumerate(yer):
        yan = 1 if (i % 3) else -1; s = .052 * (1 - .50 * yum(.7, 1, t)); hx, hy = px + yan * s * .42, py - s * .10; k.cubuk((px, py), (hx, hy), .0015, .0015, .01, .012, lin('#6A5A8C'))
        A, C = lin('#5B4FA8'), lin('#8E86D6'); b0 = -math.pi / 2 + yan * r.uniform(.05, .35); to = r.uniform(.86, 1.12); z = .012 + (i % 3) * .008
        for q in (-1, 1, -.5, .5, 0):     # çan: önde orta taç, yanlarda kıvrılan uçlar
            k.yap(hx + q * s * .10, hy, z + .004 * (1 - abs(q)), b0 + q * .20, s * 1.0, s * .17, A * to * (.78 + .22 * (1 - abs(q))), TAC, .0, q * -.7, -.12 if q else 0, .30, .55, donus=q * 1.3, nu=9, uc=C * to)
    return k

def saz(ad):
    k = B(ad); r = k.r; x = .0625
    if ad == 'basak':
        k.cubuk((x, 0), (x, .20), .0032, .0028, 0, 0, lin('#9C9450')); basakla(k, x, .19, math.pi / 2, .24, .005, 1.0); return k
    k.cubuk((x, 0), (x, .13), .0060, .0056, 0, 0, lin('#7F9150')); k.cubuk((x, .385), (x, .49), .0034, .0012, 0, 0, lin('#A48A52'))
    v = []; f = []; c = []; u_ = []; nu, nv = 40, 18; C0, C1 = lin('#4A2C18'), lin('#7A4C2A')
    for i in range(nu + 1):
        t = i / nu; R = .0285 * (1 - (2 * t - 1) ** 10) ** .5 + .0005
        for j in range(nv + 1): th = math.pi * j / nv; g = r.uniform(.72, 1.22); v.append((x + math.cos(th) * R, .125 + .262 * t, math.sin(th) * R)); c.append(tuple(karis(C0, C1, r.random()) * g)); u_.append((t, j / nv))
    f = [(i * (nv + 1) + j, i * (nv + 1) + j + 1, (i + 1) * (nv + 1) + j + 1, (i + 1) * (nv + 1) + j) for i in range(nu) for j in range(nv)]; k.ekle(v, f, c, u_, SAP); return k

def gobek(k, x, y, R, c0, c1, z, n=90):
    r = k.r
    for i in range(n): q = math.sqrt((i + .5) / n) * R; b = i * 2.39996; px, py = x + math.cos(b) * q, y + math.sin(b) * q; s = R * .13; zz = z + R * .5 * (1 - (q / R) ** 2); k.cubuk((px - s * .5, py), (px + s * .5, py), s, s, zz, zz, karis(c0, c1, r.random()) * (.65 + .45 * q / R))

def papatya(ad):
    k = B(ad); r = k.r; n = 21 if ad == 'papatya' else 17
    for kat_ in (0, 1):
        for i in range(n): b = (i + kat_ * .5) * 6.2832 / n + r.uniform(-.05, .05); l = r.uniform(.086, .098) * (1 - .07 * kat_); g = r.uniform(.90, 1.0) * (.86 + .14 * kat_); k.yap(.125 + .02 * math.cos(b), .125 + .02 * math.sin(b), .004 + .005 * kat_, b, l, .0128, np.array([.86, .86, .80]) * g, TAC, r.uniform(-.05, .12), r.uniform(-.2, .2), .06, .30, .70, nu=9, uc=np.array([.97, .97, .95]) * g, siv=.55)
    gobek(k, .125, .125, .034, lin('#C98A1E'), lin('#F2C13C'), .014); return k

def gelincik(ad):
    k = B(ad); r = k.r; n = 5; f0 = r.uniform(0, 6)
    for i in range(n): b = f0 + (i * 2 % n) * 6.2832 / n + r.uniform(-.1, .1); g = r.uniform(.88, 1.0); k.yap(.125 + .006 * math.cos(b), .125 + .006 * math.sin(b), .002 + .004 * i, b, r.uniform(.096, .108), .062, np.array([.55, .50, .48]) * g, TAC, .30, r.uniform(-.2, .2), .02, .10, .72, dis=(9, .05), nu=18, uc=np.array([1., .97, .95]) * g, siv=.42)
    gobek(k, .125, .125, .013, lin('#5E6B38'), lin('#8A9450'), .040, 30)
    for i in range(38): b = i * 2.39996; q = r.uniform(.017, .031); k.cubuk((.125 + math.cos(b) * .011, .125 + math.sin(b) * .011), (.125 + math.cos(b) * q, .125 + math.sin(b) * q), .0007, .0007, .040, .046, lin('#3A302C')); k.cubuk((.125 + math.cos(b) * q, .125 + math.sin(b) * q), (.125 + math.cos(b + .06) * (q + .003), .125 + math.sin(b + .06) * (q + .003)), .0019, .0019, .047, .047, lin('#2A221E'))
    return k

def kume(ad):
    k = B(ad); r = k.r
    for i in range(26):
        q = math.sqrt((i + .5) / 26) * .088; b = i * 2.39996; cx, cy = .125 + math.cos(b) * q, .125 + math.sin(b) * q; z = .05 * (1 - (q / .09) ** 2) + r.uniform(0, .008); s0 = r.uniform(.020, .026); d0 = r.uniform(0, 6); g = r.uniform(.82, 1.0) * (.78 + .22 * (1 - q / .09))
        for j in range(5): c = d0 + j * 1.2566; k.yap(cx, cy, z + .001 * j, c, s0, s0 * .40, np.array([.82, .74, .76]) * g, TAC, .15, 0, .10, .3, .66, nu=6, uc=np.array([1., .97, .98]) * g, siv=.5)
        for j in range(5): c = j * 1.2566 + d0 + .6; k.cubuk((cx, cy), (cx + math.cos(c) * s0 * .3, cy + math.sin(c) * s0 * .3), .0008, .0012, z + .008, z + .014, lin('#E9C860'))
    return k

def yonca(ad):
    k = B(ad); r = k.r; ys = sorted(((r.uniform(.04, .46), r.uniform(.04, .46), r.uniform(0, .05)) for _ in range(230)), key=lambda a: a[2])
    for x, y, z in ys:
        if math.hypot(x - .25, y - .25) > .205 + .022 * math.sin(math.atan2(y - .25, x - .25) * 5): continue
        d0 = r.uniform(0, 6.28); s = r.uniform(.028, .043); g = r.uniform(.72, 1.15) * (.55 + z * 11); t = lin('#3C6A2A') * g
        for j in range(3):
            c = d0 + j * 2.0944; X, Y, _ = k.yap(x, y, z + .001 * j, c, s, s * .46, t, YAP, r.uniform(-.1, .25), r.uniform(-.2, .2), .05, .22, .66, nu=9, uc=t * np.array([1.35, 1.25, 1.2]), siv=.48)
            m0, m1 = s * .42, s * .60; q = s * .30          # açık renkli yay lekesi
            for yy in (-1, 1): k.cubuk((x + math.cos(c) * m1, y + math.sin(c) * m1), (x + math.cos(c) * m0 - math.sin(c) * q * yy, y + math.sin(c) * m0 + math.cos(c) * q * yy), .0011, .0009, z + .0045, z + .0065, t * np.array([1.9, 1.6, 2.2]))
    for _ in range(4):
        x, y = r.uniform(.12, .38), r.uniform(.12, .38)
        for i in range(34): b = i * 2.39996; q = math.sqrt(i / 34) * .013; k.yap(x + math.cos(b) * q, y + math.sin(b) * q, .075 + .010 * (1 - i / 34), b, .010, .0022, np.array([.86, .80, .80]) * r.uniform(.85, 1.1), TAC, .5, 0, .0, .4, .6, nu=4)
    return k

def calidal(ad):
    k = B(ad); r = k.r; D, O, U = lin('#24421E'), lin('#4F7A32'), lin('#93AE4E'); G = lin('#6A5238')
    def kol(x, y, a, L, w, z, d):
        n = max(4, int(L / .024)); kv = r.uniform(-.35, .35)
        for i in range(n):
            t = i / n; a += kv / n; nx, ny = x + math.cos(a) * L / n, y + math.sin(a) * L / n
            if not (.06 < nx < .44 and ny < .44): break
            k.cubuk((x, y), (nx, ny), w * (1 - .7 * t), w * (1 - .7 * t), z, z, G * r.uniform(.8, 1.2)); x, y = nx, ny
            if d == 0 and i > 0 and r.random() < .7: kol(x, y, a + (1 if i % 2 else -1) * r.uniform(.5, .95), L * r.uniform(.35, .55) * (1.1 - .5 * t), w * .6, z + r.uniform(-.02, .02), 1)
            if i > 0 or d:
                for yan in (-1, 1): h = r.random() * .55 + .45 * t + .2 * d; re = karis(D, O, min(1, h * 1.5)) if h < .67 else karis(O, U, (h - .67) * 2); k.yap(x, y, z + r.uniform(-.01, .03), a + yan * r.uniform(.6, 1.1), r.uniform(.038, .056), r.uniform(.0105, .0145), re * r.uniform(.85, 1.12), YAP, r.uniform(-.4, .3), r.uniform(-.4, .4), .12, .35, .48, nu=9, uc=re * 1.25)
        k.yap(x, y, z + .01, a, .045, .012, U, YAP, nu=9)
    kol(.25, 0, math.pi / 2 + .05, .43, .0060, 0, 0); kol(.24, .02, math.pi / 2 + .55, .33, .0045, -.02, 0); kol(.26, .02, math.pi / 2 - .55, .33, .0045, .02, 0); return k

YAPICI = dict(egrelti=egrelti, egrelti2=egrelti, tutam=tutam, genis=genis, genis2=genis, el=el, yonca=yonca, dal=calidal, bakla=bakla, bakla2=bakla, can=can, can2=can, saz=saz, basak=saz, papatya=papatya, papatya2=papatya, gelincik=gelincik, gelincik2=gelincik, kume=kume, kume2=kume)
s = sahne(); ms = [malzeme('sap', None, 0), malzeme('yaprak', yaprak_resmi('defne'), .0022), malzeme('tac', yaprak_resmi('tac'), .0012), malzeme('ot', ot_resmi(), .0012), malzeme('genis', genis_resmi(), .0060)]; n = 0
for ad, (x, y, w, h) in KUTU.items():
    k = YAPICI[ad](ad); m = .004; dis_ = [a for a in k.v if a[0] < m or a[0] > w - m or a[1] < -.03 or a[1] > h - m]
    if dis_: print('TAŞAN', ad, len(dis_), 'x', round(min(a[0] for a in k.v), 3), round(max(a[0] for a in k.v), 3), 'y', round(max(a[1] for a in k.v), 3), flush=True)
    k.v = [(a[0], max(a[1], 0.0), a[2]) for a in k.v]; n += koy(s, [a[0] for a in ms], k, x, y)
for kip in ('renk', 'egim'):
    for _, (t, em, a, b) in ms:
        for l in list(em.inputs[0].links): t.links.remove(l)
        t.links.new(a if kip == 'renk' else b, em.inputs[0])
    s.view_settings.view_transform = 'Standard' if kip == 'renk' else 'Raw'; f = os.path.join(OUT, f'_bitki_{kip}.png'); s.render.filepath = f; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(f); im.colorspace_settings.name = 'Non-Color'; w, h = im.size; a = np.empty(w * h * 4, 'f4'); im.pixels.foreach_get(a); a = tasir(a.reshape(h, w, 4)[::-1]); bpy.data.images.remove(im); os.remove(f)
    if kip == 'egim': a = a[..., :3]; Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('uint8')).resize((BOY // 2, BOY // 2), Image.LANCZOS).save(os.path.join(OUT, 'leaf_flora_n.png'), optimize=True)
    else: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('uint8')).save(os.path.join(OUT, 'leaf_flora.png'), optimize=True)
print('BITKI tamam', n, 'yüz', flush=True)
