# Yakın plan bitki ve gövde kiti (orman ve çayır sahneleri): köklü yosunlu dev gövde, eğrelti, mantar, çan çiçeği, papatya, yaprak döküntüsü.
from ortak import *
from ortak import _co
from mathutils.bvhtree import BVHTree

def surf(name, P, faces_uv, mat, attrs=None, close_u=True):
    """(nz, na, 3) ızgara → ağ; na yönünde kapalı."""
    nz, na = P.shape[:2]; idx = np.arange(nz * na, dtype=np.int32).reshape(nz, na); nx = np.roll(idx, -1, 1) if close_u else None
    if close_u: q = np.stack([idx[:-1].ravel(), nx[:-1].ravel(), nx[1:].ravel(), idx[1:].ravel()], -1)
    else: q = np.stack([idx[:-1, :-1].ravel(), idx[:-1, 1:].ravel(), idx[1:, 1:].ravel(), idx[1:, :-1].ravel()], -1)
    me = bpy.data.meshes.new(name); me.vertices.add(nz * na); me.vertices.foreach_set('co', P.astype(np.float32).ravel()); me.loops.add(q.size); me.loops.foreach_set('vertex_index', q.ravel())
    me.polygons.add(len(q)); me.polygons.foreach_set('loop_start', np.arange(0, q.size, 4, dtype=np.int32)); me.update(calc_edges=True); me.polygons.foreach_set('use_smooth', np.ones(len(q), bool))
    for k, a in (attrs or {}).items(): at = me.attributes.new(k, 'FLOAT', 'POINT'); at.data.foreach_set('value', np.asarray(a, np.float32).ravel())
    me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def bark_moss_mat(name='kabuk', bark=('#2e1f18', '#5d4130', '#8d6a4c'), moss=('#2f5a1c', '#6d9e2c', '#b4cf4e')):
    m, g = new_mat(name); o = g.pos(); r = g.attr('oluk'); ms = g.attr('yosun')
    fib = g.noise(g.mapping(g.obj(), (14, 14, 1.6)), 2.4, 6, 0.65)
    col = g.ramp(g.math('ADD', g.math('MULTIPLY', r, 0.72), g.math('MULTIPLY', fib, 0.32)), [(0.12, bark[0]), (0.5, bark[1]), (0.95, bark[2])])
    n1 = g.noise(o, 26.0, 5, 0.65); n2 = g.noise(o, 5.0, 3)
    mc = g.ramp(g.math('ADD', g.math('MULTIPLY', n1, 0.6), g.math('MULTIPLY', n2, 0.4)), [(0.3, moss[0]), (0.52, moss[1]), (0.72, moss[2])]); mc = g.mix(g.rng(g.noise(o, 1.7, 4), 0.42, 0.66, 0, 0.55), mc, '#4d7a34'); mc = g.mix(g.rng(g.noise(o, 0.9, 3), 0.52, 0.7, 0, 0.45), mc, '#a99a3a')
    k = g.rng(g.math('ADD', ms, g.math('MULTIPLY', g.math('SUBTRACT', n1, 0.5), 0.55)), 0.42, 0.58)
    liken = g.math('MULTIPLY', g.rng(g.noise(o, 9.0, 4), 0.6, 0.66), g.math('SUBTRACT', 1.0, k)); col = g.mix(g.math('MULTIPLY', liken, 0.22), col, '#a9b89a')
    nrm = g.bump(g.math('ADD', g.math('MULTIPLY', fib, g.math('SUBTRACT', 1.0, k)), g.math('MULTIPLY', g.math('MULTIPLY', n1, k), 1.6)), 0.7, 0.03)
    g.out(g.mix(k, col, mc), 0.9, nrm); g._in(g.b.inputs['Sheen Weight'], g.math('MULTIPLY', k, 0.5)); g.b.inputs['Sheen Tint'].default_value = C('#d8f08a'); g.b.inputs['Specular IOR Level'].default_value = 0.25
    return m

