# "Ada Atölyesi" arayüz takımı — ortak malzemeler, geometri ve sahne (23 Aralık 2026).
# Parçalar XY düzleminde kurulur (+Y yukarı, +Z bakana doğru), dik (orto) kamera −Z'ye bakar; ışık sol üstten.
# Birim: simgede tuval 2 × 2 birim; parçalarda yükseklik 2 birim (kartta 10). Dış çizgi, parlama, dış gölge YOK.
import os, sys, math, time
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'loading'))
_argv = sys.argv; sys.argv = ['x', '--', '/tmp/x.png']
import ortak as OR                       # düğüm kısaltmaları (G), srgb, fbm: yükleme görselleriyle aynı araçlar
sys.argv = _argv
import bpy, bmesh
import numpy as np
from mathutils import Vector as V, Matrix as M, Euler
from PIL import Image, ImageFilter

G, srgb, new_mat, C, fbm, ss = OR.G, OR.srgb, OR.new_mat, OR.C, OR.fbm, OR.ss
ROOT = OR.ROOT; RES = OR.RES
TMP = os.environ.get('UI_TMP') or os.path.join(__import__('tempfile').gettempdir(), 'ui_ada')
T0 = time.time()
def log(*a): print('[%4.0fs]' % (time.time() - T0), *a, flush=True)

# ================================================================== sahne

