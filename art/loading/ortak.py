# Yükleme görselleri — ortak araçlar (23 Aralık 2026).
# Oyunun kendi modelleri (Resources/Env, Resources/Pets) + kod kitleri (art/code3d/v6, art/scripts/coconut_scene) Blender Cycles'ta
# (Metal) sinematik sahnelere kurulur. Her sahne kendi betiğinde: s1_kumsal, s2_orman, s3_magara, s4_cayir, s5_ada.
# Kullanım: <bpy python> -I art/loading/<sahne>.py -- <çıktı.png> [örnek=24] [ölçek=0.5] [ek ayar ad=değer ...]
import os, sys, math, random, time
import bpy, bmesh
import numpy as np
from mathutils import Vector as V, Matrix as M, Quaternion as Q, Euler, noise as MN

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
RES = os.path.join(ROOT, 'Assets', '_Pofi', 'Resources')
ENV = os.path.join(RES, 'Env'); PETS = os.path.join(RES, 'Pets'); ITEMS = os.path.join(RES, 'Items')
ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = ARGS[0] if ARGS else '/tmp/x.png'
OPT = dict(a.split('=', 1) for a in ARGS[1:] if '=' in a)
def opt(k, d):
    v = OPT.get(k); return d if v is None else type(d)(float(v)) if isinstance(d, int) else type(d)(v)

for p in ('code3d/v6', 'code3d', 'scripts'): sys.path.insert(0, os.path.join(HERE, '..', p))
_argv = sys.argv; sys.argv = ['coconut_scene', '--', '/tmp', 'yok']      # modül komut satırı okur: hiçbir şey üretmesin
import kit_v6 as K
import kit2_v6 as K2
import coconut_scene as CS
sys.argv = _argv
srgb = K.srgb
class G(CS.G):
    def bump(self, h, strength, dist=0.02, normal=None):
        b = self.n.new('ShaderNodeBump'); self._in(b.inputs['Strength'], strength); b.inputs['Distance'].default_value = dist; self.l.new(h, b.inputs['Height'])
        if normal is not None: self.l.new(normal, b.inputs['Normal'])
        return b.outputs['Normal']
def new_mat(name): m = bpy.data.materials.new(name); m.use_nodes = True; return m, G(m)

T0 = time.time()
def log(*a): print('[%5.0fs]' % (time.time() - T0), *a, flush=True)
def ss(a, b, x):
    t = np.clip((np.asarray(x, dtype=np.float32) - a) / (b - a), 0.0, 1.0); return t * t * (3 - 2 * t)
def C(h, a=1.0): return srgb(h) + (a,)

# ------------------------------------------------------------------ sahne

def scene(w=1376, h=768, look='AgX - Medium High Contrast', view='AgX', exposure=0.0, bounces=8, volume=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'
    pr = bpy.context.preferences.addons['cycles'].preferences
    try:
        pr.compute_device_type = 'METAL'; pr.get_devices()
        for d in pr.devices: d.use = d.type == 'METAL'
        sc.cycles.device = 'GPU'
    except Exception as e: log('Metal yok', e)
    c = sc.cycles; c.samples = opt('ornek', 24); c.use_adaptive_sampling = True; c.adaptive_threshold = opt('esik', 0.012)
    c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.denoising_input_passes = 'RGB_ALBEDO_NORMAL'
    c.max_bounces = bounces; c.diffuse_bounces = 4; c.glossy_bounces = 4; c.transmission_bounces = 6; c.volume_bounces = 1
    c.transparent_max_bounces = 24; c.sample_clamp_indirect = 4.0; c.sample_clamp_direct = 0.0; c.caustics_reflective = False; c.caustics_refractive = False
    c.volume_step_rate = 1.0; c.volume_max_steps = 256
    sc.render.resolution_x, sc.render.resolution_y = w, h; sc.render.resolution_percentage = int(opt('olcek', 0.5) * 100)
    vs = sc.view_settings; vs.view_transform = OPT.get('view', view)
    try: vs.look = OPT.get('look', look)
    except Exception as e: log('look', e); vs.look = 'None'
    vs.exposure = opt('poz', exposure)
    sc.render.film_transparent = False; sc.render.use_persistent_data = False
    return sc

def camera(loc, target, lens=35, focus=None, fstop=2.8, roll=0.0, shift=(0, 0)):
    cd = bpy.data.cameras.new('cam'); cd.lens = lens; cd.clip_start = 0.02; cd.clip_end = 20000; cd.shift_x, cd.shift_y = shift
    o = bpy.data.objects.new('cam', cd); bpy.context.scene.collection.objects.link(o); o.location = loc
    q = (V(target) - V(loc)).to_track_quat('-Z', 'Y'); o.rotation_euler = (q @ Q((0, 0, 1), roll)).to_euler()
    if focus is not None:
        cd.dof.use_dof = True; cd.dof.focus_distance = (V(focus) - V(loc)).length if not isinstance(focus, (int, float)) else focus
        cd.dof.aperture_fstop = fstop; cd.dof.aperture_blades = 0
    bpy.context.scene.camera = o; bpy.context.view_layer.update(); return o

def sun(elev, azim, energy=4.0, angle=1.0, color='#fff0d6'):
    """azim: güneşin geldiği yön (derece, 0 = +Y arkası, 90 = +X sağ)."""
    l = bpy.data.lights.new('sun', 'SUN'); l.energy = energy; l.angle = math.radians(angle); l.color = srgb(color)
    o = bpy.data.objects.new('sun', l); bpy.context.scene.collection.objects.link(o)
    a, e = math.radians(azim), math.radians(elev)
    d = V((math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e)))
    o.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); return o, d