def big_trunk(name, x, y, z0, r, h, seed, mat, lean=(0.0, 0.0), roots=6, na=520, nz=560, moss_h=1.6, light_dir=None):
    """Dev gövde: tabanda kök payandaları, dikey kabuk olukları (kıvrılıp birleşen), yosun (dipte ve bir yüzde)."""
    R = np.random.default_rng(seed); t = np.linspace(0, 1, nz) ** 1.7; zz = t * h - 0.35; a = np.linspace(0, 2 * np.pi, na, endpoint=False); A, ZZ = np.meshgrid(a, zz)
    ra = np.sort(R.uniform(0, 2 * np.pi, roots) * 0.35 + np.arange(roots) / roots * 2 * np.pi); rl = R.uniform(0.7, 1.35, roots); lobe = np.zeros_like(A)
    for q, l in zip(ra, rl):
        da = np.angle(np.exp(1j * (A - q - 0.25 * np.sin(ZZ * 2 / r + q)))); lobe = np.maximum(lobe, l * np.exp(-(da / 0.3) ** 2))
    zb = np.maximum(ZZ, 0) / r; base = 1 + 0.16 * np.exp(-zb / 1.6) + lobe * (1.55 * np.exp(-zb / 0.42) + 0.28 * np.exp(-zb / 1.6)); taper = 1 - 0.22 * np.clip(ZZ / h, 0, 1)
    cx, sy = np.cos(A), np.sin(A); w = 0.55 * fbm(cx * 1.6 + seed, ZZ * 0.8 / r + sy * 1.6, 1.0, seed, 3)
    def ridge(k, zf, s): v = np.abs(fbm(cx * k + 13 * s + w, sy * k + ZZ * zf / r, 1.0, seed + s, 3)); return 1 - np.clip(v / 0.34, 0, 1)
    g1 = ridge(4.2, 0.28, 1); g2 = ridge(9.0, 0.8, 2); groove = np.clip(0.75 * g1 + 0.4 * g2, 0, 1)
    rad = r * (base * taper * (1 + 0.07 * fbm(cx * 1.3, sy * 1.3 + ZZ * 0.35 / r, 1.0, seed + 7, 3)) - 0.13 * groove ** 1.3 + 0.03 * fbm(cx * 14, sy * 14 + ZZ * 3 / r, 1.0, seed + 9, 2))
    P = np.stack([x + cx * rad + lean[0] * np.clip(ZZ, 0, None), y + sy * rad + lean[1] * np.clip(ZZ, 0, None), z0 + ZZ], -1)
    side = 0.0 if light_dir is None else -(cx * light_dir[0] + sy * light_dir[1])
    ms = np.clip(1.05 * np.exp(-np.maximum(ZZ, 0) / moss_h) + 0.32 * side * np.exp(-np.maximum(ZZ, 0) / (moss_h * 3)) + 0.35 * fbm(cx * 2, sy * 2 + ZZ * 0.6 / r, 1.0, seed + 5, 3) - 0.25 * groove + 0.02, 0, 1)
    return surf(name, P, None, mat, {'oluk': 1 - groove, 'yosun': ms})

def root(name, pts, r0, r1, height, mat, seed=0, na=48, n=150):
    """Yerde sürünen kök: zemini izler, yarı gömülü, üstü yosunlu."""
    p = CS_catmull(pts, n); xy = np.array(p, np.float32); z = height(xy[:, 0], xy[:, 1]); t = np.linspace(0, 1, n); rr = r0 + (r1 - r0) * t ** 0.7
    c = np.stack([xy[:, 0], xy[:, 1], z + rr * 0.35 - 0.25 * r0 * t ** 3], -1); tg = np.gradient(c, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True); up = np.array([0, 0, 1.0]); s = np.cross(tg, up); s /= np.linalg.norm(s, axis=1, keepdims=True); u = np.cross(s, tg)
    a = np.linspace(0, 2 * np.pi, na, endpoint=False); A, T = np.meshgrid(a, t); L = np.cumsum(np.r_[0, np.linalg.norm(np.diff(c, axis=0), axis=1)])[:, None] * np.ones((1, na))
    v = np.abs(fbm(np.cos(A) * 2.5 + seed, np.sin(A) * 2.5 + L * 1.2, 1.0, seed, 3)); gr = 1 - np.clip(v / 0.35, 0, 1); R_ = rr[:, None] * (1 + 0.16 * fbm(np.cos(A), np.sin(A) + L * 1.6, 1.0, seed + 3, 3) - 0.16 * gr)
    P = c[:, None] + s[:, None] * (np.cos(A) * R_)[..., None] + u[:, None] * (np.sin(A) * R_)[..., None]
    return surf(name, P, None, mat, {'oluk': 1 - gr, 'yosun': np.clip(0.55 + 0.45 * np.sin(A) + 0.35 * fbm(P[..., 0], P[..., 1], 2.0, seed, 3), 0, 1)})

