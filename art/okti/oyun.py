"""Oyun ağı: yüksek modelden sade ağ + 2048 renk/normal dokusu, bugünkü Mixamo iskeletine bağlanır, FBX yazar.
python oyun.py kisa|uzun <önbellek klasörü> <çıktı klasörü> <ad>
Dokunun üst şeridi (v > 0,875) vantuz, göz, dudak ve kapak karelerine ayrılmıştır; bunlar pişirilmez, doğrudan çizilir."""
import sys, os, math, pickle, numpy as np, bpy, bmesh
from mathutils import Vector
from PIL import Image
from scipy.spatial import cKDTree
from sdf import normals
from deri import sucker_mesh, place, nearest, C, mix, smooth, palet
from parcalar import eye, eye_color, lips, lid, grid, siphon

name, cache, out, ad = sys.argv[1:5]; TEX, V0, TRI = 2048, .875, 11560 if 'sakal' in name else 13000
KOK = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..')); z = np.load(f'{cache}/{name}.npz'); p = pickle.load(open(f'{cache}/{name}.pkl', 'rb')); F, L, sp = p['F'], p['L'], p['sp']
palet(sp); lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4); os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene


def mesh(n, v, f, col=None):
    me = bpy.data.meshes.new(n); v = np.asarray(v, np.float32); f = np.asarray(f, np.int32); k = len(f); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel()); me.loops.add(k * 3); me.loops.foreach_set('vertex_index', f.ravel())
    me.polygons.add(k); me.polygons.foreach_set('loop_start', np.arange(0, k * 3, 3, dtype=np.int32)); me.polygons.foreach_set('loop_total', np.full(k, 3, np.int32)); me.polygons.foreach_set('use_smooth', np.ones(k, bool)); me.update()
    if col is not None: me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.c_[lin(col), np.ones(len(v))].astype(np.float32).ravel())
    o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); return o


def only(*os_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in os_: o.select_set(True)
    bpy.context.view_layer.objects.active = os_[-1]


# ---- 1) gövdenin sade ağı: yarısı indirgenir, aynalanmaz (deri dokusu iki yanda farklı)
G = F; step = 2; H = type(F).__new__(type(F)); H.lo, H.h, H.d = F.lo, F.h * step, F.d[::step, ::step, ::step]; v, f = H.mesh(); lo = mesh('okti', v, f); only(lo)
m = lo.modifiers.new('d', 'DECIMATE'); m.ratio = TRI / len(f); m.use_symmetry = True; m.symmetry_axis = 'X'; bpy.ops.object.modifier_apply(modifier='d')
v = np.array([q.co for q in lo.data.vertices]); ht = cKDTree(z['v'])
E0 = np.array([q.vertices[:] for q in lo.data.edges]); d0 = np.bincount(E0.ravel(), minlength=len(v))[:, None]
for it in range(6):
    if it < 4: A = np.zeros_like(v); np.add.at(A, E0[:, 0], v[E0[:, 1]]); np.add.at(A, E0[:, 1], v[E0[:, 0]]); v = v + .45 * (A / np.maximum(d0, 1) - v)
    e = F.h; g = np.stack([F.sample(v + o * e) - F.sample(v - o * e) for o in np.eye(3)], 1); g /= np.linalg.norm(g, axis=1)[:, None] + 1e-9; v = v - g * F.sample(v)[:, None]
lo.data.vertices.foreach_set('co', v.astype(np.float32).ravel()); lo.data.update()
# kıvrılan baş kolları ve başparmak ayrı açılır: tek seferde açılınca kendi arkasındaki derinin üstüne biniyor (mantoda leylak leke)
cen = np.array([q.center for q in lo.data.polygons]); gi, gu, _, gd = nearest(cen, L); ln = np.array([q.name for q in L])[gi]; grp = np.where((np.char.startswith(ln, 'head') & (gu > .30) & (gd < .006)) | (np.char.startswith(ln, 'thumb') & (gu > .25)), gi + 1, 0)
lo.data.uv_layers.new(name='uv')
for g_ in np.unique(grp):
    lo.data.polygons.foreach_set('select', grp == g_); lo.data.update(); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_mode(type='FACE'); bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=.004, area_weight=.3); bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale(); bpy.ops.uv.pack_islands(rotate=True, margin=.004); bpy.ops.object.mode_set(mode='OBJECT')
