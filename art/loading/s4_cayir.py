# 4. yükleme görseli: çiçekli çayırda adalılar ve Okti; Pus ilk ince yağmurunu çiçeklere yağdırıyor (load_residents.jpg).
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
from ortak import _WG, _co
import bitki as B

CAM = (0.0, -6.4, 1.15)
def hill(x, y):
    x = np.asarray(x, np.float32); y = np.asarray(y, np.float32)
    h = 0.10 * fbm(x, y, 0.22, 3, 3) + 0.03 * fbm(x, y, 0.9, 4, 2) - 0.10 * ss(-2.5, -5.5, y) + 0.9 * ss(4, 16, y) * (0.5 + 0.5 * np.sin(x * 0.16 + 0.9)) + 2.6 * ss(12, 34, y) * (0.55 + 0.45 * np.sin(x * 0.11 + 2.2)) + 0.25 * ss(2.4, 6, np.abs(x)) * ss(6, 0, y)
    return (h + 5.5 * ss(36, 70, y) * (0.5 + 0.5 * np.sin(x * 0.07 + 0.4))).astype(np.float32)
def path_x(y): return 0.35 + 0.9 * np.sin(0.33 * y - 0.6) + 0.05 * y
def path_d(x, y): return np.abs(x - path_x(y)) / (0.42 + 0.02 * np.maximum(y, 0))

def ground_mat():
    m, g = new_mat('cayir_zemin'); o = g.pos(); p = g.attr('yol'); n1 = g.noise(o, .5, 5, .6); n2 = g.noise(o, 9., 5, .7)
    gr = g.ramp(g.math('ADD', g.math('MULTIPLY', n1, .65), g.math('MULTIPLY', n2, .35)), [(.3, '#3f8a24'), (.5, '#6fb534'), (.7, '#a8d64c')]); di = g.ramp(n2, [(.3, '#b98a52'), (.55, '#d6ad72'), (.75, '#ecd09a')])
    g.out(g.mix(p, gr, di), .95, g.bump(n2, .6, .04)); return m

