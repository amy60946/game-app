# Açılış filmi 4. kare: şafakta kumsala vurmuş dev tarak kabuğu; içinde uyanan Okti el sallıyor, arkada sisi dağılan ada (film_4_misafir.jpg).
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from f_ortak import *
from ortak import _WG, _co

CAM = V((.15, -5.3, 1.02)); TGT = V((.12, 0., .98)); KAB = V((.02, .78, .42)); KYAW = math.radians(opt('kyaw', 9.)); KS = opt('ks', 1.55)

def kiyi(x): return .12 - .62 * x + .20 * np.sin(1.1 * x + .5) + .07 * np.sin(2.7 * x + 1.)

def kapak(ad, s, ust, NR=11, A=math.radians(74), nr=150, na=760):
    """Tarak kabuğunun bir kapağı: menteşe orijinde, −y yönüne yelpaze. Dış yüz derin kaburgalı, iç yüz sedef; ağız kalın ve dalgalı."""
    a = np.linspace(-A, A, na); an = a / A; ric = np.cos(an * NR * np.pi); R = s * (1. - .17 * np.abs(an) ** 2.6) * (1 + .030 * ric); dep = .30 * s
    kas = lambda t: dep * np.sin(np.pi * np.clip(t, 0, 1) ** .62) ** .85 * (1 - np.abs(an[None]) ** 2.2) ; tt = np.linspace(.02, 1, nr)[:, None]; th = .034 * s
    def yuz(t, dis): k = kas(t); rib = (.026 if dis else .017) * s * ss(.06, .7, t) * ric[None]; return -k + rib * (1 - .5 * np.abs(an[None]) ** 4) + (.012 * s * np.sin(t ** 1.3 * 46) * ss(.2, .9, t) * .35 if dis else 0) - (th * (.35 + .65 * np.sin(np.pi * np.clip(t, 0, 1) ** .8) ** .5) if dis else 0)
    n = 10; q = np.linspace(0, np.pi, n)[1:-1][:, None]; zi, zd = yuz(tt, 0), yuz(tt, 1); zo, h = (zi[-1] + zd[-1]) / 2, (zi[-1] - zd[-1]) / 2
    T = np.concatenate([np.repeat(tt, na, 1), 1 + (h[None] / R[None]) * np.sin(q), np.repeat(tt[::-1], na, 1)]); Z = np.concatenate([zi, zo[None] + h[None] * np.cos(q), zd[::-1]]); IC = np.concatenate([np.ones_like(zi), np.repeat(.5 + .5 * np.cos(q), na, 1), np.zeros_like(zd)])
    X = np.sin(a)[None] * R[None] * T; Y = -np.cos(a)[None] * R[None] * T; Z = -Z if ust else Z; o = grid(ad, X, Y, Z, None, {'t': T, 'an': np.repeat(an[None], len(T), 0), 'ic': IC, 'rib': np.repeat(ric[None] * .5 + .5, len(T), 0)}); return o

