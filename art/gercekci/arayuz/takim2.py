"""Simge takımı 2 (26 Aralık 2026): döner gövde, boru, yaprak, serpme, SDF gövde ve gerçek yüzeyler; yiyecek.py, bakim.py, esyalar.py kullanır."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pencere import *
from builtins import round

# ---------- biçim
def h1(i, s=0): return np.random.default_rng(s * 7919 + 17).random(int(np.max(i)) + 1)[np.asarray(i, int)]      # sıra numarasından rastgele sayı
def h3(i, s=0): return np.random.default_rng(s * 104729 + 31).random((int(np.max(i)) + 1, 3))[np.asarray(i, int)]
def cr(p, n=80, kapali=False):
    """Catmull-Rom eğrisi: az noktadan yumuşak yol"""
    p = np.asarray(p, float); q = np.vstack([p[-1:], p, p[:2]]) if kapali else np.vstack([2 * p[:1] - p[1:2], p, 2 * p[-1:] - p[-2:-1]]); m = len(q) - 3; t = np.linspace(0, m, n, endpoint=not kapali) * .999999; i = t.astype(int); u = (t - i)[:, None]; a, b, c, d = q[i], q[i + 1], q[i + 2], q[i + 3]
    return .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)
def orgu(P, mat, kf=False, ad='o'):
    """(n, m, 3) nokta ızgarası → ağ; kf: ikinci eksen kapanır. UV = (n yönü, m yönü)"""
    n, m = P.shape[:2]; i, j = np.meshgrid(np.arange(n - 1), np.arange(m if kf else m - 1), indexing='ij'); k = (j + 1) % m; f = np.stack([i * m + j, i * m + k, (i + 1) * m + k, (i + 1) * m + j], -1).reshape(-1, 4)
    uv = np.stack(np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, m), indexing='ij'), -1).reshape(-1, 2); o = nesne(ad, P.reshape(-1, 3), f, uv); o.data.shade_smooth(); return ver(mat, o)
def doner(pr, mat, n=120, m=200, mod=None, kapa=True):
    """(yarıçap, yükseklik) eğrisini Z çevresinde döndürür; mod(açı, t, r) → r çarpanı"""
    c = cr(pr, n); f = np.linspace(0, 2 * np.pi, m, endpoint=False)[None]; t = np.linspace(0, 1, n)[:, None]; r = np.maximum(c[:, :1], 1e-4) * (mod(f, t, c[:, :1]) if mod else 1.); r = r * np.ones_like(f); o = orgu(np.stack([r * np.cos(f), r * np.sin(f), c[:, 1:] * np.ones_like(f)], -1), mat, True); yonel(o); return o
def yonel(o): sec(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); return o
def tup(yol, r, mat, m=32, kesit=None, n=90):
    """yol boyunca kalınlığı değişen boru; r: sayı ya da (t) → yarıçap; kesit(açı, t) → çarpan. Uçları kapanır."""
    c = cr(yol, n); T = np.gradient(c, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); N = np.zeros_like(T); y = np.array([0, -1., 0]) if abs(T[0, 1]) < .9 else np.array([1., 0, 0])
    for i in range(n): y = y - T[i] * (y @ T[i]); y /= np.linalg.norm(y); N[i] = y
    B = np.cross(T, N); t = np.linspace(0, 1, n)[:, None]; f = np.linspace(0, 2 * np.pi, m, endpoint=False)[None]; R = (r(t) if callable(r) else r * np.ones_like(t)) * (kesit(f, t) if kesit else 1.) * np.ones_like(f); P = c[:, None] + R[..., None] * (np.cos(f)[..., None] * N[:, None] + np.sin(f)[..., None] * B[:, None])
    P = np.concatenate([np.repeat(c[:1, None], m, 1), P, np.repeat(c[-1:, None], m, 1)]); return yonel(orgu(P, mat, True))
def govde(kutu, h, fn, mat, yum=3): P, lo = izg(*kutu, h); return ver(mat, duzel(sdf_ag(fn(P[..., 0], P[..., 1], P[..., 2], P).astype(np.float32), h, lo), yum))
def gurp(P, olc, n=4, s=0): return fbm((P * np.asarray(olc)).reshape(-1, 3), n, s).reshape(P.shape[:3])
def eli(P, m, r): q = (P - np.asarray(m)) / np.asarray(r); return (np.linalg.norm(q, axis=-1) - 1) * np.min(r)
def kap(P, a, b, r): a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; t = np.clip(((P - a) @ d) / (d @ d), 0, 1); return np.linalg.norm(P - a - t[..., None] * d, axis=-1) - r
def yerlestir(o, yer=(0, 0, 0), don=(0, 0, 0), olc=1.): o.location = yer; o.rotation_euler = [math.radians(q) for q in don]; o.scale = (olc,) * 3 if np.isscalar(olc) else olc; return o
def duzles(q): return [z for y in q for z in (duzles(y) if isinstance(y, (list, tuple)) else [y])]
def grup(*os_, yer=(0, 0, 0), don=(0, 0, 0), olc=1.): os_ = duzles(os_); h = bpy.data.objects.new('g', None); bpy.context.scene.collection.objects.link(h); [setattr(o, 'parent', h) for o in os_ if o and o.parent is None]; return yerlestir(h, yer, don, olc)
def yeni(f, *k, **q):
    """f'nin sahneye eklediği nesneleri döndürür"""
    e = {o.name for o in bpy.context.scene.objects}; f(*k, **q); return [o for o in bpy.context.scene.objects if o.name not in e]
