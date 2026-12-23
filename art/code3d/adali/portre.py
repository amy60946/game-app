"""Konuşma portresinin oyundaki kadrajı.  python portre.py <model klasörü> <kare klasörü> <çıktı klasörü> <px> <ad> <kare no|durgun> ...
Kenarda kalan piksel varsa söyler (kesik portre olmasın)."""
import sys, os, json, math, bpy, numpy as np; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ciz import pose, studio
mdl, kare, out, px, ad, *nos = sys.argv[1:]; px = int(px); yaw, x, y, d = json.load(open(f'{kare}/cerceve.json'))[ad]
bpy.ops.wm.open_mainfile(filepath=f'{mdl}/res_{ad}/res_{ad}.blend'); sc = bpy.context.scene; ar = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); me = next(o for o in bpy.data.objects if o.type == 'MESH'); K = json.load(open(f'{kare}/yuz_{ad}.json'))
k = 1 / ar.data.bones['top'].head_local.z; ar.scale = (k,) * 3; ar.rotation_euler.z = -math.radians(yaw)
studio(sc, True, 24 if px > 300 else 8, (.62, .70, .74)); c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.angle = math.radians(24); c.location = (x, -d, y); c.rotation_euler = (math.pi / 2, 0, 0); c.data.clip_start = .05
sc.render.film_transparent = True; sc.render.resolution_x = sc.render.resolution_y = px; sc.render.image_settings.color_mode = 'RGBA'; from_ = ad in ('pitir', 'hisir', 'nur'); kotu = []
for n in nos:
    f = K[20 if n == 'durgun' else int(n)]
    for b in ar.pose.bones: b.matrix_basis.identity()
    for q, v in f['b'].items(): pose(ar, q, *v)
    if me.data.shape_keys:
        for q, v in zip(('sevinc', 'uzgun', 'saskin', 'ac'), f['k']): me.data.shape_keys.key_blocks[q].value = v
    p = f'{out}/{ad}_{n}.png'; sc.render.filepath = p; bpy.ops.render.render(write_still=True); im = bpy.data.images.load(p); A = np.array(im.pixels[:]).reshape(px, px, 4)[..., 3]; e = dict(sol=A[:, :2].max(), sag=A[:, -2:].max(), ust=A[-2:].max()); 
    if not from_: e['alt'] = A[:2].max()
    kotu += [f'{n}:{k_}' for k_, v in e.items() if v > .02]
print(ad, 'KESİK ' + ' '.join(kotu) if kotu else 'tam', len(nos), 'kare')