def kabuk_mat():
    m, g = new_mat('kabuk'); o = g.obj(); t = g.attr('t'); ic = g.attr('ic'); rib = g.attr('rib'); an = g.attr('an')
    # dış: mercan-krem bantlar, oluk koyu, yosun ve kireç lekesi
    tw = g.math('ADD', t, g.math('MULTIPLY', g.math('SUBTRACT', g.noise(o, 3., 4), .5), .05)); bant = g.math('SINE', g.math('MULTIPLY', g.math('POWER', tw, 1.35), 30.)); dis = g.ramp(tw, [(0., '#fff0e0'), (.3, '#ffcdb4'), (.62, '#f79f98'), (1., '#ffdcc4')])
    dis = g.mix(g.rng(bant, .1, 1., 0, .75), dis, '#fff6ec'); dis = g.mix(g.rng(rib, .42, .0, 0, .55), dis, '#c0647c'); n = g.noise(o, 5., 7, .66); dis = g.mix(g.math('MULTIPLY', g.rng(n, .56, .66), g.rng(t, .35, .8, .25, 1.)), dis, g.ramp(g.noise(o, 40., 3), [(.3, '#3f7f52'), (.7, '#8cc06a')])); dis = g.mix(g.rng(g.noise(o, 11., 5, .7), .66, .74, 0, .7), dis, '#fff6ea')
    # iç: sedef — açıya göre pembe / nane / leylak dalgalanır
    lw = g.n.new('ShaderNodeLayerWeight'); lw.inputs[0].default_value = .35; f = g.math('ADD', g.math('ADD', g.math('MULTIPLY', lw.outputs['Facing'], 1.6), g.math('MULTIPLY', t, 1.5)), g.math('MULTIPLY', g.noise(o, 1.7, 3), 1.1)); sd = g.ramp(g.math('FRACT', f), [(0., '#ffe9e4'), (.22, '#ffd2d8'), (.42, '#e6d4fb'), (.62, '#cdeaf6'), (.80, '#d8f6e4'), (1., '#ffe9e4')])
    sd = g.mix(g.rng(t, .55, 1.02, 0, .60), sd, '#ffae9c'); sd = g.mix(g.math('MULTIPLY', g.rng(bant, .3, 1.), g.rng(t, .55, .95, 0, .35)), sd, '#fff1e2'); sd = g.mix(g.rng(rib, .45, .0, 0, .30), sd, '#d58aa0'); sd = g.mix(g.rng(t, .30, .04, 0, .5), sd, '#fff8ee')
    k = g.rng(ic, .25, .75); h = g.math('ADD', g.math('MULTIPLY', g.noise(o, 26., 6, .7), .5), g.math('MULTIPLY', bant, .25)); nr = g.bump(g.math('MULTIPLY', h, g.math('SUBTRACT', 1., k)), .55, .012)
    g.out(g.mix(k, dis, sd), g.math('SUBTRACT', .62, g.math('MULTIPLY', k, .40)), nr, coat=g.math('MULTIPLY_ADD', k, .55, .15)); g.b.inputs['Coat Roughness'].default_value = .14; g.b.inputs['Subsurface Weight'].default_value = .18; g.b.inputs['Subsurface Radius'].default_value = (1., .45, .35); g.b.inputs['Subsurface Scale'].default_value = .06
    tr = g.n.new('ShaderNodeBsdfTranslucent'); tr.inputs[0].default_value = C('#ffb49a'); mx = g.n.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .22; g.l.new(g.b.outputs[0], mx.inputs[1]); g.l.new(tr.outputs[0], mx.inputs[2]); g.l.new(mx.outputs[0], g.n['Material Output'].inputs['Surface']); return m