def light(kind, loc, energy, color='#ffffff', size=1.0, target=None, spot=45, blend=0.4, visible=True, shadow=True):
    l = bpy.data.lights.new(kind.lower(), kind); l.energy = energy; l.color = srgb(color)
    if kind == 'AREA': l.size = size; l.shape = 'DISK'
    else: l.shadow_soft_size = size
    if kind == 'SPOT': l.spot_size = math.radians(spot); l.spot_blend = blend
    l.use_shadow = shadow
    o = bpy.data.objects.new(kind.lower(), l); bpy.context.scene.collection.objects.link(o); o.location = loc
    if target is not None: o.rotation_euler = (V(target) - V(loc)).to_track_quat('-Z', 'Y').to_euler()
    if not visible: o.visible_glossy = False
    return o

def world_nodes():
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True
    nt = w.node_tree; nt.nodes.clear(); return w, nt, nt.nodes, nt.links

def sky(stops, strength=1.0, amb=None, amb_strength=0.8, sun_dir=None, glow='#fff1cf', glow_amt=0.6, glow_pow=8.0, wisps=0.0, wisp_col='#ffffff', rot=0.0):
    """Gökyüzü: yükseltiye göre renk geçişi + güneş çevresinde ışıma + isteğe bağlı ince tül bulut. Kamera/yansıma bunu görür;
    dağınık ışık için ayrı renk verilebilir (gölgeler temiz kalsın)."""
    w, nt, N, L = world_nodes(); g = _WG(nt)
    out = N.new('ShaderNodeOutputWorld'); tc = N.new('ShaderNodeTexCoord').outputs['Generated']
    z = g.xyz(tc)['Z']; col = g.ramp(g.math('MAXIMUM', z, 0.0), stops)
    if wisps:
        nz = g.noise(g.mapping(tc, (1.0, 1.0, 5.0), rot=(0, 0, rot)), 2.6, 6, 0.6)
        f = g.math('MULTIPLY', g.rng(nz, 0.5, 0.78), g.rng(z, 0.02, 0.2)); col = g.mix(g.math('MULTIPLY', f, wisps), col, wisp_col)
    if sun_dir is not None:
        dn = N.new('ShaderNodeVectorMath'); dn.operation = 'DOT_PRODUCT'; L.new(tc, dn.inputs[0]); dn.inputs[1].default_value = tuple(sun_dir)
        d = g.math('MAXIMUM', dn.outputs['Value'], 0.0)
        gl = g.math('ADD', g.math('MULTIPLY', g.math('POWER', d, glow_pow), glow_amt), g.math('MULTIPLY', g.math('POWER', d, glow_pow * 14), glow_amt))
        col = g.mix(g.math('MINIMUM', gl, 1.0), col, glow)
    bg = N.new('ShaderNodeBackground'); L.new(col, bg.inputs[0]); bg.inputs[1].default_value = strength
    if amb:
        b2 = N.new('ShaderNodeBackground'); b2.inputs[0].default_value = C(amb); b2.inputs[1].default_value = amb_strength
        lp = N.new('ShaderNodeLightPath'); mx = N.new('ShaderNodeMixShader')
        f = g.math('MAXIMUM', lp.outputs['Is Camera Ray'], g.math('MAXIMUM', lp.outputs['Is Glossy Ray'], lp.outputs['Is Transmission Ray']))
        L.new(f, mx.inputs[0]); L.new(b2.outputs[0], mx.inputs[1]); L.new(bg.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], out.inputs[0])
    else: L.new(bg.outputs[0], out.inputs[0])
    return w

class _WG(G):
    def __init__(self, nt): self.nt = nt; self.n = nt.nodes; self.l = nt.links; self.b = None