def sahne(gen, yuk, birim=2.0, ornek=64, ust=2, poz=0.0):
    """gen × yuk: çıktı pikseli; birim: tuval yüksekliği; ust: fazladan örnekleme (sonra küçültülür)."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'
    pr = bpy.context.preferences.addons['cycles'].preferences
    pr.compute_device_type = 'METAL'; pr.get_devices()
    for d in pr.devices: d.use = d.type == 'METAL'
    sc.cycles.device = 'GPU'
    c = sc.cycles; c.samples = int(os.environ.get('UI_ORNEK', ornek)); c.use_adaptive_sampling = True; c.adaptive_threshold = 0.02
    c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.denoising_input_passes = 'RGB_ALBEDO_NORMAL'
    c.max_bounces = 6; c.diffuse_bounces = 3; c.glossy_bounces = 3; c.transmission_bounces = 4; c.transparent_max_bounces = 8
    c.sample_clamp_indirect = 3.0; c.caustics_reflective = False; c.caustics_refractive = False
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y = gen * ust, yuk * ust; sc.render.resolution_percentage = 100
    sc.view_settings.view_transform = 'Khronos PBR Neutral'; sc.view_settings.look = 'None'; sc.view_settings.exposure = poz
    cd = bpy.data.cameras.new('cam'); cd.type = 'ORTHO'; cd.ortho_scale = birim * max(gen, yuk) / yuk; cd.clip_end = 100
    cam = bpy.data.objects.new('cam', cd); sc.collection.objects.link(cam); cam.location = (0, 0, 30); sc.camera = cam
    isik(sc)
    return sc

def isik(sc, ana=2.9, dolgu=0.9, ortam=0.62):
    def gunes(yon, enerji, aci, renk):
        l = bpy.data.lights.new('g', 'SUN'); l.energy = enerji; l.angle = math.radians(aci); l.color = srgb(renk)
        o = bpy.data.objects.new('g', l); sc.collection.objects.link(o); o.rotation_euler = V(yon).to_track_quat('Z', 'Y').to_euler()
    gunes((-0.62, 0.80, 0.95), ana, 14, '#fff0d4')           # sol üst, sıcak güneş
    gunes((0.8, -0.25, 0.7), dolgu * 0.45, 60, '#cfe6ff')      # sağdan serin dolgu
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; n, l = w.node_tree.nodes, w.node_tree.links
    # ortam: ekranın üstü gök, altı sıcak zemin (camda ve pirinçte görünen yansıma)
    tc = n.new('ShaderNodeTexCoord'); sp = n.new('ShaderNodeSeparateXYZ'); l.new(tc.outputs['Generated'], sp.inputs[0])
    mr = n.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value = -1; mr.inputs['From Max'].default_value = 1; l.new(sp.outputs['Y'], mr.inputs['Value'])
    r = n.new('ShaderNodeValToRGB'); l.new(mr.outputs[0], r.inputs[0]); e = r.color_ramp.elements
    e[0].position = 0.0; e[0].color = C('#8a6a48'); e[1].position = 1.0; e[1].color = C('#f4fbff')
    for p, h in ((0.42, '#b59a78'), (0.55, '#cfdcd8'), (0.75, '#dff0fb')): x = r.color_ramp.elements.new(p); x.color = C(h)
    l.new(r.outputs[0], n['Background'].inputs[0]); n['Background'].inputs[1].default_value = ortam

def bul(o): bpy.context.scene.collection.objects.link(o); return o

def cek(ad, gen, yuk, son=None, kesk=0.55, doygun=1.0):
    """Render al, ön çarpımlı küçült, hafif keskinleştir; son(rgba float) ek işlem."""
    sc = bpy.context.scene; ham = os.path.join(TMP, 'ham', ad + '.png'); os.makedirs(os.path.dirname(ham), exist_ok=True)
    sc.render.filepath = ham; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'; sc.render.image_settings.color_depth = '8'
    t = time.time(); bpy.ops.render.render(write_still=True)
    A = np.asarray(Image.open(ham).convert('RGBA'), np.float32) / 255
    A = kucult(A, gen, yuk)
    if kesk: A = keskin(A, kesk)
    if doygun != 1.0:
        g = A[..., :3] @ np.array([.3, .59, .11], np.float32); A[..., :3] = np.clip(g[..., None] + (A[..., :3] - g[..., None]) * doygun, 0, 1)
    if son is not None: A = son(A)
    log('%-14s %.1f sn' % (ad, time.time() - t)); return A

def kucult(A, gen, yuk):
    H, W = A.shape[:2]; P = A.copy(); P[..., :3] *= P[..., 3:]
    ky, kx = H // yuk, W // gen
    if ky * yuk == H and kx * gen == W: P = P.reshape(yuk, ky, gen, kx, 4).mean((1, 3))
    else: P = np.stack([np.asarray(Image.fromarray(P[..., i]).resize((gen, yuk), Image.LANCZOS)) for i in range(4)], -1)
    P = np.clip(P, 0, 1); a = P[..., 3:]; P[..., :3] = np.where(a > 1e-4, P[..., :3] / np.maximum(a, 1e-4), 0); return np.clip(P, 0, 1)

def bula(X, s, eksenler=(0, 1)):
    """Ayrık Gauss (numpy); X (H, W, k)."""
    r = max(1, int(s * 3)); k = np.exp(-0.5 * (np.arange(-r, r + 1) / s) ** 2); k /= k.sum()
    for ax in eksenler:
        P = np.pad(X, [(r, r) if i == ax else (0, 0) for i in range(X.ndim)], mode='edge'); Y = np.zeros_like(X)
        for i, w in enumerate(k): Y += w * np.take(P, np.arange(i, i + X.shape[ax]), axis=ax)
        X = Y
    return X

def keskin(A, k, s=0.8):
    a = A[..., 3:]; P = A[..., :3] * a; B = bula(np.concatenate([P, a], -1), s); L = B[..., :3] / np.maximum(B[..., 3:], 1e-3)
    d = np.clip((A[..., :3] - L) * k, -0.08, 0.08) * np.clip((a - 0.5) * 2, 0, 1); A = A.copy(); A[..., :3] = np.clip(A[..., :3] + d, 0, 1); return A

def yaz(A, yol, kb=None):
    """Saydam piksellere 4 px kenar rengi taşınır (ikili süzmede koyu/beyaz saçak olmasın), PNG yazılır."""
    A = A.copy(); A[..., 3] = np.where(A[..., 3] < 0.012, 0, A[..., 3]); dolu = A[..., 3] > 0.03; R = A[..., :3] * dolu[..., None]
    for _ in range(4):
        P = np.pad(R, ((1, 1), (1, 1), (0, 0))); D = np.pad(dolu.astype(np.float32), 1); S = np.zeros_like(R); N = np.zeros(dolu.shape, np.float32)
        for dy in (0, 1, 2):
            for dx in (0, 1, 2): S += P[dy:dy + R.shape[0], dx:dx + R.shape[1]]; N += D[dy:dy + R.shape[0], dx:dx + R.shape[1]]
        yeni = (~dolu) & (N > 0); R[yeni] = S[yeni] / N[yeni][:, None]; dolu = dolu | yeni
    im = Image.fromarray((np.clip(np.dstack([R, A[..., 3]]), 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA'); os.makedirs(os.path.dirname(yol), exist_ok=True)
    im.save(yol, optimize=True)
    if kb and os.path.getsize(yol) > kb * 1024:      # hedefi aşarsa renk derinliği hafif düşer (gözle fark edilmez)
        a = np.asarray(im).copy(); a[..., :3] = (a[..., :3] // 4) * 4 + 2; a[a[..., 3] == 0] = 0; Image.fromarray(a, 'RGBA').save(yol, optimize=True)
    return os.path.getsize(yol) / 1024

# ================================================================== 2B şekiller (işaretli uzaklık; içerisi eksi)

def sd_kutu(x, y, w, h, r):
    qx = np.abs(x) - (w - r); qy = np.abs(y) - (h - r); return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r
def sd_cember(x, y, r): return np.hypot(x, y) - r
def sd_cokgen(x, y, pts):
    p = np.asarray(pts, np.float64); q = np.roll(p, -1, 0); d2 = np.full(x.shape, 1e9); ic = np.zeros(x.shape, bool)
    for (ax, ay), (bx, by) in zip(p, q):
        ex, ey = bx - ax, by - ay; wx, wy = x - ax, y - ay; t = np.clip((wx * ex + wy * ey) / max(ex * ex + ey * ey, 1e-12), 0, 1)
        d2 = np.minimum(d2, (wx - ex * t) ** 2 + (wy - ey * t) ** 2); c = ((ay > y) != (by > y)) & (x < ex * (y - ay) / (ey if abs(ey) > 1e-12 else 1e-12) + ax); ic ^= c
    d = np.sqrt(d2); return np.where(ic, -d, d)
def yum(a, b, k): h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)     # yumuşak birleşim

def catmull(pts, n=60, kapali=False):
    p = np.asarray(pts, np.float64); p = np.vstack([p[-1], p, p[0], p[1]]) if kapali else np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); m = len(p) - 3; o = []
    for t in np.linspace(0, m, n, endpoint=not kapali):
        k = min(int(t), m - 1); f = t - k; a, b, c, d = p[k:k + 4]; o.append(0.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return np.array(o)

def yumusat(pts, r, n=6):
    """Çokgenin köşelerini r yarıçapıyla yuvarlar."""
    p = [np.array(q, float) for q in pts]; o = []; N = len(p)
    rr = r if isinstance(r, (list, tuple)) else [r] * N
    for i in range(N):
        a, b, c = p[i - 1], p[i], p[(i + 1) % N]; u = a - b; v = c - b; lu, lv = np.linalg.norm(u), np.linalg.norm(v); k = min(rr[i], lu * 0.48, lv * 0.48); s, e = b + u / lu * k, b + v / lv * k
        for t in np.linspace(0, 1, n): o.append((1 - t) ** 2 * s + 2 * t * (1 - t) * b + t * t * e)
    return np.array(o)

# ================================================================== ağ kurucular

def ag(ad, P, F, mat, ozn=None, duz=False):
    me = bpy.data.meshes.new(ad); P = np.asarray(P, np.float32); F = np.asarray(F, np.int32); k = F.shape[1]
    me.vertices.add(len(P)); me.vertices.foreach_set('co', P.ravel()); me.loops.add(F.size); me.loops.foreach_set('vertex_index', F.ravel())
    me.polygons.add(len(F)); me.polygons.foreach_set('loop_start', np.arange(0, F.size, k, dtype=np.int32)); me.update(calc_edges=True)
    if not duz: me.polygons.foreach_set('use_smooth', np.ones(len(F), bool))
    for q, a in (ozn or {}).items(): at = me.attributes.new(q, 'FLOAT', 'POINT'); at.data.foreach_set('value', np.asarray(a, np.float32).ravel())
    me.materials.append(mat); return bul(bpy.data.objects.new(ad, me))

def yukselti(sd, z, kutu, h, mat, ozn=None, etek=0.0, ad='y'):
    """Kabartma: sd(x, y) < 0 bölgesi, yükseklik z(x, y, d) (d = kenara uzaklık). ozn: {ad: f(x, y, d)}; etek: yan duvar derinliği."""
    x0, y0, x1, y1 = kutu; xs = np.arange(x0 - h, x1 + 1.5 * h, h); ys = np.arange(y0 - h, y1 + 1.5 * h, h); X, Y = np.meshgrid(xs, ys); S = sd(X, Y)
    gy, gx = np.gradient(S, h); gl = np.maximum(np.hypot(gx, gy), 1e-6); dis = S > 0; X = np.where(dis, X - S * gx / gl, X); Y = np.where(dis, Y - S * gy / gl, Y)
    d = np.where(dis, 0, -S); ic = S < -0.05 * h; hc = ic[:-1, :-1] | ic[1:, :-1] | ic[:-1, 1:] | ic[1:, 1:]
    n, m = S.shape; I = np.arange(n * m).reshape(n, m); F = np.stack([I[:-1, :-1][hc], I[:-1, 1:][hc], I[1:, 1:][hc], I[1:, :-1][hc]], -1)
    Z = np.broadcast_to(z(X, Y, d), X.shape); kul = np.unique(F); ye = np.full(n * m, -1); ye[kul] = np.arange(len(kul)); F = ye[F]
    P = np.stack([X.ravel()[kul], Y.ravel()[kul], np.asarray(Z, np.float64).ravel()[kul]], -1); oz = {k: np.broadcast_to(f(X, Y, d), X.shape).ravel()[kul] for k, f in (ozn or {}).items()}
    if etek:
        E = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 3]], F[:, [3, 0]]]); key = np.sort(E, 1); u, inv, c = np.unique(key[:, 0].astype(np.int64) * (len(P) + 1) + key[:, 1], return_inverse=True, return_counts=True); B = E[c[inv.ravel()] == 1]
        bv = np.unique(B); mp = np.full(len(P), -1); mp[bv] = np.arange(len(bv)) + len(P); Q = P[bv].copy(); Q[:, 2] -= etek; F = np.vstack([F, np.stack([B[:, 1], B[:, 0], mp[B[:, 0]], mp[B[:, 1]]], -1)]); P = np.vstack([P, Q]); oz = {k: np.r_[a, a[bv]] for k, a in oz.items()}
    return ag(ad, P, F, mat, oz)

def yuv(d, r): t = np.clip(1 - np.asarray(d) / r, 0, 1); return r * np.sqrt(np.maximum(1 - t * t, 0))       # çeyrek daire kenar

def izgara(P, mat, ozn=None, kapali=False, ad='s'):
    """(n, m, 3) nokta ızgarası → yüzey; m yönü kapalı olabilir."""
    n, m = P.shape[:2]; I = np.arange(n * m).reshape(n, m)
    if kapali: J = np.roll(I, -1, 1); F = np.stack([I[:-1], J[:-1], J[1:], I[1:]], -1).reshape(-1, 4)
    else: F = np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 4)
    return ag(ad, P.reshape(-1, 3), F, mat, ozn)

def _cerceve(c):
    t = np.gradient(c, axis=0); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9); u = np.zeros_like(c); a = np.array([0, 0, 1.0]) if abs(t[0][2]) < 0.9 else np.array([1.0, 0, 0])
    u[0] = a - t[0] * (a @ t[0]); u[0] /= np.linalg.norm(u[0])
    for i in range(1, len(c)):
        v = u[i - 1] - t[i] * (u[i - 1] @ t[i]); u[i] = v / max(np.linalg.norm(v), 1e-9)
    return t, u, np.cross(t, u)

def boru(pts, r, mat, n=80, na=28, uc=True, ez=1.0, egri=True, ad='boru', ozn=None, kapali=False):
    """Yol boyunca boru; r sayı ya da t → yarıçap işlevi. Uçlar yarım küre."""
    c = catmull(pts, n, kapali) if egri else np.stack([np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(pts)), np.array(pts, float)[:, k]) for k in range(3)], -1)
    if kapali: c = np.vstack([c, c[:1]]); n = len(c)
    t = np.linspace(0, 1, n); R = np.array([r(q) for q in t]) if callable(r) else np.full(n, float(r)); T, U, W = _cerceve(c)
    if uc and not kapali:
        k = 7; f = np.linspace(0, math.pi / 2, k)[:-1]
        c = np.vstack([[c[0] - T[0] * R[0] * math.cos(q) for q in f], c, [c[-1] + T[-1] * R[-1] * math.cos(q) for q in f[::-1]]]); R = np.r_[[R[0] * max(math.sin(q), .01) for q in f], R, [R[-1] * max(math.sin(q), .01) for q in f[::-1]]]
        U = np.vstack([np.repeat(U[:1], k - 1, 0), U, np.repeat(U[-1:], k - 1, 0)]); W = np.vstack([np.repeat(W[:1], k - 1, 0), W, np.repeat(W[-1:], k - 1, 0)]); t = np.r_[np.zeros(k - 1), t, np.ones(k - 1)]
    a = np.linspace(0, 2 * np.pi, na, endpoint=False); P = c[:, None] + (U[:, None] * np.cos(a)[None, :, None] + W[:, None] * np.sin(a)[None, :, None] * ez) * R[:, None, None]
    return izgara(P, mat, dict({'t': np.repeat(t, na)}, **(ozn or {})), True, ad)

def halat(pts, r, mat, sar=2.4, n=None, egri=True, kapali=False, ad='halat', ez=1.0):
    """Üç tutam bükülmüş halat; sar = bükülme sıklığı."""
    c = catmull(pts, 400, kapali) if egri else np.array(pts, float); c = np.vstack([c, c[:1]]) if kapali else c
    L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; n = n or max(24, int(L[-1] / r * 5)); s = np.linspace(0, L[-1], n); c = np.stack([np.interp(s, L, c[:, k]) for k in range(3)], -1)
    tw = sar / 3 / r; na = 42; T, U, W = _cerceve(c)
    if kapali:   # tam tutam adımına yuvarla + çerçevenin kapanma açısını dağıt
        adim = 2 * np.pi / 3; tw = adim * max(1, round(tw * L[-1] / adim)) / L[-1]
        e = math.atan2(U[-1] @ W[0], U[-1] @ U[0]); d = -e * s / L[-1]; U, W = U * np.cos(d)[:, None] + W * np.sin(d)[:, None], W * np.cos(d)[:, None] - U * np.sin(d)[:, None]
    a = np.linspace(0, 2 * np.pi, na, endpoint=False); f = a[None] - tw * s[:, None]; q = (f + np.pi / 3) % (2 * np.pi / 3) - np.pi / 3
    cc, rr = 0.46 * r, 0.56 * r; R = cc * np.cos(q) + np.sqrt(np.maximum(rr * rr - (cc * np.sin(q)) ** 2, 0)); uc = np.ones(n)
    if not kapali: uc = np.sqrt(np.clip(np.minimum(s, L[-1] - s) / (0.8 * r), 0.0, 1)) * 0.999 + 0.001
    P = c[:, None] + (U[:, None] * np.cos(a)[None, :, None] + W[:, None] * np.sin(a)[None, :, None] * ez) * (R * uc[:, None])[..., None]
    return izgara(P, mat, {'oluk': np.abs(q) / (np.pi / 3), 'lu': np.repeat(s, na) / r, 'lv': f}, True, ad)

def sarim(eks0, eks1, R, r, tur, mat, faz=0.0, Ry=None):
    """eks0 → eks1 ekseni çevresinde sarmal halat (bağlama). R: sargı yarıçapı (Ry: ekrana dik yöndeki yarıçap)."""
    a, b = np.array(eks0, float), np.array(eks1, float); t = np.linspace(0, 1, int(40 * tur) + 2); e = (b - a) / np.linalg.norm(b - a); z = np.array([0, 0, 1.0]); y = np.cross(z, e); w = 2 * np.pi * tur * t + faz; Ry = Ry or R
    return halat(a + (b - a) * t[:, None] + y * (np.cos(w) * R)[:, None] + z * (np.sin(w) * Ry)[:, None], r, mat, egri=False)

def donel(prof, mat, na=72, eksen='y', ad='donel', ozn=None):
    """prof [(yarıçap, yükseklik)…] dönel cisim."""
    p = np.array(prof, float); a = np.linspace(0, 2 * np.pi, na, endpoint=False); r, h = p[:, 0][:, None], p[:, 1][:, None] * np.ones((1, na)); x, z = r * np.cos(a), r * np.sin(a)
    P = np.stack([x, h, -z], -1) if eksen == 'y' else np.stack([x, z, h], -1); L = np.r_[0, np.cumsum(np.hypot(np.diff(p[:, 0]), np.diff(p[:, 1])))]
    return izgara(P, mat, dict({'t': np.repeat(L / L[-1], na)}, **(ozn or {})), True, ad)

def prof_yumusat(p, r, n=5):
    """Dönel profilin iç köşelerini yuvarlar."""
    p = [np.array(q, float) for q in p]; o = [p[0]]
    for i in range(1, len(p) - 1):
        a, b, c = p[i - 1], p[i], p[i + 1]; u, v = a - b, c - b; lu, lv = np.linalg.norm(u), np.linalg.norm(v); k = min(r, lu * .48, lv * .48)
        for t in np.linspace(0, 1, n): o.append((1 - t) ** 2 * (b + u / lu * k) + 2 * t * (1 - t) * b + t * t * (b + v / lv * k))
    o.append(p[-1]); return np.array(o)

def kutu(w, h, d, mat, pah=0.05, yer=(0, 0, 0), don=(0, 0, 0), seg=4, ad='kutu', bol=0, oyn=0.0, tohum=0):
    """Yuvarlak kenarlı kutu (tam ölçüler). oyn: hafif el işi eğriliği."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0); bmesh.ops.scale(bm, vec=(w, h, d), verts=bm.verts)
    if pah: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(pah, w * .49, h * .49, d * .49), segments=seg, profile=0.5, affect='EDGES')
    if bol or oyn: bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > max(w, h, d) * 0.2], cuts=bol or 8, use_grid_fill=True)
    if oyn:
        for v in bm.verts:
            q = v.co * 1.7 / max(w, h, d); v.co += OR.MN.noise_vector(q + V((tohum * 7.3, tohum * 3.1, 1))) * oyn
    me = bpy.data.meshes.new(ad); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    me.materials.append(mat); o = bul(bpy.data.objects.new(ad, me)); o.location = yer; o.rotation_euler = [math.radians(q) for q in don]
    if not oyn: yumusak_aci(o)
    return o

