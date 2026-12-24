"""Beş özgün arkadaş (taslak): Çıt, Seki, Tını, Kömür, Yel. Ölçüler Astra 6.3 tarifinden (çözümleme notu (yerel)), göz kararıyla yumuşatıldı."""
import numpy as np
from model import Model, hexc, smooth, mix, spline, cKDTree
from ekler import kure, boru, ayna, goz, kapak, kirpik, izgara
rnd = np.random.default_rng


def yuz(m, g, kapak_renk, ust=60, alt=46, egim=9, kalin=1.05):
    m.yuz = (g, kapak_renk, ust, alt, egim, kalin); m.yuz0 = len(m.ek)
    for s in (1, -1): m.ek.append(goz(g, s)); m.ek += kapak(g, s, kapak_renk, ust, alt, egim, kalin)


def dil(m, w, h, z, y, renk='F48C93'): m.ek.append(kure((0, y, z), (w, w * .8, h), renk=renk, mal='parlak'))


def tarama(burun, zb, asagi=(0, .25, -1.)):
    """yüzde burundan dışa, gövdede aşağı taranan tüy"""
    b = np.array(burun, float)
    def f(o, n):
        d = o - b; d /= np.linalg.norm(d, axis=1)[:, None] + 1e-6; k = smooth(zb - .06, zb + .08, o[:, 2])[:, None]; return d * k + np.array(asagi) * (1 - k)
    return f


def el(m, c, r, renk, tuy, parmak, ac=(0, 0, 0), k=.03, pr=None, uz=.05):
    """tombul el: avuç + kısa yuvarlak parmaklar (parmak: açı listesi, derece; 0 = aşağı)"""
    c = np.array(c, float); m.e(c, (r, r * .82, r * 1.0), renk, k, tuy=tuy, ayna=ac is not None and len(ac) == 3)
    for a in parmak:
        w = np.radians(a); d = np.array([np.sin(w), -.18, -np.cos(w)]); p = c + d * r * .65; q = c + d * (r + uz); pr_ = pr or r * .42; m.t([(*p, pr_), (*((p + q) / 2), pr_), (*q, pr_ * .86)], renk, .018, tuy * .6, n=8)


