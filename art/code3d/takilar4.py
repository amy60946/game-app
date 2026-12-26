"""Komik eşyalar yeniden: muz kabuğu, köpek balığı, hamburger, tavuk, roket çanta, flamingo simidi (26 Aralık 2026).
Araçlar orme.py ve takilar3.py'den; altı bedene yerleşim esya_oturt.py KOSTUM. Ön −Y, yukarı +Z.
  python -B art/code3d/takilar4.py <çıktı> [ad …]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takilar3 import *
from orme import _h
from kur import arrays

ISTE = {}
MUZ = [(.080, .86), (.092, .74), (.15, .60), (.275, .42), (.40, .20), (.47, -.03), (.545, -.18), (.68, -.31), (.88, -.41), (1.08, -.45), (1.24, -.39), (1.33, -.26)]      # kabuğun kesiti (yarıçap, yükseklik); esya_oturt.py de okur
ROKET_ASKI = [(0, -.20, .32), (0, -.46, .44), (0, -.78, .43), (0, -1.00, .25), (0, -1.05, -.05), (0, -.96, -.30), (0, -.66, -.46), (0, -.20, -.47)]      # esya_oturt.py de okur
def esya(f): ISTE[f.__name__] = f; return f


_boru = boru
def boru(yol, r, n=14, kes=None, **k):
    """orme.boru; yarıçap da yol gibi yumuşak örneklenir."""
    if kes and np.ndim(r): c = spline(np.c_[A(yol, float), r], kes); return _boru(c[:, :3], np.maximum(c[:, 3], .004), n, None, **k)
    return _boru(yol, r, n, kes, **k)


def yumru(K, n):
    """Alan → yaklaşık n üçgenlik ağ; köşeler yüzeye geri çekilir. a = konum."""
    v, f = K.mesh(); o = bmesh_('m', v, f); only(o); m = o.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, n / len(f)); bpy.ops.object.modifier_apply(modifier='d'); v, f = arrays(o); bpy.data.objects.remove(o)
    v = v - np.clip(K.sample(v), -.02, .02)[:, None] * K.grad(v); return dis((v, f, v))


def yildiz(x, y, r):
    """Beş köşeli yıldıza uzaklık (içeride eksi)."""
    t = np.abs((np.arctan2(x, y) / TAU * 5 + .5) % 1 - .5) * TAU / 5; q = np.hypot(x, y); a, b = q * np.sin(t), q * np.cos(t); n = A([math.cos(.94), math.sin(.94)]); return (a * n[0] + b * n[1]) - r * n[1]


def tel(P, N, a, renk, uc, bu=.016, g=.16):
    """Tek tüy: ortada sap, iki yana eğik ince teller. a = (boy, açı)."""
    l = np.cos(a[:, 1] * TAU); s = a[:, 0]; b = np.abs(np.sin((s - np.abs(l) * .09) / bu * math.pi)); yar = smooth(.93, 1., _h(np.stack([np.floor((s - np.abs(l) * .09) / .055), np.sign(l), 0 * l], 1), 3)); q = mix(bir(renk, P), hexc(uc), smooth(.05, .34, s)); sap = smooth(.13, .04, np.abs(l))
    q = q * (.86 + .13 * b - .16 * yar * np.abs(l))[:, None]; return mix(q, q * 1.08, sap), .004 * b + .010 * sap - .006 * yar, np.full(len(P), g)


# ---------------------------------------------------------------- muz kabuğu
@esya
def hat_banana(e):
    yol = spline(np.c_[A(MUZ), np.zeros(len(MUZ))], 80)[:, :2]; S = np.r_[0, np.cumsum(np.linalg.norm(np.diff(yol, axis=0), axis=1))]; S /= S[-1]; vs = float(np.interp(-.10, -yol[:, 1], S)) * 0 + float(S[np.argmin(np.abs(yol[:, 1] - .02) + (S > .7))]); rs = np.interp(vs, S, yol[:, 0])
    def muz(P, N, a):
        u, v, ic = a[:, 0], a[:, 1], smooth(.35, .65, a[:, 2]); k = np.minimum(u, 1 - u) * 2; lif = f_(np.stack([u * .9, v * .22, 0 * u], 1), .030, 3); n = f_(P, .20, 4); q = mix(bir('F2BE22', P), hexc('FAD648'), smooth(-.4, .6, n + .5 * lif)); q = mix(q, hexc('A3B03A'), smooth(.42, .74, P[:, 2] + .07 * n + .05 * lif))
        d1, d2 = voro(P * [1, 1, .55], .058, 6); c = smooth(.30, .08, d1) * smooth(.10, .45, f_(P, .17, 9)); q = mix(q, hexc('7A4A16'), c * .75); cz = smooth(.55, .8, f_(np.stack([u * 1.4, v * .16, 0 * u], 1), .035, 7)); q = mix(q, hexc('8E5A18'), cz * .55)
        alt = smooth(vs - .02, vs + .10, v); ken = smooth(.10, .0, k) * alt; q = mix(q, hexc('9A6418'), ken * .8); sirt = smooth(.16, .0, np.abs(u - .5)); uc = smooth(.93, .985, v); q = mix(q, hexc('4E3214'), uc); h = .0016 * lif + .010 * sirt - .004 * cz - .003 * c; g = .46 - .2 * c - .2 * uc
        qi = mix(bir('F7E6AE', P), hexc('FFF6D8'), smooth(-.3, .5, lif)); ip = smooth(.25, .55, f_(np.stack([u * 1.1, v * .10, 0 * u], 1), .05, 12)); qi = mix(qi, hexc('E2C780'), ip * .55); qi = mix(qi, hexc('B98A3A'), uc * .8)
        return mix(q, qi, ic), h * (1 - ic) + (.006 * ip + .002 * lif) * ic, g * (1 - ic) + .14 * ic
    rg = np.random.default_rng(5)
    for j in range(4):
        th = math.radians(45 + 90 * j); kr, kz, ky = rg.uniform(-.05, .05), rg.uniform(-.05, .05), (.42, -.10, .10, -.42)[j]
        def serit(u, v, th=th, kr=kr, kz=kz, ky=ky):
            q = np.clip((v - vs) / (1 - vs), 0, 1); R = np.interp(v, S, yol[:, 0]) * (1 + kr * q); z = np.interp(v, S, yol[:, 1]) + kz * q; ro = np.where(q > 0, rs / (1 - .72 * q ** .8), R); ro = np.where(q > 0, np.maximum(ro, 1e-3), R); W = np.where(q > 0, .80 * rs * np.maximum((1 - q ** 2.6) ** .62, .10) * (1 + .20 * np.sin(math.pi * q)), R * .80)
            s = -(2 * u - 1); f = s * W / ro; al = th + ky * 1.15 * q ** .75; y = R - ro * (1 - np.cos(f)); t = ro * np.sin(f); z = z + .05 * s ** 2 * q * (1 - q) * 4 * .5; zb = .10 * np.clip((z - .45) / .5, 0, 1) ** 2; return np.stack([y * np.sin(al) + t * np.cos(al) + zb, -y * np.cos(al) + t * np.sin(al), z], 1)
        e.ekle(kabuk(serit, 10, 34, .040, k=2), muz)
    def sap(P, N, a): t = smooth(.17, .20, a[:, 0]); n = f_(P * [1, 1, .15], .02, 3); q = mix(mix(bir('A3B03A', P), hexc('B98F2C'), smooth(.0, .16, a[:, 0] + .03 * n)), hexc('4A2F16'), t); return q * (1 + .14 * n)[:, None], .003 * n, .34 - .14 * t
    e.ekle(boru([(.045, 0, .76), (.070, 0, .85), (.105, 0, .92), (.150, .01, .985)], A([.088, .080, .084, .100]), 12), sap, .8)


# ---------------------------------------------------------------- köpek balığı
@esya
def hat_shark(e):
    """Başa geçen başlık: üst çene alnın üstünde siperlik, dişler çene kenarında; yüz ağzın içinden bakar."""
    import copy; duz = lambda y: -.105 - .20 * y      # ağız düzlemi: önde yüksek, ensede alçak
    F = Field((-.98, -1.06, -.42), (.98, 1.18, .98), .018); F.ell((0, .06, .06), (.63, .72, .57), .05); F.ell((0, -.46, .17), (.47, .47, .27), .20); F.ell((0, -.74, .17), (.29, .24, .15), .14)
    F.tube([(0, .52, .14, .34), (0, .80, .20, .19), (0, .96, .30, .105)], 10, .12); F.tube([(0, .92, .28, .11), (0, 1.02, .48, .10), (0, 1.12, .70, .032)], 8, .05, flat=((1, 0, 0), .42)); F.tube([(0, .92, .26, .10), (0, 1.00, .12, .08), (0, 1.08, .02, .03)], 8, .05, flat=((1, 0, 0), .42))
    F.tube([(0, .02, .50, .25), (0, .14, .70, .16), (0, .30, .90, .035)], 8, .08, flat=((1, 0, 0), .34))
    for s in (-1, 1): F.tube([(s * .54, .10, .02, .17), (s * .72, .24, -.05, .13), (s * .90, .42, -.12, .038)], 8, .07, flat=((0, 0, 1), .36)); F.ell((s * .40, -.40, .32), (.14, .18, .10), .09)
    F.soft(.8); F0 = copy.deepcopy(F); n = A([0, -.196, -.981]); F.ell((0, .08, -.10), (.535, .625, .525), .03, cut=True); F.ell(tuple(A([0, 0, -.105]) + n * 9), (9, 9, 9), .025, cut=True); v, f, a = yumru(F, 5600); goz = []
    for s in (-1, 1):
        d = A([s * .80, -.42, .34]); d /= np.linalg.norm(d); t = np.linspace(.1, 1.2, 400); p = A([0, -.30, .14]) + d * t[:, None]; goz.append(p[np.argmax(F0.sample(p) > 0)] - d * .040)
    ag = lambda x: A([.575 * math.sin(x), -.10 - .72 * math.cos(x) if math.cos(x) > 0 else -.10 - .60 * math.cos(x), 0])      # diş sırasının yolu
    def ten(P, N, a):
        x, y, z = P.T; n = f_(P, .22, 3); n2 = f_(P, .07, 5); d1, d2 = voro(P * [1, .7, 1], .021, 4); pul = smooth(.0, .3, d2 - d1); h0 = z - duz(y); ust = mix(bir('4C6E8C', P), hexc('6E93AE'), smooth(-.3, .7, n + .4 * n2)); ust = mix(ust, hexc('34526E'), smooth(.35, .75, z) * .55); ben = smooth(.30, .12, voro(P, .17, 8)[0]) * smooth(.12, .3, h0); ust = mix(ust, hexc('93B4C8'), ben * .5)
        ak = smooth(.155, .095, h0 + .030 * n - .10 * smooth(.6, .95, y)); q = mix(ust, bir('F1F0EA', P) * (1 + .05 * n2)[:, None], ak); h = .0016 * pul; g = np.full(len(P), .56)
        for i in range(3): L = np.abs(y - (.16 + .085 * i + .9 * (z - .16) ** 2)); w = np.abs(z - .16); m = smooth(.016, .004, L) * smooth(.17, .12, w) * (np.abs(x) > .3); q = mix(q, hexc('20384E'), m * .85); h = h - .014 * m + .006 * smooth(.045, .02, L) * smooth(.18, .13, w) * (np.abs(x) > .3)
        for s in (-1, 1): m = smooth(.028, .015, np.hypot(x - s * .11, (z - .235) * 1.6)) * (y < -.80); q = mix(q, hexc('1D3348'), m); h = h - .010 * m
        for p in goz: q = mix(q, hexc('2C475F'), smooth(.135, .085, np.linalg.norm(P - p, axis=1)) * .6)
        yol = np.hypot(x / .575, (y + .10) / np.where(y < -.10, .72, .60)); alt = smooth(-.55, -.8, N[:, 2]) * smooth(.06, .02, np.abs(h0)); damak = alt * smooth(1.02, .97, yol) * (y < .1); dil = np.sin(y * 46 + 1.5 * f_(P, .2, 9)); q = mix(q, mix(bir('E48A90', P), hexc('B8505E'), smooth(-.5, .9, dil)), damak); h = h * (1 - damak) + .006 * dil * damak; g = g * (1 - damak) + .66 * damak
        ic = smooth(1.05, 1.0, np.sqrt(((P - A([0, .08, -.10])) / A([.535, .625, .525]) ) ** 2 @ np.ones(3))) * (N[:, 2] < .2); q = mix(q, mix(bir('C9626C', P), hexc('7A2C3A'), smooth(-.3, .5, f_(P, .12, 9))), ic); return q, h * (1 - ic) + .003 * n2 * ic, g * (1 - ic) + .30 * ic
    e.ekle((v, f, a), ten, 1.); yuz = lambda q, dz=0.: q + A([0, 0, duz(q[1]) + dz]); fi = np.linspace(-2.0, 2.0, 34)
    e.ekle(boru([yuz(ag(x), .008) for x in fi], .032, 8, 70, up=(0, 0, 1)), lambda P, N, a: (bir('D8707C', P) * (1 + .12 * f_(P, .05, 3))[:, None], .004 * f_(P, .035, 5), np.full(len(P), .72)), .6)
    def dis_(P, N, a): t = smooth(0, .07, a[:, 0]); return mix(bir('EBD9B0', P), hexc('FFFDF4'), t) * (1 + .04 * f_(P * [1, 1, .3], .02, 3))[:, None], .001 * f_(P, .02, 4), np.full(len(P), .80)
    sy = 21
    for i in range(sy):
        x = -1.9 + 3.8 * i / (sy - 1); L = (.135 if i % 2 == 0 else .100) * (1 - .30 * abs(x) / 1.9); b = yuz(ag(x)); t = ag(x + .05) - ag(x - .05); t /= np.linalg.norm(t); dis_y = A([t[1], -t[0], 0]); yon = A([0, 0, -1.]) - dis_y * .10; e.ekle(boru([b + A([0, 0, .03]), b + yon * L * .35, b + yon * L * .72, b + yon * L], A([.052, .046, .027, .005]), 7, yassi=.55, up=tuple(t)), dis_, .5)
    for s, p in zip((-1, 1), goz):
        def goz_(P, N, a, p=p, s=s): d = (P - p) / .086; ir = np.hypot(d[:, 1] + .18, d[:, 2] - .10); q = mix(bir('0D1218', P), hexc('2E5F86'), smooth(.62, .52, ir) * smooth(.36, .42, ir)); par = np.maximum(smooth(.21, .15, np.hypot(d[:, 1] + .42, d[:, 2] - .42)), smooth(.10, .06, np.hypot(d[:, 1] - .10, d[:, 2] + .18)) * .8); return mix(q, hexc('FFFFFF'), par * (d[:, 0] * s > 0)), 0 * d[:, 0], np.full(len(P), .95)
        e.ekle(kure(p, A([.086, .086, .086]), 18, 12), goz_, .9)


# ---------------------------------------------------------------- hamburger
@esya
def outfit_burger(e):
    def ekmek(ust):
        def m(P, N, a):
            z = P[:, 2]; n = f_(P, .24, 3); n2 = f_(P, .055, 5); g1 = voro(P, .030, 6)[0]; t = smooth(.10, .62, z) if ust else smooth(-.50, -.74, z); q = mix(bir('E8AE62', P), hexc('BF6A24'), np.clip(t + .22 * n, 0, 1)); q = mix(q, hexc('8E4517'), smooth(.55, 1.05, t + .35 * n + .12 * n2) * .6); kes = smooth(.085, .035, z - .0) if ust else smooth(-.575, -.525, z); d = voro(P, .040, 9)[0]
            ici = mix(bir('F5DDA8', P), hexc('D9AE66'), smooth(.35, .10, d)); q = mix(q * (1 + .05 * n2)[:, None], ici, kes * .9); return q, .0020 * n2 - .0022 * smooth(.25, .08, g1) * (1 - kes) - .010 * smooth(.35, .08, d) * kes, .46 * (1 - kes) + .10 * kes + .05 * n
        return m
    dal = lambda k, f1, f2, s: (lambda t, r, z: (r * (1 + k * np.sin(f1 * t + s) + k * .6 * np.sin(f2 * t + 2 * s)), z))
    e.ekle(cevir(yuvarla([(0, -.81), (.62, -.81), (.80, -.76), (.875, -.65), (.865, -.55), (.80, -.50), (0, -.49)], 1), 44, dal(.010, 2, 5, 1.)), ekmek(False), 1.)
    e.ekle(cevir(yuvarla([(0, -.50), (.76, -.50), (.80, -.46), (.79, -.40), (.76, -.355), (0, -.355)], 1), 48, dal(.022, 7, 13, .5)), lambda P, N, a: (mix(bir('F6E3B4', P), hexc('E9B25C'), smooth(.1, .6, f_(P, .09, 4))), .004 * f_(P, .05, 3), np.full(len(P), .70)), .5)
    def domates(P, N, a): n = f_(P, .10, 3); ken = np.abs(N[:, 2]) < .6; q = np.where(ken[:, None], bir('C3221C', P), mix(bir('E2503A', P), hexc('F4A07A'), smooth(.1, .5, f_(P, .07, 6)))); return q * (1 + .10 * n)[:, None], .002 * n, np.full(len(P), .72)
    for i, (t, r) in enumerate(((.5, .50), (2.5, .52), (4.4, .51))): c = A([.355 * math.sin(t), -.355 * math.cos(t), -.445 + .012 * i]); q = cevir(yuvarla([(0, -.055), (r - .03, -.055), (r, -.035), (r, .035), (r - .03, .055), (0, .055)], 1), 30); e.ekle((q[0] + c, q[1], q[2]), domates, .7)
    def tursu(P, N, a): n = f_(P, .05, 3); r = a[:, 1]; q = mix(bir('8FA83A', P), hexc('4E6B1C'), smooth(.35, .7, np.abs(N[:, 2]) < .6)); return q * (1 + .16 * n)[:, None], .003 * n, np.full(len(P), .66)
    for t in (1.45, 3.5, 5.6): c = A([.69 * math.sin(t), -.69 * math.cos(t), -.36]); q = cevir(yuvarla([(0, -.035), (.20, -.035), (.22, 0), (.20, .035), (0, .035)], 1), 22, lambda t, r, z: (r * (1 + .03 * np.sin(11 * t)), z)); e.ekle((q[0] + c, q[1], q[2]), tursu, .5)
    def kofte(P, N, a): d1, d2 = voro(P, .085, 3); e1, e2 = voro(P, .034, 7); n = f_(P, .16, 5); l = smooth(.0, .30, d2 - d1); l2 = smooth(.0, .3, e2 - e1); q = mix(bir('2E140C', P), hexc('6E3A20'), .25 + .55 * l * (.6 + .4 * l2) + .2 * n); q = mix(q, hexc('A0623A'), smooth(.55, .9, f_(P, .05, 11)) * .5); return q, .018 * l + .007 * l2, .30 + .30 * smooth(.1, .5, f_(P, .12, 9))
    e.ekle(cevir(yuvarla([(0, -.37), (.70, -.37), (.855, -.31), (.885, -.22), (.86, -.13), (.72, -.08), (0, -.08)], 1), 54, lambda t, r, z: (r * (1 + .018 * np.sin(5 * t + 1) + .012 * np.sin(11 * t + 2 + 6 * z)), z + .012 * np.sin(4 * t) * (r > .4))), kofte, 1.)
    dam = [(.62, .34, .13), (2.05, .22, .09), (3.5, .30, .12), (4.75, .20, .10), (5.75, .16, .08)]
    def peynir(u, v):
        x, y = (2 * u - 1) * .83, (2 * v - 1) * .83; c, s = math.cos(.32), math.sin(.32); x, y = c * x - s * y, s * x + c * y; r = np.hypot(x, y) + 1e-9; t = np.arctan2(x, -y); ex = np.maximum(r - .80, 0); k = np.ones(len(r)); da = np.zeros(len(r))
        for (a0, boy, en) in dam: w = np.exp(-(((t - a0 + math.pi) % TAU - math.pi) / en) ** 2); da = da + w * boy * smooth(.80, .84, r) * smooth(.78, 1., np.maximum(np.abs(2 * u - 1), np.abs(2 * v - 1)))
        aci = np.minimum(ex / .10, math.pi / 2 * .96); rr = np.minimum(r, .80) + .10 * np.sin(aci) + np.maximum(ex - .15, 0) * .05; z = -.050 - .10 * (1 - np.cos(aci)) - np.maximum(ex - .15, 0) * .95 - da; return np.stack([x / r * rr, y / r * rr, z], 1)
    def peynir_(P, N, a): n = f_(P, .18, 3); return mix(bir('F5B52A', P), hexc('FFD15A'), smooth(-.4, .6, n)) * (1 + .03 * f_(P, .04, 5))[:, None], .0015 * f_(P, .06, 4), np.full(len(P), .58)
    e.ekle(kabuk(peynir, 28, 28, .040, k=2), peynir_, .8)
    def marul(P, N, a):
        t = a[:, 0] * TAU; r = np.hypot(P[:, 0], P[:, 1]); k = smooth(.70, .97, r); n = f_(P, .10, 3); dm = np.abs(((a[:, 0] * 17 + .25 * f_(P, .2, 8)) % 1) - .5) * 2; d2 = np.abs(((a[:, 0] * 68 + 2.2 * r) % 1) - .5) * 2; q = mix(bir('C6DB78', P), hexc('4C9A2C'), np.clip(k + .15 * n, 0, 1)); q = mix(q, hexc('2F7420'), smooth(.93, 1.02, r + .02 * n) * .7); da = smooth(.16, .02, dm); q = mix(q, hexc('E3EDB0'), da * .6 + smooth(.2, .05, d2) * .16); return q * (1 + .08 * n)[:, None], .010 * da + .003 * smooth(.3, .05, d2) + .005 * n, .44 + .1 * n
    def firfir(t, r, z): k = np.clip((r - .62) / .33, 0, 1) ** 1.3; return r + k * (.045 * np.sin(9 * t + 1) + .03 * np.sin(23 * t)), z + k * (.060 * np.sin(14 * t + .7 * np.sin(3 * t)) + .028 * np.sin(31 * t + 1) - .035)
    e.ekle(cevir([(.50, -.012), (.66, -.012), (.76, -.012), (.85, -.012), (.915, -.012), (.955, -.010), (.965, .0), (.955, .012), (.915, .014), (.85, .014), (.76, .014), (.66, .014), (.50, .014)], 112, firfir), marul, .9)
    pr = yuvarla([(0, .805), (.26, .79), (.53, .68), (.74, .49), (.86, .27), (.885, .12), (.84, .035), (.74, .012), (0, .010)], 1); e.ekle(cevir(pr, 48, dal(.008, 3, 5, 2.)), ekmek(True), 1.15)
    def susam(P, N, a): return mix(bir('F3DDA6', P), hexc('FFF3D2'), smooth(.2, .8, a[:, 1])) * (1 + .06 * f_(P, .02, 3))[:, None], .001 * f_(P, .01, 5), np.full(len(P), .42)
    rg = np.random.default_rng(8); us = pr[pr[:, 1] > .30]; rr, zz = us[:, 0], us[:, 1]; say = 66
    for i in range(say):
        r = .80 * math.sqrt((i + .6) / say); t = i * 2.39996 + rg.uniform(-.25, .25); r = min(.80, r + rg.uniform(-.03, .03)); z = np.interp(r, rr, zz); eg = (np.interp(r + .01, rr, zz) - np.interp(r - .01, rr, zz)) / .02; R_ = A([math.sin(t), -math.cos(t), 0]); T_ = A([math.cos(t), math.sin(t), 0]); D = R_ + A([0, 0, eg]); D /= np.linalg.norm(D); nn = np.cross(D, T_); nn = nn if nn[2] > 0 else -nn; w = rg.uniform(0, TAU); X, Y = D * math.cos(w) + T_ * math.sin(w), -D * math.sin(w) + T_ * math.cos(w); q = kure((0, 0, 0), 1., 6, 4); b = q[0]; inc = 1 - .35 * b[:, 2]
        e.ekle(dis((R_ * r + A([0, 0, z]) + nn * .010 + X * (b[:, 0] * .021 * inc)[:, None] + nn * (b[:, 1] * .015 * inc)[:, None] + Y * (b[:, 2] * .038)[:, None], q[1], q[2])), susam, .55, golge=False)


# ---------------------------------------------------------------- tavuk
@esya
def outfit_chicken(e):
    F = Field((-.85, -.85, -.76), (.85, .95, .75), .019); F.ell((0, .02, -.12), (.655, .665, .58), .05); F.ell((0, -.03, .26), (.47, .47, .33), .24); F.ell((0, .50, .02), (.24, .30, .24), .16)
    for s in (-1, 1): F.ell((s * .60, .04, .02), (.14, .24, .22), .10)
    F.soft(.8); v, f, a = yumru(F, 3600); M = A([0, 0, -.06])
    def tuylu(P, N, a):
        d = P - M; r = np.linalg.norm(d, axis=1); la = np.arccos(np.clip(d[:, 2] / r, -1, 1)); lo = np.arctan2(d[:, 0], -d[:, 1]); s = la / .175; q = np.zeros(len(P)); h = np.zeros(len(P)); gol = np.zeros(len(P)); dolu = np.zeros(len(P), bool)
        for k in (2, 1, 0):      # üst sıra alttakini örter
            i = np.floor(s) - k; w = (s - i) / 2.05; K = np.maximum(np.round(TAU * np.sin(np.clip((i + .9) * .175, .12, math.pi - .12)) / .235), 4); t = lo / TAU * K + .5 * (i % 2) + .12 * _h(np.stack([i, 0 * i, 0 * i], 1), 2); j = np.floor(t); x = (t - j - .5) * 2; rs = _h(np.stack([i, j % K, 0 * i], 1), 5); en = .98 * np.sqrt(np.clip(1 - np.clip((w - .52) / (.46 + .05 * rs), 0, 1.2) ** 2, 0, 1)); ic = (np.abs(x) < en) & (i >= 0) & ~dolu
            ken = np.clip((en - np.abs(x)) / .30, 0, 1); b = np.abs(np.sin((w * 26 - np.abs(x) * 7) * math.pi / 2)); sp = smooth(.10, .03, np.abs(x)); y = (.45 + .55 * w) * (.35 + .65 * ken ** .5); q = np.where(ic, .80 + .16 * smooth(.25, .95, w) + .05 * b - .05 * rs - .10 * (1 - ken) * smooth(.9, .5, w), q); h = np.where(ic, .024 * y + .003 * b + .004 * sp, h); dolu |= ic
        q = np.where(dolu, q, .70); yuz = smooth(.30, .20, np.hypot(P[:, 0] * .85, P[:, 2] - .16)) * (P[:, 1] < -.2); inc = f_(P, .020, 7); q = q * (1 - yuz) + (.95 + .03 * inc) * yuz; h = h * (1 - .8 * yuz) + .002 * inc * yuz; renk = mix(bir('D8CFC4', P), hexc('FFFDF8'), smooth(.66, .97, q)); al = [smooth(.115, .03, np.hypot(P[:, 0] - g * .30, P[:, 2] - .07)) * (P[:, 1] < 0) for g in (-1, 1)]; return mix(renk, hexc('F6A78E'), (al[0] + al[1]) * .55), h, np.full(len(P), .15)
    e.ekle((v, f, a), tuylu, 1.1)
    def yuzeyde(x, z, ic=0.): t = np.linspace(0, 1.1, 500); p = np.stack([0 * t + x, -t, 0 * t + z], 1); y = t[np.argmax(F.sample(p) > 0)]; return A([x, -y + ic, z])
    kan = lambda P, N, a: tel(P, N, a, 'E9E1D6', 'FFFCF5')
    for s in (-1, 1):      # kanat: üst üste iki sıra tüy
        for sira, (n, L, R, y0) in enumerate(((6, .40, .085, .10), (5, .27, .075, .035))):
            for i in range(n): t = math.radians(-62 + 104 * i / (n - 1)); yon = A([s * math.cos(t), .10, math.sin(t)]); b = A([s * (.60 - .02 * sira), y0 + .008 * i, -.05 + .035 * i]); yon /= np.linalg.norm(yon); e.ekle(boru([b, b + yon * L * .35, b + yon * L * .75 + A([0, .015, 0]), b + yon * L * (1. - .05 * abs(i - 2)) + A([0, .04, .01])], A([.045, 1. * R, .92 * R, .40 * R]), 10, 7, yassi=.24, up=(0, 1, 0)), kan, .9)
    for i in range(5): t = math.radians(-46 + 23 * i); yon = A([math.sin(t) * .80, .42, math.cos(t) * .85]); yon /= np.linalg.norm(yon); b = A([.05 * (i - 2), .62, .05]); e.ekle(boru([b, b + yon * .16, b + yon * .34 + A([0, .04, 0]), b + yon * .45 + A([0, .11, -.015])], A([.05, .085, .090, .045]), 10, 7, yassi=.26, up=(0, 1, 0)), kan, .9)
    def ibik(P, N, a): n = f_(P, .05, 3); d = voro(P, .020, 5)[0]; return mix(bir('D8321E', P), hexc('F0603A'), smooth(-.3, .6, n)), .0045 * smooth(.35, .1, d), np.full(len(P), .50)
    G = Field((-.2, -.95, -.25), (.2, .35, .75), .012)
    for y, z, r in ((-.455, .435, .062), (-.385, .505, .075), (-.285, .560, .078), (-.18, .590, .066)): G.tube([(0, y + .06, z - .12, r * .9), (0, y - .01, z, r), ], 0, .030, flat=((1, 0, 0), .62))
    G.soft(.8); e.ekle(yumru(G, 900), ibik, .8); by = yuzeyde(0, .10)[1]
    G = Field((-.25, -.95, -.35), (.25, -.3, .3), .010)
    for s in (-1, 1): G.tube([(s * .030, by - .03, .02, .035), (s * .050, by - .045, -.06, .062), (s * .052, by - .03, -.13, .055)], 6, .02, flat=((0, 1, 0), .62))
    G.soft(.7); e.ekle(yumru(G, 520), ibik, .7)
    def gaga(P, N, a): n = f_(P * [1, .4, 1], .03, 3); ag = smooth(.010, .003, np.abs(P[:, 2] - .105 + .10 * P[:, 0] ** 2 * 4)); q = mix(bir('F5A01E', P), hexc('FFC24A'), smooth(-.3, .7, n)); return mix(q, hexc('9C5510'), ag), .002 * n - .008 * ag, np.full(len(P), .60)
    G = Field((-.2, -.95, -.1), (.2, -.4, .3), .010); G.tube([(0, by + .02, .135, .105), (0, by - .09, .130, .070), (0, by - .185, .095, .018)], 8, .02); G.tube([(0, by + .02, .075, .080), (0, by - .07, .078, .050), (0, by - .125, .082, .014)], 8, .012); G.soft(.6); e.ekle(yumru(G, 520), gaga, .8)
    for s in (-1, 1):
        p = yuzeyde(s * .205, .235, .018); e.ekle(kure(p, A([.062, .050, .066]), 16, 10), lambda P, N, a, p=p: (mix(bir('140E0C', P), hexc('FFFFFF'), np.maximum(smooth(.021, .015, np.hypot(P[:, 0] - p[0] + .020, P[:, 2] - p[2] - .026)), smooth(.010, .006, np.hypot(P[:, 0] - p[0] - .022, P[:, 2] - p[2] + .022)))), 0 * P[:, 0], np.full(len(P), .95)), .8)
        def ayak(P, N, a): sr = a[:, 0] / .030; h = np.abs(np.sin(sr * math.pi)) ** .6; tir = smooth(.93, 1.0, a[:, 0] / .30); q = bir('F08A1C', P) * (.80 + .24 * h)[:, None]; return mix(q, hexc('6E4A2A'), smooth(.255, .275, a[:, 0])), .007 * h, np.full(len(P), .42)
        k = yuzeyde(s * .24, -.52, .05)
        for t in (-30, 0, 30): t = math.radians(t + s * 8); yon = A([math.sin(t), -math.cos(t), 0]); e.ekle(boru([k + A([0, .02, .0]), k + yon * .10 + A([0, 0, .015]), k + yon * .20 + A([0, 0, -.01]), k + yon * .29 + A([0, 0, -.045])], A([.055, .042, .044, .016]), 9, 9), ayak, .8)
        e.ekle(boru([k + A([0, .12, .10]), k + A([0, .03, .03]), k + A([0, -.03, -.005])], A([.05, .055, .058]), 9, 5), ayak, .7)


# ---------------------------------------------------------------- roket çanta
@esya
def backpack_rocket(e):
    ASKI = A(ROKET_ASKI)
    y0 = .17; kay = lambda q, c: (q[0] + A(c, float), q[1], q[2]); pr = yuvarla([(0, .955), (.045, .935), (.15, .82), (.27, .66), (.375, .47), (.445, .26), (.475, .02), (.462, -.22), (.405, -.44), (.33, -.585), (.29, -.60), (0, -.60)], 1)
    def govde(P, N, a):
        z = P[:, 2]; t = np.arctan2(P[:, 0], -(P[:, 1] - y0)); n = f_(P, .25, 3); n2 = f_(P, .05, 5); q = mix(bir('EFEEE8', P), hexc('DAD9D2'), smooth(.0, .8, n)); kir = z > .505; q = np.where(kir[:, None], mix(bir('C8241E', P), hexc('DD3A2C'), smooth(-.3, .6, n)), q); q = np.where(((z < -.30) & (z > -.385))[:, None], bir('C8241E', P), q); q = np.where(((z < -.405) & (z > -.43))[:, None], bir('2A58A6', P), q); h = np.zeros(len(P))
        for zz in (.505, .16, -.27): c = smooth(.007, .002, np.abs(z - zz)); q = q * (1 - .55 * c)[:, None]; h = h - .008 * c
        r = np.hypot(P[:, 0], P[:, 1] - y0); dt = np.abs((t / TAU * 6 + .5) % 1 - .5) * TAU / 6 * r; c = smooth(.006, .002, dt) * (z < .505) * (z > -.27); q = q * (1 - .45 * c)[:, None]; h = h - .007 * c
        for zz in (.475, .19, .13, -.24): K = 36; w = np.abs((t / TAU * K) % 1 - .5) * TAU / K * r; d = np.hypot(w, z - zz); c = smooth(.0125, .008, d); q = mix(q, q * .80, smooth(.018, .012, d) * .7); q = mix(q, hexc('F8F8F4') if zz < .5 else q, c); h = h + .007 * np.sqrt(np.clip(1 - (d / .0125) ** 2, 0, 1))
        is_ = smooth(-.42, -.60, z) * (.6 + .5 * n2); return mix(q * (1 + .025 * n2)[:, None], hexc('5A4A40'), is_ * .45), h, .70 - .25 * is_
    e.ekle(kay(cevir(pr, 52), (0, y0, 0)), govde, 1.15); metal = altin('AEB4BC', None, .80)
    e.ekle(kay(cevir(yuvarla([(.20, -.585), (.335, -.585), (.350, -.615), (.335, -.66), (.20, -.665)], 1), 40), (0, y0, 0)), altin('2A58A6', None, .78), .7)
    e.ekle(kay(cevir(yuvarla([(.10, -.65), (.175, -.655), (.235, -.735), (.262, -.80), (.240, -.805), (.16, -.735), (.10, -.70)], 1), 32), (0, y0, 0)), metal, .7)
    def alev(z0, L):
        def m(P, N, a): k = np.clip((z0 - P[:, 2]) / L, 0, 1); n = f_(P * [1, 1, .35], .05, 3); q = mix(bir('FFF1A8', P), hexc('FFB52A'), smooth(.05, .45, k + .15 * n)); q = mix(q, hexc('F2641C'), smooth(.45, .80, k + .15 * n)); return mix(q, hexc('D8341A'), smooth(.82, 1., k)), .004 * n, np.full(len(P), .25)
        return m
    dil = lambda f1, s: (lambda t, r, z: (r * (1 + .16 * np.sin(f1 * t + s)), z + .035 * np.sin(f1 * t + s) * (r > .02)))
    e.ekle(kay(cevir(yuvarla([(0, -.72), (.15, -.74), (.195, -.79), (.150, -.865), (.07, -.925), (0, -.955)], 1), 30, dil(5, 0)), (0, y0, 0)), alev(-.74, .20), .7)
    kan = lambda P, N, a: (mix(bir('B81E1A', P), hexc('DD3A2C'), smooth(-.5, .6, f_(P, .2, 3) + .6 * smooth(-.7, -.2, P[:, 2]))), .0006 * f_(P, .03, 4), np.full(len(P), .72))
    for i in range(4):
        t = math.radians(45 + 90 * i); d = A([math.sin(t), -math.cos(t), 0]); G = Field((.1, -.12, -.9), (.98, .12, .15), .015); G.tube([(.36, 0, -.08, .11), (.50, 0, -.26, .17), (.63, 0, -.46, .17), (.74, 0, -.62, .11)], 10, .03, flat=((0, 1, 0), .30)); G.tube([(.38, 0, -.36, .13), (.44, 0, -.50, .11)], 6, .04, flat=((0, 1, 0), .32)); G.soft(.8); v, f, _ = yumru(G, 620); T_ = A([-d[1], d[0], 0]); w = d * v[:, :1] + T_ * v[:, 1:2] + A([0, 0, 1.]) * v[:, 2:]; w = w + A([0, y0, 0]); e.ekle(dis((w, f, w)), kan, .85); c = d * .775 + A([0, y0, 0])
        e.ekle(kay(cevir(yuvarla([(0, -.50), (.035, -.515), (.062, -.56), (.066, -.64), (.056, -.70), (0, -.705)], 1), 18), c), metal, .6); e.ekle(kay(cevir(yuvarla([(0, -.69), (.044, -.70), (.058, -.735), (.036, -.79), (0, -.845)], 1), 14, dil(3, i)), c), alev(-.70, .14), .5)
    zc, yc = .13, y0 + .455; fi = np.linspace(0, TAU, 28, endpoint=False); e.ekle(boru([(.185 * math.sin(x), yc + .030 - .55 * (.185 * math.sin(x)) ** 2, zc + .185 * math.cos(x)) for x in fi], .040, 12, 56, kapali=True), altin('2A58A6', None, .80), .9)
    for i in range(8): x = TAU * (i + .5) / 8; e.ekle(kure((.185 * math.sin(x), yc + .064 - .55 * (.185 * math.sin(x)) ** 2, zc + .185 * math.cos(x)), A([.016, .012, .016]), 8, 6), metal, .5)
    def cam_(P, N, a): x, z = P[:, 0], P[:, 2] - zc; q = mix(bir('1E6E96', P), hexc('7FD3E6'), smooth(-.15, .16, z + .3 * x)); q = mix(q, hexc('DDF6FA'), smooth(.016, .006, np.abs(np.hypot(x + .02, z + .02) - .115)) * smooth(.2, .6, (z - x) / .16) * .9); return mix(q, hexc('FFF3B8'), smooth(.003, -.002, yildiz(x - .045, z + .045, .016))), 0 * x, np.full(len(P), .95)
    e.ekle(kure((0, yc + .012, zc), A([.165, .058, .165]), 26, 14), cam_, .9)
    for s in (-1, 1):      # omuz kayışı: dolgulu, dikişli
        yl = spline(ASKI, 40); S = np.r_[0, np.cumsum(np.linalg.norm(np.diff(yl, axis=0), axis=1))]; L = S[-1]; S = S / L
        def kay_(u, v, s=s): x = (u - .5) * (.150 - .045 * smooth(.62, .80, v)); return np.stack([s * (.250 + .05 * np.sin(math.pi * v)) + x, np.interp(v, S, yl[:, 1]), np.interp(v, S, yl[:, 2])], 1)
        q = kabuk(kay_, 6, 34, .060 , k=3); mer = A([0, -.60, .05]);
        if np.einsum('ij,ij->i', koseler(q[0][:7 * 35], izgara(kay_, 6, 34)[1]), q[0][:7 * 35] - mer).mean() < 0: q = kabuk(lambda u, v: kay_(1 - u, v), 6, 34, .060, k=3)
        def kumas(P, N, a, L=L): k = np.minimum(a[:, 0], 1 - a[:, 0]) * .15; x, y = a[:, 0] * .15 / .011, a[:, 1] * L / .011; d = np.abs(np.sin((x + y) * math.pi / 2)) * .6 + .4 * np.abs(np.sin((x - y) * math.pi / 2)); ip = smooth(.007, .004, np.abs(k - .024)) * smooth(.40, .30, np.abs(a[:, 1] * L / .045 % 1 - .5)); q = bir('B5241F', P) * (.78 + .26 * d + .06 * f_(P, .1, 3))[:, None]; q = mix(q, hexc('2B3550'), smooth(.64, .66, a[:, 1])); return mix(q, hexc('FFE0A8'), ip), .003 * d + .004 * ip - .006 * smooth(.02, .0, np.abs(k - .024)) * (1 - ip), .12 + .08 * ip
        e.ekle(q, kumas, .9); p = A([s * (.250 + .05 * math.sin(math.pi * .65)), np.interp(.65, S, yl[:, 1]), np.interp(.65, S, yl[:, 2])]); e.ekle(yastik(p, A([.085, .040, .030]), 5, 5), metal, .5)


# ---------------------------------------------------------------- flamingo simidi
@esya
def float_flamingo(e):
    R, zc = .205, -.478; ax, ay, cy = .748 - R, .625, .055
    def vinil(c1='EC5C98', c2='F98DB8', s=None):
        def m(P, N, a):
            n = f_(P, .26, 3); q = mix(bir(c1, P), hexc(c2), smooth(-.5, .7, n + .5 * N[:, 2])); h = .0010 * f_(P, .10, 4); x, y = P[:, 0], P[:, 1] - cy; t = np.arctan2(x / ax, -y / ay); ro = np.hypot(x / ax, y / ay)
            if s == 'halka':
                for k, ic in ((P[:, 2] - zc, ro > 1), (P[:, 2] - zc, ro < 1)): d = np.abs(k); w = np.sin(t * 46 + 2.5 * f_(P, .16, 7)) * smooth(.105, .012, d) * smooth(.2, .7, f_(P, .15, 6) + .55); h = h + ic * (.0085 * w + .010 * smooth(.012, .004, d) - .006 * smooth(.028, .016, d) * smooth(.008, .014, d)); q = mix(q, q * .80, ic * smooth(.022, .006, d) * .7)
                for b in range(8): dd = np.abs((t / TAU * 8 - b + .5) % 8 - .5) * TAU / 8 * .65; c = smooth(.010, .003, dd); h = h - .004 * c; q = mix(q, q * .88, c)
            else: d = np.abs(x); h = h + .008 * smooth(.010, .003, d); q = mix(q, q * .82, smooth(.018, .006, d) * .7)
            return q, h, np.full(len(P), .88)
        return m
    fi = np.linspace(0, TAU, 64, endpoint=False); e.ekle(boru([(ax * math.sin(x), cy - ay * math.cos(x), zc) for x in fi], R, 20, 73, kapali=True), vinil(s='halka'), 1.05, serit=(TAU * R, 3))
    G = Field((-.35, -1.0, -.62), (.35, -.2, .36), .013); G.tube([(0, -.56, -.46, .17), (0, -.73, -.35, .150), (0, -.79, -.24, .122), (0, -.73, -.13, .102), (0, -.655, -.045, .100), (0, -.67, .02, .108)], 20, .03); G.ell((0, -.715, .025), (.118, .150, .118), .05); G.soft(.7)
    def boyun(P, N, a):
        q, h, g = vinil()(P, N, a); y, z = P[:, 1] + .745, P[:, 2] - .045
        for s in (-1, 1):
            yan = (P[:, 0] * s > .02); r = np.hypot(y, z); q = mix(q, hexc('FFFFFF'), smooth(.055, .050, r) * yan); q = mix(q, hexc('15161C'), smooth(.036, .032, np.hypot(y + .008, z)) * yan); q = mix(q, hexc('FFFFFF'), smooth(.013, .009, np.hypot(y + .018, z - .013)) * yan)
            for k in (-.5, 0, .5): t = .75 + k; u = y * math.cos(t) + z * math.sin(t); w = -y * math.sin(t) + z * math.cos(t); q = mix(q, hexc('15161C'), smooth(.0065, .004, np.abs(w)) * smooth(.050, .054, u) * smooth(.088, .082, u) * yan)
        return q, h, g
    e.ekle(yumru(G, 2200), boyun, 1.25)
    G = Field((-.2, -1.05, -.33), (.2, -.6, .22), .010); G.tube([(0, -.79, .015, .083), (0, -.865, -.020, .070), (0, -.905, -.095, .052), (0, -.890, -.180, .018)], 12, .02, flat=((1, 0, 0), .92)); G.soft(.6)
    def gaga(P, N, a): P = P + A([0, 0, .15]); k = P[:, 2] + .4 * (P[:, 1] + .88); q = mix(bir('FFE9C2', P), hexc('F7B53A'), smooth(.17, .08, P[:, 2])); q = mix(q, hexc('17171C'), smooth(.048, .040, k)); ag = smooth(.006, .002, np.abs(P[:, 1] + .885 - .35 * (P[:, 2] - .06))) * (np.abs(P[:, 0]) > .02) * (k > .04); return mix(q, hexc('A8641A'), ag * .8), -.005 * ag, np.full(len(P), .88)
    e.ekle(yumru(G, 700), gaga, .9)
    kan = vinil('F278A8', 'FFB3D0', s='yok')
    def kanat(P, N, a): q, h, g = kan(P * [0, 1, 1] + A([.5, 0, 0]), N, a); return q, h, g
    for s in (-1, 1):
        for i, (y, L, z) in enumerate(((-.10, .34, .0), (-.02, .30, .045), (.06, .25, .085))): b = A([s * (.585 - .010 * i), y, -.335 + z]); e.ekle(boru([b, b + A([s * .045, L * .4, .03]), b + A([s * .040, L * .8, .045]), b + A([s * .010, L * 1.05, .075])], A([.055, .088, .078, .035]), 12, 9, yassi=.45, up=(s, 0, .55)), kanat, .8)
    for i in range(3): x = (i - 1) * .085; b = A([x, .74, -.32]); e.ekle(boru([b, b + A([x * .5, .085, .11]), b + A([x * .8, .135, .20]), b + A([x * .7, .185, .275 - .04 * abs(i - 1)])], A([.07, .092, .080, .035]), 12, 8, yassi=.55, up=(0, 1, 0)), kanat, .8)
    t = 2.25; b = A([ax * math.sin(t), cy - ay * math.cos(t), zc]); d = A([math.sin(t), -math.cos(t), .9]); d /= np.linalg.norm(d); say = lambda P, N, a: (bir('F4F6F8', P) * (1 + .04 * f_(P, .03, 3))[:, None], 0 * P[:, 0], np.full(len(P), .85)); e.ekle(boru([b + d * (R - .02), b + d * (R + .035)], .036, 12), say, .5); e.ekle(boru([b + d * (R + .035), b + d * (R + .060)], .050, 12), say, .5)


if __name__ == '__main__':
    out, *ad = sys.argv[1:]
    for n in ad or ISTE: e = Esya(n); ISTE[n](e); log(n, 'üçgen', sum(len(p['f']) for p in e.P)); V_ = np.vstack([p['v'] for p in e.P]); e.bitir(out, V_.min(0), V_.max(0))
