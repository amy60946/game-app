"""Eski (Meshy, köşeli) sert takılar yeniden: hasır şapka, spor şapka, taç, kaptan şapkası, gözlükler, sırt çantası, rozet, eldiven, bayrak (26 Aralık 2026).
Kutusu eski modelle aynı kalır, yerleşim (Data/esya_oturma.json) değişmez. Ön −Y, yukarı +Z.
  python -B art/code3d/takilar3.py <çıktı> [ad …]      → <çıktı>/<ad>/<ad>.fbx + _basecolor.png (saydamlık = parlaklık) + _normal.png"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from orme import *
from orme import _h
from alan import Field

KUTU = dict(hat_straw=((-.94, -.94, -.01), (.94, .94, .74)), hat_cap=((-.67, -.95, -.47), (.67, .95, .47)), hat_crown=((-.95, -.95, -.53), (.95, .95, .52)), set_captain_hat=((-.79, -.95, -.52), (.79, .95, .52)), glasses_round=((-.95, -.84, -.38), (.95, .84, .38)), glasses_sun=((-.95, -.91, -.34), (.95, .91, .34)),
            glasses_star=((-.95, -.77, -.45), (.95, .77, .45)), backpack_small=((-.86, -.95, -.93), (.86, .95, .92)), badge_patch=((-.95, -.38, -.95), (.95, .39, .94)), glove_mitten=(None, None), hand_flag=((-.62, -.11, -.95), (.62, .11, .95)))
bir = lambda c, P: np.tile(hexc(c), (len(P), 1))
ISTE = {}
def esya(f): ISTE[f.__name__] = f; return f


# ---------------------------------------------------------------- malzemeler
def keten(c, ip=.017, leke=.10, g=.10, dikis=None):
    """Sık dokuma: çözgü ve atkı, hafif solma; dikis(P, a) → dikiş çizgisine uzaklık (m), yolu."""
    def m(P, N, a):
        x, y = duz(P, N); wx, wy = x / ip, y / ip; k = (np.floor(wx) + np.floor(wy)) % 2; h = np.where(k > 0, np.abs(np.sin(wx * math.pi)), np.abs(np.sin(wy * math.pi))); n = f_(P, .30, 3); n2 = f_(P, .05, 5); q = bir(c, P) * (.80 + .26 * h + leke * n + .05 * n2 + .05 * (_h(np.floor(np.stack([wx, wy, 0 * wx], 1)), 2) - .5))[:, None]; y_ = .0022 * h; gl = np.full(len(P), g)
        if dikis:
            for (d, yol, renk, tur) in dikis(P, a):
                if tur == 'oluk': o = smooth(.022, .0, np.abs(d)); q = q * (1 - .42 * o)[:, None]; y_ = y_ - .008 * o + .004 * smooth(.05, .02, np.abs(d))
                else: t = smooth(.0095, .005, np.abs(d)) * smooth(.40, .30, np.abs(yol / .058 % 1 - .5)); q = mix(q, hexc(renk) * (.86 + .22 * smooth(.009, 0, np.abs(d)))[:, None], t); y_ = y_ + .0055 * t; gl = gl + .10 * t
        return q, y_, gl
    return m


def altin(c='E8A92E', oyma=None, vurgu=.75):
    def m(P, N, a):
        n = f_(P, .09, 4); d1, _ = voro(P, .060, 3); q = bir(c, P) * (1 + .10 * n)[:, None]; q = mix(q, hexc('8A5210'), smooth(.15, .8, -n + .3 * f_(P, .02, 6)) * .28); h = -.0022 * smooth(.75, .1, d1) + .0003 * f_(P, .010, 7)
        if oyma is not None: o = oyma(P, a); h = h + .007 * o; q = mix(q * (.80 + .24 * smooth(-.2, .7, o))[:, None], np.clip(q * 1.22, 0, 1), smooth(.5, 1, o) * .5)
        return q, h, vurgu + .06 * n
    return m


def asetat(c, c2, dalga=.55, g=.86):
    """Gözlük çerçevesi: içinde ton ton dalga olan parlak asetat."""
    def m(P, N, a):
        w = P + .10 * np.stack([f_(P, .20, k) for k in (1, 2, 3)], 1); n = f_(w, .13, 5); n2 = f_(w, .045, 8); q = mix(bir(c, P), hexc(c2), smooth(-.1, .75, n + .35 * n2) * dalga); return q * (1 + .05 * n2)[:, None], .0002 * f_(P, .02, 4), np.full(len(P), g)
    return m


def cam(ust, alt, z0, z1, g=.94):
    return lambda P, N, a: (mix(bir(alt, P), hexc(ust), smooth(z0, z1, P[:, 2])) * (1 + .10 * smooth(.10, .0, np.abs(P[:, 0] * .8 + P[:, 2] - .16 - .5 * np.sign(P[:, 0]))))[:, None], 0 * P[:, 0], np.full(len(P), g))


def deri(c, g=.42):
    def m(P, N, a): x, y = voro(P, .030, 3); d = smooth(.02, .26, y - x); n = f_(P, .16, 6); q = bir(c, P) * (.86 + .16 * d + .12 * n)[:, None]; return q, .0018 * d, g + .08 * n
    return m


def iplik(c, bu=.060, g=.16, eg=1.):
    """Burgulu kordon: a = (yol, açı)."""
    def m(P, N, a): t = (a[:, 0] / bu + a[:, 1] * eg * 3) % 1; h = np.abs(np.sin(t * math.pi)); return bir(c, P) * (.62 + .46 * h + .06 * f_(P, .02, 3))[:, None], .010 * h, np.full(len(P), g) + .1 * h
    return m


def ahsap(c='7A4B2A', g=.30):
    def m(P, N, a): Q = P * [1, 1, .10]; n = f_(Q, .020, 3); n2 = f_(Q, .0075, 5); ct = smooth(.10, 0, np.abs(f_(Q, .034, 8))); q = bir(c, P) * (1 + .22 * n + .14 * n2)[:, None]; return mix(q, q * .5, ct * .6), .0016 * n2 - .004 * ct, g + .06 * n
    return m


# ---------------------------------------------------------------- şapkalar
@esya
def hat_straw(e):
    ic = yuvarla([(.93, .045), (.70, .055), (.515, .085), (.485, .20), (.455, .44), (.36, .60), (.18, .675), (.0, .665)], 1); dis_ = yuvarla([(.0, .705), (.20, .715), (.40, .635), (.505, .46), (.535, .20), (.560, .125), (.72, .092), (.93, .080)], 1); pr = np.vstack([ic[::1], dis_, [(.948, .0625)], [(.93, .045)]])
    def dalga(t, r, z): k = np.clip((r - .56) / .38, 0, 1) ** 1.6; return r * (1 + .012 * k * np.sin(3 * t + 1)), z + k * (.040 * np.sin(2 * t + .6) + .018 * np.sin(5 * t + 2)) - .03 * k
    sp = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pr, axis=0), axis=1))]; W = .049
    def hasir(P, N, a):
        s = a[:, 1] / W + a[:, 0]; sira = np.floor(s); x = (s - sira) * 2 - 1; r = np.interp((sira + .5) * W, sp, pr[:, 0]); K = np.maximum(np.round(TAU * r / .062), 3); t = a[:, 0] * K; h = np.zeros(len(P)); tel = np.zeros(len(P))
        for k in range(3):      # üç kollu örgü
            ph = (t + k / 3) % 1; m = np.sin(ph * TAU) * .56; ust = np.cos(ph * TAU * 2) * .5 + .5; d = np.abs(x - m) / .46; y = np.sqrt(np.clip(1 - d ** 2, 0, 1)) * (.55 + .45 * ust); al = y > h; h = np.where(al, y, h); tel = np.where(al, k + 3 * np.floor(t + k / 3), tel)
        lif = f_(np.stack([x * .5 + tel * .7, t * .12, sira], 1), .10, 5); q = mix(hexc('D9AE62') * np.ones((len(P), 3)), hexc('F0D596'), smooth(.2, .8, _h(np.stack([tel, sira, 0 * x], 1), 4))); q = mix(q, hexc('A97C3C'), smooth(.62, .95, _h(np.stack([tel, sira, 0 * x], 1), 9)) * .55); q = q * (.46 + .62 * h + .10 * lif)[:, None]; q = q * mix(A([1.]), A([.82]), smooth(.45, .9, f_(P, .35, 7)))
        return q, .016 * h + .0012 * lif, .16 + .12 * h
    e.ekle(cevir(pr, 80, dalga), hasir, 1.15)
    def kurdele(P, N, a): x = np.arctan2(P[:, 0], -P[:, 1]) * .55 if a.shape[1] < 3 else a[:, 0]; r = np.abs(np.sin(x / .0135 * math.pi)); q = bir('B5202A', P) * (.72 + .36 * r + .10 * f_(P, .12, 3))[:, None]; return q, .0035 * r, .30 + .12 * r
    e.ekle(cevir([(.520, .112), (.560, .108), (.572, .118), (.557, .250), (.549, .262), (.508, .258), (.520, .112)], 64), kurdele, .9)
    # fiyonk: iki halka, iki uç, düğüm (önde, biraz yanda)
    q0 = math.radians(24); C, S = math.cos(q0), math.sin(q0); yer = lambda v: np.stack([v[:, 0] * C - (v[:, 1] - .585) * S, v[:, 0] * S + (v[:, 1] - .585) * C, v[:, 2] + .185], 1) * [1, 1, 1]
    def halka(sg):
        def fn(u, v): t = u * TAU; x = sg * (.02 + .115 * (1 - np.cos(t))); z = np.sin(t) * .0; y = -.045 * np.sin(t) * (1 - .3 * np.cos(t)) - .03; en = (.030 + .055 * np.sin(np.clip(np.abs(x) / .25, 0, 1) * math.pi / 2) ** 1.2); return yer(np.stack([x, y, (v - .5) * 2 * en + .012 * np.sin(t * 1.0) + z], 1))
        return kabuk(fn, 20, 4, .010, k=2)
    def uc(sg):
        def fn(u, v): x = sg * (.02 + .17 * u); en = .030 + .030 * u; z = -.03 - .13 * u - (.028 * u * (1 - np.abs(v * 2 - 1))) * -1; p = yer(np.stack([x + (v - .5) * .5 * en, -.022 - .018 * np.sin(u * 5) - .10 * u ** 2, z + (v - .5) * 2 * en], 1)); r = np.hypot(p[:, 0], p[:, 1]); kr = np.interp(r, [.560, .72, .93], [.125, .092, .080]); p[:, 2] = np.maximum(p[:, 2], dalga(np.arctan2(p[:, 0], -p[:, 1]), r, kr)[1] + .018); return p      # uçlar kenarın üstüne yatar, altından çıkmaz
        return kabuk(fn, 10, 5, .010, k=2)
    for sg in (-1, 1): e.ekle(halka(sg), kurdele, .9); e.ekle(uc(sg), kurdele, .9)
    d = yastik((0, 0, 0), (.040, .036, .050), 3., 6); e.ekle((yer(d[0] + [0, -.045, 0]), d[1], d[2]), kurdele, .9)


@esya
def hat_cap(e):
    R, yc = .66, .27; KAL = .022; ONE = .20; etek = lambda o: -.36 + .21 * np.clip(o, 0, 1) ** 1.4 - .08 * np.clip(-o, 0, 1)      # önü kalkık, arkası inik etek (alın dışarı taşmasın)
    def kubbe(u, v):      # u: açı (arka ortadan başlar), v: 0 etek → 1 tepe
        t = u * TAU; f = v * math.pi / 2; r = np.cos(f) ** .86; h = np.sin(f) ** .92; on = np.clip(-np.cos(t - math.pi), -1, 1); o = -np.cos(t); return np.stack([R * r * np.sin(t), yc - R * 1.02 * r * o * (1 + ONE * o.clip(0)), etek(o) + (.43 - etek(o)) * h * (1 + .05 * o * r) + .012 * np.cos(6 * t) * r * h], 1)
    v, f, a = kabuk(kubbe, 72, 16, KAL, halka=True, k=2); m = lambda q: (np.minimum(q[:, 0], 1 - q[:, 0]) * TAU, q[:, 1])
    ac, yk = m(a); c = a[f].mean(1); cu, cv = m(c); f = f[~((cu / .52) ** 2 + (cv / .30) ** 2 < 1)]      # arkadaki pencere
    E2 = np.sqrt((ac / .52) ** 2 + (yk / .30) ** 2); ic = (E2 < 1) & (yk > .004); ka = np.unique(f); ic = ic & np.isin(np.arange(len(v)), ka); q = np.maximum(E2[ic], 1e-6); sg = np.where(a[ic, 0] < .5, 1, -1); nu, nv = ac[ic] / q, yk[ic] / q; yeni = kubbe((sg * nu / TAU) % 1, nv); eski = kubbe(a[ic, 0], a[ic, 1]); v = v.copy(); v[ic] += yeni - eski; a = a.copy(); a[ic, 0], a[ic, 1] = (sg * nu / TAU) % 1, nv
    KIRMIZI = 'C9252E'
    def dikis(P, a):
        t = a[:, 0] * TAU; r = np.hypot(P[:, 0], P[:, 1] - yc); w = (t / (TAU / 6) + .5) % 1 - .5; d = w * TAU / 6 * r; yol = a[:, 1] * 1.05; q = [(d, yol, None, 'oluk')] + [(d - s * .032, yol, 'F08A86', 'ip') for s in (-1, 1)]; z = (P[:, 2] + .36) - .035; return q + [(np.where(a[:, 1] < .2, z, 9), t * .66, 'F08A86', 'ip')]
    temel = keten(KIRMIZI, .0165, .07, .10, dikis)
    def kumas(P, N, a):      # altı havalandırma deliği: işlemeli halka
        q, h, g = temel(P, N, a); t = a[:, 0] * 6; d = np.hypot((t % 1 - .5) * TAU / 6 * np.hypot(P[:, 0], P[:, 1] - yc), (a[:, 1] - .62) * 1.04); hl = smooth(.036, .031, d) * smooth(.014, .019, d); q = mix(q, hexc('E2605F') * (.8 + .3 * np.abs(np.sin(np.arctan2((a[:, 1] - .62), (t % 1 - .5)) * 9)))[:, None], hl); q = mix(q, hexc('2A0A0C'), smooth(.017, .013, d)); return q, h + .010 * hl - .012 * smooth(.017, .012, d), g + .15 * hl
    e.ekle((v, f, a), kumas, 1.)
    kenar = lambda P, N, a: (bir(KIRMIZI, P) * (.84 + .2 * np.abs(np.sin(a[:, 0] / .012 * math.pi)))[:, None], .002 * np.abs(np.sin(a[:, 0] / .012 * math.pi)), np.full(len(P), .16))
    s = np.linspace(-1, 1, 29); yy = [kubbe(A([(x * .52 / TAU) % 1]), A([max(.30 * math.sqrt(max(1 - x * x, 0)), .004)]))[0] for x in s]; e.ekle(boru(yy, .034, 8, 34), kenar, .8)
    e.ekle(boru([kubbe(A([(x * .60 / TAU) % 1]), A([.045]))[0] + [0, .012, 0] for x in np.linspace(-1, 1, 15)], .042, 10, 20, yassi=.28, donus=0, up=(0, 1, 0)), keten(KIRMIZI, .0165, .05, .10), .8); e.ekle(yastik((.10, yc + R * 1.03 + .012, -.318), (.045, .016, .052), 4, 5), altin('D9DDE2', vurgu=.82), .8)
    e.ekle(kure((0, yc, .435), A([.062, .062, .036])), keten(KIRMIZI, .014, .05, .12))
    # siper
    def siper(u, v): t = (u - .5) * 2 * 1.18; ix, iy = R * 1.0 * np.sin(t), yc - R * 1.02 * np.cos(t) * (1 + ONE * np.cos(t)); k = v * (np.cos(t / 1.18 * math.pi / 2).clip(0) ** .62); ox, oy = ix * 1.04, iy - .47 * k; w = v * np.cos(t / 1.18 * math.pi / 2).clip(0) ** .5; x = ix + (ox - ix) * v; y = iy - .47 * k; return np.stack([x, y, etek(np.cos(t)) + .042 - .010 * v - .16 * (x / R) ** 2 * w - .060 * w ** 2], 1)
    def sd(P, a): return [((a[:, 1] - q) * .60, a[:, 0] * 1.5, 'F08A86', 'ip') for q in (.18, .34, .50, .66, .82)]
    b = kabuk(siper, 32, 8, .034); e.ekle(dis(b), keten('BE1F29', .0165, .06, .10, sd))


@esya
def hat_crown(e):
    n, R0, R1, z0 = 8, .745, .870, -.50; uc = lambda t: np.abs((t / TAU * n) % 1 - .5) * 2      # 1 uçta, 0 çukurda
    ust = lambda t: -.12 + .44 * uc(t) ** 1.55
    def duvar(u, v): t = u * TAU; h = ust(t); z = z0 + (h - z0) * v; k = (z - z0) / .9; r = R0 + (R1 - R0) * k ** 1.4 * 1.05; return np.stack([r * np.sin(t), -r * np.cos(t), z], 1)
    def oyma(P, a):      # uca yükselen iki dal ve damla
        t = np.arctan2(P[:, 0], -P[:, 1]) % TAU; x = ((t / TAU * n) % 1 - 0) ; x = np.minimum(x, 1 - x) * TAU / n * .8; z = P[:, 2]; k = smooth(-.26, -.18, z); d = np.abs(x - .115 * np.sin(np.clip((z + .24) / .42, 0, 1) * math.pi) * (1 - .3 * np.clip((z + .24) / .42, 0, 1))); g = smooth(.020, .010, d) * smooth(.24, .14, z); kn = ust(t) - z; return k * np.maximum(np.maximum(g, smooth(.040, .030, np.hypot(x, (z + .07) * .7))), smooth(.034, .022, np.abs(kn - .034)) * .9)
    e.ekle(kabuk(duvar, 128, 7, .034, halka=True, k=2), altin('E6A42A', oyma, .74), 1.)
    for z, r, kr in ((-.485, .762, .042), (-.262, .790, .026)): t = np.linspace(0, TAU, 57); e.ekle(boru(np.stack([r * np.sin(t), -r * np.cos(t), 0 * t + z], 1)[:, :], kr, 8), altin('F0B440', lambda P, a: np.abs(np.sin(np.arctan2(P[:, 0], P[:, 1]) * 48)) * 1.6 - .6 if kr < .03 else 0 * P[:, 0], .78), .8)
    for i in range(n):
        t = (i + 0) * TAU / n + TAU / n * 0; q = np.array([math.sin(t), -math.cos(t)]); h = ust(np.array([t + 1e-6]))[0]; r = R0 + (R1 - R0) * ((h - z0) / .9) ** 1.4 * 1.05; e.ekle(kure((q[0] * (r - .014), q[1] * (r - .014), h + .050), .076, 14, 9), altin('F2BC4C', None, .84)); e.ekle(kure((q[0] * (r - .014), q[1] * (r - .014), h - .006), A([.045, .045, .022]), 12, 5), altin('D8952A', None, .74))
    renk = ['7E2FB8', '1E9BD0', '14915A', 'C4243C']
    for i in range(n):      # yuvasında kesme taş
        t = i * TAU / n; c, s = math.cos(t), math.sin(t); rr = .778; don = lambda v, c=c, s=s: np.stack([v[:, 0] * c + (rr + v[:, 2]) * s, v[:, 0] * s - (rr + v[:, 2]) * c, v[:, 1] - .375], 1); w = np.linspace(0, TAU, 21)[:-1]; e.ekle(levha([np.c_[.074 * np.sin(w), .092 * np.cos(w)]], .050, .016, don, 1), altin('F0B440', None, .80), .8)
        k = 8; w = np.linspace(0, TAU, k + 1)[:-1] + .39; hal = [np.c_[.056 * np.sin(w), .073 * np.cos(w), 0 * w + .022], np.c_[.050 * np.sin(w), .066 * np.cos(w), 0 * w + .044], np.c_[.028 * np.sin(w), .038 * np.cos(w), 0 * w + .058]]; V, F = [], []
        def yuz(*p): F.extend([(len(V) + 0, len(V) + j, len(V) + j + 1) for j in range(1, len(p) - 1)]); V.extend([x + A([0, 0, 1e-3 * 0]) for x in p])
        for a_, b_ in zip(hal, hal[1:]): [yuz(a_[j], a_[(j + 1) % k], b_[(j + 1) % k], b_[j]) for j in range(k)]
        yuz(*hal[-1][::-1][::-1]); v = A(V); f = A(F); ton = renk[i % 4]
        # düz yüzler: her yüzün köşesi ayrı kalsın diye yerleri kıl payı ayrılır
        v = v + (np.arange(len(v))[:, None] % 97) * 0; g = don(v); fn = np.cross(g[f[:, 1]] - g[f[:, 0]], g[f[:, 2]] - g[f[:, 0]]); e.ekle((g, f, v), (lambda ton: lambda P, N, a: (mix(bir(ton, P), hexc('FFFFFF'), (.16 + .30 * smooth(.2, .9, f_(np.round(N * 3) / 3 + .3, .3, 5)))) * (.72 + .5 * smooth(.0, .07, np.hypot(a[:, 0], a[:, 1])))[:, None], 0 * P[:, 0], np.full(len(P), .94)))(ton), 1.2)


@esya
def set_captain_hat(e):
    # taç (beyaz, önü yüksek), bant, kordon, çıpa, siper
    kes = yuvarla([(.0, .02), (.52, .06), (.70, .115), (.775, .075), (.765, .005), (.70, -.08), (.605, -.175)]); 
    def egik(t, r, z): on = np.cos(t); k = np.clip((z + .175) / .29, 0, 1); return r * (1 + .015 * np.sin(5 * t + 1) * k) + (.035 + .06 * on) * (1 - k) * np.clip(r / .5, 0, 1), z + k * (.16 * on * np.clip(r / .75, 0, 1) + .11) + .010 * np.sin(9 * t) * k * np.clip(r / .75, 0, 1)
    bz = keten('F3F1EA', .0165, .035, .10, lambda P, a: [((a[:, 1] - .80), a[:, 0] * 4.6, None, 'oluk'), ((a[:, 1] - .765), a[:, 0] * 4.6, 'CFCBBE', 'ip'), ((a[:, 1] - .835), a[:, 0] * 4.6, 'CFCBBE', 'ip')])
    ty = lambda p, d: (p[0] + A(d), p[1], p[2]); D = (0, .16, .02); e.ekle(ty(cevir(kes, 64, egik), D), bz, 1.1)
    def bant(t, r, z): on = np.cos(t); return r + .035 + .06 * on, np.where(z < -.165, -.165 + (z + .165) * (1.9 - .9 * on.clip(0)), z)      # önü öne, yanı ve arkası aşağı: alnı içine alır
    e.ekle(ty(cevir([(.560, -.165), (.560, -.360), (.575, -.372), (.612, -.368), (.624, -.355), (.618, -.175), (.606, -.155), (.560, -.165)], 56, bant), D), keten('1C2347', .0150, .06, .12))
    t = np.linspace(-1.30, 1.30, 40); kd = np.stack([.675 * np.sin(t), .10 - .675 * np.cos(t), -.292 + .030 * np.cos(t) + .02], 1)
    for dz in (-.024, .024): e.ekle(boru(kd + [0, -.012, dz], .026, 8, 48), iplik('E2A52C', .070, .50), .9)
    for sg in (-1, 1): e.ekle(kure((sg * .663, .10 - .675 * math.cos(1.30) - .02, -.262), A([.040, .050, .050]), 16, 10), altin('F0B440', None, .84))
    def siper(u, v): t = (u - .5) * 2 * 1.16; ix, iy = .650 * np.sin(t), .10 - .650 * np.cos(t); k = np.cos(t / 1.16 * math.pi / 2).clip(0) ** .62; return np.stack([ix * (1 + .05 * v), iy - .37 * v * k, -.345 - .20 * v * k ** .7 - .05 * v ** 2 * k + .01], 1)
    def sm(P, N, a): d = np.abs(a[:, 1] - .86); y = a[:, 0] * 30; yp = smooth(.055, .035, d) * smooth(.46, .30, np.abs(y % 1 - .5) + 1.6 * np.maximum(d - .02, 0)); q = bir('141A36', P) * (1 + .10 * f_(P, .2, 3))[:, None]; return mix(q, hexc('E8B040') * (.8 + .3 * np.abs(np.sin(a[:, 0] * 900)))[:, None], yp), .006 * yp, .86 - .35 * yp
    e.ekle(dis(kabuk(siper, 32, 8, .026)), sm)
    # çıpa
    w = np.linspace(-1.15, 1.15, 25); kol = np.stack([.125 * np.sin(w), 0 * w, -.125 * np.cos(w) + .055], 1); don = lambda v: v * [1, 1, 1] + [0, -.612, .070]
    don = lambda v: np.stack([v[:, 0], -.605 + v[:, 1] + .20 * v[:, 0] ** 2 - .14 * (v[:, 2]), .040 + v[:, 2]], 1); al = altin('EDB23C', None, .82)
    for p in (boru(kol, .019, 10), boru([(0, 0, -.075), (0, 0, .12)], .018, 10, 12), boru([(-.062, 0, .082), (.062, 0, .082)], .014, 10, 8)): e.ekle((don(p[0]), p[1], p[2]), al, 1.3)
    t = np.linspace(0, TAU, 25); p = boru(np.stack([.030 * np.sin(t), 0 * t, .150 + .030 * np.cos(t)], 1), .011, 8, up=(0, 1, 0)); e.ekle((don(p[0]), p[1], p[2]), al, 1.3)
    for sg in (-1, 1): q = levha([[(0, .055), (.040, -.020), (0, -.005), (-.040, -.020)]], .024, .007, lambda v, sg=sg: don(np.stack([sg * .118 + v[:, 0] * .9 + v[:, 1] * sg * .3, v[:, 2], .010 + v[:, 1] * .9], 1))); e.ekle(q, al, 1.3)


# ---------------------------------------------------------------- gözlükler
def gozluk(e, dis_c, ic_c, cx, cer, cam_m, sap_z, kal=.10, pah=.034, kopru=None, sapr=.050):
    """Çerçeve (sol + ayna), köprü, saplar; cam yoksa göz görünür."""
    egri = lambda v: np.stack([v[:, 0], -.80 + v[:, 2] + .11 * v[:, 0] ** 2, v[:, 1]], 1)
    for sg in (-1, 1):
        T = lambda q: np.c_[(A(q)[:, 0] + cx) * sg, A(q)[:, 1]][::sg]; e.ekle(levha([T(dis_c), T(ic_c)], kal, pah, egri, 3), cer, 1.1)
        if cam_m is not None: e.ekle(levha([T(A(ic_c) * 1.02)], .026, .008, lambda v: egri(np.c_[v[:, :2], v[:, 2] + .012 - .05 * ((v[:, 0] - sg * cx) ** 2 + v[:, 1] ** 2)])), cam_m, 1.)
        x0 = max(q[0] for q in dis_c) + cx - .02; y0 = -.80 + .11 * x0 ** 2; e.ekle(boru([(sg * x0, y0, sap_z), (sg * (x0 + .035), y0 + .05, sap_z), (sg * (x0 + .045), y0 + .30, sap_z + .005), (sg * (x0 + .02), .25, sap_z), (sg * x0, .52, sap_z - .03), (sg * (x0 - .03), .72, sap_z - .15), (sg * (x0 - .05), .82, sap_z - .27)], sapr, 10, 22, yassi=.55, up=(1, 0, 0)), cer, .9)
        for dz in (-.018, .018): e.ekle(kure((sg * x0, y0 - .052, sap_z + dz), A([.013, .009, .013]), 10, 6), altin('DDE2E8', None, .86))
    e.ekle(boru([(p[0], egri(A([[p[0], p[1], 0.]]))[0, 1], p[1]) for p in kopru], .042, 14, 24, yassi=.85), cer, .9)


yay = lambda rx, rz, e_=2., n=44: [(rx * np.sign(np.cos(t)) * abs(math.cos(t)) ** (2 / e_), rz * np.sign(np.sin(t)) * abs(math.sin(t)) ** (2 / e_)) for t in np.linspace(0, TAU, n + 1)[:-1]]
@esya
def glasses_round(e): gozluk(e, yay(.370, .370), yay(.285, .285), .500, asetat('E27A1C', '7A2E08', .75), None, .06, kopru=[(-.15, .10), (-.07, .155), (.07, .155), (.15, .10)])
@esya
def glasses_sun(e):
    d = [(x * (1 + .10 * z / .3), z + .03 * x) for x, z in yay(.400, .310, 3.4, 48)]; i = [(x * (1 + .10 * z / .3), z + .03 * x - .012) for x, z in yay(.318, .228, 3.2, 48)]; gozluk(e, d, i, .490, asetat('2F9BE6', '0C4C96', .65), cam('0B1424', '35507A', -.25, .22), .15, kopru=[(-.14, .12), (-.06, .165), (.06, .165), (.14, .12)])
@esya
def glasses_star(e):
    def yildiz(R, r, yum):
        p = [(q * math.sin(t), q * math.cos(t)) for q, t in ((R if k % 2 == 0 else r, k * math.pi / 5) for k in range(10))]; o = []
        for k in range(10):
            a, b, c = A(p[k - 1]), A(p[k]), A(p[(k + 1) % 10]); u, w = (a - b) / np.linalg.norm(a - b) * yum, (c - b) / np.linalg.norm(c - b) * yum; o += [tuple(b + u * (1 - t) ** 2 + w * t ** 2) for t in np.linspace(0, 1, 5)]
        return [(x, y - .02) for x, y in o][::-1]
    gozluk(e, yildiz(.455, .270, .085), yildiz(.315, .180, .05), .490, asetat('F0479E', 'FFB2DA', .60), cam('E766AE', 'FFD0EA', -.25, .22), .10, kopru=[(-.20, .03), (-.08, .07), (.08, .07), (.20, .03)])


# ---------------------------------------------------------------- çanta, rozet, eldiven, bayrak
@esya
def backpack_small(e):
    Y, KY = '4F7F2E', '3F6A26'; ip = 'D9D7A0'
    def yd(P, a):      # yastığın yüz kenarına koşut dikiş
        d = np.minimum(1 - np.abs(a[:, 0]), 1 - np.abs(a[:, 1])); return [((d - .17) * .5, np.where(np.abs(a[:, 0]) > np.abs(a[:, 1]), a[:, 1], a[:, 0]) * .6, ip, 'ip')]
    kv = keten(Y, .020, .10, .10); kd = keten(Y, .020, .10, .10, yd); koyu = keten(KY, .020, .08, .10); dr = deri('6B4526', .46)
    g = yastik((0, .02, -.12), (.62, .42, .80), 5., 10); v = g[0].copy(); k = np.clip((v[:, 2] + .92) / 1.6, 0, 1); v[:, 0] *= 1.06 - .14 * k; v[:, 1] = .02 + (v[:, 1] - .02) * (1.10 - .22 * k); e.ekle((v, g[1], g[2]), kv)
    # kapak: arkadan öne sarkar
    def kapak(u, w): x = (u - .5) * 2; s = w; y = np.interp(s, [0, .18, .42, .58, .70, 1], [.40, .26, -.14, -.40, -.47, -.485]); z = np.interp(s, [0, .18, .42, .58, .70, 1], [.60, .715, .735, .66, .50, .13]); y, z = [np.convolve(np.r_[[q[0]] * 0, q], [1], 'same') for q in (y, z)]; yan = np.abs(x) ** 5; al = np.clip((s - .62) / .38, 0, 1); return np.stack([x * (.585 - .04 * al * np.abs(x) ** 3), y + .02 * yan * np.sign(.3 - s), z - .15 * yan * (1 - al) - (-.075 * al * (1 - x * x) * -1 + .075 * al)], 1)
    kap = keten(Y, .020, .10, .10, lambda P, a: [((np.minimum(np.minimum(a[:, 0], 1 - a[:, 0]) * 1.2, (1 - a[:, 1]) * 1.2) - .055), a[:, 1] * 1.2 + a[:, 0] * 1.2, ip, 'ip')]); e.ekle(dis(kabuk(kapak, 16, 20, .045, k=3)), kap)
    e.ekle(yastik((0, -.50, -.46), (.43, .155, .265), 5., 7), kd); e.ekle(yastik((0, -.575, -.265), (.445, .110, .085), 4., 6), koyu)
    for sg in (-1, 1): e.ekle(yastik((sg * .705, -.06, -.50), (.135, .235, .225), 4.5, 6), kd); e.ekle(yastik((sg * .725, -.06, -.300), (.130, .245, .060), 4., 5), koyu)
    # deri tokalar: kapaktan cebe
    e.ekle(boru([(0, -.505, .32), (0, -.530, .10), (0, -.560, -.06), (0, -.640, -.20), (0, -.690, -.32)], .072, 10, 18, yassi=.22, up=(1, 0, 0), donus=math.pi / 2), dr, 1.2)
    t = np.linspace(0, TAU, 5); kare = lambda c, a_, b_: [(c[0] + a_ * x, c[1], c[2] + b_ * z) for x, z in ((-1, -1), (-1, 1), (1, 1), (1, -1), (-1, -1))]
    e.ekle(boru(kare((0, -.612, -.075), .098, .062), .018, 8, 24, up=(0, 1, 0)), altin('E6B24A', None, .82), 1.2); e.ekle(boru([(0, -.625, -.13), (0, -.632, -.03)], .013, 8, 6), altin('E6B24A', None, .82), 1.2)
    # fermuar izi yanlarda, tutma kulbu, iki omuz askısı
    for sg in (-1, 1): e.ekle(boru([(sg * .600, -.16, -.12), (sg * .604, -.13, .18), (sg * .575, -.10, .46)], .020, 6, 12, yassi=.6), lambda P, N, a: (mix(bir('C9B98A', P), hexc('6A5A34'), smooth(.2, .6, np.abs(np.sin(a[:, 0] / .022 * math.pi)))), .006 * np.abs(np.sin(a[:, 0] / .022 * math.pi)), np.full(len(P), .55)), 1.1)
    e.ekle(boru([(-.15, .30, .66), (-.14, .30, .82), (0, .30, .90), (.14, .30, .82), (.15, .30, .66)], .040, 8, 20, yassi=.7, up=(0, 1, 0)), dr, 1.1)
    for sg in (-1, 1): e.ekle(boru([(sg * .30, .36, .60), (sg * .33, .60, .66), (sg * .36, .84, .42), (sg * .38, .90, .02), (sg * .40, .80, -.42), (sg * .42, .56, -.72), (sg * .42, .38, -.80)], .095, 12, 30, yassi=.32, up=(1, 0, 0), donus=0), keten(KY, .020, .08, .10, lambda P, a: [((np.abs((a[:, 1] * 2) % 1 - .5) - .34) * .19, a[:, 0], ip, 'ip')]))


@esya
def badge_patch(e):
    al = lambda y: (lambda v: np.stack([v[:, 0], y - v[:, 2], v[:, 1]], 1)); w = np.linspace(0, TAU, 65)[:-1]; yv = lambda r: np.c_[r * np.cos(w), r * np.sin(w)]
    def kece(c): return lambda P, N, a: (bir(c, P) * (.86 + .16 * f_(P, .035, 3) + .16 * f_(P * [1, 3, 1], .012, 5) + .06 * f_(P, .3, 8))[:, None], .003 * f_(P, .014, 5) + .003 * f_(P, .035, 3), np.full(len(P), .09))
    e.ekle(levha([yv(.945)], .30, .085, al(-.02), 5), kece('1F5FA8'), 1.)
    # sarma dikişli kenar: kalın ip
    t = np.linspace(0, TAU, 73); e.ekle(boru(np.stack([.890 * np.cos(t), 0 * t - .150, .890 * np.sin(t)], 1), .052, 8, up=(0, 1, 0)), lambda P, N, a: (bir('2F78C8', P) * (.62 + .50 * np.abs(np.sin(a[:, 0] / .040 * math.pi + a[:, 1] * 2)))[:, None], .010 * np.abs(np.sin(a[:, 0] / .040 * math.pi + a[:, 1] * 2)), np.full(len(P), .30)), .8)
    for i in range(30): t0 = i * TAU / 30; t = np.linspace(t0, t0 + TAU / 30 * .62, 4); e.ekle(boru(np.stack([.765 * np.cos(t), -.172 + 0 * t - .012 * np.sin(np.linspace(0, math.pi, 4)), .765 * np.sin(t)], 1), .021, 5, up=(0, 1, 0)), iplik('F0B030', .045, .28), 1.)
    def yildiz(R, r, yum):
        p = [(q * math.sin(t), q * math.cos(t)) for q, t in ((R if k % 2 == 0 else r, k * math.pi / 5) for k in range(10))]; o = []
        for k in range(10):
            a, b, c = A(p[k - 1]), A(p[k]), A(p[(k + 1) % 10]); u, v = (a - b) / np.linalg.norm(a - b) * yum, (c - b) / np.linalg.norm(c - b) * yum; o += [tuple(b + u * (1 - s) ** 2 + v * s ** 2) for s in np.linspace(0, 1, 8)]
        return [(x, y - .03) for x, y in o][::-1]
    e.ekle(levha([yildiz(.640, .360, .13)], .10, .030, al(-.200), 4), kece('E2701E'), 1.)
    def saten(P, N, a):      # işleme: yıldızın kollarına yelpaze gibi inen ipek ip
        x, z = P[:, 0], P[:, 2] + .03; t = np.arctan2(x, z); k = np.round(t / (TAU / 5)) * TAU / 5; r = np.hypot(x, z); d = r * np.sin(t - k); s = r * np.cos(t - k); h = np.abs(np.sin((s + .35 * np.abs(d)) / .017 * math.pi)); q = bir('F7C833', P) * (.80 + .24 * h + .06 * f_(P, .05, 3))[:, None]; q = q * (1 - .18 * smooth(.02, .0, np.abs(d)))[:, None]; y = np.zeros(len(P))
        for ex in (-.155, .155): u, v = x - ex, z - .055; g = smooth(.020, .012, np.abs(np.hypot(u, v * 1.1) - .070)) * smooth(-.01, .015, v); q = mix(q, hexc('3A2416'), g); y = y + .006 * g
        g = smooth(.020, .012, np.abs(np.hypot(x, (z + .035) * 1.05) - .125)) * smooth(-.075, -.10, z); q = mix(q, hexc('3A2416'), g); y = y + .006 * g
        for ex in (-.262, .262): q = mix(q, hexc('F2705A'), smooth(.058, .046, np.hypot(x - ex, z + .055)) * .85)
        return q, .004 * h + y, .34 + .14 * h
    e.ekle(levha([yildiz(.545, .305, .11)], .10, .036, al(-.262), 4), saten, 1.5)
    # arkada iğneli taban
    e.ekle(levha([yv(.52)], .12, .03, al(.18), 3), deri('4A4F58', .30), .5); e.ekle(boru([(-.34, .29, 0), (.0, .345, 0), (.34, .29, 0)], .040, 10, 24), altin('C9CED6', None, .84), .6)


@esya
def glove_mitten(e):
    F = Field((-.62, -.50, -.75), (.70, .50, .75), .022); F.ell((0, 0, .06), (.36, .315, .44), .06); F.ell((0, 0, -.18), (.33, .30, .30), .10); F.ell((.40, 0, .02), (.150, .165, .27), .10, R=rot_y(34)); F.soft(1.); v, f = F.mesh(); K = F
    o = bmesh_('m', v, f); only(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = 1500 / len(f); bpy.ops.object.modifier_apply(modifier='d'); from kur import arrays; v, f = arrays(o); bpy.data.objects.remove(o); v = v - np.clip(K.sample(v), -.02, .02)[:, None] * K.grad(v)
    def orgu_(c, s=.050, ters=False):
        def m(P, N, a):      # düz örgü: V V V; sıra yukarı, sütun yana
            L = a; x = np.where(np.abs(L[:, 1]) + 0 > -1, np.arctan2(L[:, 0], -L[:, 1]) * .30, 0); z = L[:, 2]; u, w = x / s, z / (s * .82); k = np.abs(u % 1 - .5) * 2; t = (w + k * .85) % 1; h = np.sqrt(np.clip(1 - ((t - .5) * 1.9) ** 2, 0, 1)) * (1 - .55 * smooth(.72, 1., k)) * (1 - .45 * smooth(.25, .0, k)); tuy = f_(np.stack([u * .06, w * .02, 0 * u], 1), .010, 4); q = bir(c, P) * (.52 + .56 * h + .08 * tuy + .06 * f_(P, .2, 7))[:, None]; return q, .016 * h + .002 * tuy, .09 + .03 * h
        return m
    T = lambda p: np.stack([-p[:, 1], -p[:, 0], -p[:, 2]], 1)      # tek eldiven (items.json pair): parmaklar aşağı, başparmak öne; iki ele birden takılır
    e.ekle((T(v), f, v), orgu_('E8731C'))
    man = cevir(yuvarla([(.20, -.50), (.29, -.52), (.325, -.44), (.325, -.33), (.285, -.26), (.20, -.27)]), 40); mv = man[0] * [1.17, 1.09, 1]
    def lastik(P, N, a): x = a[:, 0] * 26; h = np.abs(np.sin(x * math.pi)) ** .7; r = np.abs(np.sin(a[:, 1] / .032 * math.pi + np.abs(x % 1 - .5) * 3)); q = bir('F39A4A', P) * (.50 + .42 * h + .16 * r)[:, None]; return q, .018 * h + .005 * r, np.full(len(P), .09)
    e.ekle(dis((T(mv), man[1], man[2])), lastik)


def rot_y(d): c, s = math.cos(math.radians(d)), math.sin(math.radians(d)); return A([[c, 0, s], [0, 1, 0], [-s, 0, c]])


@esya
def hand_flag(e):
    px = -.52; e.ekle(boru([(px, 0, -.93), (px, 0, .84)], .068, 14, 6), ahsap('7A4B2A'), 1.); e.ekle(kure((px, 0, .872), A([.092, .092, .078]), 22, 14), altin('E6B24A', None, .84)); e.ekle(cevir([(.066, .775), (.090, .780), (.094, .800), (.090, .822), (.066, .826)], 24)[:2] + (cevir([(.066, .775), (.090, .780), (.094, .800), (.090, .822), (.066, .826)], 24)[2],), altin('D8952A', None, .80)); v, f, a, *_ = e.P[-1]['v'], e.P[-1]['f'], e.P[-1]['a']; e.P[-1]['v'] = v + [px, 0, 0]
    def bez(u, w): x = px + .070 + 1.075 * u; y = .070 * np.sin(u * 7.2 + .4) * u ** .7 + .018 * np.sin(u * 13 + w * 4) * u; zc = .335 - .02 * u; h = .435 * (1 - u) ** .92 + .012; return np.stack([x, y, zc + (w - .5) * 2 * h], 1)
    def ds(P, a): h = .435 * (1 - a[:, 0]) ** .92 + .012; d = (.5 - np.abs(a[:, 1] - .5)) * 2 * h; return [(d - .034, a[:, 0] * 1.1, 'FFD9A8', 'ip'), (np.where(a[:, 0] < .2, a[:, 0] * 1.1 - .035, 9), P[:, 2], 'FFD9A8', 'ip')]
    tem = keten('E2561A', .0155, .08, .12, ds)
    def gunes(P, N, a):      # ortada açık renk güneş
        q, h, g = tem(P, N, a); x, z = P[:, 0] + .21, P[:, 2] - .335; r = np.hypot(x, z); t = np.arctan2(z, x); k = np.maximum(smooth(.112, .106, r), smooth(.205, .199, r) * smooth(.135, .141, r) * smooth(.16, .11, np.abs((t / TAU * 10) % 1 - .5))); return mix(q, hexc('FFE2A0') * (.84 + .2 * (h / .0022).clip(0, 1))[:, None], k * .94), h + .002 * k, g
    e.ekle(kabuk(bez, 40, 10, .016, k=2), gunes, 1.05)
    e.ekle(cevir([(.070, -.110), (.092, -.105), (.096, -.08), (.094, .33), (.096, .74), (.090, .768), (.070, .770)], 24), keten('CC4A14', .0155, .06, .12, lambda P, a: [(P[:, 2] + .06, np.arctan2(P[:, 0] - 0, P[:, 1]) * .09, 'FFD9A8', 'ip'), (P[:, 2] - .72, np.arctan2(P[:, 0], P[:, 1]) * .09, 'FFD9A8', 'ip')])); e.P[-1]['v'] = e.P[-1]['v'] + [px, 0, 0]


if __name__ == '__main__':
    out, *ad = sys.argv[1:]
    for n in ad or ISTE: e = Esya(n); ISTE[n](e); e.bitir(out, *KUTU[n])