def serp(v, f, yer, yon, mat, olc=1., burgu=0., tohum=0):
    """küçük ağın kopyalarını tek ağda serper: +Z ekseni yon'a, burgu (rastgele oranı) çevresinde döner"""
    yer, yon = np.asarray(yer, float), np.asarray(yon, float); N = len(yer); z = yon / np.linalg.norm(yon, axis=1, keepdims=True); u = np.where(np.abs(z[:, 2:]) < .9, [[0, 0, 1.]], [[1., 0, 0]]); x = np.cross(u, z); x /= np.linalg.norm(x, axis=1, keepdims=True); y = np.cross(z, x); q = burgu * 2 * np.pi * h1(np.arange(N), tohum + 5)[:, None]; X, Y = x * np.cos(q) + y * np.sin(q), -x * np.sin(q) + y * np.cos(q)
    s = (olc * np.ones(N))[:, None, None]; V = yer[:, None] + s * (v[None, :, :1] * X[:, None] + v[None, :, 1:2] * Y[:, None] + v[None, :, 2:] * z[:, None]); F = (np.asarray(f)[None] + (np.arange(N) * len(v))[:, None, None]).reshape(-1, np.shape(f)[1]); uv = np.repeat(h3(np.arange(N), tohum)[:, None, :2], len(v), 1).reshape(-1, 2)
    o = nesne('serp', V.reshape(-1, 3), F, uv); o.data.shade_smooth(); return ver(mat, o)
def kucuk(a, b, c, alt=2, sivri=0.):
    """serpilecek küçük elips (susam, çekirdek): (köşe, yüz)"""
    k = kure(alt); v = kose(k).astype(float); f = np.array([list(p.vertices) for p in k.data.polygons]); bpy.data.objects.remove(k); v = v * [a, b, c]; v[:, :2] *= (1 - sivri * np.clip(v[:, 2:] / c, -1, 1)) if sivri else 1; return v, f
def yaprakla(yol, en, mat, kal=.012, kivrim=.25, dalga=0., n=60, m=17, uste=(0, -1, 0)):
    """orta damarı yol olan yaprak; en(t) yarı genişlik; kenarları kıvrılır"""
    c = cr(yol, n); T = np.gradient(c, axis=0); T /= np.linalg.norm(T, axis=1, keepdims=True); S = np.cross(T, np.asarray(uste, float)); S /= np.linalg.norm(S, axis=1, keepdims=True) + 1e-9; U = np.cross(S, T); t = np.linspace(0, 1, n)[:, None]; v = np.linspace(-1, 1, m)[None]; w = en(t) * np.ones_like(v); P = c[:, None] + (w * v)[..., None] * S[:, None] + (w * (kivrim * np.abs(v) ** 1.6) + dalga * w * np.sin(t * 23 + np.sign(v) * 1.3) * np.abs(v) ** 2)[..., None] * U[:, None]
    o = orgu(P, mat); duzenle(o, 'SOLIDIFY', thickness=kal, offset=0.); o.data.shade_smooth(); return o

