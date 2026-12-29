"""Oyunun kendi arayüz görselleri (25 Aralık 2026): önizlemede onaylanan malzemeler (çekiçlenmiş pirinç, halat, eskimiş ahşap, deniz camı, yırtık kâğıt).
bl.sh arayuz/oyun.py <çıktı> [ad…]   → <çıktı>/<ad>.png; oyuna kur.py yerleştirir. Eylem simgeleri tek dilde: pirinç kabartma + deniz camı su."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from parca import *
# ---------- düz biçimler (x sağ, z yukarı; içerisi eksi)
def duz(yx=.95, yz=.95, y=.17, h=.012): X, l = izg(yx, y, yz, h); return X, l, X[:, 0, :, 0], X[:, 0, :, 2], h
def daire(x, z, cx, cz, r): return np.hypot(x - cx, z - cz) - r
def elips(x, z, cx, cz, a, b, don=0.): c, s = math.cos(don), math.sin(don); u, v = (x - cx) * c + (z - cz) * s, -(x - cx) * s + (z - cz) * c; return (np.hypot(u / a, v / b) - 1) * min(a, b)
def cizgi(x, z, P, r):
    P = np.asarray(P, float); d = np.full(x.shape, 9.)
    for a, b in zip(P[:-1], P[1:]): e = b - a; t = np.clip(((x - a[0]) * e[0] + (z - a[1]) * e[1]) / max(e @ e, 1e-9), 0, 1); d = np.minimum(d, np.hypot(x - a[0] - e[0] * t, z - a[1] - e[1] * t))
    return d - r
def cokgen(x, z, A, r=0.):
    A = np.asarray(A, float); q = np.stack([x, z], -1); d = np.full(x.shape, 9.); s = np.ones(x.shape)
    for i in range(len(A)):
        a, b = A[i], A[i - 1]; e = b - a; w = q - a; k = w - e * np.clip((w @ e) / (e @ e), 0, 1)[..., None]; d = np.minimum(d, np.linalg.norm(k, axis=-1)); c = np.stack([q[..., 1] >= a[1], q[..., 1] < b[1], e[0] * w[..., 1] > e[1] * w[..., 0]], -1); s = np.where(c.all(-1) | (~c).all(-1), -s, s)
    return d * s - r
def kabart(D, X, lo, h, mat, kal=.05, r=.04, y=0., kubbe=0.):
    """düz biçimi yuvarlak kenarlı kabartmaya çevirir; kubbe ortayı şişirir (metalde ışık gezinir)"""
    d = D[:, None, :] * np.ones((1, X.shape[1], 1)); u = np.abs(X[..., 1]) - kal + r - kubbe * np.sqrt(np.clip(-d / .22, 0, 1) + 1e-6); d = d + r; o = duzel(sdf_ag(np.minimum(np.maximum(d, u), 0) + np.hypot(np.maximum(d, 0), np.maximum(u, 0)) - r, h, lo), 3); o.location = (0, y, 0); return ver(mat, o)
altin = lambda: pirinc('dba94a', '5a3510', .35)
su = lambda ton='2f9fb0', koyu='125f74': seramik(ton, koyu, .25, .5)
def dalga(z0, gen=.86, boy=.075, r=.062, faz=0., mat=None, y=-.05): t = np.linspace(-gen, gen, 90); boru(np.c_[t, np.full(90, y), z0 + boy * np.sin(t * 7.2 + faz)], np.interp(np.abs(t), [0, gen * .86, gen], [r, r * .9, r * .25]), mat or su(), n=22)
def damla(x, z, r): k = kure(5); k.data.shade_smooth(); k.location = (x, -.06, z); k.scale = (r, r * .8, r * 1.15); ver(su('7fd0d8', '2f8fa6'), k)
def ok(yon=1, z=0., s=1.): return [(0 + 0 * s, z + yon * .62 * s), (.52 * s, z + yon * .06 * s), (.22 * s, z + yon * .06 * s), (.22 * s, z - yon * .52 * s), (-.22 * s, z - yon * .52 * s), (-.22 * s, z + yon * .06 * s), (-.52 * s, z + yon * .06 * s)]
def tek(f, **k): X, l, x, z, h = duz(); k.setdefault('kubbe', .075); return kabart(f(x, z), X, l, h, altin(), **k)
# ---------- eylemler
def act_jump(): tek(lambda x, z: cokgen(x, z, ok(1, -.04, 1.18), .03))
def act_dive(): tek(lambda x, z: cokgen(x, z, ok(-1, -.16, .98), .03)); dalga(.50); dalga(.72, .70, .06, .05, 1.2, su('58bcc6', '1f7f95')); [damla(*q) for q in ((-.62, -.10, .075), (.64, -.02, .06), (.55, -.42, .085), (-.52, -.50, .055))]
def act_surface(): tek(lambda x, z: cokgen(x, z, ok(1, .16, .98), .03)); dalga(-.52); dalga(-.74, .74, .06, .05, 1.2, su('58bcc6', '1f7f95')); [damla(*q) for q in ((-.62, .30, .06), (.62, .22, .075), (.52, .62, .05))]
def act_swim():
    A = np.array([(-.62 + .60 * (1 - math.cos(t)), -.02 + .56 * math.sin(t)) for t in np.linspace(.05, 2.45, 40)]); tek(lambda x, z: np.minimum(cizgi(x, z, A, .115), cokgen(x, z, [(.72, -.02), (.17, .20), (.66, .52)], .03)))
    dalga(-.30, .88, .08, .070); dalga(-.55, .80, .07, .062, 1.3, su('58bcc6', '1f7f95')); dalga(-.78, .62, .06, .052, 2.6, su('1f7f95', '0d4b60'))
def act_play(): tek(lambda x, z: cokgen(x, z, [(-.46, .66), (.70, 0), (-.46, -.66)], .10), kal=.075, r=.06)
def act_enter():                                                                   # kemerli kapı ve içeri giren ok
    X, l, x, z, h = duz(); kemer = lambda g, t: np.where(z > .10, np.hypot(x + .22, z - .10) - g, np.maximum(np.abs(x + .22) - g, -(z + t)))
    ver(ahsap('8d5c33', '3e2413', 'Z', .3, .8), kabart(kemer(.52, .80), X, l, h, altin(), .03, .02, .05)); kabart(np.maximum(kemer(.66, .86), -kemer(.50, .95)), X, l, h, altin(), .06, .03, 0., .05)
    kabart(cokgen(x + .06, z + .12, [(-.24, 0), (.28, .40), (.28, .16), (.74, .16), (.74, -.16), (.28, -.16), (.28, -.40)], .03), X, l, h, pirinc('f0c56a', '7a4a18', .3), .055, .04, -.13, .05)
def act_glide():                                                                   # yelken kanat: pirinç iskelet, keten dilimler; altında rüzgâr
    X, l, x, z, h = duz(); dis = cokgen(x, z, [(0, .76), (.92, -.02), (.46, .14), (0, .02), (-.46, .14), (-.92, -.02)], .0)
    for i, r in ((-1, 'd8663a'), (1, 'd8663a'), (0, 'efe2c4')): m = np.abs(np.degrees(np.arctan2(x, .80 - z))) - 21; kabart(np.maximum(dis, (m if i == 0 else np.maximum(-m, -i * x)) * .02), X, l, h, keten(r, '9d3f1f' if i else 'd2b987', 120.), .022, .012, .01)
    kabart(np.minimum.reduce([cizgi(x, z, [(0, .78), (.92, -.02)], .045), cizgi(x, z, [(0, .78), (-.92, -.02)], .045), cizgi(x, z, [(0, .80), (0, -.10)], .045), cizgi(x, z, [(-.60, .24), (.60, .24)], .028)]), X, l, h, altin(), .05, .035, -.03)
    for z0, x0, g, k in ((-.34, -.66, 1.0, .17), (-.70, -.46, .60, .11)):
        a = np.linspace(-np.pi / 2, np.pi * .95, 50); P = np.r_[np.c_[np.linspace(x0, x0 + g, 40), z0 + .025 * np.sin(np.linspace(0, 6, 40))], np.c_[x0 + g + k * np.cos(a), z0 + k + k * np.sin(a)]]; m = len(P); boru(np.c_[P[:, 0], np.full(m, -.05), P[:, 1]], np.interp(np.arange(m) / m, [0, .12, .8, 1], [.012, .045, .045, .016]), su('d9ecec', '8fbcc4'), n=18)
def act_talk():
    X, l, x, z, h = duz(); d = np.hypot(np.maximum(np.abs(x) - .48, 0), np.maximum(np.abs(z - .14) - .22, 0)) - .32; d = np.minimum(d, cokgen(x, z, [(-.46, -.30), (-.08, -.34), (-.52, -.80)], .03)); kabart(d, X, l, h, altin(), .07, .055)
    for i in (-1, 0, 1): k = kure(5); k.data.shade_smooth(); k.location = (.36 * i, -.10, .14); k.scale = (.115, .06, .115); ver(su('1f7f95', '0d4b60'), k)
def act_walk():                                                                    # yan yana iki ayak izi
    def iz(x, z, cx, cz, s): u, v = (x - cx) * s / 1.32, (z - cz) / 1.32; return 1.32 * np.minimum.reduce([elips(u, v, .02, .10, .185, .20), elips(u, v, .0, -.22, .135, .17), cizgi(u, v, [(.02, .0), (0, -.2)], .115), daire(u, v, -.15, .385, .078), daire(u, v, -.015, .425, .062), daire(u, v, .095, .400, .054), daire(u, v, .185, .340, .046)])
    tek(lambda x, z: np.minimum(iz(x, z, -.40, -.34, -1), iz(x, z, .40, .20, 1)), kal=.05, r=.035)
def act_bell():
    P = [(.10, .52), (.30, .44), (.38, .20), (.42, -.10), (.52, -.34), (.66, -.46), (.68, -.54), (.62, -.58), (0, -.58)]; n = 64; a = np.linspace(0, 2 * np.pi, n, endpoint=False); q = np.array([(r * math.cos(b), r * math.sin(b), z) for r, z in P for b in a]); F = [[i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j] for i in range(len(P) - 1) for j in range(n)]
    o = nesne('can', q, np.array(F)); duzenle(o, 'SUBSURF', levels=2, render_levels=2); o.data.shade_smooth(); o.scale = (1.06, .7, 1.12); ver(altin(), o); boru(np.array([(.13 * math.cos(b), 0, .70 + .13 * math.sin(b)) for b in np.linspace(0, 2 * np.pi, 60, endpoint=False)]), .045, altin(), True); k = kure(5); k.data.shade_smooth(); k.location = (0, -.12, -.70); k.scale = (.15,) * 3; ver(pirinc('a5722f', '40220a'), k)
# ---------- parçalar
def act_base():                                                                    # kesilmiş kütük, halat çember (Zıpla düğmesinin tabanı)
    zipla(); O = [o for o in bpy.context.scene.objects if o.type == 'MESH']; bpy.data.objects.remove(O[-1])
def hap(yx, yz, r, mat, n=60): a = np.linspace(-np.pi / 2, np.pi / 2, n); s = np.r_[np.c_[yx + yz * np.cos(a), yz * np.sin(a)], np.c_[-yx - yz * np.cos(a), -yz * np.sin(a)]]; return boru(np.c_[s[:, 0], 0 * s[:, 0], s[:, 1]], r, mat, True, 28)
def gk_capsule():                                                                  # pirinç boru çerçeve, içi koyu deniz camı (oyun rengi üstüne koyar)
    hap(.98, .90, .085, pirinc('c4954a', '4a2c10', .3)); X, l, x, z, h = duz(1.98, 1.0, .06, .02); kabart(np.hypot(np.maximum(np.abs(x) - .98, 0), z) - .88, X, l, h, su('2b7c8c', '123f4c'), .03, .02, .05)
def gk_disc(): lomboz(); X, l, x, z, h = duz(1.0, 1.0, .06, .02); kabart(np.hypot(x, z) - .84, X, l, h, keten('f2e6cb', 'd9c08e', 160.), .02, .015, .06)
def gk_glass():                                                                    # kapsülün içi: açık renkli cam; oyun kendi rengiyle çarpar
    X, l, x, z, h = duz(1.98, 1.0, .10, .012); kabart(np.hypot(np.maximum(np.abs(x) - .98, 0), z) - .97, X, l, h, seramik('f4f6f6', 'cfd6d8', .30, .5), .05, .05, 0., .02)
def gk_face():                                                                     # yuvarlağın içi: açık keten; oyun kendi rengiyle çarpar
    X, l, x, z, h = duz(1.0, 1.0, .10, .012); kabart(np.hypot(x, z) - .97, X, l, h, keten('fbf8f0', 'd8d2c4', 150.), .04, .035)
def gk_gem(): rozet()
def tabela_ad():                                                                   # ipe asılı eski tahta
    A = ahsap('9a7a56', '4a3322', 'X', .10, .8); tahta(3.7, .80, .16, A, (0, 0, 0), 0, .018, 4, .05)
    for s in (-1, 1): halatb(np.c_[np.full(60, s * 1.42), np.full(60, -.02), np.linspace(.30, 1.3, 60)], .038, halat()); halatb(np.array([(s * 1.42 + .075 * math.cos(b), -.10, .27 + .075 * math.sin(b)) for b in np.linspace(0, 2 * np.pi, 60, endpoint=False)]), .03, halat(), kapali=True); civi(s * 1.70, .22); civi(s * 1.70, -.22)
def cubukla(dolu):                                                                 # deneyim çubuğu: pirinç başlıklı cam boru (kural: doluluk 4 % … 96 %)
    global np; g = np.linspace; np.linspace = lambda a, b, n, **k: g(a * (1.54 / 1.9) if a == -1.9 else a, b * (1.54 / 1.9) if b == 1.9 else b, n, **k)
    try: cubuk(dolu)
    finally: np.linspace = g
    for o in bpy.context.scene.objects:
        if o.type == 'MESH' and min(v[0] for v in o.bound_box) * max(v[0] for v in o.bound_box) > 0: o.location.x -= math.copysign(.36, o.bound_box[0][0])
def gk_bar(): cubukla(False)
def gk_bar_fill(): cubukla(True)
def gk_stick():                                                                    # oynatma kolunun yuvası: halat + pirinç halka, içinde deniz camı kum
    halka(); X, l, x, z, h = duz(1.0, 1.0, .06, .02)
    def f(a): return dict(Base_Color=a.kar(a.ramp(a.gur(1.6, 6, .6), (.3, '5d827f'), (.7, '8fb0a4')), a.ramp(a.gur(60, 3, .8), (.35, 'c9cdb4'), (.55, '6f9089')), 'b9c4ae', 'MULTIPLY') if 0 else a.ramp(a.gur(2.2, 7, .62), (.3, '587c7a'), (.7, '93b1a3')), Normal=a.kab(a.gur(9, 5), .12, .03))
    kabart(np.hypot(x, z) - .76, X, l, h, M('kum', f, Roughness=.55), .02, .015, .06)
def gk_parchment(): kagit_yirtik(3.86, 1.88)
def kagit_serit(): kagit_yirtik(3.5, .92)
def kagit_yirtik(W, H):
    o = kagit(W, H, (0, 0, 0), 'f1e5cb', 'd8bf90', 5, .014); v = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', v); v = v.reshape(-1, 3); n = fbm(np.c_[v[:, 0] * 3.2, v[:, 1] * 0, v[:, 2] * 3.2] + 7, 5, 9); k = np.maximum(np.abs(v[:, 0]) / (W / 2) - 1 + .10 / W, 0) * 0; v[:, 2] *= 1 + .05 * n * (np.abs(v[:, 2]) / (H / 2)) ** 4; v[:, 0] *= 1 + .012 * n * (np.abs(v[:, 0]) / (W / 2)) ** 8; o.data.vertices.foreach_set('co', v.ravel()); o.data.update()
E1 = {a: (512, 512, 1.92) for a in 'act_jump act_dive act_surface act_swim act_play act_enter act_glide act_talk act_walk act_bell'.split()}
EN = dict(E1, act_base=(512, 512, 2.12), gk_capsule=(512, 256, 3.98), gk_disc=(512, 512, 2.04), gk_glass=(512, 256, 3.98), gk_face=(384, 384, 2.0), gk_gem=(256, 256, 2.12), tabela_ad=(1000, 480, 4.05), kagit_serit=(1000, 290, 3.72), gk_bar=(1000, 132, 3.58), gk_bar_fill=(1000, 132, 3.58), gk_stick=(640, 640, 2.0), gk_parchment=(512, 256, 4.0))
if __name__ == '__main__':
    import parca, simge
    for ad in ARG[1:]:
        temiz(); parca.CV = pirinc('b98a45', '3f260c'); globals()[ad](); W, H, g = EN[ad]; isik(.85); ol = float(os.environ.get('OLCEK', 1))
        foto(os.path.join(ARG[0], ad + '.png'), int(W * ol), int(H * ol), g, int(os.environ.get('ORN', 96)), .02 if ad[:3] != 'act' or ad == 'act_base' else .10, 200, (0, 0, .35) if ad == 'tabela_ad' else (0, 0, 0)); say(ad)
