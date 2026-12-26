# Üretilen modeli pozlayıp resmini çeker (yalnız bakmak için).  bl.sh art/hayvan/bak.py <Fauna klasörü> <çıktı.png> <ad> <en> <boy> <kamera x,y,z> <bakış x,y,z> <görüş> "kemik:x,y,z,ölçek;…" ["ikinci poz"…]
import bpy, sys, math
from mathutils import Matrix, Vector, Euler
K, C, AD, W, H, KAM, BAK, FOV = sys.argv[sys.argv.index('--') + 1:][:8]; POZ = sys.argv[sys.argv.index('--') + 9:] or ['']
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
def yukle():
    e = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{K}/{AD}/{AD}.fbx'); return [o for o in bpy.data.objects if o not in e]
m = bpy.data.materials.new('m'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']
r = N.new('ShaderNodeTexImage'); r.image = bpy.data.images.load(f'{K}/{AD}/{AD}_renk.png'); r.image.alpha_mode = 'CHANNEL_PACKED'; y = N.new('ShaderNodeTexImage'); y.image = bpy.data.images.load(f'{K}/{AD}/{AD}_yuzey.png'); y.image.colorspace_settings.name = 'Non-Color'; y.image.alpha_mode = 'CHANNEL_PACKED'
s = N.new('ShaderNodeSeparateColor'); c = N.new('ShaderNodeCombineColor'); nm = N.new('ShaderNodeNormalMap'); c.inputs[2].default_value = 1; t = N.new('ShaderNodeMath'); t.operation = 'GREATER_THAN'; t.inputs[1].default_value = .4
L.new(r.outputs[0], b.inputs['Base Color']); L.new(r.outputs[1], t.inputs[0]); L.new(t.outputs[0], b.inputs['Alpha']); L.new(y.outputs[0], s.inputs[0]); L.new(s.outputs[0], c.inputs[0]); L.new(s.outputs[1], c.inputs[1]); L.new(c.outputs[0], nm.inputs['Color']); L.new(nm.outputs[0], b.inputs['Normal']); L.new(s.outputs[2], b.inputs['Roughness'])
f3 = lambda q: Vector([float(v) for v in q.split(',')]); n = len(POZ); ara = float(H and 1)
W, H = int(W), int(H); sc.render.resolution_x, sc.render.resolution_y = W * n, H; genis = 2 * math.tan(math.radians(float(FOV)) / 2) * (f3(KAM) - f3(BAK)).length * W / H
sag = (f3(BAK) - f3(KAM)).cross(Vector((0, 0, 1))).normalized()
for i, p in enumerate(POZ):
    ob = yukle(); kok = [o for o in ob if o.parent is None]
    for o in ob:
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(m)
    a = next((o for o in ob if o.type == 'ARMATURE'), None)
    if a and p:
        D = {}
        for q in p.split(';'):
            if q.strip(): ad, v = q.strip().split(':'); v = [float(x) for x in v.split(',')]; D[ad] = v
        for pb in a.pose.bones:      # poz oyundaki gibi: dinlenme duruşunun kök eksenlerinde (x sağ-sol, y ileri-geri, z yukarı), üst kemikle taşınır
            if pb.name in D:
                v = D[pb.name]; R = pb.bone.matrix_local.to_3x3(); q = Euler([math.radians(x) for x in v[:3]], 'XYZ').to_matrix(); pb.matrix_basis = (R.inverted() @ q @ R).to_4x4() @ Matrix.Scale(v[3] if len(v) > 3 else 1, 4)
    for o in kok: o.matrix_world = Matrix.Translation(sag * genis * (i - (n - 1) / 2)) @ o.matrix_world
cam = bpy.data.objects.new('k', bpy.data.cameras.new('k')); sc.collection.objects.link(cam); sc.camera = cam; cam.location = f3(KAM); cam.rotation_euler = (f3(BAK) - f3(KAM)).to_track_quat('-Z', 'Y').to_euler(); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(genis * n, genis * n)
g = bpy.data.objects.new('g', bpy.data.lights.new('g', 'SUN')); g.data.energy = 3.4; g.data.angle = .02; g.rotation_euler = (math.radians(40), math.radians(12), math.radians(35)); sc.collection.objects.link(g)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.45, .62, .85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8
sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 24; sc.view_settings.view_transform = 'Standard'; sc.render.filepath = C; bpy.ops.render.render(write_still=True); print('>> resim', C)
