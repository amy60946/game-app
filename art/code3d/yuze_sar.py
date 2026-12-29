"""Gözlük, maske, şnorkel ve çim etek her bedene ayrı oturur (24 Aralık 2026): tek kalıbı ölçekleyince iri ve ayrık gözlerde cam göze gömülüyor,
maskenin delikleri göze denk gelmiyor, etek göbeğin arkasında kalıyordu. Eşyanın kendi ağı alınır; cam ortası göz ortasına ölçeklenir, yüzün önüne
kavisle yaslanır, etek gövdenin dışına itilir. Maske göz deliklerinden başlayarak yeniden örülür.
Çıktı Items/<id>/skin_<beden>.fbx (doku eşyanınki). Oyun: CosmeticModels SuitSkins + SkinTrims.

  <bpy'li python> art/code3d/yuze_sar.py [önizleme klasörü] [beden,…] [eşya,…]"""
import bpy, json, os, sys, math, numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
R = 'Assets/_Pofi/Resources'; ON = sys.argv[1] if len(sys.argv) > 1 and sys.argv[1] else None
VUC = {'yavru': 'pet_13_yavru', 'genc': 'pet_13_genc', 'pet_14': 'pet_14', 'pet_15': 'pet_15', 'pet_16': 'pet_16', 'pet_17': 'pet_17'}
SV = sys.argv[2].split(',') if len(sys.argv) > 2 and sys.argv[2] else list(VUC)
# cam ortası (yan, yukarı) ve cam yarıçapı, eşyanın genişliğine oran
CAM = dict(glasses_round=(.271, 0, .165), glasses_sun=(.257, 0, .165), glasses_star=(.260, -.027, .185), glasses_heart=(.245, 0, .22), glasses_nose=(.206, 0, .13), glasses_snorkel=(.15, .01, .22))
SI = sys.argv[3].split(',') if len(sys.argv) > 3 and sys.argv[3] else list(CAM) + ['mask_hero', 'outfit_hula']
OLC = json.load(open('art/code3d/vucut.json')); YER = json.load(open(R + '/Data/esya_oturma.json'))


def dunya(o): M = np.array(o.matrix_world); return np.array([x.co for x in o.data.vertices]) @ M[:3, :3].T + M[:3, 3]


def yukle(f):
    once = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f); y = [o for o in bpy.data.objects if o not in once]
    return next((o for o in y if o.type == 'ARMATURE'), None), [o for o in y if o.type == 'MESH']


def esya(i):
    """(köşeler, yüzler, uv listesi, doku) — genişliğe bölünmüş, ortası sıfırda."""
    _, ms = yukle(f'{R}/Items/{i}/{i}.fbx'); v, f, uv = [], [], []
    for o in ms:
        n = sum(len(a) for a in v); v.append(dunya(o)); L = o.data.uv_layers.active.data
        for p in o.data.polygons: f.append([n + k for k in p.vertices]); uv.append([tuple(L[l].uv) for l in p.loop_indices])
    v = np.vstack(v); lo, hi = v.min(0), v.max(0); w = max(hi[0] - lo[0], hi[1] - lo[1])
    for o in ms: bpy.data.objects.remove(o)
    return (v - (lo + hi) / 2) / w, f, uv


def renk(i, uv):
    p = next(q for q in (f'{R}/Items/{i}/{i}_basecolor{e}' for e in ('.png', '.jpg')) if os.path.exists(q)); im = bpy.data.images.load(os.path.abspath(p), check_existing=True); W, H = im.size
    a = np.array(im.pixels[:]).reshape(H, W, -1); return np.array([a[min(int((np.mean([q[1] for q in u]) % 1) * H), H - 1), min(int((np.mean([q[0] for q in u]) % 1) * W), W - 1), :3] for u in uv])


def yumusat(a, s):
    k = np.exp(-.5 * (np.arange(-3 * int(s + 1), 3 * int(s + 1) + 1) / s) ** 2); k /= k.sum(); r = len(k) // 2; return np.convolve(np.pad(a, r, mode='edge'), k, 'valid')


