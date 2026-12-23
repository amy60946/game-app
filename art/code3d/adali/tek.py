"""Saydam zeminde tek tek çizer; çerçeve modelin bütün köşelerinden hesaplanır (kesilme olmaz).
python tek.py <iş.json>: [{"model": blend, "out": png, "px": 512, "yaw": -20, "from": 0..1 (boyun altından kesilen pay), "shape": {ad: 0..1}, "pose": {kemik: [rx,ry,rz,px,py,pz,s]}}]"""
import sys, json, math, bpy, numpy as np
from ciz import studio, pose

J = json.load(open(sys.argv[1])); cur = None
for j in J:
    if j['model'] != cur:
        cur = j['model']; bpy.ops.wm.open_mainfile(filepath=cur); sc = bpy.context.scene; studio(sc, samples=j.get('samples', 24)); sc.world.node_tree.nodes['Background'].inputs[1].default_value = .75; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.62, .70, .78, 1)
        ar = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); me = next(o for o in bpy.data.objects if o.type == 'MESH'); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'; sc.render.film_transparent = True; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    for b in ar.pose.bones: b.matrix_basis.identity()
    for k in (me.data.shape_keys.key_blocks if me.data.shape_keys else []): k.value = j.get('shape', {}).get(k.name, 0)
    for b, a in j.get('pose', {}).items(): pose(ar, b, *a)
    ar.rotation_euler.z = math.radians(j.get('yaw', -18)); bpy.context.view_layer.update(); ev = me.evaluated_get(bpy.context.evaluated_depsgraph_get()); v = np.zeros(len(ev.data.vertices) * 3); ev.data.vertices.foreach_get('co', v); v = v.reshape(-1, 3); M = np.array(ev.matrix_world); v = v @ M[:3, :3].T + M[:3, 3]
    z0 = v[:, 2].min(); z1 = v[:, 2].max(); cut = z0 + (z1 - z0) * j.get('from', 0); w = v[v[:, 2] >= cut]; asp = j.get('asp', 1.); X = (w[:, 0].min() + w[:, 0].max()) / 2; W = np.ptp(w[:, 0]) * 1.06; H = (z1 - cut) * (1.04 if j.get('from') else 1.06); sz = j.get('scale') or max(H, W / asp)
    z = j['z'] if 'z' in j else (cut + sz / 2 if j.get('from') else (z0 + z1) / 2 if not j.get('scale') else z0 + sz * .47)
    cam.data.ortho_scale = sz * max(asp, 1); cam.location = (X, -30, z); cam.rotation_euler = (math.pi / 2, 0, 0); sc.render.resolution_y = j.get('px', 512); sc.render.resolution_x = int(j.get('px', 512) * asp); sc.render.filepath = j['out']; bpy.ops.render.render(write_still=True)