def CS_catmull(pts, n):
    p = np.array(pts, np.float32); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); m = len(p) - 3; o = []
    for t in np.linspace(0, m, n):
        k = min(int(t), m - 1); f = t - k; a, b, c, d = p[k:k + 4]; o.append(0.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return np.array(o)

def leaf_mat(name, cols, trans=0.42, rough=0.45, vein=True):
    """Köşe rengi yerine 't' (dip 0 → uç 1) ve nesne rastlantısı; arkadan ışıkta parlar."""
    m, g = new_mat(name); t = g.attr('t'); col = g.ramp(t, [(0.0, cols[0]), (0.5, cols[1]), (1.0, cols[2])]); oi = g.n.new('ShaderNodeObjectInfo')
    hs = g.n.new('ShaderNodeHueSaturation'); g._in(hs.inputs['Hue'], g.math('MULTIPLY_ADD', oi.outputs['Random'], 0.05, 0.475)); g._in(hs.inputs['Value'], g.math('MULTIPLY_ADD', oi.outputs['Random'], 0.35, 0.82)); g.l.new(col, hs.inputs['Color']); col = hs.outputs[0]
    g.out(col, rough); g.b.inputs['Specular IOR Level'].default_value = 0.4; tr = g.n.new('ShaderNodeBsdfTranslucent'); g._in(tr.inputs[0], g.mix(0.35, col, '#d8f04a')); mx = g.n.new('ShaderNodeMixShader'); mx.inputs[0].default_value = trans
    g.l.new(g.b.outputs[0], mx.inputs[1]); g.l.new(tr.outputs[0], mx.inputs[2]); g.l.new(mx.outputs[0], g.n['Material Output'].inputs['Surface']); return m

def raw_mesh(name, V_, F_, mat, attrs=None, smooth=True):
    V_ = np.asarray(V_, np.float32); me = bpy.data.meshes.new(name); me.from_pydata(V_.tolist(), [], [tuple(f) for f in F_]); me.update()
    if smooth: me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
    for k, a in (attrs or {}).items(): at = me.attributes.new(k, 'FLOAT', 'POINT'); at.data.foreach_set('value', np.asarray(a, np.float32).ravel())
    me.materials.append(mat); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def fern(name, seed, mat, fronds=11, L=0.75, up=1.25):
    """Eğrelti: kavisli ana damar, iki yanda ucu incelen 24 çift yaprakçık (her biri dişli kenarlı), ucu kıvrık."""
    R = random.Random(seed); V_, F_, T = [], [], []
    for f in range(fronds):
        az = f / fronds * math.tau + R.uniform(-.25, .25); l = L * R.uniform(0.7, 1.12); u = up * R.uniform(0.7, 1.15); d = np.array([math.cos(az), math.sin(az), 0]); s = np.array([-d[1], d[0], 0]); tw = R.uniform(-.3, .3)
        def pt(t): return d * l * (t * 0.92) + np.array([0, 0, l * (u * t - (u + 0.28) * t * t * 0.86)]) + s * tw * l * t * t * 0.4
        n = 26
        for i in range(n * 3 + 1):                                             # damar şeridi
            pass
        prev = None
        for i in range(31):
            t = i / 30; p = pt(t); wd = 0.006 * l * (1.3 - t); b = len(V_); V_ += [p - s * wd, p + s * wd]; T += [0.35, 0.35]
            if prev is not None: F_.append((prev, prev + 1, b + 1, b))
            prev = b
        for i in range(2, n + 1):
            t = 0.1 + 0.9 * i / (n + 1); p = pt(t); tg = pt(min(1, t + .02)) - pt(t - .02); tg /= np.linalg.norm(tg); nn = np.cross(tg, s); nn /= np.linalg.norm(nn); nn = nn if nn[2] > 0 else -nn
            pl = l * 0.27 * math.sin(math.pi * (0.12 + 0.86 * t)) ** 0.8 * R.uniform(0.92, 1.05); pw = l * 0.021
            for sg in (-1, 1):
                dr = s * sg * 0.92 + tg * 0.38 - nn * 0.18; dr /= np.linalg.norm(dr); wv = np.cross(nn, dr); b = len(V_); k = 9
                for j in range(k + 1):
                    q = j / k; w = pw * (1 - q) ** 0.55 * (1.0 + 0.35 * (j % 2)) * (0.75 if j == 0 else 1); c = p + dr * pl * q - nn * pl * 0.3 * q * q
                    V_ += [c - wv * w, c + nn * w * 0.25, c + wv * w]; T += [0.15 + 0.35 * t + 0.35 * q] * 3
                for j in range(k): a = b + j * 3; F_ += [(a, a + 1, a + 4, a + 3), (a + 1, a + 2, a + 5, a + 4)]
    return raw_mesh(name, V_, F_, mat, {'t': np.clip(T, 0, 1)})

def lathe_mesh(name, prof, na, mat, lobes=None, attrs_t=None, center=(0, 0, 0)):
    """prof: [(r, z)] ; lobes(a, i) → yarıçap çarpanı."""
    prof = np.array(prof, np.float32); a = np.linspace(0, 2 * np.pi, na, endpoint=False); P = np.zeros((len(prof), na, 3), np.float32)
    for i, (r, z) in enumerate(prof): k = 1.0 if lobes is None else lobes(a, i / (len(prof) - 1)); P[i] = np.stack([np.cos(a) * r * k + center[0], np.sin(a) * r * k + center[1], np.full(na, z + center[2])], -1)
    t = np.linspace(0, 1, len(prof))[:, None] * np.ones((1, na)); return surf(name, P, None, mat, {'t': t})

def mushroom(name, seed, h=0.16, r=0.1, cap=('#b3261a', '#e2502c', '#f08a4a'), dots=True, mats=None):
    """Mantar: kubbe şapka (altı lamelli), hafif eğri sap, etekçik, beyaz benek kabarcıkları."""
    R = random.Random(seed); m, g = new_mat(name + '_s'); t = g.attr('t'); g.out(g.mix(g.rng(g.noise(g.obj(), 30, 3), .3, .7), g.ramp(t, [(0.0, cap[0]), (0.45, cap[1]), (1.0, cap[2])]), cap[0], 'MULTIPLY') if False else g.ramp(t, [(0.0, cap[1]), (0.55, cap[0]), (1.0, cap[2])]), 0.28, coat=0.5)
    g.b.inputs['Subsurface Weight'].default_value = 0.2; g.b.inputs['Subsurface Scale'].default_value = 0.02
    ms, g = new_mat(name + '_g'); g.out(g.mix(g.rng(g.noise(g.mapping(g.obj(), (40, 40, 5)), 2, 4), .35, .7), '#f5ead2', '#cdb892'), 0.7); g.b.inputs['Subsurface Weight'].default_value = 0.3; g.b.inputs['Subsurface Scale'].default_value = 0.02
    lx, ly = R.uniform(-.25, .25) * h, R.uniform(-.25, .25) * h; objs = []
    pr = [(r * math.sin(q) ** 0.9, h + r * 0.62 * math.cos(q)) for q in np.linspace(0.02, math.pi * 0.56, 22)] ; objs.append(lathe_mesh(name + '_c', pr, 56, m, lambda a, i: 1 + 0.03 * np.sin(a * 3 + seed) * i))
    rim = pr[-1]; un = [rim, (rim[0] * 0.96, rim[1] - 0.006 * h), (rim[0] * 0.7, rim[1] + 0.12 * r), (r * 0.16, rim[1] + 0.2 * r)]; un2 = [un[0], un[1]] + [((1 - q) * un[1][0] + q * un[3][0], un[1][1] + 0.2 * r * math.sin(q * math.pi / 2)) for q in np.linspace(0.08, 1, 10)]
    objs.append(lathe_mesh(name + '_l', un2, 180, ms, lambda a, i: 1 + 0.02 * np.sign(np.sin(a * 45)) * (i > .1)))
    st = [(r * (0.27 - 0.1 * math.sin(math.pi * q) + 0.1 * (1 - q) ** 3), h * 1.08 * q - 0.02) for q in np.linspace(0, 1, 14)]; objs.append(lathe_mesh(name + '_g', st, 28, ms, lambda a, i: 1 + 0.05 * np.sin(a * 5 + i * 3)))
    sk = [(r * 0.2, h * 0.72), (r * 0.36, h * 0.68), (r * 0.42, h * 0.6)]; objs.append(lathe_mesh(name + '_e', sk, 40, ms, lambda a, i: 1 + 0.08 * np.sin(a * 11) * i))
    if dots:
        md, g = new_mat(name + '_d'); g.out('#fff6e6', 0.6)
        for i in range(17):
            q = R.uniform(0.05, 1.35) ** 1.0; a = i * 2.4; p = V((r * math.sin(q) ** .9 * math.cos(a), r * math.sin(q) ** .9 * math.sin(a), h + r * .62 * math.cos(q))); nn = (p - V((0, 0, h - 0.3 * r))).normalized(); s = r * R.uniform(0.05, 0.13)
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1); o = bpy.context.object; o.scale = (s, s, s * .45); o.location = p; o.rotation_euler = nn.to_track_quat('Z', 'Y').to_euler(); o.data.materials.append(md); bpy.ops.object.shade_smooth(); objs.append(o)
    return group(name, objs)

