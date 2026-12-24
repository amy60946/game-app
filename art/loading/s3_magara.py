# 3. yükleme görseli: kristal mağarası — ön planda ışıyan mantarlar, tek ay ışığı huzmesi, kristale uzanan Seki, durgun su (load_okti.jpg).
import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ortak import *
import bitki as B

CAM = (0.0, -4.5, 0.78)
def bank(x): return -0.55 + 0.28 * np.sin(1.1 * x + 0.6) + 0.12 * np.sin(2.9 * x) - 0.62 * ss(1.15, 2.6, np.abs(x - 0.1))      # su bu y'nin önünde
def floor_h(x, y):
    x = np.asarray(x, np.float32); y = np.asarray(y, np.float32)
    d = y - bank(x); r = 1 - np.abs(fbm(x, y, 1.3, 3, 4)) * 2; h = -0.35 + 0.62 * ss(-0.35, 0.35, d) + 0.16 * ss(0.6, 3.0, d) + 0.5 * ss(2.4, 6, d) + 0.10 * r * ss(-.3, .4, d) + .05 * fbm(x, y, 3.4, 4, 4)
    st = 0.16; k = h / st; f = k - np.floor(k); h = 0.55 * h + 0.45 * st * (np.floor(k) + ss(.35, .75, f)); h = h + 0.95 * ss(1.7, 3.6, np.abs(x - .1)) * ss(-3.4, -.6, y + .35 * np.abs(x)) ; return h.astype(np.float32)

def wet_rock(name, base=('#0b1020', '#1b2947', '#42587f'), wet=.75):
    m, g = new_mat(name); o = g.pos(); n1 = g.noise(o, 1.4, 6, .6); n2 = g.noise(o, 9.0, 6, .65); v = g.vor(g.mapping(o, (1, 1, 1.5)), 2.1, 'DISTANCE_TO_EDGE'); v2 = g.vor(o, 6.5, 'DISTANCE_TO_EDGE')
    col = g.ramp(g.math('ADD', g.math('MULTIPLY', n1, .6), g.math('MULTIPLY', n2, .4)), [(.3, base[0]), (.52, base[1]), (.74, base[2])]); col = g.mix(g.rng(v, .0, .05, .28, 0), col, '#04060d')
    sp = g.xyz(g.vor(o, 90., 'F1', 'Color')); col = g.mix(g.math('MULTIPLY', g.rng(sp['X'], .990, .996), .6), col, '#8fd8ff')     # mineral pırıltısı
    wt = g.rng(g.noise(g.mapping(o, (1, 1, .35)), 1.8, 4), .38, .62)
    h = g.math('ADD', g.math('ADD', g.math('MULTIPLY', g.rng(v, 0, .12), .3), g.math('MULTIPLY', g.rng(v2, 0, .1), .08)), g.math('MULTIPLY', n2, .8)); g.out(col, g.math('SUBTRACT', .62, g.math('MULTIPLY', wt, .5 * wet)), g.bump(h, .75, .05)); g._in(g.b.inputs['Coat Weight'], g.math('MULTIPLY', wt, wet)); g.b.inputs['Coat Roughness'].default_value = .08; return m

def wall(mat, q):
    """Mağara kovuğu: derinlik (y) boyunca halka; büyük oyuklar, sütunumsu dikey sırtlar, tabaka basamakları."""
    ny, na = (900, 1500) if q else (380, 600); yy = np.linspace(-5.5, 15, ny); a = np.linspace(-np.pi / 2, 3 * np.pi / 2, na, endpoint=False); A, Y = np.meshgrid(a, yy); ca, sa = np.cos(A), np.sin(A)
    Rw = 3.9 + 1.7 * ss(-1, 4, Y) - .6 * ss(6, 10, Y); Rw = Rw * np.sqrt(np.clip(1 - np.clip((Y - 9) / 6, 0, 1) ** 2, 0.0004, 1)); Rh = 4.3 + 1.3 * ss(0, 4, Y); Rh = Rh * np.sqrt(np.clip(1 - np.clip((Y - 9) / 6, 0, 1) ** 2, .0004, 1))
    x, z = ca * Rw, sa * Rh; n = .95 * fbm(x + 3 * z, Y + 1.7 * z, .34, 51, 3) + .55 * (1 - 2 * np.abs(fbm(x * 1.2 + Y * 1.1, z * .35 + Y * .4, .8, 52, 4))) + .16 * (1 - 2 * np.abs(fbm(x * 2 + Y * 2, z * 1.3, 1.6, 53, 4))) + .04 * fbm(x * 3 + Y * 3, z * 3, 3.2, 54, 3)
    f = 1 - .23 * n; P = np.stack([x * f, Y + .25 * fbm(x, z, .8, 55, 3), 0.4 + z * f], -1); return B.surf('duvar', P, None, mat)

