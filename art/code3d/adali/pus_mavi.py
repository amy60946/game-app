"""Pus (sisten korkan bulut, gökkuşağı) ve Mavi (postacı martı)."""
from alan import *
from yuz import *
from kur import Model


def pus():
    """Bugünkü Pus'un aynısı: tombul beyaz bulut + gökkuşağı. Yeni: lüle lüle kıvrımlar, irisli göz, kapak, kaş, oynar ağız, iki küçük bulut kol, altta damla püskül."""
    m = Model('res_pus', 1.0); m.bone('body', (0, 0, .30)); F = Field((-.95, -.60, -.02), (.95, .60, 1.0), .0085)
    F.ell((0, 0, .42), (.50, .36, .36), .10)
    for x, y, z, r in ((-.50, .02, .33, .25), (.50, .02, .33, .25), (-.27, .02, .62, .26), (.24, .04, .64, .24), (0, .06, .70, .24), (-.68, .05, .25, .16), (.69, .05, .25, .165), (-.30, -.12, .22, .20), (.30, -.12, .22, .20), (0, -.10, .18, .20), (-.40, .22, .45, .22), (.40, .22, .45, .22), (0, .26, .50, .28)): F.ell((x, y, z), r, .045)
    F.ell((0, -.20, .44), (.33, .21, .23), .16)      # yüz düz ve geniş
    S = front(F)
    # lüle: yüzey yönünde sarmal kabartı, yüzde kaybolur
    c = A([(-.52, -.17, .34), (.54, -.16, .32), (-.28, -.18, .73), (.24, -.14, .75), (-.72, -.08, .24), (.73, -.08, .24), (-.50, .20, .42), (.48, .22, .44), (-.10, .42, .62), (.18, .42, .36), (-.24, .38, .30), (0, .02, .92)]); rs = A([.17, .17, .15, .14, .10, .10, .17, .17, .17, .16, .15, .15])

    def curl(v):
        o = np.zeros(len(v)); o2 = np.zeros(len(v))
        for q, r in zip(c, rs):
            d = v - q; u = q - A([0, 0, .42]); u /= np.linalg.norm(u); e = np.cross([0, 0, 1.], u); e /= np.linalg.norm(e) + 1e-9; g = np.cross(u, e); a, b = d @ e, d @ g; R = np.hypot(a, b); t = np.arctan2(b, a) * np.sign(q[0] + 1e-3); w = smooth(r, r * .75, np.linalg.norm(d, axis=1)) * smooth(.0, .2, R / r + .1)
            s = (R / r * 1.75 - t / (2 * np.pi)) % 1; groove = np.exp(-((s - .5) / .15) ** 2) * w * smooth(.05, .22, R / r); o = np.maximum(o, groove); o2 = np.maximum(o2, w * np.exp(-((s - .5) / .3) ** 2))
        face = smooth(.46, .36, np.hypot(v[:, 0] / 1.05, (v[:, 2] - .44) * 1.25)) * (v[:, 1] < 0); return o * (1 - face), o2 * (1 - face)

    def col(v, n):
        g, g2 = curl(v); q = mix(hexc('FFFFFF'), hexc('E9F3FC'), smooth(.75, .30, v[:, 2])); q = mix(q, hexc('B4CDEA'), .85 * smooth(.30, .02, v[:, 2] + .06 * (n[:, 2]))); q = mix(q, hexc('B3CBEC'), .62 * g); q = mix(q, hexc('CFE0F4'), .35 * fbm(v, .16, 3) ** 1.5)
        q = mix(q, hexc('FFE9DD'), .35 * smooth(.3, 1., n[:, 2]) * smooth(.4, .8, v[:, 2]))
        for x in (-1, 1): q = mix(q, hexc('FF9DA8'), .62 * smooth(.085, .02, np.hypot((v[:, 0] - x * .315), (v[:, 2] - .335) * 1.3)) * (v[:, 1] < 0))
        return q
    m.sdf('govde', 'body', F, col, 3600, lambda v, n: (lambda c: -.015 * c[0] + .006 * c[1])(curl(v)) + .004 * (fbm(v, .09, 1) - .5), w=.8, weights=lambda v: {'body': 1 - .8 * smooth(.40, .66, np.abs(v[:, 0])), 'puf_l': .8 * smooth(.40, .66, v[:, 0]), 'puf_r': .8 * smooth(.40, .66, -v[:, 0])})
    m.bone('puf_l', (.42, 0, .32)); m.bone('puf_r', (-.42, 0, .32))
    # gökkuşağı: arkadan çıkan şeritli yay
    B = ['F2565B', 'FF9B45', 'FFD84F', '66C96B', '4FA3E8', '8E6BD8']; m.bone('gokkusagi', (.30, .10, .62))
    def bow(nu, nv):
        th = np.linspace(np.radians(-12), np.radians(172), nu); V, C = [], []; prof = []
        R0, dr = .100, .0245; k = np.linspace(0, 1, nv)
        for t in th:
            for w_ in np.linspace(0, 2 * np.pi, nv, endpoint=False):
                a, b = np.cos(w_), np.sin(w_); rr = R0 + dr * 3 + dr * 3.05 * np.sign(a) * np.abs(a) ** .55; band = (rr - R0) / dr; bump = .006 * (np.abs(np.sin(np.pi * band)) ** .5); y = .034 * np.sign(b) * np.abs(b) ** .55 + bump * np.sign(b)
                V.append((.37 + rr * np.cos(t) * .95, .10 + y, .755 + rr * np.sin(t))); C.append(hexc(B[5 - int(np.clip(band, 0, 5.99))]))
        f = grid(nv, nu); u = grid_uv(nv, nu); V = A(V); f, u = vol(V, f, u); return V, f, u, A(C)
    m.surf('yay', 'gokkusagi', bow, (90, 96), (20, 16), w=1.0)
    face(m, S, x=.172, z=.470, r=.092, mz=.322, mw=.080, lid_c='F4F8FE', lid_e='C3D3EC', brow_c='9DB2D6', iris=('4C7FC4', '8FC0F0', '2B4A80'), by=.142, lip=('4A5A86', '7F90BE'), rm=.0105, tilt=5, open0=50)
    # iki küçük bulut kol
    m.bone('arm_l', (.38, -.20, .24)); H = Field((.28, -.52, .06), (.70, -.08, .42), .0055); H.ell((.43, -.25, .235), (.105, .09, .085), .03); H.ell((.52, -.31, .235), (.085, .08, .08), .04); H.ell((.575, -.33, .275), .05, .022); H.ell((.50, -.33, .305), .036, .02)
    m.sdf('kol', 'arm_l', H, lambda v, n: mix(hexc('FFFFFF'), hexc('C3D7EF'), smooth(.4, -.8, n[:, 2])), 460, w=1.2, mirror=True)
    m.bone('damla', (0, 0, .10)); D = Field((-.36, -.2, -.02), (.36, .2, .22), .0055)
    for x, z in ((-.22, .055), (0, .02), (.22, .055)): D.tube([(x, 0, z + .10, .012), (x, 0, z + .05, .024), (x, 0, z + .028, .028)], 6, .0)
    m.sdf('damlalar', 'damla', D, lambda v, n: mix(hexc('7FC4F2'), hexc('D9F1FF'), smooth(-.2, .9, n[:, 2] - n[:, 1] * .6)), 260)
    return m


