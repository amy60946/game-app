# 5. yükleme görseli: gün batımında denizin ortasında bütün ada; uçurum kenarında Okti, yanan fener, bulut denizi, balina (load_lighthouse.jpg).
# Ada art/code3d/v6 hattıyla kurulur; önce arazi: <python> art/code3d/v6/terrain_v6.py <YUK_ONBELLEK>/ada/ada.npz
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
os.environ.setdefault('ROCK_SUB', '1')
from ortak import *
from ortak import _WG
import bitki as B
import island_v6 as I, kit3_v6 as K3, terrain_v6 as TV

HEAD = math.radians(46 + 7)                     # bakış: kuzeybatı (0 = +Y, artı = sola)
C0 = V((-4.0, 8.0, 0)); DIST, HIGH = 225.0, 62.0
FWD = V((-math.sin(math.radians(46)), math.cos(math.radians(46)), 0)); CAMP = C0 - FWD * DIST + V((0, 0, HIGH))

def cliff_h(x, y):
    """Yerel (kamera 0,0, bakış +Y): uçurum üstü; kenarı soldan sağa çapraz ve girintili."""
    x = np.asarray(x, np.float32); y = np.asarray(y, np.float32); e = 5.15 - .55 * x * ss(-1.2, 2.4, x) - .10 * x + .35 * fbm(x, y * 0, .55, 3, 3) + .12 * fbm(x, y * 0, 2.2, 4, 2); d = e - y
    h = -1.42 + .10 * fbm(x, y, .5, 6, 3) + .03 * fbm(x, y, 2., 7, 2) + .16 * ss(1.0, .1, d); return np.where(d > 0, h - .10 * np.exp(-d / .05), h - .1 - 14 * (1 - np.exp(d / 2.2)) + .12 * fbm(x * 2, y * 5, 1.2, 8, 3)).astype(np.float32), d

def cliff_mat():
    m, g = new_mat('ucurum'); o = g.obj(); d = g.attr('kenar'); n1 = g.noise(o, 1.3, 5, .6); n2 = g.noise(o, 16., 5, .7); gr = g.ramp(g.math('ADD', g.math('MULTIPLY', n1, .6), g.math('MULTIPLY', n2, .4)), [(.3, '#3d6f24'), (.5, '#6d9d34'), (.7, '#b4c455')])
    rk = g.ramp(g.noise(g.mapping(o, (1, 1, 3)), 2.2, 6, .65), [(.3, '#5c4a52'), (.5, '#94796f'), (.72, '#d0ac8e')]); col = g.mix(g.rng(g.math('ADD', d, g.math('MULTIPLY', g.math('SUBTRACT', n1, .5), .35)), .02, .12), rk, gr); g.out(col, .92, g.bump(n2, .7, .03)); return m

