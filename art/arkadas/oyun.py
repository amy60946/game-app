"""Oyun modeli: film ağından ≤22.000 üçgenli tek ağ + 2048 doku + Mixamo adlı iskelet + yüz biçimleri + klipler.
python oyun.py <karakter> <model adı> <çıktı kökü (Resources/Pets)> [yalniz model|klip]
Yazılanlar: <ad>/<ad>.fbx, <ad>@<klip>.fbx, <ad>_basecolor.jpg, <ad>_normal.png, <ad>_yuz.json (klip başına yüz eğrileri).
UV2.x = tüy boyu (0..1), UV2.y = yüz payı; oyunda Pofi/Fur katmanları bunu okur."""
import sys, os, json, math, numpy as np, bpy, bmesh
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import karakterler as K, klipler as C; from iskelet import Iskelet, R3; from model import smooth
from mathutils import Matrix; from scipy.spatial import cKDTree; from PIL import Image, ImageFilter
kim, ad, kok = sys.argv[1:4]; NE = sys.argv[4] if len(sys.argv) > 4 else ''; out = f'{kok}/{ad}'; os.makedirs(out, exist_ok=True)
TEX, TRI, FPS = 2048, 21600, 30; lin = lambda c: np.where(c <= .04045, c / 12.92, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; m = getattr(K, kim)(); I = Iskelet(kim, m); okti = kim.startswith('okti')
KEMIK = dict(kalca='Hips', bel='Spine', gogus='Spine1', bas='Head') | {a + s: y + b for s, y in (('L', 'Left'), ('R', 'Right')) for a, b in (('kolU', 'Arm'), ('kolA', 'ForeArm'), ('el', 'Hand'), ('bacU', 'UpLeg'), ('bacA', 'Leg'), ('ayak', 'Foot'))}
BN = lambda n: 'mixamorig:' + KEMIK[n] if n in KEMIK else 'kok' if n == 'kok' else 'ek_' + n


def ag(n, v, f, col=None):
    me = bpy.data.meshes.new(n); v = np.asarray(v, np.float32); f = np.asarray(f, np.int32); k = len(f); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel()); me.loops.add(k * 3); me.loops.foreach_set('vertex_index', f.ravel())
    me.polygons.add(k); me.polygons.foreach_set('loop_start', np.arange(0, k * 3, 3, dtype=np.int32)); me.polygons.foreach_set('use_smooth', np.ones(k, bool)); me.update(); me.validate()
    if col is not None: me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.c_[lin(col), np.ones(len(v))].astype(np.float32).ravel())
    o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); return o


def only(*o):
    bpy.ops.object.select_all(action='DESELECT')
    for q in o: q.select_set(True)
    bpy.context.view_layer.objects.active = o[-1]


