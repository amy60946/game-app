"""Kıskaç (dükkâncı keşiş yengeci) ve Tosbi Dede (köprü bekçisi kaplumbağa)."""
from alan import *
from yuz import *
from kur import Model
from pus_mavi import face, shell


def ring(c, R, r, ax=1, sq=1.):
    """Halka: ax eksenine dik düzlemde."""
    o = [i for i in range(3) if i != ax]
    def f(d, x, y, z): p = [x - c[0], y - c[1], z - c[2]]; return np.minimum(d, np.sqrt((np.hypot(p[o[0]], p[o[1]] / sq) - R) ** 2 + p[ax] ** 2) - r)
    return f


def kiskac():
    m = Model('res_kiskac', 1.25); m.bone('body', (0, -.02, .30)); red, red2, cream = hexc('EE5247'), hexc('B92C32'), hexc('FFDDB4')
    F = Field((-.32, -.40, .10), (.32, .22, .90), .006); F.ell((0, -.05, .34), (.225, .185, .20), .06); F.ell((0, -.10, .50), (.215, .165, .135), .07)
    for s in (1, -1): F.tube([(s * .085, -.10, .56, .044), (s * .098, -.135, .66, .046), (s * .102, -.150, .725, .060)], 8, .03); F.ell((s * .102, -.150, .735), (.070, .062, .070), .02)
    S = front(F)
    def bcol(v, n):
        q = mix(red, red2, smooth(.45, .12, v[:, 2]) * .8); q = mix(q, hexc('FF8A6E'), .55 * smooth(.2, 1, n[:, 2])); d, r = spots(v, .035, 3, .55); q = mix(q, hexc('FFB19A'), .55 * smooth(.30, .20, d) * (v[:, 1] > -.12)); k = np.hypot(v[:, 0] / .165, (v[:, 2] - .44) / .125); q = mix(q, cream, smooth(1.06, .96, k) * (v[:, 1] < -.05))
        for s in (1, -1): q = mix(q, hexc('FF8F7E'), .65 * smooth(.040, .012, np.hypot(v[:, 0] - s * .125, (v[:, 2] - .455) * 1.2)) * (v[:, 1] < -.05))
        return q
    m.sdf('govde', 'body', F, bcol, 1500, lambda v, n: .005 * (fbm(v, .03, 2) - .5) + .003 * smooth(.30, .15, spots(v, .035, 3, .55)[0]) * (v[:, 1] > -.12))
    m.bone('head', (0, -.10, .52))
    face(m, S, x=.102, z=.738, r=.060, mz=.460, mw=.062, lid_c='E2483F', lid_e='A82A30', brow_c='8E2229', iris=('6B4A24', 'C99548', '3A2411'), by=.082, lip=('A8322F', 'F0897A'), rm=.0085, sink=.62, out=.06, tilt=3, open0=52, bw=.85, gul=.30, parent='body')
    # tulum + cep + askı
    G = shell(F, .013, lambda x, y, z: z - (.385 - .02 * np.cos(x * 9)), lambda x, y, z: .155 - z); G2 = shell(F, .012, lambda x, y, z: np.abs(np.abs(x) - .150 + (z - .38) * .10) - .020, lambda x, y, z: z - .62, lambda x, y, z: .34 - z); G.d = np.minimum(G.d, G2.d)
    ty = float(S(0, .27)); P = lambda v: (np.abs(v[:, 0]) - .068, np.abs(v[:, 2] - .275) - .048)
    def tcol(v, n): a, b = P(v); e = np.maximum(a, b); q = mix(hexc('D92F3C'), hexc('A81C2E'), .5 * fbm(v, .012, 6) + .3 * smooth(.3, .16, v[:, 2])); fr = v[:, 1] < 0; q = mix(q, hexc('FFD9A8'), smooth(.0032, .0018, np.abs(e + .006)) * fr * ((v[:, 0] + v[:, 2]) * 60 % 1 < .6)); q = mix(q, hexc('8C1626'), .8 * smooth(.0035, .001, np.abs(e)) * fr); return mix(q, hexc('F6C04A'), smooth(.0145, .0125, np.hypot(np.abs(v[:, 0]) - .148, v[:, 2] - .372)) * fr)
    m.sdf('tulum', 'body', G, tcol, 900, lambda v, n: .007 * smooth(.003, -.003, np.maximum(*P(v))) * (v[:, 1] < 0), w=.9)
    # kabuk: sarmal + çizgili tente
    m.bone('shell', (0, .06, .42)); K = Field((-.46, -.30, .22), (.50, .60, 1.28), .0085); K.ell((0, .12, .66), (.355, .33, .36), .05); K.ell((.07, .26, .92), (.245, .24, .22), .03); K.ell((.135, .33, 1.055), (.160, .160, .145), .02); K.ell((.185, .37, 1.155), (.090, .09, .085), .015); K.ell((.215, .385, 1.215), .042, .015); K.ell((0, -.26, .60), (.275, .36, .30), .03, cut=True)
    def kc(v): a = np.arctan2(v[:, 0] - .10 * smooth(.6, 1.1, v[:, 2]), v[:, 2] - .62 - .9 * np.maximum(v[:, 1], 0)); u = (a / (2 * np.pi) * 14 + v[:, 1] * 2.2) % 2; return u, np.linalg.norm((v - A([0, -.26, .60])) / A([.275, .36, .30]), axis=1)
    def kcol(v, n): u, i = kc(v); q = mix(hexc('FBFBF7'), hexc('4C8FE0'), smooth(.96, 1.04, u) * smooth(2.0, 1.94, u)); q = mix(q, hexc('2C61AE'), .45 * smooth(.05, .0, np.minimum(np.abs(u - 1), np.minimum(u, 2 - u)))); q = mix(q, hexc('C9B79A'), .35 * fbm(v, .10, 4) ** 2 * 2 * smooth(.9, .3, v[:, 2])); return mix(q, mix(hexc('F7C9A6'), hexc('8A5560'), smooth(-.12, .16, v[:, 1])), smooth(1.10, 1.03, i))
    m.sdf('kabuk', 'shell', K, kcol, 1700, lambda v, n: .006 * np.sin(np.linalg.norm(v - A([.1, .3, .95]), axis=1) * 90) * smooth(1.05, 1.2, kc(v)[1]), w=.75)
    def tente(nu, nv):
        th = np.radians(np.linspace(-14, 194, nv)); N = 9; h = nu // 2; s = np.r_[np.linspace(0, 1, h), np.linspace(1, 0, nu - h)]; lay = np.r_[np.zeros(h), np.ones(nu - h)]; V, C = [], []
        for t in th:
            k = (np.degrees(t) + 14) / 208 * N; sc = .78 + .22 * np.sqrt(np.clip(1 - (2 * (k % 1) - 1) ** 2, 0, 1)); q = s * sc; r = .305 + .085 * q - .012 * lay + .012 * np.sin(np.pi * (k % 1)) * (1 - lay); y = -.085 - .235 * q ** 1.05 + .010 * lay; z = .655 + r * np.sin(t) * 1.02 - .055 * q ** 2 + .0 * q; V.append(np.stack([r * np.cos(t) * 1.10, y, z], 1)); c = hexc('4C8FE0') if int(min(k, N - .01)) % 2 else hexc('FFFDF6'); C.append(mix(np.tile(c, (nu, 1)), c * .72, .55 * smooth(.80, .98, q / sc * .999) * (np.abs(q / sc - .90) < .025) + .45 * lay))
        V = np.vstack(V); f = grid(nu, nv); f, u = vol(V, f, grid_uv(nu, nv)); return V, f, u, np.vstack(C)
    m.surf('tente', 'shell', tente, (40, 280), (8, 55), w=1.)
    # kol + kıskaç
    m.bone('arm_l', (.205, -.07, .42)); L = Field((.14, -.26, .24), (.50, .06, .50), .005); L.tube([(.195, -.07, .42, .046), (.285, -.10, .365, .050), (.330, -.125, .34, .040)], 8, .0); m.sdf('kol', 'arm_l', L, lambda v, n: mix(mix(red, red2, smooth(.3, -.8, n[:, 2])), hexc('FFB19A'), .5 * smooth(.3, .2, spots(v, .03, 5, .6)[0])), 260, mirror=True)
    m.bone('claw_l', (.330, -.125, .34), 'arm_l'); C = Field((.24, -.36, .22), (.60, .0, .66), .0055); C.ell((.385, -.165, .375), (.095, .075, .100), .03); C.tube([(.42, -.165, .42, .070), (.470, -.170, .51, .050), (.455, -.175, .585, .010)], 8, .03)
    def ccol(v, n): q = mix(red, red2, smooth(.42, .28, v[:, 2])); q = mix(q, hexc('FF9A82'), .5 * smooth(.2, 1, n[:, 2])); q = mix(q, hexc('FFB19A'), .6 * smooth(.3, .2, spots(v, .036, 9, .6)[0])); return mix(q, hexc('FFE2C2'), smooth(.53, .575, v[:, 2]))
    m.sdf('kiskac', 'claw_l', C, ccol, 420, lambda v, n: .004 * smooth(.3, .15, spots(v, .036, 9, .6)[0]), mirror=True)
    m.bone('fing_l', (.345, -.165, .435), 'claw_l'); D = Field((.26, -.28, .38), (.44, -.05, .62), .005); D.tube([(.345, -.165, .435, .044), (.325, -.172, .50, .036), (.365, -.178, .565, .009)], 8, .0); m.sdf('parmak', 'fing_l', D, ccol, 200, mirror=True)
    # bacaklar: üç çift
    for i, (b, y, dy, r) in enumerate((('leg', -.12, -.10, .034), ('mid', -.01, -.01, .036), ('back', .10, .09, .034))):
        m.bone(b + '_l', (.150, y, .215)); X = Field((.08, y - .22, -.01), (.44, y + .22, .30), .005); X.tube([(.14, y, .215, r), (.245, y + dy * .6, .215, r), (.305, y + dy, .12, r * .82), (.325, y + dy * 1.2, .008, .010)], 14, .0)
        m.sdf('bacak%d' % i, b + '_l', X, lambda v, n: mix(mix(red, red2, smooth(.2, -.8, n[:, 2])), hexc('FFE2C2'), smooth(.055, .03, v[:, 2])), 200, w=.7, mirror=True)
    # sepet: kabuğun yanında asılı
    m.bone('basket', (.40, .06, .50), 'shell'); B = Field((.27, -.10, .20), (.57, .22, .56), .0045); o = A([.42, .06, .0])
    def sepet(d, x, y, z): X, Y = x - o[0], y - o[1]; r = np.hypot(X, Y); R = .088 + (z - .24) * .20; b = np.maximum(r - R, np.abs(z - .305) - .065); ic = np.maximum(r - R + .014, .262 - z); b = np.maximum(b, -ic); rim = np.sqrt((r - .108) ** 2 + (z - .370) ** 2) - .013; han = np.maximum(np.sqrt((np.hypot(X, (z - .37) * .82) - .106) ** 2 + Y ** 2) - .010, .365 - z); return np.minimum(np.minimum(b, rim), han)
    B.apply(sepet); wv = lambda v: (np.arctan2(v[:, 0] - o[0], v[:, 1] - o[1]) / (2 * np.pi) * 22, v[:, 2] * 62); ww = lambda v: np.abs(np.sin(np.pi * wv(v)[0]) * np.sin(np.pi * (wv(v)[1] + .5 * (np.floor(wv(v)[0]) % 2))))
    m.sdf('sepet', 'basket', B, lambda v, n: mix(hexc('8A5426'), hexc('E0A860'), smooth(.05, .6, ww(v))), 560, lambda v, n: .005 * ww(v), w=.8)
    E = Field((.30, -.05, .28), (.54, .18, .50), .0045); E.ell((.395, .045, .375), (.045, .042, .062), .0, rot(0, 24)); E.ell((.455, .075, .365), (.040, .040, .055), .008, rot(0, -20)); E.ell((.42, .02, .425), (.032, .03, .012), .004); E.tube([(.42, .02, .425, .010), (.425, .02, .455, .007)], 0, .004)
    m.sdf('patlican', 'basket', E, lambda v, n: mix(mix(hexc('6D3BB0'), hexc('A876E4'), smooth(.2, 1, n[:, 2])), hexc('5DB24E'), smooth(.408, .414, v[:, 2])), 260, w=.8)
    return m