uv = lo.data.uv_layers.active.data; a = np.zeros(len(uv) * 2, np.float32); uv.foreach_get('uv', a); a = a.reshape(-1, 2); a = (a - a.min(0)) / (a.max(0) - a.min(0)); a[:, 0] = .003 + a[:, 0] * .994; a[:, 1] = .003 + a[:, 1] * (V0 - .010); uv.foreach_set('uv', a.ravel())
lo.data.polygons.foreach_set('use_smooth', np.ones(len(lo.data.polygons), bool)); nb = len(lo.data.vertices)

# ---- 2) pişirme
bpy.ops.preferences.addon_enable(module='cycles'); pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'METAL'; pr.get_devices(); [setattr(x, 'use', x.type == 'METAL') for x in pr.devices]
sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; hi = mesh('hi', z['v'], z['f'], z['c'])
mh = bpy.data.materials.new('hi'); mh.use_nodes = True; nt = mh.node_tree; ca = nt.nodes.new('ShaderNodeVertexColor'); ca.layer_name = 'c'; em = nt.nodes.new('ShaderNodeEmission'); nt.links.new(ca.outputs[0], em.inputs[0]); nt.links.new(em.outputs[0], nt.nodes['Material Output'].inputs[0]); hi.data.materials.append(mh)
ml = bpy.data.materials.new('okti'); ml.use_nodes = True; lo.data.materials.append(ml); tn = ml.node_tree.nodes.new('ShaderNodeTexImage'); ml.node_tree.nodes.active = tn


def bake(kind, samples, sel=True):
    im = bpy.data.images.new(kind, TEX, TEX, float_buffer=True, alpha=False); im.colorspace_settings.name = 'Non-Color'; tn.image = im; sc.cycles.samples = samples; b = sc.render.bake; b.use_selected_to_active = sel; b.cage_extrusion = .009; b.max_ray_distance = .020; b.margin = 10
    only(*((hi, lo) if sel else (lo,))); bpy.ops.object.bake(type=kind, use_clear=True); x = np.zeros(TEX * TEX * 4, np.float32); im.pixels.foreach_get(x); return x.reshape(TEX, TEX, 4)[..., :3].copy()


em_ = bake('EMIT', 4); col = np.where(em_ <= .0031308, em_ * 12.92, 1.055 * np.maximum(em_, 1e-6) ** (1 / 2.4) - .055); nor = bake('NORMAL', 4)
from scipy.ndimage import distance_transform_edt
pos = bake('POSITION', 1, False); dolu = np.abs(pos).sum(-1) > 1e-6; dd, ji = ht.query(pos[dolu], workers=-1); hc = z['c'][ji]; old = col[dolu]; bad = ((em_[dolu].sum(-1) < 1e-3) | (np.abs(old - hc).max(1) > .16)) & (dd < .02)
q_ = a.reshape(-1, 3, 2).mean(1); q_ = pos[(q_[:, 1] * TEX).astype(int), (q_[:, 0] * TEX).astype(int)]; tri = np.array([p_.center for p_ in lo.data.polygons]); print('üst üste binen yüz', int((np.linalg.norm(q_ - tri, axis=1) > .02).sum()), '/', len(tri), flush=True)
old[bad] = hc[bad]; col[dolu] = old; em_[dolu] = np.maximum(em_[dolu], 2e-3); print('ışın kaçağı', int(bad.sum()), 'konum', pos[dolu].min(0).round(2), pos[dolu].max(0).round(2), flush=True)      # yan parçaya çarpan ya da ıskalayan ışınlar: en yakın yüksek köşenin rengi
miss = em_.sum(-1) < 1e-3; ix = distance_transform_edt(miss, return_distances=False, return_indices=True); near_ = miss; print('pişmeyen', int(near_.sum()), flush=True)
col[near_] = col[ix[0][near_], ix[1][near_]]; nor[near_] = nor[ix[0][near_], ix[1][near_]]

