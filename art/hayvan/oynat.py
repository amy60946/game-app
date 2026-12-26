# tools/hayvan-kare'nin yazdığı kareleri modele uygular, yan yana çizer.  bl.sh art/hayvan/oynat.py <Fauna klasörü> <kare.json> <çıktı.png> <ad> <en> <boy> <kamera> <bakış> <görüş>
import bpy, sys, json, math
from mathutils import Matrix, Vector
K, J, C, AD, W, H, KAM, BAK, FOV = sys.argv[sys.argv.index('--') + 1:][:9]; KARE = json.load(open(J)); W, H = int(W), int(H); f3 = lambda q: Vector([float(v) for v in q.split(',')])
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
m = bpy.data.materials.new('m'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; r = N.new('ShaderNodeTexImage'); r.image = bpy.data.images.load(f'{K}/{AD}/{AD}_renk.png'); r.image.alpha_mode = 'CHANNEL_PACKED'
t = N.new('ShaderNodeMath'); t.operation = 'GREATER_THAN'; t.inputs[1].default_value = .4; L.new(r.outputs[0], b.inputs['Base Color']); L.new(r.outputs[1], t.inputs[0]); L.new(t.outputs[0], b.inputs['Alpha']); b.inputs['Roughness'].default_value = .75
n = len(KARE); sut = min(n, 3); sat = (n + sut - 1) // sut; sag = (f3(BAK) - f3(KAM)).cross(Vector((0, 0, 1))).normalized(); ust = sag.cross(f3(BAK) - f3(KAM)).normalized(); en = 2 * math.tan(math.radians(float(FOV)) / 2) * (f3(KAM) - f3(BAK)).length * W / H; boy = en * H / W
rot = Matrix.Rotation; R_ = math.radians
for i, k in enumerate(KARE):
    e = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{K}/{AD}/{AD}.fbx'); ob = [o for o in bpy.data.objects if o not in e]; a = next(o for o in ob if o.type == 'ARMATURE')
    for o in ob:
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(m)
    for ad, v in k['kemik'].items():      # oyunun eksenleri (x sağ, y yukarı, z ileri) → Blender (x sol, y geri, z yukarı): X aynı işaret, Y ters, Z aynı
        p = a.pose.bones[ad]; q = rot(R_(-v[1]), 3, 'Z') @ rot(R_(v[0]), 3, 'X') @ rot(R_(v[2]), 3, 'Y'); R = p.bone.matrix_local.to_3x3()
        p.matrix_basis = Matrix.Translation(R.inverted() @ Vector((0, -v[3], v[4]))) @ (R.inverted() @ q @ R).to_4x4() @ Matrix.Scale(v[5], 4)
    kay = sag * en * (i % sut - (sut - 1) / 2) - ust * boy * (i // sut - (sat - 1) / 2)
    for o in ob:
        if o.parent is None: o.matrix_world = Matrix.Translation(kay + Vector((0, -k['ileri'], 0)) * (1 if len(sys.argv) and '--yol' in sys.argv else 0)) @ o.matrix_world
cam = bpy.data.objects.new('k', bpy.data.cameras.new('k')); sc.collection.objects.link(cam); sc.camera = cam; cam.location = f3(KAM) + (f3(KAM) - f3(BAK)).normalized() * 6; cam.rotation_euler = (f3(BAK) - f3(KAM)).to_track_quat('-Z', 'Y').to_euler(); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(en * sut, boy * sat); cam.data.clip_end = 100
g = bpy.data.objects.new('g', bpy.data.lights.new('g', 'SUN')); g.data.energy = 3.4; g.rotation_euler = (R_(40), R_(12), R_(35)); g.data.use_shadow = False; sc.collection.objects.link(g)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.45, .62, .85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8
sc.render.resolution_x, sc.render.resolution_y = W * sut, H * sat; sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 12; sc.view_settings.view_transform = 'Standard'; sc.render.filepath = C; bpy.ops.render.render(write_still=True); print('>> resim', C)
