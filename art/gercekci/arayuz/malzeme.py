"""Arayüz nesneleri için gerçek malzemeler, ışık ve çekim (Blender 4.2 Cycles). Birim: nesne yarıçapı ~1, ön yüz −Y, yukarı +Z."""
import sys, os; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'model'))
from arac import *
from mathutils import Vector, Euler

class Ag:
    """kısa düğüm dili: a('ShaderNodeX', giriş=değer/bağ, özellik=değer)"""
    def __init__(s, m): s.n = m.node_tree
    def __call__(s, tip, _c=0, **k):
        d = s.n.nodes.new('ShaderNode' + tip)
        for a, v in k.items():
            if hasattr(d, a) and a not in ('color',): setattr(d, a, v); continue
            g = d.inputs[int(a[1:])] if a[0] == 'i' and a[1:].isdigit() else d.inputs[a.replace('_', ' ')]
            s.bag(v, g)
        return d.outputs[_c]
    def bag(s, v, g):
        if isinstance(v, bpy.types.NodeSocket): s.n.links.new(v, g)
        elif isinstance(v, str): c = hx(v); g.default_value = (*c, 1) if g.type == 'RGBA' else tuple(c)
        elif isinstance(v, (tuple, list)) and g.type == 'RGBA' and len(v) == 3: g.default_value = (*v, 1)
        else: g.default_value = v
    def yer(s, olc=(1, 1, 1), tip='Object', don=(0, 0, 0)):
        t = s.n.nodes.new('ShaderNodeTexCoord'); return s('Mapping', Vector=t.outputs[tip], Scale=olc, Rotation=don)
    def gur(s, olc=4., ay=6., puruz=.55, yer=None, bur=0., cik=0): return s('TexNoise', cik, Vector=yer if yer is not None else s.yer(), Scale=olc, Detail=ay, Roughness=puruz, Distortion=bur)
    def ramp(s, f, *d, ara='LINEAR'):
        r = s.n.nodes.new('ShaderNodeValToRGB'); r.color_ramp.interpolation = ara; e = r.color_ramp.elements
        while len(e) < len(d): e.new(.5)
        for q, (p, c) in zip(e, d): q.position = p; q.color = (*(hx(c) if isinstance(c, str) else (c,) * 3), 1)
        s.bag(f, r.inputs[0]); return r.outputs[0]
    def mat(s, op, a, b=0., c=0.): return s('Math', operation=op, i0=a, i1=b, i2=c)
    def kar(s, f, a, b, tur='MIX'):
        d = s.n.nodes.new('ShaderNodeMix'); d.data_type = 'RGBA'; d.blend_type = tur; s.bag(f, d.inputs[0]); s.bag(a, d.inputs[6]); s.bag(b, d.inputs[7]); return d.outputs[2]
    def kab(s, h, g=.3, uz=.05, ust=None): return s('Bump', Height=h, Strength=g, Distance=uz, **({} if ust is None else dict(Normal=ust)))
    def sivri(s): return s('NewGeometry', 7)                                     # kenar aşınması
    def oyuk(s, uz=.15): return s('AmbientOcclusion', 1, Distance=uz)

def M(ad, f=None, **k):
    """f(a) → sözlük (düğümler) + sabitler → Principled"""
    m = bpy.data.materials.new(ad); m.use_nodes = True; a = Ag(m); b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); d = dict(k)
    if f: d.update(f(a) or {})
    hac = d.pop('hacim', None)
    for q, v in d.items(): a.bag(v, b.inputs[q.replace('_', ' ')])
    if hac: c = m.node_tree.nodes.new('ShaderNodeVolumeAbsorption'); a.bag(hac[0], c.inputs[0]); c.inputs[1].default_value = hac[1]; m.node_tree.links.new(c.outputs[0], next(n for n in m.node_tree.nodes if n.type == 'OUTPUT_MATERIAL').inputs[1])
    return m
def ver(m, *o): [(x.data.materials.clear(), x.data.materials.append(m)) for x in o]; return o[0]

