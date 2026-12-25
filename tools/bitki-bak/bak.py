"""Bitki kalıplarını (kalip.json) oyunun ışığına yakın bir günde, çimen zeminde çizer: $PY -I bak.py <kalip.json> <çıktı.png> [uzak] [tür,tür…]"""
import json, math, os, sys
import bpy
import numpy as np
K, CIKTI = sys.argv[1:3]; UZAK = 'uzak' in sys.argv; SEC = next((a.split(',') for a in sys.argv[3:] if a != 'uzak'), None)
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/_Pofi/Resources'); D = [d for d in json.load(open(K)) if d['uzak'] == UZAK and (SEC is None or d['ad'] in SEC) and not d['ad'].startswith('Snow')]
bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences
try: pr.compute_device_type = 'METAL'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; s.cycles.device = 'GPU'
except Exception: pass
s.cycles.samples = 48; s.cycles.use_denoising = False; s.cycles.transparent_max_bounces = 32; s.view_settings.view_transform = 'AgX'
im = bpy.data.images.load(os.path.join(KOK, 'Env/leaf_flora.png')); zem = bpy.data.images.load(os.path.join(KOK, 'Nature/grass.png'))
m = bpy.data.materials.new('b'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = t.nodes.new; L = t.links.new
uv = N('ShaderNodeUVMap'); uv.uv_map = 'u'; tx = N('ShaderNodeTexImage'); tx.image = im; vc = N('ShaderNodeVertexColor'); vc.layer_name = 'c'; mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; L(uv.outputs[0], tx.inputs[0]); L(tx.outputs[0], mx.inputs[6]); L(vc.outputs[0], mx.inputs[7])
ao = N('ShaderNodeMix'); ao.data_type = 'RGBA'; ao.blend_type = 'MULTIPLY'; ao.inputs[0].default_value = 1; L(mx.outputs[2], ao.inputs[6]); gn = N('ShaderNodeGamma'); L(vc.outputs[1], gn.inputs[0]); L(gn.outputs[0], ao.inputs[7])
df = N('ShaderNodeBsdfDiffuse'); tr = N('ShaderNodeBsdfTranslucent'); a1 = N('ShaderNodeMixShader'); a1.inputs[0].default_value = .35; L(ao.outputs[2], df.inputs[0]); L(ao.outputs[2], tr.inputs[0]); L(df.outputs[0], a1.inputs[1]); L(tr.outputs[0], a1.inputs[2])
sy = N('ShaderNodeBsdfTransparent'); a2 = N('ShaderNodeMixShader'); es = N('ShaderNodeMath'); es.operation = 'GREATER_THAN'; es.inputs[1].default_value = .4; L(tx.outputs[1], es.inputs[0]); L(es.outputs[0], a2.inputs[0]); L(sy.outputs[0], a2.inputs[1]); L(a1.outputs[0], a2.inputs[2]); o = N('ShaderNodeOutputMaterial'); L(a2.outputs[0], o.inputs[0])
sut = 6; ara = 1.35
for i, d in enumerate(D):
    v = np.array(d['v']).reshape(-1, 3); u = np.array(d['u']).reshape(-1, 4); c = np.array(d['c']).reshape(-1, 4); f = np.array(d['t']).reshape(-1, 3); me = bpy.data.meshes.new(d['ad']); x0, y0 = (i % sut) * ara, -(i // sut) * ara * 1.1
    me.from_pydata([(a[0] + x0, a[2] + y0, a[1]) for a in v], [], [tuple(int(q) for q in g) for g in f]); me.uv_layers.new(name='u'); me.color_attributes.new('c', 'FLOAT_COLOR', 'CORNER'); vi = np.empty(len(me.loops), 'i4'); me.loops.foreach_get('vertex_index', vi)
    r_ = u[:, 2:3] > .5; uvs = np.where(r_, np.c_[u[:, 2] - 1, u[:, 3]], np.array([[.3045, .98]])); me.uv_layers['u'].data.foreach_set('uv', uvs[vi].astype('f4').ravel()); me.color_attributes['c'].data.foreach_set('color', c[vi].astype('f4').ravel())
    ob = bpy.data.objects.new(d['ad'], me); me.materials.append(m); s.collection.objects.link(ob)
g = bpy.data.materials.new('z'); g.use_nodes = True; tg = g.node_tree; ti = tg.nodes.new('ShaderNodeTexImage'); ti.image = zem; tc = tg.nodes.new('ShaderNodeTexCoord'); mp = tg.nodes.new('ShaderNodeMapping'); mp.inputs[3].default_value = (1 / 1.5,) * 3; tg.links.new(tc.outputs[3], mp.inputs[0]); tg.links.new(mp.outputs[0], ti.inputs[0]); tg.links.new(ti.outputs[0], tg.nodes['Principled BSDF'].inputs[0]); tg.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1
bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(g)
su = bpy.data.lights.new('s', 'SUN'); su.energy = 4.2; su.angle = .01; su.color = (1, .95, .86); so = bpy.data.objects.new('s', su); so.rotation_euler = (.75, .15, .6); s.collection.objects.link(so); w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.55, .74, 1, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9
sat = (len(D) + sut - 1) // sut; cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); s.collection.objects.link(co); s.camera = co; cx = (min(len(D), sut) - 1) * ara / 2; e = math.radians(20); r = 7.5; cam.type = 'PERSP'; cam.lens = 34
cy = -(sat - 1) * ara * 1.1 * .62; co.location = (cx, cy - r * math.cos(e), .35 + r * math.sin(e)); co.rotation_euler = (math.pi / 2 - e, 0, 0)
s.render.resolution_x, s.render.resolution_y = 1800, 330 * sat + 260; s.render.filepath = os.path.abspath(CIKTI); bpy.ops.render.render(write_still=True); print('BAK', len(D))
