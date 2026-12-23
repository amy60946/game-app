# Açılış filmi 3. kare: adaya sis çöktü — fener ve pencereler sönük, sisten çatılar ve ağaç uçları çıkıyor; ön planda üzgün Pus,
# uzakta yelkenliyle giden bir dost. Sisin üst kenarında ince ılık şafak ışığı: umut (film_3_sis.jpg).
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from f_ortak import *
from ortak import _WG, _co

CAM = V([float(q) for q in opt('kam', '104,-70,30').split(',')]); TGT = V([float(q) for q in opt('bak', '16,14,14').split(',')])

def uzgun_pus(p, h, yaw, tilt=(0, 0)):
    """res_pus'un üzgün hâli: ağız ters döner (modelin kendi ağzı), kaşlar içe kalkar, göz parıltısı + tek damla; gökkuşağı solgun."""
    r = model('res_pus', p, h=h, yaw=yaw, tilt=tilt, rough=.85, sat=.55)
    for o in r.children:
        o.data = o.data.copy(); a = _co(o.data).copy(); x, y, z = a.T; on = (y < -.15) & (np.abs(x) < .34) & (z > .18) & (z < .72); ag = on & (np.abs(x) < .145) & (z > .34) & (z < .49); goz = on & (np.abs(np.abs(x) - .225) < .09) & (z > .42) & (z < .63); fit = on & ~ag & ~goz
        T = lambda x, z: np.stack([np.ones_like(x), x, z, x * x, z * z, x * z, x ** 4, z ** 3], -1); w = np.linalg.lstsq(T(x[fit], z[fit]), y[fit], rcond=None)[0]; a[ag, 1] = np.maximum(y[ag], T(x[ag], z[ag]) @ w); o.data.vertices.foreach_set('co', a.astype(np.float32).ravel()); o.data.update()   # modelin gülen ağzı düzleşir
        for k_, m in enumerate(o.data.materials):
            m = m.copy(); o.data.materials[k_] = m; g = G(m); q = xyz(g); eski = g.b.inputs['Base Color'].links[0].from_socket
            ic = g.math('MULTIPLY', g.math('MULTIPLY', g.rng(g.math('ABSOLUTE', q[0]), .15, .13), g.rng(g.math('ABSOLUTE', g.math('SUBTRACT', q[2], .415)), .075, .055)), g.math('LESS_THAN', q[1], -.2)); g.l.new(g.mix(ic, eski, '#e2e6ef'), g.b.inputs['Base Color'])
    s = h / 1.3; mk, g = new_mat('kas'); g.out('#2a2836', .5); mp, g = new_mat('isilti'); g.out('#ffffff', .2); g.b.inputs['Emission Color'].default_value = (1, 1, 1, 1); g.b.inputs['Emission Strength'].default_value = .9; md, g = new_mat('damla'); g.out('#8fd0ff', .06); g.b.inputs['Transmission Weight'].default_value = .55; g.b.inputs['Emission Color'].default_value = C('#9fd8ff'); g.b.inputs['Emission Strength'].default_value = .25
    L = [B.tube('agiz', [(-.085, -.318, .372, .012), (-.055, -.330, .404, .016), (0, -.338, .420, .017), (.055, -.330, .404, .016), (.085, -.318, .372, .012)], mk, n=40, na=14)]
    for t in (-1, 1): L.append(B.tube('kas', [(t * .30, -.292, .645, .010), (t * .235, -.312, .675, .017), (t * .16, -.318, .715, .011)], mk, n=24, na=12)); L.append(B.ball('par', (t * .225 - .022, -.328, .555), (.016, .008, .019), mp, seg=16))
    L.append(B.lathe_mesh('dam', [(.0005, -.052), (.022, -.044), (.034, -.018), (.030, .012), (.012, .046), (.0005, .070)], 24, md)); L[-1].location = (-.262, -.335, .415); L[-1].scale = (1, .6, 1)
    for o in L: o.parent = r
    return r