# ---- 3) parçalar + kareler
T = {'vantuz': (0, 256), 'goz': (256, 256), 'dudak': (512, 512), 'kapak': (1024, 128), 'agiz': (1152, 64), 'sifon': (1216, 128), 'alt': (1344, 64)}; y0 = int(V0 * TEX)


def to_tile(uv, k, pad=6): x, w = T[k]; return np.c_[(x + pad + uv[:, 0] * (w - 2 * pad)) / TEX, (y0 + pad + uv[:, 1] * (256 - 2 * pad)) / TEX]


def tile(k, pad=6):
    x, w = T[k]; gx, gy = np.meshgrid((np.arange(w) + .5 - pad) / (w - 2 * pad), (np.arange(256) + .5 - pad) / (256 - 2 * pad)); return gx, gy, (slice(y0, y0 + 256), slice(x, x + w))


gx, gy, s = tile('vantuz'); dx, dy = (gx - .5) / .48 * 1.02, (gy - .5) / .48 * 1.02; rr = np.hypot(dx, dy); an = np.arctan2(dy, dx)
from deri import PROF
pr_, pz = np.array(PROF[::-1]).T; hz = np.interp(rr, pr_, pz); q = mix(C['vantuz'], C['vantuz2'], smooth(.78, .48, rr)); q = mix(q, C['cukur'], smooth(.50, .20, rr)); q = mix(q, C['vantuz2'], .7 * smooth(.92, 1.02, rr)); q = q * (1 - .07 * (.5 + .5 * np.cos(an * 14)) * smooth(.45, .60, rr) * smooth(.92, .80, rr))[..., None]; col[s] = q
sl = np.interp(rr, *np.array([(0, .1), (.36, .5), (.6, .75), (.72, .2), (.84, -.35), (1, -.9), (1.1, -.9)]).T) * .75; nn = np.stack([-sl * np.cos(an), -sl * np.sin(an), np.ones_like(sl)], -1); fl = np.array([.5, .5, 1.])
# küçük vantuzun oyun ağı zaten çukur: normal haritası yalnız kenar yuvarlaklığını ekler (yarı güçte)
nn[..., :2] *= .45; nor[s] = nn / np.linalg.norm(nn, axis=-1, keepdims=True) * .5 + .5
gx, gy, s = tile('goz'); kx, ky = (gx - .5) / .96, (gy - .5) / .96; k_ = np.hypot(kx, ky); P = np.clip(k_ / .5 * 1.75, 0, 3); t_ = np.arctan2(ky, kx); qd = np.stack([np.sin(P) * np.cos(t_), np.sin(P) * np.sin(t_), np.cos(P)], -1)
col[s] = eye_color(qd.reshape(-1, 3), 1, sp['eye']['bebek'], sp['eye']['iris']).reshape(gx.shape + (3,)); nor[s] = fl
(lv, luv, lf, lc), _ = lips(sp, p['ly'], 512, 256); gx, gy, s = tile('dudak'); lc = lc.reshape(256, 512, 3); col[s] = lc[(np.clip(gy, 0, 1) * 255).astype(int), (np.mod(gx, 1) * 511).astype(int)]; nor[s] = fl
gx, gy, s = tile('kapak'); from deri import hexc
q = mix(mix(C['orta'], C['ust'], .35), mix(C['orta'], C['ust'], .15), gy); col[s] = mix(q, C['leke'], .30 * smooth(.07, .0, gy)); nor[s] = fl
_, _, s = tile('alt'); col[s] = mix(C['orta'], C['alt'], .55); nor[s] = fl
_, _, s = tile('agiz'); col[s] = C['agiz']; nor[s] = fl
_, _, _, cs = siphon(sp, 4); cs = cs.reshape(-1, 4, 3)[:, 0]; gx, gy, s = tile('sifon'); col[s] = np.stack([np.interp(gy, np.linspace(0, 1, len(cs)), cs[:, k]) for k in range(3)], -1); nor[s] = fl
V, Fc, UV = [], [], []; own = []; n0 = 0       # köşe başına uv (parçalar), sahip: ('govde', kol noktası) ya da kemik adı


