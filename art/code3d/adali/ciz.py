"""Oyun modelini çizer.  python ciz.py <çıktı.jpg> <kare boyu px> <model.blend> [açı,ölçek,z,biçim=1;kemik:rx,ry,rz ...] ..."""
import sys, math, bpy, numpy as np
from mathutils import Euler, Matrix, Vector


def studio(sc, gpu=True, samples=14, bg=(.40, .56, .66)):
    for e, r, c in ((2.7, (.80, .10, .60), (1, .96, .88)), (.9, (1.1, 0, -1.1), (.80, .90, 1)), (1.3, (-1.0, 0, .5), (.85, .95, 1))):
        l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = .25; l.color = c; o = bpy.data.objects.new('l', l); o.rotation_euler = r; sc.collection.objects.link(o)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (*bg, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .62
    sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.cycles.max_bounces = 4
    if gpu: bpy.ops.preferences.addon_enable(module='cycles'); p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices(); [setattr(x, 'use', x.type == 'METAL') for x in p.devices]; sc.cycles.device = 'GPU'


M = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))      # Blender → Unity (karakter: x sağ, y yukarı, z ileri)


def pose(ar, name, rx=0, ry=0, rz=0, px=0, py=0, pz=0, s=1, sy=None):
    """Unity açıları (derece, Unity sırası z, x, y) model ekseninde; kemik dinlenme eksenine çevrilir."""
    b = ar.pose.bones.get(name)
    if b is None: return
    U = Euler((0, 0, 0)).to_matrix() if not (rx or ry or rz) else unity(rx, ry, rz); B = M.inverted() @ U @ M; r0 = b.bone.matrix_local.to_3x3(); L = r0.inverted() @ B @ r0; t = r0.inverted() @ (M.inverted() @ Vector((px, py, pz)))
    k = Matrix.Diagonal(Vector((s, sy if sy is not None else s, s, 1))); b.matrix_basis = Matrix.Translation(t) @ L.to_4x4() @ k


def unity(rx, ry, rz):
    x, y, z = map(math.radians, (rx, ry, rz)); cx, sx, cy, sy, cz, sz = math.cos(x), math.sin(x), math.cos(y), math.sin(y), math.cos(z), math.sin(z)
    X = Matrix(((1, 0, 0), (0, cx, -sx), (0, sx, cx))); Y = Matrix(((cy, 0, sy), (0, 1, 0), (-sy, 0, cy))); Z = Matrix(((cz, -sz, 0), (sz, cz, 0), (0, 0, 1))); return Y @ X @ Z


if __name__ == '__main__':
    out, px = sys.argv[1], int(sys.argv[2]); shots = []
    cur = None
    for a in sys.argv[3:]:
        if a.endswith('.blend'): cur = a
        else: shots.append((cur, a))
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; n = len(shots); cols = min(n, 4); rows = math.ceil(n / cols)
    for i, (path, a) in enumerate(shots):
        with bpy.data.libraries.load(path) as (src, dst): dst.objects = list(src.objects)
        ar = next(o for o in dst.objects if o and o.type == 'ARMATURE'); me = next(o for o in dst.objects if o and o.type == 'MESH'); [sc.collection.objects.link(o) for o in (ar, me)]
        head, *rest = a.split(';'); ang, sc_, z, *_ = (head.split(',') + ['0'] * 3); k = 1 / float(sc_)
        ar.rotation_euler.z = math.radians(float(ang)); ar.scale = (k,) * 3; ar.location = ((i % cols) + .5, 0, (rows - 1 - i // cols) + .5 - float(z) * k)
        for r in rest:
            if '=' in r: q, w = r.split('='); me.data.shape_keys.key_blocks[q].value = float(w)
            elif ':' in r: q, w = r.split(':'); pose(ar, q, *map(float, w.split(',')))
    studio(sc); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(cols, rows); cam.location = (cols / 2, -30, rows / 2); cam.rotation_euler = (math.pi / 2, 0, 0)
    sc.render.resolution_x = cols * px; sc.render.resolution_y = rows * px; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 90; sc.render.filepath = out; bpy.ops.render.render(write_still=True)
