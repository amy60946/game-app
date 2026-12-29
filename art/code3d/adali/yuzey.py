"""Adalıların gerçek yüzeyi (25 Aralık 2026): her parçanın her doku noktasında renk, ince kabartı ve parlaklık.
malzeme(P, N, c) → (renk, yükseklik m, parlaklık). P: modeldeki yer (m), N: yüzey yönü, c: parçanın kaba rengi.
Parlaklık renk dokusunun saydamlığıdır: 1 göz, .62 ıslak ağız, .5 kabuk, .1 kumaş (.08 altı "tüy altı" demektir, kullanılmaz)."""
import numpy as np
from alan import mix, smooth, fbm, hexc

A = np.asarray


def _h(c, s): return (np.sin(c @ np.array([12.9898, 78.233, 37.719]) + s * 17.13) * 43758.5453) % 1


def voro(P, h, s=0):
    """En yakın iki hücre merkezine uzaklık (hücre boyuna oranla)."""
    p = P / h; i = np.floor(p); f1 = np.full(len(p), 9.); f2 = f1.copy()
    for x in (-1, 0, 1):
        for y in (-1, 0, 1):
            for z in (-1, 0, 1):
                c = i + [x, y, z]; d = np.linalg.norm(c + np.stack([_h(c, s + k) for k in range(3)], -1) - p, axis=1); f2 = np.minimum(f2, np.maximum(d, f1)); f1 = np.minimum(f1, d)
    return f1, f2


f_ = lambda P, s, k=0, n=3: fbm(P, s, k, n) * 2 - 1      # −1..1
sat = lambda c, k: c.mean(1, keepdims=True) + (c - c.mean(1, keepdims=True)) * k


def duz(P, N):
    """Yüzeye en yakın iki eksen: dokuma ve kumaş yönü."""
    a = np.abs(N).argmax(1); return np.where(a == 0, P[:, 1], P[:, 0]), np.where(a == 2, P[:, 1], P[:, 2])


# ------------------------------------------------------------------ hayvan derileri
def yengec(P, N, c):
    """Yengeç zırhı: siğil siğil kabarcık, gözenek, koyu lekeler, açık uçlar; altı düz ve krem."""
    ac = smooth(.62, .80, c.min(1) + .35 * c[:, 1]); a, _ = voro(P, .019, 1); b, _ = voro(P, .0072, 4); n1, n2 = f_(P, .11, 3), f_(P, .035, 7)
    sg = smooth(.46, .08, a) * smooth(-.35, .25, n1 + .4 * n2) * (1 - ac); gz = smooth(.26, .08, b) * (1 - sg)
    q = sat(c, .92); q = mix(q, q * [.52, .36, .40], (1 - ac) * smooth(-.15, .45, n1 + .35 * n2) * .90); q = mix(q, hexc('F2A06E'), (1 - ac) * smooth(.0, .5, -n1) * .42); q = mix(q, hexc('FFD9B0'), sg * smooth(.35, .8, sg) * .55); q = mix(q, q * [.45, .30, .32], gz * .55 * (1 - .6 * ac))
    q = mix(q, hexc('C98E6A'), ac * smooth(.0, .6, n2) * .30); return q * (1 + .06 * n2)[:, None], .0026 * sg - .0007 * gz + .0009 * n2 * (1 - ac), .46 + .12 * n2 + .10 * sg


def pul(boy=.026, koyu=.50):
    def f(P, N, c):
        """Kaplumbağa derisi: çakıl gibi pullar, araları derin ve koyu; alt taraf (krem) levha gibi düz."""
        kr = smooth(.78, .86, np.minimum(c[:, 0], c[:, 1])); w = P + .004 * np.stack([f_(P, .03, k) for k in (1, 2, 3)], 1); a, b = voro(w, boy, 2); d = b - a; pl = smooth(.03, .30, d); n1, n2, n3 = f_(P, .12, 5), f_(P, .02, 8), f_(P, .0045, 11, 2)
        t = _h(np.floor(w / boy), 3); q = sat(c, .74); q = mix(q, hexc('6F7F3E'), (1 - kr) * np.clip(.35 + .7 * n1, 0, 1) * .55); q = q * (1 + (1 - kr) * (.16 * (t - .5) + .10 * n2))[:, None]; q = mix(q, hexc('C9CF92'), (1 - kr) * smooth(.45, .0, a) * .22); q = mix(q * [koyu, koyu * 1.02, koyu * .92], q, np.clip(pl + kr, 0, 1))
        cz = np.abs(np.sin(P[:, 2] * 700 + 3 * n2)); q = mix(q, q * [.74, .64, .50], kr * smooth(.45, .0, cz) * .35); return q * (1 + .05 * n3)[:, None], (1 - kr) * (.0034 * pl * (1 - .35 * a) + .0004 * n3) + kr * (.0004 * n3 - .0004 * smooth(.4, .0, cz)), .20 + .16 * pl + .10 * kr + .06 * n2
    return f


