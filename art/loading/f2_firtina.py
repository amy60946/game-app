# Açılış filmi 2. kare: fırtına gecesi — adanın feneri SÖNÜK, ağaçlar eğilmiş, yuvarlak iri dalgalar, uzakta tek yumuşak şimşek (film_2_firtina.jpg).
# Güven duygusu: fenerin dibindeki evin penceresi ılık. Bulutlar a1–a4 levhaları (ters asılı: karnı sarkan fırtına tavanı).
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from f_ortak import *
from ortak import _WG, _co

CAM = V((146, 24, 6.5)); TGT = V((62, 53, 20.5))
FW = (TGT - CAM).normalized(); FH = V((FW.x, FW.y, 0)).normalized(); RT = V((FH.y, -FH.x, 0))          # bakış, yatay bakış, ekran sağı

def deniz(x, y, sd):
    """İri, yuvarlak sırtlı ölü dalgalar. Döner: (dx, dy, yükseklik, sırt 0..1, köpük ağırlığı)."""
    h = np.zeros_like(x); dx = np.zeros_like(x); dy = np.zeros_like(x); cr = np.zeros_like(x); fo = np.zeros_like(x); w = 3.2 * fbm(x, y, .018, 3, 3)
    for i, (a, lam, A, q) in enumerate(((205, 30., 1.75, .8), (232, 17., .85, .7), (180, 10., .42, .6), (250, 6., .20, .5))):
        d = np.array([math.cos(math.radians(a)), math.sin(math.radians(a))]); k = 2 * np.pi / lam; ph = k * (x * d[0] + y * d[1]) + w * (1 if i < 2 else 1.6) + i * 1.9; gr = .45 + .55 * ss(-.35, .35, fbm(x, y, .9 / lam, 20 + i, 2)); s = np.sin(ph) * .5 + .5
        z = s ** 1.55; h += A * gr * (2 * z - .85); o = q * A * gr * np.cos(ph); dx -= d[0] * o; dy -= d[1] * o; cr += A * gr * z; fo = np.maximum(fo, gr * ss(.80, .985, s) * (1. if i < 2 else .55) * ss(.10, .42, fbm(x, y, 1.6 / lam, 30 + i, 3) * .5 + .5))
    cr = np.clip(cr / 3.0, 0, 1); kiyi = ss(-9., -1., sd); return dx, dy, h, cr, np.clip(np.maximum(fo, kiyi * .95), 0, 1)

def deniz_mat():
    m, g = new_mat('firtina_deniz'); o = g.pos(); cr = g.attr('crest'); fm = g.attr('foam')
    col = g.ramp(g.math('ADD', cr, g.math('MULTIPLY', g.math('SUBTRACT', g.noise(o, .35, 4), .5), .35)), [(.0, '#0a1a4a'), (.30, '#123a78'), (.55, '#147a9c'), (.78, '#2fb4b8'), (1., '#9cf0dc')])
    w = g.n.new('ShaderNodeVectorMath'); w.operation = 'MULTIPLY_ADD'; w.inputs[1].default_value = (1.1, 1.1, 0); nz = g.n.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = .5; g.l.new(o, nz.inputs['Vector']); g.l.new(nz.outputs['Color'], w.inputs[0]); g.l.new(o, w.inputs[2]); q = w.outputs[0]
    l1 = g.vor(q, .75, 'DISTANCE_TO_EDGE'); l2 = g.vor(q, 2.1, 'DISTANCE_TO_EDGE'); lace = g.math('MAXIMUM', g.rng(l1, .10, 0.), g.math('MULTIPLY', g.rng(l2, .16, 0.), .7)); cl = g.noise(q, .9, 8, .68)
    foam = g.math('MINIMUM', g.math('ADD', g.math('MULTIPLY', g.math('MULTIPLY', g.rng(fm, .05, .7), lace), .38), g.rng(g.math('ADD', cl, g.math('MULTIPLY', fm, .58)), .72, .96)), 1.)
    bub = g.noise(o, 9., 5, .7); col = g.mix(foam, col, g.mix(bub, '#8fa2e6', '#e9ecff')); n = g.bump(g.noise(g.mapping(o, (1, 1.8, 1)), 1.1, 7, .62), .55, .22); n = g.bump(g.math('MULTIPLY', foam, g.math('ADD', .6, bub)), .7, .12, n)
    g.out(col, g.math('MULTIPLY_ADD', foam, .55, .16), n); g.b.inputs['Specular IOR Level'].default_value = .5; g._in(g.b.inputs['Emission Color'], col); g._in(g.b.inputs['Emission Strength'], g.math('MULTIPLY_ADD', g.math('POWER', cr, 2.), .42, .07)); return m

