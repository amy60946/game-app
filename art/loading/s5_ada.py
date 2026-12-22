# 5. yükleme görseli: gün batımında denizin ortasında bütün ada; uçurum kenarında Okti, yanan fener, bulut denizi, balina (load_lighthouse.jpg).
# Ada art/code3d/v6 hattıyla kurulur; önce arazi: <python> art/code3d/v6/terrain_v6.py <YUK_ONBELLEK>/ada/ada.npz
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
os.environ.setdefault('ROCK_SUB', '1')
from ortak import *
from ortak import _WG
import bitki as B
import island_v6 as I, kit3_v6 as K3, terrain_v6 as TV

HEAD = math.radians(46 + 7)                     # bakış: kuzeybatı (0 = +Y, artı = sola)
C0 = V((-4.0, 8.0, 0)); DIST, HIGH = 226.0, 62.0
FWD = V((-math.sin(math.radians(46)), math.cos(math.radians(46)), 0)); CAMP = C0 - FWD * DIST + V((0, 0, HIGH))

def cliff_h(x, y):
    """Yerel (kamera 0,0, bakış +Y): uçurum üstü; kenarı soldan sağa çapraz ve girintili."""
    x = np.asarray(x, np.float32); y = np.asarray(y, np.float32); e = 5.05 - 1.75 * x * ss(-.9, 1.7, x) - .06 * x + .35 * fbm(x, y * 0, .55, 3, 3) + .12 * fbm(x, y * 0, 2.2, 4, 2); d = e - y
    h = -1.78 + .10 * fbm(x, y, .5, 6, 3) + .03 * fbm(x, y, 2., 7, 2) + .16 * ss(1.0, .1, d); return np.where(d > 0, h - .10 * np.exp(-d / .05), h - .1 - 14 * (1 - np.exp(d / 2.2)) + .12 * fbm(x * 2, y * 5, 1.2, 8, 3)).astype(np.float32), d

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
    pitch = math.radians(-7.5); aim = V((-math.sin(HEAD) * math.cos(pitch), math.cos(HEAD) * math.cos(pitch), math.sin(pitch))); yaw = HEAD; cam = camera(CAMP, CAMP + aim, 24, focus=CAMP + aim * 6.5, fstop=5.6); sc.camera.data.clip_end = 90000; bpy.context.view_layer.update()
    # ------------------------------------------------- ada (v6 hattı)
    L = I.Land(os.path.join(CACHE, 'ada', 'ada.npz')); BF = I.biome_fields(L); cols, rw = I.terrain_colors(L, BF)
    k = np.exp(-((L.X + 41) ** 2 + (L.Z - 49) ** 2) / (2 * 4.5 ** 2)).astype(np.float32); L.snw = L.snw * (1 - k); cols = cols + (np.array(K.srgb('#8f8794'), np.float32) - cols) * (k * .85)[..., None]      # karlı dağdaki düz beyaz teras
    I.terrain_mesh(L, cols, rw); I.water(L); log('arazi, su')
    P = I.make_protos(); log('örnekler'); I.place_world(L, BF, P)
    for r in L.lay['regions']: r['size'] *= {'region_lighthouse': 3.0, 'region_home': 1.45, 'region_shop': 1.45, 'region_festival': 1.35, 'region_game_hut': 1.3, 'region_pier': 1.5}.get(r['id'], 1.2)
    I.buildings(L); I.beach_life(L, P, random.Random(11)); K3.place_temple(L, lambda c, x, z, y, r, s: I.inst(c, x, z, y, r, s), *TV.SPOTS['temple']); log('yapılar', len(bpy.data.objects))
    sea_look(bpy.data.materials['sea_m'])
    # fener ışığı
    lx, lz = 60.0, 46.0; ly = L.height(lx, lz); hb = lh_top(); p = V((lx, lz, ly + hb)); light('POINT', p, 9000., '#ffd884', 1.2); bpy.ops.mesh.primitive_uv_sphere_add(radius=1.15, location=p); s = bpy.context.object; em = bpy.data.materials.new('lamba'); em.use_nodes = True; e = em.node_tree.nodes['Principled BSDF']; e.inputs['Emission Color'].default_value = C('#ffe39a'); e.inputs['Emission Strength'].default_value = 14; s.data.materials.append(em)
    rt = V((math.cos(HEAD), math.sin(HEAD), 0)); beam(p, -rt * 1. - aim * .25 + V((0, 0, .03)), 120, 1.0, 13, opt('hz', 1.5)); beam(p, rt * 1. + aim * .3 + V((0, 0, .04)), 90, 1.0, 10, opt('hz', 1.5))
    # ------------------------------------------------- balina
    def whale(u, v, size, pitch, yaw_, z):
        w = model('sf_whale', (0, 0, 0), w=1.0); w.scale = tuple(c * size for c in w.scale); p = frame_ground(u, v, 0.); w.location = p + V((0, 0, z)); w.rotation_euler = (math.radians(pitch), 0, HEAD + math.radians(yaw_)); return p
    pw = whale(.115, .435, opt('bb', 42.), opt('bx', -66.), 196, opt('bz', -3.)); splash(pw, 5.0, 150, 3)                         # dalan anne: kuyruk yukarıda
    pv = whale(.215, .405, 24., -9, 70, -3.6); spout(pv + V((-math.sin(HEAD + math.radians(70)) * 6, math.cos(HEAD + math.radians(70)) * 6, 2.0))); log('balina')
    for x_, z_, s_ in ((-40.5, 45.5, 1.), (-37.5, 47., .85), (-43.5, 46.5, 1.1), (-38.6, 43.8, .8)): I.inst(P['pine_snow'][0] if isinstance(P['pine_snow'], (list, tuple)) else P['pine_snow'], x_, z_, L.height(x_, z_) - .2, x_, s_)
    # tekneler
    for i, (u, v, s, a) in enumerate(((.30, .345, 9., 40), (.70, .235, 8., -30), (.96, .47, 11., 20))): model('fn_boat_%s' % 'abc'[i], frame_ground(u, v, 0.) + V((0, 0, -.5)), h=s, yaw=math.degrees(HEAD) + a)
    # ------------------------------------------------- ön plan: uçurum (yerel eksende kurulur, kameraya göre döndürülür)
    fl = flowers(); fg = grab(lambda: foreground(q, fl), 'onplan'); [(m.node_tree.nodes['Principled BSDF'].inputs['Coat Weight'].__setattr__('default_value', .12), m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].__setattr__('default_value', .55)) for m in bpy.data.materials if m.name.startswith('okti')]; fg.location = CAMP; fg.rotation_euler = (0, 0, HEAD); log('ön plan')
    # ------------------------------------------------- ışık, gök, bulut denizi
    saz = math.degrees(-HEAD) + 25; so, sd = sun(opt('gy', 15.), saz + 40, opt('gunes', 6.0), 1.0, '#ffb877'); fl, _ = sun(38, math.degrees(-HEAD) + 180 + 25, opt('dolgu2', 1.9), 25, '#ffd2bd'); fl.data.cycles.cast_shadow = False; fl.visible_glossy = False; gl, _ = sun(5., saz, opt('yakamoz', .16), 5., '#ffcf86'); gl.visible_diffuse = False
    disc = V((math.sin(math.radians(saz)) * math.cos(math.radians(3.5)), math.cos(math.radians(saz)) * math.cos(math.radians(3.5)), math.sin(math.radians(3.5))))
    sky([(0.0, '#ffc27a'), (.05, '#ffa877'), (.13, '#f78f92'), (.26, '#b97fc4'), (.5, '#5d74cf'), (1., '#2f50ae')], 1., amb='#a9a4e6', amb_strength=opt('dolgu', 1.0), sun_dir=disc, glow='#fff0b0', glow_amt=1.0, glow_pow=60, wisps=.5, wisp_col='#ffd0a8')
    P_ = lambda n: os.path.join(CACHE, 'bulut', n + '.png'); hz = '#ffb98c'
    # bulut denizi: ufka yakın alçak sıra (pusta erir), önünde iri kümeler, üstte iki yalnız bulut
    for n, u, v, w_, hzk, fp in (('a3', .12, .672, .55, .50, 0), ('a3', .47, .668, .50, .58, 1), ('a3', .80, .668, .46, .60, 0), ('a1', .30, .690, .42, .42, 1), ('a1', .64, .684, .36, .50, 0), ('a1', .98, .690, .40, .42, 1),
                                 ('a2', .10, .745, .52, .20, 0), ('a1', .44, .715, .46, .26, 0), ('a4', .955, .735, .34, .18, 1), ('a4', .27, .735, .26, .30, 1), ('a4', .60, .90, .22, .05, 0), ('a1', .33, .945, .30, .06, 1)):
        plate('bl%s%d' % (n, int(u * 100)), P_(n), u, v, 21000 - 9000 * (1 - hzk), w_, 1.0, haze=(hz, hzk), flip=bool(fp), lift=.22, lift_col='#e0a0c0', soft=(.12 if v < .8 else 0.))
    if opt('isin', ''):
        for q_ in str(opt('isin', '')).split('/'): u_, v_ = [float(t) for t in q_.split(',')]; o_, d_ = frame_ray(u_, v_); [o.hide_set(True) for o in sc.objects if o.name.startswith('huzme')]; bpy.context.view_layer.update(); h_ = sc.ray_cast(bpy.context.evaluated_depsgraph_get(), o_ + d_ * 9, d_); print('ışın', q_, [round(t) for t in h_[1]], h_[4].name, h_[4].data.materials[0].name if h_[4].data.materials else '', flush=True)
        return
    render()

