"""Posta çıkartmaları: yumuşak vinil yüzler (26 Aralık 2026) → Resources/Icons/stk_<anahtar>.png
bl.sh arayuz/gulen.py <çıktı> [ad…]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim2 import *
DR = .66                                                                                         # yüzün derinliği
def yv(x, z): return -DR * math.sqrt(max(.02, 1 - x * x - z * z))
def ten(yanak=.8):
    def f(a):
        q = a.yer(); x, z = a('SeparateXYZ', 0, i0=q), a('SeparateXYZ', 2, i0=q); r = a('VectorMath', 1, i0=a('VectorMath', 0, i0=q, i1=(1., 0., 1.), operation='MULTIPLY'), operation='LENGTH'); c = a.ramp(r, (.0, 'ffd23a'), (.62, 'ffc21e'), (.88, 'f79c0a'), (1., 'd97604')); c = a.kar(a.ramp(z, (-.9, 0.), (.9, 0.)), c, 'ffe680')
        for s in (-1, 1): d = a('VectorMath', 1, i0=a('VectorMath', 0, i0=a('VectorMath', 1 - 1, i0=q, i1=(-s * .56, 0, .20), operation='ADD'), i1=(1., 0., 1.35), operation='MULTIPLY'), operation='LENGTH'); c = a.kar(a.ramp(d, (.05, yanak), (.27, 0.)), c, 'f4553c')
        return dict(Base_Color=c, Normal=a.kab(a.gur(60, 3), .035, .01))
    return M('vinil', f, Roughness=.30, Subsurface_Weight=.30, Subsurface_Scale=.12, Subsurface_Radius=(1., .45, .10), Coat_Weight=.55, Coat_Roughness=.10)
KOYU = lambda: M('koyu', Base_Color=(.035, .012, .006, 1), Roughness=.10, Coat_Weight=1., Coat_Roughness=.03)
def yuz_(agz=None, yanak=.8, o=None):
    """agz: (x yarı en, z üst, z alt, düz üst kenar) → içi oyuk gülen ağız"""
    def fn(x, y, z, P):
        d = eli(P, (0, 0, 0), (1, DR, 1))
        if agz: e, u, l = agz; m = np.maximum(eli(P, (0, -.62, u), (e, .52, u - l)), z - u + .10 * (x / e) ** 2 * -1); d = -yumk(-d, m, .035)
        if o: d = -yumk(-d, eli(P, (0, -.62, o[0]), (o[1], .36, o[2])), .03)
        return d
    L = [govde((1.04, .72, 1.04), .017, fn, ten(yanak), 4)]
    if agz: e, u, l = agz; L += [kure_((e * .96, .20, (u - l) * .95), (0, -.24, (u + l) / 2 + .02), M('agz', Base_Color=(.20, .012, .014, 1), Roughness=.5)), kure_((e * .58, .15, (u - l) * .36), (0, -.31, l + (u - l) * .30), et('f0626a', 'c43848', .35, .3, .5)), ver(M('dis', Base_Color=(.95, .93, .88, 1), Roughness=.15, Coat_Weight=.6), dis_(e, u))]
    if o: L.append(kure_((o[1] * .97, .10, o[2] * .97), (0, -.34, o[0]), M('agz2', Base_Color=(.16, .010, .012, 1), Roughness=.55)))
    return L
def kure_(b, yer, m, alt=5): k = kure(alt); k.data.shade_smooth(); k.scale = b; k.location = yer; return ver(m, k)
def dis_(e, u): P, lo = izg(e, .30, .20, .012); x, y, z = P[..., 0], P[..., 1], P[..., 2]; o = duzel(sdf_ag(np.maximum(ykutu(P, (e * .80, .10, .070), .05), np.abs(x) - e * .80).astype(np.float32), .012, lo), 2); o.location = (0, -.46, u - .045); return o
def cizgi(N, r, uc=.35): p = [(x, yv(x, z) - .004, z) for x, z in N]; return tup(p, lambda t: r * (uc + (1 - uc) * np.sin(np.pi * np.clip(t, .0, 1.)) ** .6), KOYU(), 20, None, 70)
def yay(cx, cz, w, h, yon=1): return [(cx + w * t, cz + yon * h * (1 - t * t)) for t in np.linspace(-1, 1, 9)]
def gozl(x=.34, z=.24, a=.115, b=.165): return [yerlestir(kure_((a, .075, b), (s * x, yv(x, z) + .012, z), KOYU()), (s * x, yv(x, z) + .012, z), (0, 0, s * 20), (a, .075, b)) for s in (-1, 1)] + [kure_((.034, .02, .042), (s * x - .035, yv(x, z) - .055, z + .065), M('pr', Base_Color=(1, 1, 1, 1), Roughness=.2, Emission_Color=(1, 1, 1, 1), Emission_Strength=.6), 3) for s in (-1, 1)]
def mutlu(): return [cizgi(yay(s * .35, .16, .17, .17), .050) for s in (-1, 1)]
def kas(egim, z=.52, x=.35): return [cizgi([(s * (x + .15 * t), z + egim * t - .05 * t * t) for t in np.linspace(-1, 1, 7)], .036) for s in (-1, 1)]
def kalp(yer, r, don=(0, 0, 0)):
    def f(x, y, z, P): x, y, z = x / r, y / r, z / r; q = (x * x + 2.4 * y * y + z * z - 1); g = (q ** 3 - x * x * z ** 3 - .11 * y * y * z ** 3); return np.sign(g) * np.abs(g) ** (1 / 3.) * .30 * r
    return yerlestir(govde((1.25 * r, .75 * r, 1.30 * r), .012 * r, f, M('kalp', Base_Color=(.86, .025, .06, 1), Roughness=.10, Subsurface_Weight=.25, Subsurface_Scale=.1, Coat_Weight=1., Coat_Roughness=.03), 10), yer, don)
def el_(s):
    U = [((.0, 0, .0), (.02, -.02, .36), .088), ((.13, 0, .0), (.20, -.02, .33), .084), ((-.13, 0, .0), (-.15, -.01, .30), .082), ((-.17, -.02, -.10), (-.34, -.06, .06), .080)]
    def f(x, y, z, P):
        d = eli(P, (0, 0, -.08), (.23, .12, .23))
        for a, b, r in U: d = yumk(d, kap(P, a, b, r), .05)
        return d
    o = govde((.50, .20, .52), .014, f, ten(0.), 3); return yerlestir(o, (s * .60, -.74, -.52), (12, s * -20, s * 16), (s * -1.0, 1, 1))
def stk_smile(): yuz_(); gozl(); cizgi(yay(0, -.52, .38, .20, 1)[::1] if False else [(.40 * t, -.24 - .22 * (1 - t * t)) for t in np.linspace(-1, 1, 11)], .046, .5); return dict(yuks=.05, agx=False)
def stk_laugh(): yuz_((.50, -.06, -.66)); mutlu(); return dict(yuks=.05)
def stk_wow(): yuz_(None, .55, (-.42, .15, .20)); gozl(.35, .22, .125, .175); kas(.03, .60); return dict(yuks=.05)
def stk_sad(): yuz_(None, .45); gozl(.34, .14, .115, .155); kas(-.12, .44); cizgi([(.27 * t, -.50 + .15 * (1 - t * t)) for t in np.linspace(-1, 1, 11)], .044, .5); yerlestir(doner([(0, .16), (.012, .15), (.045, .06), (.078, -.03), (.070, -.09), (.035, -.125), (0, -.13)], M('yas', Base_Color=(.30, .66, .96, 1), Roughness=.03, Transmission_Weight=.45, IOR=1.33, Coat_Weight=1.), 50, 50), (.50, yv(.50, -.12) - .02, -.12), (0, 6, 0)); return dict(yuks=.05)
def stk_sleepy():
    yuz_(None, .7, (-.42, .085, .075)); [cizgi(yay(s * .35, .16, .17, -.11), .046) for s in (-1, 1)]
    for x, z, r in ((.78, .74, .17), (1.06, 1.08, .115)):
        def f(x_, y, z_, P, r=r): b = r * .26; return np.minimum(np.minimum(kap(P, (-r, 0, r), (r, 0, r), b), kap(P, (-r, 0, -r), (r, 0, -r), b)), kap(P, (r, 0, r), (-r, 0, -r), b))
        yerlestir(govde((r * 1.4, r * .4, r * 1.4), r * .035, f, lake('4d9be8', '1f5fb0', .2, .1), 3), (x, -.55, z), (0, 10, 0))
    return dict(yuks=.05)
def stk_hug(): yuz_((.36, -.10, -.50)); mutlu(); el_(-1); el_(1); return dict(yuks=.05)
def stk_thanks(): yuz_(); mutlu(); cizgi([(.36 * t, -.24 - .20 * (1 - t * t)) for t in np.linspace(-1, 1, 11)], .046, .5); kalp((.74, -.62, .66), .30, (0, 14, 0)); return dict(yuks=.05)
def stk_love_you(): yuz_((.46, -.12, -.64)); [kalp((s * .37, yv(.37, .24) - .02, .22), .235, (0, s * -6, s * 16)) for s in (-1, 1)]; return dict(yuks=.05)
if __name__ == '__main__': cal({k: v for k, v in list(globals().items()) if k.startswith('stk_')})
