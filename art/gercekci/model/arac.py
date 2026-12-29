"""Blender ortak araçları: numpy gürültüleri, ağ kurma, SDF → ağ (OpenVDB), sadeleştirme, yüksek → düşük pişirme, GLB çıktısı.
Çalıştırma: Blender -b --python <betik.py> -- <çıktı klasörü> [ad…]"""
import bpy, sys, os, time, math, numpy as np
ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
T0 = time.time()
def say(*a): print('>>', *a, f'{time.time() - T0:.1f} sn', flush=True)

# ---------- gürültü (hepsi (n,3) nokta alır)
def _h(i, s):
    q = i.astype(np.int64).astype(np.uint32); n = (q[..., 0] * np.uint32(1597334673)) ^ (q[..., 1] * np.uint32(3812015801)) ^ (q[..., 2] * np.uint32(2798796415)) ^ np.uint32((s * 2654435769 + 12345) & 0xffffffff)
    n ^= n >> np.uint32(16); n = n * np.uint32(2654435769); n ^= n >> np.uint32(13); n = n * np.uint32(1540483477); n ^= n >> np.uint32(15); return n
def h1(i, s=0): return _h(i, s).astype(np.float32) / 4294967295.
def h3(i, s=0): return np.stack([h1(i, s * 3 + k) for k in range(3)], -1)
def perlin(p, s=0):
    p = np.asarray(p, np.float32); i = np.floor(p).astype(np.int32); f = p - i; u = f * f * f * (f * (f * 6 - 15) + 10); r = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                o = np.array([dx, dy, dz], np.int32); g = h3(i + o, s) * 2 - 1; w = (u[..., 0] if dx else 1 - u[..., 0]) * (u[..., 1] if dy else 1 - u[..., 1]) * (u[..., 2] if dz else 1 - u[..., 2]); r = r + w * (g * (f - o)).sum(-1)
    return r * 1.1
def fbm(p, n=5, s=0, k=.5, l=2.03):
    p = np.asarray(p, np.float32); a, r = 1., 0.
    for i in range(n): r = r + a * perlin(p, s + i * 7); p = p * l + 11.3; a *= k
    return r
def sirt(p, n=5, s=0, k=.5):                                        # sırtlı gürültü
    p = np.asarray(p, np.float32); a, r = 1., 0.
    for i in range(n): r = r + a * (1 - 2 * np.abs(perlin(p, s + i * 7))); p = p * 2.07 + 5.1; a *= k
    return r
def voronoi(p, s=0, tit=1.):
    """(en yakın, ikinci, hücre no) uzaklıkları"""
    p = np.asarray(p, np.float32); i = np.floor(p).astype(np.int32); f = p - i; a = np.full(p.shape[:-1], 9., np.float32); b = a.copy(); c = np.zeros_like(a)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            for dz in (-1, 0, 1):
                o = np.array([dx, dy, dz], np.int32); r = o + .5 + (h3(i + o, s) - .5) * tit - f; d = np.sqrt((r * r).sum(-1)); k = h1(i + o, s + 99); m = d < a; b = np.where(m, a, np.minimum(b, d)); c = np.where(m, k, c); a = np.where(m, d, a)
    return a, b, c
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a * (1 - t) + b * t
def lin(c): c = np.asarray(c, float); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def hx(s): return lin([int(s[i:i + 2], 16) / 255 for i in (0, 2, 4)])

# ---------- ağ
def temiz():
    bpy.ops.wm.read_factory_settings(use_empty=True); p = bpy.context.preferences.addons.get('cycles')
    if not p: bpy.ops.preferences.addon_enable(module='cycles'); p = bpy.context.preferences.addons['cycles']
    p = p.preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(d, 'use', d.type == 'METAL') for d in p.devices]; s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'GPU'
def nesne(ad, v, f, uv=None, renk=None, duz=False):
    f = np.asarray(f); k = f.shape[1]; m = bpy.data.meshes.new(ad); m.vertices.add(len(v)); m.vertices.foreach_set('co', np.asarray(v, np.float32).ravel()); m.loops.add(len(f) * k); m.loops.foreach_set('vertex_index', f.astype(np.int32).ravel()); m.polygons.add(len(f)); m.polygons.foreach_set('loop_start', np.arange(0, len(f) * k, k, dtype=np.int32)); m.update(calc_edges=True)
    if uv is not None: u = m.uv_layers.new(name='UVMap'); u.data.foreach_set('uv', np.asarray(uv, np.float32)[f.ravel()].ravel())
    if renk is not None: a = m.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[renk, np.ones(len(v))].astype(np.float32).ravel())
    (m.shade_flat if duz else m.shade_smooth)(); o = bpy.data.objects.new(ad, m); bpy.context.scene.collection.objects.link(o); return o
