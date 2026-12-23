"""Vücut ölçüleri (oyun modelinden): göz, kafa dilimleri, gövde. Çıktı art/code3d/vucut.json; takı üreticileri ve eşya oturtma kuralları okur.
  python art/arkadas/olcu.py"""
import bpy, json, os, numpy as np
P = 'Assets/_Pofi/Resources/Pets'; O = {}
for n in ['pet_13_yavru', 'pet_13_genc', 'pet_14', 'pet_15', 'pet_16', 'pet_17']:
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{P}/{n}/{n}.fbx')
    a = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); m = next(o for o in bpy.data.objects if o.type == 'MESH')
    sh = lambda b: b.name.split(':')[-1]; M = np.array(m.matrix_world); k = m.data.shape_keys.key_blocks
    al = lambda q: np.array([x.co for x in q.data]) @ M[:3, :3].T + M[:3, 3]
    v = al(k[0]); H = np.ptp(v[:, 2]); z0 = v[:, 2].min(); g = {x.index: sh(x) for x in m.vertex_groups}
    dom = np.array([g[max(x.groups, key=lambda w: w.weight).group] if x.groups else '' for x in m.data.vertices])
    kp = {sh(b): np.array(a.matrix_world @ b.head_local) for b in a.data.bones}
    # göz: bakış biçiminde (bakL) kayan köşeler iris; sol gözün merkezi
    d = np.linalg.norm(al(k['bakL']) - v, axis=1) > 1e-4; L = d & (v[:, 0] > 0); e = v[L]; ec = (e.max(0) + e.min(0)) / 2
    bas = v[dom == 'Head']; r = dict(H=H, taban=z0, goz=[ec[0], e[:, 1].min(), ec[2]], gozr=float(np.ptp(e[:, 2]) / 2))
    r['bas_ust'] = float(bas[np.abs(bas[:, 0]) < .12][:, 2].max()); r['dilim'] = {}
    for f in np.arange(0, 1.01, .1):
        z = ec[2] + (r['bas_ust'] - ec[2]) * f; s = bas[np.abs(bas[:, 2] - z) < .02]
        if len(s) > 3: r['dilim'][f'{f:.1f}'] = [float(z), float(np.percentile(np.abs(s[:, 0]), 97)), float(s[:, 1].min()), float(s[:, 1].max())]
    gv = v[np.isin(dom, ['Spine', 'Spine1'])]; r['govde'] = [float(np.abs(gv[:, 0]).max()), float(gv[:, 1].min()), float(gv[:, 1].max()), float(gv[:, 2].min()), float(gv[:, 2].max())]
    r['kemik'] = {b: kp[b].round(4).tolist() for b in ('Hips', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head', 'LeftArm', 'LeftHand', 'RightHand')}
    O[n] = json.loads(json.dumps(r, default=float), parse_float=lambda x: round(float(x), 4)); print(n, 'H', round(H, 3), 'göz', O[n]['goz'], O[n]['gozr'], 'üst', O[n]['bas_ust'], 'orta', O[n]['dilim'].get('0.5'), 'gövde', O[n]['govde'])
json.dump(O, open('art/code3d/vucut.json', 'w'), indent=1)