def shell(F, t, *cuts):
    """Gövdeyi saran kumaş/kayış: yüzeyden t kadar dışarıda, verilen yarı uzaylarla sınırlı. cuts: fn(x, y, z) → uzaklık (içeride < 0)."""
    G = Field.__new__(Field); G.lo, G.h, G.n = F.lo, F.h, F.n; G.d = F.d - t
    for c in cuts: G.apply(lambda d, x, y, z: -((lambda a, b, k: np.minimum(a, b) - np.maximum(k - np.abs(a - b), 0) ** 2 / (4 * k))(-d, -c(x, y, z), .008)))
    return G


def scallop(v, nx, nz, c=0., amp=.006, ax=0):
    """Üst üste binen tüy sırası: (çıkma, kenar koyuluğu). Açı–yükseklik ızgarasında yarım daireler."""
    th = np.arctan2(v[:, 0] - ax, -(v[:, 1] - c)) / (2 * np.pi) * nx; q = v[:, 2] * nz; best = np.zeros(len(v)); edge = np.zeros(len(v))
    for k in (0, 1):
        j = np.floor(q) + k; a = th + .5 * (j % 2); fx = (a - np.floor(a) - .5) * 2; h = (j - q) + 1 - 1.0; h = j + 1 - q; dist = np.hypot(fx * .92, h / 1.65); inside = dist < 1; e = np.where(inside, dist, 0); new = inside & (edge == 0); best = np.where(new, .35 + .65 * dist ** 2.5, best); edge = np.where(new, e, edge)
    return amp * best, smooth(.80, .98, edge)