def baga(P, N, c):
    """Kaplumbağa kabuğu: her levhada yaş halkaları, aşınmış parlak tepeler, araya sinmiş yosun."""
    n1, n2, n3 = f_(P, .10, 2), f_(P, .024, 6), f_(P * [1, 1, 1], .006, 9); q = sat(c, .82); q = mix(q, hexc('3E2A1B'), smooth(.05, .65, n1 + .4 * n2) * .55); q = mix(q, hexc('E0B878'), smooth(.15, .7, -n1 + .3 * n3) * .30); li = np.abs(f_(P * [1, 1, .25], .011, 13)); q = mix(q, q * .55, smooth(.12, .0, li) * .5)
    ys = smooth(.12, .5, f_(P, .05, 21) + .25 * n2 + .35 * (N[:, 2] - .4)); q = mix(q, mix(hexc('4E6B2C'), hexc('8FA04A'), .5 + .5 * n3), ys * .60); return q, .0011 * n2 + .0006 * n3 - .0008 * smooth(.12, .0, li) + .0012 * ys * (.5 + n3), .42 + .14 * n2 - .28 * ys


def fok(P, N, c):
    """Fok: kısa, ıslak, yatık tüy; benekli; altı krem."""
    t = f_(P * [1, 1, .16], .0042, 3, 2); t2 = f_(P * [1, 1, .3], .012, 5); n1 = f_(P, .10, 8); a, _ = voro(P, .050, 6); q = sat(c, .85); kr = smooth(.62, .8, c.min(1)); q = mix(q, hexc('3A4352'), (1 - kr) * smooth(.42, .22, a + .12 * t2) * .60); q = mix(q, hexc('C3CBD2'), (1 - kr) * smooth(.1, .7, n1) * .30); q = q * (1 + .20 * t + .14 * t2)[:, None]
    return q, .0011 * t + .0009 * t2, .40 + .16 * t2 + .10 * n1


def telek(nx=26, nz=15, cy=0., yatik=False):
    def f(P, N, c):
        """Martı tüyü: her tüyün ortasında sap, sapın iki yanında ince kılcallar, ucu hafif yıpranmış."""
        if yatik: s = np.linalg.norm(P[:, :2] - [.30, -.05], axis=1); u = P[:, 0] * 19 + P[:, 2] * 9; fx = (u % 1 - .5) * 2; h = s * 14 % 1
        else:
            th = np.arctan2(P[:, 0], -(P[:, 1] - cy)) / (2 * np.pi) * nx; qz = P[:, 2] * nz; j = np.floor(qz); a = th + .5 * (j % 2); fx = (a % 1 - .5) * 2; h = j + 1 - qz; ic = np.hypot(fx * .92, h / 1.65) < 1; a2 = th + .5 * ((j + 1) % 2); fx = np.where(ic, fx, (a2 % 1 - .5) * 2); h = np.where(ic, h, h + 1)
        sp = smooth(.075, .02, np.abs(fx)); n = f_(P, .03, 4); kl = np.sin((np.abs(fx) * 3.2 + h * 2.6) * 26 + 2.2 * n); ay = smooth(.55, .9, f_(np.stack([np.abs(fx) * .1 + h * .08, P[:, 0] * .2, P[:, 2] * .2], 1), .012, 9) * .5 + .5) * smooth(.3, .8, np.abs(fx))
        q = sat(c, .85) * (1 + .045 * kl + .06 * n)[:, None]; q = mix(q, q * [.80, .77, .74], sp * .55); q = mix(q, q * .72, ay * .55); return np.clip(q, 0, .93), .0007 * sp + .00045 * kl - .0012 * ay, .16 + .05 * kl
    return f


