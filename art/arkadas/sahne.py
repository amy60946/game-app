"""Ortak sahne: malzeme, ağ, tüy, ışık, zemin, Cycles ayarı."""
import numpy as np, bpy
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene


def mal(ad, rough, coat=0., sss=0., sheen=0., spec=.5):
    m = bpy.data.materials.new(ad); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; a = m.node_tree.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; m.node_tree.links.new(a.outputs[0], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = rough; b.inputs['Coat Weight'].default_value = coat; b.inputs['Coat Roughness'].default_value = .06; b.inputs['Subsurface Weight'].default_value = sss; b.inputs['Subsurface Radius'].default_value = (.03, .015, .012); b.inputs['Sheen Weight'].default_value = sheen; b.inputs['Specular IOR Level'].default_value = spec; return m


M = dict(deri=mal('deri', .48, .08, .12), goz=mal('goz', .20, .30), parlak=mal('parlak', .22, .6), mat=mal('mat', .55, .05, .05), yumusak=mal('yumusak', .8, 0, .08, .5, .2))
M['goz'].node_tree.nodes['Principled BSDF'].inputs['Coat Roughness'].default_value = .16; M['goz'].node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value = .30          # parlama boyalı: ortam yansıması bakışı bölmesin
hm = bpy.data.materials.new('tuy'); hm.use_nodes = True; nt = hm.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .62; b.inputs['Specular IOR Level'].default_value = .22; b.inputs['Sheen Weight'].default_value = .25
at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; hi = nt.nodes.new('ShaderNodeHairInfo'); mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs[3].default_value = .74; mr.inputs[4].default_value = 1.18; mu = nt.nodes.new('ShaderNodeVectorMath'); mu.operation = 'SCALE'
nt.links.new(hi.outputs['Intercept'], mr.inputs[0]); nt.links.new(at.outputs['Color'], mu.inputs[0]); nt.links.new(mr.outputs[0], mu.inputs['Scale']); nt.links.new(mu.outputs[0], b.inputs['Base Color'])


def lin(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def ag(ad, v, f, c, m, yer):
    me = bpy.data.meshes.new(ad); me.vertices.add(len(v)); me.vertices.foreach_set('co', v.astype(np.float32).ravel()); me.loops.add(len(f) * 3); me.loops.foreach_set('vertex_index', f.astype(np.int32).ravel()); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.arange(0, len(f) * 3, 3)); me.update(calc_edges=True); me.shade_smooth()
    a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[lin(np.asarray(c, float)), np.ones(len(v))].astype(np.float32).ravel()); me.materials.append(m); o = bpy.data.objects.new(ad, me); sc.collection.objects.link(o); o.matrix_world = yer; return o


def tuy(ad, P, c, kalin, yer):
    n, k = P.shape[:2]; h = bpy.data.hair_curves.new(ad); h.add_curves([k] * n); h.attributes['position'].data.foreach_set('vector', P.astype(np.float32).ravel()); r = h.attributes.new('radius', 'FLOAT', 'POINT') if 'radius' not in h.attributes else h.attributes['radius']
    r.data.foreach_set('value', (np.outer(np.full(n, kalin) if np.isscalar(kalin) else kalin, np.linspace(1, .18, k))).astype(np.float32).ravel()); a = h.attributes.new('Col', 'FLOAT_COLOR', 'CURVE'); a.data.foreach_set('color', np.c_[lin(c), np.ones(n)].astype(np.float32).ravel()); h.materials.append(hm); o = bpy.data.objects.new(ad, h); sc.collection.objects.link(o); o.matrix_world = yer


def isik(e, yer, boy, r=(1, 1, 1)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = e; l.shape = 'DISK'; l.size = boy; l.color = r; o = bpy.data.objects.new('l', l); o.location = yer; from mathutils import Vector; o.rotation_euler = (Vector((0, 0, .9)) - Vector(yer)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)


def kur(cam, W, H, SMP):
    c = bpy.data.cameras.new('k'); co = bpy.data.objects.new('k', c); sc.collection.objects.link(co); sc.camera = co; c.lens = 85; c.sensor_width = 36; D = cam[1] * 85 / 36; yk = cam[2] if len(cam) > 2 else .06; co.location = (0, -D * np.cos(yk), cam[0] + D * np.sin(yk)); co.rotation_euler = (np.pi / 2 - yk, 0, 0)
    g = max(cam[1] / 2.2, 1); g2 = g * g
    isik(230 * g2, (-2.4 * g, -3.6 * g, 3.4 * g), 2.2 * g, (1, .96, .90)); isik(70 * g2, (3.2 * g, -2.6 * g, 1.6 * g), 2.6 * g, (.86, .93, 1)); isik(230 * g2, (1.8 * g, 3.0 * g, 3.2 * g), 1.6 * g, (1, .95, .88)); isik(120 * g2, (-2.8 * g, 2.6 * g, 2.0 * g), 1.6 * g, (.85, .93, 1))
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.70, .80, .90, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .42
    z = bpy.data.meshes.new('z'); q = 30; pr = [(-q, 2.6)] ; v = [(-q, -q, 0), (q, -q, 0), (q, 2.0, 0), (-q, 2.0, 0)]
    for t in np.linspace(0, np.pi / 2, 14)[1:]: v += [(q, 2.0 + 1.6 * np.sin(t), 1.6 - 1.6 * np.cos(t)), (-q, 2.0 + 1.6 * np.sin(t), 1.6 - 1.6 * np.cos(t))]
    v += [(q, 3.6, q), (-q, 3.6, q)]; f = [(0, 1, 2, 3)] + [(i + 1, i, i + 2, i + 3) if i > 3 else (3, 2, 4, 5) for i in range(2, len(v) - 3, 2)]; z.from_pydata(v, [], f); z.shade_smooth(); zm = bpy.data.materials.new('z'); zm.use_nodes = True; zm.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (.60, .74, .80, 1); zm.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9; z.materials.append(zm); zo = bpy.data.objects.new('z', z); sc.collection.objects.link(zo)
    bpy.ops.preferences.addon_enable(module='cycles'); p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(x, 'use', x.type == 'METAL') for x in p.devices]
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.samples = SMP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.cycles_curves.shape = 'RIBBONS'; sc.cycles_curves.subdivisions = 2; sc.cycles.use_adaptive_sampling = True; sc.cycles.adaptive_threshold = .03; sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -.32; sc.render.resolution_x, sc.render.resolution_y = W, H
    return co