def yumusak_aci(o, aci=40):
    for q in bpy.context.selected_objects: q.select_set(False)
    bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(aci)); o.select_set(False)

def levha(yollar, kal, mat, pah=0.04, seg=5, kubbe=0.0, kub_r=0.3, vok=0.0, yer=(0, 0, 0), don=(0, 0, 0), ad='levha', arka=False):
    """2B dış hat(lar) → kalınlıklı, kenarı yuvarlak levha (delik için ikinci yol). vok > 0: voksel örgü (+ kubbe: şişkin, akıcı)."""
    if not isinstance(yollar, list) or np.ndim(yollar[0]) == 1: yollar = [yollar]
    cu = bpy.data.curves.new(ad, 'CURVE'); cu.dimensions = '2D'; cu.fill_mode = 'BOTH'; cu.extrude = max(kal / 2 - pah, 0.001); cu.bevel_depth = pah; cu.bevel_resolution = seg; cu.offset = -pah
    for y in yollar:
        y = np.asarray(y, float); sp = cu.splines.new('POLY'); sp.points.add(len(y) - 1); sp.use_cyclic_u = True
        for q, p in zip(sp.points, y): q.co = (p[0], p[1], 0, 1)
    o = bul(bpy.data.objects.new(ad, cu)); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); o = bul(bpy.data.objects.new(ad, me))
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bm.to_mesh(me); bm.free()
    if vok:
        md = o.modifiers.new('v', 'REMESH'); md.mode = 'VOXEL'; md.voxel_size = vok; md.use_smooth_shade = True; sm = o.modifiers.new('s', 'SMOOTH'); sm.factor = 0.5; sm.iterations = 6
        bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me
    if kubbe:
        P = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3); d = np.full(len(P), 1e9)
        for y in yollar: d = np.minimum(d, np.abs(sd_cokgen(P[:, 0].astype(float), P[:, 1].astype(float), np.asarray(y)[:, :2])))
        k = np.clip(d / kub_r, 0, 1); k = np.sqrt(1 - (1 - k) ** 2); on = P[:, 2] > 0; P[:, 2] += kubbe * k * np.where(on, 1, -1 if arka else 0); me.vertices.foreach_set('co', P.ravel())
        at = me.attributes.new('ic', 'FLOAT', 'POINT'); at.data.foreach_set('value', k.astype(np.float32))
    me.polygons.foreach_set('use_smooth', np.ones(len(me.polygons), bool)); me.materials.clear(); me.materials.append(mat); me.update()
    if not vok: yumusak_aci(o)
    o.location = yer; o.rotation_euler = [math.radians(q) for q in don]; return o