def pufla(P, N, c):
    """Baş tüyü: yumuşak, kısa, aşağı yatık."""
    t = f_(P * [1, 1, .22], .0055, 3, 2); t2 = f_(P * [1, 1, .4], .017, 6); q = sat(c, .85) * (1 + .10 * t + .07 * t2)[:, None]; return np.clip(q, 0, .93), .0010 * t + .0010 * t2, .15


def gaga(P, N, c):
    n = f_(P * [1, .18, 1], .006, 3); n2 = f_(P, .04, 5); q = sat(c, .88) * (1 + .09 * n + .10 * n2)[:, None]; q = mix(q, hexc('B4541E'), smooth(.2, .7, n2) * .35); return q, .0004 * n, .50 + .08 * n


def ayak(P, N, c):
    a, b = voro(P * [1, 1, .7], .0105, 3); d = smooth(.04, .28, b - a); n = f_(P, .03, 5); q = sat(c, .85) * (1 + .12 * n)[:, None]; return mix(q * [.80, .70, .62], q, d), .0008 * d, .30 + .14 * d


def bulut(P, N, c):
    """Bulut yünü: iri kıvrımların üstünde ince pamuk telleri."""
    w = P + .010 * np.stack([f_(P, .05, k) for k in (1, 2, 3)], 1); n1 = f_(w, .060, 4, 4); n2 = f_(w, .013, 9); q = mix(c, np.clip(c * [1.02, 1.01, 1.0], 0, 1), .5 * np.ones(len(P))); q = mix(q, q * [.86, .90, .97], smooth(.0, -.6, n1) * .55); return np.clip(q * (1 + .025 * n2)[:, None], 0, .95), .0030 * n1 + .0012 * n2, .11 * np.ones(len(P))


# ------------------------------------------------------------------ bitki
def govde(P, N, c):
    """Palmiye gövdesi: boyuna lif, derin çatlak, gri eskime."""
    a = np.arctan2(P[:, 0], P[:, 1]) * .16; Q = np.stack([a, 0 * a, P[:, 2] * .13], 1); t = f_(Q, .0048, 3); t2 = f_(Q * [1, 1, .6], .016, 7); ct = smooth(.10, .0, np.abs(f_(Q * [1, 1, .7], .020, 11))); n = f_(P, .12, 5)
    q = sat(c, .72) * (1 + .22 * t + .14 * t2)[:, None]; q = mix(q, hexc('8E857A'), np.clip(.30 + .6 * n + .2 * t2, 0, 1) * .34); q = mix(q, q * [.50, .43, .38], ct * .62); return q, .0016 * t + .0018 * t2 - .0038 * ct, .15 + .05 * t


def ceviz(P, N, c):
    """Palmiyenin yüzü: soyulmuş, zımparalanmış ağaç; ince damar."""
    n = f_(P, .07, 5); hr = np.sin((P[:, 2] * 1.0 + .10 * P[:, 0] + .020 * n + .4 * np.hypot(P[:, 0], .3)) * 330); t = f_(P * [1, 1, .14] if False else P * [.16, .5, 1], .0040, 8); q = sat(c, .80); q = mix(q, q * [.78, .66, .52], smooth(.35, 1., hr + .5 * t) * .42); q = q * (1 + .07 * t + .07 * n)[:, None]; return q, .0006 * t - .0005 * smooth(.35, 1., hr), .26 + .06 * n


def lif(P, N, c):
    t = f_(P * [1, 1, .16], .0052, 3); t2 = f_(P * [1, 1, .3], .014, 7); q = sat(c, .85) * (1 + .34 * t + .22 * t2)[:, None]; return q, .0022 * t + .0018 * t2, .13 + .04 * t


