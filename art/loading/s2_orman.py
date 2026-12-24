# 2. yükleme görseli: dev yosunlu çamlar arasında dere; Seki yosunlu taştan taşa atlıyor, yapraklardan ışık huzmeleri (load_palms.jpg).
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
import bitki as B

CAM = (-0.15, -4.0, 0.72)
def stream_x(y): return 0.15 + 0.55 * np.sin(0.42 * y + 0.2) - 0.16 * np.minimum(y, 0) * 0 + 0.05 * y - 0.35 * ss(-1.0, -4.0, y)
def stream_w(y): return 0.78 + 0.18 * np.sin(1.3 * y) + 0.25 * ss(-1, -4, y)
def level(y): return -0.10 + 0.17 * ss(0.95, 1.15, y) + 0.2 * ss(3.2, 3.45, y) + 0.24 * ss(6.4, 6.7, y) + 0.3 * ss(10, 10.4, y)

def ground(x, y):
    x = np.asarray(x, np.float32); y = np.asarray(y, np.float32); w = stream_w(y) * (1 + 0.25 * fbm(x * 0, y, 1.6, 2, 2)); s = (x - stream_x(y)) / w; a = np.abs(s)
    bank = level(y) + 0.05 + 0.30 * ss(0.85, 2.3, a) + 0.45 * ss(2.0, 6.0, a) + 0.10 * fbm(x, y, 0.55, 5, 4) * ss(0.8, 1.6, a) + 0.035 * fbm(x, y, 2.6, 6, 3)
    bed = level(y) - 0.17 + 0.05 * fbm(x, y, 1.9, 8, 3); return np.where(True, bed + (bank - bed) * ss(0.72, 1.08, a), 0).astype(np.float32)

def ground_mat():
    """Orman zemini: nemli toprak + iğne yaprak döküntüsü + yosun halısı; su kenarında koyu ıslak çakıl."""
    m, g = new_mat('orman_zemin'); o = g.pos(); w = g.attr('islak'); ms = g.attr('yosun')
    n1 = g.noise(o, 7.0, 6, 0.65); n2 = g.noise(o, 60.0, 4, 0.7); ndl = g.noise(g.mapping(o, (90, 14, 1), rot=(0, 0, .7)), 1.0, 3); ndl2 = g.noise(g.mapping(o, (14, 90, 1), rot=(0, 0, .2)), 1.0, 3)
    soil = g.ramp(g.math('ADD', g.math('MULTIPLY', n1, .6), g.math('MULTIPLY', n2, .4)), [(.3, '#2a1a10'), (.5, '#4c331f'), (.7, '#7a5734')]); soil = g.mix(g.rng(g.math('MAXIMUM', ndl, ndl2), .6, .72, 0, .6), soil, '#a9733c')
    mc = g.ramp(g.math('ADD', g.math('MULTIPLY', g.noise(o, 34, 5, .7), .55), g.math('MULTIPLY', n1, .45)), [(.32, '#234a16'), (.5, '#4f8522'), (.7, '#9dc23c')])
    k = g.rng(g.math('ADD', ms, g.math('MULTIPLY', g.math('SUBTRACT', n1, .5), .9)), .4, .55); v = g.vor(o, 17.0, 'F1', 'Color'); vd = g.vor(o, 17.0, 'DISTANCE_TO_EDGE'); vx = g.xyz(v)
    peb = g.mix(g.rng(vd, .0, .12), '#14120f', g.ramp(vx['X'], [(0., '#5d5a55'), (.5, '#8f8a80'), (1., '#b8a88e')])); kw = g.rng(w, .3, .6)
    col = g.mix(kw, g.mix(k, soil, mc), peb); h = g.math('ADD', g.math('MULTIPLY', kw, g.math('MULTIPLY', g.rng(vd, 0, .3), 2.0)), g.math('ADD', g.math('MULTIPLY', n2, .5), g.math('MULTIPLY', k, g.noise(o, 34, 5, .7))))
    g.out(col, g.math('SUBTRACT', .92, g.math('MULTIPLY', kw, .62)), g.bump(h, .8, .025)); g._in(g.b.inputs['Sheen Weight'], g.math('MULTIPLY', k, .4)); return m