def cit():
    """Çıt: kozalak kuyruklu orman faresi"""
    m = Model('cit', h=.0085); Y, F, K, B, YP = 'C27A45', 'EDB678', 'F5DFB8', '8E5434', '7FB24A'
    m.e((0, .03, .60), (.255, .225, .27), Y, tuy=.040); m.e((0, .02, .84), (.20, .18, .20), Y, .08, tuy=.040); m.e((0, -.085, .60), (.19, .155, .215), K, .03, tuy=.036)
    m.e((0, .02, 1.345), (.385, .335, .345), Y, .05, tuy=.034); m.e((.19, -.12, 1.20), (.180, .20, .145), F, .08, tuy=.038, ad='yanak'); m.e((0, -.215, 1.195), (.170, .165, .120), K, .07, tuy=.012, ad='burun')
    m.e((.150, -.23, 1.31), (.125, .10, .13), K, .06, tuy=.010); m.e((0, -.16, 1.56), (.075, .15, .13), F, .05, tuy=.040)
    yap = lambda p, u: mix(mix(hexc('5E9438'), hexc('A9D35F'), smooth(-.02, .16, p[:, 2] - 1.40 - .30 * (p[:, 0] - .40))), hexc('DDF09A'), .8 * np.maximum(smooth(.010, .003, np.abs(p[:, 2] - 1.455 - .90 * (p[:, 0] - .40))), smooth(.007, .002, np.abs(((p[:, 0] - .40) * 1.0 + np.abs(p[:, 2] - 1.455 - .90 * (p[:, 0] - .40)) * -.8) % .062 - .031))) * (p[:, 1] < .05))
    m.e((.415, .045, 1.505), (.170, .026, .125), yap, .035, (0, -42, -10), ad='kulak'); m.t([(.34, .045, 1.43, .050), (.49, .050, 1.565, .060), (.60, .055, 1.685, .016)], yap, .05)          # yaprak kulak: orta damar + yan damarlar
    m.t([(.17, .02, .83, .075), (.285, -.01, .74, .072), (.35, -.07, .62, .070), (.345, -.16, .545, .066)], Y, .05, .036); el(m, (.330, -.205, .520), .070, F, .012, (-30, 0, 30), pr=.027, uz=.030)
    m.t([(.12, .03, .42, .125), (.15, .01, .22, .105), (.155, 0, .10, .085)], Y, .06, .034); m.e((.165, -.075, .060), (.100, .165, .066), F, .04, tuy=.014)
    for x in (-.055, 0, .055): m.e((.165 + x, -.215 + abs(x) * .4, .050), (.034, .045, .036), K, .015, tuy=.006)
    y = m.on(0, 1.135); g = m.gozler(.158, 1.325, .112, .50, iris=('5B3A16', 'E8A63C'), irisr=.84, bebek=(.70, .74), dis=.15); m.agiz((0, y, 1.140), .070, .036, .024, .07, .004); m.akis = tarama((0, -.45, 1.23), 1.08); m.kur()
    yuz(m, g, hexc('D79A62')); yb = m.on(0, 1.235); m.ek.append(kure((0, yb - .004, 1.238), (.046, .034, .032), renk='3B2430')); dil(m, .036, .015, 1.111, y + .036)
    m.kuy0 = len(m.ek)
    # kozalak kuyruk: eğri boyunca sarmal dizilmiş pullar
    s = spline([(0, .20, .50, .06), (.10, .40, .50, .12), (.30, .50, .66, .165), (.42, .46, .90, .135), (.44, .38, 1.08, .06), (.43, .345, 1.14, .02)], 120); t = np.gradient(s[:, :3], axis=0); t /= np.linalg.norm(t, axis=1)[:, None]; m.ek.append(boru([tuple(q) for q in s[::8] * [1, 1, 1, .78]], B, 'mat')); a = np.array([1., 0, 0]); N = 150; V = []
    for i in range(N):
        u = (i + .5) / N * .97; j = int(u * 119); T = t[j]; a_ = a - T * a.dot(T); a_ /= np.linalg.norm(a_); b = np.cross(T, a_); w = i * 2.39996; d = np.cos(w) * a_ + np.sin(w) * b; r = s[j, 3]; sz = .030 + .30 * r
        if r < .03: continue
        R = np.stack([np.cross(d, T), d * .45 + T * .9, d * .9 - T * .45], 1); R /= np.linalg.norm(R, axis=0); q, f, _, _ = kure((0, 0, 0), (sz * .80, sz, sz * .26), nu=22, nv=14); k = smooth(-.2, 1, q[:, 1] / sz); V.append((q @ R.T + s[j, :3] + d * r * .80, f, mix(hexc('6E3D26'), mix(hexc('A9683C'), hexc('E9BE86'), smooth(.75, 1, k)), smooth(.1, .8, k)), 'mat'))
    m.ek += V; m.tel = dict(n=95000, kalk=.42, tutma=.5, titre=.18); return m