def oku(o): v = np.zeros(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', v); return v.reshape(-1, 3).astype(float)
def ucgen(o): f = np.zeros(len(o.data.polygons) * 3, np.int32); o.data.polygons.foreach_get('vertices', f); return f.reshape(-1, 3)


def sadele(o, hedef, ag_=None):
    only(o); q = o.modifiers.new('d', 'DECIMATE'); q.ratio = min(1, hedef / len(o.data.polygons))
    if ag_ is not None: g = o.vertex_groups.new(name='sik'); [g.add(np.flatnonzero(np.round(ag_, 1) == w).tolist(), float(w), 'REPLACE') for w in np.unique(np.round(ag_, 1)) if w > 0]; q.vertex_group = 'sik'; q.vertex_group_factor = 1.; q.invert_vertex_group = True
    bpy.ops.object.modifier_apply(modifier='d'); q = o.modifiers.new('t', 'TRIANGULATE'); bpy.ops.object.modifier_apply(modifier='t'); o.vertex_groups.clear(); return o


# ---- 1) sade parçalar: göz ve kapak seyrek ızgara (biçimlerle aynı köşeler), ekler indirgenir, kalan bütçe gövdeye
GU, GV = np.arange(0, 176, 6)[:-1], np.r_[np.arange(0, 121, 10), 131]; KU, KV = np.round(np.linspace(0, 63, 17)).astype(int), np.r_[0, 2, 3, 5, 7, 9, 11, 13, 15, 18, 21, 25]


def izg(nu, nv, kapali): i, j = np.meshgrid(np.arange(nv - 1), np.arange(nu if kapali else nu - 1), indexing='ij'); a = i * nu + j; b = i * nu + (j + 1) % nu; return np.vstack([np.stack([a, a + nu, b], -1).reshape(-1, 3), np.stack([b, a + nu, b + nu], -1).reshape(-1, 3)])


def yuz_sade(p):
    o = []
    for i, (v, f, c, q) in enumerate(I.yuz(p)):
        if i % 3 == 0: V = v.reshape(132, 176, 3)[np.ix_(GV, GU)]; F = izg(len(GU), len(GV), True)
        else: V = v.reshape(26, 64, 3)[np.ix_(KV, KU)]; F = izg(len(KU), len(KV), False)
        o.append((V.reshape(-1, 3), F))
    return o


hi = [('govde', m.v, m.f, m.c)] + [(f'e{i}', *q[:3]) for i, q in enumerate(m.ek)]; Y0 = I.yuz({}); YS = yuz_sade({}); lo = []; W = []      # W: köşe başına (wi, ww)
ek_no = [i for i in range(len(m.ek)) if not m.yuz0 <= i < m.yuz0 + 6]; top = sum(len(m.ek[i][1]) for i in ek_no); ek_hedef = 0; tanim = []


def yon_duzelt(v, f, ref_v, ref_f):
    """seyrek ızgaranın yüz yönü yüksek ağınkiyle aynı olsun"""
    n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]).sum(0); k = np.cross(ref_v[ref_f[:, 1]] - ref_v[ref_f[:, 0]], ref_v[ref_f[:, 2]] - ref_v[ref_f[:, 0]]); c = v.mean(0); sig = lambda V, F: (np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]) * (V[F].mean(1) - (V.mean(0) + [0, .05, 0]))).sum(); return f if sig(v, f) * sig(ref_v, ref_f) > 0 else f[:, ::-1]


for i in ek_no:
    v, f, c, q = m.ek[i]; wi, ww = I.ek_w[i]
    if okti and i == 0:                                       # vantuzlar: büyükleri ağ olur, küçükleri dokuya pişer
        b = np.concatenate([[0], np.cumsum(np.bincount(m.sk_no))]); b = b[np.r_[True, np.diff(b) > 0]]; r = np.array([np.ptp(v[a_:b_], 0).max() for a_, b_ in zip(b[:-1], b[1:])]); print('vantuz', len(r), np.round(np.percentile(r, [0, 50, 100]), 3)); esik = np.sort(r)[::-1][min(len(r) - 1, 130)]; kal = np.zeros(len(v), bool)
        for a_, b_, r_ in zip(b[:-1], b[1:], r): kal[a_:b_] = r_ >= esik
        s_f = f[kal[f[:, 0]]]; u, s_f = np.unique(s_f, return_inverse=True); s_f = s_f.reshape(-1, 3); o = sadele(ag('ek', v[u], s_f), 3400)
    else: o = sadele(ag('ek', v, f), max(20, {'kuy': 26}.get('kuy' if hasattr(m, 'kuy0') and i > m.kuy0 else '', min(260, len(f) * .12))))
    j = cKDTree(v).query(oku(o))[1]; W.append((wi[j], ww[j])); lo.append((f'e{i}', o)); ek_hedef += len(o.data.polygons)
for k in range(6):
    v, f = YS[k]; f = yon_duzelt(v, f, Y0[k][0], Y0[k][1]); o = ag(f'yuz{k}', v, f); lo.append((f'e{m.yuz0 + k}', o)); W.append((np.full((len(v), 1), I.no['bas']), np.ones((len(v), 1)))); ek_hedef += len(f)