def tosbi():
    """Tosbi Dede: köprünün yaşlı bekçisi. Gözlük, atkı, sakal, deniz dalından baston."""
    m = Model('res_tosbi', 1.15); m.bone('body', (0, .0, .34)); g, g2, g3, cream = hexc('8CCB8E'), hexc('4F9A6E'), hexc('C6E8AE'), hexc('F3E2AC'); gold = hexc('E5AE3A')
    def skin(v, n, k=1.): q = mix(g, g2, .75 * smooth(.15, -.9, n[:, 2])); d, r = spots(v, .055, 11, .7); q = mix(q, g2, .50 * k * smooth(.34, .24, d) * smooth(-.4, .5, n[:, 2] + n[:, 1])); return mix(q, g3, .45 * fbm(v, .10, 3) ** 1.5)
    wr = lambda v, n: .0035 * (fbm(v, .022, 4) - .5)
    F = Field((-.34, -.32, .08), (.34, .30, .82), .0065); F.ell((0, -.01, .40), (.235, .195, .265), .05); F.tube([(0, -.01, .58, .11), (0, -.03, .74, .10)], 5, .06); fr = lambda v: smooth(1.04, .96, np.hypot(v[:, 0] / (.165 + .02 * np.cos(v[:, 2] * 14)), (v[:, 2] - .40) / .235)) * (v[:, 1] < 0)
    seg = lambda v: np.minimum(np.abs(((v[:, 2] - .19) / .092) % 1 - .5) * -1 + .5, np.abs(v[:, 0]) * 9)
    m.sdf('govde', 'body', F, lambda v, n: mix(skin(v, n), mix(mix(cream, hexc('DDBB72'), .6 * fbm(v, .05, 7)), hexc('A97F42'), .8 * smooth(.07, .02, seg(v))), fr(v)), 900, lambda v, n: fr(v) * (.008 - .007 * smooth(.09, .0, seg(v))) + wr(v, n), w=.85)
    # kabuk
    m.bone('shell', (0, .12, .44)); K = Field((-.42, -.10, .06), (.42, .46, .92), .0075); K.ell((0, .13, .455), (.325, .235, .345), .0); K.apply(lambda d, x, y, z: np.maximum(d, .045 + .0 * z - y - 0.0)); K.apply(lambda d, x, y, z: np.minimum(d, np.sqrt((np.sqrt((x / .330) ** 2 + ((z - .455) / .350) ** 2) - 1) ** 2 * .11 + (y - .065) ** 2) - .034))
    cs = A([(0, .47), (0, .69), (0, .25), (.17, .585), (-.17, .585), (.17, .355), (-.17, .355), (.29, .47), (-.29, .47), (.115, .80), (-.115, .80), (.115, .14), (-.115, .14)])
    def scute(v): d = np.sort(np.linalg.norm(v[:, None, [0, 2]] - cs[None], axis=2), axis=1); return d[:, 1] - d[:, 0], d[:, 0]
    def scol(v, n): e, d = scute(v); q = mix(hexc('A5743C'), hexc('D9A65A'), smooth(.13, .02, d)); q = mix(q, hexc('7D5229'), .5 * smooth(.35, .7, np.abs(np.sin(d * 95))) * smooth(.02, .05, e)); q = mix(q, hexc('5C3A22'), smooth(.022, .008, e)); q = mix(q, hexc('6FA85A'), .55 * smooth(.55, .75, fbm(v, .08, 21)) * smooth(.0, .8, n[:, 2])); rim = v[:, 1] < .098; return np.where(rim[:, None], mix(hexc('C48B47'), hexc('7D5229'), smooth(.42, .5, np.abs((np.arctan2(v[:, 0], v[:, 2] - .455) / (2 * np.pi) * 22) % 1 - .5))), q)
    m.sdf('kabuk', 'shell', K, scol, 1500, lambda v, n: np.where(v[:, 1] > .098, .014 * smooth(.0, .035, scute(v)[0]) + .003 * np.sin(scute(v)[1] * 95), 0), w=.7)
    # baş
    m.bone('head', (0, -.03, .74)); H = Field((-.29, -.42, .64), (.29, .20, 1.17), .006); H.ell((0, -.06, .945), (.205, .195, .190), .05); H.ell((0, -.19, .845), (.170, .130, .105), .07); H.ell((0, -.08, .80), (.15, .14, .09), .05)
    HS = front(H)
    def hcol(v, n):
        q = skin(v, n); q = mix(q, g3, .7 * smooth(.88, .80, v[:, 2]) * (v[:, 1] < -.1))
        for s in (1, -1): q = mix(q, hexc('FF9C93'), .55 * smooth(.050, .014, np.hypot(v[:, 0] - s * .150, (v[:, 2] - .850) * 1.2)) * (v[:, 1] < -.08)); q = mix(q, hexc('2F6B4F'), smooth(.0095, .006, np.hypot(v[:, 0] - s * .026, (v[:, 2] - .893) * 1.3)) * (v[:, 1] < -.2))
        w = np.abs(np.sin((v[:, 2] - 1.06) * 150 + 6 * v[:, 0] ** 2)) ** 12 * smooth(1.05, 1.07, v[:, 2]) * smooth(1.115, 1.095, v[:, 2]) * smooth(.10, .06, np.abs(v[:, 0])) * (v[:, 1] < 0); return mix(q, g2, .55 * w)
    m.sdf('bas', 'head', H, hcol, 1200, wr, w=1.1)
    face(m, HS, x=.088, z=.975, r=.060, mz=.812, mw=.082, lid_c='A6DB9E', lid_e='4F9A6E', brow_c=None, iris=('5C7A2E', 'B9C25A', '33491B'), by=.1, lip=('3F7D58', '8CC796'), rm=.0085, parent='head', out=.16, sink=.38, tilt=7, open0=48, gul=.26)
    # gür kaş, bıyık, sakal
    wh = lambda v, n: mix(mix(hexc('FFFFFF'), hexc('D5DDE6'), .8 * smooth(.3, -.8, n[:, 2])), hexc('B9C5D3'), .35 * smooth(.45, .7, fbm(v * [1, 1, .35], .014, 5))); fur = lambda v, n: .006 * (fbm(v * [1, 1, .4], .016, 5) - .4)
    m.bone('brow_l', (.09, -.22, 1.062), 'head'); Bw = Field((-.0, -.34, .99), (.23, -.08, 1.14), .0045)
    for x, z, r in ((.035, 1.050, .020), (.065, 1.064, .027), (.100, 1.069, .029), (.135, 1.060, .027), (.166, 1.040, .020)): Bw.ell((x, float(HS(x, z)) - .008, z), (r, r * .9, r * .85), .010)
    m.sdf('kas', 'brow_l', Bw, wh, 200, fur, mirror=True, shade=.3)
    m.bone('beard', (0, -.24, .765), 'head'); Bd = Field((-.14, -.38, .56), (.14, -.10, .80), .0045)
    for x, z, r in ((0, .752, .042), (.05, .760, .034), (-.05, .760, .034), (.088, .775, .022), (-.088, .775, .022), (.024, .705, .036), (-.026, .700, .036), (0, .655, .030), (.004, .620, .017)): Bd.ell((x, -.235 + .25 * abs(x), z), (r, r * .85, r * 1.05), .012)
    m.sdf('sakal', 'beard', Bd, wh, 460, fur, shade=.5)
    # gözlük
    m.bone('glasses', (0, -.25, .975), 'head'); Gz = Field((-.25, -.36, .88), (.25, .06, 1.07), .0036); gy = float(HS(.088, .975)) - .052
    for s in (1, -1): Gz.apply(ring((s * .092, gy, .972), .073, .0072)); Gz.tube([(s * .165, gy + .004, .985, .0065), (s * .205, gy + .06, .990, .006), (s * .212, -.03, .985, .006)], 8, .0)
    Gz.tube([(-.022, gy, .985, .0065), (0, gy - .006, .994, .0065), (.022, gy, .985, .0065)], 5, .0)
    m.sdf('gozluk', 'glasses', Gz, lambda v, n: mix(mix(gold, hexc('9C6A18'), smooth(.1, -.8, n[:, 2])), hexc('FFE9A6'), smooth(.4, .95, n[:, 2])), 900, w=.55, soft=.5, shade=0)
    # atkı: örgü şerit
    m.bone('scarf', (.085, -.17, .66)); Sc = Field((-.24, -.30, .56), (.24, .20, .78), .005); a = np.linspace(0, 2 * np.pi, 33); Sc.tube(np.stack([.140 * np.sin(a), -.03 - .145 * np.cos(a), .672 + .012 * np.cos(a), np.full(33, .050)], 1), 0, .0); knit = lambda u, w: np.abs(np.sin(np.pi * (u + .5 * np.abs((w % 1) - .5) * 2)))
    ua = lambda v: np.arctan2(v[:, 0], -(v[:, 1] + .03)) / (2 * np.pi); st = lambda u: mix(hexc('E5484D'), hexc('FFF7EC'), smooth(-.12, .12, np.sin(u)))
    m.sdf('atki', 'body', Sc, lambda v, n: st(ua(v) * 2 * np.pi * 7) * (.78 + .22 * knit(ua(v) * 60, v[:, 2] * 62))[:, None], 620, lambda v, n: .004 * knit(ua(v) * 60, v[:, 2] * 62), w=.8)
    Su = Field((.01, -.32, .30), (.18, -.12, .72), .0045); Su.tube([(.075, -.185, .675, .046), (.090, -.235, .60, .044), (.095, -.247, .48, .046), (.100, -.240, .36, .047)], 14, .0, flat=((0, 1, .15), .42)); m.sdf('atkiuc', 'scarf', Su, lambda v, n: st(v[:, 2] * 52) * (.78 + .22 * knit(v[:, 2] * 70, v[:, 0] * 62))[:, None], 300, lambda v, n: .0035 * knit(v[:, 2] * 70, v[:, 0] * 62), w=.8, shade=.4)
    # kol, bacak, kuyruk
    m.bone('arm_l', (.195, -.03, .555)); L = Field((.10, -.32, .22), (.46, .12, .64), .0055); L.tube([(.185, -.03, .555, .060), (.275, -.07, .465, .062), (.325, -.135, .385, .056)], 8, .0); L.ell((.335, -.165, .365), (.058, .062, .052), .03)
    for i in (-1, 0, 1): L.ell((.335 + i * .030, -.215, .352 - abs(i) * .004), (.020, .030, .021), .008)
    nail = lambda v, n: mix(skin(v, n), hexc('F7EFC9'), smooth(-.228, -.234, v[:, 1])); m.sdf('kol', 'arm_l', L, nail, 460, wr, mirror=True, w=.85)
    m.bone('leg_l', (.115, -.01, .20)); L = Field((.0, -.22, -.01), (.26, .14, .28), .0055); L.tube([(.115, .0, .22, .085), (.125, -.01, .10, .080), (.13, -.02, .055, .078)], 6, .0)
    for i in (-1, 0, 1): L.ell((.13 + i * .043, -.098, .034), (.026, .034, .030), .012)
    L.apply(lambda d, x, y, z: np.maximum(d, .004 - z)); m.sdf('bacak', 'leg_l', L, lambda v, n: mix(skin(v, n), hexc('F7EFC9'), smooth(-.112, -.118, v[:, 1])), 420, wr, mirror=True, w=.8)
    m.bone('tail', (0, .20, .20)); T = Field((-.06, .12, .06), (.06, .42, .26), .0055); T.tube([(0, .17, .20, .042), (0, .29, .16, .028), (0, .38, .175, .008)], 8, .0); m.sdf('kuyruk', 'tail', T, skin, 120, w=.6)
    # baston
    m.bone('cane', (-.335, -.19, .365), 'arm_r'); Cn = Field((-.44, -.30, -.01), (-.24, -.06, .66), .005); Cn.tube([(-.338, -.185, .008, .016), (-.330, -.195, .14, .018), (-.342, -.19, .30, .019), (-.332, -.19, .46, .020), (-.340, -.19, .565, .022), (-.372, -.19, .612, .023), (-.402, -.19, .575, .016)], 26, .0); Cn.ell((-.328, -.182, .20), .024, .012); Cn.ell((-.336, -.182, .43), .025, .012)
    m.sdf('baston', 'cane', Cn, lambda v, n: mix(mix(hexc('B08A62'), hexc('6F4E33'), smooth(.35, .7, fbm(v * [1, 1, .15], .012, 8))), hexc('4FA7C9'), smooth(.012, .009, np.abs(v[:, 2] - .505))), 420, lambda v, n: .003 * fbm(v * [1, 1, .15], .012, 8), w=.8)
    return m
