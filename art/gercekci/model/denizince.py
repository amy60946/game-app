"""İnce, saydam ya da yaprak gibi deniz modelleri (26 Aralık 2026) → Resources/Env/{sf_jelly, rf_kelp}: yüksek ağdan pişmez, ağı ve dokusu burada örülür.
bl.sh denizince.py <çıktı> gor|oyun [ad…]. Denizanasının gölgelendiricisi Pofi/Jelly; yosun Pofi/Toon (_Swim.x sallanma, uv2.x = yükseklik payı, iki yüz)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arac import *
import numpy as np, math, bpy
C, KIP, ISTE = sys.argv[sys.argv.index('--') + 1], sys.argv[sys.argv.index('--') + 2], sys.argv[sys.argv.index('--') + 3:]
os.makedirs(C, exist_ok=True); r_ = np.random.default_rng(7)

class Ag:
    def __init__(s): s.v, s.n, s.u, s.k, s.f, s.c = [], [], [], [], [], 0
    def izgara(s, P, uv, k, ters=False, sar=False):
        """P (m, n, 3): satır × sütun; sar: sütunlar çevreyi kapatır (ilk ve son sütun aynı yer)"""
        m, n = P.shape[:2]; a = np.gradient(P, axis=0); b = np.gradient(P, axis=1)
        if sar: b[:, 0] = b[:, -1] = (P[:, 1] - P[:, -2]) / 2
        N = np.cross(b, a) * (-1 if ters else 1); L = np.linalg.norm(N, axis=2, keepdims=True); N = N / np.maximum(L, 1e-9); i = np.arange((m - 1) * n).reshape(m - 1, n)[:, :-1]; q = np.stack([i, i + 1, i + n + 1, i + n], -1).reshape(-1, 4); q = q[:, ::-1] if ters else q
        s.v.append(P.reshape(-1, 3)); s.n.append(N.reshape(-1, 3)); s.u.append(uv.reshape(-1, 2)); s.k.append(k.reshape(-1, 2)); s.f.append(q + s.c); s.c += m * n
    def bitir(s, ad):
        v, n, u, k, f = (np.concatenate(x) for x in (s.v, s.n, s.u, s.k, s.f)); o = nesne(ad, v, f, u); m = o.data; li = np.empty(len(m.loops), np.int32); m.loops.foreach_get('vertex_index', li); e = m.uv_layers.new(name='ek'); e.data.foreach_set('uv', k[li].astype(np.float32).ravel()); m.uv_layers.active_index = 0; m.normals_split_custom_set_from_vertices(n.tolist()); return o

def sf_jelly():
    A = Ag(); D = 65; a = np.linspace(0, 2 * np.pi, D); R = .52
    def can(alt):
        m = 13 if not alt else 8; t = np.linspace(0, 1, m)[:, None]; t = np.maximum(t, .012); lob = 1 + .022 * np.abs(np.sin(8 * a))[None] * t ** 6; x = R * np.sin(t * np.pi * .53) / math.sin(np.pi * .53) * lob; z = .86 + .46 * np.cos(t * np.pi * .53) - .035 * np.abs(np.sin(8 * a))[None] * t ** 8
        if alt: x = x * .955; z = .845 + .27 * np.cos(t * np.pi * .5) - .03 * np.abs(np.sin(8 * a))[None] * t ** 8
        P = np.stack([x * np.cos(a), x * np.sin(a), np.broadcast_to(z, x.shape)], -1); uv = np.stack(np.broadcast_arrays(a[None] / (2 * np.pi), t), -1); k = np.stack(np.broadcast_arrays(np.broadcast_to(t, x.shape), np.float64(1 if alt else 0)), -1); A.izgara(P, uv, k, ters=alt, sar=True)
    can(True); can(False)
    for j in range(4):                                                      # fırfırlı ağız kolları
        b = j * np.pi / 2 + .5; m, n = 26, 7; t = np.linspace(0, 1, m)[:, None]; s = np.linspace(-1, 1, n)[None]; en = .115 * (1 - .72 * t) * (.5 + .5 * np.minimum(t * 7, 1)); fir = np.sin(t * 34 + s * 1.2 + j * 2) * .042 * np.abs(s) ** 1.5 * (1 - .5 * t); rad = .055 + .10 * np.sin(t * 2.4) + fir; yan = s * en + .03 * np.sin(t * 5 + j)
        z = 1.05 - .86 * t + .018 * np.cos(t * 34 + j) * np.abs(s) ** 1.5; P = np.stack([rad * math.cos(b) - yan * math.sin(b), rad * math.sin(b) + yan * math.cos(b), np.broadcast_to(z, rad.shape)], -1); uv = np.stack(np.broadcast_arrays((s + 1) / 2, t), -1); k = np.stack(np.broadcast_arrays(.15 + 1.45 * t + 0 * s, np.float64(2)), -1); A.izgara(P, uv, k)
    for j in range(40):                                                     # ince dokunaçlar
        b = (j + .5 + r_.uniform(-.3, .3)) / 40 * 2 * np.pi; m = 9; t = np.linspace(0, 1, m)[:, None]; s = np.array([[-1., 1.]]); boy = r_.uniform(.42, .80); en = .0085 * (1 - .65 * t); rad = .505 * (1 - .20 * t ** 1.3) + .02 * np.sin(t * 6 + j); don = b + s * en / .5 + .10 * np.sin(t * 3.3 + j * 1.7) * t; z = .845 - boy * t
        P = np.stack([rad * np.cos(don), rad * np.sin(don), np.broadcast_to(z, don.shape)], -1); uv = np.stack(np.broadcast_arrays(np.float64(b / (2 * np.pi)) + 0 * s, t), -1); k = np.stack(np.broadcast_arrays(1 + t + 0 * s, np.float64(3)), -1); A.izgara(P, uv, k)
    o = A.bitir('sf_jelly'); y = np.linspace(0, 1, 128)[:, None, None]; dok = mix(hx('e9a9c6'), hx('b56f9c'), np.broadcast_to(y, (128, 128, 1))); return o, dok, None

def rf_kelp():
    A = Ag()
    for j in range(11):
        b = j * 2.399 + .4; boy = r_.uniform(.80, 1.62) if j else 1.80; m, n = 25, 5; t = np.linspace(0, 1, m)[:, None]; s = np.linspace(-1, 1, n)[None]; en = r_.uniform(.085, .115) * np.clip((t - .07) / .16, .10, 1) * np.sqrt(np.maximum(1 - np.maximum(t - .60, 0) ** 2 / .16, .0004)); ka = .045 + .03 * (j % 3); eg = r_.uniform(.16, .40) * (1.25 - .5 * boy / 1.7); rad = ka + eg * t ** 1.5; yon = b + .5 * np.sin(t * 2.6 + j); f1, f2 = r_.uniform(0, 6, 2)
        ruf = np.abs(s) ** 1.6 * (np.sin(t * 21 + f1 + s * .8) * .030 + np.sin(t * 33 + f2) * .010) * np.clip((t - .1) * 6, 0, 1); bur = f1 + 1.6 * t; cx, cy = rad * np.cos(yon), rad * np.sin(yon); ux, uy = np.cos(bur), np.sin(bur); z = boy * t * (1 - .06 * t); x = cx + s * en * ux - ruf * uy; y = cy + s * en * uy + ruf * ux
        P = np.stack(np.broadcast_arrays(x, y, z), -1); P = P * [.86, .72, 1.]; uv = np.stack(np.broadcast_arrays((j % 2 + (s * .96 + 1) / 2) / 2, t), -1); k = np.stack(np.broadcast_arrays((boy * t / 1.7) ** 1.7 + 0 * s, np.float64(0)), -1); A.izgara(P, uv, k)
    o = A.bitir('rf_kelp'); H, W = 512, 512; v, u = np.meshgrid(np.linspace(0, 1, H), (np.arange(W) + .5) / W, indexing='ij'); q = u * 2; ser = np.floor(q); q = np.abs(q - ser - .5) * 2; p = np.stack([u * 9, v * 16, ser * 5], -1).reshape(-1, 3); g = lambda f, s: fbm(p * f, 5, s).reshape(H, W)
    da = v * 60 - q ** 1.4 * 7 + g(.35, 3) * 9; ka = np.sin(da) * (.35 + .65 * q) * np.clip((v - .1) * 6, 0, 1); orta = np.exp(-(q / .11) ** 2); y = .5 + .20 * ka + .55 * orta + .18 * g(1.6, 5)
    c = mix(hx('3f3a12'), hx('8a7a22'), ss(.2, .95, y)[..., None]); c = mix(c, hx('6f7f25'), (ss(.35, .75, .5 + g(.25, 9)) * .55)[..., None]); c = mix(c, hx('b99a3a'), (ss(.72, 1., q) * .40)[..., None]); c = mix(c, hx('2c260c'), (ss(.12, 0, v) * .8)[..., None]); c = mix(c, hx('d8cfae'), (ss(.40, .46, g(2.6, 21)) * .4)[..., None]); c = c * (1 + .25 * g(3, 11))[..., None]
    dy = np.gradient(y, axis=0) * H / 26; dx = np.gradient(y, axis=1) * W / 40; N = np.stack([-dx, -dy, np.ones_like(y)], -1); N /= np.linalg.norm(N, axis=2, keepdims=True); return o, c, N * .5 + .5

if __name__ == '__main__':
    for ad in ISTE or ['sf_jelly', 'rf_kelp']:
        temiz(); o, dok, nor = globals()[ad](); v = kose(o); say(ad, 'üçgen', 2 * len(o.data.polygons), 'kutu', v.min(0).round(2), v.max(0).round(2)); os.makedirs(f'{C}/{ad}', exist_ok=True); resim_yaz(srgb(dok), f'{C}/{ad}/{ad}_basecolor.png'); resim_yaz(nor if nor is not None else np.full((64, 64, 3), (.5, .5, 1.)), f'{C}/{ad}/{ad}_normal.png')
        if KIP == 'gor':
            m = bpy.data.materials.new('b'); m.use_nodes = True; T = m.node_tree; b = T.nodes['Principled BSDF']; i = T.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(f'{C}/{ad}/{ad}_basecolor.png'); T.links.new(i.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .35
            if ad == 'sf_jelly': b.inputs['Alpha'].default_value = .45
            o.data.materials.append(m); c = (v.min(0) + v.max(0)) / 2; e = max(v.max(0) - v.min(0)); cek(f'{C}/{ad}.png', 900, 900, tuple(c + np.array([.9, -1.3, .35]) * e * .8), tuple(c), 40, 40, (.6, -.5, .7)); continue
        o.data.materials.append(bpy.data.materials.new(ad)); sec(o); bpy.ops.object.modifier_add(type='TRIANGULATE'); bpy.ops.object.modifier_apply(modifier='Triangulate'); bpy.ops.export_scene.fbx(filepath=f'{C}/{ad}/{ad}.fbx', use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='OFF', add_leaf_bones=False); say(ad, 'yazıldı')