def kure(yer, r, mat, olc=(1, 1, 1), don=(0, 0, 0), seg=48, ad='kure', girinti=0.0, frek=3.0, tohum=0):
    """Küre / elipsoit; girinti: gürültüyle yumru."""
    a = np.linspace(0, 2 * np.pi, seg, endpoint=False); f = np.linspace(0.0008, np.pi - 0.0008, seg // 2 + 1); A, Fi = np.meshgrid(a, f); D = np.stack([np.sin(Fi) * np.cos(A), np.sin(Fi) * np.sin(A), np.cos(Fi)], -1); R = np.ones(A.shape)
    if girinti: R = 1 + girinti * np.array([[OR.MN.noise(V(q) * frek + V((tohum, 0, 0))) for q in s] for s in D])
    o = izgara(D[:, ::-1] * R[:, ::-1, None] * r * np.array(olc), mat, {'t': (1 - np.cos(Fi)) / 2}, True, ad); o.location = yer; o.rotation_euler = [math.radians(q) for q in don]; return o

def yaprak(L, W, mat, yer=(0, 0, 0), don=(0, 0, 0), kiv=0.35, kat=0.22, uc=1.35, ad='yaprak', nu=60, nv=25):
    """Damarlı yaprak: +Y yönünde uzar. kiv: boyuna kıvrım, kat: orta damardan katlanma."""
    t = np.linspace(0, 1, nu); s = np.linspace(-1, 1, nv); T, S = np.meshgrid(t, s, indexing='ij'); w = W * np.sin(np.pi * np.clip(T, 0, 1) ** (1 / uc)) ** 0.8
    yan = np.abs(np.mod(T * 7 - np.abs(S) * 1.5, 1) - 0.5) * 2; Zk = -kiv * L * T ** 2 * 0.9 + kat * w * np.abs(S) ** 1.2 - 0.018 * L * (1 - yan) * (np.abs(S) > 0.04) * np.abs(S)
    P = np.stack([S * w, L * (T - 0.10 * kiv * T ** 2), Zk], -1); o = izgara(P, mat, {'t': T, 's': S}, False, ad); md = o.modifiers.new('k', 'SOLIDIFY'); md.thickness = 0.012 * L; o.location = yer; o.rotation_euler = [math.radians(q) for q in don]; return o

def yosun(noktalar, mat, r=0.12, tohum=0, tuy=90, bas=0.55, ad='yosun'):
    """Yosun öbekleri: yumru + kısa tüyler. noktalar [(x, y, z, ölçek)]."""
    R = np.random.default_rng(tohum); PP, FF, TT = [], [], []; n0 = 0
    for (x, y, z, k) in noktalar:
        rr = r * k; na, nf = 26, 9; a = np.linspace(0, 2 * np.pi, na, endpoint=False); f = np.linspace(0.02, np.pi * 0.62, nf); A, Fi = np.meshgrid(a, f); D = np.stack([np.sin(Fi) * np.cos(A), np.sin(Fi) * np.sin(A), np.cos(Fi)], -1)
        q = 1 + 0.32 * np.array([[OR.MN.noise(V(v) * 2.3 + V((x * 9 + tohum, y * 9, 0))) for v in s] for s in D]); P = D * q[..., None] * rr * np.array([1, 1, bas]); I = np.arange(na * nf).reshape(nf, na); J = np.roll(I, -1, 1)
        PP.append(P.reshape(-1, 3) + (x, y, z)); FF.append(np.stack([I[:-1], I[1:], J[1:], J[:-1]], -1).reshape(-1, 4) + n0); TT.append(np.clip(0.15 + 0.4 * D[..., 2] + 0.5 * (q - 1), 0, 1).ravel()); n0 += na * nf
        m = int(tuy * 2.2 * k); th = R.uniform(0, 2 * np.pi, m); ph = np.arccos(R.uniform(0.02, 1, m)); d = np.stack([np.sin(ph) * np.cos(th), np.sin(ph) * np.sin(th), np.cos(ph)], -1); kok = d * rr * np.array([1, 1, bas]) * 0.93 + (x, y, z)
        e = d + R.normal(0, 0.45, (m, 3)); e /= np.linalg.norm(e, axis=1, keepdims=True); L = rr * R.uniform(0.14, 0.30, m)[:, None]; y_ = np.cross(e, R.normal(0, 1, (m, 3))); y_ /= np.linalg.norm(y_, axis=1, keepdims=True); g = rr * 0.085
        PP.append(np.stack([kok - y_ * g, kok + y_ * g, kok + e * L + y_ * g * .55, kok + e * L - y_ * g * .55], 1).reshape(-1, 3)); FF.append(np.arange(m * 4).reshape(m, 4) + n0); u = R.uniform(0.2, 1, m)[:, None]; TT.append((np.array([[0.1, 0.1, .9, .9]]) * (0.4 + 0.6 * u)).ravel()); n0 += m * 4
    return ag(ad, np.vstack(PP), np.vstack(FF), mat, {'t': np.concatenate(TT)})

def grup(objs=None, don=(0, 0, 0), yer=(0, 0, 0), olc=1.0):
    """Verilen (ya da ebeveynsiz bütün) ağları boş bir nesneye bağlar ve döndürür."""
    objs = objs or [o for o in bpy.context.scene.objects if o.type in ('MESH', 'EMPTY') and o.parent is None]; e = bul(bpy.data.objects.new('grup', None))
    for o in objs: o.parent = e
    e.rotation_euler = [math.radians(q) for q in don]; e.location = yer; e.scale = (olc,) * 3 if np.isscalar(olc) else olc; return e

def otur(pay=0.93, yukari=0.0, oran=1.0):
    """Sahnedeki bütün ağları tuvale (±oran × ±1) ortalayıp doldurur: bütün simgeler aynı doluluk payında."""
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); lo, hi = np.full(2, 1e9), np.full(2, -1e9)
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        ev = o.evaluated_get(dg); me = ev.to_mesh(); P = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3); mw = np.array(o.matrix_world); Q = P @ mw[:3, :3].T + mw[:3, 3]; lo = np.minimum(lo, Q[:, :2].min(0)); hi = np.maximum(hi, Q[:, :2].max(0)); ev.to_mesh_clear()
    w, h = hi - lo; k = min(2 * oran * pay / w, 2 * pay / h); e = bul(bpy.data.objects.new('otur', None))
    for o in [o for o in bpy.context.scene.objects if o.parent is None and o is not e and o.type in ('MESH', 'EMPTY')]: o.parent = e
    e.scale = (k, k, k); c = (lo + hi) / 2 * k; e.location = (-c[0], -c[1] + yukari, 0); return k

