"""Küçük eşyaların atölyesi (26 Aralık 2026): parametrik parçalar → tek ağ, tek doku.
Her doku noktasında malzeme(P, N, a) → (renk, yükseklik, parlaklık); a: parçanın kendi koordinatı (sıra, dikiş, damar bununla çizilir).
Parlaklık renk dokusunun saydamlığıdır (0 mat kumaş … .95 cam); Pofi/Toon `_Esya` okur. Kullanan: takilar3.py."""
import bpy, os, sys, math, time, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'adali'))
from alan import mix, smooth, fbm, hexc, spline
from yuzey import f_, voro, _h, sat, duz
from kur import bmesh_, only, log
A, TAU = np.asarray, 2 * math.pi


# ---------------------------------------------------------------- biçimler: (v, f, a)
def orgu(nu, nv):
    i = np.arange(nu)[:, None] * (nv + 1) + np.arange(nv)[None]; i = i.ravel(); return np.vstack([np.stack([i, i + nv + 1, i + nv + 2], 1), np.stack([i, i + nv + 2, i + 1], 1)])


def izgara(fn, nu, nv):
    u, v = [x.ravel() for x in np.meshgrid(np.linspace(0, 1, nu + 1), np.linspace(0, 1, nv + 1), indexing='ij')]; return A(fn(u, v), float), orgu(nu, nv), np.stack([u, v], 1)


def dis(p):
    """Kapalı parçanın yüzleri dışarı baksın."""
    v, f, a = p; e = v[f]; hac = np.einsum('ij,ij->i', e[:, 0], np.cross(e[:, 1], e[:, 2])).sum(); return (v, f[:, ::-1], a) if hac < 0 else p


def cevir(pr, n=64, dalga=None):
    """Kesit (r, z) döndürülür; a = (açı 0–1, kesit boyunca uzunluk). dalga(açı, r, z) → (r, z)."""
    pr = A(pr, float); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pr, axis=0), axis=1))]; m = len(pr) - 1; u, k = [x.ravel() for x in np.meshgrid(np.linspace(0, 1, n + 1), np.arange(m + 1), indexing='ij')]
    r, z = pr[k, 0], pr[k, 1]; t = u * TAU
    if dalga: r, z = dalga(t, r, z)
    return dis((np.stack([r * np.sin(t), -r * np.cos(t), z], 1), orgu(n, m), np.stack([u, s[k]], 1)))


def yuvarla(pts, n=2):
    """Kesit köşelerini yumuşatır (n kez köşe kesme)."""
    p = A(pts, float)
    for _ in range(n): q = np.empty((2 * len(p) - 2, 2)); q[0::2] = p[:-1] * .75 + p[1:] * .25; q[1::2] = p[:-1] * .25 + p[1:] * .75; p = np.vstack([p[:1], q, p[-1:]])
    return p


def boru(yol, r, n=14, kes=None, yassi=1., donus=0., kapali=False, up=(0, 0, 1)):
    """Yol boyunca yuvarlak ya da yassı çubuk; a = (yol uzunluğu, açı 0–1). kes: yol kaç parçaya örneklenir."""
    p = A(yol, float); p = spline(np.vstack([p, p[:1]]) if kapali else p, kes) if kes else p; m = len(p); T = np.gradient(p, axis=0)
    if kapali: T[0] = T[-1] = p[1] - p[-2]
    T /= np.linalg.norm(T, axis=1)[:, None]; s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; up = A(up, float); up = A([0, 1., 0]) if np.abs(T @ up).max() > .98 * np.linalg.norm(up) else up; X = np.cross(T, up); X /= np.linalg.norm(X, axis=1)[:, None] + 1e-9; Y = np.cross(X, T); R = np.ones(m) * r
    if not kapali:      # uçlar yuvarlak kapanır
        k = 4; w = np.sin(np.linspace(0, 1, k + 1)[:-1] * math.pi / 2); b = np.cos(np.linspace(0, 1, k + 1)[:-1] * math.pi / 2); ince = min(1, yassi)
        p = np.vstack([p[0] - T[0] * (b * R[0] * ince)[:, None], p, p[-1] + T[-1] * (b * R[-1] * ince)[::-1, None]]); s = np.r_[np.full(k, s[0]) - b * R[0], s, s[-1] + b[::-1] * R[-1]]; X, Y = [np.vstack([np.tile(q[0], (k, 1)), q, np.tile(q[-1], (k, 1))]) for q in (X, Y)]; R = np.r_[np.maximum(w, .02) * R[0], R, np.maximum(w, .02)[::-1] * R[-1]]; m = len(p)
    i, j = [x.ravel() for x in np.meshgrid(np.arange(m), np.linspace(0, 1, n + 1), indexing='ij')]; t = j * TAU + donus; v = p[i] + X[i] * (np.cos(t) * R[i])[:, None] + Y[i] * (np.sin(t) * R[i] * yassi)[:, None]
    q = (v, orgu(m - 1, n), np.stack([s[i], j], 1)); return q if kapali and False else dis(q)