def gozluk(i, B, Q):
    xc, zc, hl = CAM[i]; v, f, uv = esya(i); ex, ey, ez = Q['goz']; er = Q['gozr']; H = Q['H']; b = B['v'][B['bas']]
    W = (ex + er * 1.22) / .375 if i == 'glasses_snorkel' else max(ex / xc, er * .98 / hl)
    if i == 'glasses_snorkel':                                            # camı aç: gözler görünsün
        c = renk(i, uv); m = np.array([np.mean(v[q], 0) for q in f]); cam = (c[:, 2] > c[:, 0] + .02) & (np.abs(m[:, 0] + .008) < .29) & (np.abs(m[:, 2]) < .17) | (c.min(1) > .75) & (np.abs(m[:, 0] + .008) < .25) & (np.abs(m[:, 2]) < .13)
        f = [q for q, k in zip(f, cam) if not k]; uv = [q for q, k in zip(uv, cam) if not k]
    p = v * W; p[:, 2] += ez - zc * W;
    if i == 'glasses_nose':                                               # yassı başta kaşlar havada kalmasın: başın tepesine kadar iner
        par = list(range(len(v)))
        def kok(a):
            while par[a] != a: par[a] = par[par[a]]; a = par[a]
            return a
        for q in f:
            for a, b2 in zip(q, q[1:]): par[kok(a)] = kok(b2)
        kk = np.array([kok(a) for a in range(len(v))]); kas = np.isin(kk, [a for a in set(kk) if v[kk == a, 2].min() > .1])
        inis = max(0, p[kas, 2].max() - (b[:, 2].max() + .035 * H)); p[kas, 2] -= inis; p[kas, 1] -= min(inis, .10 * W)
    ic = (np.abs(v[:, 0]) <= xc) & (np.abs(v[:, 2] - zc) < hl * .7); arka = np.percentile(p[ic, 1], 97)
    gen = (xc + hl) * W; s = b[(np.abs(b[:, 0]) < gen) & (np.abs(b[:, 2] - ez) < max(hl * W, er) * .95)]; best = None
    for k in np.linspace(0, 1.6 / H, 33):
        a = (s[:, 1] - k * s[:, 0] ** 2).min(); kay = (s[:, 1] - a - k * s[:, 0] ** 2).mean()
        if best is None or kay < best[0]: best = (kay, k, a)
    _, k, a = best; pay = .006 * H; A = np.full(len(p), a)
    if i in ('glasses_nose', 'glasses_snorkel'):                          # burun, bıyık ve boru kendi yüksekliğindeki yüze yaslanır
        zs = np.linspace(p[:, 2].min(), ez, 14); az = []
        for z in zs:
            t = b[(np.abs(b[:, 2] - z) < .03 * H) & (np.abs(b[:, 0]) < (.30 if i == 'glasses_nose' else .5) * W)]; az.append((t[:, 1] - k * t[:, 0] ** 2).min() if len(t) else a)
        az = np.minimum(yumusat(np.array(az), 1.3), 9); az[-1] = a; A = np.where(p[:, 2] < ez, np.interp(p[:, 2], zs, az), a); A = np.maximum(A, a - .10 * H)
    p[:, 1] = A + k * p[:, 0] ** 2 - pay + (p[:, 1] - arka)
    if i not in ('glasses_nose', 'glasses_snorkel', 'glasses_swim'): saplar(i, v, p, b, arka / W, xc + hl * .4, H)
    return p, f, uv, None


def saplar(i, v, p, b, arka, yan0, H):
    """Gözlüğün sapları başın yanına yaslanır ve başın arkasından taşmaz (29 Aralık 2026: Seki'nin başı gözlerinin arkasında daralıyor, sap havada kalıyordu)."""
    m = (v[:, 1] - arka > .06) & (np.abs(v[:, 0]) > yan0)
    for yan in (-1, 1):
        q = m & (np.sign(v[:, 0]) == yan)
        if q.sum() < 12: continue
        y, x = p[q, 1].copy(), p[q, 0] * yan; y0, y1 = y.min(), y.max(); zc = np.percentile(p[q, 2], 80); yk = b[np.abs(b[:, 2] - zc) < .03 * H]; son = yk[:, 1].max()
        oran = min(1., .80 * (son - y0) / (y1 - y0)); y = y0 + (y - y0) * oran; ys = np.linspace(y.min(), y.max(), 12); ic, dis = [], []
        for t in ys:
            a = np.abs(y - t) < (ys[1] - ys[0]) * 1.2; h = yk[(np.abs(yk[:, 1] - t) < .04 * H) & (np.sign(yk[:, 0]) == yan)]; ic.append(np.median(x[a]) if a.any() else np.nan); dis.append(np.abs(h[:, 0]).max() if len(h) else np.nan)
        ic, dis = np.array(ic), np.array(dis); ok = ~np.isnan(ic) & ~np.isnan(dis); bos = np.interp(ys, ys[ok], (ic - dis)[ok]) if ok.sum() > 2 else np.zeros(12)
        print('  sap', i, yan, 'uzunluk oranı %.2f' % oran, 'başa boşluk', np.round(bos[::3] / H, 3))
        it = -np.maximum(0, bos + .012 * H); it = np.convolve(np.pad(it, 1, mode='edge'), [.25, .5, .25], 'valid') * np.clip(np.linspace(0, 3, 12), 0, 1); p[q, 0] = (x + np.interp(y, ys, it)) * yan; p[q, 1] = y