# ================================================================== malzemeler

AHSAP = {
    'bal': ('#6e3a16', '#a9652b', '#cf8d46', '#e8b46c'), 'acik': ('#94602f', '#c99355', '#e3b87c', '#f3d6a2'), 'koyu': ('#2c160b', '#4a2814', '#66391c', '#80502a'),
    'kiremit': ('#5a2313', '#8f3f20', '#b95c30', '#d9824c'), 'gri': ('#6b5a49', '#99846b', '#beaa8c', '#dccbae'), 'krem': ('#c09a68', '#e6cda0', '#f5e6c4', '#fff6e0'),
    'altin': ('#b5690c', '#f0a81c', '#ffcf3a', '#ffe98c'), 'yesil': ('#23562a', '#3f8a3c', '#63b04e', '#92d070'), 'turkuaz': ('#0f5a62', '#1f8e93', '#46b9b6', '#86dccf'), 'mercan': ('#8a2a1e', '#c94a33', '#e8694a', '#f79a78'),
}

def ahsap(ton='bal', eks='x', olcek=1.0, budak=(), damar=1.0, puruz=0.55, kabart=0.35, tohum=0.0, cila=0.12):
    """Oyulmuş sıcak ahşap: lif + yıl çizgisi + budak. eks: damar yönü. 'aydin' özniteliği (−1..1): yıpranmış açık kenar / koyu oyuk."""
    c = AHSAP[ton] if isinstance(ton, str) else ton; m, g = new_mat('ahsap'); p = g.obj(); x, y, z = g.xyz(p); u, v, w = {'x': (x, y, z), 'y': (y, x, z), 'z': (z, x, y)}[eks]
    kd = None
    for (bx, by, br) in budak:                       # budak: lifler çevresinden dolanır, içi halkalı
        dx = g.math('SUBTRACT', u, bx); dy = g.math('SUBTRACT', v, by); dd = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', g.math('MULTIPLY', dx, dx), 0.42), g.math('MULTIPLY', dy, dy)))
        k = g.rng(dd, br * 0.2, br * 2.6, 1.0, 0.0); v = g.math('SUBTRACT', v, g.math('MULTIPLY', g.math('MULTIPLY', dy, k), 0.82)); hal = g.math('MULTIPLY', g.math('MULTIPLY_ADD', g.math('SINE', g.math('MULTIPLY', dd, 8.3 / br)), 0.5, 0.5), g.rng(dd, br * 0.75, br * 1.2, 1.0, 0.0)); hal = g.math('ADD', hal, g.rng(dd, br * 0.12, br * 0.6, 0.75, 0.0)); kd = hal if kd is None else g.math('MAXIMUM', kd, hal)
    cb = g.n.new('ShaderNodeCombineXYZ'); g._in(cb.inputs[0], g.math('MULTIPLY', u, 0.16)); g._in(cb.inputs[1], v); g._in(cb.inputs[2], g.math('ADD', w, float(tohum) * 3.7)); q = cb.outputs[0]
    iri = g.noise(q, 3.1 * olcek, 3, 0.5); cz = g.math('SINE', g.math('MULTIPLY', g.math('ADD', iri, g.math('MULTIPLY', v, 0.35 * olcek)), 44.0)); cz = g.rng(cz, -0.2, 1.0)      # yıl çizgileri
    lif = g.noise(q, 26.0 * olcek, 4, 0.65); f = g.math('ADD', g.math('ADD', g.math('MULTIPLY', iri, 0.55), g.math('MULTIPLY', cz, 0.2 * damar)), g.math('MULTIPLY', lif, 0.42))
    f = g.math('ADD', f, g.math('MULTIPLY', g.attr('aydin'), 0.5)); col = g.ramp(f, [(0.22, c[0]), (0.44, c[1]), (0.68, c[2]), (0.98, c[3])])
    if kd is not None: col = g.mix(g.math('MULTIPLY', kd, 0.62), col, c[0])
    hh = g.math('ADD', g.math('MULTIPLY', cz, 0.45 * damar), g.math('MULTIPLY', lif, 0.75)); g.out(col, g.math('MULTIPLY_ADD', lif, 0.2, puruz - 0.1), g.bump(hh, kabart, 0.03)); g.b.inputs['Coat Weight'].default_value = cila; g.b.inputs['Coat Roughness'].default_value = 0.35; g.b.inputs['Specular IOR Level'].default_value = 0.35; return m