def beam(p, dirv, L, r0, r1, strength):
    """Fenerin ışık huzmesi: saydam, uca doğru sönen koni."""
    n, na = 24, 40; t = np.linspace(0, 1, n); a = np.linspace(0, 2 * np.pi, na, endpoint=False); q = V(dirv).normalized().to_track_quat('Z', 'Y').to_matrix(); R = np.array(q); P = np.stack([np.cos(a)[None] * (r0 + (r1 - r0) * t)[:, None], np.sin(a)[None] * (r0 + (r1 - r0) * t)[:, None], (L * t)[:, None] * np.ones((1, na))], -1) @ R.T + np.array(p)
    m = bpy.data.materials.new('huzme'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = _WG(nt); tt = g.attr('t'); lw = nt.nodes.new('ShaderNodeLayerWeight'); lw.inputs[0].default_value = .5; k = g.math('MULTIPLY', g.math('POWER', g.math('SUBTRACT', 1., tt), 1.8), g.math('POWER', g.math('SUBTRACT', 1., lw.outputs['Facing']), 1.6))
    em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = C('#ffe7a0'); nt.links.new(g.math('MULTIPLY', k, strength), em.inputs[1]); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); ad = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(em.outputs[0], ad.inputs[0]); nt.links.new(tr.outputs[0], ad.inputs[1]); nt.links.new(ad.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0])
    o = B.surf('huzme', P, None, m, {'t': t[:, None] * np.ones((1, na))}); o.visible_shadow = o.visible_diffuse = o.visible_glossy = False; return o

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=opt('poz', 0.), bounces=5); q = opt('ince', 1); sc.cycles.transparent_max_bounces = 16
    pitch = math.radians(-7.5); aim = V((-math.sin(HEAD) * math.cos(pitch), math.cos(HEAD) * math.cos(pitch), math.sin(pitch))); yaw = HEAD; cam = camera(CAMP, CAMP + aim, 24, focus=CAMP + aim * 6.5, fstop=5.6); sc.camera.data.clip_end = 20000; bpy.context.view_layer.update()
    # ------------------------------------------------- ada (v6 hattı)
    L = I.Land(os.path.join(CACHE, 'ada', 'ada.npz')); BF = I.biome_fields(L); cols, rw = I.terrain_colors(L, BF); I.terrain_mesh(L, cols, rw); I.water(L); log('arazi, su')
    P = I.make_protos(); log('örnekler'); I.place_world(L, BF, P)
    for r in L.lay['regions']: r['size'] *= {'region_lighthouse': 3.0, 'region_home': 1.45, 'region_shop': 1.45, 'region_festival': 1.35, 'region_game_hut': 1.3, 'region_pier': 1.5}.get(r['id'], 1.2)
    I.buildings(L); I.beach_life(L, P, random.Random(11)); K3.place_temple(L, lambda c, x, z, y, r, s: I.inst(c, x, z, y, r, s), *TV.SPOTS['temple']); log('yapılar', len(bpy.data.objects))
    sea_look(bpy.data.materials['sea_m'])
    # fener ışığı
    lx, lz = 60.0, 46.0; ly = L.height(lx, lz); hb = lh_top(); p = V((lx, lz, ly + hb)); light('POINT', p, 9000., '#ffd884', 1.2); bpy.ops.mesh.primitive_uv_sphere_add(radius=1.15, location=p); s = bpy.context.object; em = bpy.data.materials.new('lamba'); em.use_nodes = True; e = em.node_tree.nodes['Principled BSDF']; e.inputs['Emission Color'].default_value = C('#ffe39a'); e.inputs['Emission Strength'].default_value = 14; s.data.materials.append(em)
    rt = V((math.cos(HEAD), math.sin(HEAD), 0)); beam(p, -rt * 1. - aim * .25 + V((0, 0, .02)), 95, .9, 9, .5); beam(p, rt * 1. + aim * .3 + V((0, 0, .03)), 80, .9, 8, .5)
    # ------------------------------------------------- balina
    w = model('sf_whale', (0, 0, 0), w=1.0); w.location = (0, 0, 0)
    pw = frame_ground(opt('bu', .885), opt('bv', .285), 0.); w.scale = tuple(v * opt('bb', 17.) for v in w.scale); w.location = pw + V((0, 0, -3.2)); w.rotation_euler = (math.radians(-14), 0, HEAD + math.radians(62)); log('balina', tuple(round(v) for v in pw))
    spout(pw + V((-math.sin(HEAD + math.radians(62)) * 9, math.cos(HEAD + math.radians(62)) * 9, 1.5)))
    # tekneler
    for i, (u, v, s, a) in enumerate(((.30, .345, 9., 40), (.70, .235, 8., -30), (.96, .47, 11., 20))): model('fn_boat_%s' % 'abc'[i], frame_ground(u, v, 0.) + V((0, 0, -.5)), h=s, yaw=math.degrees(HEAD) + a)
    # ------------------------------------------------- ön plan: uçurum (yerel eksende kurulur, kameraya göre döndürülür)
    fg = grab(lambda: foreground(q), 'onplan'); fg.location = CAMP; fg.rotation_euler = (0, 0, HEAD); log('ön plan')
    # ------------------------------------------------- ışık, gök, bulut denizi
    saz = math.degrees(-HEAD) + 25; so, sd = sun(opt('gy', 13.), saz + 12, opt('gunes', 4.2), 1.0, '#ffb56a'); fl, _ = sun(38, math.degrees(-HEAD) + 180 + 25, opt('dolgu2', 1.15), 25, '#ffc9b8'); fl.data.cycles.cast_shadow = False; fl.visible_glossy = False
    disc = V((math.sin(math.radians(saz)) * math.cos(math.radians(3.5)), math.cos(math.radians(saz)) * math.cos(math.radians(3.5)), math.sin(math.radians(3.5))))
    sky([(0.0, '#ffc27a'), (.05, '#ffa877'), (.13, '#f78f92'), (.26, '#b97fc4'), (.5, '#5d74cf'), (1., '#2f50ae')], 1., amb='#a9a4e6', amb_strength=opt('dolgu', .8), sun_dir=disc, glow='#fff0b0', glow_amt=1.0, glow_pow=60, wisps=.5, wisp_col='#ffd0a8')
    P_ = lambda n: os.path.join(CACHE, 'bulut', n + '.png'); hz = '#ffb98c'
    for n, u, v, w_, hzk, fp in (('b1', .16, .70, .62, .22, 0), ('b2', .52, .685, .5, .35, 0), ('b3', .93, .73, .55, .16, 0), ('b2', .30, .66, .4, .5, 1), ('b1', .74, .655, .36, .55, 1), ('b3', .02, .66, .35, .45, 1), ('b2', .62, .90, .34, .05, 1), ('b1', .36, .87, .26, .08, 1)):
        if os.path.exists(P_(n)): plate('bl%s%d' % (n, int(u * 100)), P_(n), u, v, 5200 - 2600 * (1 - hzk), w_, 1.0, haze=(hz, hzk), flip=bool(fp))
    render()