def bell_stem(name, seed, h=0.42, mats=None):
    """Çan çiçeği: kavisli sap, bir yana sarkan 6–8 çan (beş dilimli ağız, içte sarı dil), dipte şerit yapraklar."""
    R = random.Random(seed); ms, mb, ml = mats; objs = []; n = 40; az = R.uniform(0, 6.3); d = np.array([math.cos(az), math.sin(az), 0])
    c = np.array([d * h * 0.42 * t ** 2.4 + np.array([0, 0, h * (t - 0.22 * t ** 4)]) for t in np.linspace(0, 1, n)]); a = np.linspace(0, 2 * np.pi, 8, endpoint=False)
    P = c[:, None] + (np.stack([np.cos(a), np.sin(a), 0 * a], -1))[None] * (0.0055 * (1 - .6 * np.linspace(0, 1, n)))[:, None, None]; objs.append(surf(name + '_s', P, None, ms, {'t': np.full((n, 8), .4)}))
    k = R.randint(6, 8)
    for i in range(k):
        t = 0.45 + 0.55 * i / (k - 1); p = c[int(t * (n - 1))]; s = 0.034 * (1.25 - 0.55 * (i / (k - 1))) * h / 0.42; sg = 1 if i % 2 else -1; ov = d * 0.6 + np.array([-d[1], d[0], 0]) * sg * 0.8; q = p + ov * s * 0.9 - np.array([0, 0, s * 0.35])
        pr = [(0.02, 0.0), (0.34, -0.06), (0.52, -0.3), (0.56, -0.7), (0.62, -1.05), (0.84, -1.32), (1.0, -1.4)]; pr = [(a_ * s * .8, b_ * s) for a_, b_ in pr]
        o = lathe_mesh(name + '_b%d' % i, pr, 40, mb, lambda a, u: 1 + 0.2 * np.cos(a * 5) * max(0, (u - 0.6) / .4)); o.location = q; o.rotation_euler = (ov[1] * -0.5, ov[0] * 0.5, 0); objs.append(o)
        v = np.array([p, p + (q - p) * .6 + np.array([0, 0, .1 * s]), q]); P = v[:, None] + np.stack([np.cos(a), np.sin(a), 0 * a], -1)[None] * 0.0025; objs.append(surf(name + '_p%d' % i, P, None, ms, {'t': np.full((3, 8), .5)}))
    V_, F_, T = [], [], []
    for i in range(5):
        a_ = az + math.pi + R.uniform(-1.6, 1.6); l = h * R.uniform(.5, .85); dd = np.array([math.cos(a_), math.sin(a_), 0]); sd = np.array([-dd[1], dd[0], 0]); b = len(V_)
        for j in range(11): t = j / 10; pp = dd * l * .6 * t + np.array([0, 0, l * (1.0 * t - 0.75 * t * t)]); w = 0.014 * math.sin(math.pi * min(1, .15 + .85 * t)) ** .7; V_ += [pp - sd * w, pp - np.array([0, 0, w * .4]), pp + sd * w]; T += [t] * 3
        for j in range(10): q = b + j * 3; F_ += [(q, q + 1, q + 4, q + 3), (q + 1, q + 2, q + 5, q + 4)]
    objs.append(raw_mesh(name + '_y', V_, F_, ml, {'t': T})); return group(name, objs)