def egik(col, k):
    """Örnek koleksiyonunun ağlarını rüzgârla −y yönüne kıvrılmış kopyaya çevirir (dip sabit, tepe yatar)."""
    c = bpy.data.collections.new(col.name + '_eg')
    for o in col.objects:
        if o.type != 'MESH': continue
        me = o.data.copy(); mw = np.array(o.matrix_world); a = _co(me) @ mw[:3, :3].T + mw[:3, 3]; z = np.maximum(a[:, 2], 0); H = max(z.max(), 1e-3); t = z / H; a[:, 1] -= k * H * t ** 1.7; a[:, 2] -= .32 * k * H * t ** 2.4; me.vertices.foreach_set('co', a.astype(np.float32).ravel()); me.update(); n = bpy.data.objects.new(o.name + '_eg', me); c.objects.link(n)
    return c

def simsek(u, v0, v1, dist, tohum, kal):
    """Yumuşak tek şimşek: kıvrımlı ana kol + üç ince dal + çevresinde geniş hâle."""
    R = random.Random(tohum); m = bpy.data.materials.new('simsek'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value = C('#e9ddff'); b.inputs['Emission Strength'].default_value = opt('sim', 5.); b.inputs['Base Color'].default_value = (0, 0, 0, 1)
    def kol(p, q, r0, r1, n, gen):
        pts = [(p, 0.), (q, 1.)]
        for s in range(n): pts = [z for (a, ta), (b_, tb) in zip(pts[:-1], pts[1:]) for z in ((a, ta), ((a[0] + (b_[0] - a[0]) * .5 + R.uniform(-1, 1) * gen * .55 ** s, a[1] + (b_[1] - a[1]) * .5), (ta + tb) / 2))] + [pts[-1]]
        L = [tuple(frame_at(a[0], a[1], dist)) + (r0 + (r1 - r0) * t,) for a, t in pts]; o = B.tube('simsek', L, m, n=len(L) * 6, na=8); o.visible_shadow = o.visible_glossy = False; return pts
    ana = kol((u, v0), (u + .018, v1), kal, kal * .45, 4, .030)
    for i, (k, du, dv) in enumerate(((5, -.045, .13), (8, .050, .12), (11, -.028, .07))): a = ana[k][0]; kol(a, (a[0] + du, max(v1 + .02, a[1] - dv)), kal * .42, kal * .10, 3, .014)

def hale(u, v, dist, ru, rv, renk, guc, us=2.2):
    """Kameraya dönük yumuşak ışıma lekesi (toplamalı)."""
    cam = bpy.context.scene.camera; p = frame_at(u, v, dist); X = frame_at(u + ru, v, dist) - p; Y = frame_at(u, v + rv, dist) - p; me = bpy.data.meshes.new('hale'); me.from_pydata([p - X - Y, p + X - Y, p + X + Y, p - X + Y], [], [(0, 1, 2, 3)]); ul = me.uv_layers.new(name='UVMap')
    for i, c in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))): ul.data[i].uv = c
    m = bpy.data.materials.new('hale'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = _WG(nt); q = g.xyz(nt.nodes.new('ShaderNodeTexCoord').outputs['UV']); a = g.math('MULTIPLY_ADD', q[0], 2., -1.); b = g.math('MULTIPLY_ADD', q[1], 2., -1.); r = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', a, a), g.math('MULTIPLY', b, b))); k = g.math('POWER', g.math('MAXIMUM', g.math('SUBTRACT', 1., r), 0.), us)
    em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = C(renk); nt.links.new(g.math('MULTIPLY', k, guc), em.inputs[1]); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); ad = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(em.outputs[0], ad.inputs[0]); nt.links.new(tr.outputs[0], ad.inputs[1]); nt.links.new(ad.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0]); me.materials.append(m)
    o = bpy.data.objects.new('hale', me); bpy.context.scene.collection.objects.link(o); o.visible_shadow = o.visible_diffuse = o.visible_volume_scatter = False; return o

