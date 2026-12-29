"""Ceviz Yakala'nın ağaçları: hindistan cevizi, muz, hurma. Gövde ile taç ayrı (taç sallanır); tacın orijini gövdenin tepesi.
python -B art/gercekci/oyun/koru.py [--yalniz-ag]   → Resources/Env/gr_{govde,tac}{0,1,2}, gr_meyve{0,2} (dokular: Env/palm, Env/gr_agac)
Tepe noktaları World/GroveCraft.Crown ile aynı kalır. UV2 palmiye.py'deki gibi."""
import sys, os, math, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from palmiye import *
from palmiye import dal as pdal
G = dict(yap=(0, .34), kur=(.34, .42), gov=(.42, .62), muz=(.62, .72), cic=(.72, .80), hur=(.80, .88), koz=(.88, 1.0)); V3 = lambda *q: np.array(q, float)
TEPE = [(.42, 4.05, -.30), (.10, 2.95, -.12), (-.22, 3.95, -.20)]      # Unity x, y, z


def doku2():
    C, H = np.zeros((N, N, 3)), np.zeros((N, N)); x = lambda a, b: slice(int(a * N), int(b * N)); v = 1 - np.arange(N)[:, None] / N
    # muz yaprağı: orta damar, ona dik koşut damarlar (uca doğru yatar), kenarda sararma ve kuru yırtık izi
    s = x(*G['yap']); W = s.stop - s.start; k = (np.arange(W)[None] + .5) / W * 2 - 1; e = np.abs(k); yv = v - .10 * e ** 1.5; sat = np.clip((yv * N).astype(int), 0, N - 1); ta = np.random.default_rng(3)
    cizgi = np.convolve(ta.standard_normal(N + 8), np.ones(5) / 5, 'same')[:N]; ince = ta.standard_normal(N); ge = np.convolve(ta.standard_normal(N + 160), np.hanning(80) / 40, 'same')[:N]; d1, d2, d3 = cizgi[sat], ince[sat], ge[sat]
    lek = gur(N, W, 1.6, 160, 200, 5); t = np.clip(.46 + d1 * .16 + d2 * .035 + d3 * .55 + (lek - .5) * .55, 0, 1); c = boya((0, (62, 104, 32)), (.5, (100, 146, 46)), (1, (146, 180, 70)))(t)
    kur = np.clip(ss(.90, 1.0, e + (lek - .5) * .12) * .9 + ss(.93, 1.0, v + (lek - .5) * .10) + ss(.76, .80, gur(N, W, 1.3, 40, 22, 8)) * .55 * ss(.3, .8, e), 0, 1)[..., None]; c = c * (1 - kur) + np.array([164, 126, 62]) * (.8 + .4 * lek[..., None]) * kur
    dam = np.exp(-(e / .030) ** 2)[..., None]; c = c + dam * (np.array([190, 200, 118]) - c) * .85; C[:, s] = c; H[:, s] = np.exp(-(e / .035) ** 2) * 2.6 + d1 * .55 + d2 * .22
    s = x(*G['kur']); W = s.stop - s.start; l = gur(N, W, 1.4, 30, 160, 12); g = gur(N, W, 1.0, 4, 300, 13); C[:, s] = boya((0, (74, 52, 32)), (.5, (134, 100, 62)), (1, (190, 156, 106)))(np.clip(.46 + (g - .5) * .9 + (l - .5) * .7, 0, 1)); H[:, s] = g * 2.2 + l * 1.5
    # yalancı gövde: birbirini saran kınlar, boyuna lif, morumsu kahve lekeler
    s = x(*G['gov']); W = s.stop - s.start; u = (np.arange(W)[None] + .5) / W; lif = gur(N, W, 1.0, 5, 420, 20); iri = gur(N, W, 1.6, 120, 380, 21); kin = np.mod(u * 3 + .35 * np.sin(v * 5.2) + v * .9 + (iri - .5) * .25, 1); lk = ss(.60, .74, gur(N, W, 1.4, 34, 90, 22)) * .8
    t = np.clip(.52 + (lif - .5) * .55 + (iri - .5) * .5 - .34 * ss(.90, 1.0, kin) + .12 * ss(.10, 0, kin), 0, 1); c = boya((0, (84, 88, 40)), (.4, (128, 138, 62)), (.75, (164, 172, 92)), (1, (196, 194, 128)))(t); c = c * (1 - lk[..., None]) + np.array([96, 62, 46]) * lk[..., None]
    kr = ss(.54, .70, gur(N, W, 1.5, 70, 260, 23))[..., None] * .85; c = c * (1 - kr) + boya((0, (110, 82, 50)), (1, (176, 142, 92)))(lif) * kr; C[:, s] = c; H[:, s] = lif * 1.3 + kin * 1.6 + kr[..., 0] * lif * 1.5
    # meyve, çiçek, hurma, ceviz
    s = x(*G['muz']); W = s.stop - s.start; u = (np.arange(W)[None] + .5) / W; l = gur(N, W, 1.5, 40, 220, 30); g = gur(N, W, 1.0, 4, 90, 31); c = boya((0, (118, 150, 40)), (.35, (186, 186, 52)), (1, (226, 188, 56)))(np.clip(.50 + (l - .5) * 1.0 + .10 * np.cos(u * 10 * math.pi), 0, 1)); u_ = np.clip(ss(.93, .99, v) + ss(.05, .0, v), 0, 1)[..., None]; c = c * (1 - u_) + np.array([70, 52, 30]) * u_
    be = (ss(.70, .78, gur(N, W, 1.2, 7, 30, 32)) * .6)[..., None]; C[:, s] = c * (1 - be) + np.array([104, 74, 32]) * be; H[:, s] = np.cos(u * 10 * math.pi) * .5 + g * .3
    s = x(*G['cic']); W = s.stop - s.start; l = gur(N, W, 1.3, 6, 260, 40); C[:, s] = boya((0, (64, 22, 36)), (.6, (118, 42, 62)), (1, (158, 78, 92)))(np.clip(.45 + (l - .5) * 1.1, 0, 1)); H[:, s] = l * 1.3
    s = x(*G['hur']); W = s.stop - s.start; l = gur(N, W, 1.4, 60, 60, 50); g = gur(N, W, 1.0, 5, 60, 51); C[:, s] = boya((0, (92, 38, 16)), (.5, (156, 74, 26)), (1, (204, 128, 50)))(np.clip(.48 + (l - .5) * 1.0 + (g - .5) * .5, 0, 1)); H[:, s] = g * 1.2
    s = x(*G['koz']); W = s.stop - s.start; g = gur(N, W, .9, 3, 120, 60); l = gur(N, W, 1.5, 70, 90, 61); ic = gur(N, W, 1.0, 5, 34, 62); C[:, s] = boya((0, (60, 38, 22)), (.45, (112, 76, 44)), (.8, (154, 112, 68)), (1, (190, 150, 98)))(np.clip(.44 + (g - .5) * 1.1 + (ic - .5) * .6 + (l - .5) * .35, 0, 1)); H[:, s] = g * 2.4 + ic * 1.4
    C[:int(N * .07), s] = np.array([46, 28, 17]); H[:int(N * .07), s] = 0      # cevizin gözleri
    gx, gy = np.roll(H, -1, 1) - np.roll(H, 1, 1), np.roll(H, -1, 0) - np.roll(H, 1, 0); n = np.stack([-gx, gy, np.full_like(gx, 1.15)], -1); n /= nz(n, axis=-1, keepdims=True)
    d = f'{R}/Env/gr_agac'; os.makedirs(d, exist_ok=True); Image.fromarray(np.clip(C, 0, 255).astype(np.uint8)).save(f'{d}/gr_agac_basecolor.png', optimize=True); Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).save(f'{d}/gr_agac_normal.png', optimize=True)