def add(v, f, uv, bone):
    """uv: köşe başına (n,2) ya da yüz köşesi başına (m,3,2)."""
    global n0; V.append(v); Fc.append(f + n0); UV.append(uv if uv.ndim == 3 else uv[f]); own.extend(bone if isinstance(bone, list) else [bone] * len(v)); n0 += len(v)


LOW = [(14, [PROF[0], PROF[2], PROF[4], PROF[6], PROF[7]]), (10, [PROF[0], (.96, .28), (.58, .16), (.0, -.12)]), (8, [(1.0, -.25), (.86, .32), (.0, -.02)])]
for lv_, (seg, rings) in enumerate(LOW):
    R = [s for s in p['sk'] if (0 if s[2] > (.0288 if name == 'kisa_sakal' else .0230 if 'sakal' in name else .027) else 1 if s[2] > .0145 else 2) == lv_]
    if R: sm = sucker_mesh(seg, rings); v, uv_, f, o = place(sm, R); add(v, f, to_tile(uv_, 'vantuz'), [('yuzey', R[i][0] - R[i][1] * R[i][2] * .3) for i in o])
for sd, nm in ((1, 'L'), (-1, 'R')):
    v, uv_, f, q, e = eye(sp, sd, 28, 11); add(v, f[:, ::-1], to_tile(uv_, 'goz'), 'mixamorig:Head')
    v, _, f, _ = lid(sp, sd, 17, 9); g_ = np.stack(np.meshgrid(np.linspace(0, 1, 17), np.linspace(0, 1, 9)), -1).reshape(-1, 2); add(v, f, to_tile(g_, 'kapak'), 'OktiKapak' + nm)
    v, _, f, _ = lid(sp, sd, 13, 7, True); g_ = np.stack(np.meshgrid(np.linspace(0, 1, 13), np.linspace(.35, 1, 7)), -1).reshape(-1, 2); add(v, f[:, ::-1], to_tile(g_, 'alt'), 'mixamorig:Head')