def mavi():
    m = Model('res_mavi', 1.15); m.bone('body', (0, .04, .34)); F = Field((-.40, -.42, .10), (.40, .50, .80), .0065)
    F.ell((0, .02, .40), (.245, .25, .235), .06); F.ell((0, -.085, .45), (.205, .195, .215), .08); F.ell((0, .20, .37), (.15, .19, .12), .10); F.tube([(0, .0, .56, .165), (0, -.01, .66, .135), (0, -.02, .74, .125)], 8, .08)
    for s in (1, -1): F.ell((s * .098, .02, .215), (.072, .08, .07), .035)
    S = front(F); grey, grey2, dark = hexc('9FB2C8'), hexc('7E94B0'), hexc('3B4663')

    def bdisp(v, n): a, e = scallop(v, 26, 15); return a * smooth(.70, .60, v[:, 2]) * .9 + .003 * (fbm(v, .05, 2) - .5)

    def bcol(v, n):
        a, e = scallop(v, 26, 15); q = mix(hexc('FFFFFF'), hexc('F0F4FA'), smooth(.5, .2, v[:, 2])); q = mix(q, hexc('BFCDE0'), .60 * e * smooth(.70, .58, v[:, 2])); back = smooth(-.02, .07, v[:, 1] + .05 * (n[:, 1])) * smooth(.30, .40, v[:, 2]) * smooth(.72, .64, v[:, 2]); return mix(mix(q, grey, back), grey2, .5 * e * back)
    m.sdf('govde', 'body', F, bcol, 1700, bdisp, w=.75)
    # baş
    m.bone('head', (0, -.01, .68)); H = Field((-.26, -.32, .58), (.26, .26, 1.08), .0055); H.ell((0, -.03, .83), (.168, .172, .170), .05); H.ell((0, -.02, .69), (.150, .148, .085), .07); H.ell((0, -.09, .775), (.125, .10, .085), .05)
    for x, y, z, r in ((0, .15, .80, .035), (.05, .145, .76, .03), (-.05, .145, .76, .03)): H.tube([(x * .6, y - .05, z, r), (x, y + .02, z - .015, r * .8), (x * 1.2, y + .055, z - .045, .006)], 6, .02)
    for i in range(16):
        t = i / 16 * 2 * np.pi; x, y = np.sin(t), -np.cos(t); H.tube([(x * .13, y * .13 - .015, .70, .034), (x * .162, y * .160 - .015, .655, .030), (x * .172, y * .170 - .015, .612, .006)], 5, .012)
    HS = front(H)
    def hcol(v, n):
        a, e = scallop(v, 20, 26, -.03); q = mix(hexc('FFFFFF'), hexc('D3DFEE'), smooth(.70, .615, v[:, 2]) * .8); q = mix(q, hexc('CBD7E8'), .30 * e * smooth(-.10, .02, v[:, 1]))
        for s in (1, -1): q = mix(q, hexc('FF9F97'), .55 * smooth(.045, .010, np.hypot(v[:, 0] - s * .118, (v[:, 2] - .765) * 1.2)) * (v[:, 1] < -.05))
        return q
    m.sdf('bas', 'head', H, hcol, 1300, lambda v, n: scallop(v, 20, 26, -.03, .0025)[0] * smooth(-.12, 0, v[:, 1]), w=1.25)
    face(m, HS, x=.082, z=.836, r=.060, mz=.7, mw=.05, lid_c='F3F6FB', lid_e='A9BAD2', brow_c='8FA3BF', iris=('9A5B22', 'E0A24A', '4E2A10'), by=.074, lip=None, rm=0, parent='head', out=.36, sink=.30, mouth_=False, tilt=7, bx=.004, weye=2.6, bw=.70, open0=56, brow_r=.0095, arch=.30)
    # gaga: üst başa bağlı, alt açılır
    U = Field((-.10, -.42, .70), (.10, -.10, .86), .0036); U.tube([(0, -.14, .782, .060), (0, -.215, .790, .050), (0, -.300, .782, .034), (0, -.342, .755, .017), (0, -.348, .735, .007)], 14, .0); U.apply(lambda d, x, y, z: np.maximum(d, (.757 - .35 * np.maximum(-.31 - y, 0) + .030 * smooth(-.24, -.14, y)) - z))
    def beak(v, n): q = mix(hexc('FFB52E'), hexc('F28A1C'), smooth(-.20, -.35, v[:, 1])); q = mix(q, hexc('FFD873'), .5 * smooth(.3, 1, n[:, 2])); q = mix(q, hexc('8A3B20'), .8 * smooth(.012, .006, np.hypot(np.abs(v[:, 0]) - .028, (v[:, 1] + .232)) * np.where(v[:, 2] > .79, 1, 9))); return mix(q, hexc('8E2F2A'), smooth(-.6, -.9, n[:, 2]))
    m.sdf('gaga', 'head', U, beak, 520, w=1.2)
    m.bone('beak_low', (0, -.13, .757), 'head'); Lw = Field((-.09, -.36, .69), (.09, -.08, .78), .0036); Lw.tube([(0, -.13, .757, .052), (0, -.21, .757, .043), (0, -.28, .757, .027), (0, -.318, .757, .010)], 12, .0); Lw.apply(lambda d, x, y, z: np.maximum(d, z - .7555 - .030 * smooth(-.24, -.14, y)))
    m.sdf('altgaga', 'beak_low', Lw, lambda v, n: mix(mix(mix(hexc('FFA927'), hexc('F28A1C'), smooth(-.18, -.30, v[:, 1])), hexc('E2452F'), .85 * smooth(.020, .012, np.hypot(v[:, 1] + .272, (v[:, 2] - .738) * 1.2))), mix(hexc('7A1F28'), hexc('F07C82'), smooth(.030, .016, np.hypot(v[:, 0], (v[:, 1] + .20) * .40))), smooth(.55, .8, n[:, 2])), 320, w=1.2)
    cap(m); wings(m, grey, grey2, dark); bag(m, F)
    # kuyruk
    m.bone('tail', (0, .30, .37)); T = Field((-.24, .20, .22), (.24, .68, .46), .0055)
    for i in range(-2, 3): T.tube([(i * .022, .26, .365, .034), (i * .055, .42, .345 - abs(i) * .008, .046), (i * .080, .565 - abs(i) * .022, .325 - abs(i) * .012, .028), (i * .084, .60 - abs(i) * .024, .32 - abs(i) * .012, .008)], 10, .004, flat=((0, 0, 1), .30))
    m.sdf('kuyruk', 'tail', T, lambda v, n: mix(mix(hexc('FFFFFF'), hexc('B7C6DB'), smooth(.0, -.9, n[:, 2]) * .7), dark, smooth(.50, .53, v[:, 1] + .02 * np.abs(v[:, 0] / .08))), 460, w=.7)
    # bacak + perdeli ayak
    m.bone('leg_l', (.098, .03, .22)); L = Field((.05, -.06, .02), (.15, .10, .25), .0036); L.tube([(.098, .03, .23, .026), (.098, .045, .14, .0185), (.098, .02, .045, .018)], 8, .0); L.ell((.098, .045, .135), .023, .012); org = lambda v, n: mix(mix(hexc('F59A2A'), hexc('D9701A'), .55 * smooth(.45, .5, np.abs((v[:, 2] * 38) % 1 - .5))), hexc('FFC868'), .4 * smooth(.2, 1, n[:, 2]))
    m.sdf('bacak', 'leg_l', L, org, 170, w=.7, mirror=True)
    m.bone('foot_l', (.098, .02, .045), 'leg_l'); G = Field((-.01, -.18, -.01), (.21, .10, .085), .0036); G.ell((.098, .02, .038), (.027, .032, .030), .012)
    for a in (-24, 0, 24): t = np.radians(a); G.tube([(.098, .02, .032, .021), (.098 + np.sin(t) * .08, .02 - np.cos(t) * .08, .022, .018), (.098 + np.sin(t) * .15, .02 - np.cos(t) * .15, .017, .017)], 6, .012)
    G.tube([(.098, .02, .030, .016), (.098, .075, .018, .012)], 0, .012)
    G.apply(lambda d, x, y, z: np.minimum(d, np.maximum(np.maximum(np.hypot(x - .098, y - .02) - (.128 - .018 * np.cos(np.arctan2(x - .098, .02 - y) * 15)), np.abs(np.arctan2(x - .098, .02 - y)) * .1 - .046), np.abs(z - .016) - .0065)))
    m.sdf('ayak', 'foot_l', G, lambda v, n: mix(mix(hexc('F59A2A'), hexc('FFC05A'), smooth(.4, 1, n[:, 2])), hexc('D9701A'), .35 * smooth(.016, .006, v[:, 2])), 520, w=.8, mirror=True)
    return m