def daisy(name, seed, h=0.3, col=('#ffffff', '#fff3d8'), center='#f2b21e', petals=13, r=0.055, mats=None, stem=.0035, leaf=1.0, face=0.0, up=0.0, n_leaf=4):
    """Papatya biçimli çiçek: iki sıra kavisli taç yaprak, kabarık orta, ince sap + iki yaprak."""
    R = random.Random(seed); ms, ml = mats; mp, g = new_mat(name + '_p'); t = g.attr('t'); c = g.mix(t, col[1], col[0]); g.out(c, 0.5); g.b.inputs['Subsurface Weight'].default_value = 0.15; g.b.inputs['Subsurface Scale'].default_value = .01
    tr = g.n.new('ShaderNodeBsdfTranslucent'); g._in(tr.inputs[0], c); mx = g.n.new('ShaderNodeMixShader'); mx.inputs[0].default_value = .3; g.l.new(g.b.outputs[0], mx.inputs[1]); g.l.new(tr.outputs[0], mx.inputs[2]); g.l.new(mx.outputs[0], g.n['Material Output'].inputs['Surface'])
    V_, F_, T = [], [], []
    for row in range(2):
        for i in range(petals):
            a = (i + row * .5) / petals * math.tau + R.uniform(-.06, .06); d = np.array([math.cos(a), math.sin(a), 0]); s = np.array([-d[1], d[0], 0]); l = r * R.uniform(.9, 1.08) * (1 - .12 * row); b = len(V_)
            for j in range(7): q = j / 6; w = l * .2 * math.sin(math.pi * (.18 + .74 * q)) ** .7; p = d * (r * .16 + l * q) + np.array([0, 0, l * (.22 * q - .3 * q * q) + row * .1 * r]); V_ += [p - s * w, p - np.array([0, 0, w * .25]), p + s * w]; T += [q] * 3
            for j in range(6): q = b + j * 3; F_ += [(q, q + 1, q + 4, q + 3), (q + 1, q + 2, q + 5, q + 4)]
    lx, ly = R.uniform(-.2, .2) * h, R.uniform(-.2, .2) * h; objs = []; hd = [raw_mesh(name + '_h', V_, F_, mp, {'t': T})]
    mc, g = new_mat(name + '_c'); g.out(g.mix(g.rng(g.vor(g.obj(), 260), 0, .6), center, '#b8720e'), 0.7, g.bump(g.vor(g.obj(), 260), .8, .004))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=r * .27); o = bpy.context.object; o.scale = (1, 1, .6); o.location = (0, 0, r * .08); o.data.materials.append(mc); bpy.ops.object.shade_smooth(); hd.append(o)
    hr = group(name + '_bas', hd); hr.location = (lx, ly, h); hr.rotation_euler = (R.uniform(-.5, .1) + face, R.uniform(-.35, .35), 0); objs.append(hr)
    n = 16; c = np.array([[lx * t * t, ly * t * t, h * t] for t in np.linspace(0, 1, n)]); a = np.linspace(0, 2 * np.pi, 7, endpoint=False); P = c[:, None] + np.stack([np.cos(a), np.sin(a), 0 * a], -1)[None] * stem; objs.append(surf(name + '_s', P, None, ms, {'t': np.full((n, 7), .45)}))
    V_, F_, T = [], [], []
    for i in range(n_leaf):
        a_ = R.uniform(0, 6.3); l = h * R.uniform(.3, .5) * (1 + 1.4 * up); dd = np.array([math.cos(a_), math.sin(a_), 0]); sd = np.array([-dd[1], dd[0], 0]); b = len(V_); z = h * .04
        for j in range(8): t = j / 7; pp = dd * l * .8 * (1 - .3 * up) * t + np.array([0, 0, z + l * ((.8 + up) * t - .8 * t * t)]); w = .013 * leaf * math.sin(math.pi * min(1, .12 + .88 * t)) ** .7; V_ += [pp - sd * w, pp - np.array([0, 0, w * .4]), pp + sd * w]; T += [t] * 3
        for j in range(7): q = b + j * 3; F_ += [(q, q + 1, q + 4, q + 3), (q + 1, q + 2, q + 5, q + 4)]
    objs.append(raw_mesh(name + '_y', V_, F_, ml, {'t': T})); return group(name, objs)