def kure(c, r, nu=20, nv=12): v, f, a = izgara(lambda u, w: np.stack([np.sin(w * math.pi) * np.cos(u * TAU), np.sin(w * math.pi) * np.sin(u * TAU), np.cos(w * math.pi)], 1), nu, nv); return dis((v * r + A(c, float), f, a))


def yastik(c, s, e=5., n=12):
    """Köşesi yuvarlak kutu; a = (yüz içi iki eksen, yüz no)."""
    g = np.linspace(-1, 1, n + 1); V, F, Q, k = [], [], [], 0
    for ax in range(3):
        for sg in (-1, 1):
            x, y = [q.ravel() for q in np.meshgrid(g, g, indexing='ij')]; p = np.empty((len(x), 3)); p[:, ax] = sg; p[:, (ax + 1) % 3] = x; p[:, (ax + 2) % 3] = y; f = orgu(n, n); F.append((f if sg > 0 else f[:, ::-1]) + k); k += len(p); V.append(p); Q.append(np.stack([x, y, np.full(len(x), ax * 2. + (sg > 0))], 1))
    p = np.vstack(V); p = p / (np.abs(p) ** e).sum(1)[:, None] ** (1 / e); return dis((p * s + A(c, float), np.vstack(F), np.vstack(Q)))


def kabuk(fn, nu, nv, kal, halka=False, k=4):
    """İnce kumaş: fn(u, v) yüzeyi + içi + yuvarlak kenar. a = (u, v, iç 0–1)."""
    v, f, a = izgara(fn, nu, nv); n = koseler(v, f, halka); m = nv + 1; I = np.arange(len(v)).reshape(nu + 1, m); V, F, Q = [v, v - n * kal], [f, f[:, ::-1] + len(v)], [np.c_[a, 0 * a[:, :1]], np.c_[a, 0 * a[:, :1] + 1]]; b = 2 * len(v); mer = v - n * kal / 2
    def kenar(ix, ic):
        nonlocal b; d = v[ix] - v[ic]; d -= n[ix] * np.einsum('ij,ij->i', d, n[ix])[:, None]; d /= np.linalg.norm(d, axis=1)[:, None] + 1e-9; t = np.linspace(0, math.pi, k + 1); L = len(ix); W = np.stack([mer[ix] + n[ix] * math.cos(q) * kal / 2 + d * math.sin(q) * kal / 2 for q in t], 1).reshape(-1, 3); g = orgu(L - 1, k)
        e = W[g[len(g) // 4]]; yon = np.dot(np.cross(e[1] - e[0], e[2] - e[0]), d[L // 2]); V.append(W); F.append((g if yon > 0 else g[:, ::-1]) + b); Q.append(np.c_[np.repeat(a[ix], k + 1, 0), np.tile(np.linspace(0, 1, k + 1), L)]); b += len(W)
    kenar(I[:, 0], I[:, 1]); kenar(I[:, -1], I[:, -2])
    if not halka: kenar(I[0], I[1]); kenar(I[-1], I[-2])
    return np.vstack(V), np.vstack(F), np.vstack(Q)


def levha(kontur, kal, pah, don=None, coz=3):
    """Düz biçim (dış çizgi + delikler, xy) kalınlık ve yuvarlak kenarla; don(v) yerine taşır. a = yerel x, y, z."""
    cu = bpy.data.curves.new('k', 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'; cu.extrude = max(kal / 2 - pah, 0); cu.bevel_depth = pah; cu.bevel_resolution = coz; cu.offset = -pah
    for q in kontur: s = cu.splines.new('POLY'); s.points.add(len(q) - 1); s.points.foreach_set('co', np.c_[A(q, float), np.zeros(len(q)), np.ones(len(q))].ravel()); s.use_cyclic_u = True
    o = bpy.data.objects.new('k', cu); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update(); me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); me.calc_loop_triangles(); v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); f = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', f); f = f.reshape(-1, 3); bpy.data.objects.remove(o)
    _, i, j = np.unique((v * 2e4).round().astype(np.int64), axis=0, return_index=True, return_inverse=True); v = v[i]; f = j.ravel()[f]; f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]; a = v.copy(); return dis((don(v) if don else v, f, a))


