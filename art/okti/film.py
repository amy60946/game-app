"""İki modeli yan yana, bugünkü kliplerle oynatan kısa film (mp4).
python film.py <çıktı.mp4 | kare.png> <en> <boy> <kısa model yolu> <uzun model yolu> [yalnız şu saniye]"""
import sys, os, math, bpy
from mathutils import Quaternion, Vector
from hareket import uygula, zemin
KOK = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..')); out, W, H, *M = sys.argv[1:6]; tek = float(sys.argv[6]) if len(sys.argv) > 6 else None
FPS = 24; GEC = 7       # geçiş karesi
# (klip kısa, klip uzun, saniye, bakış açısı)
PLAN = [('wave', 'wave', 2.6, 0), ('idle', 'idle', 1.6, 32), ('walk', 'walk', 2.2, 62), ('run', 'run', 1.6, 62), ('walk', 'walk', 2.0, 158), ('jump', 'dance', 2.6, 0), ('sleep', 'sleep', 1.8, -20)]
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.fps = FPS; K = []


def malzeme(ad, m):
    mt = bpy.data.materials.new(ad); mt.use_nodes = True; nt = mt.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(m + '_basecolor.jpg'); nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .46
    n = nt.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(m + '_normal.png'); n.image.colorspace_settings.name = 'Non-Color'; q = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0], q.inputs[1]); nt.links.new(q.outputs[0], b.inputs['Normal']); return mt


for i, m in enumerate(M):
    ad = os.path.basename(m); evre = ad.rsplit('_', 1)[1]; old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=m + '.fbx'); new = [o for o in bpy.data.objects if o not in old]; arm = next(o for o in new if o.type == 'ARMATURE'); mt = malzeme(ad, m)
    for o in new:
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(mt)
    A = {}
    for c in {p[i] for p in PLAN}:
        o2 = set(bpy.data.objects); a2 = set(bpy.data.actions); bpy.ops.import_scene.fbx(filepath=f'{KOK}/Assets/_Pofi/Resources/Pets/{ad}/{ad}@{c}.fbx'); ac = next(x for x in bpy.data.actions if x not in a2); [bpy.data.objects.remove(o) for o in list(bpy.data.objects) if o not in o2]
        fc = [(f.data_path.split('"]')[0][12:], f.data_path.split('"].')[1], f.array_index, f) for f in ac.fcurves if f.data_path.startswith('pose.bones["')]; A[c] = (ac.frame_range[:], fc)
    arm.animation_data_clear(); e = bpy.data.objects.new('e', None); sc.collection.objects.link(e); mw = arm.matrix_world.copy(); K.append(dict(arm=arm, e=e, A=A, evre=evre, x=(-.82, .82)[i], mw=mw, dip=min((mw @ arm.data.bones['mixamorig:' + q + 'ToeBase'].head_local).z for q in ('Left', 'Right')))); arm.parent = e; e.location.x = K[-1]['x']


def poz(k, c, sn):
    """Klibin sn anındaki pozu, üstüne ek hareket: {kemik: (yer, dönüş)}."""
    (f0, f1), fc = k['A'][c]; P = k['arm'].pose.bones; L = f1 - f0; f = f0 + (sn * FPS) % max(L, 1)
    for b in P: b.rotation_mode = 'QUATERNION'; b.location = (0, 0, 0); b.rotation_quaternion = (1, 0, 0, 0); b.scale = (1, 1, 1)
    for bn, pr, ix, cu in fc:
        if bn in P and pr != 'scale': getattr(P[bn], pr)[ix] = cu.evaluate(f)
    e = k['e']; r = e.rotation_euler.copy(); x = e.location.copy(); e.rotation_euler = (0, 0, 0); e.location = (0, 0, 0); mw = k['arm'].matrix_world; k['arm'].parent = None; k['arm'].matrix_world = k['mw']; uygula(k['arm'], k['evre'], c, sn * FPS / max(L, 1)); k['arm'].parent = e; e.rotation_euler = r; e.location = x
    return {b.name: (b.location.copy(), b.rotation_quaternion.copy()) for b in P}


BAS = []; n = 1
for p in PLAN: BAS.append(n); n += int(p[2] * FPS)
SON = n - 1