def cap(m):
    """Postacı kasketi: tepe, kuşak, siperlik, altın zarf rozeti."""
    m.bone('hat', (0, .02, .95), 'head'); R = rot(-9); F = Field((-.26, -.30, .86), (.26, .28, 1.19), .0055); o = A([0, .0, .945])
    def tf(x, y, z): Y, Z = y - o[1], z - o[2]; return x, R[1, 1] * Y + R[2, 1] * Z, R[1, 2] * Y + R[2, 2] * Z
    def f(d, x, y, z):
        X, Y, Z = tf(x, y, z); r = np.hypot(X, Y); band = np.maximum(np.abs(r - .148) - .013, np.abs(Z - .022) - .030); q = np.sqrt((r / .185) ** 2 + ((Z - .100) / .058) ** 2); crown = (q - 1) * .062; mid = np.maximum(r - .150 - (Z - .04) * .6, np.abs(Z - .07) - .035); a = np.minimum(crown, mid); k = .02; a = np.minimum(a, mid) ; top = np.minimum(a, np.maximum(r - .150, np.abs(Z - .03) - .034))
        vis = np.maximum(np.hypot(X, Y + .075) - .150, np.maximum(Y + .070, np.abs(Z + .012 + .30 * (-(Y + .10)) - .0) - .0085)); return np.minimum(np.minimum(top, band) - .004, vis - .003)
    F.apply(f)
    def col(v, n):
        X, Y, Z = tf(*v.T); r = np.hypot(X, Y); q = mix(hexc('2F6FC4'), hexc('4E93E0'), smooth(.06, .16, Z)); q = mix(q, hexc('245AA6'), .35 * fbm(v, .012, 5)); q = mix(q, hexc('9CC4F2'), .8 * smooth(.004, .0015, np.abs(r - .178)) * (Z > .10)); q = mix(q, hexc('1E3358'), smooth(.050, .046, Z) * (r < .18)); q = mix(q, hexc('F2B632'), smooth(.006, .003, np.abs(Z - .012)) * (r > .15) * (r < .175) * (Y < .0)); vis = (Y < -.085) & (Z < .035) & (r > .166); return np.where(vis[:, None], mix(hexc('182846'), hexc('3C578A'), smooth(.3, 1, n[:, 2])), q)
    m.sdf('kasket', 'hat', F, col, 1000, w=1.)
    B = Field((-.05, -.25, .93), (.05, -.12, 1.06), .0028); c = o + R @ A([0, -.176, .062]); B.ell(c, (.036, .016, .036), 0, R); m.sdf('rozet', 'hat', B, lambda v, n: rozet((v - c) @ R), 150, w=2.2, shade=.3)


