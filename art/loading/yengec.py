# Kumsal yengecinin TAM ayrıntılı modeli (art/code3d/crab_v2.py kaynağı) → .blend; s1_kumsal bunu ekler. Parça orijinleri eklemde.
#   <bpy python> -I art/loading/yengec.py -- <önbellek/yengec.blend>
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '..', 'code3d'))
import bpy
from mathutils import Matrix
import crab_v2 as C
high, low = C.construct()
for o in low: bpy.data.objects.remove(o)
for o, p in zip(high, C.PARTS):
    o.data.transform(Matrix.Translation(-p.pivot)); o.location = p.pivot; o.name = 'yengec_' + p.name
out = sys.argv[sys.argv.index('--') + 1]; os.makedirs(os.path.dirname(out), exist_ok=True)
bpy.data.libraries.write(out, set(high)); print('[ ok]', [o.name for o in high])