def lh_top(): o = model('b_lighthouse', (0, 0, -500), w=16.5); bpy.context.view_layer.update(); zs = [(c.matrix_world @ V(b)).z for c in o.children for b in c.bound_box]; return (max(zs) - min(zs)) * .80

def sea_look(m):
    """v6 denizini gün batımına uyarlar: ufuk pusu sıcak, derin renk canlı, açıkta uzun dalga + kırık tepeler."""
    nt = m.node_tree
    for n in nt.nodes:
        if n.type == 'MIX' and n.data_type == 'RGBA' and not n.inputs[7].is_linked and abs(n.inputs[7].default_value[0] - K.srgb('#8fc3ea')[0]) < .01: n.inputs[7].default_value = C('#f6a88a')
        if n.type == 'VALTORGB':
            for e, h in zip(n.color_ramp.elements, ('#b8f7e2', '#5be0d2', '#22b9c9', '#1787c0', '#1b62ac')): e.color = C(h)

def spout(p):
    """Balinanın su fıskiyesi: yukarı açılan damla bulutu."""
    R = random.Random(2); m, g = new_mat('fiskiye'); g.out('#ffffff', .4); g._in(g.b.inputs['Emission Color'], '#ffe6d4'); g.b.inputs['Emission Strength'].default_value = .5; bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1); s0 = bpy.context.object; s0.data.materials.append(m); bpy.ops.object.shade_smooth(); s0.hide_render = True
    for i in range(420):
        t = R.random() ** .8; a = R.uniform(0, 6.3); r = (.12 + 2.6 * t ** 2.2) * R.random() ** .4; z = 9.5 * (1.7 * t - .72 * t * t) - 2.4 * max(0, t - .6) * r; s = R.uniform(.10, .34) * (1.1 - .5 * t); obj(s0.data, p + V((math.cos(a) * r, math.sin(a) * r, z)), (s, s, s * R.uniform(1, 1.8)))