def rozet(p):
    x, z = p[:, 0], p[:, 2]; q = mix(hexc('F6B52B'), hexc('FFE08A'), smooth(-.03, .03, z)); r = np.hypot(x, z); q = mix(q, hexc('B9741A'), smooth(.029, .032, r)); env = (np.abs(x) < .019) & (np.abs(z) < .0135); line = np.abs(z - .0135 + (.019 - np.abs(x)) * .72) < .0022; q = np.where(env[:, None], hexc('FFFBEF'), q); return np.where((env & line)[:, None], hexc('C98A2A'), q)


def wings(m, grey, grey2, dark):
    def feather(v, n, tip, along):
        top = smooth(-.25, .25, n[:, 2]); q = mix(hexc('F4F7FC'), grey, top); q = mix(q, grey2, .35 * smooth(.35, .8, along) * top); q = mix(q, dark, smooth(.80, .87, tip)); return q
    # kapalı kanat: gövdenin yanında, kuyruğa doğru üst üste tüyler
    m.bone('fold_l', (.20, -.03, .555)); K = Field((.06, -.20, .16), (.36, .62, .66), .0055); f = (1, -.12, .28)
    K.ell((.232, .02, .47), (.050, .165, .135), .03, rot(rx=-18))
    for i in range(6): t = i / 5; K.tube([(.238, .02 + t * .03, .50 - t * .17, .040), (.250 - t * .008, .20, .42 - t * .13, .048), (.200 - t * .02, .42 - t * .13, .345 - t * .075, .036), (.168 - t * .01, .53 - t * .21, .31 - t * .055, .008)], 12, .003, flat=(f, .34))
    for i in range(5): t = i / 4; K.tube([(.255, -.08 + t * .02, .55 - t * .13, .034), (.283, .05, .50 - t * .13, .043), (.275, .15 - t * .03, .455 - t * .11, .010)], 8, .003, flat=(f, .36))
    m.sdf('kapali', 'fold_l', K, lambda v, n: mix(mix(mix(grey, hexc('C6D3E3'), smooth(.42, .60, v[:, 2])), grey2, .55 * fbm(v, .05, 4) * smooth(.0, .3, v[:, 1])), dark, smooth(.36, .42, v[:, 1] + .25 * (v[:, 2] - .30))), 900, w=.8, mirror=True, shade=.35)
    # açık kanat: omuz–bilek ve bilek–uç iki parça
    z = .565; m.bone('wing_l', (.165, .0, z)); W = Field((.08, -.12, .48), (.60, .40, .66), .0055); fl = ((0, 0, 1), .24); W.tube([(.13, .0, z, .052), (.32, -.045, z + .015, .046), (.52, -.03, z + .01, .040)], 10, .01)
    for i in range(6): t = i / 5; x = .16 + t * .34; W.tube([(x, 0, z, .042), (x + .012, .14, z - .004, .050), (x + .03, .30 - .03 * t, z - .012, .036), (x + .034, .335 - .03 * t, z - .014, .009)], 9, .003, flat=fl)
    for i in range(6): t = i / 5; x = .15 + t * .34; W.tube([(x, -.02, z + .022, .036), (x + .012, .09, z + .024, .042), (x + .018, .155, z + .016, .010)], 7, .003, flat=((0, 0, 1), .30))
    m.sdf('ickanat', 'wing_l', W, lambda v, n: mix(feather(v, n, v[:, 1] * 0, v[:, 1] / .3), hexc('FFFFFF'), smooth(.27, .31, v[:, 1])), 900, w=.6, mirror=True, shade=.35)
    m.bone('wing2_l', (.50, -.03, z + .01), 'wing_l'); O = Field((.40, -.14, .48), (1.12, .42, .66), .0055); O.tube([(.48, -.03, z + .01, .042), (.60, -.045, z + .010, .036), (.70, -.03, z + .006, .020)], 8, .01)
    for i in range(7): t = i / 6; a = np.radians(78 - t * 74); q = A([.50 + t * .13, -.012 - t * .012]); d = A([np.cos(a), np.sin(a)]); ln = .30 + .10 * np.sin(t * 2.4); O.tube([(*q, z + .008, .036), (*(q + d * ln * .5), z + .002 - .002 * i, .043), (*(q + d * ln * .92), z - .010, .028), (*(q + d * ln), z - .012, .008)], 9, .002, flat=fl)
    for i in range(4): t = i / 3; a = np.radians(80 - t * 60); q = A([.49 + t * .10, -.02]); d = A([np.cos(a), np.sin(a)]); O.tube([(*q, z + .026, .034), (*(q + d * .09), z + .024, .038), (*(q + d * .15), z + .014, .009)], 6, .003, flat=((0, 0, 1), .3))
    def oc(v, n): q = v[:, :2] - A([.52, -.02]); r = np.linalg.norm(q, axis=1); a = np.degrees(np.arctan2(q[:, 1], q[:, 0])); lim = .30 + .06 * np.sin(np.clip((78 - a) / 74, 0, 1) * 2.4); return mix(feather(v, n, r / lim * .92, r / lim), hexc('FFFFFF'), smooth(.020, .013, np.abs(r - lim * 1.10)) * (a < 60))
    m.sdf('diskanat', 'wing2_l', O, oc, 900, w=.7, mirror=True)


