"""Arkadaş portreleri: oyundaki modelden 512 px, saydam zemin → Resources/Portraits/pet_13..17.png
python art/arkadas/portre.py [pet_14 ...]   (bpy)"""
import sys, os, json
sys.path.insert(0, 'art/code3d/space_wear')
import space_preview as P, bpy
from mathutils import Vector as V
P.flatten = lambda p: None
# ad: (beden, bakış açısı, kadraj ortası z/H, kadraj boyu/H, yüz biçimleri)
K = {'pet_13': ('yavru', 12, .675, .80), 'pet_14': ('pet_14', 12, .715, .78), 'pet_15': ('pet_15', 14, .80, .57), 'pet_16': ('pet_16', 12, .735, .80), 'pet_17': ('pet_17', 18, .71, .72)}
YUZ = {'awG': .35}      # göz kapağı biçimleri yarım değerde gözü keser: portrede yalnız ağız
def gercek(o, n):
    """gerçekçi arkadaş (gercek.py): pul kabartması ve ıslak göz de portrede görünür"""
    P_ = f'Assets/_Pofi/Resources/Pets/{n}/{n}'; m = bpy.data.materials.new('gercek'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; b = N['Principled BSDF']; uv = [N.new('ShaderNodeUVMap') for _ in (0, 1)]
    for u, l in zip(uv, o.data.uv_layers): u.uv_map = l.name
    t, k = N.new('ShaderNodeTexImage'), N.new('ShaderNodeTexImage'); t.image, k.image = bpy.data.images.load(os.path.abspath(P_ + '_basecolor.jpg')), bpy.data.images.load(os.path.abspath(P_ + '_normal.png')); k.image.colorspace_settings.name = 'Non-Color'; nm = N.new('ShaderNodeNormalMap'); nm.uv_map = o.data.uv_layers[0].name
    [L.new(uv[0].outputs[0], q.inputs[0]) for q in (t, k)]; L.new(t.outputs[0], b.inputs['Base Color']); L.new(k.outputs[0], nm.inputs[1]); L.new(nm.outputs[0], b.inputs['Normal']); x = N.new('ShaderNodeSeparateXYZ'); r = N.new('ShaderNodeMapRange'); L.new(uv[1].outputs[0], x.inputs[0]); L.new(x.outputs[0], r.inputs[0]); r.inputs[3].default_value, r.inputs[4].default_value = .48, .04; L.new(r.outputs[0], b.inputs['Roughness'])
    b.inputs['Subsurface Weight'].default_value = .12; b.inputs['Subsurface Radius'].default_value = (.03, .012, .006); o.data.materials.clear(); o.data.materials.append(m)
for ad in (sys.argv[1:] or K):
    st, yaw, z, boy = K[ad]; B = P.stage_scene(st); sc = bpy.context.scene; P.setup(sc, (512, 512)); sc.cycles.samples = 48
    n = 'pet_13_' + st if ad == 'pet_13' else ad; yz = json.load(open(f'Assets/_Pofi/Resources/Pets/{n}/{n}_yuz.json')); ger = yz.get('gercek')
    if ger: gercek(B.body, n)
    sk = B.body.data.shape_keys
    for k, v in (dict(agY=.6, ahA=.35) if ger else YUZ).items():
        if sk and k in sk.key_blocks: sk.key_blocks[k].value = v
    H = B.H; c = V((0, 0, H * z)); P.lights(sc, V((0, 0, H * .55)), H)
    P.shoot(sc, os.path.abspath(f'Assets/_Pofi/Resources/Portraits/{ad}.png'), c, H * boy, yaw, pitch=3, lens=75, fill=1.0)