def seki():
    """Seki: güneş taşı gekosu"""
    m = Model('seki', h=.0080); S, P, L, K = 'F2B63C', 'D9713F', '35427C', 'FFEBC0'
    m.e((0, .01, .86), (.225, .19, .26), S); m.e((0, .02, .64), (.255, .22, .21), S, .08); m.e((0, -.075, .74), (.185, .150, .30), K, .035); m.e((0, .01, 1.10), (.165, .15, .12), S, .09)
    m.e((0, 0, 1.375), (.45, .32, .270), S, .06); m.e((0, -.14, 1.275), (.350, .245, .165), K, .06, ad='cene'); m.e((.245, -.10, 1.475), (.175, .160, .165), S, .07)
    m.t([(0, .12, .62, .13), (-.05, .32, .46, .135), (-.22, .46, .30, .125), (-.42, .46, .24, .092), (-.58, .38, .28, .056), (-.645, .30, .43, .036)], (S, P, .35, .95), .07, ayna=False)
    m.t([(.15, .01, .99, .070), (.275, -.02, .88, .060), (.365, -.07, .74, .055), (.385, -.14, .64, .052)], S, .05)
    c = np.array((.395, -.175, .585)); m.e(c, (.062, .050, .062), S, .03)
    for a in (-48, -4, 40): w = np.radians(a); d = np.array([np.sin(w), -.25, -np.cos(w)]); m.t([(*(c + d * .03), .026), (*(c + d * .100), .024)], S, .02, n=6); m.e(c + d * .128, (.050, .024, .046), P, .012)
    m.t([(.115, .02, .56, .115), (.155, 0, .36, .090), (.160, .02, .18, .070), (.160, .0, .10, .066)], S, .06); m.e((.165, -.055, .048), (.075, .11, .050), S, .04)
    for x in (-.075, 0, .075): m.e((.165 + x, -.190 + abs(x) * .5, .036), (.043, .052, .036), P, .015)
    y = m.on(0, 1.285); g = m.gozler(.240, 1.470, .132, .52, iris=('2B4C9C', '5FD0E8'), irisr=.84, bebek=(.62, .78), dis=.24, yukari=.02); m.agiz((0, y, 1.290), .150, .050, .046, .07, .004); m.kur(1)
    r = rnd(5); v, n = m.v, m.n; kol = np.abs(v[:, 0]) > .235; bas = v[:, 2] > 1.40; sirt = np.maximum(smooth(-.10, .50, n[:, 1] + .30 * n[:, 2]), np.maximum(smooth(.1, .7, np.abs(n[:, 0])) * ((v[:, 2] < 1.02) & (v[:, 2] > .10)) * smooth(.16, .22, np.abs(v[:, 0]) + .06 * (v[:, 2] < .5)) * (v[:, 2] > .70 - .6 * (~kol)), smooth(1.42, 1.52, v[:, 2]) * .9)) * (1 - smooth(.10, .02, np.linalg.norm(v - [0, y, 1.29], axis=1)))      # yuvarlak pullar: sırt, baş üstü, kuyruk
    q = v[r.permutation(len(v))[:60000]]; from deri import blue; s1 = blue(q, .024, r); D, j = cKDTree(s1).query(v, k=2); pul = smooth(.0, .45, (D[:, 1] - D[:, 0]) / .024); m.v = v + n * (.0042 * pul * sirt)[:, None]; tn = r.uniform(-.09, .10, len(s1))[j[:, 0]]; m.c = np.clip(m.c * (1 + tn * sirt)[:, None], 0, 1); m.c = mix(m.c, m.c * [.86, .72, .62], .75 * (1 - pul) * sirt)
    s2 = blue(q, .125, rnd(9)); D, j = cKDTree(s2).query(v); rr = r.uniform(.028, .050, len(s2))[j]; m.c = mix(m.c, hexc(P), .85 * smooth(1.15, .85, D / rr) * smooth(.35, .7, sirt)); yan = np.exp(-(((np.abs(v[:, 0]) - .315) / .075) ** 2 + ((v[:, 2] - 1.335) / .045) ** 2)) * (n[:, 1] < 0); m.c = mix(m.c, hexc('F58A72'), .45 * yan)
    yuz(m, g, hexc('F0AE34'), 62, 48, 10)
    for i, (z, b) in enumerate(((1.645, .030), (1.605, .036), (1.555, .042))):
        for x in ((0,) if i == 2 else (-.052 - .012 * i, .052 + .012 * i)): yy = m_on(m, x, z); m.ek.append(kure((x, yy[1] + .004, yy[2]), (b * .85, b * .55, b), (-25, 0, 0), L if i != 2 else '4E63B4', 'parlak', 28, 20))
    for s_ in (1, -1): p = m_on(m, .028 * s_, 1.375); m.ek.append(kure(p + [0, .001, 0], (.010, .006, .007), renk='A8572E', mal='mat', nu=16, nv=10))
    dil(m, .072, .018, 1.255, y + .044); m.tel = None; m.mal = 'mat'; return m