# ---------- malzemeler
def SICAK(h): r, g, b = (int(h[i:i + 2], 16) for i in (0, 2, 4)); return '%02x%02x%02x' % (min(255, int(r * 1.12)), int(g * .995), int(b * .80))     # pirinç zeytine kaçmasın
def pirinc(ton='c9973f', koyu='4a2c10', cekic=0.):
    def f(a):
        g = a.gur(3.2, 8); p = a.sivri(); k = a.ramp(a.mat('ADD', a.oyuk(.35), a.mat('MULTIPLY', a.mat('SUBTRACT', g, .5), .7)), (.42, 0.), (.86, 1.)); ince = a.gur(60, 4, .7)
        n = a.kab(ince, .10, .01); n = a.kab(a('TexVoronoi', Vector=a.yer(), Scale=9., feature='SMOOTH_F1', Smoothness=.6), .5 * cekic, .05, n) if cekic else n
        return dict(Base_Color=a.kar(a.ramp(p, (.50, 0.), (.60, .75)), a.kar(k, koyu, SICAK(ton)), 'ffd98c'), Metallic=a.ramp(k, (0., .55), (.7, 1.)), Roughness=a.ramp(g, (.3, .24), (.75, .42)), Normal=n)
    return M('pirinc', f)
def ahsap(acik='a8794a', koyu='4b2e18', eks='X', cila=.25, olc=1.):
    def f(a):
        s = dict(X=(.55, 6, 6), Y=(6, .55, 6), Z=(6, 6, .55))[eks]; y = a.yer(tuple(v * olc for v in s)); d = a.gur(1.3, 4, .5, y, .8); l = a.gur(1., 9, .72, a.yer(tuple(v * olc * (9 if v > 1 else 2.2) for v in s)))
        h = a('TexWave', 1, Vector=y, Scale=.42, Distortion=5.5, Detail=3., Detail_Scale=1.1, bands_direction='Z' if eks != 'Z' else 'X'); r = a.mat('ADD', a.mat('MULTIPLY', h, .5), a.mat('MULTIPLY', d, .5)); c = a.ramp(r, (.18, koyu), (.5, acik), (.86, 'c79c68'))
        c = a.kar(a.ramp(l, (.36, .75), (.58, 0.)), c, '2c1a0d', 'MULTIPLY'); c = a.kar(a.ramp(a.sivri(), (.52, 0.), (.63, .55)), c, 'dcbc8c'); c = a.kar(a.ramp(a.oyuk(.22), (.35, .85), (.9, 0.)), c, '1f1209')
        return dict(Base_Color=c, Roughness=a.ramp(l, (.3, .72), (.7, .5)), Coat_Weight=cila, Coat_Roughness=.32, Normal=a.kab(l, .35, .02, a.kab(r, .25, .03)))
    return M('ahsap', f)
def deri(ton='7a4524', koyu='3b1d0e'):
    def f(a):
        v = a('TexVoronoi', Vector=a.yer(), Scale=34., feature='SMOOTH_F1', Smoothness=.35, Randomness=1.); g = a.gur(2.2, 7); c = a.kar(a.ramp(g, (.3, 0.), (.72, 1.)), koyu, ton); c = a.kar(a.ramp(a.sivri(), (.51, 0.), (.6, .7)), c, 'c48a55'); c = a.kar(a.ramp(a.oyuk(.2), (.4, .8), (.9, 0.)), c, '1c0d06')
        return dict(Base_Color=c, Roughness=a.ramp(g, (.3, .38), (.7, .58)), Coat_Weight=.18, Coat_Roughness=.3, Normal=a.kab(a.gur(5, 6), .25, .05, a.kab(v, .30, .012)))
    return M('deri', f)
def halat(ton='b99a66'):
    def f(a): l = a.gur(1, 8, .75, a.yer((60, 60, 60))); return dict(Base_Color=a.kar(a.ramp(a.oyuk(.09), (.3, 1.), (.85, 0.)), a.ramp(l, (.3, '8f6f42'), (.65, ton), (.8, 'dcc391')), '3a2712'), Roughness=.88, Sheen_Weight=.25, Normal=a.kab(l, .5, .012))
    return M('halat', f)