def bag(m, F):
    """Çapraz kayış (gövdeyi sarar) + mektup çantası."""
    n = A([.72, .06, .69]); n = n / np.linalg.norm(n); c = n @ A([0, -.2, .455]); lea, lea2 = hexc('9A5A2E'), hexc('6E3B1C'); G = shell(F, .013, lambda x, y, z: np.abs(n[0] * x + n[1] * y + n[2] * z - c) - .021, lambda x, y, z: z - .66)
    stitch = lambda v: smooth(.0035, .002, np.abs(np.abs(v @ n - c) - .0145)) * (((v[:, 0] - v[:, 2]) * 42 % 1) < .55)
    m.sdf('kayis', 'body', G, lambda v, q: mix(mix(lea, lea2, .5 * fbm(v, .02, 8)), hexc('EBC38A'), stitch(v)), 760, w=.8)
    m.bone('bag', (.165, -.190, .37)); B = Field((.0, -.36, .15), (.36, -.04, .43), .0042); R = rot(0, 0, 38) @ rot(8, 0, 0); o = A([.166, -.196, .270]); box = lambda p, h, r: np.linalg.norm(np.maximum(np.abs(p) - (A(h) - r), 0), axis=-1) + np.minimum((np.abs(p) - (A(h) - r)).max(-1), 0) - r
    P = np.stack(np.meshgrid(*[B.lo[k] + np.arange(B.n[k]) * B.h for k in range(3)], indexing='ij'), -1) - o; P = P @ R
    B.d = np.minimum(np.minimum(box(P, (.092, .036, .072), .020), box(P - A([0, -.012, .030]), (.097, .034, .048), .018)), box(P - A([-.018, .004, .085]), (.060, .006, .045), .003)).astype(np.float32); B.d = np.minimum(B.d, box(P - A([.030, .012, .075]), (.052, .005, .045), .003)).astype(np.float32)
    def col(v, nn):
        p = (v - o) @ R; q = mix(lea, lea2, .55 * fbm(v, .025, 9)); flap = p[:, 2] > -.016; q = mix(q, hexc('B8703A'), .75 * flap); q = mix(q, lea2, smooth(.006, .002, np.abs(p[:, 2] + .017)) * (p[:, 1] < -.03)); q = mix(q, hexc('EBC38A'), smooth(.0035, .002, np.abs(p[:, 2] + .006)) * ((p[:, 0] * 75 % 1) < .55) * (p[:, 1] < -.03)); b = np.maximum(np.abs(p[:, 0]) - .012, np.abs(p[:, 2] + .012) - .014) < 0; q = np.where((b & (p[:, 1] < -.035))[:, None], hexc('F2B632'), q)
        let = p[:, 2] > .078; k = np.where((p[:, 1] < .008)[:, None], hexc('FFF6E3'), hexc('BFE0F7')); k = mix(k, hexc('E4574F'), smooth(.0065, .005, np.hypot(p[:, 0] + .018, p[:, 2] - .104)) * (p[:, 1] < .002)); return np.where(let[:, None], k, q)
    m.sdf('canta', 'bag', B, col, 520, w=1.)


