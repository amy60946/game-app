"""Menü simgeleri: işaretler, kilit, dişli, büyüteç, saat, hediye, sulama kabı, olta, defter, pano, askı, kupa… (26 Aralık 2026). bl.sh arayuz/menu.py <çıktı> [ad…]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim2 import *
import bmesh, yiyecek as Y, bakim as B, simge as Si
PIR = lambda c=.25: pirinc('dcae52', '5a3510', c)
KOK = '/'.join(os.path.dirname(os.path.abspath(__file__)).split('/')[:-3])

def kapp(x, z, a, b, r): a, b = np.array(a, float), np.array(b, float); d = b - a; t = np.clip(((x - a[0]) * d[0] + (z - a[1]) * d[1]) / (d @ d), 0, 1); return np.hypot(x - a[0] - t * d[0], z - a[1] - t * d[1]) - r
def isaret(f, renk=('3fae22', '0f5a0c', 'a2e64e'), boy=1.1):
    """pirinç çerçeveli cam işaret"""
    X, l, x, z, h = duz(boy, boy, .30, .012); d = f(x, z); kabart(np.abs(d + .01) - .062, X, l, h, PIR(), .17, .055, 0., .015); kabart(d, X, l, h, cam(*renk, .9), .06, .05, .0, .12); return dict(yuks=.12)
def ui_check(): return isaret(lambda x, z: yumk(kapp(x, z, (-.62, -.02), (-.18, -.48), .20), kapp(x, z, (-.18, -.48), (.66, .58), .20), .02))
def ui_next(): return isaret(lambda x, z: yumk(kapp(x, z, (-.34, .64), (.34, 0), .22), kapp(x, z, (.34, 0), (-.34, -.64), .22), .02))
def ui_plus(): return isaret(lambda x, z: yumk(yd(x, z, .86, .27, .10), yd(x, z, .27, .86, .10), .03))
def tool_undo():
    def f(x, z):
        b = np.arctan2(z, x); y = np.where((b > -2.35) & (b < 2.75), np.abs(np.hypot(x, z) - .62) - .165, np.minimum(np.hypot(x - .62 * math.cos(-2.35), z - .62 * math.sin(-2.35)), 9) - .165); T = np.array([-.62 * .92, .62 * .38]); q = np.array([-.42, -.90]); q /= np.linalg.norm(q); u, v = (x - T[0]) * q[0] + (z - T[1]) * q[1], (x - T[0]) * -q[1] + (z - T[1]) * q[0]; ok = np.maximum(-u - .10, np.abs(v) * .80 + u * .60 - .34); return yumk(y, ok, .03)
    return isaret(f, ('17a7b4', '06545f', '7ce6dc'))
def ui_settings():
    n = 9
    def f(x, z): r, b = np.hypot(x, z), np.arctan2(x, z); q = np.abs((b * n / (2 * np.pi)) % 1 - .5) * 2; dis = .74 + .22 * ss(.36, .56, 1 - q); return (r - dis) * .8
    X, l, x, z, h = duz(1.08, 1.08, .30, .011); d = np.maximum(f(x, z), .42 - np.hypot(x, z)); kabart(d, X, l, h, PIR(.35), .15, .05, 0., .02); kabart(np.abs(np.hypot(x, z) - .47) - .055, X, l, h, pirinc('f0c56a', '6b4216', .1), .21, .05); kabart(np.hypot(x, z) - .44, X, l, h, cam('12a9a6', '055a62', '8ff0de', .45), .06, .05, 0., .16)
    for i in range(n): b = (i + .5) * 2 * np.pi / n; civi(.615 * math.sin(b), .615 * math.cos(b), -.17, .035)
    return dict(yuks=.10)
def ui_lock():
    X, l, x, z, h = duz(.95, .85, .36, .012); g = kabart(yd(x, z, .78, .66, .20), X, l, h, PIR(.55), .26, .09, 0., .05); k = kabart(np.abs(yd(x, z, .66, .54, .13)) - .022, X, l, h, pirinc('f0c56a', '6b4216', .1), .305, .02); grup(g, k, yer=(0, 0, -.42)); an = lambda q, r: np.minimum(np.hypot(x, z - .08 - q) - .135 - r, np.maximum(np.abs(x) - (.050 + r - .16 * (z - .02)), np.abs(z + .10 - q) - .20 - r)); p = kabart(an(0, .075), X, l, h, celik('9aa1a6', '3a3f44', .3), .325, .02); p.location = (0, 0, -.42); q = kabart(an(0, .0), X, l, h, M('kara', None, Base_Color='0b0705', Roughness=.8), .332, .01); q.location = (0, 0, -.42)
    tup([(-.46, 0, .10), (-.46, 0, .50), (-.36, 0, .84), (0, 0, 1.02), (.36, 0, .84), (.46, 0, .50), (.46, 0, .10)], .125, celik('c6cdd2', '5b6268', .22), 40, None, 120); [doner([(0, .10), (.17, .10), (.17, .24), (.14, .28), (0, .28)], PIR(.1), 30, 60).__setattr__('location', (s * .46, 0, 0)) for s in (-1, 1)]; [civi(sx * .64, -.42 + sz * .52, -.30, .05) for sx in (-1, 1) for sz in (-1, 1)]; return dict(yuks=.12)
def ui_search():
    m = PIR(.2); c = [halka_(.62, .105, m), halka_(.62, .06, pirinc('f0c56a', '6b4216', .1), -.10)]; k = kure(6); k.data.shade_smooth(); k.scale = (.58, .10, .58); ver(M('mercek', lambda a: (lambda f: dict(Base_Color=a.ramp(f, (.0, 'bfe8ef'), (.6, 'e6f7f7'), (1., 'ffffff')), Alpha=a.ramp(f, (.05, .34), (.75, .55), (1., .9))))(a('LayerWeight', 1, Blend=.4)), Roughness=.0, Coat_Weight=1., Coat_Roughness=.0, Specular_IOR_Level=1.), k); s = doner([(0, -.60), (.13, -.60), (.13, -.80), (.10, -.86), (.12, -.98), (.155, -1.3), (.15, -1.62), (.10, -1.76), (0, -1.78)], ince('8a4f26', '4a2610', 'Z', .7), 100, 60); b = doner([(0, -.58), (.15, -.58), (.155, -.80), (.12, -.84), (0, -.84)], m, 40, 60); grup(*c, k, s, b, don=(0, -42, 0)); return dict(yuks=.10)
def halka_(R, r, mat, y=0., n=160): return boru(cember(R, n, y), r, mat, True, 32)
def nota(dx, z0): return
def ui_music():
    m = PIR(.12); L = [govde((1.05, .20, 1.05), .014, lambda x, y, z, P: (lambda f: np.hypot(np.maximum(f + .05, 0), np.maximum(np.abs(y) - .10 + .05, 0)) - .05 + np.minimum(np.maximum(f + .05, np.abs(y) - .05), 0))(np.minimum(np.minimum(elips(x, z, -.56, -.62, .34, .25, .35), elips(x, z, .46, -.40, .34, .25, .35)), np.minimum(np.minimum(np.maximum(np.abs(x + .27) - .055, np.maximum(-.62 - z, z - .72)), np.maximum(np.abs(x - .75) - .055, np.maximum(-.40 - z, z - .92))), np.maximum(np.abs(z - .70 - .196 * (x + .27)) - .13, np.abs(x - .24) - .565)))), m, 2)]; return dict(yuks=.10)
def ui_voice():
    f = np.linspace(-1.15, 1.15, 240)[None]; s = np.linspace(.02, 1, 90)[:, None]; m = M('kabukv', lambda a: (lambda s_, u: dict(Base_Color=a.kar(a.ramp(s_, (.35, .55), (.75, 0.)), a.ramp(u, (0., 'd4745c'), (.35, 'f09f84'), (.7, 'fbd2b8'), (1., 'fdeedd')), 'b8503f')))(a.mat('ADD', a.mat('MULTIPLY', a.mat('SINE', a.mat('MULTIPLY', a('SeparateXYZ', 1, i0=a.yer(tip='UV')), 2 * math.pi * 11.)), .5), .5), a('SeparateXYZ', 0, i0=a.yer(tip='UV'))), Roughness=.22, Coat_Weight=.9, Coat_Roughness=.05, Subsurface_Weight=.3, Subsurface_Scale=.1, Subsurface_Radius=(1, .6, .5)); o = []
    for d in (-1, 1): L = 1.25 * (1 + .02 * np.abs(np.cos(f * 15.))); y = d * (.32 * np.sin(np.pi * np.clip(s, 0, 1) ** .8) ** .8 * np.cos(f * .95) ** .6 + .028 * np.cos(f * 30) * s); o.append(yonel(orgu(np.stack([s * L * np.sin(f), y, s * L * np.cos(f)], -1), m)))
    X, l, x, z, h = duz(.40, .22, .2, .012); o.append(kabart(yd(x, z, .26, .13, .06), X, l, h, m, .12, .06)); grup(*o, yer=(-.92, 0, 0), don=(0, 90, 0)); g = cam('14a7b8', '06596a', '82e8e6', .8)
    for R in (.78, 1.18): t = np.linspace(-.62, .62, 60); tup(np.c_[-.40 + R * np.cos(t), 0 * t, R * np.sin(t)][::6], lambda q: .095 * np.sin(np.pi * np.clip(q * .9 + .05, 0, 1)) ** .4, g, 30, None, 80)
    return dict(yuks=.10)
def ui_clock():
    ah = ince('a5652e', '5c3214', 'X', .6); [doner([(0, z - .11), (.60, z - .11), (.66, z - .06), (.66, z + .06), (.60, z + .11), (0, z + .11)], ah, 50, 120) for z in (-.98, .98)]; [doner([(0, z - .035), (.50, z - .035), (.50, z + .035), (0, z + .035)], PIR(.1), 30, 90) for z in (-.86, .86)]
    for i in range(4): b = .6 + i * np.pi / 2; doner([(.055, -.92), (.075, -.7), (.05, -.45), (.085, 0), (.05, .45), (.075, .7), (.055, .92)], ah, 90, 24).location = (.54 * math.cos(b), .54 * math.sin(b), 0)
    pr = [(.36, -.84), (.43, -.62), (.36, -.32), (.12, -.09), (.055, 0), (.12, .09), (.36, .32), (.43, .62), (.36, .84)]; doner(pr, M('fanus', lambda a: (lambda f: dict(Alpha=a.ramp(f, (.05, .10), (.7, .30), (1., .85))))(a('LayerWeight', 1, Blend=.45)), Base_Color='dff4f2', Roughness=.0, Coat_Weight=1., Coat_Roughness=.0, Specular_IOR_Level=1.), 120, 120)
    k = M('kumk', lambda a: dict(Base_Color=a.kar(a.ramp(a.gur(60, 3), (.35, 0.), (.65, 1.)), 'd8892a', 'f8c868'), Normal=a.kab(a.gur(60, 3), .5, .01)), Roughness=.8); doner([(0, -.84), (.35, -.84), (.415, -.62), (.38, -.44), (.20, -.33), (0, -.24)], k, 60, 100); doner([(0, .30), (.18, .33), (.34, .36), (.33, .30), (.10, .09), (.045, 0), (.012, -.05), (.012, -.26), (0, -.26)], k, 80, 100); return dict(yuks=.16)
def ui_gift():
    kg = M('paket', lambda a: (lambda v: dict(Base_Color=a.kar(a.ramp(v, (.16, 1.), (.18, 0.)), a.kar(a.ramp(a.gur(2, 6), (.3, 0.), (.7, 1.)), '0d6f78', '159aa0'), 'e9f6ec')))(a('TexVoronoi', Vector=a.yer(), Scale=3.1, Randomness=.25)), Roughness=.42, Coat_Weight=.4, Coat_Roughness=.2); sr = kumas('d3262e', '8e1018', None, 100.); L = [govde((.86, .86, .70), .016, lambda x, y, z, P: ykutu(P, (.76, .76, .58), .035) + .010 * gurp(P, 3, 3, 1), kg, 2)]; k = govde((.92, .92, .28), .014, lambda x, y, z, P: ykutu(P, (.83, .83, .17), .035) + .008 * gurp(P, 3, 3, 2), kg, 2); k.location = (0, 0, .62); L.append(k)
    for e in (0, 1): q = govde((.92, .20, .92) if e else (.20, .92, .92), .014, lambda x, y, z, P, e=e: ykutu(P, ((.785, .14, .70) if e else (.14, .785, .70)), .02), sr, 1); q.location = (0, 0, .09); L.append(q); q = govde((.92, .20, .28) if e else (.20, .92, .28), .014, lambda x, y, z, P, e=e: ykutu(P, ((.85, .145, .185) if e else (.145, .85, .185)), .02), sr, 1); q.location = (0, 0, .62); L.append(q)
    def ilmek(b, r=.62, en=.17): c, s = math.cos(b), math.sin(b); p = cr([(0, 0, .82), (r * .45 * c, r * .45 * s, 1.18), (r * c, r * s, 1.22), (r * 1.02 * c, r * 1.02 * s, .98), (r * .5 * c, r * .5 * s, .86), (0, 0, .84)], 70); w = np.linspace(-1, 1, 15)[None, :, None]; e = en * (.35 + .65 * np.sin(np.pi * np.linspace(0, 1, 70)))[:, None, None]; return bez(p[:, None] + w * e * np.array([-s, c, 0]), sr, .014)
    L += [ilmek(b) for b in (.35, 2.2, 3.5, 5.3)]; d = yerlestir(kure(4), (0, 0, .92), (0, 0, 0), (.16, .16, .13)); d.data.shade_smooth(); ver(sr, d); L.append(d)
    for b in (4.2, 5.9): c, s = math.cos(b), math.sin(b); p = cr([(0, 0, .86), (.36 * c, .36 * s, .90), (.72 * c, .72 * s, .84), (.95 * c, .95 * s, .60)], 50); w = np.linspace(-1, 1, 15); u = np.linspace(0, 1, 50); L.append(bez(p[:, None] + (.13 * w)[None, :, None] * np.array([-s, c, 0]) - (np.abs(w)[None] * .16 * ss(.8, 1, u)[:, None])[..., None] * 0 + (((1 - np.abs(w))[None] * -.14 * ss(.75, 1, u)[:, None])[..., None]) * np.array([c, s, -.3]), sr, .014))
    grup(*L, don=(0, 0, 30)); return dict(yuks=.42)
def ui_garden():
    m = lake('1f9c93', '0e5f5e', .3, .45); g = doner([(0, -.70), (.60, -.70), (.64, -.66), (.62, -.55), (.58, .30), (.60, .36), (.56, .38), (.46, .34)], m, 120, 180); kp = doner([(.60, -.58), (.632, -.56), (.632, -.50), (.60, -.48)], PIR(.1), 20, 120); k2 = doner([(.585, .22), (.618, .24), (.618, .30), (.59, .32)], PIR(.1), 20, 120); su = doner([(0, .22), (.565, .22)], M('suyu', None, Base_Color='2a86a8', Roughness=.02, Coat_Weight=1.), 8, 80)
    t = tup([(-.52, 0, -.30), (-.82, 0, -.10), (-1.05, 0, .32), (-1.24, 0, .66)], lambda q: .145 - .07 * q, m, 30, None, 80); b = doner([(.0, 0), (.08, 0), (.24, .18), (.25, .22), (0, .25)], PIR(.1), 40, 80); yerlestir(b, (-1.22, 0, .62), (0, -34, 0)); q = h3(np.arange(24), 3); r = .20 * np.sqrt(q[:, 0]); d = grup(serp(*kucuk(.016, .016, .01, 1), np.c_[r * np.cos(q[:, 1] * 6.28), r * np.sin(q[:, 1] * 6.28), np.full(24, .25)], np.tile([[0, 0, 1.]], (24, 1)), M('delik', None, Base_Color='1a0f06')), yer=(-1.22, 0, .62), don=(0, -34, 0))
    s = tup([(.42, 0, .36), (.40, 0, .78), (.02, 0, 1.0), (-.36, 0, .78), (-.40, 0, .36)], .058, m, 24, None, 90); s2 = tup([(.56, 0, .26), (.92, 0, .30), (1.02, 0, -.04), (.86, 0, -.36), (.58, 0, -.44)], .062, m, 24, None, 90)
    grup(g, kp, k2, su, t, b, d, s, s2, don=(0, 0, 8)); X, l, x, z, h = duz(.34, .34, .06, .008); [B.damla((-1.52 + .16 * i, -.05 * i, .62 - .30 * i), r) for i, r in enumerate((.085, .10, .075))]; y = yaprakla([(-.05, -.60, -.42), (.02, -.68, -.16), (.18, -.66, .10)], lambda t: .17 * np.sin(np.pi * np.clip(t * .88 + .08, 0, 1)) ** .8, bitki('d9e8b0', '9fc070', 'f4f8dc'), .012, .1, 0., 40, 15); return dict(yuks=.24)
def ui_fishing():
    ah = ince('a5652e', '5c3214', 'Z', .6); o = [doner([(0, -1.35), (.09, -1.33), (.10, -1.1), (.085, -.75), (.10, -.55), (.06, -.50), (0, -.49)], M('mantar', lambda a: dict(Base_Color=a.kar(a.ramp(a.gur(18, 6, .7), (.4, 0.), (.6, 1.)), '8a5a2c', 'd9ab6e'), Normal=a.kab(a.gur(20, 6), .4, .01)), Roughness=.85), 80, 50), tup([(0, 0, -.52), (.0, 0, .2), (-.06, 0, .85), (-.34, 0, 1.42)], lambda t: .070 - .040 * t, ah, 20, None, 90)]; o += [boru(np.c_[.055 * np.cos(np.linspace(0, 6.28, 40)) + x, .055 * np.sin(np.linspace(0, 6.28, 40)) - .03, np.full(40, z)], .014, PIR(.0), True, 10) for x, z in ((0, -.10), (-.01, .30), (-.05, .72), (-.18, 1.14), (-.34, 1.42))]
    mk = [yerlestir(doner([(0, -.13), (.22, -.13), (.24, -.10), (.24, .10), (.22, .13), (0, .13)], celik('a9b2b8', '4a5258', .25), 50, 90), (.06, -.16, -.46), (90, 0, 0)), yerlestir(doner([(0, -.16), (.05, -.16), (.05, -.06), (0, -.06)], PIR(.0), 20, 40), (.06, -.16, -.46), (90, 0, 0)), tup([(.06, -.34, -.46), (.22, -.34, -.54)], .022, celik(), 14, None, 10), yerlestir(kure(4), (.23, -.38, -.545), (0, 0, 0), (.05, .07, .05))]; mk[-1].data.shade_smooth(); ver(ah, mk[-1]); o += mk; g = grup(*o, don=(0, 40, 0), yer=(-.1, 0, -.1)); bpy.context.view_layer.update(); u = np.array(g.matrix_world @ Vector((-.34, -.03, 1.42))); x, y, z = u; tup([(x, y, z), (x + .02, y, z - .4), (x, y, -.02)], .016, M('misina', None, Base_Color='f2f6f6', Roughness=.2), 8, None, 20)
    b = govde((.26, .26, .30), .008, lambda x_, y_, z_, P: eli(P, (0, 0, 0), (.20, .20, .24)), M('samandira', lambda a: dict(Base_Color=a.kar(a.ramp(a.mat('MULTIPLY_ADD', a('SeparateXYZ', 2, i0=a.yer()), 1., .5), (.49, 0.), (.50, 1.)), 'f6f0e2', 'd42a24')), Roughness=.14, Coat_Weight=1., Coat_Roughness=.04)); b.location = (x, y, -.24); tup([(x, y, -.46), (x, y, -.62)], .012, celik(), 8, None, 8); tup([(x, y, -.60), (x + .01, y, -.92), (x - .12, y, -1.10), (x - .27, y, -.98), (x - .25, y, -.84)], lambda t: .042 * (1 - .7 * t), celik('d2d8dc', '6b7278', .18), 16, None, 60); return dict(yuks=.10)
def ui_trophy():
    m = pirinc('eebb4c', '6b4012', .30); L = [doner([(0, -.16), (.10, -.16), (.13, -.08), (.40, .06), (.62, .42), (.70, .92), (.74, .95), (.72, 1.0), (.67, .97), (.60, .46), (.38, .14), (0, .08)], m, 160, 200), doner([(0, -.52), (.30, -.52), (.26, -.44), (.11, -.34), (.08, -.24), (.14, -.18), (.09, -.12), (0, -.12)], m, 90, 120), doner([(.695, .78), (.725, .80), (.735, .86), (.71, .88)], m, 20, 160), doner([(0, -.82), (.46, -.82), (.48, -.78), (.46, -.56), (.42, -.52), (0, -.52)], ince('6a3a1a', '34190a', 'X', .8), 60, 120)]
    for s in (-1, 1): L.append(tup([(s * .66, 0, .78), (s * .98, 0, .82), (s * 1.06, 0, .52), (s * .84, 0, .24), (s * .50, 0, .22)], lambda t: .060 + .02 * np.sin(np.pi * t), m, 24, None, 90))
    X, l, x, z, h = duz(.40, .40, .10, .009); d = np.hypot(x, z) / yildiz2(np.arctan2(x, z), .52); st = kabart((d - .27) * .72, X, l, h, lake('d0202a', '7c0a10', .12, .1), .05, .035, 0., .05); yerlestir(st, (0, -.62, .50), (-16, 0, 0)); X, l, x, z, h = duz(.34, .14, .08, .008); p = kabart(yd(x, z, .25, .075, .02), X, l, h, m, .03, .015); p.location = (0, -.475, -.68); return dict(yuks=.14)
def asker(z=.98):
    ah = ince('b87a40', '744520', 'X', .5); tup([(-1.0, 0, z - .44), (-.52, 0, z - .20), (0, 0, z - .04), (.52, 0, z - .20), (1.0, 0, z - .44)], lambda t: .075 * (1 - .25 * np.abs(2 * t - 1)), ah, 28, lambda f, t: 1 + .15 * np.cos(2 * f), 90); tup([(0, 0, z - .06), (0, 0, z + .16), (.12, 0, z + .24), (.17, 0, z + .38), (.02, 0, z + .50), (-.13, 0, z + .40)], .028, celik('c6cdd2', '5b6268', .2), 16, None, 80)
def ui_wardrobe(): g = B.gomlek('1f86c4', '0f5a92'); X, l, x, z, h = duz(.34, .34, .06, .008); d = np.hypot(x, z) / yildiz2(np.arctan2(x, z), .52); st = kabart((d - .27) * .7, X, l, h, et('ffc93a', 'e08a10', .45, .2, .3), .03, .025); st.location = (0, -.185, -.06); asker(.80); return dict(yuks=.10)
def kagitresim(W, H, cizim, renk='f7ecd2'): return M('kagitr', lambda a: dict(Base_Color=cizim(a, a.kar(a.ramp(a.gur(3, 6), (.35, .5), (.7, 0.)), renk, 'e2cb98')), Normal=a.kab(a.gur(30, 5), .1, .008)), Roughness=.85)
def ui_album():
    d = deri('8a4a26', '4a210e'); L = [govde((.82, .26, 1.08), .014, lambda x, y, z, P: np.minimum(np.minimum(ykutu(P - np.array([.03, -.17, 0]), (.74, .035, 1.0), .03), ykutu(P - np.array([.03, .17, 0]), (.74, .035, 1.0), .03)), np.maximum(np.hypot((x + .66), y * .72) - .155, np.abs(z) - 1.0)), d, 2), govde((.75, .16, 1.0), .012, lambda x, y, z, P: ykutu(P - np.array([.02, 0, 0]), (.70, .14, .94), .01) + .006 * np.sin(y * 210), keten('f4e6c4', 'd8bf8c', 60.), 0)]
    m = PIR(.1); X, l, x, z, h = duz(.85, 1.08, .30, .012)
    for sx, sz in ((1, 1), (1, -1)): k = kabart(np.maximum(np.maximum(-(.80 - x * sx), -(1.02 - z * sz)), (.80 - x * sx) + (1.02 - z * sz) - .30), X, l, h, m, .235, .02); L.append(k)
    L.append(kabart(np.abs(yd(x - .06, z, .52, .76, .06)) - .012, X, l, h, pirinc('f0c56a', '6b4216', .0), .216, .01)); r = np.hypot(x - .06, z) / yildiz2(np.arctan2(x - .06, z), .52); L.append(kabart((r - .40) * .7, X, l, h, pirinc('eebb4c', '6b4012', .3), .245, .035, 0., .03))
    for zz in (-.62, .62): L.append(yerlestir(govde((.17, .20, .06), .010, lambda x_, y_, z_, P: np.maximum(np.abs(np.hypot(x_, y_ * .72) - .168) - .015, np.abs(z_) - .035), m, 1), (-.63, 0, zz)))
    q = bez(np.stack(np.broadcast_arrays(*(lambda u, v: (.36 + .055 * v, -.02 - .10 * u, -.92 - .30 * u - .06 * (1 - np.abs(v)) * -u))(np.linspace(0, 1, 30)[:, None], np.linspace(-1, 1, 9)[None])), -1), kumas('c4282e', '7c1016')); L.append(q); grup(*L, don=(8, -8, 24)); return dict(yuks=.18)
def ui_board():
    A, B_ = ince('a9713a', '6b4222', 'X', .15), ince('a9713a', '6b4222', 'Z', .15)
    for i in range(4): tahta(1.92, .42, .10, ince(('b98046', 'a56d36', 'b57a40', '9c6632')[i], '6b4222', 'X', .1), (0, .02, .63 - .42 * i), 0, .016, i + 2, .03)
    for s in (-1, 1): tahta(.17, 1.94, .16, B_, (s * .98, -.02, 0), 0, .016, 8 + s, .04)
    for s in (-1, 1): tahta(2.16, .17, .17, A, (0, -.03, s * .88), .004 * s, .016, 12 + s, .04)
    [civi(sx * .98, sz * .88, -.13, .05) for sx in (-1, 1) for sz in (-1, 1)]; halatb(cr([(-.92, 0, .92), (-.5, 0, 1.22), (0, 0, 1.36), (.5, 0, 1.22), (.92, 0, .92)], 90), .045, halat())
    def cz(a, c):
        x, z = a('SeparateXYZ', 0, i0=a.yer()), a('SeparateXYZ', 2, i0=a.yer()); s = a.mat('ABSOLUTE', a.mat('SUBTRACT', a.mat('FRACT', a.mat('ADD', a.mat('MULTIPLY', z, 3.0), .5)), .5)); y = a.mat('MULTIPLY', a.ramp(s, (.07, 1.), (.09, 0.)), a.ramp(a.mat('ADD', a.mat('MULTIPLY', x, .8), .5), (.42, 0.), (.425, 1.), (.80, 1.), (.805, 0.))); y = a.mat('MULTIPLY', y, a.ramp(a.mat('ADD', a.mat('MULTIPLY', a.mat('ABSOLUTE', z), 1.), 0.), (.52, 1.), (.53, 0.))); return a.kar(y, c, '7a5a34')
    k1 = kagit(.98, 1.28, (0, 0, 0)); ver(kagitresim(1, 1, cz), k1); yerlestir(k1, (-.36, -.12, -.02), (0, 3, 0)); k2 = kagit(.62, .74, (0, 0, 0), toh=4); ver(kagitresim(1, 1, lambda a, c: c), k2); yerlestir(k2, (.52, -.13, .16), (0, -7, 0)); X, l, x, z, h = duz(.3, .3, .05, .008); st = kabart((np.hypot(x, z) / yildiz2(np.arctan2(x, z), .52) - .20) * .7, X, l, h, pirinc('eebb4c', '6b4012', .3), .03, .02); yerlestir(st, (.52, -.17, .12), (0, -7, 0))
    for i in range(3): X, l, x, z, h = duz(.2, .2, .05, .006); c = kabart(np.minimum(kapp(x, z, (-.09, 0), (-.02, -.08), .028), kapp(x, z, (-.02, -.08), (.11, .09), .028)), X, l, h, et('4aa52a', '1f6a12', .3, .1), .02, .015); yerlestir(c, (-.68 + .017 * i, -.15, .30 - .333 * i), (0, 3, 0))
    for p, r in (((-.33, -.17, .56), ('d8302a', '7c0f0c')), ((.55, -.18, .47), ('1f86c4', '0c4a78'))): b = yerlestir(kure(4), p, (0, 0, 0), (.06, .05, .06)); b.data.shade_smooth(); ver(et(r[0], r[1], .15, .1, 1.), b)
    return dict(yuks=.12)
def modelden(ad, don=0., yuks=.30, kat='Env', gur=1., ayikla=False):
    """oyundaki modelin kendisi (yeni ışıkla)"""
    d = f'{KOK}/Assets/_Pofi/Resources/{kat}/{ad}'; e = {o.name for o in bpy.context.scene.objects}; bpy.ops.import_scene.fbx(filepath=f'{d}/{ad}.fbx'); yn = [o for o in bpy.context.scene.objects if o.name not in e]
    m = bpy.data.materials.new('md'); m.use_nodes = True; n = m.node_tree; b = next(q for q in n.nodes if q.type == 'BSDF_PRINCIPLED'); t = n.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{d}/{ad}_basecolor' + ('.png' if os.path.exists(f'{d}/{ad}_basecolor.png') else '.jpg')); hs = n.nodes.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = 1.06; n.links.new(t.outputs[0], hs.inputs['Color']); n.links.new(hs.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .62; b.inputs['Coat Weight'].default_value = .12
    if os.path.exists(f'{d}/{ad}_normal.png'): u = n.nodes.new('ShaderNodeTexImage'); u.image = bpy.data.images.load(f'{d}/{ad}_normal.png'); u.image.colorspace_settings.name = 'Non-Color'; q = n.nodes.new('ShaderNodeNormalMap'); q.inputs['Strength'].default_value = gur; n.links.new(u.outputs[0], q.inputs['Color']); n.links.new(q.outputs[0], b.inputs['Normal'])
    if ayikla:                                                      # asıl kütleden uzakta duran taşı, otu at: simge küçülmesin
        for o in yn:
            if o.type != 'MESH': continue
            g = bmesh.new(); g.from_mesh(o.data); g.verts.ensure_lookup_table(); K = np.array([o.matrix_world @ q.co for q in g.verts]); a, b = np.percentile(K, 1.5, 0), np.percentile(K, 98.5, 0); gor = np.zeros(len(K), bool); sil = []
            for i in range(len(K)):
                if gor[i]: continue
                y, ada = [g.verts[i]], []; gor[i] = True
                while y:
                    q = y.pop(); ada.append(q)
                    for e_ in q.link_edges:
                        w = e_.other_vert(q)
                        if not gor[w.index]: gor[w.index] = True; y.append(w)
                m_ = K[[q.index for q in ada]].mean(0)
                if (m_ < a - .01).any() or (m_ > b + .01).any(): sil += ada
            bmesh.ops.delete(g, geom=sil, context='VERTS'); g.to_mesh(o.data); g.free()
    v = []
    for o in yn:
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(m); v += [o.matrix_world @ Vector(c) for c in o.bound_box]
    bpy.context.view_layer.update(); v = np.array([o.matrix_world @ Vector(c) for o in yn if o.type == 'MESH' for c in o.bound_box]); s = 2. / np.ptp(v, 0).max(); h = bpy.data.objects.new('md', None); bpy.context.scene.collection.objects.link(h)
    for o in yn:
        if o.parent is None: M4 = o.matrix_world.copy(); o.parent = h; o.matrix_world = M4
    h.scale = (s,) * 3; h.rotation_euler = (0, 0, math.radians(don)); h.location = -Vector((v.min(0) + v.max(0)) / 2) * s if not don else (0, 0, 0); return dict(yuks=yuks)
def ui_home(): return modelden('b_home', 28, .26)
def ui_hut(): return modelden('b_hut', 24, .26)
def ui_shop(): return modelden('b_shop', 22, .22, ayikla=True)
def yer_fener(): return modelden('b_lighthouse', 20, .16)
if __name__ == '__main__': cal({k: v for k, v in list(globals().items()) if k.startswith(('ui_', 'yer_', 'tool_undo'))})