def kure(a, c, r, uv, sv, sb, ao, yan=9, hk=6, eks=None, bic=None, sal=.10, kat=1):
    """yumru: r (x, y, z) yarıçaplar; eks: uzun eksenin yönü; kat (çift): doku şeridi gidip gelerek bu kadar kez döşenir (dikiş yok, lif sık)"""
    dolan = lambda x: 1 - abs(x * kat % 2 - 1) if kat > 1 else x
    e = bir(V3(0, 0, 1) if eks is None else V3(*eks)); q = bir(np.cross(e, V3(1, 0, .01))); w = np.cross(e, q); b = bic or (lambda t: math.sin(math.pi * t) ** .92); Hk = []
    for i in range(hk + 1):
        t = i / hk; R_ = max(b(t), .02); h = []
        for j in range(yan + 1):
            an = j / yan * 2 * math.pi; d = q * math.cos(an) * r[0] + w * math.sin(an) * r[1]; n = q * math.cos(an) / r[0] + w * math.sin(an) / r[1]; h.append(a.k(V3(*c) + d * R_ - e * r[2] * math.cos(math.pi * t), bir(n) * max(R_, .05) - e * math.cos(math.pi * t) * (r[0] / r[2]) ** .5, (kar(uv[0] + .006, uv[1] - .006, dolan(j / yan)), sv + sb * t), (ao, sal)))
        Hk.append(h)
    for i in range(hk):
        for j in range(yan): p, s_, t_, u = Hk[i][j], Hk[i][j + 1], Hk[i + 1][j], Hk[i + 1][j + 1]; a.f += [(p, s_, t_), (s_, u, t_)]