def yaprak(P, N, c):
    """Yaprak: mumlu yüz, paralel damar, sararmış uç ve leke."""
    r = np.hypot(P[:, 0], P[:, 1]); d = np.sin((r * .8 + P[:, 2] * .9) * 620); n = f_(P, .07, 5); n2 = f_(P, .018, 9); q = sat(c, .82); q = mix(q, hexc('B7B04A'), smooth(.25, .8, n + .3 * n2) * .45); q = mix(q, q * [.62, .70, .58], smooth(.5, 1., d) * .32); q = q * (1 + .09 * n2)[:, None]; return q, .0005 * d + .0008 * n2, .34 + .10 * n2


# ------------------------------------------------------------------ kumaş, deri, metal
def kumas(ip=.0056, asin=.45, dokuma='dimi', kir='6B5A48'):
    def f(P, N, c):
        """Dokuma kumaş: iplik iplik; eskimiş kat yerleri açılır, eteği kirlenir."""
        u, v = duz(P, N); n1, n2 = f_(P, .10, 4), f_(P, .022, 8); u = u + .0012 * n2; v = v + .0012 * n1
        if dokuma == 'dimi': s = np.sin((u + v) / ip * 2 * np.pi); s2 = np.sin(v / ip * 4 * np.pi); h = .5 * s + .25 * s * s2
        else: a, b = np.sin(u / ip * np.pi), np.sin(v / ip * np.pi); h = np.where(np.sign(np.sin(u / ip * np.pi)) * np.sign(np.sin(v / ip * np.pi)) > 0, np.abs(a), np.abs(b)) - .5
        q = sat(c, .80) * (1 + .13 * h + .06 * n2)[:, None]; q = mix(q, np.clip(q * 1.25 + .07, 0, 1), smooth(.1, .7, n1 + .3 * n2) * asin); q = mix(q, hexc(kir), smooth(.25, .75, -n1 + .3 * n2) * .22); kr = f_(P * [1, 1, .6], .045, 15); return q, .0006 * h + .0030 * kr, .11 + .02 * h
    return f


def lastik(P, N, c):
    """Yağmurluk: cilalı muşamba; ince kırışık, damla izi, kıvrımda koyulaşan boya."""
    w = P + .012 * np.stack([f_(P, .06, k) for k in (1, 2, 3)], 1); k1 = np.abs(f_(w, .085, 5)); n = f_(P, .10, 9); n2 = f_(P, .016, 12); a, _ = voro(P, .030, 7); da = smooth(.26, .16, a) * smooth(.55, .75, _h(np.floor(P / .030), 9)); q = sat(c, .90); q = mix(q, q * [.74, .60, .42], smooth(.08, .0, k1) * .10); q = mix(q, np.clip(q * 1.06, 0, 1), smooth(.0, .8, n) * .25); q = mix(q, hexc('8A6A34'), smooth(.6, 1.1, -n + .3 * n2) * .10)
    return q * (1 + .03 * n2)[:, None], -.0014 * smooth(.16, .0, k1) + .0003 * n2 + .0014 * da, .52 + .08 * n + .12 * da


def deri(P, N, c):
    a, b = voro(P, .0068, 3); d = smooth(.02, .30, b - a); n = f_(P, .05, 6); kr = np.abs(f_(P, .038, 9)); q = sat(c, .85) * (1 + .16 * n)[:, None]; q = mix(q * [.80, .74, .70], q, d); q = mix(q, np.clip(q * 1.35, 0, 1), smooth(.2, .7, n) * .35); return q, .0004 * d - .0014 * smooth(.12, .0, kr), .30 + .10 * n


def pirinc(P, N, c):
    n, n2 = f_(P, .05, 4), f_(P, .010, 8); q = sat(c, .82) * (1 + .10 * n2)[:, None]; q = mix(q, hexc('4F4A2E'), smooth(.1, .6, n + .4 * n2) * .55); q = mix(q, hexc('5E8C74'), smooth(.45, .9, f_(P, .03, 12) + .3 * n2) * .45); return q, .0006 * n2, .60 - .22 * smooth(.1, .6, n)


def odun(P, N, c):
    t = f_(P * [1, 1, .10], .0052, 3); n = f_(P, .06, 6); ct = smooth(.08, .0, np.abs(f_(P * [1, 1, .16], .013, 10))); q = sat(c, .80) * (1 + .20 * t + .14 * n)[:, None]; q = mix(q, q * [.42, .36, .32], ct * .7); return q, .0010 * t - .0020 * ct, .24 + .06 * t