(v, uv_, f, _), (bv, bf, _) = lips(sp, p['ly'], 32, 12); lu = uv_[f]; w = lu[..., 0].max(1) - lu[..., 0].min(1) > .5; lu[w] = np.where(lu[w] < [[.5, -1]], lu[w] + [1, 0], lu[w])
add(v, f, to_tile(lu.reshape(-1, 2), 'dudak').reshape(-1, 3, 2), 'OktiAgiz'); add(bv, bf, to_tile(np.full((len(bv), 2), .5), 'agiz'), 'OktiAgiz')
v, uv_, f, _ = siphon(sp, 16); uv_[:, 0] = .5; add(v, f, to_tile(uv_, 'sifon'), 'mixamorig:Head')
PV, PF, PU = np.vstack(V), np.vstack(Fc), np.vstack(UV); parts = mesh('parca', PV, PF); ul = parts.data.uv_layers.new(name=lo.data.uv_layers.active.name); ul.data.foreach_set('uv', PU.astype(np.float32).reshape(-1)); parts.data.materials.append(ml)
# parça yüzleri dışa baksın
only(parts); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.object.mode_set(mode='OBJECT')
hi.hide_render = True; ao = bake('AO', 24, False)[..., :1]; ao = np.clip(ao, 0, 1); bm = np.zeros((TEX, TEX), bool); bm[:y0] = True; col = np.where(bm[..., None], col * mix(np.array([.66, .70, .90]), np.ones(3), smooth(.05, .85, ao[..., 0])), col)
for x, nm, sub in ((col, 'basecolor', 1), (nor, 'normal', 1)): Image.fromarray((np.clip(x[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{ad}_{nm}.' + ('jpg' if nm == 'basecolor' else 'png'), quality=93)
bpy.data.objects.remove(hi)

# ---- 4) iskelet + ağırlık
bpy.ops.import_scene.fbx(filepath=f"{KOK}/Assets/_Pofi/Resources/Pets/pet_13_{sp['stage']}/pet_13_{sp['stage']}.fbx") if not os.environ.get('OKTI_ISKELET') else bpy.ops.import_scene.fbx(filepath=os.environ['OKTI_ISKELET'].replace('*', sp['stage']))
arm = next(o for o in sc.objects if o.type == 'ARMATURE'); [bpy.data.objects.remove(o) for o in list(sc.objects) if o.type == 'MESH' and o not in (lo, parts)]
hd = {b.name: np.array(b.head_local) for b in arm.data.bones}; only(arm); bpy.ops.object.mode_set(mode='EDIT'); eb = arm.data.edit_bones; HA = {}


def bone(n, a, b, par):
    if n in eb: eb.remove(eb[n])
    x = eb.new(n); x.head = Vector(a); x.tail = Vector(b); x.parent = eb[par]; x.use_connect = False; return n


for l in L:
    if l.name.startswith('head'):
        k = l.name[4]; sd = l.name[-1]; ns = []; sak = int(k) > 1; cut = [int(q * (len(l.c) - 1)) for q in ((.22, .56, 1.) if sak else (.26, .50, .74, 1.))]
        for i in range(len(cut) - 1): ns.append(bone(f'OktiKol{"On" if k == "0" else "Arka" if k == "1" else "Sakal" + str(int(k) - 1)}{sd}{i + 1}', l.c[cut[i]], l.c[cut[i + 1]], ns[-1] if ns else 'mixamorig:Head'))
        HA[l.name] = ns
for sd, s_ in (('L', 1), ('R', -1)): e = eye(sp, s_, 4, 3)[4]; bone('OktiKapak' + sd, e['c'], e['c'] + e['rt'] * .05, 'mixamorig:Head')
bone('OktiAgiz', [0, p['ly'] + .02, sp['lip']['c'][2]], [0, p['ly'] - .05, sp['lip']['c'][2]], 'mixamorig:Head'); bpy.ops.object.mode_set(mode='OBJECT')
bones = [b.name for b in arm.data.bones]; bi = {n: i for i, n in enumerate(bones)}


def weights(v):
    W = np.zeros((len(v), len(bones))); idx, u, w, dist = nearest(v, L); Pf = type(F).__new__(type(F)); Pf.lo, Pf.h, Pf.d = F.lo, F.h, F.part; body = smooth(.2, .8, Pf.sample(v)); nm = np.array([l.name for l in L])[idx]
    # gövde: omurga boyunca
    sp_ = ['Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head']; zs = np.array([hd['mixamorig:' + b][2] for b in sp_]); x = np.clip(np.interp(v[:, 2], zs + .02, np.arange(6)), 0, 4.0); TW = np.zeros_like(W)
    for i, b in enumerate(sp_): TW[:, bi['mixamorig:' + b]] = np.clip(1 - np.abs(x - i), 0, 1)
    for i, l in enumerate(L):
        sd = 'Left' if l.name[-1] == 'L' else 'Right'; M = idx == i
        if not M.any(): continue
        near = smooth(.05, .0, dist[M])[:, None]; U = u[M]; LW = np.zeros((M.sum(), len(bones)))

        def chain(ns, js, blend):
            s_ = [smooth(j - b, j + b, U) for j, b in zip(js, blend)] + [np.zeros(len(U))]; prev = np.ones(len(U))
            for n, a, b in zip(ns, s_, s_[1:]): LW[:, bi[n]] += a - np.minimum(a, b)
            return s_[0][:, None]
        jt = lambda n: np.argmin(np.linalg.norm(l.c - hd['mixamorig:' + sd + n], axis=1)) / (len(l.c) - 1)
        if l.name.startswith('arm'): r = chain(['mixamorig:' + sd + n for n in ('Shoulder', 'Arm', 'ForeArm', 'Hand')], [.12, jt('Arm'), jt('ForeArm'), jt('Hand')], [.12, .08, .07, .06]); base = TW[M]
        elif l.name.startswith('thumb'): r = np.ones((M.sum(), 1)); LW[:, bi['mixamorig:' + sd + 'Hand']] = 1; base = TW[M]
        elif l.name.startswith('leg'): 
            # bilekten aşağısı yükseklikle ayağa, önü parmağa: topuk ve taban ayakla tek parça döner
            r = chain(['mixamorig:' + sd + n for n in ('UpLeg', 'Leg')], [.06, jt('Leg')], [.12, .11]); base = TW[M]; ay, pa = 'mixamorig:' + sd + 'Foot', 'mixamorig:' + sd + 'ToeBase'; zf = hd[ay][2]
            foot = smooth(zf + .055, zf - .025, v[M][:, 2]); toe = foot * smooth(hd[pa][1] + .035, hd[pa][1] - .035, v[M][:, 1]) * .8; LW *= (1 - foot)[:, None]; LW[:, bi[ay]] = foot - toe; LW[:, bi[pa]] = toe
        else: r = chain(HA[l.name], [.30, .52, .74][:3] if len(HA[l.name]) == 3 else [.26, .58], [.16, .10, .10] if len(HA[l.name]) == 3 else [.16, .14]); base = np.zeros((M.sum(), len(bones))); base[:, bi['mixamorig:Head']] = 1
        if not l.name.startswith('head'):
            near = np.maximum(smooth(.07, .0, dist[M]), foot)[:, None] if l.name.startswith('leg') else near; W[M] = LW * near + base * (1 - LW.sum(1, keepdims=True) * near)
        else: W[M] = LW * near + base * (1 - LW.sum(1, keepdims=True) * near)
    h = np.zeros(len(bones)); h[bi['mixamorig:Head']] = 1; hm = np.char.startswith(nm, 'head'); W = np.where(hm[:, None], W, W * body[:, None] + h * (1 - body[:, None])); under = hm & (body > .5); W[under] = TW[under]
    return W


lv = np.array([q.co for q in lo.data.vertices]); W = weights(lv); E = np.array([e.vertices[:] for e in lo.data.edges]); deg = np.bincount(E.ravel(), minlength=len(lv))[:, None]
for _ in range(5): A = np.zeros_like(W); np.add.at(A, E[:, 0], W[E[:, 1]]); np.add.at(A, E[:, 1], W[E[:, 0]]); W = .5 * W + .5 * A / deg
kd = cKDTree(lv); PW = np.zeros((len(PV), len(bones)))
for i, o in enumerate(own):
    if isinstance(o, str): PW[i, bi[o]] = 1
sfi = [i for i, o in enumerate(own) if not isinstance(o, str)]; _, j = kd.query(np.array([own[i][1] for i in sfi])); PW[sfi] = W[j]
only(parts, lo); bpy.ops.object.join(); W = np.vstack([W, PW]); k = np.argsort(-W, 1)[:, 4:]; np.put_along_axis(W, k, 0, 1); W[W < .01] = 0; W /= W.sum(1, keepdims=True)
for b in range(len(bones)):
    ix = np.nonzero(W[:, b])[0]
    if len(ix):
        g_ = lo.vertex_groups.new(name=bones[b])
        for i in ix: g_.add([int(i)], float(W[i, b]), 'REPLACE')
lo.parent = arm; md = lo.modifiers.new('a', 'ARMATURE'); md.object = arm; lo.name = 'okti'
print(name, 'üçgen', len(lo.data.polygons), 'köşe', len(lo.data.vertices), 'parça üçgeni', len(PF), flush=True)
bpy.ops.export_scene.fbx(filepath=f'{out}/{ad}.fbx', use_selection=False, path_mode='RELATIVE', embed_textures=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False)