def spike(name, x, y, z, L, r, mat, down=True, seed=0):
    """Sarkıt / dikit: boğumlu, akmış yüzeyli koni."""
    n, na = 160, 64; t = np.linspace(0, 1, n); a = np.linspace(0, 2 * np.pi, na, endpoint=False); A, T_ = np.meshgrid(a, t); rr = r * ((1 - T_) ** 1.25 * .92 + .05) * (1 + .5 * np.exp(-T_ / .07)) * (1 + .13 * np.sin(T_ * L * 9 + seed + .8 * np.sin(A * 2)) * (1 - T_) + .16 * fbm(np.cos(A) * 1.6 + seed, np.sin(A) * 1.6 + T_ * L * .8, 1., seed, 3))
    s = -1 if down else 1; bx = .12 * r * np.sin(T_ * 3 + seed); return B.surf(name, np.stack([x + np.cos(A) * rr + bx, y + np.sin(A) * rr, z + s * T_ * L], -1), None, mat)

def crystal_mat(name, c0, c1, c2, glow=1.6):
    m, g = new_mat(name); t = g.attr('t'); o = g.obj(); n = g.noise(g.mapping(o, (3, 3, 1.2)), 3., 4, .6); vn = g.rng(g.vor(g.mapping(o, (2, 2, .8)), 3.5, 'DISTANCE_TO_EDGE'), .05, .0)
    col = g.ramp(g.math('ADD', t, g.math('MULTIPLY', g.math('SUBTRACT', n, .5), .5)), [(0., c0), (.5, c1), (1., c2)]); g.out(col, .06, coat=1.0); b = g.b; b.inputs['Coat Roughness'].default_value = .03; b.inputs['Transmission Weight'].default_value = .55; b.inputs['IOR'].default_value = 1.5
    lw = g.n.new('ShaderNodeLayerWeight'); lw.inputs[0].default_value = .35; e = g.math('ADD', g.math('MULTIPLY_ADD', g.math('POWER', t, 1.6), .75, .12), g.math('ADD', g.math('MULTIPLY', lw.outputs['Facing'], .55), g.math('MULTIPLY', vn, .14))); g._in(b.inputs['Emission Color'], g.mix(g.math('MULTIPLY', vn, .3), col, c2)); g._in(b.inputs['Emission Strength'], g.math('MULTIPLY', e, glow)); return m

def crystal(name, L, r, mat, seed=0, sides=6):
    """Altıgen kristal: hafif çarpık kesit, sivri asimetrik uç, pahlı kenar."""
    R = random.Random(seed); ang = [k / sides * math.tau + R.uniform(-.13, .13) for k in range(sides)]; rad = [r * R.uniform(.82, 1.12) for _ in ang]; V_, T = [], []
    for z, k, t in ((-.12 * L, .72, 0), (.35 * L, .97, .4), (.76 * L, 1.0, .78)):
        for a, q in zip(ang, rad): V_.append((math.cos(a) * q * k, math.sin(a) * q * k, z + (R.uniform(-.05, .05) * L if t > .7 else 0))); T.append(t)
    V_.append((R.uniform(-.25, .25) * r, R.uniform(-.25, .25) * r, L)); T.append(1); F = [(i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k) for i in range(2) for k in range(sides)] + [(2 * sides + k, 2 * sides + (k + 1) % sides, 3 * sides) for k in range(sides)]
    o = B.raw_mesh(name, V_, F, mat, {'t': T}, smooth=False); md = o.modifiers.new('b', 'BEVEL'); md.width = r * .07; md.segments = 2; md.limit_method = 'ANGLE'; return o

