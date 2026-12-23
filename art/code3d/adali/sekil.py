"""Portre çerçevesi için gerçek ölçü: karakterin bütün ruh hâli, konuşma, dokunma ve bekleme karelerinde kapladığı yer, boy dilimlerine göre.
python sekil.py <model klasörü> <kare klasörü> <çıktı.json> ad ...   → Resources/Data/res_sekil.json (boy = 1)"""
import sys, os, json, bpy, numpy as np; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ciz import pose
mdl, kare, out, *adlar = sys.argv[1:]; D = json.load(open(out)) if os.path.exists(out) else {}
for ad in adlar:
    bpy.ops.wm.open_mainfile(filepath=f'{mdl}/res_{ad}/res_{ad}.blend'); ar = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); me = next(o for o in bpy.data.objects if o.type == 'MESH'); K = json.load(open(f'{kare}/yuz_{ad}.json'))
    top = ar.data.bones['top'].head_local.z; G = [g.name for g in me.vertex_groups]; V = np.empty(len(me.data.vertices) * 3); L = [None] * 10
    for f in K[::9]:
        for b in ar.pose.bones: b.matrix_basis.identity()
        for n, v in f['b'].items(): pose(ar, n, *v)
        bpy.context.view_layer.update(); e = me.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = e.to_mesh(); m.vertices.foreach_get('co', V); P = V.reshape(-1, 3).copy() / top; e.to_mesh_clear(); P = P[np.isfinite(P).all(1)]
        k = np.clip((P[:, 2] * 10).astype(int), 0, 9)
        for i in range(10):
            q = P[k == i]
            if len(q): lo, hi = q.min(0), q.max(0); L[i] = (lo, hi) if L[i] is None else (np.minimum(L[i][0], lo), np.maximum(L[i][1], hi))
    # Unity ekseni: x = −x, y = z, z = −y
    D[ad] = [[round(float(t), 4) for t in (-(a[0] + b[0]) / 2, (a[2] + b[2]) / 2, -(a[1] + b[1]) / 2, (b[0] - a[0]) / 2, (b[2] - a[2]) / 2, (b[1] - a[1]) / 2)] for a, b in (x for x in L if x)]
    print(ad, 'genişlik', round(max(b[0] + b[3] for b in D[ad]) - min(b[0] - b[3] for b in D[ad]), 2), 'üst', round(max(b[1] + b[4] for b in D[ad]), 2))
json.dump(D, open(out, 'w'), separators=(',', ':'))