def istiridye():
    """Açık dev kabuk: alt kapak kuma gömülü, üst kapak arkaya yatık; menteşe topuzu ve kulakçıklar. Döner: (kök, iç yüz yüksekliği işlevi)."""
    m = kabuk_mat(); alt, ust = kapak('kabuk_alt', KS, 0), kapak('kabuk_ust', KS * 1.08, 1); L = [alt, ust]
    for o in L: o.data.materials.clear(); o.data.materials.append(m)
    ust.rotation_euler = (math.radians(-opt('aci', 116.)), 0, 0); mt, g = new_mat('mentese'); t = g.noise(g.obj(), 6., 5); g.out(g.ramp(t, [(.3, '#d98c84'), (.7, '#ffe2cc')]), .45, g.bump(g.noise(g.obj(), 22., 5), .5, .01), coat=.3); s = KS
    L.append(B.tube('mts', [(-.44 * s, .015, .01, .035 * s), (-.25 * s, .02, .02, .062 * s), (0, .03, .03, .080 * s), (.25 * s, .02, .02, .062 * s), (.44 * s, .015, .01, .035 * s)], mt, n=90, na=36))
    mk, g = new_mat('midye'); t = g.xyz(g.obj())[2]; g.out(g.mix(g.rng(g.noise(g.obj(), 14., 4), .4, .6), '#f2e6da', '#cfb8b4'), .7, g.bump(g.wave(g.obj(), 16., 2., 2., 'X'), .6, .01)); Rm = random.Random(8)
    def yuzey(o, i): v = o.data.vertices[i]; return o.matrix_basis @ v.co
    na = 760; n0 = 150 + 8
    for o, yer in ((alt, ((.12, 6), (.17, 2), (.84, 5), (.90, 9), (.79, 3), (.45, 4))), (ust, ((.18, 3), (.24, 6), (.80, 4)))):
        for u, dr in yer:
            for _ in range(3):
                i = (150 + 3 + Rm.randrange(3) + (dr if o is alt else 0)) * na + int((u + Rm.uniform(-.014, .014)) * na); w = Rm.uniform(.022, .046) * s / 1.5; b = B.lathe_mesh('midye', [(w, 0), (w * .82, w * .6), (w * .50, w * 1.05), (w * .40, w * 1.0), (w * .30, w * .75), (.001, w * .7)], 20, mk, lambda a, u_: 1 + .10 * np.sin(a * 6)); b.location = yuzey(o, i); b.rotation_euler = (Rm.uniform(.4, 1.5), Rm.uniform(-.5, .5), Rm.uniform(-.6, .6)); L.append(b)
    my, g = new_mat('kabuk_yosun'); g.out(g.ramp(g.noise(g.pos(), 30., 4), [(.3, '#2f7a48'), (.7, '#9ccf62')]), .85, g.bump(g.noise(g.pos(), 90., 3), .8, .01))
    for o, u, dr, k in ((alt, .235, 4, 1.), (alt, .735, 5, .8), (ust, .285, 2, .8), (ust, .70, 3, 1.), (alt, .56, 6, .6)):                 # ağızda yosun öbekleri
        for _ in range(64):
            q = abs(Rm.gauss(0, .5)); i = (150 + Rm.randrange(1, 9) if o is alt else 150 + Rm.randrange(0, 5)) * na + int((u + Rm.gauss(0, .016) * k) * na); b = B.ball('yosun', yuzey(o, i) + V((Rm.gauss(0, .006), Rm.gauss(0, .006), 0)), tuple(Rm.uniform(.009, .026) * k * f_ for f_ in (1.3, 1., .8)), my, rot=(Rm.uniform(0, 3), Rm.uniform(0, 3), 0), seg=12); L.append(b)
    r = group('istiridye', L); r.location = KAB; r.rotation_euler = (math.radians(opt('egim', 13.)), math.radians(2.), KYAW); r['s'] = s; return r

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=opt('poz', 0.), bounces=8); sc.cycles.transparent_max_bounces = 24; camera(CAM, TGT, 35, focus=opt('odak', 5.2), fstop=opt('fs', 3.2)); sc.camera.data.clip_end = 90000; R = random.Random(4); q = 1. if opt('ince', 1) else .5
    S1 = modul('s1_kumsal'); S1.shore = kiyi; S1.CAM = tuple(CAM)
    # ------------------------------------------------- arkada ada (bir kez kurulur, koyun karşısına örneklenir)
    if opt('ada', 1):
        ada_kur(dict(BUYUK, region_lighthouse=2.6), isik=0, yanik=False); bpy.data.objects.remove(bpy.data.objects['sea']); ac = bpy.data.collections.new('ada')
        for o in list(sc.collection.all_objects):
            if o.type in ('LIGHT',): bpy.data.objects.remove(o); continue
            if o is sc.camera: continue
            for c in list(o.users_collection): c.objects.unlink(o)
            ac.objects.link(o)
        inst(ac, (opt('ax', 128.), opt('ay', 430.), -.8), opt('as', 1.22), (0, 0, math.radians(opt('ar', 10.)))); log('ada')
    # ------------------------------------------------- kum: ıslak bant geniş, kabuğun çevresinde su çukuru ve kabarma
    D, U = np.meshgrid(np.geomspace(.8, 18., int(1500 * q)), np.linspace(-.78, .78, int(1900 * q)), indexing='ij'); X = (CAM.x + U * D).astype(np.float32); Y = (CAM.y + D).astype(np.float32); kx, ky = KAB.x + .75 * KS * math.sin(KYAW) * .9, KAB.y - .52 * KS
    def kum(X, Y):
        d = S1.sd(X, Y); Z = S1.sand_h(X, Y); r, rw = S1.ripples(X, Y, d * .62); rr = np.hypot((X - KAB.x - .12) / 1.02, (Y - ky) / .80) / (.80 * KS); Z = Z + .0105 * r * rw + .10 * np.exp(-((rr - 1.10) / .16) ** 2) * (.6 + .5 * fbm(X, Y, 1.3, 17, 3)) - .05 * np.exp(-((rr - 1.55) / .22) ** 2); return Z, d, r, rw
    Z, d, r, rw = kum(X, Y); km = S1.sand_mat(); g = G(km); g.l.new(g.rng(g.math('ADD', g.attr('sd'), g.math('MULTIPLY', g.math('SUBTRACT', g.noise(g.pos(), .9, 3), .5), .35)), -.62, -.30, 0., .95), g.b.inputs['Coat Weight']); g.b.inputs['Coat Roughness'].default_value = .045; g.b.inputs['Coat IOR'].default_value = 1.75      # ıslak kum aynası
    grid('kum', X, Y, Z, km, {'sd': np.where(d < 0, d * opt('islak', .27), d), 'rip': r * rw + (1 - rw) * .6, 'fp': np.zeros_like(X)}); hk = lambda x, y: float(kum(np.array([x]), np.array([y]))[0][0])
    D, U = np.meshgrid(np.geomspace(2.6, 1500., int(1300 * q)), np.linspace(-.8, .8, int(1500 * q)), indexing='ij'); X = (CAM.x + U * D).astype(np.float32); Y = (CAM.y + D).astype(np.float32); d = S1.sd(X, Y); h, cr, fo = S1.wave(X, Y, d); h = h * ss(400, 60, d) * opt('dalga', .75); rr = np.hypot((X - KAB.x - .1) / 1.02, (Y - ky) / .82) / (.80 * KS); fo = np.maximum(fo, .9 * np.exp(-((rr - 1.12) / .10) ** 2) * ss(-.02, .10, d)); grid('deniz', X, Y, h + np.where(d < -.12, -.3, .004) - .6 * ss(1.02, .94, rr), S1.sea_mat(), {'sd': d, 'crest': cr, 'foam': fo}); log('kumsal')
    # ------------------------------------------------- kabuk + Okti
    r_ = istiridye(); bpy.context.view_layer.update(); bvh = B.world_bvh([o for o in bpy.data.objects if o.name.startswith('kabuk_alt')]); ox, oy = KAB.x + opt('ox', .02), KAB.y + opt('oy', -.80); hit = bvh.ray_cast(V((ox, oy, 3.)), V((0, 0, -1)))[0]; oz = hit.z if hit else .2; log('bilgi: kabuk içi z', round(oz, 3))
    okti('idle', 1, opt('oh', 1.42), (ox, oy, oz + opt('oz', .09)), yaw=opt('oyaw', 4.), pose=dict(LeftUpLeg=(-80, 0, 13), RightUpLeg=(-80, 0, -13), LeftLeg=(30, 0, 0), RightLeg=(30, 0, 0), RightArm=(0, 94, 0), LeftArm=(0, -8, 0), Head=(-4, 0, 7))); log('Okti')   # oturmuş, bir kolu havada
    for o in bpy.data.objects:                          # otururken karın kumaştan taşmasın: tişört biraz bollaşır
        if o.type == 'MESH' and any(m and m.name.startswith('base_top') for m in o.data.materials): md = o.modifiers.new('bol', 'DISPLACE'); md.strength = opt('bol', .017) * max((V(o.bound_box[6]) - V(o.bound_box[0]))); md.mid_level = 0
    list(dudak())                                       # dudak kenarındaki ağ tırtığını örten pürüzsüz halka
    # ------------------------------------------------- yosun, midye, kabuk, deniz yıldızı
    def put(o, x, y, sink=0., rot=0., tilt=(0, 0)): o.location = (x, y, hk(x, y) + .006 - sink); o.rotation_euler = (tilt[0], tilt[1], rot); return o
    put(CS.scallop('sc1', .17, '#f29a8a', 1), -1.55, -1.15, .008, .5, (.1, 0)); put(CS.scallop('sc2', .11, '#f3dcc6', 2), -1.28, -1.38, .004, -.7); put(CS.scallop('sc3', .14, '#c9a2e8', 3), 1.72, -1.25, .006, .9, (.05, .1)); put(CS.scallop('sc4', .10, '#8fc6ee', 4), -.55, -1.75, .004, .2); put(CS.scallop('sc5', .12, '#ffd08a', 5), .72, -1.72, .005, 1.4)
    c = put(CS.conch('co1', .17, '#f6dcb6', 6), 1.78, -1.58, -.04, 0); c.rotation_euler = (math.radians(-80), 0, 2.); c = put(CS.conch('co2', .12, '#f4c9a4', 7), -2.05, -.75, -.03, 0); c.rotation_euler = (math.radians(-82), 0, .6)
    put(grab(lambda: K2.starfish('sf1', r=.19, seed=3)), -1.02, -1.62, -.008, .5); put(grab(lambda: K2.starfish('sf2', r=.13, seed=5)), 1.12, -1.62, -.008, 1.5)
    peb = ['#cfc6bb', '#e8e1d6', '#8f949c', '#d8b9a0', '#b9aaa0', '#7c8790']
    for i in range(80):
        x, y = R.uniform(-2.6, 2.4), R.uniform(-2.7, -.6); s_ = R.uniform(.009, .032) * (1.5 if R.random() < .15 else 1)
        if math.hypot((x - .15) / 1.35, (y - ky) / 1.05) > 1: put(CS.pebble('pb%d' % i, s_, R.choice(peb), i), x, y, s_ * .15, R.uniform(0, 6))
    ym = B.leaf_mat('deniz_yosunu', ('#1f5a3c', '#4c9a4a', '#a6cf5c'), .35, .25)                                # ıslak deniz yosunu şeritleri
    for i, (x, y, rot, n) in enumerate(((-1.18, -.55, 200, 9), (1.30, -1.05, -20, 7), (-1.72, -.35, 170, 6), (.35, -1.35, -80, 5))):
        for j in range(n):
            a = math.radians(rot + R.uniform(-48, 48)); L_ = R.uniform(.30, .62); V_, F_, T = [], [], []; m_ = 26; w0 = R.uniform(.022, .042); fz = R.uniform(0, 6)
            for k in range(m_ + 1):
                t = k / m_; b = a + .7 * math.sin(t * 3 + fz); px, py = x + math.cos(b) * L_ * t, y + math.sin(b) * L_ * t; w = w0 * math.sin(math.pi * min(1, .1 + .9 * t)) ** .6 * (1 + .25 * math.sin(k * 1.7)); z = hk(px, py) + .012 + .035 * abs(math.sin(t * 7 + fz)) * (1 - t); nx, ny = -math.sin(b), math.cos(b); V_ += [(px - nx * w, py - ny * w, z + .006), (px, py, z), (px + nx * w, py + ny * w, z + .006)]; T += [t] * 3
            for k in range(m_): e = k * 3; F_ += [(e, e + 1, e + 4, e + 3), (e + 1, e + 2, e + 5, e + 4)]
            B.raw_mesh('dy%d_%d' % (i, j), V_, F_, ym, {'t': T})
    root = B.baby_crab(); cx, cy = opt('cx', 1.86), opt('cy', -.62); root.location = (cx, cy, hk(cx, cy) - .002); root.scale = (1.05,) * 3; root.rotation_euler = (math.radians(-5), 0, math.radians(-62)); log('süs')
    # ------------------------------------------------- solda uzak burun: kayalar + iki palmiye
    rk = rock_soft('burun', ('#b78fa4', '#d9b0b4', '#f3d2c6'), moss=('#94b486', '#c6d8a2'), bump=.35)
    for i, (x, y, w) in enumerate(((-11.8, 31, 1.7), (-9.7, 32.5, 1.0), (-14.6, 34, 2.7), (-8.3, 31.5, .55), (-13.0, 30.2, .8))): o = K.boulder('br%d' % i, (w, w * .8, w * .85), 20 + i, cuts=9, mat=rk, bevel=.34, top_flat=.2); o.location = (x, y, w * .2); md = o.modifiers.new('s', 'SUBSURF'); md.levels = 0; md.render_levels = 2
    CS.toy_palm('pb1', (-11.8, 31.4, 1.5), 4.6, 31, 20, lean=.28, nfr=10); CS.toy_palm('pb2', (-14.6, 33.6, 2.6), 5.0, 32, 160, lean=.2, nfr=10)
    # ------------------------------------------------- ön plan yaprağı
    on_yaprak('onp', frame_at(-.05, 1.16, 1.55), .62, 41); on_yaprak('onp2', frame_at(1.08, 1.17, 1.8), .62, 47)
    # ------------------------------------------------- şafak ışığı
    gaz, gy = opt('gaz', -30.), opt('gy', 13.); sun(gy, gaz, opt('gunes', 4.2), 1.6, '#ffc08a'); f_, _ = sun(38, 205, opt('dolgu2', 1.5), 30, '#ffd9d2'); f_.data.cycles.cast_shadow = False; f_.visible_glossy = False; light('AREA', (-2.2, -4.2, 3.0), opt('yuz', 120.), '#ffe6d6', 2.2, target=(KAB.x, KAB.y - .6, .9))
    gd = V((math.sin(math.radians(gaz + 8)), math.cos(math.radians(gaz + 8)), .10)); sky([(0., '#ffe3b8'), (.04, '#ffd0b4'), (.11, '#ffb9bd'), (.24, '#d9b4dc'), (.48, '#86bfe2'), (1., '#4fa6d8')], 1., amb='#d9c4e6', amb_strength=opt('dolgu', .80), sun_dir=gd, glow='#fff0c0', glow_amt=.9, glow_pow=18, wisps=.5, wisp_col='#fff0e4')
    for n, u, v, w_, dd, hk_, fp in (('a3', .14, .575, .50, 900, .62, 0), ('a1', .56, .570, .40, 900, .64, 1), ('a3', 1.0, .59, .40, 900, .58, 0), ('g3', .20, .512, .44, 330, .58, 1), ('g1', .745, .490, .34, 330, .62, 0), ('g5', .985, .496, .36, 320, .62, 1)): plate('sm%s%d' % (n, int(u * 100)), bulut(n), u, v, dd, w_, 1.02, tint='#fff0ee', haze=('#ffe0d4', hk_), flip=bool(fp), soft=.6)
    for n, u, v, w_, hk_, fp in (('a1', .20, .90, .30, .34, 0), ('a2', .86, .86, .34, .34, 1)): plate('gk%s%d' % (n, int(u * 100)), bulut(n), u, v, 20000, w_, 1.05, tint='#ffeef0', haze=('#ffd8d4', hk_), flip=bool(fp), soft=.2)
    volume_box((0, 200, 12), (900, 420, 30), opt('pus', .0022), '#ffe0d8', .5, falloff=(4, 26))
    for i, (u0, u1, w0, w1, g_) in enumerate(((-.02, .20, .05, .20, .11), (.08, .40, .05, .17, .10), (.20, .62, .05, .16, .08))): shaft(u0, 1.06, u1, .20, 7.5 + i * .6, w0, w1, g_ * opt('huz', 3.4), '#ffe2b8', 5 + i)
    render()
main()