def cluster(name, loc, n, L, r, mats, seed, spread=.5, dirv=None):
    R = random.Random(seed); objs = []
    for i in range(n):
        k = 1. if i == 0 else R.uniform(.28, .72); o = crystal('%s%d' % (name, i), L * k, r * (.55 + .5 * k), R.choice(mats), seed * 31 + i); a = i * 2.4 + R.uniform(-.4, .4); th = 0.06 if i == 0 else R.uniform(.25, .95) * (1.15 - .4 * k); d = V((math.cos(a) * math.sin(th), math.sin(a) * math.sin(th), math.cos(th)))
        if dirv: d = (d + V(dirv)).normalized()
        o.rotation_euler = (d.to_track_quat('Z', 'Y') @ Q((0, 0, 1), R.uniform(0, 6))).to_euler(); o.location = V((math.cos(a), math.sin(a), 0)) * (0 if i == 0 else spread * r * R.uniform(1.2, 2.6)); objs.append(o)
    g = group(name, objs); g.location = loc; return g

def glow_shroom(name, seed, h, r, hue=0):
    """Işıyan mantar: çan şapka (kenara doğru parlayan, benekli), altta ışıyan lameller, saydamsı eğri sap."""
    R = random.Random(seed); c = [('#0a3f8f', '#12a6e6', '#a8fbff'), ('#1a2f9a', '#3f7cf5', '#c2e6ff'), ('#0a5a7a', '#19d2c8', '#c6fff0')][hue]; m, g = new_mat(name + '_c'); t = g.attr('t'); sp = g.rng(g.vor(g.obj(), 5.2 / max(r, .02) * .42, 'F1'), .24, .12)
    col = g.ramp(t, [(0., c[1]), (.5, c[0]), (.86, c[1]), (1., c[2])]); col = g.mix(sp, col, c[2]); g.out(col, .22, coat=.7); b = g.b; b.inputs['Subsurface Weight'].default_value = .35; b.inputs['Subsurface Scale'].default_value = .05; b.inputs['Subsurface Radius'].default_value = (.2, .7, 1.); g._in(b.inputs['Emission Color'], col); g._in(b.inputs['Emission Strength'], g.math('ADD', g.math('MULTIPLY', g.math('POWER', t, 3.), 1.5), g.math('MULTIPLY_ADD', sp, 1.6, .28)))
    m2, g = new_mat(name + '_l'); g.out(c[2], .5); g._in(g.b.inputs['Emission Color'], c[2]); g.b.inputs['Emission Strength'].default_value = 1.9; m3, g = new_mat(name + '_s'); t = g.attr('t'); col = g.ramp(t, [(0, '#16305a'), (.6, '#4c9ccf'), (1, c[2])]); g.out(col, .3, coat=.4); g._in(g.b.inputs['Emission Color'], col); g._in(g.b.inputs['Emission Strength'], g.math('MULTIPLY', g.math('POWER', t, 2.), .7)); g.b.inputs['Subsurface Weight'].default_value = .4; g.b.inputs['Subsurface Scale'].default_value = .03
    lx, ly = R.uniform(-.35, .35) * h, R.uniform(-.2, .2) * h; pr = [(r * math.sin(min(q, 1.65)) ** .85 * (1 + .05 * q), r * .95 * math.cos(q)) for q in np.linspace(.02, 1.78, 30)]; objs = [B.lathe_mesh(name + '_a', pr, 72, m, lambda a, i: 1 + .05 * np.sin(a * 4 + seed) * i ** 2 + .02 * np.sin(a * 11) * i ** 3)]
    e = pr[-1]; ln = [(e[0], e[1])] + [(e[0] * (1 - .84 * q), e[1] + .3 * r * math.sin(q * 1.57)) for q in np.linspace(.03, 1, 14)]; objs.append(B.lathe_mesh(name + '_b', ln, 220, m2, lambda a, i: 1 + .025 * np.sign(np.sin(a * 44)) * (i > .05)))
    hd = group(name + '_bas', objs); hd.location = (lx, ly, h); hd.rotation_euler = (-ly / h * .8 + R.uniform(-.1, .1), lx / h * .8, 0)
    n = 40; tt = np.linspace(0, 1, n); a = np.linspace(0, 2 * np.pi, 32, endpoint=False); cx = np.stack([lx * tt ** 2, ly * tt ** 2, h * 1.02 * tt - .02], -1); rr = r * (.17 + .14 * (1 - tt) ** 3 + .05 * tt ** 4); P = cx[:, None] + np.stack([np.cos(a), np.sin(a), 0 * a], -1)[None] * (rr[:, None] * (1 + .06 * np.sin(a * 5 + 1)[None]))[..., None]
    s = B.surf(name + '_s', P, None, m3, {'t': tt[:, None] * np.ones((1, 32))}); return group(name, [hd, s])

