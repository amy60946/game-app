# Dükkân tentesinin üstü (27 Aralık 2026): tabela tenteden 19 cm yukarıda, kumaş yaması havada gri bir karton gibi duruyor, fenerlerin teli tenteyi deliyordu.
# Oyundaki b_shop.fbx yerinde düzeltilir (doku ve UV aynı). b_shop baştan pişirilirse ardından bir kez çalıştırılır; ikinci çalıştırma bir şey değiştirmez.
#   python -I dukkan_tente.py -- <b_shop.fbx> <çıktı.fbx>
import bpy, sys
from mathutils import Vector
from mathutils.bvhtree import BVHTree
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=a[0])
o = [x for x in bpy.data.objects if x.type == 'MESH'][0]; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); me = o.data
par = list(range(len(me.vertices))); yer = {}
def f(x):
    while par[x] != x: par[x] = par[par[x]]; x = par[x]
    return x
for v in me.vertices:
    k = tuple(round(c, 4) for c in v.co)
    if k in yer: par[f(v.index)] = f(yer[k])
    else: yer[k] = v.index
for e in me.edges: par[f(e.vertices[0])] = f(e.vertices[1])
G = {}
for v in me.vertices: G.setdefault(f(v.index), []).append(v.index)
kutu = {r: [(min(me.vertices[i].co[k] for i in ix), max(me.vertices[i].co[k] for i in ix)) for k in range(3)] for r, ix in G.items()}
tente = max((r for r, b in kutu.items() if b[2][1] > 1.95 and b[0][1] - b[0][0] > 2.2), key=lambda r: len(G[r])); T = set(G[tente])
bvh = BVHTree.FromPolygons([v.co.copy() for v in me.vertices], [tuple(p.vertices) for p in me.polygons if p.vertices[0] in T])
def ust(x, y): h = bvh.ray_cast(Vector((x, y, 4)), Vector((0, 0, -1)))[0]; return h.z if h else None
tabela = [r for r, b in kutu.items() if r != tente and b[2][0] > 1.8 and b[2][1] > 1.98 and abs(b[0][0]) < .6 and b[0][1] < .6 and b[1][1] < 0 and b[1][0] > -.3]
ayak = min(kutu[r][2][0] for r in tabela); hedef = min(ust(x, -.12) for x in (-.35, .35)) - .015; d = hedef - ayak
print('>> tabela', len(tabela), 'parça', round(d, 3))
if d < -.01:
    for r in tabela:
        for i in G[r]: me.vertices[i].co.z += d
sil = set()
for r, b in kutu.items():
    if r == tente or r in tabela: continue
    if len(G[r]) <= 12 and .4 < b[0][0] and b[0][1] < .7 and -.45 < b[1][0] and b[1][1] < -.15 and b[2][0] > 1.7: sil |= set(G[r]); print('>> yama silindi')      # gri, düz bir karton gibi duruyordu
    elif b[2][1] > 1.75 and b[0][1] - b[0][0] < .1 and .6 < abs(b[0][0]) < .85 and -.3 < b[1][0] and b[1][1] < -.2:      # fenerin teli tentenin altında biter
        for i in G[r]: c = me.vertices[i].co; c.z = min(c.z, ust(c.x, c.y) - .006)
        print('>> tel', r)
if sil:
    for v in me.vertices: v.select = v.index in sil
    for e in me.edges: e.select = e.vertices[0] in sil
    for q in me.polygons: q.select = q.vertices[0] in sil
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.delete(type='VERT'); bpy.ops.object.mode_set(mode='OBJECT')
me.update(); bpy.ops.export_scene.fbx(filepath=a[1], use_selection=True, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, use_tspace=True)