def world_bvh(objs):
    """Nesnelerin (değerlendirilmiş, dünya uzayında) ortak BVH'si: üstten ışınla yüzeye yosun/yaprak oturtmak için."""
    dg = bpy.context.evaluated_depsgraph_get(); Vs, Fs, n = [], [], 0
    for o in objs:
        e = o.evaluated_get(dg); me = e.to_mesh(); a = _co(me); mt = np.array(o.matrix_world); a = a @ mt[:3, :3].T + mt[:3, 3]; me.calc_loop_triangles(); f = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', f)
        Vs.append(a); Fs.append(f.reshape(-1, 3) + n); n += len(a); e.to_mesh_clear()
    return BVHTree.FromPolygons(np.concatenate(Vs).tolist(), np.concatenate(Fs).tolist())

def drop(bvh, xs, ys, z=8.0, nmin=0.35):
    """(x, y) noktalarını yukarıdan yüzeye indirir → (nokta, normal) dizileri."""
    P, N = [], []; dn = V((0, 0, -1))
    for x, y in zip(xs, ys):
        h, n, i, d = bvh.ray_cast(V((x, y, z)), dn)
        if h is not None and abs(n.z) > nmin: P.append(h[:]); N.append((n if n.z > 0 else -n)[:])
    return np.array(P, np.float32), np.array(N, np.float32)

