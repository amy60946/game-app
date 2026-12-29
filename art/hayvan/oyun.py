# Gerçekçi üç hayvanı (kaplumbağa, martı, kelebek) oyunun boyuna getirir: az çokgen, tek doku, az kemik, hafif iskelet.
# Kaynak dosyalar depoda durmaz (KAYNAK.md).  bash art/gercekci/model/bl.sh art/hayvan/oyun.py <glb klasörü> <çıktı> [kaplumbaga marti kelebek]
# Çıktı: <ad>/<ad>.fbx + <ad>_renk.png (saydamlık = tüyün kenarı) + <ad>_yuzey.png (RG kabartma, B pürüz, A kuytu)
import bpy, sys, os, re, math
import numpy as np
from mathutils import Matrix, Vector

ARG = sys.argv[sys.argv.index('--') + 1:]
KAYNAK, CIKTI, SEC = ARG[0], ARG[1], ARG[2:] or ['kaplumbaga', 'marti', 'kelebek']


def ss(a, b, x): t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


def ac(dosya):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=os.path.join(KAYNAK, dosya), merge_vertices=True)
    for o in list(bpy.data.objects):
        if o.name.startswith('Icosphere'): bpy.data.objects.remove(o)
        elif o.type == 'MESH' and o.data.shape_keys: o.shape_key_clear()
    arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
    if arm:
        for b in arm.pose.bones: b.custom_shape = None
        if arm.animation_data: arm.animation_data_clear()
    return arm, {o.name: o for o in bpy.data.objects if o.type == 'MESH'}


# ------------------------------------------------------------ dokular
def resim(ad):
    i = bpy.data.images[ad]; a = np.empty(i.size[0] * i.size[1] * 4, np.float32); i.pixels.foreach_get(a)
    return a.reshape(i.size[1], i.size[0], 4)


