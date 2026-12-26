"""Defter'in ada hayvanları: tüyleri tek tek dizilen martı ve baykuş, kabuklu yengeç, deniz kaplumbağası, postacı Mavi (26 Aralık 2026) → Resources/Icons/res_*.png
bl.sh arayuz/canli3.py <çıktı> [ad…]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim2 import *
from canli2 import kure_, goz
from mathutils.kdtree import KDTree
hx = lambda h: np.array([(int(h[i:i + 2], 16) / 255.) ** 2.2 for i in (0, 2, 4)])
def tuy_ag(n=9, m=5, W=.42, kiv=.10, uc=.75):
    """bir tüy: kökü dar, ucu yuvarlak, hafif kubbeli yaprak (boy 1, +Z; önü −Y)"""
    t = np.linspace(0, 1, n)[:, None]; v = np.linspace(-1, 1, m)[None]; w = W * np.clip(t * 3.2 + .25, 0, 1) ** .8 * np.sqrt(np.clip((1.02 - t) / (1.02 - uc), 0, 1)); P = np.stack(np.broadcast_arrays(w * v, kiv * v ** 2 * W - .05 * np.sin(t * math.pi), t - .10 * v ** 2 * W), -1).reshape(-1, 3); F = np.arange(n * m).reshape(n, m); q = np.stack([F[:-1, :-1], F[:-1, 1:], F[1:, 1:], F[1:, :-1]], -1).reshape(-1, 4); uv = np.stack(np.broadcast_arrays(t, v * .5 + .5), -1).reshape(-1, 2); return P, q, uv
def tuylu(ad, puruz=.62):
    def f(a):
        u, w = a('SeparateXYZ', 0, i0=a.yer(tip='UV')), a('SeparateXYZ', 1, i0=a.yer(tip='UV')); k = a.mat('ABSOLUTE', a.mat('MULTIPLY_ADD', w, 2., -1.)); s = a.mat('SINE', a.mat('MULTIPLY', a.mat('SUBTRACT', u, a.mat('MULTIPLY', k, .28)), 105.)); r = a('Attribute', 0, attribute_name='renk'); c = a.kar(a.ramp(u, (.0, .75), (.55, 0.)), r, '000000', 'MULTIPLY') if 0 else r
        c = a.kar(a.ramp(s, (.0, .12), (.6, 0.)), c, '20160e', 'MULTIPLY'); c = a.kar(a.ramp(u, (.02, .30), (.40, 0.)), c, '4a3c34', 'MULTIPLY'); c = a.kar(a.ramp(k, (.02, .16), (.08, 0.)), c, 'fff4dc')
        return dict(Base_Color=c, Normal=a.kab(s, .35, .006))
    return M(ad, f, Roughness=puruz, Sheen_Weight=.35, Sheen_Roughness=.4, Subsurface_Weight=.12, Subsurface_Scale=.04)
def tuyle(P, N, D, boy, renk, ag, mat, kalk=.16, tohum=1):
    """her noktaya bir tüy: N yüzey normali, D akış yönü, boy (n,), renk (n,3); uçlar hafif kalkık, alttakinin üstüne biner"""
    v, q, uv = ag; n = len(P); g = h3(np.arange(n), tohum) - .5; D = D + g * .16; Z = D - N * (D * N).sum(1, keepdims=True); Z /= np.linalg.norm(Z, axis=1, keepdims=True); Z = Z + N * (kalk + .06 * g[:, :1]); Z /= np.linalg.norm(Z, axis=1, keepdims=True); X = np.cross(Z, N); X /= np.linalg.norm(X, axis=1, keepdims=True); Y = np.cross(Z, X); Y *= -np.sign((Y * N).sum(1, keepdims=True))
    s = np.asarray(boy)[:, None, None]; V = P[:, None] + s * (v[None, :, :1] * X[:, None] + v[None, :, 1:2] * Y[:, None] + v[None, :, 2:] * Z[:, None]); F = (q[None] + (np.arange(n) * len(v))[:, None, None]).reshape(-1, 4); me = bpy.data.meshes.new('tuy'); me.from_pydata(V.reshape(-1, 3).tolist(), [], F.tolist()); o = bpy.data.objects.new('tuy', me); bpy.context.scene.collection.objects.link(o); lo = F.reshape(-1); u = me.uv_layers.new(); u.data.foreach_set('uv', np.tile(uv, (n, 1))[lo].astype(np.float32).reshape(-1)); r = me.color_attributes.new('renk', 'FLOAT_COLOR', 'POINT'); r.data.foreach_set('color', np.c_[np.repeat(renk, len(v), 0), np.ones(n * len(v))].astype(np.float32).reshape(-1)); me.shade_smooth(); me.materials.append(mat); return o
def serpis(o, ara, tohum=0):
    """örgünün üstünden seyrek, düzgün aralıklı noktalar + normaller (ara: sayı ya da nokta → aralık)"""
    m = o.data; n = len(m.vertices); P, N = np.empty(n * 3), np.empty(n * 3); m.vertices.foreach_get('co', P); m.vertices.foreach_get('normal', N); P, N = P.reshape(-1, 3), N.reshape(-1, 3); T = KDTree(n); [T.insert(p, i) for i, p in enumerate(P)]; T.balance(); al = np.zeros(n, bool); dolu = np.zeros(n, bool); A = ara(P) if callable(ara) else np.full(n, float(ara))
    for i in np.random.default_rng(tohum).permutation(n):
        if not dolu[i]: al[i] = True; dolu[[q[1] for q in T.find_range(P[i], A[i])]] = True
    return P[al], N[al]
def kanat(kok, uc, asagi, n, boy0, boy1, ag, mat, renk, N, kat=.02, tohum=3):
    """yan yana dizilen uçuş tüyleri: kökten uca, her biri ötekinin altında"""
    t = np.linspace(0, 1, n); K, U = np.asarray(kok, float), np.asarray(uc, float); P = K + (U - K) * t[:, None] + np.asarray(N, float) * kat * t[:, None] * -1; D = np.asarray([asagi(x) for x in t], float); return tuyle(P, np.tile(np.asarray(N, float), (n, 1)), D, boy0 + (boy1 - boy0) * t, np.array([renk(x) for x in t]), ag, mat, .03, tohum)
def ayak(x, y, z0, boy, renk, r=.026, perde=True):
    m = et(renk[0], renk[1], .42, .25, .35, kaba=.4, olc=9); L = [tup([(x, y, z0 + boy), (x, y + .02, z0 + boy * .5), (x, y, z0 + .02)], lambda t: r * (1.1 - .15 * np.sin(np.pi * t)), m, 16, None, 30)]
    for a in (-32, 0, 32): d = np.array([math.sin(math.radians(a)), -math.cos(math.radians(a)), 0]); L.append(tup([np.array([x, y, z0 + .025]), np.array([x, y, z0 + .05]) + d * .10, np.array([x, y, z0 + .018]) + d * .20], lambda t: r * (.95 - .25 * t), m, 12, None, 24)); L.append(tup([np.array([x, y, z0 + .018]) + d * .19, np.array([x, y, z0 + .024]) + d * .222, np.array([x, y, z0 + .002]) + d * .25], lambda t: r * .62 * (1 - .8 * t), et('2a211c', '0e0a08', .25, 0., .6), 10, None, 14))
    L.append(tup([(x, y, z0 + .03), (x, y + .07, z0 + .03), (x, y + .10, z0 + .01)], lambda t: r * .7 * (1 - .5 * t), m, 10, None, 14))
    if perde:
        A = [np.array([x, y, z0 + .024])] + [np.array([x + math.sin(math.radians(a)) * R, y - math.cos(math.radians(a)) * R, z0 + .014]) for a, R in ((-32, .195), (-16, .150), (0, .195), (16, .150), (32, .195))]; me = bpy.data.meshes.new('perde'); me.from_pydata([p.tolist() for p in A], [], [(0, i, i + 1) for i in range(1, 5)]); o = bpy.data.objects.new('perde', me); bpy.context.scene.collection.objects.link(o); L.append(ver(m, o)); duzenle(o, 'SOLIDIFY', thickness=.012)
    return L
def res_seagull():
    """martı: beyaz gövde, gri sırt ve kanat, siyah kanat uçları, sarı gaga (kırmızı benek), pembe perdeli ayak"""
    AK, GR, SI = hx('f4f3ef'), hx('9aa7b4'), hx('1d1f24')
    def f(x, y, z, P): d = eli(P, (0, .08, .34), (.36, .58, .33)); d = yumk(d, eli(P, (0, -.26, .56), (.24, .25, .30)), .18); d = yumk(d, kap(P, (0, -.34, .66), (0, -.42, .92), .185), .14); d = yumk(d, eli(P, (0, -.47, 1.02), (.205, .235, .20)), .08); return yumk(d, eli(P, (0, .66, .40), (.15, .30, .07)), .12)
    o = govde((.62, 1.02, 1.32), .021, lambda x, y, z, P: f(x, y, z, P), et('efeeea', 'cfd2d6', .6, .1, 0.), 4); m = tuylu('tuy'); ag = tuy_ag()
    P, N = serpis(o, lambda P: .0165 + .016 * np.clip((.95 - P[:, 2]) / .5, 0, 1)); k = np.hypot(np.abs(P[:, 0]) - .13, 0) * 0 + np.linalg.norm(P - np.array([0, -.70, .99]), axis=1) > .125; P, N = P[k], N[k]; bas = np.clip((P[:, 2] - .70) / .25, 0, 1); D = np.stack([0 * P[:, 0], .75 + .25 * bas, -.65 - .1 * bas], 1); sirt = np.clip((N[:, 2] - .25) / .3, 0, 1) * np.clip((P[:, 1] + .20) / .15, 0, 1) * np.clip((.78 - P[:, 1]) / .1, 0, 1); C = AK * (1 - sirt[:, None]) + GR * sirt[:, None]; C = C * (.93 + .10 * h3(np.arange(len(P)), 5)[:, :1]); boy = .062 + .050 * np.clip((.95 - P[:, 2]) / .5, 0, 1); gz = np.minimum(*[np.linalg.norm(P - np.array([s * .175, -.575, 1.07]), axis=1) for s in (-1, 1)]); k = gz > .074; T = [o, tuyle(P[k], N[k], D[k], (boy * np.clip(.45 + gz / .25, 0, 1))[k], C[k], tuy_ag(8, 5, .30), m, .10)]
    uz = tuy_ag(12, 7, .16, .10, .70)
    for s in (-1, 1):                                                              # kapalı kanat: kısa örtü tüyleri + uzun uçuş tüyleri, uçları siyah
        Nn = np.array([s * .93, 0, .36]); Nn /= np.linalg.norm(Nn); don_ = lambda t, s=s: (s * -.02, .95, -.18 - .34 * t)
        T.append(kanat((s * .375, .06, .27), (s * .34, .34, .44), don_, 10, .52, .66, uz, m, lambda t: GR * (1 - t) * .9 + SI * t if t > .45 else GR * .95, Nn, .03)); T.append(kanat((s * .395, -.10, .24), (s * .35, .30, .52), don_, 9, .36, .40, uz, m, lambda t: GR * (.92 + .1 * t), Nn, .01, 4)); T.append(kanat((s * .400, -.22, .30), (s * .33, .16, .59), don_, 9, .25, .27, tuy_ag(10, 5, .26), m, lambda t: GR * 1.04, Nn, -.01, 5))
    sr, kr = et('f2b21c', 'c47a08', .24, .3, .6), et('d8301c', '9a1408', .24, .3, .6); G = lambda ust: tup([(0, -.62, 1.02 - .035 * (1 - ust)), (0, -.80, 1.025 - .045 * (1 - ust)), (0, -.92, 1.0 - .03 * (1 - ust)), (0, -.965, .945 if ust else .962)], lambda t: (.062 if ust else .046) * (1 - t ** 2.2) ** .6 + .006, sr, 26, lambda a, t: 1 - .25 * np.abs(np.cos(a)), 60)
    T += [G(1), G(0), kure_((.030, .035, .022), (0, -.885, .945), kr)]
    for s in (-1, 1): T += [grup(goz((0, 0, 0), .066, ('f0cc4a', 'b07a10'), cevre=et('e0701c', 'a03c08', .35, .2, .4)), yer=(s * .170, -.578, 1.072), don=(0, 0, s * 56))]; T += ayak(s * .13, .02, -.30, .42, ('f0937e', 'c25a48'))
    grup(T, don=(0, 0, -52)); return dict(yuks=.12, agx=False)
def res_owl():
    """baykuş: benekli kahverengi tüy, kalp biçimli açık yüz, kehribar göz, dalda pençeler"""
    KA, KO, AC = hx('8a5a32'), hx('452a16'), hx('ecd3a4')
    def f(x, y, z, P): d = eli(P, (0, .02, .42), (.44, .40, .52)); d = yumk(d, eli(P, (0, -.02, 1.00), (.43, .37, .34)), .22); return np.minimum(np.minimum(d, eli(P, (.43, .03, .47), (.13, .30, .46))), eli(P, (-.43, .03, .47), (.13, .30, .46)))
    o = govde((.66, .62, 1.52), .021, f, et('6e4526', '3a2212', .7, .1, 0.), 4); m = tuylu('tuy'); ag = tuy_ag(8, 5, .30); P, N = serpis(o, .026)
    yz = np.array([0, -.36, 1.02]); r = np.stack([(P[:, 0]) / .34, (P[:, 2] - 1.03) / .25], 1); on = N[:, 1] < -.15; yuz = on & ((np.abs(r[:, 0]) - .48) ** 2 / .30 + r[:, 1] ** 2 < 1.02); D = np.stack([0 * P[:, 0], .12 + 0 * P[:, 0], -1 + 0 * P[:, 0]], 1); g = h3(np.arange(len(P)), 7); kn_ = (np.abs(P[:, 0]) > .385) & (P[:, 2] < .92) & (np.abs(P[:, 0]) * 1. + np.maximum(0, -P[:, 1]) * .35 > .40); gog = np.clip((-N[:, 1] - .30) / .3, 0, 1) * (P[:, 2] < .84) * ~kn_; C = KA * (.70 + .55 * g[:, :1]); C = np.where((g[:, 1:2] > .72), KO, C); cz = np.sin(P[:, 2] * 46 + 2.2 * np.sin(P[:, 0] * 9) + g[:, 0] * 1.6)[:, None]; C = C * (1 - gog[:, None]) + np.where(cz > .45, KA * 1.05, AC * (.86 + .22 * g[:, :1])) * gog[:, None]; kc = np.sin(P[:, 2] * 34 + P[:, 1] * 8)[:, None]; C = np.where(kn_[:, None], np.where(kc > .35, AC * .62, KA * (.62 + .30 * g[:, :1])), C); C = np.where((g[:, 2:] > .93) & (gog[:, None] < .3), AC, C); boy = np.where(kn_, .150, .088)
    k = ~yuz; T = [o, tuyle(P[k], N[k], D[k], boy[k], C[k], ag, m, .10)]
    P2, N2 = serpis(o, .016, 3); on = N2[:, 1] < -.15; s = np.sign(P2[:, 0]); mx, mz = .165 * s, 1.03; dx, dz = P2[:, 0] - mx, P2[:, 2] - mz; R = np.hypot(dx, dz * 1.05); k = on & (R < .235) & (R > .07); D2 = np.stack([dx, -.0 * dx, dz], 1) / np.maximum(R, 1e-3)[:, None]; kn = np.clip((R - .165) / .05, 0, 1)[:, None]; C2 = (hx('f3e2c0') * (1 - .35 * np.clip((.13 - R) / .06, 0, 1))[:, None]) * (1 - kn) + KO * kn; T.append(tuyle(P2[k], N2[k], D2[k], .060 + 0 * R[k], C2[k], tuy_ag(7, 3, .26), m, .06, 9))
    uz = tuy_ag(12, 7, .20, .10, .72)
    for s in (-1, 1):
        n = 9; w = np.linspace(-1, 1, n); T.append(tuyle(np.stack([s * (.47 - .02 * w ** 2), .04 + .20 * w, .30 - .03 * np.abs(w)], 1), np.tile([s * 1., -.25, 0.], (n, 1)), np.stack([s * -.10 + 0 * w, .10 + 0 * w, -1 + 0 * w], 1), .46 - .05 * np.abs(w), np.array([KA * (.5 if q % 2 else .72) for q in range(n)]), uz, m, .02, 6))
        ku = np.array([s * .30, -.10, 1.235]); n = 13; j = h3(np.arange(n), 11 + s) - .5; T.append(tuyle(ku + j * [.10, .06, .02], np.tile([s * -.25, -1., .1], (n, 1)), np.tile([s * .55, 0, 1.], (n, 1)) + j * .4, .20 + .10 * h3(np.arange(n), 13)[:, 0], KA * (.6 + .5 * h3(np.arange(n), 14)[:, :1]), tuy_ag(9, 5, .20, .1, .4), m, .02))
        T += [grup(goz((0, 0, 0), .098, ('f3a51a', 'a85a06'), cevre=et('3a2414', '1a0e06', .6, .1, .2)), yer=(s * .165, -.375, 1.035), don=(4, 0, s * 12))]
        for a in (-1, 0, 1): T.append(tup([(s * .17 + a * .062, -.20, -.04), (s * .17 + a * .068, -.325, -.02), (s * .17 + a * .07, -.345, -.115)], lambda t: .034 * (1 - .3 * t), et('d8a24a', 'a06a20', .5, .2, .3, kaba=.5, olc=10), 14, None, 24)); T.append(tup([(s * .17 + a * .07, -.345, -.105), (s * .17 + a * .07, -.352, -.15), (s * .17 + a * .07, -.325, -.185)], lambda t: .021 * (1 - .85 * t), et('2a211c', '0e0a08', .2, 0., .7), 10, None, 14))
    T.append(tup([(0, -.385, 1.03), (0, -.455, .995), (0, -.462, .925), (0, -.425, .885)], lambda t: .052 * np.sin(np.pi * (.28 + .72 * (1 - t))) ** .8 + .003, et('e8b45a', '9a6a22', .22, .3, .6), 24, None, 50)); dal = et('7a5836', '3e2a18', .8, 0., .05, kaba=1.6, olc=5); T.append(tup([(-.85, -.14, -.16), (-.3, -.17, -.115), (.3, -.17, -.12), (.88, -.13, -.07)], lambda t: .082 - .02 * t + .006 * np.sin(t * 40), dal, 30, lambda a, t: 1 + .05 * np.sin(a * 5 + t * 9), 120)); T.append(tup([(.55, -.15, -.10), (.70, -.22, .02), (.80, -.24, .16)], lambda t: .034 * (1 - .55 * t), dal, 14, None, 30))
    for q, d in (((.80, -.25, .16), 40), ((.84, -.23, .10), -10), ((-.70, -.20, -.08), 150)): T.append(yaprakla([np.array(q), np.array(q) + [.07 * math.cos(math.radians(d)), -.04, .07 * math.sin(math.radians(d))], np.array(q) + [.17 * math.cos(math.radians(d)), -.05, .15 * math.sin(math.radians(d))]], lambda t: .055 * np.sin(np.pi * t ** .8) ** .8 + .001, bitki('5f9c34', '2a5a18'), .004, .1, .1, 24, 11))
    grup(T, don=(0, 0, -16)); return dict(yuks=.10, agx=False)
def res_crab():
    """kum yengeci: pütürlü geniş kabuk, dikenli kenar, sekiz eklemli bacak, iki güçlü kıskaç, saplı gözler"""
    def kb(a):
        z = a('SeparateXYZ', 2, i0=a.yer()); g = a.gur(3.2, 6); v = a('TexVoronoi', 0, Vector=a.yer(), Scale=26., feature='F1'); c = a.kar(a.ramp(g, (.30, 0.), (.70, 1.)), 'b8240e', 'ee5a24'); c = a.kar(a.ramp(z, (-.24, 1.), (.02, 0.)), c, 'f7d2a4'); c = a.kar(a.ramp(v, (.10, .7), (.24, 0.)), c, 'ffb27a'); c = a.kar(a.ramp(a.oyuk(.2), (.35, .8), (.9, 0.)), c, '5a0e06', 'MULTIPLY'); return dict(Base_Color=c, Normal=a.kab(v, -.45, .016, a.kab(a.gur(7, 5), .25, .03)))
    m = M('kabuk', kb, Roughness=.34, Coat_Weight=.45, Coat_Roughness=.14, Subsurface_Weight=.16, Subsurface_Scale=.05, Subsurface_Radius=(1., .3, .15)); si = et('2a1410', '0c0504', .22, 0., .7)
    def f(x, y, z, P):
        k = np.clip(-y / .5, -1, 1); d = eli(P, (0, 0, .04), (.70, .56, .36)); d = np.maximum(d, -(z + .24)); d = d - .012 * np.sin(x * 9) * np.sin(y * 8 + 1) * (z > 0); d = yumk(d, eli(P, (.26, .06, .20), (.24, .22, .13)), .10); d = yumk(d, eli(P, (-.26, .06, .20), (.24, .22, .13)), .10)
        for i in range(5):
            for s in (-1, 1): b = math.radians(-78 + i * 17); q = np.array([s * .80 * math.cos(b) if 0 else s * (.70 * math.cos(b * .62)), -.56 * math.sin(-b * .62) * 1.0, .02]); d = yumk(d, kap(P, q * .92, q * 1.10 + [0, 0, .015], .035), .035)
        return d
    T = [govde((1.02, .80, .46), .016, f, m, 3)]
    for s in (-1, 1):
        for i in range(4):
            a = math.radians(-14 + i * 24); d = np.array([s * math.cos(a), math.sin(a) * 1.0 - .10, 0]) * .86; k = np.array([s * .54, -.10 + .13 * i, -.08]); b = .92 + .06 * i * (i < 3); p1 = k + d * .30 * b + [0, 0, .24]; p2 = k + d * .60 * b + [0, 0, .06]; p3 = k + d * .78 * b + [0, 0, -.36]
            T += [tup([k, k + d * .12 + [0, 0, .11], p1], lambda t: .070 - .012 * t, m, 18, lambda a, t: 1 - .22 * np.abs(np.sin(a)), 30), kure_((.060, .060, .060), p1, m, 4), tup([p1, (p1 + p2) / 2 + [0, 0, .03], p2], lambda t: .056 - .014 * t, m, 18, None, 30), kure_((.044, .044, .044), p2, m, 4), tup([p2, (p2 + p3) / 2 + d * .04, p3], lambda t: .042 * (1 - .82 * t ** 1.4), m, 16, None, 40), tup([p3 - (p3 - p2) * .10, p3 - (p3 - p2) * .04, p3 + (p3 - p2) * .02], lambda t: .014 * (1 - .8 * t), si, 10, None, 10)]
        A, B, E = np.array([s * .50, -.40, .02]), np.array([s * .90, -.58, .18]), np.array([s * .84, -.70, .46]); T += [tup([A, (A + B) / 2 + [0, 0, .05], B], lambda t: .085 + .02 * t, m, 20, None, 30), kure_((.105,) * 3, B, m, 4), tup([B, (B + E) / 2 + [s * .05, 0, 0], E], lambda t: .085 + .02 * t, m, 20, None, 30)]
        buy = 1.06 if s < 0 else .94
        def el(x, y, z, P, s=s):
            d = eli(P, (0, 0, .17), (.215, .15, .25)); d = yumk(d, kap(P, (.10, 0, .30), (.17, 0, .50), .095), .08); d = yumk(d, kap(P, (.17, 0, .50), (.07, 0, .70), .052), .06)
            for q in ((.075, 0, .42), (.105, 0, .51), (.100, 0, .60)): d = yumk(d, eli(P, q, (.032,) * 3), .02)
            return d
        def pr(x, y, z, P):
            d = yumk(kap(P, (-.13, 0, .30), (-.20, 0, .50), .078), kap(P, (-.20, 0, .50), (-.055, 0, .69), .046), .06)
            for q in ((-.115, 0, .46), (-.125, 0, .55), (-.095, 0, .63)): d = yumk(d, eli(P, q, (.028,) * 3), .02)
            return d
        ucm = lambda p, q: tup([np.array(p), (np.array(p) + q) / 2 + [0, 0, .01], np.array(q)], lambda t: .046 * (1 - .75 * t), si, 14, None, 14)
        T.append(grup([govde((.40, .26, .86), .014, el, m, 3), govde((.36, .20, .82), .014, pr, m, 3), ucm((.088, 0, .685), (.035, 0, .765)), ucm((-.07, 0, .675), (-.012, 0, .745))], yer=E + [0, 0, -.02], don=(-8, s * -14, s * -18), olc=(s * -buy, buy, buy)))
        g = np.array([s * .20, -.50, .16]); u = np.array([s * .235, -.60, .43]); T += [tup([g, (g + u) / 2 + [0, -.02, 0], u], lambda t: .046 + .012 * t, m, 16, None, 24), kure_((.082, .078, .088), u + [0, 0, .04], M('goz_', Base_Color=(.012, .006, .005, 1), Roughness=.03, Coat_Weight=1., Coat_Roughness=.0)), kure_((.018, .01, .022), u + [-.028, -.074, .078], M('pr', Base_Color=(1, 1, 1, 1), Emission_Color=(1, 1, 1, 1), Emission_Strength=.8), 3), tup([(s * .09, -.55, .10), (s * .13, -.68, .24), (s * .10, -.76, .36)], lambda t: .011 * (1 - .7 * t), m, 8, None, 24)]
        T.append(tup([(s * .02, -.565, -.02), (s * .10, -.60, .01), (s * .19, -.565, .035)], lambda t: .030 * np.sin(np.pi * (.15 + .8 * t)) + .004, m, 14, None, 24))
    grup(T, don=(24, 0, -14)); return dict(yuks=.22, agx=False)
def res_turtle():
    """tanıtım sayfasındaki deniz kaplumbağası, yüzerken"""
    sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'model')); import deniz; o = deniz.kaplumbaga(); o.data.materials.clear(); ver(M('kap', lambda a: dict(Base_Color=a('Attribute', 0, attribute_name='Col')), Roughness=.32, Coat_Weight=.5, Coat_Roughness=.12), o); grup([o], don=(24, 16, -58)); return dict(yuks=.10, agx=False)
if __name__ == '__main__': cal({k: v for k, v in list(globals().items()) if k.startswith('res_')})