def kesit(ton=('#8a5524', '#c98f4e', '#e9c083', '#f8dfae'), merkez=(0.0, 0.0), sik=9.0, tohum=0.0, eks='z', koyu=1.0):
    """Ağaç kesiti: yaş halkaları, öz, ince ışın çatlakları."""
    m, g = new_mat('kesit'); x, y, z = g.xyz(g.obj()); a, b = {'z': (x, y), 'x': (y, z), 'y': (x, z)}[eks]; a = g.math('SUBTRACT', a, merkez[0]); b = g.math('SUBTRACT', b, merkez[1])
    cb = g.n.new('ShaderNodeCombineXYZ'); g._in(cb.inputs[0], a); g._in(cb.inputs[1], b); g._in(cb.inputs[2], float(tohum * 5.0)); q = cb.outputs[0]; r = g.math('SQRT', g.math('ADD', g.math('MULTIPLY', a, a), g.math('MULTIPLY', b, b)))
    rr = g.math('ADD', r, g.math('MULTIPLY', g.math('SUBTRACT', g.noise(q, 1.6, 3), 0.5), 0.2)); s = g.math('FRACT', g.math('MULTIPLY', rr, sik)); hal = g.math('MULTIPLY', g.rng(s, 0.35, 0.95), g.rng(s, 0.95, 1.0, 1.0, 0.0))
    ge = g.noise(q, 3.0, 3); ince = g.noise(q, 55.0, 3, 0.6); aci = g.math('ARCTAN2', b, a); cc = g.n.new('ShaderNodeCombineXYZ'); g._in(cc.inputs[0], g.math('MULTIPLY', aci, 5.0)); g._in(cc.inputs[1], g.math('MULTIPLY', r, 0.7)); g._in(cc.inputs[2], float(tohum)); isn = g.noise(cc.outputs[0], 6.0, 3, 0.6)
    f = g.math('ADD', g.math('ADD', g.math('MULTIPLY_ADD', hal, -0.30 * koyu, 0.72), g.math('MULTIPLY', g.math('SUBTRACT', ge, 0.5), 0.4)), g.math('MULTIPLY', g.math('SUBTRACT', isn, 0.5), 0.28)); f = g.math('SUBTRACT', f, g.rng(r, 0.0, 0.09, 0.4, 0.0)); f = g.math('ADD', f, g.math('MULTIPLY', g.attr('aydin'), 0.5))
    col = g.ramp(f, [(0.1, ton[0]), (0.4, ton[1]), (0.68, ton[2]), (0.95, ton[3])]); g.out(col, 0.6, g.bump(g.math('ADD', g.math('MULTIPLY', hal, -0.6), g.math('MULTIPLY', ince, 0.4)), 0.3, 0.02)); g.b.inputs['Specular IOR Level'].default_value = 0.3; return m

def kabuk(c=('#2b1a10', '#573721', '#86603c', '#a98a62'), olcek=1.0):
    m, g = new_mat('kabuk'); o = g.attr('oluk'); n = g.noise(g.obj(), 16 * olcek, 5, 0.65); f = g.math('ADD', g.math('MULTIPLY', o, 0.75), g.math('MULTIPLY', n, 0.35)); g.out(g.ramp(f, [(0.15, c[0]), (0.45, c[1]), (0.8, c[2]), (1.0, c[3])]), 0.85, g.bump(n, 0.6, 0.03)); g.b.inputs['Specular IOR Level'].default_value = 0.2; return m

CAM = {
    'yesil': ('#0b4a2a', '#1f8a3c', '#4fb548', '#b4e86c'), 'mavi': ('#0b3474', '#1a6cb8', '#3f9fdc', '#a2e2f7'), 'turuncu': ('#7d2f06', '#c9640f', '#ee9226', '#ffd676'), 'pembe': ('#6e0f36', '#b92a5a', '#e2557f', '#ffb3bd'),
    'kirmizi': ('#7a0a18', '#cc1f2f', '#ee4a4c', '#ffa28e'), 'bal': ('#7d3602', '#cf7008', '#f59a1a', '#ffd666'), 'deniz': ('#0a5a78', '#1c98bd', '#4cc6dd', '#b4f3ee'), 'turkuaz': ('#07605f', '#159a92', '#45c9b6', '#b0f5dc'), 'mor': ('#3f2280', '#7046c0', '#9d76e2', '#d9c2ff'), 'beyaz': ('#8fb0b6', '#cfe3e2', '#eef6f1', '#ffffff'),
}