def govde(no):
    a = Ag(); tx, ty, tz = TEPE[no]; T = V3(tx, tz, ty); M = 20; r = np.random.default_rng(60 + no); kal = [(.185, .115), (.205, .120), (.200, .150)][no]
    f_ = lambda k: V3(tx * k * k + .05 * math.sin(k * 5) * (1 - k), tz * k * k, ty * k); P = [f_(kar(-.08, 1, i / M)) for i in range(M + 1)]; yk = [0]; [yk.append(yk[-1] + nz(P[i + 1] - P[i])) for i in range(M)]
    if no == 1:
        a.boru(P, lambda i: kar(kal[0], kal[1], (yk[i] / yk[-1]) ** .8) * (1 + .10 * math.exp(-max(yk[i] - .24, 0) * 4)), 18, G['gov'][0] + .003, G['gov'][1] - .003, lambda i: yk[i] / 3.4 * .97 + .01, lambda i: ((.55 if yk[i] < .4 else 1) * (1 - .45 * (yk[i] / yk[-1]) ** 8), .05 * (yk[i] / yk[-1]) ** 3))
        for i in range(7):      # gövdeye yapışık kurumuş kınlar ve sarkan ölü yaprak
            an = i * 2.4 + .5; k = kar(.12, .92, i / 6); o = f_(k) + V3(math.cos(an), math.sin(an), 0) * kar(kal[0], kal[1], k) * .97; yap(a, r, o, V3(math.cos(an) * .22, math.sin(an) * .22, -1 if i > 3 else 1), kar(.45, 1.0, i / 6), .075, 0, .8, True)
        for an, b in ((2.4, .95), (-.5, .62)):      # dipten süren genç filizler
            o = V3(math.cos(an) * .36, math.sin(an) * .30, -.05); [yap(a, r, o + V3(0, 0, b * .35), V3(math.cos(an + q * 2.1) * .34, math.sin(an + q * 2.1) * .34, 1), b * .85, b * .13, .8, .85) for q in range(3)]; a.boru([o + V3(math.cos(an) * .05, 0, b) * q / 3 * .5 for q in range(4)], lambda i: .055 * b * (1.3 - .25 * i), 8, G['gov'][0] + .01, G['gov'][0] + .10, lambda i: .1 + i * .1, lambda i: (.55 + .15 * i, .01))
        return a
    rad = lambda i: kar(kal[0], kal[1], (yk[i] / yk[-1]) ** .7) + kal[0] * .60 * math.exp(-max(yk[i] - .30, 0) * 4.5)
    a.boru(P, rad, 18, X['kabuk'][0] + .001, X['kabuk'][1] - .001, lambda i: yk[i] / 4 + .3 * no, lambda i: ((.55 if yk[i] < .4 else 1) * (1 - .5 * (yk[i] / yk[-1]) ** 9), .10 * (yk[i] / yk[-1]) ** 3))
    if no == 2:      # hurmanın gövdesini saran eski sap dipleri: sarmal dizi, üste doğru sıklaşır ve uzar
        for i in range(190):
            k = (i / 190) ** .82 * .95 + .045; an = i * 2.39996; o_ = V3(math.cos(an), math.sin(an), 0); ii = min(M, max(0, (k + .08) / 1.08 * M)); rr = kar(rad(int(ii)), rad(min(M, int(ii) + 1)), ii % 1); y = bir(o_ * .62 + Z); yn = V3(-o_[1], o_[0], 0); b = kar(.085, .17, k) * r.uniform(.8, 1.2); w = kar(.060, .072, k); o = f_(k) + o_ * (rr - .035); u = X['kuru'] if r.random() < .35 else X['kabuk']; Pq = []
            for q, (bo, en, ka) in enumerate(((0, 1, .030), (1, .52, .016))):
                for sx, sk in ((-1, -1), (1, -1), (1, 1), (-1, 1)): Pq.append(o + y * b * bo + yn * sx * w * en + np.cross(yn, y) * sk * ka * -1)
            m_ = sum(Pq) / 8; ao = .62 + .3 * r.random()
            for F in ((0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)):
                c = sum(Pq[q] for q in F) / 4; n = bir(np.cross(Pq[F[1]] - Pq[F[0]], Pq[F[3]] - Pq[F[0]])); n = n if np.dot(n, c - m_) > 0 else -n; u0 = kar(u[0], u[1], r.uniform(.05, .75)); v0 = .3 if u is X['kuru'] else r.random() * .8; h = [a.k(Pq[q], n, (u0 + (.018 if z_ in (1, 2) else 0), v0 + (.05 if z_ > 1 else 0)), (ao * (1 if z_ > 1 or F[0] == 4 else .7), .02)) for z_, q in enumerate(F)]; a.f += [(h[0], h[1], h[2]), (h[0], h[2], h[3])]
    return a


