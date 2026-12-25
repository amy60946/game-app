"""Gerçekçi arkadaş → oyun modeli (25 Aralık 2026): tek ağ + 2048 doku + Mixamo adlı iskelet + yüz biçimleri + 10 klip. Klip sayıları ve iskelet çözümü
eski modelle aynı (klipler.py, iskelet.py), beden art/gercekci/model/<ad>.py'den (yontu + pişirme) gelir: önce orada `… <klasör> oyun`.
  python -B art/arkadas/gercek.py <karakter> <model adı> <…_oyun.npz> <çıktı kökü> [model|klip]
UV2.x = parlaklık (0 deri, 0,6 ıslak ağız, 1 göz): oyunda Pofi/Toon `_Skin` okur. Ağız ağda kesilir: üst ve alt dudak ayrı, içinde damak, dil."""
import sys, os, json, numpy as np, bpy, bmesh
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import klipler as C; from iskelet import Iskelet, R3; from mathutils import Matrix; from scipy.spatial import cKDTree; from scipy.ndimage import distance_transform_edt, gaussian_filter; from scipy.sparse import csr_matrix, diags; from PIL import Image
from types import SimpleNamespace as NS
kim, ad, veri, kok = sys.argv[1:5]; NE = sys.argv[5] if len(sys.argv) > 5 else ''; out = f'{kok}/{ad}'; os.makedirs(out, exist_ok=True); FPS = 30; okti = False
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; Z_ = np.load(veri)
KEMIK = dict(kalca='Hips', bel='Spine', gogus='Spine1', bas='Head') | {a + s: y + b for s, y in (('L', 'Left'), ('R', 'Right')) for a, b in (('kolU', 'Arm'), ('kolA', 'ForeArm'), ('el', 'Hand'), ('bacU', 'UpLeg'), ('bacA', 'Leg'), ('ayak', 'Foot'))}
BN = lambda n: 'mixamorig:' + KEMIK[n] if n in KEMIK else 'kok' if n == 'kok' else 'ek_' + n
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def only(*o):
    bpy.ops.object.select_all(action='DESELECT')
    for q in o: q.select_set(True)
    bpy.context.view_layer.objects.active = o[-1]
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def ag(n, v, f):
    me = bpy.data.meshes.new(n); me.from_pydata(np.asarray(v, float).tolist(), [], np.asarray(f, int).tolist()); me.update(); o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); return o
def birim(x): return x / np.linalg.norm(x, axis=-1, keepdims=True)

# ---- 1) karakterin ölçüleri
AY = dict(seki=dict(kol=[(.140, .015, .985), (.305, .015, .800), (.385, -.140, .650), (.420, -.22, .520)], bac=[(.110, .02, .560), (.180, -.035, .310), (.172, .020, .095), (.185, -.15, .035)], boyun=1.14, kalca=.60,
    bas0=(1.150, 1.215), agiz=dict(orta=.06, tm=1.10, zm=lambda t: 1.262 + .062 * np.clip(t / 1.18, 0, 1.2) ** 2.4 - .010 * np.exp(-(t / .22) ** 2), aci=23., ic=-.085)))[kim]
v0, f0, uv0 = Z_['v'].astype(float), Z_['f'], Z_['uv'].astype(float); GOZ, GR, gd, gw, gu = Z_['goz'], float(Z_['gr']), Z_['gd'], Z_['gw'], Z_['gu']; KUY = Z_['kuy']