def koseler(v, f, *_):
    """Alan ağırlıklı köşe yönü; aynı yerdeki köşeler (dikiş) birlikte."""
    e = v[f]; n = np.cross(e[:, 1] - e[:, 0], e[:, 2] - e[:, 0]); _, j = np.unique((v * 1e4).round().astype(np.int64), axis=0, return_inverse=True); j = j.ravel(); N = np.zeros((j.max() + 1, 3))
    for k in range(3): np.add.at(N, j[f[:, k]], n)
    N = N[j]; return N / (np.linalg.norm(N, axis=1)[:, None] + 1e-12)


def birlestir(*p):
    V, F, Q, n = [], [], [], 0; w = max(x[2].shape[1] for x in p)
    for v, f, a in p: V.append(v); F.append(f + n); Q.append(np.c_[a, np.zeros((len(a), w - a.shape[1]))]); n += len(v)
    return np.vstack(V), np.vstack(F), np.vstack(Q)


# ---------------------------------------------------------------- eşya
class Esya:
    def __init__(s, ad): s.ad, s.P = ad, []; bpy.ops.wm.read_factory_settings(use_empty=True)

    def ekle(s, bicim, mal, w=1., golge=True, serit=None):
        """serit=(çevre, parça): halka gibi borular kendi koordinatından düz şerit olarak açılır."""
        v, f, a = bicim; e = v[f]; f = f[np.linalg.norm(np.cross(e[:, 1] - e[:, 0], e[:, 2] - e[:, 0]), axis=1) > 1e-9]; s.P.append(dict(v=v, f=f, a=a, n=koseler(v, f), mal=mal, w=w, golge=golge, serit=serit)); return s

    def bitir(s, kok, lo, hi, tex=1024, ntex=512):
        """Eski modelin kutusuna oturtur (yerleşim kuralları kutuya göre), boyar, yazar."""
        P = s.P; V = np.vstack([p['v'] for p in P]); a, b = V.min(0), V.max(0); lo, hi = (a, b) if lo is None else (A(lo, float), A(hi, float)); k = (hi - lo) / (b - a); log(s.ad, 'kutu oranı', k.round(3)); kal = lambda v: (v - (a + b) / 2) * k + (lo + hi) / 2
        for p in P: n = p['n'] / k; p['n'] = n / np.linalg.norm(n, axis=1)[:, None]; p['V'] = kal(p['v'])
        n0 = np.cumsum([0] + [len(p['v']) for p in P]); V = np.vstack([p['V'] for p in P]); Fc = np.vstack([p['f'] + n for p, n in zip(P, n0)]); N = np.vstack([p['n'] for p in P]); kim = np.repeat(np.arange(len(P)), [len(p['f']) for p in P]); o = bmesh_(s.ad, V, Fc); o.data.uv_layers.new(name='uv')
        # -- açılım: parça parça, sonra tek sayfa
        sel = np.zeros(len(Fc), bool); UV = np.zeros((len(Fc) * 3, 2))
        for i, p in enumerate(P):
            if p['serit']:
                cev, say = p['serit']; q = bmesh_('p', p['V'][:3], A([[0, 1, 2]])); u = p['a'][p['f']][:, :, :2] * [1, cev]; k_ = np.minimum(u[:, :, 0].mean(1) / (u[:, :, 0].max() + 1e-9) * say, say - 1).astype(int); u[:, :, 1] += (k_ * cev * 1.3)[:, None]; u[:, :, 0] -= (k_ * u[:, :, 0].max() / say)[:, None]
            else:
                q = bmesh_('p', p['V'], p['f']); q.data.uv_layers.new(name='uv'); only(q); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5) if False else None; bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.004, area_weight=.3); bpy.ops.uv.average_islands_scale(); bpy.ops.object.mode_set(mode='OBJECT')
                u = np.zeros(len(p['f']) * 6, np.float32); q.data.uv_layers.active.data.foreach_get('uv', u); u = np.nan_to_num(u).reshape(-1, 3, 2).astype(float);
            e = p['V'][p['f']]; a3 = np.linalg.norm(np.cross(e[:, 1] - e[:, 0], e[:, 2] - e[:, 0]), axis=1).sum(); d1, d2 = u[:, 1] - u[:, 0], u[:, 2] - u[:, 0]; a2 = np.abs(d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]).sum(); UV[np.repeat(kim == i, 3)] = (u * p['w'] * math.sqrt(a3 / a2) * .1 + [i * 3 % 7, i % 5]).reshape(-1, 2); bpy.data.objects.remove(q)
        ul = o.data.uv_layers.active; ul.data.foreach_set('uv', UV.astype(np.float32).ravel()); only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, margin=.005, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
        u = np.zeros(len(Fc) * 6, np.float32); o.data.uv_layers.active.data.foreach_get('uv', u); u = u.reshape(-1, 2).astype(float); u = .003 + (u - u.min(0)) / (u.max(0) - u.min(0)).max() * .994; o.data.uv_layers.active.data.foreach_set('uv', u.astype(np.float32).ravel()); UV = u.reshape(-1, 3, 2)
        o.data.normals_split_custom_set_from_vertices(N.astype(np.float32).tolist())
        # -- kuytu: her köşeden 40 ışın
        gk = np.repeat([p['golge'] for p in P], [len(p['f']) for p in P]); bv = BVHTree.FromPolygons(V.tolist(), Fc[gk].tolist())      # golge=False: küçük parça (susam) altındakini karartmaz
        boy = (hi - lo).max(); rg = np.random.default_rng(3); D = rg.normal(size=(40, 3)); D /= np.linalg.norm(D, axis=1)[:, None]; ao = np.ones(len(V))
        for i in range(len(V)):
            t = 0
            for d in D:
                d = d + N[i] * 1.02; d /= np.linalg.norm(d) + 1e-9; h = bv.ray_cast(Vector(V[i] + N[i] * boy * .004), Vector(d), boy * .45); t += 0 if h[0] is None else 1 - h[3] / (boy * .45)
            ao[i] = 1 - t / len(D)
        # -- doku noktaları
        R = tex; tri = np.full((R, R), -1, np.int32); bar = np.zeros((R, R, 3)); q = UV * R - .5
        for i in range(len(Fc)):
            a_, b_, c_ = q[i]; x0, y0 = np.maximum(np.floor(q[i].min(0)).astype(int), 0); x1, y1 = np.minimum(np.ceil(q[i].max(0)).astype(int), R - 1); d = (b_[1] - c_[1]) * (a_[0] - c_[0]) + (c_[0] - b_[0]) * (a_[1] - c_[1])
            if abs(d) < 1e-9 or x1 < x0 or y1 < y0: continue
            X, Y = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1)); w0 = ((b_[1] - c_[1]) * (X - c_[0]) + (c_[0] - b_[0]) * (Y - c_[1])) / d; w1 = ((c_[1] - a_[1]) * (X - c_[0]) + (a_[0] - c_[0]) * (Y - c_[1])) / d; w2 = 1 - w0 - w1; m = np.minimum(np.minimum(w0, w1), w2); t = tri[y0:y1 + 1, x0:x1 + 1]; ok = (m > -.35) & (t < 0) | (m >= 0); t[ok] = i; bar[y0:y1 + 1, x0:x1 + 1][ok] = np.stack([w0, w1, w2], -1)[ok]
        yer = np.nonzero(tri >= 0); T, B = tri[yer], bar[yer]; al = lambda q: np.einsum('ijk,ij->ik', q[Fc[T]], B); Pm = al(np.vstack([p['v'] for p in P])); Nm = al(N); Nm /= np.linalg.norm(Nm, axis=1)[:, None] + 1e-9; Am = al(ao[:, None])[:, 0]; w = max(p['a'].shape[1] for p in P); at = al(np.vstack([np.c_[p['a'], np.zeros((len(p['a']), w - p['a'].shape[1]))] for p in P])); K = kim[T]
        rk, yk, pr = np.zeros((len(T), 3)), np.zeros(len(T)), np.zeros(len(T))
        for i, p in enumerate(P):
            m = K == i
            if m.any(): r_, h_, g_ = p['mal'](Pm[m], Nm[m], at[m]); rk[m] = r_; yk[m] = h_; pr[m] = g_
        rk = np.clip(rk, 0, 1) * (.42 + .58 * smooth(.25, .95, Am))[:, None] ** np.where(pr > .6, .6, 1.)[:, None]
        # -- kabartı: yüksekliğin doku yönündeki eğimi / doku noktasının gerçek boyu
        H, dolu = np.zeros((R, R)), tri >= 0; H[yer] = yk; e = V[Fc]; du1, du2 = UV[:, 1] - UV[:, 0], UV[:, 2] - UV[:, 0]; dt = du1[:, 0] * du2[:, 1] - du1[:, 1] * du2[:, 0]; dt = np.where(np.abs(dt) < 1e-12, 1e-12, dt)[:, None]; Pu = ((e[:, 1] - e[:, 0]) * du2[:, 1:] - (e[:, 2] - e[:, 0]) * du1[:, 1:]) / dt; Pv = ((e[:, 2] - e[:, 0]) * du1[:, :1] - (e[:, 1] - e[:, 0]) * du2[:, :1]) / dt; lu, lv = [np.ones((R, R)) for _ in (0, 1)]; lu[yer] = np.linalg.norm(Pu, axis=1)[T] / R; lv[yer] = np.linalg.norm(Pv, axis=1)[T] / R
        def fark(ax):
            a1, a0 = np.roll(H, -1, ax), np.roll(H, 1, ax); d1, d0 = np.roll(dolu, -1, ax), np.roll(dolu, 1, ax); return np.where(d1, a1, H) - np.where(d0, a0, H), np.maximum(d1.astype(float) + d0, 1)
        gx, nx = fark(1); gy, ny = fark(0); nr = np.stack([-gx / nx / np.maximum(lu, 1e-6), -gy / ny / np.maximum(lv, 1e-6), np.ones((R, R))], -1); nr[~dolu] = (0, 0, 1); nr /= np.linalg.norm(nr, axis=2)[..., None]
        C = np.zeros((R, R, 4)); C[yer] = np.c_[rk, np.clip(pr, 0, .95)]
        for _ in range(10):      # kenar payı
            bos = ~dolu; top = np.zeros((R, R, 7)); say = np.zeros((R, R))
            for ax, sh in ((0, 1), (0, -1), (1, 1), (1, -1)): d = np.roll(dolu, sh, ax); top += np.roll(np.dstack([C, nr]), sh, ax) * d[..., None]; say += d
            y = bos & (say > 0); C[y] = top[y][:, :4] / say[y][:, None]; nr[y] = top[y][:, 4:] / say[y][:, None]; dolu = dolu | y
        C[~dolu] = np.r_[C[yer][:, :3].mean(0), .1]; out = f'{kok}/{s.ad}'; os.makedirs(out, exist_ok=True); from PIL import Image
        Image.fromarray((np.clip(C[::-1], 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(f'{out}/{s.ad}_basecolor.png', optimize=True); Image.fromarray(((nr[::-1] * .5 + .5) * 255 + .5).astype(np.uint8), 'RGB').resize((ntex, ntex), Image.BOX).save(f'{out}/{s.ad}_normal.png', optimize=True)
        only(o); bpy.ops.export_scene.fbx(filepath=f'{out}/{s.ad}.fbx', use_selection=True, path_mode='RELATIVE', embed_textures=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, mesh_smooth_type='OFF'); log(s.ad, 'köşe', len(V), 'üçgen', len(Fc), 'doluluk %.2f' % (tri >= 0).mean())