def keten(renk='e9dfc8', leke='cdb88f', tel=95., doku=None):
    def f(a):
        x = a('TexWave', 1, Vector=a.yer(), Scale=tel, Distortion=.6, Detail=2., bands_direction='X'); z = a('TexWave', 1, Vector=a.yer(), Scale=tel, Distortion=.6, Detail=2., bands_direction='Z'); w = a.mat('MULTIPLY', x, z); g = a.gur(1.6, 8, .6)
        t = a('TexImage', image=bpy.data.images.load(doku), Vector=a.yer(tip='UV')) if doku else renk; c = a.kar(a.ramp(g, (.42, .55), (.72, 0.)), t, leke, 'MULTIPLY' if doku else 'MIX'); c = a.kar(a.ramp(a.gur(130, 3, .7), (.42, .18), (.6, 0.)), c, '8a744c')
        return dict(Base_Color=c, Roughness=.9, Sheen_Weight=.2, Subsurface_Weight=.08, Subsurface_Scale=.05, Normal=a.kab(w, .22, .006, a.kab(a.gur(3, 7), .16, .03)))
    return M('keten', f)
def seramik(ton, koyu, buzlu=.0, sss=.25):                                        # sırlı deniz camı / seramik
    def f(a): g = a.gur(2.4, 6); return dict(Base_Color=a.kar(a.ramp(g, (.3, 0.), (.7, 1.)), koyu, ton), Roughness=.32 + .3 * buzlu, Coat_Weight=1. - buzlu, Coat_Roughness=.05, Subsurface_Weight=sss, Subsurface_Scale=.3, Subsurface_Radius=tuple(hx(ton) + .1), Normal=a.kab(a.gur(3, 3), .10, .06, a.kab(a.gur(90, 3), .10 * buzlu, .01)))
    return M('seramik', f)
def sedef(genis=1.):                                                               # inci ve kabuk içi: bakış açısına göre pembe, yeşil, mavi üst ton
    def f(a):
        k = a('LayerWeight', 1, Blend=.5); e = a.mat('ADD', k, a.mat('MULTIPLY', a.mat('SUBTRACT', a.gur(1.5, 4, .5, bur=.8), .5), .55 * genis)); c = a.ramp(e, (.05, 'f3e4d3'), (.24, 'eed0cb'), (.42, 'e2d3e6'), (.60, 'bcd8dc'), (.78, 'c9dcc0'), (.95, '8f8fae'))
        return dict(Base_Color=c, Metallic=.42, Roughness=.24, Coat_Weight=1., Coat_Roughness=.04, Subsurface_Weight=.2, Subsurface_Scale=.2, Normal=a.kab(a.gur(2.6, 4), .05, .05))
    return M('sedef', f)

# ---------- ışık ve çekim
def isik(gun=1.):
    s = bpy.context.scene; w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; n = w.node_tree; a = Ag(w); y = n.nodes.new('ShaderNodeTexCoord'); z = a('SeparateXYZ', 2, i0=y.outputs['Generated']); bg = next(q for q in n.nodes if q.type == 'BACKGROUND')
    n.links.new(a.ramp(a.mat('MULTIPLY_ADD', z, .5, .5), (0., '8a7352'), (.30, 'b3a07c'), (.55, 'd5dcdc'), (.75, 'a9cbe6'), (1., '5a96cc')), bg.inputs[0]); bg.inputs[1].default_value = .85
    def alan(yer, en, boy, guc, renk, yans=True):
        l = bpy.data.objects.new('a', bpy.data.lights.new('a', 'AREA')); l.data.shape = 'RECTANGLE'; l.data.size, l.data.size_y = en, boy; l.data.energy = guc * gun; l.data.color = renk; l.location = yer; l.rotation_euler = Vector(yer).to_track_quat('Z', 'Y').to_euler(); s.collection.objects.link(l); l.visible_glossy = yans
    alan((-3.4, -3.6, 4.6), 1.9, 1.9, 520, (1, .93, .82)); alan((4.6, 1.6, 2.6), .7, 4.2, 260, (.86, .94, 1)); alan((-1.5, 4.5, 2.2), 3.4, .6, 200, (1, .96, .9)); alan((1.8, -5.5, -.8), 4, 1.4, 60, (1, .95, .88), False)