def foreground(q):
    nd, nu = (900, 1300) if q else (400, 600); D, U = np.meshgrid(np.linspace(1.2, 9.0, nd), np.linspace(-1.05, 1.05, nu), indexing='ij'); X = (U * D).astype(np.float32); Y = D.astype(np.float32); Z, d = cliff_h(X, Y); grid('ucurum', X, Y, Z, cliff_mat(), {'kenar': d}); H = lambda x, y: float(cliff_h([x], [y])[0][0])
    rm = K.rock_mat('ucurum_tas', base='#a58a80', dark='#5f4c55', light='#dcb99a', moss='#7a9a34', moss_amt=.6, cracks=.6); R = random.Random(8)
    for i, (x, y, s) in enumerate(((-3.3, 4.6, .75), (-4.2, 5.6, 1.1), (1.55, 3.75, .42), (2.1, 3.0, .55), (-.55, 5.0, .26), (3.2, 2.6, .8), (-2.2, 5.35, .4))): o = K.boulder('ut%d' % i, (s, s * .85, s * .7), 90 + i, cuts=10, mat=rm, bevel=.14, top_flat=.2); o.location = (x, y, H(x, y) + s * .12); md = o.modifiers.new('s', 'SUBSURF'); md.subdivision_type = 'SIMPLE'; md.levels = 0; md.render_levels = 2
    Rn = np.random.default_rng(3); n = 90000 if q else 25000; y = 1.3 + 4.4 * Rn.random(n) ** .8; x = Rn.uniform(-1., 1., n) * y; z, d = cliff_h(x, y); ok = d > .03; x, y, z = x[ok], y[ok], z[ok]; sz = .7 + .6 * (fbm(x, y, .7, 12, 3) * .5 + .5); K.fast_blades('ucim', np.c_[x, y, z, sz], K.grass_blade_mat('uc_cim', '#3f7a24', '#86b53a', '#f0dc78', .55), h=(.07, .20), w=(.005, .010), bend=.65, segs=4)
    sm = B.leaf_mat('sap', ('#3d7a2e', '#5b9a3a', '#7fb84a'), .2); lm = B.leaf_mat('yaprak', ('#2f7a24', '#57a838', '#9ad452'), .45); kinds = [('#ffffff', '#fff3d8', '#f2b21e', 14, .05), ('#ff9a4a', '#ffd48a', '#8a3a1a', 11, .05), ('#ff7f9e', '#ffd0dc', '#ffd24a', 9, .05)]
    fl = [grab_col(lambda i=i, k=k: B.daisy('ud%d' % i, i * 5, .22 + .04 * i, k[:2], k[2], k[3], k[4], (sm, lm)), 'ucic%d' % i) for i, k in enumerate(kinds)]
    for cx, cy, k, m_ in ((-2.6, 3.3, 0, 12), (-1.95, 2.7, 1, 8), (1.3, 2.7, 1, 9), (1.75, 2.35, 2, 9), (-3.1, 4.1, 2, 9), (.35, 3.4, 0, 7), (-.2, 4.7, 0, 5), (.9, 4.0, 2, 6)):
        for _ in range(m_): x, y = cx + R.gauss(0, .24), cy + R.gauss(0, .18); (inst(fl[k], (x, y, H(x, y) - .01), R.uniform(.7, 1.15), (R.uniform(-.1, .1), R.uniform(-.1, .1), R.uniform(0, 6))) if cliff_h([x], [y])[1][0] > .1 else None)
    ox, oy = -1.18, 4.35; okti('idle', 1, 1.10, (ox, oy, H(ox, oy) - .01), yaw=opt('oyaw', 132.), pose=dict(RightArm=(-30, 96, 0), LeftArm=(-6, -22, 0), RightForeArm=(0, 10, 0), Head=(-6, 0, 0)))

def grab_col(fn, name): b = set(bpy.data.objects); fn(); return collection(name, [o for o in bpy.data.objects if o not in b])
main()