kalan = TRI - ek_hedef; g = m.yuz[0]; gc = m.donus(np.array(g['c'])); a_ = m.agz if hasattr(m, 'agz') else next(q for q in m.P if q.tip == 'm'); ac = m.donus(a_.c); d = np.linalg.norm((m.v - ac) / [a_.w * 1.5, .22, .085], axis=1)
sik = np.maximum(smooth(1.5, .7, d), .5 * smooth(.16, .10, np.linalg.norm(np.abs(m.v) * [1, 0, 1] + m.v * [0, 1, 0] - gc, axis=1)) * (m.v[:, 1] < gc[1] + .1)); govde = sadele(ag('govde', m.v, m.f), kalan, sik)
kd = cKDTree(m.v); v = oku(govde)
for sd in (1, -1):                                            # deri, kapanan göz kapağının üstüne çıkmasın: göz yuvarına değen köşeler içeri çekilir
    c_ = gc * [sd, 1, 1]; q = (v - c_) / g['r']; u = np.linalg.norm(q, axis=1); w = (u > .84) & (u < 1.10); v[w] = c_ + q[w] / u[w][:, None] * g['r'] * .84
govde.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); govde.data.update()
j = kd.query(v)[1]; W.insert(0, (I.wi[j], I.ww[j])); lo.insert(0, ('govde', govde)); print(kim, 'üçgen', {n: len(o.data.polygons) for n, o in lo[:1]}, 'ek', ek_hedef, 'toplam', ek_hedef + len(govde.data.polygons))

# ---- 2) UV: her parça ayrı açılır, göz ve yüz daha geniş yer alır, birlikte dizilir
for n, o in lo:
    only(o); o.data.uv_layers.new(name='UVMap'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE')
    if n == 'govde':                                          # ağız oyuğu ayrı açılır: ince dudakta iki yüz üst üste binip renk sızdırıyordu
        bpy.ops.object.mode_set(mode='OBJECT'); fc = oku(o)[ucgen(o)].mean(1); ic_f = np.linalg.norm(m.c[kd.query(fc)[1]] - np.array([0x6b, 0x1f, 0x35]) / 255, axis=1) < .3; print('ağız yüzü', int(ic_f.sum()))
        for sec in ((ic_f, ~ic_f) if ic_f.any() else (~ic_f,)): o.data.polygons.foreach_set('select', sec); o.data.update(); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.003, area_weight=.4); bpy.ops.object.mode_set(mode='OBJECT')
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT')
    else: bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.003, area_weight=.4)
    bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
def uvoku(o): u = np.zeros(len(o.data.loops) * 2, np.float32); o.data.uv_layers['UVMap'].data.foreach_get('uv', u); return u.reshape(-1, 2)
def alan(o):
    f = ucgen(o); v = oku(o); u = uvoku(o).reshape(-1, 3, 2); A = np.linalg.norm(np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]), axis=1).sum(); e1, e2 = u[:, 1] - u[:, 0], u[:, 2] - u[:, 0]; return A, np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]).sum()
for n, o in lo:
    k = int(n[1:]) - m.yuz0 if n != 'govde' else -9; A, U = alan(o); s = math.sqrt(A / max(U, 1e-12)) * (2.3 if k in (0, 3) else 1.2 if 0 <= k < 6 else 1.); u = uvoku(o)
    if k in (0, 3):                                           # göz: önden bakan tek daire (iris ortada, dikişsiz)
        nu, nv = len(GU), len(GV); P = np.linspace(.0005, 2.2, 132)[GV]; T = np.linspace(0, 2 * np.pi, 176, endpoint=False)[GU]; q = np.stack([(P[:, None] * np.cos(T)).ravel(), (P[:, None] * np.sin(T)).ravel()], -1) * g['r'] / 2.3 * 1.0 * 2.3; f = ucgen(o); u = (q[f.ravel()] * .5 + 1); s = 2.3
    o.data.uv_layers['UVMap'].data.foreach_set('uv', (u * s).astype(np.float32).ravel())
sayi = [len(o.data.vertices) for _, o in lo]
for n, o in lo[1:]: o.data.name = n
isim = {n: i for i, (n, _) in enumerate(lo)}
for i, (n, o) in enumerate(lo): a = o.data.attributes.new('parca', 'INT', 'FACE'); a.data.foreach_set('value', np.full(len(o.data.polygons), i, np.int32))
only(*[o for _, o in lo[1:]], govde); bpy.ops.object.join(); Lo = govde; Lo.name = Lo.data.name = 'govde'; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, margin=.003, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
V = oku(Lo); F = ucgen(Lo); parca = np.zeros(len(F), np.int32); Lo.data.attributes['parca'].data.foreach_get('value', parca); sinir = np.cumsum([0] + sayi); assert len(V) == sinir[-1], (len(V), sinir[-1])