def water_mat():
    m, g = new_mat('dere'); o = g.pos(); f = g.attr('kopuk'); flow = g.attr('akis')
    n = g.noise(g.mapping(o, (5.0, 2.2, 1)), 1.6, 5, .6); lace = g.math('MAXIMUM', g.rng(g.vor(g.mapping(o, (1.6, .8, 1)), 7, 'DISTANCE_TO_EDGE'), .1, .0), g.math('MULTIPLY', g.rng(g.vor(g.mapping(o, (1.6, .8, 1)), 19, 'DISTANCE_TO_EDGE'), .13, .0), .8))
    stk = g.noise(g.mapping(o, (26, 2.5, 5)), 1.0, 4, .6); foam = g.math('MINIMUM', g.math('ADD', g.math('MULTIPLY', g.math('MULTIPLY', g.math('MULTIPLY', g.rng(f, .05, .55), lace), g.rng(f, .75, .45)), .3), g.math('MULTIPLY', g.rng(g.math('ADD', f, g.math('MULTIPLY', g.math('SUBTRACT', g.noise(o, 9., 6, .7), .5), 1.5)), .62, .95), g.rng(stk, .34, .60, .25, 1.))), 1.)
    nn = g.bump(g.math('ADD', n, g.math('MULTIPLY', foam, .4)), .45, .05); g.out(g.mix(foam, '#38b2c4', '#f4fffd'), g.math('MULTIPLY_ADD', foam, .6, .03), nn); g.b.inputs['IOR'].default_value = 1.33
    gl = g.n.new('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value = .03; g.l.new(nn, gl.inputs['Normal']); rf = g.n.new('ShaderNodeBsdfTransparent'); rf.inputs[0].default_value = C('#cdf3e6')
    fr = g.n.new('ShaderNodeFresnel'); fr.inputs[0].default_value = 1.33; g.l.new(nn, fr.inputs['Normal']); a = g.n.new('ShaderNodeMixShader'); g._in(a.inputs[0], g.math('MINIMUM', g.math('MULTIPLY', fr.outputs[0], 1.4), .75)); g.l.new(rf.outputs[0], a.inputs[1]); g.l.new(gl.outputs[0], a.inputs[2])
    b = g.n.new('ShaderNodeMixShader'); g._in(b.inputs[0], g.math('MAXIMUM', foam, .16)); g.l.new(a.outputs[0], b.inputs[1]); g.l.new(g.b.outputs[0], b.inputs[2]); g.l.new(b.outputs[0], g.n['Material Output'].inputs['Surface']); return m

def gobo(z, size, dens=.5, scale=.55, cen=(0, 0)):
    """Yalnız gölge ışınlarının gördüğü delikli örtü: yaprak aralıklarından süzülen huzmeler."""
    bpy.ops.mesh.primitive_plane_add(size=size, location=(cen[0], cen[1], z)); o = bpy.context.object; m = bpy.data.materials.new('gobo'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); from ortak import _WG; g = _WG(nt)
    n = g.noise(g.pos(), scale, 3, .55); k = g.rng(n, dens - .02, dens + .03); em = nt.nodes.new('ShaderNodeBsdfTransparent'); d = nt.nodes.new('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (0, 0, 0, 1); mx = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(k, mx.inputs[0]); nt.links.new(d.outputs[0], mx.inputs[1]); nt.links.new(em.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0]); o.data.materials.append(m)
    o.visible_camera = o.visible_diffuse = o.visible_glossy = o.visible_transmission = o.visible_volume_scatter = False; return o

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=0.0, bounces=8); q = opt('ince', 1)
    OKP = V((0.10, 0.0, 0.50)); camera(CAM, (0.02, 0, 0.98), 29, focus=OKP + V((0, -.2, .4)), fstop=1.4)
    # ------------------------------------------------- zemin (kamera ışınlarına göre) + dere
    nd, nu = (1300, 1500) if q else (600, 700); D, U = np.meshgrid(np.geomspace(.75, 45, nd), np.linspace(-.85, .85, nu), indexing='ij'); X = CAM[0] + U * D * 1.05; Y = CAM[1] + D; Z = ground(X, Y); lv = level(Y)
    a = np.abs(X - stream_x(Y)) / stream_w(Y); wet = ss(.09, -.02, Z - lv); mos = np.clip(.62 * ss(.9, 1.6, a) + .5 * fbm(X, Y, .7, 21, 3) + .1, 0, 1); zem = grid('zemin', X.astype(np.float32), Y.astype(np.float32), Z, ground_mat(), {'islak': wet, 'yosun': mos}); log('zemin')
    # ------------------------------------------------- taşlar
    rm = K.rock_mat('yosunlu', base='#8b8a8f', dark='#57555f', light='#b5b3b0', moss='#5f9426', moss_amt=1.15, cracks=.5); rm2 = K.rock_mat('islak_tas', base='#75757c', dark='#46464f', light='#a3a2a2', moss='#5f9426', moss_amt=.55, cracks=.4)
    for m in (rm, rm2): m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .6
    R = random.Random(12); rocks = []; pr = [K.boulder('bp%d' % i, (1, .82 + .1 * (i % 3), .62 + .08 * (i % 4)), 30 + i, cuts=10, mat=rm, bevel=.16, top_flat=.25) for i in range(6)]
    for p in pr:                                                               # uzun ince üçgenler gölgede koyu kırık yapıyordu: eşit ağ + yumuşatma
        bpy.context.view_layer.objects.active = p; m_ = p.modifiers.new('r', 'REMESH'); m_.mode = 'VOXEL'; m_.voxel_size = .028; m_.use_smooth_shade = True; sm_ = p.modifiers.new('y', 'SMOOTH'); sm_.factor = .5; sm_.iterations = 5
        dg = bpy.context.evaluated_depsgraph_get(); me_ = bpy.data.meshes.new_from_object(p.evaluated_get(dg)); mt_ = [m for m in p.data.materials]; p.modifiers.clear(); p.data = me_; me_.materials.clear(); [me_.materials.append(m) for m in mt_]; me_.polygons.foreach_set('use_smooth', [True] * len(me_.polygons))
    for p in pr: p.hide_render = True; p.location = (0, -50, -50)
    def rock(x, y, s, sink=.35, k=None, mat=None, zz=None):
        o = bpy.data.objects.new('tas', pr[k if k is not None else R.randrange(6)].data); sc.collection.objects.link(o); z = float(ground([x], [y])[0]) if zz is None else zz; o.location = (x, y, z + s * (.62 - sink)); o.scale = (s, s * R.uniform(.85, 1.1), s * R.uniform(.85, 1.1)); o.rotation_euler = (R.uniform(-.1, .1), R.uniform(-.1, .1), R.uniform(0, 6.3))
        md = o.modifiers.new('sub', 'SUBSURF'); md.subdivision_type = 'SIMPLE'; md.levels = 0; md.render_levels = 0
        if mat: o.material_slots[0].link = 'OBJECT'; o.material_slots[0].material = mat
        rocks.append(o); return o
    rock(-0.98, .28, .42, .25, 0); rock(1.12, -.12, .5, .25, 2)                                  # kalkış ve iniş taşı
    for x, y, s in ((-1.6, -.5, .38), (1.75, -.95, .42), (.35, 1.15, .3), (-.35, 1.2, .26), (.9, 1.2, .36), (-.95, 1.35, .34), (-1.15, -1.55, .34), (1.35, -1.9, .3), (.7, 3.4, .5), (-.4, 3.4, .42), (-1.3, 3.0, .55), (1.7, 3.2, .6), (.2, 6.6, .6), (1.6, 6.4, .7), (-1.6, 5.9, .6), (2.4, -.2, .5), (-2.2, .0, .3)): rock(x, y, s)
    for i in range(90):
        y = -3.0 + 13 * R.random() ** 1.4; x = float(stream_x(y)) + R.choice((-1, 1)) * float(stream_w(y)) * R.uniform(.55, 1.25); rock(x, y, R.uniform(.04, .14), .3, mat=rm2)
    log('taş')
    # ------------------------------------------------- su: basamaklı, taş diplerinde ve basamakta köpük
    D, U = np.meshgrid(np.geomspace(.75, 25, nd), np.linspace(-1, 1, nu // 2), indexing='ij'); Y = CAM[1] + D; X = stream_x(Y) + U * stream_w(Y) * 1.35; lv = level(Y); st = level(Y + .06) - level(Y - .06); fo = np.clip(st / .11, 0, 1); fo = np.maximum(fo, .75 * np.clip((level(Y + .35) - level(Y)) / .12, 0, 1) * ss(-.3, .3, fbm(X, Y, 3., 31, 2) + .2))
    for o in rocks:
        x0, y0 = o.location.x, o.location.y; s = o.scale.x
        if s < .2: continue
        r = np.hypot((X - x0), (Y - y0)) / s; fo = np.maximum(fo, .55 * np.exp(-((r - 1.0) / .22) ** 2)); r2 = np.hypot(X - x0, (Y - y0 + s * 1.3) * .5) / s; fo = np.maximum(fo, .28 * np.exp(-(r2 / .7) ** 2))
    Zw = lv + .010 * fbm(X, Y * .5, 6., 33, 3) + .012 * fbm(X, Y, 2.2, 34, 2); grid('su', X.astype(np.float32), Y.astype(np.float32), Zw.astype(np.float32), water_mat(), {'kopuk': fo, 'akis': st}); log('su')
    # ------------------------------------------------- dev gövdeler, kökler
    bm = B.bark_moss_mat(moss=('#2d5520', '#5f9232', '#a6c652')); trunks = []; T = [(-2.35, 1.15, .58, 1), (2.75, 1.5, .72, 2), (-1.35, 5.6, .50, 3), (1.15, 8.2, .55, 4), (3.6, 5.2, .55, 5), (-3.9, 5.0, .62, 6), (-.45, 12.5, .6, 7), (-2.7, 9.5, .52, 8), (2.7, 12, .62, 9), (5.6, 9.5, .7, 10), (-5.8, 10, .7, 11), (-1.0, 24, .5, 18), (1.9, 25, .55, 19), (5.2, 27, .6, 20), (-5.6, 26, .6, 21), (9.4, 26, .7, 22), (-10, 27, .7, 23), (-3.3, 32, .5, 24), (3.6, 33, .5, 25), (.3, 36, .5, 26), (7.5, 36, .6, 27), (-7.4, 36, .6, 28), (.7, 17, .6, 12), (-1.9, 16, .55, 13), (3.9, 17, .6, 14), (-4.6, 16, .65, 15), (6.8, 15, .7, 16), (-7.8, 17, .8, 17)]
    for x, y, r, sd in T:
        near = y < 4; trunks.append(B.big_trunk('govde%d' % sd, x, y, float(ground([x], [y])[0]), r, 13, sd, bm, lean=((-.02 if x > 0 else .02), 0), na=(620 if near else 260) if q else 200, nz=(760 if near else 300) if q else 200, moss_h=1.15 if near else 2.2, light_dir=(.4, .9)))
    rts = []
    for i, p in enumerate((((-1.9, .75), (-1.45, .35), (-1.35, -.3), (-1.7, -1.0), (-1.6, -1.7)), ((-2.6, .6), (-2.5, -.2), (-2.0, -.9), (-2.05, -1.8)), ((2.2, 1.1), (1.75, .65), (1.8, .1), (2.3, -.6), (2.1, -1.5)), ((3.0, .8), (2.75, -.2), (3.0, -1.1)), ((2.2, 1.8), (1.6, 2.1), (1.25, 2.7)), ((-1.9, 1.7), (-1.4, 2.3), (-1.3, 3.0)))): rts.append(B.root('kok%d' % i, p, .17, .035, ground, bm, i + 3))
    # devrik yosunlu kütük, arkada dereyi köprüler
    lg = B.root('kutuk', ((-2.9, 4.4), (-1.0, 4.25), (.9, 4.3), (2.9, 4.55)), .27, .2, lambda x, y: np.full_like(x, .62), bm, 44, 72, 220); rts.append(lg); log('gövde')
    # ------------------------------------------------- yosun tüyü, çim, eğrelti, mantar, çiçek (yüzeye oturtulur)
    bpy.context.view_layer.update(); bvh = B.world_bvh([zem] + [o for o in rocks if o.scale.x > .2] + rts + trunks[:2]); Rn = np.random.default_rng(5)
    def pts(n, ymax=4.0, spread=.72): d = .9 + (ymax - CAM[1] - .9) * Rn.random(n) ** 1.25; return CAM[0] + Rn.uniform(-spread, spread, n) * d, CAM[1] + d
    n = 150000 if q else 30000; x, y = pts(n, 3.5); P, N = B.drop(bvh, x, y, 3.0, .45); a = np.abs(P[:, 0] - stream_x(P[:, 1])) / stream_w(P[:, 1]); on = P[:, 2] - level(P[:, 1]); mo = fbm(P[:, 0], P[:, 1], .7, 21, 3); ok = (on > .1) & ((mo > -.35) | (on > .3)); P = P[ok]; mo = mo[ok]
    mossm = K.grass_blade_mat('yosun_tuy', '#2c5a18', '#6fa32c', '#c2dc56', .45); K.fast_blades('yosun', np.c_[P, .6 + .7 * np.clip(mo + .4, 0, 1)], mossm, h=(.012, .04), w=(.003, .006), bend=.8, segs=2)
    k = (np.random.default_rng(6).random(len(P)) < .085) & (mo > .0); K.fast_blades('cim', np.c_[P[k], np.ones(k.sum())], K.grass_blade_mat('orman_cim', '#2c6a1c', '#69a832', '#cfe468', .5), h=(.08, .24), w=(.005, .010), bend=.75, segs=4); log('yosun', len(P))
    fm = B.leaf_mat('egrelti', ('#1f5a1c', '#4c9a2c', '#a5d04a'), .5); fc = [collection('fern%d' % i, [B.fern('f%d' % i, i + 2, fm, 9 + i % 3 * 2, .62 + .1 * (i % 3))]) for i in range(4)]
    def place(col, x, y, s, zoff=0., rot=None, tilt=0.):
        p, _ = B.drop(bvh, [x], [y], 3.0, 0.); 
        if len(p): return inst(col, V(p[0]) + V((0, 0, zoff)), s, (R.uniform(-tilt, tilt), R.uniform(-tilt, tilt), R.uniform(0, 6.3) if rot is None else rot))
    for x, y, s in ((-1.75, -1.25, .85), (-2.25, -.55, 1.0), (1.95, -1.3, .95), (2.35, -.75, 1.1), (-1.5, 1.6, .9), (1.75, 1.9, 1.), (-2.9, .1, 1.1), (3.1, .3, 1.2), (-1.35, -2.35, .55), (1.45, -2.45, .6), (.9, 2.6, .7), (-1.1, 2.2, .7), (-3.3, 2.4, 1.3), (3.5, 2.6, 1.3)): place(fc[R.randrange(4)], x, y, s, -.02)
    for i in range(110):
        y = R.uniform(2.5, 16); x = R.choice((-1, 1)) * R.uniform(1.3, 7) + float(stream_x(y)); e = inst(fc[R.randrange(4)], (x, y, float(ground([x], [y])[0]) - .03), R.uniform(.9, 1.6), (0, 0, R.uniform(0, 6.3)))
    mc = [grab_col(lambda i=i: B.mushroom('mn%d' % i, i, .15, .1, dots=i % 2 == 0, cap=('#b3261a', '#dc4a28', '#f39a58') if i % 2 == 0 else ('#a85a22', '#d08a42', '#f0c888')), 'mant%d' % i) for i in range(4)]
    for cx, cy, n in ((-1.33, -1.35, 5), (1.5, -1.45, 4), (-1.95, .3, 5), (2.0, .55, 5), (.95, -2.35, 3), (-.98, -2.6, 3)):
        k = R.choice((0, 1, 2, 3))
        for i in range(n): place(mc[(k + (i % 2) * 2) % 4], cx + R.gauss(0, .1), cy + R.gauss(0, .08), R.uniform(.55, 1.25), -.005, tilt=.18)
    gm = B.leaf_mat('sap', ('#3d7a2e', '#5b9a3a', '#7fb84a'), .2); lm = B.leaf_mat('yaprak', ('#2a6a22', '#4f9a34', '#8fc84a'), .45); bmx = B.leaf_mat('can', ('#4a3fd0', '#6d62ee', '#b3a8ff'), .45, .4)
    bc = [grab_col(lambda i=i: B.bell_stem('cc%d' % i, i, .40 + .04 * i, (gm, bmx, lm)), 'can%d' % i) for i in range(4)]
    for cx, cy, n, sp in ((-1.55, -1.75, 9, .22), (1.75, -1.85, 9, .24), (-2.5, -1.1, 8, .3), (2.8, -1.2, 7, .3), (-1.6, .95, 6, .2), (1.55, 1.0, 6, .22), (-2.4, 2.2, 9, .4), (2.4, 2.6, 9, .4)):
        for i in range(n): place(bc[R.randrange(4)], cx + R.gauss(0, sp), cy + R.gauss(0, sp), R.uniform(.7, 1.15), -.01, tilt=.12)
    # düşen yaprak ve iğne yaprak döküntüsü
    lf = []
    for i, cs in enumerate((('#8a4a1e', '#c9762c', '#e8a84a'), ('#6a4a1e', '#a9853c', '#d8c05a'), ('#7a2e16', '#b94a24', '#e07a3a'))):
        mm = B.leaf_mat('dokuntu%d' % i, cs, .3); v = [(0, -.5, 0), (.2, -.2, .06), (.24, .1, .05), (0, .55, -.05), (-.24, .1, .07), (-.2, -.2, .05), (0, 0, .0)]; lf.append(B.raw_mesh('yd%d' % i, v, [(0, 1, 6), (1, 2, 6), (2, 3, 6), (3, 4, 6), (4, 5, 6), (5, 0, 6)], mm, {'t': [.1, .4, .6, 1, .6, .4, .3]}, smooth=False))
    x, y = pts(2600, 3.0); P, N = B.drop(bvh, x, y, 3., .4); on = P[:, 2] - level(P[:, 1]); P = P[on > .04]; n = len(P); P[:, 2] += .008; scatter_faces('dokuntu', lf, P, Rn.uniform(.022, .055, n).astype(np.float32), Rn.uniform(0, 6.3, n), Rn.uniform(-.3, .3, (n, 2))); log('bitki')
    # ------------------------------------------------- tepe örtüsü: huzmenin süzüldüğü yaprak kümeleri + arka çamlar
    fol = K.foliage_mat('tac', translucent=.62); pal = [(0, '#2f7a2a'), (.4, '#59ab34'), (.75, '#a9dc4a'), (1, '#ecfa8a')]
    for i, (x, y, z, r) in enumerate(((-3.4, 4.2, 4.7, 1.7), (3.6, 4.6, 5.0, 1.8), (-1.2, 7.5, 6.4, 1.9), (1.9, 8.5, 6.9, 2.0), (-5.6, 7.5, 5.6, 2.2), (6.2, 8, 5.8, 2.3), (.4, 12, 8.6, 2.4), (-3.4, 13, 8.2, 2.5), (4.2, 13.5, 8.2, 2.5), (-8, 13, 7.5, 3), (8.6, 14, 7.5, 3))):
        Rr = random.Random(i); cl = [(V((x + Rr.gauss(0, r * .7), y + Rr.gauss(0, r * .5), z + Rr.gauss(0, r * .28))), V((r * Rr.uniform(.35, .6),) * 2 + (r * .3,))) for _ in range(9)]; K.crown('tac%d' % i, cl, V((x, y, z)), V((r * 1.5, r * 1.3, r * .8)), pal, leaf=.17, density=230, seed=i, mat=fol, shell=.55, droop=.6)
    pn = [(0, '#3a8a2c'), (.4, '#69bb3a'), (.75, '#b6e650'), (1, '#f0ff9a')]
    for i, (x, y, z, r) in enumerate(((-1.45, -1.5, 1.90, .40), (1.50, -1.35, 1.96, .42), (-.80, -.2, 2.50, .42), (.95, .3, 2.66, .46), (-2.4, .2, 2.62, .6), (2.6, .4, 2.70, .6), (.10, 1.6, 3.15, .55))):
        Rr = random.Random(50 + i); cl = [(V((x + Rr.gauss(0, r * .6), y + Rr.gauss(0, r * .4), z + Rr.gauss(0, r * .2))), V((r * Rr.uniform(.3, .55),) * 2 + (r * .28,))) for _ in range(8)]; K.crown('dal%d' % i, cl, V((x, y, z)), V((r * 1.5, r * 1.3, r * .8)), pn, leaf=.085, density=700, seed=70 + i, mat=fol, shell=.45, droop=.9)
    pf = K.foliage_mat('cam', translucent=.4); pc = [grab_col(lambda i=i: K.pine('cp%d' % i, 1.0, 60 + i, fol=pf, palette=(K.PAL_PINE2, K.PAL_PINE, K.PAL_PINE3)[i % 3]), 'camp%d' % i) for i in range(3)]
    for i in range(46):
        y = R.uniform(11, 34); x = R.uniform(-1, 1) * (3 + y * .55); 
        if abs(x) < 1.2: continue
        s = R.uniform(4, 9); inst(pc[i % 3], (x, y, float(ground([x], [y])[0]) - .3), s, (0, 0, R.uniform(0, 6)))
    # ------------------------------------------------- Okti (atlayış)
    r_, arm = okti('idle', 1, 1.02, OKP, yaw=34, root_tilt=(6, -8, 0), pose=dict(LeftArm=(-34, -78, 0), RightArm=(18, 74, 0), LeftForeArm=(0, -12, 0), RightForeArm=(0, 14, 0), LeftUpLeg=(-62, 0, 14), LeftLeg=(48, 0, 0), RightUpLeg=(34, 0, -10), RightLeg=(52, 0, 0), RightFoot=(20, 0, 0), Spine=(8, 0, 0), Head=(-8, 0, 3)))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=1); s0 = bpy.context.object; s0.hide_render = True
    # uçuşan toz / ateş böceği benekleri
    em = bpy.data.materials.new('toz'); em.use_nodes = True; nt = em.node_tree; nt.nodes.clear(); e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = C('#fff2b0'); e.inputs[1].default_value = 6; nt.links.new(e.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0]); s1 = s0.data.copy(); s1.materials.clear(); s1.materials.append(em)
    for i in range(80): d = R.uniform(2.2, 9); s = R.uniform(.0007, .0024) * d ** .6; p = frame_at(R.random(), R.uniform(.25, .98), d); o = obj(s1, p, s); o.visible_shadow = False
    # ------------------------------------------------- ışık
    so, sdv = sun(46, 24, opt('gunes', 24.0), .55, '#ffe4a0'); gobo(11.5, 60, opt('delik', .50), .55, (3, 8)); sky([(0, '#f7ffd2'), (.12, '#e4fbb6'), (.35, '#bfeeb0'), (1., '#a7e2c8')], opt('gok', 1.5), amb='#c4dfe4', amb_strength=opt('dolgu', 1.0))
    volume_box((0, 16, 5.0), (44, 40.5, 11.5), opt('sis', .034), '#e8fbdf', .66, falloff=(1.0, 13.0))
    light('AREA', (-2.6, -3.6, 3.2), opt('on', 125.), '#fff4ea', 1.8, (0.1, 0, .9)); light('SPOT', (1.4, 2.6, 4.6), opt('kenar', 420.), '#ffe9a8', .12, (0.05, 0, .9), 26, .7)
    light('AREA', (0, -4.5, .5), 14., '#a9e6ff', 2.0, (0, 0, .4))
    for y, z, e, s_ in ((5, 7.6, 1300., 9.), (12, 11.2, 2400., 9.), (-.2, 4.3, 130., 4.5)): light('AREA', (0, y, z), e * opt('tepe', 1.), '#f4ffb0', s_, (0, y, 0))
    for i, (u0, u1, v1, d, w0, w1, k) in enumerate(((.60, .50, .30, 6.6, .10, .42, .50), (.70, .665, .26, 7.6, .07, .36, .36), (.485, .345, .36, 6.0, .07, .30, .34), (.80, .80, .40, 9.0, .10, .5, .30), (.40, .20, .30, 7.5, .06, .28, .24))): shaft(u0, 1.06, u1, v1, d, w0, w1, k * opt('huz', 1.), '#fff0b0', i)
    render()

def grab_col(fn, name): b = set(bpy.data.objects); fn(); return collection(name, [o for o in bpy.data.objects if o not in b])
main()
