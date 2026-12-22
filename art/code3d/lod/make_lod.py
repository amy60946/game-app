"""Uzak görünüm (LOD) modelleri: oyundaki FBX'in aynı UV/doku ile sadeleştirilmiş kopyası → Env/<ad>/<ad>_lod.fbx (22 Aralık 2026).
Çalıştırma: python make_lod.py <hedef oran> <ad> [ad ...]   (bpy). Kaynak model değişirse yeniden çalıştırılır."""
import bpy, sys, os
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../Assets/_Pofi/Resources/Env')

def tris(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)

ratio = float(sys.argv[1])
for name in sys.argv[2:]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f'{ROOT}/{name}/{name}.fbx')
    ob = [o for o in bpy.data.objects if o.type == 'MESH']
    assert len(ob) == 1, (name, len(ob))
    o = ob[0]; before = tris(o); h0 = max((o.matrix_world @ v.co).z for v in o.data.vertices)
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    # yaprak kartları ve kabuklar birbirinden kopuk adalar: birleştir (collapse) UV dikişini korur
    m = o.modifiers.new('d', 'DECIMATE'); m.ratio = ratio; m.use_collapse_triangulate = True; m.delimit = {'UV'}
    bpy.ops.object.modifier_apply(modifier='d')
    # içe aktarma eksen dönüşünü nesnede bırakır: ağa işlenmezse uzak model oyunda yan yatar
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.shade_smooth_by_angle(angle=0.9)
    h1 = max((o.matrix_world @ v.co).z for v in o.data.vertices)
    bpy.ops.export_scene.fbx(filepath=f'{ROOT}/{name}/{name}_lod.fbx', use_selection=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False)
    print('LOD', name, before, '->', tris(o), f'boy {h0:.3f} -> {h1:.3f}')