def rainbow(center, R0, w, a0, a1, alpha=.55):
    """Yay biçimli ışıklı şerit (yedi renk, kenarları yumuşak, uçları sönük)."""
    n = 160; V_, F_, uv = [], [], []
    for i in range(n + 1):
        t = i / n; a = a0 + (a1 - a0) * t; c, s = math.cos(a), math.sin(a); V_ += [(c * (R0 - w), 0, s * (R0 - w)), (c * (R0 + w), 0, s * (R0 + w))]
    F_ = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n)]; me = bpy.data.meshes.new('gokkusagi'); me.from_pydata(V_, [], F_); ul = me.uv_layers.new(name='UVMap')
    for f in me.polygons:
        for li in f.loop_indices: vi = me.loops[li].vertex_index; ul.data[li].uv = ((vi // 2) / n, vi % 2)
    m = bpy.data.materials.new('gokkusagi'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = _WG(nt); tc = nt.nodes.new('ShaderNodeTexCoord'); s = g.xyz(tc.outputs['UV'])
    col = g.ramp(s['Y'], [(.08, '#7a5cff'), (.22, '#3f8bff'), (.38, '#2fd3c0'), (.52, '#7fe04a'), (.66, '#ffe04a'), (.80, '#ff9a3a'), (.94, '#ff5a5a')])
    k = g.math('MULTIPLY', g.math('MULTIPLY', g.rng(s['Y'], 0, .2), g.rng(s['Y'], 1., .8)), g.math('MULTIPLY', g.rng(s['X'], 0, .16), g.rng(s['X'], 1., .84)))
    em = nt.nodes.new('ShaderNodeEmission'); nt.links.new(col, em.inputs[0]); em.inputs[1].default_value = 1.0; tr = nt.nodes.new('ShaderNodeBsdfTransparent'); mx = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(g.math('MULTIPLY', k, alpha), mx.inputs[0]); nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(em.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
    me.materials.append(m); o = bpy.data.objects.new('gokkusagi', me); bpy.context.scene.collection.objects.link(o); o.location = center; o.visible_shadow = o.visible_diffuse = o.visible_glossy = False; return o

def spread(mv, deg):
    """Mavi'nin kanatlarını omuzdan yana açar (parçaların kökeni gövde ortasında: omuz noktası ağın üst-iç ucundan ölçülür)."""
    for k, o in parts(mv).items():
        if not k.startswith('wing'): continue
        a = _co(o.data); sg = 1 if a[:, 0].mean() > 0 else -1; top = a[a[:, 2] > a[:, 2].max() - .12]; pv = V((sg * np.abs(a[:, 0]).min(), float(top[:, 1].mean()), float(a[:, 2].max()) - .06)); o.matrix_basis = o.matrix_basis @ M.Translation(pv + V((-sg * opt('kanat', .17), 0, -.05))) @ M.Rotation(math.radians(-sg * deg), 4, 'Y') @ M.Translation(-pv)

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=opt('poz', 0.)); q = opt('ince', 1); camera(CAM, (0.05, 0, 1.42), 33, focus=V((0, -.1, 1.0)), fstop=2.0)
    nd, nu = (1000, 1300) if q else (450, 600); D, U = np.meshgrid(np.geomspace(1.0, 130, nd), np.linspace(-.8, .8, nu), indexing='ij'); X = (CAM[0] + U * D).astype(np.float32); Y = (CAM[1] + D).astype(np.float32); Z = hill(X, Y); pd = path_d(X, Y) + .25 * fbm(X, Y, 1.6, 9, 3); grid('zemin', X, Y, Z, ground_mat(), {'yol': ss(1.1, .75, pd)}); log('zemin')
    H = lambda x, y: float(hill([x], [y])[0])
    # ------------------------------------------------- oyuncular
    okti('idle', 1, 1.30, (.02, -.35, H(.02, -.35)), yaw=-4, pose=dict(LeftArm=(-30, -92, 0), RightArm=(-14, 82, 0), LeftForeArm=(0, -16, 0), RightForeArm=(0, 10, 0), Head=(-13, 6, 6), LeftUpLeg=(-4, 0, 0), RightUpLeg=(6, 0, 0)))
    model('res_kiskac', (-1.62, -.75, H(-1.62, -.75) - .01), h=.98, yaw=26, rough=.42, coat=.35); model('res_tosbi', (1.62, -.62, H(1.62, -.62) - .01), h=1.12, yaw=-28, rough=.55)
    model('res_pitir', (-2.75, 1.5, H(-2.75, 1.5) - .04), h=2.75, yaw=16, rough=.6); model('res_hisir', (3.05, 1.7, H(3.05, 1.7) - .04), h=2.45, yaw=-18, rough=.6)
    pus = model('res_pus', (.95, .75, 2.55), h=.86, yaw=-12, rough=.85, sss=.2, sss_col='#dfefff', glow=0) if False else model('res_pus', (.95, .75, 2.5), h=.88, yaw=-12, rough=.85)
    mv = model('res_mavi', (-1.22, .35, 2.66), h=.78, yaw=30, tilt=(24, -14), rough=.6); spread(mv, 80)
    log('oyuncular')
    # yağmur: ince çizgiler + çiçeklerde sıçrama
    rm, g = new_mat('yagmur'); g.out('#bfe6ff', .05); g._in(g.b.inputs['Emission Color'], '#d8f2ff'); g.b.inputs['Emission Strength'].default_value = .55; g.b.inputs['Alpha'].default_value = .55; bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=1); dr = bpy.context.object; dr.hide_render = True; dr.data.materials.append(rm); R = random.Random(3)
    for i in range(170):
        x = .95 + R.uniform(-.74, .74); y = .75 + R.uniform(-.25, .25); z = R.uniform(.35, 2.5); o = obj(dr.data, (x + (2.5 - z) * -.05, y, z), (.0045, .0045, R.uniform(.03, .075)), (0, .05, 0)); o.visible_shadow = False
    rainbow((1.35, 2.2, 1.05), 1.95, .20, math.radians(4), math.radians(176), .62)
    # ------------------------------------------------- çim + çiçek
    Rn = np.random.default_rng(4); gm = K.grass_blade_mat('cayir_cim', '#3a861f', '#7cc238', '#d6ee74', .5)
    def field(n, d0, d1, spread, k): D = d0 + (d1 - d0) * Rn.random(n) ** k; x = CAM[0] + Rn.uniform(-spread, spread, n) * D; y = CAM[1] + D; return x.astype(np.float32), y.astype(np.float32), D
    f = 1. if q else .3
    for n, d0, d1, k, h, w, sg in ((230000, 1.6, 9.0, 1.3, (.07, .20), (.006, .011), 4), (200000, 8, 24, 1.2, (.12, .28), (.014, .026), 2), (150000, 22, 70, 1.3, (.25, .55), (.05, .10), 1)):
        x, y, D = field(int(n * f), d0, d1, .72, k); pdv = path_d(x, y) + .25 * fbm(x, y, 1.6, 9, 3); ok = (pdv > 1.0) | (Rn.random(len(x)) < .05); x, y = x[ok], y[ok]; sz = .75 + .6 * (fbm(x, y, .6, 12, 3) * .5 + .5) ; sz *= .55 + .45 * ss(1., 1.8, pdv[ok]); K.fast_blades('cim%d' % d0, np.c_[x, y, hill(x, y), sz], gm, h=h, w=w, bend=.6, segs=sg)
    log('çim')
    sm = B.leaf_mat('sap', ('#3d7a2e', '#5b9a3a', '#7fb84a'), .2); lm = B.leaf_mat('yaprak', ('#2f7a24', '#57a838', '#9ad452'), .45); cm = B.leaf_mat('can', ('#4a3fd0', '#6d62ee', '#b3a8ff'), .4, .4)
    kinds = [('#ffffff', '#fff3d8', '#f2b21e', 14, .055), ('#ff8fb8', '#ffd3e2', '#ffd24a', 9, .06), ('#ffb43a', '#ffe08a', '#a8521a', 11, .058), ('#ff6a54', '#ffb08a', '#5a2a1a', 8, .062), ('#b48cff', '#e6d8ff', '#ffe05a', 10, .055)]
    fl = [grab_col(lambda i=i, k=k, j=j: B.daisy('dz%d_%d' % (i, j), i * 7 + j, .24 + .05 * j, k[:2], k[2], k[3], k[4], (sm, lm)), 'cic%d_%d' % (i, j)) for i, k in enumerate(kinds) for j in range(3)]; bl = [grab_col(lambda i=i: B.bell_stem('cb%d' % i, i, .36 + .05 * i, (sm, cm, lm)), 'canb%d' % i) for i in range(4)]
    act = [(.02, -.35, .5), (-1.62, -.75, .72), (1.62, -.62, .62)]; cnt = 0
    def bed(kind, cx, cy, sp, n, s0=.8, s1=1.25):
        nonlocal cnt
        for _ in range(n):
            x, y = cx + R.gauss(0, sp), cy + R.gauss(0, sp * .6)
            if any(math.hypot(x - a, y - b) < r for a, b, r in act) or path_d(x, y) < .95: continue
            col = bl[R.randrange(4)] if kind == 5 else fl[kind * 3 + R.randrange(3)]; inst(col, (x, y, H(x, y) - .02), R.uniform(s0, s1), (R.uniform(.25, .75), R.uniform(-.2, .2), R.uniform(-.5, .5) if kind < 5 else R.uniform(0, 6))); cnt += 1
    for a in ((0, -2.3, -2.0, .45, 26), (1, 2.35, -1.75, .42, 24), (5, -1.55, -2.35, .35, 16), (2, 1.55, -2.35, .38, 18), (0, .85, .35, .36, 34), (1, 1.0, .25, .3, 16), (3, .7, .55, .3, 14), (4, .75, .9, .4, 20), (1, 1.45, .75, .35, 16), (3, -2.75, -.4, .4, 18), (2, -2.1, .7, .4, 18), (5, 2.6, .2, .4, 16), (0, 3.2, -.9, .45, 18), (4, -3.3, -1.5, .4, 16), (5, -.75, 1.4, .5, 16), (3, 2.2, 1.6, .5, 18)): bed(*a)
    for i in range(420 if q else 200): D = 6 + 22 * R.random() ** 1.3; x = R.uniform(-.7, .7) * D; y = CAM[1] + D; bed(R.randrange(6) if fbm(np.array([x]), np.array([y]), .3, 31, 2)[0] < .1 else (int(x * .3 + y * .2) % 5), x, y, .3, 3, 1.0, 1.8)
    for i in range(46): D = R.uniform(1.75, 3.0); x = R.choice((-1, 1)) * R.uniform(.30, .60) * D; y = CAM[1] + D; bed(R.randrange(6), x, y, .06, 1, .7, 1.0)
    log('çiçek', cnt)
    # kelebekler, uçuşan taç yaprak
    for i, (u, v, d, hx) in enumerate(((.33, .60, 5.6, '#ffb52e'), (.60, .40, 5.2, '#ff7fb0'), (.685, .33, 5.0, '#ffffff'), (.05, .42, 5.2, '#7fb6ff'), (.44, .70, 7., '#ff8a4a'))): butterfly('kb%d' % i, frame_at(u, v, d), .085, hx, R.uniform(-1, 1), R.uniform(.4, 1.1))
    # ------------------------------------------------- arka: ağaçlar, ev, deniz, bulut
    tr = [grab_col(lambda i=i: K.round_tree('ag%d' % i, 1.0, 5 + i, palette=(K.PAL_GREEN if hasattr(K, 'PAL_GREEN') else None) or [(0, '#2f7a26'), (.4, '#58a834'), (.75, '#a2d94a'), (1, '#e6f28a')]), 'agac%d' % i) for i in range(3)]
    for x, y, s in ((-8.6, 9, 4.6), (-6.2, 12.5, 4.2), (8.4, 9.5, 4.8), (11.5, 14, 5.4), (-12.5, 15, 5.6), (5.6, 18, 4.6), (-3.8, 21, 4.6), (15, 22, 6), (-17, 24, 6.5), (9.5, 27, 5.5), (-9.5, 30, 6)): inst(tr[R.randrange(3)], (x, y, H(x, y) - .1), s, (0, 0, R.uniform(0, 6)))
    for i in range(60): y = R.uniform(30, 75); x = R.uniform(-.75, .75) * y; inst(tr[i % 3], (x, y, H(x, y) - .2), R.uniform(4, 7.5), (0, 0, R.uniform(0, 6)))
    model('b_home', (-5.6, 15.5, H(-5.6, 15.5) - .05), w=5.6, yaw=22); model('b_lighthouse', (13.5, 40, H(13.5, 40)), h=11, yaw=-20); log('arka')
    sun(44, 118, opt('gunes', 3.9), .9, '#ffeccb'); sky([(0.0, '#d3f0fb'), (.05, '#a6dcf8'), (.16, '#62b8f1'), (.4, '#2f8fe3'), (1., '#1d6fd0')], 1., amb='#bcd8f3', amb_strength=opt('dolgu', .85), wisps=.35)
    P_ = lambda n: os.path.join(CACHE, 'bulut', n + '.png'); hz = '#c6e8fa'
    plate('c3', P_('g3'), .22, .66, 900, .85, 1.02, lift=.42, haze=(hz, .22)); plate('c2', P_('g2'), .84, .68, 800, .8, 1.05, lift=.42, haze=(hz, .15), flip=True); plate('c1', P_('g1'), .55, .86, 700, .42, 1.08, lift=.42, haze=(hz, .06))
    volume_box((0, 42, 8), (170, 72, 24), opt('pus', .0028), '#e6f4ff', .3); light('AREA', (-2.5, -5.5, 2.6), opt('on', 60.), '#fff0dc', 2.4, (0, 0, .9)); render()

def butterfly(name, p, s, hx, yaw, flap):
    m = B.leaf_mat(name, ('#3a2418', hx, hx), .4, vein=False); V_, F_, T = [], [], []
    for sg in (-1, 1):
        for c, r1, r2, a in ((.62, .62, .42, .55), (.42, .40, .34, -.6)):
            b = len(V_); cx, cy = c * math.cos(a), c * math.sin(a); V_.append((0, 0, 0)); T.append(0.)
            for k in range(15): t = k / 14 * math.tau; px = cx + r1 * math.cos(t) * math.cos(a) - r2 * math.sin(t) * math.sin(a); py = cy + r1 * math.cos(t) * math.sin(a) + r2 * math.sin(t) * math.cos(a); px = max(px, 0.02); V_.append((sg * px * math.cos(flap), py, px * math.sin(flap))); T.append(min(1, .25 + math.hypot(px, py)) if k % 14 else .5)
            F_ += [(b, b + 1 + k, b + 2 + k) for k in range(14)]
    o = B.raw_mesh(name, V_, F_, m, {'t': T}); o.location = p; o.scale = (s, s, s); o.rotation_euler = (.5, .2, yaw); return o
def grab_col(fn, name): b = set(bpy.data.objects); fn(); return collection(name, [o for o in bpy.data.objects if o not in b])
main()