def yap(a, r, o, yon, boy, en, ao, diri, kuru=False):
    """muz yaprağı: sap + iki yarı ayanın her biri yırtıklarla ayrılmış dilimler; kuru: buruşuk, bükük"""
    n = 26; y = bir(yon); P, D = [o.copy()], [y]; eg = (1.5 if kuru else 2.0 * diri) * r.uniform(.85, 1.15)
    for i in range(n): f = i / n; y = bir(y - Z * eg / n * (.25 + 1.6 * f)); P.append(P[-1] + y * boy / n); D.append(y)
    sp = 0 if kuru else 5; u0, u1 = G['kur' if kuru else 'yap']; um = (u0 + u1) / 2; sal = lambda f: f ** 1.6 * .16 * (.2 if kuru else 1)
    if not kuru: a.boru([P[i] for i in range(0, n + 1, 2)], lambda i: boy * .0135 * (1 - i * 2 / n * .85) * (3.2 if i == 0 else 1.7 if i == 1 else 1), 6, um - .012, um + .012, lambda i: .02 + .96 * i * 2 / n, lambda i: (min(1, .5 + i * .2), sal(i * 2 / n)))
    for s in (-1, 1):
        yir = sorted(r.choice(np.arange(sp + 3, n - 1), 3 if kuru else int(r.integers(4, 8)), replace=False)); on = None; dil = 0; ds = r.uniform(-.10, .16)
        def hat(i, ds):
            f = (i - sp) / (n - sp); w = en * (math.sin(min(1, f * 3.4 + .06) * 1.5708) * (1 - max(0, f - .55) ** 2.0 * 4.4 * .98)) ** .9; dy = D[i]; yan = bir(np.cross(dy, Z) if abs(dy[2]) < .985 else np.cross(dy, V3(o[1] + .1, -o[0], .3))); ust = bir(np.cross(yan, dy)); ust = ust if ust[2] >= 0 or kuru else -ust; h = []
            for j in range(5):
                q = j / 4; kat = .26 * q - .60 * q * q + ds * q * q + (.10 * math.sin(i * 1.7 + j) * q if kuru else .035 * math.sin(i * 1.3 + s) * q); p = P[i] + yan * s * w * q * (1 - .10 * q * q) + ust * w * kat + dy * w * q * q * .22; nn = bir(ust - yan * s * (.26 - 1.2 * q + 2 * ds * q)); f2 = i / n
                h.append(a.k(p, nn, (um + s * (u1 - u0) * .485 * q, .02 + .955 * f2 + .04 * q * 0), ((1 + (.62 + .38 * min(1, f2 * 2.2)) * (.94 + .06 * q)) if not kuru else .72, sal(f2) + .07 * q * f2 * (0 if kuru else 1))))
            return h
        for i in range(sp, n + 1):
            h = hat(i, ds)
            if on is not None: a.f += [t for j in range(4) for t in ((on[j], on[j + 1], h[j]), (on[j + 1], h[j + 1], h[j]))]
            if i in yir: ds = r.uniform(-.34, .22); h = hat(i, ds)
            on = h