def kare(s, *_):
    f = s.frame_current; j = max(i for i, b in enumerate(BAS) if b <= f)
    for i, k in enumerate(K):
        A_ = poz(k, PLAN[j][i], (f - BAS[j]) / FPS); w = min(1, (f - BAS[j] + 1) / GEC); w = w * w * (3 - 2 * w); ac = PLAN[j][3]
        if j and w < 1:
            B_ = poz(k, PLAN[j - 1][i], (f - BAS[j - 1]) / FPS); ac = PLAN[j - 1][3] * (1 - w) + ac * w; A_ = {b: (B_[b][0].lerp(q[0], w), B_[b][1].slerp(q[1], w)) for b, q in A_.items()}
        for b in k['arm'].pose.bones: b.location, b.rotation_quaternion = A_[b.name]
        k['e'].rotation_euler = (0, 0, math.radians(ac)); k['e'].location.z = 0; bpy.context.view_layer.update(); k['e'].location.z = zemin(k['arm'], k['dip'])


# kum rengi zemin + yumuşak ufuk
bpy.ops.mesh.primitive_plane_add(size=60); z = bpy.context.object; mz = bpy.data.materials.new('kum'); mz.use_nodes = True; b = mz.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.78, .56, .32, 1); b.inputs['Roughness'].default_value = .95; z.data.materials.append(mz); z.location.y = -23
bpy.ops.mesh.primitive_plane_add(size=120, location=(0, 7, 0), rotation=(math.pi / 2, 0, 0)); z = bpy.context.object; mz = bpy.data.materials.new('gok'); mz.use_nodes = True; nt = mz.node_tree; e = nt.nodes.new('ShaderNodeEmission'); r_ = nt.nodes.new('ShaderNodeValToRGB'); g = nt.nodes.new('ShaderNodeNewGeometry'); x = nt.nodes.new('ShaderNodeSeparateXYZ'); d = nt.nodes.new('ShaderNodeMath'); d.operation = 'DIVIDE'; d.inputs[1].default_value = 4.0      # sıcak akşam göğü: mavi Okti önünde net ayrılır
r_.color_ramp.elements[0].color = (.98, .74, .48, 1); r_.color_ramp.elements[1].color = (.90, .58, .55, 1); nt.links.new(g.outputs['Position'], x.inputs[0]); nt.links.new(x.outputs['Z'], d.inputs[0]); nt.links.new(d.outputs[0], r_.inputs[0]); nt.links.new(r_.outputs[0], e.inputs[0]); nt.links.new(e.outputs[0], nt.nodes['Material Output'].inputs[0]); z.data.materials.append(mz)
def isik(e, rot, c, a=.12):
    l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = a; l.color = c; o = bpy.data.objects.new('l', l); o.rotation_euler = rot; sc.collection.objects.link(o)
isik(2.5, (.72, .12, .55), (1, .95, .86)); isik(.7, (1.1, 0, -1.1), (.75, .88, 1), .5)
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.50, .78, .95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .75
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 58; cam.location = (0, -6.6, 1.55); cam.rotation_euler = (math.radians(84.5), 0, 0)
sc.render.resolution_x, sc.render.resolution_y = int(W), int(H); sc.view_settings.view_transform = 'Standard'
if os.environ.get('MOTOR') == 'CYCLES':
    bpy.ops.preferences.addon_enable(module='cycles'); p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(x, 'use', x.type == 'METAL') for x in p.devices]; sc.render.engine = 'CYCLES'; sc.cycles.device = 'GPU'; sc.cycles.samples = 12; sc.cycles.use_denoising = True
else: sc.render.engine = 'BLENDER_EEVEE_NEXT'; sc.eevee.taa_render_samples = 16
bpy.app.handlers.frame_change_pre.append(kare); sc.frame_start, sc.frame_end = 1, SON; sc.render.filepath = out
if tek is not None: sc.frame_set(1 + int(tek * FPS)); kare(sc); bpy.ops.render.render(write_still=True)
else:
    r = sc.render; r.image_settings.file_format = 'FFMPEG'; r.ffmpeg.format = 'MPEG4'; r.ffmpeg.codec = 'H264'; r.ffmpeg.constant_rate_factor = 'HIGH'; r.ffmpeg.gopsize = 12; bpy.ops.render.render(animation=True)
