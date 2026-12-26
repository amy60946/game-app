"""Okti'nin masası: Görevler, Defter, Ayarlar, Posta sayfalarının fonu → Resources/Art/page_desk.jpg (2048 × 1152) (26 Aralık 2026)
önce masa_doku.py <klasör>, sonra: DOKU=<klasör> [EN=2048 ORN=160] bl.sh arayuz/masa.py <çıktı>
Masa yüzü y = 0, kamera −Y'den bakar (simge atölyesiyle aynı yön); 1 birim = 200 nokta. ORTA (|x| < 3,65) yalnız tahta: üstüne kâğıtlar gelir."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from takim2 import *
import merak as Mk, buluntu as U, bakim as B, simge as Si, menu as Me
D_ = os.environ.get('DOKU', ''); EN_ = int(os.environ.get('EN', 2048))
def resim(ad, veri=False): i = bpy.data.images.load(f'{D_}/{ad}.png', check_existing=True); i.colorspace_settings.name = 'Non-Color' if veri else 'sRGB'; return i
def dokulu(ad, img, f, yuk=None):
    def g(a): t = a.n.nodes.new('ShaderNodeTexImage'); t.image = resim(img); t.interpolation = 'Cubic'; t.extension = 'EXTEND'; a.n.links.new(a.yer(tip='UV'), t.inputs[0]); return f(a, t.outputs[0])
    return M(ad, g)
def masa():
    yk = np.load(f'{D_}/tahta_y.npy'); h, w = yk.shape; n, m = 640, 1138; Z = np.linspace(2.96, -2.96, n); X = np.linspace(-5.26, 5.26, m); iy = np.clip(((2.88 - Z) / 5.76 * h).astype(int), 0, h - 1); ix = np.clip(((X + 5.12) / 10.24 * w).astype(int), 0, w - 1)
    Y = -yk[iy][:, ix]; P = np.stack([np.broadcast_to(X, (n, m)), Y, np.broadcast_to(Z[:, None], (n, m))], -1); F = np.arange(n * m).reshape(n, m); me = bpy.data.meshes.new('masa'); q = np.stack([F[:-1, :-1], F[1:, :-1], F[1:, 1:], F[:-1, 1:]], -1).reshape(-1, 4); me.from_pydata(P.reshape(-1, 3).tolist(), [], q.tolist()); uv = me.uv_layers.new(); lo = q.reshape(-1); uv.data.foreach_set('uv', np.c_[(P.reshape(-1, 3)[lo, 0] + 5.12) / 10.24, (P.reshape(-1, 3)[lo, 2] + 2.88) / 5.76].astype(np.float32).reshape(-1)); me.shade_smooth()
    def f(a, c):
        t = a.n.nodes.new('ShaderNodeTexImage'); t.image = resim('tahta_y', True); t.interpolation = 'Cubic'; t.extension = 'EXTEND'; a.n.links.new(a.yer(tip='UV'), t.inputs[0]); g = a.gur(.8, 5); k = a('SeparateXYZ', 1, i0=a.n.nodes.new('ShaderNodeNewGeometry').outputs['Position'])
        return dict(Base_Color=a.kar(a.ramp(k, (.02, 0.), (.10, .75)), c, '1c0d05'), Roughness=a.ramp(g, (.3, .34), (.7, .50)), Coat_Weight=.22, Coat_Roughness=.24, Normal=a.kab(t.outputs[0], .55, .25, a.kab(a.gur(26, 5), .06, .01)))
    o = bpy.data.objects.new('masa', me); bpy.context.scene.collection.objects.link(o); me.materials.append(dokulu('tahta', 'tahta_r', f)); return o
def yuze(o):
    """Z çevresinde dönmüş parçayı kameraya (−Y) çevirir"""
    from mathutils import Matrix
    o.data.transform(Matrix.Rotation(math.pi / 2, 4, 'X')); o.data.update(); return o
def civi():
    m = pirinc('8a6a3c', '2a1a0c'); L = []
    for a, b in ((0., 1.22), (1.22, 2.37), (2.37, 3.66), (3.66, 4.79), (4.79, 5.76)):
        for x in (-3.47, 3.47):
            for z in (a + .20, b - .20): L.append((x + .02 * math.sin(z * 40), 2.88 - z))
    for i, (x, z) in enumerate(L):
        o = yerlestir(govde((.062, .040, .062), .012, lambda x, y, z, P: eli(P, (0, 0, 0), (.046, .026, .046)), m), (x, -.004, z)); y = yuze(doner([(0, .0), (.060, .0), (.066, .004), (.066, .010), (0, .010)], M('yuva', Base_Color=(.012, .006, .003, 1), Roughness=.9), 40, 30)); y.location = (x, .004, z)
def nesne(f, x, z, olc, don=0., y=None, egim=(0, 0), **q):
    """atölye simgesini masaya koyar: arkası tahtaya değecek kadar ileri çekilir"""
    L = yeni(f, **q); g = grup(L); g.scale = (olc,) * 3; g.rotation_euler = (math.radians(egim[0]), math.radians(don), math.radians(egim[1])); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); ust = -9.
    A = []
    for o in L:
        if o.type != 'MESH': continue
        e = o.evaluated_get(dg).data; v = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', v); m4 = np.array(o.matrix_world); A.append(v.reshape(-1, 3) @ m4[:3, :3].T + m4[:3, 3])
    v = np.vstack(A); c = (v.min(0) + v.max(0)) / 2; g.location = (x - c[0], (y if y is not None else -.012) - v[:, 1].max(), z - c[2]); return g
def harita():
    w, h = 2.10, 2.94; n, m = 130, 100; u, v = np.meshgrid(np.linspace(0, 1, m), np.linspace(0, 1, n)); x, z = (u - .5) * w, (.5 - v) * h; x = x + .012 * np.sin(v * 31) * (u > .995) + .010 * np.sin(v * 53 + 1) * (u > .995); z = z + .012 * np.sin(u * 29) * ((v > .995) | (v < .005)); y = -.030 - .020 * np.sin(u * 5 + v * 3) ** 2 - .012 * np.sin(v * 9 + u * 2) ** 2
    k = np.clip((u + v - 1.62) / .38, 0, 1); R = .20; s = k * .52; a = np.clip(s / R, 0, 2.6); d = np.array([-.70, .714]); geri = s - R * np.sin(a) * (a < 2.6) - np.where(a >= 2.6, R * math.sin(2.6) - (s - R * 2.6), 0); x = x + d[0] * np.maximum(geri, 0); z = z + d[1] * np.maximum(geri, 0); y = y - R * (1 - np.cos(a))
    k = np.clip((u - v - .80) / .20, 0, 1); y = y - .20 * k ** 1.7
    o = orgu(np.stack([x, y, z], -1), None); me = o.data; me.materials.clear(); lay = me.uv_layers.active or me.uv_layers.new(); iv = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', iv); lay.data.foreach_set('uv', np.c_[u.reshape(-1)[iv], 1 - v.reshape(-1)[iv]].astype(np.float32).reshape(-1))
    def f(a, c):
        ark = a.n.nodes.new('ShaderNodeNewGeometry').outputs['Backfacing']; return dict(Base_Color=c, Roughness=.86, Sheen_Weight=.08, Subsurface_Weight=.08, Subsurface_Scale=.03, Normal=a.kab(a.gur(9, 6), .16, .03, a.kab(a.gur(120, 3), .08, .004)))
    me.materials.append(dokulu('harita', 'harita_r', f)); duzenle(o, 'SOLIDIFY', thickness=.010, offset=0.); me.shade_smooth(); return yerlestir(o, (-4.93, 0, -.02), (0, 3.5, 0))
YES = (('5d9a34', '2a5a1c', '9ac760'), ('4d8c33', '24521c', '8abc58'), ('6da83c', '35661f', 'a9d26c'))
def palmiye(kok, uc, sar, en=.80, n=30, toh=0, y0=-.42, renk=0):
    """tüylü palmiye dalı: kıvrık sap + iki yanda ince, damarlı yaprakçıklar"""
    a, b = np.array([kok[0], y0, kok[1]]), np.array([uc[0], y0 + .18, uc[1]]); o = (a + b) / 2 + np.array([sar[0], -.22, sar[1]]); c = cr([a, (a + o) / 2 + (o - (a + b) / 2) * .3, o, (b + o) / 2 + (o - (a + b) / 2) * .3, b], 80); boru(c, np.linspace(.040, .010, 80), et('8fae4a', '55722a', .5, .2, .3)); T = np.gradient(c, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); L = []; q = h3(np.arange(n * 2), toh)
    for i in range(n):
        for s in (-1, 1):
            j = int(6 + 72 * i / n); t = T[j]; y = np.cross(t, [0, -1, 0]) * s; k = i / n; r = q[i * 2 + (s > 0)]; bo = en * (math.sin(math.pi * (k * .86 + .12)) ** .55) * (.90 + .20 * r[0]); g = t * (.55 + .35 * k + .10 * r[1]) + y * .85; g /= np.linalg.norm(g); p0 = c[j]; p1 = p0 + g * bo * .5 + np.array([0, -.07 - .05 * r[2], 0]) * bo; p2 = p0 + g * bo + np.array([0, .16 + .16 * r[1], 0]) * bo + t * .05 * bo
            L.append(yaprakla([p0, p1, p2], lambda u: .046 * np.sin(np.pi * np.clip(u ** .8 * .95 + .05, 0, 1)) ** .75, bitki(*YES[(renk + int(r[2] * 3)) % 3], True), .005, .55, .0, 22, 7))
    return L
def egrelti(kok, uc, sar, en=.52, n=34, toh=0, y0=-.24, renk=1):
    """eğrelti: her yaprakçık kendi içinde dişli"""
    a, b = np.array([kok[0], y0, kok[1]]), np.array([uc[0], y0 + .10, uc[1]]); o = (a + b) / 2 + np.array([sar[0], -.10, sar[1]]); c = cr([a, o, b], 90); boru(c, np.linspace(.024, .006, 90), et('6f8a34', '3f5520', .5, .2, .3)); T = np.gradient(c, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); q = h3(np.arange(n * 2), toh + 50)
    for i in range(n):
        for s in (-1, 1):
            j = int(5 + 82 * i / n); t = T[j]; y = np.cross(t, [0, -1, 0]) * s; k = i / n; r = q[i * 2 + (s > 0)]; bo = en * (1 - k) ** .8 * min(1, .55 + k * 4) + .035; g = y + t * (.34 + .12 * r[0]); g /= np.linalg.norm(g); p0 = c[j]
            yaprakla([p0, p0 + g * bo * .5 + np.array([0, -.03, 0]) * bo, p0 + g * bo + t * .10 * bo + np.array([0, .12 * r[1], 0]) * bo], lambda u, bo=bo: (.050 + .040 * bo) * (1 - u) ** .45 * (.74 + .26 * np.abs(np.sin(u * np.pi * max(3, bo * 22)))) * np.clip(u * 14 + .3, 0, 1), bitki(*YES[(renk + int(r[2] * 2)) % 3]), .005, .30, .0, 44, 7)
def ebegumeci(x, z, r, don=0.):
    """amber çiçeği: beş geniş kırışık taç yaprağı, uzun sarı dişi organ"""
    def tac(a):
        u, v = a('SeparateXYZ', 0, i0=a.yer(tip='UV')), a('SeparateXYZ', 1, i0=a.yer(tip='UV')); k = a.mat('ABSOLUTE', a.mat('SUBTRACT', v, .5)); d = a.mat('SINE', a.mat('ADD', a.mat('MULTIPLY', v, 58.), a.mat('MULTIPLY', a.gur(4, 5), 9.))); c = a.kar(a.ramp(u, (.05, 1.), (.42, 0.)), a.kar(a.ramp(u, (.35, 0.), (1., 1.)), 'e8447a', 'f7a2bd'), '8e0f3a'); c = a.kar(a.ramp(d, (.55, 0.), (1., .30)), c, 'c02a5e'); c = a.kar(a.ramp(k, (.44, 0.), (.5, .45)), c, 'fbd0dd'); return dict(Base_Color=c, Normal=a.kab(d, .09, .02, a.kab(a.gur(7, 5), .35, .05)))
    m = M('ebeg', tac, Roughness=.48, Subsurface_Weight=.45, Subsurface_Scale=.10, Subsurface_Radius=(1., .30, .30), Sheen_Weight=.25); L = []
    for i in range(5):
        b = math.radians(don) + i * 2 * math.pi / 5; e = np.array([math.cos(b), 0, math.sin(b)]); on = np.array([0, -1., 0]); L.append(yaprakla([e * .06 * r + on * .02 * r * i, e * .48 * r + on * (.26 + .02 * i) * r, e * .82 * r + on * (.27 + .02 * i) * r, e * 1.04 * r + on * (.12 + .02 * i) * r], lambda t: .47 * r * np.clip(t * 1.7 + .12, 0, 1) ** .7 * np.clip((1.035 - t) * 5.5, 0, 1) ** .5, m, .010 * r, -.10, .13, 60, 41))
    s = cr([(0, -.10 * r, 0), (.10 * r, -.55 * r, .06 * r), (.26 * r, -.86 * r, .16 * r)], 40); L += [boru(s, np.linspace(.040, .024, 40) * r, et('f6d9a0', 'e8a04a', .5, .4, .3))]; g = h3(np.arange(46), 3); j = (16 + g[:, 0] * 22).astype(int); y = g - .5; y[:, 1] *= .6; y /= np.linalg.norm(y, axis=1, keepdims=True); L += [serp(*kucuk(.026 * r, .026 * r, .026 * r, 1), s[j] + y * .095 * r, y, et('ffc52e', 'd98208', .7, .2, .1)), serp(*kucuk(.030 * r, .030 * r, .030 * r, 2), s[-1] + (h3(np.arange(5), 9) - .5) * .11 * r, y[:5], et('d8294e', '8e0f2e', .4, .3, .3))]
    return grup([o for o in bpy.context.scene.objects if o.parent is None and o in duzles(L)], yer=(x, -.86, z), don=(14, 0, -10))
def plumeria(x, z, r, don=0., y=-.10, egim=(10, 0, 8)):
    def tac(a):
        u, v = a('SeparateXYZ', 0, i0=a.yer(tip='UV')), a('SeparateXYZ', 1, i0=a.yer(tip='UV')); c = a.kar(a.ramp(u, (.12, 1.), (.62, 0.)), 'fffaf0', 'f8bb2c'); c = a.kar(a.ramp(u, (.02, .9), (.26, 0.)), c, 'e07a16'); return dict(Base_Color=c, Normal=a.kab(a.mat('SINE', a.mat('MULTIPLY', v, 70.)), .07, .02, a.kab(a.gur(5, 4), .14, .05)))
    m = M('plum', tac, Roughness=.40, Subsurface_Weight=.40, Subsurface_Scale=.10, Coat_Weight=.15); L = []
    for i in range(5):
        b = math.radians(don) + i * 2 * math.pi / 5; e = np.array([math.cos(b), 0, math.sin(b)]); f = np.array([-e[2], 0, e[0]]); on = np.array([0, -1., 0]); o = yaprakla([e * .03 * r, e * .42 * r + on * .17 * r + f * .05 * r, e * .80 * r + on * .16 * r + f * .02 * r, e * 1.02 * r + on * .05 * r - f * .03 * r], lambda t: .335 * r * np.clip(t * 2.1 + .16, 0, 1) ** .8 * np.clip((1.02 - t) * 3.4, 0, 1) ** .55, m, .016 * r, .20, .0, 50, 25, uste=tuple(-on + f * .34)); L.append(o)
    return grup(L, yer=(x, y, z), don=egim)
def buyutec(x, z, don, R=.47):
    pr = pirinc('c9973f', '4a2c10'); hl = yuze(doner([(R - .055, -.05), (R - .02, -.075), (R + .03, -.06), (R + .055, 0), (R + .03, .06), (R - .02, .075), (R - .055, .05), (R - .035, 0), (R - .055, -.05)], pr, 160, 60)); L = [hl]; L.append(yuze(doner([(0, -.045), (R * .5, -.036), (R - .04, -.010), (R - .04, .010), (R * .5, .036), (0, .045)], camm('f4fbfa', .0, 1.45), 160, 60)))
    def sap(a): return dict(Base_Color=a.kar(a.ramp(a.gur(1., 6, .6, a('VectorMath', 0, i0=a.yer(), i1=(16., 16., 1.6), operation='MULTIPLY')), (.32, 0.), (.68, 1.)), '4a1d0c', '94452033'[:6]), Roughness=.30, Coat_Weight=.6, Coat_Roughness=.08)
    L.append(yerlestir(doner([(0, 0), (.050, 0), (.056, .03), (.050, .06), (.058, .09), (.058, .20), (.048, .22), (.048, .24), (0, .24)], pr, 48, 40), (0, 0, -R - .28))); L.append(yerlestir(doner([(0, 0), (.055, .01), (.088, .08), (.092, .30), (.070, .62), (.060, .86), (.052, 1.02), (0, 1.02)], M('sapb', sap), 60, 60), (0, 0, -R - 1.26))); L.append(yerlestir(govde((.10, .10, .08), .02, lambda x, y, z, P: eli(P, (0, 0, 0), (.066, .066, .05)), pr), (0, 0, -R - 1.27)))
    return grup(L, yer=(x, -.10, z), don=(0, don, 0))
def kalem(x, z, don):
    def sap(a): return dict(Base_Color=a.kar(a.ramp(a.gur(1., 6, .6, a('VectorMath', 0, i0=a.yer(), i1=(24., 24., 2.), operation='MULTIPLY')), (.32, 0.), (.68, 1.)), '4e1c0c', 'a04a22'), Roughness=.28, Coat_Weight=.6, Coat_Roughness=.08)
    pr = pirinc('d8a848', '5a3812'); L = [doner([(0, -1.0), (.022, -.99), (.034, -.8), (.044, -.2), (.050, .28), (.052, .40), (0, .40)], M('ksap', sap), 40, 80), doner([(0, .36), (.056, .36), (.060, .39), (.054, .42), (.054, .54), (.060, .57), (.052, .60), (.040, .62), (0, .62)], pr, 48, 50)]
    u = np.linspace(0, 1, 40)[:, None]; v = np.linspace(-1, 1, 17)[None]; w = .052 * (1 - u) ** .62 * (1 + .35 * np.sin(np.pi * np.clip(u * 1.5, 0, 1))) + .0015; a = v * 1.25; L.append(duzle(orgu(np.stack([w * np.sin(a), -.030 * np.cos(a) * (1 - u * .8) + .012, .60 + .40 * u + 0 * v], -1), pr))); L.append(boru([(0, -.028, .72), (0, -.012, .985)], .0022, M('yarik', Base_Color=(.01, .006, .004, 1), Roughness=.8)))
    return grup(L, yer=(x, -.060, z), don=(0, don, 0))
def duzle(o): duzenle(o, 'SOLIDIFY', thickness=.006, offset=0.); o.data.shade_smooth(); return o
def murekkep(x, z, r=.30):
    """sekizgen mavi cam hokka, içinde mürekkep"""
    cm = M('hokka', Base_Color=(.22, .50, .90, 1), Roughness=.02, Transmission_Weight=.96, IOR=1.48); oc = lambda x, z, k: max(abs(x), abs(z), (abs(x) + abs(z)) * .7071) - k
    d = govde((r * 1.2, .24, r * 1.2), .018, lambda x, y, z, P: np.maximum(np.maximum(np.maximum(np.abs(x), np.abs(z)), (np.abs(x) + np.abs(z)) * .7071) - (r - np.clip(-y - .06, 0, 1) * .55), np.abs(y) - .16), cm, 2); b = yuze(doner([(.10, .10), (.10, .24), (.115, .265), (.150, .265), (.160, .245), (.150, .22), (.135, .20), (.135, .10)], cm, 80, 50)); m = yuze(doner([(0, -.13), (r * .80, -.13), (r * .80, .02), (r * .5, .055), (0, .055)], M('murek', Base_Color=(.004, .008, .040, 1), Roughness=.05), 80, 40)); return grup([d, b, m], yer=(x, -.17, z), don=(0, 14, 0))
def mantar(x, z): 
    def f(a): g = a.gur(14, 6, .7); return dict(Base_Color=a.kar(a.ramp(g, (.30, 1.), (.50, 0.)), 'd0a26c', '7a4c26'), Normal=a.kab(g, .6, .03), Roughness=.9)
    return yerlestir(doner([(0, -.14), (.100, -.14), (.112, -.125), (.128, .125), (.118, .14), (0, .14)], M('mantar', f), 60, 50), (x, -.125, z), (6, 62, 20))
def halat_():
    c = []
    for t in np.linspace(0, 1, 420): a = 1.9 + t * 2 * math.pi * 3.35; r = 1.18 - .92 * t; c.append((4.98 + r * math.cos(a), -.115 - .012 * math.sin(a * 7), -1.93 + r * math.sin(a)))
    k = cr([(4.86, -.115, -.86), (4.42, -.125, -.98), (4.10, -.125, -1.22), (3.90, -.115, -1.62), (3.84, -.115, -2.1), (3.98, -.115, -2.62), (4.30, -.115, -3.1)], 160); R = halatb(k, .105, halat('c4a26c')); R += halatb([q for q in c], .105, halat('bf9c66')); u = cr([(4.80, -.115, -.845), (5.02, -.115, -.83)], 20)
    q = np.linspace(0, 2 * math.pi, 40, endpoint=False)
    for i in range(7): boru(np.c_[np.full(40, 4.66 + i * .026), -.118 + .116 * np.cos(q), -.90 + i * .006 + .116 * np.sin(q)], .014, M('sar', Base_Color=(.04, .16, .42, 1), Roughness=.7), True, 10)
    return R
def isikla():
    s = bpy.context.scene; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; bg = next(q for q in w.node_tree.nodes if q.type == 'BACKGROUND'); bg.inputs[0].default_value = (.62, .74, .92, 1); bg.inputs[1].default_value = .42
    def alan(yer, bak, en, boy, guc, renk, yans=True): l = bpy.data.objects.new('a', bpy.data.lights.new('a', 'AREA')); l.data.shape = 'RECTANGLE'; l.data.size, l.data.size_y = en, boy; l.data.energy = guc; l.data.color = renk; l.location = yer; l.rotation_euler = (Vector(yer) - Vector(bak)).to_track_quat('Z', 'Y').to_euler(); s.collection.objects.link(l); l.visible_glossy = yans
    g = bpy.data.objects.new('gun', bpy.data.lights.new('gun', 'SUN')); g.data.energy = 2.75; g.data.angle = math.radians(2.2); g.data.color = (1, .90, .74); g.rotation_euler = Vector((-.62, -.80, .56)).to_track_quat('Z', 'Y').to_euler(); s.collection.objects.link(g); alan((-7, -8, 6), (0, 0, 0), 5, 5, 430, (1, .95, .86)); alan((8, -6, -2), (2, 0, 0), 4, 6, 170, (.86, .93, 1), False)
if __name__ == '__main__':
    temiz(); import parca; parca.CV = pirinc('b98a45', '3f260c'); masa(); civi(); harita(); nesne(Mk.cu_compass, -4.50, -.28, .47, 0., y=-.10)
    ebegumeci(-4.22, 1.84, .47, 20); palmiye((-5.6, 2.35), (-2.95, 2.86), (.0, .22), .80, 30, 1); palmiye((-5.35, 3.1), (-4.72, 1.05), (.16, .0), .62, 26, 2, -.62, 2); palmiye((-5.5, 3.05), (-3.6, 2.0), (.2, .3), .66, 26, 5, -.30, 1)
    egrelti((-5.35, -2.95), (-5.02, -1.26), (.04, 0), .34, 30, 3); egrelti((-5.4, -2.72), (-3.70, -2.80), (0, .05), .36, 32, 4, -.26, 0)
    nesne(U.shell_starfish, -4.27, -1.60, .42, -8); nesne(U.shell_scallop, -4.86, -1.80, .27, 24); nesne(U.shell_spiral, -4.20, -2.24, .30, -62)
    egrelti((5.5, 2.98), (3.28, 2.42), (0, .10), .50, 36, 6, -.34, 2); egrelti((5.45, 2.9), (4.86, 1.58), (.10, 0), .36, 30, 7, -.44); buyutec(4.42, 1.32, -38); kalem(4.18, -.32, 7); murekkep(4.66, -.02); mantar(4.74, -.60)
    palmiye((5.3, -2.2), (4.35, -.72), (-.05, .1), .60, 22, 8, -.05, 1); palmiye((5.0, -2.4), (5.35, -.76), (-.05, .1), .5, 18, 9, -.05, 0); halat_(); plumeria(4.18, -2.50, .30, 12, -.32); plumeria(4.66, -2.70, .25, 50, -.33, (14, 0, -8))
    L = yeni(palmiye, (-6.2, 4.4), (.6, 1.3), (.2, .5), 1.25, 26, 11, -3.4) + yeni(palmiye, (-6.6, 1.4), (-1.6, -1.2), (.2, .5), 1.1, 24, 12, -3.1) + yeni(palmiye, (6.9, 3.2), (3.2, .2), (.2, .5), 1.0, 24, 13, -2.6)
    for o in L: o.visible_camera = o.visible_glossy = o.visible_transmission = False          # kadraj dışındaki dalların yumuşak gölgesi
    isikla(); s = bpy.context.scene; malzeme.BAKIS = ('Standard', 'None'); s.render.image_settings.file_format = 'PNG'; foto(f'{ARG[0]}/masa.png', EN_, EN_ * 9 // 16, 10.24, int(os.environ.get('ORN', 160)), 0., 110, (0, 0, 0), float(os.environ.get('POZ', 0)))