# ---------- yüzey
def et(renk, koyu, puruz=.3, sss=.25, cila=.5, isil=(1, .35, .2), kaba=0., olc=2.2, sacak=.10):
    """meyve/sebze kabuğu ve yumuşak gövde: iki ton, ince kabartı, ışık içine girer"""
    def f(a): g = a.gur(olc, 6); c = a.kar(a.ramp(g, (.30, 0.), (.70, 1.)), koyu, renk); c = a.kar(a.ramp(a.oyuk(.25), (.35, .7), (.95, 0.)), c, koyu, 'MULTIPLY'); return dict(Base_Color=c, Normal=a.kab(a.gur(26, 4), sacak, .01, a.kab(a.gur(5, 4), kaba, .04)))
    return M('et', f, Roughness=puruz, Coat_Weight=cila, Coat_Roughness=.10, Subsurface_Weight=sss, Subsurface_Scale=.18, Subsurface_Radius=isil)
def bitki(renk='4f8a2a', koyu='24521a', damar='8fbf5a', boyuna=False):
    """yaprak: UV'den orta damar ve yan damarlar"""
    def f(a):
        u, v = a('SeparateXYZ', 0, i0=a.yer(tip='UV')), a('SeparateXYZ', 1, i0=a.yer(tip='UV')); k = a.mat('ABSOLUTE', a.mat('SUBTRACT', v, .5)); d = a.ramp(k, (.012, 1.), (.045, 0.)); y = a.mat('SINE', a.mat('MULTIPLY', v, 90.)) if boyuna else a.mat('SINE', a.mat('ADD', a.mat('MULTIPLY', u, 95.), a.mat('MULTIPLY', k, -62.)))
        d2 = a.ramp(y, (.80, 0.), (.98, .55)); g = a.gur(2.2, 6); c = a.kar(a.ramp(g, (.3, 0.), (.7, 1.)), koyu, renk); c = a.kar(d2, c, damar); c = a.kar(d, c, damar); return dict(Base_Color=c, Normal=a.kab(y, .22, .02, a.kab(a.gur(40, 4), .10, .01)))
    return M('bitki', f, Roughness=.42, Coat_Weight=.35, Coat_Roughness=.22, Subsurface_Weight=.25, Subsurface_Scale=.08, Subsurface_Radius=(.35, 1, .12))
def sir(renk, koyu=None, puruz=.12, desen=None):                                   # sırlı seramik
    def f(a): g = a.gur(1.6, 5); c = a.kar(a.ramp(g, (.3, .22), (.7, 0.)), renk, koyu or '33302c'); return dict(Base_Color=desen(a, c) if desen else c, Normal=a.kab(a.gur(3, 3), .05, .04))
    return M('sir', f, Roughness=puruz, Coat_Weight=1., Coat_Roughness=.04)
def camm(renk='eef8f6', puruz=.02, ior=1.45): return M('camm', None, Base_Color=renk, Roughness=puruz, Transmission_Weight=1., IOR=ior)
def bal(renk='e88a06', derin='9a3c00'):
    def f(a): k = a('LayerWeight', 1, Blend=.5); r = a.ramp(a.mat('ADD', k, a.mat('MULTIPLY', a.mat('SUBTRACT', a.gur(1.5, 3), .5), .3)), (0., 'ffb52a'), (.35, renk), (1., derin)); return dict(Base_Color=r, Emission_Color=r)
    return M('bal', f, Emission_Strength=.28, Roughness=.06, Coat_Weight=1., Coat_Roughness=.02)
def celik(ton='b9bfc4', koyu='4d5358', puruz=.3, dovme=0.):
    def f(a):
        g = a.gur(2.6, 7); c = a.kar(a.ramp(g, (.35, 0.), (.7, 1.)), koyu, ton); c = a.kar(a.ramp(a.oyuk(.2), (.4, .8), (.95, 0.)), c, '22201e'); c = a.kar(a.ramp(a.sivri(), (.52, 0.), (.60, .8)), c, 'eef1f2'); n = a.kab(a('TexVoronoi', Vector=a.yer(), Scale=7., feature='SMOOTH_F1', Smoothness=.7), dovme, .05) if dovme else a.kab(a.gur(3, 4), .06, .04)
        return dict(Base_Color=c, Roughness=a.ramp(a.gur(5, 6), (.3, puruz - .08), (.7, puruz + .14)), Normal=a.kab(a.gur(1, 5, .6, a.yer((4, 4, 90))), .10, .006, n))
    return M('celik', f, Metallic=1.)
