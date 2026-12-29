# masa_ag.py -- <fbx> <çıktı.ag> …: modeli Unity'nin yerel uzayında, köşe rengi ve iki uv'siyle yazar (tools/preview/masa.cjs okur). 17 float: konum 3, normal 3, teğet 4, uv 2, uv2 2, renk 3
import bpy, sys, numpy as np, struct
A = sys.argv[sys.argv.index('--') + 1:]
for fbx, yol in zip(A[::2], A[1::2]):
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=fbx, use_custom_normals=True); o = [o for o in bpy.data.objects if o.type == 'MESH'][0]; me = o.data; me.transform(o.matrix_world); me.calc_loop_triangles(); n = len(me.loops)
    def g(c, a, k): z = np.empty(len(c) * k, 'f4'); c.foreach_get(a, z); return z.reshape(-1, k)
    vi = np.empty(n, 'i4'); me.loops.foreach_get('vertex_index', vi); co = g(me.vertices, 'co', 3)[vi]; no = g(me.corner_normals, 'vector', 3)
    try: me.calc_tangents(uvmap=me.uv_layers[0].name); ta = g(me.loops, 'tangent', 3); bs = g(me.loops, 'bitangent_sign', 1)[:, 0]
    except RuntimeError: ta = np.tile([1, 0, 0], (n, 1)).astype('f4'); bs = np.ones(n, 'f4')
    u = [g(l.data, 'uv', 2) for l in me.uv_layers[:2]]; u += [u[0] * 0] * (2 - len(u)); r = np.ones((n, 3), 'f4')
    if len(me.color_attributes): a = me.color_attributes[0]; c = g(a.data, 'color', 4)[:, :3]; r = c if a.domain == 'CORNER' else c[vi]
    f = lambda a: np.c_[-a[:, 0], a[:, 2], -a[:, 1]]; V = np.c_[f(co), f(no), f(ta), -bs, u[0], u[1], r].astype('<f4'); T = np.empty(len(me.loop_triangles) * 3, 'i4'); me.loop_triangles.foreach_get('loops', T); T = T.reshape(-1, 3)[:, ::-1]; V, ix = np.unique(V, axis=0, return_inverse=True); T = ix.reshape(-1)[T].astype('<i4')
    open(yol, 'wb').write(struct.pack('<ii', len(V), T.size) + V.tobytes() + T.tobytes()); print('>>', yol.split('/')[-1], len(V), len(T), 'renk', r.min(0).round(2), r.max(0).round(2))