def cam(ton='yesil', isik=0.30, olcek=1.0, duz=False, puruz=0.30, dalga=0.10, tohum=0.0):
    """Deniz camı: ışığa ters yanda (sağ alt) içi aydınlanır, kenarı koyu ve doygun, yüzeyi nemli taş gibi. duz: yatay uzayacak yüz (bulutsuz)."""
    c = CAM[ton] if isinstance(ton, str) else ton; m, g = new_mat('cam'); geo = g.n.new('ShaderNodeNewGeometry'); nx, ny, nz = g.xyz(geo.outputs['Normal'])      # kamera −Z'ye bakar: dünya = ekran ekseni
    lw = g.n.new('ShaderNodeLayerWeight'); lw.inputs['Blend'].default_value = 0.35; ken = lw.outputs['Facing']; p = g.obj()
    alt = g.math('ADD', g.math('MULTIPLY', nx, 0.34), g.math('MULTIPLY', ny, -0.62)); f = g.math('ADD', 0.50, g.math('MULTIPLY', alt, 0.62)); f = g.math('SUBTRACT', f, g.math('MULTIPLY', g.math('POWER', ken, 2.2), 0.42))
    f = g.math('ADD', f, g.math('MULTIPLY', g.attr('ic'), 0.10)); f = g.math('ADD', f, g.math('MULTIPLY', g.attr('aydin'), 0.5))
    f = g.math('SUBTRACT', f, g.math('MULTIPLY', g.attr('dik'), 0.15))
    if not duz: f = g.math('ADD', f, g.math('MULTIPLY', g.math('SUBTRACT', g.noise(g.mapping(p, loc=(tohum, 0, 0)), 1.6 * olcek, 3), 0.5), 0.34))
    col = g.ramp(f, [(0.10, c[0]), (0.38, c[1]), (0.62, c[2]), (0.95, c[3])]); n1 = g.noise(p, 2.6 * olcek, 2) if not duz else None; n2 = g.noise(p, 60 * olcek, 2, 0.6)
    h = g.math('MULTIPLY', n2, 0.04); h = g.math('ADD', h, n1) if n1 is not None else h; nr = g.bump(h, dalga, 0.18 if not duz else 0.05); g.out(col, g.math('MULTIPLY_ADD', n2, 0.12, puruz), nr)
    b = g.b.inputs; b['Subsurface Weight'].default_value = 0.35; b['Subsurface Radius'].default_value = (0.25, 0.25, 0.25); b['Subsurface Scale'].default_value = 0.6; g._in(b['Emission Color'], col); b['Emission Strength'].default_value = isik; b['Coat Weight'].default_value = 0.55; b['Coat Roughness'].default_value = 0.16; b['Specular IOR Level'].default_value = 0.45; return m

def parsomen(c=('#8a5420', '#c79352', '#efd9a6', '#fbf0d2', '#fffaea'), duz=False, lif=1.0):
    """Elyaflı parşömen; 'yanik' (0..1) kenarı kavurur. duz: uzayan orta (yalnız çok hafif lif)."""
    m, g = new_mat('parsomen'); p = g.obj(); n1 = g.noise(p, 1.3, 4); n2 = g.noise(p, 40, 3, 0.6); l1 = g.noise(g.mapping(p, (2.2, 46, 1), rot=(0, 0, 0.35)), 1.0, 3, 0.6); l2 = g.noise(g.mapping(p, (40, 2.0, 1), rot=(0, 0, 0.6)), 1.0, 3, 0.6); li = g.math('MAXIMUM', g.rng(l1, 0.62, 0.74), g.rng(l2, 0.64, 0.76))
    f = g.math('ADD', 0.80, g.math('MULTIPLY', g.math('SUBTRACT', n1, 0.5), 0.0 if duz else 0.30)); f = g.math('SUBTRACT', f, g.math('MULTIPLY', li, 0.09 * lif)); f = g.math('ADD', f, g.math('MULTIPLY', g.math('SUBTRACT', n2, 0.5), 0.05)); yn = g.attr('yanik'); f = g.math('SUBTRACT', f, g.math('MULTIPLY', yn, 0.72))
    f = g.math('ADD', f, g.math('MULTIPLY', g.attr('aydin'), 0.4)); g.out(g.ramp(f, [(0.05, c[0]), (0.28, c[1]), (0.55, c[2]), (0.76, c[3]), (0.95, c[4])]), 0.85, g.bump(g.math('ADD', g.math('MULTIPLY', n2, 0.4), g.math('MULTIPLY', li, 0.5)), 0.18, 0.02)); g.b.inputs['Specular IOR Level'].default_value = 0.2; return m

def kumas(c=('#123f8c', '#2a72c4', '#4f9fe0'), sik=34.0, kabart=0.5, desen=None, tohum=0.0, puruz=0.85):
    """Dokuma kumaş: çapraz geçen iplikler + 'aydin' (kıvrım). desen(g, x, y, col) → renk (şerit, nokta …)."""
    m, g = new_mat('kumas'); p = g.obj(); x, y, z = g.xyz(p); wx = g.math('MULTIPLY_ADD', g.math('SINE', g.math('MULTIPLY', x, sik * 3.1416)), 0.5, 0.5); wy = g.math('MULTIPLY_ADD', g.math('SINE', g.math('MULTIPLY', y, sik * 3.1416)), 0.5, 0.5)
    d = g.math('MAXIMUM', g.math('MULTIPLY', wx, 0.8), wy); n = g.noise(g.mapping(p, (3, 26, 3), loc=(tohum, 0, 0)), 1.0, 3); f = g.math('ADD', g.math('MULTIPLY', n, 0.5), g.math('MULTIPLY_ADD', d, 0.12, 0.22)); f = g.math('ADD', f, g.math('MULTIPLY', g.attr('aydin'), 0.5)); col = g.ramp(f, [(0.12, c[0]), (0.48, c[1]), (0.86, c[2])])
    if desen: col = desen(g, x, y, col)
    g.out(col, puruz, g.bump(d, kabart, 0.02)); g.b.inputs['Sheen Weight'].default_value = 0.25; g.b.inputs['Specular IOR Level'].default_value = 0.2; return m

def halat_m(c=('#5b3a1a', '#a87c43', '#d9b578', '#f2dcab')):
    m, g = new_mat('halat'); cb = g.n.new('ShaderNodeCombineXYZ'); g._in(cb.inputs[0], g.math('MULTIPLY', g.attr('lv'), 7.0)); g._in(cb.inputs[1], g.math('MULTIPLY', g.attr('lu'), 0.45)); n = g.noise(cb.outputs[0], 1.6, 4, 0.65); o = g.math('POWER', g.attr('oluk'), 3.0)
    g.out(g.ramp(g.math('SUBTRACT', g.math('MULTIPLY_ADD', n, 0.6, 0.42), g.math('MULTIPLY', o, 0.72)), [(0.05, c[0]), (0.35, c[1]), (0.66, c[2]), (0.95, c[3])]), 0.9, g.bump(n, 0.55, 0.02)); g.b.inputs['Specular IOR Level'].default_value = 0.15; return m

def metal(c='#e0a63c', puruz=0.28, koyu='#8a5418'):
    m, g = new_mat('metal'); n = g.noise(g.obj(), 7, 4); g.out(g.mix(g.rng(n, 0.35, 0.75, 0.0, 0.45), c, koyu), g.math('MULTIPLY_ADD', n, 0.18, puruz - 0.06), g.bump(n, 0.08, 0.05), 0.85); return m
def pirinc(): return metal('#eab54a', 0.30, '#a8691f')