def lh_top(): o = model('b_lighthouse', (0, 0, -500), w=16.5); bpy.context.view_layer.update(); zs = [(c.matrix_world @ V(b)).z for c in o.children for b in c.bound_box]; return (max(zs) - min(zs)) * .80

def sea_look(m):
    """v6 denizini gün batımına uyarlar: ufuk pusu sıcak, derin renk canlı, açıkta uzun dalga + kırık tepeler."""
    nt = m.node_tree; geo = nt.nodes.new('ShaderNodeNewGeometry'); im = bpy.data.images['wdepth']; w, h = im.size; px = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(h, w, 4)
    yy, xx = np.mgrid[0:h, 0:w]; e = ss(0, 14 / TV.STEP, np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)).astype(np.float32)); px[..., 0] = np.maximum(px[..., 0], 1 - e); px[..., 1] *= e; px[..., 2] *= e; im.pixels.foreach_set(px.ravel()); im.pack()      # ızgara kenarında derin: sığ renk dışarı uzamasın
    for n in list(nt.nodes):
        if n.type == 'MIX' and n.data_type == 'RGBA' and not n.inputs[7].is_linked and abs(n.inputs[7].default_value[0] - K.srgb('#8fc3ea')[0]) < .01: n.inputs[7].default_value = C('#c890b4')
        if n.type == 'TEX_NOISE' or n.type == 'MAPPING' and n.outputs[0].links and n.outputs[0].links[0].to_node.type == 'TEX_NOISE':      # gürültü dünya ölçüsünde (v6'da düzlem ölçeğiyle eziliyordu)
            if n.inputs['Vector'].is_linked and n.inputs['Vector'].links[0].from_node.type == 'TEX_COORD': nt.links.new(geo.outputs['Position'], n.inputs['Vector'])
        if n.type == 'TEX_NOISE' and abs(n.inputs['Scale'].default_value - .25) < .01: n.inputs['Scale'].default_value = .55; n.inputs['Detail'].default_value = 7; n.inputs['Roughness'].default_value = .72
        if n.type == 'VALTORGB':
            for e, h in zip(n.color_ramp.elements, ('#b8f7e2', '#5be0d2', '#22b9c9', '#1787c0', '#1b62ac')): e.color = C(h)

    # açıkta kırık dalga tepeleri: rüzgâra dik ince beyaz çizgiler, kümeler hâlinde
    g = _WG(nt); b = nt.nodes['Principled BSDF']; ps = geo.outputs['Position']; r = -HEAD
    w1 = g.noise(g.mapping(ps, (.10, .55, 1), rot=(0, 0, .5)), 1., 5, .62); w2 = g.noise(ps, .022, 3, .5); wc = g.math('MULTIPLY', g.rng(w1, .63, .70), g.rng(w2, .46, .62)); old = b.inputs['Base Color'].links[0].from_socket
    sw = g.noise(g.mapping(ps, (.035, .13, 1), rot=(0, 0, .5)), 1., 3, .5); col = g.mix(g.rng(sw, .35, .65, 0, .35), old, '#0f4f9c', 'MULTIPLY'); col = g.mix(g.math('MULTIPLY', wc, .8), col, '#ffeade'); nt.links.new(col, b.inputs['Base Color'])
    bn = next(n for n in nt.nodes if n.type == 'BUMP'); bn.inputs['Strength'].default_value = .55; h0 = bn.inputs['Height'].links[0].from_socket; nt.links.new(g.math('ADD', g.math('MULTIPLY', h0, .5), g.math('MULTIPLY', sw, 3.)), bn.inputs['Height']); b.inputs['Roughness'].default_value = .16
    # ufka kadar uzanan dış deniz (ızgara denizi 3 km'de biter)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, 0, -.6)); o = bpy.context.object; o.scale = (60000, 60000, 1); m2, g = new_mat('dis_deniz'); cd = g.n.new('ShaderNodeCameraData'); q = g.rng(cd.outputs['View Distance'], 1500, 9000)
    g.out(g.mix(q, '#9f7fb6', '#d79ab0'), .22, g.bump(g.noise(g.mapping(g.pos(), (.035, .13, 1), rot=(0, 0, .5)), 1., 3, .5), .5, 1.))
    o.data.materials.append(m2)

