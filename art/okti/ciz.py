"""Yüksek modeli çizer (inceleme).  python ciz.py <klasör> <çıktı.png> <en> <boy> <x,z,ölçek> ad:açı ad:açı ..."""
import sys, math, pickle, numpy as np, bpy
from deri import sucker_mesh, place, C, mix, smooth, palet
from parcalar import eye, eye_color, lips, lid, siphon
d, out, W, HH, view = sys.argv[1:6]; shots = [a.split(':') for a in sys.argv[6:]]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def mat(name, rough, coat=0, sss=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; a = m.node_tree.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'c'
    m.node_tree.links.new(a.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = rough; b.inputs['Coat Weight'].default_value = coat; b.inputs['Coat Roughness'].default_value = .12
    if sss: b.inputs['Subsurface Weight'].default_value = sss; b.inputs['Subsurface Radius'].default_value = (.02, .03, .04); b.inputs['Subsurface Scale'].default_value = .5
    return m


SK, EY, LP = mat('deri', .42, .10, .10), mat('goz', .08, 1), mat('dudak', .42, .15)


def mesh(n, v, f, c, m):
    me = bpy.data.meshes.new(n); me.vertices.add(len(v)); me.vertices.foreach_set('co', np.asarray(v, np.float32).ravel()); k = len(f)
    me.loops.add(k * 3); me.loops.foreach_set('vertex_index', np.asarray(f, np.int32).ravel()); me.polygons.add(k); me.polygons.foreach_set('loop_start', np.arange(0, k * 3, 3, dtype=np.int32)); me.polygons.foreach_set('loop_total', np.full(k, 3, np.int32))
    me.polygons.foreach_set('use_smooth', np.ones(k, bool)); me.update(); a = me.color_attributes.new('c', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[lin(np.asarray(c)), np.ones(len(v))].astype(np.float32).ravel()); me.materials.append(m); return me


cache = {}


def parts(name):
    if name in cache: return cache[name]
    z = np.load(f'{d}/{name}.npz'); p = pickle.load(open(f'{d}/{name}.pkl', 'rb')); palet(p['sp']); out = [mesh(name, z['v'], z['f'], z['c'], SK)]
    sm = sucker_mesh(40); v, uv, f, own = place(sm, p['sk']); rr = np.tile(np.hypot(*(sm[1] - .5).T) * 2, len(p['sk']))
    c = mix(C['vantuz'], C['vantuz2'], smooth(.75, .45, rr)); c = mix(c, C['cukur'], smooth(.46, .25, rr)); c = mix(c, C['vantuz2'], .6 * smooth(.93, 1, rr)); out.append(mesh('vantuz', v, f, c, LP))
    for s in (1, -1): v, uv, f, q, _ = eye(p['sp'], s); out.append(mesh('goz', v, f[:, ::-1], eye_color(q, s, p['sp']['eye']['bebek']), EY)); v, uv, f, cl = lid(p['sp'], s); out.append(mesh('kapak', v, f, cl, SK))
    (v, uv, f, c), (bv, bf, bc) = lips(p['sp'], p['ly']); out += [mesh('dudak', v, f, c, LP), mesh('agiz', bv, bf, np.tile(bc, (len(bv), 1)), LP)]
    v, uv, f, cl = siphon(p['sp']); out.append(mesh('sifon', v, f, cl, SK)); cache[name] = out; return out


cx, cz, S = map(float, view.split(',')); step = S / len(shots)
for i, (n, a) in enumerate(shots):
    e = bpy.data.objects.new('e', None); sc.collection.objects.link(e); e.location.x = (i + .5) * step; e.rotation_euler.z = math.radians(float(a))
    for me in parts(n): o = bpy.data.objects.new(n, me); o.parent = e; sc.collection.objects.link(o)


def light(e, rot, c=(1, 1, 1)):
    l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = .25; l.color = c; o = bpy.data.objects.new('l', l); o.rotation_euler = rot; sc.collection.objects.link(o)


light(2.6, (.75, .15, .55), (1, .97, .9)); light(.9, (1.1, 0, -1.1), (.8, .9, 1)); light(1.2, (-1.0, 0, .4), (.85, .95, 1))
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.72, .84, .95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .55
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = S; cam.location = (S / 2 + cx, -20, cz); cam.rotation_euler = (math.pi / 2, 0, 0)
bpy.ops.preferences.addon_enable(module='cycles'); p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(x, 'use', x.type == 'METAL') for x in p.devices]
sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = int(W); sc.render.resolution_y = int(HH); sc.render.filepath = out; bpy.ops.render.render(write_still=True)