def m_on(m, x, z):
    """kurulmuş ağda (x, z) hizasındaki en ön köşe"""
    d = (m.v[:, 0] - x) ** 2 + (m.v[:, 2] - z) ** 2; i = np.where(d < .012 ** 2)[0]; return m.v[i[np.argmin(m.v[i, 1])]] if len(i) else np.array([x, m.on(x, z), z])


def tini():
    """Tını: yankı toplayan keçe canlısı"""
    m = Model('tini', h=.0085); M, L, N, U = 'D9647F', 'F6B4BE', 'FFE58A', '6B2A44'
    m.e((0, .02, .50), (.365, .315, .29), lambda p, u: mix(hexc(M), hexc(L), .75 * smooth(-.35, .35, np.sin((p[:, 2] - .02 * np.cos(9 * np.arctan2(p[:, 0], -p[:, 1]))) * 52))), tuy=.026); m.e((0, .01, .80), (.265, .235, .30), M, .12, tuy=.026); m.e((0, 0, 1.18), (.335, .300, .310), M, .10, tuy=.026); m.e((0, -.10, .60), (.20, .222, .20), L, .05, tuy=.012)
    m.e((0, -.125, 1.135), (.270, .195, .225), 'FBD3D2', .08, tuy=.014, ad='yuz')
    m.t([(.16, .01, 1.36, .080), (.285, .02, 1.475, .066), (.425, .0, 1.475, .078), (.500, -.055, 1.400, .120)], (M, L, .2, 1), .05, .024, ayna=False); m.t([(-.15, .01, 1.37, .074), (-.215, .03, 1.52, .060), (-.330, .02, 1.600, .064), (-.420, -.035, 1.575, .098)], (M, L, .2, 1), .05, .024, ayna=False)
    m.e((.528, -.120, 1.372), (.096, .092, .096), N, .018, tuy=.010, ayna=False).oy = True; m.e((-.448, -.092, 1.566), (.074, .074, .074), N, .018, tuy=.010, ayna=False).oy = True
    m.t([(.235, 0, .83, .090), (.385, -.03, .735, .084), (.490, -.085, .625, .081), (.530, -.130, .555, .079)], M, .06, .026); el(m, (.545, -.160, .530), .080, L, .014, (-28, 4, 52), pr=.034, uz=.022)
    m.t([(.155, .01, .32, .135), (.165, 0, .17, .115), (.170, 0, .10, .105)], M, .06, .026); m.e((.175, -.065, .062), (.118, .160, .068), L, .04, tuy=.014)
    y = m.on(0, 1.055); g = m.gozler(.137, 1.205, .108, .46, iris=('1F6F6B', '7FE3C4'), irisr=.84, bebek=(.70, .72), dis=.15); m.agiz((0, y, 1.060), .062, .044, .022, .06, .004); m.akis = tarama((0, -.40, 1.12), 1.0); m.kur()
    yuz(m, g, hexc('EE9DAB')); dil(m, .036, .017, 1.026, y + .032); v = m.v
    m.dalga0 = len(m.ek)
    for z0, gen, gn in ((.690, .055, .012), (.610, .085, .016), (.520, .115, .020)):      # göbekte üç ses dalgası (keçe dikiş), aşağı indikçe genişler
        X = np.linspace(-gen, gen, 40); P = np.array([m_on(m, x, z0 + gn * np.cos(x / gen * 2.5 * np.pi)) for x in X]); P[:, 0] = X; P[:, 2] = z0 + gn * np.cos(X / gen * 2.5 * np.pi); P[:, 1] = np.convolve(np.r_[[P[0, 1]] * 4, P[:, 1], [P[-1, 1]] * 4], np.ones(9) / 9, 'valid')
        m.ek.append(boru([(*(p + [0, -.017, 0]), .0135) for p in P[::2]], N, 'yumusak', 14, 120))
    for s_ in (1, -1):
        q = m_on(m, s_ * .225, 1.110); m.c = mix(m.c, hexc('F29BB6'), .55 * np.exp(-(((v - q) / [.055, .10, .036]) ** 2).sum(1)))
    m.tel = dict(n=120000, kalk=.75, tutma=.28, titre=.42, yercekimi=.12, tutam=.007); m.kalin = .0013; return m