def kucult(a, w, h, agirlik=None):
    sy, sx = a.shape[0] // h, a.shape[1] // w
    if sx < 1 or sy < 1: return np.repeat(np.repeat(a, max(1, h // a.shape[0]), 0), max(1, w // a.shape[1]), 1)
    def ort(x): return x.reshape(h, sy, w, sx, -1).mean((1, 3))
    if agirlik is None: return ort(a)
    g = ort(agirlik[..., None]); return np.where(g > 0.02, ort(a * agirlik[..., None]) / np.maximum(g, 0.02), ort(a))


def lin(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def yayil(a, dolu, tur=24):
    """Dolu olmayan gözleri komşusunun rengiyle doldurur (uzaktan bakınca tüyün kenarında arka plan rengi görünmesin)."""
    a, m = a.copy(), dolu.copy()
    for _ in range(tur):
        if m.all(): break
        t, n = np.zeros_like(a), np.zeros(m.shape, np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            q = np.roll(m, (dy, dx), (0, 1)); t += np.roll(a, (dy, dx), (0, 1)) * q[..., None]; n += q
        y = (~m) & (n > 0); a[y] = t[y] / n[y][:, None]; m |= y
    return a


def kaydet(a, yol):
    os.makedirs(os.path.dirname(yol), exist_ok=True); h, w = a.shape[:2]
    i = bpy.data.images.new('cikti', w, h, alpha=True); i.alpha_mode = 'CHANNEL_PACKED'
    i.pixels.foreach_set(np.clip(a, 0, 1).astype(np.float32).ravel()); i.filepath_raw = yol; i.file_format = 'PNG'; i.save(); bpy.data.images.remove(i)


def doku(ad, W, H, parcalar):
    """parcalar: (renk, kabartma, orm, x, y, w, h, renk işlevi, kuytu payı). Dönen: uv dönüşümü."""
    R, Y = np.zeros((H, W, 4), np.float32), np.zeros((H, W, 4), np.float32); R[..., 3] = 1; Y[...] = (0.5, 0.5, 0.8, 1)
    for renk, kab, orm, x, y, w, h, is_, pay in parcalar:
        r = resim(renk); a = r[..., 3]; alfa = a.min() < 0.5
        c = kucult(lin(r[..., :3]), w, h, a if alfa else None); al = kucult(a[..., None], w, h)[..., 0]
        k, o = kucult(resim(kab)[..., :3], w, h), kucult(resim(orm)[..., :3], w, h); ao = o[..., 0]
        c = is_(c) * (1 - pay + pay * ao[..., None])
        if alfa: c = yayil(c, al > 0.35)
        R[y:y + h, x:x + w, :3] = srgb(c); R[y:y + h, x:x + w, 3] = al
        n = k * 2 - 1; n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-4)
        Y[y:y + h, x:x + w] = np.concatenate([n[..., :2] * 0.5 + 0.5, o[..., 1:2], ao[..., None]], -1)
    kaydet(R, f'{CIKTI}/{ad}/{ad}_renk.png'); kaydet(Y, f'{CIKTI}/{ad}/{ad}_yuzey.png')
    return [((x / W, y / H), (w / W, h / H)) for _, _, _, x, y, w, h, _, _ in parcalar]


def uv_tasi(o, d):
    l = o.data.uv_layers[0].data; u = np.empty(len(l) * 2, np.float32); l.foreach_get('uv', u); u = u.reshape(-1, 2) * d[1] + d[0]; l.foreach_set('uv', u.ravel())


# ------------------------------------------------------------ ağ
def sec(*os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active = os_[0]


def ucgen(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


def sadelestir(o, hedef):
    if ucgen(o) <= hedef: return
    sec(o); m = o.modifiers.new('az', 'DECIMATE'); m.ratio = hedef / ucgen(o); m.use_collapse_triangulate = True
    while o.modifiers[0] != m: bpy.ops.object.modifier_move_up(modifier=m.name)
    bpy.ops.object.modifier_apply(modifier=m.name)


def yumusat(o):
    sec(o)
    if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    bpy.ops.object.shade_smooth()


def birlestir(ad, parcalar):
    sec(*parcalar)
    if len(parcalar) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = o.data.name = ad; o.data.materials.clear(); m = bpy.data.materials.new(ad); o.data.materials.append(m)
    for l in list(o.data.color_attributes): o.data.color_attributes.remove(l)
    return o


def agirlik_sinirla(o):
    sec(o); bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)


def disa(ad, nesneler):
    os.makedirs(f'{CIKTI}/{ad}', exist_ok=True); sec(*nesneler)
    bpy.ops.export_scene.fbx(filepath=f'{CIKTI}/{ad}/{ad}.fbx', use_selection=True, path_mode='RELATIVE', embed_textures=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF', use_tspace=False)


def kemik_buda(arm, tut, ata):
    """Yalnız gerekli kemikler kalır. ata: {kemik: yeni üst kemik}"""
    sec(arm); bpy.ops.object.mode_set(mode='EDIT'); E = arm.data.edit_bones
    for b in E: b.use_connect = False
    for k, u in ata.items(): E[k].parent = E[u]
    for b in list(E):
        if b.name in tut: continue
        for c in list(b.children): c.parent = b.parent
        E.remove(b)
    bpy.ops.object.mode_set(mode='OBJECT')


def agirlik_yaz(o, W, kemikler):
    o.vertex_groups.clear(); g = [o.vertex_groups.new(name=k) for k in kemikler]
    W = W / np.maximum(W.sum(1, keepdims=True), 1e-6)
    for i, s in enumerate(W):
        for j in np.argsort(-s)[:4]:
            if s[j] > 0.004: g[j].add([i], float(s[j]), 'REPLACE')


# ------------------------------------------------------------ kaplumbağa
def kaplumbaga():
    arm, M = ac('desert_tortoise.glb'); ob = {o.data.materials[0].name: o for o in M.values()} if len(M) > 1 else None
    if ob is None:      # tek ağda iki malzeme: ayır
        o = next(iter(M.values())); sec(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.separate(type='MATERIAL'); bpy.ops.object.mode_set(mode='OBJECT')
        ob = {}
        for q in bpy.data.objects:
            if q.type == 'MESH': ob[q.data.materials[q.data.polygons[0].material_index].name] = q
    # kaynak renk çok koyu ve gri: kabuk ve deri güneşte kum rengi görünsün, gözün ve ağzın koyusu kalsın
    def isit(c): k = np.array([2.35, 2.05, 1.65], np.float32); y = c.mean(-1, keepdims=True); g = np.clip(y / 0.012, 0, 1); c = c * (1 + (k - 1) * g); return c / (1 + 0.35 * c)
    g, b = ob['tortoise_body'], ob['tortoise_head']
    d = doku('hy_kaplumbaga', 2048, 1024, [('body_albedo', 'body_normal', 'body_pack', 0, 0, 1024, 1024, isit, 0.75), ('head_albedo', 'head_normal', 'head_pack', 1024, 0, 1024, 1024, isit, 0.6)])
    uv_tasi(g, d[0]); uv_tasi(b, d[1]); sadelestir(g, 4300); sadelestir(b, 1900); yumusat(g); yumusat(b)
    o = birlestir('hy_kaplumbaga', [g, b]); agirlik_sinirla(o); bitir(arm, o, 'hy_kaplumbaga')


def bitir(arm, o, ad):
    if arm: arm.name = 'iskelet'; print('>>', ad, 'üçgen', ucgen(o), 'köşe', len(o.data.vertices), 'kemik', len(arm.data.bones), 'boy', [round(v, 3) for v in o.dimensions]); disa(ad, [o, arm])
    else: print('>>', ad, 'üçgen', ucgen(o), 'köşe', len(o.data.vertices), 'boy', [round(v, 3) for v in o.dimensions]); disa(ad, [o])


# ------------------------------------------------------------ martı
KANAT = re.compile(r'^(web|arm|scapula|humerus|forearm|ulna|radius|hand|digit|S\d|P\d|T\d|alula|thumb|finger|sec|prim|manus|patag|tert|cov|gc|mc)', re.I)
CEKIRDEK = ['root', 'pelvis', 'thorax', 'neck_1', 'neck_3', 'neck_5', 'neck_7', 'head', 'jaw', 'caudal_0', 'pygostyle'] + [f'{k}_{g}' for g in 'LR' for k in ('humerus', 'forearm', 'hand', 'femur', 'tibiotarsus', 'tarsometatarsus')]
YERINE = {'upper_bill': 'head', 'eye_L': 'head', 'eye_R': 'head', 'tongue_0': 'jaw', 'tongue_1': 'jaw', 'thigh_L': 'femur_L', 'thigh_R': 'femur_R'}


def hedef_kemik(arm, ad):
    if ad in YERINE: return YERINE[ad]
    b = arm.data.bones.get(ad)
    while b and b.name not in CEKIRDEK: b = b.parent
    return b.name if b else 'thorax'


def marti_agirlik(arm, o):
    K = CEKIRDEK + ['kapali_L', 'kapali_R']; ix = {k: i for i, k in enumerate(K)}; W = np.zeros((len(o.data.vertices), len(K))); ad = {g.index: g.name for g in o.vertex_groups}; es = {}
    for v in o.data.vertices:
        x = abs(v.co.x); s = 'L' if v.co.x > 0 else 'R'; kan = 0.0
        for g in v.groups:
            n = ad[g.group]
            if KANAT.match(n): kan += g.weight; continue
            if n not in es: es[n] = ix[hedef_kemik(arm, n)]
            W[v.index, es[n]] += g.weight
        if kan <= 0: continue
        a, b, c = ss(0.030, 0.075, x), ss(0.135, 0.200, x), ss(0.270, 0.345, x)      # omuz, dirsek, bilek: kanat boyunca yumuşak geçiş
        for k, p in (('thorax', 1 - a), ('humerus_' + s, a * (1 - b)), ('forearm_' + s, b * (1 - c)), ('hand_' + s, c)): W[v.index, ix[k]] += kan * p
    return W, K


def kapali_kanat(s, dg, dt):
    """Yerde dururken kapalı kanat: omuzdan kuyruğa inen gri örtü, altında siyah uçlu uzun tüyler. dg, dt: gövde ve tüy dokusunun atlas yeri."""
    V, F, U = [], [], []; dzi = lambda t, a: float(np.interp(t, [0, .12, .3, .5, .7, .86, 1], a))
    NU, NV = 12, 7
    for i in range(NU + 1):
        t = i / NU; y = -0.098 + 0.262 * t; ust = float(np.interp(y, [-.10, -.06, -.02, .02, .06, .10, .14, .18], [.258, .274, .272, .257, .238, .207, .168, .134])); rx = dzi(t, [.050, .084, .097, .096, .080, .052, .022]); a0 = dzi(t, [.55, .30, .16, .12, .10, .10, .10]); a1 = dzi(t, [1.35, 1.72, 1.86, 1.80, 1.66, 1.50, 1.30]); rz = dzi(t, [.070, .086, .092, .084, .066, .046, .026])
        for j in range(NV + 1):
            k = j / NV; a = a0 + (a1 - a0) * k; V.append((s * rx * math.sin(a), y + 0.018 * math.sin(k * 3.1) * (1 - t), ust - rz + rz * math.cos(a) + 0.004)); U.append((dg[0][0] + dg[1][0] * (0.36 + 0.60 * t), dg[0][1] + dg[1][1] * (0.990 - 0.112 * k)))
    n = NV + 1
    for i in range(NU):
        for j in range(NV): q = (i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j); F.append(q if s < 0 else q[::-1])
    # uzun tüyler: (hücre, kök, uç, en)
    H = [((.003, .101), (.050, .035, .182), (.012, .262, .128), .036), ((.108, .206), (.052, .030, .188), (.016, .246, .134), .036), ((.211, .303), (.054, .025, .194), (.021, .226, .141), .036),
         ((.725, .805), (.060, .000, .202), (.030, .190, .152), .042), ((.812, .890), (.056, -.010, .218), (.034, .168, .166), .044)]
    for q, ((u0, u1), kok, uc, en) in enumerate(H):
        kok, uc = Vector(kok), Vector(uc); yon = (uc - kok).normalized(); dis = Vector((1, 0, .35)).normalized(); yan = yon.cross(dis).normalized(); b0 = len(V)
        for i in range(5):
            t = i / 4; p = kok.lerp(uc, t) + dis * (0.010 * math.sin(t * math.pi) + 0.0016 * q)
            for k in (-.5, .5): r = p + yan * (k * en); V.append((s * r.x, r.y, r.z)); U.append((dt[0][0] + dt[1][0] * (u0 + (u1 - u0) * (k + .5)), dt[0][1] + dt[1][1] * (0.997 - 0.317 * t)))
        for i in range(4): a = b0 + i * 2; q4 = (a, a + 1, a + 3, a + 2); F.append(q4 if s < 0 else q4[::-1])
    me = bpy.data.meshes.new('kapali'); me.from_pydata(V, [], F); l = me.uv_layers.new(name='UVMap')
    for p in me.polygons:
        for li, vi in zip(p.loop_indices, p.vertices): l.data[li].uv = U[vi]
    o = bpy.data.objects.new('kapali_' + ('L' if s > 0 else 'R'), me); bpy.context.collection.objects.link(o); return o


def marti():
    arm, M = ac('western_gull.glb'); aynen = lambda c: c
    d = doku('hy_marti', 2048, 1024, [('Image_0', 'Image_1', 'Image_2', 0, 0, 1024, 1024, aynen, 0.7), ('Image_3', 'Image_4', 'Image_5', 1024, 0, 1024, 1024, aynen, 0.6)])
    g, e, t = M['gull_body'], M['gull_eyes'], M['gull_plume']; uv_tasi(g, d[0]); uv_tasi(e, d[0]); uv_tasi(t, d[1])
    sadelestir(g, 2600); sadelestir(e, 160); sadelestir(t, 3600)
    for o in (g, e, t):
        w, K = marti_agirlik(arm, o); agirlik_yaz(o, w, K); yumusat(o)
    kap = []
    for s, h in ((1, 'L'), (-1, 'R')): k = kapali_kanat(s, *d); w = np.zeros((len(k.data.vertices), len(K))); w[:, K.index('kapali_' + h)] = 1; agirlik_yaz(k, w, K); yumusat(k); md = k.modifiers.new('iskelet', 'ARMATURE'); md.object = arm; k.parent = arm; kap.append(k)
    sec(arm); bpy.ops.object.mode_set(mode='EDIT'); E = arm.data.edit_bones
    for h, s in (('L', 1), ('R', -1)): b = E.new('kapali_' + h); b.head = (s * .05, -.075, .245); b.tail = (s * .05, -.025, .245); b.parent = E['thorax']
    bpy.ops.object.mode_set(mode='OBJECT')
    ust = {k + '_' + h: v if v == 'thorax' or v == 'pelvis' else v + '_' + h for h in 'LR' for k, v in (('humerus', 'thorax'), ('forearm', 'humerus'), ('hand', 'forearm'))}
    kemik_buda(arm, set(CEKIRDEK) | {'kapali_L', 'kapali_R'}, ust)
    bitir(arm, birlestir('hy_marti', [g, e, t] + kap), 'hy_marti')


# ------------------------------------------------------------ kelebek: kemiksiz; kanat köşeleri gölgelendiricide döner (uv2: x yan ve menteşeden uzaklık, y ön 0 / arka 1)
def kelebek():
    arm, M = ac('monarch.glb'); g, k = M['monarch_body'], M['monarch_wings']
    d = doku('hy_kelebek', 1024, 512, [('Image_0', 'Image_1', 'Image_2', 0, 0, 512, 512, lambda c: c * 1.5, 0.5), ('Image_3', 'Image_5', 'Image_4', 512, 0, 512, 512, lambda c: c, 0.0)])
    while len(k.data.uv_layers) > 1: k.data.uv_layers.remove(k.data.uv_layers[-1])
    ad = {q.index: q.name for q in k.vertex_groups}; arka = {}
    uv_tasi(g, d[0]); uv_tasi(k, d[1]); sadelestir(g, 620); sadelestir(k, 760)
    for v in k.data.vertices: q = max(v.groups, key=lambda q: q.weight, default=None); arka[v.index] = 1.0 if q and re.match(r'(wing|hinge)_1', ad[q.group]) else 0.0
    yumusat(k)      # üst ve alt yüz birbirinin içinden geçmesin: az çokgende katlar aralanır
    for v, n in [(v, v.normal.copy()) for v in k.data.vertices]: v.co += n * 0.0065
    for o in (g, k):
        l = o.data.uv_layers.new(name='UV2')
        for lp in o.data.loops: v = o.data.vertices[lp.vertex_index]; l.data[lp.index].uv = (v.co.x, arka[v.index]) if o == k else (0.0, 0.0)
        o.vertex_groups.clear(); o.modifiers.clear(); m = o.matrix_world.copy(); o.parent = None; o.matrix_world = m; yumusat(o)
    bpy.data.objects.remove(arm); o = birlestir('hy_kelebek', [g, k]); o.data.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4)
    # köşeler oyunun eksenlerinde saklansın (y yukarı): gölgelendirici kanadı nesne uzayında döndürür
    o.data.transform(Matrix.Rotation(math.radians(-90), 4, 'X')); o.matrix_world = Matrix.Rotation(math.radians(90), 4, 'X'); bitir(None, o, 'hy_kelebek')


for a in SEC: globals()[a]()