def main():
    sc = scene(view='Khronos PBR Neutral', look='None', exposure=opt('poz', 0.), bounces=9); q = opt('ince', 1); camera(CAM, (0.02, 0, 1.12), 31, focus=V((-.15, -.1, .9)), fstop=1.5)
    rk = wet_rock('kaya'); rk2 = wet_rock('kaya2', ('#0d1428', '#223455', '#56709a'), .9)
    nd, nu = (1100, 1500) if q else (500, 700); D, U = np.meshgrid(np.geomspace(.6, 18, nd), np.linspace(-.85, .85, nu), indexing='ij'); X = (CAM[0] + U * D * 1.1).astype(np.float32); Y = (CAM[1] + D).astype(np.float32); Z = floor_h(X, Y); zem = grid('zemin', X, Y, Z, rk2); dv = wall(rk, q); log('kaya')
    R = random.Random(5); rm = [K.boulder('mb%d' % i, (1, .8, .7), 60 + i, cuts=12, mat=rk2, bevel=.1, top_flat=.3) for i in range(5)]
    for p in rm: p.hide_render = True
    def rock(x, y, s, k, z=None, sq=1.): o = obj(rm[k % 5].data, (x, y, (float(floor_h([x], [y])[0]) if z is None else z) + s * .15), (s, s, s * sq), (R.uniform(-.15, .15), R.uniform(-.15, .15), R.uniform(0, 6))); md = o.modifiers.new('s', 'SUBSURF'); md.subdivision_type = 'SIMPLE'; md.levels = 0; md.render_levels = 2; return o
    rocks = [rock(-1.75, -2.55, .55, 0, -.12, .8), rock(1.8, -2.45, .6, 1, -.12, .8), rock(-2.5, -1.7, .8, 2, 0), rock(2.55, -1.5, .85, 3, 0), rock(-.98, -.2, .3, 4), rock(.62, .85, .75, 0, .25, .75), rock(1.5, .45, .55, 2, .2), rock(-1.9, .9, .8, 1, .3), rock(-.42, -.82, .2, 3, -.05), rock(.5, -.95, .16, 1, -.06)]
    for i in range(60): x = R.uniform(-3, 3); y = R.uniform(-2.8, 4); rocks.append(rock(x, y, R.uniform(.04, .16), i, None if y > float(bank(np.float32(x))) else -.1)) if abs(x) > 1.3 or y > -.4 else None
    for o in [o for o in rocks if o and math.hypot(o.location.x + .12, o.location.y + .05) < .46]: rocks.remove(o); bpy.data.objects.remove(o)      # Okti'nin ayak dibi boş
    rocks = [o for o in rocks if o]
    for i, (x, y, z, L, r) in enumerate(((-1.5, .6, 3.6, 1.5, .26), (-2.1, 1.6, 4.1, 2.1, .36), (-.75, 2.6, 4.3, 1.5, .24), (1.9, 1.3, 3.9, 1.6, .3), (2.5, .3, 3.6, 1.7, .28), (.2, 3.8, 4.7, 1.8, .3), (1.2, 4.6, 4.8, 2.3, .4), (-1.7, 4.4, 4.9, 2.6, .45), (-2.8, -.2, 3.6, 1.5, .3), (2.9, 2.6, 4.3, 2.2, .4), (-.2, 1.7, 4.2, .8, .13), (1.35, 2.4, 4.2, .9, .15), (-1.15, 1.3, 3.9, .7, .11))): spike('sarkit%d' % i, x, y, z, L, r, rk, True, i)
    for i, (x, y, L, r) in enumerate(((-2.2, 2.4, 1.3, .34), (2.3, 2.9, 1.5, .4), (-1.3, 4.2, 1.1, .3), (1.6, 5.2, 1.4, .36), (-3.0, 1.0, 1.2, .35), (-.5, 5.6, .9, .26))): spike('dikit%d' % i, x, y, float(floor_h([x], [y])[0]) - .1, L, r, rk2, False, i + 20)
    log('taş')
    # su: durgun, hafif halkalar
    D, U = np.meshgrid(np.geomspace(.5, 7, 500), np.linspace(-1.2, 1.2, 500), indexing='ij'); X = CAM[0] + U * D; Y = CAM[1] + D; r1 = np.hypot(X + .55, (Y + 1.9)); r2 = np.hypot(X - 1.0, Y + 2.3); Zw = -.05 + .0032 * np.sin(r1 * 34) * np.exp(-r1 * 1.5) + .0022 * np.sin(r2 * 42) * np.exp(-r2 * 2.) + .0016 * fbm(X, Y, 3., 71, 3)
    wm, g = new_mat('su'); g.out('#052c4a', .015); g.b.inputs['Transmission Weight'].default_value = .12; g.b.inputs['IOR'].default_value = 1.33; g.b.inputs['Coat Weight'].default_value = 1.; g.b.inputs['Coat Roughness'].default_value = .02; grid('su', X.astype(np.float32), Y.astype(np.float32), Zw.astype(np.float32), wm)
    # kristaller
    ca = crystal_mat('kr_camgobegi', '#0b4f9c', '#1fb6f0', '#c9fcff', 1.3); cb = crystal_mat('kr_lacivert', '#1b2c9c', '#4f86f7', '#cfe6ff', 1.1); cc = crystal_mat('kr_mor', '#3a1f94', '#8a6cf5', '#ecdcff', 1.); 
    hero = cluster('kahraman', (.80, .55, .78), 9, 1.25, .17, [ca, ca, cb], 3, .8, (-.16, -.10, .0))
    cl = [((-2.0, .75, .75), 7, .95, .13, [cb, cc], 5), ((1.95, .1, .55), 6, .7, .1, [cc, cb], 6), ((-1.35, -2.42, .12), 6, .34, .05, [ca, cb], 7), ((2.05, -2.35, .22), 7, .42, .06, [ca, cc], 8), ((-1.6, 3.3, .5), 8, 1.2, .18, [ca, cb], 9), ((1.5, 3.6, .7), 8, 1.3, .2, [cc, cb], 10), ((-.1, 6.4, .9), 9, 1.5, .24, [ca, ca, cb], 11), ((1.15, -.42, .15), 6, .3, .045, [ca, cb], 13), ((-3.2, 2.6, 1.3), 7, 1.2, .17, [ca, cb], 14), ((2.86, 1.25, 1.02), 7, .95, .15, [ca, cb], 15)]
    for i, (p, n, L, r, m, s) in enumerate(cl): cluster('kume%d' % i, p, n, L, r, m, s, .8)
    for i, (x, y, z, s) in enumerate(((-1.9, 2.3, 4.1, 4), (2.2, 2.0, 3.9, 5), (.2, 4.9, 4.8, 6))): c = cluster('tavan%d' % i, (x, y, z), 6, .8, .11, [ca, cb], 40 + s, .8); c.rotation_euler = (math.pi, 0, i)
    log('kristal')
    # ışıyan mantarlar: ön planda iri iki öbek, kıyıda ve arkada küçükler
    sh = [(-1.52, -2.62, .10, .52, .185, 0), (-1.86, -2.5, .18, .72, .235, 0), (-1.25, -2.72, .04, .26, .10, 2), (-1.68, -2.85, .06, .3, .115, 1), (-1.98, -2.75, .1, .4, .14, 2), (1.55, -2.72, .06, .36, .135, 1), (1.82, -2.62, .16, .56, .19, 0), (1.32, -2.8, .02, .2, .08, 2), (2.1, -2.8, .1, .34, .12, 0)]
    for i, (x, y, z, h, r, u) in enumerate(sh): s = glow_shroom('im%d' % i, i, h, r, u); s.location = (x, y, z)
    pr = [grab_col(lambda i=i: glow_shroom('ik%d' % i, 20 + i, .3, .11 + .015 * i, i % 3), 'ikc%d' % i) for i in range(4)]
    bpy.context.view_layer.update(); bvh = B.world_bvh([zem] + rocks)
    for cx, cy, n in ((-1.2, .1, 5), (-1.55, -.5, 5), (1.35, -.15, 4), (1.7, -.75, 5), (-.6, 1.4, 4), (.25, 1.6, 4), (-2.3, -.9, 5), (2.4, -.7, 5), (-1.0, 2.6, 5), (.9, 2.8, 5), (2.0, 1.6, 5), (-2.6, 1.6, 5), (0., 4., 5)):
        for k in range(n):
            P, N = B.drop(bvh, [cx + R.gauss(0, .13)], [cy + R.gauss(0, .1)], 2.4, .2)
            if len(P): s = R.uniform(.35, 1.05); inst(pr[R.randrange(4)], V(P[0]) - V((0, 0, .01)), s, (R.uniform(-.15, .15), R.uniform(-.15, .15), R.uniform(0, 6)))
    for p, e, c in (((-1.7, -2.6, .42), 5., '#4fe0ff'), ((1.7, -2.65, .4), 4., '#57c6ff'), ((-1.35, -.2, .5), 5., '#3fd8ff'), ((1.55, -.4, .5), 5., '#5aa8ff'), ((.72, .1, 1.35), 14., '#7deaff'), ((-1.9, .4, 1.4), 9., '#7a8cff'), ((-1.4, 3.1, 1.4), 26., '#38c8ff'), ((1.4, 3.3, 1.5), 26., '#8a7cff'), ((0, 5.8, 1.9), 60., '#35c4ff'), ((-2.9, 2.2, 2.2), 18., '#38b8ff'), ((2.9, 1.3, 2.), 16., '#46b4ff')): light('POINT', p, e * opt('isi', 1.), c, .12)
    # Okti: kristale uzanır, parmak uçlarında
    z0 = float(floor_h([-.16], [.0])[0]); okti('idle', 1, 1.04, (-.12, .0, z0 - .01), yaw=22, pose=dict(LeftArm=(-24, -116, 0), LeftForeArm=(0, -8, 0), RightArm=(-22, 38, 0), Spine=(-7, 0, 0), Head=(-10, 4, 20), LeftUpLeg=(6, 0, 0), RightUpLeg=(-10, 0, 0), RightLeg=(14, 0, 0)))
    # ışıyan sporlar
    bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=1); s0 = bpy.context.object; s0.hide_render = True; em = bpy.data.materials.new('spor'); em.use_nodes = True; nt = em.node_tree; nt.nodes.clear(); e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = C('#9ff4ff'); e.inputs[1].default_value = 9; nt.links.new(e.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0]); s0.data.materials.append(em)
    for i in range(64): d = R.uniform(2.2, 8); s = R.uniform(.0005, .0018) * d ** .6; p = frame_at(R.random(), R.uniform(.24, .98), d); o = obj(s0.data, p, s); o.visible_shadow = False
    # ay ışığı: tek huzme, yukarıdan
    light('SPOT', (1.35, 1.5, 4.55), opt('ay', 5200.), '#d6e6ff', .07, (.22, .12, .4), 24, .25); shaft(.69, 1.08, .575, .16, 4.9, .14, .62, opt('huz', .30), '#a9ccff', 3, stripe=.35); light('AREA', (-2.4, -3.6, 2.6), opt('on', 60.), '#b4d2ff', 1.6, (-.1, 0, .8)); light('AREA', (1.15, -2.9, 1.5), opt('sicak', 46.), '#ffe9d4', .9, (-.12, 0, .75))
    for p, e, c in (((-3.2, 1.6, 3.4), 60., '#2f7bff'), ((3.2, 1.2, 3.3), 60., '#5a5cff'), ((0, 4.4, 4.2), 90., '#2fa8ff')): light('POINT', p, e * opt('duv', 1.), c, .5)
    sky([(0, '#0a1a3a'), (1, '#0a1a3a')], .5, amb='#24488e', amb_strength=opt('dolgu', .7)); volume_box((0, 5.2, 2.7), (12, 19, 7.2), opt('sis', .055), '#bcdcff', .55, noise=(.5, .25, .75))
    # lamba diskleri kristal yüzeyinde daire olarak görünmesin: ay ışığı dışındaki lambalar kristallere bağlanmaz (ışık bağlama)
    kc = bpy.data.collections.new('kristal_haric')
    for o in bpy.data.objects:
        if o.type == 'MESH' and any(m and m.name.startswith('kr_') for m in o.data.materials): kc.objects.link(o)
    for c in kc.collection_objects: c.light_linking.link_state = 'EXCLUDE'
    for o in bpy.data.objects:
        if o.type == 'LIGHT':
            o.visible_transmission = False
            if o.data.type != 'SPOT': o.light_linking.receiver_collection = kc
            if o.data.type == 'AREA': o.visible_glossy = False
    render()

def grab_col(fn, name): b = set(bpy.data.objects); fn(); return collection(name, [o for o in bpy.data.objects if o not in b])
main()