def hasir(P, N, c):
    t = f_(P * [1, 1, 1], .0045, 3, 2); n = f_(P, .03, 6); q = sat(c, .82) * (1 + .20 * t + .16 * n)[:, None]; return q, .0008 * t, .20 + .05 * n


def orgu(P, N, c):
    """El örgüsü atkı: çevresinde ince hav."""
    t = f_(P, .0038, 3, 2); n = f_(P, .03, 6); q = sat(c, .80) * (1 + .20 * t + .08 * n)[:, None]; return q, .0011 * t, .11 * np.ones(len(P))


def sedef(P, N, c):
    """Kabuk: büyüme çizgisi, aşınmış uç, tuz lekesi, sırlı parlaklık."""
    r = np.linalg.norm(P - [.12, .30, .95], axis=1); n, n2 = f_(P, .09, 4), f_(P, .018, 8); cz = np.sin(r * 520 + 5 * n); q = np.minimum(sat(c, .80), .86); q = mix(q, q * [.74, .70, .66], smooth(.3, 1., cz) * .42); q = mix(q, hexc('D8C7AC'), smooth(.05, .65, n + .35 * n2) * .62); a, _ = voro(P, .013, 5); ck = smooth(.24, .08, a) * smooth(.0, .5, n2 + n); q = mix(q, hexc('8C7C6A'), ck * .55)
    return q, .0005 * cz + .0005 * n2 - .0014 * ck, .50 + .10 * n - .15 * ck


def islak(P, N, c): n = f_(P, .008, 3); return c * (1 + .06 * n)[:, None], .0003 * n, .62 * np.ones(len(P))
def burun(P, N, c): a, b = voro(P, .0048, 3); d = smooth(.02, .3, b - a); return c * (.72 + .28 * d)[:, None], .0005 * d, .50 * np.ones(len(P))
def killar(P, N, c):
    """Sakal, kaş, bıyık: aşağı akan ince teller."""
    w = P + .006 * np.stack([f_(P, .04, k) for k in (1, 2, 3)], 1); t = f_(w * [1, 1, .10], .0050, 3, 2); t2 = f_(w * [1, 1, .16], .015, 6); return np.clip(np.minimum(c, .86) * (1 + .26 * t + .20 * t2)[:, None], 0, .94), .0024 * t + .0022 * t2, .16 + .04 * t
def duzgun(g): return lambda P, N, c: (sat(c, .9) * (1 + .05 * f_(P, .02, 3))[:, None], .0003 * f_(P, .012, 5), g + .05 * f_(P, .05, 7))


def boya(g):
    """Gökkuşağı: suluboya gibi içten aydınlık."""
    return lambda P, N, c: (np.clip(c * (1 + .06 * f_(P, .05, 3))[:, None], 0, 1), 0 * P[:, 0], g + 0 * P[:, 0])


TABLO = dict(
    res_kiskac=dict(govde=yengec, kol=yengec, kiskac=yengec, parmak=yengec, bacak=yengec, kapak=yengec, altkapak=yengec, tulum=kumas(.0066, .55), kabuk=sedef, tente=kumas(.0052, .25, 'bez'), sepet=hasir, patlican=duzgun(.62), kas=killar),
    res_tosbi=dict(govde=pul(.030, .68), bas=pul(.013, .82), kol=pul(.022, .70), bacak=pul(.026, .68), kuyruk=pul(.018, .72), kapak=pul(.009, .86), altkapak=pul(.009, .86), kabuk=baga, kas=killar, sakal=killar, gozluk=pirinc, atki=orgu, atkiuc=orgu, baston=odun),
    res_mavi=dict(govde=telek(26, 15), bas=pufla, kapak=pufla, altkapak=pufla, kas=pufla, gaga=gaga, altgaga=gaga, kuyruk=telek(0, 0, 0, True), kapali=telek(0, 0, 0, True), ickanat=telek(0, 0, 0, True), diskanat=telek(0, 0, 0, True), bacak=ayak, ayak=ayak, kasket=kumas(.0048, .15, 'bez', '2B3040'), rozet=pirinc, kayis=deri, canta=deri),
    res_nur=dict(govde=fok, bas=fok, yuzgec=fok, ayak=fok, kapak=fok, altkapak=fok, kas=killar, yagmurluk=lastik, yaka=lastik, yen=lastik, sapka=lastik, burun=burun, biyik=killar, fener=pirinc, isik=boya(.70)),
    res_pus=dict(govde=bulut, kol=bulut, kapak=bulut, altkapak=bulut, kas=bulut, yay=boya(.12), damlalar=boya(.66)),
    palmiye=dict(govde=govde, bas=ceviz, kapak=ceviz, altkapak=ceviz, kas=lif, sac=lif, ceviz=lif, kol=yaprak, sarmasik=yaprak, cicek=duzgun(.24), diger=yaprak))