def splash(p, r, n, seed):
    """Kuyruk dibinde su sıçraması + köpük halkası."""
    R = random.Random(seed); m, g = new_mat('sicrama'); g.out('#ffffff', .5); g._in(g.b.inputs['Emission Color'], '#ffe6d4'); g.b.inputs['Emission Strength'].default_value = .35; bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1); s0 = bpy.context.object; s0.data.materials.append(m); bpy.ops.object.shade_smooth(); s0.hide_render = True
    for i in range(n):
        a = R.uniform(0, 6.3); q = r * R.uniform(.55, 1.25); ring = R.random() < .6; s = R.uniform(.15, .5); obj(s0.data, p + V((math.cos(a) * q, math.sin(a) * q, .1 if ring else 3.2 * R.random() ** 1.6)), (s * (2.2 if ring else 1), s * (2.2 if ring else 1), s * (.25 if ring else 1)))

def spout(p):
    """Balinanın su fıskiyesi: yukarı doğru açılan, tepesi yumuşak buğu + çevresinde damlalar."""
    R = random.Random(2); m, g = new_mat('fiskiye'); g.out('#ffffff', .4); g._in(g.b.inputs['Emission Color'], '#ffe6d4'); g.b.inputs['Emission Strength'].default_value = .45; g.b.inputs['Alpha'].default_value = .15; bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1); s0 = bpy.context.object; s0.data.materials.append(m); bpy.ops.object.shade_smooth(); s0.hide_render = True
    for i in range(900):
        t = R.random() ** .75; a = R.uniform(0, 6.3); k = R.random() ** .5; r = (.18 + 2.5 * t ** 1.25) * k; z = 11.5 * t * (1 - .22 * k * k * t); s = R.uniform(.14, .42) * (.7 + .7 * t); obj(s0.data, p + V((math.cos(a) * r + .9 * t * t, math.sin(a) * r, z)), (s, s, s * 1.2))