def komur():
    """Kömür: kadife tünel kazıcısı"""
    m = Model('komur', h=.0085); A, G, B, K = '59608C', 'A6A3CB', 'F3B75C', 'FBD9B4'
    m.e((0, .04, .82), (.295, .25, .26), A, tuy=.030); m.e((0, .04, .55), (.285, .25, .27), A, .12, tuy=.030); m.e((0, -.115, .66), (.225, .175, .29), G, .05, tuy=.026)
    m.e((0, -.01, 1.355), (.375, .350, .335), A, .07, tuy=.024); m.e((0, -.225, 1.225), (.205, .175, .135), G, .09, tuy=.012); m.t([(0, -.28, 1.255, .125), (0, -.41, 1.275, .092), (0, -.485, 1.305, .066)], K, .07, .004); m.e((.155, -.235, 1.375), (.115, .085, .120), G, .06, tuy=.008); m.e((.230, -.13, 1.215), (.135, .15, .115), A, .07, tuy=.032)
    m.e((.345, .06, 1.470), (.052, .034, .052), A, .04, (0, 34, -12), tuy=.014); m.e((.352, .034, 1.470), (.034, .020, .034), 'F1B49A', .012, (0, 24, -12), tuy=.003)
    m.t([(.21, .03, .88, .100), (.335, -.01, .77, .094), (.418, -.08, .62, .090), (.415, -.15, .52, .090)], A, .07, .030)
    m.e((.415, -.215, .450), (.150, .085, .140), K, .05, (12, 0, 0), tuy=0)                                                                       # kürek avuç
    for i, a in enumerate((-46, -15, 15, 46)): w = np.radians(a); d = np.array([np.sin(w), -.20, -np.cos(w)]); c = np.array((.415, -.225, .450)); m.t([(*(c + d * .08), .047), (*(c + d * .165), .043)], K, .022, n=6)
    m.t([(.150, .03, .36, .150), (.160, .01, .20, .125), (.160, 0, .10, .105)], A, .06, .028); m.e((.170, -.075, .064), (.115, .175, .070), G, .04, tuy=.012); m.t([(0, .28, .46, .045), (0, .36, .47, .040), (0, .42, .52, .028)], K, .04, 0)
    y = m.on(0, 1.135); g = m.gozler(.152, 1.405, .112, .56, iris=('6B3F8A', 'E59AE0'), irisr=.84, bebek=(.70, .72), dis=.15); m.agiz((0, y, 1.140), .085, .026, .034, .07, .004); m.akis = tarama((0, -.47, 1.27), 1.06, (0, .5, -1)); m.kur()
    yuz(m, g, hexc('8F8DB8'), 66, 47, 12); yb = m_on(m, 0, 1.310); m.burun = yb; m.ek.append(kure(yb + [0, .016, .004], (.072, .056, .054), renk='BC8076', mal='parlak'))
    for s_ in (1, -1):
        for a in (-46, -15, 15, 46): w = np.radians(a); d = np.array([np.sin(w) * s_, -.20, -np.cos(w)]); c = np.array((.415 * s_, -.225, .450)); p = c + d * .185; m.ek.append(boru([(*p, .030), (*(p + d * .022), .029), (*(p + d * .042), .024)], 'FFF3DC', 'parlak', 16, 14))
        c = np.array((.415 * s_, -.225, .450))
        for (x, z, r) in ((0, .018, .066), (-.098, -.098, .024), (-.034, -.128, .025), (.034, -.128, .025), (.098, -.098, .024)): p = np.array((c[0] + x, 0, c[2] + z)); q = m_on(m, p[0], p[2]); m.ek.append(kure(q + [0, .010, 0], (r, .022, r * .85), renk=B, mal='yumusak', nu=30, nv=20))
    pc = np.exp(-(((m.v - [.13, .0, 1.640]) / [.10, .13, .07]) ** 2).sum(1)); m.tb = m.tb + .10 * pc; m.c = mix(m.c, hexc(B), .92 * smooth(.25, .6, pc)); a0 = m.akis          # enseye yakın, yana yatık tutam
    m.akis = lambda p, n: a0(p, n) + np.array([3.2, .6, .35]) * np.exp(-(((p - [.13, .0, 1.640]) / [.11, .14, .08]) ** 2).sum(1))[:, None]
    m.tel = dict(n=110000, kalk=.40, tutma=.42, titre=.16, yercekimi=.25); return m


