"""Oyun dosyalarını (FBX) geri açıp bakar: python oyun_bak.py <Pets kökü> <ad> <çıktı.png> klip:sn[:dönüş] ...   (klip 'dur' = dinlenme; 'yuz:<biçim>' = yüz biçimi)"""
import sys, os, json, math, bpy, numpy as np; from mathutils import Matrix
kok, ad, out = sys.argv[1:4]; IS = sys.argv[4:]; W, H = 420, 520; kare = []
def ac(a): f = f'{kok}/{ad}/{a}.fbx'; n = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f); return [o for o in bpy.data.objects if o not in n]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = 30
o = ac(ad); arm = next(q for q in o if q.type == 'ARMATURE'); me = next(q for q in o if q.type == 'MESH'); print(ad, 'üçgen', len(me.data.polygons), 'boy', [round(x, 3) for x in me.dimensions], 'kemik', len(arm.data.bones), 'biçim', len(me.data.shape_keys.key_blocks) - 1, 'ölçek', tuple(arm.scale))
m = bpy.data.materials.new('m'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .6; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(f'{kok}/{ad}/{ad}_basecolor.jpg')); m.node_tree.links.new(t.outputs[0], b.inputs[0]); me.data.materials.clear(); me.data.materials.append(m)
np_ = f'{kok}/{ad}/{ad}_normal.png'
if os.path.exists(np_): t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(np_)); t.image.colorspace_settings.name = 'Non-Color'; n = m.node_tree.nodes.new('ShaderNodeNormalMap'); m.node_tree.links.new(t.outputs[0], n.inputs[1]); m.node_tree.links.new(n.outputs[0], b.inputs['Normal'])
sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); sc.cycles.samples = 24; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.62, .74, .86, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); l.data.energy = 2.6; l.data.angle = .2; l.rotation_euler = (.75, .15, -.5); sc.collection.objects.link(l)
bpy.ops.mesh.primitive_plane_add(size=20); c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); c.data.type = 'ORTHO'; sc.collection.objects.link(c); sc.camera = c; c.rotation_euler = (math.radians(84), 0, 0); sc.render.resolution_x, sc.render.resolution_y = W, H
Yz = json.load(open(f'{kok}/{ad}/{ad}_yuz.json')) if os.path.exists(f'{kok}/{ad}/{ad}_yuz.json') else None; KB = me.data.shape_keys.key_blocks; act = {}; R0 = arm.matrix_world.copy()
for i, q in enumerate(IS):
    a = q.split(':'); don = 0; sif = lambda: [setattr(k, 'value', 0) for k in KB[1:]]; sif()
    if arm.animation_data: arm.animation_data.action = None
    for pb in arm.pose.bones: pb.matrix_basis = Matrix()
    gen, zz = 2.15, 1.0
    if a[0] == 'yuz': KB[a[1]].value = 1 if a[1] in KB else 0; gen, zz = 1.0, float(a[2]) if len(a) > 2 else 1.25
    elif a[0] == 'dur': don = float(a[1]) if len(a) > 1 else 0
    else:
        if a[0] not in act: n = ac(f'{ad}@{a[0]}'); k = next(z for z in n if z.type == 'ARMATURE'); act[a[0]] = k.animation_data.action; [bpy.data.objects.remove(z) for z in n]
        arm.animation_data_create(); arm.animation_data.action = act[a[0]]; f0 = act[a[0]].frame_range[0]; sc.frame_set(int(round(f0 + float(a[1]) * 30))); don = float(a[2]) if len(a) > 2 else 0
        if Yz: v = Yz['klip'][a[0]]; v = v[min(len(v) - 1, int(float(a[1]) * Yz['fps']))]; [setattr(KB[n_], 'value', x / 100) for n_, x in zip(Yz['bicim'], v)]
    d = math.radians(don); c.data.ortho_scale = gen * H / W if False else gen; c.location = (math.sin(d) * 6, -math.cos(d) * 6, zz + 6 * math.tan(math.radians(6))); c.rotation_euler = (math.radians(84), 0, d); sc.render.filepath = f'{out}.{i}.png'; bpy.ops.render.render(write_still=True); kare.append(f'{out}.{i}.png')
from PIL import Image
n = min(6, len(kare)); T = Image.new('RGB', (W * n, H * -(-len(kare) // n)))
for i, k in enumerate(kare): T.paste(Image.open(k).convert('RGB'), (W * (i % n), H * (i // n))); os.remove(k)
T.save(out)
