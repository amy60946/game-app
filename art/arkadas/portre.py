"""Arkadaş portreleri: oyundaki modelden 512 px, saydam zemin → Resources/Portraits/pet_13..17.png
python art/arkadas/portre.py [pet_14 ...]   (bpy)"""
import sys, os, json
sys.path.insert(0, 'art/code3d/space_wear')
import space_preview as P, bpy
from mathutils import Vector as V
P.flatten = lambda p: None
# ad: (beden, bakış açısı, kadraj ortası z/H, kadraj boyu/H, yüz biçimleri)
K = {'pet_13': ('yavru', 12, .675, .80), 'pet_14': ('pet_14', 12, .715, .78), 'pet_15': ('pet_15', 14, .71, .78), 'pet_16': ('pet_16', 12, .735, .80), 'pet_17': ('pet_17', 18, .71, .72)}
YUZ = {'awG': .35}      # göz kapağı biçimleri yarım değerde gözü keser: portrede yalnız ağız
for ad in (sys.argv[1:] or K):
    st, yaw, z, boy = K[ad]; B = P.stage_scene(st); sc = bpy.context.scene; P.setup(sc, (512, 512)); sc.cycles.samples = 48
    sk = B.body.data.shape_keys
    for k, v in YUZ.items():
        if sk and k in sk.key_blocks: sk.key_blocks[k].value = v
    H = B.H; c = V((0, 0, H * z)); P.lights(sc, V((0, 0, H * .55)), H)
    P.shoot(sc, os.path.abspath(f'Assets/_Pofi/Resources/Portraits/{ad}.png'), c, H * boy, yaw, pitch=3, lens=75, fill=1.0)