BAKIS = ('AgX', 'AgX - Medium High Contrast')
def foto(yol, W=640, H=640, gen=2.2, orn=160, yuks=.16, mm=110, merkez=(0, 0, 0), poz=0.):
    s = bpy.context.scene; c = bpy.data.objects.new('k', bpy.data.cameras.new('k')); s.collection.objects.link(c); c.data.lens = mm; d = gen * mm / 36.; h = Vector(merkez); c.location = h + Vector((0, -d * math.cos(yuks), d * math.sin(yuks))); c.rotation_euler = (h - c.location).to_track_quat('-Z', 'Y').to_euler(); s.camera = c
    s.render.resolution_x, s.render.resolution_y = W, H; s.cycles.samples = orn; s.cycles.use_denoising = True; s.cycles.max_bounces = 14; s.cycles.transmission_bounces = 12; s.render.film_transparent = True; s.cycles.film_transparent_glass = False; s.view_settings.view_transform, s.view_settings.look = BAKIS; s.view_settings.exposure = poz
    s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.render.filepath = yol; bpy.ops.render.render(write_still=True); bpy.data.objects.remove(c)

# ---------- biçimler
def izg(yx, yy, yz, h): x, y, z = [np.arange(-r, r + h, h, dtype=np.float32) for r in (yx, yy, yz)]; X = np.stack(np.meshgrid(x, y, z, indexing='ij'), -1); return X, (-yx, -yy, -yz)
def yumk(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)
def ykutu(P, b, r): q = np.abs(P) - (np.asarray(b) - r); return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - r
def boru(p, r, mat, kapali=False, n=16, ad='boru'):
    """p: (n,3) eksen, r sayı ya da dizi"""
    p = np.asarray(p, float); N = len(p); t = np.gradient(p, axis=0) if not kapali else np.roll(p, -1, 0) - np.roll(p, 1, 0); t /= np.linalg.norm(t, axis=1, keepdims=True); u = np.cross(t[0], [.13, 1, .31]); u /= np.linalg.norm(u); U = []
    for k in t: u = u - k * u.dot(k); u /= np.linalg.norm(u); U.append(u)
    U = np.array(U); W = np.cross(t, U)
    if kapali: a = math.atan2(np.dot(np.cross(U[-1], U[0]), t[0]), U[-1].dot(U[0])); q = np.linspace(0, a, N)[:, None]; U, W = U * np.cos(q) + W * np.sin(q), W * np.cos(q) - U * np.sin(q)
    f = np.linspace(0, 2 * np.pi, n, endpoint=False); R = np.broadcast_to(np.asarray(r, float), (N,))[:, None, None]; v = p[:, None] + R * (np.cos(f)[None, :, None] * U[:, None] + np.sin(f)[None, :, None] * W[:, None]); i, j = np.meshgrid(np.arange(N if kapali else N - 1), np.arange(n), indexing='ij'); g = lambda a, b: (a % N) * n + b % n
    F = np.stack([g(i, j), g(i, j + 1), g(i + 1, j + 1), g(i + 1, j)], -1).reshape(-1, 4); o = nesne(ad, v.reshape(-1, 3), F); ver(mat, o); o['U'] = 0; return o
def halatb(p, r, mat, sar=3.2, kapali=False):
    """üç kollu burulmuş halat"""
    p = np.asarray(p, float); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; n = int(L[-1] / r * 5); s = np.linspace(0, L[-1], n, endpoint=not kapali); e = np.stack([np.interp(s, L, p[:, k]) for k in range(3)], -1); t = np.gradient(e, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); u = np.cross(t, [.05, 1, .02]); u /= np.linalg.norm(u, axis=1, keepdims=True); w = np.cross(t, u); tur = round(L[-1] / (r * sar * 2)) or 1; R = []
    for k in range(3): a = (2 * np.pi * (tur * s / L[-1] + k / 3))[:, None]; R.append(boru(e + r * .52 * (np.cos(a) * u + np.sin(a) * w), r * .56, mat, kapali, 12))
    return R
def cember(R, n=200, y=0., cx=0., cz=0.): a = np.linspace(0, 2 * np.pi, n, endpoint=False); return np.c_[cx + R * np.cos(a), np.full(n, y), cz + R * np.sin(a)]