def yel():
    """Yel: uçurtma dokulu ova canlısı"""
    m = Model('yel', h=.0075); G, S, K, B = '4A7FD0', 'FF8A6B', 'FFF4DC', '7A3350'
    n_ = 26
    def baklava(p, u=None): return mix(hexc('F4625C'), hexc('FFC64D'), smooth(-.006, .006, np.where(p[:, 0] * (p[:, 2] - 1.28) > 0, 1., -1.) * np.minimum(np.abs(p[:, 0]), np.abs(p[:, 2] - 1.28))))
    for a, b in (((0, 1.70), (.40, 1.29)), ((.40, 1.29), (0, .93))):                                                   # yumuşak köşeli, dolgun baklava baş
        for i in np.linspace(0, 1, 9): x = a[0] + (b[0] - a[0]) * i; z = a[1] + (b[1] - a[1]) * i; m.t([(0, 0, 1.28, .19), (x * .5, 0, 1.28 + (z - 1.28) * .5, .150), (x * .86, .01, 1.28 + (z - 1.28) * .86, .070)], baklava, .05, n=10)
    m.e((0, -.06, 1.235), (.275, .165, .215), K, .04, ad='yuz')
    m.e((0, .02, .74), (.185, .155, .225), G, .06); m.e((0, .02, .60), (.190, .165, .15), G, .08); m.e((0, -.065, .68), (.130, .105, .190), K, .03); m.e((0, .02, .93), (.09, .09, .09), G, .06)
    m.t([(.13, .01, .86, .060), (.255, -.01, .78, .054), (.350, -.06, .68, .050), (.385, -.13, .62, .050)], G, .05); el(m, (.395, -.155, .595), .058, S, 0, (-35, 0, 38), pr=.026, uz=.030)
    m.t([(.095, .02, .50, .095), (.125, .0, .32, .070), (.130, .01, .14, .060), (.130, 0, .08, .060)], G, .06); m.e((.140, -.065, .050), (.082, .145, .054), S, .035)
    y = m.on(0, 1.140); g = m.gozler(.128, 1.285, .104, .48, iris=('7A3A20', 'F3B04A'), irisr=.84, bebek=(.70, .72), dis=.12); m.agiz((0, y, 1.145), .078, .050, .028, .06, .004); m.kur(1)
    v, nn = m.v, m.n; dm = m.P[[p.tip for p in m.P].index('m')].d(v[:, 0], v[:, 1], v[:, 2])[0]; dis = smooth(.004, .02, dm)                       # dokuma: ince atkı ve çözgü
    ax = np.abs(nn[:, 0]) > .7; q = np.where(ax, v[:, 1], v[:, 0]); L = .0125; w1 = np.sin(q / L * 2 * np.pi) * np.sin(v[:, 2] / L * 2 * np.pi); m.v = v + nn * (.0008 * w1 * dis)[:, None]; m.c = np.clip(m.c * (1 + .045 * w1 * dis)[:, None], 0, 1)
    for s_ in (1, -1): p = m_on(m, .185 * s_, 1.185); m.c = mix(m.c, hexc('FF9C98'), .65 * np.exp(-(((v - p) / [.048, .09, .032]) ** 2).sum(1)))
    yuz(m, g, hexc('FBE3BE')); dil(m, .044, .019, 1.108, y + .034)
    def kenar(P, r=.0135, renk=B, n=90): m.ek.append(boru([(*p, r * min(1, .25 + min(i, len(P) - 1 - i) / 7)) for i, p in enumerate(P)], renk, 'yumusak', 12, n))
    q = v[v[:, 2] > .90]; an = np.arctan2(q[:, 0], q[:, 2] - 1.28); R = np.hypot(q[:, 0], q[:, 2] - 1.28); k = []
    for a in np.linspace(-np.radians(152), np.radians(152), 121): i_ = np.where(np.abs(an - a) < .03)[0]; k.append(q[i_[np.argmax(R[i_])]])
    k = np.array(k); k = np.array([np.convolve(np.r_[[x[0]] * 1, x, [x[-1]] * 1], np.ones(3) / 3, 'valid') for x in k.T]).T; kenar(k, .015, B, 240)
    for s_, L_, bz in ((1, .62, 0), (-1, .50, 1)):                                                                       # uçlarında oval boşluklu iki şerit kuyruk
        t = np.linspace(0, 1, 46); X = s_ * (.06 + (.60 if s_ > 0 else .50) * t ** .85 + .03 * np.sin(6 * t + bz)); Yy = .15 + .20 * t; Z = .56 - (.30 if s_ > 0 else .36) * t ** .7 + .085 * np.sin(6.5 * t + bz * 1.4) * t; P = np.c_[X, Yy, Z]; T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]; sd = np.cross(T, [0, 1., -.55]); sd /= np.linalg.norm(sd, axis=1)[:, None]; nn_ = np.cross(sd, T); V = []; C_ = []
        en = .046 * (1 - .15 * t) * np.sqrt(np.clip((1.005 - t) / .06, 0, 1)); th = np.linspace(0, 2 * np.pi, 24, endpoint=False)
        for i in range(46): V.append(P[i] + np.outer(np.cos(th) * max(en[i], .002), sd[i]) + np.outer(np.sin(th) * .010, nn_[i])); oy = ((t[i] - .88) / .055) ** 2 + (np.cos(th) / .55) ** 2 < 1; C_.append(np.where((np.abs(np.cos(th)) > .86)[:, None], hexc(B), np.where(oy[:, None], hexc(K), hexc('FF8A6B' if s_ > 0 else 'FFC64D'))))
        m.ek.append((np.vstack(V), izgara(24, 46), np.vstack(C_), 'yumusak'))
    m.tel = None; m.mal = 'yumusak'; return m