def salkim(a, r, o, olcek=1., ao=.95, adet=42):
    """hurma salkımı: o = sapın bağlandığı yer; teller aşağı sarkar, meyveler tellerde"""
    u = X['sap']
    for i in range(int(adet / 3)):
        an = i * 2.39996; f = (i + .5) / (adet / 3); d = V3(math.cos(an), math.sin(an), 0); q0 = o + V3(0, 0, -.02); q2 = o + d * (.05 + .13 * math.sqrt(f)) * olcek + V3(0, 0, -(.20 + .26 * r.random()) * olcek); q1 = kar(q0, q2, .5) + d * .045 * olcek + V3(0, 0, .035 * olcek)
        for k in range(3): t = .52 + .24 * k; p = kar(kar(q0, q1, t), kar(q1, q2, t), t) + V3(*r.uniform(-.012, .012, 3)) * olcek; yn = (d[0] * .35 + r.uniform(-.3, .3), d[1] * .35 + r.uniform(-.3, .3), -1); b = r.uniform(.85, 1.1) * olcek; kure(a, p, (.027 * b, .027 * b, .043 * b), GH, r.random() * .7, .16, ao * (.62 + .38 * min(1, f * 1.3)), 8, 5, yn, lambda t: math.sin(math.pi * min(1, max(0, t))) ** .72)


def tac(no):
    a = Ag(); r = np.random.default_rng(80 + no)
    if no == 1:
        for i in range(9): an = i * 2.39996 + r.uniform(-.15, .15) + 1.1; el = math.radians(kar(78, 26, (i / 8) ** .8)); d = V3(math.cos(an) * math.cos(el), math.sin(an) * math.cos(el), math.sin(el)); yap(a, r, d * V3(.05, .05, 0) + V3(0, 0, -.10 - .012 * i), d, kar(1.55, 1.95, r.random()), r.uniform(.25, .30), 1, r.uniform(.75, 1.05))
        for an in (.9, 2.6): yap(a, r, V3(math.cos(an) * .10, math.sin(an) * .10, -.12), V3(math.cos(an) * .55, math.sin(an) * .55, -.55), 1.25, .10, 1, 1, True)
        # salkım: sap öne kıvrılır, eller aşağı doğru küçülür, parmaklar yukarı kıvrık; uçta mor çiçek
        S = [V3(0, 0, 0), V3(.02, -.16, .10), V3(.03, -.34, .02), V3(.03, -.41, -.20), V3(.03, -.42, -.55), V3(.03, -.42, -.98)]; g = G['gov']; a.boru(S, lambda i: .032 - .003 * i, 8, g[0] + .01, g[0] + .06, lambda i: .1 * i, lambda i: (.8, .03)); m = G['muz']
        for k in range(5):
            c = V3(.03, -.42, -.24 - .125 * k); say = 11 - k
            for i in range(say):
                an = i / say * 2 * math.pi + k * .5; d = V3(math.cos(an), math.sin(an), 0); b = (1.05 - .09 * k) * r.uniform(.92, 1.06); w = .021 * b * 1.15; uu = r.uniform(0, .5) * (m[1] - m[0]); q = [c + d * .02, c + d * .075 * b + Z * -.012, c + d * .118 * b + Z * .018, c + d * .138 * b + Z * .066, c + d * .134 * b + Z * .112 * b, c + d * .127 * b + Z * .128 * b]
                a.boru(q, lambda j, w=w: w * (.55, .95, 1.08, 1.0, .55, .16)[j], 7, m[0] + .004 + uu, m[0] + .004 + uu + (m[1] - m[0]) * .48, lambda j: .02 + .96 * j / 5, lambda j: (.70 + .30 * j / 5, .03))
        kure(a, (.03, -.42, -1.06), (.068, .068, .125), G['cic'], .1, .7, .95, 14, 9, None, lambda t: math.sin(math.pi * min(1, t ** .80)) ** .8, .04); kp = V3(.03, -.42, -1.00)
        for i in range(3): an = i * 2.2 + 3.6; d = V3(math.cos(an), math.sin(an), 0); kure(a, kp + d * .075 + Z * .02, (.045, .014, .075), G['cic'], .2 + .2 * i, .4, .9, 9, 6, tuple(d * .9 + Z * .5), None, .04)
        return a
    d_ = no == 2; T = V3(0, 0, 0); kt = .150 if d_ else .115; nd, db, ay = (34, 1.52, 30) if d_ else (22, 2.02, 27)
    u = X['koz']; kure(a, (0, 0, .02), (kt * 1.35, kt * 1.35, kt * 1.8), u, .0, .25, .5, 12, 8)
    for i in range(nd + 3):
        k = i >= nd; f = i / (nd - 1); an = i * 2.39996 + r.uniform(-.2, .2); el = math.radians(r.uniform(-60, -36)) if k else math.radians(kar(82, -26 if d_ else -14, f ** (.9 if d_ else .8)) + r.uniform(-6, 6)); d = V3(math.cos(an) * math.cos(el), math.sin(an) * math.cos(el), math.sin(el))
        pdal(a, r, T + V3(math.cos(an), math.sin(an), 0) * kt * (.35 + .55 * f) + Z * kar(.16, -.02, f), d, db * (r.uniform(.62, .8) if k else kar(.80, 1.04, min(1, f * 2.2)) * r.uniform(.94, 1.06)), k, ay if not k else int(ay * .7), False, .62 if d_ else 1.05, .74 if d_ else 1.)
    if not d_:
        for i in range(8): q = i * 2.4 + 4.4; kure(a, V3(math.cos(q), math.sin(q), 0) * (kt + .085) + Z * r.uniform(-.26, -.10), (.094, .094, .112), u, r.random() * .7, .25, .78, 12, 8, (math.cos(q) * .4, math.sin(q) * .4, 1), lambda t: math.sin(math.pi * t) ** .85)
    return a