if NE != 'klip':
    # ---- 3) pişirme: renk ve normal parça parça (göz kapağın altından da doğru renk alır), gölge payı ve konum bütünden
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(q, 'use', True) for q in p.devices]
    hm = bpy.data.materials.new('h'); hm.use_nodes = True; nt = hm.node_tree; nt.nodes.clear(); e = nt.nodes.new('ShaderNodeEmission'); a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'c'; mo = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(a.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], mo.inputs[0])
    lm = bpy.data.materials.new('l'); lm.use_nodes = True; tn = lm.node_tree.nodes.new('ShaderNodeTexImage'); lm.node_tree.nodes.active = tn; Lo.data.materials.append(lm)
    def yeni(n): im = bpy.data.images.new(n, TEX, TEX, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(np.zeros(TEX * TEX * 4, np.float32)); return im
    def al(im): x = np.zeros(TEX * TEX * 4, np.float32); im.pixels.foreach_get(x); return x.reshape(TEX, TEX, 4)
    b = sc.render.bake; b.cage_extrusion = .010; b.max_ray_distance = .024; b.margin = 0; b.use_clear = False
    # yüzleri göz/kapak/ek/gövde öbeklerine ayır, her biri kendi yüksek ağından
    adlar = [n for n, _ in lo]; obek = {}; 
    for i, n in enumerate(adlar): k = int(n[1:]) - m.yuz0 if n != 'govde' else -9; obek.setdefault('govde' if n == 'govde' else 'goz' if k in (0, 3) else 'kapak' if 0 <= k < 6 else 'ek', []).append(i)
    imc, imn = yeni('renk'), yeni('normal'); nor = okti or kim == 'seki'; gol = []
    for ob, ii in obek.items():
        if ob != 'govde' and not ii: continue
        q = Lo.copy(); q.hide_render = False; q.data = Lo.data.copy(); sc.collection.objects.link(q); bm = bmesh.new(); bm.from_mesh(q.data); ly = bm.faces.layers.int['parca']; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[ly] not in ii], context='FACES'); bm.to_mesh(q.data); bm.free()
        hs = []
        for i in ii:
            n, v, f, c = next(h for h in hi if h[0] == adlar[i])
            if ob in ('goz', 'kapak'): v, f, c, _ = Y0[int(n[1:]) - m.yuz0]
            h = ag('hi', v, f, c); h.data.materials.append(hm); hs.append(h)
        if ob == 'govde' and okti: v, f, c, _ = m.ek[0]; h = ag('hi', v, f, c); h.data.materials.append(hm); hs.append(h)      # küçük vantuzlar gövde dokusunda
        if len(hs) > 1: only(*hs); bpy.ops.object.join(); hs = [bpy.context.view_layer.objects.active]
        for h in [Lo]: h.hide_render = True
        for tur, im, sm in (('EMIT', imc, 4), ('NORMAL', imn, 4)):
            if tur == 'NORMAL' and not (nor and ob == 'govde'): continue
            tn.image = im; sc.cycles.samples = sm; only(hs[0], q); bpy.ops.object.bake(type=tur, use_selected_to_active=True, use_clear=False, cage_extrusion=.010, max_ray_distance=.026, margin=0, target='IMAGE_TEXTURES')
        for h in hs + [q]: bpy.data.objects.remove(h, do_unlink=True)
    Lo.hide_render = False; imp, imo = yeni('konum'), yeni('ao')
    for tur, im, sm in (('POSITION', imp, 1), ('AO', imo, 32)): tn.image = im; sc.cycles.samples = sm; only(Lo); bpy.ops.object.bake(type=tur, use_selected_to_active=False, use_clear=False, margin=0)
    pos = al(imp)[..., :3]; dolu = np.abs(pos).sum(-1) > 1e-7; em = al(imc)[..., :3]; col = np.where(em <= .0031308, em * 12.92, 1.055 * np.maximum(em, 1e-6) ** (1 / 2.4) - .055); P = pos[dolu]
    from PIL import ImageDraw                                 # her doku noktasının parçası: ıskalayan nokta yalnız kendi parçasının renginden dolar
    pi = Image.new('I', (TEX, TEX), 0); dr = ImageDraw.Draw(pi); uu = np.zeros(len(Lo.data.loops) * 2, np.float32); Lo.data.uv_layers['UVMap'].data.foreach_get('uv', uu); uu = uu.reshape(-1, 3, 2) * TEX
    for t_, k_ in zip(uu, parca): dr.polygon([tuple(q) for q in t_], fill=int(k_) + 1, outline=int(k_) + 1)
    pn = np.array(pi)[dolu] - 1; x = col[dolu]; kotu = em[dolu].sum(-1) < 1e-4
    for k_, n in enumerate(adlar):
        i_ = int(n[1:]) - m.yuz0 if n != 'govde' else -9; w_ = (pn == k_) & (kotu | (1 <= i_ % 3 <= 2 and 0 <= i_ < 6))
        if w_.any(): h = next(h for h in hi if h[0] == n); hv, hc = (Y0[i_][0], Y0[i_][2]) if 0 <= i_ < 6 else (h[1], h[3]); x[w_] = hc[cKDTree(hv).query(P[w_], workers=-1)[1]]
    print('ıska', round(kotu.mean() * 100, 2), '%')
    goz_ = np.linalg.norm(np.abs(P) * [1, 0, 1] + P * [0, 1, 0] - gc, axis=1) < g['r'] * 1.12; goz_ |= np.isin(pn, [k_ for k_, n in enumerate(adlar) if n != 'govde' and m.yuz0 <= int(n[1:]) < m.yuz0 + 6]); ao = np.clip(al(imo)[..., 0][dolu], 0, 1); k = 1 - .30 * (1 - smooth(.05, .85, ao)) * ~goz_; x = x * (k[:, None] * [1, 1, 1] + (1 - k[:, None]) * [.35, .30, .55])
    if m.tel:                                                 # uzaktan ve tüy katmanı kapalıyken de tüylü görünsün: aşağı akan ince teller
        rng = np.random.default_rng(5); j = kd.query(P)[1]; boy = np.clip(m.tb[j] / max(m.tb.max(), 1e-6), 0, 1) * ~goz_ if hasattr(m, 'tb') and len(m.tb) == len(m.v) else np.ones(len(P)) * ~goz_; an = np.arctan2(P[:, 1] - .02, P[:, 0]); G = rng.random((512, 64)); from scipy.ndimage import map_coordinates, gaussian_filter; G = gaussian_filter(G, (.7, .5), mode='wrap'); G = (G - G.mean()) / G.std()
        s_ = map_coordinates(G, [(an / (2 * np.pi) * 512) % 512, (P[:, 2] * 26 + 1.2 * np.sin(an * 9)) % 64], order=1, mode='wrap'); s_ += .7 * map_coordinates(G, [(P[:, 0] * 190 + P[:, 1] * 170) % 512, (P[:, 2] * 40) % 64], order=1, mode='wrap'); x = x * (1 + .055 * np.clip(s_, -2, 2) * boy)[:, None]
    col[dolu] = np.clip(x, 0, 1)
    from scipy.ndimage import distance_transform_edt
    ix = distance_transform_edt(~dolu, return_distances=False, return_indices=True); col = col[ix[0], ix[1]]; Image.fromarray((np.clip(col[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{ad}_basecolor.jpg', quality=93)
    if nor:
        n = al(imn)[..., :3]; bos = np.abs(n).sum(-1) < 1e-4; n[bos] = [.5, .5, 1]; n = n[ix[0], ix[1]]; Image.fromarray((np.clip(n[::-1], 0, 1) * 255 + .5).astype(np.uint8)).resize((1024, 1024), Image.LANCZOS).save(f'{out}/{ad}_normal.png')
    Lo.data.materials.clear()

# ---- 4) iskelet: film kemikleri Mixamo adlarıyla; ek boş kemikler (Spine2, Neck, omuz, parmak ucu) eski araçların beklediği yerlerde
arm = bpy.data.objects.new('Armature', bpy.data.armatures.new('Armature')); sc.collection.objects.link(arm); only(arm); bpy.ops.object.mode_set(mode='EDIT'); E = arm.data.edit_bones
def kem(n, p, ana, boy=.06): b = E.new(n); b.head = tuple(p); b.tail = (p[0], p[1], p[2] + boy); b.parent = E[ana] if ana else None; b.use_deform = True; return b
MX = 'mixamorig:'; kem('kok', (0, 0, 0), None)
for n in I.sira[1:]:
    B = I.B[n]; ana = BN(B['ana'])
    if n == 'bas': gz = I.B['gogus']['p']; bz = B['p']; kem(MX + 'Spine2', gz + (bz - gz) * .5, MX + 'Spine1'); kem(MX + 'Neck', gz + (bz - gz) * .85, MX + 'Spine2'); ana = MX + 'Neck'
    if n[:4] == 'kolU': y = MX + ('Left' if n[-1] == 'L' else 'Right') + 'Shoulder'; kem(y, B['p'] * [.45, 1, 1], MX + 'Spine2'); ana = y
    kem(BN(n), B['p'], ana)
    if n[:4] == 'ayak': kem(MX + ('Left' if n[-1] == 'L' else 'Right') + 'ToeBase', B['p'] * .35 + B['u'] * .65, BN(n))
bpy.ops.object.mode_set(mode='OBJECT'); sr = I.sira

# ---- 5) ağırlık, tüy boyu, yüz biçimleri
gr = [Lo.vertex_groups.new(name=BN(n)) for n in sr]; [Lo.vertex_groups.new(name=MX + n) for n in ('Spine2', 'Neck')]; bs = 0
for wi, ww in W:
    for k in range(wi.shape[1]):
        for q in range(len(wi)):
            if ww[q, k] > .004: gr[wi[q, k]].add([bs + q], float(ww[q, k]), 'ADD')
    bs += len(wi)
Lo.parent = arm; Lo.modifiers.new('Armature', 'ARMATURE').object = arm
j = kd.query(V[:sinir[1]])[1]; tb = np.zeros(len(V))
if m.tel: tb[:sinir[1]] = np.clip(m.tb[j] / m.tb.max(), 0, 1); print('tüy boyu', round(float(m.tb.max()), 4))
u2 = Lo.data.uv_layers.new(name='UV2'); u2.data.foreach_set('uv', np.stack([tb[F.ravel()], np.zeros(F.size)], -1).astype(np.float32).ravel()); Lo.data.uv_layers.active_index = 0
Lo.data.attributes.remove(Lo.data.attributes['parca']); Lo.shape_key_add(name='Basis', from_mix=False); y0 = isim[f'e{m.yuz0}']; YB = np.vstack([q[0] for q in YS]); s0 = sinir[y0]
def bicim(n, dy=None, da=None):
    X = V.copy(); 
    if dy is not None: D = np.vstack([q[0] for q in yuz_sade(dy)]) - YB; X[s0:s0 + len(YB)] += D
    if da is not None:
        X[:sinir[1]] = I.agiz(V[:sinir[1]], da)
        for i, (nn, _) in enumerate(lo):
            if nn != 'govde' and int(nn[1:]) in (m.yuz0 + 6,) or (nn == 'e7' and okti): X[sinir[i]:sinir[i + 1]] = I.agiz(V[sinir[i]:sinir[i + 1]], da)
    k = Lo.shape_key_add(name=n, from_mix=False); k.data.foreach_set('co', X.astype(np.float32).ravel())
BIC = dict(kL5=(dict(kpL=.5), None), kL0=(dict(kpL=0.), None), kR5=(dict(kpR=.5), None), kR0=(dict(kpR=0.), None), gulA=(dict(al=1.), None), gulK=(dict(al=1., kpL=0., kpR=0.), None), bakL=(dict(gx_=.25), None), bakR=(dict(gx_=-.25), None), bakU=(dict(gz_=.2), None), bakD=(dict(gz_=-.2), None),
    ahA=(None, dict(ah=1.5)), ahK=(None, dict(ah=0.)), awG=(None, dict(aw=1.5)), awD=(None, dict(aw=.5)), agY=(None, dict(ag=1.)), agA=(None, dict(ag=-1.)), yan=(None, dict(yn=1.)))
if NE != 'klip':
    for n, (a, b_) in BIC.items(): bicim(n, a, b_)
def yaz(yol, anim): bpy.ops.export_scene.fbx(filepath=yol, use_selection=False, path_mode='RELATIVE', embed_textures=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=anim, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=.4, object_types={'ARMATURE', 'MESH'})
for o in list(sc.objects):
    if o not in (Lo, arm): bpy.data.objects.remove(o, do_unlink=True)
def disa_cevir():
    """Unity yüzün arkasını çizmez: göz küresi ve kapaklar içe bakıyorsa göz görünmez olur (Blender iki yüzü de çizdiği için fark edilmez)."""
    P = Lo.data.polygons
    for i, (nn, _) in enumerate(lo):
        if nn == 'govde': continue
        l = [p for p in P if sinir[i] <= p.vertices[0] < sinir[i + 1]]
        if not l: continue
        M = np.array([V[list(p.vertices)].mean(0) for p in l]); N = np.array([np.cross(V[p.vertices[1]] - V[p.vertices[0]], V[p.vertices[2]] - V[p.vertices[0]]) for p in l])
        d = float((((M - M.mean(0)) * N).sum(1) > 0).mean())
        if d < .3: [p.flip() for p in l]; print('dışa çevrildi', nn, len(l), round(d, 2))
        elif d < .7: print('kararsız', nn, len(l), round(d, 2))
    Lo.data.update()
if NE != 'klip': disa_cevir(); yaz(f'{out}/{ad}.fbx', False)

# ---- 6) klipler: iskelet dosyaları (30 kare/sn) ve yüz eğrileri
def yuz_agirlik(p):
    g_ = lambda k, d=0.: p.get(k, d); al = float(np.clip(g_('al'), 0, 1)); w = {}; kap = []
    for s in 'LR':
        c = float(np.clip(1 - g_('kp' + s, 1.), 0, 1)); kap.append(c); c *= 1 - al; w[f'k{s}5'], w[f'k{s}0'] = (c * 2, 0.) if c <= .5 else (2 - c * 2, c * 2 - 1)
    c = min(kap); w['gulK'] = al * c; w['gulA'] = al * (1 - c); x, z = g_('gx_') / .25, g_('gz_') / .2; w['bakL'], w['bakR'], w['bakU'], w['bakD'] = max(x, 0), max(-x, 0), max(z, 0), max(-z, 0); a = g_('ah', 1.) - 1; w['ahA'], w['ahK'] = max(a, 0) * 2, max(-a, 0); a = g_('aw', 1.) - 1; w['awG'], w['awD'] = max(a, 0) * 2, max(-a, 0) * 2; a = g_('ag'); w['agY'], w['agA'] = max(a, 0), max(-a, 0); w['yan'] = g_('yn'); return [round(min(max(w[n], 0), 1) * 100) for n in BIC]
if NE != 'model':
    KL = dict(idle='idle', walk='walk', run='run', jump='jump', happy='happy', wave='wave', sleep='sleep', dance='o1', dance2='o2', squat='squat'); Yz = dict(bicim=list(BIC), fps=15, klip={}); bpy.data.objects.remove(Lo, do_unlink=True); sc.render.fps = FPS; arm.animation_data_create(); PB = {n: arm.pose.bones[BN(n)] for n in sr}; TUM = [b for b in arm.pose.bones]
    for b in TUM: b.rotation_mode = 'QUATERNION'
    rest = {b.name: np.array(b.bone.matrix_local) for b in TUM}; ters = {n: np.linalg.inv(q) for n, q in rest.items()}; ana_ = {b.name: b.parent.name if b.parent else None for b in TUM}; ic = {b: n for n, b in ((q, BN(q)) for q in sr)}; ozet = {}
    for kl, kn in KL.items():
        dongu = kn in C.DONGU; PZ = C.klip(kim, kn); EK = I.zincir_coz(PZ, FPS, dongu, C.K[C.kim(kim)]['yay']); n = len(PZ); kare = list(range(n)) + ([0] if dongu else []); act = bpy.data.actions.new(kl); arm.animation_data.action = act; veri = {b.name: [] for b in TUM}; son = {}
        hepM = []
        for fr in kare:
            p = PZ[fr]; ez = p.get('ez', 1.); G = I.coz(p | dict(ez=1.), EK[fr]); S = np.diag([ez ** -.5, ez ** -.5, ez, 1.]); o_ = np.array([p.get('x', 0), p.get('y', 0), 0.]) + [0, 0, p.get('z', 0) if not p.get('yerde') else 0]; T1 = np.eye(4); T1[:3, 3] = o_; T0 = np.eye(4); T0[:3, 3] = -o_; Kk = T1 @ S @ T0; M = {}
            for b in TUM:                                     # dünya matrisi = biçim dönüşümü × dinlenme; ezilme kök kemiğin ölçeğinde
                n_ = ic.get(b.name); a = ana_[b.name]
                if n_ == 'kok': M[b.name] = Kk; L = ters[b.name] @ Kk @ rest[b.name]
                else:
                    if n_: Q = np.eye(4); Q[:3, :3], Q[:3, 3] = G[n_]
                    else: Q = np.linalg.inv(Kk) @ M[a]
                    M[b.name] = Kk @ Q; Am = M[a]; L = ters[b.name] @ np.linalg.inv(Am) @ M[b.name] @ rest[b.name]
                t, q, s = Matrix(L).decompose(); s_en = max(abs(x - 1) for x in s) if n_ != 'kok' else 0; assert s_en < .01, (kl, fr, b.name, tuple(s)); q = q if b.name not in son or son[b.name].dot(q) >= 0 else -q; son[b.name] = q; veri[b.name].append((*t, *q, *s))
            hepM.append(M)
        for b, d_ in veri.items():
            d_ = np.array(d_)
            for yol, i0, k in (('location', 0, 3), ('rotation_quaternion', 3, 4), ('scale', 7, 3)):
                if yol == 'scale' and b != 'kok': continue
                for k_ in range(k): fc = act.fcurves.new(f'pose.bones["{b}"].{yol}', index=k_, action_group=b); fc.keyframe_points.add(len(d_) + 1); fc.keyframe_points.foreach_set('co', np.stack([np.r_[-20, np.arange(len(d_))], np.r_[1. if yol == 'scale' or (yol[:3] == 'rot' and k_ == 0) else 0., d_[:, i0 + k_]]], -1).astype(np.float32).ravel()); fc.update()
        for i_ in range(0, len(kare), 5):
            sc.frame_set(i_); sp = [(float(np.linalg.norm(np.array(b.matrix)[:3, 3] - (hepM[i_][b.name] @ rest[b.name])[:3, 3])), b.name) for b in TUM]; assert max(sp)[0] < .002, (kl, i_, sorted(sp)[-4:])
        sc.frame_start, sc.frame_end = 0, len(kare) - 1; sc.frame_set(-20); yaz(f'{out}/{ad}@{kl}.fbx', True); Yz['klip'][kl] = [yuz_agirlik(PZ[f_]) for f_ in kare[::2]]
        if kl in ('walk', 'run'):
            Yk = {s: np.array([(I.taban[s] @ I.coz(p)['ayak' + s][0].T + I.coz(p)['ayak' + s][1])[:, 2].min() for p in PZ]) for s in 'LR'}; ilk = lambda y: float(next(i for i in range(n) if y[i] < .012 and y[i - 1] >= .012) / n) if (y >= .012).any() else 0.; ozet[kl] = [round(ilk(Yk[s]), 2) for s in 'LR'] + [round(n / FPS, 3)]
    zk = C.K[C.kim(kim)]['zip']; tz = .10 + np.cumsum([0] + [q for q, _ in zk]); Yz['zipla'] = [round(float(tz[2]), 3), round(float(tz[4]), 3)]; Yz['temas'] = {k: v[:2] for k, v in ozet.items()}
    json.dump(Yz, open(f'{out}/{ad}_yuz.json', 'w'), separators=(',', ':')); print('TEMAS', ad, ozet)
print('BİTTİ', ad, {f: os.path.getsize(f'{out}/{f}') // 1024 for f in sorted(os.listdir(out)) if not f.endswith('.meta')})