def maske(B, Q):
    ex, ey, ez = Q['goz']; er = Q['gozr']; H = Q['H']; nA, nR = 64, 9; _, f0, uv0 = esya('mask_hero'); c = renk('mask_hero', uv0); m = int(np.argmin(np.abs(c - np.median(c, 0)).sum(1))); u0 = tuple(np.mean(uv0[m], 0))
    P = np.array([(0, .60), (ex / er * .5, 1.12), (ex / er, 1.34), (ex / er + 1.0, 1.42), (ex / er + 1.72, 1.72), (ex / er + 1.62, .85), (ex / er + 1.38, -.2), (ex / er + 1.05, -1.02), (ex / er + .35, -1.40), (ex / er - .45, -1.20), (0, -.42)]) * er
    q = []                                                                                                    # dış çizgi yumuşak eğri
    pp = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    for a in range(len(P) - 1):
        for t in np.linspace(0, 1, 9)[:-1]: q.append(.5 * (2 * pp[a + 1] + (pp[a + 2] - pp[a]) * t + (2 * pp[a] - 5 * pp[a + 1] + 4 * pp[a + 2] - pp[a + 3]) * t ** 2 + (3 * pp[a + 1] - pp[a] - 3 * pp[a + 2] + pp[a + 3]) * t ** 3))
    q.append(P[-1]); q = np.array(q); q[:, 0] = np.maximum(q[:, 0], 0); kapali = np.vstack([q, q[:1]]); v, f = [], []; tree = B['tree']
    def uzak(d):
        o = np.array([ex, 0.]); en = 9
        for a, b in zip(kapali[:-1], kapali[1:]):
            e = b - a; det = d[0] * -e[1] + d[1] * e[0]
            if abs(det) < 1e-9: continue
            r = a - o; t = (r[0] * -e[1] + r[1] * e[0]) / det; s = (d[0] * r[1] - d[1] * r[0]) / det
            if t > 1e-6 and -1e-6 <= s <= 1 + 1e-6: en = min(en, t)
        return en
    X = np.zeros((nA, nR)); Z = X.copy(); Y = np.full((nA, nR), np.nan)
    for i in range(nA):
        a = 2 * math.pi * i / nA; d = np.array([math.cos(a), math.sin(a)]); r0 = er * 1.0; r1 = max(uzak(d), r0 * 1.02)
        for j in range(nR):
            r = r0 + (r1 - r0) * j / (nR - 1); X[i, j] = max(ex + d[0] * r, 0); Z[i, j] = ez + d[1] * r; h = tree.ray_cast(V((X[i, j], -5, Z[i, j])), V((0, 1, 0)))[0]
            if h is not None: Y[i, j] = h.y
        for j in range(nR):
            if np.isnan(Y[i, j]): Y[i, j] = Y[i, j - 1] + (Y[i, j - 1] - Y[i, j - 2]) * 1.1 if j > 1 else ey
    on = max(np.percentile(Y, 2), ey - .035 * H); Y = np.clip(Y, on, on + .30 * H)      # iri burun maskenin önüne çıkar
    for _ in range(5):
        Y2 = np.minimum(Y, (np.roll(Y, 1, 0) + np.roll(Y, -1, 0)) / 2 * .5 + .5 * Y); Y2[:, 1:-1] = np.minimum(Y2[:, 1:-1], (Y2[:, :-2] + Y2[:, 2:]) / 2); Y = .35 * Y + .65 * Y2      # çukuru köprüler, deriye batmaz
    kal = .012 * H
    for s in (1, -1):
        for kat in (0, 1):                                                                                      # ön ve arka yüz; kenarlar yuvarlak
            for i in range(nA):
                for j in range(nR): uc = 1 - (2 * j / (nR - 1) - 1) ** 6; v.append((s * X[i, j], Y[i, j] - .004 * H - (kal * (.25 + .75 * uc) if kat == 0 else 0), Z[i, j]))
        n0 = len(v) - 2 * nA * nR; I = lambda k, i, j: n0 + k * nA * nR + (i % nA) * nR + j
        yy = lambda *q: f.append(list(q) if s > 0 else list(q)[::-1])
        for i in range(nA):
            for j in range(nR - 1): yy(I(0, i, j), I(0, i, j + 1), I(0, i + 1, j + 1), I(0, i + 1, j)); yy(I(1, i, j), I(1, i + 1, j), I(1, i + 1, j + 1), I(1, i, j + 1))
            yy(I(0, i, 0), I(0, i + 1, 0), I(1, i + 1, 0), I(1, i, 0))
            if max(X[i, nR - 1], X[(i + 1) % nA, nR - 1]) > 1e-4: yy(I(0, i, nR - 1), I(1, i, nR - 1), I(1, i + 1, nR - 1), I(0, i + 1, nR - 1))      # burun köprüsünde iki yarı birleşir, araya duvar girmez
    return np.array(v), f, [[u0] * len(q) for q in f], 'kaynat'


