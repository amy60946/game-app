"""Oyun ağını (FBX + dokular) bugünkü kliplerle çizer.  python oynat.py <çıktı.png> <en> <boy> <cz,ölçek> <model klasörü>/<ad>=<klip>:<kare 0-1>:<açı>[:üst eğim] ..."""
import sys, os, math, bpy
from mathutils import Euler
from hareket import uygula
KOK = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..')); out, W, HH, view = sys.argv[1:5]; cz, S, *cx = map(float, view.split(',')); shots = sys.argv[5:]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; acts = {}; step = S / len(shots); mats = {}; ana = {}
for i, a in enumerate(shots):
    m, k = a.rsplit('=', 1); k = k.split(':'); clip, fr, ang = k[0], float(k[1]), float(k[2]); ad = os.path.basename(m); old = set(bpy.data.objects)
    if m not in ana: bpy.ops.import_scene.fbx(filepath=f'{m}.fbx'); ana[m] = [o for o in bpy.data.objects if o not in old]; [setattr(o, 'hide_render', True) for o in ana[m]]
    es = {o: o.copy() for o in ana[m]}; new = list(es.values()); arm = next(o for o in new if o.type == 'ARMATURE')       # model bir kez okunur, her çekim onun kopyası
    for o in new:
        sc.collection.objects.link(o); o.hide_render = False; o.parent = es.get(o.parent, o.parent); o.animation_data_clear()
        for q in o.modifiers:
            if q.type == 'ARMATURE': q.object = arm
    if ad not in mats:
        mt = bpy.data.materials.new(ad); mt.use_nodes = True; nt = mt.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{m}_basecolor.jpg'); nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .42
        if os.path.exists(f'{m}_normal.png'): n = nt.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(f'{m}_normal.png'); n.image.colorspace_settings.name = 'Non-Color'; q = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0], q.inputs[1]); nt.links.new(q.outputs[0], b.inputs['Normal'])
        mats[ad] = mt
    for o in new:
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(mats[ad])
    if clip != 'rest':
        key = (ad, clip)
        if key not in acts:
            o2 = set(bpy.data.objects); a2 = set(bpy.data.actions); bpy.ops.import_scene.fbx(filepath=f'{KOK}/Assets/_Pofi/Resources/Pets/{ad}/{ad}@{clip}.fbx'); acts[key] = [x for x in bpy.data.actions if x not in a2][0]; [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o not in o2]
        ac = acts[key]; arm.animation_data_create().action = ac; f0, f1 = ac.frame_range; f = f0 + (f1 - f0) * fr; dg = 0
        for fc in ac.fcurves:                                  # kareyi elle uygula: her çekim kendi karesinde
            if fc.data_path.startswith('pose.bones["'):
                b_, pr = fc.data_path.split('"]'); pb = arm.pose.bones.get(b_[12:])
                if pb: pb.rotation_mode = 'QUATERNION' if 'quat' in pr else pb.rotation_mode; v = getattr(pb, pr[1:]); v[fc.array_index] = fc.evaluate(f)
        arm.animation_data.action = None; uygula(arm, ad.rsplit('_', 1)[1], clip, fr)
    e = bpy.data.objects.new('e', None); sc.collection.objects.link(e); arm.parent = e; e.location.x = (i + .5) * step; e.rotation_euler = Euler((math.radians(float(k[3])) if len(k) > 3 else 0, 0, math.radians(ang)))
def light(e, rot, c=(1, 1, 1)):
    l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = .25; l.color = c; o = bpy.data.objects.new('l', l); o.rotation_euler = rot; sc.collection.objects.link(o)
light(2.6, (.75, .15, .55), (1, .97, .9)); light(.9, (1.1, 0, -1.1), (.8, .9, 1)); light(1.2, (-1.0, 0, .4), (.85, .95, 1))
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.72, .84, .95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .55
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = S; cam.location = (S / 2 + (cx[0] if cx else 0), -20, cz); cam.rotation_euler = (math.pi / 2, 0, 0)
bpy.ops.preferences.addon_enable(module='cycles'); p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(x, 'use', x.type == 'METAL') for x in p.devices]
sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x = int(W); sc.render.resolution_y = int(HH); sc.render.filepath = out; bpy.ops.render.render(write_still=True)