def duz(h, puruz=0.55, cila=0.0, sss=0.0, isik=0.0, kab=0.0, olcek=8.0):
    m, g = new_mat('duz'); n = g.noise(g.obj(), olcek, 3); a = srgb(h); col = g.mix(g.rng(n, 0.3, 0.7), tuple(q * 0.88 for q in a) + (1.0,), tuple(min(q * 1.14 + 0.004, 1.0) for q in a) + (1.0,)); g.out(col, puruz, g.bump(n, 0.12 + abs(kab), 0.03)); b = g.b.inputs; b['Coat Weight'].default_value = cila; b['Coat Roughness'].default_value = 0.2; b['Subsurface Weight'].default_value = sss; b['Subsurface Scale'].default_value = 0.1
    if isik: b['Emission Color'].default_value = C(h); b['Emission Strength'].default_value = isik
    return m

def deri(c=('#4a2310', '#8a4a22', '#b87038')):
    m, g = new_mat('deri'); p = g.obj(); v = g.vor(p, 22); n = g.noise(p, 3.0, 4); f = g.math('ADD', g.math('MULTIPLY', n, 0.7), g.math('ADD', g.math('MULTIPLY', v, 0.10), g.math('MULTIPLY', g.attr('aydin'), 0.5))); g.out(g.ramp(f, [(0.2, c[0]), (0.5, c[1]), (0.85, c[2])]), 0.55, g.bump(g.math('ADD', v, g.noise(p, 40, 3)), 0.25, 0.03)); g.b.inputs['Coat Weight'].default_value = 0.15; return m

def tas(c=('#b79f78', '#e2cfa8', '#f6e9cb', '#fff8e6')):
    m, g = new_mat('tas'); p = g.obj(); n = g.noise(p, 2.2, 4); k = g.noise(p, 70, 3, 0.7); f = g.math('ADD', g.math('ADD', 0.34, g.math('MULTIPLY', n, 0.5)), g.math('MULTIPLY', g.math('SUBTRACT', k, 0.5), 0.35)); f = g.math('ADD', f, g.math('MULTIPLY', g.attr('aydin'), 0.5)); g.out(g.ramp(f, [(0.1, c[0]), (0.42, c[1]), (0.68, c[2]), (0.95, c[3])]), 0.8, g.bump(k, 0.12, 0.02)); return m

def yaprak_m(c=('#2c6b22', '#58a531', '#a5d44f')):
    m, g = new_mat('yaprak'); t = g.attr('t'); s = g.math('ABSOLUTE', g.attr('s')); yan = g.math('ABSOLUTE', g.math('SUBTRACT', g.math('FRACT', g.math('SUBTRACT', g.math('MULTIPLY', t, 7.0), g.math('MULTIPLY', s, 1.5))), 0.5)); dam = g.math('MAXIMUM', g.rng(s, 0.03, 0.13, 1.0, 0.0), g.math('MULTIPLY', g.rng(yan, 0.0, 0.12, 0.55, 0.0), g.rng(s, 0.6, 0.9, 1.0, 0.0)))
    col = g.ramp(g.math('ADD', g.math('MULTIPLY', t, 0.75), g.math('MULTIPLY', g.noise(g.obj(), 5, 3), 0.3)), [(0.1, c[0]), (0.5, c[1]), (0.95, c[2])]); g.out(g.mix(g.math('MULTIPLY', dam, 0.55), col, c[2]), 0.42); b = g.b.inputs; b['Coat Weight'].default_value = 0.2; b['Subsurface Weight'].default_value = 0.2; b['Subsurface Scale'].default_value = 0.08; return m

def yosun_m(c=('#1f4a16', '#4f8a25', '#9cc944')):
    m, g = new_mat('yosun'); g.out(g.ramp(g.math('ADD', g.attr('t'), g.math('MULTIPLY', g.math('SUBTRACT', g.noise(g.obj(), 9, 3), 0.5), 0.5)), [(0.05, c[0]), (0.42, c[1]), (0.95, c[2])]), 0.9); g.b.inputs['Sheen Weight'].default_value = 0.3; g.b.inputs['Specular IOR Level'].default_value = 0.2; return m

# ================================================================== küçük hazır öğeler

def civi(x, y, z, r, mat):
    o = donel([(0.001, 0.62 * r), (0.35 * r, 0.58 * r), (0.7 * r, 0.40 * r), (0.93 * r, 0.14 * r), (r, 0.0), (r, -0.3 * r)], mat, 32, 'z'); o.location = (x, y, z); return o

def dal(x, y, z, aci, mat_y, olc=1.0, adet=3, tohum=0):
    """Küçük yaprak dalı: (x, y) kökünden aci yönüne (derece, 0 = +Y, artı = sola)."""
    R = np.random.default_rng(tohum); o = []
    for i in range(adet):
        a = aci + (i - (adet - 1) / 2) * (46 if adet > 2 else 58) + R.uniform(-6, 6); L = olc * (0.34 if i == adet // 2 else 0.28) * R.uniform(0.92, 1.08); o.append(yaprak(L, L * 0.30, mat_y, (x, y, z + 0.02 * i), (R.uniform(8, 20), R.uniform(-14, 14), a), kiv=0.3))
    return o

def yonca(x, y, z, r, mat_y, aci=0.0):
    """Üç yapraklı yonca (kalp yapraklar)."""
    o = []
    for i in range(3):
        a = math.radians(aci + i * 120); t = np.linspace(0, 1, 26); s = np.linspace(-1, 1, 15); T, S = np.meshgrid(t, s, indexing='ij'); w = r * 0.62 * np.sin(np.pi * np.clip(T * 0.86, 0, 1)) ** 0.75; ic = -0.16 * r * np.exp(-(S / 0.35) ** 2) * T ** 4; P = np.stack([S * w, r * T + ic, 0.10 * r * np.abs(S) + 0.10 * r * T], -1); q = izgara(P, mat_y, {'t': 0.35 + 0.6 * T, 's': S}); q.location = (x, y, z); q.rotation_euler = (0, 0, a); o.append(q)
    return o

def ok_yolu(gen=0.62, boy=1.5, bas=0.72, sap=0.27, r=0.07):
    """Yukarı bakan kalın ok dış hattı (merkezli)."""
    y0, y1 = -boy / 2, boy / 2; k = y1 - bas; return yumusat([(-sap, y0), (sap, y0), (sap, k), (gen, k), (0, y1), (-gen, k), (-sap, k)], [r, r, r * .5, r * 1.2, r * 1.5, r * 1.2, r * .5])

def yildiz_yolu(R=1.0, r=0.5, yu=0.12, n=5, faz=0.0): return yumusat([((R if i % 2 == 0 else r) * math.sin(math.pi * i / n + faz), (R if i % 2 == 0 else r) * math.cos(math.pi * i / n + faz)) for i in range(2 * n)], [yu if i % 2 == 0 else yu * .7 for i in range(2 * n)])

def kalp_yolu(s=1.0, n=90):
    t = np.linspace(0, 2 * np.pi, n, endpoint=False); x = 16 * np.sin(t) ** 3; y = 13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t); return np.stack([x / 17 * s, (y + 2.2) / 17 * s], -1)