def tube(name, pts, mat, n=60, na=28, cap=True, squash=1.0):
    """pts: [(x, y, z, r)] → pürüzsüz boru (Catmull–Rom); uçları yuvarlak kapanır."""
    c = CS_catmull(pts, n); p, r = c[:, :3], np.maximum(c[:, 3], 1e-4); L = np.cumsum(np.r_[0, np.linalg.norm(np.diff(p, axis=0), axis=1)])
    if cap: r = r * np.sqrt(np.clip(1 - np.clip(1 - L / r[0], 0, 1) ** 2, 0, 1)) * np.sqrt(np.clip(1 - np.clip(1 - (L[-1] - L) / max(r[-1], 1e-4), 0, 1) ** 2, 0, 1)); r = np.maximum(r, 1e-5)
    tg = np.gradient(p, axis=0); tg /= np.linalg.norm(tg, axis=1, keepdims=True); up = np.array([0.13, 0.31, 0.94]); s = np.cross(tg, up); s /= np.linalg.norm(s, axis=1, keepdims=True); u = np.cross(s, tg); a = np.linspace(0, 2 * np.pi, na, endpoint=False)
    P = p[:, None] + (s[:, None] * np.cos(a)[None, :, None] + u[:, None] * np.sin(a)[None, :, None] * squash) * r[:, None, None]; return surf(name, P, None, mat, {'t': (L / L[-1])[:, None] * np.ones((1, na))})

def ball(name, loc, s, mat, rot=(0, 0, 0), seg=48):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, radius=1, location=loc, rotation=rot); o = bpy.context.object; o.name = name; o.scale = s if isinstance(s, tuple) else (s, s, s); o.data.materials.append(mat); bpy.ops.object.shade_smooth(); return o

