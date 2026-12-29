# blender -b -P ekin.py -- <glb> <çıktı klasörü> <ad> <hedef üçgen> <doku px>
import bpy,bmesh,sys,os,math,mathutils
glb,out,ad,hedef,px=sys.argv[sys.argv.index('--')+1:]; hedef=float(hedef); px=int(px)
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=glb); o=[x for x in bpy.data.objects if x.type=='MESH'][0]
o.parent=None; o.matrix_world=o.matrix_world; bpy.context.view_layer.objects.active=o; o.select_set(True); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True); me=o.data
print('>>',ad,'renk katmanı',[a.name for a in me.color_attributes],'doku',[(i.name,tuple(i.size)) for i in bpy.data.images])
ca=me.color_attributes[0] if me.color_attributes else None
if ca:
    n=len(ca.data); s=[0]*4
    for d in ca.data:
        for k in range(4): s[k]+=d.color[k]
    print('>> ort renk',[round(x/n,3) for x in s])
bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=max(o.dimensions)*2e-5); bm.to_mesh(me); bm.free(); me.calc_loop_triangles(); n=len(me.loop_triangles)
m=o.modifiers.new('d','DECIMATE'); m.ratio=min(1,hedef/n); m.use_collapse_triangulate=True; bpy.ops.object.modifier_apply(modifier='d'); me=o.data
bm=bmesh.new(); bm.from_mesh(me); g=bmesh.ops.duplicate(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:]); f=[x for x in g['geom'] if isinstance(x,bmesh.types.BMFace)]; bmesh.ops.reverse_faces(bm,faces=f); bm.to_mesh(me); bm.free()
for p in me.polygons: p.use_smooth=True
z=min(v.co.z for v in me.vertices); os.makedirs(f'{out}/{ad}',exist_ok=True)
mat=o.data.materials[0]; bs=[k for k in mat.node_tree.nodes if k.type=='BSDF_PRINCIPLED'][0]; t=None; st=[bs.inputs['Base Color']]
while st and not t:
    for l in st.pop().links:
        if l.from_node.type=='TEX_IMAGE': t=l.from_node.image; break
        st+=[i for i in l.from_node.inputs if i.is_linked]
t.scale(px,px); t.filepath_raw=f'{out}/{ad}/{ad}_basecolor.png'; t.file_format='PNG'; t.save()
o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new(ad)); o.name=ad
while len(o.data.uv_layers)>1: o.data.uv_layers.remove(o.data.uv_layers[-1])
for a in list(o.data.color_attributes): o.data.color_attributes.remove(a)
bpy.ops.export_scene.fbx(filepath=f'{out}/{ad}/{ad}.fbx',use_selection=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='FACE',add_leaf_bones=False)
print('>>',ad,n,'->',len(me.polygons),'taban',round(z,3),'boyut',[round(x,2) for x in o.dimensions])