def face(m, S, x, z, r, mz, mw, lid_c, lid_e, brow_c, iris, by, lip, rm, tilt=-8, parent='body', out=.13, sink=.35, mouth_=True, gul=.24, ac=0., open0=40, brow_r=None, bw=1.05, pupil=.60, low=True, up=.02, mh=.42, bx=.0, weye=2.2, arch=.0):
    """Ortak yüz: göz + üst/alt kapak + kaş + ağız. Kemikler: eye_*, lid_*, low_*, brow_*, mouth."""
    c = A([x, float(S(x, z)) + r * sink, z]); m.goz = dict(c=c, r=r, out=out, up=up, iris=iris); m.bone('eye_l', c, parent); m.bone('eye_r', c * [-1, 1, 1], parent)
    m.surf('goz', 'eye_l', lambda a, b: eye(c, r, a, b, *iris[:2], rim=iris[2], out=out, pupil=pupil, up=up), (120, 72), (22, 9), w=weye, mirror=True, shade=.25)
    m.bone('lid_l', c, parent); m.bone('lid_r', c * [-1, 1, 1], parent); m.surf('kapak', 'lid_l', lambda a, b: lid(c, r, a, b, lid_c, lid_e, open0, out=out, tilt=tilt, up=up), (48, 36), (15, 8), w=1., mirror=True, shade=0)
    if low: m.bone('low_l', c, parent); m.bone('low_r', c * [-1, 1, 1], parent); m.surf('altkapak', 'low_l', lambda a, b: lid(c, r, a, b, lid_c, lid_e, 58, 150, out=out, lower=True, tilt=0, up=up), (48, 30), (13, 7), w=.8, mirror=True, shade=0)
    if brow_c:
        q = (x + bx, z + by); br = brow_r or r * .20; pts = [(q[0] - r * bw * .85, q[1] - r * (.10 - arch)), (q[0], q[1] + r * .16), (q[0] + r * bw, q[1] - r * .14)]
        m.bone('brow_l', (q[0], float(S(q[0], q[1])), q[1]), parent); m.bone('brow_r', (-q[0], float(S(q[0], q[1])), q[1]), parent); m.surf('kas', 'brow_l', lambda a, b: brow(pts, br, S, a, b, brow_c), (24, 40), (7, 8), w=.8, mirror=True, shade=0)
    if mouth_:
        m.bone('mouth', (0, float(S(0, mz)), mz), parent); g = lambda md: (lambda a: mouth((0, mz), mw, S, a, rm, gul, ac, *lip, h=mh, mood=md)); m.surf('agiz', 'mouth', g(''), (240,), (30,), w=1.5, area=(2 * mw) * mw * 1.4, shapes={k: g(k) for k in ('sevinc', 'uzgun', 'saskin', 'ac')}, shade=0)