def meyve(no):
    a = Ag(); r = np.random.default_rng(90 + no); g = G['koz']
    if no == 0:      # soyulmuş ceviz: lifli kabuk, üç göz, tepede püskül
        kure(a, (0, 0, 0), (.185, .185, .196), g, .05, .80, 1, 32, 18, None, lambda t: math.sin(math.pi * t) ** 1.0, 0, 4)
        for ex, ez in ((-.050, .088), (.050, .088), (0, .012)): y = -math.sqrt(.0342 - ex * ex - ez * ez * .9); kure(a, (ex, y + .004, ez), (.021, .021, .010), g, .95, .02, .8, 10, 6, (ex, y, ez), None, 0)
        for i in range(16): an = i * 2.4; d = V3(math.cos(an), math.sin(an), 0); b = r.uniform(.7, 1.2); a.boru([d * .012 + Z * .188, d * .035 * b + Z * (.215 + .02 * b), d * .075 * b + Z * (.222 + .035 * b * r.random())], lambda i: .007 * (1 - .4 * i), 4, g[0] + .02, g[0] + .03, lambda i: .3 + .05 * i, lambda i: (.9, 0))
        return a
    global GH; a.boru([V3(0, 0, .30), V3(.01, -.01, .20), V3(0, 0, .12)], lambda i: .015, 6, G['gov'][0] + .01, G['gov'][0] + .04, lambda i: .2 + .05 * i, lambda i: (.9, 0)); salkim(a, r, V3(0, 0, .17), .92, 1., 48); return a


GH = G['hur']
if __name__ == '__main__':
    if '--yalniz-ag' not in sys.argv: doku2()
    boylar = json.load(open(f'{R}/Data/env_v6_sizes.json'))
    for ad, g in [(f'gr_govde{i}', govde(i)) for i in range(3)] + [(f'gr_tac{i}', tac(i)) for i in range(3)] + [(f'gr_meyve{i}', meyve(i)) for i in (0, 2)]:
        os.makedirs(f'{R}/Env/{ad}', exist_ok=True); yaz(g, f'{R}/Env/{ad}/{ad}.fbx'); p = np.array(g.p); boylar[ad] = round(float(np.ptp(p[:, 2])), 4); print('KORU', ad, 'üçgen', len(g.f), 'köşe', len(p), p.min(0).round(2), p.max(0).round(2))
    json.dump(boylar, open(f'{R}/Data/env_v6_sizes.json', 'w'), indent=1, ensure_ascii=False)
