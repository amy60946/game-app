"""Bekçi Nur (öneri): Akdeniz foku, sarı yağmurluk, elinde fener. Yetişkin, sakin, güven veren."""
from alan import *
from yuz import *
from kur import Model
from pus_mavi import face, shell


def nur():
    m = Model('res_nur', 1.5); m.bone('body', (0, 0, .42)); fur, fur2, pale = hexc('8391A6'), hexc('56637C'), hexc('EFE7DA'); yel, yel2 = hexc('F8BE2F'), hexc('D98E17')
    def skin(v, n): q = mix(fur, fur2, .75 * smooth(.2, -.9, n[:, 2])); d, r = spots(v, .060, 5, .55); q = mix(q, fur2, .55 * smooth(.32, .22, d) * smooth(-.3, .3, n[:, 1] + n[:, 2])); return mix(q, hexc('A9B6C8'), .40 * fbm(v * [1, 1, .5], .03, 3) ** 1.6)
    hair = lambda v, n: .0025 * (fbm(v * [1, 1, .3], .012, 4) - .5)
    F = Field((-.42, -.42, -.02), (.42, .52, 1.12), .0075); F.ell((0, .02, .40), (.285, .255, .34), .06); F.ell((0, .0, .72), (.225, .20, .28), .10); F.ell((0, .02, .12), (.25, .24, .13), .08); F.tube([(0, .16, .13, .14), (0, .34, .07, .070)], 6, .08); F.apply(lambda d, x, y, z: np.maximum(d, .004 - z))
    m.sdf('govde', 'body', F, lambda v, n: mix(skin(v, n), pale, smooth(1.05, .9, np.hypot(v[:, 0] / .17, (v[:, 2] - .16) / .19)) * (v[:, 1] < 0)), 700, hair, w=.6)
    # yağmurluk
    lap = lambda v: v[:, 0] - .018 - .010 * np.sin(v[:, 2] * 9); hem = lambda x, y: .235 + .018 * np.sin(np.arctan2(x, y) * 7) + .03 * np.maximum(-y, 0)
    C = shell(F, .026, lambda x, y, z: hem(x, y) - z, lambda x, y, z: z - .915); btn = A([(-.045, .74), (-.045, .60), (-.045, .46), (-.045, .32)]); pk = lambda v: np.maximum(np.abs(np.abs(v[:, 0]) - .150) - .055, np.abs(v[:, 2] - .42) - .048)
    fold = lambda v: np.sin(np.arctan2(v[:, 0], v[:, 1]) * 7) * smooth(.62, .28, v[:, 2])
    def ccol(v, n):
        fr = v[:, 1] < 0; q = mix(yel, yel2, .75 * smooth(.3, -.8, n[:, 2]) + .28 * smooth(.2, -1, fold(v)) * smooth(.6, .3, v[:, 2])); q = mix(q, hexc('FFE07A'), .40 * smooth(.2, 1, n[:, 2]) + .15 * fbm(v, .08, 2)); q = mix(q, yel2, .85 * smooth(.006, .002, np.abs(lap(v))) * fr); q = mix(q, yel2, .8 * smooth(.005, .002, np.abs(pk(v))) * fr); q = mix(q, hexc('FFF1B8'), smooth(.0032, .002, np.abs(v[:, 2] - .262 - .018 * np.sin(np.arctan2(v[:, 0], v[:, 1]) * 7))) * ((np.arctan2(v[:, 0], v[:, 1]) * 26) % 1 < .6)); b = np.min(np.hypot(v[:, None, 0] - btn[None, :, 0], v[:, None, 2] - btn[None, :, 1]), axis=1); q = mix(q, hexc('2C5E8E'), smooth(.0195, .0165, b) * fr); return mix(q, hexc('9CC7EA'), smooth(.0055, .004, np.abs(b - .012)) * fr)
    m.sdf('yagmurluk', 'body', C, ccol, 1700, lambda v, n: .010 * fold(v) + (v[:, 1] < 0) * (.006 * smooth(.004, -.004, lap(v)) + .007 * smooth(.004, -.004, pk(v)) + .008 * smooth(.020, .012, np.min(np.hypot(v[:, None, 0] - btn[None, :, 0], v[:, None, 2] - btn[None, :, 1]), axis=1))), w=.95)
    K = Field((-.33, -.33, .80), (.33, .33, 1.06), .006); a = np.linspace(0, 2 * np.pi, 41); K.tube(np.stack([.205 * np.sin(a), .005 - .190 * np.cos(a), .915 + .030 * -np.cos(a), .042 + .012 * np.cos(a) ** 2], 1), 0, .0); m.sdf('yaka', 'body', K, lambda v, n: mix(mix(yel, yel2, .8 * smooth(.2, -.8, n[:, 2])), hexc('FFE07A'), .5 * smooth(.3, 1, n[:, 2])), 420, w=.7)
    # baş
    m.bone('head', (0, -.0, .94)); H = Field((-.30, -.40, .84), (.30, .28, 1.42), .0062); H.ell((0, -.02, 1.135), (.225, .215, .205), .05); H.ell((0, -.05, .98), (.17, .165, .12), .08)
    for s in (1, -1): H.ell((s * .058, -.215, 1.045), (.078, .070, .062), .03)
    H.ell((0, -.215, 1.010), (.070, .055, .045), .035); HS = front(H)
    def hcol(v, n):
        q = skin(v, n); mz = smooth(1.12, .88, np.sqrt((v[:, 0] / .150) ** 2 + ((v[:, 2] - 1.035) / .085) ** 2)) * (v[:, 1] < -.14); q = mix(q, pale, mz)
        for s in (1, -1):
            q = mix(q, hexc('FFA79B'), .45 * smooth(.045, .012, np.hypot(v[:, 0] - s * .165, (v[:, 2] - 1.065) * 1.2)) * (v[:, 1] < -.05)); q = mix(q, hexc('CDD6E2'), .75 * smooth(.030, .010, np.hypot(v[:, 0] - s * .095, (v[:, 2] - 1.245) * 1.6)) * (v[:, 1] < 0))
            for i, j in ((0, 0), (1, .012), (0, .024), (1, -.012), (2, .003)): q = mix(q, hexc('6C7488'), smooth(.0052, .0035, np.hypot(v[:, 0] - s * (.058 + i * .021), v[:, 2] - 1.036 - j)) * (v[:, 1] < -.2))
        return q
    m.sdf('bas', 'head', H, hcol, 1100, hair, w=1.15); Nz = Field((-.06, -.36, 1.03), (.06, -.22, 1.12), .0036); Nz.ell((0, -.282, 1.082), (.036, .024, .024), .0); Nz.ell((0, -.278, 1.066), (.018, .020, .020), .015); m.sdf('burun', 'head', Nz, lambda v, n: mix(hexc('2C3145'), hexc('7D879E'), smooth(.4, 1, n[:, 2])), 160, w=1.)
    face(m, HS, x=.098, z=1.155, r=.064, mz=.985, mw=.062, lid_c='7A889E', lid_e='414C64', brow_c='465067', iris=('5A3A22', 'B9803F', '2E1C10'), by=.098, lip=('4C5469', '99A2B5'), rm=.0085, parent='head', sink=.36, out=.18, tilt=4, open0=48, gul=.30, arch=.28, bw=.80, pupil=.66)
    # bıyık telleri
    m.bone('biyik', (0, -.25, 1.04), 'head'); W = Field((-.36, -.36, .94), (.36, -.12, 1.12), .0036)
    for i, dz in enumerate((.030, .002, -.026)): W.tube([(.095, -.262, 1.045 + dz * .5, .0040), (.19, -.262, 1.046 + dz * 1.2, .0036), (.275, -.225, 1.030 + dz * 2.0, .0018)], 9, .0)
    m.sdf('biyik', 'biyik', W, lambda v, n: hexc('F6F4EE') * np.ones((len(v), 3)), 200, mirror=True, w=.4, soft=.3, shade=0)
    # balıkçı şapkası
    m.bone('hat', (0, .02, 1.27), 'head'); T = Field((-.42, -.40, 1.12), (.42, .48, 1.56), .0065)
    def hat(d, x, y, z):
        Y, Z = y - .02, z - 1.27; Y, Z = Y * .985 + Z * .17, Z * .985 - Y * .17; r = np.hypot(x, Y); crown = (np.sqrt((x / .212) ** 2 + (Y / .208) ** 2 + ((Z - .03) / .185) ** 2) - 1) * .185; crown = np.maximum(crown, -Z - .02); R = .285 + .070 * smooth(-.05, .25, Y); brim = np.maximum(r - R, np.abs(Z + .012 + .55 * np.maximum(r - .19, 0) ** 1.4 * (1 + 1.0 * smooth(-.05, .2, Y)) - .055 * smooth(-.10, -.26, Y)) - .0095); k = .03; h = np.maximum(k - np.abs(crown - brim), 0) / k; return np.minimum(crown, brim) - h ** 3 * k / 6
    T.apply(hat); hz = lambda v: (v[:, 2] - 1.27) * .985 - (v[:, 1] - .02) * .17; ha = lambda v: np.arctan2(v[:, 0], v[:, 1] - .02)
    m.sdf('sapka', 'hat', T, lambda v, n: mix(mix(mix(mix(yel, yel2, .8 * smooth(.1, -.8, n[:, 2])), hexc('FFE07A'), .45 * smooth(.4, 1, n[:, 2])), yel2, .8 * smooth(.012, .004, np.abs(np.sin(ha(v) * 3)) * .1) * (hz(v) > .05)), hexc('2C5E8E'), smooth(.030, .026, np.abs(hz(v) - .035)) * (np.hypot(v[:, 0], v[:, 1] - .02) < .235)), 1100, lambda v, n: -.004 * smooth(.012, .004, np.abs(np.sin(ha(v) * 3)) * .1) * (hz(v) > .05), w=.95, shade=.6)
    # kollar: yağmurluk kolu + yüzgeç
    m.bone('arm_l', (.215, -.01, .800)); L = Field((.12, -.34, .42), (.50, .14, .90), .006); L.tube([(.195, -.01, .800, .078), (.290, -.045, .700, .080), (.345, -.100, .610, .078)], 9, .0); cut = A([.42, -.42, -.80]); cut = cut / np.linalg.norm(cut); cp = A([.352, -.110, .590]); L.apply(lambda d, x, y, z: np.maximum(d, (x - cp[0]) * cut[0] + (y - cp[1]) * cut[1] + (z - cp[2]) * cut[2]))
    m.sdf('yen', 'arm_l', L, lambda v, n: mix(mix(mix(yel, yel2, .75 * smooth(.2, -.8, n[:, 2])), hexc('FFE07A'), .4 * smooth(.3, 1, n[:, 2])), yel2, .8 * smooth(.006, .003, np.abs((v - cp) @ cut + .030))), 360, lambda v, n: .005 * smooth(-.032, -.028, (v - cp) @ cut), mirror=True, w=.8)
    m.bone('hand_l', (.352, -.110, .600), 'arm_l'); P = Field((.24, -.36, .40), (.50, .0, .68), .0052); P.tube([(.345, -.10, .615, .052), (.372, -.150, .535, .062), (.375, -.205, .475, .046)], 8, .0, flat=((.75, .2, .5), .55))
    for i in (-1, 0, 1): P.tube([(.374 + i * .010, -.19 + i * .026, .49 - i * .012, .026), (.376 + i * .012, -.232 + i * .034, .448 - i * .010, .012)], 4, .008)
    m.sdf('yuzgec', 'hand_l', P, skin, 260, hair, mirror=True, w=.7)
    # arka yüzgeç ayaklar
    m.bone('leg_l', (.13, -.06, .10)); L = Field((-.01, -.40, -.01), (.36, .10, .16), .0055); L.tube([(.12, -.04, .075, .075), (.150, -.16, .045, .060), (.170, -.25, .028, .050)], 8, .0, flat=((0, 0, 1), .62))
    for i in (-1, 0, 1): L.tube([(.165 + i * .030, -.22, .030, .028), (.180 + i * .052, -.300 + abs(i) * .018, .020, .018)], 4, .014)
    L.apply(lambda d, x, y, z: np.maximum(d, .003 - z)); m.sdf('ayak', 'leg_l', L, lambda v, n: mix(skin(v, n), fur2, .7 * smooth(-.24, -.31, v[:, 1])), 340, hair, mirror=True, w=.7)
    # fener: sağ elinde
    o = A([-.378, -.235, .445]); m.bone('lantern', o, 'hand_r'); N = Field((-.50, -.36, .14), (-.26, -.11, .50), .0042)
    def lan(d, x, y, z):
        X, Y, Z = x - o[0], y - o[1], z - o[2]; r = np.hypot(X, Y); cyl = lambda R, a, b, rr=.006: np.maximum(r - R, np.abs(Z - (a + b) / 2) - (b - a) / 2) - rr; q = cyl(.062, -.262, -.238); q = np.minimum(q, cyl(.050, -.238, -.220)); q = np.minimum(q, cyl(.054, -.100, -.088)); q = np.minimum(q, np.maximum(r - (.058 + (-.088 - Z) * .9), np.abs(Z + .070) - .020) - .004); q = np.minimum(q, cyl(.018, -.052, -.036)); an = np.arctan2(X, Y); k = np.pi / 2; am = an - k * np.round(an / k); q = np.minimum(q, np.maximum(np.hypot(r * np.cos(am) - .056, r * np.sin(am)) - .0062, np.abs(Z + .162) - .068)); q = np.minimum(q, np.sqrt((np.hypot(X, Z + .012) - .034) ** 2 + Y ** 2) - .0055); return q
    N.apply(lan); m.sdf('fener', 'lantern', N, lambda v, n: mix(mix(hexc('C8892F'), hexc('7C4C16'), smooth(.2, -.8, n[:, 2])), hexc('FFE3A0'), .7 * smooth(.35, 1, n[:, 2])), 900, w=.75, soft=.5, shade=.4)
    Q = Field((-.45, -.31, .20), (-.30, -.16, .37), .0045); Q.tube([(o[0], o[1], o[2] - .215, .036), (o[0], o[1], o[2] - .165, .044), (o[0], o[1], o[2] - .108, .034)], 6, .0); m.sdf('isik', 'lantern', Q, lambda v, n: mix(hexc('FFF6CF'), hexc('FFC24A'), smooth(.02, .055, np.linalg.norm((v - o - [0, 0, -.165]) * [1, 1, .75], axis=1) + .02 * (1 + n[:, 1]))), 160, w=.8, shade=0)
    return m