def bul(model, parca):
    t = TABLO['palmiye' if model in ('res_pitir', 'res_hisir') else model]
    if parca == 'agiz': return islak
    return t.get(parca) or t.get(parca.rstrip('0123456789')) or t.get('diger')


def goz(P, g):
    """Gerçek göz: ışınsal lifli iris, koyu dış halka, bebeğe doğru açılan ton, damarlı ak; parıltı oyunun gök yansımasından gelir."""
    from yuz import eye_frame
    fw, lf, u = eye_frame(g['c'], g['out'], g['up']); q = (P - A(g['c'])) / g['r']; q = np.stack([q @ lf, q @ u / 1.03, q @ fw / .94], 1); q /= np.linalg.norm(q, axis=1)[:, None] + 1e-9; ro = np.arccos(np.clip(q[:, 2], -1, 1)); th = np.arctan2(q[:, 1], q[:, 0]); AI, AB = g.get('ai', .98), g.get('ab', .56)
    ce = np.stack([np.cos(th), np.sin(th), 0 * th], 1); L1 = np.clip(fbm(ce + ro[:, None] * .09, .077, 3, 4), 0, 1); L2 = np.clip(fbm(ce + ro[:, None] * .06, .026, 5), 0, 1); L1 = np.clip((L1 - .5) * 1.9 + .5, 0, 1); L2 = np.clip((L2 - .5) * 1.8 + .5, 0, 1); t = np.clip((ro - AB) / (AI - AB), 0, 1); bb, ir = [hexc(x) for x in g['iris'][:2]][::-1]
    i_ = mix(bb, ir, smooth(.10, .95, t + .35 * (L1 - .5))) * (.50 + .95 * L1 * (.45 + .55 * L2))[:, None]; i_ = mix(i_, np.clip(bb * 1.12, 0, 1), np.exp(-((t - .16) / .10) ** 2) * .45 * L2); i_ = i_ * mix(A([.62]), A([1.25]), smooth(.5, -.7, q[:, 1])); i_ = mix(i_, ir * .16, smooth(.80, 1., t))
    ak = mix(hexc('EDE7E0'), hexc('CFA39A'), smooth(AI + .05, 2., ro) * .8); dm = np.abs(fbm(ce + ro[:, None] * .4, .14, 9, 4) * 2 - 1); ak = mix(ak, hexc('B4504A'), smooth(.035, .0, dm) * smooth(AI + .1, 1.9, ro) * .5); ak = ak * mix(A([1.]), A([.70]), smooth(.25, .95, q[:, 1]))
    e = mix(i_, ak, smooth(AI - .02, AI + .035, ro)); e = mix(np.tile(hexc('07060A'), (len(P), 1)), e, smooth(AB - .025, AB + .04, ro + .03 * (L1 - .5)))
    # gözde ışık: küçük portrede ve gölgede de canlı baksın (iki gözde aynı yanda, pencere gibi yumuşak kenar)
    w = P[:, 0] * 0 + 1; e = mix(e, hexc('FFFFFF'), w * smooth(.23, .16, np.hypot(q[:, 0] - .24, (q[:, 1] - .34) * .85)) * .92); e = mix(e, hexc('E6F1FF'), w * smooth(.12, .06, np.hypot(q[:, 0] + .26, q[:, 1] + .32)) * .55)
    return np.clip(e, 0, 1)