def flowers():
    sm = B.leaf_mat('sap', ('#5f9a34', '#8cc850', '#b4e070'), .3); lm = B.leaf_mat('yaprak', ('#2f7a24', '#57a838', '#9ad452'), .45); kinds = [('#ffffff', '#fff3d8', '#f2b21e', 14, .05), ('#ff9a4a', '#ffd48a', '#8a3a1a', 11, .05), ('#ff7f9e', '#ffd0dc', '#ffd24a', 9, .05)]
    return [grab_col(lambda i=i, k=k: B.daisy('ud%d' % i, i * 5, .135 + .012 * i, k[:2], k[2], k[3], k[4], (sm, lm), stem=.0075, leaf=1.25, face=.5, up=.9, n_leaf=9), 'ucic%d' % i) for i, k in enumerate(kinds)]

def foreground(q, fl):
    nd, nu = (900, 1300) if q else (400, 600); D, U = np.meshgrid(np.linspace(1.2, 9.0, nd), np.linspace(-1.05, 1.05, nu), indexing='ij'); X = (U * D).astype(np.float32); Y = D.astype(np.float32); Z, d = cliff_h(X, Y); grid('ucurum', X, Y, Z, cliff_mat(), {'kenar': d}); H = lambda x, y: float(cliff_h([x], [y])[0][0])
    rm = K.rock_mat('ucurum_tas', base='#a58a80', dark='#5f4c55', light='#dcb99a', moss='#7a9a34', moss_amt=.6, cracks=.6); R = random.Random(8)
    for i, (x, y, s) in enumerate(((-3.6, 4.5, .62), (-4.6, 5.0, .9), (1.35, 3.25, .30), (1.95, 2.35, .34), (-.25, 4.75, .20), (-2.55, 4.85, .34))): o = K.boulder('ut%d' % i, (s, s * .85, s * .7), 90 + i, cuts=10, mat=rm, bevel=.14, top_flat=.2); o.location = (x, y, H(x, y) + s * .12); md = o.modifiers.new('s', 'SUBSURF'); md.subdivision_type = 'SIMPLE'; md.levels = 0; md.render_levels = 2
    Rn = np.random.default_rng(3); n = 90000 if q else 25000; y = 1.3 + 4.4 * Rn.random(n) ** .8; x = Rn.uniform(-1., 1., n) * y; z, d = cliff_h(x, y); ok = d > .03; x, y, z = x[ok], y[ok], z[ok]; sz = .7 + .6 * (fbm(x, y, .7, 12, 3) * .5 + .5); K.fast_blades('ucim', np.c_[x, y, z, sz], K.grass_blade_mat('uc_cim', '#4f8f2a', '#9cc944', '#ffe98a', .6), h=(.07, .20), w=(.005, .010), bend=.65, segs=4)
    for cx, cy, k, m_ in ((-2.5, 3.5, 0, 16), (-2.0, 2.9, 1, 14), (.95, 2.6, 1, 12), (1.35, 2.1, 2, 12), (-3.1, 4.1, 2, 12), (.35, 3.4, 0, 9), (-.2, 4.6, 0, 6), (.7, 3.6, 2, 9), (-.6, 2.7, 1, 5), (-1.6, 2.2, 2, 6)):
        for _ in range(m_): x, y = cx + R.gauss(0, .24), cy + R.gauss(0, .18); (inst(fl[k], (x, y, H(x, y) - .01), R.uniform(.7, 1.15), (R.uniform(-.05, .15), R.uniform(-.15, .15), R.uniform(-.5, .5))) if cliff_h([x], [y])[1][0] > .1 else None)
    for o in bpy.data.objects:                                                # taşın arkasında kalıp tepesinden görünen çiçek olmasın
        if o.instance_collection in fl and abs(o.location.x + .25) < .3 and o.location.y > 4.62: o.hide_render = True
    ox, oy = -1.30, 4.35; okti('idle', 1, 1.12, (ox, oy, H(ox, oy) - .01), yaw=opt('oyaw', 132.), pose=dict(RightArm=(-34, 62, 0), LeftArm=(-6, -26, 0), RightForeArm=(0, 6, 0), Head=(-6, 0, 0)))

def grab_col(fn, name): b = set(bpy.data.objects); fn(); return collection(name, [o for o in bpy.data.objects if o not in b])
main()