def lake(renk, koyu, puruz=.22, asinma=.5):
    """boyalı ahşap/teneke: kenarında boya aşınır"""
    def f(a): g = a.gur(2.4, 7); c = a.kar(a.ramp(g, (.3, 0.), (.7, 1.)), koyu, renk); c = a.kar(a.ramp(a.mat('ADD', a.sivri(), a.mat('MULTIPLY', a.mat('SUBTRACT', a.gur(14, 5), .5), .16)), (.56, 0.), (.60, asinma)), c, 'c9a77a'); c = a.kar(a.ramp(a.oyuk(.18), (.35, .7), (.95, 0.)), c, '1a120c', 'MULTIPLY'); return dict(Base_Color=c, Normal=a.kab(a.gur(9, 5), .06, .02))
    return M('lake', f, Roughness=puruz, Coat_Weight=.7, Coat_Roughness=.12)
def dokuma(renk, koyu, tel=60., puruz=.85, desen=None):
    """pamuklu kumaş: UV'de çapraz ip"""
    def f(a):
        q = a.yer(); x, z = a('TexWave', 1, Vector=q, Scale=tel, Distortion=.4, bands_direction='X'), a('TexWave', 1, Vector=q, Scale=tel, Distortion=.4, bands_direction='Z'); w = a.mat('MULTIPLY', x, z); c = a.kar(a.ramp(a.gur(1.2, 7), (.2, .40), (.6, 1.)), koyu, renk); c = desen(a, c) if desen else c; c = a.kar(a.ramp(w, (0., .25), (.4, 0.)), c, koyu, 'MULTIPLY'); c = a.kar(a.ramp(a.oyuk(.15), (.4, .6), (.95, 0.)), c, '2a1c14', 'MULTIPLY')
        return dict(Base_Color=c, Normal=a.kab(w, .30, .006, a.kab(a.gur(3, 5), .22, .05)))
    return M('dokuma', f, Roughness=puruz, Sheen_Weight=.35)
def cercevele(yuks, pay=1.05, mm=110):
    """bütün köşeleri kameraya izdüşürüp kadrajı bulur"""
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); Q = []
    for o in bpy.context.scene.objects:
        if o.type == 'MESH' and not o.hide_render: e = o.evaluated_get(dg).data; v = np.empty(len(e.vertices) * 3); e.vertices.foreach_get('co', v); M4 = np.array(o.matrix_world); Q.append(v.reshape(-1, 3) @ M4[:3, :3].T + M4[:3, 3])
    v = np.vstack(Q); s_, c_ = math.sin(yuks), math.cos(yuks); ust, ile = np.array([0, s_, c_]), np.array([0, c_, -s_]); m = (v.min(0) + v.max(0)) / 2; g = 2.4
    for _ in range(4):
        d = g * mm / 36.; w = v - m; z = d + w @ ile; x, y = w[:, 0] * d / z, (w @ ust) * d / z; m = m + np.array([1., 0, 0]) * (x.min() + x.max()) / 2 + ust * (y.min() + y.max()) / 2; g = max(np.ptp(x), np.ptp(y)) * pay
    return dict(gen=float(g), merkez=tuple(float(q) for q in m))
def cal(EN, W=512, H=512):
    """komut satırından çizer: ad… (boşsa hepsi)"""
    import parca, simge
    for ad in ARG[1:] or EN:
        temiz(); parca.CV = pirinc('b98a45', '3f260c'); k = EN[ad]() or {}; k = {**k, **cercevele(k.get('yuks', .30))} if 'gen' not in k else k; isik(k.get('gun', .95)); malzeme.BAKIS = ('AgX', 'AgX - Punchy') if k.get('agx') else ('Standard', 'None'); ol = float(os.environ.get('OLCEK', 1)); foto(os.path.join(ARG[0], ad + '.png'), int(W * ol), int(H * ol), k.get('gen', 2.4), int(os.environ.get('ORN', 128)), k.get('yuks', .30), 110, k.get('merkez', (0, 0, 0)), k.get('poz', -.08)); say(ad)