def yagmur(n, tohum):
    """Rüzgârla yatan ince yağmur çizgileri (tek ağ, kameraya dönük şeritler)."""
    R = np.random.default_rng(tohum); cam = bpy.context.scene.camera; mw = np.array(cam.matrix_world); r3 = mw[:3, :3]; o0 = mw[:3, 3]; D = 5 + 60 * R.random(n) ** 1.3; u = R.uniform(-.75, .75, n) * D; v = R.uniform(-.42, .45, n) * D; c = o0 + (np.stack([u, v, -D], -1) @ r3.T); eg = np.array([-.42, -.91, 0]) / 1.0022; d = r3 @ eg; s = r3 @ np.array([eg[1], -eg[0], 0]); L = (R.uniform(.018, .045, n) * D)[:, None]; w = (.00042 * D * R.uniform(.7, 1.3, n))[:, None]
    P = np.stack([c - s * w * .3, c + s * w * .3, c + d * L + s * w, c + d * L - s * w], 1).reshape(-1, 3); m = bpy.data.materials.new('yagmur'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = _WG(nt); t = g.attr('t'); em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = C('#c3ccff'); em.inputs[1].default_value = .9; tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(g.math('MULTIPLY', t, opt('yag', .34)), mx.inputs[0]); nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(em.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
    o = B.raw_mesh('yagmur', P, np.arange(n * 4).reshape(n, 4), m, {'t': np.tile([0., 0., 1., 1.], n) * np.repeat(R.uniform(.5, 1., n), 4)}, smooth=False); o.visible_shadow = o.visible_diffuse = o.visible_glossy = False

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=opt('poz', 0.), bounces=6); sc.cycles.transparent_max_bounces = 28; camera(CAM, TGT, opt('lens', 26.), focus=80., fstop=.5); sc.camera.data.clip_end = 90000; R = random.Random(4)
    L, P, lamba = ada_kur(dict(BUYUK, region_lighthouse=2.25), isik=0, yanik=False, sil=((62, 80, 26, 45.5),)); H = lambda x, y: float(L.height(x, y)); bpy.data.objects.remove(bpy.data.objects['sea'])
    for o in [o for o in bpy.data.objects if o.type == 'MESH' and len(o.data.vertices) > 100000]:                  # deniz tabanı iner: dalga çukurunda kum görünmez
        a = _co(o.data); b = a[:, 2] < -.12; a[b, 2] = (a[b, 2] + .12) * 4. - .12; o.data.vertices.foreach_set('co', a.astype(np.float32).ravel()); o.data.update(); log('arazi', o.name)
    # rüzgârda yatan ağaçlar
    eg = {}
    for o in list(bpy.data.objects):
        c = o.instance_collection
        if c is None or not any(t in o.name for t in ('round', 'pine', 'cyp', 'bir', 'palm')) or (o.location - V((62, 46, 10))).length > 60: continue
        k = eg.setdefault(c.name, egik(c, .58 if 'round' in c.name else .42)); o.instance_collection = k; o.rotation_euler = (0, 0, R.uniform(-.35, .35))
    for i, (x, y, h, l) in enumerate(((79.5, 50.5, 9.5, 262), (77.5, 36., 8.0, 258))): CS.toy_palm('fp%d' % i, (x, y, H(x, y) - .2), h, 60 + i, l, lean=.62, nfr=10)
    ev = yapi('b_home', (74.5, 36.5, H(74.5, 36.5) - .1), 10.5, 98, 5.0); light('POINT', (80.5, 38.5, H(74.5, 36.5) + 3.2), 160, '#ffae52', .5); log('ada')
    # ------------------------------------------------- deniz
    q = opt('ince', 1); nd, nu = (1100, 1500) if q else (500, 700); D, U = np.meshgrid(np.geomspace(4.0, 1500, nd), np.linspace(-.95, .95, nu), indexing='ij'); X = (CAM.x + FH.x * D + RT.x * U * D).astype(np.float32); Y = (CAM.y + FH.y * D + RT.y * U * D).astype(np.float32)
    i, j = L.idx(X, Y); ic = (X > L.x0) & (X < -L.x0) & (Y > L.z0) & (Y < -L.z0); sd = np.where(ic, L.d['coast'][j, i], -60.); dx, dy, h, cr, fo = deniz(X, Y, sd); k = ss(900, 160, D); yk = ss(-1., -15., sd); h = h * k * (.16 + .84 * yk); grid('firtina_deniz', X + dx * k, Y + dy * k, h - .22, deniz_mat(), {'crest': cr * k, 'foam': fo * ss(700, 120, D)}); log('deniz')
    # kayalara vuran dalga: köpük fıskiyeleri
    RZ = tuple(-RT * 1.6 + V((0, 0, .2)))                                                                          # serpintiyi rüzgâr sola taşır
    for i, (u, v, r, b, n) in enumerate(((.612, .186, 2.6, 8.5, 15000), (.585, .180, 2.4, 5.0, 9000), (.285, .170, 2.0, 5.0, 8000), (.345, .172, 1.6, 3.4, 5000), (.505, .172, 1.6, 2.8, 4000))): serpinti(frame_ground(u, v, 0.) + V((0, 0, -.2)), r, n, b, RZ, 40 + i, '#e2eaff', .16, 1.7)
    # ------------------------------------------------- ön plan: ıslak kayalar
    rk = rock_soft('on_kaya', ('#30335f', '#666da2', '#a4aedb'), layers=1.6, bump=1.6); rk.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .38; rk.node_tree.nodes['Principled BSDF'].inputs['Coat Weight'].default_value = .4
    for i, (u, v, d, s) in enumerate(((.02, .04, 15., 2.0), (.125, -.02, 13., 1.0), (-.03, .20, 19., 2.4), (.975, .00, 13., 1.25), (1.03, .10, 16., 1.6))): o = K.boulder('ok%d' % i, (s, s * .85, s * .95), 70 + i, cuts=9, mat=rk, bevel=.30, top_flat=.10); o.location = frame_at(u, v, d); md = o.modifiers.new('s', 'SUBSURF'); md.levels = 0; md.render_levels = 2
    serpinti(frame_at(.085, .02, 16.5), .7, 7000, 3.0, tuple(RT * .8), 60, '#e8eeff', .16, .42); serpinti(frame_at(.945, .00, 14.5), .5, 5000, 2.1, tuple(-RT * .5), 61, '#e8eeff', .16, .36)
    # savrulan yapraklar
    lm = B.leaf_mat('savrulan', ('#2f6a3a', '#5f9a48', '#a8c860'), .3)
    for i in range(34):
        s = R.uniform(.16, .30); n = 9; V_, F_, T = [], [], []
        for a in range(n + 1): t = a / n; w = .30 * math.sin(math.pi * min(1, .06 + .94 * t)) ** .8; z = .28 * math.sin(t * 2.6); V_ += [(-w, t, z + .10), (0, t, z), (w, t, z + .10)]; T += [t] * 3
        for a in range(n): b = a * 3; F_ += [(b, b + 1, b + 4, b + 3), (b + 1, b + 2, b + 5, b + 4)]
        o = B.raw_mesh('yp%d' % i, V_, F_, lm, {'t': T}); o.location = frame_at(R.uniform(.04, .96), R.uniform(.25, .92), R.uniform(9, 26)); o.scale = (s * 1.5,) * 3; o.rotation_euler = [R.uniform(0, 6.3) for _ in range(3)]
    yagmur(3400 if q else 1500, 7)
    # ------------------------------------------------- ışık: sağ arkadan mor şimşek ışığı, soldan serin gece dolgusu
    def gunes(yon, e, a, c, golge=True): o, _ = sun(45, 0, e, a, c); o.rotation_euler = V(yon).to_track_quat('Z', 'Y').to_euler(); o.data.cycles.cast_shadow = golge; return o
    gunes(-FH * .55 + RT * 1.0 + V((0, 0, .75)), opt('ana', 1.9), 4, '#b3a6ff'); gunes(FH * .7 + RT * .9 + V((0, 0, .45)), opt('kenar', 3.0), 3, '#c9b4ff'); f = gunes(-FH * 1. - RT * .6 + V((0, 0, .6)), opt('dolgu2', .55), 30, '#6f8df0', False); f.visible_glossy = False
    sky([(0., '#8a7ad0'), (.06, '#6a62b8'), (.16, '#3f4a98'), (.36, '#24336f'), (1., '#121a45')], 1., amb='#4a62a4', amb_strength=opt('dolgu', .62))
    # ------------------------------------------------- gök: ufukta yığma bulut, önde şimşek, üstte ters asılı fırtına tavanı
    hale(.80, .50, 9000, .42, .42, '#a98cff', .75)
    for n, u, v, w_, t, s, hk, fp in (('a3', .62, .375, .50, '#7f78d8', .95, .30, 0), ('a1', .93, .40, .42, '#9a86ee', 1.05, .16, 1), ('a3', .14, .37, .55, '#5a5cb4', .8, .35, 1), ('a2', .40, .42, .34, '#6260b8', .8, .28, 0)): plate('uf%s%d' % (n, int(u * 100)), bulut(n), u, v, 8000, w_, s, tint=t, haze=('#6a58c0', hk), flip=bool(fp), soft=.12)
    simsek(.785, .74, .335, 6500, opt('st', 5), opt('sk', 9.)); hale(.79, .56, 6400, .16, .34, '#cdb8ff', .55, 2.6)
    for n, u, v, w_, t, s, d in (('a1', .82, .86, .62, '#6a68c4', 1.0, 5600), ('a2', .52, .95, .66, '#4a57a0', .85, 5200), ('a1', .14, .93, .66, '#3c4c94', .8, 5000), ('a3', .34, .86, .52, '#46549c', .8, 5400), ('a2', 1.0, .98, .60, '#4a4c92', .8, 4800), ('a1', .66, 1.03, .7, '#344284', .75, 4600)):
        o = plate('tv%s%d' % (n, int(u * 100)), bulut(n), u, v, d, w_, s, tint=t); o.rotation_euler = (o.rotation_euler.to_matrix() @ M.Rotation(math.pi, 3, 'Z')).to_euler()
    volume_box((62, 53, 20), (400, 400, 60), opt('pus', .0012), '#8f8ae0', .3)
    render()
main()