def volume_box(center, size, density=0.02, color='#ffffff', aniso=0.5, noise=None, falloff=None, step=None):
    """Sis / ışık huzmesi hacmi. noise=(ölçek, alt, üst): yoğunluk lekeleri. falloff=(z0, z1): z0'da tam, z1'de sıfır."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=center); o = bpy.context.object; o.scale = size; o.name = 'sis'
    m = bpy.data.materials.new('sis'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = _WG(nt)
    out = nt.nodes.new('ShaderNodeOutputMaterial'); pv = nt.nodes.new('ShaderNodeVolumeScatter')
    pv.inputs['Color'].default_value = C(color); pv.inputs['Anisotropy'].default_value = aniso
    d = None
    if noise:
        d = g.rng(g.noise(g.pos(), noise[0], 3), noise[1], noise[2])
    if falloff:
        f = g.rng(g.xyz(g.pos())['Z'], falloff[0], falloff[1], 1.0, 0.0); d = f if d is None else g.math('MULTIPLY', d, f)
    if d is not None: nt.links.new(g.math('MULTIPLY', d, density), pv.inputs['Density'])
    else: pv.inputs['Density'].default_value = density
    nt.links.new(pv.outputs[0], out.inputs['Volume']); o.data.materials.append(m)
    if step:
        try: m.cycles.volume_step_rate = step; o.cycles.use_adaptive_subdivision = False
        except Exception: pass
    return o

# ------------------------------------------------------------------ oyun modelleri

_IMG = {}
def image(path, data=False):
    k = (path, data)
    if k not in _IMG:
        im = bpy.data.images.load(path)
        if data: im.colorspace_settings.name = 'Non-Color'
        _IMG[k] = im
    return _IMG[k]

def tex_mat(name, base, normal=None, rough=0.55, coat=0.0, sss=0.0, sss_col=(1.0, 0.45, 0.3), nstr=1.0, sat=1.0, val=1.0, spec=0.4, detail=0.0, dscale=30.0, moss=None, sheen=0.0):
    """Oyun dokusu (taban renk + normal) → Cycles. detail: yakın planda ince pürüz (kabartma + ton)."""
    m, g = new_mat(name); b = g.b
    t = g.n.new('ShaderNodeTexImage'); t.image = image(base); t.interpolation = 'Cubic'; col = t.outputs['Color']
    if sat != 1.0 or val != 1.0:
        hs = g.n.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = sat; hs.inputs['Value'].default_value = val; g.l.new(col, hs.inputs['Color']); col = hs.outputs[0]
    nrm = None
    if normal:
        n = g.n.new('ShaderNodeTexImage'); n.image = image(normal, True); nm = g.n.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = nstr
        g.l.new(n.outputs['Color'], nm.inputs['Color']); nrm = nm.outputs[0]
    if detail:
        nz = g.noise(g.obj(), dscale, 6, 0.6); col = g.mix(g.rng(nz, 0.35, 0.7, 0.0, 0.35 * detail), col, '#000000', 'SOFT_LIGHT')
        nrm = g.bump(nz, 0.35 * detail, 0.02, nrm)
    if moss:      # (renk, miktar): üst yüzlere yosun
        geo = g.n.new('ShaderNodeNewGeometry'); nzv = g.xyz(geo.outputs['Normal'])['Z']
        mk = g.rng(g.math('ADD', nzv, g.math('MULTIPLY', g.noise(g.pos(), 3.0, 5), 0.8)), 1.5 - moss[1], 1.65 - moss[1])
        col = g.mix(mk, col, g.mix(g.noise(g.pos(), 14.0, 3), moss[0], '#9cc04a'))
    g._in(b.inputs['Base Color'], col); b.inputs['Roughness'].default_value = rough; b.inputs['Specular IOR Level'].default_value = spec
    if nrm is not None: g.l.new(nrm, b.inputs['Normal'])
    if coat: b.inputs['Coat Weight'].default_value = coat; b.inputs['Coat Roughness'].default_value = 0.12
    if sss: b.inputs['Subsurface Weight'].default_value = sss; b.inputs['Subsurface Radius'].default_value = sss_col; b.inputs['Subsurface Scale'].default_value = 0.05
    if sheen: b.inputs['Sheen Weight'].default_value = sheen
    return m

def _find(base):
    for e in ('.jpg', '.png'):
        if os.path.exists(base + e): return base + e

def import_fbx(path):
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=path); bpy.context.view_layer.update()
    return [o for o in bpy.data.objects if o not in before]

_MODELS = {}
def model_meshes(name, folder=None, **mat):
    """Env modelini bir kez yükler; dönüşümü ağa işler; taban z = 0, yatayda orta. Döner: (ağ listesi, boyutlar)."""
    k = (name, tuple(sorted((a, str(b)) for a, b in mat.items())))
    if k in _MODELS: return _MODELS[k]
    d = os.path.join(folder or ENV, name)
    if not os.path.isdir(d): d = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'code3d', 'eski', name)      # oyundan kalkan modeller
    objs = import_fbx(os.path.join(d, name + '.fbx'))
    b = _find(os.path.join(d, name + '_basecolor')); n = _find(os.path.join(d, name + '_normal'))
    m = tex_mat(name + '_m%d' % len(_MODELS), b, n, **mat) if b else None
    ms = []
    for o in objs:
        if o.type != 'MESH': continue
        me = o.data.copy(); me.transform(o.matrix_world); me.materials.clear()
        if m: me.materials.append(m)
        me.name = name + '/' + o.name; ms.append(me)
    for o in objs: bpy.data.objects.remove(o, do_unlink=True)
    P = np.concatenate([_co(me) for me in ms]); lo, hi = P.min(0), P.max(0)
    off = M.Translation((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2]))
    for me in ms: me.transform(off)
    _MODELS[k] = (ms, hi - lo); return _MODELS[k]

def _co(me):
    a = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', a); return a.reshape(-1, 3)

def model(name, loc=(0, 0, 0), h=None, w=None, yaw=0.0, scale=None, tilt=(0, 0), subsurf=0, sink=0.0, **mat):
    """Oyun modelini yerleştirir: h = yükseklik ya da w = en geniş yatay kenar (m). yaw derece."""
    ms, dim = model_meshes(name, **mat)
    s = scale if scale else (h / dim[2] if h else w / max(dim[0], dim[1]))
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    root.location = V(loc) - V((0, 0, sink)); root.scale = (s,) * 3
    root.rotation_euler = (M.Rotation(math.radians(yaw), 4, 'Z') @ Euler((math.radians(tilt[0]), math.radians(tilt[1]), 0)).to_matrix().to_4x4()).to_euler()
    for me in ms:
        o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); o.parent = root
        if subsurf:
            md = o.modifiers.new('ss', 'SUBSURF'); md.levels = 0; md.render_levels = subsurf
    return root

def parts(root): return {o.name.split('/')[-1].split('.')[0]: o for o in root.children}

# ------------------------------------------------------------------ Okti

KIM = OPT.get('kim', 'pet_15')      # görsellerdeki arkadaş: çocuğun ilk gördüğü karakter Seki (kullanıcı, 24 Aralık 2026); kim=pet_13_yavru → Okti

def okti_skin(name='okti_skin', glow=0.0, kim=KIM):
    """Vinil oyuncak ten: yumuşak yüzey altı saçılma + ince cila; doku oyundaki renk dokusu."""
    m = tex_mat(name, os.path.join(PETS, kim, kim + '_basecolor.jpg'), rough=0.36, coat=0.35, sss=0.22, sss_col=(0.5, 0.75, 1.0) if kim.startswith('pet_13') else (1.0, 0.62, 0.35), spec=0.45)
    b = m.node_tree.nodes['Principled BSDF']; b.inputs['Coat Roughness'].default_value = 0.1; b.inputs['Subsurface Scale'].default_value = 0.06
    if glow:
        lk = b.inputs['Base Color'].links[0].from_socket; m.node_tree.links.new(lk, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow
    return m

def cloth_mat(name, png):
    m, g = new_mat(name); t = g.n.new('ShaderNodeTexImage'); t.image = image(png); o = g.obj()
    # ince örgü: iki yönlü sık dalga + hafif buruşukluk
    w1 = g.wave(o, 38.0, 0.6, 0, 'Z'); w2 = g.wave(o, 38.0, 0.6, 0, 'X'); wv = g.math('MULTIPLY', w1, w2)
    fold = g.noise(g.mapping(o, (3, 3, 6)), 1.6, 3)
    col = g.mix(g.rng(wv, 0.0, 0.5, 0.16, 0.0), t.outputs['Color'], '#7a3a10', 'MULTIPLY')
    g.out(col, 0.82, g.bump(g.math('ADD', g.math('MULTIPLY', wv, 0.12), fold), 0.5, 0.03)); g.b.inputs['Sheen Weight'].default_value = 0.35
    g.b.inputs['Specular IOR Level'].default_value = 0.2
    return m

def okti(clip='idle', frame=1, h=1.0, loc=(0, 0, 0), yaw=0.0, pose=None, root_tilt=(0, 0, 0), ground=True, glow=0.0, keep=None, lift=0.0, kim=KIM, yuz=None):
    """Oyundaki arkadaş (kim: Pets klasörü; Okti giyimli). yuz: {yüz biçimi: 0..1} (gulA gülümseme, ahA şaşkın ağız, awG açık ağız, kL5/kR5 kısık göz, bakL/R/U/D). pose: {kemik kısa adı: (x°, y°, z°)} iskelet uzayında ek dönüş, klip karesinin üstüne.
    keep: {kemik: 0..1} klip yerine dinlenme duruşuna çekme (1 = klip aynen). h: baş tepesi–ayak boyu (dinlenmede)."""
    d = os.path.join(PETS, kim, kim); objs = import_fbx(d + '.fbx')
    arm = next(o for o in objs if o.type == 'ARMATURE'); body = [o for o in objs if o.type == 'MESH']
    H0 = max(v.co.z for o in body for v in o.data.vertices) - min(v.co.z for o in body for v in o.data.vertices)
    wr = import_fbx(d + '_wear.fbx') if os.path.exists(d + '_wear.fbx') else []; wm = [o for o in wr if o.type == 'MESH']
    skin = okti_skin(glow=glow, kim=kim)
    for o in body:
        if o.data.shape_keys:
            for k, v in (yuz or {'awG': .16, 'ahA': .45}).items(): o.data.shape_keys.key_blocks[k].value = v
    for o in body: o.data.materials.clear(); o.data.materials.append(skin)
    for o in wm:
        nm = 'base_top' if 'top' in o.name else 'base_bottom'
        o.data.materials.clear(); o.data.materials.append(cloth_mat(nm, os.path.join(ITEMS, nm, 'shell_basecolor.png')))
        for md in o.modifiers:
            if md.type == 'ARMATURE': md.object = arm
        o.parent = arm; o.matrix_parent_inverse = M()
    for o in wr:
        if o.type != 'MESH': bpy.data.objects.remove(o, do_unlink=True)
    cl = import_fbx(d + '@' + clip + '.fbx'); src = next(o for o in cl if o.type == 'ARMATURE'); act = src.animation_data.action
    for o in cl: bpy.data.objects.remove(o, do_unlink=True)
    arm.animation_data_create(); arm.animation_data.action = act
    sc = bpy.context.scene; sc.frame_set(int(frame)); bpy.context.view_layer.update()
    st = {pb.name: (pb.location.copy(), pb.rotation_quaternion.copy(), pb.scale.copy()) for pb in arm.pose.bones}
    arm.animation_data_clear()
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'; l, q, s = st[pb.name]; k = (keep or {}).get(pb.name.split(':')[-1], 1.0)
        pb.location = l; pb.rotation_quaternion = Q().slerp(q, k); pb.scale = s
    bpy.context.view_layer.update()
    for nm, r in (pose or {}).items():
        pb = next((b for b in arm.pose.bones if b.name.split(':')[-1] == nm), None)
        if pb is None: log('kemik yok', nm); continue
        hd = pb.matrix.translation.copy(); rot = Euler([math.radians(a) for a in r]).to_matrix().to_4x4()
        pb.matrix = M.Translation(hd) @ rot @ M.Translation(-hd) @ pb.matrix; bpy.context.view_layer.update()
    for o in body + wm:
        md = o.modifiers.new('ss', 'SUBSURF'); md.levels = 1; md.render_levels = 2
        for p in o.data.polygons: p.use_smooth = True
    s = h / H0; root = bpy.data.objects.new('okti', None); sc.collection.objects.link(root)
    mw = arm.matrix_world.copy(); arm.parent = root; arm.matrix_parent_inverse = M(); arm.matrix_basis = mw
    root.scale = (s,) * 3; root.rotation_euler = Euler([math.radians(a) for a in (root_tilt[0], root_tilt[1], yaw + root_tilt[2])]); root.location = loc
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); lo = 1e9; pts = []
    for o in body:
        e = o.evaluated_get(dg); me = e.to_mesh(); a = _co(me); mt = np.array(e.matrix_world); pts.append(a @ mt[:3, :3].T + mt[:3, 3]); e.to_mesh_clear()
    P = np.concatenate(pts); lo = P[:, 2].min()
    if ground: root.location.z += loc[2] - lo + lift
    bpy.context.view_layer.update(); root['alt'] = float(lo)
    log('okti', clip, frame, 'boy', round(float(P[:, 2].max() - lo), 2)); return root, arm

def bone_pos(arm, name):
    pb = next(b for b in arm.pose.bones if b.name.split(':')[-1] == name); return arm.matrix_world @ pb.head

# ------------------------------------------------------------------ serpme (ağ paylaşan örnekler)

def collection(name, objs=None, hide=True):
    c = bpy.data.collections.new(name)
    for o in objs or []:
        for u in list(o.users_collection): u.objects.unlink(o)
        c.objects.link(o)
    return c

def capture(fn, name):
    """fn() içinde kurulan nesneleri sahneden alıp örneklenecek koleksiyona koyar."""
    before = set(bpy.data.objects); fn(); return collection(name, [o for o in bpy.data.objects if o not in before])

def inst(col, loc, s=1.0, rot=(0, 0, 0)):
    e = bpy.data.objects.new('i_' + col.name, None); e.instance_type = 'COLLECTION'; e.instance_collection = col
    e.location = loc; e.scale = s if isinstance(s, (tuple, list)) else (s,) * 3; e.rotation_euler = rot; bpy.context.scene.collection.objects.link(e); return e

def obj(me, loc, s=1.0, rot=(0, 0, 0), name=None):
    o = bpy.data.objects.new(name or me.name, me); o.location = loc; o.scale = s if isinstance(s, (tuple, list)) else (s,) * 3; o.rotation_euler = rot
    bpy.context.scene.collection.objects.link(o); return o

def scatter_faces(name, protos, P, S, YAW, TILT=None):
    """Çok sayıda örnek: nokta başına bir üçgen yüzü olan taşıyıcı ağ + 'FACES' örnekleme (100 bin örnek saniyeler içinde).
    protos: nesne listesi (tür tür dağıtılır). P (n,3), S (n,), YAW (n,)."""
    n = len(P); k = len(protos); R = np.random.default_rng(len(name) + n); pick = R.integers(0, k, n); out = []
    for i, pr in enumerate(protos):
        sel = np.where(pick == i)[0]
        if len(sel) == 0: continue
        p, s, y = P[sel], S[sel], YAW[sel]; m = len(sel)
        # yüz başına örnek: normal +Z, ilk kenar yönü = dönüş, alan^0.5 = ölçek
        L = s * 1.0; tilt = TILT[sel] if TILT is not None else np.zeros((m, 2), np.float32)
        ux = np.stack([np.cos(y), np.sin(y), tilt[:, 0]], -1); uy = np.stack([-np.sin(y), np.cos(y), tilt[:, 1]], -1)
        q = np.stack([p + (-ux - uy) * (L / 2)[:, None], p + (ux - uy) * (L / 2)[:, None], p + (ux + uy) * (L / 2)[:, None], p + (-ux + uy) * (L / 2)[:, None]], 1).reshape(-1, 3).astype(np.float32)
        me = bpy.data.meshes.new(name + '_t%d' % i); me.vertices.add(len(q)); me.vertices.foreach_set('co', q.ravel())
        me.loops.add(m * 4); me.loops.foreach_set('vertex_index', np.arange(m * 4, dtype=np.int32)); me.polygons.add(m)
        me.polygons.foreach_set('loop_start', np.arange(0, m * 4, 4, dtype=np.int32)); me.update(calc_edges=True)
        c = bpy.data.objects.new(name + '_t%d' % i, me); bpy.context.scene.collection.objects.link(c)
        c.instance_type = 'FACES'; c.use_instance_faces_scale = True; c.instance_faces_scale = 1.0; c.show_instancer_for_render = False
        pr.parent = c; pr.location = (0, 0, 0); pr.matrix_parent_inverse = M()
        if pr.name not in bpy.context.scene.collection.objects:
            for u in list(pr.users_collection): u.objects.unlink(pr)
            bpy.context.scene.collection.objects.link(pr)
        out.append(c)
    return out

def grid(name, X, Y, Z, mat, attrs=None): return CS.mesh_from_grid(name, X, Y, Z, mat, attrs)

def fbm(x, y, f, seed=0, oct=4, gain=0.5):
    """Hızlı değer gürültüsü (numpy), ~ -1..1."""
    def h(i, j, s):
        n = (i * 374761393 + j * 668265263 + s * 1274126177) & 0xffffffff; n = ((n ^ (n >> 13)) * 1103515245) & 0xffffffff
        return ((n ^ (n >> 16)) & 0xffff) / 65535.0
    x = np.asarray(x, np.float64); y = np.asarray(y, np.float64); s = np.zeros(np.broadcast(x, y).shape); a = 1.0; t = 0.0
    for o in range(oct):
        u, v = x * f + 17.3 * o, y * f - 9.1 * o; i, j = np.floor(u).astype(np.int64), np.floor(v).astype(np.int64); fu, fv = u - i, v - j
        fu = fu * fu * fu * (fu * (fu * 6 - 15) + 10); fv = fv * fv * fv * (fv * (fv * 6 - 15) + 10); q = seed + o * 101
        n = (h(i, j, q) * (1 - fu) + h(i + 1, j, q) * fu) * (1 - fv) + (h(i, j + 1, q) * (1 - fu) + h(i + 1, j + 1, q) * fu) * fv
        s += (n * 2 - 1) * a; t += a; a *= gain; f *= 2.03
    return (s / t).astype(np.float32)

# ------------------------------------------------------------------ çekim + son işlem

def render(path=None):
    sc = bpy.context.scene; path = path or OUT; os.makedirs(os.path.dirname(path), exist_ok=True)
    s = sc.render.image_settings; s.file_format = 'PNG'; s.color_mode = 'RGB'; s.color_depth = '16'; s.compression = 15
    k = opt('kirp', '')
    if k: a = [float(q) for q in str(k).split(',')]; sc.render.use_border = sc.render.use_crop_to_border = True; sc.render.border_min_x, sc.render.border_min_y, sc.render.border_max_x, sc.render.border_max_y = a
    sc.render.filepath = path; t = time.time(); log('çekim başlıyor', sc.cycles.samples, 'örnek, %', sc.render.resolution_percentage)
    bpy.ops.render.render(write_still=True); log('çekim bitti', round(time.time() - t), 'sn', path)

# ------------------------------------------------------------------ kadraj yardımcıları

CACHE = os.environ.get('YUK_ONBELLEK', os.path.join(os.environ.get('TMPDIR', '/tmp'), 'moyo_yukleme'))

def frame_ray(u, v):
    """Ekran noktası (0..1, sol alt) → dünya ışını (merkez, yön)."""
    sc = bpy.context.scene; cam = sc.camera; bpy.context.view_layer.update()
    tr, br, bl, tl = [V(c) for c in cam.data.view_frame(scene=sc)]; lp = bl + (br - bl) * u + (tl - bl) * v
    return cam.matrix_world.translation.copy(), (cam.matrix_world.to_3x3() @ lp).normalized()

def frame_at(u, v, dist): o, d = frame_ray(u, v); return o + d * dist
def frame_ground(u, v, z=0.0): o, d = frame_ray(u, v); return o + d * ((z - o.z) / d.z)

def clean_plate(png):
    """Bulut levhasının saçılmış kenar piksellerini yumuşatır; sonucu yanına _t.png olarak saklar."""
    out = png[:-4] + '_t.png'
    if os.path.exists(out) and os.path.getmtime(out) > os.path.getmtime(png): return out
    from PIL import Image, ImageFilter
    a = np.asarray(Image.open(png).convert('RGBA'), np.float32) / 255; A = a[..., 3:]; p = np.concatenate([a[..., :3] * A, A], -1); b = np.stack([np.asarray(Image.fromarray(p[..., c]).filter(ImageFilter.GaussianBlur(1.6)) if False else Image.fromarray((p[..., c] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.6)), np.float32) / 255 for c in range(4)], -1)
    w = np.stack([np.asarray(Image.fromarray((p[..., c] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)), np.float32) / 255 for c in range(4)], -1)
    al = b[..., 3]; al2 = np.clip((al - .28) / .62, 0, 1); al2 = al2 * al2 * (3 - 2 * al2); k = np.clip((A[..., 0] - .75) / .2, 0, 1)[..., None]; far = w[..., :3] / np.maximum(w[..., 3:], 1e-3); c = a[..., :3] * k + far * (1 - k)
    Image.fromarray((np.clip(np.concatenate([c, al2[..., None]], -1), 0, 1) * 255 + .5).astype(np.uint8)).save(out); return out

def plate(name, png, u, v, dist, wfrac, strength=1.0, tint='#ffffff', haze=None, flip=False, glossy=True, sat=1.0, lift=0.0, lift_col='#9fc8ee', gain=1.0, soft=0.0):
    """Saydam PNG'yi kameraya dönük, kendinden ışıklı levha olarak asar. wfrac: ekran genişliğine oran. haze=(renk, miktar)."""
    sc = bpy.context.scene; cam = sc.camera; im = image(clean_plate(png)); im.alpha_mode = 'STRAIGHT'; p = frame_at(u, v, dist)
    fr = cam.data.view_frame(scene=sc); half = abs(fr[0].x / fr[0].z); fwd = cam.matrix_world.to_3x3() @ V((0, 0, -1)); dep = (p - cam.matrix_world.translation).dot(fwd)
    w = 2 * half * dep * wfrac; h = w * im.size[1] / im.size[0]
    me = bpy.data.meshes.new(name); me.from_pydata([(-w / 2, -h / 2, 0), (w / 2, -h / 2, 0), (w / 2, h / 2, 0), (-w / 2, h / 2, 0)], [], [(0, 1, 2, 3)])
    uv = me.uv_layers.new(name='UVMap'); q = [(1, 0), (0, 0), (0, 1), (1, 1)] if flip else [(0, 0), (1, 0), (1, 1), (0, 1)]
    for i, c in enumerate(q): uv.data[i].uv = c
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = _WG(nt); N, L = nt.nodes, nt.links
    t = N.new('ShaderNodeTexImage'); t.image = im; t.extension = 'CLIP'; col = t.outputs['Color']
    if sat != 1.0:
        hs = N.new('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = sat; L.new(col, hs.inputs['Color']); col = hs.outputs[0]
    if lift: col = g.mix(lift, col, g.mix(1.0, col, lift_col, 'SCREEN'))          # gölgeleri gök rengine açar
    if tint != '#ffffff': col = g.mix(1.0, col, tint, 'MULTIPLY')
    if haze: col = g.mix(haze[1], col, haze[0])
    em = N.new('ShaderNodeEmission'); L.new(col, em.inputs[0]); em.inputs[1].default_value = strength; tr = N.new('ShaderNodeBsdfTransparent')
    mx = N.new('ShaderNodeMixShader'); al = t.outputs['Alpha']
    if soft: uvs = g.xyz(N.new('ShaderNodeTexCoord').outputs['UV']); al = g.math('MULTIPLY', al, g.rng(uvs['Y'], 0.22, 0.22 + soft))     # alt kenarı pusa karıştırır
    L.new(al, mx.inputs[0]); L.new(tr.outputs[0], mx.inputs[1]); L.new(em.outputs[0], mx.inputs[2])
    L.new(mx.outputs[0], N.new('ShaderNodeOutputMaterial').inputs[0]); me.materials.append(m)
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); o.location = p; o.rotation_euler = cam.matrix_world.to_euler()
    o.visible_shadow = False; o.visible_diffuse = False; o.visible_volume_scatter = False; o.visible_glossy = glossy
    return o