def baby_crab():
    """Yavru yengeç (yüzü −Y): tombul gövde, iri parlak gözler, küçük gülümseme, iki minik kıskaç, üç çift tombul bacak. ~0,42 m."""
    m, g = new_mat('yavru_kabuk'); o = g.obj(); z = g.xyz(o)['Z']; n = g.noise(o, 3., 3); col = g.ramp(g.math('ADD', z, g.math('MULTIPLY', g.math('SUBTRACT', n, .5), .3)), [(-.0, '#ff8a4e'), (.25, '#f4512f'), (.9, '#d62f2c')]); sp = g.rng(g.vor(o, 5.5, 'F1'), .20, .13); col = g.mix(g.math('MULTIPLY', sp, g.rng(z, .3, .5)), col, '#ffb27a')
    col = g.mix(g.rng(z, -.25, -.5), col, '#ffe3bd'); g.out(col, .3, g.bump(g.noise(o, 22., 4), .12, .02), coat=.7); g.b.inputs['Subsurface Weight'].default_value = .18; g.b.inputs['Subsurface Scale'].default_value = .02
    ma, g = new_mat('yavru_uzuv'); t = g.attr('t'); g.out(g.ramp(t, [(0., '#e23c2c'), (.6, '#f4512f'), (1., '#ff9a62')]), .3, coat=.6); g.b.inputs['Subsurface Weight'].default_value = .2; g.b.inputs['Subsurface Scale'].default_value = .015
    mk, g = new_mat('goz'); g.out('#1a0f12', .04, coat=1.); mw, g = new_mat('goz_ak'); g.out('#fff8ee', .15, coat=1.); mi, g = new_mat('goz_isik'); g.out('#ffffff', .2); g._in(g.b.inputs['Emission Color'], '#ffffff'); g.b.inputs['Emission Strength'].default_value = 1.2; mb, g = new_mat('yanak'); g.out('#ff8f8a', .5)
    L = [ball('yg', (0, 0, .135), (.168, .125, .098), m)]
    for s in (-1, 1):
        L.append(tube('gs%d' % s, [(s * .052, -.055, .19, .017), (s * .060, -.066, .235, .015), (s * .064, -.074, .268, .017)], ma)); e = V((s * .066, -.080, .295)); L += [ball('ga%d' % s, e, .043, mw), ball('gk%d' % s, e + V((-s * .004 - .004, -.014, .001)), .0335, mk), ball('gi%d' % s, e + V((-.006 + .012, -.043, .015)), .0085, mi, seg=16), ball('gj%d' % s, e + V((-.016, -.0445, -.010)), .0042, mi, seg=16)]
        L.append(ball('yn%d' % s, (s * .088, -.0925, .125), (.022, .008, .014), mb, seg=24))
        # kol + kıskaç
        k = V((s * .232, -.112, .205 if s < 0 else .235)); L.append(tube('kl%d' % s, [(s * .135, -.055, .135, .024), (s * .190, -.085, .140, .023), (s * .220, -.105, .172, .022), (k.x, k.y, k.z, .024)], ma))
        cl = [ball('ka%d' % s, (0, 0, .050), (.050, .036, .056), m), tube('kb%d' % s, [(.020, 0, .075, .030), (.040, 0, .115, .024), (.026, 0, .150, .014), (.004, 0, .166, .004)], ma, squash=.8), tube('kc%d' % s, [(-.022, 0, .078, .022), (-.042, 0, .108, .017), (-.034, 0, .134, .010), (-.018, 0, .146, .003)], ma, squash=.8)]
        gr = group('kis%d' % s, cl); gr.location = k; gr.scale = (1.12 * -s, 1.12, 1.12); gr.rotation_euler = (.28, s * .42, 0); L.append(gr)
        for i in range(3): a = math.radians((-22, 12, 46)[i]); d = V((s * math.cos(a), math.sin(a), 0)); L.append(tube('bc%d%d' % (s, i), [tuple(d * .125 + V((0, 0, .105))) + (.019,), tuple(d * .195 + V((0, 0, .125))) + (.018,), tuple(d * .245 + V((0, 0, .070))) + (.014,), tuple(d * .262 + V((0, 0, .004))) + (.005,)], ma))
    ms, g = new_mat('agiz'); g.out('#5a1418', .4); L.append(tube('ag', [(-.030, -.1175, .126, .0035), (-.016, -.1235, .114, .0042), (0, -.1250, .110, .0045), (.016, -.1235, .114, .0042), (.030, -.1175, .126, .0035)], ms, n=30, na=10)); return group('yavru', L)