def kose(o): m = o.data; v = np.empty(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', v); return v.reshape(-1, 3)
def yaz_kose(o, v): o.data.vertices.foreach_set('co', np.asarray(v, np.float32).ravel()); o.data.update()
def dik(o): m = o.data; v = np.empty(len(m.vertices) * 3, np.float32); m.vertex_normals.foreach_get('vector', v); return v.reshape(-1, 3)
def boya(o, c, ad='Col'):
    a = o.data.color_attributes.get(ad) or o.data.color_attributes.new(ad, 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[c, np.ones(len(c))].astype(np.float32).ravel())
def sec(*os_): bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in os_]; bpy.context.view_layer.objects.active = os_[-1]
def duzenle(o, tip, **k): sec(o); m = o.modifiers.new('m', tip); [setattr(m, a, b) for a, b in k.items()]; bpy.ops.object.modifier_apply(modifier='m')
def kopya(o, ad): c = o.copy(); c.data = o.data.copy(); c.name = ad; bpy.context.scene.collection.objects.link(c); return c
def sadelestir(o, n, ad=None): c = kopya(o, ad or o.name + '_d'); t = sum(len(p.vertices) - 2 for p in c.data.polygons); duzenle(c, 'DECIMATE', ratio=min(1, n / t)); duzenle(c, 'TRIANGULATE'); return c
def sdf_ag(D, h, lo, ad='sdf', uyar=0.):
    """D: (nx,ny,nz) uzaklık ızgarası (iç eksi) → dörtgen ağ"""
    import pyopenvdb as vdb
    g = vdb.FloatGrid(float(3 * h)); g.copyFromArray(np.clip(D, -3 * h, 3 * h).astype(np.float32)); g.gridClass = vdb.GridClass.LEVEL_SET; p, t, q = g.convertToPolygons(0., uyar); f = np.vstack([np.c_[q[:, 0], q[:, 1], q[:, 2]], np.c_[q[:, 0], q[:, 2], q[:, 3]], t.reshape(-1, 3)]) if len(t) else None
    v = p * h + np.asarray(lo); o = nesne(ad, v, q[:, ::-1]) if f is None else nesne(ad, v, f[:, ::-1]); return o
def uvac(o, aci=66, bos=.004): sec(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(aci), island_margin=bos, area_weight=.2); bpy.ops.object.mode_set(mode='OBJECT')

# ---------- pişirme
def _mal(o, ad): m = bpy.data.materials.new(ad); m.use_nodes = True; o.data.materials.clear(); o.data.materials.append(m); return m
def resim_yaz(a, yol, q=88):
    """a: (h,w,3|4) 0–1, alttan üste; dosya uzantısına göre webp / png"""
    h, w = a.shape[:2]; im = bpy.data.images.new('y', w, h, alpha=False, float_buffer=False); im.colorspace_settings.name = 'Non-Color'; b = np.ones((h, w, 4), np.float32); b[..., :3] = a[..., :3]; im.pixels.foreach_set(b.ravel()); im.filepath_raw = yol; im.file_format = {'webp': 'WEBP', 'png': 'PNG', 'jpg': 'JPEG'}[yol.split('.')[-1]]; im.save(quality=q); bpy.data.images.remove(im); say(os.path.basename(yol), w, h, os.path.getsize(yol) // 1024, 'KB')
def pisir(hi, lo, N, tur, ornek=8, disari=.06, pay=12):
    """tur: 'NORMAL' | 'AO' | 'renk' (hi'nin Col özniteliği) → (N,N,4) dizi"""
    s = bpy.context.scene; im = bpy.data.images.new('p', N, N, alpha=True, float_buffer=True); im.colorspace_settings.name = 'Non-Color'
    if tur == 'renk':
        m = _mal(hi, 'h'); nt = m.node_tree; a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; e = nt.nodes.new('ShaderNodeEmission'); nt.links.new(a.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], nt.nodes['Material Output'].inputs[0])
    elif not hi.data.materials: _mal(hi, 'h')
    m = _mal(lo, 'l'); n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n; s.cycles.samples = ornek; s.cycles.use_denoising = False; b = s.render.bake; b.use_selected_to_active = True; b.cage_extrusion = disari; b.max_ray_distance = disari * 2.5; b.margin = pay; b.margin_type = 'EXTEND'; sec(hi, lo)
    bpy.ops.object.bake(type='EMIT' if tur == 'renk' else tur); a = np.empty(N * N * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(N, N, 4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def glb(yol, *os_, **k):
    sec(*os_); bpy.ops.export_scene.gltf(filepath=yol, use_selection=True, export_format='GLB', export_yup=True, export_materials='NONE', export_tangents=False, export_apply=False, **k); say(os.path.basename(yol), os.path.getsize(yol) // 1024, 'KB')
def kure(alt): bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=alt, radius=1); return bpy.context.object
def cek(yol, W, H, kam, hedef, mm=50, orn=48, gun=(-.72, -.28 * -1, .58), dunya=(.45, .62, .85), g=4.):
    """hızlı bakış: güneş + gök"""
    from mathutils import Vector
    s = bpy.context.scene; c = bpy.data.objects.new('k', bpy.data.cameras.new('k')); s.collection.objects.link(c); c.location = kam; c.data.lens = mm; c.rotation_euler = (Vector(hedef) - Vector(kam)).to_track_quat('-Z', 'Y').to_euler(); s.camera = c
    l = bpy.data.objects.new('g', bpy.data.lights.new('g', 'SUN')); l.data.energy = g; l.data.angle = .02; l.data.color = (1, .93, .82); l.rotation_euler = Vector(gun).to_track_quat('Z', 'Y').to_euler(); s.collection.objects.link(l); w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (*dunya, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
    s.render.resolution_x, s.render.resolution_y = W, H; s.cycles.samples = orn; s.cycles.use_denoising = True; s.view_settings.view_transform = 'AgX'; s.render.filepath = yol; bpy.ops.render.render(write_still=True); bpy.data.objects.remove(c); bpy.data.objects.remove(l); say('görüntü', yol)