def group(name, objs):
    r = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(r)
    for o in objs:
        if o.parent is None: o.parent = r
    return r

def grab(fn, name='grup'):
    """fn() içinde kurulan her şeyi tek köke bağlar (taşı/döndür/ölçekle)."""
    b = set(bpy.data.objects); fn(); return group(name, [o for o in bpy.data.objects if o not in b])

def shaft(u0, v0, u1, v1, dist, w0, w1, strength=0.3, color='#fff2b8', seed=0, fade=(0.0, 0.25, 0.35), stripe=.85):
    """Kameraya dönük ışık huzmesi levhası: ekranda (u0, v0) üst uçtan (u1, v1) alt uca; kenarı yumuşak, içi ince çizgili, altta söner."""
    cam = bpy.context.scene.camera; a, b = frame_at(u0, v0, dist), frame_at(u1, v1, dist); d = b - a; vw = cam.matrix_world.to_3x3() @ V((0, 0, -1)); s = d.cross(vw).normalized()
    me = bpy.data.meshes.new('huzme'); me.from_pydata([a - s * w0, a + s * w0, b + s * w1, b - s * w1], [], [(0, 1, 2, 3)]); ul = me.uv_layers.new(name='UVMap')
    n = 24; me.clear_geometry(); vs = []; fs = []
    for i in range(n + 1): t = i / n; p = a.lerp(b, t); w = w0 + (w1 - w0) * t; vs += [p - s * w, p + s * w]
    fs = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n)]; me.from_pydata(vs, [], fs); ul = me.uv_layers.new(name='UVMap')
    for li in me.loops: ul.data[li.index].uv = (li.vertex_index % 2, (li.vertex_index // 2) / n)
    m = bpy.data.materials.new('huzme'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); g = _WG(nt); uv = nt.nodes.new('ShaderNodeTexCoord').outputs['UV']; q = g.xyz(uv)
    e = g.math('MULTIPLY', g.rng(q['X'], 0, .5), g.rng(q['X'], 1., .5)); st = g.noise(g.mapping(uv, (9, .25, 1), loc=(seed * 3.7, seed, 0)), 1.0, 4, .6)
    k = g.math('MULTIPLY', g.math('MULTIPLY', e, g.rng(st, .30, .72, 1. - stripe, 1.)), g.math('MULTIPLY', g.rng(q['Y'], fade[0], fade[1]), g.rng(q['Y'], 1., 1. - fade[2])))
    em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = C(color); nt.links.new(g.math('MULTIPLY', k, strength), em.inputs[1]); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); ad = nt.nodes.new('ShaderNodeAddShader')
    nt.links.new(em.outputs[0], ad.inputs[0]); nt.links.new(tr.outputs[0], ad.inputs[1]); nt.links.new(ad.outputs[0], nt.nodes.new('ShaderNodeOutputMaterial').inputs[0]); me.materials.append(m)
    o = bpy.data.objects.new('huzme', me); bpy.context.scene.collection.objects.link(o); o.visible_shadow = o.visible_diffuse = o.visible_glossy = o.visible_volume_scatter = False; return o

def rock_soft(name, cols=('#6f6468', '#a99a92', '#ddd0c0'), moss=None, layers=3.0, bump=0.6):
    """Yumuşak kaya: yatay tabaka tonları + yağmur izi + ince pütür; üst yüzlerde yosun/çim (hücre çatlağı yok)."""
    m, g = new_mat(name); o = g.obj(); n1 = g.noise(o, 2.2, 6, .62); n2 = g.noise(o, 11., 6, .68); st = g.noise(g.mapping(o, (.6, .6, layers * 2)), 2.0, 4, .6); v = g.noise(g.mapping(o, (5, 5, .7)), 1.6, 4, .6)
    f = g.math('ADD', g.math('ADD', g.math('MULTIPLY', n1, .4), g.math('MULTIPLY', st, .35)), g.math('MULTIPLY', n2, .25)); col = g.ramp(f, [(.34, cols[0]), (.5, cols[1]), (.68, cols[2])]); col = g.mix(g.rng(v, .56, .74, 0, .45), col, cols[0])
    if moss:
        nz = g.xyz(g.n.new('ShaderNodeNewGeometry').outputs['Normal'])['Z']; k = g.rng(g.math('ADD', nz, g.math('MULTIPLY', g.math('SUBTRACT', n2, .5), .9)), .62, .80); mc = g.ramp(n2, [(.35, moss[0]), (.65, moss[1])]); col = g.mix(k, col, mc)
    g.out(col, .85, g.bump(g.math('ADD', g.math('MULTIPLY', n2, .6), g.math('MULTIPLY', st, .7)), bump, .06)); return m