def topla(ad, f):
    """f'nin kurduğu bütün nesneleri (iç içe gruplar dahil) örneklenecek koleksiyona alır."""
    b = set(bpy.data.objects); f(); return collection(ad, [o for o in bpy.data.objects if o not in b])

def sondur():
    """Adadaki kamp ateşinin alevini kaldırır (sakinler gitti)."""
    for o in list(bpy.data.objects):
        if o.type == 'LIGHT' and (o.location - V((54, 2, 8))).length < 14: bpy.data.objects.remove(o); continue
        if o.type == 'MESH' and any(m and any(n.type == 'EMISSION' or (n.type == 'BSDF_PRINCIPLED' and n.inputs['Emission Strength'].default_value > .6 and max(n.inputs['Emission Color'].default_value[:3]) > .3) for n in (m.node_tree.nodes if m.use_nodes else ())) for m in o.data.materials):
            c = np.array([o.matrix_world @ V(b) for b in o.bound_box]).mean(0)
            if math.hypot(c[0] - 54, c[1] - 2) < 6: log('ateş söndü', o.name); bpy.data.objects.remove(o)

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=opt('poz', -.08), bounces=6); sc.cycles.transparent_max_bounces = 28; camera(CAM, TGT, opt('lens', 28.), focus=opt('odak', 11.), fstop=opt('fs', 2.2)); sc.camera.data.clip_end = 90000; R = random.Random(9)
    fw = (TGT - CAM).normalized(); FH = V((fw.x, fw.y, 0)).normalized(); RT = V((FH.y, -FH.x, 0))
    L, P, lamba = ada_kur(dict(BUYUK, region_lighthouse=2.6), isik=0, yanik=False, sil=((3, 17, -46, -33), (32, 49, -43, -28), (16, 33, -87, -71), (8, 30, -34, -14))); H = lambda x, y: float(L.height(x, y)); log('ada')
    sondur()
    ek = frame_ground(.475, .405, 8.); log('ek ev', ek); ev2 = yapi('b_home', (ek.x, ek.y, H(ek.x, ek.y) - .1), 14.5, 62, 0, cati=.0)
    evler = [yapi('b_home', (-38.5, -33.5, H(-38.5, -33.5) - .1), 14.5, 24, 0, cati=.0), yapi('b_home', (40.5, -36, H(40.5, -36) - .1), 14, 60, 0, cati=.60), yapi('b_hut', (16.5, -36.5, H(16.5, -36.5) - .1), 11.5, 30, 0)]
    # ------------------------------------------------- sis: hacim + kabarık kümeler
    zs = opt('zs', 12.); sc.cycles.volume_bounces = 3
    so = volume_box((0, 0, 10), (420, 420, 24), opt('sis', .16), '#eef0ff', .45, noise=(.030, .24, .60), falloff=(zs - 6, zs + 6)); nt = so.data.materials[0].node_tree; pv = next(n for n in nt.nodes if n.type == 'VOLUME_SCATTER'); em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = C('#c9d2ff'); g = _WG(nt); nt.links.new(g.math('MULTIPLY', pv.inputs['Density'].links[0].from_socket, opt('sisim', .085)), em.inputs[1]); ad = nt.nodes.new('ShaderNodeAddShader'); nt.links.new(pv.outputs[0], ad.inputs[0]); nt.links.new(em.outputs[0], ad.inputs[1]); nt.links.new(ad.outputs[0], next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL').inputs['Volume'])
    volume_box((0, 0, 30), (420, 420, 60), opt('pus', .0014), '#dcd8f4', .3)
    for i, (n, u, v, dd, w_, s_, hk, fp) in enumerate((('g3', .60, .435, 104., .34, .93, .42, 0), ('g1', .93, .400, 74., .34, .95, .30, 1), ('g5', .74, .330, 62., .36, .96, .26, 0), ('g2', .98, .230, 48., .40, .97, .20, 0), ('g3', .66, .200, 44., .44, .97, .16, 1), ('g1', .85, .080, 34., .50, .97, .12, 0), ('g5', .02, .46, 90., .30, .93, .40, 1))):
        plate('ks%d' % i, bulut(n), u, v, dd, w_, s_, tint='#e9e6f8', haze=('#e4dff4', hk), flip=bool(fp), soft=.55)
    yb = math.degrees(math.atan2(-FH.x, FH.y))
    # ------------------------------------------------- Mavi uçup gidiyor
    mv = model('res_mavi', frame_at(opt('mu', .60), opt('mv', .80), 62.), h=4.4, yaw=yb + 150, tilt=(10, -14), rough=.6); kanat_ac(mv, 80)
    # ------------------------------------------------- ön plan: çimenli kaya burnu, üstünde Pus
    c = frame_at(.215, .235, opt('od', 10.)); aci = math.atan2(FH.y, FH.x) - math.pi / 2; ca, sa = math.cos(aci), math.sin(aci)
    def burun(X, Y):
        X = np.asarray(X, float); Y = np.asarray(Y, float); rr = np.sqrt((X / 4.0) ** 2 + (Y / 2.6) ** 2) + .16 * fbm(X, Y, .55, 5, 4); top = .30 * fbm(X, Y, .30, 7, 3) + .08 * fbm(X, Y, 1.4, 8, 3) - .07 * X; f = ss(.86, 1.08, rr)
        return top - f * 1.0 - np.clip(rr - 1.0, 0, None) * 7.0 + f * .60 * fbm(X, Y, 1.1, 9, 4), rr
    dun = lambda x, y, z=0.: V((c.x + x * ca - y * sa, c.y + x * sa + y * ca, c.z + z)); bz = lambda x, y: float(burun([x], [y])[0][0])
    X, Y = np.meshgrid(np.linspace(-7, 6, 760), np.linspace(-5, 5, 600), indexing='ij'); Z, rr = burun(X, Y); hm, g = new_mat('burun'); o_ = g.pos(); nz = g.xyz(g.n.new('ShaderNodeNewGeometry').outputs['Normal'])[2]; n1 = g.noise(o_, 1.4, 6, .62); n2 = g.noise(o_, 7., 6, .68); st = g.noise(g.mapping(o_, (.5, .5, 3.2)), 1.2, 4, .6)
    kaya = g.ramp(g.math('ADD', g.math('MULTIPLY', st, .6), g.math('MULTIPLY', n2, .4)), [(.32, '#6b6a80'), (.5, '#a09eb2'), (.68, '#d2d0dc')]); cim = g.ramp(n2, [(.3, '#3f6a50'), (.7, '#7aa274')]); g.out(g.mix(g.rng(g.math('ADD', nz, g.math('MULTIPLY', g.math('SUBTRACT', n1, .5), .7)), .58, .78), kaya, cim), .9, g.bump(g.math('ADD', g.math('MULTIPLY', n2, .5), g.math('MULTIPLY', st, .7)), .8, .08))
    grid('burun', c.x + X * ca - Y * sa, c.y + X * sa + Y * ca, c.z + Z, hm)
    Rn = np.random.default_rng(3); n = int(opt('cim', 60000)); x = Rn.uniform(-5, 4.4, n); y = Rn.uniform(-3, 3, n); z, r_ = burun(x, y); k = (r_ < .84 + .05 * Rn.random(n)); x, y, z = x[k], y[k], z[k]; bk = .55 + .8 * np.clip(fbm(x, y, .8, 12, 3) + .35, 0, 1); K.fast_blades('burun_cim', np.stack([c.x + x * ca - y * sa, c.y + x * sa + y * ca, c.z + z - .02, bk], -1), K.grass_blade_mat('sis_cim', '#3f7a55', '#86b87c', '#d6e8b8', .5), h=(.16, .38), w=(.010, .020), bend=.8)
    ms, g = new_mat('sap'); g.out('#4f7f5a', .6); ml = B.leaf_mat('syap', ('#3f6e50', '#6f9c72', '#a8c4a0'), .3); mb, g = new_mat('can'); g.out(g.mix(g.attr('t'), '#7f7fd0', '#b7aeec'), .5); fl = [topla('can%d' % i, lambda: B.bell_stem('can%d' % i, 20 + i, .62, (ms, mb, ml))) for i in range(3)] + [topla('pap%d' % i, lambda: B.daisy('pap%d' % i, 30 + i, .36, ('#ffffff', '#e4e0f6'), '#f0c060', 13, .10, (ms, ml), stem=.007, leaf=1.2, face=.35, up=.5)) for i in range(2)]
    for i in range(110):
        a, b = R.uniform(-3.8, 3.6), R.uniform(-2.3, 1.9)
        if burun([a], [b])[1][0] < .86 and not (abs(a - .1) < 1.7 and -1.9 < b < .9): inst(fl[i % 5], dun(a, b, bz(a, b) - .03), R.uniform(.8, 1.35), (R.uniform(-.1, .2), R.uniform(-.2, .2), R.uniform(0, 6.3)))
    er = B.leaf_mat('eg', ('#2f5a48', '#5d9070', '#a6c8a0'), .4)
    for i, (a, b, k) in enumerate(((-3.0, .2, 1.3), (2.9, .5, 1.0), (-1.9, 1.7, 1.1))): e = B.fern('eg%d' % i, 50 + i, er); e = e if not isinstance(e, (list, tuple)) else group('eg%d' % i, e); e.location = dun(a, b, bz(a, b) - .03); e.scale = (k,) * 3
    rk = rock_soft('btas', ('#55547a', '#8886ac', '#c0bedb'), moss=('#4c7458', '#86aa7c'), bump=.8)
    for i, (a, b, q) in enumerate(((2.3, -.9, .42), (-2.7, -1.2, .55), (2.75, -.35, .26), (-3.4, -.6, .34))): o = K.boulder('bt%d' % i, (q, q * .85, q * .7), 80 + i, cuts=9, mat=rk, bevel=.25); o.location = dun(a, b, bz(a, b) + q * .2); md = o.modifiers.new('s', 'SUBSURF'); md.levels = 0; md.render_levels = 2
    px, py = opt('px', .1), -.3; ph = opt('ph', 2.1); uzgun_pus(dun(px, py, bz(px, py) + opt('pz', .28)), ph, yb + opt('pyaw', 20.), (4, -3)); log('ön plan')
    # ------------------------------------------------- ışık: kuzeydoğudan alçak şafak; serin leylak dolgu
    sun(opt('gy', 11.), opt('gaz', 28.), opt('gunes', 5.), 2.5, '#ffc79a'); f_, _ = sun(48, math.degrees(math.atan2(-fw.x - RT.x * .5, -fw.y - RT.y * .5)), opt('dolgu2', .9), 40, '#cfd4ff'); f_.data.cycles.cast_shadow = False; f_.visible_glossy = False
    light('AREA', dun(-2.5, -6.5, 4.5), opt('yuz', 320.), '#e8e6ff', 4., target=dun(px, py, 1.4))
    gd = V((math.sin(math.radians(20)), math.cos(math.radians(20)), .12)); sky([(0., '#ffe0c4'), (.035, '#fbd9cc'), (.09, '#e3d2e6'), (.22, '#b9bfe4'), (.5, '#97a9dc'), (1., '#7f97d2')], 1., amb='#b9bfe8', amb_strength=opt('dolgu', .85), sun_dir=gd, glow='#ffe6c0', glow_amt=.55, glow_pow=14, wisps=.45, wisp_col='#fff0e4')
    for n, u, v, w_, hk, fp in (('a3', .10, .715, .44, .55, 0), ('a1', .40, .705, .34, .62, 1), ('a3', .66, .71, .40, .58, 1), ('a2', .93, .70, .34, .62, 0)): plate('gk%s%d' % (n, int(u * 100)), bulut(n), u, v, 9000, w_, 1.02, tint='#efe6f4', haze=('#f0dfe6', hk), flip=bool(fp), soft=.3)
    render()
main()