# ---- 2) iskelet ve ağırlık: kemik boyunca ısı yayılımı, baş ve göz çevresi tek kemikte
class Isk(Iskelet):
    def __init__(s, ad, q, v, f):
        s.ad, s.m = ad, NS(v=v, f=f, donus=lambda x: np.asarray(x, float)); B = s.B = {}; s.sira = []; s.ayna = np.array([-1, 1, 1.]); s.Z = {}
        def ekle(n, ana, a, b): B[n] = dict(ana=ana, p=np.array(a, float), u=np.array(b, float)); s.sira.append(n)
        zk, zb = q['kalca'], q['boyun']; zg = zk + (zb - zk) * .52; P = lambda z: (0, .02, z)
        ekle('kok', None, (0, 0, 0), P(zk)); ekle('kalca', 'kok', P(zk), P((zk + zg) / 2)); ekle('bel', 'kalca', P((zk + zg) / 2), P(zg)); ekle('gogus', 'bel', P(zg), P(zb - .02)); ekle('bas', 'gogus', P(zb - .02), P(1.6))
        for sd, sg in (('L', 1), ('R', -1)):
            k, b = [np.array(q[n]) * [sg, 1, 1] for n in ('kol', 'bac')]
            for i, n in enumerate(('kolU', 'kolA', 'el')): ekle(n + sd, 'gogus' if i == 0 else ('kolU', 'kolA')[i - 1] + sd, k[i], k[i + 1])
            for i, n in enumerate(('bacU', 'bacA', 'ayak')): ekle(n + sd, 'kalca' if i == 0 else ('bacU', 'bacA')[i - 1] + sd, b[i], b[i + 1])
        L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(KUY[:, :3], axis=0), axis=1))]; p = np.stack([np.interp(np.linspace(.04, 1, 6) * L[-1], L, KUY[:, i]) for i in range(3)], -1); s.Z['kuyruk'] = [f'kuyruk{i}' for i in range(5)]
        for i in range(5): ekle(f'kuyruk{i}', 'kalca' if i == 0 else f'kuyruk{i - 1}', p[i], p[i + 1])
        s.no = {n: i for i, n in enumerate(s.sira)}; s.W = s.isi(v, f, q)
        i = np.argsort(-s.W, 1)[:, :4]; w = np.take_along_axis(s.W, i, 1); s.wi, s.ww = i, w / w.sum(1, keepdims=True); s.taban = {}
        for sd in 'LR': w = s.W[:, s.no['ayak' + sd]] > .4; q_ = v[w]; s.taban[sd] = q_[q_[:, 2] < .05][::5] - [0, 0, max(0, q_[:, 2].min())]
        s.kuy = [(lambda x: x[::max(1, len(x) // 150)])(v[np.argmax(s.W, 1) == s.no[n]]) for n in s.Z['kuyruk']]

    def isi(s, v, f, q):
        o = ag('isi', v, f); a = bpy.data.objects.new('isi_k', bpy.data.armatures.new('isi_k')); sc.collection.objects.link(a); only(a); bpy.ops.object.mode_set(mode='EDIT')
        for n in s.sira[1:]: b = a.data.edit_bones.new(n); b.head, b.tail = s.B[n]['p'], s.B[n]['u']; b.parent = a.data.edit_bones.get(s.B[n]['ana'])
        bpy.ops.object.mode_set(mode='OBJECT'); only(o, a); bpy.ops.object.parent_set(type='ARMATURE_AUTO'); W = np.zeros((len(v), len(s.sira))); ad_ = [g.name for g in o.vertex_groups]
        for x in o.data.vertices:
            for g in x.groups: W[x.index, s.no[ad_[g.group]]] = g.weight
        bos = W.sum(1) < 1e-4; print('ısı', 'boş köşe', int(bos.sum()))
        if bos.any(): W[bos] = W[~bos][cKDTree(v[~bos]).query(v[bos])[1]]
        k = smooth(*q['bas0'], v[:, 2] + .25 * np.minimum(v[:, 1] + .10, 0))[:, None]; B = np.zeros_like(W); B[:, s.no['bas']] = 1; W = W / W.sum(1, keepdims=True); W = W * (1 - k) + B * k      # çene altı da başla döner
        e = np.vstack([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]); A = csr_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v),) * 2); A = A + A.T; A = diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
        for _ in range(12): W = .5 * W + .5 * (A @ W)
        bpy.data.objects.remove(o, do_unlink=True); bpy.data.objects.remove(a, do_unlink=True); return W / W.sum(1, keepdims=True)


# ---- 3) ağız: ağ dudak çizgisinden kesilir
A_ = AY['agiz']; TM, zm = A_['tm'], A_['zm']; aci = lambda p: np.arctan2(np.abs(p[..., 0]), -(p[..., 1] - A_['orta'])); FF = lambda p: p[..., 2] - zm(aci(p))
I = Isk(kim, AY, v0, f0)
bm = bmesh.new(); ul = bm.loops.layers.uv.new('UVMap'); ko = bm.verts.layers.int.new('kaynak'); kt = bm.verts.layers.float.new('pay'); V_ = [bm.verts.new(p) for p in v0]
for i, x in enumerate(V_): x[ko] = i + 1
for t, q in zip(f0, uv0):
    g = bm.faces.new([V_[i] for i in t]); g.smooth = True
    for l, w in zip(g.loops, q): l[ul].uv = w
bm.verts.index_update(); on_ = lambda p: p[1] < -.02 and abs(FF(np.array(p))) < .09
kes = set()
for x in bm.verts:                                                    # çizgiye çok yakın köşe çizgiye oturur (kıymık üçgen olmasın)
    p = np.array(x.co)
    if on_(p) and aci(p) < TM and abs(FF(p)) < .22 * min(e.calc_length() for e in x.link_edges): x.co.z -= FF(p); kes.add(x)
for e in list(bm.edges):
    a, b = e.verts
    if a in kes or b in kes: continue
    pa, pb = np.array(a.co), np.array(b.co)
    if not (on_(pa) and on_(pb)): continue
    fa, fb = FF(pa), FF(pb)
    if fa * fb >= 0: continue
    t0, t1 = 0., 1.
    for _ in range(24): t = (t0 + t1) / 2; t0, t1 = (t, t1) if FF(pa + (pb - pa) * t) * fa > 0 else (t0, t)
    if aci(pa + (pb - pa) * t) >= TM: continue
    _, y = bmesh.utils.edge_split(e, a, t); y[ko] = 0; kes.add(y)
bmesh.ops.connect_verts(bm, verts=list(kes)); bmesh.ops.triangulate(bm, faces=[g for g in bm.faces if len(g.verts) > 3])
yan_ = lambda g: FF(np.array(g.calc_center_median())); ce = [e for e in bm.edges if e.verts[0] in kes and e.verts[1] in kes and len(e.link_faces) == 2 and yan_(e.link_faces[0]) * yan_(e.link_faces[1]) < 0]
kom = {}                                                              # en uzun kesintisiz zincir
for e in ce: [kom.setdefault(x, []).append(e.other_vert(x)) for x in e.verts]
uc = [x for x in kom if len(kom[x]) == 1]; print('ağız: kesik kenar', len(ce), 'uç', [np.round(x.co, 3).tolist() for x in uc], 'çatal', sum(len(q) > 2 for q in kom.values()))
def yuru(b):
    z, o = [b], None
    while True:
        n = [x for x in kom[z[-1]] if x is not o and x not in z]
        if not n: return z
        o = z[-1]; z.append(n[0])
zin = max((yuru(x) for x in uc), key=len); zin = zin if zin[0].co.x > 0 else zin[::-1]; DU = np.array([x.co for x in zin]); zs = set(zin); ce = [e for e in ce if e.verts[0] in zs and e.verts[1] in zs]; print('dudak zinciri', len(zin), np.round(DU[[0, len(DU) // 2, -1]], 3).tolist())
y_ = DU.copy()
for _ in range(14): y_[1:-1] = .5 * y_[1:-1] + .25 * (y_[:-2] + y_[2:])
r_ = np.hypot(y_[:, 0], y_[:, 1] - A_['orta']); a_ = np.arctan2(DU[:, 0], -(DU[:, 1] - A_['orta'])); DU = np.stack([np.sin(a_) * r_, A_['orta'] - np.cos(a_) * r_, zm(np.abs(a_))], -1)      # derinlik yumuşar, çizgi tam eğride
for x, p in zip(zin, DU): x.co = p
bmesh.ops.split_edges(bm, edges=ce); bm.verts.index_update(); bm.faces.ensure_lookup_table(); bm.verts.ensure_lookup_table()
v1 = np.array([x.co for x in bm.verts]); f1 = np.array([[x.index for x in g.verts] for g in bm.faces]); uv1 = np.array([[l[ul].uv[:] for l in g.loops] for g in bm.faces]); alt1 = np.zeros(len(v1), bool)      # alt1: ağız çizgisinin altında kalan köşe
fs = FF(v1[f1].mean(1)) < 0; say_ = np.zeros((len(v1), 2)); np.add.at(say_[:, 0], f1.ravel(), np.repeat(fs, 3)); np.add.at(say_[:, 1], f1.ravel(), 1); alt1 = say_[:, 0] > say_[:, 1] * .5; W1 = I.W[cKDTree(v0).query(v1)[1]]; bm.free()

# ---- 4a) parçalar: göz, kapaklar, damak + dil. Her parça: köşe, üçgen, köşe UV'si, parlaklık; doku kutuları piksel (2048)
TX = 2048; KG = (1904, 144, 132); KK = {'ust': (1780, 300, 256, 236), 'alt': (1780, 546, 256, 140), 'damak': (1780, 696, 256, 128), 'dil': (1780, 834, 256, 160)}
def izgara(nu, nv): i, j = np.meshgrid(np.arange(nv - 1), np.arange(nu - 1), indexing='ij'); a = (i * nu + j).ravel(); return np.vstack([np.c_[a, a + nu, a + 1], np.c_[a + 1, a + nu, a + nu + 1]])
def kutu_uv(k, u, w): x, y, a, b = KK[k]; return np.stack([(x + 3 + u * (a - 6)) / TX, (y + 3 + w * (b - 6)) / TX], -1)
TH = np.r_[.16, .32, .48, .64, .82, 1.02, 1.30, 1.70]; NG = 28; TS = np.tan(TH[-1] / 2)
def goz(sd, bak=(0, 0)):
    a = np.arange(NG) / NG * 2 * np.pi; y = np.vstack([[0, 0, 1.]] + [np.stack([np.sin(t) * np.cos(a), np.sin(t) * np.sin(a), np.full(NG, np.cos(t))], -1) for t in TH]); r = np.tan(np.arccos(np.clip(y[:, 2], -1, 1)) / 2) / TS; k = np.maximum(np.hypot(y[:, 0], y[:, 1]), 1e-9); uv = np.stack([(KG[0] + KG[2] * r * y[:, 0] / k) / TX, (KG[1] + KG[2] * r * y[:, 1] / k) / TX], -1)
    f = [[0, 1 + j, 1 + (j + 1) % NG] for j in range(NG)]
    for i in range(len(TH) - 1):
        b, c = 1 + i * NG, 1 + (i + 1) * NG; f += [q for j in range(NG) for q in ([b + j, c + j, b + (j + 1) % NG], [b + (j + 1) % NG, c + j, c + (j + 1) % NG])]
    p = (y[:, :1] * gw + y[:, 1:2] * gu + y[:, 2:] * gd) * GR * .994 * [sd, 1, 1]; p = p @ R3(0, 0, np.degrees(bak[0])).T @ R3(-np.degrees(bak[1]), 0, 0).T; return p + GOZ * [sd, 1, 1], np.array(f)[:, ::sd], uv
NA, NF = 15, 8; UST0, UST1, ALT0, ALT1, GUL = 50., -28., -60., -28.5, -9.
def kapak(sd, ust, son, kav=0.):
    """son: serbest kenarın yüksekliği (°); öteki kenar yuvanın içinde sabit"""
    a = np.linspace(-1.30, 1.30, NA); t = np.linspace(0, 1, NF); s_ = 118. if ust else -112.; e = son + ((3. if ust else -2.) * (1 - kav) + 15. * kav) * (a / 1.3) ** 2; F = np.radians(s_ + (e - s_)[None] * (t[:, None] ** .85)); r = GR * (1.036 + .030 * np.exp(-((t - .93) / .07) ** 2))[:, None]; AA = np.broadcast_to(a * .98, F.shape)
    y = np.stack([np.sin(AA) * r, np.cos(AA) * np.sin(F) * r, np.cos(AA) * np.cos(F) * r], -1).reshape(-1, 3); u, w = np.meshgrid(np.linspace(0, 1, NA), t); f = izgara(NA, NF); f = f if ust else f[:, ::-1]
    return (y[:, :1] * gw + y[:, 1:2] * gu + y[:, 2:] * gd) * [sd, 1, 1] + GOZ * [sd, 1, 1], f[:, ::sd], kutu_uv('ust' if ust else 'alt', u.ravel(), w.ravel())
q = np.unique(np.round(np.linspace(0, len(DU) - 1, min(len(DU), 45))).astype(int)); DS = DU[q]; NR = 4
def damak(ust):
    s_ = np.linspace(0, 1, NR) ** 1.1; ic = np.stack([DS[:, 0] * .42, np.full(len(DS), A_['ic']), np.full(len(DS), zm(TM) - .004)], -1); P = DS[None] + (ic - DS)[None] * (s_ * .985 + .015)[:, None, None]; k = np.sin(np.pi * np.minimum(s_ * 1.15, 1))[:, None] * np.sin(np.linspace(0, np.pi, len(DS)))[None] ** .5; P[..., 2] += k * (.030 if ust else -.016)
    u, w = np.meshgrid(np.linspace(0, 1, len(DS)), s_); f = izgara(len(DS), NR); return P.reshape(-1, 3), f if not ust else f[:, ::-1], kutu_uv('damak', u.ravel(), w.ravel())
def dil():
    nu, nv = 9, 10; u = np.linspace(-1, 1, nu); t = np.r_[0, .22, .42, .58, .71, .81, .89, .95, .985, 1.]; on = DU[len(DU) // 2]; Y = -.09 + (on[1] + .045 + .09) * t; G = .088 * np.sqrt(np.clip(1 - np.clip((t - .50) / .5005, 0, 1) ** 2.2, 0, 1)); U, T_ = np.meshgrid(u, t); z = zm(np.interp(T_, [0, 1], [.9, 0.])) - .010 + .024 * (1 - U ** 2) * (1 - .5 * T_ ** 3) - .007 * np.exp(-(U / .16) ** 2)
    return np.stack([U * G[:, None], np.broadcast_to(Y[:, None], U.shape), z], -1).reshape(-1, 3), izgara(nu, nv)[:, ::-1], kutu_uv('dil', (U.ravel() + 1) / 2, T_.ravel())

pr = [('gozL', *goz(1), 1.), ('ustL', *kapak(1, True, UST0), 0.), ('altL', *kapak(1, False, ALT0), 0.), ('gozR', *goz(-1), 1.), ('ustR', *kapak(-1, True, UST0), 0.), ('altR', *kapak(-1, False, ALT0), 0.), ('damakU', *damak(True), .6), ('damakA', *damak(False), .6), ('dil', *dil(), .6)]
sinir = np.r_[0, len(v1), len(v1) + np.cumsum([len(p[1]) for p in pr])]; V = np.vstack([v1] + [p[1] for p in pr]); lo = [('govde', f1)] + [(p[0], p[2]) for p in pr]; F = np.vstack([f1] + [p[2] + sinir[i + 1] for i, p in enumerate(pr)]); UVL = np.vstack([uv1] + [p[3][p[2]] for p in pr]); PAR = np.r_[np.zeros(len(v1)), np.concatenate([np.full(len(p[1]), p[4]) for p in pr])]
WW = np.zeros((len(V), len(I.sira))); WW[:len(v1)] = W1; WW[len(v1):, I.no['bas']] = 1; ALT = np.r_[alt1, np.concatenate([np.full(len(p[1]), p[0] in ('damakA', 'dil')) for p in pr])]; Lo = ag(ad, V, F); print('üçgen', len(F), 'köşe', len(V), {n: len(f) for n, f in lo})
Lo.data.polygons.foreach_set('use_smooth', np.ones(len(F), bool)); u1 = Lo.data.uv_layers.new(name='UVMap'); u1.data.foreach_set('uv', UVL.astype(np.float32).ravel()); u2 = Lo.data.uv_layers.new(name='UV2'); u2.data.foreach_set('uv', np.stack([PAR[F].ravel(), np.zeros(F.size)], -1).astype(np.float32).ravel()); Lo.data.uv_layers.active_index = 0; u1.active_render = True

# ---- 4b) doku: gövde pişmiş gelir; göz, kapak ve ağız içi burada boyanır
if NE != 'klip':
    c = Z_['c'][..., :3].astype(np.float32) / 255; n = Z_['n'][..., :3].astype(np.float32) / 255; M_ = np.zeros((TX, TX), bool); B_ = int(TX * .86); M_[:B_, :B_] = np.abs(n[:B_, :B_]).sum(-1) > .05; rnd = np.random.default_rng(4); G_ = rnd.random((256, 256)).astype(np.float32)
    def gz(x, y): from scipy.ndimage import map_coordinates; return map_coordinates(G_, [np.asarray(y) % 256, np.asarray(x) % 256], order=1, mode='wrap')
    def ss(a, b, x): return smooth(a, b, x)
    def mx(a, b, t): return a * (1 - t[..., None]) + b * t[..., None]
    x0, y0, r0 = KG; yy, xx = np.mgrid[y0 - r0 - 6:y0 + r0 + 7, x0 - r0 - 6:x0 + r0 + 7]; ox, oy = (xx - x0) / r0, (yy - y0) / r0; R_ = np.hypot(ox, oy); th = 2 * np.arctan(R_ * TS); p = np.stack([np.sin(th) * ox / np.maximum(R_, 1e-6), np.sin(th) * oy / np.maximum(R_, 1e-6), np.cos(th)], -1)
    vv = birim(np.array([-.30, .04, .95])); cn = (p * vv).sum(-1, keepdims=True); eta = .75; k_ = 1 - eta ** 2 * (1 - np.clip(cn, .12, 1) ** 2); rf = -eta * vv + (eta * np.clip(cn, .12, 1) - np.sqrt(k_)) * p; s_ = (.70 - p[..., 2:]) / np.minimum(rf[..., 2:], -.12); qq = (p + rf * np.clip(s_, -1.2, 1.2))[..., :2]; Rr = np.hypot(qq[..., 0], qq[..., 1]); an = np.arctan2(qq[..., 1], qq[..., 0])
    g3 = lambda x, y: gz(x, y) * .6 + gz(x * 2.3 + 5, y * 2.3 + 5) * .4; tel = lambda f_, k: (lambda w: g3(an * f_, Rr * k) * w + g3((an + 2 * np.pi) * f_, Rr * k) * (1 - w))(ss(-np.pi, -np.pi + .5, an)); lif = tel(17., 5.) * .55 + tel(46., 9.) * .45; mer = g3(qq[..., 0] * 9 + lif * .8, qq[..., 1] * 9) * .6 + g3(qq[..., 0] * 23, qq[..., 1] * 23) * .4
    L3 = lambda *a: np.array(a, np.float32); ic = mx(L3(.16, .66, .70), L3(.030, .20, .52), ss(.20, .66, Rr + (lif - .5) * .16)); ic = mx(ic, L3(.62, .72, .50), (1 - ss(0, .17, Rr - .26 + (lif - .5) * .16)) * .55); ic = ic * (.42 + 1.05 * lif * (.7 + .55 * mer))[..., None]; ic = mx(ic, L3(.010, .022, .075), ss(.60, .84, Rr))
    bb = np.hypot(qq[..., 0] / (.300 + .012 * (gz(qq[..., 1] * 22, 0 * Rr + 2) - .5)), qq[..., 1] / .52); be = 1 - ss(.94, 1.05, bb); ic = mx(ic * (1 - .55 * (1 - ss(1., 1.22, bb)))[..., None], L3(.0025, .003, .006), be); az = p[..., 1] / np.maximum(p[..., 2], .25); ic = ic * (1 - .62 * ss(.16, .62, az + .1 * p[..., 0] ** 2))[..., None] * (1 - .38 * ss(.55, .95, np.hypot(p[..., 0], p[..., 1])))[..., None]
    ic = ic * (1 + .75 * np.maximum((qq[..., 0] * .6 - qq[..., 1] * .8) / np.maximum(Rr, 1e-4), 0) * (1 - be))[..., None]; c[y0 - r0 - 6:y0 + r0 + 7, x0 - r0 - 6:x0 + r0 + 7] = srgb(ic * 1.08); n[y0 - r0 - 6:y0 + r0 + 7, x0 - r0 - 6:x0 + r0 + 7] = (.5, .5, 1); M_[y0 - r0 - 6:y0 + r0 + 7, x0 - r0 - 6:x0 + r0 + 7] = True
    def pul(w, h, ol, s0):
        """küçük pullar: yükseklik (0–1)"""
        rs = np.random.default_rng(s0); X, Y = np.meshgrid(np.arange(w) / ol, np.arange(h) / ol); gx, gy = int(w / ol) + 3, int(h / ol) + 3; j = rs.random((gy, gx, 2)) * .7 + .15; d1 = np.full(X.shape, 9.); d2 = d1.copy(); ix, iy = np.floor(X).astype(int), np.floor(Y).astype(int)
        for a in (-1, 0, 1):
            for b in (-1, 0, 1): qx, qy = ix + a + 1, iy + b + 1; d = np.hypot(ix + a + j[qy, qx, 0] - X, iy + b + j[qy, qx, 1] - Y); d2 = np.where(d < d1, d1, np.minimum(d2, d)); d1 = np.minimum(d1, d)
        return ss(.02, .30, d2 - d1)
    def nrm(h, k): gy, gx = np.gradient(gaussian_filter(h, .8)); q_ = birim(np.stack([-gx * k, -gy * k, np.ones_like(h)], -1)); return q_ * .5 + .5
    def koy_(k, renk, nor): x_, y_, a_, b_ = KK[k]; c[y_:y_ + b_, x_:x_ + a_] = renk; n[y_:y_ + b_, x_:x_ + a_] = nor; M_[y_:y_ + b_, x_:x_ + a_] = True
    for k in ('ust', 'alt'):
        a_, b_ = KK[k][2:]; h = pul(a_, b_, 7.5, 3 + (k == 'alt')); w = np.linspace(0, 1, b_)[:, None] * np.ones((1, a_)); kr = np.exp(-((w - .80) / .025) ** 2) + .7 * np.exp(-((w - .68) / .02) ** 2); q_ = mx(L3(.78, .43, .12), L3(.88, .66, .37), .10 + .55 * ss(.62, .97, w) + .15 * h); q_ = q_ * (.74 + .26 * h)[..., None] * (1 - .42 * kr)[..., None]; q_ = mx(q_, L3(.05, .028, .018), ss(.965, .985, w)); koy_(k, srgb(q_), nrm(h * .9 - kr * 1.2, 1.5))
    a_, b_ = KK['damak'][2:]; w = np.linspace(0, 1, b_)[:, None] * np.ones((1, a_)); h = gaussian_filter(rnd.random((b_, a_)), 3.); h = (h - h.min()) / np.ptp(h); q_ = mx(L3(.62, .20, .17), L3(.10, .012, .016), ss(.05, .75, w)) * (.8 + .4 * h)[..., None]; koy_('damak', srgb(q_), nrm(h, 5.))
    a_, b_ = KK['dil'][2:]; h = pul(a_, b_, 5., 9); u_ = np.abs(np.linspace(-1, 1, a_))[None] * np.ones((b_, 1)); w = np.linspace(0, 1, b_)[:, None] * np.ones((1, a_)); q_ = mx(L3(.78, .25, .25), L3(.60, .13, .15), ss(.25, 1., u_)) * (.86 + .14 * h)[..., None] * (1 - .28 * np.exp(-(u_ / .07) ** 2))[..., None] * (.45 + .55 * ss(0, .45, w))[..., None]; koy_('dil', srgb(q_), nrm(h * .5, 1.4))
    # dudak: ağız çizgisi boyunca ince, koyu, yumuşak kenarlı ten; altında ve üstünde hafif gölge (her piksel kendi yerinden hesaplanır)
    dk = np.flatnonzero((np.abs(FF(v1))[f1].min(1) < .035) & (aci(v1)[f1].min(1) < TM + .12) & (v1[f1][:, :, 1].max(1) < .05)); say_ = 0
    for t in dk:
        P = v1[f1[t]]; U = uv1[t] * TX - .5; a0, b0 = np.floor(U.min(0)).astype(int) - 1, np.ceil(U.max(0)).astype(int) + 2; X, Y = np.meshgrid(np.arange(a0[0], b0[0]), np.arange(a0[1], b0[1])); d = np.linalg.det(np.stack([U[1] - U[0], U[2] - U[0]]))
        if abs(d) < 1e-9: continue
        w1 = ((X - U[0, 0]) * (U[2, 1] - U[0, 1]) - (Y - U[0, 1]) * (U[2, 0] - U[0, 0])) / d; w2 = ((Y - U[0, 1]) * (U[1, 0] - U[0, 0]) - (X - U[0, 0]) * (U[1, 1] - U[0, 1])) / d; ic_ = (w1 > -.08) & (w2 > -.08) & (w1 + w2 < 1.08)
        q = P[0] + w1[ic_][:, None] * (P[1] - P[0]) + w2[ic_][:, None] * (P[2] - P[0]); F_, a_ = FF(q), aci(q); m_ = ss(TM + .035, TM - .16, a_); k = (np.exp(-(F_ / .0048) ** 2) * .92 + .22 * np.exp(-(F_ / .016) ** 2)) * m_; y_, x_ = Y[ic_], X[ic_]; c[y_, x_] = c[y_, x_] * (1 - k[:, None]) + srgb(L3(.105, .045, .028)) * k[:, None]; n[y_, x_] = n[y_, x_] * (1 - .8 * k[:, None]) + L3(.5, .5, 1) * .8 * k[:, None]; say_ += len(k)
    print('dudak dokusu', len(dk), 'üçgen', say_, 'piksel')
    ix = distance_transform_edt(~M_, return_distances=False, return_indices=True); c, n = c[ix[0], ix[1]], n[ix[0], ix[1]]
    Image.fromarray((np.clip(c[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{ad}_basecolor.jpg', quality=94, subsampling=0); Image.fromarray((np.clip(n[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{out}/{ad}_normal.png')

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


# ---- 5) ağırlık ve yüz biçimleri
gr = [Lo.vertex_groups.new(name=BN(n)) for n in I.sira]; [Lo.vertex_groups.new(name=MX + n) for n in ('Spine2', 'Neck')]; wi = np.argsort(-WW, 1)[:, :4]; ww = np.take_along_axis(WW, wi, 1); ww /= ww.sum(1, keepdims=True)
for k in range(4):
    for i in np.flatnonzero(ww[:, k] > .004).tolist(): gr[wi[i, k]].add([i], float(ww[i, k]), 'ADD')
Lo.parent = arm; Lo.modifiers.new('Armature', 'ARMATURE').object = arm; Lo.shape_key_add(name='Basis', from_mix=False)
KO = DU[[0, -1]]; HZ = np.array([0, KO[:, 1].mean() + .02, KO[:, 2].mean() - .004]); t_ = aci(V); yk = np.r_[np.ones(len(v1), bool), np.array([p[0][:3] in ('dam', 'dil') for p in pr for _ in range(len(p[1]))])]      # yk: ağızla oynayan köşeler (göz ve kapak değil)
CW = ALT * smooth(TM + .02, TM - .50, np.where(V[:, 1] > HZ[1], 9, t_)) * smooth(1.085, 1.185, V[:, 2] + .35 * np.minimum(V[:, 1] + .16, 0)); CW[len(v1):] = (ALT * smooth(TM + .02, TM - .50, t_))[len(v1):]
def cene(v, a): R = R3(a, 0, 0); return v + CW[:, None] * ((v - HZ) @ R.T + HZ - v)
e_ = [np.exp(-(((V - KO[i]) / [.105, .15, .075]) ** 2).sum(1)) * yk for i in (0, 1)]; ya = [np.exp(-(((V - (KO[i] + [0, -.03, .045])) / [.09, .12, .05]) ** 2).sum(1)) * yk for i in (0, 1)]
def kose_(v, yuk=(0, 0), en=0.):
    o = v.copy()
    for i, s in enumerate((1, -1)): d = birim(KO[i] * [1, 1, 0] - [0, A_['orta'], 0]); o += e_[i][:, None] * (np.array([0, 0, .030]) * yuk[i] + np.array([-s * -.012, .010, 0]) * yuk[i] + np.array([s * .034, .012, 0]) * en) + ya[i][:, None] * (d * .010 + [0, 0, .008]) * max(yuk[i], 0)
    return o
def goz_bic(kp=(1., 1.), al=0., bak=(0, 0)):
    o = V.copy()
    for i, (sd, n) in enumerate(((1, 'L'), (-1, 'R'))):
        k = 1 - kp[i]; u = UST0 + (UST1 - UST0) * k if not (al and k) else GUL + 1.; A = max(ALT0 + (ALT1 - ALT0) * k ** 2, ALT0 + (GUL - ALT0) * al * (1. if k else .62))
        for ad_, p in (('goz' + n, goz(sd, bak)[0]), ('ust' + n, kapak(sd, True, u, k)[0]), ('alt' + n, kapak(sd, False, A, k)[0])): j = [q[0] for q in pr].index(ad_) + 1; o[sinir[j]:sinir[j + 1]] = p
    return o
BIC = dict(kL5=goz_bic((.5, 1)), kL0=goz_bic((0, 1)), kR5=goz_bic((1, .5)), kR0=goz_bic((1, 0)), gulA=kose_(goz_bic(al=1.), (.25, .25)), gulK=kose_(goz_bic((0, 0), 1.), (.25, .25)), bakL=goz_bic(bak=(.25, 0)), bakR=goz_bic(bak=(-.25, 0)), bakU=goz_bic(bak=(0, .2)), bakD=goz_bic(bak=(0, -.2)),
    ahA=cene(V, A_['aci']), ahK=V.copy(), awG=kose_(V, en=1.), awD=kose_(V, en=-.9), agY=kose_(V, (1, 1)), agA=kose_(V, (-.75, -.75)), yan=kose_(V, (1.1, 0)))
if NE != 'klip':
    for n, X in BIC.items(): Lo.shape_key_add(name=n, from_mix=False).data.foreach_set('co', X.astype(np.float32).ravel())
def yaz(yol, anim): bpy.ops.export_scene.fbx(filepath=yol, use_selection=False, path_mode='RELATIVE', embed_textures=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=anim, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=.4, object_types={'ARMATURE', 'MESH'})
for o in list(sc.objects):
    if o not in (Lo, arm): bpy.data.objects.remove(o, do_unlink=True)
def disa_cevir():
    """Unity yüzün arkasını çizmez: göz küresi ve kapaklar içe bakıyorsa göz görünmez olur (Blender iki yüzü de çizdiği için fark edilmez)."""
    P = Lo.data.polygons
    for i, (nn, _) in enumerate(lo):
        if nn == 'govde': continue
        if nn[:3] in ('dam', 'dil'):      # damağın üstü aşağı, altı ve dil yukarı bakar
            l = [p for p in P if sinir[i] <= p.vertices[0] < sinir[i + 1]]; z = sum(np.cross(V[p.vertices[1]] - V[p.vertices[0]], V[p.vertices[2]] - V[p.vertices[0]])[2] for p in l)
            if (z > 0) == (nn == 'damakU'): [p.flip() for p in l]; print('çevrildi', nn)
            continue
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
    c = min(kap); w['gulK'] = al * c; w['gulA'] = al * (1 - c); x, z = g_('gx_') / .25, g_('gz_') / .2; w['bakL'], w['bakR'], w['bakU'], w['bakD'] = max(x, 0), max(-x, 0), max(z, 0), max(-z, 0); w['ahA'], w['ahK'] = float(np.clip((g_('ah', 1.) - .58) / .92, 0, 1)), 0.; a = g_('aw', 1.) - 1; w['awG'], w['awD'] = max(a, 0) * 2, max(-a, 0) * 2; a = g_('ag'); w['agY'], w['agA'] = min(1., max(a, 0) * .75 + (.30 if a >= 0 else 0)), max(-a, 0); w['yan'] = g_('yn'); return [round(min(max(w[n], 0), 1) * 100) for n in BIC]
if NE != 'model':
    KL = dict(idle='idle', walk='walk', run='run', jump='jump', happy='happy', wave='wave', sleep='sleep', dance='o1', dance2='o2', squat='squat'); Yz = dict(bicim=list(BIC), fps=15, yay=round(UST0 - UST1), gercek=True, klip={}); bpy.data.objects.remove(Lo, do_unlink=True); sc.render.fps = FPS; arm.animation_data_create(); PB = {n: arm.pose.bones[BN(n)] for n in sr}; TUM = [b for b in arm.pose.bones]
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