def etek(B, Q, vk):
    v, f, uv = esya('outfit_hula'); kem, boy, yan, ileri, yuk = YER[vk + ':outfit_hula']; H = Q['H']; p = v * boy * H + B['k'][kem] + np.array([yan, -ileri, yuk]) * H
    g = B['v'][B['gov']]; ust = v[:, 2] > .12; agirlik = np.where(ust, 'Spine1', 'Hips'); N = 36
    for grup in (ust, ~ust):
        z0, z1 = p[grup, 2].min(), p[grup, 2].max(); t = g[(g[:, 2] > z0 - .01 * H) & (g[:, 2] < z1 + (.0 if grup is ust else .02) * H)]; ox, oy = 0., (t[:, 1].min() + t[:, 1].max()) / 2
        ab = ((np.arctan2(t[:, 1] - oy, t[:, 0]) / (2 * math.pi) % 1) * N).astype(int) % N; rb = np.hypot(t[:, 0], t[:, 1] - oy); q = p[grup]; a = np.arctan2(q[:, 1] - oy, q[:, 0]); r = np.hypot(q[:, 0], q[:, 1] - oy); ai = ((a / (2 * math.pi) % 1) * N).astype(int) % N; it = np.zeros(N)
        for n in range(N):                                                                                       # kuşak ve çelenk gövdeyi sarar: geniş kalan daralır, dar kalan açılır
            m = np.abs((ai - n + N // 2) % N - N // 2) <= 1; qz = q[m]; qr = r[m]
            if not len(qz): it[n] = np.nan; continue
            if grup is ust: za, zb, ic, pay = np.median(qz[:, 2]) - .03 * H, np.median(qz[:, 2]) + .02 * H, np.percentile(qr, 20), .012 * H
            else: za, zb, ic, pay = z1 - (z1 - z0) * .60, z1, np.percentile(qr[qz[:, 2] > z1 - (z1 - z0) * .14], 20) if (qz[:, 2] > z1 - (z1 - z0) * .14).any() else np.nan, .010 * H
            bb = rb[(np.abs((ab - n + N // 2) % N - N // 2) <= 1) & (t[:, 2] > za) & (t[:, 2] < zb)]; it[n] = np.percentile(bb, 97) + pay - ic if len(bb) else np.nan
        ok = ~np.isnan(it); it = np.interp(np.arange(N), np.nonzero(ok)[0], it[ok], period=N)
        e = np.concatenate([it] * 3); e = yumusat(np.maximum.reduce([np.roll(e, d) for d in (-1, 0, 1)]), 1.4)[N:2 * N]
        dr = np.interp((a / (2 * math.pi) % 1) * N, np.arange(N + 1) + .5, np.append(e, e[0]), left=e[0]); q[:, 0] += np.cos(a) * dr; q[:, 1] += np.sin(a) * dr; p[grup] = q
    return p, f, uv, agirlik


for vk in SV:
    for i in SI:
        bpy.ops.wm.read_factory_settings(use_empty=True); n = VUC[vk]; Q = OLC[n]; arm, ms = yukle(f'{R}/Pets/{n}/{n}.fbx'); body = max(ms, key=lambda o: len(o.data.vertices))
        g = {x.index: x.name.split(':')[-1] for x in body.vertex_groups}; ad = {x.name.split(':')[-1]: x.name for x in body.vertex_groups}; dom = np.array([g[max(x.groups, key=lambda w: w.weight).group] if x.groups else '' for x in body.data.vertices]); v = dunya(body)
        kol = np.array([any(k in d for k in ('Arm', 'Hand', 'Shoulder', 'ek_', 'Tail', 'kuyruk')) for d in dom]); basm = np.array([('Head' in d or d.startswith('goz') or 'kapak' in d or 'eye' in d.lower()) for d in dom])
        B = dict(v=v, bas=basm, gov=~kol & ~basm, k={b.name.split(':')[-1]: np.array(arm.matrix_world @ b.head_local) for b in arm.data.bones}); B['tree'] = BVHTree.FromPolygons([V(x) for x in v], [tuple(p.vertices) for p in body.data.polygons])
        p, f, uv, w = maske(B, Q) if i == 'mask_hero' else etek(B, Q, vk) if i == 'outfit_hula' else gozluk(i, B, Q)
        inv = np.array(body.matrix_world.inverted()); me = bpy.data.meshes.new(i); me.from_pydata([tuple(x) for x in p @ inv[:3, :3].T + inv[:3, 3]], [], f); L = me.uv_layers.new(name='UVMap').data
        for pl, u in zip(me.polygons, uv):
            pl.use_smooth = True
            for l, q in zip(pl.loop_indices, u): L[l].uv = q
        top = body.copy(); top.data = me; top.name = i; bpy.context.scene.collection.objects.link(top); top.vertex_groups.clear(); ag = w if isinstance(w, np.ndarray) else np.full(len(p), 'Head')
        for k in g.values(): top.vertex_groups.new(name=ad[k])
        for k in set(ag): top.vertex_groups[ad[k]].add([int(x) for x in np.nonzero(ag == k)[0]], 1, 'REPLACE')
        bpy.context.view_layer.objects.active = top; bpy.ops.object.select_all(action='DESELECT'); top.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        if w is not None and isinstance(w, str): bpy.ops.mesh.remove_doubles(threshold=1e-5 / abs(body.matrix_world.to_scale()[0])); bpy.ops.mesh.normals_make_consistent(inside=False)
        else: bpy.ops.mesh.delete_loose()
        bpy.ops.object.mode_set(mode='OBJECT'); me.materials.clear(); m = bpy.data.materials.new(i); me.materials.append(m); bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); top.select_set(True)
        bpy.ops.export_scene.fbx(filepath=os.path.abspath(f'{R}/Items/{i}/skin_{vk}.fbx'), use_selection=True, path_mode='RELATIVE', embed_textures=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, object_types={'ARMATURE', 'MESH'})
        print('SAR', vk, i, len(me.polygons), flush=True)
        if ON:
            def mat(o, d):
                m = bpy.data.materials.new('o'); m.use_nodes = True; nd = m.node_tree.nodes; t = nd.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(next(d + e for e in ('_basecolor.png', '_basecolor.jpg') if os.path.exists(d + e)))); m.node_tree.links.new(t.outputs[0], nd['Principled BSDF'].inputs['Base Color']); o.data.materials.clear(); o.data.materials.append(m)
            for o in ms: mat(o, f'{R}/Pets/{n}/{n}')
            mat(top, f'{R}/Items/{i}/{i}'); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 10; sc.cycles.use_denoising = True; sc.render.resolution_x = 300; sc.render.resolution_y = 300; sc.view_settings.view_transform = 'Standard'
            wd = bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True; wd.node_tree.nodes['Background'].inputs[0].default_value = (.8, .85, .9, 1); wd.node_tree.nodes['Background'].inputs[1].default_value = .75
            l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 2.2; l.rotation_euler = (.8, 0, -.5); sc.collection.objects.link(l); c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.type = 'ORTHO'
            z = .55 if i == 'outfit_hula' else Q['goz'][2]; c.data.ortho_scale = 1.35; ac = math.radians(32); os.makedirs(ON, exist_ok=True)
            for y, ac in enumerate((0, ac) if i in ('mask_hero', 'outfit_hula') else (0, ac, math.radians(90), math.radians(150))): kon, rot = (5 * math.sin(ac), -5 * math.cos(ac), z), ac; c.location = kon; c.rotation_euler = (math.pi / 2, 0, rot); sc.render.filepath = os.path.abspath(f'{ON}/{vk}_{i}_{y}.png'); bpy.ops.render.render(write_still=True)
