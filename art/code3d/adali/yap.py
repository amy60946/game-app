"""python yap.py <çıktı klasörü> pus mavi ...   → <çıktı>/res_<ad>/res_<ad>.fbx + _basecolor.png (saydamlık = parlaklık) + _normal.png (+ inceleme .blend)"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib
YER = dict(pus='pus_mavi', mavi='pus_mavi', kiskac='kiskac_tosbi', tosbi='kiskac_tosbi', pitir='palmiyeler', hisir='palmiyeler', nur='nur')
for n in sys.argv[2:]: getattr(importlib.import_module(YER[n]), n)().build(f'{sys.argv[1]}/res_{n}')