def _cocuk(f, boyun, k):
    def g():
        m = f(); o = 1 / (1 - boyun * (1 - k) / 1.70)

        def donus(v): v = np.asarray(v, float); return np.concatenate([v[..., :2], np.where(v[..., 2:3] < boyun, v[..., 2:3] * k, v[..., 2:3] - boyun * (1 - k))], -1) * o
        m.donus = donus; m.v0 = m.v; m.v = donus(m.v); m.ek = [(donus(v), f_, c, q) for v, f_, c, q in m.ek]; m.tb = m.tb * o; from sdf import normals; m.n = normals(m.v, m.f)
        if hasattr(m, 'akis'): a = m.akis; m.akis = lambda p, n: a(np.c_[p[:, :2] / o, np.where(p[:, 2] / o < boyun * k, p[:, 2] / o / k, p[:, 2] / o + boyun * (1 - k))], n)
        return m
    return g


cit, seki, tini, komur, yel = _cocuk(cit, .98, .80), _cocuk(seki, 1.05, .74), _cocuk(tini, .90, .90), _cocuk(komur, 1.0, .80), _cocuk(yel, .95, .76)


def __getattr__(ad):                                            # okti_kisa3d3 → yuksek.py çıktısı
    if ad.startswith('okti_'): from okti3 import okti; return lambda: okti(ad[5:])
    raise AttributeError(ad)
